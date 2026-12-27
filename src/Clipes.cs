// Os clipes que já estão no disco: listar, cortar sem perder qualidade, copiar, renomear e mandar para a lixeira.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Klipa
{
    public sealed class ClipFile { public string Path, Name, Game; public DateTime When; public long Size; /* uma partida inteira, e se a pessoa pediu para ela nunca sair */ public bool Match, Kept; }

    public static unsafe class Clips
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct FILEOP { public IntPtr H; public uint F; public string From, To; public ushort Flags; public int Aborted; public IntPtr Map; public string Title; }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHFileOperation(ref FILEOP o);

        public static List<ClipFile> Scan(string folder)
        {
            List<ClipFile> r = new List<ClipFile>(); if (!Directory.Exists(folder)) return r; Action<string, string> one = (d, g) => { try { foreach (FileInfo f in new DirectoryInfo(d).GetFiles("*.mp4")) { string n = System.IO.Path.GetFileNameWithoutExtension(f.Name); if (n.StartsWith(".") || g == "" && !n.StartsWith("Clipe ") && !n.StartsWith("Gravação ") && !match.IsMatch(n)) continue; r.Add(new ClipFile { Path = f.FullName, Name = n, Game = g == "" ? "Tela" : g, When = f.LastWriteTime, Size = f.Length, Match = match.IsMatch(n), Kept = n.StartsWith("Partida guardada ") }); } } catch (Exception e) { if (!(e is IOException || e is UnauthorizedAccessException)) throw; Log.Write("listar clipes", e); } };
            one(folder, ""); foreach (string d in Directory.GetDirectories(folder)) { string g = System.IO.Path.GetFileName(d); if (g != "Vozes" && !g.StartsWith(".")) one(d, g); } return r.OrderByDescending(x => x.When).ToList();
        }
        public static bool Trash(string path) { FILEOP o = new FILEOP { F = 3, From = path + "\0\0", Flags = 0x40 | 0x10 | 0x4 | 0x400 | 0x4000 /* sem lixeira naquele disco, o Windows pergunta antes */ }; return SHFileOperation(ref o) == 0 && !File.Exists(path); }
        // ---------- limite de espaço ----------
        static readonly System.Text.RegularExpressions.Regex match = new System.Text.RegularExpressions.Regex(@"^Partida (guardada )?\d{4}-\d\d-\d\d \d\d-\d\d-\d\d( \(\d+\))?$"); public static bool IsMatch(string path) { return match.IsMatch(System.IO.Path.GetFileNameWithoutExtension(path)); }
        static readonly System.Text.RegularExpressions.Regex auto = new System.Text.RegularExpressions.Regex(@"^(Clipe|Gravação) \d{4}-\d\d-\d\d \d\d-\d\d-\d\d( \(\d+\))?$");
        /// <summary>Os clipes mais antigos que passam do limite, do mais velho para o mais novo. Só entra na conta o que tem o nome que o Recorder deu:
        /// clipe renomeado, corte, clipe usado num projeto do Editor e o mais novo de todos nunca saem.</summary>
        public static List<ClipFile> Over(string folder, double limitGB)
        {
            var r = new List<ClipFile>(); if (limitGB <= 0) return r; List<ClipFile> l = Scan(folder).Where(c => auto.IsMatch(c.Name)).OrderBy(c => c.When).ToList(); double sum = l.Sum(c => (double)c.Size), max = limitGB * 1024 * 1024 * 1024; if (sum <= max || l.Count < 2) return r; string used = InProjects(); for (int i = 0; i < l.Count - 1 && sum > max; i++) { if (used.Contains(System.Text.RegularExpressions.Regex.Match(l[i].Name, @"\d.*$").Value)) continue; r.Add(l[i]); sum -= l[i].Size; } return r;
        }
        /// <summary>O texto dos projetos recentes do Editor, para saber que clipes eles usam. Sem conseguir ler, ninguém sai.</summary>
        internal static string InProjects()
        {
            var b = new System.Text.StringBuilder(); var files = new List<string> { System.IO.Path.Combine(Log.Dir, "recuperacao.klipa") }; string set = System.IO.Path.Combine(Log.Dir, "ajustes.json"); if (File.Exists(set)) files.AddRange(new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<Settings>(File.ReadAllText(set, System.Text.Encoding.UTF8)).Recent ?? new List<string>()); foreach (string f in files) if (File.Exists(f) && new FileInfo(f).Length < 64 << 20) b.Append(File.ReadAllText(f, System.Text.Encoding.UTF8)); return b.ToString();
        }
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool GetVolumeNameForVolumeMountPoint(string mount, System.Text.StringBuilder name, int n);
        /// <summary>O arquivo cabe mesmo na lixeira deste disco? Sem isso o Windows apagaria de vez.</summary>
        public static bool HasBin(string path, long size)
        {
            try { string root = System.IO.Path.GetPathRoot(System.IO.Path.GetFullPath(path)); if (new DriveInfo(root).DriveType != DriveType.Fixed) return false; var n = new System.Text.StringBuilder(80); if (!GetVolumeNameForVolumeMountPoint(root, n, 80)) return false; string s = n.ToString(), id = s.Substring(s.IndexOf('{')).TrimEnd('\\'); using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\BitBucket\Volume\" + id)) { if (k == null) return true; if (Convert.ToInt32(k.GetValue("NukeOnDelete", 0)) != 0) return false; return size < Convert.ToInt64(k.GetValue("MaxCapacity", 1 << 20)) * 1024 * 1024; } } catch (Exception) { return false; }
        }
        internal static Func<string, bool> Bin = Trash; /* os testes trocam, para não encher a lixeira de ninguém */
        /// <summary>Manda para a lixeira o que passou do limite. Devolve quantos foram.</summary>
        public static int Trim(string folder, double limitGB) { int n = 0; try { foreach (ClipFile c in Over(folder, limitGB)) if (HasBin(c.Path, c.Size) && Bin(c.Path)) n++; if (n > 0) Log.Write("limite de espaço: " + n + " na lixeira"); } catch (Exception e) { Log.Write("limite de espaço", e); } return n; }

        public static string Rename(string path, string name)
        {
            name = string.Concat(name.Split(System.IO.Path.GetInvalidFileNameChars())).Trim().TrimEnd('.'); if (name == "" || name == System.IO.Path.GetFileNameWithoutExtension(path)) return path; string to = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(path), name + ".mp4"); if (File.Exists(to)) throw new IOException("Já existe um clipe com esse nome."); File.Move(path, to); return to;
        }
        public static string When(DateTime t)
        {
            TimeSpan d = DateTime.Now - t; if (d.TotalMinutes < 1) return "agora mesmo"; if (d.TotalMinutes < 60) return "há " + (int)d.TotalMinutes + " min"; if (t.Date == DateTime.Today) return "hoje, " + t.ToString("HH:mm"); if (t.Date == DateTime.Today.AddDays(-1)) return "ontem, " + t.ToString("HH:mm"); return t.ToString(t.Year == DateTime.Now.Year ? "d 'de' MMM" : "d 'de' MMM yyyy");
        }
        /// <summary>Onde está o Klipa Editor, ou null se a pessoa instalou só o Recorder.</summary>
        public static string EditorExe { get { return Beside("Klipa Editor.exe"); } } public static string RecorderExe { get { return Beside("Klipa Recorder.exe"); } }
        static string Beside(string n)
        {
            string p = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, n); if (File.Exists(p)) return p; try { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\" + System.IO.Path.GetFileNameWithoutExtension(n))) { string d = k == null ? null : k.GetValue("InstallLocation") as string; if (d != null && File.Exists(p = System.IO.Path.Combine(d, n))) return p; } } catch (Exception) { } return null;
        }

        /// <summary>Copia um pedaço sem recodificar. Começa no quadro completo logo antes do ponto pedido (até 1 s antes).</summary>
        public static string Cut(string path, double from, double to)
        {
            string dir = System.IO.Path.GetDirectoryName(path), n = System.IO.Path.GetFileNameWithoutExtension(path), fin = System.IO.Path.Combine(dir, n + " cortado.mp4"); for (int i = 2; File.Exists(fin); i++) fin = System.IO.Path.Combine(dir, n + " cortado " + i + ".mp4"); string tmp = System.IO.Path.Combine(dir, "." + System.IO.Path.GetFileNameWithoutExtension(fin) + ".salvando.mp4");
            Com.InitThread(); IntPtr r = IntPtr.Zero, w = IntPtr.Zero; bool ok = false; long cutAt = 0; Queue<KeyValuePair<long, IntPtr>> early = new Queue<KeyValuePair<long, IntPtr>>();
            try
            {
                Com.Check(Native.MFCreateSourceReaderFromURL(path, IntPtr.Zero, out r), "Abrir o clipe"); IntPtr a = MF.Attributes(); MF.Set(a, G.NoThrottle, 1u); int hr = Native.MFCreateSinkWriterFromURL(tmp, IntPtr.Zero, a, out w); Com.Release(ref a); Com.Check(hr, "Criar o corte");
                Dictionary<uint, int> map = new Dictionary<uint, int>(); uint video = 99; bool hevc = false; List<int> sounds = MediaFile.SoundStreams(r, path); foreach (int s in Enumerable.Range(0, 64).Where(x => !sounds.Contains(x)).Concat(sounds)) { IntPtr t; if (Com.Call(r, 5, Com.N(s), null, &t) < 0) continue; try { Guid major = MF.GuidOf(t, G.MajorType); bool v = major == G.Video; if (!v && major != G.Audio) continue; Com.Call(r, 4, Com.N(s), Com.N(1)); Com.Check(Com.Call(r, 7, Com.N(s), null, (void*)t), "Tipo"); int id; Com.Check(Com.Call(w, 3, (void*)t, &id), "Trilha"); Com.Check(Com.Call(w, 4, Com.N(id), (void*)t, null), "Trilha"); map[(uint)s] = id; if (v) { video = (uint)s; hevc = MF.GuidOf(t, G.Subtype) != G.H264; } } finally { Com.Release(ref t); } }
                if (video == 99) throw new Exception("Este arquivo não tem vídeo."); Com.Check(Com.Call(w, 5), "Começar"); PropVariant p = new PropVariant(); p.vt = 20; p.i64 = (long)(from * 1e7); Guid z = Guid.Empty; Com.Call(r, 8, &z, &p); long origin = -1, end = (long)(to * 1e7); HashSet<uint> over = new HashSet<uint>();
                while (over.Count < map.Count)
                {
                    uint i, f; long ts; IntPtr sm; if (Com.Call(r, 9, Com.N(MediaFile.AllStreams), null, &i, &f, &ts, &sm) < 0) break; if ((f & 3) != 0) over.Add(i); if (sm == IntPtr.Zero) continue;
                    if (!map.ContainsKey(i) || ts > end) { if (map.ContainsKey(i)) over.Add(i); Com.Release(ref sm); continue; }
                    if (origin < 0) { if (i != video) { early.Enqueue(new KeyValuePair<long, IntPtr>(((long)i << 56) | ts, sm)); continue; } if (!Recorder.IsKey(sm, hevc)) { Com.Release(ref sm); continue; } origin = cutAt = ts; }
                    while (early.Count > 0) { KeyValuePair<long, IntPtr> e = early.Dequeue(); IntPtr q = e.Value; long et = e.Key & 0xFFFFFFFFFFFFFF; if (et >= origin) Put(w, map[(uint)(e.Key >> 56)], q, et - origin, false); Com.Release(ref q); }
                    if (ts >= origin) Put(w, map[i], sm, ts - origin, i == video && Recorder.IsKey(sm, hevc)); Com.Release(ref sm);
                }
                if (origin < 0) throw new Exception("Não achei imagem nesse pedaço."); Com.Check(Com.Call(w, 11), "Fechar o corte"); ok = true;
            }
            finally { while (early.Count > 0) { IntPtr q = early.Dequeue().Value; Com.Release(ref q); } Com.Release(ref w); Com.Release(ref r); if (!ok) try { File.Delete(tmp); } catch (IOException) { } }
            string[] names = Trilhas.Names(path); if (names.Length > 1) try { Trilhas.Mark(tmp, names.Skip(1).ToArray()); } catch (Exception e) { Log.Write("nomear faixas", e); } try { double o = cutAt / 1e7; Marcas.Write(tmp, Marcas.Read(path).Where(x => x < to).Select(x => x - o)); } catch (Exception e) { Log.Write("momentos do corte", e); } File.Move(tmp, fin); return fin;
        }
        static void Put(IntPtr w, int id, IntPtr s, long t, bool key) { Com.Call(s, 36, (void*)t); MF.Delete(s, G.DecodeTime); if (key) MF.Set(s, G.CleanPoint, 1u); Com.Check(Com.Call(w, 6, Com.N(id), (void*)s), "Copiar"); }
    }
}

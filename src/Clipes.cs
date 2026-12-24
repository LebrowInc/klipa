// Os clipes que já estão no disco: listar, cortar sem perder qualidade, copiar, renomear e mandar para a lixeira.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Klipa
{
    public sealed class ClipFile { public string Path, Name, Game; public DateTime When; public long Size; }

    public static unsafe class Clips
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct FILEOP { public IntPtr H; public uint F; public string From, To; public ushort Flags; public int Aborted; public IntPtr Map; public string Title; }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHFileOperation(ref FILEOP o);

        public static List<ClipFile> Scan(string folder)
        {
            List<ClipFile> r = new List<ClipFile>(); if (!Directory.Exists(folder)) return r; Action<string, string> one = (d, g) => { try { foreach (FileInfo f in new DirectoryInfo(d).GetFiles("*.mp4")) { string n = System.IO.Path.GetFileNameWithoutExtension(f.Name); if (n.StartsWith(".") || g == "" && !n.StartsWith("Clipe ") && !n.StartsWith("Gravação ")) continue; r.Add(new ClipFile { Path = f.FullName, Name = n, Game = g == "" ? "Tela" : g, When = f.LastWriteTime, Size = f.Length }); } } catch (Exception e) { if (!(e is IOException || e is UnauthorizedAccessException)) throw; Log.Write("listar clipes", e); } };
            one(folder, ""); foreach (string d in Directory.GetDirectories(folder)) { string g = System.IO.Path.GetFileName(d); if (g != "Vozes" && !g.StartsWith(".")) one(d, g); } return r.OrderByDescending(x => x.When).ToList();
        }
        public static bool Trash(string path) { FILEOP o = new FILEOP { F = 3, From = path + "\0\0", Flags = 0x40 | 0x10 | 0x4 | 0x400 | 0x4000 /* sem lixeira naquele disco, o Windows pergunta antes */ }; return SHFileOperation(ref o) == 0 && !File.Exists(path); }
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
            Com.InitThread(); IntPtr r = IntPtr.Zero, w = IntPtr.Zero; bool ok = false; Queue<KeyValuePair<long, IntPtr>> early = new Queue<KeyValuePair<long, IntPtr>>();
            try
            {
                Com.Check(Native.MFCreateSourceReaderFromURL(path, IntPtr.Zero, out r), "Abrir o clipe"); IntPtr a = MF.Attributes(); MF.Set(a, G.NoThrottle, 1u); int hr = Native.MFCreateSinkWriterFromURL(tmp, IntPtr.Zero, a, out w); Com.Release(ref a); Com.Check(hr, "Criar o corte");
                Dictionary<uint, int> map = new Dictionary<uint, int>(); uint video = 99; bool hevc = false; for (int s = 0; s < 8; s++) { IntPtr t; if (Com.Call(r, 5, Com.N(s), null, &t) < 0) break; try { Guid major = MF.GuidOf(t, G.MajorType); bool v = major == G.Video; if (!v && major != G.Audio) continue; Com.Call(r, 4, Com.N(s), Com.N(1)); Com.Check(Com.Call(r, 7, Com.N(s), null, (void*)t), "Tipo"); int id; Com.Check(Com.Call(w, 3, (void*)t, &id), "Trilha"); Com.Check(Com.Call(w, 4, Com.N(id), (void*)t, null), "Trilha"); map[(uint)s] = id; if (v) { video = (uint)s; hevc = MF.GuidOf(t, G.Subtype) != G.H264; } } finally { Com.Release(ref t); } }
                if (video == 99) throw new Exception("Este arquivo não tem vídeo."); Com.Check(Com.Call(w, 5), "Começar"); PropVariant p = new PropVariant(); p.vt = 20; p.i64 = (long)(from * 1e7); Guid z = Guid.Empty; Com.Call(r, 8, &z, &p); long origin = -1, end = (long)(to * 1e7); HashSet<uint> over = new HashSet<uint>();
                while (over.Count < map.Count)
                {
                    uint i, f; long ts; IntPtr sm; if (Com.Call(r, 9, Com.N(MediaFile.AllStreams), null, &i, &f, &ts, &sm) < 0) break; if ((f & 3) != 0) over.Add(i); if (sm == IntPtr.Zero) continue;
                    if (!map.ContainsKey(i) || ts > end) { if (map.ContainsKey(i)) over.Add(i); Com.Release(ref sm); continue; }
                    if (origin < 0) { if (i != video) { early.Enqueue(new KeyValuePair<long, IntPtr>(((long)i << 56) | ts, sm)); continue; } if (!Recorder.IsKey(sm, hevc)) { Com.Release(ref sm); continue; } origin = ts; }
                    while (early.Count > 0) { KeyValuePair<long, IntPtr> e = early.Dequeue(); IntPtr q = e.Value; long et = e.Key & 0xFFFFFFFFFFFFFF; if (et >= origin) Put(w, map[(uint)(e.Key >> 56)], q, et - origin, false); Com.Release(ref q); }
                    if (ts >= origin) Put(w, map[i], sm, ts - origin, i == video && Recorder.IsKey(sm, hevc)); Com.Release(ref sm);
                }
                if (origin < 0) throw new Exception("Não achei imagem nesse pedaço."); Com.Check(Com.Call(w, 11), "Fechar o corte"); ok = true;
            }
            finally { while (early.Count > 0) { IntPtr q = early.Dequeue().Value; Com.Release(ref q); } Com.Release(ref w); Com.Release(ref r); if (!ok) try { File.Delete(tmp); } catch (IOException) { } }
            File.Move(tmp, fin); return fin;
        }
        static void Put(IntPtr w, int id, IntPtr s, long t, bool key) { Com.Call(s, 36, (void*)t); MF.Delete(s, G.DecodeTime); if (key) MF.Set(s, G.CleanPoint, 1u); Com.Check(Com.Call(w, 6, Com.N(id), (void*)s), "Copiar"); }
    }
}

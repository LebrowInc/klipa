using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace Klipa
{
    /// <summary>
    /// Vídeo e som de trás para a frente. Andar para trás num vídeo comprimido é lento demais para tocar na hora, então o trecho é gravado uma vez, já virado,
    /// na pasta "Ao contrário" dos dados do Klipa, e o clipe passa a usar esse arquivo. O original nunca é mexido. Se o arquivo virado sumir, é feito de novo.
    /// </summary>
    public static unsafe class Reverso
    {
        public static string Dir = Path.Combine(Log.Dir, "Ao contrário"); public static volatile bool Hardware = true; public static event Action Changed;
        sealed class Job { public float Part; public volatile bool Cancel; public readonly List<Action<string>> Done = new List<Action<string>>(); }
        static readonly Dictionary<string, Job> busy = new Dictionary<string, Job>(StringComparer.OrdinalIgnoreCase); static readonly BackgroundQueue queue = new BackgroundQueue();
        static void Raise() { Action a = Changed; if (a != null) a(); }

        /// <summary>Onde fica o trecho virado. Null se o original não existe mais.</summary>
        public static string Name(string source, double a, double b, bool sound, int track = 0)
        {
            FileInfo f; try { f = new FileInfo(source); if (!f.Exists) return null; } catch (Exception) { return null; }
            string k = source.ToLowerInvariant() + "|" + f.Length + "|" + f.LastWriteTimeUtc.Ticks + "|" + (long)Math.Round(a * 1000) + "|" + (long)Math.Round(b * 1000) + "|" + sound + (track > 0 ? "|" + track : ""); using (MD5 m = MD5.Create()) return Path.Combine(Dir, BitConverter.ToString(m.ComputeHash(Encoding.UTF8.GetBytes(k))).Replace("-", "") + (sound ? ".wav" : ".mp4"));
        }
        /// <summary>De 0 a 1 enquanto o arquivo está sendo feito; -1 se não está.</summary>
        public static float Progress(string file) { Job j; if (file == null) return -1; lock (busy) return busy.TryGetValue(file, out j) ? j.Part : -1; }
        public static void Cancel(string file) { Job j; lock (busy) if (file != null && busy.TryGetValue(file, out j)) j.Cancel = true; }
        /// <summary>Faz o arquivo, se ainda não existir, e avisa: null quando deu certo, "cancelado" ou o motivo quando não deu. O aviso chega em outra linha de execução.</summary>
        public static void Make(string source, double a, double b, bool sound, Action<string> done, int track = 0)
        {
            string outp = Name(source, a, b, sound, track); if (outp == null) { done("O arquivo original não foi encontrado."); return; } Job j;
            lock (busy) { if (busy.TryGetValue(outp, out j) && !j.Cancel) { j.Done.Add(done); return; } if (!File.Exists(outp)) { busy[outp] = j = new Job(); j.Done.Add(done); } else j = null; }
            if (j == null) { try { File.SetLastWriteTimeUtc(outp, DateTime.UtcNow); } catch (Exception) { } done(null); return; } Raise();
            queue.Add(delegate
            {
                string e = null, tmp = Path.Combine(Dir, Path.GetFileNameWithoutExtension(outp) + "-" + Guid.NewGuid().ToString("N").Substring(0, 6)); try { Directory.CreateDirectory(Dir); if (sound) Sound(source, a, b, tmp + ".wav", j, track); else Video(source, a, b, tmp + ".mp4", tmp + ".wav", j); if (j.Cancel) e = "cancelado"; else { if (File.Exists(outp)) File.Delete(outp); File.Move(tmp + Path.GetExtension(outp), outp); } }
                catch (Exception x) { e = j.Cancel ? "cancelado" : x.Message; if (!j.Cancel) Log.Write("ao contrário", x); } foreach (string x in new[] { ".mp4", ".wav" }) try { File.Delete(tmp + x); } catch (Exception) { }
                List<Action<string>> l; lock (busy) { Job now; if (busy.TryGetValue(outp, out now) && now == j) busy.Remove(outp); l = j.Done.ToList(); } Raise(); foreach (Action<string> d in l) d(e);
            });
        }

        /// <summary>O som é lido para a frente e gravado de trás para a frente, direto no lugar certo do arquivo: não importa o tamanho, usa pouca memória.</summary>
        static void Sound(string source, double a, double b, string wav, Job j, int track = 0)
        {
            long total = (long)Math.Round((b - a) * AudioReader.Rate), at = 0; const int Part = 48000; float[] s = new float[Part * 2]; byte[] p = new byte[Part * 4]; using (WavWriter w = new WavWriter(wav)) for (long n = 0; n < total; n += Part) w.Write(s, (int)Math.Min(Part, total - n));
            using (AudioReader r = new AudioReader(source, track)) using (FileStream f = new FileStream(wav, FileMode.Open, FileAccess.ReadWrite)) { r.Seek((long)Math.Round(a * AudioReader.Rate)); while (at < total && !j.Cancel) { int n = (int)Math.Min(Part, total - at); r.Read(s, 0, n); for (int i = 0, k = n - 1; i < k; i++, k--) { float x = s[i * 2], y = s[i * 2 + 1]; s[i * 2] = s[k * 2]; s[i * 2 + 1] = s[k * 2 + 1]; s[k * 2] = x; s[k * 2 + 1] = y; } WavWriter.ToPcm(s, 0, p, n); f.Position = 44 + (total - at - n) * 4; f.Write(p, 0, n * 4); at += n; j.Part = (float)at / total; } }
        }

        static void Video(string source, double a, double b, string mp4, string wav, Job j)
        {
            MediaItem m = MediaFile.Probe(source); double fps = m.Fps > 1 ? Math.Min(120, m.Fps) : 30; int n, d; Encoder.Rate(fps, out n, out d); long total = Math.Max(1, (long)Math.Round((b - a) * n / d)); int w = Math.Max(16, m.W / 2 * 2), h = Math.Max(16, m.H / 2 * 2); bool big = Math.Max(w, h) > 4096; Guid sub = big ? G.HEVC : G.H264;
            bool snd = m.HasAudio; if (snd) try { Sound(source, a, b, wav, j); } catch (HResultException) { snd = false; } j.Part = 0; if (j.Cancel) return; bool hw = Hardware && MF.HardwareEncoder(sub) != null; var pool = new List<Tex>();
            using (Gpu g = new Gpu(IntPtr.Zero, Hardware)) using (VideoReader r = new VideoReader(source, g, Hardware, 0)) using (FileStream f = snd ? File.OpenRead(wav) : null)
            using (Encoder e = new Encoder(mp4, new Encoder.Options { Video = sub, W = w, H = h, Fps = fps, Bitrate = ExportJob.SuggestBitrate(big ? OutFormat.HEVC : OutFormat.H264, w, h, fps, 3), Gop = Math.Max(5, (int)(fps / 2)), Hardware = hw, Audio = snd ? G.AAC : Guid.Empty }, g))
                try
                {
                    e.Patient = true; if (snd) f.Position = 44; long sent = 0, sounds = (long)Math.Round((b - a) * AudioReader.Rate); byte[] pcm = new byte[48000 * 4]; float[] c = new float[96]; c[0] = 2; c[3] = -2; c[10] = c[11] = 1; c[14] = 1; Tex last = null; int step = 0;
                    for (long i0 = 0; i0 < total && !j.Cancel; i0 += step)
                    {   // um punhado de quadros é lido para a frente e guardado na placa; depois sai do último para o primeiro
                        if (step == 0) { Tex q = r.Frame(Math.Max(a, b - 0.5 * d / n), null); if (q == null) throw new Exception("O vídeo não pôde ser lido."); double bytes = (double)q.W * q.H * (q.Format == Gpu.BGRA || q.Format == Gpu.BGRX ? 4 : q.Format == 103 ? 1.5 : 3); step = (int)Math.Max(6, Math.Min(150, 400e6 / bytes)); }
                        int many = (int)Math.Min(step, total - i0); for (int k = many - 1; k >= 0 && !j.Cancel; k--) { double t = Math.Max(a, b - (i0 + k + 0.5) * d / n); Tex q = r.Frame(t, null) ?? last; if (q == null) continue; while (pool.Count <= k) pool.Add(null); Tex z = pool[k]; g.Ensure(ref z, q.W, q.H, q.Format, false); pool[k] = z; g.Copy(q, z); last = z; if ((k & 7) == 0) g.Flush(); }
                        for (int k = 0; k < many && !j.Cancel; k++)
                        {
                            Tex s = k < pool.Count ? pool[k] : null; if (s == null) s = last; if (s == null) throw new Exception("O vídeo não pôde ser lido."); c[12] = r.Rot; c[30] = s.W; c[31] = s.H; c[51] = (float)w / h; c[56] = w; c[57] = h; Tex o = e.NextTarget(); g.Target(o); g.Draw("Main", c, s, null, Blend.None); long i = i0 + k; e.Submit((long)Math.Round(i * 1e7 * d / n));
                            if (snd) { long want = Math.Min(sounds, (i + 1) * AudioReader.Rate * d / n); while (sent < want) { int q = f.Read(pcm, 0, (int)Math.Min(48000, want - sent) * 4) / 4; if (q <= 0) break; fixed (byte* x = pcm) e.AudioPcm(x, q); sent += q; } }
                            j.Part = (float)(i + 1) / total; if (i % 15 == 0) Raise();
                        }
                    }
                    if (!j.Cancel) e.Finish();
                }
                finally { foreach (Tex t in pool) if (t != null) t.Dispose(); }
        }

        // ---------- no clipe ----------
        /// <summary>O mesmo pedaço, visto do outro lado: onde começa a parte usada quando o arquivo é virado entre a e b.</summary>
        static double Other(Clip c, double a, double b) { return Math.Max(0, a + b - c.SrcTime(c.End)); }
        /// <summary>O que virar: o arquivo todo se for curto, para os outros pedaços aproveitarem; senão o trecho usado, com uma folga para esticar.</summary>
        public static void Range(Clip c, double dur, out double a, out double b) { a = 0; b = dur; if (dur <= 60) return; a = Math.Floor(Math.Max(0, c.In - 2)); b = Math.Min(dur, Math.Ceiling(c.SrcTime(c.End) + 2)); }
        public static void Apply(Clip c, string file, double a, double b) { double at = Other(c, a, b) - a; c.RevOf = c.Path; c.RevA = a; c.RevB = b; c.Path = file; c.In = at; c.SrcDur = b - a; c.Rot = 0; }
        /// <summary>Volta a usar o original, no mesmo pedaço.</summary>
        public static void Undo(Clip c, MediaItem m) { double at = c.RevB - c.SrcTime(c.End); c.Path = c.RevOf; c.RevOf = null; c.In = Math.Round(Math.Max(0, at), 9); c.SrcDur = m.Dur; c.Rot = m.Rot; c.RevA = c.RevB = 0; }
        /// <summary>Projeto recém-aberto: confere os arquivos virados e refaz os que sumiram. O caminho é sempre calculado aqui; o que vem escrito no projeto não vale.</summary>
        public static void Restore(Project p, Action<string> ready)
        {
            foreach (var g in p.All.Where(c => c.RevOf != null).GroupBy(c => c.RevOf + "|" + c.RevA + "|" + c.RevB + "|" + c.Kind + "|" + c.AudioTrack)) { Clip f = g.First(); bool sound = f.Kind == MediaKind.Audio; string n = Name(f.RevOf, f.RevA, f.RevB, sound, f.AudioTrack); if (n == null) { if (!Mine(f.Path)) foreach (Clip c in g) c.Path = Path.Combine(Dir, "falta" + (sound ? ".wav" : ".mp4")); continue; } foreach (Clip c in g) c.Path = n; bool had = File.Exists(n); Make(f.RevOf, f.RevA, f.RevB, sound, e => { if (!had && e == null) ready(n); }, f.AudioTrack); }
        }
        static bool Mine(string p) { try { return string.Equals(Path.GetDirectoryName(Path.GetFullPath(p)), Path.GetFullPath(Dir), StringComparison.OrdinalIgnoreCase); } catch (Exception) { return false; } }
        /// <summary>O que nenhum projeto aberto usa há meses sai do disco; se precisar, é feito de novo.</summary>
        public static void Clean() { try { if (Directory.Exists(Dir)) foreach (string f in Directory.GetFiles(Dir)) if (DateTime.UtcNow - File.GetLastWriteTimeUtc(f) > TimeSpan.FromDays(90)) try { File.Delete(f); } catch (Exception) { } } catch (Exception) { } }
    }
}

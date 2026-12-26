// Ajudantes que analisam o vídeo em segundo plano: estabilização, chroma automático e proxies (vídeo leve de edição).
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace Klipa
{
    public sealed class BackgroundQueue
    {
        readonly Queue<Action> q = new Queue<Action>(); bool on;
        public void Add(Action a)
        {
            lock (q) { q.Enqueue(a); if (!on) { on = true; Thread t = new Thread(Run); t.IsBackground = true; t.Priority = ThreadPriority.Lowest; t.Start(); } Monitor.Pulse(q); }
        }
        void Run() { Com.InitThread(); while (true) { Action a; lock (q) { while (q.Count == 0) Monitor.Wait(q); a = q.Dequeue(); } try { a(); } catch (Exception e) { Log.Write("segundo plano", e); } } }
    }

    /// <summary>Mede o balanço da câmera e devolve a correção de cada instante.</summary>
    public static unsafe class Stabilizer
    {
        public sealed class Path_ { public List<double> T = new List<double>(), X = new List<double>(), Y = new List<double>(); public volatile bool Done; public volatile float Progress; public double[] Sx, Sy; public double Max; }
        static readonly Dictionary<string, Path_> all = new Dictionary<string, Path_>(); static readonly BackgroundQueue queue = new BackgroundQueue(); public static event Action Changed;
        const int SW = 160, SH = 90;

        public static Path_ Analyze(string path)
        {
            lock (all) { Path_ p; if (all.TryGetValue(path, out p)) return p; p = new Path_(); all[path] = p; queue.Add(delegate { try { Run(path, p); } finally { p.Done = true; Raise(); } }); return p; }
        }
        static void Raise() { Action a = Changed; if (a != null) a(); }
        public static bool Offset(string path, double t, double amt, out double dx, out double dy, out double zoom)
        {
            dx = dy = 0; zoom = 1; Path_ p; lock (all) if (!all.TryGetValue(path, out p)) { Analyze(path); return false; } if (!p.Done || p.Sx == null || p.T.Count < 3) return false;
            int i = p.T.BinarySearch(t); if (i < 0) i = ~i; i = Math.Max(1, Math.Min(p.T.Count - 1, i)); double f = Math.Max(0, Math.Min(1, (t - p.T[i - 1]) / Math.Max(1e-6, p.T[i] - p.T[i - 1])));
            dx = (p.Sx[i - 1] + (p.Sx[i] - p.Sx[i - 1]) * f) * amt; dy = (p.Sy[i - 1] + (p.Sy[i] - p.Sy[i - 1]) * f) * amt; zoom = 1 + 2 * p.Max * amt; dx *= zoom; dy *= zoom; return true;
        }

        static void Run(string path, Path_ p)
        {
            using (GrayReader r = new GrayReader(path, SW, SH))
            {
                byte[] a = new byte[SW * SH], b = new byte[SW * SH]; double t, x = 0, y = 0, vx = 0, vy = 0; bool first = true; int n = 0;
                while (r.Next(b, out t))
                {
                    if (!first) { Motion(a, b, ref vx, ref vy); x += vx; y += vy; } first = false; p.T.Add(t); double sx = x / SW, sy = y / SH; /* o balanço, já na posição em que o vídeo é visto */ p.X.Add(r.Rot == 1 ? -sy : r.Rot == 2 ? -sx : r.Rot == 3 ? sy : sx); p.Y.Add(r.Rot == 1 ? sx : r.Rot == 2 ? -sy : r.Rot == 3 ? -sx : sy); byte[] s = a; a = b; b = s;
                    if (++n % 60 == 0) { p.Progress = (float)Math.Min(1, t / Math.Max(0.1, r.Dur)); Raise(); }
                }
            }
            p.Sx = Smooth(p.T, p.X); p.Sy = Smooth(p.T, p.Y); double m = 0; const double lim = 0.06;
            for (int i = 0; i < p.Sx.Length; i++) { p.Sx[i] = Math.Max(-lim, Math.Min(lim, p.Sx[i])); p.Sy[i] = Math.Max(-lim, Math.Min(lim, p.Sy[i])); m = Math.Max(m, Math.Max(Math.Abs(p.Sx[i]), Math.Abs(p.Sy[i]))); } p.Max = m;
        }
        /// <summary>Diferença entre o caminho suave e o real (gaussiana de ~0,5 s).</summary>
        static double[] Smooth(List<double> t, List<double> v)
        {
            double[] o = new double[v.Count]; int lo = 0;
            for (int i = 0; i < o.Length; i++) { while (t[i] - t[lo] > 1.4) lo++; double s = 0, w = 0; for (int j = lo; j < o.Length && t[j] - t[i] < 1.4; j++) { double d = (t[j] - t[i]) / 0.5, g = Math.Exp(-d * d / 2); s += v[j] * g; w += g; } o[i] = s / w - v[i]; } return o;
        }
        static double Sad(byte[] a, byte[] b, int dx, int dy)
        {
            long s = 0; int n = 0; for (int y = 12; y < SH - 12; y += 2) for (int x = 16; x < SW - 16; x += 2) { int xx = x + dx, yy = y + dy; if (xx < 0 || yy < 0 || xx >= SW || yy >= SH) continue; s += Math.Min(60, Math.Abs(a[y * SW + x] - b[yy * SW + xx])); n++; } return n == 0 ? 1e9 : (double)s / n;
        }
        static void Motion(byte[] a, byte[] b, ref double vx, ref double vy)
        {
            int cx = 0, cy = 0; double best = Sad(a, b, 0, 0); if (best > 0.2) foreach (int st in new[] { 4, 2, 1 }) { bool mv = true; for (int it = 0; it < 4 && mv; it++) { mv = false; int ox = cx, oy = cy; for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) { if (Math.Abs(ox + i * st) > 14 || Math.Abs(oy + j * st) > 11) continue; double s = Sad(a, b, ox + i * st, oy + j * st); if (s < best - 1e-9) { best = s; cx = ox + i * st; cy = oy + j * st; mv = true; } } } }
            if (best > 28) { vx = vy = 0; return; } // corte de cena
            vx = cx + Sub(Sad(a, b, cx - 1, cy), best, Sad(a, b, cx + 1, cy)); vy = cy + Sub(Sad(a, b, cx, cy - 1), best, Sad(a, b, cx, cy + 1));
        }
        static double Sub(double l, double m, double r) { double d = l + r - 2 * m; return d < 1e-6 ? 0 : Math.Max(-0.5, Math.Min(0.5, (l - r) / (2 * d))); }
    }

    /// <summary>Lê o vídeo inteiro em cinza e pequeno, pelo processador.</summary>
    public sealed unsafe class GrayReader : IDisposable
    {
        IntPtr r; readonly int w, h; public double Dur; public int Rot; int ow, oh, st;
        public GrayReader(string path, int W, int H)
        {
            MF.Startup(); w = W; h = H; IntPtr a = MF.Attributes(); MF.Set(a, G.AdvancedVideo, 1u); int hr = Native.MFCreateSourceReaderFromURL(path, a, out r); Com.Release(ref a); if (hr < 0) throw new Exception(MediaFile.Explain(hr));
            Dur = MediaFile.Duration(r); Com.Call(r, 4, Com.N(MediaFile.AllStreams), Com.N(0)); Com.Call(r, 4, Com.N(MediaFile.FirstVideo), Com.N(1)); IntPtr t; if (Com.Call(r, 5, Com.N(MediaFile.FirstVideo), null, &t) >= 0) { Rot = (int)MF.U32(t, G.Rotation, 0) / 90 % 4; Com.Release(ref t); } t = MF.MediaType(G.Video, G.RGB32); MF.Set2(t, G.FrameSize, w * 2, h * 2); hr = Com.Call(r, 7, Com.N(MediaFile.FirstVideo), null, (void*)t); Com.Release(ref t);
            if (hr < 0) { t = MF.MediaType(G.Video, G.RGB32); hr = Com.Call(r, 7, Com.N(MediaFile.FirstVideo), null, (void*)t); Com.Release(ref t); Com.Check(hr, "Formato"); } MediaFile.KeepTurn(r); Type();
        }
        void Type() { IntPtr t; Com.Check(Com.Call(r, 6, Com.N(MediaFile.FirstVideo), &t), "Tipo"); MF.U64(t, G.FrameSize, out ow, out oh); st = (int)MF.U32(t, G.DefaultStride, (uint)ow * 4); Com.Release(ref t); }
        public bool Next(byte[] g, out double time)
        {
            time = 0; for (int k = 0; k < 500; k++)
            {
                uint i, f; long ts; IntPtr s; if (Com.Call(r, 9, Com.N(MediaFile.FirstVideo), null, &i, &f, &ts, &s) < 0) return false; if ((f & 0x20) != 0) Type(); if (s == IntPtr.Zero) { if ((f & 3) != 0) return false; continue; }
                IntPtr b; byte* p; int m, len; if (Com.Call(s, 41, &b) >= 0) { if (Com.Call(b, 3, &p, &m, &len) >= 0) { int a = Math.Abs(st); for (int y = 0; y < h; y++) { int sy = y * oh / h; byte* row = p + (long)(st < 0 ? oh - 1 - sy : sy) * a; byte* row2 = p + (long)(st < 0 ? Math.Max(0, oh - 2 - sy) : Math.Min(oh - 1, sy + 1)) * a; for (int x = 0; x < w; x++) { int sx = x * ow / w * 4, s2 = Math.Min(ow - 1, x * ow / w + 1) * 4; g[y * w + x] = (byte)((row[sx + 1] * 2 + row[sx] + row[sx + 2] + row[s2 + 1] * 2 + row[s2] + row[s2 + 2] + row2[sx + 1] * 2 + row2[sx] + row2[sx + 2] + row2[s2 + 1] * 2 + row2[s2] + row2[s2 + 2]) >> 4); } } Com.Call(b, 4); } Com.Release(ref b); }
                Com.Release(ref s); time = ts / 1e7; return true;
            }
            return false;
        }
        public void Dispose() { Com.Release(ref r); }
    }

    /// <summary>Acha sozinho a cor do fundo e regula a tolerância pelo que há nas bordas da imagem.</summary>
    public static class AutoKey
    {
        public static bool Analyze(byte[] bgra, int w, int h, Clip c)
        {
            double[] cnt = new double[36]; double[][] sum = new double[36][]; for (int i = 0; i < 36; i++) sum[i] = new double[3]; int bx = Math.Max(2, w / 9), by = Math.Max(2, h / 9), total = 0;
            for (int y = 0; y < h; y += 2) for (int x = 0; x < w; x += 2)
                {
                    if (x >= bx && x < w - bx && y >= by) continue; int i = (y * w + x) * 4; double b = bgra[i] / 255.0, g = bgra[i + 1] / 255.0, r = bgra[i + 2] / 255.0, mx = Math.Max(r, Math.Max(g, b)), mn = Math.Min(r, Math.Min(g, b)); total++;
                    if (mx < 0.15 || (mx - mn) / mx < 0.3) continue; double d = mx - mn, hu = mx == r ? ((g - b) / d + 6) % 6 : mx == g ? (b - r) / d + 2 : (r - g) / d + 4; int k = (int)(hu * 6) % 36; cnt[k]++; sum[k][0] += r; sum[k][1] += g; sum[k][2] += b;
                }
            int best = -1; double bv = 0; for (int i = 0; i < 36; i++) { double v = cnt[i] + cnt[(i + 1) % 36] + cnt[(i + 35) % 36]; if (v > bv) { bv = v; best = i; } } if (best < 0 || bv < total * 0.2) return false;
            double R = 0, Gg = 0, B = 0; for (int j = -1; j <= 1; j++) { double[] s = sum[(best + j + 36) % 36]; R += s[0]; Gg += s[1]; B += s[2]; } R /= bv; Gg /= bv; B /= bv; double ku = U(R, Gg, B), kv = V(R, Gg, B); List<double> ds = new List<double>();
            for (int y = 0; y < h; y += 2) for (int x = 0; x < w; x += 2) { if (x >= bx && x < w - bx && y >= by) continue; int i = (y * w + x) * 4; double b = bgra[i] / 255.0, g = bgra[i + 1] / 255.0, r = bgra[i + 2] / 255.0; double e = Math.Sqrt(Math.Pow(U(r, g, b) - ku, 2) + Math.Pow(V(r, g, b) - kv, 2)); if (e < 0.25) ds.Add(e); }
            ds.Sort(); double p = ds.Count == 0 ? 0.08 : ds[(int)(ds.Count * 0.97)]; double sat = Math.Sqrt(ku * ku + kv * kv);
            c.ChromaTol = Math.Max(0.05, Math.Min(sat * 0.62, p * 1.25 + 0.02)); c.ChromaSoft = Math.Max(0.04, Math.Min(0.14, sat * 0.28)); c.ChromaSpill = 1; c.ChromaEdge = 0.25; c.ChromaColor = "#" + X(R) + X(Gg) + X(B); return true;
        }
        static string X(double v) { return ((int)Math.Round(Math.Max(0, Math.Min(1, v)) * 255)).ToString("X2"); }
        static double U(double r, double g, double b) { return -0.1146 * r - 0.3854 * g + 0.5 * b; }
        static double V(double r, double g, double b) { return 0.5 * r - 0.4542 * g - 0.0458 * b; }
    }

    /// <summary>Proxy: cópia leve em 540p só para editar. A exportação sempre usa o arquivo original.</summary>
    public static class Proxy
    {
        public static string Dir = Path.Combine(Log.Dir, "Proxies"); static readonly Dictionary<string, string> ready = new Dictionary<string, string>(); static readonly Dictionary<string, float> busy = new Dictionary<string, float>(); static readonly BackgroundQueue queue = new BackgroundQueue(); public static event Action<string> Changed; public static volatile bool Enabled = true, Hardware = true;
        public static string Use(string path, int limit) { if (!Enabled || limit == 0) return path; string p; lock (ready) return ready.TryGetValue(path, out p) ? p : path; }
        public static bool Has(string path) { lock (ready) return ready.ContainsKey(path); }
        public static float Progress(string path) { float f; lock (ready) return busy.TryGetValue(path, out f) ? f : -1; }
        static string Name(string path, string kind) { FileInfo f = new FileInfo(path); using (MD5 m = MD5.Create()) { byte[] h = m.ComputeHash(Encoding.UTF8.GetBytes(path.ToLowerInvariant() + f.Length + f.LastWriteTimeUtc.Ticks + kind)); return Path.Combine(Dir, BitConverter.ToString(h).Replace("-", "") + ".mp4"); } }
        /// <summary>Vale a pena? Acima de Full HD ou de 60 quadros a prévia pesa em PC simples.</summary>
        public static bool Worth(MediaItem m) { return m.Kind == MediaKind.Video && m.Dur > 1 && (long)m.W * m.H > 1920L * 1200; }
        static void Raise(string p) { Action<string> a = Changed; if (a != null) a(p); }
        static readonly HashSet<string> dropped = new HashSet<string>(); static bool Dropped(string p) { lock (ready) return dropped.Contains(p); }
        /// <summary>Outro projeto foi aberto: para de preparar o que ele não usa.</summary>
        public static void Keep(IEnumerable<string> use) { HashSet<string> u = new HashSet<string>(use); lock (ready) foreach (string p in busy.Keys) if (!u.Contains(p)) dropped.Add(p); }
        public static void Make(MediaItem m)
        {
            string kind = (m.Rot != 0 ? "girado" : "") + (MediaFile.Ten(m.Path) ? "dez" : ""), outp = Name(m.Path, kind); lock (ready) { dropped.Remove(m.Path); if (ready.ContainsKey(m.Path) || busy.ContainsKey(m.Path)) return; if (kind != "") try { File.Delete(Name(m.Path, "")); /* até a 0.10 ela saía virada ou com a cor lavada */ } catch (IOException) { } if (File.Exists(outp)) { ready[m.Path] = outp; Raise(m.Path); return; } busy[m.Path] = 0; }
            queue.Add(delegate
            {
                string tmp = outp + ".tmp.mp4";
                try
                {
                    if (Dropped(m.Path)) return; Directory.CreateDirectory(Dir);
                    double k = 540.0 / Math.Min(m.W, m.H); int w = (int)(m.W * k / 2) * 2, h = (int)(m.H * k / 2) * 2; double fps = m.Fps > 1 ? Math.Min(60, m.Fps) : 30; int n, d; Encoder.Rate(fps, out n, out d);
                    using (Gpu g = new Gpu(IntPtr.Zero, Hardware)) using (VideoReader r = new VideoReader(m.Path, g, Hardware, 540))
                    using (Encoder e = new Encoder(tmp, new Encoder.Options { Video = G.H264, W = w, H = h, Fps = fps, Bitrate = 6000000, Gop = 15, Hardware = Hardware && MF.HardwareEncoder(G.H264) != null }, g))
                    {
                        e.Patient = true; long total = (long)(m.Dur * n / d); float[] c = new float[96]; c[0] = 2; c[3] = -2; c[10] = c[11] = 1; c[14] = 1;
                        for (long i = 0; i < total; i++) { double t = (double)i * d / n; Tex s = r.Frame(t, null); if (s == null) break; c[12] = r.Rot; c[30] = s.W; c[31] = s.H; c[51] = (float)w / h; c[56] = w; c[57] = h; Tex o = e.NextTarget(); g.Target(o); g.Draw("Main", c, s, null, Blend.None); e.Submit((long)(t * 1e7)); if (i % 30 == 0) { if (Dropped(m.Path)) return; lock (ready) busy[m.Path] = (float)i / total; Raise(m.Path); } }
                        e.Finish();
                    }
                    if (File.Exists(outp)) File.Delete(outp); File.Move(tmp, outp); lock (ready) ready[m.Path] = outp;
                }
                finally { lock (ready) busy.Remove(m.Path); try { if (File.Exists(tmp)) File.Delete(tmp); } catch (IOException) { } Raise(m.Path); }
            });
        }
        public static void Clear() { lock (ready) ready.Clear(); try { if (Directory.Exists(Dir)) foreach (string f in Directory.GetFiles(Dir)) try { File.Delete(f); } catch (IOException) { } } catch (IOException) { } }
    }
}

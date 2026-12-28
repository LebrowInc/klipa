// Gravação de tela. A placa de vídeo codifica direto em pedaços curtos no disco; os antigos são apagados.
// "Salvar os últimos minutos" só junta os pedaços prontos, sem recodificar: é rápido e não pesa no jogo.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

namespace Klipa
{
    public sealed class MonitorItem { public int Adapter, Output; public string Name; public int W, H; public override string ToString() { return Name; } }

    /// <summary>Copia a imagem do monitor pela Desktop Duplication, com o ponteiro do mouse.</summary>
    public sealed unsafe class ScreenGrabber : IDisposable
    {
        public Gpu Gpu; public int W, H; public Tex Desk; IntPtr output, dup; readonly bool cursor; Tex ptr; int px, py; bool pvis, inverted; long retry; public int Rot; WindowGrab win;
        static IntPtr Factory() { Guid g = new Guid("770aae78-f26f-4dba-a829-253c83d1b387"); IntPtr f; Com.Check(Native.CreateDXGIFactory1(ref g, out f), "DXGI"); return f; }
        public static List<MonitorItem> Monitors()
        {
            var r = new List<MonitorItem>(); IntPtr f = Factory();
            for (int a = 0; ; a++)
            {
                IntPtr ad; if (Com.Call(f, 12, Com.N(a), &ad) < 0) break;
                for (int o = 0; ; o++) { IntPtr ou; if (Com.Call(ad, 7, Com.N(o), &ou) < 0) break; byte* d = stackalloc byte[128]; Com.Call(ou, 7, d); RECT* rc = (RECT*)(d + 64); int w = rc->R - rc->L, h = rc->B - rc->T; r.Add(new MonitorItem { Adapter = a, Output = o, W = w, H = h, Name = "Monitor " + (r.Count + 1) + "  " + w + "×" + h + (rc->L == 0 && rc->T == 0 ? "  (principal)" : "") }); Com.Release(ref ou); }
                Com.Release(ref ad);
            }
            Com.Release(ref f); return r;
        }
        /// <summary>Acha a placa e a saída de um monitor do Windows.</summary>
        public static bool Find(IntPtr monitor, out int adapter, out int outp)
        {
            adapter = outp = 0; bool ok = false; IntPtr f = Factory(); for (int a = 0; !ok; a++) { IntPtr ad; if (Com.Call(f, 12, Com.N(a), &ad) < 0) break; for (int o = 0; !ok; o++) { IntPtr ou; if (Com.Call(ad, 7, Com.N(o), &ou) < 0) break; byte* d = stackalloc byte[128]; Com.Call(ou, 7, d); if (*(IntPtr*)(d + 88) == monitor) { adapter = a; outp = o; ok = true; } Com.Release(ref ou); } Com.Release(ref ad); } Com.Release(ref f); return ok;
        }
        /// <summary>Quando ligado, grava tela escura no lugar da imagem.</summary>
        public bool Blank; /// <summary>Canto do desenho do ponteiro, nesta tela. Nulo até o Windows contar onde ele está.</summary>
        public POINT? Mouse;
        /// <param name="stop">desistir de esperar pela tela</param><param name="window">só esta janela, em vez da tela toda</param>
        public ScreenGrabber(int adapter, int outp, bool showCursor, Func<bool> stop = null, IntPtr window = default(IntPtr))
        {
            cursor = showCursor; IntPtr f = Factory(), ad = IntPtr.Zero, o = IntPtr.Zero;
            try
            {
                Com.Check(Com.Call(f, 12, Com.N(adapter), &ad), "Placa"); if (Com.Call(ad, 7, Com.N(outp), &o) < 0) Com.Check(Com.Call(ad, 7, Com.N(0), &o), "Monitor"); output = Com.Query(o, "00cddea8-939b-4b83-a340-a685226666cc"); if (output == IntPtr.Zero) throw new Exception("Este Windows não permite capturar a tela.");
                Gpu = new Gpu(ad, true); if (!Gpu.Hardware) throw new Exception("A gravação de tela precisa de uma placa de vídeo ativa."); if (window != IntPtr.Zero) { win = new WindowGrab(window, Gpu, showCursor); W = win.W; H = win.H; return; }
                // o Windows só deixa uma captura por tela, e recusa enquanto o jogo troca de resolução: a anterior pode estar terminando de fechar
                for (int n = 0; ; n++) try { Open(); break; } catch (HResultException e) { if (n >= 100 || stop != null && stop() || Array.IndexOf(busy, (uint)e.Code) < 0) throw; Thread.Sleep(100); }
            }
            finally { Com.Release(ref o); Com.Release(ref ad); Com.Release(ref f); }
        }
        static readonly uint[] busy = { 0x80070057, 0x80070005, 0x887A0022, 0x887A0026, 0x887A0004 };
        /// <summary>Devolve a tela ao Windows na hora, para a próxima gravação poder começar.</summary>
        public void Free() { Com.Release(ref dup); if (win != null) win.Dispose(); win = null; retry = long.MaxValue; }
        void Open()
        {
            IntPtr d; Com.Check(Com.Call(output, 22, (void*)Gpu.Device, &d), "Captura da tela"); dup = d; int* q = stackalloc int[9]; Com.Call(dup, 7, q); Rot = Math.Max(0, q[7] - 1);
            int w = q[0], h = q[1]; if (W == 0) { W = w; H = h; }
        }
        /// <summary>Atualiza Desk com o que mudou. Não espera.</summary>
        public void Grab()
        {
            if (win != null) { win.Grab(Gpu, ref Desk); return; } if (dup == IntPtr.Zero) { if (Environment.TickCount - retry < 250) return; retry = Environment.TickCount; try { Open(); } catch (HResultException) { return; } }
            byte* fi = stackalloc byte[48]; IntPtr res; int hr = Com.Call(dup, 8, Com.N(0), fi, &res);
            if (hr == unchecked((int)0x887A0027)) return; // nada mudou
            if (hr < 0) { Com.Release(ref dup); retry = Environment.TickCount; return; }
            long mouse = *(long*)(fi + 8), present = *(long*)fi; if (mouse != 0) { px = *(int*)(fi + 28); py = *(int*)(fi + 32); pvis = *(int*)(fi + 36) != 0; if (pvis) Mouse = new POINT { X = px, Y = py }; int ss = *(int*)(fi + 44); if (ss > 0 && cursor) Shape(ss); }
            if (present != 0 || Desk == null)
            {
                IntPtr t = Com.Query(res, "6f15aaf2-d208-4e89-9ab4-489535d34f9c"); TexDesc d = Gpu.Describe(t); if (d.Format == Gpu.BGRA) { Gpu.Ensure(ref Desk, (int)d.W, (int)d.H, Gpu.BGRA, false); Gpu.CopyFrom(t, 0, Desk); } Com.Release(ref t);
            }
            Com.Release(ref res); Com.Call(dup, 14);
        }
        void Shape(int size)
        {
            byte[] b = new byte[size]; int req; int* si = stackalloc int[6]; fixed (byte* p = b) if (Com.Call(dup, 11, Com.N(size), p, &req, si) < 0) return;
            int type = si[0], w = si[1], h = si[2], pitch = si[3]; if (type == 1) h /= 2; if (w <= 0 || h <= 0) return; byte[] o = new byte[w * h * 4]; inverted = false;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                {
                    int i = (y * w + x) * 4;
                    if (type == 1) { int bit = 0x80 >> (x & 7); bool an = (b[y * pitch + x / 8] & bit) != 0, xo = (b[(y + h) * pitch + x / 8] & bit) != 0; if (!an) { o[i] = o[i + 1] = o[i + 2] = (byte)(xo ? 255 : 0); o[i + 3] = 255; } else if (xo) { o[i] = o[i + 1] = o[i + 2] = 200; o[i + 3] = 255; } }
                    else { int s = y * pitch + x * 4; int a = type == 4 ? (b[s + 3] == 0 ? 255 : (b[s] | b[s + 1] | b[s + 2]) != 0 ? 255 : 0) : b[s + 3]; o[i] = (byte)(b[s] * a / 255); o[i + 1] = (byte)(b[s + 1] * a / 255); o[i + 2] = (byte)(b[s + 2] * a / 255); o[i + 3] = (byte)a; }
                }
            Gpu.Ensure(ref ptr, w, h, Gpu.BGRA, false); fixed (byte* p = o) Gpu.Upload(ptr, (IntPtr)p, w * 4);
        }
        /// <summary>Desenha a tela (e o ponteiro) no destino, encaixando com barras se a proporção mudar.</summary>
        public void Draw(Tex dst)
        {
            Gpu.Target(dst); Gpu.Clear(dst, 0, 0, 0, 1); if (Desk == null || Blank) return; int dw = Rot % 2 == 1 ? Desk.H : Desk.W, dh = Rot % 2 == 1 ? Desk.W : Desk.H;
            double k = Math.Min((double)dst.W / dw, (double)dst.H / dh), w = dw * k / dst.W, h = dh * k / dst.H; float[] c = new float[Gpu.ConstCount]; c[0] = (float)(2 * w); c[3] = (float)(-2 * h); c[10] = c[11] = 1; c[13] = 1;
            if (Rot != 0) { c[12] = Rot; c[13] = 0; c[14] = 1; c[30] = Desk.W; c[31] = Desk.H; c[51] = (float)dw / dh; c[56] = dst.W; c[57] = dst.H; Gpu.Draw("Main", c, Desk, null, Blend.None); } else Gpu.Draw("Copy", c, Desk, null, Blend.None);
            if (!cursor || !pvis || ptr == null) return; double pw = ptr.W / (double)dw * w, ph = ptr.H / (double)dh * h; Array.Clear(c, 0, c.Length); c[0] = (float)(2 * pw); c[3] = (float)(-2 * ph); c[4] = (float)(-w + 2 * w * (px + ptr.W * 0.5) / dw); c[5] = (float)(h - 2 * h * (py + ptr.H * 0.5) / dh); c[10] = c[11] = 1; c[12] = 1; c[13] = 1; Gpu.Draw("Copy", c, ptr, null, Blend.Normal);
        }
        public void Dispose() { Free(); Com.Release(ref output); if (Desk != null) Desk.Dispose(); if (ptr != null) ptr.Dispose(); if (Gpu != null) Gpu.Dispose(); }
    }

    /// <summary>Compressão de som sem perda, na mesma ideia do FLAC: prevê cada amostra pelas anteriores e guarda só o erro, em poucos bits.</summary>
    public static class Aperto
    {
        const int Block = 4096, Esc = 24;
        sealed class Bits
        {
            public byte[] B; public int At; ulong acc; int n; public Bits(byte[] b, int at) { B = b; At = at; }
            public void Put(uint v, int c) { while (c > 0) { int k = Math.Min(c, 24); acc = acc << k | (v >> (c - k) & (1u << k) - 1); n += k; c -= k; while (n >= 8) { if (At == B.Length) Array.Resize(ref B, B.Length * 2); B[At++] = (byte)(acc >> (n - 8)); n -= 8; } } }
            public void End() { if (n > 0) Put(0, 8 - n); }
            public uint Get(int c) { uint v = 0; while (c > 0) { if (n == 0) { acc = At < B.Length ? B[At++] : (byte)0; n = 8; } int k = Math.Min(c, n); v = v << k | (uint)(acc >> (n - k) & (1u << k) - 1); n -= k; c -= k; } return v; }
        }
        static int Guess(int[] s, int i, int order) { return order == 0 ? 0 : order == 1 ? s[i - 1] : 2 * s[i - 1] - s[i - 2]; }
        /// <summary>Melhor previsão do bloco e quanto erro sobra com ela.</summary>
        static long Cost(int[] s, int n, out int order) { long[] c = new long[3]; for (int i = 2; i < n; i++) for (int o = 0; o < 3; o++) c[o] += Math.Abs((long)s[i] - Guess(s, i, o)); order = c[0] <= c[1] && c[0] <= c[2] ? 0 : c[1] <= c[2] ? 1 : 2; return c[order]; }
        static void Write(Bits b, int[] s, int n)
        {
            int o; long c = Cost(s, n, out o); bool flat = true; for (int i = 0; i < n && flat; i++) flat = s[i] == 0; if (flat) { b.Put(3, 2); return; } int k = 0; long mean = c * 2 / n; while (mean > 1 && k < 20) { mean >>= 1; k++; } b.Put((uint)o, 2); b.Put((uint)k, 5);
            for (int i = 0; i < n; i++) { int e = s[i] - (i < 2 ? 0 : Guess(s, i, o)); uint u = (uint)(e << 1 ^ e >> 31), q = u >> k; if (q < Esc) { b.Put((1u << (int)q) - 1 << 1, (int)q + 1); b.Put(u & (1u << k) - 1, k); } else { b.Put((1u << Esc) - 1, Esc); b.Put(u, 32); } }
        }
        static void Read(Bits b, int[] s, int n)
        {
            int o = (int)b.Get(2); if (o == 3) { Array.Clear(s, 0, n); return; } int k = (int)b.Get(5); for (int i = 0; i < n; i++) { uint q = 0; while (q < Esc && b.Get(1) == 1) q++; uint u = q < Esc ? q << k | b.Get(k) : b.Get(32); s[i] = (int)(u >> 1) ^ -(int)(u & 1); if (i >= 2) s[i] += Guess(s, i, o); }
        }
        /// <summary>Recebe som estéreo de 16 bits.</summary>
        public static byte[] Pack(byte[] raw)
        {
            int all = raw.Length / 4; Bits b = new Bits(new byte[raw.Length / 2 + 64], 4); Buffer.BlockCopy(BitConverter.GetBytes(all), 0, b.B, 0, 4); int[] l = new int[Block], r = new int[Block], m = new int[Block], d = new int[Block];
            for (int at = 0; at < all; at += Block)
            { // microfone costuma ter os dois lados iguais: guardar a diferença zera um deles
                int n = Math.Min(Block, all - at), o; for (int i = 0; i < n; i++) { int p = (at + i) * 4; l[i] = (short)(raw[p] | raw[p + 1] << 8); r[i] = (short)(raw[p + 2] | raw[p + 3] << 8); d[i] = l[i] - r[i]; m[i] = r[i] + (d[i] >> 1); } bool side = Cost(m, n, out o) + Cost(d, n, out o) < Cost(l, n, out o) + Cost(r, n, out o); b.Put(side ? 1u : 0, 1); Write(b, side ? m : l, n); Write(b, side ? d : r, n);
            }
            b.End(); Array.Resize(ref b.B, b.At); return b.B;
        }
        public static byte[] Unpack(byte[] z)
        {
            int all = BitConverter.ToInt32(z, 0); byte[] raw = new byte[all * 4]; Bits b = new Bits(z, 4); int[] x = new int[Block], y = new int[Block];
            for (int at = 0; at < all; at += Block) { int n = Math.Min(Block, all - at); bool side = b.Get(1) == 1; Read(b, x, n); Read(b, y, n); for (int i = 0; i < n; i++) { int p = (at + i) * 4, r = side ? x[i] - (y[i] >> 1) : y[i], l = side ? r + y[i] : x[i]; raw[p] = (byte)l; raw[p + 1] = (byte)(l >> 8); raw[p + 2] = (byte)r; raw[p + 3] = (byte)(r >> 8); } }
            return raw;
        }
    }

    /// <summary>Som contínuo em pedaços de 10 s, endereçado pelo relógio da gravação.</summary>
    sealed class PcmStore : IDisposable
    {
        const int Chunk = 48000 * 10; readonly string dir, tag; readonly object gate = new object(); FileStream cur; bool closed; long curId = -1, next = -1, openId = -1; byte[] b = new byte[0], open;
        public PcmStore(string d, string t) { dir = d; tag = t; } string Name(long i) { return Path.Combine(dir, tag + i + ".pcm"); } string Tight(long i) { return Path.Combine(dir, tag + i + ".som"); }
        /// <summary>O pedaço de duas voltas atrás não muda mais: fica comprimido, sem perder nada do som.</summary>
        void Squeeze(long i)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try { byte[] raw; lock (gate) { if (!File.Exists(Name(i))) return; raw = File.ReadAllBytes(Name(i)); } byte[] z = Aperto.Pack(raw); lock (gate) { if (!File.Exists(Name(i))) return; File.WriteAllBytes(Tight(i), z); File.Delete(Name(i)); } }
                catch (Exception e) { if (!(e is DirectoryNotFoundException)) Log.Write("comprimir o som da fita", e); }
            });
        }
        /// <summary>Solta o pedaço aberto para leitura depois de salvar um clipe.</summary>
        public void Forget() { lock (gate) { open = null; openId = -1; } }
        /// <summary>Bytes de som a partir de um ponto do pedaço. Devolve quantos leu.</summary>
        int Read(long id, int from, byte[] r)
        {
            lock (gate)
            {
                if (File.Exists(Name(id))) { if (cur != null) cur.Flush(); int got = 0; using (FileStream f = new FileStream(Name(id), FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) if (from < f.Length) { f.Position = from; int g; while (got < r.Length && (g = f.Read(r, got, r.Length - got)) > 0) got += g; } return got; }
                if (openId != id) { if (!File.Exists(Tight(id))) return 0; open = Aperto.Unpack(File.ReadAllBytes(Tight(id))); openId = id; } int n = Math.Max(0, Math.Min(r.Length, open.Length - from)); Buffer.BlockCopy(open, Math.Min(from, open.Length), r, 0, n); return n;
            }
        }
        public void Write(float[] s, int n, double time)
        {
            lock (gate)
            {
                if (closed) return; long at = (long)(time * 48000); if (next < 0 || Math.Abs(at - next) > 1920) next = at; if (next < 0) return; if (b.Length < n * 4) b = new byte[n * 4]; WavWriter.ToPcm(s, 0, b, n); int off = 0;
                while (off < n) { long id = next / Chunk; if (id != curId) { if (cur != null) cur.Dispose(); cur = new FileStream(Name(id), FileMode.OpenOrCreate, FileAccess.Write, FileShare.ReadWrite); curId = id; if (id >= 2) Squeeze(id - 2); } int p = (int)(next % Chunk), k = Math.Min(n - off, Chunk - p); cur.Position = p * 4L; cur.Write(b, off * 4, k * 4); next += k; off += k; }
            }
        }
        /// <summary>Soma este som em mix (float estéreo). Onde não houve som fica silêncio.</summary>
        public void Mix(long at, float[] mix, int n, float gain)
        {
            int off = 0; while (off < n)
            {
                long id = (at + off) / Chunk; int p = (int)((at + off) % Chunk), k = Math.Min(n - off, Chunk - p);
                if (at + off >= 0) { byte[] r = new byte[k * 4]; int got = Read(id, p * 4, r); for (int i = 0; i < got / 2; i++) mix[off * 2 + i] += (short)(r[i * 2] | r[i * 2 + 1] << 8) / 32768f * gain; }
                off += k;
            }
        }
        public void Prune(double before) { long id = (long)(before * 48000) / Chunk; lock (gate) foreach (string f in Directory.GetFiles(dir, tag + "*").Where(x => x.EndsWith(".pcm") || x.EndsWith(".som"))) { long i; if (long.TryParse(Path.GetFileNameWithoutExtension(f).Substring(tag.Length), out i) && i < id && i != curId) try { File.Delete(f); } catch (IOException) { } } }
        public void Dispose() { lock (gate) { closed = true; if (cur != null) cur.Dispose(); cur = null; curId = -1; } }
    }

    public sealed class RecordOptions
    {
        public IntPtr Window; /* só esta janela */ public string Nome = "Tela"; public IntPtr Monitor; /* se vier, vale no lugar de Adapter e Output */ public bool Frames; public int Adapter, Output, Height, Fps = 60, Quality = 1; public bool Cursor = true, System_ = true, Mic, MicClean; public string MicId; public double SysGain = 1, MicGain = 1.3; /* com o som do PC e o microfone ligados, o clipe leva também cada um na sua faixa */ public bool Split; public double Minutes = 5; public string Buffer, Folder; public bool Hevc; /* nome do jogo: a fita guarda a partida inteira, até este tanto de GB */ public string Match; public double MatchLimit = 20; /* o programa do jogo: com ele, o som dos outros vai numa faixa própria, ou fica de fora */ public int Pid; public bool Others = true;
        public string SysId; /* o driver já caiu gravando em HEVC neste computador */ public static bool SemHevc; static int hevc; /// <summary>A placa grava HEVC e o Windows abre? Se faltar um dos dois, fica no H.264.</summary>
        public static bool CanHevc { get { if (SemHevc) return false; if (hevc == 0) hevc = MF.HardwareEncoder(G.HEVC) != null && MF.Opens(G.HEVC) ? 1 : 2; return hevc == 1; } }
        /// <summary>Bits por segundo no movimento. Medido com CS2: HEVC a 80% empata com o H.264 em qualidade.</summary>
        public static int Rate(int w, int h, int fps, int q, bool hevc) { double bpp = new[] { 0.05, 0.085, 0.14 }[Math.Max(0, Math.Min(2, q))]; return (int)(Math.Max(3e6, Math.Min(90e6, w * (double)h * Math.Pow(fps / 30.0, 0.8) * 30 * bpp)) * (hevc ? .8 : 1)); }
    }

    public sealed unsafe class Recorder : IDisposable
    {
        sealed class Seg { public string File; public double Start, End, Size; public ManualResetEvent Ready = new ManualResetEvent(false); public bool Bad; }
        readonly RecordOptions o; readonly string dir; readonly Thread th; readonly List<Seg> segs = new List<Seg>(); PcmStore sys, oth, mic; AudioCapture cs, co, cm; /* o jogo pode trocar de processo no meio */ public volatile int Pid; readonly long t0 = Stopwatch.GetTimestamp(); volatile bool quit, cut; readonly ManualResetEvent wasCut = new ManualResetEvent(false);
        public volatile string Error; public volatile bool Running; public double ManualFrom = -1; public int W, H; public volatile int Late; public string EncoderName; int saving; public event Action Changed; public double CpuMs; /* esconde a tela quando a pessoa sai do jogo */ public volatile bool Hidden; readonly List<double> frames = new List<double>(); Tex small; double nextFrame, frameAt; bool asked;
        public string Dir { get { return dir; } } /// <summary>Instantes que têm miniatura na fita.</summary>
        public double[] FrameTimes { get { lock (frames) return frames.ToArray(); } } public static string FrameFile(string dir, double t) { return Path.Combine(dir, "f" + (long)Math.Round(t * 1000) + ".jpg"); }
        /* montar uma partida sem pressa: trabalha metade do tempo */ public static bool Calm; internal static double SegLen = 12; /* os testes encurtam */

        /// <summary>Muda sem recomeçar: quanto tempo guardar e os volumes. Assim a fita que já existe não se perde.</summary>
        public void Tune(double minutes, double sysGain, double micGain, bool split, double limit) { o.MatchLimit = limit; if (split != o.Split || sysGain != o.SysGain || micGain != o.MicGain) Note("som", split ? 1 : 0, sysGain, micGain); o.Split = split; o.Minutes = minutes; o.SysGain = sysGain; o.MicGain = micGain; }
        public Recorder(RecordOptions opt) { o = opt; Pid = o.Pid; dir = Path.Combine(o.Buffer, "sessao-" + Process.GetCurrentProcess().Id + "-" + Guid.NewGuid().ToString("N").Substring(0, 5)); Directory.CreateDirectory(dir); if (o.Match != null) { Started = DateTime.Now; Note("jogo|" + o.Match.Replace('|', ' ')); Note("inicio", Started.Ticks); Note("som", o.Split ? 1 : 0, o.SysGain, o.MicGain); } th = new Thread(Run); th.IsBackground = true; th.Priority = ThreadPriority.AboveNormal; th.Start(); }
        double end = -1; /// <summary>O jogo fechou: nada mais é capturado, mas o que já está na fita ainda pode ser salvo.</summary>
        public bool Frozen { get { return end >= 0; } } public void Freeze() { if (end >= 0) return; end = Now; quit = true; }
        public double Now { get { return end >= 0 ? end : (Stopwatch.GetTimestamp() - t0) / (double)Stopwatch.Frequency; } }
        double FromQpc(long q100) { return q100 / 1e7 - t0 / (double)Stopwatch.Frequency; }
        public double Available { get { lock (segs) return segs.Count == 0 ? 0 : Math.Min(Now - segs[0].Start, o.Minutes * 60); } }
        public float SysLevel { get { return Math.Max(cs == null ? 0 : cs.Level, co == null ? 0 : co.Level); } } public float MicLevel { get { return cm == null ? 0 : cm.Level; } }
        public bool MicFailed { get { return cm != null && cm.Error != null; } }

        // ---------------- momentos ----------------
        readonly List<double> marks = new List<double>(); /// <summary>Os momentos marcados, no relógio da gravação.</summary>
        public double[] Marks { get { lock (marks) return marks.ToArray(); } }
        /// <summary>Guarda o instante de agora. Dois apertos seguidos valem um. Devolve quantos já são.</summary>
        public int Mark() { double t = Now; lock (marks) { if (Running && end < 0 && (marks.Count == 0 || t - marks[marks.Count - 1] > 1.5)) { marks.Add(t); Note("marca", t); } return marks.Count; } }

        /// <summary>Marca um instante que já passou, há tantos segundos. Perto de outra marca, não repete.</summary>
        public bool MarkAgo(double ago) { double t = Now - ago; lock (marks) { if (!Running || end >= 0 || t < 0 || marks.Any(x => Math.Abs(x - t) < 6)) return false; marks.Add(t); marks.Sort(); Note("marca", t); return true; } }

        // ---------------- a partida inteira ----------------
        const string Ficha = "partida.txt"; readonly object noting = new object(); double matchEnd = -1; public DateTime Started; static readonly System.Globalization.CultureInfo Inv = System.Globalization.CultureInfo.InvariantCulture;
        /// <summary>O jogo desta partida; null quando a fita guarda só os últimos minutos.</summary>
        public string Match { get { return o.Match; } } public double MatchFor { get { if (o.Match == null) return 0; lock (segs) return segs.Count == 0 ? 0 : Math.Max(0, (matchEnd >= 0 ? matchEnd : Now) - Math.Max(direct, segs[0].Start)); } } public bool Closed { get { return th == null || !th.IsAlive; } }
        /// <summary>A ficha é escrita pedaço a pedaço, para a partida sobreviver a um desligamento no meio.</summary>
        void Note(string s) { if (o.Match == null && !guarda) return; try { lock (noting) File.AppendAllText(Path.Combine(dir, Ficha), s + "\n", System.Text.Encoding.UTF8); } catch (IOException e) { Log.Write("ficha da partida", e); } }
        volatile bool guarda; double direct = -1; /// <summary>Estes pedaços são de uma gravação direta que não chegou a ser salva.</summary>
        public bool Direta { get { return direct >= 0; } } /// <summary>Tem algo aqui que ainda precisa virar um vídeo.</summary>
        public bool Fica { get { return o.Match != null || guarda; } }
        /// <summary>A gravação direta começou: daqui em diante ela também fica anotada no disco, como as partidas.</summary>
        public void Start() { ManualFrom = Now; if (o.Match != null) return; guarda = true; Started = DateTime.Now; Note("jogo|" + o.Nome.Replace('|', ' ')); Note("inicio", Started.AddSeconds(-ManualFrom).Ticks); Note("som", o.Split ? 1 : 0, o.SysGain, o.MicGain); Note("direto", ManualFrom); List<Seg> l; lock (segs) l = segs.Where(s => s.End > 0 && s.Ready.WaitOne(0)).ToList(); foreach (Seg s in l) Note(s); }
        void Note(string k, params double[] v) { Note(k + "|" + string.Join("|", v.Select(x => x.ToString("R", Inv)))); }
        void Note(Seg s) { try { s.Size = new FileInfo(s.File).Length; } catch (IOException) { return; } if (!s.Bad) Note("v|" + Path.GetFileName(s.File), s.Start, s.End, o.Hevc ? 1 : 0); }
        /// <summary>O jogo fechou: daqui em diante a fita não é mais a partida.</summary>
        public void EndMatch() { if (o.Match == null || matchEnd >= 0) return; matchEnd = Now; Note("fim", matchEnd); }
        /// <summary>Esta fita não precisa mais virar uma partida: some quando fechar.</summary>
        public void NoMatch() { lock (noting) { o.Match = null; try { File.Delete(Path.Combine(dir, Ficha)); } catch (IOException) { } } }
        /// <summary>Abre os pedaços que ficaram no disco, sem gravar nada.</summary>
        public static Recorder Open(string dir) { return new Recorder(dir); }
        Recorder(string d)
        {
            dir = d; o = new RecordOptions { Match = "Jogo" }; opened = true; Started = Directory.GetCreationTime(d); Func<string, double> n = x => double.Parse(x, System.Globalization.NumberStyles.Float, Inv);
            foreach (string l in File.ReadAllLines(Path.Combine(d, Ficha), System.Text.Encoding.UTF8)) try // a última linha pode ter ficado pela metade
                { string[] p = l.Split('|'); if (p[0] == "jogo" && p[1].Trim() != "") o.Match = p[1]; else if (p[0] == "inicio") Started = new DateTime((long)n(p[1])); else if (p[0] == "som") { o.Split = p[1] == "1"; o.SysGain = n(p[2]); o.MicGain = n(p[3]); } else if (p[0] == "direto") direct = n(p[1]); else if (p[0] == "fim") matchEnd = n(p[1]); else if (p[0] == "marca") { marks.Add(n(p[1])); marks.Sort(); } else if (p[0] == "v") { Seg s = new Seg { File = Path.Combine(d, Path.GetFileName(p[1])), Start = n(p[2]), End = n(p[3]) }; o.Hevc = p[4] == "1"; if (File.Exists(s.File) && !segs.Any(x => x.File == s.File)) { s.Size = new FileInfo(s.File).Length; s.Ready.Set(); segs.Add(s); } } }
                catch (Exception e) { if (!(e is FormatException || e is IndexOutOfRangeException || e is OverflowException || e is ArgumentException)) throw; Log.Write("linha da ficha: " + l); }
            segs.Sort((a, b) => a.Start.CompareTo(b.Start)); end = segs.Count > 0 ? segs[segs.Count - 1].End : 0; if (matchEnd < 0 || matchEnd > end) matchEnd = end; if (Directory.GetFiles(d, "s*.*").Length > 0) sys = new PcmStore(d, "s"); if (Directory.GetFiles(d, "o*.*").Length > 0) oth = new PcmStore(d, "o"); if (Directory.GetFiles(d, "m*.*").Length > 0) mic = new PcmStore(d, "m");
        }
        readonly bool opened; /// <summary>Tamanho da imagem, mais o som como fica no arquivo pronto.</summary>
        public double Bytes { get { lock (segs) return segs.Sum(s => s.Size) + MatchFor * (oth != null ? 72000 : 56000); } }
        /// <summary>Se não cabe inteira no disco, saem os pedaços do começo.</summary>
        public void Fit(double room) { while (segs.Count > 1 && Bytes > room) segs.RemoveAt(0); }
        public string SaveMatch(string folder) { if (segs.Count == 0) throw new Exception("A partida não tem nada gravado."); o.Folder = folder; double f = Math.Max(direct, segs[0].Start); return Save(f, matchEnd, Direta ? "Gravação" : "Partida", Started.AddSeconds(f)); }
        /// <summary>Quanto da partida ainda cabe: o começo só sai se ela passar do limite ou se o disco estiver acabando, porque montar o arquivo pede o mesmo tanto de novo.</summary>
        double Room(double now)
        {
            double low = now - o.Minutes * 60 - 2, keep = -1; lock (segs)
            {
                double audio = ((sys != null ? 120000 : 0) + (oth != null ? 120000 : 0) + (mic != null ? 60000 : 0)), size = segs.Sum(s => s.Size + audio * SegLen), free = Partidas.Free(dir), most = o.MatchLimit * 1024 * 1024 * 1024, spare = 8.0 * 1024 * 1024 * 1024, there = o.Folder == null || Partidas.SameDisk(dir, o.Folder) ? double.MaxValue : Partidas.Free(o.Folder); bool same = there == double.MaxValue;
                foreach (Seg s in segs) { if (size <= most && free - spare >= (same ? size : 0) && there - spare >= size || s.End <= 0 || s.End >= low) break; keep = s.End + .01; size -= s.Size + audio * SegLen; free += s.Size; }
            }
            return keep;
        }

        /// <summary>Apaga sobras de sessões que não fecharam direito. As que são partidas ficam, e voltam na lista.</summary>
        public static List<string> CleanOld(string buffer)
        {
            List<string> lost = new List<string>(); try { if (!Directory.Exists(buffer)) return lost; Process my = Process.GetCurrentProcess(); foreach (string d in Directory.GetDirectories(buffer, "sessao-*")) { int pid; string[] p = Path.GetFileName(d).Split('-'); if (p.Length < 3 || !int.TryParse(p[1], out pid)) continue; bool alive = false; try { alive = pid == my.Id ? Directory.GetCreationTime(d) >= my.StartTime : Process.GetProcessById(pid).ProcessName.StartsWith("Klipa", StringComparison.OrdinalIgnoreCase); } catch (ArgumentException) { } if (alive) continue; if (File.Exists(Path.Combine(d, Ficha))) lost.Add(d); else Directory.Delete(d, true); } }
            catch (Exception e) { Log.Write("limpar gravações antigas", e); } return lost;
        }

        // taxa variável: menu e cena parada quase não ocupam espaço, e a ação recebe o que precisa
        /* abrir e fechar o codificador ao mesmo tempo derruba alguns drivers: um de cada vez, em todas as gravações */ static readonly object Placa = new object(); /// <summary>Tem uma gravação em HEVC andando.</summary>
        public static volatile bool EmHevc;
        Encoder NewEncoder(Gpu g, string file) { int r = RecordOptions.Rate(W, H, o.Fps, o.Quality, o.Hevc); Encoder.Options e = new Encoder.Options { Video = o.Hevc ? G.HEVC : G.H264, W = W, H = H, Fps = o.Fps, Bitrate = r, Rate = 1, MaxBitrate = (int)Math.Min(120e6, r * 1.6), Gop = o.Fps, Hardware = true, Realtime = true }; EmHevc = o.Hevc; lock (Placa) return new Encoder(file, e, g); }

        static void Preto(Encoder e, Gpu g) { Tex t = e.NextTarget(); g.Target(t); g.Clear(t, 0, 0, 0, 1); e.Submit(0); }
        void Run()
        {
            Com.InitThread(); Native.timeBeginPeriod(1); if (o.Monitor != IntPtr.Zero) { int a_, b_; if (ScreenGrabber.Find(o.Monitor, out a_, out b_)) { o.Adapter = a_; o.Output = b_; } } ScreenGrabber sg = null; Encoder cur = null, nextEnc = null; Seg seg = null, nextSeg = null; Task_ prep = null; int n = 0;
            try
            {
                sg = new ScreenGrabber(o.Adapter, o.Output, o.Cursor, () => quit, o.Window); int dw = sg.W, dh = sg.H; if (sg.Rot % 2 == 1 && dw > dh) { int x = dw; dw = dh; dh = x; } double k = o.Height > 0 && Math.Min(dw, dh) > o.Height ? (double)o.Height / Math.Min(dw, dh) : 1; if (!o.Hevc) k = Math.Min(k, 4096.0 / Math.Max(dw, dh)); if (o.Window != IntPtr.Zero) k = Math.Max(k, 256.0 / Math.Min(dw, dh)); /* os codificadores recusam imagem pequena demais */ W = (int)(dw * k / 2) * 2; H = (int)(dh * k / 2) * 2;
                if (o.Frames) small = sg.Gpu.Create(256, 144, Gpu.BGRA, true, false);
                EncoderName = MF.HardwareEncoder(o.Hevc ? G.HEVC : G.H264); if (EncoderName == null) throw new Exception("Esta placa de vídeo não tem gravação por hardware. Sem isso a gravação contínua pesaria demais.");
                if (Ensaio) { sys = new PcmStore(dir, "s"); if (o.Pid != 0) oth = new PcmStore(dir, "o"); mic = new PcmStore(dir, "m"); double done = -1; PcmStore s1 = sys, m1 = mic, o1 = oth; fake = new Timer(delegate { lock (s1) { double now = Now; if (done < 0) done = now; int many = (int)((now - done) * 48000); if (many < 480) return; float[] a = new float[many * 2], b = new float[many * 2], c = new float[many * 2]; for (int i = 0; i < many; i++) { double t = done + i / 48000.0; a[i * 2] = a[i * 2 + 1] = (float)(0.3 * Math.Sin(2 * Math.PI * 440 * t)); b[i * 2] = b[i * 2 + 1] = (float)(0.3 * Math.Sin(2 * Math.PI * 1200 * t)); c[i * 2] = c[i * 2 + 1] = (float)(0.2 * Math.Sin(2 * Math.PI * 2500 * t)); } try { s1.Write(a, many, done); m1.Write(b, many, done); if (o1 != null) o1.Write(c, many, done); } catch (IOException) { } done += many / 48000.0; } }, null, 0, 50); }
                else if (o.System_ && o.Pid != 0 && o.SysId == null && SomDe.Works)
                { // o jogo de um lado, o resto do PC do outro: chamada, música e navegador não se misturam com ele
                    sys = new PcmStore(dir, "s"); cs = new AudioCapture(() => Pid, false, (d, c, q) => sys.Write(d, c, FromQpc(q))); if (o.Others) { oth = new PcmStore(dir, "o"); co = new AudioCapture(() => Pid, true, (d, c, q) => oth.Write(d, c, FromQpc(q))); }
                }
                else if (o.System_) { sys = new PcmStore(dir, "s"); cs = new AudioCapture(true, o.SysId, (d, c, q) => sys.Write(d, c, FromQpc(q))); }
                if (o.Mic && !Ensaio) { mic = new PcmStore(dir, "m"); MicLimpo lp = o.MicClean ? new MicLimpo() : null; cm = new AudioCapture(false, o.MicId, (d, c, q) => { double at = FromQpc(q); if (lp != null) at = lp.Passar(d, c, at); mic.Write(d, c, at); }); }
                seg = new Seg { File = Path.Combine(dir, "v" + n++ + ".mp4") }; try { cur = NewEncoder(sg.Gpu, seg.File); } catch (Exception e) { if (!o.Hevc || Math.Max(W, H) > 4096) throw; Log.Write("HEVC não abriu, gravando em H.264", e); o.Hevc = false; cur = NewEncoder(sg.Gpu, seg.File); } seg.Start = Now; lock (segs) segs.Add(seg); Running = true; Raise();
                double frame = 1.0 / o.Fps; long idx = 0; double lastPrune = 0; Stopwatch sw = new Stopwatch();
                while (!quit)
                {
                    double due = seg.Start + idx * frame, now = Now; if (now < due) { int ms = (int)((due - now) * 1000); Thread.Sleep(Math.Max(ms, 1)); continue; }
                    if (now - due > frame * 3) { long skip = (long)((now - due) / frame); Late += (int)skip; idx += skip; }
                    sw.Restart(); sg.Blank = Hidden || Ensaio; sg.Grab(); Tex t = cur.NextTarget(); sg.Draw(t); cur.Submit((long)(idx * frame * 1e7)); idx++; CpuMs = CpuMs * 0.95 + sw.Elapsed.TotalMilliseconds * 0.05; double len = idx * frame;
                    // o próximo arquivo é aberto antes da hora, fora desta thread, para não perder quadros
                    if (prep == null && (len > SegLen - 4 || cut)) { nextSeg = new Seg { File = Path.Combine(dir, "v" + n++ + ".mp4") }; string f = nextSeg.File; prep = new Task_(delegate { nextEnc = NewEncoder(sg.Gpu, f); }); }
                    if (prep != null && prep.Done && (len >= SegLen || cut))
                    {
                        if (prep.Error != null) throw prep.Error; Encoder old = cur; Seg os = seg; os.End = os.Start + len; cur = nextEnc; seg = nextSeg; seg.Start = os.End; idx = 0; nextEnc = null; nextSeg = null; prep = null; lock (segs) segs.Add(seg); if (cut) { cut = false; wasCut.Set(); } Close(old, os);
                    }
                    if (small != null) Frame(sg, now); if (Olhar != null) Peek(sg, now);
                    if (now - lastPrune > 5) { lastPrune = now; Prune(now); }
                }
            }
            catch (Exception e) { Log.Write("gravação", e); Error = e.Message; }
            Running = false; if (sg != null) sg.Free();
            if (cur != null && seg != null) { seg.End = Now; lock (Placa) { try { if (cur.Empty && sg != null) Preto(cur, sg.Gpu); cur.Finish(); } catch (Exception e) { seg.Bad = true; Log.Write("fechar pedaço", e); } cur.Dispose(); } Note(seg); seg.Ready.Set(); }
            bool solta = prep == null; if (prep != null) { prep.Wait(); solta = prep.Done; Encoder e = nextEnc; if (e != null) lock (Placa) { /* aberto e nunca usado: recebe um quadro preto, porque fechar vazio confunde o driver */ try { Preto(e, sg.Gpu); e.Finish(); } catch (Exception x) { Log.Write("fechar o pedaço de reserva", x); } e.Dispose(); try { File.Delete(nextSeg.File); } catch (IOException) { } } } if (cs != null) cs.Dispose(); if (co != null) co.Dispose(); if (cm != null) cm.Dispose(); if (sys != null) sys.Dispose(); if (oth != null) oth.Dispose(); if (mic != null) mic.Dispose(); wasCut.Set();
            for (int i = 0; i < 3000 && Thread.VolatileRead(ref closing) > 0; i++) Thread.Sleep(10); if (!solta || Thread.VolatileRead(ref closing) > 0) Log.Write("a placa não terminou de fechar um pedaço"); /* tirar a placa de baixo dele derrubaria o programa: melhor deixar aberta */ else { if (small != null) small.Dispose(); if (sg != null) sg.Dispose(); } Raise();
        }
        /// <summary>Miniaturas da fita: pede a cópia num quadro e só lê alguns quadros depois, para nunca esperar pela placa.</summary>
        void Frame(ScreenGrabber sg, double now)
        {
            if (!asked) { if (now >= nextFrame && sg.Desk != null && !Hidden && !Ensaio) { sg.Draw(small); sg.Gpu.AskBack(small); asked = true; frameAt = now; } return; }
            if (now - frameAt < 0.05) return; byte[] b = sg.Gpu.TryBack(small); if (b == null) { if (now - frameAt > 2) asked = false; return; }
            asked = false; nextFrame = frameAt + Math.Max(2, o.Minutes * 60 / 140); double t = frameAt;
            ThreadPool.QueueUserWorkItem(delegate { try { Jpeg(b, 256, 144, FrameFile(dir, t)); lock (frames) frames.Add(t); } catch (Exception e) { Log.Write("miniatura", e); } });
        }
        /// <summary>Se alguém pedir, recebe quatro vezes por segundo o pedaço da tela onde fica o aviso de abate: imagem, largura, altura, escala e instante. Vem de outra linha de execução.</summary>
        public volatile Action<byte[], int, int, double, double> Olhar; double peekAt, nextPeek; bool peeked; int peeking;
        void Peek(ScreenGrabber sg, double now)
        {
            int x, y, w, h; Tex d = sg.Desk; if (d == null || sg.Rot != 0) return; Olho.Lugar(d.W, d.H, out x, out y, out w, out h);
            if (!peeked) { if (now >= nextPeek && !Hidden && Thread.VolatileRead(ref peeking) == 0) { sg.Gpu.AskBox(d, x, y, w, h); peeked = true; peekAt = now; nextPeek = now + .25; } return; }
            if (now - peekAt < .03) return; byte[] b = sg.Gpu.TryBox(); if (b == null) { if (now - peekAt > 2) peeked = false; return; } peeked = false; double t = peekAt, k = d.H / 1080.0; Action<byte[], int, int, double, double> to = Olhar; if (to == null || b.Length != w * h * 4) return;
            Interlocked.Increment(ref peeking); ThreadPool.QueueUserWorkItem(delegate { try { to(b, w, h, k, t); } catch (Exception e) { Log.Write("olhar", e); } finally { Interlocked.Decrement(ref peeking); } });
        }
        static void Jpeg(byte[] b, int w, int h, string file)
        {
            using (var m = new System.Drawing.Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppRgb)) { var l = m.LockBits(new System.Drawing.Rectangle(0, 0, w, h), System.Drawing.Imaging.ImageLockMode.WriteOnly, m.PixelFormat); Marshal.Copy(b, 0, l.Scan0, b.Length); m.UnlockBits(l); m.Save(file, System.Drawing.Imaging.ImageFormat.Jpeg); }
        }
        int closing; void Close(Encoder e, Seg s) { Interlocked.Increment(ref closing); ThreadPool.QueueUserWorkItem(delegate { try { lock (Placa) { try { e.Finish(); } catch (Exception x) { s.Bad = true; Log.Write("fechar pedaço", x); } e.Dispose(); } Note(s); } finally { s.Ready.Set(); Interlocked.Decrement(ref closing); } }); }
        sealed class Task_ { public volatile bool Done; public Exception Error; readonly ManualResetEvent ev = new ManualResetEvent(false); public Task_(Action a) { ThreadPool.QueueUserWorkItem(delegate { try { a(); } catch (Exception e) { Error = e; } Done = true; ev.Set(); }); } public void Wait() { ev.WaitOne(10000); } }
        void Raise() { Action a = Changed; if (a != null) a(); }

        void Prune(double now)
        {
            if (Thread.VolatileRead(ref saving) > 0) return; double tape = now - o.Minutes * 60 - 2, keep = o.Match != null ? Room(now) : tape; if (ManualFrom >= 0) { keep = Math.Min(keep, ManualFrom - 2); tape = Math.Min(tape, ManualFrom - 2); }
            lock (segs) while (segs.Count > 1 && segs[0].End > 0 && segs[0].End < keep && segs[0].Ready.WaitOne(0)) { try { File.Delete(segs[0].File); } catch (IOException) { break; } segs.RemoveAt(0); } lock (frames) while (frames.Count > 0 && frames[0] < tape) { try { File.Delete(FrameFile(dir, frames[0])); } catch (IOException) { } frames.RemoveAt(0); } if (keep <= 5) return; if (sys != null) sys.Prune(keep - 5); if (oth != null) oth.Prune(keep - 5); if (mic != null) mic.Prune(keep - 5);
        }

        /// <summary>Salva os últimos segundos num MP4 e devolve o caminho. Chame fora da thread da janela.</summary>
        public string SaveLast(double seconds) { double now = Now; return Save(Math.Max(0, now - seconds), now, "Clipe"); }
        /// <summary>Salva um pedaço escolhido na fita, no relógio da gravação.</summary>
        public string SaveRange(double from, double to) { return Save(Math.Max(0, from), Math.Min(Now, to), "Clipe"); }
        /// <summary>Pasta onde o próximo clipe entra.</summary>
        public string Folder { set { o.Folder = value; } }
        public string StopManual() { double f = ManualFrom; ManualFrom = -1; if (f < 0) return null; string r = Save(f, Now, "Gravação"); if (guarda) lock (noting) { guarda = false; try { File.Delete(Path.Combine(dir, Ficha)); } catch (IOException) { } } return r; }

        string Save(double from, double to, string label, DateTime? when = null)
        {
            Interlocked.Increment(ref saving);
            try
            {
                if (Running) { wasCut.Reset(); cut = true; wasCut.WaitOne(5000); }
                List<Seg> use; lock (segs) use = segs.Where(s => s.End > 0 && s.End > from && s.Start < to).ToList(); foreach (Seg s in use) s.Ready.WaitOne(10000); use = use.Where(s => !s.Bad && File.Exists(s.File)).ToList(); if (use.Count == 0) throw new Exception("Ainda não há nada gravado para salvar.");
                Directory.CreateDirectory(o.Folder); string name = Path.Combine(o.Folder, label + " " + (when ?? DateTime.Now).ToString("yyyy-MM-dd HH-mm-ss")); string fin = name + ".mp4"; for (int i = 2; File.Exists(fin); i++) fin = name + " (" + i + ").mp4"; string tmp = Path.Combine(o.Folder, "." + Path.GetFileNameWithoutExtension(fin) + ".salvando.mp4");
                try { List<Faixa> l = Lanes(); double zero = Join(use, from, to, tmp, l); if (o.Split && l.Count > 1) try { Trilhas.Mark(tmp, l.Select(x => x.Name).ToArray()); } catch (Exception e) { Log.Write("nomear faixas", e); } try { Marcas.Write(tmp, Marks.Where(x => x < to - .5).Select(x => x - zero)); } catch (Exception e) { Log.Write("momentos do clipe", e); } File.Move(tmp, fin); } finally { try { if (File.Exists(tmp)) File.Delete(tmp); } catch (IOException) { } } return fin;
            }
            finally { if (sys != null) sys.Forget(); if (oth != null) oth.Forget(); if (mic != null) mic.Forget(); Interlocked.Decrement(ref saving); }
        }

        /// <summary>Um som da gravação e como ele entra no clipe.</summary>
        sealed class Faixa { public string Name; public PcmStore Store; public Func<double> Gain; public int Kbps; }
        /* cada uma com a sua taxa: é por ela que o Klipa sabe qual é qual depois */ List<Faixa> Lanes() { return new[] { new Faixa { Name = Trilhas.Jogo, Store = sys, Gain = () => o.SysGain, Kbps = 160 }, new Faixa { Name = Trilhas.Programas, Store = oth, Gain = () => o.SysGain, Kbps = 128 }, new Faixa { Name = Trilhas.Voz, Store = mic, Gain = () => o.MicGain, Kbps = 96 } }.Where(x => x.Store != null).ToList(); }
        /// <summary>Devolve em que instante da gravação o clipe começa.</summary>
        double Join(List<Seg> use, double from, double to, string path, List<Faixa> lanes)
        {
            Com.InitThread(); IntPtr w = IntPtr.Zero; int vs = -1, au = -1; double origin = -1; long aPos = 0; bool sound = lanes.Count > 0, split = o.Split && lanes.Count > 1; int[] own = null; float[] m = new float[4800 * 2]; byte[] pcm = new byte[4800 * 4]; double lastEnd = 0;
            try
            {
                Stopwatch pace = new Stopwatch(); foreach (Seg s in use)
                {
                    if (Calm && pace.IsRunning) Thread.Sleep((int)Math.Min(2000, pace.ElapsedMilliseconds)); pace.Restart(); IntPtr r; int hr = Native.MFCreateSourceReaderFromURL(s.File, IntPtr.Zero, out r); if (hr < 0) { Log.Write("pedaço ilegível " + s.File); continue; } var gop = new List<IntPtr>(); var times = new List<long>();
                    try
                    {
                        IntPtr t; Com.Check(Com.Call(r, 5, Com.N(MediaFile.FirstVideo), null, &t), "Tipo");
                        try
                        {
                            Com.Call(r, 7, Com.N(MediaFile.FirstVideo), null, (void*)t);
                            if (w == IntPtr.Zero)
                            {
                                IntPtr a = MF.Attributes(); MF.Set(a, G.NoThrottle, 1u); hr = Native.MFCreateSinkWriterFromURL(path, IntPtr.Zero, a, out w); Com.Release(ref a); Com.Check(hr, "Criar o clipe"); int id; Com.Check(Com.Call(w, 3, (void*)t, &id), "Vídeo"); vs = id; Com.Check(Com.Call(w, 4, Com.N(vs), (void*)t, null), "Vídeo");
                                if (sound) { IntPtr x = Encoder.AudioOut(G.AAC, 192); hr = Com.Call(w, 3, (void*)x, &id); Com.Release(ref x); Com.Check(hr, "Som"); au = id; x = MF.AudioType(G.PCM, 48000, 2, 16); hr = Com.Call(w, 4, Com.N(au), (void*)x, null); Com.Release(ref x); Com.Check(hr, "Som"); if (split) { own = new int[lanes.Count]; for (int k = 0; k < own.Length; k++) { x = Encoder.AudioOut(G.AAC, lanes[k].Kbps); hr = Com.Call(w, 3, (void*)x, &id); Com.Release(ref x); Com.Check(hr, "Faixas de som"); own[k] = id; x = MF.AudioType(G.PCM, 48000, 2, 16); hr = Com.Call(w, 4, Com.N(id), (void*)x, null); Com.Release(ref x); Com.Check(hr, "Faixas de som"); } } } Com.Check(Com.Call(w, 5), "Começar");
                            }
                        }
                        finally { Com.Release(ref t); }
                        while (true)
                        {
                            uint i, f; long ts; IntPtr sm; if (Com.Call(r, 9, Com.N(MediaFile.FirstVideo), null, &i, &f, &ts, &sm) < 0) break; if (sm == IntPtr.Zero) { if ((f & 3) != 0) break; continue; } double at = s.Start + ts / 1e7; bool key = IsKey(sm, o.Hevc); if (key) MF.Set(sm, G.CleanPoint, 1u);
                            if (origin < 0)
                            { // começa no quadro completo imediatamente anterior ao ponto pedido
                                if (key) { for (int j = 0; j < gop.Count; j++) { IntPtr q = gop[j]; Com.Release(ref q); } gop.Clear(); times.Clear(); } gop.Add(sm); times.Add(ts); if (at < from) continue;
                                origin = s.Start + times[0] / 1e7; for (int j = 0; j < gop.Count; j++) { IntPtr q = gop[j]; WriteV(w, vs, q, s.Start + times[j] / 1e7 - origin); Com.Release(ref q); } gop.Clear(); times.Clear(); continue;
                            }
                            if (at > to + 0.05) { Com.Release(ref sm); break; } WriteV(w, vs, sm, at - origin); lastEnd = at - origin; Com.Release(ref sm); if (sound) while (aPos / 48000.0 < lastEnd) Sound(w, au, own, lanes, origin, ref aPos, m, pcm, 4800);
                        }
                    }
                    finally { foreach (IntPtr g in gop) { IntPtr q = g; Com.Release(ref q); } Com.Release(ref r); }
                }
                if (w == IntPtr.Zero || origin < 0) throw new Exception("Ainda não há nada gravado para salvar."); Com.Check(Com.Call(w, 11), "Fechar o clipe"); return origin;
            }
            finally { Com.Release(ref w); }
        }
        /// <summary>Quadro completo? Olha o tipo das unidades NAL, porque o leitor do Windows não informa isso.</summary>
        internal static bool IsKey(IntPtr s, bool hevc)
        {
            IntPtr b; byte* p; int m, n; bool key = false; if (Com.Call(s, 41, &b) < 0) return false;
            if (Com.Call(b, 3, &p, &m, &n) >= 0)
            {
                bool annexB = n > 4 && p[0] == 0 && p[1] == 0 && (p[2] == 1 || (p[2] == 0 && p[3] == 1)); int i = 0;
                while (i + 5 < n)
                {
                    int h; if (annexB) { if (p[i] != 0 || p[i + 1] != 0 || p[i + 2] != 1) { i++; continue; } h = i + 3; } else h = i + 4;
                    int t = hevc ? p[h] >> 1 & 63 : p[h] & 31; if (hevc ? t >= 16 && t <= 21 : t == 5) { key = true; break; } if (hevc ? t < 16 : t >= 1 && t <= 4) break;
                    if (annexB) i = h; else { long len = (long)p[i] << 24 | (uint)(p[i + 1] << 16 | p[i + 2] << 8 | p[i + 3]); if (len <= 0 || i + 4 + len > n) break; i += 4 + (int)len; }
                }
                Com.Call(b, 4);
            }
            Com.Release(ref b); return key;
        }
        public static int CountKeys(string file)
        {
            IntPtr r, t; int n = 0; Com.Check(Native.MFCreateSourceReaderFromURL(file, IntPtr.Zero, out r), "Abrir"); Com.Call(r, 5, Com.N(MediaFile.FirstVideo), null, &t); bool hevc = MF.GuidOf(t, G.Subtype) != G.H264; Com.Call(r, 7, Com.N(MediaFile.FirstVideo), null, (void*)t); Com.Release(ref t);
            while (true) { uint i, f; long ts; IntPtr s; if (Com.Call(r, 9, Com.N(MediaFile.FirstVideo), null, &i, &f, &ts, &s) < 0) break; if (s != IntPtr.Zero) { if (IsKey(s, hevc)) n++; Com.Release(ref s); } if ((f & 3) != 0) break; } Com.Release(ref r); return n;
        }
        static void WriteV(IntPtr w, int vs, IntPtr s, double t) { Com.Call(s, 36, (void*)(long)Math.Round(Math.Max(0, t) * 1e7)); MF.Delete(s, G.DecodeTime); Com.Check(Com.Call(w, 6, Com.N(vs), (void*)s), "Copiar vídeo"); }
        /// <summary>Só nos testes: um tom no lugar do som do PC e outro no lugar da voz, sem abrir o microfone de ninguém.</summary>
        internal static bool Ensaio; Timer fake; float[] one = new float[0];
        /// <param name="own">uma faixa para cada som, ou null se o clipe leva apenas tudo junto</param>
        void Sound(IntPtr w, int au, int[] own, List<Faixa> lanes, double origin, ref long pos, float[] m, byte[] pcm, int n)
        {
            Array.Clear(m, 0, m.Length); long at = (long)(origin * 48000) + pos, start = pos; if (own == null) foreach (Faixa f in lanes) f.Store.Mix(at, m, n, (float)f.Gain());
            else { if (one.Length < n * 2) one = new float[n * 2]; for (int k = 0; k < own.Length; k++) { Array.Clear(one, 0, one.Length); lanes[k].Store.Mix(at, one, n, (float)lanes[k].Gain()); for (int i = 0; i < n * 2; i++) m[i] += one[i]; Put(w, own[k], one, pcm, start, n); } }
            Put(w, au, m, pcm, start, n); pos += n;
        }
        static void Put(IntPtr w, int au, float[] m, byte[] pcm, long pos, int n)
        {
            for (int i = 0; i < n * 2; i++) m[i] = m[i] > 0.9f || m[i] < -0.9f ? (float)(Math.Sign(m[i]) * (0.9 + 0.1 * Math.Tanh((Math.Abs(m[i]) - 0.9) * 5))) : m[i]; WavWriter.ToPcm(m, 0, pcm, n);
            long a = pos * 10000000L / 48000, e = (pos + n) * 10000000L / 48000; IntPtr s; fixed (byte* b = pcm) s = MF.Sample(b, n * 4, a, e - a); int hr = Com.Call(w, 6, Com.N(au), (void*)s); Com.Release(ref s); Com.Check(hr, "Som do clipe");
        }
        /// <summary>O Windows está desligando ou o programa está saindo: não dá para esperar muito.</summary>
        public bool Pressa; public void Dispose() { if (opened) return; if (fake != null) fake.Dispose(); quit = true; EndMatch(); th.Join(Pressa ? 8000 : 60000); for (int i = 0; i < 3000 && Thread.VolatileRead(ref saving) > 0; i++) Thread.Sleep(10); if (Fica) { if (guarda) Note("fim", Now); return; } /* os pedaços viram a partida depois */ try { if (Directory.Exists(dir)) Directory.Delete(dir, true); } catch (Exception e) { Log.Write("apagar pedaços", e); } }
    }
}

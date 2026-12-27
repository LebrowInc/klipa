// Codificação e exportação. Usa o codificador da placa (NVENC, AMF, Quick Sync) e cai para o do Windows.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Klipa
{
    /// <summary>Grava vídeo e som num arquivo pelo Sink Writer do Windows.</summary>
    public sealed unsafe class Encoder : IDisposable
    {
        IntPtr w; int vs = -1, au = -1; readonly Gpu gpu; readonly int W, H; readonly long dur; readonly bool viaGpu; long audioFrames; byte[] pcm = new byte[0]; bool done;
        sealed class Slot { public Tex Tex; public IntPtr Buf; } readonly List<Slot> pool = new List<Slot>();
        [DllImport("mf.dll")] static extern int MFTranscodeGetAudioOutputAvailableTypes(ref Guid sub, uint flags, IntPtr attrs, out IntPtr col);

        public sealed class Options { public Guid Video; public int W, H, Bitrate, Gop; public double Fps; public bool Hardware, Realtime; /* modo de taxa: 0 constante, 1 variável com teto, 3 qualidade; -1 decide sozinho */ public int Rate = -1, Quality, MaxBitrate; public Guid Audio; public int AudioKbps = 192; }

        public Encoder(string path, Options o, Gpu g)
        {
            MF.Startup(); gpu = g; W = o.W; H = o.H; viaGpu = o.Hardware && g != null && g.Manager != IntPtr.Zero;
            IntPtr a = MF.Attributes(); if (o.Hardware) MF.Set(a, G.HwTransforms, 1u); if (viaGpu) MF.SetObj(a, G.D3DManager, g.Manager); if (o.Realtime) MF.Set(a, G.NoThrottle, 1u);
            int hr = Native.MFCreateSinkWriterFromURL(path, IntPtr.Zero, a, out w); Com.Release(ref a); Com.Check(hr, "Criar o arquivo");
            try
            {
                int id;
                if (o.Video != Guid.Empty)
                {
                    int num, den; Rate(o.Fps, out num, out den); dur = (long)(1e7 * den / num);
                    IntPtr t = MF.MediaType(G.Video, o.Video); MF.Set(t, G.AvgBitrate, (uint)o.Bitrate); Common(t, num, den);
                    MF.Set(t, G.YuvMatrix, 1u); MF.Set(t, G.Primaries, 2u); MF.Set(t, G.Transfer, 5u); MF.Set(t, G.NominalRange, 2u);
                    MF.Set(t, G.Profile, o.Video == G.H264 ? 100u : 1u);
                    hr = Com.Call(w, 3, (void*)t, &id); Com.Release(ref t); Com.Check(hr, "Formato de vídeo"); vs = id;
                    t = MF.MediaType(G.Video, G.ARGB32); Common(t, num, den); MF.Set(t, G.DefaultStride, (uint)(W * 4)); MF.Set(t, G.Independent, 1u);
                    IntPtr p = MF.Attributes(); MF.Set(p, G.GopSize, (uint)Math.Max(1, o.Gop)); MF.Set(p, G.RateControl, o.Rate >= 0 ? (uint)o.Rate : o.Realtime ? 0u : 2u); if (o.Quality > 0) MF.Set(p, G.RateQuality, (uint)o.Quality); if (o.MaxBitrate > 0) MF.Set(p, G.MaxBitrate, (uint)o.MaxBitrate); if (o.Realtime) MF.Set(p, G.BFrames, 0u);
                    hr = Com.Call(w, 4, Com.N(vs), (void*)t, (void*)p);
                    if (hr < 0) hr = Com.Call(w, 4, Com.N(vs), (void*)t, null); Com.Release(ref p); Com.Release(ref t); Com.Check(hr, "Codificador de vídeo");
                }
                if (o.Audio != Guid.Empty)
                {
                    IntPtr t = AudioOut(o.Audio, o.AudioKbps); hr = Com.Call(w, 3, (void*)t, &id); Com.Release(ref t); Com.Check(hr, "Formato de som"); au = id;
                    t = MF.AudioType(G.PCM, 48000, 2, 16); hr = Com.Call(w, 4, Com.N(au), (void*)t, null); Com.Release(ref t); Com.Check(hr, "Codificador de som");
                }
                if (vs >= 0)
                { // GOP pelo ICodecAPI: vários drivers ignoram o atributo comum
                    Guid zero = Guid.Empty, iid = new Guid("901db4c7-31ce-41a2-85dc-8fa0bf41b8da"); IntPtr api; int qh = Com.Call(w, 12, Com.N(vs), &zero, &iid, &api); Diag = "ICodecAPI " + qh.ToString("X8"); if (qh >= 0) { codec = api; Diag += " GOP " + Tune(G.GopSize, (uint)Math.Max(1, o.Gop)).ToString("X8") + " chave " + Tune(G.ForceKey, 1).ToString("X8"); if (o.Realtime) { Tune(G.BFrames, 0); keyEvery = Math.Max(1, o.Gop); } }
                }
                Com.Check(Com.Call(w, 5), "Começar a gravar");
            }
            catch { Com.Release(ref codec); Com.Release(ref w); throw; }
        }
        public string Diag = ""; IntPtr codec; int keyEvery; long sent;
        int Tune(Guid k, uint v) { PropVariant p = new PropVariant(); p.vt = 19; p.i64 = v; return Com.Call(codec, 9, &k, &p); }
        void Common(IntPtr t, int n, int d) { MF.Set2(t, G.FrameSize, W, H); MF.Set2(t, G.FrameRate, n, d); MF.Set2(t, G.PixelAspect, 1, 1); MF.Set(t, G.Interlace, 2u); }
        public static void Rate(double f, out int n, out int d) { double r = Math.Round(f); if (Math.Abs(f - r) < 0.001) { n = (int)r; d = 1; } else { n = (int)Math.Round(f * 1001 / 1000) * 1000; d = 1001; } }

        public static IntPtr AudioOut(Guid sub, int kbps)
        {
            if (sub == G.AAC) { IntPtr t = MF.AudioType(G.AAC, 48000, 2, 16); MF.Set(t, G.BlockAlign, 1u); MF.Set(t, G.AudioBytes, kbps >= 192 ? 24000u : kbps >= 160 ? 20000u : kbps >= 128 ? 16000u : 12000u); return t; }
            Guid s = sub; IntPtr col; Com.Check(MFTranscodeGetAudioOutputAvailableTypes(ref s, 0x3F, IntPtr.Zero, out col), "Codificador de som"); int n; Com.Call(col, 3, &n); IntPtr best = IntPtr.Zero; uint bb = 0;
            for (int i = 0; i < n; i++)
            {
                IntPtr u; if (Com.Call(col, 4, Com.N(i), &u) < 0) continue; IntPtr t = Com.Query(u, "44ae0fa8-ea31-4109-8d2e-4cae4997c555"); Com.Release(ref u);
                uint br = MF.U32(t, G.AudioBytes, 0); if (MF.U32(t, G.SampleRate, 0) == 48000 && MF.U32(t, G.Channels, 0) == 2 && br > bb && br * 8 <= kbps * 1000 + 500) { Com.Release(ref best); best = t; bb = br; } else Com.Release(ref t);
            }
            Com.Release(ref col); if (best == IntPtr.Zero) throw new Exception("O Windows não tem codificador para este som."); return best;
        }

        /// <summary>Textura livre para desenhar o próximo quadro.</summary>
        public Tex NextTarget()
        {
            foreach (Slot s in pool) { Marshal.AddRef(s.Buf); if (Marshal.Release(s.Buf) == 1) { cur = s; return s.Tex; } }
            /* em 8K cada quadro ocupa 133 MB na placa: a fila é menor para a memória não acabar no meio */ if (Patient && pool.Count >= Math.Max(6, Math.Min(16, (int)(1.2e9 / ((double)W * H * 4))))) { gpu.Flush(); for (int i = 0; i < 400; i++) { System.Threading.Thread.Sleep(1); foreach (Slot s in pool) { Marshal.AddRef(s.Buf); if (Marshal.Release(s.Buf) == 1) { cur = s; return s.Tex; } } } }
            Slot n = new Slot(); n.Tex = gpu.Create(W, H, Gpu.BGRA, true, false); Guid iid = new Guid("6f15aaf2-d208-4e89-9ab4-489535d34f9c"); Com.Check(Native.MFCreateDXGISurfaceBuffer(ref iid, n.Tex.Ptr, 0, false, out n.Buf), "SurfaceBuffer");
            Com.Call(n.Buf, 6, Com.N((long)W * H * 4)); pool.Add(n); cur = n; return n.Tex;
        }
        /// <summary>Com muitos quadros na fila, espera o codificador devolver um em vez de criar mais.</summary>
        public bool Patient; Slot cur; public int PoolSize { get { return pool.Count; } }

        /// <summary>Envia o quadro desenhado em NextTarget.</summary>
        public void Submit(long time)
        {
            IntPtr s; if (sent++ % Math.Max(1, keyEvery) == 0 && keyEvery > 0) Tune(G.ForceKey, 1);
            if (viaGpu) { gpu.Flush(); s = MF.Wrap(cur.Buf, time, dur); }
            else
            {
                int bytes = W * H * 4; IntPtr b; Com.Check(Native.MFCreateMemoryBuffer(bytes, out b), "Memória"); byte* p; int m, l; Com.Check(Com.Call(b, 3, &p, &m, &l), "Lock"); gpu.ReadBack(cur.Tex, p); Com.Call(b, 4); Com.Call(b, 6, Com.N(bytes)); s = MF.Wrap(b, time, dur); Com.Release(ref b);
            }
            int hr = Com.Call(w, 6, Com.N(vs), (void*)s); Com.Release(ref s); Com.Check(hr, "Codificar quadro");
        }
        public void Audio(float[] d, int off, int frames)
        {
            if (au < 0 || frames == 0) return; if (pcm.Length < frames * 4) pcm = new byte[frames * 4]; WavWriter.ToPcm(d, off, pcm, frames); fixed (byte* b = pcm) AudioPcm(b, frames);
        }
        public void AudioPcm(byte* b, int frames)
        {
            long a = audioFrames * 10000000L / 48000; audioFrames += frames; long e = audioFrames * 10000000L / 48000; IntPtr s = MF.Sample(b, frames * 4, a, e - a);
            int hr = Com.Call(w, 6, Com.N(au), (void*)s); Com.Release(ref s); Com.Check(hr, "Codificar som");
        }
        /// <summary>Nenhum quadro entrou ainda.</summary>
        public bool Empty { get { return sent == 0; } }
        public void Finish() { if (done) return; done = true; Com.Check(Com.Call(w, 11), "Fechar o arquivo"); }
        public void Dispose() { Com.Release(ref codec); Com.Release(ref w); foreach (Slot s in pool) { Com.Release(ref s.Buf); s.Tex.Dispose(); } pool.Clear(); }
    }

    public enum OutFormat { H264, HEVC, AV1, Gif, Mp3, M4a, Wav }

    public sealed class ExportJob
    {
        public string Path; public OutFormat Format; public int W, H; public double Fps; public int Bitrate; public bool Hardware = true, Gentle = true; public double From, To;
        public volatile float Progress; public volatile string Status = ""; public volatile bool Cancel, Finished; public string Error; public double Elapsed; public string EncoderName = "";
        public event Action Changed; Thread th; public byte[] LastFrame; public int LastW, LastH;

        public static Guid Sub(OutFormat f) { return f == OutFormat.HEVC ? G.HEVC : f == OutFormat.AV1 ? G.AV1 : G.H264; }
        public static string Ext(OutFormat f) { switch (f) { case OutFormat.Gif: return ".gif"; case OutFormat.Mp3: return ".mp3"; case OutFormat.M4a: return ".m4a"; case OutFormat.Wav: return ".wav"; default: return ".mp4"; } }
        public static bool HasVideo(OutFormat f) { return f <= OutFormat.Gif; }
        /// <param name="q">0 leve, 1 boa, 2 alta, 3 máxima</param>
        public static int SuggestBitrate(OutFormat f, int w, int h, double fps, int q)
        {
            double bpp = new[] { 0.045, 0.075, 0.12, 0.2 }[q] * (f == OutFormat.HEVC ? 0.65 : f == OutFormat.AV1 ? 0.55 : 1); double px = (double)w * h; bpp *= Math.Pow(1920.0 * 1080 / px, 0.22);
            return (int)Math.Min(f == OutFormat.H264 ? 240e6 : 400e6, Math.Max(400e3, px * Math.Pow(fps / 30, 0.75) * 30 * bpp));
        }
        public void Start(Project p) { Project q = p.Clone(); th = new Thread(delegate () { Run(q); }); th.IsBackground = true; th.Priority = Gentle ? ThreadPriority.BelowNormal : ThreadPriority.Normal; th.Start(); }
        public void Wait() { th.Join(); }
        void Raise() { Action a = Changed; if (a != null) a(); }
        /// <summary>O que precisa estar pronto antes de exportar. Recebe quem mostra o andamento e responde se é para continuar.</summary>
        public static Func<Project, Func<double, bool>, bool> Before;

        void Run(Project p)
        {
            Com.InitThread(); Native.SetThreadExecutionState(0x80000001); Stopwatch sw = Stopwatch.StartNew(); string tmp = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Path), "." + System.IO.Path.GetFileNameWithoutExtension(Path) + "-" + Guid.NewGuid().ToString("N").Substring(0, 6) + Ext(Format));
            try
            {
                if (To <= From) { From = 0; To = p.Duration; } if (To <= From) throw new Exception("O projeto está vazio."); if (Before != null && Format != OutFormat.Gif && !Before(p, v => { Status = "Separando a voz, " + (int)(v * 100) + "%"; Raise(); return !Cancel; })) throw new OperationCanceledException();
                if (Format == OutFormat.Gif) RunGif(p, tmp); else if (Format == OutFormat.Wav) RunWav(p, tmp); else if (!HasVideo(Format)) RunMedia(p, tmp, true);
                else
                {
                    bool ok = false; string why = null;
                    for (int go = 0; go < 2 && !ok && Hardware && MF.HardwareEncoder(Sub(Format)) != null; go++) /* outro programa pode ter tomado a placa por um instante: tenta de novo antes de ir para o processador */ try { RunMedia(p, tmp, true); ok = true; } catch (OperationCanceledException) { throw; } catch (Exception e) { Log.Write("codificador da placa", e); why = e.Message; if (IsDisk(e)) throw; }
                    if (!ok)
                    {
                        if (Format == OutFormat.AV1) throw new Exception("Esta placa não codifica AV1. Escolha H.264 ou HEVC."); if (Format == OutFormat.H264 && Math.Max(W, H) > 4096) throw new Exception("Acima de 4K o formato precisa ser HEVC com placa de vídeo.");
                        try { RunMedia(p, tmp, false); } catch (OperationCanceledException) { throw; } catch (Exception e) { Log.Write("codificador do Windows", e); throw new Exception(IsDisk(e) ? "Sem espaço no disco." : (Format == OutFormat.HEVC ? "Este PC não conseguiu codificar HEVC em " + W + "×" + H + ". Tente H.264 ou uma resolução menor." : "Não foi possível codificar em " + W + "×" + H + ". " + (why ?? e.Message))); }
                    }
                }
                if (File.Exists(Path)) File.Delete(Path); File.Move(tmp, Path); Progress = 1; Status = "Pronto";
            }
            catch (OperationCanceledException) { Status = "Cancelado"; Error = "cancelado"; }
            catch (Exception e) { Log.Write("exportar", e); Error = e.Message; Status = "Falhou"; }
            finally { try { if (File.Exists(tmp)) File.Delete(tmp); } catch (IOException) { } Native.SetThreadExecutionState(0x80000000); Elapsed = sw.Elapsed.TotalSeconds; Finished = true; Raise(); }
        }
        internal static bool IsDisk(Exception e) { HResultException h = e as HResultException; return (h != null && (uint)h.Code == 0x80070070) || (e is IOException && ((uint)e.HResult & 0xffff) == 0x70); }
        void Step(double f, Stopwatch s) { if (Cancel) throw new OperationCanceledException(); Progress = (float)Math.Min(0.999, f); double left = f > 0.01 ? s.Elapsed.TotalSeconds * (1 - f) / f : 0; Status = left > 0 ? "Faltam " + Fmt(left) : "Preparando"; if (s.ElapsedMilliseconds - tick > 100) { tick = s.ElapsedMilliseconds; Raise(); } }
        long tick; static string Fmt(double s) { return s < 60 ? Math.Ceiling(s) + " s" : Math.Floor(s / 60) + " min " + Math.Floor(s % 60) + " s"; }

        void RunMedia(Project p, string tmp, bool hw)
        {
            bool video = HasVideo(Format); bool sound = !video || p.Tracks.Any(t => !t.Muted && t.Clips.Any(y => y.Sounds && !y.Mute)); Progress = 0; tick = 0; if (File.Exists(tmp)) File.Delete(tmp);
            EncoderName = !video ? "" : hw ? (MF.HardwareEncoder(Sub(Format)) ?? "placa") : "processador";
            Gpu g = video ? new Gpu(IntPtr.Zero, Hardware) : null; Compositor c = video ? new Compositor(g) { Final = true } : null;
            try
            {
                if (c != null) c.HwDecode = Hardware;
                Encoder.Options o = new Encoder.Options { W = W, H = H, Fps = Fps, Bitrate = Bitrate, Hardware = hw && video, Gop = (int)Math.Round(Fps * 2) };
                if (video) o.Video = Sub(Format); if (sound) { o.Audio = Format == OutFormat.Mp3 ? G.MP3 : G.AAC; o.AudioKbps = Format == OutFormat.Mp3 ? 320 : 192; }
                using (Encoder e = new Encoder(tmp, o, g) { Patient = true }) using (Mixer mix = new Mixer())
                {
                    Stopwatch s = Stopwatch.StartNew(); int num, den; Encoder.Rate(Fps, out num, out den); long total = video ? Math.Max(1, (long)Math.Round((To - From) * num / den)) : 0; long aTotal = (long)Math.Round((To - From) * 48000), aPos = 0, a0 = (long)Math.Round(From * 48000); float[] b = new float[2048];
                    for (long i = 0; video ? i < total : aPos < aTotal; i++)
                    {
                        if (video)
                        {
                            double t = (double)i * den / num; c.LastError = null; c.Render(p, From + t, W, H, null); if (c.LastError != null) throw new Exception(c.LastError);
                            Tex x = e.NextTarget(); g.Copy(c.Canvas, x); e.Submit((long)(t * 1e7)); c.Warm(p, From + t);
                            if (Gentle && !hw) Thread.Yield();
                        }
                        long until = video ? Math.Min(aTotal, (long)((i + 1) * 48000.0 * den / num) + 9600) : Math.Min(aTotal, aPos + 48000);
                        if (sound) while (aPos < until) { int n = (int)Math.Min(1024, until - aPos); mix.Render(p, a0 + aPos, b, n); e.Audio(b, 0, n); aPos += n; }
                        Step(video ? (double)(i + 1) / total : (double)aPos / aTotal, s);
                    }
                    Status = "Finalizando"; Raise(); e.Finish();
                }
            }
            finally { if (c != null) c.Dispose(); if (g != null) g.Dispose(); }
        }
        void RunWav(Project p, string tmp)
        {
            Stopwatch s = Stopwatch.StartNew(); using (WavWriter w = new WavWriter(tmp)) using (Mixer m = new Mixer())
            { long n = (long)((To - From) * 48000), a = (long)(From * 48000); float[] b = new float[9600]; for (long i = 0; i < n; i += 4800) { int k = (int)Math.Min(4800, n - i); m.Render(p, a + i, b, k); w.Write(b, k); Step((double)(i + k) / n, s); } }
        }
        void RunGif(Project p, string tmp)
        {
            Stopwatch s = Stopwatch.StartNew(); using (Gpu g = new Gpu(IntPtr.Zero, Hardware)) using (Compositor c = new Compositor(g) { Final = true }) using (GifWriter w = new GifWriter(tmp, W, H))
            {
                c.HwDecode = Hardware; double f = Math.Min(25, Fps); int delay = Math.Max(2, (int)Math.Round(100 / f)); double st = delay / 100.0; int n = Math.Max(1, (int)((To - From) / st));
                for (int i = 0; i < n; i++) { c.LastError = null; c.Render(p, From + i * st, W, H, null); if (c.LastError != null) throw new Exception(c.LastError); w.Add(g.ReadBack(c.Canvas), delay); c.Warm(p, From + i * st); Step((i + 1.0) / n, s); }
            }
        }
    }

    /// <summary>GIF animado com paleta própria por quadro.</summary>
    public sealed class GifWriter : IDisposable
    {
        readonly Stream f; readonly int W, H;
        public GifWriter(string p, int w, int h)
        {
            W = w; H = h; f = new BufferedStream(File.Create(p), 1 << 16); Txt("GIF89a"); S(w); S(h); f.WriteByte(0x70); f.WriteByte(0); f.WriteByte(0);
            f.WriteByte(0x21); f.WriteByte(0xFF); f.WriteByte(11); Txt("NETSCAPE2.0"); f.WriteByte(3); f.WriteByte(1); S(0); f.WriteByte(0);
        }
        void Txt(string s) { foreach (char c in s) f.WriteByte((byte)c); } void S(int v) { f.WriteByte((byte)v); f.WriteByte((byte)(v >> 8)); }
        public void Add(byte[] bgra, int delay)
        {
            BitmapSource b = BitmapSource.Create(W, H, 96, 96, PixelFormats.Bgr32, null, bgra, W * 4); BitmapPalette pal = new BitmapPalette(b, 256); FormatConvertedBitmap q = new FormatConvertedBitmap(b, PixelFormats.Indexed8, pal, 0); byte[] ix = new byte[W * H]; q.CopyPixels(ix, W, 0);
            f.WriteByte(0x21); f.WriteByte(0xF9); f.WriteByte(4); f.WriteByte(4); S(delay); f.WriteByte(0); f.WriteByte(0); f.WriteByte(0x2C); S(0); S(0); S(W); S(H); f.WriteByte(0x87);
            for (int i = 0; i < 256; i++) { Color c = i < pal.Colors.Count ? pal.Colors[i] : Colors.Black; f.WriteByte(c.R); f.WriteByte(c.G); f.WriteByte(c.B); } Lzw(ix);
        }
        void Lzw(byte[] d)
        {
            f.WriteByte(8); byte[] blk = new byte[255]; int bn = 0; uint acc = 0; int bits = 0, size = 9, next = 258; int[] key = new int[8192], val = new int[8192]; for (int i = 0; i < 8192; i++) key[i] = -1;
            Action<int> put = delegate (int c) { acc |= (uint)c << bits; bits += size; while (bits >= 8) { blk[bn++] = (byte)acc; acc >>= 8; bits -= 8; if (bn == 255) { f.WriteByte(255); f.Write(blk, 0, 255); bn = 0; } } };
            put(256); int pre = d[0];
            for (int i = 1; i < d.Length; i++)
            {
                int k = pre << 8 | d[i], h = (int)((uint)(k * 2654435761u) >> 19); while (key[h] != -1 && key[h] != k) h = (h + 1) & 8191;
                if (key[h] == k) { pre = val[h]; continue; }
                put(pre); if (next < 4096) { key[h] = k; val[h] = next++; if (next > (1 << size) && size < 12) size++; } else { put(256); for (int j = 0; j < 8192; j++) key[j] = -1; next = 258; size = 9; }
                pre = d[i];
            }
            put(pre); put(257); if (bits > 0) blk[bn++] = (byte)acc; if (bn > 0) { f.WriteByte((byte)bn); f.Write(blk, 0, bn); } f.WriteByte(0);
        }
        public void Dispose() { f.WriteByte(0x3B); f.Dispose(); }
    }
}

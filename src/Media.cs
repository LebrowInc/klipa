// Leitura de arquivos: vídeo (com decodificação pela placa), áudio, imagens, miniaturas e formas de onda.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Klipa
{
    public static unsafe class MediaFile
    {
        public const int FirstVideo = unchecked((int)0xFFFFFFFC), FirstAudio = unchecked((int)0xFFFFFFFD), MediaSource = unchecked((int)0xFFFFFFFF), AllStreams = unchecked((int)0xFFFFFFFE);
        public static readonly string[] VideoExt = { ".mp4", ".mov", ".m4v", ".mkv", ".webm", ".avi", ".wmv", ".asf", ".3gp", ".3g2", ".ts", ".m2ts", ".mts", ".mpg", ".mpeg", ".mp4v", ".vob" };
        public static readonly string[] AudioExt = { ".mp3", ".wav", ".m4a", ".aac", ".flac", ".wma", ".ogg", ".opus", ".ac3", ".aif", ".aiff" };
        public static readonly string[] ImageExt = { ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".tif", ".tiff", ".webp", ".heic", ".jxr", ".ico" };

        public static bool Known(string p) { string e = Path.GetExtension(p).ToLowerInvariant(); return VideoExt.Contains(e) || AudioExt.Contains(e) || ImageExt.Contains(e); }

        public static MediaItem Probe(string path)
        {
            MF.Startup();
            MediaItem m = new MediaItem { Path = path, Name = System.IO.Path.GetFileNameWithoutExtension(path) };
            if (ImageExt.Contains(System.IO.Path.GetExtension(path).ToLowerInvariant()))
            {
                BitmapSource b = LoadImage(path, 0); m.Kind = MediaKind.Image; m.W = b.PixelWidth; m.H = b.PixelHeight; Gif g = Gif.Open(path); if (g != null) { m.Dur = g.Dur; m.W = g.W; m.H = g.H; } return m;
            }
            IntPtr r; int hr = Native.MFCreateSourceReaderFromURL(path, IntPtr.Zero, out r);
            if (hr < 0) throw new Exception((uint)hr == 0xC00D36C4 && (path.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".opus", StringComparison.OrdinalIgnoreCase)) ? "Este Windows ainda não abre arquivos .ogg. A extensão grátis da Microsoft, Web Media Extensions, resolve: está na Microsoft Store." : Explain(hr));
            try
            {
                m.Dur = Duration(r); IntPtr t;
                if (Com.Call(r, 5, Com.N(FirstVideo), null, &t) >= 0)
                {
                    int a, b; m.Kind = MediaKind.Video;
                    MF.VisibleSize(t, out a, out b); m.W = a; m.H = b;
                    int pn, pd; if (MF.U64(t, G.PixelAspect, out pn, out pd) && pn > 0 && pd > 0 && pn != pd) m.W = (int)Math.Round(m.W * (double)pn / pd);
                    if (MF.U64(t, G.FrameRate, out a, out b) && b > 0) m.Fps = (double)a / b;
                    m.Rot = (int)MF.U32(t, G.Rotation, 0) / 90 % 4; m.Codec = Codec(MF.GuidOf(t, G.Subtype));
                    if (m.Rot % 2 == 1) { a = m.W; m.W = m.H; m.H = a; }
                    Com.Release(ref t);
                }
                else m.Kind = MediaKind.Audio;
                if (Com.Call(r, 5, Com.N(FirstAudio), null, &t) >= 0) { m.HasAudio = true; if (m.Kind == MediaKind.Audio) m.Codec = "áudio"; Com.Release(ref t); }
                else if (m.Kind == MediaKind.Audio) throw new Exception("O arquivo não tem vídeo nem som que o Windows consiga ler.");
            }
            finally { Com.Release(ref r); }
            return m;
        }

        static string Codec(Guid g)
        {
            byte[] b = g.ToByteArray(); string s = ""; for (int i = 0; i < 4; i++) if (b[i] > 32 && b[i] < 127) s += (char)b[i];
            return s.ToUpperInvariant() == "HVC1" ? "HEVC" : s;
        }
        /// <summary>Em que posição do leitor está cada faixa de som, na ordem do arquivo. O Windows lista as faixas de trás para a frente e não diz qual é qual;
        /// a taxa de cada uma, que o arquivo também guarda, desfaz a dúvida.</summary>
        public static List<int> SoundStreams(IntPtr reader, string path)
        {
            var at = new List<int>(); var rate = new List<uint>(); for (int i = 0; i < 64; i++) { IntPtr t; if (Com.Call(reader, 5, Com.N(i), null, &t) < 0) break; if (MF.GuidOf(t, G.MajorType) == G.Audio) { at.Add(i); rate.Add(MF.U32(t, G.AudioBytes, 0) * 8); } Com.Release(ref t); }
            if (at.Count < 2) return at; uint[] file = Trilhas.Rates(path); if (file.Length == at.Count && file.Distinct().Count() == file.Length && file.All(rate.Contains)) return file.Select(r => at[rate.IndexOf(r)]).ToList(); at.Reverse(); return at;
        }
        public static double Duration(IntPtr reader)
        {
            PropVariant v = new PropVariant(); Guid g = G.Duration;
            double d = Com.Call(reader, 12, Com.N(MediaSource), &g, &v) >= 0 ? v.i64 / 1e7 : 0; Native.PropVariantClear(ref v); return d;
        }
        public static string Explain(int hr)
        {
            switch ((uint)hr)
            {
                case 0xC00D36C4: case 0xC00D3E84: case 0xC00D3E85: case 0xC00D36B2: return "O arquivo está danificado ou não é um vídeo, foto ou som que o Windows reconheça.";
                case 0xC00D5212: case 0xC00D36B4: return "Falta no Windows o codec deste vídeo. Para HEVC ou AV1, a extensão oficial está na Microsoft Store.";
                case 0x80070002: case 0x80070003: return "O arquivo não foi encontrado.";
                case 0x80070020: return "Outro programa está usando o arquivo.";
                case 0x80070005: return "Sem permissão para abrir o arquivo.";
            }
            return "Não foi possível abrir o arquivo (0x" + hr.ToString("X8") + ").";
        }

        public static BitmapSource LoadImage(string path, int maxSide)
        {
            BitmapSource s;
            using (FileStream f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                BitmapFrame size = BitmapDecoder.Create(f, BitmapCreateOptions.DelayCreation | BitmapCreateOptions.PreservePixelFormat | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None).Frames[0]; if ((long)size.PixelWidth * size.PixelHeight > 210000000) throw new Exception("Esta imagem é grande demais."); f.Position = 0;
                BitmapDecoder d = BitmapDecoder.Create(f, BitmapCreateOptions.PreservePixelFormat | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.OnLoad);
                s = d.Frames[0];
                int rot = 0;
                try { BitmapMetadata md = s.Metadata as BitmapMetadata; object o = md == null ? null : md.GetQuery("System.Photo.Orientation"); if (o != null) { int v = Convert.ToInt32(o); rot = v == 3 ? 180 : v == 6 ? 90 : v == 8 ? 270 : 0; } }
                catch (Exception) { }
                double k = maxSide > 0 ? Math.Min(1, (double)maxSide / Math.Max(s.PixelWidth, s.PixelHeight)) : 1;
                if (rot != 0 || k < 1)
                {
                    TransformGroup g = new TransformGroup(); g.Children.Add(new ScaleTransform(k, k)); g.Children.Add(new RotateTransform(rot));
                    s = new TransformedBitmap(s, g);
                }
                s = new FormatConvertedBitmap(s, PixelFormats.Pbgra32, null, 0);
                s = new WriteableBitmap(s); s.Freeze();
            }
            return s;
        }
    }

    /// <summary>Entrega o quadro de vídeo de um instante, com busca precisa.</summary>
    public sealed unsafe class VideoReader : IDisposable
    {
        public readonly string Path; public Tex Tex; public int Rot; public double Dur; public bool OnGpu;
        public double CurTime = -1; public long LastUse;
        readonly Gpu gpu; IntPtr reader, next; double nextTime = -1; bool eos; int outW, outH, stride;
        readonly int limit; bool triedSoft; double lowT = double.MaxValue;

        /// <param name="maxH">0 = tamanho original; senão reduz já na decodificação.</param>
        public VideoReader(string path, Gpu g, bool hw, int maxH)
        {
            Path = path; gpu = g; limit = maxH;
            if (hw && g.Manager != IntPtr.Zero) { try { Open(true); if (Advance()) return; } catch (Exception) { } CloseReader(); }
            triedSoft = true; Open(false); Advance();
        }

        void Open(bool hw)
        {
            eos = false; IntPtr a = MF.Attributes(), r;
            MF.Set(a, G.AdvancedVideo, 1u);
            if (hw) { MF.SetObj(a, G.D3DManager, gpu.Manager); MF.Set(a, G.HwTransforms, 1u); }
            int hr = Native.MFCreateSourceReaderFromURL(Path, a, out r); Com.Release(ref a);
            if (hr < 0) throw new Exception(MediaFile.Explain(hr));
            reader = r; OnGpu = hw; Dur = MediaFile.Duration(r);
            Com.Call(r, 4, Com.N(MediaFile.AllStreams), Com.N(0)); Com.Check(Com.Call(r, 4, Com.N(MediaFile.FirstVideo), Com.N(1)), "SelectStream");
            IntPtr nt; Com.Check(Com.Call(r, 5, Com.N(MediaFile.FirstVideo), null, &nt), "NativeType");
            int w, h, cw, ch; MF.VisibleSize(nt, out w, out h); MF.U64(nt, G.FrameSize, out cw, out ch); Rot = (int)MF.U32(nt, G.Rotation, 0) / 90 % 4; Com.Release(ref nt);
            bool set = false; int side = Rot % 2 == 1 ? w : h;
            if (limit > 0 && side > limit * 1.3)
            {
                double k = (double)limit / side; int sw = Math.Max(2, (int)(w * k) & ~1), sh = Math.Max(2, (int)(h * k) & ~1);
                set = SetOut(sw, sh);
            }
            // HEVC guarda 1088 linhas e mostra 1080. Sem pedir o tamanho visível, o Windows estica a imagem para caber nas 1088
            if (!set && (cw != w || ch != h)) set = SetOut(w, h);
            if (!set && !SetOut(0, 0)) throw new Exception("Falta no Windows o codec deste vídeo. Para HEVC ou AV1, a extensão oficial está na Microsoft Store.");
            ReadType();
        }
        bool SetOut(int w, int h)
        {
            IntPtr t = MF.MediaType(G.Video, G.RGB32); if (w > 0) MF.Set2(t, G.FrameSize, w, h);
            int hr = Com.Call(reader, 7, Com.N(MediaFile.FirstVideo), null, (void*)t); Com.Release(ref t); return hr >= 0;
        }
        void ReadType()
        {
            IntPtr t; Com.Check(Com.Call(reader, 6, Com.N(MediaFile.FirstVideo), &t), "OutputType");
            MF.VisibleSize(t, out outW, out outH); int fw, fh; MF.U64(t, G.FrameSize, out fw, out fh); stride = (int)MF.U32(t, G.DefaultStride, (uint)(fw * 4));
            Rot = (int)MF.U32(t, G.Rotation, (uint)(Rot * 90)) / 90 % 4; Com.Release(ref t);
        }

        bool Advance()
        {
            Com.Release(ref next);
            for (int guard = 0; guard < 4000 && !eos; guard++)
            {
                uint idx, flags; long ts; IntPtr s;
                int hr = Com.Call(reader, 9, Com.N(MediaFile.FirstVideo), null, &idx, &flags, &ts, &s);
                if (hr < 0) { if (OnGpu && !triedSoft) throw new HResultException("ReadSample", hr); eos = true; return false; }
                if ((flags & 0x20) != 0) ReadType();
                if (s != IntPtr.Zero) { next = s; nextTime = ts / 1e7; if ((flags & 2) != 0) eos = true; return true; }
                if ((flags & 3) != 0) { eos = true; return false; }
            }
            return false;
        }

        void Adopt(ref Tex to)
        {
            IntPtr buf; if (Com.Call(next, 40, Com.N(0), &buf) < 0) return;
            IntPtr dx = Com.Query(buf, "e7174cfa-1c9e-48b1-8866-626226bfc258");
            if (dx != IntPtr.Zero)
            {
                Guid g = new Guid("6f15aaf2-d208-4e89-9ab4-489535d34f9c"); IntPtr t; uint sub;
                if (Com.Call(dx, 3, &g, &t) >= 0)
                {
                    Com.Call(dx, 4, &sub); TexDesc d = Gpu.Describe(t);
                    gpu.Ensure(ref to, Math.Min(outW, (int)d.W), Math.Min(outH, (int)d.H), d.Format, false);
                    gpu.CopyFrom(t, sub, to); Com.Release(ref t);
                }
                Com.Release(ref dx);
            }
            else
            {
                IntPtr c; Com.Check(Com.Call(next, 41, &c), "Contiguous"); byte* p; int max, len;
                if (Com.Call(c, 3, &p, &max, &len) >= 0)
                {
                    gpu.Ensure(ref to, outW, outH, Gpu.BGRX, false);
                    int st = Math.Abs(stride) < outW * 4 ? outW * 4 : Math.Abs(stride);
                    if (stride < 0) { byte[] flip = new byte[outW * 4 * outH]; fixed (byte* f = flip) { for (int y = 0; y < outH; y++) Buffer.MemoryCopy(p + (long)(outH - 1 - y) * st, f + (long)y * outW * 4, outW * 4, outW * 4); gpu.Upload(to, (IntPtr)f, outW * 4); } }
                    else if (len >= st * outH) gpu.Upload(to, (IntPtr)p, st);
                    Com.Call(c, 4);
                }
                Com.Release(ref c);
            }
            Com.Release(ref buf);
        }
        /// <summary>O próximo quadro passa a ser o da tela. Se ele já tinha sido copiado por Ahead, só troca as duas imagens de lugar.</summary>
        void Show() { if (ahead != null && aheadTime == nextTime) { Tex x = Tex; Tex = ahead; ahead = x; aheadTime = -1; } else Adopt(ref Tex); CurTime = nextTime; }
        Tex ahead; double aheadTime = -1;
        /// <summary>O quadro que vem depois do que está na tela, e quanto do caminho até ele já passou (0 a 1). Null se não houver, ou se houver um buraco no vídeo.</summary>
        public Tex Ahead(double t, out double part)
        {
            part = 0; double gap = nextTime - CurTime; if (next == IntPtr.Zero || CurTime < 0 || Tex == null || gap < 0.002 || gap > 0.2) return null; part = Math.Max(0, Math.Min(1, (t - CurTime) / gap)); if (ahead == null || aheadTime != nextTime) { Adopt(ref ahead); aheadTime = nextTime; } return ahead != null && ahead.W == Tex.W && ahead.H == Tex.H ? ahead : null;
        }

        void Seek(double t)
        {
            Com.Release(ref next); eos = false; nextTime = -1; CurTime = -1;
            PropVariant v = new PropVariant(); v.vt = 20; v.i64 = (long)(Math.Max(0, t) * 1e7); Guid z = Guid.Empty;
            Com.Call(reader, 8, &z, &v); Advance();
        }

        public bool Near(double t) { return CurTime >= 0 && t >= CurTime - 0.05 && t <= CurTime + 1.0; }

        /// <summary>Quadro visível em t. "abort" interrompe uma busca longa se já houver outro pedido.</summary>
        public Tex Frame(double t, Func<bool> abort)
        {
            LastUse = Environment.TickCount;
            if (Dur > 0) t = Math.Min(t, Dur); t = Math.Max(0, t);
            bool back = CurTime >= 0 && t < CurTime - 0.001 && t < lowT - 0.001;
            bool far = !eos && next != IntPtr.Zero && t > nextTime + 1.5;
            if (back || (CurTime < 0 && t > 1.0) || far) Seek(t);
            bool have = CurTime >= 0; int n = 0; if (!have || t >= CurTime - 0.001) lowT = t; 
            while (next != IntPtr.Zero && (nextTime <= t + 0.002 || !have))
            {
                // só copia o quadro que vai ser mostrado
                IntPtr keep = next; double kt = nextTime; next = IntPtr.Zero;
                bool more = Advance(); bool show = !more || nextTime > t + 0.002;
                if (show || (abort != null && (++n % 8) == 0 && abort()))
                {
                    IntPtr nn = next; double nt = nextTime; next = keep; nextTime = kt; Show(); next = nn; nextTime = nt; keep = Release1(keep);
                    have = true; if (!show) { return Tex; }
                }
                else { Com.Release(ref keep); }
                if (!more) break;
            }
            return Tex;
        }
        static IntPtr Release1(IntPtr p) { Com.Release(ref p); return p; }
        void CloseReader() { Com.Release(ref next); Com.Release(ref reader); }
        public void Dispose() { CloseReader(); if (Tex != null) Tex.Dispose(); Tex = null; if (ahead != null) ahead.Dispose(); ahead = null; }
    }

    /// <summary>Som de qualquer arquivo em 48 kHz estéreo float, na ordem, com busca.</summary>
    public sealed unsafe class AudioReader : IDisposable
    {
        public const int Rate = 48000;
        IntPtr reader; float[] buf = new float[0]; int pos, len; bool eos; long frame; // frame = próximo quadro a entregar
        public long Position { get { return frame; } }
        public bool Ended { get { return eos && pos >= len; } }

        readonly int stream = MediaFile.FirstAudio;
        /// <param name="track">qual das faixas de som do arquivo, a partir de 0; se não existir, a primeira</param>
        public AudioReader(string path, int track = 0)
        {
            MF.Startup(); IntPtr r; int hr = Native.MFCreateSourceReaderFromURL(path, IntPtr.Zero, out r);
            if (hr < 0) throw new Exception(MediaFile.Explain(hr));
            reader = r; Com.Call(r, 4, Com.N(MediaFile.AllStreams), Com.N(0)); List<int> many = MediaFile.SoundStreams(r, path); if (many.Count > 1) stream = many[track < many.Count ? track : 0];
            hr = Com.Call(r, 4, Com.N(stream), Com.N(1));
            IntPtr t = MF.AudioType(G.Float, Rate, 2, 32);
            if (hr >= 0) hr = Com.Call(r, 7, Com.N(stream), null, (void*)t);
            Com.Release(ref t);
            if (hr < 0) { Com.Release(ref reader); throw new HResultException("O som deste arquivo não pôde ser lido", hr); }
        }

        bool Fill(out long start)
        {
            start = 0;
            for (int i = 0; i < 1000 && !eos; i++)
            {
                uint idx, flags; long ts; IntPtr s;
                if (Com.Call(reader, 9, Com.N(stream), null, &idx, &flags, &ts, &s) < 0) { eos = true; return false; }
                if ((flags & 3) != 0) eos = true;
                if (s == IntPtr.Zero) continue;
                IntPtr c; byte* p; int max, n;
                if (Com.Call(s, 41, &c) >= 0)
                {
                    if (Com.Call(c, 3, &p, &max, &n) >= 0)
                    {
                        int f = n / 4; if (buf.Length < f) buf = new float[f];
                        Marshal.Copy((IntPtr)p, buf, 0, f); len = f; pos = 0; Com.Call(c, 4);
                    }
                    Com.Release(ref c);
                }
                Com.Release(ref s); start = (long)Math.Round(ts * (double)Rate / 1e7); return true;
            }
            return false;
        }

        public void Seek(long f)
        {
            f = Math.Max(0, f); if (f == frame) return;
            if (f > frame && f < frame + Rate / 2) { Skip((int)(f - frame)); return; }
            eos = false; pos = len = 0;
            // folga antes do ponto: AAC e MP3 precisam de quadros anteriores
            PropVariant v = new PropVariant(); v.vt = 20; v.i64 = (long)(Math.Max(0, f - 4800) * 1e7 / Rate); Guid z = Guid.Empty;
            Com.Call(reader, 8, &z, &v); long at; frame = f;
            while (Fill(out at))
            {
                long end = at + len / 2;
                if (end <= f) { pos = len; continue; }
                pos = (int)Math.Max(0, f - at) * 2; break;
            }
        }
        void Skip(int n) { float[] t = new float[Math.Min(n, 4096) * 2]; while (n > 0) { int k = Math.Min(n, 4096); Read(t, 0, k); n -= k; } }

        /// <summary>Lê n quadros; completa com silêncio depois do fim.</summary>
        public void Read(float[] dst, int off, int n)
        {
            int need = n * 2; long at;
            while (need > 0)
            {
                if (pos >= len) { if (!Fill(out at)) { Array.Clear(dst, off, need); break; } if (len == 0) continue; }
                int k = Math.Min(need, len - pos); Array.Copy(buf, pos, dst, off, k); pos += k; off += k; need -= k;
            }
            frame += n;
        }
        public void Dispose() { Com.Release(ref reader); }
    }

    /// <summary>Miniaturas e formas de onda feitas em segundo plano, com pouca prioridade.</summary>
    public static unsafe class Previews
    {
        public sealed class Strip { public BitmapSource[] Img; public double Step; public bool Done; }
        public sealed class Wave { public float[] Peak; public int Count; public bool Done; } // 100 picos por segundo
        static readonly Dictionary<string, Strip> strips = new Dictionary<string, Strip>();
        static readonly Dictionary<string, Wave> waves = new Dictionary<string, Wave>();
        static readonly Queue<Action> jobs = new Queue<Action>(); static readonly Queue<Action> audioJobs = new Queue<Action>();
        static bool on; public static event Action Changed;

        static void Start()
        {
            if (on) return; on = true;
            foreach (Queue<Action> q in new[] { jobs, audioJobs })
            {
                Queue<Action> mine = q;
                Thread t = new Thread(delegate () { Com.InitThread(); while (true) { Action a; lock (mine) { while (mine.Count == 0) Monitor.Wait(mine); a = mine.Dequeue(); } try { a(); } catch (Exception e) { Log.Write("prévia", e); } } });
                t.IsBackground = true; t.Priority = ThreadPriority.Lowest; t.Start();
            }
        }
        static void Push(Queue<Action> q, Action a) { lock (q) { Start(); q.Enqueue(a); Monitor.Pulse(q); } }
        static void Raise() { Action a = Changed; if (a != null) a(); }

        public static Strip GetStrip(string path, MediaKind kind, double dur)
        {
            lock (strips)
            {
                Strip s; if (strips.TryGetValue(path, out s)) return s;
                int n = kind == MediaKind.Image ? 1 : Math.Max(1, Math.Min(80, (int)Math.Ceiling(dur / 2)));
                s = new Strip { Img = new BitmapSource[n], Step = n == 1 ? Math.Max(1, dur) : dur / n }; strips[path] = s;
                Push(jobs, delegate { try { if (kind == MediaKind.Image) { s.Img[0] = MediaFile.LoadImage(path, 200); } else Grab(path, s); } finally { s.Done = true; Raise(); } }); return s;
            }
        }

        static void Grab(string path, Strip s)
        {
            IntPtr a = MF.Attributes(), r; MF.Set(a, G.AdvancedVideo, 1u);
            int hr = Native.MFCreateSourceReaderFromURL(path, a, out r); Com.Release(ref a); if (hr < 0) return;
            try
            {
                Com.Call(r, 4, Com.N(MediaFile.AllStreams), Com.N(0)); Com.Call(r, 4, Com.N(MediaFile.FirstVideo), Com.N(1));
                IntPtr nt; if (Com.Call(r, 5, Com.N(MediaFile.FirstVideo), null, &nt) < 0) return;
                int w, h; MF.U64(nt, G.FrameSize, out w, out h); int rot = (int)MF.U32(nt, G.Rotation, 0); Com.Release(ref nt);
                int tw = Math.Max(2, (int)(w * 112.0 / Math.Max(1, Math.Min(w, h))) & ~1), th = Math.Max(2, (int)(h * 112.0 / Math.Max(1, Math.Min(w, h))) & ~1);
                IntPtr t = MF.MediaType(G.Video, G.RGB32); MF.Set2(t, G.FrameSize, tw, th);
                hr = Com.Call(r, 7, Com.N(MediaFile.FirstVideo), null, (void*)t); Com.Release(ref t);
                if (hr < 0) { t = MF.MediaType(G.Video, G.RGB32); hr = Com.Call(r, 7, Com.N(MediaFile.FirstVideo), null, (void*)t); Com.Release(ref t); if (hr < 0) return; }
                for (int i = 0; i < s.Img.Length; i++)
                {
                    PropVariant v = new PropVariant(); v.vt = 20; v.i64 = (long)((i + 0.1) * s.Step * 1e7); Guid z = Guid.Empty; Com.Call(r, 8, &z, &v);
                    IntPtr smp = IntPtr.Zero; uint idx, fl; long ts;
                    for (int k = 0; k < 60 && smp == IntPtr.Zero; k++) { if (Com.Call(r, 9, Com.N(MediaFile.FirstVideo), null, &idx, &fl, &ts, &smp) < 0 || (fl & 3) != 0) break; }
                    if (smp == IntPtr.Zero) continue;
                    IntPtr ct; Com.Call(r, 6, Com.N(MediaFile.FirstVideo), &ct); int ow, oh; MF.U64(ct, G.FrameSize, out ow, out oh); int st = (int)MF.U32(ct, G.DefaultStride, (uint)ow * 4); int orot = (int)MF.U32(ct, G.Rotation, (uint)rot); Com.Release(ref ct);
                    IntPtr b; byte* p; int max, len;
                    if (Com.Call(smp, 41, &b) >= 0)
                    {
                        if (Com.Call(b, 3, &p, &max, &len) >= 0)
                        {
                            BitmapSource bmp = BitmapSource.Create(ow, oh, 96, 96, PixelFormats.Bgr32, null, (IntPtr)p, len, Math.Abs(st)); Com.Call(b, 4);
                            TransformGroup g = new TransformGroup(); double kk = 112.0 / Math.Min(ow, oh); if (kk < 0.9) g.Children.Add(new ScaleTransform(kk, kk));
                            if (st < 0) g.Children.Add(new ScaleTransform(1, -1)); if (orot != 0) g.Children.Add(new RotateTransform(orot));
                            if (g.Children.Count > 0) bmp = new WriteableBitmap(new TransformedBitmap(bmp, g));
                            bmp.Freeze(); s.Img[i] = bmp;
                        }
                        Com.Release(ref b);
                    }
                    Com.Release(ref smp); if (i == 0 || i % 6 == 5) Raise();
                }
            }
            finally { Com.Release(ref r); }
        }

        public static Wave GetWave(string path, double dur, int track = 0)
        {
            lock (waves)
            {
                string key = track == 0 ? path : path + "|" + track; Wave w; if (waves.TryGetValue(key, out w)) return w;
                w = new Wave { Peak = new float[Math.Max(1, (int)(dur * 100) + 200)] }; waves[key] = w;
                Push(audioJobs, delegate
                {
                    try
                    {
                        using (AudioReader r = new AudioReader(path, track))
                        {
                            float[] b = new float[480 * 2];
                            while (!r.Ended && w.Count < w.Peak.Length)
                            { r.Read(b, 0, 480); float m = 0; for (int i = 0; i < b.Length; i += 3) { float v = Math.Abs(b[i]); if (v > m) m = v; } w.Peak[w.Count++] = m; if (w.Count % 6000 == 0) Raise(); }
                        }
                    }
                    finally { w.Done = true; Raise(); }
                }); return w;
            }
        }
        public static void Forget(string path) { lock (strips) strips.Remove(path); lock (waves) waves.Remove(path); }
    }
}

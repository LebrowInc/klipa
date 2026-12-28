// Monta um quadro do projeto na placa de vídeo. Prévia, miniaturas de filtro e exportação passam por aqui.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Klipa
{
    /// <summary>Retângulo do clipe no projeto, em pixels do projeto (centro, tamanho, ângulo).</summary>
    public struct Geom { public double Cx, Cy, W, H, Angle; }

    public static class TextRender
    {
        static Color C(string s, double a) { Color c; try { c = (Color)ColorConverter.ConvertFromString(s); } catch (Exception) { c = Colors.White; } c.A = (byte)(c.A * Math.Max(0, Math.Min(1, a))); return c; }
        /// <param name="em">largura que a caixa pode ter, em corpos da letra; 0 = sem limite, só quebra onde a pessoa quebrou</param>
        internal static FormattedText Format(Clip c, double px, double em)
        {
            FormattedText f = new FormattedText(c.Text.Length == 0 ? " " : c.Upper ? c.Text.ToUpper(CultureInfo.GetCultureInfo("pt-BR")) : c.Text, CultureInfo.GetCultureInfo("pt-BR"), FlowDirection.LeftToRight,
                Letra.Tipo(Letra.De(c.Font), c.Italic ? FontStyles.Italic : FontStyles.Normal, c.Bold ? FontWeights.Bold : FontWeights.Normal), px, Brushes.White, 1.0);
            f.LineHeight = Math.Max(1, px * Math.Max(0.5, c.LineGap) * 1.2);
            f.TextAlignment = c.Align == 0 ? TextAlignment.Left : c.Align == 2 ? TextAlignment.Right : TextAlignment.Center;
            double all = f.WidthIncludingTrailingWhitespace, most = em > 0 ? Math.Max(px, em * px - 2 * Pad(c, px)) : 30000; if (all > most) { f.MaxTextWidth = most; all = Math.Min(most, f.Width); }
            f.MaxTextWidth = Math.Max(1, Math.Min(30000, all + 2));
            return f;
        }
        /// <summary>Quantas letras já apareceram, nas animações de digitar e apagar; -1 = todas.</summary>
        public static int Shown(Clip c, double t)
        {
            if (c.Kind != MediaKind.Text) return -1; int len = c.Text.Length; double k = 1;
            if (c.AnimIn == Catalog.Typing) k = Math.Min(k, (t - c.Start) / Math.Max(0.05, Math.Min(c.AnimInDur, c.Dur))); if (c.AnimOut == Catalog.Typing) k = Math.Min(k, (c.End - t) / Math.Max(0.05, Math.Min(c.AnimOutDur, c.Dur)));
            return k >= 1 ? -1 : (int)Math.Floor(Math.Max(0, k) * (len + 0.999));
        }
        /// <summary>Qual palavra da legenda está sendo dita; -1 se tanto faz ou se nenhuma foi dita ainda.</summary>
        public static int Word(Clip c, double t) { if (c.WordFx == 0 || c.Words == null) return -1; double r = t - c.Start + 1e-6; int n = -1; foreach (Dita w in c.Words) if (w.A <= r) n++; else break; return Math.Max(n, 0); }
        /// <summary>Onde a palavra número n começa e quantas letras tem.</summary>
        static bool Find(string s, int n, out int at, out int len) { at = len = 0; for (int i = 0; i < s.Length; ) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; int a = i; while (i < s.Length && !char.IsWhiteSpace(s[i])) i++; if (i > a && n-- == 0) { at = a; len = i - a; return true; } } return false; }
        static double Pad(Clip c, double px) { return px * 0.35 + c.StrokeW * px * 0.12; }
        public static Size Measure(Clip c, double px, double em = 0) { FormattedText f = Format(c, px, em); double p = Pad(c, px); return new Size(Math.Ceiling(f.MaxTextWidth + p * 2), Math.Ceiling(f.Height + p * 2)); }
        public static BitmapSource Render(Clip c, double px) { return Render(c, px, -1); }
        public static BitmapSource Render(Clip c, double px, int letters, double em = 0, int word = -1)
        {
            FormattedText f = Format(c, px, em); double p = Pad(c, px); Size s = Measure(c, px, em);
            int w = (int)Math.Min(8192, s.Width), h = (int)Math.Min(8192, s.Height);
            DrawingVisual v = new DrawingVisual();
            using (DrawingContext d = v.RenderOpen())
            {
                if (c.BoxAlpha > 0) d.DrawRoundedRectangle(new SolidColorBrush(C(c.Box, c.BoxAlpha)), null, new Rect(p * 0.35, p * 0.35, w - p * 0.7, h - p * 0.7), px * 0.18, px * 0.18);
                Geometry g = f.BuildGeometry(new Point(p, p));
                int wa = 0, wn = 0; Geometry now = word >= 0 && Find(c.Text, word, out wa, out wn) ? f.BuildHighlightGeometry(new Point(p, p), wa, wn) : null; if (now != null && c.WordFx == 3) { letters = wa + wn; now = null; } Color ink = C(c.WordInk, 1);
                if (now != null && c.WordFx == 2) { Rect r = now.Bounds; double high = f.Baseline * 1.02, up = r.Y + (r.Height - high) / 2; d.DrawRoundedRectangle(new SolidColorBrush(ink), null, new Rect(r.X - px * 0.13, up, r.Width + px * 0.26, high + px * 0.1), px * 0.14, px * 0.14); }
                if (letters >= 0) { Geometry on = letters == 0 ? null : f.BuildHighlightGeometry(new Point(p, p), 0, Math.Min(letters, c.Text.Length)); d.PushClip(on ?? Geometry.Empty); }
                if (c.Shadow > 0)
                    for (int i = 3; i >= 1; i--)
                    {
                        Color sc = Colors.Black; sc.A = (byte)(70 * c.Shadow); double o = px * 0.022 * i;
                        d.PushTransform(new TranslateTransform(o * 0.7, o)); d.DrawGeometry(new SolidColorBrush(sc), new Pen(new SolidColorBrush(sc), px * 0.02 * i) { LineJoin = PenLineJoin.Round }, g); d.Pop();
                    }
                if (c.StrokeW > 0) d.DrawGeometry(null, new Pen(new SolidColorBrush(C(c.Stroke, 1)), px * 0.24 * c.StrokeW) { LineJoin = PenLineJoin.Round }, g);
                d.DrawGeometry(new SolidColorBrush(C(c.Fill, 1)), null, g);
                if (now != null) { Color over = c.WordFx == 1 ? ink : ink.R * 0.3 + ink.G * 0.59 + ink.B * 0.11 > 140 ? Color.FromRgb(17, 17, 17) : Colors.White; d.PushClip(now); if (c.WordFx == 2 && c.StrokeW > 0) d.DrawGeometry(null, new Pen(new SolidColorBrush(ink), px * 0.24 * c.StrokeW) { LineJoin = PenLineJoin.Round }, g); d.DrawGeometry(new SolidColorBrush(over), null, g); d.Pop(); }
            }
            RenderTargetBitmap b = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32); b.Render(v); return b;
        }
    }

    public sealed class Compositor : IDisposable
    {
        public readonly Gpu Gpu; public Tex Canvas; public int SrcLimit; public bool HwDecode = true; public string LastError; public bool Final; /* exportação: arquivo original, sem auxílios de tela */
        readonly Dictionary<string, VideoReader> readers = new Dictionary<string, VideoReader>();
        readonly Dictionary<string, ManualResetEvent> warming = new Dictionary<string, ManualResetEvent>();
        sealed class Still { public Tex Tex; public string Key; public int Use; }
        readonly Dictionary<string, Still> stills = new Dictionary<string, Still>();
        readonly Dictionary<string, int> bad = new Dictionary<string, int>();
        Tex mosaic, blurA, blurB, under, mini, sideA, sideB;
        /// <summary>Imagens feitas pelo próprio programa (caminho "klipa:nome"), usadas nas amostras.</summary>
        public static readonly Dictionary<string, BitmapSource> Own = new Dictionary<string, BitmapSource>();

        public Compositor(Gpu g) { Gpu = g; }

        // ---------- geometria, usada também pelas alças na tela ----------
        public static double TextPx(Project p, Clip c) { return Math.Max(4, c.Size * Math.Min(p.W, p.H) / 1080.0); }
        /// <summary>Até onde vai a linha de um texto antes de quebrar sozinha, em corpos da letra.</summary>
        public static double TextRoom(Project p, Clip c) { return c.Wrap <= 0 || p == null ? 0 : c.Wrap * p.W / TextPx(p, c); }
        public static Geom GeomOf(Project p, Clip c, double t)
        {
            Geom g = new Geom(); double w, h;
            if (c.Kind == MediaKind.Text) { Size s = TextRender.Measure(c, TextPx(p, c), TextRoom(p, c)); w = s.Width; h = s.Height; }
            else if (c.Livre) { w = Math.Max(2, p.W * c.LW); h = Math.Max(2, p.H * c.LH); }
            else if (c.IsFx) { w = p.W; h = p.H; }
            else
            {
                w = Math.Max(1, c.SrcW * Math.Max(0.02, 1 - c.CropL - c.CropR)); h = Math.Max(1, c.SrcH * Math.Max(0.02, 1 - c.CropT - c.CropB));
                double k = c.Fit == FitMode.Preencher ? Math.Max(p.W / w, p.H / h) : Math.Min(p.W / w, p.H / h); w *= k; h *= k;
            }
            double sc = Math.Max(0.001, c.Val("Scale", t));
            g.W = w * sc; g.H = h * sc; g.Cx = p.W * (0.5 + c.Val("X", t)); g.Cy = p.H * (0.5 + c.Val("Y", t)); g.Angle = c.Val("Angle", t); return g;
        }

        // ---------- fontes ----------
        string Src(string path) { return Final ? path : Proxy.Use(path, SrcLimit); }
        VideoReader Reader(Clip c, double st)
        {
            string path = Src(c.Path);
            ManualResetEvent ev;
            lock (readers) warming.TryGetValue(c.Id, out ev);
            if (ev != null) ev.WaitOne(8000);
            lock (readers)
            {
                VideoReader r;
                if (readers.TryGetValue(c.Id, out r))
                {
                    if (r.Path == path) return r;
                    r.Dispose(); readers.Remove(c.Id);
                }
                // corte seco no mesmo arquivo: aproveita o leitor que já está naquele ponto
                foreach (var kv in readers) if (kv.Value.Path == path && kv.Value.Near(st) && Environment.TickCount - kv.Value.LastUse > 0 && !activeIds.Contains(kv.Key)) { r = kv.Value; readers.Remove(kv.Key); readers[c.Id] = r; return r; }
                int when; if (bad.TryGetValue(c.Path, out when) && Environment.TickCount - when < 5000) return null;
            }
            try { VideoReader n = new VideoReader(path, Gpu, HwDecode, SrcLimit); lock (readers) readers[c.Id] = n; Trim(); return n; }
            catch (Exception e) { LastError = c.Name + ": " + e.Message; Log.Write("abrir vídeo", e); lock (readers) bad[c.Path] = Environment.TickCount; return null; }
        }
        readonly HashSet<string> activeIds = new HashSet<string>();

        void Trim()
        {
            lock (readers)
                while (readers.Count > 8)
                {
                    string old = null; long best = long.MaxValue;
                    foreach (var kv in readers) if (!activeIds.Contains(kv.Key) && !warming.ContainsKey(kv.Key) && kv.Value.LastUse < best) { best = kv.Value.LastUse; old = kv.Key; }
                    if (old == null) return; readers[old].Dispose(); readers.Remove(old);
                }
        }

        /// <summary>Abre com antecedência os vídeos que começam logo adiante, para o corte não engasgar.</summary>
        public void Warm(Project p, double t)
        {
            foreach (Track tr in p.Tracks) if (!tr.Audio && !tr.Hidden)
                    foreach (Clip c in tr.Clips)
                    {
                        if (c.Kind != MediaKind.Video || c.Start < t - 5 || c.Start > t + 6.6) continue; Clip from = p.Joint(c); double begin = c.Start - (from == null ? 0 : Project.Half(from, c)); if (begin <= t || begin > t + 1.6) continue; // com transição, este vídeo aparece antes do corte
                        Clip prev = from != null ? null : tr.Clips.FirstOrDefault(x => x != c && x.Path == c.Path && Math.Abs(x.End - c.Start) < 0.01 && Math.Abs(x.SrcTime(x.End) - c.In) < 0.05);
                        if (prev != null) continue;
                        lock (readers) { if (readers.ContainsKey(c.Id) || warming.ContainsKey(c.Id) || bad.ContainsKey(c.Path)) continue; warming[c.Id] = new ManualResetEvent(false); }
                        Clip k = c; double first = c.SrcNear(begin);
                        ThreadPool.QueueUserWorkItem(delegate
                        {
                            try { VideoReader r = new VideoReader(Src(k.Path), Gpu, HwDecode, SrcLimit); r.Go(first, null); lock (readers) { if (disposed) r.Dispose(); else readers[k.Id] = r; } }
                            catch (Exception e) { Log.Write("preparar vídeo", e); }
                            lock (readers) { ManualResetEvent ev = warming[k.Id]; warming.Remove(k.Id); ev.Set(); }
                        });
                    }
        }
        bool disposed;

        Tex StillTex(Clip c, double t0, double scale, Project p)
        {
            string key = c.Path; double px = 0; int letters = TextRender.Shown(c, t0), word = TextRender.Word(c, t0);
            if (c.Kind == MediaKind.Text)
            {
                px = TextPx(p, c) * scale * Math.Min(3, Math.Max(0.25, c.Keyed("Scale") ? c.Keys["Scale"].Max(k => k.V) : c.Scale)); px = Math.Min(700, Math.Max(4, px));
                key = c.Text + "|" + c.Font + "|" + px.ToString("0.0") + c.Fill + c.Stroke + c.Box + c.StrokeW + "|" + c.Shadow + "|" + c.BoxAlpha + "|" + c.LineGap + c.Bold + c.Italic + c.Upper + c.Align + "|" + c.WordFx + c.WordInk + word + "|" + letters + "|" + TextRoom(p, c).ToString("0.000");
            }
            int fw = 0, fh = 0; if (c.Forma != null) { double big = scale * Math.Min(4, Math.Max(.1, c.Keyed("Scale") ? c.Keys["Scale"].Max(k => k.V) : c.Scale)), lim = 4096 / Math.Max(p.W * c.LW, p.H * c.LH); big = Math.Min(big, lim); fw = Math.Max(2, (int)Math.Round(p.W * c.LW * big)); fh = Math.Max(2, (int)Math.Round(p.H * c.LH * big)); px = Math.Min(p.W, p.H) * big; key = c.Path + "|" + fw + "x" + fh + "|" + c.Fill + c.Box + "|" + c.BoxAlpha + "|" + c.StrokeW + "|" + c.Shadow + "|" + c.Corner; }
            Still s;
            if (stills.TryGetValue(c.Id, out s) && s.Key == key) { s.Use = Environment.TickCount; return s.Tex; }
            int when; if (bad.TryGetValue(key, out when) && Environment.TickCount - when < 5000) return null;
            try
            {
                BitmapSource b = c.Kind == MediaKind.Text ? TextRender.Render(c, px, letters, TextRoom(p, c), word) : c.Forma != null ? Formas.Desenho(c, fw, fh, px) : c.Path.StartsWith("klipa:") ? Own[c.Path] : MediaFile.LoadImage(c.Path, 8192);
                int w = b.PixelWidth, h = b.PixelHeight; byte[] d = new byte[w * h * 4]; b.CopyPixels(d, w * 4, 0);
                Tex t = Gpu.Create(w, h, Gpu.BGRA, false, false);
                unsafe { fixed (byte* q = d) Gpu.Upload(t, (IntPtr)q, w * 4); }
                if (s != null) s.Tex.Dispose();
                stills[c.Id] = new Still { Tex = t, Key = key, Use = Environment.TickCount };
                if (stills.Count > 40) { string old = stills.OrderBy(k => k.Value.Use).First().Key; stills[old].Tex.Dispose(); stills.Remove(old); }
                return t;
            }
            catch (Exception e) { LastError = c.Name + ": " + e.Message; Log.Write("imagem ou texto", e); bad[key] = Environment.TickCount; return null; }
        }

        // ---------- GIF que se mexe ----------
        sealed class Moving { public Gif G; public Tex Tex; public int Shown = -1, Use; public string Path; } readonly Dictionary<string, Moving> gifs = new Dictionary<string, Moving>();
        Tex GifTex(Clip c, double t)
        {
            if (c.Kind != MediaKind.Image || !c.Path.EndsWith(".gif", StringComparison.OrdinalIgnoreCase)) return null; Moving m; if (!gifs.TryGetValue(c.Id, out m) || m.Path != c.Path)
            {
                if (m != null && m.Tex != null) m.Tex.Dispose(); gifs[c.Id] = m = new Moving { Path = c.Path, G = Gif.Open(c.Path) }; if (gifs.Count > 12) { string old = gifs.Where(k => k.Value != m).OrderBy(k => k.Value.Use).First().Key; if (gifs[old].Tex != null) gifs[old].Tex.Dispose(); gifs.Remove(old); }
            }
            m.Use = Environment.TickCount; if (m.G == null) return null; int i = m.G.At(Math.Max(0, c.SrcTime(t))); if (i == m.Shown) return m.Tex;
            try { uint[] b = m.G.Frame(i); Gpu.Ensure(ref m.Tex, m.G.W, m.G.H, Gpu.BGRA, false); unsafe { fixed (uint* q = b) Gpu.Upload(m.Tex, (IntPtr)q, m.G.W * 4); } m.Shown = i; return m.Tex; } catch (Exception e) { Log.Write("GIF", e); m.G = null; return null; }
        }

        // ---------- câmera lenta lisa ----------
        readonly Tex[] sa = new Tex[6], sb = new Tex[6], sm = new Tex[6], sf = new Tex[6]; string pair; sealed class Mid { public Tex Tex; public int Use; } readonly Dictionary<string, Mid> mids = new Dictionary<string, Mid>();
        /// <summary>Em câmera lenta, desenha o quadro que a câmera não gravou: segue o que se moveu entre os dois vizinhos.</summary>
        Tex Between(Clip c, VideoReader r, Tex now, double st, double t)
        {
            if (now == null || !c.Smooth || c.Frozen || c.SpeedAt(t) > 0.95) return now; double part; Tex to = r.Ahead(st, out part); if (to == null || part < 0.03) return now; if (part > 0.97) return to;
            Mid o; if (!mids.TryGetValue(c.Id, out o)) mids[c.Id] = o = new Mid(); o.Use = Environment.TickCount; if (mids.Count > 6) { string old = mids.Where(k => k.Value != o).OrderBy(k => k.Value.Use).First().Key; mids[old].Tex.Dispose(); mids.Remove(old); }
            Gpu.Ensure(ref o.Tex, now.W, now.H, Gpu.BGRA, true); float[] f = new float[16]; f[0] = 2; f[3] = -2; f[10] = (float)part; if (!Gpu.Hardware) { Gpu.Target(o.Tex); Gpu.Draw("Mistura", f, now, to, Blend.None); return o.Tex; }
            string key = c.Id + "|" + r.Path + "|" + r.CurTime.ToString("R") + "|" + now.W; double k0 = Math.Min(1, 640.0 / Math.Max(now.W, now.H)); int top = 0; Tex[] a = { now, to };
            for (int i = 0; i < sa.Length; i++)
            {
                int w = Math.Max(8, (int)(now.W * k0) >> i), h = Math.Max(8, (int)(now.H * k0) >> i); if (i > 0 && Math.Max(w, h) < 24) break; top = i; if (sa[i] != null && (sa[i].W != w || sa[i].H != h)) pair = null; Gpu.Ensure(ref sa[i], w, h, Gpu.BGRA, true); Gpu.Ensure(ref sb[i], w, h, Gpu.BGRA, true); Gpu.Ensure(ref sm[i], w, h, 10, true); if (pair == key) continue;
                for (int s = 0; s < 2; s++) { Tex from = i == 0 ? a[s] : s == 0 ? sa[i - 1] : sb[i - 1]; f[8] = 0.25f / w; f[9] = 0.25f / h; Gpu.Target(s == 0 ? sa[i] : sb[i]); Gpu.Draw("Menor", f, from, null, Blend.None); }
            }
            pair = key; for (int i = top; i >= 0; i--)
            {
                f[8] = 1f / sm[i].W; f[9] = 1f / sm[i].H; Gpu.Ensure(ref sf[i], sm[i].W, sm[i].H, 10, true); for (int k = 0; k < (i == 0 ? 3 : 1); k++) // na maior, mais duas voltas em frações de ponto
                { Tex from = k > 0 ? sm[i] : i == top ? null : sm[i + 1]; f[11] = from == null ? 0 : 1; f[12] = from == null ? 3 : 1; f[13] = k == 0 ? 1 : k == 1 ? 0.5f : 0.25f; Gpu.Target(sf[i]); Gpu.Draw("Mover", f, sa[i], sb[i], Blend.None, from); Gpu.Target(sm[i]); Gpu.Draw("Alisar", f, sf[i], null, Blend.None); }
            }
            f[14] = 1f / now.W; f[15] = 1f / now.H; Gpu.Target(o.Tex); Gpu.Draw("Meio", f, now, to, Blend.None, sm[0]); return o.Tex;
        }

        // ---------- desenho ----------
        Tex MakeBlur(Tex src, double amt, bool alpha)
        {
            double k = Math.Min(1, 420.0 / Math.Max(src.W, src.H)); int w = Math.Max(2, (int)(src.W * k)), h = Math.Max(2, (int)(src.H * k));
            Gpu.Ensure(ref blurA, w, h, Gpu.BGRA, true); Gpu.Ensure(ref blurB, w, h, Gpu.BGRA, true);
            float[] c = new float[16]; c[0] = 2; c[3] = -2; c[10] = c[11] = 1; c[12] = alpha ? 1 : 0; c[13] = 1;
            Gpu.Target(blurA); Gpu.Draw("Copy", c, src, null, Blend.None); c[12] = 1;
            int n = amt > 0.5 ? 3 : 2;
            for (int i = 0; i < n; i++)
            {
                double r = (0.4 + amt * 5) * (1 + i * 0.7) / n;
                c[8] = (float)(r / w); c[9] = 0; Gpu.Target(blurB); Gpu.Draw("Blur", c, blurA, null, Blend.None);
                c[8] = 0; c[9] = (float)(r / h); Gpu.Target(blurA); Gpu.Draw("Blur", c, blurB, null, Blend.None);
            }
            return blurA;
        }

        static double Ease(double x) { x = Math.Max(0, Math.Min(1, x)); return 1 - Math.Pow(1 - x, 3); }
        /// <summary>Passa um pouco do ponto e volta, como mola.</summary>
        static double Spring(double x) { x = Math.Max(0, Math.Min(1, x)); return 1 - Math.Exp(-5.5 * x) * Math.Cos(x * 11) * (1 - x); }
        static double Bounce(double x) { x = Math.Max(0, Math.Min(1, x)); const double n = 7.5625, d = 2.75; if (x < 1 / d) return n * x * x; if (x < 2 / d) { x -= 1.5 / d; return n * x * x + 0.75; } if (x < 2.5 / d) { x -= 2.25 / d; return n * x * x + 0.9375; } x -= 2.625 / d; return n * x * x + 0.984375; }
        static double Noise(double x) { double i = Math.Floor(x), f = x - i; f = f * f * (3 - 2 * f); return H(i) * (1 - f) + H(i + 1) * f; }
        static double H(double n) { double v = Math.Sin(n * 127.1 + 311.7) * 43758.5453; return (v - Math.Floor(v)) * 2 - 1; }

        public static float[] Rgb(string s) { Color c; try { c = (Color)ColorConverter.ConvertFromString(s); } catch (Exception) { c = Colors.Black; } return new[] { c.R / 255f, c.G / 255f, c.B / 255f }; }
        /// <summary>Roda de cor (x, y em -1..1) para deslocamento RGB.</summary>
        public static double[] Wheel(double x, double y)
        {
            double s = Math.Min(1, Math.Sqrt(x * x + y * y)), a = Math.Atan2(y, x); double[] r = new double[3]; double m = 0;
            for (int i = 0; i < 3; i++) { r[i] = Math.Cos(a - i * 2.0943951) * s; m += r[i] / 3; }
            for (int i = 0; i < 3; i++) r[i] -= m; return r;
        }

        /// <param name="cutIn">há uma transição neste lado: ela toma o lugar da animação de entrada (e cutOut, da de saída)</param>
        void DrawClip(Project p, Clip c, double t, Tex target, Tex src, double k, bool cutIn = false, bool cutOut = false)
        {
            Geom g = GeomOf(p, c, t), g0 = g; double op = Math.Max(0, Math.Min(1, c.Val("Opacity", t))), blur = c.FxAmt("blur"), wipe = 0, flash = 0;
            double local = t - c.Start, left = c.End - t;
            for (int side = 0; side < 2; side++)
            {
                int an = side == 0 ? (cutIn ? 0 : c.AnimIn) : cutOut ? 0 : c.AnimOut; if (an == 0) continue;
                double len = Math.Max(0.02, Math.Min(side == 0 ? c.AnimInDur : c.AnimOutDur, c.Dur)); double x = (side == 0 ? local : left) / len; if (x >= 1) continue;
                double e = Ease(x), o = 1 - e;
                switch (an)
                {
                    case 1: op *= Math.Max(0, Math.Min(1, x)); break;
                    case 2: g.Cx -= o * (p.W + g.W) / 2; break;
                    case 3: g.Cx += o * (p.W + g.W) / 2; break;
                    case 4: g.Cy -= o * (p.H + g.H) / 2; break;
                    case 5: g.Cy += o * (p.H + g.H) / 2; break;
                    case 6: g.W *= 0.3 + 0.7 * e; g.H *= 0.3 + 0.7 * e; op *= Math.Min(1, x * 2); break;
                    case 7: g.W *= 1 + 0.8 * o; g.H *= 1 + 0.8 * o; op *= Math.Min(1, x * 2); break;
                    case 8: g.Angle += -120 * o; g.W *= e; g.H *= e; op *= Math.Min(1, x * 3); break;
                    case 9: wipe = Math.Max(wipe, 1 - x); break;
                    case 10: blur = Math.Max(blur, o); op *= Math.Min(1, x * 2); break;
                    case 11: flash = Math.Max(flash, 1 - x); break;
                    case 12: g.Cy -= (1 - Bounce(x)) * (g.Cy + g.H / 2); break;
                    case 13: if (c.Kind != MediaKind.Text) wipe = Math.Max(wipe, 1 - x); break;
                    case 14: g.W *= Math.Max(0.001, Math.Sin(e * Math.PI / 2)); g.H *= 0.85 + 0.15 * e; op *= Math.Min(1, x * 4); break;
                    case 15: { double s = Math.Max(0.001, Spring(x)); g.W *= s; g.H *= s; op *= Math.Min(1, x * 6); break; }
                    case 16: g.Cx -= o * Math.Min(p.W, p.H) * .14; op *= Math.Min(1, x * 1.6); break;
                    case 17: g.Cy += o * Math.Min(p.W, p.H) * .14; op *= Math.Min(1, x * 1.6); break;
                    case 18: g.Cy -= o * Math.Min(p.W, p.H) * .14; op *= Math.Min(1, x * 1.6); break;
                    case 19: { double s = x < .55 ? 1 + 1.9 * Math.Pow(1 - x / .55, 2) : 1 - .06 * Math.Sin((x - .55) / .45 * Math.PI); g.W *= s; g.H *= s; op *= Math.Min(1, x * 4); break; }
                    case 20: g.W *= 1 + .7 * o; g.H *= 1 + .7 * o; blur = Math.Max(blur, o * 1.4); op *= Math.Min(1, x * 2); break;
                    case 21: g.Cx -= o * (p.W + g.W) / 2; g.Angle -= 360 * o; break;
                    case 22: g.Angle += 38 * Math.Pow(1 - x, 1.6) * Math.Cos(x * 13); op *= Math.Min(1, x * 5); break;
                    case 23: g.H *= Math.Max(0.001, Math.Sin(e * Math.PI / 2)); g.W *= 0.9 + 0.1 * e; op *= Math.Min(1, x * 4); break;
                    case 24: g.W *= 1 + 2.4 * o; g.H *= Math.Max(.02, e); op *= Math.Min(1, x * 3); break;
                    case 25: g.H *= 1 + 1.6 * o; g.W *= Math.Max(.02, e); op *= Math.Min(1, x * 3); break;
                    case 26: op *= x > .8 ? 1 : x < .06 ? 0 : x < .13 ? .9 : x < .26 ? .08 : x < .34 ? .7 : x < .5 ? .15 : x < .58 ? 1 : x < .66 ? .4 : .85; break;
                    case 27: g.Cx += Noise(x * 31) * Math.Min(p.W, p.H) * .09 * (1 - x); g.Cy += Noise(x * 31 + 40) * Math.Min(p.W, p.H) * .09 * (1 - x); g.Angle += Noise(x * 23 + 80) * 9 * (1 - x); op *= Math.Min(1, x * 6); break;
                    case 28: g.Cy += (1 - Spring(x)) * (p.H + g.H) / 2; break;
                    case 29: g.Cx -= (1 - Spring(x)) * (p.W + g.W) / 2; break;
                    case 30: { double r = o * Math.Min(p.W, p.H) * .45; g.Cx += Math.Sin(o * 7) * r; g.Cy -= Math.Cos(o * 7) * r; g.Angle += 400 * o; g.W *= Math.Max(.001, e); g.H *= Math.Max(.001, e); op *= Math.Min(1, x * 3); break; }
                    case 31: g.W *= 1 + .45 * o; g.H *= 1 + .45 * o; flash = Math.Max(flash, 1 - x); op *= Math.Min(1, x * 8); break;
                }
            }
            switch (c.AnimLoop)
            {
                case 1: g.Cy += Math.Sin(local * 2.4) * Math.Min(p.W, p.H) * 0.018; break;
                case 2: { double s = 1 + 0.06 * Math.Sin(local * 5.2); g.W *= s; g.H *= s; break; }
                case 3: g.Angle += Math.Sin(local * 3.6) * 5; break;
                case 4: g.Cx += Noise(local * 14) * Math.Min(p.W, p.H) * 0.008; g.Cy += Noise(local * 14 + 40) * Math.Min(p.W, p.H) * 0.008; g.Angle += Noise(local * 11 + 80) * 1.5; break;
                case 5: op *= 0.6 + 0.4 * Math.Cos(local * 6.5); break;
                case 6: g.Angle += Math.Sin(local * 6) * 7; g.Cy -= Math.Abs(Math.Sin(local * 6)) * Math.Min(p.W, p.H) * 0.025; break;
                case 7: { double s = 1 + .03 * Math.Sin(local * 1.7); g.W *= s; g.H *= s; break; }
                case 8: { double b = local % 1.1, s = 1 + .11 * Math.Exp(-b * 9) + (b > .24 ? .07 * Math.Exp(-(b - .24) * 9) : 0); g.W *= s; g.H *= s; break; }
                case 9: g.Cx += Math.Sin(local * 1.9) * Math.Min(p.W, p.H) * .045; break;
                case 10: g.Angle += local * 45; break;
                case 11: g.Cx += Math.Cos(local * 2.2) * Math.Min(p.W, p.H) * .03; g.Cy += Math.Sin(local * 2.2) * Math.Min(p.W, p.H) * .03; break;
                case 12: { double s = 1 + .2 * local / Math.Max(.1, c.Dur); g.W *= s; g.H *= s; break; }
                case 13: { double s = 1.2 - .2 * local / Math.Max(.1, c.Dur); g.W *= s; g.H *= s; break; }
                case 14: { double n = Noise(Math.Floor(local * 17) * 3.7), m = Noise(local * .8 + 20); if (m > -.55) op *= n > .1 ? .25 : n > -.25 ? .7 : 1; break; }
            }
            if (c.Stab > 0 && c.Kind == MediaKind.Video)
            {
                double dx, dy, z; if (Stabilizer.Offset(c.Path, c.SrcTime(t), c.Stab, out dx, out dy, out z)) { double an = g.Angle * Math.PI / 180, ox = dx * g.W, oy = dy * g.H; g.Cx += ox * Math.Cos(an) - oy * Math.Sin(an); g.Cy += ox * Math.Sin(an) + oy * Math.Cos(an); g.W *= z; g.H *= z; }
            }
            double shake = c.FxAmt("shake"), pulse = c.FxAmt("pulse");
            if (shake > 0) { g.Cx += Noise(t * 9) * p.W * 0.02 * shake; g.Cy += Noise(t * 9 + 50) * p.H * 0.02 * shake; g.Angle += Noise(t * 7 + 90) * 1.6 * shake; g.W *= 1 + 0.05 * shake; g.H *= 1 + 0.05 * shake; }
            double hand = c.FxAmt("hand"); if (hand > 0) { g.Cx += (Noise(t * 0.9 + 11) + 0.35 * Noise(t * 2.6 + 31)) * p.W * 0.014 * hand; g.Cy += (Noise(t * 0.8 + 57) + 0.35 * Noise(t * 2.9 + 71)) * p.H * 0.018 * hand; g.Angle += Noise(t * 0.7 + 93) * 0.9 * hand; g.W *= 1 + 0.06 * hand; g.H *= 1 + 0.06 * hand; }
            if (pulse > 0) { double b = Math.Pow(1 - ((t * 2) % 1), 3) * 0.12 * pulse; g.W *= 1 + b; g.H *= 1 + b; }
            if (op <= 0.001 || g.W < 0.5 || g.H < 0.5) return;

            bool alpha = c.Kind != MediaKind.Video && !c.IsFx; double glow = c.FxAmt("glow"), focus = c.FxAmt("focus"), tilt = c.FxAmt("tilt"); Tex bl = null;
            if (c.Fit == FitMode.FundoDesfocado && c.Pic)
            {
                bl = MakeBlur(src, 0.9, alpha);
                Clip bg = new Clip { Kind = c.Kind, SrcW = c.SrcW, SrcH = c.SrcH, Rot = c.Rot, Fit = FitMode.Preencher, CropL = c.CropL, CropR = c.CropR, CropT = c.CropT, CropB = c.CropB, FlipH = c.FlipH, FlipV = c.FlipV, Filter = c.Filter, FilterAmt = c.FilterAmt, Lut = c.Lut, Start = c.Start, Dur = c.Dur, Scale = 1.08 };
                bg.Color = new Dictionary<string, double>(c.Color); bg.Color["exp"] = Math.Max(-1, c.Col("exp") - 0.45);
                Quad(p, bg, t, GeomOf(p, bg, t), target, src, bl, k, op * (1 - wipe), 1, 0, 0, 0, alpha);
            }
            if (blur > 0.001 || glow > 0.001 || focus > 0.001 || tilt > 0.001 || c.FxAmt("halo") > 0.001 || c.FxAmt("mist") > 0.001) bl = MakeBlur(src, blur > 0.001 ? blur : focus > 0.001 ? 0.3 + 0.4 * focus : tilt > 0.001 ? 0.25 + 0.3 * tilt : 0.45, alpha);
            if (!Passes(c)) { Quad(p, c, t, g, target, src, bl, k, op, blur, glow, wipe, flash, alpha); return; }
            // Efeitos com programa próprio: o clipe é montado reto numa imagem só dele, passa por cada efeito, e só o resultado vai para o lugar, com canto, mistura e animação.
            int w, h; double w0 = g.W * k, h0 = g.H * k, most = Math.Max(target.W, target.H) * 1.5, fold = Math.Min(1, most / Math.Max(w0, h0)); if (g.W != g0.W || g.H != g0.H) fold *= Math.Max(g0.W / g.W, g0.H / g.H); /* crescendo ou encolhendo por animação, a imagem do meio fica do mesmo tamanho */ w = Math.Max(2, (int)Math.Round(w0 * fold)); h = Math.Max(2, (int)Math.Round(h0 * fold)); if (fold != 1 && Math.Max(w, h) > most) { double cut2 = most / Math.Max(w, h); w = Math.Max(2, (int)(w * cut2)); h = Math.Max(2, (int)(h * cut2)); }
            Tex[] two = Pair(w, h); Clip flat = c.Clone(false); flat.Corner = 0; flat.BlendMode = 0; Project one = new Project { W = w, H = h }; Gpu.Target(two[0]); Gpu.Clear(two[0], 0, 0, 0, 0); Quad(one, flat, t, new Geom { Cx = w / 2.0, Cy = h / 2.0, W = w, H = h }, two[0], src, bl, 1, 1, blur, glow, 0, 0, alpha);
            int at = 0; foreach (KeyValuePair<string, double> fx in c.Fx)
            {
                Efeitos.Item e = fx.Value > 0.001 ? Efeitos.Of(fx.Key) : null; if (e == null) continue; Tex soft = e.Blur ? MakeBlur(two[at], 0.8, true) : null; float[] f = new float[Gpu.ConstCount]; f[0] = 2; f[3] = -2; f[8] = (float)Math.Min(1, fx.Value); f[9] = (float)Math.Max(0, local); f[10] = (float)w / h; f[11] = (float)c.Dur; f[12] = w; f[13] = h; f[14] = 1f / w; f[15] = 1f / h;
                Gpu.Target(two[1 - at]); Gpu.Draw("E_" + e.Id, f, two[at], soft, Blend.None); at = 1 - at;
            }
            Quad(p, new Clip { Kind = MediaKind.Image, SrcW = w, SrcH = h, Start = c.Start, Dur = c.Dur, Corner = c.Corner, BlendMode = c.BlendMode }, t, g, target, two[at], null, k, op, 0, 0, wipe, flash, true);
        }
        // ---- áreas: o pedaço da imagem que já está pronta volta por cima dela, tratado ----
        readonly Dictionary<string, Tex> solid = new Dictionary<string, Tex>();
        Tex Solid(string ink)
        {
            Tex t; if (solid.TryGetValue(ink, out t)) return t; if (solid.Count > 12) { foreach (Tex x in solid.Values) x.Dispose(); solid.Clear(); } float[] q = Rgb(ink); byte[] b = new byte[16]; for (int i = 0; i < 4; i++) { b[i * 4] = (byte)(q[2] * 255); b[i * 4 + 1] = (byte)(q[1] * 255); b[i * 4 + 2] = (byte)(q[0] * 255); b[i * 4 + 3] = 255; } t = Gpu.Create(2, 2, Gpu.BGRA, false, false); unsafe { fixed (byte* z = b) Gpu.Upload(t, (IntPtr)z, 8); } solid[ink] = t; return t;
        }
        void DrawArea(Project p, Clip c, double t, Tex target, Tex src, double k)
        {
            Geom g = GeomOf(p, c, t); g.Angle = 0; double op = Math.Max(0, Math.Min(1, c.Val("Opacity", t))), local = t - c.Start, left = c.End - t, amt = Math.Max(0, Math.Min(1, c.FilterAmt)); if (c.AnimIn != 0 && c.AnimInDur > 0) op *= Math.Min(1, Math.Max(0, local / c.AnimInDur)); if (c.AnimOut != 0 && c.AnimOutDur > 0) op *= Math.Min(1, Math.Max(0, left / c.AnimOutDur)); if (op <= .001) return; op = op * op * (3 - 2 * op);
            Func<double, Clip> plain = r => new Clip { Kind = MediaKind.Effect, Fit = FitMode.Preencher, Start = c.Start, Dur = c.Dur, Corner = r };
            if (c.Area == "destaque") { Clip dim = plain(0); dim.Color["exp"] = -amt * 1.6; dim.Color["sat"] = -amt * .5; Quad(p, dim, t, new Geom { Cx = p.W / 2.0, Cy = p.H / 2.0, W = p.W, H = p.H }, target, src, null, k, op, 0, 0, 0, 0, false); }
            if (c.StrokeW > .001) { double z = c.StrokeW * .03 * Math.Min(p.W, p.H); Quad(p, plain(c.Corner), t, new Geom { Cx = g.Cx, Cy = g.Cy, W = g.W + z, H = g.H + z }, target, Solid(c.Stroke), null, k, op, 0, 0, 0, 0, false); }
            // fora do quadro não há imagem: a parte de fora fica sem desenho
            double x0 = g.Cx - g.W / 2, x1 = g.Cx + g.W / 2, y0 = g.Cy - g.H / 2, y1 = g.Cy + g.H / 2; if (c.Area != "lupa") { x0 = Math.Max(0, x0); y0 = Math.Max(0, y0); x1 = Math.Min(p.W, x1); y1 = Math.Min(p.H, y1); } if (x1 - x0 < 1 || y1 - y0 < 1) return; Geom q = new Geom { Cx = (x0 + x1) / 2, Cy = (y0 + y1) / 2, W = x1 - x0, H = y1 - y0 }; Clip a = plain(c.Corner);
            if (c.Area == "lupa") { double f = 1 / (1.2 + amt * 3.8), hw = q.W * f / 2, hh = q.H * f / 2, cx = Math.Max(hw, Math.Min(p.W - hw, q.Cx)), cy = Math.Max(hh, Math.Min(p.H - hh, q.Cy)); x0 = cx - hw; x1 = cx + hw; y0 = cy - hh; y1 = cy + hh; }
            a.CropL = Math.Max(0, x0 / p.W); a.CropR = Math.Max(0, 1 - x1 / p.W); a.CropT = Math.Max(0, y0 / p.H); a.CropB = Math.Max(0, 1 - y1 / p.H); Tex bl = null; double blur = 0; if (c.Area == "borrar") { blur = 1; bl = MakeBlur(src, .15 + amt * 1.6, false); } else if (c.Area == "pixel") { double z = Math.Min(src.W, src.H) * (.012 + amt * .1); float[] f = new float[Gpu.ConstCount]; f[0] = 2; f[3] = -2; f[8] = (float)(src.W / z); f[9] = (float)(src.H / z); Gpu.Ensure(ref mosaic, src.W, src.H, Gpu.BGRA, true); Gpu.Target(mosaic); Gpu.Draw("Mosaico", f, src, null, Blend.None); src = mosaic; } Quad(p, a, t, q, target, src, bl, k, op, blur, 0, 0, 0, false);
        }
        static bool Passes(Clip c) { foreach (KeyValuePair<string, double> f in c.Fx) if (f.Value > 0.001 && Efeitos.Of(f.Key) != null) return true; return false; }
        /// <summary>Duas imagens do mesmo tamanho para um efeito ler de uma e escrever na outra. Guarda as dos últimos tamanhos usados.</summary>
        readonly List<Tex[]> pairs = new List<Tex[]>();
        Tex[] Pair(int w, int h)
        {
            for (int i = 0; i < pairs.Count; i++) if (pairs[i][0].W == w && pairs[i][0].H == h) { Tex[] a = pairs[i]; pairs.RemoveAt(i); pairs.Add(a); return a; }
            if (pairs.Count >= 4) { foreach (Tex x in pairs[0]) x.Dispose(); pairs.RemoveAt(0); } Tex[] n = { Gpu.Create(w, h, Gpu.BGRA, true, false), Gpu.Create(w, h, Gpu.BGRA, true, false) }; pairs.Add(n); return n;
        }

        /// <summary>Efeitos do caminho extra, na ordem em que a placa lê (c[17] em diante).</summary>
        static readonly string[] Extra = { "zoomb", "side", "focus", "leak", "rays", "film", "crt", "dots", "poster", "neon", "sketch", "wave", "swirl", "flash", "snow", "rain", "ember", "quad", "bars", "invert", "heat", "night", null /* aqui vai o tamanho do filtro .cube */, "halo", "mist", "anam", "reed", "tilt" };
        sealed class Lut { public Tex Tex; public int N; } readonly Dictionary<string, Lut> luts = new Dictionary<string, Lut>();
        Lut Cube(string path)
        {
            Lut l; if (path == null) return null; if (luts.TryGetValue(path, out l)) return l; try { int n = Receitas.N; byte[] b = path.StartsWith("k:") ? Receitas.Strip(path.Substring(2)) : CubeFile.Strip(path, out n); l = new Lut { N = n, Tex = Gpu.Create(n * n, n, Gpu.RGBA, false, false) }; GCHandle pin = GCHandle.Alloc(b, GCHandleType.Pinned); try { Gpu.Upload(l.Tex, pin.AddrOfPinnedObject(), n * n * 4); } finally { pin.Free(); } } catch (Exception e) { Log.Write("filtro " + path, e); LastError = "Filtro: " + e.Message; l = null; }
            luts[path] = l; return l;
        }
        void Quad(Project p, Clip c, double t, Geom g, Tex target, Tex src, Tex bl, double k, double op, double blur, double glow, double wipe, double flash, bool alpha)
        {
            float[] f = new float[Gpu.ConstCount]; double a = g.Angle * Math.PI / 180, cs = Math.Cos(a), sn = Math.Sin(a);
            f[0] = (float)(cs * g.W * 2 / p.W); f[1] = (float)(-sn * g.H * 2 / p.W); f[2] = (float)(-sn * g.W * 2 / p.H); f[3] = (float)(-cs * g.H * 2 / p.H);
            f[4] = (float)(g.Cx * 2 / p.W - 1); f[5] = (float)(1 - g.Cy * 2 / p.H);
            f[8] = (float)c.CropL; f[9] = (float)c.CropT; f[10] = (float)(1 - c.CropR); f[11] = (float)(1 - c.CropB);
            f[12] = c.Rot; f[13] = alpha ? 1 : 0; f[14] = (float)op; f[15] = (float)(t - c.Start);
            f[16] = (float)c.Col("exp"); f[17] = (float)c.Col("con"); f[18] = (float)c.Col("sat"); f[19] = (float)c.Col("temp");
            f[20] = (float)c.Col("tint"); f[21] = (float)c.Col("high"); f[22] = (float)c.Col("shad"); f[23] = (float)c.Col("sharp");
            f[24] = (float)c.Col("vig"); f[25] = (float)c.Col("hue"); f[26] = (float)c.Col("fade"); f[27] = (float)c.Col("vib");
            f[28] = c.Filter; f[29] = (float)c.FilterAmt; f[30] = src.W; f[31] = src.H;
            f[32] = (float)blur; f[33] = (float)glow; f[34] = (float)c.FxAmt("glitch"); f[35] = (float)c.FxAmt("rgb");
            f[37] = (float)c.FxAmt("pixel"); f[38] = (float)c.FxAmt("vhs"); f[39] = c.FxAmt("mirror") > 0 ? 1 : 0;
            f[40] = (float)c.FxAmt("fish"); f[41] = (float)c.FxAmt("grain"); f[43] = (float)c.FxAmt("kaleido");
            if (c.Chroma) { float[] q = Rgb(c.ChromaColor); f[44] = 1; f[45] = q[0]; f[46] = q[1]; f[47] = q[2]; f[36] = (float)c.ChromaEdge; f[42] = (float)c.ChromaSpill; f[59] = c.ChromaMatte && !Final ? 1 : 0; }
            f[48] = (float)c.ChromaTol; f[49] = (float)c.ChromaSoft; f[50] = c.Forma != null ? 0 : (float)c.Corner; f[51] = (float)(g.W / g.H);
            f[52] = (float)wipe; f[53] = (float)flash; f[54] = c.FlipH ? 1 : 0; f[55] = c.FlipV ? 1 : 0;
            f[56] = (float)(g.W * k); f[57] = (float)(g.H * k); f[58] = 7;
            double[] w = Wheel(c.Col("sx"), c.Col("sy")); for (int i = 0; i < 3; i++) f[60 + i] = (float)w[i];
            w = Wheel(c.Col("hx"), c.Col("hy")); for (int i = 0; i < 3; i++) f[64 + i] = (float)w[i];
            bool more = false; for (int i = 0; i < Extra.Length; i++) { if (Extra[i] == null) continue; f[68 + i] = (float)c.FxAmt(Extra[i]); more |= f[68 + i] > 0.001f; }
            Lut lut = c.Filter == Catalog.OwnFilter ? Cube(c.Lut) : c.Filter == Catalog.Recipe ? Cube("k:" + c.Lut) : null; if (lut != null) f[90] = lut.N; else if (c.Filter >= Catalog.Recipe) f[28] = 0;
            Gpu.Target(target); Gpu.Draw(more ? "MainX" : "Main", f, src, bl, (Blend)(1 + Math.Max(0, Math.Min(3, c.BlendMode))), lut == null ? null : lut.Tex);
        }

        Tex Source(Project p, Clip c, double t, double k, Func<bool> abort)
        {
            if (c.Kind != MediaKind.Video) return GifTex(c, t) ?? StillTex(c, t, k, p);
            double st = c.SrcNear(t); VideoReader r = Reader(c, st); if (r == null) return null;
            try { c.Rot = r.Rot; return Between(c, r, r.Frame(st, abort), st, t); }
            catch (Exception e)
            {
                Log.Write("decodificar; tentando sem a placa", e); lock (readers) { r.Dispose(); readers.Remove(c.Id); }
                try { r = new VideoReader(c.Path, Gpu, false, SrcLimit); lock (readers) readers[c.Id] = r; c.Rot = r.Rot; return r.Frame(st, abort); }
                catch (Exception e2) { LastError = c.Name + ": " + e2.Message; lock (readers) bad[c.Path] = Environment.TickCount; return null; }
            }
        }

        /// <summary>Compõe o instante t em Canvas, no tamanho pedido.</summary>
        public void Render(Project p, double t, int w, int h, Func<bool> abort) { Render(ref Canvas, p, t, w, h, abort); }
        /// <summary>Quadro pequeno e avulso, para amostras; não mexe na prévia.</summary>
        public byte[] Snap(Project p, double t, int w, int h) { Render(ref mini, p, t, w, h, null); return Gpu.ReadBack(mini); }
        void Render(ref Tex Canvas, Project p, double t, int w, int h, Func<bool> abort)
        {
            Gpu.Ensure(ref Canvas, w, h, Gpu.BGRA, true); float[] b = Rgb(p.Back); double k = (double)w / p.W;
            var act = new List<Layer>(); activeIds.Clear();
            for (int i = p.Tracks.Count - 1; i >= 0; i--)
            {
                Track tr = p.Tracks[i]; if (tr.Audio || tr.Hidden) continue; Layer pass = tr.Main ? Passing(p, t) : null; if (pass != null) { act.Add(pass); continue; }
                foreach (Clip c in tr.Clips) if (c.Visual && t >= c.Start - 1e-6 && t < c.End - 1e-6) act.Add(new Layer { C = c });
            }
            foreach (Layer l in act) { activeIds.Add(l.C.Id); if (l.From != null) activeIds.Add(l.From.Id); }
            foreach (Layer l in act) { if (l.From != null) l.TexFrom = Source(p, l.From, t, k, abort); if (!l.C.IsFx) l.Tex = Source(p, l.C, t, k, abort); }
            Gpu.Target(Canvas); Gpu.Clear(Canvas, b[0], b[1], b[2], 1);
            foreach (Layer l in act)
            {
                if (l.From != null)
                {   // os dois lados são montados inteiros, cada um na sua imagem, e a transição mistura as duas
                    Gpu.Ensure(ref sideA, w, h, Gpu.BGRA, true); Gpu.Ensure(ref sideB, w, h, Gpu.BGRA, true); Gpu.Target(sideA); Gpu.Clear(sideA, b[0], b[1], b[2], 1); Gpu.Target(sideB); Gpu.Clear(sideB, b[0], b[1], b[2], 1);
                    if (l.TexFrom != null) DrawClip(p, l.From, t, sideA, l.TexFrom, k, p.Joint(l.From) != null, true); if (l.Tex != null) DrawClip(p, l.C, t, sideB, l.Tex, k, true, p.Next(l.C) != null); Pass(l.C, l.U, sideA, sideB, Canvas); continue;
                }
                if (l.C.IsFx) { Gpu.Ensure(ref under, w, h, Gpu.BGRA, true); Gpu.Copy(Canvas, under); if (l.C.Area != null) DrawArea(p, l.C, t, Canvas, under, k); else DrawClip(p, l.C, t, Canvas, under, k); continue; } // o que já está pronto vira a imagem de entrada
                if (l.Tex != null) DrawClip(p, l.C, t, Canvas, l.Tex, k, p.Joint(l.C) != null, p.Next(l.C) != null);
            }
        }
        /// <summary>O que entra no quadro: um clipe, ou dois quando há uma transição acontecendo (From saindo, C entrando).</summary>
        sealed class Layer { public Clip C, From; public double U; public Tex Tex, TexFrom; }
        static Layer Passing(Project p, double t)
        {
            foreach (Clip c in p.Main.Clips) { if (c.Cut == null || Math.Abs(t - c.Start) > c.CutDur) continue; Clip a = p.Joint(c); if (a == null) continue; double h = Project.Half(a, c); if (t >= c.Start - h && t < c.Start + h) return new Layer { C = c, From = a, U = (t - c.Start + h) / (2 * h) }; } return null;
        }
        void Pass(Clip c, double u, Tex a, Tex b, Tex to)
        {
            float[] f = new float[Gpu.ConstCount]; f[0] = 2; f[3] = -2; f[8] = (float)Math.Max(0, Math.Min(1, u)); f[9] = (float)to.W / to.H; f[10] = c.CutFlip & 1; f[11] = c.CutFlip >> 1 & 1; string ink = c.CutInk ?? Catalog.CutInk(c.Cut); if (ink != null) Array.Copy(Rgb(ink), 0, f, 12, 3); Gpu.Target(to); Gpu.Draw(Catalog.HasCut(c.Cut) ? "T_" + c.Cut : "T_Fade", f, a, b, Blend.None);
        }
        /// <summary>Amostra de uma transição entre duas artes do Klipa, no ponto u (0 a 1). O jeito dela (qual, sentido, cor) vem em b.</summary>
        public byte[] Passage(double u, Clip a, Clip b, int w, int h)
        {
            Tex x = Source(null, a, 0, 1, null), y = Source(null, b, 0, 1, null); if (x == null || y == null) return null; Project q = new Project { W = w, H = h }; Gpu.Ensure(ref swA, w, h, Gpu.BGRA, true); Gpu.Ensure(ref swB, w, h, Gpu.BGRA, true); Gpu.Ensure(ref swO, w, h, Gpu.BGRA, true); Gpu.Target(swA); Gpu.Clear(swA, 0, 0, 0, 1); Gpu.Target(swB); Gpu.Clear(swB, 0, 0, 0, 1); DrawClip(q, a, 0, swA, x, 1); DrawClip(q, b, 0, swB, y, 1); Pass(b, u, swA, swB, swO); return Gpu.ReadBack(swO);
        }
        Tex swA, swB, swO;

        /// <summary>Amostra de filtro/efeito sobre o quadro atual de um clipe.</summary>
        public byte[] Swatch(Project p, Clip c, double t, int w, int h, Action<Clip> change) { return Swatch(p, c, t, 0, w, h, change); }
        /// <param name="phase">segundos de efeito já corridos: com o vídeo parado, é o que faz a amostra se mexer</param>
        public byte[] Swatch(Project p, Clip c, double t, double phase, int w, int h, Action<Clip> change)
        {
            Clip k = c.Clone(false); k.Filter = 0; k.Fx.Clear(); k.Keys.Clear(); k.X = k.Y = k.Angle = k.Corner = 0; k.Scale = k.Opacity = 1; k.AnimIn = k.AnimOut = k.AnimLoop = 0; k.Dur += 3600; k.BlendMode = 0; k.Chroma = false; k.Fit = FitMode.Preencher; k.Start = t - 1.1; /* parada, a amostra é sempre do mesmo instante do efeito */ change(k);
            Tex s = Source(p, c, t, 1, null); if (s == null) return null; k.Rot = c.Rot;
            Project q = new Project { W = w, H = h }; Tex o = Gpu.Create(w, h, Gpu.BGRA, true, false);
            try { Gpu.Target(o); Gpu.Clear(o, 0, 0, 0, 1); foreach (string f in k.Fx.Keys) { Efeitos.Item e = Efeitos.Of(f); if (e != null) k.Start = t - e.At; if (e != null && e.Span) { k.Dur = 3; k.Start = t + phase - (e.At + phase) % 3; } } DrawClip(q, k, t + phase, o, s, 1); return Gpu.ReadBack(o); } finally { o.Dispose(); }
        }

        public void DropReaders()
        {
            for (int i = 0; i < 200; i++) { lock (readers) if (warming.Count == 0) break; Thread.Sleep(10); }
            lock (readers) { foreach (VideoReader r in readers.Values) r.Dispose(); readers.Clear(); bad.Clear(); }
        }
        public void Dispose()
        {
            lock (readers) disposed = true;
            DropReaders(); foreach (Still s in stills.Values) s.Tex.Dispose(); stills.Clear(); foreach (Moving m in gifs.Values) if (m.Tex != null) m.Tex.Dispose(); gifs.Clear(); foreach (Mid m in mids.Values) if (m.Tex != null) m.Tex.Dispose(); mids.Clear(); foreach (Tex[] l in new[] { sa, sb, sm, sf }) foreach (Tex x in l) if (x != null) x.Dispose();
            if (mosaic != null) mosaic.Dispose(); if (blurA != null) blurA.Dispose(); if (blurB != null) blurB.Dispose(); if (under != null) under.Dispose(); if (sideA != null) sideA.Dispose(); if (sideB != null) sideB.Dispose(); foreach (Tex x in new[] { swA, swB, swO }) if (x != null) x.Dispose(); foreach (Tex x in solid.Values) x.Dispose(); solid.Clear(); foreach (Lut l in luts.Values) if (l != null) l.Tex.Dispose(); luts.Clear(); if (mini != null) mini.Dispose(); if (Canvas != null) Canvas.Dispose();
        }
    }
}

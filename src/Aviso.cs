// Cartão por cima do jogo: desliza do canto da tela, diz o que aconteceu e volta. Não rouba o foco, não recebe clique e não sai na gravação.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Resources;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Klipa
{
    public sealed class Sticker : NativeWindow, IDisposable
    {
        [StructLayout(LayoutKind.Sequential)] struct PT { public int X, Y; public PT(int x, int y) { X = x; Y = y; } }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] struct BLEND { public byte Op, Flags, Alpha, Format; }
        [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dst, ref PT pos, ref PT size, IntPtr src, ref PT at, int key, ref BLEND b, int flags);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hh, int flags);
        [DllImport("user32.dll")] static extern bool SetWindowDisplayAffinity(IntPtr h, uint a);
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h); [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr d);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr d); [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr d); [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr d, IntPtr o); [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
        [DllImport("shcore.dll")] static extern int GetDpiForMonitor(IntPtr m, int t, out uint x, out uint y);

        /// <summary>O que o cartão diz. Imagem é um quadro do clipe; sem ela entra o K.</summary>
        public sealed class Card { public string Title = "", Sub = "", Keys = "", Pic = ""; /* imagem pronta, no lugar do arquivo */ public byte[] Img; public bool Dot; }

        readonly Timer timer = new Timer { Interval = 15 }; IntPtr dc, hb, old; int pw, ph, life, corner; readonly System.Diagnostics.Stopwatch clock = new System.Diagnostics.Stopwatch(); double k = 1; Rectangle work; public bool OutOfRecording; public bool Up { get { return timer.Enabled; } }
        public Sticker()
        {
            CreateHandle(new CreateParams { Caption = "Klipa aviso", Style = unchecked((int)0x80000000), ExStyle = 0x80000 | 0x20 | 0x80 | 0x8 | 0x08000000, X = -400, Y = -400, Width = 10, Height = 10 });
            OutOfRecording = SetWindowDisplayAffinity(Handle, 0x11); timer.Tick += delegate { Step(); };
        }
        /// <param name="where">canto: 0 em cima à esquerda, 1 em cima à direita, 2 embaixo à esquerda, 3 embaixo à direita</param>
        public void Show(Card c, IntPtr monitor, int ms, int where)
        {
            Native.MONITORINFO mi = new Native.MONITORINFO(); mi.cb = Marshal.SizeOf(mi); if (monitor == IntPtr.Zero) monitor = Native.MonitorFromWindow(Games.GetForegroundWindow(), 1); Native.GetMonitorInfo(monitor, ref mi); work = Rectangle.FromLTRB(mi.rcMonitor.L, mi.rcMonitor.T, mi.rcMonitor.R, mi.rcMonitor.B); uint dx = 96, dy; try { GetDpiForMonitor(monitor, 0, out dx, out dy); } catch (Exception) { } k = Math.Max(1, dx / 96.0) * Math.Max(1, Math.Min(work.Width, work.Height) / 1080.0 * 96 / dx);
            Free(); using (Bitmap m = Plate(c, k)) { pw = m.Width; ph = m.Height; IntPtr sc = GetDC(IntPtr.Zero); dc = CreateCompatibleDC(sc); hb = m.GetHbitmap(Color.FromArgb(0)); old = SelectObject(dc, hb); ReleaseDC(IntPtr.Zero, sc); } corner = where & 3; life = ms; clock.Restart(); Step(); SetWindowPos(Handle, (IntPtr)(-1), 0, 0, 0, 0, 0x0010 | 0x0002 | 0x0001 | 0x0040); timer.Start();
        }
        void Free() { if (dc == IntPtr.Zero) return; SelectObject(dc, old); DeleteObject(hb); DeleteDC(dc); dc = IntPtr.Zero; }

        /// <summary>Letra de dentro do programa, sem instalar nada no Windows. A memória precisa ficar presa enquanto a letra existir.</summary>
        /// <summary>Arquivo de letra que vai dentro do programa.</summary>
        public static byte[] Fonte(string file)
        {
            Assembly a = Assembly.GetExecutingAssembly(); using (Stream s = a.GetManifestResourceStream(a.GetName().Name + ".g.resources")) using (ResourceReader r = new ResourceReader(s)) foreach (System.Collections.DictionaryEntry e in r) if ((string)e.Key == "fontes/" + file) { Stream f = (Stream)e.Value; byte[] b = new byte[f.Length]; int n = 0, g; while (n < b.Length && (g = f.Read(b, n, b.Length - n)) > 0) n += g; return b; } return null;
        }
        sealed class Face : IDisposable { readonly PrivateFontCollection c = new PrivateFontCollection(); readonly GCHandle h; public Face(string file) { byte[] b = Fonte(file); h = GCHandle.Alloc(b, GCHandleType.Pinned); c.AddMemoryFont(h.AddrOfPinnedObject(), b.Length); } public FontFamily Family { get { return c.Families[0]; } } public FontStyle Style { get { foreach (FontStyle s in new[] { FontStyle.Regular, FontStyle.Bold }) if (Family.IsStyleAvailable(s)) return s; return FontStyle.Italic; } } public void Dispose() { c.Dispose(); h.Free(); } }
        /// <summary>Linha de texto; y é a linha de base.</summary>
        static GraphicsPath Line(Graphics g, Face f, string s, float size, float x, float y) { float w; return Line(g, f, s, size, x, y, out w); }
        static GraphicsPath Line(Graphics g, Face f, string s, float size, float x, float y, out float width)
        {
            GraphicsPath p = new GraphicsPath(FillMode.Winding); float up = size * f.Family.GetCellAscent(f.Style) / f.Family.GetEmHeight(f.Style); width = 0; using (Font q = new Font(f.Family, size, f.Style, GraphicsUnit.Pixel)) using (StringFormat z = new StringFormat(StringFormat.GenericTypographic)) { z.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces; float at = x; for (int i = 0; i < s.Length; i++) { p.AddString(s.Substring(i, 1), f.Family, (int)f.Style, size, new PointF(at, y - up), z); at = x + g.MeasureString(s.Substring(0, i + 1), q, 99999, z).Width; } width = at - x; } return p;
        }
        static GraphicsPath Round(RectangleF r, float c) { GraphicsPath p = new GraphicsPath(); float d = c * 2; p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); p.CloseFigure(); return p; }
        const float Edge = 16, High = 72; /* folga para a sombra e altura do cartão, em 1080p */
        /// <summary>Cartão pequeno e quieto: à esquerda o quadro do clipe ou o K, à direita duas linhas.</summary>
        static Bitmap Plate(Card c, double scale)
        {
            float s = (float)scale; Image pic = null; if (c.Img != null) using (Image q = Image.FromStream(new MemoryStream(c.Img))) pic = new Bitmap(q); else if (c.Pic != "") try { using (FileStream f = new FileStream(c.Pic, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) using (Image q = Image.FromStream(f)) pic = new Bitmap(q); } catch (Exception) { pic = null; /* o quadro pode ter saído da fita nesse instante: fica o K */ }
            using (Face big = new Face("archivo-bold.ttf")) using (Face txt = new Face("archivo-semibold.ttf")) using (Bitmap t = new Bitmap(1, 1)) using (Graphics q = Graphics.FromImage(t))
            {
                float left = pic != null ? 9 + 96 + 14 : 14 + 44 + 14, wt, ws = 0; string sub = c.Sub.Length > 52 ? c.Sub.Substring(0, 51) + "…" : c.Sub; string[] caps = c.Keys == "" ? new string[0] : c.Keys.Split('+'); Line(q, big, c.Title, 17 * s, 0, 0, out wt).Dispose(); float dot = c.Dot ? 16 : 0; float wide = wt / s + dot; foreach (string x in caps) { float w; Line(q, txt, x, 12.5f * s, 0, 0, out w).Dispose(); ws += w / s + 14 + 4; } if (sub != "") { float w; Line(q, txt, sub, 13.5f * s, 0, 0, out w).Dispose(); ws += w / s + (caps.Length > 0 ? 4 : 0); } wide = Math.Max(236, left + Math.Max(wide, ws) + 20);
                Bitmap m = new Bitmap((int)Math.Ceiling((wide + Edge * 2) * s), (int)Math.Ceiling((High + Edge * 2) * s), PixelFormat.Format32bppPArgb); using (Graphics g = Graphics.FromImage(m)) using (Brush white = new SolidBrush(Color.White)) using (Brush soft = new SolidBrush(Color.FromArgb(182, 182, 182)))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.ScaleTransform(s, s); g.TranslateTransform(Edge, Edge); for (int i = 12; i > 0; i -= 2) using (GraphicsPath r = Round(new RectangleF(-i, -i + 4, wide + i * 2, High + i * 2 - 2), 12 + i)) using (Brush z = new SolidBrush(Color.FromArgb(13, 0, 0, 0))) g.FillPath(z, r);
                    using (GraphicsPath r = Round(new RectangleF(0, 0, wide, High), 12)) using (Brush z = new SolidBrush(Color.FromArgb(246, 14, 14, 14))) g.FillPath(z, r); using (GraphicsPath r = Round(new RectangleF(.5f, .5f, wide - 1, High - 1), 11.5f)) using (Pen z = new Pen(Color.FromArgb(34, 255, 255, 255), 1)) g.DrawPath(z, r);
                    if (pic != null) { RectangleF at = new RectangleF(9, 9, 96, 54); using (GraphicsPath r = Round(at, 6)) using (TextureBrush z = new TextureBrush(pic, WrapMode.Clamp)) { float f = Math.Max(at.Width / pic.Width, at.Height / pic.Height); z.TranslateTransform(at.X + (at.Width - pic.Width * f) / 2, at.Y + (at.Height - pic.Height * f) / 2); z.ScaleTransform(f, f); g.FillPath(z, r); } }
                    else using (GraphicsPath r = Round(new RectangleF(14, 14, 44, 44), 11)) using (Brush z = new SolidBrush(Color.FromArgb(255, 61, 18))) using (Brush avesso = new SolidBrush(Color.FromArgb(255, 179, 160))) { /* o K dobrado, o mesmo do ícone */ g.FillPath(z, r); float u = 26 / 90f, x = 14 + (44 - 89 * u) / 2, y = 14 + 9; Func<float[], PointF[]> chapa = p => { PointF[] o = new PointF[p.Length / 2]; for (int i = 0; i < o.Length; i++) o[i] = new PointF(x + p[2 * i] * u, y + p[2 * i + 1] * u); return o; }; g.FillPolygon(avesso, chapa(new float[] { 28, 45, 64, 45, 89, 90, 53, 90 })); g.FillPolygon(Brushes.White, chapa(new float[] { 0, 0, 30, 0, 30, 90, 0, 90 })); g.FillPolygon(Brushes.White, chapa(new float[] { 53, 0, 89, 0, 64, 45, 28, 45 })); }
                    if (c.Dot) using (Brush z = new SolidBrush(Color.FromArgb(240, 84, 72))) g.FillEllipse(z, left, 21.5f, 10, 10); using (GraphicsPath l = Line(g, big, c.Title, 17, left + dot, 32)) g.FillPath(white, l);
                    float xx = left; foreach (string x in caps) { float w; using (GraphicsPath l = Line(g, txt, x, 12.5f, xx + 7, 52, out w)) using (GraphicsPath r = Round(new RectangleF(xx, 39, w + 14, 19), 5)) using (Brush z = new SolidBrush(Color.FromArgb(44, 255, 255, 255))) { g.FillPath(z, r); g.FillPath(white, l); } xx += w + 14 + 4; } if (caps.Length > 0) xx += 4; if (sub != "") using (GraphicsPath l = Line(g, txt, sub, 13.5f, xx, 52.5f)) g.FillPath(soft, l);
                }
                if (pic != null) pic.Dispose(); return m;
            }
        }
        /// <summary>O cartão em PNG, para a prévia nos Ajustes.</summary>
        public static byte[] Png(Card c, double scale) { using (Bitmap m = Plate(c, scale)) using (MemoryStream s = new MemoryStream()) { m.Save(s, ImageFormat.Png); return s.ToArray(); } }
        /// <summary>O cartão em arquivo, para conferir o desenho.</summary>
        public static void Save(string file, Card[] l) { using (Bitmap o = new Bitmap(1040, 40 + (l.Length + 1) / 2 * 230)) using (Graphics g = Graphics.FromImage(o)) { g.Clear(Color.FromArgb(96, 124, 112)); for (int i = 0; i < l.Length; i++) using (Bitmap m = Plate(l[i], i < 2 ? 1 : 1.35)) g.DrawImage(m, 10 + i % 2 * 500, 20 + i / 2 * 160, m.Width, m.Height); o.Save(file); } }
        void Step()
        {
            // desliza da borda, freia, fica parado e volta por onde veio
            double t = clock.ElapsedMilliseconds, u = Math.Min(1, t / 320), e = 1 - Math.Pow(1 - u, 4), v = Math.Max(0, Math.Min(1, (t - life) / 220)); if (v >= 1) { timer.Stop(); SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0, 0x0080 | 0x0010 | 0x0004 | 0x0002 | 0x0001); Free(); return; }
            timer.Interval = u < 1 || t > life - 60 ? 15 : (int)Math.Max(15, life - 60 - t); double gone = Math.Max(1 - e, v * v); int gap = (int)((20 - Edge) * k), shift = (int)((pw + gap) * gone), y = corner < 2 ? work.Top + gap : work.Bottom - gap - ph; bool right = corner % 2 == 1; int x = right ? work.Right - gap - pw + shift : work.Left + gap - shift;
            // o que passa da borda não é pintado, senão apareceria no monitor ao lado
            int cut = right ? 0 : Math.Max(0, work.Left - x), w = right ? Math.Min(pw, work.Right - x) : pw - cut; if (w < 1) return; Put(x + cut, y, cut, w, (byte)(255 * (1 - v * .6)));
        }
        void Put(int x, int y, int from, int w, byte alpha) { PT p = new PT(x, y), s = new PT(w, ph), z = new PT(from, 0); BLEND b = new BLEND { Alpha = alpha, Format = 1 }; UpdateLayeredWindow(Handle, IntPtr.Zero, ref p, ref s, dc, ref z, 0, ref b, 2); }
        public void Dispose() { timer.Dispose(); Free(); DestroyHandle(); }

        /// <summary>Estalo curto feito na hora: duas madeiras batendo.</summary>
        public static byte[] Clack()
        {
            const int rate = 44100; int n = rate / 5; MemoryStream m = new MemoryStream(); BinaryWriter w = new BinaryWriter(m); w.Write(0x46464952); w.Write(36 + n * 2); w.Write(0x45564157); w.Write(0x20746d66); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16); w.Write(0x61746164); w.Write(n * 2); Random r = new Random(7); double lp = 0;
            for (int i = 0; i < n; i++) { double t = i / (double)rate, x = 0; foreach (double at in new[] { 0.0, 0.021 }) if (t >= at) { double d = t - at; lp += ((r.NextDouble() * 2 - 1) - lp) * 0.55; x += lp * Math.Exp(-d * 190) * 0.9 + Math.Sin(2 * Math.PI * 1180 * d) * Math.Exp(-d * 75) * 0.35 + Math.Sin(2 * Math.PI * 410 * d) * Math.Exp(-d * 45) * 0.3; } w.Write((short)(Math.Tanh(x) * 15000)); } w.Flush(); return m.ToArray();
        }
    }
}

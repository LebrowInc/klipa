// Tela de prévia: mostra a textura da placa direto na janela e deixa mexer no clipe com o mouse.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace Klipa
{
    /// <summary>Ponte Direct3D 11 → WPF por uma textura compartilhada.</summary>
    public sealed unsafe class Surface : IDisposable
    {
        public readonly D3DImage Image = new D3DImage(); IntPtr d3d, dev, tex, surf, handle; int w, h;
        public Surface() { Image.IsFrontBufferAvailableChanged += delegate { if (Image.IsFrontBufferAvailable && surf != IntPtr.Zero) Set(); }; }
        readonly object birth = new object(); /// <summary>Criar o desenhista leva uns 200 ms na primeira vez. Pode ser chamado antes, fora da janela.</summary>
        public void Device() { lock (birth) Make(); }
        void Make()
        {
            if (dev != IntPtr.Zero) return; Com.Check(Native.Direct3DCreate9Ex(32, out d3d), "Direct3D 9"); int* pp = stackalloc int[16]; for (int i = 0; i < 16; i++) pp[i] = 0; pp[0] = 1; pp[1] = 1; pp[2] = 0; pp[3] = 1; pp[6] = 1; // D3DPRESENT_PARAMETERS: discard, janela
            IntPtr wnd = Native.GetDesktopWindow(); *(IntPtr*)(pp + 8) = wnd; pp[10] = 1; IntPtr d; // HARDWARE_VERTEXPROCESSING | MULTITHREADED | FPU_PRESERVE | NOWINDOWCHANGES
            int hr = CreateEx(d3d, wnd, 0x40 | 4 | 2 | 0x800, pp, &d); if (hr < 0) hr = CreateEx(d3d, wnd, 0x20 | 4 | 2 | 0x800, pp, &d); Com.Check(hr, "Dispositivo Direct3D 9"); dev = d;
        }
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int CreateDeviceEx(IntPtr t, uint a, int type, IntPtr w, uint f, void* pp, void* mode, IntPtr* o);
        static int CreateEx(IntPtr d, IntPtr w, uint f, void* pp, IntPtr* o) { IntPtr fn = ((IntPtr*)*(IntPtr*)d)[20]; return ((CreateDeviceEx)Marshal.GetDelegateForFunctionPointer(fn, typeof(CreateDeviceEx)))(d, 0, 1, w, f, pp, null, o); }
        int gen; public void Show(IntPtr shared, int W, int H, int g)
        {
            Device(); if (shared != handle || g != gen || W != w || H != h) { IntPtr t, s, hd = shared; Com.Check(Com.Call(dev, 23, Com.N(W), Com.N(H), Com.N(1), Com.N(1), Com.N(21), Com.N(0), &t, &hd), "Textura compartilhada"); int hr = Com.Call(t, 18, null, &s); if (hr < 0) { Com.Release(ref t); Com.Check(hr, "Superfície"); } IntPtr ot = tex, os = surf; tex = t; surf = s; handle = shared; gen = g; w = W; h = H; Set(); Com.Release(ref os); Com.Release(ref ot); }
            if (!Image.IsFrontBufferAvailable) return; Image.Lock(); Image.AddDirtyRect(new Int32Rect(0, 0, w, h)); Image.Unlock();
        }
        void Set() { Image.Lock(); Image.SetBackBuffer(D3DResourceType.IDirect3DSurface9, surf, true); Image.Unlock(); }
        public void Dispose() { Image.Lock(); Image.SetBackBuffer(D3DResourceType.IDirect3DSurface9, IntPtr.Zero); Image.Unlock(); Com.Release(ref surf); Com.Release(ref tex); Com.Release(ref dev); Com.Release(ref d3d); }
    }

    public sealed class PreviewPane : Grid
    {
        // Só o quadro mais novo interessa. A textura antiga pode sumir enquanto a tela está ocupada; o quadro seguinte traz a nova.
        sealed class Shown { public IntPtr H; public int W, V, G; } readonly Shown latest = new Shown(); int lastBad = -1;
        readonly Editor ed; readonly Surface surface = new Surface(); readonly Image img; readonly Overlay over; readonly Border frame; int pending; public Action<string> ColorPicked; public readonly StackPanel Empty = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        public PreviewPane(Editor e)
        {
            ed = e; ClipToBounds = true; Background = Brushes.Transparent; img = new Image { Source = surface.Image, Stretch = Stretch.Fill }; RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.LowQuality); frame = new Border { Child = img, Background = Brushes.Black, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; Children.Add(frame); over = new Overlay(this); Children.Add(over);
            ed.Player.Presented += delegate (IntPtr h, int w, int hh, int g) { lock (latest) { latest.H = h; latest.W = w; latest.V = hh; latest.G = g; if (pending == 1) return; pending = 1; } Dispatcher.BeginInvoke(DispatcherPriority.Render, new Action(delegate { Shown l; lock (latest) { pending = 0; l = new Shown { H = latest.H, W = latest.W, V = latest.V, G = latest.G }; } try { surface.Show(l.H, l.W, l.V, l.G); } catch (Exception x) { lock (latest) if (latest.G == l.G && lastBad != l.G) { lastBad = l.G; Log.Write("mostrar prévia", x); } } })); };
            SizeChanged += delegate { Fit(); }; ed.Changed += delegate { Fit(); over.InvalidateVisual(); }; ed.SelectionChanged += over.InvalidateVisual; ed.TimeChanged += delegate { if (!ed.Player.Playing || ed.Sel.Count > 0) over.InvalidateVisual(); }; U.ThemeChanged += over.InvalidateVisual;
            Children.Add(Empty); Empty.SizeChanged += delegate { Fit(); }; Empty.IsVisibleChanged += delegate { Fit(); };
        }
        // O painel da direita passa por cima. O vídeo já fica onde ele não alcança, então abrir e fechar o painel não mexe na imagem
        double side; public double Side { get { return side; } set { if (Math.Abs(side - value) < 0.5) return; side = value; Fit(); } } bool alone; double least; /// <summary>Metade da largura que precisa ficar livre em volta do centro, para os botões de tocar não encostarem nos da direita.</summary>
        public double Least { set { if (Math.Abs(least - value) < 0.5) return; least = value; Fit(); } } /// <summary>Em tela cheia não há painel.</summary>
        public bool Alone { set { alone = value; Fit(); } } public double Shift { get; private set; } public event Action Moved;
        public Rect View; void Fit()
        {
            double free = Math.Max(1, ActualWidth - (alone ? 0 : side)), w = Math.Max(1, free - 32), h = Math.Max(1, ActualHeight - 28); double k = Math.Min(w / ed.P.W, h / ed.P.H); frame.Width = Math.Round(ed.P.W * k); frame.Height = Math.Round(ed.P.H * k);
            double was = Shift; Shift = Math.Round(Math.Max(0, ActualWidth - 2 * Math.Min(ActualWidth / 2, free - 16 - Math.Max(alone ? 0 : least, Math.Max(frame.Width, Empty.IsVisible ? Empty.ActualWidth : 0) / 2)))); frame.Margin = Empty.Margin = new Thickness(0, 0, Shift, 0); View = new Rect((ActualWidth - Shift - frame.Width) / 2, (ActualHeight - frame.Height) / 2, frame.Width, frame.Height); over.InvalidateVisual(); if (Moved != null) Moved();
        }
        public void Warm() { try { surface.Device(); } catch (Exception e) { Log.Write("preparar prévia", e); } }
        public void PickMode(Action<string> a) { ColorPicked = a; over.Cursor = Cursors.Cross; over.InvalidateVisual(); }
        void Pick(Point p)
        {
            Action<string> cb = ColorPicked; ColorPicked = null; over.Cursor = Cursors.Arrow; double u = (p.X - View.X) / View.Width, q = (p.Y - View.Y) / View.Height; if (u < 0 || q < 0 || u >= 1 || q >= 1) return; Clip c = ed.Focus; if (c == null) return; Project pr = ed.P.Clone(); Clip k = pr.Find(c.Id); k.Chroma = false; double t = ed.Time;
            ed.Player.Post(delegate (Compositor cm) { cm.Render(pr, t, 480, Math.Max(2, 480 * pr.H / pr.W / 2 * 2), null); Tex x = cm.Canvas; byte[] b = cm.Gpu.ReadBack(x); int cx = (int)(u * x.W), cy = (int)(q * x.H), n = 0; int r = 0, g = 0, bl = 0; for (int j = Math.Max(0, cy - 2); j <= Math.Min(x.H - 1, cy + 2); j++) for (int i = Math.Max(0, cx - 2); i <= Math.Min(x.W - 1, cx + 2); i++) { int o = (j * x.W + i) * 4; bl += b[o]; g += b[o + 1]; r += b[o + 2]; n++; } string s = "#" + (r / n).ToString("X2") + (g / n).ToString("X2") + (bl / n).ToString("X2"); Dispatcher.BeginInvoke(new Action(delegate { cb(s); })); }); ed.Player.SetProject(ed.P.Clone());
        }
        public void Close() { surface.Dispose(); } internal void TestEdge(double dx) { over.TestEdge(dx); } internal void TestSide(int side, double dx, double dy) { over.TestSide(side, dx, dy); }

        /// <summary>Alças do clipe selecionado.</summary>
        sealed class Overlay : FrameworkElement
        {
            readonly PreviewPane v; Editor ed { get { return v.ed; } } int grab = -1; Point down; Geom g0; double x0, y0, s0, a0; bool moved, gx, gy; const int LeftEdge = 6, RightEdge = 7, Lados = 8; /* só no texto: mudam a largura da linha */ public Overlay(PreviewPane p) { v = p; }
            protected override HitTestResult HitTestCore(PointHitTestParameters p) { return v.Empty.Visibility == Visibility.Visible && v.Empty.IsVisible ? null : new PointHitTestResult(this, p.HitPoint); }
            double K { get { return v.View.Width / ed.P.W; } }
            Clip Cur { get { Clip c = ed.One; return c != null && c.Visual && (!c.IsFx || c.Area != null) && ed.Time >= c.Start - 1e-6 && ed.Time < c.End ? c : null; } }
            Point[] Corners(Geom g) { double a = g.Angle * Math.PI / 180, cs = Math.Cos(a), sn = Math.Sin(a), k = K; Point[] r = new Point[5]; double[,] q = { { -1, -1 }, { 1, -1 }, { 1, 1 }, { -1, 1 } }; for (int i = 0; i < 4; i++) { double x = q[i, 0] * g.W / 2, y = q[i, 1] * g.H / 2; r[i] = new Point(v.View.X + (g.Cx + x * cs - y * sn) * k, v.View.Y + (g.Cy + x * sn + y * cs) * k); } double ty = -g.H / 2 - 26 / k; r[4] = new Point(v.View.X + (g.Cx - ty * sn) * k, v.View.Y + (g.Cy + ty * cs) * k); return r; }
            protected override void OnRender(DrawingContext d)
            {
                if (v.ColorPicked != null) { FormattedText f = new FormattedText("Clique na cor que deve sumir", System.Globalization.CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal), 14, Brushes.White, 1); d.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb(200, 0, 0, 0)), null, new Rect(v.View.X + 12, v.View.Y + 12, f.Width + 20, 28), 6, 6); d.DrawText(f, new Point(v.View.X + 22, v.View.Y + 17)); }
                Clip c = Cur; if (c == null || ed.Player.Playing || ed.P.TrackOf(c).Hidden) return; Point[] p = Corners(Compositor.GeomOf(ed.P, c, ed.Time)); Brush a = U.B("#F2F4F7"); Pen n = new Pen(a, 1.5), dark = new Pen(new SolidColorBrush(Color.FromArgb(150, 14, 24, 28)), 3.5); if (gx) d.DrawLine(new Pen(a, 1), new Point(v.View.X + v.View.Width / 2, v.View.Y), new Point(v.View.X + v.View.Width / 2, v.View.Bottom)); if (gy) d.DrawLine(new Pen(a, 1), new Point(v.View.X, v.View.Y + v.View.Height / 2), new Point(v.View.Right, v.View.Y + v.View.Height / 2));
                Point m = new Point((p[0].X + p[1].X) / 2, (p[0].Y + p[1].Y) / 2); foreach (Pen e in new[] { dark, n }) { for (int i = 0; i < 4; i++) d.DrawLine(e, p[i], p[(i + 1) % 4]); if (c.Area == null) d.DrawLine(e, m, p[4]); } for (int i = 0; i < (c.Area == null ? 5 : 4); i++) d.DrawEllipse(Brushes.White, new Pen(U.B("#24282F"), 1.5), p[i], 5, 5);
                if (c.Livre) for (int s = 0; s < 4; s++) { Point e = Lado(p, s); d.PushTransform(new RotateTransform(Math.Atan2(p[1].Y - p[0].Y, p[1].X - p[0].X) * 180 / Math.PI + (s % 2 == 0 ? 90 : 0), e.X, e.Y)); d.DrawRoundedRectangle(Brushes.White, new Pen(U.B("#24282F"), 1.5), new Rect(e.X - 3.5, e.Y - 9, 7, 18), 3.5, 3.5); d.Pop(); }
                if (c.Kind == MediaKind.Text) for (int s = 0; s < 2; s++) { Point e = Edge(p, s); d.PushTransform(new RotateTransform(Math.Atan2(p[1].Y - p[0].Y, p[1].X - p[0].X) * 180 / Math.PI, e.X, e.Y)); d.DrawRoundedRectangle(Brushes.White, new Pen(U.B("#24282F"), 1.5), new Rect(e.X - 3.5, e.Y - 9, 7, 18), 3.5, 3.5); d.Pop(); }
            }
            internal static Point? Fake; Point At(MouseEventArgs e) { return Fake ?? e.GetPosition(this); }
            /// <summary>Só nos testes: puxa o lado direito do texto escolhido.</summary>
            internal void TestEdge(double dx)
            {
                Point a = Edge(Corners(Compositor.GeomOf(ed.P, Cur, ed.Time)), 1); Action<RoutedEvent, Point> go = (ev, q) => { Fake = q; RaiseEvent(ev == Mouse.MouseMoveEvent ? new MouseEventArgs(Mouse.PrimaryDevice, 0) { RoutedEvent = ev } : new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = ev }); }; go(MouseLeftButtonDownEvent, a); go(Mouse.MouseMoveEvent, new Point(a.X + dx / 2, a.Y)); go(Mouse.MouseMoveEvent, new Point(a.X + dx, a.Y)); go(MouseLeftButtonUpEvent, new Point(a.X + dx, a.Y)); Fake = null;
            }
            /// <summary>Só nos testes: puxa um lado (0 cima, 1 direita, 2 baixo, 3 esquerda) da forma escolhida, ou o meio dela (-1).</summary>
            internal void TestSide(int side, double dx, double dy) { Point[] q = Corners(Compositor.GeomOf(ed.P, Cur, ed.Time)); Point a = side < 0 ? new Point((q[0].X + q[2].X) / 2, (q[0].Y + q[2].Y) / 2) : Lado(q, side); Action<RoutedEvent, Point> go = (ev, z) => { Fake = z; RaiseEvent(ev == Mouse.MouseMoveEvent ? new MouseEventArgs(Mouse.PrimaryDevice, 0) { RoutedEvent = ev } : new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = ev }); }; go(MouseLeftButtonDownEvent, a); go(Mouse.MouseMoveEvent, new Point(a.X + dx / 2, a.Y + dy / 2)); go(Mouse.MouseMoveEvent, new Point(a.X + dx, a.Y + dy)); go(MouseLeftButtonUpEvent, new Point(a.X + dx, a.Y + dy)); Fake = null; }
            static Point Lado(Point[] p, int s) { Point a = p[s], b = p[(s + 1) % 4]; return new Point((a.X + b.X) / 2, (a.Y + b.Y) / 2); }
            static Point Edge(Point[] p, int side) { Point a = p[side], b = p[3 - side]; return new Point((a.X + b.X) / 2, (a.Y + b.Y) / 2); }
            static bool Inside(Point q, Point[] p) { bool s = true; for (int i = 0; i < 4; i++) { Vector a = p[(i + 1) % 4] - p[i], b = q - p[i]; if (a.X * b.Y - a.Y * b.X < 0) s = false; } return s; }
            protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
            {
                Point q = At(e); Window.GetWindow(this).Focus(); if (v.ColorPicked != null) { v.Pick(q); InvalidateVisual(); return; } if (ed.Player.Playing) { ed.PlayPause(); return; } Clip c = Cur; grab = -1; if (c != null) { Point[] p = Corners(Compositor.GeomOf(ed.P, c, ed.Time)); for (int i = 0; i < (c.Area == null ? 5 : 4); i++) if ((p[i] - q).Length < 11) grab = i; if (grab < 0 && c.Livre) for (int s = 0; s < 4; s++) if ((Lado(p, s) - q).Length < 12) grab = Lados + s; if (grab < 0 && c.Kind == MediaKind.Text) for (int s = 0; s < 2; s++) if ((Edge(p, s) - q).Length < 12) grab = LeftEdge + s; }
                if (grab < 0) { Clip h = null; foreach (Track t in ed.P.Tracks) { if (t.Audio || t.Hidden || t.Locked) continue; foreach (Clip k in t.Clips) if (h == null && (!k.IsFx || k.Area != null) && ed.Time >= k.Start && ed.Time < k.End && Inside(q, Corners(Compositor.GeomOf(ed.P, k, ed.Time)))) h = k; } if (h == null) { ed.Select(null, false); return; } if (c != h) ed.Select(h.Id, false); c = h; grab = 5; if (e.ClickCount == 2 && c.Kind == MediaKind.Text && EditText != null) { EditText(); grab = -1; return; } }
                if (ed.P.TrackOf(c).Locked) { grab = -1; return; } down = q; moved = false; g0 = Compositor.GeomOf(ed.P, c, ed.Time); x0 = c.Val("X", ed.Time); y0 = c.Val("Y", ed.Time); s0 = c.Val("Scale", ed.Time); a0 = c.Val("Angle", ed.Time); ed.Begin(); if (Fake == null) CaptureMouse();
            }
            protected override void OnMouseMove(MouseEventArgs e)
            {
                if (!IsMouseCaptured && Fake == null || grab < 0) return; Clip c = ed.One; if (c == null) return; Point q = At(e); if (!moved && (q - down).Length < 3) return; moved = true; Point o = new Point(v.View.X + g0.Cx * K, v.View.Y + g0.Cy * K); double t = ed.Time; gx = gy = false;
                if (grab == 5) { double x = x0 + (q.X - down.X) / v.View.Width, y = y0 + (q.Y - down.Y) / v.View.Height; if ((Keyboard.Modifiers & ModifierKeys.Shift) != 0) { if (Math.Abs(q.X - down.X) > Math.Abs(q.Y - down.Y)) y = y0; else x = x0; } if (Math.Abs(x) * v.View.Width < 7) { x = 0; gx = true; } if (Math.Abs(y) * v.View.Height < 7) { y = 0; gy = true; } c.SetVal("X", x, t); c.SetVal("Y", y, t); }
                else if (grab == 4) { double a = Math.Atan2(q.Y - o.Y, q.X - o.X) * 180 / Math.PI + 90; a = (a + 540) % 360 - 180; foreach (double k in new[] { -180.0, -90, 0, 90, 180 }) if (Math.Abs(a - k) < 4) a = k; c.SetVal("Angle", a, t); } else if (grab >= Lados)
                {   // o lado oposto fica parado
                    double a = g0.Angle * Math.PI / 180, lx = ((q.X - o.X) * Math.Cos(a) + (q.Y - o.Y) * Math.Sin(a)) / K, ly = (-(q.X - o.X) * Math.Sin(a) + (q.Y - o.Y) * Math.Cos(a)) / K; int s = grab - Lados; bool wide = s % 2 == 1; double sign = s == 1 || s == 2 ? 1 : -1, old = wide ? g0.W : g0.H, size = Math.Max(Math.Min(ed.P.W, ed.P.H) * .02, (wide ? lx : ly) * sign + old / 2), go = (size - old) / 2 * sign, dx = wide ? go : 0, dy = wide ? 0 : go; if (wide) c.LW = Math.Min(4, size / Math.Max(.01, s0) / ed.P.W); else c.LH = Math.Min(4, size / Math.Max(.01, s0) / ed.P.H); c.SetVal("X", x0 + (dx * Math.Cos(a) - dy * Math.Sin(a)) / ed.P.W, t); c.SetVal("Y", y0 + (dx * Math.Sin(a) + dy * Math.Cos(a)) / ed.P.H, t);
                } else if (grab >= LeftEdge) { double a = g0.Angle * Math.PI / 180, half = Math.Abs((q.X - o.X) * Math.Cos(a) + (q.Y - o.Y) * Math.Sin(a)) / K; c.Wrap = Math.Max(0.05, Math.Min(4, half * 2 / Math.Max(0.01, s0) / ed.P.W)); } else { double f = (q - o).Length / Math.Max(4, (down - o).Length); c.SetVal("Scale", Math.Max(0.02, Math.Min(10, s0 * f)), t); } ed.Live();
            }
            protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { if (!IsMouseCaptured && Fake == null) return; grab = -1; gx = gy = false; ReleaseMouseCapture(); if (moved) ed.End(true); else ed.Cancel(); InvalidateVisual(); }
        }
        public static Action EditText;
    }
}

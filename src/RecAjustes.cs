// Ajustes do Recorder: sete páginas, cada uma com uma peça grande que mostra na hora o que a escolha faz.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Klipa
{
    /// <summary>Quanto tempo guardar: uma régua de barras que cresce. Arrastar, clicar ou usar as setas.</summary>
    public sealed class Regua : FrameworkElement
    {
        const int Per = 7; const double Low = 34; double Bars { get { return ActualHeight - Low; } } readonly double[] stops; int at; bool held; public event Action<int> Moved, Done;
        static readonly DependencyProperty CheioProperty = DependencyProperty.Register("Cheio", typeof(double), typeof(Regua), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender)); double Cheio { get { return (double)GetValue(CheioProperty); } }
        public Regua(double[] s, int i) { stops = s; at = i; Height = 138; Focusable = true; Cursor = Cursors.Hand; FocusVisualStyle = (Style)Application.Current.FindResource("Focus"); SetValue(CheioProperty, Math.Max(0, i) * (double)Per); AutomationProperties.SetName(this, "Quanto tempo guardar"); }
        public int At { get { return at; } } public Point? Fake;
        double X(double bar) { return 5 + bar * (ActualWidth - 10) / ((stops.Length - 1) * Per); }
        void To(int i, bool end) { i = Math.Max(0, Math.Min(stops.Length - 1, i)); bool moved = i != at; at = i; if (moved) { DoubleAnimation a = new DoubleAnimation(i * Per, TimeSpan.FromMilliseconds(SystemParameters.ClientAreaAnimation ? 170 : 0)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } }; BeginAnimation(CheioProperty, a); InvalidateVisual(); if (Moved != null) Moved(i); } if (end && Done != null) Done(i); }
        int Near(Point p) { return (int)Math.Round((p.X - 5) / Math.Max(1, ActualWidth - 10) * (stops.Length - 1)); }
        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { Focus(); held = true; if (Fake == null) CaptureMouse(); To(Near(Fake ?? e.GetPosition(this)), false); e.Handled = true; }
        protected override void OnMouseMove(MouseEventArgs e) { if (held) To(Near(Fake ?? e.GetPosition(this)), false); }
        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { if (!held) return; held = false; ReleaseMouseCapture(); To(at, true); }
        protected override void OnKeyDown(KeyEventArgs e) { int d = e.Key == Key.Left || e.Key == Key.Down ? -1 : e.Key == Key.Right || e.Key == Key.Up ? 1 : 0; if (d == 0) return; To(at + d, true); e.Handled = true; }
        protected override void OnRender(DrawingContext d)
        {
            d.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, ActualWidth, ActualHeight)); int n = (stops.Length - 1) * Per; double full = Cheio, w = Math.Max(3, Math.Min(10, ActualWidth / n * .52)); Brush on = (Brush)TryFindResource("Acc"), off = (Brush)TryFindResource("Track"), txt = (Brush)TryFindResource("Text"), mut = (Brush)TryFindResource("Mut");
            for (int i = 0; i <= n; i++) { double h = 14 + (Bars - 14) * Math.Pow(i / (double)n, 1.35); d.DrawRoundedRectangle(i <= full + .01 && at >= 0 ? on : off, null, new Rect(X(i) - w / 2, Bars - h, w, h), w / 2, w / 2); }
            for (int i = 0; i < stops.Length; i++) { bool me = i == at; FormattedText f = new FormattedText(Settings.SpanName(stops[i]), CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, Letra.Tipo(Letra.Texto, FontStyles.Normal, me ? FontWeights.Bold : FontWeights.SemiBold), 14, me ? txt : mut, VisualTreeHelper.GetDpi(this).PixelsPerDip); d.DrawText(f, new Point(Math.Max(0, Math.Min(ActualWidth - f.Width, X(i * Per) - f.Width / 2)), Bars + 13)); }
        }
    }

    /// <summary>O K do Klipa em quatro fatias, cada uma na nitidez que ela grava. A escolhida se abre e acende.</summary>
    public sealed class Fatias : Panel
    {
        const double Gap = 8, Open = 2.5; const int W = 640, H = 420, Mid = 340; BitmapSource[] pics; int now, old;
        static readonly DependencyProperty FaseProperty = DependencyProperty.Register("Fase", typeof(double), typeof(Fatias), new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.AffectsArrange | FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));
        public Fatias(int sel)
        {
            now = old = sel; RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality); int[] block = { 11, 4, 2, 1 };
            Arte.Pedir("qualidade", true, () => new[] { false, true }.SelectMany(on => { BitmapSource k = Arte.K(W, H, 236, Mid - 117, 82, on, on ? 1 : .8); return block.Select(n => n == 1 ? k : Arte.Mosaico(k, n)); }).ToArray(), a => { pics = a; InvalidateVisual(); });
        }
        public int Now { get { return now; } set { if (value == now) return; old = now; now = value; if (SystemParameters.ClientAreaAnimation) BeginAnimation(FaseProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(260)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut } }); else InvalidateMeasure(); InvalidateVisual(); } }
        double Weight(int i) { double f = (double)GetValue(FaseProperty), a = i == old ? Open : 1, b = i == now ? Open : 1; return a + (b - a) * f; }
        Rect Slot(int i, Size s) { double all = 0, x = 0, k; for (int j = 0; j < Children.Count; j++) all += Weight(j); k = Math.Max(0, s.Width - Gap * (Children.Count - 1)) / all; for (int j = 0; j < i; j++) x += Weight(j) * k + Gap; return new Rect(x, 0, Weight(i) * k, s.Height); }
        protected override Size MeasureOverride(Size a) { Size s = new Size(double.IsInfinity(a.Width) ? 900 : a.Width, double.IsInfinity(a.Height) ? 320 : a.Height); for (int i = 0; i < Children.Count; i++) Children[i].Measure(Slot(i, s).Size); return s; }
        protected override Size ArrangeOverride(Size a) { for (int i = 0; i < Children.Count; i++) Children[i].Arrange(Slot(i, a)); return a; }
        static readonly Brush shade = Shade(), dark = new SolidColorBrush(Color.FromArgb(90, 0, 0, 0)); static readonly Pen edge = new Pen(U.B("#33353A"), 1); static Brush Shade() { LinearGradientBrush b = new LinearGradientBrush(Color.FromArgb(0, 0, 0, 0), Color.FromArgb(225, 0, 0, 0), 90); b.Freeze(); return b; }
        protected override void OnRender(DrawingContext d)
        {
            Size s = new Size(ActualWidth, ActualHeight); double f = now == old ? 1 : (double)GetValue(FaseProperty), q = s.Height / H;
            for (int i = 0; i < Children.Count; i++)
            {
                Rect r = Slot(i, s), all = new Rect(r.X + r.Width / 2 - Mid * q, 0, W * q, s.Height); double lit = i == now ? f : i == old ? 1 - f : 0; d.PushClip(new RectangleGeometry(r, 12, 12)); d.DrawRectangle(Brushes.Black, null, r);
                if (pics != null) { if (lit < 1) d.DrawImage(pics[i], all); if (lit > 0) { d.PushOpacity(lit); d.DrawImage(pics[i + 4], all); d.Pop(); } } if (lit < 1) { d.PushOpacity(1 - lit); d.DrawRectangle(dark, null, r); d.Pop(); } d.DrawRectangle(shade, null, new Rect(r.X, r.Height * .4, r.Width, r.Height * .6)); d.Pop();
                if (i == now) d.DrawRoundedRectangle(null, new Pen(Application.Current.TryFindResource("Acc") as Brush ?? Brushes.White, 3), new Rect(r.X + 1.5, r.Y + 1.5, Math.Max(1, r.Width - 3), r.Height - 3), 11, 11); else d.DrawRoundedRectangle(null, edge, new Rect(r.X + .5, r.Y + .5, Math.Max(1, r.Width - 1), r.Height - 1), 12, 12);
            }
        }
    }

    /// <summary>Ouve um aparelho só enquanto a página Som está na tela. Nada é guardado.</summary>
    public sealed class Escuta : IDisposable
    {
        const int N = Espectro.N; readonly AudioCapture c; readonly float[] ring = new float[N]; int at, last = Environment.TickCount - 1000; readonly object gate = new object();
        public Escuta(bool computer, string id) { c = new AudioCapture(computer, string.IsNullOrEmpty(id) ? null : id, (d, n, q) => { lock (gate) { for (int i = 0; i < n; i++) { ring[at] = (d[i * 2] + d[i * 2 + 1]) * .5f; at = (at + 1) % N; } last = Environment.TickCount; } }); }
        public bool Failed { get { return c.Error != null; } }
        /// <summary>O pedacinho de som mais recente. Aparelho calado não manda nada, então depois de um instante vira silêncio.</summary>
        public float[] Now() { float[] r = new float[N]; lock (gate) if (unchecked(Environment.TickCount - last) < 160) { Array.Copy(ring, at, r, 0, N - at); Array.Copy(ring, 0, r, N - at, at); } return r; }
        public void Dispose() { ThreadPool.QueueUserWorkItem(delegate { c.Dispose(); }); }
    }

    /// <summary>O som do aparelho agora, em barras: grave à esquerda, agudo à direita.</summary>
    public sealed class Espectro : FrameworkElement
    {
        public const int N = 2048; double[] v = new double[0]; readonly double[] re = new double[N], im = new double[N]; int heard = Environment.TickCount - 9999, loud = Environment.TickCount - 9999; /// <summary>Troca a fonte do som nas fotos de teste.</summary>
        public Func<float[]> Fake; public bool Heard { get { return unchecked(Environment.TickCount - heard) < 1200; } } public bool Loud { get { return unchecked(Environment.TickCount - loud) < 1500; } } public Espectro() { Height = 150; }
        public void Feed(float[] s, double gain)
        {
            if (Fake != null) s = Fake(); double p = 0; for (int i = 0; i < N; i++) { double x = s[i] * gain; p = Math.Max(p, Math.Abs(x)); re[i] = x * (.5 - .5 * Math.Cos(2 * Math.PI * i / N)); im[i] = 0; } if (p > .003) heard = Environment.TickCount; if (p >= 1) loud = Environment.TickCount; if (p > 0) Fft(); int n = Math.Max(8, (int)(ActualWidth / 10)); if (v.Length != n) v = new double[n]; bool still = true;
            for (int k = 0; k < n; k++) { int a = Math.Max(1, (int)(45 * Math.Pow(355, k / (double)n) * N / 48000)), b = Math.Max(a + 1, (int)Math.Ceiling(45 * Math.Pow(355, (k + 1.0) / n) * N / 48000)); double m = 0; if (p > 0) for (int j = a; j < b; j++) m = Math.Max(m, re[j] * re[j] + im[j] * im[j]); double z = Math.Sqrt(m) * 4 / N, q = z < 1e-4 ? 0 : Math.Max(0, Math.Min(1, (1 + Math.Log10(z) / 3.1) * (.88 + .3 * k / n))), o = v[k]; v[k] = q > o ? o + (q - o) * .6 : Math.Max(q, o - .04); still &= v[k] == o; } if (!still) InvalidateVisual();
        }
        void Fft()
        {
            for (int i = 1, j = 0; i < N; i++) { int b = N >> 1; for (; (j & b) != 0; b >>= 1) j ^= b; j ^= b; if (i < j) { double t = re[i]; re[i] = re[j]; re[j] = t; } }
            for (int l = 2; l <= N; l <<= 1) { double w = -2 * Math.PI / l; for (int k = 0; k < l / 2; k++) { double c = Math.Cos(w * k), s = Math.Sin(w * k); for (int i = k; i < N; i += l) { int j = i + l / 2; double x = re[j] * c - im[j] * s, y = re[j] * s + im[j] * c; re[j] = re[i] - x; im[j] = im[i] - y; re[i] += x; im[i] += y; } } }
        }
        protected override void OnRender(DrawingContext d) { Brush on = (Brush)TryFindResource(Loud ? "Err" : "Text"), off = (Brush)TryFindResource("Track"); double h = ActualHeight, w = ActualWidth; d.DrawRectangle(off, null, new Rect(0, h / 2 - 1, w, 2)); double step = w / Math.Max(1, v.Length); for (int k = 0; k < v.Length; k++) if (v[k] > .01) { double z = Math.Max(4, v[k] * h); d.DrawRoundedRectangle(on, null, new Rect(k * step + step / 2 - 2.5, (h - z) / 2, 5, z), 2.5, 2.5); } }
    }

    /// <summary>O jogo em miniatura: um clique num canto leva o cartão para lá.</summary>
    public sealed class Cantos : Grid
    {
        static readonly string[] names = { "Cartão em cima, à esquerda", "Cartão em cima, à direita", "Cartão embaixo, à esquerda", "Cartão embaixo, à direita" }; readonly Image card = new Image { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false, Stretch = Stretch.Uniform }; readonly TranslateTransform go = new TranslateTransform(); readonly double cw, ch; int at;
        public Cantos(ImageSource pic, ImageSource shot, int corner, Action<int> pick)
        {
            at = corner & 3; ClipToBounds = true; U.Night(this); Border b = new Border { CornerRadius = new CornerRadius(12), Background = new ImageBrush(pic) { Stretch = Stretch.UniformToFill } }; Children.Add(b); card.Source = shot; cw = shot.Width / 2 * .92; ch = shot.Height / 2 * .92; card.Width = cw; card.Height = ch; card.RenderTransform = go; UniformGrid g = new UniformGrid { Rows = 2, Columns = 2 };
            for (int i = 0; i < 4; i++) { int k = i; Button q = U.Btn("", () => { at = k; Place(true); pick(k); }, "Bare"); AutomationProperties.SetName(q, names[i]); q.ToolTip = names[i]; System.Windows.Shapes.Rectangle r = new System.Windows.Shapes.Rectangle { RadiusX = 10, RadiusY = 10, StrokeThickness = 2, Stroke = Brushes.White, StrokeDashArray = new DoubleCollection { 3, 3 }, Fill = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)), Margin = new Thickness(12), Opacity = 0 }; q.Content = r; q.HorizontalContentAlignment = HorizontalAlignment.Stretch; q.VerticalContentAlignment = VerticalAlignment.Stretch; q.MouseEnter += delegate { r.Opacity = .8; }; q.MouseLeave += delegate { r.Opacity = 0; }; g.Children.Add(q); }
            Children.Add(new Border { CornerRadius = new CornerRadius(12), BorderThickness = new Thickness(1.5), BorderBrush = U.B("#4A4C52"), IsHitTestVisible = false }); Children.Add(g); Children.Add(card); SizeChanged += delegate { Clip = new RectangleGeometry(new Rect(0, 0, ActualWidth, ActualHeight), 12, 12); Place(false); };
        }
        public bool Shown { set { card.Opacity = value ? 1 : .25; } }
        void Place(bool slide)
        {
            double x = at % 2 == 0 ? 0 : ActualWidth - cw, y = at < 2 ? 0 : ActualHeight - ch; Action<DependencyProperty, double> mv = (p, v) => go.BeginAnimation(p, new DoubleAnimation(v, TimeSpan.FromMilliseconds(slide && SystemParameters.ClientAreaAnimation ? 300 : 0)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } }); mv(TranslateTransform.XProperty, x); mv(TranslateTransform.YProperty, y);
        }
    }

    public sealed class RecSettings : DockPanel
    {
        static readonly string[] Pages = { "Live Screen", "Partida inteira", "Jogos", "Qualidade", "Som", "Cartão no jogo", "Clipes", "Aparência", "Sobre" }; static string last = Pages[0];
        readonly RecWindow win; readonly StackPanel nav = new StackPanel { Width = 246, Margin = new Thickness(36, 22, 0, 0) }, page = new StackPanel { Margin = new Thickness(8, 18, 44, 44), MaxWidth = 1320 }; readonly ScrollViewer sv; Settings s { get { return win.S; } } bool capturing; Action live, fit, leave; readonly DispatcherTimer soon = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
        static readonly int sw = (int)SystemParameters.PrimaryScreenWidth, sh = (int)SystemParameters.PrimaryScreenHeight;
        public RecSettings(RecWindow w, string open = null)
        {
            win = w; if (open != null) last = open; FrameworkElement h = w.Head(new Titulo("Ajustes", 34)); SetDock(h, Dock.Top); Children.Add(h); SetDock(nav, Dock.Left); Children.Add(nav); foreach (string p in Pages) { string k = p; RadioButton r = new RadioButton { Content = p, Style = (Style)Application.Current.FindResource("Word"), GroupName = "ajustes", FontSize = 22, Margin = new Thickness(0, 0, 0, 3), IsChecked = p == last }; r.Click += delegate { Show(k); }; nav.Children.Add(r); }
            sv = U.Scroll(page); Children.Add(sv); SizeChanged += delegate { bool tight = ActualWidth < 1000; nav.Width = tight ? 198 : 246; foreach (RadioButton r in nav.Children) r.FontSize = tight ? 18 : 22; if (fit != null) fit(); }; soon.Tick += delegate { soon.Stop(); win.SaveSettings(); }; win.Fresh += Beat; Show(last);
        }
        void Beat() { if (live != null) live(); }
        public void Stop() { win.Fresh -= Beat; if (leave != null) leave(); leave = null; Arte.Soltar(); if (soon.IsEnabled) { soon.Stop(); win.SaveSettings(); } if (capturing) { capturing = win.Capturing = false; win.Send("teclas"); } }
        public void Show(string k)
        {
            bool same = k == last; double y = same ? sv.VerticalOffset : 0; if (k != last) asked = drop = -1; last = k; if (leave != null) leave(); live = fit = leave = null; page.Children.Clear(); foreach (RadioButton r in nav.Children) r.IsChecked = Equals(r.Content, k); switch (Array.IndexOf(Pages, k)) { case 0: Live_(); break; case 1: Whole(); break; case 2: Games_(); break; case 3: Quality(); break; case 4: Sound(); break; case 5: Card_(); break; case 6: Files(); break; case 7: Colors_(); break; default: About(); break; } if (fit != null) fit(); sv.ScrollToVerticalOffset(y);
        }
        /// <summary>A peça principal cresce com a janela; rest é a altura de tudo que vem em volta dela.</summary>
        void Fill(double rest, double min, double max, params FrameworkElement[] l) { fit = delegate { if (ActualHeight > 0) foreach (FrameworkElement e in l) e.Height = Math.Max(min, Math.Min(max, ActualHeight - rest)); }; }
        void Set(Action a) { a(); win.SaveSettings(); } void Again(Action a) { Set(a); Show(last); }
        /// <summary>Para controles que se arrastam: só guarda quando a mão para.</summary>
        void Later() { soon.Stop(); soon.Start(); }

        // ---- peças ----
        static void Gap(FrameworkElement e, double top) { e.Margin = new Thickness(e.Margin.Left, top, e.Margin.Right, e.Margin.Bottom); }
        void Add(FrameworkElement e, double top = 0) { Gap(e, top); page.Children.Add(e); }
        static Border Tile(UIElement c, double pad = 18) { Border b = U.Box(c, "Cartao", 16, new Thickness(pad, pad * .55, pad, pad * .55)); b.Margin = new Thickness(0, 0, 10, 10); return b; }
        /// <summary>O que mais importa ganha um vidro mais claro e um contorno próprio.</summary>
        static Border Destaca(Border b) { b.BorderThickness = new Thickness(1.6); b.SetResourceReference(Border.BackgroundProperty, "DestaqueFundo"); b.SetResourceReference(Border.BorderBrushProperty, "DestaqueBorda"); return b; }
        /// <summary>Uma chave por ladrilho. O ladrilho inteiro liga e desliga.</summary>
        /// <param name="why">o que muda, em letra mais apagada</param><param name="warn">em amarelo, quando a escolha merece atenção</param>
        static FrameworkElement Sw(string t, bool v, Action<bool> a, string why = null, bool warn = false) { CheckBox c = U.Toggle(t, v, a); c.MinHeight = 44; c.FontSize = 15; if (why != null) { UIElement h = (UIElement)c.Content; c.Content = null; TextBlock n = U.T(why, 14, warn ? "Warn" : "Mut"); n.LineHeight = 19; n.Margin = new Thickness(0, 5, 0, 4); c.Content = U.V(h, n); c.VerticalAlignment = VerticalAlignment.Top; } return Tile(c); }
        FrameworkElement T(string t, bool v, Action<bool> a, string why = null) { return Sw(t, v, x => Set(() => a(x)), why); }
        /// <summary>Ladrilhos lado a lado, quantos couberem.</summary>
        static UniformGrid Row(double min, params FrameworkElement[] l) { UniformGrid g = new UniformGrid { Margin = new Thickness(0, 0, -10, -10), VerticalAlignment = VerticalAlignment.Top }; foreach (FrameworkElement e in l) if (e != null) g.Children.Add(e); int n = g.Children.Count; Action<double> fit = w => g.Columns = Math.Max(1, Math.Min(n, (int)(w / min))); fit(1000); g.SizeChanged += (o, e) => fit(e.NewSize.Width); return g; }
        static TextBlock Head(string t) { TextBlock h = U.T(t, 17, "Text"); h.FontWeight = FontWeights.Bold; return h; }
        static FrameworkElement Labeled(string t, FrameworkElement c) { TextBlock l = U.T(t, 14, "Mut"); l.Margin = new Thickness(1, 0, 0, 6); c.Height = 40; AutomationProperties.SetName(c, t); StackPanel p = U.V(l, c); p.Margin = new Thickness(0, 0, 10, 10); return p; }

        // ---- Live Screen ----
        void Live_()
        {
            CheckBox on = new CheckBox { Style = (Style)Application.Current.FindResource("Live"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 18, 0) }; AutomationProperties.SetName(on, "Ligar a Live Screen"); on.Click += delegate { win.Turn(on.IsChecked == true); }; TextBlock now = Head(""), why = U.T("", 15, "Mut"); now.FontSize = 19; StackPanel says = U.V(now, why); says.VerticalAlignment = VerticalAlignment.Center; DockPanel power = new DockPanel(); SetDock(on, Dock.Left); power.Children.Add(on); power.Children.Add(says); Border first = Destaca(Tile(power, 22)); first.Margin = new Thickness(0); Add(first); live = delegate { on.IsChecked = win.Lit; now.Text = win.Says; why.Text = win.Why; why.Visibility = why.Text == "" ? Visibility.Collapsed : Visibility.Visible; }; live();
            Titulo big = new Titulo(Name_(s.ReplayMin), 96); TextBlock each = U.T("", 16, "Text"), more = U.T("", 14, "Mut"); more.Margin = new Thickness(0, 3, 0, 0); StackPanel use = U.V(each, more); use.VerticalAlignment = VerticalAlignment.Bottom; use.Margin = new Thickness(26, 0, 0, 8); Action size = delegate { each.Text = "É quanto cada clipe volta no tempo"; more.Text = "Cerca de " + U.Megas(s.Bytes(sw, sh, false)) + " por clipe"; }; size(); DockPanel top = new DockPanel { Height = 98 }; big.VerticalAlignment = VerticalAlignment.Bottom; SetDock(big, Dock.Left); top.Children.Add(big); top.Children.Add(use); top.SizeChanged += delegate { big.MaxWidth = Math.Max(200, top.ActualWidth * .62); }; Add(top, 24);
            Regua r = new Regua(Settings.Spans, Array.IndexOf(Settings.Spans, s.ReplayMin)); r.Moved += i => { s.ReplayMin = Settings.Spans[i]; big.Text = Name_(s.ReplayMin); size(); }; r.Done += i => win.SaveSettings(); Add(r, 26);
            Fill(738, 110, 300, r); Add(Row(260, Key_("Salvar o clipe", "Aperte depois da jogada, e o que passou fica salvo", () => s.HotSave, v => s.HotSave = v, () => new[] { s.HotRec, s.HotMark, s.HotCut }, "Trocar botão", true), Key_("Gravar direto", "Aperte para começar e de novo para parar", () => s.HotRec, v => s.HotRec = v, () => new[] { s.HotSave, s.HotMark, s.HotCut }, "Trocar botão de gravar direto")), 34);
            Add(Row(380, Partida_(), T("Escurecer se eu sair do jogo", s.HideOutside, v => s.HideOutside = v, "O clipe fica preto, sem mostrar o resto da tela"), Sw("Abrir junto com o Windows", RecApp.WithWindows, v => { try { RecApp.WithWindows = v; } catch (Exception e) { win.Notice(e.Message, true); } }, "Fica ao lado do relógio, sem abrir janela")), 24);
        }
        /// <summary>A mesma escolha da página Partida inteira, aqui onde se vê o que ela muda.</summary>
        FrameworkElement Partida_() { return Sw("Gravar a partida inteira", s.Matches, v => Again(() => s.Matches = v), s.Matches ? "Do abrir ao fechar do jogo, além dos seus clipes" : "Desligado, só os seus clipes são guardados"); }
        static string Name_(double m) { return m < 1 ? "30 segundos" : m == 1 ? "1 minuto" : m == 60 ? "1 hora" : m + " minutos"; }
        static StackPanel Caps(string keys)
        {
            StackPanel p = U.H(0); foreach (string k in keys.Split('+')) { TextBlock t = U.T(k == "" ? "+" : k, 21, "Text"); t.FontWeight = FontWeights.Bold; t.HorizontalAlignment = HorizontalAlignment.Center; Border b = U.Box(t, "Hover", 10, new Thickness(17, 10, 17, 11)); b.MinWidth = 54; b.BorderThickness = new Thickness(0, 0, 0, 4); b.SetResourceReference(Border.BorderBrushProperty, "Track"); b.Margin = new Thickness(0, 0, 8, 0); p.Children.Add(b); } return p;
        }
        /// <summary>A tecla desenhada é o próprio botão: clicou, ela espera a nova.</summary>
        FrameworkElement Key_(string title, string what, Func<string> get, Action<string> set, Func<string[]> taken, string label, bool vip = false)
        {
            TextBlock h = Head(title), msg = U.T("Trocar", 14, "Mut"); ContentControl caps = new ContentControl { Focusable = false, Content = Caps(Teclas.Pretty(get())), Margin = new Thickness(0, 16, 0, 14) }; TextBlock does = U.T(what, 14, "Mut"); does.LineHeight = 19; does.MinHeight = 38; does.Margin = new Thickness(0, 4, 0, 0); StackPanel v = U.V(h, does, caps, msg); bool wait = false; Border box = Tile(v, 22); box.Margin = new Thickness(0); box.BorderThickness = new Thickness(2); if (vip) Destaca(box); string aro = vip ? "DestaqueBorda" : "Raise"; box.SetResourceReference(Border.BorderBrushProperty, aro); box.MinHeight = 148; Button b = U.Btn("", null, "Tile"); b.Content = box; b.Margin = new Thickness(0, 0, 10, 10); b.VerticalAlignment = VerticalAlignment.Stretch; AutomationProperties.SetName(b, label);
            Action<string> end = x => { wait = false; capturing = win.Capturing = false; box.SetResourceReference(Border.BorderBrushProperty, aro); caps.Content = Caps(Teclas.Pretty(get())); win.Send("teclas"); msg.Text = x ?? "Trocar"; }; b.Click += delegate { if (wait) return; wait = true; capturing = win.Capturing = true; win.Send("soltar"); box.SetResourceReference(Border.BorderBrushProperty, "Acc"); caps.Content = Caps("Aperte agora"); msg.Text = "Esc cancela"; b.Focus(); }; b.LostKeyboardFocus += delegate { if (wait) end(null); };
            b.PreviewKeyDown += (o, e) => { if (!wait) return; e.Handled = true; string g = Teclas.Gesture(e); if (g == null) return; if (g == "Escape") { end("Nada mudou"); return; } if (!Teclas.Usable(g)) { msg.Text = "Junte com Ctrl, Alt ou Shift"; return; } if (taken().Contains(g)) { msg.Text = Teclas.Pretty(g) + " já é outro botão seu"; return; } win.Send("livre", 0, 0, g, r => { if (!wait) return; if (r.KeyError == g) { msg.Text = Teclas.Pretty(g) + " já é de outro programa"; return; } set(g); win.SaveSettings(); end("Pronto, trocado"); }); }; return b;
        }

        // ---- jogos ----
        static readonly Dictionary<string, ImageSource> arts = new Dictionary<string, ImageSource>(StringComparer.OrdinalIgnoreCase); int turn; const string ByHand = "Adicionado por você";
        /// <summary>A capa que a loja guardou ou, sem ela, o ícone do programa.</summary>
        static ImageSource Art(string pic, string exe)
        {
            string k = pic != "" ? pic : exe; ImageSource r; lock (arts) if (arts.TryGetValue(k, out r)) return r; r = null; try { if (pic != "") { BitmapImage b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.DecodePixelWidth = 340; b.UriSource = new Uri(pic); b.EndInit(); b.Freeze(); r = b; } else if (Path.IsPathRooted(exe) && File.Exists(exe)) r = Cover.Icon(exe, 256); } catch (Exception e) { Log.Write("capa de jogo", e); } lock (arts) arts[k] = r; return r;
        }
        /// <summary>Loja, mais o que a pessoa apontou, mais o que ela mandou ignorar.</summary>
        List<Owned> Shelf()
        {
            List<Owned> l = Acervo.All().Where(o => !o.Tool).ToList(); foreach (string p in s.MyGames.Concat(s.NotGames).Where(x => x.EndsWith("\\") || !Games.Ours(Path.GetFileNameWithoutExtension(x))).ToList()) if (!l.Any(o => Games.Touch(o.Key, p))) l.Add(new Owned { Exe = p.EndsWith("\\") ? "" : p, Dir = p.EndsWith("\\") ? p : "", Name = p.EndsWith("\\") ? Path.GetFileName(p.TrimEnd('\\')) : Games.NameOf(p, IntPtr.Zero), Store = ByHand });
            foreach (Owned o in l) if (o.Exe == "" && o.Pic == "") try { o.Exe = new DirectoryInfo(o.Dir).GetFiles("*.exe").Where(f => Games.Plain(f.FullName)).OrderByDescending(f => f.Length).Select(f => f.FullName).FirstOrDefault() ?? ""; } catch (Exception) { /* sem ícone, fica só o nome */ } return l.OrderBy(o => o.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        }
        bool Counts(Owned o) { return !s.NotGames.Any(m => Games.Touch(o.Key, m)); }
        void Games_()
        {
            int mine = ++turn; Titulo big = new Titulo("Jogos", 104) { VerticalAlignment = VerticalAlignment.Bottom }; TextBlock n = U.T("Procurando neste computador…", 16, "Mut"); n.VerticalAlignment = VerticalAlignment.Bottom; n.Margin = new Thickness(26, 0, 0, 10); DockPanel top = new DockPanel { Height = 98 }; SetDock(big, Dock.Left); top.Children.Add(big); top.Children.Add(n); top.SizeChanged += delegate { big.MaxWidth = Math.Max(200, top.ActualWidth * .55); }; Add(top);
            UniformGrid g = new UniformGrid { Margin = new Thickness(0, 0, -14, 0), VerticalAlignment = VerticalAlignment.Top, Columns = 5 }; g.SizeChanged += (o, e) => g.Columns = Math.Max(3, (int)(e.NewSize.Width / 156)); Add(g, 26);
            Add(Row(330, Sw("Gravar também o que o Klipa não conhece", s.Unknown, v => Again(() => s.Unknown = v), s.Unknown ? "Ligado, um programa comum em tela cheia pode ser gravado" : "Desligado, só os jogos daqui são gravados. Faltou algum? Adicione.", s.Unknown)), 14); Add(U.T("Mais de " + Acervo.Famosos.Values.Distinct().Count() / 50 * 50 + " jogos já são reconhecidos", 14, "Mut"), 18);
            ThreadPool.QueueUserWorkItem(delegate
            {
                List<Owned> l = null; List<ImageSource> a = null; try { l = Shelf(); a = l.Select(o => Art(o.Pic, o.Exe)).ToList(); } catch (Exception e) { Log.Write("lista de jogos", e); }
                Dispatcher.BeginInvoke(new Action(delegate { if (mine != turn || g.Parent != page) return; l = l ?? new List<Owned>(); Action count = delegate { int c = l.Count(Counts); big.Text = c == 0 ? "Jogos" : c + (c == 1 ? " jogo" : " jogos"); n.Text = l.Count == 0 ? "Nenhum encontrado ainda" : ""; }; count(); for (int i = 0; i < l.Count; i++) g.Children.Add(Capa(l[i], a[i], count)); g.Children.Add(Plus()); }));
            });
        }
        FrameworkElement Poster(FrameworkElement face, string name, TextBlock sub, out Grid body) { body = new Grid(); Grid b = body; b.Children.Add(face); b.SizeChanged += (o, e) => { if (e.WidthChanged) b.Height = Math.Round(e.NewSize.Width * 1.5); }; b.Height = 236; TextBlock t = U.T(name, 14, "Text"); t.TextWrapping = TextWrapping.NoWrap; t.TextTrimming = TextTrimming.CharacterEllipsis; t.Margin = new Thickness(1, 8, 0, 0); sub.Margin = new Thickness(1, 1, 0, 0); return U.V(b, t, sub); }
        FrameworkElement Capa(Owned o, ImageSource art, Action count)
        {
            bool on = Counts(o); Border face = new Border { CornerRadius = new CornerRadius(10) }; face.SetResourceReference(Border.BackgroundProperty, "Raise"); if (o.Pic != "" && art != null) face.Background = new ImageBrush(art) { Stretch = Stretch.UniformToFill }; else if (art != null) { Image i = new Image { Source = art, Width = 76, Height = 76 }; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); face.Child = i; } else { TextBlock i = U.T(o.Name.Substring(0, 1).ToUpper(), 64, "Mut"); i.HorizontalAlignment = HorizontalAlignment.Center; i.VerticalAlignment = VerticalAlignment.Center; face.Child = i; }
            TextBlock sub = U.T("", 13, "Mut"), tick = U.Glyph("\uE73E", 13); tick.Foreground = Brushes.Black; Border badge = new Border { Width = 28, Height = 28, CornerRadius = new CornerRadius(14), Background = Brushes.White, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 9, 9, 0), Child = tick, IsHitTestVisible = false }; tick.HorizontalAlignment = HorizontalAlignment.Center; tick.VerticalAlignment = VerticalAlignment.Center; Grid body; FrameworkElement v = Poster(face, o.Name, sub, out body); body.Children.Add(badge); Button b = U.Btn("", null, "Tile"); b.Content = v; b.Margin = new Thickness(0, 0, 14, 20); b.VerticalAlignment = VerticalAlignment.Top; b.ToolTip = o.Name;
            Action<bool> paint = slow => { sub.Text = on ? (o.Store == "" ? "Reconhecido" : o.Store) : "Ignorado"; AutomationProperties.SetName(b, o.Name + (on ? ", conta como jogo" : ", ignorado")); int ms = slow && SystemParameters.ClientAreaAnimation ? 180 : 0; face.BeginAnimation(OpacityProperty, new DoubleAnimation(on ? 1 : .26, TimeSpan.FromMilliseconds(ms))); badge.BeginAnimation(OpacityProperty, new DoubleAnimation(on ? 1 : 0, TimeSpan.FromMilliseconds(ms))); }; paint(false);
            b.Click += delegate { on = !on; win.Mark(o.Key, on ? (o.Store == ByHand ? 1 : -1) : 0); paint(true); count(); }; if (o.Store != ByHand) return b;
            Button x = U.Btn("", () => { win.Mark(o.Key, -1); Show(last); }, "Bare"); TextBlock xg = U.Glyph("\uE711", 11); xg.Foreground = Brushes.White; xg.HorizontalAlignment = HorizontalAlignment.Center; xg.VerticalAlignment = VerticalAlignment.Center; x.Content = new Border { Width = 28, Height = 28, CornerRadius = new CornerRadius(14), Background = new SolidColorBrush(Color.FromArgb(190, 0, 0, 0)), Child = xg }; x.HorizontalAlignment = HorizontalAlignment.Left; x.VerticalAlignment = VerticalAlignment.Top; x.Margin = new Thickness(9, 9, 0, 0); x.ToolTip = "Remover da lista"; AutomationProperties.SetName(x, "Remover " + o.Name + " da lista"); body.Children.Add(x); return b;
        }
        FrameworkElement Plus()
        {
            TextBlock p = U.Glyph("\uE710", 34); p.HorizontalAlignment = HorizontalAlignment.Center; p.VerticalAlignment = VerticalAlignment.Center; Grid face = new Grid(); System.Windows.Shapes.Rectangle r = new System.Windows.Shapes.Rectangle { RadiusX = 10, RadiusY = 10, StrokeThickness = 2, StrokeDashArray = new DoubleCollection { 4, 4 }, Fill = Brushes.Transparent }; r.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, "Track"); face.Children.Add(r); face.Children.Add(p); Grid body; Button b = U.Btn("", () => { page.Children.Clear(); live = fit = null; turn++; Pick(); sv.ScrollToTop(); }, "Tile"); b.Content = Poster(face, "Adicionar jogo", U.T("Faltou algum?", 13, "Mut"), out body); b.Margin = new Thickness(0, 0, 14, 20); b.VerticalAlignment = VerticalAlignment.Top; AutomationProperties.SetName(b, "Adicionar jogo"); return b;
        }
        /// <summary>A pessoa aponta o jogo: entre os programas abertos agora ou procurando o arquivo.</summary>
        void Pick()
        {
            int mine = ++turn; Titulo t = new Titulo("Qual é o jogo?", 64); Add(t); Add(U.T("Abertos agora", 16, "Mut"), 12); ContentControl list = new ContentControl { Focusable = false }; Add(list, 26); string sign = null;
            Action<string, string> take = (exe, name) => { win.Mark(exe, 1); win.Notice(Games.Plain(exe) ? name + " agora conta como jogo." : name + " parece ser só o lançador.", false); Show("Jogos"); };
            Action look = delegate
            {
                if (list.Parent != page || mine != turn) return; List<OpenApp> l = Games.Running().Where(x => Path.IsPathRooted(x.Exe) && Games.Plain(x.Exe) && Games.Judge(x.Exe, s) != 2).ToList(); string now = string.Join("|", l.Select(x => x.Exe)); if (now == sign) return; sign = now; if (l.Count == 0) { list.Content = U.T("Abra o jogo e ele aparece aqui", 15, "Mut"); return; }
                list.Content = Row(300, l.Select(x => { Image i = new Image { Width = 32, Height = 32, Margin = new Thickness(0, 0, 14, 0), Source = Art("", x.Exe) }; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); TextBlock a = U.T(x.Title, 15, "Text"), c = U.T(Path.GetFileName(x.Exe), 13, "Mut"); foreach (TextBlock y in new[] { a, c }) { y.TextWrapping = TextWrapping.NoWrap; y.TextTrimming = TextTrimming.CharacterEllipsis; } StackPanel v = U.V(a, c); v.VerticalAlignment = VerticalAlignment.Center; DockPanel d = new DockPanel { MinHeight = 48 }; SetDock(i, Dock.Left); d.Children.Add(i); d.Children.Add(v); Border z = Tile(d); z.Margin = new Thickness(0); string exe = x.Exe; Button b = U.Btn("", () => take(exe, Games.NameOf(exe, IntPtr.Zero)), "Tile"); b.Content = z; b.Margin = new Thickness(0, 0, 10, 10); b.ToolTip = exe; AutomationProperties.SetName(b, "Marcar " + Path.GetFileName(exe)); return (FrameworkElement)b; }).ToArray());
            }; look(); live = look;
            Button find = U.Btn("Procurar no computador", () => { Microsoft.Win32.OpenFileDialog d = new Microsoft.Win32.OpenFileDialog { Title = "Escolha o programa do jogo", Filter = "Programas|*.exe;*.lnk" }; if (d.ShowDialog(win) != true) return; if (!d.FileName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) { win.Notice("Esse atalho não leva a um programa.", true); return; } take(d.FileName, Games.NameOf(d.FileName, IntPtr.Zero)); }, "Glass"), back = U.Btn("Cancelar", () => Show("Jogos"), "Plain"); find.Margin = new Thickness(0, 0, 6, 0); Add(U.H(0, find, back), 24);
        }

        // ---- qualidade ----
        void Quality()
        {
            int cur = s.RecPreset; Fatias f = new Fatias(cur) { Height = 330 }; U.Night(f); Action mark = null; List<TextBlock[]> notes = new List<TextBlock[]>(); for (int i = 0; i < Settings.RecNames.Length; i++)
            {
                int k = i; Settings z = new Settings { ReplayMin = 1, SysAudio = s.SysAudio, Mic = s.Mic, RecH264 = s.RecH264 }; z.SetRecPreset(i); Titulo n = new Titulo(Settings.RecNames[i], 54); string[] p = Settings.RecNotes[i].Split(new[] { ", " }, StringSplitOptions.None); TextBlock a = U.T(p[0], 16, "Text"), b = U.T(p[1] + " por segundo", 15, "Text"), c = U.T("Cerca de " + U.Megas(z.Bytes(sw, sh, false)) + " por minuto", 15, "Mut"); foreach (TextBlock y in new[] { a, b, c }) { y.TextWrapping = TextWrapping.NoWrap; y.TextTrimming = TextTrimming.CharacterEllipsis; } a.FontWeight = FontWeights.Bold; a.TextWrapping = TextWrapping.Wrap; a.Margin = new Thickness(0, 9, 0, 0); notes.Add(new[] { b, c });
                StackPanel v = U.V(n, a, b, c); v.VerticalAlignment = VerticalAlignment.Bottom; v.Margin = new Thickness(18, 18, 14, 18); Button t = U.Btn("", () => { Set(() => s.SetRecPreset(k)); f.Now = k; mark(); Fine(false); }, "Bare"); t.Content = v; t.HorizontalContentAlignment = HorizontalAlignment.Stretch; t.VerticalContentAlignment = VerticalAlignment.Bottom; AutomationProperties.SetName(t, "Qualidade " + Settings.RecNames[i]); f.Children.Add(t);
            }
            mark = delegate { for (int i = 0; i < notes.Count; i++) foreach (TextBlock y in notes[i]) y.Visibility = i == f.Now ? Visibility.Visible : Visibility.Collapsed; }; mark(); Add(f); Fill(410, 270, 520, f); page.Children.Add(fine); Fine(true);
        }
        readonly StackPanel fine = new StackPanel(); /// <summary>Os números exatos, que acompanham a fatia escolhida.</summary>
        void Fine(bool first)
        {
            fine.Children.Clear(); Panel was = fine.Parent as Panel; if (was != null && was != page) was.Children.Remove(fine); int[] hs = { 720, 1080, 1440, 0 }, fp = { 30, 60, 120 }; List<MonitorItem> mo = new List<MonitorItem>(); try { mo = ScreenGrabber.Monitors(); } catch (Exception e) { Log.Write("monitores", e); } TextBlock h = Head(s.RecPreset < 0 ? "Do seu jeito" : "Ajuste fino"); h.Margin = new Thickness(0, 30, 0, 14); fine.Children.Add(h);
            fine.Children.Add(Row(185, Labeled("Resolução", U.Combo(new object[] { "720p", "1080p", "1440p", "Igual à tela" }, Math.Max(0, Array.IndexOf(hs, s.RecHeight)), i => Again(() => s.RecHeight = hs[i]))), Labeled("Quadros por segundo", U.Combo(new object[] { "30", "60", "120" }, Math.Max(0, Array.IndexOf(fp, s.RecFps)), i => Again(() => s.RecFps = fp[i]))), Labeled("Nitidez", U.Combo(new object[] { "Leve", "Boa", "Alta" }, s.RecQuality, i => Again(() => s.RecQuality = i))), mo.Count > 1 ? Labeled("Tela, quando não há jogo", U.Combo(mo.Cast<object>(), Math.Max(0, mo.FindIndex(x => x.Adapter == s.Adapter && x.Output == s.Output)), i => Set(() => { s.Adapter = mo[i].Adapter; s.Output = mo[i].Output; }))) : null));
            FrameworkElement t = Row(330, RecordOptions.CanHevc ? Sw("Formato que abre em tudo", s.RecH264, v => Again(() => s.RecH264 = v), "Para celular e programas antigos. Ocupa mais espaço") : null, T("Mostrar o ponteiro do mouse", s.Cursor, v => s.Cursor = v)); Gap(t, 18); fine.Children.Add(t);
        }

        // ---- som ----
        void Sound()
        {
            Func<bool, string, Action<string>, string, bool, FrameworkElement> pick = (capture, id, set, name, on) =>
            {
                List<AudioDevice> l = new List<AudioDevice>(); try { l = Wasapi.List(capture); } catch (Exception e) { Log.Write("aparelhos de som", e); } if (l.Count == 0) { TextBlock no = U.T(capture ? "Nenhum microfone encontrado." : "Nenhuma saída de som encontrada.", 14, "Mut"); no.Margin = new Thickness(0, 18, 0, 8); return no; }
                List<object> names = new List<object> { "O padrão do Windows" }; names.AddRange(l.Select(x => (object)x.Name)); ComboBox b = (ComboBox)U.Combo(names, Math.Max(0, l.FindIndex(x => x.Id == id) + 1), i => Again(() => set(i == 0 ? "" : l[i - 1].Id))); b.Height = 42; foreach (string k in new[] { "Raise", "Field" }) b.Resources[k] = Application.Current.Resources["Panel"]; b.SetResourceReference(Control.BackgroundProperty, "Panel"); AutomationProperties.SetName(b, name); b.IsEnabled = on; b.Margin = new Thickness(0, 14, 0, 0); return b;
            };
            Espectro a = new Espectro(), m = new Espectro(); TextBlock sa = U.T("", 14, "Mut"), sm = U.T("", 14, "Mut");
            Func<string, bool, Action<bool>, Espectro, TextBlock, FrameworkElement, double, double, Action<double>, FrameworkElement, FrameworkElement> box = (t, on, set, p, say, dev, val, def, gain, more_) => { CheckBox c = U.Toggle(t, on, x => Again(() => set(x))); ((TextBlock)c.Content).FontWeight = FontWeights.Bold; c.FontSize = 18; p.Margin = new Thickness(0, 14, 0, 14); p.Opacity = on ? 1 : .4; SliderRow r = new SliderRow("Volume no clipe", 0, 2, val, def, 100, "0", x => { gain(x); Later(); }); r.IsEnabled = on; r.Opacity = on ? 1 : .4; StackPanel v_ = U.V(c, say, dev, p, r); if (more_ != null) v_.Children.Add(more_); return Tile(v_, 24); }; CheckBox clean = null; if (s.Mic) { clean = U.Toggle("Reduzir ruído", s.MicClean, x => { s.MicClean = x; Later(); }); clean.Margin = new Thickness(0, 10, 0, 0); }
            Add(Row(380, box("Jogo e computador", s.SysAudio, v => s.SysAudio = v, a, sa, pick(false, s.SysId, v => s.SysId = v, "Saída de som", s.SysAudio), s.SysGain, 1, v => s.SysGain = v, null), box("Meu microfone", s.Mic, v => s.Mic = v, m, sm, pick(true, s.MicId, v => s.MicId = v, "Microfone", s.Mic), s.MicGain, 1.3, v => s.MicGain = v, clean))); bool apart = s.Apart, lanes = s.SysAudio && (s.Mic || apart && s.OtherSound), more = lanes || s.SysAudio && apart; if (more) Add(Row(380, s.SysAudio && apart ? Sw("Gravar os outros programas", s.OtherSound, v => Again(() => s.OtherSound = v), s.OtherSound ? "Chamada, música e navegador" : "Só o jogo entra no clipe") : null, lanes ? T("Faixas de áudio separadas", s.SplitSound, v => s.SplitSound = v, (apart && s.OtherSound ? s.Mic ? "Jogo, programas e voz" : "Jogo e programas" : "Jogo e voz") + ", para o Klipa Editor") : null), 8); Fill((more ? 520 : 440) + (clean != null ? 40 : 0), 110, 300, a, m);
            // os aparelhos só ficam abertos com esta página na tela
            Escuta ea = null, em = null; Action shut = delegate { if (ea != null) ea.Dispose(); if (em != null) em.Dispose(); ea = em = null; }; Action<Escuta, Espectro, TextBlock, bool, double, string, string> beat = (e, p, say, on, gain, yes, none) => { if (e != null) p.Feed(e.Now(), gain); string x = !on ? "Desligado" : e != null && e.Failed ? "Sem sinal deste aparelho" : p.Loud ? "Alto demais" : p.Heard ? yes : none; if (say.Text != x) { say.Text = x; say.SetResourceReference(TextBlock.ForegroundProperty, p.Loud && on ? "Err" : "Mut"); } };
            DispatcherTimer tick = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(33) }; EventHandler step = delegate { if (win.WindowState == WindowState.Minimized || !win.IsVisible) { shut(); return; } if (s.SysAudio && ea == null) ea = new Escuta(true, s.SysId); if (s.Mic && em == null && !win.Quiet) em = new Escuta(false, s.MicId); beat(ea, a, sa, s.SysAudio, s.SysGain, "Tocando agora", "Nada tocando agora"); beat(em, m, sm, s.Mic, s.MicGain, "Ouvindo você", "Fale para testar"); }; tick.Tick += step; leave = delegate { tick.Stop(); shut(); }; step(null, null); tick.Start();
        }

        // ---- cartão ----
        void Card_()
        {
            Grid hold = new Grid { Height = 400 }; hold.Children.Add(U.Box(null, "Raise", 12, new Thickness(0))); Cantos c = null; Add(hold); Fill(262, 230, 700, hold);
            Arte.Pedir("cartao", true, () => new[] { Arte.K(1280, 720, 380, 452, 170, true, .8), Arte.K(384, 216, 128, 128, 44, true, 1) }, a =>
            {
                PngBitmapEncoder p = new PngBitmapEncoder(); p.Frames.Add(BitmapFrame.Create(a[1])); MemoryStream png = new MemoryStream(); p.Save(png); BitmapImage im = new BitmapImage(); im.BeginInit(); im.CacheOption = BitmapCacheOption.OnLoad; im.StreamSource = new MemoryStream(Sticker.Png(new Sticker.Card { Title = "Clipe salvo", Sub = Teclas.Span(s.ReplayMin * 60) + (win.St.Game != "" ? " de " + win.St.Game : ""), Img = png.ToArray() }, 2)); im.EndInit(); im.Freeze();
                Herois.Vez(s.NotGames, s.Scenes, l => { hold.Children.Clear(); hold.Children.Add(c = new Cantos(l ?? a[0], im, s.Corner, i => Set(() => s.Corner = i)) { Shown = s.Bubble }); });
            });
            TextBlock h = U.T("Não sai na gravação", 15, "Mut"); Add(h, 16); Button see = U.Btn("", () => win.Send("aviso"), "Tile"); TextBlock st = U.T("Testar na tela", 15, "Text"); st.VerticalAlignment = VerticalAlignment.Center; TextBlock sg = U.Glyph("\uF5B0", 13); DockPanel sp = new DockPanel { MinHeight = 44 }; SetDock(sg, Dock.Right); sp.Children.Add(sg); sp.Children.Add(st); Border sb = Tile(sp); sb.Margin = new Thickness(0); see.Content = sb; see.Margin = new Thickness(0, 0, 10, 10); see.VerticalAlignment = VerticalAlignment.Top; AutomationProperties.SetName(see, "Testar na tela");
            Add(Row(290, T("Mostrar o cartão", s.Bubble, v => { s.Bubble = v; if (c != null) c.Shown = v; see.IsEnabled = v; see.Opacity = v ? 1 : .4; }), T("Tocar um som ao salvar", s.ClipSound, v => s.ClipSound = v), see), 18); see.IsEnabled = s.Bubble; see.Opacity = s.Bubble ? 1 : .4;
        }

        // ---- clipes ----
        static readonly double[] limits = { 0, 25, 50, 100, 200 }; int asked = -1; /* limite escolhido que ainda espera a confirmação */
        /// <summary>Escolher um limite menor que o que já existe pergunta antes de mexer em qualquer clipe.</summary>
        static string Many(List<ClipFile> l) { int m = l.Count(x => x.Match), c = l.Count - m; string a = c == 0 ? "" : c + (c == 1 ? " clipe" : " clipes"), b = m == 0 ? "" : m + (m == 1 ? " partida" : " partidas"); return a + (a != "" && b != "" ? " e " : "") + b; }
        static readonly double[] rooms = { 10, 20, 50, 100 }; int drop = -1;
        /// <summary>A partida inteira tem a página dela: liga, mostra o que faz, diz quanto espaço usa e como achar as jogadas depois.</summary>
        void Whole()
        {
            int now = 0; for (int i = 1; i < rooms.Length; i++) if (Math.Abs(rooms[i] - s.MatchLimit) < Math.Abs(rooms[now] - s.MatchLimit)) now = i; Func<double, List<ClipFile>> old = gb => { try { return Partidas.Over(s.ClipFolder, gb * 1024 * 1024 * 1024); } catch (Exception e) { Log.Write("limite das partidas", e); return new List<ClipFile>(); } };
            CheckBox on = new CheckBox { Style = (Style)Application.Current.FindResource("Live"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 18, 0), IsChecked = s.Matches }; AutomationProperties.SetName(on, "Gravar a partida inteira"); on.Click += delegate { drop = -1; Again(() => s.Matches = on.IsChecked == true); }; TextBlock is_ = Head(s.Matches ? "Gravar a partida inteira" : "Partida inteira desligada"); is_.FontSize = 19; StackPanel says = U.V(is_, U.T(s.Matches ? "Você joga, e o jogo todo vira um vídeo" : "Só os clipes que você salvar ficam guardados", 15, "Mut")); says.VerticalAlignment = VerticalAlignment.Center; Button see = U.Btn("Ver partidas", () => { win.Back(); win.ShowWall(true); }); see.Height = 42; see.SetResourceReference(Control.BackgroundProperty, "Hover"); see.VerticalAlignment = VerticalAlignment.Center; DockPanel power = new DockPanel(); SetDock(on, Dock.Left); SetDock(see, Dock.Right); power.Children.Add(on); power.Children.Add(see); power.Children.Add(says); Border first = Destaca(Tile(power, 22)); first.Margin = new Thickness(0); Add(first);
            if (!s.Matches) return;
            Add(Head("Espaço para as partidas"), 30); FrameworkElement g = U.Segment(rooms.Select(x => "Até " + x + " GB").ToArray(), drop >= 0 ? drop : now, i => { drop = -1; if (old(rooms[i]).Count > 0) drop = i; else s.MatchLimit = rooms[i]; Again(delegate { }); }); Grid h = new Grid(); h.ColumnDefinitions.Add(new ColumnDefinition { MaxWidth = 620 }); h.Children.Add(g); Add(h, 12);
            if (drop >= 0) { List<ClipFile> l = old(rooms[drop]); int k = drop; TextBlock t = U.T((l.Count == 1 ? "1 partida antiga vai ser apagada" : l.Count + " partidas antigas vão ser apagadas") + " de vez, " + U.Bytes(l.Sum(x => (double)x.Size)), 15, "Warn"); t.VerticalAlignment = VerticalAlignment.Center; t.Margin = new Thickness(0, 0, 16, 0); Button yes = U.Btn("Apagar de vez", () => { drop = -1; string f = s.ClipFolder; double m = rooms[k]; Again(() => { s.Matches = true; s.MatchLimit = m; }); System.Threading.ThreadPool.QueueUserWorkItem(delegate { int n = Partidas.Trim(f, m, 0); Dispatcher.BeginInvoke(new Action(delegate { win.Rescan(); win.Notice(n == 1 ? "1 partida apagada" : n + " partidas apagadas", false); })); }); }, "Primary"), no = U.Btn("Cancelar", () => { drop = -1; Show(last); }); foreach (Button x in new[] { yes, no }) x.Height = 38; Add(U.H(8, t, yes, no), 14); }
            else { double hours = s.MatchLimit * 1024 * 1024 * 1024 / Math.Max(1, s.Hour(sw, sh)); string fit_ = hours < 2 ? (int)(hours * 60) + " minutos" : (int)hours + " horas"; Add(U.T("Cabem cerca de " + fit_ + " de jogo. Quando enche, as partidas mais antigas são apagadas.", 14, "Mut"), 12); }
            Add(Head("Enquanto você joga"), 30); FrameworkElement auto = T("Marcar as jogadas sozinho", s.Plays, v => { s.Plays = v; Dispatcher.BeginInvoke(new Action(() => Show(last))); if (v && Jogadas.Pedem.Contains(win.St.Game)) win.Notice("Vale quando você abrir o jogo de novo", false); }, "Seus abates e gols viram marcas na partida. Só em alguns jogos."); Add(Row(380, Key_("Marcar o momento", RecWindow.Marca_, () => s.HotMark, v => s.HotMark = v, () => new[] { s.HotRec, s.HotSave, s.HotCut }, "Trocar botão de marcar"), Key_("Separar a partida", "Fecha esta em um vídeo e começa outra, sem sair do jogo", () => s.HotCut, v => s.HotCut = v, () => new[] { s.HotRec, s.HotSave, s.HotMark }, "Trocar botão de separar")), 12); Add(Row(380, auto), 10);
            if (s.Plays) { TextBlock dota = U.T("Para o Dota 2 contar, escreva -gamestateintegration nas opções de inicialização dele, na Steam.", 14, "Mut"); dota.Visibility = Visibility.Collapsed; Add(dota, 14); System.Threading.ThreadPool.QueueUserWorkItem(delegate { bool has = false; try { has = Acervo.All().Any(o => o.Name == Jogadas.Dota); } catch (Exception e) { Log.Write("Dota 2", e); } if (has) Dispatcher.BeginInvoke(new Action(() => dota.Visibility = Visibility.Visible)); }); }
        }
        void Limit()
        {
            Add(Head("Limite dos clipes"), 30); int now = Math.Max(0, Array.IndexOf(limits, s.ClipLimit)); FrameworkElement g = U.Segment(limits.Select(x => x == 0 ? "Sem limite" : x + " GB").ToArray(), asked >= 0 ? asked : now, i => { asked = -1; if (limits[i] > 0 && Over(limits[i]).Count > 0) asked = i; else s.ClipLimit = limits[i]; Again(delegate { }); }); Grid h = new Grid(); h.ColumnDefinitions.Add(new ColumnDefinition { MaxWidth = 620 }); h.Children.Add(g); Add(h, 12);
            if (asked >= 0) { List<ClipFile> l = Over(limits[asked]); double b = l.Sum(x => (double)x.Size); int k = asked; TextBlock t = U.T((l.Count == 1 ? "1 clipe antigo vai" : l.Count + " clipes antigos vão") + " para a lixeira, " + U.Bytes(b), 15, "Warn"); t.VerticalAlignment = VerticalAlignment.Center; t.Margin = new Thickness(0, 0, 16, 0); Button yes = U.Btn("Mandar para a lixeira", () => { asked = -1; string f = s.ClipFolder; double m = limits[k]; Again(() => s.ClipLimit = m); System.Threading.ThreadPool.QueueUserWorkItem(delegate { int n = Clips.Trim(f, m); Dispatcher.BeginInvoke(new Action(delegate { win.Rescan(); win.Notice(n == 0 ? "Este disco não tem lixeira. Nenhum clipe saiu." : n == 1 ? "1 clipe foi para a lixeira" : n + " clipes foram para a lixeira", n == 0); })); }); }, "Primary"), no = U.Btn("Cancelar", () => { asked = -1; Show(last); }); foreach (Button x in new[] { yes, no }) x.Height = 38; Add(U.H(8, t, yes, no), 14); }
            else if (s.ClipLimit > 0) Add(U.T("Os mais antigos vão para a lixeira. Renomeados e usados em projetos ficam.", 14, "Mut"), 12);
        }
        List<ClipFile> Over(double gb) { try { return Clips.Over(s.ClipFolder, gb); } catch (Exception e) { Log.Write("limite", e); return new List<ClipFile>(); } }
        void Files()
        {
            List<ClipFile> l = win.Clips_; double mine = l.Sum(x => (double)x.Size), free = 0, all = 0; try { DriveInfo d = new DriveInfo(IOPathRoot(s.ClipFolder)); free = d.AvailableFreeSpace; all = d.TotalSize; } catch (Exception) { /* pasta de rede ou disco desligado: fica sem a barra */ }
            Titulo big = new Titulo(l.Count == 0 ? "Nenhum clipe" : U.Bytes(mine), 104); TextBlock n = U.T(l.Count == 0 ? "O primeiro aparece aqui." : "em " + Many(l) + "." + (free > 0 ? " Ainda cabem " + U.Bytes(free) + "." : ""), 16, "Mut"); n.VerticalAlignment = VerticalAlignment.Bottom; n.Margin = new Thickness(26, 0, 0, 10); DockPanel top = new DockPanel(); SetDock(big, Dock.Left); top.Children.Add(big); top.Children.Add(n); top.SizeChanged += delegate { big.MaxWidth = Math.Max(200, top.ActualWidth * .62); }; Add(top);
            if (all > 0) { Grid bar = new Grid { Height = 26 }; double other = Math.Max(0, all - free - mine); double[] w = { Math.Max(mine, all * .004), other, free }; string[] ink = { "Acc", "Track", "Raise" }; for (int i = 0; i < 3; i++) { bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(w[i], GridUnitType.Star) }); Border b = U.Box(null, ink[i], 5, new Thickness(0)); b.Margin = new Thickness(0, 0, i < 2 ? 3 : 0, 0); Grid.SetColumn(b, i); bar.Children.Add(b); } Add(bar, 26); StackPanel key = U.H(0); foreach (string[] k in new[] { new[] { "Acc", "Clipes e partidas" }, new[] { "Track", "Outras coisas, " + U.Bytes(other) }, new[] { "Raise", "Livre, " + U.Bytes(free) } }) { Border dot = U.Box(null, k[0], 4, new Thickness(0)); dot.Width = dot.Height = 13; dot.VerticalAlignment = VerticalAlignment.Center; dot.Margin = new Thickness(0, 0, 8, 0); TextBlock t = U.T(k[1], 14, "Text"); t.Margin = new Thickness(0, 0, 24, 0); key.Children.Add(dot); key.Children.Add(t); } Add(key, 12); }
            TextBlock path = U.T(s.ClipFolder, 15, "Text"); path.TextWrapping = TextWrapping.NoWrap; path.TextTrimming = TextTrimming.CharacterEllipsis; path.ToolTip = s.ClipFolder; path.VerticalAlignment = VerticalAlignment.Center; Button open = U.Btn("Abrir pasta", () => { try { Directory.CreateDirectory(s.ClipFolder); Process.Start(s.ClipFolder); } catch (Exception e) { win.Notice(e.Message, true); } }), swap = U.Btn("Trocar", () => { using (System.Windows.Forms.FolderBrowserDialog d = new System.Windows.Forms.FolderBrowserDialog { SelectedPath = s.ClipFolder }) if (d.ShowDialog() == System.Windows.Forms.DialogResult.OK) { Again(() => s.ClipFolder = d.SelectedPath); win.Rescan(); } }); foreach (Button b in new[] { open, swap }) { b.Height = 38; b.SetResourceReference(Control.BackgroundProperty, "Hover"); b.Margin = new Thickness(8, 0, 0, 0); } StackPanel bt = U.H(0, open, swap); DockPanel fd = new DockPanel { MinHeight = 46 }; SetDock(bt, Dock.Right); fd.Children.Add(bt); fd.Children.Add(path); Border ft = Tile(fd); ft.Margin = new Thickness(0); Add(ft, 30); Limit();
            var games = l.GroupBy(x => x.Game).Select(g => new { g.Key, N = g.Count(), Size = g.Sum(x => (double)x.Size) }).OrderByDescending(x => x.Size).Take(6).ToList(); if (games.Count > 1) { Add(Head("Por jogo"), 30); double most = games.Max(x => x.Size); foreach (var g in games) { TextBlock a = U.T(g.Key, 15, "Text"), z = U.T(Many(l.Where(x => x.Game == g.Key).ToList()) + ", " + U.Bytes(g.Size), 14, "Mut"); DockPanel t = new DockPanel(); SetDock(z, Dock.Right); t.Children.Add(z); t.Children.Add(a); Grid bar = new Grid { Height = 8, Margin = new Thickness(0, 7, 0, 0) }; bar.Children.Add(U.Box(null, "Raise", 4, new Thickness(0))); Border fill = U.Box(null, "Acc", 4, new Thickness(0)); fill.HorizontalAlignment = HorizontalAlignment.Left; double part = g.Size / most; bar.SizeChanged += delegate { fill.Width = Math.Max(8, bar.ActualWidth * part); }; bar.Children.Add(fill); Add(U.V(t, bar), 14); } }
            Add(U.T("Tudo fica só neste computador", 14, "Mut"), 30);
        }
        static string IOPathRoot(string p) { return Path.GetPathRoot(Path.GetFullPath(p)); }

        // ---- claro ou escuro ----
        void Colors_()
        {
            Add(new Temas(s.Theme, i => { s.Theme = i; Dress(); }) { MaxWidth = 1040, HorizontalAlignment = HorizontalAlignment.Stretch });
            Add(T("Vídeos de jogos no fundo", s.Scenes, v => { s.Scenes = v; win.Videos(); }, "Trechos da propaganda oficial, vindos da Steam. Ocupam 8 MB."), 24);
        }
        // ---- sobre ----
        void About()
        {
            Add(new Titulo("Klipa Recorder", 64)); Add(U.T("Versão " + System.Reflection.Assembly.GetExecutingAssembly().GetName().Version.ToString(3), 16, "Mut"), 12); Button up = U.Btn("Procurar atualização", () => win.Novidade.Pedir()); up.HorizontalAlignment = HorizontalAlignment.Left; Add(up, 14); CheckBox av = U.Toggle("Avisar quando sair versão nova", win.S.News, v => { win.S.News = v; win.SaveSettings(); }); av.MaxWidth = 420; av.HorizontalAlignment = HorizontalAlignment.Left; Add(av, 12); Add(U.Autoria(), 44); if (Apoio.On) { Border ap = Tile(Apoio.Painel((t, bad) => win.Notice(t, bad)), 24); ap.HorizontalAlignment = HorizontalAlignment.Left; Add(ap, 22); } TextBlock l = U.T("Letras: Archivo e Archivo Expanded", 14, "Mut"); Add(l, 6);
            string f = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Licenças.txt"); StackPanel b = U.H(8, U.Btn("Conhecer o Klipa", win.Hello), U.Sugestao(m => win.Notice(m, true)), U.Pagina(m => win.Notice(m, true))); if (File.Exists(f)) b.Children.Add(U.Btn("Ver as licenças", () => { try { Process.Start(Path.Combine(Environment.SystemDirectory, "notepad.exe"), "\"" + f + "\""); } catch (Exception e) { win.Notice(e.Message, true); } })); Add(b, 22);
        }
        void Dress() { U.ApplyTheme(s); win.Recolor(); Again(() => { }); }
    }
}

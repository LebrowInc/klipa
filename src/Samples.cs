// Amostras vivas: quadradinhos que mostram o efeito, a animação ou o texto acontecendo, desenhados pelo mesmo motor do vídeo final.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace Klipa
{
    /// <summary>Sequências curtas prontas na memória: cada uma é desenhada uma vez só.</summary>
    public static class Reels
    {
        /// <summary>Com que pressa as amostras chegam à tela. Abaixo disto o Windows as deixa esperando até 0,4 s enquanto a janela redesenha, e a lista abre vazia.</summary>
        public const DispatcherPriority Pressa = DispatcherPriority.Loaded;
        const int W = 176, H = 108; const double Fps = 16; static readonly Dictionary<string, BitmapSource[]> cache = new Dictionary<string, BitmapSource[]>(); static readonly Dictionary<string, Action<BitmapSource[]>> waiting = new Dictionary<string, Action<BitmapSource[]>>();
        public static void Pictures() { if (Compositor.Own.Count > 0) return; Compositor.Own["klipa:marca"] = Logo.Icone(240, false); Compositor.Own["klipa:cena"] = Arte.Amostra(); Compositor.Own["klipa:cor"] = Arte.Amostra(true); }
        public static Clip Marca() { return new Clip { Kind = MediaKind.Image, Path = "klipa:marca", SrcW = 240, SrcH = 240, Scale = 0.8, Dur = 60 }; }
        static void Get(Editor ed, string key, Project p, double from, double to, Action<BitmapSource[]> done)
        {
            BitmapSource[] f; if (cache.TryGetValue(key, out f)) { done(f); return; } Action<BitmapSource[]> w; if (waiting.TryGetValue(key, out w)) { waiting[key] = w + done; return; } waiting[key] = done; Dispatcher ui = Application.Current.Dispatcher; int n = Math.Max(2, (int)Math.Round((to - from) * Fps));
            ed.Player.Post(delegate (Compositor c) { BitmapSource[] r = new BitmapSource[n]; for (int i = 0; i < n; i++) r[i] = U.Bitmap(c.Snap(p, from + (to - from) * i / (n - 1), W, H), W, H); ui.BeginInvoke(Pressa, new Action(delegate { cache[key] = r; Action<BitmapSource[]> d = waiting[key]; waiting.Remove(key); d(r); })); });
        }
        static Project Stage(Clip c, string back) { Project p = Project.New(); p.W = W * 4; p.H = H * 4; p.Back = back; p.Main.Clips.Add(c); return p; }
        /// <param name="part">0 = entrada, 1 = durante, 2 = saída</param>
        public static void Anim(Editor ed, int part, int i, Action<BitmapSource[]> done)
        {
            Pictures(); Clip c = i == Catalog.Typing && part != 1 ? new Clip { Kind = MediaKind.Text, Text = "klipa", Size = 300, Font = "Shrikhand", Shadow = 0 } : Marca(); double a = 0, b = 1.1; c.Dur = 60; if (part == 0) { c.AnimIn = i; c.AnimInDur = 0.8; } else if (part == 1) { c.AnimLoop = i; b = i == 0 ? 0.2 : i == 1 ? 2.618 : i == 2 ? 1.208 : i == 3 ? 1.745 : i == 4 ? 1.5 : i == 5 ? 0.967 : 1.047; } else { c.Dur = 1; c.AnimOut = i; c.AnimOutDur = 0.8; b = 0.998; }
            Get(ed, "a" + part + "|" + i, Stage(c, "#1C1C1C"), a, b, done);
        }
        const double TextRest = 1.45; static readonly Dictionary<int, BitmapSource> still = new Dictionary<int, BitmapSource>();
        /// <summary>O texto parado, para encher a lista de uma vez.</summary>
        public static void TextStill(Editor ed, int i, Action<BitmapSource> done)
        {
            BitmapSource b; if (still.TryGetValue(i, out b)) { done(b); return; } Project p = TextStage(i); Dispatcher ui = Application.Current.Dispatcher; ed.Player.Post(delegate (Compositor c) { BitmapSource s = U.Bitmap(c.Snap(p, TextRest, W, H), W, H); ui.BeginInvoke(Pressa, new Action(delegate { still[i] = s; done(s); })); });
        }
        /// <summary>O texto se mexendo. São muitos quadros, então só existe enquanto o ponteiro está em cima.</summary>
        public static void Text(Editor ed, int i, Action<BitmapSource[]> done) { Project p = TextStage(i); Dispatcher ui = Application.Current.Dispatcher; ed.Player.Post(delegate (Compositor c) { BitmapSource[] r = new BitmapSource[(int)(2.59 * Fps)]; for (int k = 0; k < r.Length; k++) r[k] = U.Bitmap(c.Snap(p, 2.59 * k / (r.Length - 1), W, H), W, H); ui.BeginInvoke(Pressa, new Action(delegate { done(r); })); }); }
        static Project CapStage(int i)
        {
            CapStyle s = CapStyle.All[i]; string[] w = { "olha", "essa", "jogada" }; Project q = new Project { W = W * 4, H = H * 4 }; Func<string, Clip> make = t => { Clip c = s.Make(); c.Wrap = c.X = c.Y = 0; c.Text = t; return c; }; Func<int, double> at = k => k * 0.7; List<Clip> l = new List<Clip>();
            if (s.Size == 2) for (int k = 0; k < 3; k++) { Clip c = make(w[k]); c.Start = at(k); c.Dur = k == 2 ? 1.2 : 0.7; l.Add(c); } else { Clip c = make("olha essa\njogada"); c.Dur = 2.6; c.Words = w.Select((x, k) => new Dita { W = x, A = at(k), B = at(k + 1) }).ToList(); l.Add(c); }
            double px = Compositor.TextPx(q, l[0]), z = l.Min(c => { Size m = TextRender.Measure(c, px); return Math.Min(q.W * 0.88 / m.Width, q.H * 0.86 / m.Height); }); foreach (Clip c in l) c.Scale = z; Project p = Stage(l[0], "#55585E"); p.Main.Clips.AddRange(l.Skip(1)); return p;
        }
        static readonly Dictionary<int, BitmapSource> cap = new Dictionary<int, BitmapSource>();
        public static void CapStill(Editor ed, int i, Action<BitmapSource> done) { BitmapSource b; if (cap.TryGetValue(i, out b)) { done(b); return; } Project p = CapStage(i); Dispatcher ui = Application.Current.Dispatcher; ed.Player.Post(delegate (Compositor c) { BitmapSource s = U.Bitmap(c.Snap(p, 1, W, H), W, H); ui.BeginInvoke(Pressa, new Action(delegate { cap[i] = s; done(s); })); }); }
        public static void Cap(Editor ed, int i, Action<BitmapSource[]> done) { Project p = CapStage(i); Dispatcher ui = Application.Current.Dispatcher; ed.Player.Post(delegate (Compositor c) { BitmapSource[] r = new BitmapSource[(int)(2.59 * Fps)]; for (int k = 0; k < r.Length; k++) r[k] = U.Bitmap(c.Snap(p, 2.59 * k / (r.Length - 1), W, H), W, H); ui.BeginInvoke(Pressa, new Action(delegate { done(r); })); }); }
        /// <summary>Para os testes: esquece as amostras já desenhadas, como na primeira vez.</summary>
        public static void Forget() { still.Clear(); cap.Clear(); }
        static readonly Dictionary<string, BitmapSource> formas = new Dictionary<string, BitmapSource>();
        /// <summary>A forma sozinha, ou a área em cima da arte do Klipa.</summary>
        public static void Forma(Editor ed, string kind, string id, Action<BitmapSource> done)
        {
            string key = kind + id; BitmapSource b; if (formas.TryGetValue(key, out b)) { done(b); return; } Pictures(); Project p; if (kind == "area") { p = Stage(new Clip { Kind = MediaKind.Image, Path = "klipa:cena", SrcW = 384, SrcH = 216, Dur = 60, Fit = FitMode.Preencher }, "#1C1C1C"); Clip a = Formas.Area(p, id); a.LW = id == "lupa" ? .42 : .52; a.LH = id == "lupa" ? .42 * p.W / p.H : .6; a.AnimIn = a.AnimOut = 0; a.X = .1; p.Tracks.Insert(0, new Track()); p.Tracks[0].Clips.Add(a); } else { p = Project.New(); p.W = W * 4; p.H = H * 4; Clip c = Formas.Forma(p, id); c.AnimIn = c.AnimOut = 0; double z = Math.Min(.7 / c.LW, .56 / c.LH); c.LW *= z; c.LH *= z; c.StrokeW = .9; p.Back = "#2A2C31"; p.Main.Clips.Add(c); }
            Dispatcher ui = Application.Current.Dispatcher; ed.Player.Post(delegate (Compositor c) { BitmapSource s = U.Bitmap(c.Snap(p, 1, W, H), W, H); ui.BeginInvoke(Pressa, new Action(delegate { formas[key] = s; done(s); })); });
        }
        static Project TextStage(int i) { Clip c = Library.TextPreset(i); c.Wrap = c.X = c.Y = 0; c.Dur = 2.6; double big = TextRender.Measure(c, Compositor.TextPx(new Project { W = W * 4, H = H * 4 }, c)).Width; c.Scale = Math.Min(3.2, W * 4 * 0.94 / Math.Max(1, big)); double tall = TextRender.Measure(c, Compositor.TextPx(new Project { W = W * 4, H = H * 4 }, c)).Height; c.Scale = Math.Min(c.Scale, H * 4 * 0.9 / tall); return Stage(c, "#1C1C1C"); }
    }

    /// <summary>Toca uma sequência. Um relógio só para todas, que para quando nenhuma está tocando.</summary>
    public sealed class Film : Image
    {
        static readonly List<Film> on = new List<Film>(); static readonly DispatcherTimer clock = Clock(); static DispatcherTimer Clock() { DispatcherTimer t = new DispatcherTimer(Reels.Pressa) { Interval = TimeSpan.FromMilliseconds(60) }; t.Tick += delegate { foreach (Film f in on.ToList()) f.Next(); if (on.Count == 0) t.Stop(); }; return t; }
        BitmapSource[] frames; int at, hold; bool loop, wanted; readonly double rest; BitmapSource quiet; bool asked; /// <summary>Quem sabe buscar os quadros, quando eles só são feitos na hora.</summary>
        public Action Ask; public Film(double restAt) { rest = restAt; Stretch = Stretch.UniformToFill; Unloaded += delegate { on.Remove(this); }; }
        public bool Ready { get { return frames != null; } } public bool Running { get { return on.Contains(this); } }
        public void Still(BitmapSource s) { quiet = s; if (frames == null) Source = s; }
        public void Load(BitmapSource[] f) { asked = false; frames = f; if (Ask != null && !wanted) { Clear(); return; } if (wanted) Play(loop); else Rest(); }
        void Clear() { frames = null; Source = quiet; }
        void Rest() { if (Ask != null) { Clear(); return; } if (frames != null) Source = frames[Math.Min(frames.Length - 1, (int)(frames.Length * rest))]; }
        public void Play(bool again) { loop = again; wanted = true; if (frames == null) { if (Ask != null && !asked) { asked = true; Ask(); } return; } at = 0; hold = 0; if (!on.Contains(this)) on.Add(this); clock.Start(); }
        public void Stop() { loop = false; if (Ask != null) { wanted = false; on.Remove(this); Clear(); } }
        void Next() { if (!IsVisible) { on.Remove(this); Rest(); return; } if (at < frames.Length) { Source = frames[at++]; return; } if (++hold < (loop ? 6 : 10)) return; at = hold = 0; if (!loop) { wanted = false; on.Remove(this); Rest(); } }
    }

    /// <summary>Filtro ou efeito aplicado no próprio vídeo da pessoa (ou no quadro de amostra). Com o ponteiro em cima, ele se mexe.</summary>
    public sealed class LiveTile : Image
    {
        static readonly Dictionary<string, BitmapSource> last = new Dictionary<string, BitmapSource>(); static readonly Dictionary<string, string> lastKey = new Dictionary<string, string>(); static readonly Clip art = Art("klipa:cena"), tint = Art("klipa:cor"); static Clip Art(string p) { return new Clip { Kind = MediaKind.Image, Path = p, SrcW = 384, SrcH = 216, Dur = 60 }; }
        readonly Editor ed; readonly string kind, id; string key = ""; bool busy; double phase; readonly DispatcherTimer t = new DispatcherTimer(Reels.Pressa) { Interval = TimeSpan.FromMilliseconds(70) }; readonly System.Diagnostics.Stopwatch run = new System.Diagnostics.Stopwatch();
        public LiveTile(Editor e, string k, string i) { ed = e; kind = k; id = i; Stretch = Stretch.UniformToFill; BitmapSource b; if (last.TryGetValue(k + i, out b)) { Source = b; lastKey.TryGetValue(k + i, out key); key = key ?? ""; } if (k == "cut") t.Interval = TimeSpan.FromMilliseconds(30); t.Tick += delegate { if (!IsVisible) { t.Stop(); return; } if (kind == "cut") { Cross(Math.Max(0, Math.Min(1, run.Elapsed.TotalSeconds % 1.75 / 1.05 - 0.2)), false); return; } phase += 0.07; Go(phase); }; Unloaded += delegate { t.Stop(); }; }
        /// <summary>Para os testes: esquece as amostras já desenhadas, como na primeira vez.</summary>
        public static void Forget() { last.Clear(); lastKey.Clear(); }
        public void Hover(bool on) { if (on) { phase = 0; run.Restart(); t.Start(); } else { t.Stop(); key = ""; Still(); } }
        public void Still() { Still(null); }
        /// <summary>Desenha a amostra parada se ela mudou. Devolve se pediu mesmo um desenho; done avisa quando ele chega.</summary>
        public bool Still(Action done) { if (t.IsEnabled || busy) return false; after = done; if (kind == "cut") { BitmapSource b; if (last.TryGetValue(kind + id, out b)) Source = b; else Cross(Rest(id), true); } else Go(0); if (!busy) after = null; return busy; }
        Action after; void Free() { busy = false; Action a = after; after = null; if (a != null) a(); }
        /// <summary>Transição entre as duas artes do Klipa, a quente e a fria. Parada, mostra o instante em que ela mais se reconhece.</summary>
        void Cross(double u, bool rest)
        {
            if (busy || ed.Player.Playing && !rest) return; Reels.Pictures(); busy = true; Clip b = tint.Clone(false); b.Cut = id; ed.Player.Post(delegate (Compositor m) { byte[] q = null; try { q = m.Passage(u, art, b, 176, 108); } finally { BitmapSource s = q == null ? null : U.Bitmap(q, 176, 108); Dispatcher.BeginInvoke(Reels.Pressa, new Action(delegate { Free(); if (s == null) return; if (rest) last[kind + id] = s; if (rest != t.IsEnabled) Source = s; if (!rest && !t.IsEnabled) Still(); })); } });
        }
        static double Rest(string id) { switch (id) { case "TvTurnOff": case "Snapshot": return 0.2; case "ColorPanelWipe": return 0.18; case "FadeColor": case "CircleIris": return 0.24; case "EyeBlink": case "FrostWipe": case "GravityLens": case "SlideProjector": case "TangentMotionBlur": return 0.3; case "FilmLeader": return 0.4; case "SimpleZoom": case "Fisheye": return 0.35; case "PopIn": return 0.12; case "PhotoDevelop": return 0.55; case "StrobeToss": return 0.6; case "SmokeDissolve": return 0.8; default: return 0.45; } }
        void Go(double ph)
        {
            bool playing = ed.Player.Playing; if (busy || playing && (Source != null || ph != 0)) return; Reels.Pictures(); Clip c = playing ? null : /* tocando, o quadro do vídeo é da prévia: a amostra usa a arte do Klipa */ ed.Focus ?? ed.P.Main.Clips.FirstOrDefault(x => x.Pic); bool own = c == null; c = own ? (kind == "filter" ? tint : art) : c.Clone(false); double at = own ? 1 : Math.Max(c.Start, Math.Min(c.End - 0.02, ed.Time)); string q = c.Id + "|" + at.ToString("0.00") + "|" + ph; if (q == key) return; key = q; busy = true; Project p = new Project { W = ed.P.W, H = ed.P.H };
            ed.Player.Post(delegate (Compositor m) { byte[] b = null; try { b = m.Swatch(p, c, at, ph, 176, 108, x => { if (own && id == "kaleido") x.CropR = 0.62; /* no K inteiro ele cai bem no preto da letra */ if (kind == "filter") Catalog.SetFilter(x, id); else x.Fx[id] = Catalog.Amount(id); }); } finally { BitmapSource s = b == null ? null : U.Bitmap(b, 176, 108); Dispatcher.BeginInvoke(Reels.Pressa, new Action(delegate { Free(); if (s == null) return; Source = s; if (ph == 0) { last[kind + id] = s; lastKey[kind + id] = q; } })); } });
        }
    }

    public static class Tiles
    {
        /// <summary>Quadradinho de tamanho fixo com nome embaixo. O painel ganha colunas quando alarga; o quadradinho nunca estica.</summary>
        public static Button Make(FrameworkElement pic, string name, double w, double h, bool on, Action click, Action<bool> hover)
        {
            Border f = U.Box(pic, "Raise", 5, new Thickness(0)); f.Width = w; f.Height = h; f.Clip = new RectangleGeometry(new Rect(0, 0, w, h), 5, 5); Border ring = new Border { CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(2), Padding = new Thickness(2), Child = f, BorderBrush = Brushes.Transparent }; TextBlock t = U.T(name, 12, on ? "Text" : "Mut"); t.TextWrapping = TextWrapping.NoWrap; t.TextTrimming = TextTrimming.CharacterEllipsis; t.HorizontalAlignment = HorizontalAlignment.Left; t.MaxWidth = w + 4; t.Margin = new Thickness(4, 2, 0, 0); if (on) t.FontWeight = FontWeights.Bold;
            Button b = U.Btn("", click, "Tile"); b.Content = U.V(ring, t); b.Width = w + 8; b.Margin = new Thickness(0, 0, 4, 8); b.VerticalAlignment = VerticalAlignment.Top; System.Windows.Automation.AutomationProperties.SetName(b, name); if (name.Length > 11) b.ToolTip = name; if (on) ring.SetResourceReference(Border.BorderBrushProperty, "Acc"); b.MouseEnter += delegate { if (!on) ring.SetResourceReference(Border.BorderBrushProperty, "Track"); if (hover != null) hover(true); }; b.MouseLeave += delegate { if (!on) ring.BorderBrush = Brushes.Transparent; if (hover != null) hover(false); }; return b;
        }
        /// <summary>Fila de nomes de grupo, numa linha só; o escolhido fica aceso. A roda do mouse corre a fila, e a seta abre todos os nomes.</summary>
        /// <param name="wheel">falso onde a roda precisa continuar rolando o painel em volta</param>
        public static FrameworkElement Chips(IEnumerable<string> names, int on, string say, Action<int> pick, bool wheel = true)
        {
            StackPanel w = new StackPanel { Orientation = Orientation.Horizontal }; List<object> all = new List<object>(); Button lit = null; int i = 0;
            foreach (string n in names) { int k = i++; Button b = U.Btn(n, () => pick(k)); b.Height = 29; b.Padding = new Thickness(11, 0, 11, 1); b.Margin = new Thickness(0, 0, 5, 0); if (k == on) { lit = b; b.SetResourceReference(Control.BackgroundProperty, "Acc"); b.SetResourceReference(Control.ForegroundProperty, "AccText"); } System.Windows.Automation.AutomationProperties.SetName(b, say + n); w.Children.Add(b); MenuItem m = U.Item(n, null, () => pick(k)); if (k == on) m.FontWeight = FontWeights.Bold; all.Add(m); }
            ScrollViewer s = new ScrollViewer { Content = w, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden, Focusable = false }; Button more = U.Icon("\uE70D", "Todos os grupos", null); more.Width = more.Height = 29; more.Margin = new Thickness(4, 0, 0, 0); more.Click += delegate { ContextMenu m = U.Menu(all.ToArray()); m.PlacementTarget = more; m.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom; m.Closed += delegate { m.Items.Clear(); }; m.IsOpen = true; };
            // o nome cortado na beirada some aos poucos, e assim se vê que a fila continua
            LinearGradientBrush fade = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) }; for (int j = 0; j < 4; j++) fade.GradientStops.Add(new GradientStop(Colors.Black, j == 0 ? 0 : j == 1 ? 0.1 : j == 2 ? 0.88 : 1)); s.OpacityMask = fade;
            s.ScrollChanged += delegate { fade.GradientStops[0].Color = s.HorizontalOffset > 1 ? Colors.Transparent : Colors.Black; fade.GradientStops[3].Color = s.HorizontalOffset < s.ScrollableWidth - 1 ? Colors.Transparent : Colors.Black; more.Visibility = s.ScrollableWidth > 1 || more.IsVisible && s.ExtentWidth > s.ViewportWidth - 33 ? Visibility.Visible : Visibility.Collapsed; };
            if (wheel) s.PreviewMouseWheel += (o, e) => { s.ScrollToHorizontalOffset(s.HorizontalOffset - e.Delta * 0.7); e.Handled = true; }; else s.PreviewMouseWheel += (o, e) => { e.Handled = true; UIElement up = VisualTreeHelper.GetParent(s) as UIElement; if (up != null) up.RaiseEvent(new System.Windows.Input.MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta) { RoutedEvent = UIElement.MouseWheelEvent }); };
            s.Loaded += delegate { if (lit != null) s.ScrollToHorizontalOffset(lit.TranslatePoint(new Point(lit.ActualWidth / 2, 0), w).X - s.ViewportWidth / 2); };
            DockPanel d = new DockPanel { Margin = new Thickness(0, 4, 8, 12), MaxWidth = 460, HorizontalAlignment = HorizontalAlignment.Left }; DockPanel.SetDock(more, Dock.Right); d.Children.Add(more); d.Children.Add(s); return d;
        }
        public static WrapPanel Wrap() { return new WrapPanel { HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(-4, 0, 0, 0) }; }
        /// <summary>Botão de + que aparece com o ponteiro em cima.</summary>
        public static Button Plus(Button host, string tip, Action a) { Button plus = U.Icon("\uE710", tip, a); plus.Width = plus.Height = 28; plus.HorizontalAlignment = HorizontalAlignment.Right; plus.VerticalAlignment = VerticalAlignment.Top; plus.Margin = new Thickness(0, 5, 5, 0); plus.SetResourceReference(Control.BackgroundProperty, "Pop"); plus.Visibility = Visibility.Collapsed; UIElement c = (UIElement)host.Content; host.Content = null; Grid g = new Grid(); g.Children.Add(c); g.Children.Add(plus); host.Content = g; host.MouseEnter += delegate { plus.Visibility = Visibility.Visible; }; host.MouseLeave += delegate { plus.Visibility = Visibility.Collapsed; }; return plus; }
    }

    /// <summary>Desenho do enquadramento: a moldura é o projeto, a figura é o vídeo.</summary>
    public sealed class FitPicture : FrameworkElement
    {
        readonly int mode; readonly double stage, media; public FitPicture(int m, double s, double v) { mode = m; stage = s; media = v; }
        protected override void OnRender(DrawingContext d)
        {
            double k = Math.Min((ActualWidth - 16) / stage, ActualHeight - 12), w = stage * k, h = k; Rect r = new Rect((ActualWidth - w) / 2, (ActualHeight - h) / 2, w, h); d.DrawRectangle(Brushes.Black, null, r); d.PushClip(new RectangleGeometry(r)); double a = Math.Min(w / media, h), b = Math.Max(w / media, h); Action<double, double> pic = (z, op) => { Rect q = new Rect(r.X + (w - media * z) / 2, r.Y + (h - z) / 2, media * z, z); d.PushOpacity(op); d.DrawRectangle(U.R("ClipV"), null, q); d.DrawEllipse(U.B("#FFF4E6"), null, new Point(q.X + q.Width * 0.72, q.Y + q.Height * 0.3), q.Height * 0.11, q.Height * 0.11); d.DrawEllipse(U.B("#6E6E74"), null, new Point(q.X + q.Width * 0.35, q.Bottom), q.Width * 0.42, q.Height * 0.38); d.Pop(); };
            if (mode == 2) pic(b, 0.4); pic(mode == 1 ? b : a, 1); d.Pop(); d.DrawRectangle(null, new Pen(U.R("Mut"), 1.5), r);
        }
    }
    /// <summary>Curva da velocidade ao longo do clipe.</summary>
    public sealed class RampPicture : FrameworkElement
    {
        readonly int mode; public RampPicture(int m) { mode = m; }
        protected override void OnRender(DrawingContext d) { Clip c = new Clip { Ramp = mode, Dur = 1, RampAmt = 0.8 }; StreamGeometry g = new StreamGeometry(); using (StreamGeometryContext s = g.Open()) for (int i = 0; i <= 40; i++) { double u = i / 40.0, v = mode == 0 ? 1 : c.SpeedAt(0.01 + u * 0.98); Point p = new Point(9 + u * (ActualWidth - 18), ActualHeight - 8 - v / 2 * (ActualHeight - 16)); if (i == 0) s.BeginFigure(p, false, false); else s.LineTo(p, true, true); } d.DrawGeometry(null, new Pen(U.R("Acc"), 2.6) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, g); }
    }
}

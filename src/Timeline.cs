// Linha do tempo: desenho e gestos. S corta, Ctrl+roda aproxima, Alt+roda anda para os lados.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Klipa
{
    public sealed class TimelineView : Grid
    {
        readonly Editor ed; readonly Body body; readonly Head head; readonly ScrollBar sx, sy; double zoom = 60, ox, oy; bool fit = true; public event Action ZoomChanged;
        public const double HeadW = 36, RulerH = 28; bool follow = true;

        public TimelineView(Editor e)
        {
            ed = e; ClipToBounds = true; ColumnDefinitions.Add(new ColumnDefinition()); ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) }); RowDefinitions.Add(new RowDefinition()); RowDefinitions.Add(new RowDefinition { Height = new GridLength(10) });
            body = new Body(this); head = new Head(this) { IsHitTestVisible = false }; Children.Add(body); Children.Add(head); sx = new ScrollBar { Orientation = Orientation.Horizontal, Margin = new Thickness(HeadW, 0, 0, 0) }; SetRow(sx, 1); Children.Add(sx); sy = new ScrollBar(); SetColumn(sy, 1); Children.Add(sy);
            sx.Scroll += delegate { ox = sx.Value; fit = false; Redraw(); Moved(); }; sy.Scroll += delegate { oy = sy.Value; Redraw(); };
            ed.Changed += delegate { Bars(); Redraw(); }; ed.SelectionChanged += Redraw; ed.TimeChanged += Follow_; Unloaded += delegate { Rest(); }; U.ThemeChanged += Redraw; Action redraw = Redraw; Previews.Changed += delegate { Dispatcher.BeginInvoke(redraw, DispatcherPriority.Background); }; Marcas.Found += delegate { Dispatcher.BeginInvoke(redraw, DispatcherPriority.Background); }; Proxy.Changed += delegate { Dispatcher.BeginInvoke(redraw, DispatcherPriority.Background); }; Reverso.Changed += delegate { Dispatcher.BeginInvoke(redraw, DispatcherPriority.Background); }; VozFila.Changed += delegate { Dispatcher.BeginInvoke(redraw, DispatcherPriority.Background); };
            SizeChanged += delegate { if (fit) ZoomFit(); Bars(); Redraw(); };
        }
        void Let() { if (!stuck) return; stuck = false; if (!running) head.Place(ed.Time, true); }
        /// <summary>A agulha sob o ponteiro (1) ou na mão (2): a gota cresce um pouco.</summary>
        int grip; void Grip(int g) { if (grip == g) return; grip = g; head.Place(running ? now : ed.Time, !running); }
        void Redraw() { body.InvalidateVisual(); head.Place(running ? now : ed.Time, !running); } /// <summary>Clicaram numa faixa vazia: mostra a aba da biblioteca com aquilo.</summary>
        public event Action<string> Wanted; public Action Hush;
        double ViewW { get { return Math.Max(10, body.ActualWidth - HeadW); } }
        double X(double t) { return HeadW + t * zoom - ox; } double T(double x) { return Math.Max(0, (x - HeadW + ox) / zoom); }
        double MinZoom { get { return Math.Min(60, Math.Max(0.02, ViewW * 0.8 / Math.Max(1, ed.P.Duration))); } }
        void Bars() { double w = Math.Max(0, (ed.P.Duration + 4) * zoom - ViewW + 60); sx.Maximum = w; sx.ViewportSize = ViewW; sx.LargeChange = ViewW * 0.8; ox = Math.Min(ox, w); sx.Value = ox; double h = Math.Max(0, body.Content + 26 - (body.ActualHeight - RulerH)); sy.Maximum = h; sy.ViewportSize = Math.Max(1, body.ActualHeight - RulerH); sy.Visibility = h > 0 ? Visibility.Visible : Visibility.Hidden; oy = Math.Min(oy, h); sy.Value = oy; sx.Visibility = w > 60 ? Visibility.Visible : Visibility.Hidden; }
        /// <summary>0 = tudo à vista, 1 = quadro a quadro.</summary>
        public double ZoomLevel { get { return Math.Log(zoom / MinZoom) / Math.Log(1200 / MinZoom); } set { SetZoom(MinZoom * Math.Pow(1200 / MinZoom, Math.Max(0, Math.Min(1, value))), X(ed.Time)); } }
        void SetZoom(double z, double at) { z = Math.Max(MinZoom, Math.Min(1200, z)); if (at < HeadW || at > body.ActualWidth) at = HeadW + ViewW / 2; double t = (at - HeadW + ox) / zoom; zoom = z; ox = Math.Max(0, t * zoom - (at - HeadW)); fit = false; slideAt = TimeSpan.Zero; Bars(); Redraw(); if (ZoomChanged != null) ZoomChanged(); }
        public void ZoomBy(double f) { SetZoom(zoom * f, X(ed.Time)); }
        public void ZoomFit() { zoom = Math.Max(0.02, Math.Min(200, ViewW * 0.92 / Math.Max(4, ed.P.Duration))); ox = 0; Bars(); Redraw(); fit = true; if (ZoomChanged != null) ZoomChanged(); }
        void Follow() { if (body.Busy) return; double x = X(ed.Time); if (x > body.ActualWidth - 4 || x < HeadW - 1) { ox = Math.Max(0, ed.Time * zoom - ViewW / 2); Bars(); body.InvalidateVisual(); } }
        protected override void OnPreviewMouseWheel(MouseWheelEventArgs e)
        {
            Wheel(e.Delta, Keyboard.Modifiers, e.GetPosition(body).X); e.Handled = true;
        }
        public void Wheel(int delta, ModifierKeys m, double at) { if ((m & ModifierKeys.Control) != 0) SetZoom(zoom * Math.Pow(1.0016, delta), at); else if ((m & (ModifierKeys.Alt | ModifierKeys.Shift)) != 0 || sy.Maximum <= 0) { ox = Math.Max(0, Math.Min(sx.Maximum, ox - delta * 0.8)); fit = false; Bars(); Redraw(); Moved(); } else { oy = Math.Max(0, Math.Min(sy.Maximum, oy - delta * 0.4)); Bars(); Redraw(); } }
        internal double Needle { get { return head.Drawn; } } internal double RowTop(int i) { return body.Top(i); } internal Point? DotOf(Clip c, int k) { return body.Where(c, k); }
        /// <summary>A visualização das faixas: o vídeo em destaque, todas com a mesma altura, ou todas baixas para caber mais.</summary>
        public static readonly string[] RowNames = { "Foco no vídeo", "Uniforme", "Compacta" }; public int Rows { get { return ed.S.Rows; } set { if (ed.S.Rows == value) return; ed.S.Rows = value; ed.S.Save(); body.Layout_(); Bars(); Redraw(); if (OptionChanged != null) OptionChanged(); } } public event Action OptionChanged;
        /// <summary>Grudar nos cortes: vale para a agulha e para o que é arrastado. Ctrl segurado solta na hora.</summary>
        public bool Stick { get { return ed.S.Stick; } set { if (ed.S.Stick == value) return; ed.S.Stick = value; ed.S.Save(); if (OptionChanged != null) OptionChanged(); } } bool Free { get { return !ed.S.Stick || (Keyboard.Modifiers & ModifierKeys.Control) != 0; } } bool stuck; const double Pull = 7, Thin = 24;
        /// <summary>O instante para a agulha com o ponteiro em x: gruda de leve em corte, marcador, começo e fim. Clipe com menos de 24 pontos na tela não puxa; de longe, ela grudaria em tudo.</summary>
        internal double Needled(double x)
        {
            double t = T(x), best = Pull / zoom, r = -1; stuck = false; if (Free || !ed.P.All.Any()) return ed.Snapped(t); Action<double, double> q = (at, more) => { double e = Math.Abs(at - t) + more; if (e < best) { best = e; r = at; } }; q(0, 0); q(ed.P.Duration, 0); foreach (double m in ed.P.Markers) q(m, 0); foreach (Clip c in ed.P.Main.Clips) foreach (double m in Marcas.On(c)) q(m, 0);
            foreach (Track k in ed.P.Tracks) if (!k.Hidden) foreach (Clip c in k.Clips) if (c.Dur * zoom >= Thin) { q(c.Start, 0); /* numa emenda, vale o clipe que entra */ q(c.End, 0.002); } stuck = r >= 0; return stuck ? r : ed.Snapped(t);
        }
        public double Zoom { get { return zoom; } } public double Offset { get { return ox; } }

        // ---- reprodução: a agulha anda a cada quadro da tela, não a cada batida de um cronômetro ----
        double now, slideFrom, slideTo; bool running; TimeSpan frameAt, slideAt; const double SlideMs = 380;
        void Follow_() { if (ed.Player.Playing) { if (!running) { running = follow = true; slideAt = frameAt = TimeSpan.Zero; now = ed.Player.Position; CompositionTarget.Rendering += Frame; } } else { Rest(); Follow(); head.Place(ed.Time, true); } }
        void Rest() { if (!running) return; running = false; CompositionTarget.Rendering -= Frame; if (slideAt != TimeSpan.Zero) { slideAt = TimeSpan.Zero; ox = slideTo; Bars(); body.InvalidateVisual(); } }
        void Frame(object o, EventArgs e)
        {
            TimeSpan t = ((RenderingEventArgs)e).RenderingTime; if (t == frameAt) return; if (!ed.Player.Playing || !IsVisible) { Rest(); head.Place(ed.Time, true); return; }
            // segue o relógio da tela e se acerta aos poucos com o do som: sem isso o passo sairia desigual
            double real = Math.Min(ed.Player.Position, ed.P.Duration), dt = frameAt == TimeSpan.Zero ? 0 : (t - frameAt).TotalSeconds; frameAt = t; now += dt; if (Math.Abs(real - now) > 0.08) now = real; else now += (real - now) * Math.Min(1, dt * 3); now = Math.Min(now, ed.P.Duration);
            double x = X(now); bool seen = x >= HeadW && x <= body.ActualWidth - 40; if (seen) follow = true;
            if (slideAt != TimeSpan.Zero) { double u = Math.Min(1, (t - slideAt).TotalMilliseconds / SlideMs), k = u * u * (3 - 2 * u); ox = slideFrom + (slideTo - slideFrom) * k; if (u >= 1) slideAt = TimeSpan.Zero; Bars(); body.InvalidateVisual(); }
            else if (follow && !seen && !body.Busy) { slideFrom = ox; slideTo = Math.Max(0, now * zoom - ViewW * 0.1); if (x >= HeadW && x <= body.ActualWidth + 4 && SystemParameters.ClientAreaAnimation) slideAt = t; else { ox = slideTo; Bars(); body.InvalidateVisual(); } }
            head.Place(now, false);
        }
        /// <summary>A pessoa rolou a linha do tempo com o vídeo tocando: a vista fica onde ela pôs até a agulha aparecer de novo.</summary>
        void Moved() { slideAt = TimeSpan.Zero; if (running) { follow = false; head.Place(now, false); } }

        /// <summary>Agulha: camada leve por cima, para a reprodução não redesenhar tudo.</summary>
        sealed class Head : FrameworkElement
        {
            readonly TimelineView v; readonly DrawingVisual bar = new DrawingVisual(); double tall = -1, fat; int held; Brush ink; static readonly Geometry Drop = Make(); static Geometry Make() { Geometry g = Geometry.Parse("M0,23.5 C-2,19.5 -7.5,15.6 -7.5,9.5 A7.5,7.5 0 1 1 7.5,9.5 C7.5,15.6 2,19.5 0,23.5 Z"); g.Freeze(); return g; } public double Drawn = -1; public Head(TimelineView t) { v = t; ClipToBounds = true; AddVisualChild(bar); SizeChanged += delegate { Place(v.running ? v.now : v.ed.Time, !v.running); }; }
            protected override int VisualChildrenCount { get { return 1; } } protected override Visual GetVisualChild(int i) { return bar; }
            /// <param name="still">parada, a agulha cai em cima do pixel e fica nítida; andando, pode ficar entre dois</param>
            public void Place(double t, bool still)
            {
                double h = Math.Max(0, ActualHeight - 18); double f = still && v.stuck ? 5 : 3; Brush b = U.R("Cut"); if (h != tall || b != ink || f != fat || held != v.grip) { tall = h; ink = b; fat = f; held = v.grip; using (DrawingContext d = bar.RenderOpen()) { /* um fio escuro de cada lado: a agulha é clara, e as camadas também */ d.PushOpacity(0.55); d.DrawRectangle(U.R("Panel"), null, new Rect(-f / 2 - 1, 18, f + 2, h)); d.Pop(); d.DrawRectangle(b, null, new Rect(-f / 2, 18, f, h)); double k = held > 0 ? 1.13 : 1; d.PushTransform(new ScaleTransform(k, k, 0, 10)); d.DrawGeometry(b, new Pen(U.R("Panel"), 1.5), Drop); d.Pop(); } }
                double x = v.X(t); if (still) x = Math.Round(x) + 0.5; Drawn = x; bar.Offset = new Vector(x < HeadW - 6 ? -99 : x, 0);
            }
        }

        internal sealed class Body : FrameworkElement
        {
            readonly TimelineView v; Editor ed { get { return v.ed; } } readonly List<double> tops = new List<double>(), tall = new List<double>(); public double Content;
            enum Mode { None, Scrub, Press, Move, Left, Right, Marquee, Pan, Seam, Fade, De, Ate } Mode mode; Point down, last; Clip grab; bool changed; double snapX = -1; int ghostTrack = -9; Rect box; bool dropping; double dropT; int dropTrack; string dropKind = "";
            internal double Top(int i) { Layout_(); return tops[i] - v.oy; }
            public bool Busy { get { return mode != Mode.None; } }
            public Body(TimelineView t) { v = t; ClipToBounds = true; AllowDrop = true; Focusable = false; }

            const double EvenH = 60, SmallH = 28; bool Small { get { return ed.S.Rows == 2; } } double Gap { get { return Small ? 3 : 5; } } double H(Track t) { return Small ? SmallH : ed.S.Rows == 1 ? EvenH : t.Main ? 118 : t.Audio ? 48 : t.Clips.All(c => !c.Pic) ? 30 : 52; }
            internal void Layout_() { tops.Clear(); tall.Clear(); double y = RulerH + 14; foreach (Track t in ed.P.Tracks) { double h = H(t); tops.Add(y); tall.Add(h); y += h + Gap; } Content = y - RulerH; }
            // ---- faixas que ainda não existem: um clique abre a aba certa ----
            static readonly string[][] offers = { new[] { "text", "\uE8D2", "Adicionar texto" }, new[] { "music", "\uE8D6", "Adicionar som" }, new[] { "effect", "\uE945", "Adicionar efeito" }, new[] { "rec", "\uE720", "Gravar sua voz" } }; int hot = -1; double OfferH { get { return Small ? SmallH : 38; } }
            List<KeyValuePair<string[], Rect>> Offers()
            {
                List<KeyValuePair<string[], Rect>> r = new List<KeyValuePair<string[], Rect>>(); double y = RulerH + Content + 3 - v.oy, w = ActualWidth - HeadW; if (w < 60) return r; Func<string, bool> has = k => ed.P.All.Any(c => k == "text" ? c.Kind == MediaKind.Text : k == "effect" ? c.IsFx : k == "rec" ? c.Kind == MediaKind.Audio && c.Name == "Voz" : c.Kind == MediaKind.Audio && c.Name != "Voz");
                foreach (string[] o in offers) { if (has(o[0])) continue; if (y + OfferH > ActualHeight - 2) break; r.Add(new KeyValuePair<string[], Rect>(o, new Rect(HeadW, y, w, OfferH))); y += OfferH + Gap; } return r;
            }
            // ---- emendas: com transição, uma placa do tamanho dela; sem, um + que só aparece com o ponteiro na linha do tempo ----
            string hotSeam;
            /// <summary>Onde fica a marca desta emenda, ou vazio quando não cabe.</summary>
            Rect SeamBox(Clip[] s)
            {
                int i = ed.P.Tracks.IndexOf(ed.P.Main); double x = v.X(s[1].Start), a = s[0].Dur * v.zoom, b = s[1].Dur * v.zoom, y = tops[i] - v.oy + (Small ? SmallH / 2 : ed.S.Rows == 1 ? (EvenH - 18) / 2 : 46), half = Small ? 11 : 14; if (x < HeadW - 40 || x > ActualWidth + 40) return Rect.Empty; if (s[1].Cut == null) return near && Math.Min(a, b) >= 48 && (mode == Mode.None || mode == Mode.Seam) && !dropping && !ed.P.Main.Locked ? new Rect(x - 11, y - 11, 22, 22) : Rect.Empty; if (Math.Min(a, b) < 9) return Rect.Empty; double w = Math.Max(Math.Min(26, Math.Min(a, b)), 2 * Project.Half(s[0], s[1]) * v.zoom); return new Rect(x - w / 2, y - half, w, 2 * half);
            }
            Clip SeamAt(Point p) { if (p.X < HeadW || p.Y < RulerH || tops.Count == 0) return null; foreach (Clip[] s in ed.P.Seams()) { Rect r = SeamBox(s); if (!r.IsEmpty && r.Contains(p)) return s[1]; } return null; }
            int SeamEdge(Clip c, Point p) { Rect r = SeamBox(new[] { ed.P.Touching(c), c }); return c.Cut == null || r.Width < 34 ? 0 : p.X < r.Left + 8 ? -1 : p.X > r.Right - 8 ? 1 : 0; }
            void DrawSeams(DrawingContext d)
            {
                if (ed.P.Main.Hidden) return; foreach (Clip[] s in ed.P.Seams())
                {
                    Rect r = SeamBox(s); if (r.IsEmpty) continue; Clip c = s[1]; double cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2; bool lit = hotSeam == c.Id, sel = ed.Seam == c.Id;
                    if (c.Cut == null) { d.DrawEllipse(U.R(lit ? "Acc" : "Pop"), new Pen(U.R("Panel"), 2), new Point(cx, cy), 11, 11); Brush q = U.R(lit ? "AccText" : "Text"); d.DrawRectangle(q, null, new Rect(cx - 5, cy - 1, 10, 2)); d.DrawRectangle(q, null, new Rect(cx - 1, cy - 5, 2, 10)); continue; }
                    // a placa: um lado sai, o outro entra, e as duas pontas se encontram no meio
                    Brush ink = U.R("Panel"), face = U.R(sel ? "Acc" : "Text"); d.DrawRoundedRectangle(face, new Pen(ink, 2), r, 6, 6); double k = Math.Min(7, r.Width / 4); foreach (int m in new[] { -1, 1 }) { StreamGeometry g = new StreamGeometry(); using (StreamGeometryContext z = g.Open()) { z.BeginFigure(new Point(cx + m * k, cy - 7), true, true); z.LineTo(new Point(cx + m * 0.8, cy), false, false); z.LineTo(new Point(cx + m * k, cy + 7), false, false); } g.Freeze(); d.DrawGeometry(ink, null, g); }
                    if (sel) d.DrawRoundedRectangle(null, new Pen(U.R("Text"), 2), new Rect(r.X - 3, r.Y - 3, r.Width + 6, r.Height + 6), 8, 8); if ((lit || sel) && r.Width >= 40) foreach (double hx in new[] { r.X + 4, r.Right - 6 }) d.DrawRectangle(ink, null, new Rect(hx, cy - 6, 2, 12));
                }
            }
            // ---- bolinhas: uma em cada ponta do clipe; puxar para dentro faz surgir ou sumir aos poucos ----
            // o número diz qual é: 1 a da imagem, 2 a do som; negativo é a do começo, positivo a do fim
            static readonly int[] Dots = { -1, 1, -2, 2 }; const double DotIn = 20, DotR = 5.5; string hotClip; int hotDot; double dotOff;
            static double FadeOf(Clip c, int k) { return Math.Min(c.Dur, k == -2 ? c.FadeIn : k == 2 ? c.FadeOut : k == -1 ? (c.AnimIn == 0 ? 0 : c.AnimInDur) : c.AnimOut == 0 ? 0 : c.AnimOutDur); }
            /// <summary>Sem nada, a bolinha descansa um pouco para dentro da ponta, longe de onde se apara. Perto dali ela anda metade do fade; depois fica bem em cima do fim dele.</summary>
            static double Away(double fade) { return fade < 2 * DotIn ? DotIn + fade / 2 : fade; } static double Fade(double away) { return away <= DotIn ? 0 : away < 2 * DotIn ? (away - DotIn) * 2 : away; }
            /// <summary>Altura da tira com a onda embaixo do vídeo.</summary>
            double Strip(Clip c, double h) { return !c.Pic || !c.HasAudio || c.Mute ? 0 : h > 90 ? 26 : ed.S.Rows == 1 ? 18 : 0; }
            Rect WaveBox(Clip c, Rect r) { if (c.Kind == MediaKind.Audio) return r.Height < 40 ? new Rect(r.X, r.Y + 3, r.Width, r.Height - 6) : new Rect(r.X, r.Y + 21, r.Width, r.Height - 25); double s = Strip(c, r.Height); return s == 0 || !c.Sounds ? Rect.Empty : new Rect(r.X, r.Bottom - s + 3, r.Width, s - 4); }
            /// <summary>Há uma transição nesta ponta: ela toma o lugar da entrada ou da saída da imagem.</summary>
            bool Cutting(Clip c, int k) { return k < 0 ? c.Cut != null && ed.P.Touching(c) != null : ed.P.Main.Clips.Any(x => x.Cut != null && ed.P.Touching(x) == c); }
            bool Dot(Clip c, Rect r, int k, out Point p)
            {
                p = new Point(); if (r.Width < 68) return false; double y; if (Math.Abs(k) == 2) { Rect w = WaveBox(c, r); if (w.IsEmpty) return false; y = w.Y + w.Height / 2; } else { if (!c.Visual || Cutting(c, k)) return false; y = r.Y + (r.Height - Strip(c, r.Height)) / 2; }
                double d = Math.Min(Away(FadeOf(c, k) * v.zoom), r.Width - DotIn - 2 * DotR - 3); p = new Point(k < 0 ? r.X + d : r.Right - d, y); return p.X >= HeadW;
            }
            /// <summary>Para o teste da interface: onde está a bolinha, se ela existe.</summary>
            internal Rect Caixa(Clip c) { Layout_(); return R(c, ed.P.Tracks.IndexOf(ed.P.TrackOf(c))); }
            internal Point? Where(Clip c, int k) { Layout_(); Point p; return Dot(c, R(c, ed.P.Tracks.IndexOf(ed.P.TrackOf(c))), k, out p) ? p : (Point?)null; }
            int DotAt(Clip c, Rect r, Point p) { int hit = 0; double best = 10; foreach (int k in Dots) { Point q; if (!Dot(c, r, k, out q)) continue; /* duas no mesmo lugar: vale o lado em que o ponteiro está */ double e = (p - q).Length + (k < 0 ? 0.01 : -0.01) * (p.X - q.X); if (e < best) { best = e; hit = k; } } return hit; }
            static string DotTip(Clip c, int k) { double s = FadeOf(c, k); string who = Math.Abs(k) == 2 ? "O som" : c.Kind == MediaKind.Text ? "O texto" : c.Livre ? "A forma" : c.IsFx ? (c.Filter != 0 ? "O filtro" : "O efeito") : "A imagem"; return who + (k < 0 ? " surge" : " some") + (s <= 0 ? " aos poucos" : " em " + s.ToString("0.0") + " s"); }
            bool Dotted(Clip c, Track t) { return !t.Locked && !dropping && (hotClip == c.Id || ed.Sel.Contains(c.Id)); }
            void DrawDots(DrawingContext d, Clip c, Rect r) { foreach (int k in Dots) { Point p; if (!Dot(c, r, k, out p)) continue; bool lit = hotClip == c.Id && hotDot == k; d.DrawEllipse(U.R(lit ? "Acc" : "Text"), new Pen(U.R("Panel"), 2), p, lit ? DotR + 2 : DotR, lit ? DotR + 2 : DotR); } }
            /// <summary>O contorno do fade por cima da onda: abre da ponta até a bolinha, na mesma curva em que a onda cresce.</summary>
            void FadeLine(DrawingContext d, Clip c, Rect r) { Rect w = WaveBox(c, r); if (w.IsEmpty) return; foreach (int k in new[] { -2, 2 }) { double n = FadeOf(c, k) * v.zoom; if (n < 3) continue; double a = k < 0 ? r.X : r.Right, b = k < 0 ? a + n : a - n; StreamGeometry g = new StreamGeometry(); using (StreamGeometryContext x = g.Open()) { x.BeginFigure(new Point(b, w.Y), false, false); x.QuadraticBezierTo(new Point(2 * a - b, w.Y + w.Height / 2), new Point(b, w.Bottom), true, true); } g.Freeze(); d.DrawGeometry(null, new Pen(U.R(c.Kind == MediaKind.Audio ? "I" + InkOf(c) : "Mut"), 1), g); } }
            void Pull(Point p)
            {
                Clip o = Base.Find(grab.Id); int k = hotDot; Rect r = R(grab, ed.P.Tracks.IndexOf(ed.P.TrackOf(grab))); double px = Fade((k < 0 ? p.X - r.Left : r.Right - p.X) + dotOff), s = px / v.zoom; bool hit = false; if (px > 2 * DotIn) { double t = Snap(k < 0 ? grab.Start + s : grab.End - s, new[] { grab }, out hit); s = k < 0 ? t - grab.Start : grab.End - t; }
                double most = Math.Max(0, grab.Dur - FadeOf(o, -k)); if (s > most) { s = most; hit = false; } if (!hit) s = Math.Round(s, 2); if (s < 0.03) s = 0; changed = true; snapX = hit ? v.X(k < 0 ? grab.Start + s : grab.End - s) : -1;
                if (k == -2) grab.FadeIn = s; else if (k == 2) grab.FadeOut = s; else if (k == -1) { grab.AnimIn = s <= 0 ? 0 : o.AnimIn == 0 ? 1 : o.AnimIn; grab.AnimInDur = s <= 0 ? o.AnimInDur : s; } else { grab.AnimOut = s <= 0 ? 0 : o.AnimOut == 0 ? 1 : o.AnimOut; grab.AnimOutDur = s <= 0 ? o.AnimOutDur : s; } ed.Live();
            }
            /// <summary>Quanto tempo, ao lado da bolinha, enquanto ela é puxada.</summary>
            void DrawPull(DrawingContext d) { Point q; int i = ed.P.Tracks.IndexOf(ed.P.TrackOf(grab)); if (i < 0 || !Dot(grab, R(grab, i), hotDot, out q)) return; FormattedText f = F(FadeOf(grab, hotDot).ToString("0.0") + " s", 13, U.R("Text"), 90); double fw = f.WidthIncludingTrailingWhitespace, y = q.Y - 38 < RulerH ? q.Y + 14 : q.Y - 38; d.DrawRoundedRectangle(U.R("Pop"), new Pen(U.R("Line"), 1), new Rect(q.X - fw / 2 - 8, y, fw + 16, 24), 6, 6); d.DrawText(f, new Point(q.X - fw / 2, y + 12 - f.Height / 2)); }
            int OfferAt(Point p) { return Offers().FindIndex(o => o.Value.Contains(p)); }
            Rect R(Clip c, int ti) { return new Rect(v.X(c.Start), tops[ti] - v.oy, Math.Max(3, c.Dur * v.zoom), tall[ti]); }
            static string InkOf(Clip c) { return c.Kind == MediaKind.Text || c.Forma != null ? "ClipT" : c.IsFx ? (c.Filter != 0 ? "ClipF" : "ClipE") : c.Kind == MediaKind.Audio ? (c.Voz > 0 || c.Name == "Voz" ? "ClipS" : "ClipA") : "ClipV"; }
            static string InkOf(Track t) { return t.Clips.Count > 0 ? InkOf(t.Clips[0]) : t.Audio ? "ClipA" : "ClipV"; }
            /// <summary>O desenho que diz o que há na faixa.</summary>
            static string Badge(Track t) { Clip c = t.Clips.FirstOrDefault(); return c == null ? (t.Audio ? "\uE8D6" : "\uE714") : c.Kind == MediaKind.Text ? "\uE8D2" : c.Livre ? "\uE76D" : c.IsFx ? (c.Filter != 0 ? "\uE790" : "\uE945") : c.Kind == MediaKind.Audio ? (InkOf(c) == "ClipS" ? "\uE720" : "\uE8D6") : c.Kind == MediaKind.Image && !t.Main ? "\uE8B9" : "\uE714"; } int hotHead = -1;
            bool near; protected override void OnMouseEnter(MouseEventArgs e) { near = true; InvalidateVisual(); }
            static readonly Brush Black = Brushes.Black;
            static readonly Brush[] Dusk = { Dim(150, false), Dim(150, true), Dim(70, false), Dim(70, true) }; static Brush Dim(byte a, bool end) { LinearGradientBrush b = new LinearGradientBrush(Color.FromArgb(end ? (byte)0 : a, 0, 0, 0), Color.FromArgb(end ? a : (byte)0, 0, 0, 0), 0); b.Freeze(); return b; }
            int TrackAt(double y) { y += v.oy; for (int i = 0; i < tops.Count; i++) if (y >= tops[i] - 2.5 && y < tops[i] + H(ed.P.Tracks[i]) + 2.5) return i; return y < (tops.Count > 0 ? tops[0] : 0) ? -1 : tops.Count; }
            FormattedText F(string s, double size, Brush b, double max, bool large = false) { FormattedText f = new FormattedText(s, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, large ? Letra.Tipo(Letra.Titulo, FontStyles.Normal, FontWeights.Black) : Letra.Tipo(Letra.Texto, FontStyles.Normal, FontWeights.SemiBold), size, b, VisualTreeHelper.GetDpi(this).PixelsPerDip) { MaxLineCount = 1, Trimming = TextTrimming.CharacterEllipsis }; f.MaxTextWidth = Math.Max(1, Math.Min(3e6, max)); /* um clipe de horas com o zoom no máximo passa do que o WPF aceita */ return f; }
            FormattedText G(string s, double size, Brush b) { return new FormattedText(s, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface(U.Icons, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal), size, b, VisualTreeHelper.GetDpi(this).PixelsPerDip); }

            internal static int Paints; internal static double PaintMs;
            protected override void OnRender(DrawingContext d) { System.Diagnostics.Stopwatch q = System.Diagnostics.Stopwatch.StartNew(); Paint(d); Paints++; PaintMs += q.Elapsed.TotalMilliseconds; }
            HashSet<string> pals_ = new HashSet<string>();
            void Paint(DrawingContext d)
            {
                pals_.Clear(); if (ed.Sel.Count > 0) foreach (Clip c in ed.Selected) if (c.Liga != null) pals_.Add(c.Liga);
                double w = ActualWidth, h = ActualHeight; if (w < HeadW + 10) return; Layout_(); /* o vidro atrás é da janela; aqui só o que recebe o clique */ d.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, w, h)); Brush mut = U.R("Mut"), txt = U.R("Text");
                d.PushClip(new RectangleGeometry(new Rect(0, RulerH, w, Math.Max(0, h - RulerH))));
                for (int i = 0; i < ed.P.Tracks.Count; i++)
                {
                    Track t = ed.P.Tracks[i]; double y = tops[i] - v.oy, th = H(t); if (y > h || y + th < 0) continue; if (t.Hidden || t.Muted) d.PushOpacity(0.4); d.DrawRoundedRectangle(U.R("L" + InkOf(t)), null, new Rect(HeadW, y, w - HeadW + 8, th), 4, 4); d.PushClip(new RectangleGeometry(new Rect(HeadW, y - 1, w - HeadW, th + 2))); double end = double.MinValue; foreach (Clip c in t.Clips) { Rect r = R(c, i); if (r.Right < HeadW || r.Left > w) continue; if (r.Width < 6 && c.Kind == MediaKind.Text && !ed.Sel.Contains(c.Id)) { /* milhares de legendas de longe: um risco só por ponto da tela */ if (r.Right < end + 2) continue; double x = r.X < end + 2 ? end : r.X; d.DrawRectangle(U.R(InkOf(c)), null, new Rect(x, r.Y, Math.Max(1, r.Right - x), r.Height)); end = Math.Max(x + 1, r.Right); continue; } DrawClip(d, c, r, t); } if (t.Main) DrawSeams(d); d.Pop(); if (t.Hidden || t.Muted) d.Pop();
                }
                if (ed.P.All.Any() == false) { double y = tops[0] - v.oy; FormattedText f = F("Arraste um vídeo para cá", 15, mut, w - HeadW - 40); d.DrawText(f, new Point(HeadW + 20, y + (H(ed.P.Main) - f.Height) / 2)); }
                { int n = 0; foreach (KeyValuePair<string[], Rect> o in Offers()) { bool lit = n++ == hot && mode == Mode.None; Rect r = o.Value; d.DrawRoundedRectangle(U.R(lit ? "Raise" : "Lane"), null, new Rect(r.X, r.Y, r.Width + 8, r.Height), 4, 4); Brush ink = lit ? txt : mut; d.DrawText(G(o.Key[1], 14, ink), new Point(r.X + 14, r.Y + r.Height / 2 - 7)); FormattedText f = F(o.Key[2], 14, ink, 260); d.DrawText(f, new Point(r.X + 40, r.Y + (r.Height - f.Height) / 2)); } }
                if (mode == Mode.Move && ghostTrack != -9 || dropping)
                {
                    int g = dropping ? dropTrack : ghostTrack; Pen p = new Pen(U.R("Acc"), 2); double x = dropping ? v.X(dropT) : HeadW; if (g < 0 || g >= tops.Count) { double yy = g < 0 ? tops[0] - v.oy - 6 : tops[tops.Count - 1] + H(ed.P.Tracks[tops.Count - 1]) + 4 - v.oy; d.DrawLine(p, new Point(HeadW, yy), new Point(w, yy)); } else if (dropping) d.DrawLine(p, new Point(x, tops[g] - v.oy - 2), new Point(x, tops[g] - v.oy + H(ed.P.Tracks[g]) + 2)); else d.DrawRoundedRectangle(null, new Pen(U.R("Acc"), 1), new Rect(HeadW, tops[g] - v.oy, w - HeadW + 8, H(ed.P.Tracks[g])), 6, 6);
                }
                if (mode == Mode.Marquee) { Brush a = U.R("Acc").Clone(); a.Opacity = 0.15; d.DrawRectangle(a, new Pen(U.R("Acc"), 1), box); }
                for (int i = 0; i < ed.P.Tracks.Count; i++)
                {
                    Track t = ed.P.Tracks[i]; double y = tops[i] - v.oy, cy = y + H(t) / 2 - 7; bool off = t.Hidden || t.Muted || t.Locked; string ik = InkOf(t), a = t.Hidden ? "\uED1A" : t.Muted ? "\uE74F" : t.Locked ? "\uE72E" : hotHead == i ? "\uE712" : Badge(t); d.DrawText(G(a, 14, off || hotHead == i ? txt : ik == "ClipV" ? mut : U.R(U.Dark ? ik : "I" + ik)), new Point(11, cy));
                }
                d.Pop();
                // régua
                double[] st = { 1 / 30.0, 0.1, 0.2, 0.5, 1, 2, 5, 10, 15, 30, 60, 120, 300, 600, 1800, 3600 }; double step = st.FirstOrDefault(q => q * v.zoom >= 96); if (step == 0) step = 7200; d.PushClip(new RectangleGeometry(new Rect(HeadW - 12, 0, w, RulerH)));
                for (double t = Math.Floor(v.T(HeadW) / step) * step; v.X(t) < w; t += step) { double x = v.X(t); if (x >= HeadW - 12) d.DrawText(F(step < 1 ? t.ToString("0.0#") + "s" : U.Short(t), 12, mut, 76), new Point(x, 3)); }
                foreach (double m in ed.P.Markers) { double x = v.X(m); if (x >= HeadW - 6) { d.DrawText(G("\uE7C1", 12, U.R("Acc")), new Point(x - 1, 14)); } } d.Pop();
                if (ed.P.Trecho) { double a = v.X(ed.P.De), b = v.X(Math.Min(ed.P.Ate, ed.P.Duration)); d.PushClip(new RectangleGeometry(new Rect(HeadW - 6, 0, w, h))); Brush fog = U.R("Panel").Clone(); fog.Opacity = .55; if (a > HeadW) d.DrawRectangle(fog, null, new Rect(HeadW, RulerH, a - HeadW, h)); if (b < w) d.DrawRectangle(fog, null, new Rect(Math.Max(HeadW, b), RulerH, w - Math.Max(HeadW, b), h)); Brush lit = txt.Clone(); lit.Opacity = .28; d.DrawRoundedRectangle(lit, null, new Rect(a, RulerH - 9, Math.Max(1, b - a), 7), 3.5, 3.5); d.DrawRoundedRectangle(txt, null, new Rect(a - 1, RulerH - 13, 5, 15), 2.5, 2.5); d.DrawRoundedRectangle(txt, null, new Rect(b - 4, RulerH - 13, 5, 15), 2.5, 2.5); d.Pop(); }
                if (snapX >= 0) d.DrawLine(new Pen(U.R("Text"), 1) { DashStyle = new DashStyle(new double[] { 3, 3 }, 0) }, new Point(snapX, RulerH), new Point(snapX, h)); if (mode == Mode.Fade && changed) DrawPull(d);
            }

            void DrawClip(DrawingContext d, Clip c, Rect r, Track t)
            {
                bool sel = ed.Sel.Contains(c.Id), pal = !sel && c.Liga != null && pals_.Contains(c.Liga); Brush fill = U.R(InkOf(c)); RectangleGeometry g = new RectangleGeometry(new Rect(r.X + 0.5, r.Y, Math.Max(2, r.Width - 3), r.Height), 4, 4); d.PushClip(g); d.DrawRectangle(fill, null, r); double wave = 0;
                if (c.Pic)
                {
                    wave = Strip(c, r.Height); Previews.Strip s = Previews.GetStrip(c.Path, c.Kind, Math.Max(0.1, c.SrcDur > 0 ? c.SrcDur : 1)); double ih = r.Height - wave, iw = 0; BitmapSource any = s.Img.FirstOrDefault(q => q != null);
                    if (any != null) { iw = Math.Max(16, ih * any.PixelWidth / any.PixelHeight); double vis = Math.Max(r.Left, HeadW); for (double x = r.Left + Math.Floor((vis - r.Left) / iw) * iw; x < Math.Min(r.Right, ActualWidth); x += iw) { double tt = c.Kind == MediaKind.Image ? 0 : c.SrcTime(c.Start + Math.Max(0, (x + iw / 2 - r.Left)) / v.zoom); int k = Math.Max(0, Math.Min(s.Img.Length - 1, (int)(tt / s.Step))); BitmapSource b = s.Img[k] ?? any; d.DrawImage(b, new Rect(x, r.Y, iw + 0.5, ih)); } } if (wave > 0) d.DrawRectangle(fill, null, new Rect(r.X, r.Bottom - wave, r.Width, wave));
                }
                if (c.Sounds && !(c.Kind == MediaKind.Video && wave == 0)) Wave(d, c, WaveBox(c, r));
                bool over = c.Pic; bool sound = c.Kind == MediaKind.Audio; string name = c.Kind == MediaKind.Text ? c.Text.Replace("\r", "").Replace("\n", " ") : over ? "" : c.Name; bool dots = Dotted(c, t), slim = dots && (!sound || r.Height < 40) && r.Width >= 68 && (!over || r.Height <= EvenH); double lx = Math.Max(r.X + (slim ? DotIn + 2 : 0), HeadW) + (sound ? 12 : 10), lr = r.Right - (slim ? DotIn + 8 : 0);
                if (c.Liga != null && lr - lx > 30) { if (over) d.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb(150, 0, 0, 0)), null, new Rect(lx - 4, r.Y + 5, 20, 17), 4, 4); if (!sound || r.Height >= 40) d.DrawText(G("\uE71B", 12, over ? Brushes.White : U.R("OnClip")), new Point(lx, r.Y + (over || sound ? 7 : (r.Height - 12) / 2))); if (!sound || r.Height >= 40) lx += over ? 24 : 18; }
                if (lr - lx > 26) { Brush tb = over ? Brushes.White : U.R("OnClip"); string b = ""; float turn = ed.Turning(c); if (c.Frozen) b += "congelado  "; if (turn >= 0) b += "revertendo " + (int)(turn * 100) + "%  "; else if (c.RevOf != null) b += "ao contrário  "; if (c.Voz > 0 && c.Sounds && !c.Mute) { double vz = ed.Voicing(c); b += vz < 0 ? "" : vz < 1 ? "voz " + (int)(vz * 100) + "%  " : c.Voz == 2 ? "estúdio  " : "só voz  "; } if (c.Ramp != 0) b += "rampa  "; else if (Math.Abs(c.Speed - 1) > 0.001) b += c.Speed.ToString("0.##") + "x  "; if (c.IsFx) { } else if (c.Filter != 0 || c.Fx.Values.Any(q => q > 0)) b += "fx  "; if (c.Chroma) b += "chroma  "; if (over && c.Mute && c.HasAudio) b += "mudo  "; if (b + name != "") { FormattedText f = F((b + name).TrimEnd(), over || sound ? 12 : 13.5, tb, lr - lx - 6, !over && !sound); double ty = !c.Pic && !sound ? r.Y + (r.Height - f.Height) / 2 : r.Y + 5; if (over) d.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb(150, 0, 0, 0)), null, new Rect(lx - 4, ty, Math.Min(f.WidthIncludingTrailingWhitespace + 8, r.Right - lx), f.Height + 1), 4, 4); if (sound && r.Height < 40) { ty = r.Y + (r.Height - f.Height) / 2; double nx = Math.Max(r.X, HeadW); d.DrawRectangle(fill, null, new Rect(nx, r.Y, Math.Min(lx - nx + f.WidthIncludingTrailingWhitespace + 6, r.Right - nx), r.Height)); } d.DrawText(f, new Point(lx, ty)); } }
                if (c.Visual) { /* sem a onda à vista, a sombra conta também pelo som */ bool deaf = c.Sounds && WaveBox(c, r).IsEmpty; for (int k = -1; k <= 1; k += 2) { double n = Cutting(c, k) ? 0 : FadeOf(c, k); if (deaf) n = Math.Max(n, FadeOf(c, 2 * k)); n *= v.zoom; if (n > 2) d.DrawRectangle(Dusk[(over ? 0 : 2) + (k < 0 ? 0 : 1)], null, new Rect(k < 0 ? r.X : r.Right - n, r.Y, n, r.Height - wave)); } } FadeLine(d, c, r);
                if (sel) foreach (List<KeyPoint> l in c.Keys.Values) foreach (KeyPoint k in l) { double x = r.X + k.T * v.zoom, y = r.Bottom - 7; StreamGeometry q = new StreamGeometry(); using (StreamGeometryContext sg = q.Open()) { sg.BeginFigure(new Point(x, y - 4), true, true); sg.LineTo(new Point(x + 4, y), false, false); sg.LineTo(new Point(x, y + 4), false, false); sg.LineTo(new Point(x - 4, y), false, false); } d.DrawGeometry(Brushes.White, new Pen(Brushes.Black, 0.8), q); }
                foreach (double t0 in Marcas.On(c)) { double x = r.X + (t0 - c.Start) * v.zoom; if (x > HeadW - 14 && x < ActualWidth) Bandeira.Draw(d, x, r.Y, r.Height, false); }
                if (c.HasFile && Missing(c.Path) && Reverso.Progress(c.Path) < 0) { d.DrawRectangle(new SolidColorBrush(Color.FromArgb(150, 150, 30, 30)), null, r); }
                d.Pop(); if (pal) d.DrawRoundedRectangle(null, new Pen(U.R("Text"), 1.5), new Rect(r.X + 1, r.Y + 1, Math.Max(2, r.Width - 4), r.Height - 2), 4, 4); if (sel) { Brush q = U.R("Text"), z = U.R("Panel"); Rect s = new Rect(r.X + 1.5, r.Y + 1.5, Math.Max(2, r.Width - 4), r.Height - 3); d.DrawRoundedRectangle(null, new Pen(z, 6), s, 4, 4); d.DrawRoundedRectangle(null, new Pen(q, 3), s, 4, 4); if (r.Width > 34) foreach (double hx in new[] { r.X, r.Right - 9.5 }) { d.DrawRoundedRectangle(q, null, new Rect(hx, r.Y, 8, r.Height), 3, 3); d.DrawRectangle(z, null, new Rect(hx + 3, r.Y + r.Height / 2 - Math.Min(9, r.Height / 4), 2, Math.Min(18, r.Height / 2))); } } if (dots) DrawDots(d, c, r);
            }
            static readonly Dictionary<string, KeyValuePair<int, bool>> miss = new Dictionary<string, KeyValuePair<int, bool>>();
            static bool Missing(string p) { KeyValuePair<int, bool> k; if (miss.TryGetValue(p, out k) && Environment.TickCount - k.Key < 3000) return k.Value; bool m = !System.IO.File.Exists(p); miss[p] = new KeyValuePair<int, bool>(Environment.TickCount, m); return m; }
            void Wave(DrawingContext d, Clip c, Rect r)
            {
                Previews.Wave w = Previews.GetWave(c.Path, Math.Max(c.SrcDur, 0.1), c.Sound); if (w.Count < 2) return; double a = Math.Max(r.Left, HeadW), b = Math.Min(r.Right, ActualWidth); if (b - a < 2) return; double cy = r.Y + r.Height / 2; StreamGeometry g = new StreamGeometry(); a = r.Left + Math.Ceiling((a - r.Left) / 4) * 4; int n = (int)((b - a) / 4); float[] m = new float[n + 1];
                for (int i = 0; i <= n; i++) { double t0 = c.Start + (a + i * 4 - r.Left) / v.zoom; int p0 = (int)(c.SrcTime(t0) * 100), p1 = Math.Max(p0 + 1, (int)(c.SrcTime(t0 + 4 / v.zoom) * 100)); float q = 0; int stp = Math.Max(1, (p1 - p0) / 24); for (int j = Math.Max(0, p0); j < p1 && j < w.Count; j += stp) if (w.Peak[j] > q) q = w.Peak[j]; double gain = c.Val("Volume", t0); double u = t0 - c.Start, z = c.End - t0; if (c.FadeIn > 0 && u < c.FadeIn) gain *= u / c.FadeIn; if (c.FadeOut > 0 && z < c.FadeOut) gain *= z / c.FadeOut; m[i] = (float)Math.Min(1, Math.Sqrt(Math.Max(0, q * gain))); }
                using (StreamGeometryContext s = g.Open()) { for (int i = 0; i <= n; i++) { double x = a + i * 4, q = Math.Max(1, m[i] * r.Height / 2); s.BeginFigure(new Point(x, cy - q), true, true); s.LineTo(new Point(x + 2, cy - q), false, false); s.LineTo(new Point(x + 2, cy + q), false, false); s.LineTo(new Point(x, cy + q), false, false); } } g.Freeze(); d.DrawGeometry(U.R("I" + InkOf(c)), null, g);
            }

            // ---------------- gestos ----------------
            bool held; double pinch;
            /// <summary>O ponteiro está na gota ou na linha da agulha? Por cima dos clipes, quem apara, faz fade ou abre transição tem a vez.</summary>
            bool OnNeedle(Point p, Clip c, int ti, Clip seam)
            {
                double dx = Math.Abs(p.X - v.head.Drawn); if (v.head.Drawn < HeadW - 6 || !ed.P.All.Any()) return false; if (p.Y < RulerH) return dx <= 11; if (dx > 4 || p.X < HeadW - 4 || seam != null || Keyboard.Modifiers != ModifierKeys.None) return false;
                return c == null || ed.P.Tracks[ti].Locked || Edge(c, ti, p) == 0 && DotAt(c, R(c, ti), p) == 0;
            }
            /// <summary>As pontas do trecho, na régua: -1 começo, 1 fim.</summary>
            int Borda(Point p) { if (!ed.P.Trecho || p.Y > RulerH || p.X < HeadW - 6) return 0; double a = Math.Abs(p.X - v.X(ed.P.De)), b = Math.Abs(p.X - v.X(Math.Min(ed.P.Ate, ed.P.Duration))); return Math.Min(a, b) > 7 ? 0 : a < b ? -1 : 1; }
            Clip Hit(Point p, out int ti) { ti = TrackAt(p.Y); if (ti < 0 || ti >= ed.P.Tracks.Count || p.X < HeadW || p.Y < RulerH) return null; foreach (Clip c in ed.P.Tracks[ti].Clips) { Rect r = R(c, ti); if (p.X >= r.Left - 1 && p.X <= r.Right) return c; } return null; }
            int Edge(Clip c, int ti, Point p) { Rect r = R(c, ti); double e = Math.Min(9, r.Width / 4); return p.X < r.Left + e ? -1 : p.X > r.Right - e ? 1 : 0; }
            double Snap(double t, Clip[] skip, out bool hit)
            {
                hit = false; if (v.Free) return t; double best = 9 / v.zoom, r = t; Action<double> q = x => { double e = Math.Abs(x - t); if (e < best) { best = e; r = x; } }; q(0); q(ed.Time); foreach (double m in ed.P.Markers) q(m); foreach (Clip c in ed.P.All) if (!skip.Contains(c)) { q(c.Start); q(c.End); } hit = r != t || best < 1e-9; return r;
            }

            /// <summary>Posição usada pelo teste da interface no lugar do ponteiro real.</summary>
            internal static Point? Fake; Point At(MouseEventArgs e) { return Fake ?? e.GetPosition(this); } void Hold() { if (Fake == null) CaptureMouse(); }
            protected override void OnMouseDown(MouseButtonEventArgs e)
            {
                Point p = At(e); down = last = p; changed = false; snapX = -1; Window.GetWindow(this).Focus(); FocusManager.SetFocusedElement(Window.GetWindow(this), null); int ti; Clip c = Hit(p, out ti), sm = Keyboard.Modifiers == ModifierKeys.None ? SeamAt(p) : null;
                if (e.ChangedButton == MouseButton.Middle || (e.ChangedButton == MouseButton.Left && Keyboard.Modifiers == ModifierKeys.Alt)) { mode = Mode.Pan; Hold(); Cursor = Cursors.SizeWE; return; }
                if (sm != null && sm.Cut != null && e.ChangedButton == MouseButton.Right) { ed.SelectSeam(sm.Id); SeamMenu(sm); return; }
                if (e.ChangedButton == MouseButton.Right) { if (c != null && !ed.Sel.Contains(c.Id)) ed.Select(c.Id, false); Menu(c); return; } if (e.ChangedButton != MouseButton.Left) return; held = OnNeedle(p, c, ti, sm); pinch = held ? p.X - v.head.Drawn : 0; if (held) { mode = Mode.Scrub; Hold(); if (ed.Player.Playing) ed.PlayPause(); Cursor = Mao.Fechada; v.Grip(2); return; }
                if (p.X < HeadW - 4 && p.Y > RulerH) { if (ti >= 0 && ti < ed.P.Tracks.Count) TrackMenu(ti); return; }
                if (Borda(p) != 0) { mode = Borda(p) < 0 ? Mode.De : Mode.Ate; ed.Begin(); Hold(); return; }
                if (p.Y < RulerH) { mode = Mode.Scrub; Hold(); Cursor = Mao.Fechada; v.Grip(2); if (ed.Player.Playing) ed.PlayPause(); ed.Seek(v.Needled(p.X)); return; }
                if (c == null) { int of = OfferAt(p); if (of >= 0) { string k = Offers()[of].Key[0]; hot = -1; InvalidateVisual(); if (v.Wanted != null) v.Wanted(k); return; } mode = Mode.Marquee; box = new Rect(p, p); Hold(); return; }
                if (sm != null)
                {
                    if (ed.Player.Playing) ed.PlayPause(); if (sm.Cut == null) { ed.Select(null, false); ed.Seek(sm.Start); if (v.Wanted != null) v.Wanted("cut"); return; }
                    ed.SelectSeam(sm.Id); if (SeamEdge(sm, p) != 0 && !ed.P.Main.Locked) { grab = sm; mode = Mode.Seam; ed.Begin(); Hold(); } return;
                }
                bool add = (Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Shift)) != 0; if (add) { ed.Select(c.Id, true); return; } if (e.ClickCount == 2 && c.Grupo != null) { ed.Only(c.Id); return; } if (!ed.Sel.Contains(c.Id)) ed.Select(c.Id, false); if (ed.P.Tracks[ti].Locked) return; int dk = DotAt(c, R(c, ti), p); if (dk != 0) { Rect cr = R(c, ti); hotClip = c.Id; hotDot = dk; grab = c; dotOff = Away(FadeOf(c, dk) * v.zoom) - (dk < 0 ? p.X - cr.Left : cr.Right - p.X); mode = Mode.Fade; ed.Begin(); Hold(); return; } int ed_ = Edge(c, ti, p); grab = c; mode = ed_ < 0 ? Mode.Left : ed_ > 0 ? Mode.Right : Mode.Press; ed.Begin(); Hold();
            }

            void SeamMenu(Clip c)
            {
                bool free = !ed.P.Main.Locked; ContextMenu m = U.Menu(U.Item("Reproduzir", null, ed.ShowSeam), U.Item("Substituir", null, () => { if (v.Wanted != null) v.Wanted("cut"); }, free), U.Item("Aplicar a todos os cortes", null, () => ed.CutAll(c.Cut, c), free && ed.P.Seams().Count > 1), new Separator(), U.Item("Remover transição", "Del", ed.DropCut, free)); m.PlacementTarget = this; m.IsOpen = true;
            }

            /// <summary>O que vale para a faixa inteira fica num menu só, na beirada esquerda.</summary>
            void TrackMenu(int i)
            {
                Track t = ed.P.Tracks[i]; Action<Action<Track>> set = a => ed.Edit(delegate { if (i < ed.P.Tracks.Count) a(ed.P.Tracks[i]); }); ContextMenu m = U.Menu(t.Audio ? null : U.Item("Ocultar faixa", null, () => set(x => x.Hidden = !x.Hidden), true, t.Hidden), U.Item("Silenciar faixa", null, () => set(x => x.Muted = !x.Muted), true, t.Muted), U.Item("Travar faixa", null, () => set(x => x.Locked = !x.Locked), true, t.Locked)); m.PlacementTarget = this; m.IsOpen = true;
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                Point p = At(e); int ti;
                if (mode == Mode.None) { Clip sm = SeamAt(p), h = Hit(p, out ti); int hd = sm != null || h == null || ed.P.Tracks[ti].Locked ? 0 : DotAt(h, R(h, ti), p); string hs = sm == null ? null : sm.Id, hc = h == null ? null : h.Id; if (hs != hotSeam || hc != hotClip || hd != hotDot) { hotSeam = hs; hotClip = hc; hotDot = hd; InvalidateVisual(); } string tip = hd != 0 ? DotTip(h, hd) : sm == null ? null : sm.Cut == null ? "Adicionar transição" : Catalog.CutName(sm.Cut) + ", " + (2 * Project.Half(ed.P.Touching(sm), sm)).ToString("0.0") + " s"; if (!Equals(ToolTip, tip)) ToolTip = tip; int hh = p.X < HeadW - 4 && p.Y > RulerH && ti >= 0 && ti < ed.P.Tracks.Count ? ti : -1; if (hh != hotHead) { hotHead = hh; InvalidateVisual(); } bool nd = OnNeedle(p, h, ti, sm); v.Grip(nd ? 1 : 0); if (nd) { Cursor = Mao.Aberta; if (hot >= 0) { hot = -1; InvalidateVisual(); } return; } if (sm != null) { Cursor = SeamEdge(sm, p) != 0 && !ed.P.Main.Locked ? Cursors.SizeWE : Cursors.Hand; if (hot >= 0) { hot = -1; InvalidateVisual(); } return; } int of = h == null ? OfferAt(p) : -1; if (of != hot) { hot = of; InvalidateVisual(); } Cursor = of >= 0 ? Cursors.Hand : p.Y < RulerH ? (Borda(p) != 0 ? Cursors.SizeWE : Cursors.Arrow) : p.X < HeadW - 4 ? Cursors.Hand : h == null || ed.P.Tracks[ti].Locked ? Cursors.Arrow : hd != 0 || Edge(h, ti, p) != 0 ? Cursors.SizeWE : Cursors.Hand; return; }
                if (mode != Mode.Pan && mode != Mode.Scrub && mode != Mode.Fade) { if (p.X > ActualWidth - 20) { v.ox += 12; v.Bars(); } else if (p.X < HeadW + 12 && v.ox > 0 && p.X > HeadW - 40 && mode != Mode.Marquee) { v.ox = Math.Max(0, v.ox - 12); v.Bars(); } }
                switch (mode)
                {
                    case Mode.Scrub: if (held && !changed && Math.Abs(p.X - down.X) < 2) break; changed = true; ed.Seek(v.Needled(p.X - pinch)); break;
                    case Mode.De: case Mode.Ate: { double t = Snap(v.T(Math.Max(HeadW, p.X)), new Clip[0], out changed), d = ed.P.Duration; changed = true; if (mode == Mode.De) ed.P.De = Math.Max(0, Math.Min(Math.Min(ed.P.Ate, d) - .1, t)); else ed.P.Ate = Math.Min(d, Math.Max(ed.P.De + .1, t)); InvalidateVisual(); break; }
                    case Mode.Pan: v.ox = Math.Max(0, Math.Min(v.sx.Maximum, v.ox - (p.X - last.X))); v.oy = Math.Max(0, Math.Min(v.sy.Maximum, v.oy - (p.Y - last.Y))); v.fit = false; last = p; v.Bars(); v.Redraw(); break;
                    case Mode.Marquee: box = new Rect(down, p); InvalidateVisual(); break;
                    case Mode.Press: if ((p - down).Length > 4) { mode = Mode.Move; Move(p); } break;
                    case Mode.Move: Move(p); break;
                    case Mode.Left: case Mode.Right: Trim(p); break;
                    case Mode.Fade: if ((p - down).Length >= 2 || changed) Pull(p); break;
                    case Mode.Seam: { Clip a = ed.P.Touching(grab); if (a == null || (p - down).Length < 2 && !changed) break; changed = true; grab.CutDur = Math.Max(0.1, Math.Min(3, Math.Min(Math.Min(a.Dur, grab.Dur), 2 * Math.Abs((p.X - HeadW + v.ox) / v.zoom - grab.Start)))); ed.Live(); break; }
                }
            }
            Project Base { get { return ed.Before; } }
            void Move(Point p)
            {
                double dt = (p.X - down.X) / v.zoom; changed = true; List<Clip> s = ed.Selected.Where(c => !ed.P.TrackOf(c).Locked).ToList(); if (!s.Contains(grab)) s.Add(grab); bool solo = s.Count == 1; s = Vinculo.Com(ed.P, s); double min = s.Min(c => Base.Find(c.Id).Start); dt = Math.Max(dt, -min); Clip[] sk = s.ToArray(); Clip b0 = Base.Find(grab.Id); snapX = -1; bool h1, h2; double a = Snap(b0.Start + dt, sk, out h1), b = Snap(b0.End + dt, sk, out h2);
                if (h1 && (!h2 || Math.Abs(a - b0.Start - dt) <= Math.Abs(b - b0.End - dt))) { dt = a - b0.Start; snapX = v.X(a); } else if (h2) { dt = b - b0.End; snapX = v.X(b); } dt = Math.Max(dt, -min); foreach (Clip c in s) c.Start = Base.Find(c.Id).Start + dt; int ti = TrackAt(p.Y); Track from = ed.P.TrackOf(grab); int cur = ed.P.Tracks.IndexOf(from); int want = ti;
                if (grab.Kind == MediaKind.Audio) { if (ti < 0) want = cur; else if (ti < ed.P.Tracks.Count && !ed.P.Tracks[ti].Audio) want = cur; } else { if (ti >= ed.P.Tracks.Count || (ti >= 0 && ed.P.Tracks[ti].Audio)) want = cur; if (ti >= 0 && ti < ed.P.Tracks.Count && ed.P.Tracks[ti].Main && !grab.Pic) want = cur; } if (want >= 0 && want < ed.P.Tracks.Count && ed.P.Tracks[want].Locked) want = cur; ghostTrack = solo ? want : cur; ed.Live();
            }
            void Trim(Point p)
            {
                Clip o = Base.Find(grab.Id); Track tr = ed.P.TrackOf(grab); bool hit; double t = Math.Max(0, (p.X - down.X) / v.zoom + (mode == Mode.Left ? o.Start : o.End)); t = Snap(t, new[] { grab }, out hit); if (!hit) t = ed.Snapped(t); double min = Math.Max(0.04, 1 / ed.P.Fps); changed = true; List<Clip> pals = Vinculo.NaPonta(Base, ed.P, grab, mode == Mode.Left); Func<Clip, bool> file = c => (c.Kind == MediaKind.Video || c.Kind == MediaKind.Audio) && !c.Frozen; bool media = (grab.Kind == MediaKind.Video || grab.Kind == MediaKind.Audio) && !grab.Frozen;
                if (mode == Mode.Right) { double max = media && o.SrcDur > 0 ? o.Start + (o.SrcDur - o.In) / o.Speed : 1e9; if (!tr.Main || !ed.P.Magnet) { Clip n = tr.Clips.Where(c => c != grab && c.Start >= o.End - 1e-4).OrderBy(c => c.Start).FirstOrDefault(); if (n != null) max = Math.Min(max, n.Start); } foreach (Clip c in pals) { Clip q = Base.Find(c.Id); if (file(c) && q.SrcDur > 0) max = Math.Min(max, o.End + q.Start + (q.SrcDur - q.In) / q.Speed - q.End); min = Math.Max(min, o.Dur - q.Dur + 0.04); } t = Math.Min(max, Math.Max(o.Start + min, t)); grab.Dur = t - o.Start; foreach (Clip c in pals) c.Dur = Base.Find(c.Id).Dur + t - o.End; Track m = ed.P.Main; Clip lead = grab.Liga == null || tr.Main ? grab : pals.FirstOrDefault(m.Clips.Contains); if (ed.P.Magnet && lead != null && m.Clips.Contains(lead)) { double edge = Base.Find(lead.Id).End; foreach (Clip c in m.Clips) if (c != lead) { Clip q = Base.Find(c.Id); if (q.Start >= edge - 1e-4) { c.Start = q.Start + (t - o.End); if (c.Liga != null) foreach (Clip x in Vinculo.Com(ed.P, new[] { c })) if (x != c) x.Start = Math.Max(0, Base.Find(x.Id).Start + (t - o.End)); } } } }
                else { double lo = media ? o.Start - o.In / o.Speed : 0; Clip n = tr.Clips.Where(c => c != grab && Base.Find(c.Id).End <= o.Start + 1e-4).OrderByDescending(c => c.End).FirstOrDefault(); if (n != null && !(ed.P.Magnet && tr.Main)) lo = Math.Max(lo, n.End); if (!(ed.P.Magnet && tr.Main)) lo = Math.Max(0, lo); foreach (Clip c in pals) { Clip q = Base.Find(c.Id); if (file(c)) lo = Math.Max(lo, o.Start - q.In / q.Speed); min = Math.Max(min, o.Dur - q.Dur + 0.04); } t = Math.Max(lo, Math.Min(o.End - min, t)); double d = t - o.Start; grab.Start = t; grab.Dur = o.Dur - d; if (media) grab.In = Math.Max(0, o.In + d * o.Speed); foreach (string k in o.Keys.Keys) grab.Keys[k] = o.Keys[k].Select(x => new KeyPoint { T = x.T - d, V = x.V }).ToList(); grab.Words = Legendas.Shift(o.Words, -d); foreach (Clip c in pals) { Clip q = Base.Find(c.Id); c.Start = q.Start + d; c.Dur = q.Dur - d; if (file(c)) c.In = Math.Max(0, q.In + d * q.Speed); foreach (string k in q.Keys.Keys) c.Keys[k] = q.Keys[k].Select(x => new KeyPoint { T = x.T - d, V = x.V }).ToList(); c.Words = Legendas.Shift(q.Words, -d); } }
                snapX = hit ? v.X(t) : -1; ed.Live(); ed.Player.Seek(mode == Mode.Left ? grab.Start : Math.Max(grab.Start, grab.End - 0.5 / ed.P.Fps));
            }

            protected override void OnMouseUp(MouseButtonEventArgs e)
            {
                Mode m = mode; mode = Mode.None; snapX = -1; Cursor = Cursors.Arrow; if (IsMouseCaptured) ReleaseMouseCapture(); Point p = At(e); if (m == Mode.Scrub) { int ti; Clip c = Hit(p, out ti); /* só um clique em cima dela: vale para o clipe que está embaixo */ if (held && !changed && p.Y >= RulerH) ed.Select(c == null ? null : c.Id, false); bool on = OnNeedle(p, c, ti, SeamAt(p)); v.Grip(on ? 1 : 0); if (on) Cursor = Mao.Aberta; }
                if (m == Mode.Marquee) { if (box.Width < 4 && box.Height < 4) { ed.Select(null, false); if (ed.Player.Playing) ed.PlayPause(); ed.Seek(v.Needled(p.X)); } else { var ids = new List<string>(); for (int i = 0; i < ed.P.Tracks.Count; i++) foreach (Clip c in ed.P.Tracks[i].Clips) if (R(c, i).IntersectsWith(box)) ids.Add(c.Id); ed.SelectAlso(ids); } }
                else if (m == Mode.Press || (m == Mode.Seam || m == Mode.Fade || m == Mode.De || m == Mode.Ate) && !changed) { ed.Cancel(); } else if (m == Mode.Seam || m == Mode.Fade || m == Mode.De || m == Mode.Ate) ed.End(true); else if (m == Mode.Move) Drop(); else if (m == Mode.Left || m == Mode.Right) { Clip lead = Vinculo.Com(ed.P, new[] { grab }).FirstOrDefault(ed.P.Main.Clips.Contains); if (m == Mode.Left && ed.P.Magnet && lead != null) { var lag = Vinculo.Folgas(ed.P); Clip o = Base.Find(lead.Id); double d = lead.Start - o.Start; lead.Start = o.Start; foreach (Clip c in ed.P.Main.Clips) if (c != lead && c.Start > o.Start) c.Start -= d; Vinculo.Manter(ed.P, lag); } ed.End(changed); ed.Seek(Math.Min(ed.Time, ed.P.Duration)); }
                grab = null; ghostTrack = -9; v.Let(); InvalidateVisual();
            }
            protected override void OnLostMouseCapture(MouseEventArgs e) { v.Let(); if (mode == Mode.Scrub) { mode = Mode.None; v.Grip(0); } if (mode == Mode.Move || mode == Mode.Left || mode == Mode.Right || mode == Mode.Press || mode == Mode.Seam || mode == Mode.Fade || mode == Mode.De || mode == Mode.Ate) { mode = Mode.None; ghostTrack = -9; snapX = -1; ed.Cancel(); InvalidateVisual(); } }
            new void Drop()
            {
                List<Clip> s = ed.Selected.Where(c => !ed.P.TrackOf(c).Locked).ToList(); bool solo = s.Count == 1; s = Vinculo.Com(ed.P, s); Track from = ed.P.TrackOf(grab); var lag = Vinculo.Folgas(ed.P);
                if (solo) { Track to = ghostTrack < 0 || ghostTrack >= ed.P.Tracks.Count ? null : ed.P.Tracks[ghostTrack]; if (to != from || to == null) { from.Clips.Remove(grab); if (to == null) { to = new Track { Audio = grab.Kind == MediaKind.Audio }; if (ghostTrack < 0) ed.P.Tracks.Insert(0, to); else ed.P.Tracks.Add(to); to.Clips.Add(grab); } else if (to.Main) ed.InsertMain(grab); else to.Clips.Add(grab); } else if (to.Main) { Arrange(to); } if (!ed.P.Main.Clips.Contains(grab) && s.Any(ed.P.Main.Clips.Contains)) Arrange(ed.P.Main); }
                else foreach (Clip c in s) if (ed.P.TrackOf(c).Main) { Arrange(ed.P.Main); break; } Vinculo.Manter(ed.P, lag); ed.End(true);
            }
            /// <summary>Solto por cima de outro na faixa principal: entra antes ou depois conforme o lado.</summary>
            void Arrange(Track m)
            {
                HashSet<string> mine = new HashSet<string>(Vinculo.Com(ed.P, ed.Selected).Select(x => x.Id)); foreach (Clip c in m.Clips.Where(x => mine.Contains(x.Id)).OrderBy(c => c.Start).ToList()) { Clip o = Base.Find(c.Id); double mid = c.Start + c.Dur / 2; bool right = c.Start > o.Start; double lead = right ? c.End : c.Start; Clip hit = m.Clips.FirstOrDefault(x => !mine.Contains(x.Id) && lead > x.Start - (right ? 0 : 1e-6) && lead < x.End); if (hit != null) { bool after = right ? lead > (hit.Start + hit.End) / 2 : lead > (hit.Start + hit.End) / 2; c.Start = after ? hit.End - 1e-4 : hit.Start - 1e-4; } else if (right && ed.P.Magnet) { Clip l = m.Clips.Where(x => !mine.Contains(x.Id) && x.End <= c.End).OrderByDescending(x => x.End).FirstOrDefault(); if (l != null && l.Start > o.Start) c.Start = l.End - 1e-4; } }
            }

            void Menu(Clip c)
            {
                ContextMenu m; if (c == null) m = U.Menu(U.Item("Colar", "Ctrl+V", ed.Paste), U.Item("Adicionar marcador", "M", ed.Marker), new Separator(), U.Item("Começo do trecho", "I", () => ed.Range(true), ed.P.All.Any()), U.Item("Fim do trecho", "O", () => ed.Range(false), ed.P.All.Any()), ed.P.Trecho ? U.Item("Limpar trecho", "Shift+I", ed.NoRange) : null, new Separator(), U.Item("Selecionar tudo", "Ctrl+A", () => ed.SelectMany(ed.P.All.Select(x => x.Id).ToList()), ed.P.All.Any()), U.Item("Ajustar à janela", "Shift+Z", v.ZoomFit));
                else m = U.Menu(U.Item("Cortar na agulha", "S", ed.Split), (c.Kind == MediaKind.Video || c.Kind == MediaKind.Audio && !Ouvido.Song(c)) && !c.Frozen && v.Hush != null ? U.Item("Cortar silêncios…", "Shift+S", v.Hush) : null, U.Item("Marcar como trecho", null, () => ed.SetRange(ed.Selected.Min(x => x.Start), ed.Selected.Max(x => x.End))), U.Item("Aparar antes da agulha", "Q", () => ed.TrimTo(true)), U.Item("Aparar depois da agulha", "W", () => ed.TrimTo(false)), c.Kind == MediaKind.Video && !c.Frozen ? U.Item("Congelar quadro", "F", ed.Freeze) : null, (c.Kind == MediaKind.Video || c.Kind == MediaKind.Audio) && !c.Frozen ? U.Item("Reverter", null, () => ed.Reverse(c, c.RevOf == null && ed.Turning(c) < 0), true, c.RevOf != null) : null, new Separator(), U.Item(ed.Linked ? "Desvincular" : "Vincular áudio e vídeo", "Ctrl+L", ed.Link, ed.Linked || ed.Selected.Count > 1 || Vinculo.Par(ed.P, c) != null), U.Item(ed.Grouped ? "Desagrupar" : "Agrupar", "Ctrl+G", ed.Group, ed.Grouped || ed.Selected.Count > 1), new Separator(), U.Item("Copiar", "Ctrl+C", ed.Copy), U.Item("Duplicar", "Ctrl+D", ed.Duplicate), c.Kind == MediaKind.Video && c.HasAudio ? U.Item(c.RevOf == null && Trilhas.Split(c.Path) ? "Separar faixas de áudio" : "Separar áudio", null, ed.Detach, !c.Mute) : null, c.Sounds ? U.Item(c.Mute ? "Ativar áudio" : "Silenciar", null, () => ed.Edit(delegate { foreach (Clip x in ed.Selected) x.Mute = !c.Mute; })) : null, new Separator(), U.Item("Apagar", "Del", () => ed.Delete(false)), U.Item("Apagar e fechar espaço", "Shift+Del", () => ed.Delete(true))); m.PlacementTarget = this; m.IsOpen = true;
            }

            // ---- soltar mídia, texto, música, filtro ou efeito ----
            static string Kind(IDataObject o) { return o.GetDataPresent(DataFormats.FileDrop) ? "media" : o.GetDataPresent("klipa") ? ((string)o.GetData("klipa")).Split('|')[0] : ""; }
            protected override void OnDragOver(DragEventArgs e)
            {
                dropKind = Kind(e.Data); e.Effects = dropKind == "" ? DragDropEffects.None : DragDropEffects.Copy; e.Handled = true; if (dropKind == "") return; Point p = e.GetPosition(this); bool hit; dropT = Snap(v.T(Math.Max(HeadW, p.X)), new Clip[0], out hit); dropTrack = TrackAt(p.Y); dropping = true; if (dropKind == "filter" || dropKind == "effect" || dropKind == "area" || dropKind == "cut") dropTrack = ed.P.Tracks.IndexOf(ed.P.Main); if (dropKind == "cut") { Clip s = ed.NearSeam(v.T(p.X)); if (s == null) { e.Effects = DragDropEffects.None; dropping = false; } else dropT = s.Start; } if ((dropKind == "text" || dropKind == "forma") && dropTrack >= 0 && dropTrack < tops.Count && (ed.P.Tracks[dropTrack].Main || ed.P.Tracks[dropTrack].Audio)) dropTrack = -1; if ((dropKind == "music" || dropKind == "sfx") && !(dropTrack >= 0 && dropTrack < tops.Count && ed.P.Tracks[dropTrack].Audio)) dropTrack = tops.Count; InvalidateVisual();
            }
            protected override void OnDragLeave(DragEventArgs e) { dropping = false; InvalidateVisual(); }
            protected override void OnDrop(DragEventArgs e)
            {
                dropping = false; Point p = e.GetPosition(this); e.Handled = true; Track t = dropTrack >= 0 && dropTrack < ed.P.Tracks.Count ? ed.P.Tracks[dropTrack] : null; string k = Kind(e.Data); if (k == "media") { string[] f = (string[])e.Data.GetData(DataFormats.FileDrop); if (f == null) f = ((string)e.Data.GetData("klipa")).Split('|').Skip(1).ToArray(); double at = dropT; bool above = dropTrack < 0 && ed.P.All.Any(); ed.Fetch(f, l => ed.AddMedia(l, at, t, above)); }
                else if (k != "") { string[] a = ((string)e.Data.GetData("klipa")).Split('|'); Library.Drop(ed, a[0], a[1], dropT, null); } InvalidateVisual();
            }
            protected override void OnMouseLeave(MouseEventArgs e) { near = false; hot = hotHead = -1; if (mode == Mode.None) v.Grip(0); hotSeam = hotClip = null; hotDot = 0; ToolTip = null; InvalidateVisual(); Cursor = Cursors.Arrow; }
        }
    }

    /// <summary>A mão que abre em cima da agulha e fecha quando ela é arrastada. O Windows não traz esses dois ponteiros.</summary>
    static class Mao
    {
        static Cursor open, shut; public static Cursor Aberta { get { return open ?? (open = Make(false)); } } public static Cursor Fechada { get { return shut ?? (shut = Make(true)); } }
        static Geometry Bar(double x, double top, double bottom, double r) { return new RectangleGeometry(new Rect(x - r, top, 2 * r, bottom - top), r, r); }
        /// <summary>Desenhada numa área de 32 por 32: quatro dedos, a palma e o dedão.</summary>
        internal static void Draw(DrawingContext d, bool fist)
        {
            double[] x = { 11.2, 15.6, 20, 24.2 }, top = fist ? new[] { 11.2, 10.2, 10.6, 12.2 } : new[] { 5.2, 3.4, 4.8, 8.4 }; Geometry all = new RectangleGeometry(new Rect(8.95, 12, 17.5, 16.6), 6.5, 6.5); for (int i = 0; i < 4; i++) all = Geometry.Combine(all, Bar(x[i], top[i], 21, 2.25), GeometryCombineMode.Union, null);
            Geometry t = Bar(0, fist ? -5 : -7.5, 5, 2.3); t.Transform = new TransformGroup { Children = { new RotateTransform(fist ? -30 : -42), new TranslateTransform(fist ? 10.2 : 10.6, fist ? 20.6 : 21.4) } }; all = Geometry.Combine(all, t, GeometryCombineMode.Union, null);
            Pen line = new Pen(Brushes.Black, 1.3) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }; d.DrawGeometry(Brushes.White, line, all); for (int i = 0; i < 3; i++) { double m = (x[i] + x[i + 1]) / 2; d.DrawLine(line, new Point(m, Math.Max(top[i], top[i + 1]) + 2), new Point(m, fist ? 15.6 : 15)); }
        }
        static Cursor Make(bool fist)
        {
            try
            {
                int[] size = { 32, 48, 64 }; List<byte[]> img = new List<byte[]>(); foreach (int n in size)
                {
                    DrawingVisual v = new DrawingVisual(); using (DrawingContext d = v.RenderOpen()) { d.PushTransform(new ScaleTransform(n / 32.0, n / 32.0)); Draw(d, fist); d.Pop(); } RenderTargetBitmap b = new RenderTargetBitmap(n, n, 96, 96, PixelFormats.Pbgra32); b.Render(v); byte[] px = new byte[n * n * 4]; new FormatConvertedBitmap(b, PixelFormats.Bgra32, null, 0).CopyPixels(px, n * 4, 0);
                    System.IO.MemoryStream s = new System.IO.MemoryStream(); System.IO.BinaryWriter w = new System.IO.BinaryWriter(s); w.Write(40); w.Write(n); w.Write(n * 2); w.Write((short)1); w.Write((short)32); w.Write(0); w.Write(n * n * 4); w.Write(0); w.Write(0); w.Write(0); w.Write(0); for (int y = n - 1; y >= 0; y--) w.Write(px, y * n * 4, n * 4);
                    int row = (n + 31) / 32 * 4; for (int y = n - 1; y >= 0; y--) { byte[] m = new byte[row]; for (int x = 0; x < n; x++) if (px[(y * n + x) * 4 + 3] == 0) m[x / 8] |= (byte)(128 >> x % 8); w.Write(m); } w.Flush(); img.Add(s.ToArray());
                }
                System.IO.MemoryStream o = new System.IO.MemoryStream(); System.IO.BinaryWriter q = new System.IO.BinaryWriter(o); q.Write((short)0); q.Write((short)2); q.Write((short)size.Length); int at = 6 + 16 * size.Length; for (int i = 0; i < size.Length; i++) { q.Write((byte)size[i]); q.Write((byte)size[i]); q.Write((short)0); q.Write((short)(size[i] / 2)); q.Write((short)(size[i] / 2)); q.Write(img[i].Length); q.Write(at); at += img[i].Length; } foreach (byte[] b in img) q.Write(b); q.Flush(); o.Position = 0; return new Cursor(o, true);
            }
            catch (Exception e) { Log.Write("ponteiro da mão", e); return Cursors.Hand; }
        }
    }
}

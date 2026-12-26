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
            ed = e; ClipToBounds = true; SetResourceReference(BackgroundProperty, "Panel"); ColumnDefinitions.Add(new ColumnDefinition()); ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) }); RowDefinitions.Add(new RowDefinition()); RowDefinitions.Add(new RowDefinition { Height = new GridLength(10) });
            body = new Body(this); head = new Head(this) { IsHitTestVisible = false }; Children.Add(body); Children.Add(head); sx = new ScrollBar { Orientation = Orientation.Horizontal, Margin = new Thickness(HeadW, 0, 0, 0) }; SetRow(sx, 1); Children.Add(sx); sy = new ScrollBar(); SetColumn(sy, 1); Children.Add(sy);
            sx.Scroll += delegate { ox = sx.Value; fit = false; Redraw(); Moved(); }; sy.Scroll += delegate { oy = sy.Value; Redraw(); };
            ed.Changed += delegate { Bars(); Redraw(); }; ed.SelectionChanged += Redraw; ed.TimeChanged += Follow_; Unloaded += delegate { Rest(); }; U.ThemeChanged += Redraw; Action redraw = Redraw; Previews.Changed += delegate { Dispatcher.BeginInvoke(redraw, DispatcherPriority.Background); }; Proxy.Changed += delegate { Dispatcher.BeginInvoke(redraw, DispatcherPriority.Background); }; Reverso.Changed += delegate { Dispatcher.BeginInvoke(redraw, DispatcherPriority.Background); }; VozFila.Changed += delegate { Dispatcher.BeginInvoke(redraw, DispatcherPriority.Background); };
            SizeChanged += delegate { if (fit) ZoomFit(); Bars(); Redraw(); };
        }
        void Redraw() { body.InvalidateVisual(); head.Place(running ? now : ed.Time, !running); } /// <summary>Clicaram numa faixa vazia: mostra a aba da biblioteca com aquilo.</summary>
        public event Action<string> Wanted;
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
        internal double Needle { get { return head.Drawn; } } internal double RowTop(int i) { return body.Top(i); }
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
            readonly TimelineView v; readonly DrawingVisual bar = new DrawingVisual(); double tall = -1; Brush ink; public double Drawn = -1; public Head(TimelineView t) { v = t; ClipToBounds = true; AddVisualChild(bar); SizeChanged += delegate { Place(v.running ? v.now : v.ed.Time, !v.running); }; }
            protected override int VisualChildrenCount { get { return 1; } } protected override Visual GetVisualChild(int i) { return bar; }
            /// <param name="still">parada, a agulha cai em cima do pixel e fica nítida; andando, pode ficar entre dois</param>
            public void Place(double t, bool still)
            {
                double h = Math.Max(0, ActualHeight - 14); Brush b = U.R("Cut"); if (h != tall || b != ink) { tall = h; ink = b; using (DrawingContext d = bar.RenderOpen()) d.DrawRectangle(b, null, new Rect(-1.5, 14, 3, h)); }
                double x = v.X(t); if (still) x = Math.Round(x) + 0.5; Drawn = x; bar.Offset = new Vector(x < HeadW - 6 ? -99 : x, 0);
            }
        }

        internal sealed class Body : FrameworkElement
        {
            readonly TimelineView v; Editor ed { get { return v.ed; } } readonly List<double> tops = new List<double>(), tall = new List<double>(); public double Content;
            enum Mode { None, Scrub, Press, Move, Left, Right, Marquee, Pan, Seam } Mode mode; Point down, last; Clip grab; bool changed; double snapX = -1; int ghostTrack = -9; Rect box; bool dropping; double dropT; int dropTrack; string dropKind = "";
            internal double Top(int i) { Layout_(); return tops[i] - v.oy; }
            public bool Busy { get { return mode != Mode.None; } }
            public Body(TimelineView t) { v = t; ClipToBounds = true; AllowDrop = true; Focusable = false; }

            double H(Track t) { return t.Main ? 118 : t.Audio ? 48 : t.Clips.All(c => !c.Pic) ? 30 : 52; }
            void Layout_() { tops.Clear(); tall.Clear(); double y = RulerH + 14; foreach (Track t in ed.P.Tracks) { double h = H(t); tops.Add(y); tall.Add(h); y += h + 5; } Content = y - RulerH; }
            // ---- faixas que ainda não existem: um clique abre a aba certa ----
            static readonly string[][] offers = { new[] { "text", "\uE8D2", "Adicionar texto" }, new[] { "music", "\uE8D6", "Adicionar som" }, new[] { "effect", "\uE945", "Adicionar efeito" }, new[] { "rec", "\uE720", "Gravar sua voz" } }; int hot = -1; const double OfferH = 38;
            List<KeyValuePair<string[], Rect>> Offers()
            {
                List<KeyValuePair<string[], Rect>> r = new List<KeyValuePair<string[], Rect>>(); double y = RulerH + Content + 3 - v.oy, w = ActualWidth - HeadW; if (w < 60) return r; Func<string, bool> has = k => ed.P.All.Any(c => k == "text" ? c.Kind == MediaKind.Text : k == "effect" ? c.IsFx : k == "rec" ? c.Kind == MediaKind.Audio && c.Name == "Voz" : c.Kind == MediaKind.Audio && c.Name != "Voz");
                foreach (string[] o in offers) { if (has(o[0])) continue; if (y + OfferH > ActualHeight - 2) break; r.Add(new KeyValuePair<string[], Rect>(o, new Rect(HeadW, y, w, OfferH))); y += OfferH + 5; } return r;
            }
            // ---- emendas: com transição, uma placa do tamanho dela; sem, um + que só aparece com o ponteiro na linha do tempo ----
            string hotSeam;
            /// <summary>Onde fica a marca desta emenda, ou vazio quando não cabe.</summary>
            Rect SeamBox(Clip[] s)
            {
                int i = ed.P.Tracks.IndexOf(ed.P.Main); double x = v.X(s[1].Start), a = s[0].Dur * v.zoom, b = s[1].Dur * v.zoom, y = tops[i] - v.oy + 46; if (x < HeadW - 40 || x > ActualWidth + 40) return Rect.Empty; if (s[1].Cut == null) return near && Math.Min(a, b) >= 48 && (mode == Mode.None || mode == Mode.Seam) && !dropping && !ed.P.Main.Locked ? new Rect(x - 11, y - 11, 22, 22) : Rect.Empty; if (Math.Min(a, b) < 9) return Rect.Empty; double w = Math.Max(Math.Min(26, Math.Min(a, b)), 2 * Project.Half(s[0], s[1]) * v.zoom); return new Rect(x - w / 2, y - 14, w, 28);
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
            int OfferAt(Point p) { return Offers().FindIndex(o => o.Value.Contains(p)); }
            Rect R(Clip c, int ti) { return new Rect(v.X(c.Start), tops[ti] - v.oy, Math.Max(3, c.Dur * v.zoom), tall[ti]); }
            static string InkOf(Clip c) { return c.Kind == MediaKind.Text ? "ClipT" : c.IsFx ? (c.Filter != 0 ? "ClipF" : "ClipE") : c.Kind == MediaKind.Audio ? "Panel" : "ClipV"; }
            bool near; protected override void OnMouseEnter(MouseEventArgs e) { near = true; InvalidateVisual(); }
            static readonly Brush Fade1 = new SolidColorBrush(Color.FromArgb(150, 0, 0, 0)), Fade2 = new SolidColorBrush(Color.FromArgb(70, 0, 0, 0)), Black = Brushes.Black;
            int TrackAt(double y) { y += v.oy; for (int i = 0; i < tops.Count; i++) if (y >= tops[i] - 2.5 && y < tops[i] + H(ed.P.Tracks[i]) + 2.5) return i; return y < (tops.Count > 0 ? tops[0] : 0) ? -1 : tops.Count; }
            FormattedText F(string s, double size, Brush b, double max, bool large = false) { FormattedText f = new FormattedText(s, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, large ? Letra.Tipo(Letra.Titulo, FontStyles.Normal, FontWeights.Black) : Letra.Tipo(Letra.Texto, FontStyles.Normal, FontWeights.SemiBold), size, b, VisualTreeHelper.GetDpi(this).PixelsPerDip) { MaxLineCount = 1, Trimming = TextTrimming.CharacterEllipsis }; f.MaxTextWidth = Math.Max(1, max); return f; }
            FormattedText G(string s, double size, Brush b) { return new FormattedText(s, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface(U.Icons, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal), size, b, VisualTreeHelper.GetDpi(this).PixelsPerDip); }

            internal static int Paints; internal static double PaintMs;
            protected override void OnRender(DrawingContext d) { System.Diagnostics.Stopwatch q = System.Diagnostics.Stopwatch.StartNew(); Paint(d); Paints++; PaintMs += q.Elapsed.TotalMilliseconds; }
            void Paint(DrawingContext d)
            {
                double w = ActualWidth, h = ActualHeight; if (w < HeadW + 10) return; Layout_(); d.DrawRectangle(U.R("Panel"), null, new Rect(0, 0, w, h)); Brush mut = U.R("Mut"), txt = U.R("Text");
                d.PushClip(new RectangleGeometry(new Rect(0, RulerH, w, Math.Max(0, h - RulerH))));
                for (int i = 0; i < ed.P.Tracks.Count; i++)
                {
                    Track t = ed.P.Tracks[i]; double y = tops[i] - v.oy, th = H(t); if (y > h || y + th < 0) continue; if (t.Main && t.Clips.Count == 0) d.DrawRoundedRectangle(U.R("Lane"), null, new Rect(HeadW, y, w - HeadW + 8, th), 4, 4);
                    if (t.Hidden || t.Muted) d.PushOpacity(0.4); d.PushClip(new RectangleGeometry(new Rect(HeadW, y - 1, w - HeadW, th + 2))); double end = double.MinValue; foreach (Clip c in t.Clips) { Rect r = R(c, i); if (r.Right < HeadW || r.Left > w) continue; if (r.Width < 6 && c.Kind == MediaKind.Text && !ed.Sel.Contains(c.Id)) { /* milhares de legendas de longe: um risco só por ponto da tela */ if (r.Right < end + 2) continue; double x = r.X < end + 2 ? end : r.X; d.DrawRectangle(U.R(InkOf(c)), null, new Rect(x, r.Y, Math.Max(1, r.Right - x), r.Height)); end = Math.Max(x + 1, r.Right); continue; } DrawClip(d, c, r, t); } if (t.Main) DrawSeams(d); d.Pop(); if (t.Hidden || t.Muted) d.Pop();
                }
                if (ed.P.All.Any() == false) { double y = tops[0] - v.oy; FormattedText f = F("Arraste um vídeo para cá", 15, mut, w - HeadW - 40); d.DrawText(f, new Point(HeadW + 20, y + 49)); }
                { int n = 0; foreach (KeyValuePair<string[], Rect> o in Offers()) { bool lit = n++ == hot && mode == Mode.None; Rect r = o.Value; d.DrawRoundedRectangle(U.R(lit ? "Raise" : "Lane"), null, new Rect(r.X, r.Y, r.Width + 8, r.Height), 4, 4); Brush ink = lit ? txt : mut; d.DrawText(G(o.Key[1], 14, ink), new Point(r.X + 14, r.Y + 12)); FormattedText f = F(o.Key[2], 14, ink, 260); d.DrawText(f, new Point(r.X + 40, r.Y + (r.Height - f.Height) / 2)); } }
                if (mode == Mode.Move && ghostTrack != -9 || dropping)
                {
                    int g = dropping ? dropTrack : ghostTrack; Pen p = new Pen(U.R("Acc"), 2); double x = dropping ? v.X(dropT) : HeadW; if (g < 0 || g >= tops.Count) { double yy = g < 0 ? tops[0] - v.oy - 6 : tops[tops.Count - 1] + H(ed.P.Tracks[tops.Count - 1]) + 4 - v.oy; d.DrawLine(p, new Point(HeadW, yy), new Point(w, yy)); } else if (dropping) d.DrawLine(p, new Point(x, tops[g] - v.oy - 2), new Point(x, tops[g] - v.oy + H(ed.P.Tracks[g]) + 2)); else d.DrawRoundedRectangle(null, new Pen(U.R("Acc"), 1), new Rect(HeadW, tops[g] - v.oy, w - HeadW + 8, H(ed.P.Tracks[g])), 6, 6);
                }
                if (mode == Mode.Marquee) { Brush a = U.R("Acc").Clone(); a.Opacity = 0.15; d.DrawRectangle(a, new Pen(U.R("Acc"), 1), box); }
                d.DrawRectangle(U.R("Panel"), null, new Rect(0, RulerH, HeadW - 4, h));
                for (int i = 0; i < ed.P.Tracks.Count; i++)
                {
                    Track t = ed.P.Tracks[i]; if (!near && !t.Muted && !t.Hidden && !t.Locked) continue; double y = tops[i] - v.oy, cy = y + H(t) / 2 - 8; string a = t.Hidden ? "\uED1A" : t.Muted ? "\uE74F" : t.Locked ? "\uE72E" : "\uE712"; d.DrawText(G(a, 14, t.Hidden || t.Muted || t.Locked ? txt : mut), new Point(11, cy));
                }
                d.Pop();
                // régua
                d.DrawRectangle(U.R("Panel"), null, new Rect(0, 0, w, RulerH)); double[] st = { 1 / 30.0, 0.1, 0.2, 0.5, 1, 2, 5, 10, 15, 30, 60, 120, 300, 600, 1800, 3600 }; double step = st.FirstOrDefault(q => q * v.zoom >= 96); if (step == 0) step = 7200; d.PushClip(new RectangleGeometry(new Rect(HeadW - 12, 0, w, RulerH)));
                for (double t = Math.Floor(v.T(HeadW) / step) * step; v.X(t) < w; t += step) { double x = v.X(t); if (x >= HeadW - 12) d.DrawText(F(step < 1 ? t.ToString("0.0#") + "s" : U.Short(t), 12, mut, 76), new Point(x, 3)); }
                foreach (double m in ed.P.Markers) { double x = v.X(m); if (x >= HeadW - 6) { d.DrawText(G("\uE7C1", 12, U.R("Acc")), new Point(x - 1, 14)); } } d.Pop();
                if (snapX >= 0) d.DrawLine(new Pen(U.R("Text"), 1) { DashStyle = new DashStyle(new double[] { 3, 3 }, 0) }, new Point(snapX, RulerH), new Point(snapX, h));
            }

            void DrawClip(DrawingContext d, Clip c, Rect r, Track t)
            {
                bool sel = ed.Sel.Contains(c.Id); Brush fill = U.R(InkOf(c)); RectangleGeometry g = new RectangleGeometry(new Rect(r.X + 0.5, r.Y, Math.Max(2, r.Width - 3), r.Height), 4, 4); d.PushClip(g); d.DrawRectangle(fill, null, r); double wave = 0;
                if (c.Kind == MediaKind.Video || c.Kind == MediaKind.Image)
                {
                    wave = c.HasAudio && !c.Mute && r.Height > 90 ? 26 : 0; Previews.Strip s = Previews.GetStrip(c.Path, c.Kind, Math.Max(0.1, c.SrcDur > 0 ? c.SrcDur : 1)); double ih = r.Height - wave, iw = 0; BitmapSource any = s.Img.FirstOrDefault(q => q != null);
                    if (any != null) { iw = Math.Max(16, ih * any.PixelWidth / any.PixelHeight); double vis = Math.Max(r.Left, HeadW); for (double x = r.Left + Math.Floor((vis - r.Left) / iw) * iw; x < Math.Min(r.Right, ActualWidth); x += iw) { double tt = c.Kind == MediaKind.Image ? 0 : c.SrcTime(c.Start + Math.Max(0, (x + iw / 2 - r.Left)) / v.zoom); int k = Math.Max(0, Math.Min(s.Img.Length - 1, (int)(tt / s.Step))); BitmapSource b = s.Img[k] ?? any; d.DrawImage(b, new Rect(x, r.Y, iw + 0.5, ih)); } } if (wave > 0) d.DrawRectangle(U.R("Panel"), null, new Rect(r.X, r.Bottom - wave, r.Width, wave));
                }
                if (c.Sounds && !(c.Kind == MediaKind.Video && wave == 0)) Wave(d, c, c.Kind == MediaKind.Audio ? new Rect(r.X, r.Y + 21, r.Width, r.Height - 25) : new Rect(r.X, r.Bottom - wave + 3, r.Width, wave - 4));
                bool over = c.Kind == MediaKind.Video || c.Kind == MediaKind.Image; bool sound = c.Kind == MediaKind.Audio; string name = c.Kind == MediaKind.Text ? c.Text.Replace("\r", "").Replace("\n", " ") : over ? "" : c.Name; double lx = Math.Max(r.X, HeadW) + (sound ? 12 : 10);
                if (r.Right - lx > 26) { Brush tb = over ? Brushes.White : sound ? U.R("Mut") : U.R("OnClip"); string b = ""; float turn = ed.Turning(c); if (c.Frozen) b += "parado  "; if (turn >= 0) b += "virando " + (int)(turn * 100) + "%  "; else if (c.RevOf != null) b += "ao contrário  "; if (c.Voz > 0 && c.Sounds && !c.Mute) { double vz = ed.Voicing(c); b += vz < 0 ? "" : vz < 1 ? "voz " + (int)(vz * 100) + "%  " : c.Voz == 2 ? "estúdio  " : "só voz  "; } if (c.Ramp != 0) b += "rampa  "; else if (Math.Abs(c.Speed - 1) > 0.001) b += c.Speed.ToString("0.##") + "x  "; if (c.IsFx) { } else if (c.Filter != 0 || c.Fx.Values.Any(q => q > 0)) b += "fx  "; if (c.Chroma) b += "chroma  "; if (over && c.Mute && c.HasAudio) b += "mudo  "; if (b + name != "") { FormattedText f = F((b + name).TrimEnd(), over || sound ? 12 : 13.5, tb, r.Right - lx - 6, !over && !sound); double ty = c.Kind == MediaKind.Text || c.IsFx ? r.Y + (r.Height - f.Height) / 2 : r.Y + 5; if (over) d.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb(150, 0, 0, 0)), null, new Rect(lx - 4, ty, Math.Min(f.WidthIncludingTrailingWhitespace + 8, r.Right - lx), f.Height + 1), 4, 4); d.DrawText(f, new Point(lx, ty)); } }
                Brush shade = over ? Fade1 : Fade2; Action<Point, Point, Point> wedge = (p, q, z) => { StreamGeometry sg = new StreamGeometry(); using (StreamGeometryContext x = sg.Open()) { x.BeginFigure(p, true, true); x.LineTo(q, false, false); x.LineTo(z, false, false); } sg.Freeze(); d.DrawGeometry(shade, null, sg); }; double fi = Math.Max(c.AnimIn != 0 && c.Visual ? c.AnimInDur : 0, c.FadeIn) * v.zoom, fo = Math.Max(c.AnimOut != 0 && c.Visual ? c.AnimOutDur : 0, c.FadeOut) * v.zoom; if (c.Kind == MediaKind.Audio) fi = fo = 0; if (fi > 2) wedge(r.TopLeft, r.BottomLeft, new Point(r.X + Math.Min(fi, r.Width), r.Y)); if (fo > 2) wedge(r.TopRight, r.BottomRight, new Point(r.Right - Math.Min(fo, r.Width), r.Y));
                if (sel) foreach (List<KeyPoint> l in c.Keys.Values) foreach (KeyPoint k in l) { double x = r.X + k.T * v.zoom, y = r.Bottom - 7; StreamGeometry q = new StreamGeometry(); using (StreamGeometryContext sg = q.Open()) { sg.BeginFigure(new Point(x, y - 4), true, true); sg.LineTo(new Point(x + 4, y), false, false); sg.LineTo(new Point(x, y + 4), false, false); sg.LineTo(new Point(x - 4, y), false, false); } d.DrawGeometry(Brushes.White, new Pen(Brushes.Black, 0.8), q); }
                if (c.HasFile && Missing(c.Path) && Reverso.Progress(c.Path) < 0) { d.DrawRectangle(new SolidColorBrush(Color.FromArgb(150, 150, 30, 30)), null, r); }
                d.Pop(); if (sel) { Brush q = U.R("Text"), z = U.R("Panel"); Rect s = new Rect(r.X + 1.5, r.Y + 1.5, Math.Max(2, r.Width - 4), r.Height - 3); d.DrawRoundedRectangle(null, new Pen(z, 6), s, 4, 4); d.DrawRoundedRectangle(null, new Pen(q, 3), s, 4, 4); if (r.Width > 34) foreach (double hx in new[] { r.X, r.Right - 9.5 }) { d.DrawRoundedRectangle(q, null, new Rect(hx, r.Y, 8, r.Height), 3, 3); d.DrawRectangle(z, null, new Rect(hx + 3, r.Y + r.Height / 2 - Math.Min(9, r.Height / 4), 2, Math.Min(18, r.Height / 2))); } }
            }
            static readonly Dictionary<string, KeyValuePair<int, bool>> miss = new Dictionary<string, KeyValuePair<int, bool>>();
            static bool Missing(string p) { KeyValuePair<int, bool> k; if (miss.TryGetValue(p, out k) && Environment.TickCount - k.Key < 3000) return k.Value; bool m = !System.IO.File.Exists(p); miss[p] = new KeyValuePair<int, bool>(Environment.TickCount, m); return m; }
            void Wave(DrawingContext d, Clip c, Rect r)
            {
                Previews.Wave w = Previews.GetWave(c.Path, Math.Max(c.SrcDur, 0.1), c.Sound); if (w.Count < 2) return; double a = Math.Max(r.Left, HeadW), b = Math.Min(r.Right, ActualWidth); if (b - a < 2) return; double cy = r.Y + r.Height / 2; StreamGeometry g = new StreamGeometry(); a = r.Left + Math.Ceiling((a - r.Left) / 4) * 4; int n = (int)((b - a) / 4); float[] m = new float[n + 1];
                for (int i = 0; i <= n; i++) { double t0 = c.Start + (a + i * 4 - r.Left) / v.zoom; int p0 = (int)(c.SrcTime(t0) * 100), p1 = Math.Max(p0 + 1, (int)(c.SrcTime(t0 + 4 / v.zoom) * 100)); float q = 0; int stp = Math.Max(1, (p1 - p0) / 24); for (int j = Math.Max(0, p0); j < p1 && j < w.Count; j += stp) if (w.Peak[j] > q) q = w.Peak[j]; double gain = c.Val("Volume", t0); double u = t0 - c.Start, z = c.End - t0; if (c.FadeIn > 0 && u < c.FadeIn) gain *= u / c.FadeIn; if (c.FadeOut > 0 && z < c.FadeOut) gain *= z / c.FadeOut; m[i] = (float)Math.Min(1, Math.Sqrt(Math.Max(0, q * gain))); }
                using (StreamGeometryContext s = g.Open()) { for (int i = 0; i <= n; i++) { double x = a + i * 4, q = Math.Max(1, m[i] * r.Height / 2); s.BeginFigure(new Point(x, cy - q), true, true); s.LineTo(new Point(x + 2, cy - q), false, false); s.LineTo(new Point(x + 2, cy + q), false, false); s.LineTo(new Point(x, cy + q), false, false); } } g.Freeze(); d.DrawGeometry(U.R("Wave"), null, g);
            }

            // ---------------- gestos ----------------
            Clip Hit(Point p, out int ti) { ti = TrackAt(p.Y); if (ti < 0 || ti >= ed.P.Tracks.Count || p.X < HeadW || p.Y < RulerH) return null; foreach (Clip c in ed.P.Tracks[ti].Clips) { Rect r = R(c, ti); if (p.X >= r.Left - 1 && p.X <= r.Right) return c; } return null; }
            int Edge(Clip c, int ti, Point p) { Rect r = R(c, ti); double e = Math.Min(9, r.Width / 4); return p.X < r.Left + e ? -1 : p.X > r.Right - e ? 1 : 0; }
            double Snap(double t, Clip[] skip, out bool hit)
            {
                hit = false; double best = 9 / v.zoom, r = t; Action<double> q = x => { double e = Math.Abs(x - t); if (e < best) { best = e; r = x; } }; q(0); q(ed.Time); foreach (double m in ed.P.Markers) q(m); foreach (Clip c in ed.P.All) if (!skip.Contains(c)) { q(c.Start); q(c.End); } hit = r != t || best < 1e-9; return r;
            }

            /// <summary>Posição usada pelo teste da interface no lugar do ponteiro real.</summary>
            internal static Point? Fake; Point At(MouseEventArgs e) { return Fake ?? e.GetPosition(this); } void Hold() { if (Fake == null) CaptureMouse(); }
            protected override void OnMouseDown(MouseButtonEventArgs e)
            {
                Point p = At(e); down = last = p; changed = false; snapX = -1; Window.GetWindow(this).Focus(); FocusManager.SetFocusedElement(Window.GetWindow(this), null); int ti; Clip c = Hit(p, out ti), sm = Keyboard.Modifiers == ModifierKeys.None ? SeamAt(p) : null;
                if (e.ChangedButton == MouseButton.Middle || (e.ChangedButton == MouseButton.Left && Keyboard.Modifiers == ModifierKeys.Alt)) { mode = Mode.Pan; Hold(); Cursor = Cursors.SizeWE; return; }
                if (sm != null && sm.Cut != null && e.ChangedButton == MouseButton.Right) { ed.SelectSeam(sm.Id); SeamMenu(sm); return; }
                if (e.ChangedButton == MouseButton.Right) { if (c != null && !ed.Sel.Contains(c.Id)) ed.Select(c.Id, false); Menu(c); return; } if (e.ChangedButton != MouseButton.Left) return;
                if (p.X < HeadW - 4 && p.Y > RulerH) { if (ti >= 0 && ti < ed.P.Tracks.Count) TrackMenu(ti); return; }
                if (p.Y < RulerH) { mode = Mode.Scrub; Hold(); if (ed.Player.Playing) ed.PlayPause(); ed.Seek(ed.Snapped(v.T(p.X))); return; }
                if (c == null) { int of = OfferAt(p); if (of >= 0) { string k = Offers()[of].Key[0]; hot = -1; InvalidateVisual(); if (v.Wanted != null) v.Wanted(k); return; } mode = Mode.Marquee; box = new Rect(p, p); Hold(); return; }
                if (sm != null)
                {
                    if (ed.Player.Playing) ed.PlayPause(); if (sm.Cut == null) { ed.Select(null, false); ed.Seek(sm.Start); if (v.Wanted != null) v.Wanted("cut"); return; }
                    ed.SelectSeam(sm.Id); if (SeamEdge(sm, p) != 0 && !ed.P.Main.Locked) { grab = sm; mode = Mode.Seam; ed.Begin(); Hold(); } return;
                }
                bool add = (Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Shift)) != 0; if (add) { ed.Select(c.Id, true); return; } if (!ed.Sel.Contains(c.Id)) ed.Select(c.Id, false); if (ed.P.Tracks[ti].Locked) return; int ed_ = Edge(c, ti, p); grab = c; mode = ed_ < 0 ? Mode.Left : ed_ > 0 ? Mode.Right : Mode.Press; ed.Begin(); Hold();
            }

            void SeamMenu(Clip c)
            {
                bool free = !ed.P.Main.Locked; ContextMenu m = U.Menu(U.Item("Ver", null, ed.ShowSeam), U.Item("Trocar por outra", null, () => { if (v.Wanted != null) v.Wanted("cut"); }, free), U.Item("Usar em todos os cortes", null, () => ed.CutAll(c.Cut, c), free && ed.P.Seams().Count > 1), new Separator(), U.Item("Tirar a transição", "Del", ed.DropCut, free)); m.PlacementTarget = this; m.IsOpen = true;
            }

            /// <summary>O que vale para a faixa inteira fica num menu só, na beirada esquerda.</summary>
            void TrackMenu(int i)
            {
                Track t = ed.P.Tracks[i]; Action<Action<Track>> set = a => ed.Edit(delegate { if (i < ed.P.Tracks.Count) a(ed.P.Tracks[i]); }); ContextMenu m = U.Menu(t.Audio ? null : U.Item("Esconder a faixa", null, () => set(x => x.Hidden = !x.Hidden), true, t.Hidden), U.Item("Tirar o som da faixa", null, () => set(x => x.Muted = !x.Muted), true, t.Muted), U.Item("Travar a faixa", null, () => set(x => x.Locked = !x.Locked), true, t.Locked)); m.PlacementTarget = this; m.IsOpen = true;
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                Point p = At(e); int ti;
                if (mode == Mode.None) { Clip sm = SeamAt(p); string hs = sm == null ? null : sm.Id; if (hs != hotSeam) { hotSeam = hs; InvalidateVisual(); } string tip = sm == null ? null : sm.Cut == null ? "Pôr uma transição aqui" : Catalog.CutName(sm.Cut) + ", " + (2 * Project.Half(ed.P.Touching(sm), sm)).ToString("0.0") + " s"; if (!Equals(ToolTip, tip)) ToolTip = tip; if (sm != null) { Cursor = SeamEdge(sm, p) != 0 && !ed.P.Main.Locked ? Cursors.SizeWE : Cursors.Hand; if (hot >= 0) { hot = -1; InvalidateVisual(); } return; } Clip h = Hit(p, out ti); int of = h == null ? OfferAt(p) : -1; if (of != hot) { hot = of; InvalidateVisual(); } Cursor = of >= 0 ? Cursors.Hand : p.Y < RulerH ? Cursors.Arrow : p.X < HeadW - 4 ? Cursors.Hand : h == null || ed.P.Tracks[ti].Locked ? Cursors.Arrow : Edge(h, ti, p) != 0 ? Cursors.SizeWE : Cursors.Hand; return; }
                if (mode != Mode.Pan && mode != Mode.Scrub) { if (p.X > ActualWidth - 20) { v.ox += 12; v.Bars(); } else if (p.X < HeadW + 12 && v.ox > 0 && p.X > HeadW - 40 && mode != Mode.Marquee) { v.ox = Math.Max(0, v.ox - 12); v.Bars(); } }
                switch (mode)
                {
                    case Mode.Scrub: ed.Seek(ed.Snapped(v.T(p.X))); break;
                    case Mode.Pan: v.ox = Math.Max(0, Math.Min(v.sx.Maximum, v.ox - (p.X - last.X))); v.oy = Math.Max(0, Math.Min(v.sy.Maximum, v.oy - (p.Y - last.Y))); v.fit = false; last = p; v.Bars(); v.Redraw(); break;
                    case Mode.Marquee: box = new Rect(down, p); InvalidateVisual(); break;
                    case Mode.Press: if ((p - down).Length > 4) { mode = Mode.Move; Move(p); } break;
                    case Mode.Move: Move(p); break;
                    case Mode.Left: case Mode.Right: Trim(p); break;
                    case Mode.Seam: { Clip a = ed.P.Touching(grab); if (a == null || (p - down).Length < 2 && !changed) break; changed = true; grab.CutDur = Math.Max(0.1, Math.Min(3, Math.Min(Math.Min(a.Dur, grab.Dur), 2 * Math.Abs((p.X - HeadW + v.ox) / v.zoom - grab.Start)))); ed.Live(); break; }
                }
            }
            Project Base { get { return ed.Before; } }
            void Move(Point p)
            {
                double dt = (p.X - down.X) / v.zoom; changed = true; List<Clip> s = ed.Selected.Where(c => !ed.P.TrackOf(c).Locked).ToList(); if (!s.Contains(grab)) s.Add(grab); double min = s.Min(c => Base.Find(c.Id).Start); dt = Math.Max(dt, -min); Clip[] sk = s.ToArray(); Clip b0 = Base.Find(grab.Id); snapX = -1; bool h1, h2; double a = Snap(b0.Start + dt, sk, out h1), b = Snap(b0.End + dt, sk, out h2);
                if (h1 && (!h2 || Math.Abs(a - b0.Start - dt) <= Math.Abs(b - b0.End - dt))) { dt = a - b0.Start; snapX = v.X(a); } else if (h2) { dt = b - b0.End; snapX = v.X(b); } dt = Math.Max(dt, -min); foreach (Clip c in s) c.Start = Base.Find(c.Id).Start + dt; int ti = TrackAt(p.Y); Track from = ed.P.TrackOf(grab); int cur = ed.P.Tracks.IndexOf(from); int want = ti;
                if (grab.Kind == MediaKind.Audio) { if (ti < 0) want = cur; else if (ti < ed.P.Tracks.Count && !ed.P.Tracks[ti].Audio) want = cur; } else { if (ti >= ed.P.Tracks.Count || (ti >= 0 && ed.P.Tracks[ti].Audio)) want = cur; if (ti >= 0 && ti < ed.P.Tracks.Count && ed.P.Tracks[ti].Main && !grab.Pic) want = cur; } if (want >= 0 && want < ed.P.Tracks.Count && ed.P.Tracks[want].Locked) want = cur; ghostTrack = s.Count == 1 ? want : cur; ed.Live();
            }
            void Trim(Point p)
            {
                Clip o = Base.Find(grab.Id); Track tr = ed.P.TrackOf(grab); bool hit; double t = Math.Max(0, (p.X - down.X) / v.zoom + (mode == Mode.Left ? o.Start : o.End)); t = Snap(t, new[] { grab }, out hit); if (!hit) t = ed.Snapped(t); double min = Math.Max(0.04, 1 / ed.P.Fps); changed = true; bool media = (grab.Kind == MediaKind.Video || grab.Kind == MediaKind.Audio) && !grab.Frozen;
                if (mode == Mode.Right) { double max = media && o.SrcDur > 0 ? o.Start + (o.SrcDur - o.In) / o.Speed : 1e9; if (!tr.Main || !ed.P.Magnet) { Clip n = tr.Clips.Where(c => c != grab && c.Start >= o.End - 1e-4).OrderBy(c => c.Start).FirstOrDefault(); if (n != null) max = Math.Min(max, n.Start); } t = Math.Min(max, Math.Max(o.Start + min, t)); grab.Dur = t - o.Start; if (ed.P.Magnet && tr.Main) foreach (Clip c in tr.Clips) if (c != grab) { Clip q = Base.Find(c.Id); if (q.Start >= o.End - 1e-4) c.Start = q.Start + (t - o.End); } }
                else { double lo = media ? o.Start - o.In / o.Speed : 0; Clip n = tr.Clips.Where(c => c != grab && Base.Find(c.Id).End <= o.Start + 1e-4).OrderByDescending(c => c.End).FirstOrDefault(); if (n != null && !(ed.P.Magnet && tr.Main)) lo = Math.Max(lo, n.End); if (!(ed.P.Magnet && tr.Main)) lo = Math.Max(0, lo); t = Math.Max(lo, Math.Min(o.End - min, t)); double d = t - o.Start; grab.Start = t; grab.Dur = o.Dur - d; if (media) grab.In = Math.Max(0, o.In + d * o.Speed); foreach (string k in o.Keys.Keys) grab.Keys[k] = o.Keys[k].Select(x => new KeyPoint { T = x.T - d, V = x.V }).ToList(); grab.Words = Legendas.Shift(o.Words, -d); }
                snapX = hit ? v.X(t) : -1; ed.Live(); ed.Player.Seek(mode == Mode.Left ? grab.Start : Math.Max(grab.Start, grab.End - 0.5 / ed.P.Fps));
            }

            protected override void OnMouseUp(MouseButtonEventArgs e)
            {
                Mode m = mode; mode = Mode.None; snapX = -1; Cursor = Cursors.Arrow; if (IsMouseCaptured) ReleaseMouseCapture(); Point p = At(e);
                if (m == Mode.Marquee) { if (box.Width < 4 && box.Height < 4) { ed.Select(null, false); if (ed.Player.Playing) ed.PlayPause(); ed.Seek(ed.Snapped(v.T(p.X))); } else { var ids = new List<string>(); for (int i = 0; i < ed.P.Tracks.Count; i++) foreach (Clip c in ed.P.Tracks[i].Clips) if (R(c, i).IntersectsWith(box)) ids.Add(c.Id); ed.SelectMany(ids); } }
                else if (m == Mode.Press || m == Mode.Seam && !changed) { ed.Cancel(); } else if (m == Mode.Seam) ed.End(true); else if (m == Mode.Move) Drop(); else if (m == Mode.Left || m == Mode.Right) { if (m == Mode.Left && ed.P.Magnet && ed.P.TrackOf(grab).Main) { Clip o = Base.Find(grab.Id); double d = grab.Start - o.Start; grab.Start = o.Start; foreach (Clip c in ed.P.TrackOf(grab).Clips) if (c != grab && c.Start > o.Start) c.Start -= d; } ed.End(changed); ed.Seek(Math.Min(ed.Time, ed.P.Duration)); }
                grab = null; ghostTrack = -9; InvalidateVisual();
            }
            protected override void OnLostMouseCapture(MouseEventArgs e) { if (mode == Mode.Move || mode == Mode.Left || mode == Mode.Right || mode == Mode.Press || mode == Mode.Seam) { mode = Mode.None; ghostTrack = -9; snapX = -1; ed.Cancel(); InvalidateVisual(); } }
            new void Drop()
            {
                List<Clip> s = ed.Selected.Where(c => !ed.P.TrackOf(c).Locked).ToList(); Track from = ed.P.TrackOf(grab);
                if (s.Count == 1) { Track to = ghostTrack < 0 || ghostTrack >= ed.P.Tracks.Count ? null : ed.P.Tracks[ghostTrack]; if (to != from || to == null) { from.Clips.Remove(grab); if (to == null) { to = new Track { Audio = grab.Kind == MediaKind.Audio }; if (ghostTrack < 0) ed.P.Tracks.Insert(0, to); else ed.P.Tracks.Add(to); to.Clips.Add(grab); } else if (to.Main) ed.InsertMain(grab); else to.Clips.Add(grab); } else if (to.Main) { Arrange(to); } }
                else foreach (Clip c in s) if (ed.P.TrackOf(c).Main) { Arrange(ed.P.Main); break; } ed.End(true);
            }
            /// <summary>Solto por cima de outro na faixa principal: entra antes ou depois conforme o lado.</summary>
            void Arrange(Track m)
            {
                foreach (Clip c in ed.Selected.Where(m.Clips.Contains).OrderBy(c => c.Start).ToList()) { Clip o = Base.Find(c.Id); double mid = c.Start + c.Dur / 2; bool right = c.Start > o.Start; double lead = right ? c.End : c.Start; Clip hit = m.Clips.FirstOrDefault(x => !ed.Sel.Contains(x.Id) && lead > x.Start && lead < x.End); if (hit != null) { bool after = right ? lead > (hit.Start + hit.End) / 2 : lead > (hit.Start + hit.End) / 2; c.Start = after ? hit.End - 1e-4 : hit.Start - 1e-4; } else if (right && ed.P.Magnet) { Clip l = m.Clips.Where(x => !ed.Sel.Contains(x.Id) && x.End <= c.End).OrderByDescending(x => x.End).FirstOrDefault(); if (l != null && l.Start > o.Start) c.Start = l.End - 1e-4; } }
            }

            void Menu(Clip c)
            {
                ContextMenu m; if (c == null) m = U.Menu(U.Item("Colar", "Ctrl+V", ed.Paste), U.Item("Marcador na agulha", "M", ed.Marker), new Separator(), U.Item("Ímã na faixa principal", null, () => ed.Edit(delegate { ed.P.Magnet = !ed.P.Magnet; }), true, ed.P.Magnet), U.Item("Ver tudo", "Shift+Z", v.ZoomFit));
                else m = U.Menu(U.Item("Cortar na agulha", "S", ed.Split), U.Item("Tirar antes da agulha", "Q", () => ed.TrimTo(true)), U.Item("Tirar depois da agulha", "W", () => ed.TrimTo(false)), c.Kind == MediaKind.Video && !c.Frozen ? U.Item("Congelar o quadro", "F", ed.Freeze) : null, (c.Kind == MediaKind.Video || c.Kind == MediaKind.Audio) && !c.Frozen ? U.Item("Ao contrário", null, () => ed.Reverse(c, c.RevOf == null && ed.Turning(c) < 0), true, c.RevOf != null) : null, new Separator(), U.Item("Copiar", "Ctrl+C", ed.Copy), U.Item("Duplicar", "Ctrl+D", ed.Duplicate), c.Kind == MediaKind.Video && c.HasAudio ? U.Item(c.RevOf == null && Trilhas.Split(c.Path) ? "Separar jogo e voz" : "Separar o som", null, ed.Detach, !c.Mute) : null, c.Sounds ? U.Item(c.Mute ? "Ligar o som" : "Tirar o som", null, () => ed.Edit(delegate { foreach (Clip x in ed.Selected) x.Mute = !c.Mute; })) : null, new Separator(), U.Item("Apagar", "Del", () => ed.Delete(false)), U.Item("Apagar e fechar o buraco", "Shift+Del", () => ed.Delete(true))); m.PlacementTarget = this; m.IsOpen = true;
            }

            // ---- soltar mídia, texto, música, filtro ou efeito ----
            static string Kind(IDataObject o) { return o.GetDataPresent(DataFormats.FileDrop) ? "media" : o.GetDataPresent("klipa") ? ((string)o.GetData("klipa")).Split('|')[0] : ""; }
            protected override void OnDragOver(DragEventArgs e)
            {
                dropKind = Kind(e.Data); e.Effects = dropKind == "" ? DragDropEffects.None : DragDropEffects.Copy; e.Handled = true; if (dropKind == "") return; Point p = e.GetPosition(this); bool hit; dropT = Snap(v.T(Math.Max(HeadW, p.X)), new Clip[0], out hit); dropTrack = TrackAt(p.Y); dropping = true; if (dropKind == "filter" || dropKind == "effect" || dropKind == "cut") dropTrack = ed.P.Tracks.IndexOf(ed.P.Main); if (dropKind == "cut") { Clip s = ed.NearSeam(v.T(p.X)); if (s == null) { e.Effects = DragDropEffects.None; dropping = false; } else dropT = s.Start; } if (dropKind == "text" && dropTrack >= 0 && dropTrack < tops.Count && (ed.P.Tracks[dropTrack].Main || ed.P.Tracks[dropTrack].Audio)) dropTrack = -1; if ((dropKind == "music" || dropKind == "sfx") && !(dropTrack >= 0 && dropTrack < tops.Count && ed.P.Tracks[dropTrack].Audio)) dropTrack = tops.Count; InvalidateVisual();
            }
            protected override void OnDragLeave(DragEventArgs e) { dropping = false; InvalidateVisual(); }
            protected override void OnDrop(DragEventArgs e)
            {
                dropping = false; Point p = e.GetPosition(this); e.Handled = true; Track t = dropTrack >= 0 && dropTrack < ed.P.Tracks.Count ? ed.P.Tracks[dropTrack] : null; string k = Kind(e.Data); if (k == "media") { string[] f = (string[])e.Data.GetData(DataFormats.FileDrop); if (f == null) f = ((string)e.Data.GetData("klipa")).Split('|').Skip(1).ToArray(); double at = dropT; bool above = dropTrack < 0 && ed.P.All.Any(); ed.Fetch(f, l => ed.AddMedia(l, at, t, above)); }
                else if (k != "") { string[] a = ((string)e.Data.GetData("klipa")).Split('|'); Library.Drop(ed, a[0], a[1], dropT, null); } InvalidateVisual();
            }
            protected override void OnMouseLeave(MouseEventArgs e) { near = false; hot = -1; hotSeam = null; ToolTip = null; InvalidateVisual(); Cursor = Cursors.Arrow; }
        }
    }
}

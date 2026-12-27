// A Fita: os últimos minutos da tela correndo como filme. Arraste nela para pegar só o pedaço que interessa.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Klipa
{
    public sealed class Film : FrameworkElement
    {
        static readonly Brush black = Brushes.Black, cell = U.B("#1C1C1C"), dim = new SolidColorBrush(Color.FromArgb(178, 0, 0, 0)), white = Brushes.White, glow = Dobra.G(1, 0, 0, 0, 0, "#8CFFFFFF", .3, "#30FFFFFF", 1, "#00FFFFFF"); readonly Dictionary<double, BitmapSource> pics = new Dictionary<double, BitmapSource>(); string dir = ""; double[] times = new double[0], marks = new double[0]; bool rolling; double now, max = 300, have, a = -1, b = -1, hover = -1; int grab; double from;
        public event Action Picked; public bool Has { get { return b > a; } } public double A { get { return a; } } public double B { get { return b; } } public Point? Fake;
        static readonly Brush fundo = Dobra.B("#66000000"); const double Cell = 118, Gap = 2; static readonly Typeface face = new Typeface(Letra.Texto, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal); public Film() { Height = 72; Cursor = Cursors.IBeam; Focusable = true; System.Windows.Automation.AutomationProperties.SetName(this, "Fita dos últimos minutos"); }
        public void Feed(RecState s)
        {
            rolling = s.Running && !s.Hidden && !s.Frozen; max = Math.Max(5, s.Max); have = s.Have; now = s.Now; if (s.Dir != dir) { dir = s.Dir; pics.Clear(); a = b = -1; } times = s.Frames; marks = s.Marks ?? marks; HashSet<double> alive = new HashSet<double>(times); foreach (double t in pics.Keys.Where(x => !alive.Contains(x)).ToList()) pics.Remove(t);
            int n = 0; foreach (double t in times.Reverse()) if (!pics.ContainsKey(t)) { try { BitmapImage i = new BitmapImage(); i.BeginInit(); i.CacheOption = BitmapCacheOption.OnLoad; i.CreateOptions = BitmapCreateOptions.IgnoreImageCache; i.UriSource = new Uri(Recorder.FrameFile(dir, t)); i.EndInit(); i.Freeze(); pics[t] = i; } catch (Exception e) { if (!(e is IOException || e is NotSupportedException)) throw; } if (++n > 9) break; }
            if (Has) { double old = now - have; if (b <= old + 0.5) { Clear(); } else if (a < old) a = old; } InvalidateVisual();
        }
        public void Clear() { bool h = Has; a = b = -1; InvalidateVisual(); if (h && Picked != null) Picked(); }
        public void Pick(double x, double y) { a = Math.Max(now - have, Math.Min(x, y)); b = Math.Min(now, Math.Max(x, y)); InvalidateVisual(); if (Picked != null) Picked(); }
        double X(double t) { return ActualWidth - (now - t) / max * ActualWidth; } double T(double x) { return now - (ActualWidth - x) / Math.Max(1, ActualWidth) * max; }
        BitmapSource Near(double t, double reach) { double best = reach; BitmapSource r = null; foreach (KeyValuePair<double, BitmapSource> p in pics) { double d = Math.Abs(p.Key - t); if (d < best) { best = d; r = p.Value; } } return r; }
        protected override Size MeasureOverride(Size s) { return new Size(double.IsInfinity(s.Width) ? 600 : s.Width, Height); }
        protected override void OnRender(DrawingContext d)
        {
            double w = ActualWidth, h = ActualHeight; if (w < 20 || have <= 0) return; d.PushClip(new RectangleGeometry(new Rect(0, 0, w, h), 18, 18)); d.DrawRectangle(fundo, null, new Rect(0, 0, w, h)); double dt = Cell * max / w, x0 = X(now - have);
            // cada quadradinho é um trecho fixo do tempo, por isso a fita anda
            for (long k = (long)Math.Floor((now - max) / dt); k <= (long)Math.Floor(now / dt); k++)
            {
                double x = X(k * dt), l = Math.Max(x, x0), r = Math.Min(x + Cell - Gap, w); if (r <= l) continue; d.PushClip(new RectangleGeometry(new Rect(l, 0, r - l, h))); BitmapSource p = Near((k + 0.5) * dt, dt * 0.75 + max / 100 + 1); if (p != null) { double q = Math.Max((Cell - Gap) / p.Width, h / p.Height), pw = p.Width * q, ph = p.Height * q; d.DrawImage(p, new Rect(x + (Cell - Gap - pw) / 2, (h - ph) / 2, pw, ph)); } else d.DrawRectangle(cell, null, new Rect(x, 0, Cell - Gap, h)); d.Pop();
            }
            foreach (double t in marks) if (t >= now - have) Bandeira.Draw(d, X(t), 0, h, Math.Abs(X(t) - hover) < 9);
            // o agora: uma linha com a luz do tempo que acabou de passar
            if (rolling) { double g = Math.Min(90, w - x0); d.DrawRectangle(glow, null, new Rect(w - g, 0, g, h)); }
            if (Has)
            {
                double l = Math.Max(0, X(a)), r = Math.Min(w, X(b)); d.DrawRectangle(dim, null, new Rect(0, 0, l, h)); d.DrawRectangle(dim, null, new Rect(r, 0, Math.Max(0, w - r), h)); d.DrawRectangle(null, new Pen(white, 3), new Rect(l + 1.5, 1.5, Math.Max(1, r - l - 3), h - 3));
                foreach (double x in new[] { l + 5, r - 5 }) { d.DrawRectangle(white, null, new Rect(x - 5, 0, 10, h)); d.DrawRectangle(black, null, new Rect(x - 1, h / 2 - 11, 2, 22)); }
            }
            d.Pop(); if (rolling) d.DrawRoundedRectangle(white, null, new Rect(w - 3, -4, 3, h + 8), 1.5, 1.5); if (hover < 0 || grab != 0 || T(hover) < now - have) return; BitmapSource big = Near(T(hover), dt); double bw = 224, bh = 126, bx = Math.Max(10, Math.Min(w - bw - 10, hover - bw / 2)); if (big != null) { d.DrawRectangle(white, null, new Rect(bx - 2, -bh - 14, bw + 4, bh + 4)); d.DrawImage(big, new Rect(bx, -bh - 12, bw, bh)); }
            string s = "há " + U.Short(now - T(hover)); FormattedText f = new FormattedText(s, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, face, 14, white, null, TextFormattingMode.Ideal, 1); double fx = Math.Max(4, Math.Min(w - f.Width - 14, hover - f.Width / 2 - 7)); d.DrawRectangle(white, null, new Rect(hover - 1, 0, 2, h)); d.DrawRoundedRectangle(black, null, new Rect(fx, h / 2 - 13, f.Width + 14, 26), 13, 13); d.DrawText(f, new Point(fx + 7, h / 2 - f.Height / 2));
        }
        /// <summary>Quanto pegar em volta de um momento: a tecla vem sempre depois da jogada.</summary>
        public const double Antes = 20, Depois = 5;
        Point P(MouseEventArgs e) { return Fake ?? e.GetPosition(this); }
        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            if (have <= 0) return; Focus(); double x = P(e).X; if (e.ClickCount == 2) { Clear(); return; } if (!(Has && (Math.Abs(x - X(a)) < 13 || Math.Abs(x - X(b)) < 13))) foreach (double t in marks) if (t >= now - have && Math.Abs(X(t) - x) < 9) { Pick(t - Antes, t + Depois); e.Handled = true; return; } if (Has && Math.Abs(x - X(a)) < 13) grab = 1; else if (Has && Math.Abs(x - X(b)) < 13) grab = 2; else { grab = 3; from = Clamp(T(x)); } CaptureMouse(); e.Handled = true;
        }
        double Clamp(double t) { return Math.Max(now - have, Math.Min(now, t)); }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            double x = P(e).X; hover = x; Cursor = Has && (Math.Abs(x - X(a)) < 13 || Math.Abs(x - X(b)) < 13) ? Cursors.SizeWE : grab == 0 && marks.Any(q => q >= now - have && Math.Abs(X(q) - x) < 9) ? Cursors.Hand : Cursors.IBeam; double t = Clamp(T(x)); if (grab == 1) Pick(Math.Min(t, b - 1), b); else if (grab == 2) Pick(a, Math.Max(t, a + 1)); else if (grab == 3 && Math.Abs(X(from) - x) > 6) Pick(from, t); InvalidateVisual();
        }
        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { if (grab == 3 && Has && b - a < 1) Pick(a, a + 1); else if (grab == 3 && Math.Abs(X(from) - P(e).X) <= 6) Clear(); grab = 0; ReleaseMouseCapture(); InvalidateVisual(); }
        protected override void OnMouseLeave(MouseEventArgs e) { hover = -1; InvalidateVisual(); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            // pelo teclado: setas movem o começo, Shift+setas movem o fim
            if (have <= 0 || e.Key != Key.Left && e.Key != Key.Right && e.Key != Key.Escape) return; if (e.Key == Key.Escape) { if (!Has) return; Clear(); e.Handled = true; return; } if (!Has) Pick(Math.Max(now - have, now - 30), now); double s = e.Key == Key.Left ? -1 : 1; if ((Keyboard.Modifiers & ModifierKeys.Shift) != 0) Pick(a, Math.Max(a + 1, b + s)); else Pick(Math.Min(b - 1, a + s), b); e.Handled = true;
        }
    }
}

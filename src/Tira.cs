// A tira do projeto inteiro, com um pedaço escolhido, e a janela que corta os silêncios.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Klipa
{
    /// <summary>O projeto inteiro numa tira. As duas alças escolhem de onde até onde, e grudam de leve nos cortes.</summary>
    public sealed class Tira : FrameworkElement
    {
        readonly Editor ed; public double A, B; public event Action Moved; int grab = -1; double off; internal static Point? Fake; const double Pad = 9;
        public Tira(Editor e, double a, double b)
        {
            ed = e; A = a; B = b; Height = 66; ClipToBounds = true; Action again = delegate { Dispatcher.BeginInvoke(new Action(InvalidateVisual), DispatcherPriority.Background); }; Loaded += delegate { Previews.Changed += again; }; Unloaded += delegate { Previews.Changed -= again; }; System.Windows.Automation.AutomationProperties.SetName(this, "Trecho");
        }
        double D { get { return Math.Max(.1, ed.P.Duration); } } double W { get { return Math.Max(1, ActualWidth - Pad * 2); } } internal double X(double t) { return Pad + t / D * W; } double T(double x) { return Math.Max(0, Math.Min(D, (x - Pad) / W * D)); }
        protected override void OnRender(DrawingContext d)
        {
            double h = ActualHeight; Rect all = new Rect(Pad, 3, W, h - 6); d.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, ActualWidth, h)); d.PushClip(new RectangleGeometry(all, 6, 6)); d.DrawRectangle(U.R("Raise"), null, all);
            foreach (Clip c in ed.P.Main.Clips)
            {
                Rect r = new Rect(X(c.Start), all.Y, Math.Max(1, X(c.End) - X(c.Start) - 1), all.Height); if (!c.Pic || !c.HasFile) continue; Previews.Strip s = Previews.GetStrip(c.Path, c.Kind, Math.Max(.1, c.SrcDur > 0 ? c.SrcDur : 1)); BitmapSource any = s.Img.FirstOrDefault(q => q != null); if (any == null) { d.DrawRectangle(U.R("ClipV"), null, r); continue; } double iw = Math.Max(20, r.Height * any.PixelWidth / any.PixelHeight); d.PushClip(new RectangleGeometry(r));
                for (double x = r.X; x < r.Right; x += iw) { double t = c.Kind == MediaKind.Image ? 0 : c.SrcTime(c.Start + Math.Min(c.Dur, (x + iw / 2 - r.X) / W * D)); d.DrawImage(s.Img[Math.Max(0, Math.Min(s.Img.Length - 1, (int)(t / s.Step)))] ?? any, new Rect(x, r.Y, iw + .5, r.Height)); } d.Pop();
            }
            Brush veil = new SolidColorBrush(U.Dark ? Color.FromArgb(185, 8, 9, 11) : Color.FromArgb(190, 240, 242, 246)); d.DrawRectangle(veil, null, new Rect(all.X, 0, Math.Max(0, X(A) - all.X), h)); d.DrawRectangle(veil, null, new Rect(X(B), 0, Math.Max(0, all.Right - X(B)), h)); d.Pop();
            Brush ink = U.R("Text"), dark = U.R("Panel"); double a = X(A), b = X(B); d.DrawRoundedRectangle(null, new Pen(ink, 2.5), new Rect(a, 2, Math.Max(1, b - a), h - 4), 5, 5); foreach (double x in new[] { a - 5, b - 4 }) { d.DrawRoundedRectangle(ink, null, new Rect(x, 0, 9, h), 4, 4); d.DrawRectangle(dark, null, new Rect(x + 3.5, h / 2 - 8, 2, 16)); }
        }
        Point At(MouseEventArgs e) { return Fake ?? e.GetPosition(this); }
        int Near(double x) { double a = Math.Abs(x - X(A)), b = Math.Abs(x - X(B)); return Math.Min(a, b) < 12 ? (a < b || a == b && x < X(A) ? 0 : 1) : x > X(A) && x < X(B) ? 2 : -1; }
        double Grude(double t) { double best = t, near = 6.0 / W * D; foreach (double c in ed.P.Main.Clips.SelectMany(k => new[] { k.Start, k.End }).Concat(ed.P.Markers).Concat(new[] { 0, D })) if (Math.Abs(c - t) < near) { near = Math.Abs(c - t); best = c; } return best == t ? ed.Snapped(t) : best; }
        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { double x = At(e).X; grab = Near(x); if (grab < 0) { grab = x < X(A) ? 0 : 1; Go(x); } off = T(x) - A; if (Fake == null) CaptureMouse(); e.Handled = true; }
        protected override void OnMouseMove(MouseEventArgs e) { double x = At(e).X; if (grab < 0) { int n = Near(x); Cursor = n == 2 ? (B - A < D - .05 ? Cursors.Hand : Cursors.Arrow) : n >= 0 ? Cursors.SizeWE : Cursors.Hand; return; } Go(x); }
        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { grab = -1; if (IsMouseCaptured) ReleaseMouseCapture(); }
        void Go(double x) { double t = T(x), least = Math.Min(D, .2); if (grab == 0) A = Math.Max(0, Math.Min(B - least, Grude(t))); else if (grab == 1) B = Math.Min(D, Math.Max(A + least, Grude(t))); else { double l = B - A; A = Math.Max(0, Math.Min(D - l, t - off)); B = A + l; } InvalidateVisual(); if (Moved != null) Moved(); }
    }

    /// <summary>Mostra as pausas de um clipe antes de tirar. O desenho é o som dele: aceso o que fica, apagado o que sai.</summary>
    public sealed class SilencioSheet : StackPanel, IRodape
    {
        readonly MainWindow win; readonly Editor ed; readonly string id; readonly Clip ear; float[] nivel; bool[] fala; bool byTalk = true; double min = .6, folga = .12, sense = .4; List<double[]> cut = new List<double[]>(); volatile bool gone; double part; string bad;
        readonly Onda onda; readonly TextBlock say = U.T("", 22, "Text"), less = U.T("", 14, "Mut"); readonly Button go; readonly StackPanel knobs = new StackPanel(); readonly Klipa.Faixa bar = new Klipa.Faixa(6) { Margin = new Thickness(0, 10, 0, 0) };
        public FrameworkElement Rodape { get; private set; } public bool Ready { get { return byTalk ? fala != null : nivel != null; } } public List<double[]> Found { get { return cut; } }
        public SilencioSheet(MainWindow w, Clip c)
        {
            win = w; ed = w.Ed; Settings z = w.S; byTalk = z.SilFala; min = Math.Max(.2, Math.Min(3, z.SilMin)); folga = Math.Max(0, Math.Min(.5, z.SilFolga)); sense = Math.Max(0, Math.Min(1, z.SilSom)); id = c.Id; ear = Falado.Ouvir(ed.P, c); Margin = new Thickness(28, 22, 28, 0); Titulo head = new Titulo("Cortar silêncios", 42); Children.Add(head); onda = new Onda(this) { Height = 96, Margin = new Thickness(0, 18, 0, 0) }; Children.Add(onda); Children.Add(bar); say.FontWeight = FontWeights.Bold; say.Margin = new Thickness(0, 14, 0, 0); Children.Add(say); Children.Add(less);
            FrameworkElement seg = U.Segment(new[] { "Quando ninguém fala", "Quando não há som" }, byTalk ? 0 : 1, i => { z.SilFala = byTalk = i == 0; Knobs(); Calc(); }); seg.Margin = new Thickness(0, 18, 0, 10); Children.Add(seg); Children.Add(knobs); Knobs(); go = U.Btn("Cortar", Go, "Pill"); System.Windows.Automation.AutomationProperties.SetName(go, "Cortar silêncios agora"); StackPanel r = U.H(8, U.Btn("Cancelar", win.CloseSheet, "Quiet"), go); r.HorizontalAlignment = HorizontalAlignment.Right; r.Margin = new Thickness(28, 14, 28, 24); Rodape = r; Calc(); Thread t = new Thread(Listen) { IsBackground = true, Priority = ThreadPriority.BelowNormal }; t.Start();
        }
        public void Closed() { gone = true; }
        void Knobs()
        {
            knobs.Children.Clear(); if (!byTalk) knobs.Children.Add(new SliderRow("Sensibilidade", 0, 1, sense, .4, 100, "0", v => { win.S.SilSom = sense = v; Calc(); })); knobs.Children.Add(new SliderRow("Pausa mínima", .2, 3, min, .6, 1, "0.0", v => { win.S.SilMin = min = v; Calc(); })); knobs.Children.Add(new SliderRow("Folga", 0, .5, folga, .12, 1, "0.00", v => { win.S.SilFolga = folga = v; Calc(); }));
        }
        void Tell(Action a) { Dispatcher.BeginInvoke(new Action(delegate { if (!gone) { a(); Calc(); } })); }
        void Listen()
        {
            Com.InitThread(); if (ear == null) return; try
            {
                float[] n = Falado.Niveis(ear, v => !gone); if (n == null) return; Tell(() => nivel = n); Project p = Project.New(); Clip c = ear.Clone(true); c.Voz = 1; p.Main.Clips.Add(c); double told = -1; if (!VozFila.Finish(p, v => { if (v - told > .01) { told = v; Tell(() => part = v); } return !gone; })) return; VozFeita f = VozFeita.Of(c.Path, c.Sound); if (f == null || f.Error != null) { string why = f == null ? "O arquivo não foi encontrado." : f.Error; Tell(() => bad = why); return; } bool[] b = Falado.Falas(c); Tell(() => fala = b);
            }
            catch (Exception e) { Log.Write("procurar silêncios", e); Tell(() => bad = e.Message); }
        }
        void Calc()
        {
            if (go == null) return; cut = new List<double[]>(); bool wait = false; if (ear == null) { say.Text = "Este clipe não tem som"; less.Text = ""; } else if (bad != null && (byTalk || nivel == null)) { say.Text = "Não deu para ouvir este clipe"; less.Text = bad; } else if (!Ready) { wait = true; say.Text = "Ouvindo"; less.Text = byTalk ? (int)(part * 100) + "%" : ""; }
            else { cut = Falado.Pausas(byTalk ? fala : Falado.Sons(nivel, sense), ear.Dur, min, folga, ed.P.Fps); double s = cut.Sum(x => x[1] - x[0]); say.Text = cut.Count == 0 ? "Nenhuma pausa" : cut.Count + (cut.Count == 1 ? " pausa" : " pausas"); less.Text = cut.Count == 0 ? "" : s.ToString("0.0") + " s a menos. O clipe fica com " + U.Short(ear.Dur - s) + "."; }
            bar.Value = part; bar.Visibility = wait && byTalk ? Visibility.Visible : Visibility.Hidden; go.IsEnabled = cut.Count > 0; onda.InvalidateVisual();
        }
        void Go() { List<double[]> l = cut; win.CloseSheet(); if (l.Count == 0) return; ed.Edit(delegate { Clip c = ed.P.Find(id); if (c != null) Falado.Tirar(ed.P, c, l); }); ed.Say(l.Count == 1 ? "1 pausa cortada." : l.Count + " pausas cortadas.", false); }

        sealed class Onda : FrameworkElement
        {
            readonly SilencioSheet v; public Onda(SilencioSheet s) { v = s; }
            protected override void OnRender(DrawingContext d)
            {
                double w = ActualWidth, h = ActualHeight; d.DrawRoundedRectangle(U.R("Raise"), null, new Rect(0, 0, w, h), 10, 10); float[] n = v.nivel; if (n == null || w < 20) return; d.PushClip(new RectangleGeometry(new Rect(0, 0, w, h), 10, 10)); double dur = v.ear.Dur; float top = Math.Max(.02f, n.Max()); Brush on = U.R("Text"), off = U.R("Track"); Brush hole = U.R("Panel"); foreach (double[] c in v.cut) d.DrawRectangle(hole, null, new Rect(c[0] / dur * w, 0, Math.Max(1, (c[1] - c[0]) / dur * w), h));
                int k = 0; for (double x = 6; x < w - 6; x += 4) { int a = (int)(x / w * n.Length), b = Math.Max(a + 1, (int)((x + 4) / w * n.Length)); float m = 0; for (int i = a; i < b && i < n.Length; i++) if (n[i] > m) m = n[i]; double t = (x + 1) / w * dur; while (k < v.cut.Count && v.cut[k][1] < t) k++; bool cut = k < v.cut.Count && t >= v.cut[k][0]; double q = Math.Max(1.5, Math.Sqrt(m / top) * (h / 2 - 9)); d.DrawRoundedRectangle(cut ? off : on, null, new Rect(x, h / 2 - q, 2.4, q * 2), 1.2, 1.2); } d.Pop();
            }
        }
    }
}

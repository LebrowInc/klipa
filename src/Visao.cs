// O painel das faixas, aberto pelo botão ao lado do microfone. Cada visualização é uma linha do tempo em miniatura, com as cores de verdade.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace Klipa
{
    /// <summary>A miniatura de uma visualização: as mesmas faixas, na altura que cada uma ganha.</summary>
    public sealed class MiniFaixas : FrameworkElement
    {
        // cor, altura e os pedaços ocupados, em fração da largura
        sealed class Row { public string Ink; public double H; public double[] At; public Row(string ink, double h, params double[] at) { Ink = ink; H = h; At = at; } }
        static readonly Row[][] rows = {
            new[] { new Row("ClipT", 7, .10, .46), new Row("ClipE", 7, .52, .84), new Row("ClipV", 30, 0, .38, .39, .72, .73, 1), new Row("ClipA", 11, 0, .88) },
            new[] { new Row("ClipT", 14, .10, .46), new Row("ClipE", 14, .52, .84), new Row("ClipV", 14, 0, .38, .39, .72, .73, 1), new Row("ClipA", 14, 0, .88) },
            new[] { new Row("ClipT", 6, .10, .46), new Row("ClipE", 6, .52, .84), new Row("ClipF", 6, .28, .66), new Row("ClipV", 6, 0, .38, .39, .72, .73, 1), new Row("ClipS", 6, .16, .57), new Row("ClipA", 6, 0, .88) } };
        /// <summary>Os vídeos da miniatura: três cenas nas cores da arte do Klipa, para não serem só um cinza.</summary>
        static readonly Brush[] shots = { Shot("#E8823A", "#4A1408"), Shot("#8FA9B8", "#24464E"), Shot("#C9C4BC", "#3A3836") };
        static Brush Shot(string a, string b) { LinearGradientBrush g = new LinearGradientBrush((Color)ColorConverter.ConvertFromString(a), (Color)ColorConverter.ConvertFromString(b), 20); g.Freeze(); return g; }
        readonly int mode; public MiniFaixas(int m) { mode = m; }
        protected override void OnRender(DrawingContext d)
        {
            const double pad = 9, gap = 2.5; double w = ActualWidth - pad * 2, h = ActualHeight; Row[] rs = rows[mode]; d.DrawRectangle(U.R("Panel"), null, new Rect(0, 0, ActualWidth, h)); double y = (h - rs.Sum(r => r.H) - gap * (rs.Length - 1)) / 2;
            foreach (Row r in rs)
            {
                d.DrawRoundedRectangle(U.R("L" + r.Ink), null, new Rect(pad, y, w, r.H), 1.5, 1.5);
                for (int i = 0; i < r.At.Length; i += 2)
                {
                    Rect c = new Rect(pad + r.At[i] * w, y, (r.At[i + 1] - r.At[i]) * w, r.H); d.DrawRoundedRectangle(r.Ink == "ClipV" ? shots[i / 2] : U.R(r.Ink), null, c, 1.5, 1.5);
                    if (r.Ink == "ClipA" && r.H > 8) for (double x = c.X + 3; x < c.Right - 2; x += 3) { double a = r.H * (.18 + .5 * Math.Abs(Math.Sin(x * .9) * Math.Cos(x * .23))); d.DrawRectangle(U.R("IClipA"), null, new Rect(x, y + (r.H - a) / 2, 1, a)); }
                }
                y += r.H + gap;
            }
            double n = Math.Round(pad + w * .58) + .5; Brush ink = U.R("Text"); d.DrawRectangle(ink, null, new Rect(n - .75, 5, 1.5, h - 8)); d.DrawEllipse(ink, null, new Point(n, 6), 3, 3);
        }
    }

    public sealed class PainelFaixas : Border
    {
        readonly Editor ed; readonly TimelineView line; readonly StackPanel cards = U.H(0);
        public PainelFaixas(Editor e, TimelineView l)
        {
            ed = e; line = l; CornerRadius = new CornerRadius(14); BorderThickness = new Thickness(1); Padding = new Thickness(16, 14, 16, 10); SetResourceReference(BackgroundProperty, "Pop"); SetResourceReference(BorderBrushProperty, "Line"); SetResourceReference(TextElement.FontFamilyProperty, "Body"); SetResourceReference(TextElement.ForegroundProperty, "Text"); TextElement.SetFontWeight(this, FontWeights.SemiBold); UseLayoutRounding = true;
            TextBlock head = U.Head("Visualização"); head.Margin = new Thickness(0, 0, 0, 9); cards.Margin = new Thickness(-4, 0, -8, 0); KeyboardNavigation.SetDirectionalNavigation(cards, KeyboardNavigationMode.Cycle); Border thin = new Border { Height = 1, Margin = new Thickness(0, 4, 0, 7) }; thin.SetResourceReference(BackgroundProperty, "Line");
            CheckBox stick = U.Toggle("Encaixe automático", line.Stick, v => line.Stick = v), magnet = U.Toggle("Faixa principal magnética", ed.P.Magnet, v => ed.Edit(delegate { ed.P.Magnet = v; })); stick.ToolTip = "Tecla N"; magnet.ToolTip = "Fecha os espaços entre os clipes"; stick.Height = magnet.Height = 32; Child = U.V(head, cards, thin, stick, magnet); Cards(false);
        }
        void Cards(bool focus)
        {
            cards.Children.Clear(); for (int i = 0; i < TimelineView.RowNames.Length; i++) { int k = i; Button b = Tiles.Make(new MiniFaixas(k), TimelineView.RowNames[k], 128, 78, line.Rows == k, () => { if (line.Rows == k) return; line.Rows = k; Cards(true); }, null); b.ToolTip = null; AutomationProperties.SetItemStatus(b, line.Rows == k ? "Em uso" : ""); cards.Children.Add(b); if (focus && line.Rows == k) b.Focus(); }
        }
        /// <summary>Abre para cima, para a pessoa ver a linha do tempo mudar enquanto escolhe.</summary>
        public static Popup Over(Button from, Editor e, TimelineView l)
        {
            PainelFaixas p = new PainelFaixas(e, l); Popup o = new Popup { Child = p, PlacementTarget = from, Placement = PlacementMode.Top, HorizontalOffset = -10, VerticalOffset = -8, StaysOpen = false, AllowsTransparency = true, PopupAnimation = PopupAnimation.Fade };
            p.PreviewKeyDown += (s, k) => { if (k.Key == Key.Escape) { o.IsOpen = false; k.Handled = true; } }; o.Opened += delegate { Button b = p.cards.Children.OfType<Button>().ElementAtOrDefault(l.Rows); if (b != null) b.Focus(); }; o.IsOpen = true; return o;
        }
    }
}

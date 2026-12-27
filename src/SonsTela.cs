// A tela dos efeitos sonoros: os tipos, os sons de cada tipo e a busca. Cada som aparece com a própria onda, que clareia enquanto toca.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Klipa
{
    /// <summary>A forma de um som, em barras. A parte já tocada fica clara.</summary>
    public sealed class Onda : FrameworkElement
    {
        static readonly FrameworkPropertyMetadata Draw = new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender);
        public static readonly DependencyProperty DimProperty = DependencyProperty.Register("Dim", typeof(Brush), typeof(Onda), Draw), LitProperty = DependencyProperty.Register("Lit", typeof(Brush), typeof(Onda), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));
        readonly byte[] wave; double part; bool lit;
        public Onda(byte[] w) { wave = w ?? new byte[0]; SnapsToDevicePixels = true; SetResourceReference(DimProperty, "Mut"); SetResourceReference(LitProperty, "Text"); IsHitTestVisible = false; }
        /// <summary>De 0 a 1, quanto já tocou.</summary>
        public double Part { get { return part; } set { if (part == value || Math.Abs(part - value) * wave.Length < 0.2 && value != 0) return; part = value; InvalidateVisual(); } }
        /// <summary>Clara inteira: é o tipo debaixo do mouse.</summary>
        public bool Lit { get { return lit; } set { if (lit == value) return; lit = value; InvalidateVisual(); } }
        protected override void OnRender(DrawingContext d)
        {
            const int Step = 3, Bar = 2; int n = Math.Min(wave.Length, (int)((ActualWidth + 1) / Step)); if (n < 2) return; double h = ActualHeight, x0 = Math.Floor((ActualWidth + 1 - n * Step) / 2); Brush dim = (Brush)GetValue(DimProperty), on = (Brush)GetValue(LitProperty);
            for (int i = 0; i < n; i++) { int v = 0; for (int j = i * wave.Length / n; j <= ((i + 1) * wave.Length - 1) / n && j < wave.Length; j++) v = Math.Max(v, wave[j]); double k = Math.Max(Bar, Math.Round(v / 15.0 * h / 2) * 2); d.DrawRoundedRectangle(lit || (i + 0.5) / n < part ? on : dim, null, new Rect(x0 + i * Step, (h - k) / 2, Bar, k), 1, 1); }
        }
    }

    public sealed class SonsPane : DockPanel
    {
        const double Row = 220; static string type; static readonly Dictionary<string, double> at = new Dictionary<string, double>(); // o tipo aberto e onde a lista estava continuam lá na volta
        sealed class Line { public Button Play; public Onda Wave; public double Dur; }
        readonly Library lib; readonly Editor ed; readonly Border body = new Border(); readonly Dictionary<int, Line> lines = new Dictionary<int, Line>(); readonly DispatcherTimer tick = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(33) }; string find = ""; ScrollViewer view; string shown;

        public SonsPane(Library l, Editor e)
        {
            lib = l; ed = e; tick.Tick += delegate { Beat(); }; Unloaded += delegate { tick.Stop(); }; FrameworkElement s = Search(); SetDock(s, Dock.Top); Children.Add(s); Children.Add(body); Fill();
        }

        FrameworkElement Search()
        {
            TextBox t = new TextBox { Padding = new Thickness(30, 5, 30, 5), Height = 34, VerticalContentAlignment = VerticalAlignment.Center }; AutomationProperties.SetName(t, "Buscar som"); TextBlock g = U.Glyph("\uE721", 13), hint = U.T("Buscar", 13, "Mut"); g.SetResourceReference(TextBlock.ForegroundProperty, "Mut"); g.IsHitTestVisible = hint.IsHitTestVisible = false; g.Margin = new Thickness(11, 0, 0, 0); hint.Margin = new Thickness(33, 0, 0, 0); g.HorizontalAlignment = hint.HorizontalAlignment = HorizontalAlignment.Left; hint.VerticalAlignment = VerticalAlignment.Center;
            Button no = U.Icon("\uE711", "Limpar a busca", () => { t.Text = ""; t.Focus(); }); no.FontSize = 11; no.Width = 28; no.Height = 28; no.HorizontalAlignment = HorizontalAlignment.Right; no.Margin = new Thickness(0, 0, 3, 0); no.Visibility = Visibility.Collapsed;
            t.TextChanged += delegate { find = t.Text.Trim(); hint.Visibility = t.Text == "" ? Visibility.Visible : Visibility.Collapsed; no.Visibility = t.Text == "" ? Visibility.Collapsed : Visibility.Visible; Fill(); };
            Grid b = new Grid { Margin = new Thickness(0, 0, 0, 14) }; b.Children.Add(t); b.Children.Add(g); b.Children.Add(hint); b.Children.Add(no); return Library.Slim(b, Row);
        }

        void Fill()
        {
            if (view != null && shown != null) at[shown] = view.VerticalOffset; last = null; lines.Clear(); StackPanel s = new StackPanel(); string key = find != "" ? null : type ?? "";
            if (find != "") { List<int> hit = Sons.Find(find); if (hit.Count == 0) { TextBlock none = U.T("Nenhum som com esse nome", 13, "Mut"); none.Margin = new Thickness(2, 6, 0, 0); s.Children.Add(none); } else s.Children.Add(List(hit)); }
            else if (type == null) s.Children.Add(Types());
            else
            {
                TextBlock n = Letra.Larga(type, 18, "Text"), a = U.Glyph("\uE76B", 12); a.Margin = new Thickness(0, 2, 9, 0); StackPanel h = U.H(0, a, n); Button back = new Button { Content = h, Style = (Style)Application.Current.Resources["Bare"], HorizontalAlignment = HorizontalAlignment.Left, Padding = new Thickness(0), Margin = new Thickness(2, 0, 0, 10) }; AutomationProperties.SetName(back, "Todos os tipos"); back.Click += delegate { lib.StopSong(); type = null; Fill(); }; s.Children.Add(back); s.Children.Add(List(Sons.Of(type)));
            }
            view = (ScrollViewer)U.Scroll(s); body.Child = view; shown = key; double y; if (key != null && at.TryGetValue(key, out y) && y > 0) { ScrollViewer v = view; v.Loaded += delegate { v.ScrollToVerticalOffset(y); }; } Mark();
        }

        WrapPanel last;
        FrameworkElement Types()
        {
            WrapPanel w = new WrapPanel(); foreach (string t in Sons.Types)
            {
                string k = t; Onda o = new Onda(Sons.All[Sons.Face(t)].Wave) { Height = 26, Margin = new Thickness(11, 0, 11, 0), VerticalAlignment = VerticalAlignment.Center }; Border f = U.Box(o, "Raise", 7, new Thickness(0)); f.Height = 50; TextBlock n = U.T(t, 13, "Text"); n.Margin = new Thickness(2, 5, 0, 0); Button b = new Button { Content = U.V(f, n), Style = (Style)Application.Current.Resources["Bare"], HorizontalContentAlignment = HorizontalAlignment.Stretch, Width = 106, Margin = new Thickness(0, 0, 8, 12) };
                AutomationProperties.SetName(b, t); b.MouseEnter += delegate { o.Lit = true; }; b.MouseLeave += delegate { o.Lit = false; }; b.GotKeyboardFocus += delegate { o.Lit = true; }; b.LostKeyboardFocus += delegate { o.Lit = false; }; b.Click += delegate { type = k; at.Remove(k); Fill(); }; w.Children.Add(b);
            } return w;
        }

        /// <summary>As linhas à vista entram na hora; as outras guardam o lugar e se completam por trás, algumas de cada vez, para a tela não parar.</summary>
        FrameworkElement List(List<int> l)
        {
            WrapPanel w = new WrapPanel(); int next = 0; Action<int> some = n => { for (; n > 0 && next < l.Count; n--, next++) { FrameworkElement r = One(l[next]); r.Width = double.NaN; r.Margin = new Thickness(0); ((Border)w.Children[next]).Child = r; } };
            foreach (int i in l) w.Children.Add(new Border { Width = Row, Height = 52, Margin = new Thickness(0, 0, 12, 0) }); some(16);
            Action more = null; more = delegate { if (last != w || next >= l.Count) return; some(5); Mark(); Dispatcher.BeginInvoke(more, System.Windows.Threading.DispatcherPriority.Background); }; last = w; if (next < l.Count) Dispatcher.BeginInvoke(more, System.Windows.Threading.DispatcherPriority.Background);
             w.SizeChanged += (o, a) => { if (a.WidthChanged) foreach (FrameworkElement r in w.Children) r.Width = Math.Max(120, Math.Min(Row, a.NewSize.Width - 2)); }; return w; }

        FrameworkElement One(int k)
        {
            Efeito e = Sons.All[k]; Grid r = new Grid { Width = Row, Height = 52, Margin = new Thickness(0, 0, 12, 0), Background = Brushes.Transparent, Cursor = Cursors.Hand }; r.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); r.ColumnDefinitions.Add(new ColumnDefinition()); r.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            Button p = U.Icon("\uE768", "Ouvir", () => Hear(k)); AutomationProperties.SetName(p, "Ouvir " + e.Name); r.Children.Add(p); TextBlock n = U.T(e.Name, 13, "Text"), d = U.T(Long(e.Dur), 11, "Mut"); n.TextWrapping = TextWrapping.NoWrap; n.TextTrimming = TextTrimming.CharacterEllipsis; d.VerticalAlignment = VerticalAlignment.Center; d.Margin = new Thickness(7, 0, 0, 0);
            Onda o = new Onda(e.Wave) { Height = 16, VerticalAlignment = VerticalAlignment.Center }; Grid two = Library.Slim(o, 107); two.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); Grid.SetColumn(d, 1); two.Children.Add(d); two.Margin = new Thickness(0, 3, 0, 0); StackPanel t = U.V(n, two); t.VerticalAlignment = VerticalAlignment.Center; t.Margin = new Thickness(8, 0, 0, 0); Grid.SetColumn(t, 1); r.Children.Add(t);
            Button plus = U.Icon("\uE710", "Adicionar na agulha", () => { lib.StopSong(); Mark(); Library.Drop(ed, "sfx", k.ToString(), ed.Time, null); }); AutomationProperties.SetName(plus, "Adicionar " + e.Name); Grid.SetColumn(plus, 2); r.Children.Add(plus);
            Library.Drag(r, () => "sfx|" + k, null); Point at0 = new Point(-99, -99); r.MouseLeftButtonDown += (q, a) => at0 = a.GetPosition(r); r.MouseLeftButtonUp += (q, a) => { bool still = (a.GetPosition(r) - at0).Length < 6; at0 = new Point(-99, -99); if (still) Hear(k); }; lines[k] = new Line { Play = p, Wave = o, Dur = e.Dur }; return r;
        }
        static string Long(double s) { return s < 9.95 ? s.ToString("0.0") + " s" : Math.Round(s) + " s"; }

        void Hear(int k)
        {
            int id = k + Library.Fx0; bool same = lib.Playing == id; lib.StopSong(); if (same) { Mark(); return; } lib.Listen(id, () => { if (IsVisible) Mark(); }); Mark(); tick.Start();
        }
        /// <summary>Acerta os botões: só um som toca por vez.</summary>
        void Mark() { foreach (var l in lines) { bool on = lib.Playing == l.Key + Library.Fx0; l.Value.Play.Content = on ? "\uE769" : "\uE768"; l.Value.Play.ToolTip = on ? "Parar" : "Ouvir"; if (!on) l.Value.Wave.Part = 0; } }
        void Beat() { int k = lib.Playing - Library.Fx0; Line l; if (k < 0 || !IsVisible) { tick.Stop(); Mark(); return; } if (lines.TryGetValue(k, out l)) l.Wave.Part = Math.Min(1, lib.Heard / Math.Max(0.05, l.Dur)); }
    }
}

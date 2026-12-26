// Peças de interface: cores do tema, construtores curtos e controles próprios (linha com controle, roda de cor, medidor).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Microsoft.Win32;

namespace Klipa
{
    public static class U
    {
        public static Color Hex(string s) { return (Color)ColorConverter.ConvertFromString(s); }
        public static SolidColorBrush B(string s) { SolidColorBrush b = new SolidColorBrush(Hex(s)); b.Freeze(); return b; }
        public static Brush R(string k) { return (Brush)Application.Current.Resources[k]; }
        public static FontFamily Display { get { return (FontFamily)Application.Current.Resources["Display"]; } }
        public static FontFamily Icons { get { return (FontFamily)Application.Current.Resources["Icons"]; } }
        public static bool Dark = true; public static event Action ThemeChanged;

        static bool SystemDark() { try { object v = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1); return v is int && (int)v == 0; } catch (Exception) { return true; } }
        // Preto, branco e nada mais; só as camadas da linha do tempo têm cor, clara e com a mesma claridade, para se diferenciarem num olhar. O laranja é da marca e do tempo passando. O vermelho ("Rec") só aparece quando algo está gravando.
        public sealed class Palette { public string Name, Tint, Acc, AccLight, Cut, CutLight; public Palette(string n, string t, string a, string al, string c, string cl) { Name = n; Tint = t; Acc = a; AccLight = al; Cut = c; CutLight = cl; } }
        public static readonly Palette[] Palettes = {
            new Palette("Preto e prata", "", "#FFFFFF", "#000000", "#FFF4E6", "#000000"), new Palette("Grafite e champanhe", "#2A2824", "#D9C197", "#76590F", "#C79F5E", "#8A6420"), new Palette("Azul-noite", "#141A2C", "#A9BBF2", "#2F4AA0", "#8EA8F0", "#3B57B8"),
            new Palette("Vinho", "#28141A", "#E3B79B", "#7C2A40", "#D9956B", "#A34E22"), new Palette("Verde-garrafa", "#10201A", "#D6BC7E", "#1F5A45", "#C9A55C", "#80601A"), new Palette("Petróleo", "#102028", "#E9DCC6", "#1F4E5B", "#E58B6D", "#B04A2A") };
        public static bool IsHex(string s) { return s != null && System.Text.RegularExpressions.Regex.IsMatch(s, "^#[0-9A-Fa-f]{6}$"); }
        static double Lum(Color c) { Func<byte, double> f = b => { double v = b / 255.0; return v <= 0.03928 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4); }; return 0.2126 * f(c.R) + 0.7152 * f(c.G) + 0.0722 * f(c.B); }
        public static double Contrast(string a, string b) { double x = Lum(Hex(a)), y = Lum(Hex(b)); return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05); }
        static void Hsl(string c, out double h, out double s, out double l) { Color k = Hex(c); double r = k.R / 255.0, g = k.G / 255.0, b = k.B / 255.0, x = Math.Max(r, Math.Max(g, b)), n = Math.Min(r, Math.Min(g, b)), d = x - n; l = (x + n) / 2; s = d < 1e-6 ? 0 : d / (1 - Math.Abs(2 * l - 1)); h = d < 1e-6 ? 0 : x == r ? ((g - b) / d + 6) % 6 : x == g ? (b - r) / d + 2 : (r - g) / d + 4; }
        static string FromHsl(double h, double s, double l) { double c = (1 - Math.Abs(2 * l - 1)) * s, x = c * (1 - Math.Abs(h % 2 - 1)), m = l - c / 2, r = h < 1 || h >= 5 ? c : h < 2 || h >= 4 ? x : 0, g = h >= 1 && h < 3 ? c : h < 1 || (h >= 3 && h < 4) ? x : 0, b = h >= 3 && h < 5 ? c : (h >= 2 && h < 3) || h >= 5 ? x : 0; return "#" + ((int)Math.Round((r + m) * 255)).ToString("X2") + ((int)Math.Round((g + m) * 255)).ToString("X2") + ((int)Math.Round((b + m) * 255)).ToString("X2"); }
        /// <summary>Dá ao cinza neutro o tom escolhido, sem mudar a claridade: assim o texto continua legível com qualquer cor.</summary>
        static string Tone(string neutral, string tint) { if (!IsHex(tint)) return neutral; double h, s, l, h0, s0, l0; Hsl(tint, out h, out s, out l); Hsl(neutral, out h0, out s0, out l0); return FromHsl(h, Math.Min(s, Dark ? 0.4 : 0.3), l0); }
        /// <summary>Preto puro não pega tom nenhum: com uma cor de fundo escolhida, ele sobe um pouco.</summary>
        static string Lift(string c, string tint) { return Dark && IsHex(tint) && Hex(c).R < 20 ? "#161616" : c; }
        /// <summary>Clareia ou escurece a cor até ela se destacar do painel.</summary>
        static string Visible(string c, string on) { double h, s, l; Hsl(c, out h, out s, out l); for (int i = 0; i < 100 && Contrast(c, on) < 4.6; i++) { l = Math.Max(0, Math.Min(1, l + (Dark ? 0.01 : -0.01))); c = FromHsl(h, s, l); } return c; }
        static string Mix(string a, string b, double k) { Color x = Hex(a), y = Hex(b); Func<byte, byte, string> m = (p, q) => ((int)Math.Round(p + (q - p) * k)).ToString("X2"); return "#" + m(x.R, y.R) + m(x.G, y.G) + m(x.B, y.B); }
        public static void ApplyTheme(Settings s)
        {
            Dark = s.Theme == 0 || (s.Theme == 2 && SystemDark()); ResourceDictionary r = Application.Current.Resources; string[] n = { "Bg", "Panel", "Raise", "Hover", "SegOn", "Field", "Pop", "Line", "Track", "Knob", "Text", "Mut", "Stage", "Lane", "Err", "ClipV", "ClipT", "ClipE", "ClipF", "OnClip", "Wave", "ClipA", "ClipS" };
            string[] d = { "#000000", "#000000", "#1C1C1C", "#2C2C2C", "#3E3E3E", "#1C1C1C", "#161616", "#2A2A2A", "#3A3A3A", "#FFFFFF", "#FFFFFF", "#A6A6A6", "#000000", "#161616", "#FF9A91", "#2C2C2C", "#F7DDB0", "#F2B8C6", "#C7BBF2", "#000000", "#FFFFFF", "#A5DCC4", "#A9CFF2" };
            string[] l = { "#F6F6F6", "#F6F6F6", "#E6E6E6", "#D9D9D9", "#FFFFFF", "#E6E6E6", "#FFFFFF", "#D2D2D2", "#BDBDBD", "#FFFFFF", "#000000", "#505050", "#E9E9E9", "#E8E8E8", "#B3261E", "#C8C8C8", "#F3CF92", "#EFA9BA", "#B9ABEE", "#000000", "#1C1C1C", "#8FD1B5", "#96C3EE" };
            Palette p = Palettes[s.Palette >= 0 && s.Palette < Palettes.Length ? s.Palette : 0]; string tint = IsHex(s.MyTint) ? s.MyTint : p.Tint; for (int i = 0; i < n.Length; i++) { string c = Dark ? d[i] : l[i]; bool face = i < 9 || i == 12 || i == 13 || i == 15; if (face) c = Tone(Lift(c, tint), tint); r[n[i]] = B(c); }
            string panel = Tone(Lift(Dark ? d[1] : l[1], tint), tint), a = Visible(IsHex(s.MyAccent) ? s.MyAccent : Dark ? p.Acc : p.AccLight, panel); /* L: a faixa atrás dos clipes, um sopro da cor deles. I: a onda por cima da cor */ foreach (string q in new[] { "ClipT", "ClipE", "ClipF", "ClipA", "ClipS" }) { string c = ((SolidColorBrush)r[q]).Color.ToString().Remove(1, 2); r["L" + q] = B(Mix(panel, c, Dark ? 0.15 : 0.3)); r["I" + q] = B(Mix(c, "#000000", 0.72)); } r["LClipV"] = r["Lane"]; r["IClipV"] = r["Wave"]; r["Acc"] = B(a); r["AccText"] = B(Contrast(a, "#000000") > Contrast(a, "#FFFFFF") ? "#000000" : "#FFFFFF"); r["Cut"] = B(Visible(Dark ? p.Cut : p.CutLight, panel)); r["Brand"] = Dark ? Logo.Creme : Brushes.Black; r["Rec"] = B(Dark ? "#E5716A" : "#BC3B34"); r["Warn"] = B(Dark ? "#F2C14E" : "#8A5A00"); if (ThemeChanged != null) ThemeChanged();
        }
        public static void LoadStyles() { ResourceDictionary r = Application.Current.Resources; r["Body"] = Letra.Texto; r["Display"] = Letra.Titulo; using (System.IO.Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("Theme.xaml")) Application.Current.Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Load(s)); }

        public static T Res<T>(T e, DependencyProperty p, string key) where T : FrameworkElement { e.SetResourceReference(p, key); return e; }
        /// <summary>Os tamanhos pequenos sobem um ponto: letra de painel precisa de corpo.</summary>
        public static TextBlock T(string s, double size, string brush) { TextBlock t = new TextBlock { Text = s, FontSize = size < 14 ? size + 1 : size, TextWrapping = TextWrapping.Wrap }; return Res(t, TextBlock.ForegroundProperty, brush); }
        public static TextBlock Head(string s) { TextBlock t = T(s, 15.5, "Text"); t.FontWeight = FontWeights.Bold; t.Margin = new Thickness(0, 16, 0, 8); return t; }
        public static TextBlock Note(string s) { TextBlock t = T(s, 12, "Mut"); t.FontWeight = FontWeights.Normal; t.Margin = new Thickness(0, 2, 0, 8); t.LineHeight = 19; return t; }
        public static TextBlock Glyph(string g, double size) { TextBlock t = T(g, size, "Text"); t.FontFamily = Icons; t.VerticalAlignment = VerticalAlignment.Center; return t; }
        public static Button Btn(string s, Action a, string style = null) { Button b = new Button { Content = s }; if (style != null) b.Style = (Style)Application.Current.FindResource(style); if (a != null) b.Click += delegate { a(); }; return b; }
        public static Button Icon(string g, string tip, Action a) { Button b = Btn(g, a, "Icon"); b.ToolTip = tip; System.Windows.Automation.AutomationProperties.SetName(b, tip); return b; }
        public static Button IconText(string g, string s, Action a, string style = null) { Button b = Btn("", a, style); StackPanel p = H(8, null); TextBlock i = new TextBlock { Text = g, FontFamily = Icons, FontSize = 14, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) }; p.Children.Add(i); p.Children.Add(new TextBlock { Text = s, VerticalAlignment = VerticalAlignment.Center }); b.Content = p; System.Windows.Automation.AutomationProperties.SetName(b, s); return b; }
        public static StackPanel H(double gap, params UIElement[] c) { StackPanel p = new StackPanel { Orientation = Orientation.Horizontal }; if (c != null) for (int i = 0; i < c.Length; i++) { FrameworkElement f = c[i] as FrameworkElement; if (f != null && i > 0) f.Margin = new Thickness(f.Margin.Left + gap, f.Margin.Top, f.Margin.Right, f.Margin.Bottom); p.Children.Add(c[i]); } return p; }
        public static StackPanel V(params UIElement[] c) { StackPanel p = new StackPanel(); foreach (UIElement e in c) if (e != null) p.Children.Add(e); return p; }
        public static Border Box(UIElement c, string bg, double r, Thickness pad) { Border b = new Border { Child = c, CornerRadius = new CornerRadius(r), Padding = pad }; return Res(b, Border.BackgroundProperty, bg); }
        public static CheckBox Toggle(string s, bool on, Action<bool> a) { CheckBox c = new CheckBox { Content = new TextBlock { Text = s, TextWrapping = TextWrapping.Wrap }, IsChecked = on }; c.Click += delegate { a(c.IsChecked == true); }; System.Windows.Automation.AutomationProperties.SetName(c, s); return c; }
        public static ComboBox Combo(IEnumerable<object> items, int sel, Action<int> a) { ComboBox c = new ComboBox(); foreach (object o in items) c.Items.Add(o); c.SelectedIndex = sel; c.SelectionChanged += delegate { if (c.SelectedIndex >= 0) a(c.SelectedIndex); }; return c; }
        public static FrameworkElement Field(string label, FrameworkElement c) { Grid g = new Grid { Margin = new Thickness(0, 4, 0, 4) }; g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.25, GridUnitType.Star) }); TextBlock t = T(label, 13, "Text"); t.VerticalAlignment = VerticalAlignment.Center; t.Margin = new Thickness(0, 0, 10, 0); Grid.SetColumn(c, 1); g.Children.Add(t); g.Children.Add(c); System.Windows.Automation.AutomationProperties.SetName(c, label); return g; }
        /// <summary>Opções em botões que quebram a linha; nada de lista escondida.</summary>
        public static WrapPanel Chips(string[] items, int sel, Action<int> a, Func<int, bool> can = null)
        {
            WrapPanel w = new WrapPanel { Margin = new Thickness(0, 2, 0, 2) }; List<Button> all = new List<Button>(); Action<int> mark = k => { for (int i = 0; i < all.Count; i++) { all[i].SetResourceReference(Control.BackgroundProperty, i == k ? "Acc" : "Raise"); all[i].SetResourceReference(Control.ForegroundProperty, i == k ? "AccText" : "Text"); } };
            for (int i = 0; i < items.Length; i++) { int k = i; Button b = Btn(items[i], () => { mark(k); a(k); }); b.Margin = new Thickness(0, 0, 6, 6); b.Padding = new Thickness(13, 0, 13, 0); b.IsEnabled = can == null || can(i); all.Add(b); w.Children.Add(b); } mark(sel); return w;
        }
        /// <summary>Tecla desenhada como tecla.</summary>
        public static StackPanel Caps(string keys) { StackPanel p = H(5); foreach (string k in keys.Split('+')) { TextBlock t = T(k == "" ? "+" : k, 14.5, "Text"); t.FontWeight = FontWeights.Bold; t.HorizontalAlignment = HorizontalAlignment.Center; t.VerticalAlignment = VerticalAlignment.Center; Border b = Box(t, "Raise", 8, new Thickness(12, 7, 12, 8)); b.MinWidth = 40; if (p.Children.Count > 0) b.Margin = new Thickness(5, 0, 0, 0); p.Children.Add(b); } return p; }
        public static Border CardBox(UIElement c) { return new Border { Child = c, Margin = new Thickness(0, 0, 0, 24) }; }
        static int group;
        public static FrameworkElement Segment(string[] items, int sel, Action<int> a) { UniformGrid g = new UniformGrid { Rows = 1 }; string gn = "g" + group++; for (int i = 0; i < items.Length; i++) { int k = i; RadioButton r = new RadioButton { Content = items[i], IsChecked = i == sel, GroupName = gn, Style = (Style)Application.Current.FindResource("Seg") }; r.Click += delegate { a(k); }; g.Children.Add(r); } Border b = Box(g, "Field", 16, new Thickness(2)); return b; }
        /// <summary>Quem fez o Klipa, no alto dos créditos dos dois programas.</summary>
        public static FrameworkElement Autoria() { TextBlock t = T("Criado por", 15, "Mut"); Logo n = Logo.Assinatura(); n.Margin = new Thickness(0, 0, 0, 10); StackPanel p = V(t, n); p.Margin = new Thickness(0, 6, 0, 0); System.Windows.Automation.AutomationProperties.SetName(p, "Criado por " + Logo.Autor); return p; }
        public static Button Pagina(Action<string> fail) { Button b = Btn("Página do Klipa", () => { try { System.Diagnostics.Process.Start(Logo.Pagina); } catch (Exception e) { fail(e.Message); } }); b.ToolTip = Logo.Pagina; return b; }
        /// <summary>Abas escritas, sem caixa: a escolhida fica branca.</summary>
        public static FrameworkElement Tabs(string[] items, int sel, Action<int> a) { StackPanel g = H(0); string gn = "g" + group++; for (int i = 0; i < items.Length; i++) { int k = i; RadioButton r = new RadioButton { Content = items[i], IsChecked = i == sel, GroupName = gn, Style = (Style)Application.Current.FindResource("Tab"), Margin = new Thickness(0, 0, 18, 0) }; r.Click += delegate { a(k); }; g.Children.Add(r); } return g; }
        /// <summary>Texto que abre um menu.</summary>
        public static Button Drop(string s, string name, Func<ContextMenu> m) { Button b = null; b = Btn(s, () => { ContextMenu c = m(); c.PlacementTarget = b; c.Placement = PlacementMode.Bottom; c.IsOpen = true; }, "Quiet"); b.Padding = new Thickness(11, 0, 11, 0); b.ToolTip = name; System.Windows.Automation.AutomationProperties.SetName(b, name); return b; }
        /// <summary>Sobre imagem o fundo é sempre escuro: texto branco e botão branco, seja qual for o tema.</summary>
        public static void Night(FrameworkElement e) { ResourceDictionary r = e.Resources; r["Text"] = Brushes.White; r["Brand"] = Logo.Creme; r.Remove("Acc"); r.Remove("AccText"); Color a = ((SolidColorBrush)Application.Current.Resources["Acc"]).Color; if (a == Colors.White || a == Colors.Black) { r["Acc"] = Brushes.White; r["AccText"] = Brushes.Black; } r["Mut"] = B("#CCCCCC"); r["Hover"] = new SolidColorBrush(Color.FromArgb(44, 255, 255, 255)); r["Raise"] = new SolidColorBrush(Color.FromArgb(30, 255, 255, 255)); r["Track"] = new SolidColorBrush(Color.FromArgb(70, 255, 255, 255)); }
        /// <summary>Escolha das cores do programa, igual nos dois. "again" redesenha a página.</summary>
        public static UIElement ColorPage(Settings s, Action again)
        {
            UniformGrid g = new UniformGrid { Columns = 3 }; for (int i = 0; i < Palettes.Length; i++)
            {
                int k = i; Palette p = Palettes[i]; bool on = s.Palette == i && s.MyAccent == "" && s.MyTint == ""; Border a = new Border { Width = 34, Height = 16, CornerRadius = new CornerRadius(8), Background = B(p.Acc) }, c = new Border { Width = 3, Height = 26, Background = B(p.Cut), Margin = new Thickness(9, 0, 0, 0) }; StackPanel q = H(0, a, c); q.HorizontalAlignment = HorizontalAlignment.Center; q.VerticalAlignment = VerticalAlignment.Center; Border w = new Border { Height = 46, CornerRadius = new CornerRadius(7), Background = B(p.Tint == "" ? "#000000" : p.Tint), Child = q, BorderThickness = new Thickness(2) }; w.SetResourceReference(Border.BorderBrushProperty, on ? "Acc" : "Line");
                TextBlock t = T(p.Name, 12, on ? "Text" : "Mut"); t.Margin = new Thickness(1, 6, 0, 0); StackPanel v = V(w, t); v.Margin = new Thickness(0, 0, 8, 10); Button b = Btn("", () => { s.Palette = k; s.MyAccent = s.MyTint = ""; again(); }, "Tile"); b.Content = v; System.Windows.Automation.AutomationProperties.SetName(b, "Cores " + p.Name); g.Children.Add(b);
            }
            StackPanel o = V(g, Field("Sua cor de destaque", ColorBtn(((SolidColorBrush)R("Acc")).Color.ToString().Remove(1, 2), v => { s.MyAccent = v; again(); })), Field("Seu tom de fundo", ColorBtn(((SolidColorBrush)R("Panel")).Color.ToString().Remove(1, 2), v => { s.MyTint = v; again(); })));
            if (s.MyAccent != "" || s.MyTint != "" || s.Palette != 0) { Button b = Btn("Voltar ao preto e prata", () => { s.Palette = 0; s.MyAccent = s.MyTint = ""; again(); }); b.HorizontalAlignment = HorizontalAlignment.Left; b.Margin = new Thickness(0, 6, 0, 0); o.Children.Add(b); } return o;
        }
        public static Rectangle Line() { Rectangle r = new Rectangle { Height = 1, Margin = new Thickness(0, 14, 0, 0) }; return Res(r, Shape.FillProperty, "Line"); }
        public static ScrollViewer Scroll(UIElement c) { return new ScrollViewer { Content = c, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false }; }
        public static string Time(double t, double fps) { t = Math.Max(0, t); int f = (int)Math.Round(t * fps); int per = (int)Math.Round(fps); int s = f / per; return (s >= 3600 ? s / 3600 + ":" : "") + (s / 60 % 60).ToString("00") + ":" + (s % 60).ToString("00") + "." + (f % per).ToString("00"); }
        public static string Short(double t) { int s = (int)Math.Round(t); return (s >= 3600 ? s / 3600 + ":" + (s / 60 % 60).ToString("00") : (s / 60).ToString()) + ":" + (s % 60).ToString("00"); }
        /// <summary>Tamanho aproximado por extenso, para ninguém confundir MB com GB.</summary>
        public static string Megas(double b) { double m = b / 1e6; if (m < 1000) { double p = m < 100 ? 5 : 10; double r = Math.Max(1, Math.Round(m / p) * p); if (r < 1000) return r.ToString("0") + (r == 1 ? " mega" : " megas"); } string g = (Math.Max(1, m / 1000)).ToString("0.#"); return g + (g == "1" ? " giga" : " gigas"); }
        public static string Bytes(double b) { return b > 1e9 ? (b / 1e9).ToString("0.0") + " GB" : b > 1e6 ? (b / 1e6).ToString("0") + " MB" : Math.Max(1, b / 1e3).ToString("0") + " KB"; }
        public static ContextMenu Menu(params object[] items) { ContextMenu m = new ContextMenu(); foreach (object o in items) if (o != null) m.Items.Add(o); return m; }
        public static MenuItem Item(string s, string key, Action a, bool enabled = true, bool check = false) { MenuItem m = new MenuItem { Header = s, InputGestureText = key ?? "", IsEnabled = enabled, IsChecked = check }; m.Click += delegate { a(); }; return m; }
        public static T Find<T>(DependencyObject o) where T : DependencyObject { while (o != null && !(o is T)) o = o is Visual ? VisualTreeHelper.GetParent(o) : LogicalTreeHelper.GetParent(o); return o as T; }
        public static BitmapSource Bitmap(byte[] b, int w, int h) { BitmapSource s = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgr32, null, b, w * 4); s.Freeze(); return s; }
        public static string PickColor(string now) { using (System.Windows.Forms.ColorDialog d = new System.Windows.Forms.ColorDialog { FullOpen = true, AnyColor = true }) { Color c = Hex(now); d.Color = System.Drawing.Color.FromArgb(c.R, c.G, c.B); return d.ShowDialog() == System.Windows.Forms.DialogResult.OK ? "#" + d.Color.R.ToString("X2") + d.Color.G.ToString("X2") + d.Color.B.ToString("X2") : null; } }
        public static Button ColorBtn(string now, Action<string> a) { Button b = new Button { Width = 44, Height = 26, Padding = new Thickness(3), ToolTip = "Escolher cor", HorizontalAlignment = HorizontalAlignment.Right, HorizontalContentAlignment = HorizontalAlignment.Stretch }; Border f = new Border { CornerRadius = new CornerRadius(4), Height = 20, Background = B(now) }; b.Content = f; string cur = now; b.Click += delegate { string s = PickColor(cur); if (s != null) { cur = s; f.Background = B(s); a(s); } }; return b; }
    }

    /// <summary>Nome, controle deslizante e número editável. Dois cliques no nome voltam ao padrão.</summary>
    public sealed class SliderRow : Grid
    {
        readonly Slider s; readonly TextBox v; readonly double k, def; readonly string fmt; bool mute; readonly Action<double> set; public readonly Button Key;
        /// <param name="scale">multiplicador só para mostrar (ex.: 100 para porcentagem)</param>
        public SliderRow(string label, double min, double max, double val, double def, double scale, string format, Action<double> set, Action key = null)
        {
            k = scale; fmt = format; this.set = set; this.def = def; Margin = new Thickness(0, 2, 0, 7); ColumnDefinitions.Add(new ColumnDefinition()); ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(58) }); RowDefinitions.Add(new RowDefinition()); RowDefinitions.Add(new RowDefinition());
            TextBlock t = U.T(label, 12.5, "Text"); t.VerticalAlignment = VerticalAlignment.Center; t.TextWrapping = TextWrapping.NoWrap; t.TextTrimming = TextTrimming.CharacterEllipsis; t.Background = Brushes.Transparent; t.ToolTip = "Dois cliques voltam ao padrão"; t.MouseLeftButtonDown += (o, e) => { if (e.ClickCount == 2) { Value = def; set(def); } }; Children.Add(t);
            s = new Slider { Minimum = min, Maximum = max, Value = val, SmallChange = (max - min) / 100, LargeChange = (max - min) / 20, Margin = new Thickness(0) }; System.Windows.Automation.AutomationProperties.SetName(s, label); s.ValueChanged += delegate { if (mute) return; double x = s.Value; if (Math.Abs(x - def) < (max - min) * 0.012) x = def; Show(x); set(x); }; SetRow(s, 1); SetColumnSpan(s, 3); Children.Add(s);
            v = new TextBox { MinHeight = 22, Height = 22, Padding = new Thickness(2, 0, 0, 0), FontSize = 13.5, FontWeight = FontWeights.Bold, Background = Brushes.Transparent, TextAlignment = TextAlignment.Right, VerticalContentAlignment = VerticalAlignment.Center, ToolTip = null }; SetColumn(v, 2); Children.Add(v); System.Windows.Automation.AutomationProperties.SetName(v, label + " (valor)"); Show(val);
            v.LostKeyboardFocus += delegate { Commit(); }; v.PreviewKeyDown += (o, e) => { if (e.Key == System.Windows.Input.Key.Enter) { Commit(); v.SelectAll(); e.Handled = true; } }; v.GotKeyboardFocus += delegate { v.SelectAll(); };
            if (key != null) { Key = U.Icon("\u25C7", "Quadro-chave", key); Key.Width = 24; Key.Height = 22; Key.FontSize = 14; Key.FontFamily = new FontFamily("Segoe UI Symbol"); SetColumn(Key, 1); Children.Add(Key); }
        }
        void Show(double x) { v.Text = (x * k).ToString(fmt, CultureInfo.CurrentCulture); }
        void Commit() { double x; string q = v.Text.Trim().TrimEnd('%', 'x', '°', 's').Trim(); if (double.TryParse(q, NumberStyles.Float, CultureInfo.CurrentCulture, out x) || double.TryParse(q, NumberStyles.Float, CultureInfo.InvariantCulture, out x)) { x = Math.Max(s.Minimum, Math.Min(s.Maximum, x / k)); if (Math.Abs(x - s.Value) > 1e-9 && (x * k).ToString(fmt) != (s.Value * k).ToString(fmt)) { Value = x; set(x); return; } } Show(s.Value); }
        public double Value { get { return s.Value; } set { if (v.IsKeyboardFocused && Math.Abs(value - s.Value) < 1e-9) return; mute = true; s.Value = value; mute = false; Show(value); } }
        public void Keyed(bool any, bool here) { if (Key == null) return; Key.Content = here ? "\u25C6" : "\u25C7"; if (any) Key.SetResourceReference(Control.ForegroundProperty, "Acc"); else Key.SetResourceReference(Control.ForegroundProperty, "Mut"); }
    }

    /// <summary>Roda de cor: puxa sombras ou luzes para um tom.</summary>
    public sealed class ColorWheel : FrameworkElement
    {
        static BitmapSource disc; double x, y; readonly Action<double, double> set;
        public ColorWheel(double px, double py, Action<double, double> s) { x = px; y = py; set = s; Width = Height = 84; Cursor = Cursors.Hand; ToolTip = "Dois cliques limpam"; }
        static BitmapSource Disc() { const int n = 192; byte[] b = new byte[n * n * 4]; for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) { double u = (i - n / 2.0) / (n / 2.0), v = (j - n / 2.0) / (n / 2.0), r = Math.Sqrt(u * u + v * v); if (r > 1) continue; double[] c = Compositor.Wheel(u, v); int o = (j * n + i) * 4; double al = Math.Min(1, (1 - r) * n / 2); for (int q = 0; q < 3; q++) b[o + 2 - q] = (byte)(Math.Max(0, Math.Min(1, 0.42 + c[q] * 0.5)) * 255 * al); b[o + 3] = (byte)(255 * al); } BitmapSource s = BitmapSource.Create(n, n, 96, 96, PixelFormats.Pbgra32, null, b, n * 4); s.Freeze(); return s; }
        protected override void OnRender(DrawingContext d) { if (disc == null) disc = Disc(); d.PushTransform(new ScaleTransform(.875, .875)); d.DrawImage(disc, new Rect(0, 0, 96, 96)); d.DrawEllipse(null, new Pen(Brushes.Black, 3), new Point(48 + x * 44, 48 + y * 44), 5, 5); d.DrawEllipse(null, new Pen(Brushes.White, 1.6), new Point(48 + x * 44, 48 + y * 44), 5, 5); d.Pop(); }
        void At(Point p) { x = (p.X - 42) / 38.5; y = (p.Y - 42) / 38.5; double r = Math.Sqrt(x * x + y * y); if (r > 1) { x /= r; y /= r; } if (r < 0.06) x = y = 0; InvalidateVisual(); set(x, y); }
        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { if (e.ClickCount == 2) { x = y = 0; InvalidateVisual(); set(0, 0); } else { CaptureMouse(); At(e.GetPosition(this)); } e.Handled = true; }
        protected override void OnMouseMove(MouseEventArgs e) { if (IsMouseCaptured) At(e.GetPosition(this)); }
        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { ReleaseMouseCapture(); }
    }

    public sealed class Meter : FrameworkElement
    {
        double v; public Meter() { Height = 6; } public double Level { set { double n = Math.Max(0, Math.Min(1, value <= 0.001 ? 0 : 1 + Math.Log10(value) / 2.5)); if (Math.Abs(n - v) > 0.004) { v = n; InvalidateVisual(); } } }
        protected override void OnRender(DrawingContext d) { d.DrawRoundedRectangle(U.R("Track"), null, new Rect(0, 0, ActualWidth, ActualHeight), 3, 3); if (v > 0.01) d.DrawRoundedRectangle(U.R(v > 0.96 ? "Err" : "Acc"), null, new Rect(0, 0, ActualWidth * v, ActualHeight), 3, 3); }
    }
}

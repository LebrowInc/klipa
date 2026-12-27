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
        public static FontFamily Icons { get { return (FontFamily)Application.Current.Resources["Icons"]; } }
        public static bool Dark = true; public static event Action ThemeChanged;

        static bool SystemDark() { try { object v = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1); return v is int && (int)v == 0; } catch (Exception) { return true; } }
        // Dois temas, preto e branco. Só as camadas da linha do tempo têm cor, clara e com a mesma claridade, para se diferenciarem num olhar. O laranja é só da gravação, e o violeta, só do ícone do Recorder.
        static double Lum(Color c) { Func<byte, double> f = b => { double v = b / 255.0; return v <= 0.03928 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4); }; return 0.2126 * f(c.R) + 0.7152 * f(c.G) + 0.0722 * f(c.B); }
        public static double Contrast(string a, string b) { double x = Lum(Hex(a)), y = Lum(Hex(b)); return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05); }
        static string Mix(string a, string b, double k) { Color x = Hex(a), y = Hex(b); Func<byte, byte, string> m = (p, q) => ((int)Math.Round(p + (q - p) * k)).ToString("X2"); return "#" + m(x.R, y.R) + m(x.G, y.G) + m(x.B, y.B); }
        static int vezes; /// <summary>Roda de novo quando o tema muda, só enquanto o elemento está na tela.</summary>
        public static void Veste(FrameworkElement e, Action a) { int seen = vezes; Action go = delegate { seen = vezes; a(); }; e.Loaded += delegate { ThemeChanged -= go; ThemeChanged += go; if (seen != vezes) go(); }; e.Unloaded += delegate { ThemeChanged -= go; }; }
        public static void ApplyTheme(Settings s)
        {
            if (s.Theme != 0 && s.Theme != 1) s.Theme = SystemDark() ? 0 : 1; /* quem seguia o Windows fica com o tema que ele usa hoje */ Dark = s.Theme == 0; ResourceDictionary r = Application.Current.Resources; string[] n = { "Bg", "Panel", "Raise", "Hover", "SegOn", "Field", "Pop", "Line", "Track", "Knob", "Text", "Mut", "Stage", "Lane", "Err", "ClipV", "ClipT", "ClipE", "ClipF", "OnClip", "Wave", "ClipA", "ClipS", "Acc", "AccText", "Cut", "Rec", "Warn", "Pilula", "Leite", "VidroBrilho", "VidroFoco", "VidroLinha", "Veu" };
            string[] d = { "#000000", "#000000", "#1CFFFFFF", "#30FFFFFF", "#46FFFFFF", "#1CFFFFFF", "#17181B", "#24FFFFFF", "#42FFFFFF", "#FFFFFF", "#FFFFFF", "#B6B6BC", "#000000", "#12FFFFFF", "#FF9A91", "#2C2C2C", "#F7DDB0", "#F2B8C6", "#C7BBF2", "#000000", "#FFFFFF", "#A5DCC4", "#A9CFF2", "#FFFFFF", "#000000", "#FFF4E6", "#E5716A", "#F2C14E", "#8C000000", "#A0FFFFFF", "#1CFFFFFF", "#FFFFFF", "#00000000", "#99000000" };
            string[] l = { "#F1F2F5", "#F1F2F5", "#12101828", "#20101828", "#FFFFFF", "#12101828", "#FFFFFF", "#1F101828", "#42101828", "#FFFFFF", "#000000", "#4A4C53", "#E4E6EA", "#10101828", "#B3261E", "#C8C8C8", "#F3CF92", "#EFA9BA", "#B9ABEE", "#000000", "#1C1C1C", "#8FD1B5", "#96C3EE", "#000000", "#FFFFFF", "#000000", "#BC3B34", "#8A5A00", "#B8FFFFFF", "#8C14161C", "#66FFFFFF", "#000000", "#1F1C2434", "#8CD3D7DF" };
            for (int i = 0; i < n.Length; i++) r[n[i]] = B(Dark ? d[i] : l[i]); /* L: a faixa atrás dos clipes, um sopro da cor deles. I: a onda por cima da cor */ foreach (string q in new[] { "ClipT", "ClipE", "ClipF", "ClipA", "ClipS" }) { string c = ((SolidColorBrush)r[q]).Color.ToString().Remove(1, 2); r["L" + q] = B((Dark ? "#28" : "#50") + c.Substring(1)); r["I" + q] = B(Mix(c, "#000000", 0.72)); } r["LClipV"] = r["Lane"]; r["IClipV"] = r["Wave"]; r["Brand"] = Dark ? Logo.Claro : Brushes.Black;
            // o vidro e a luz: as mesmas peças, em preto ou em branco. Mesa é o vidro de onde se trabalha e Folha o das janelas de dentro, mais fechados para o texto ler bem
            r["VidroFundo"] = Dark ? Dobra.G(0, 0, 0, 1, 0, "#1A000000", .45, "#5A000000", 1, "#78000000") : Dobra.G(0, 0, 0, 1, 0, "#4DFFFFFF", .45, "#80FFFFFF", 1, "#99FFFFFF"); r["VidroTinta"] = Dark ? Dobra.G(0, 0, 0, 1, 0, "#2BFFFFFF", .6, "#12FFFFFF", 1, "#0EFFFFFF") : Dobra.G(0, 0, 0, 1, 0, "#59FFFFFF", .6, "#26FFFFFF", 1, "#1AFFFFFF");
            r["VidroBorda"] = Dark ? Dobra.G(0, 0, .72, 1, 0, "#C4FFFFFF", .34, "#30FFFFFF", .66, "#14FFFFFF", 1, "#4CFFFFFF") : Dobra.G(0, 0, .72, 1, 0, "#FFFFFFFF", .34, "#C0FFFFFF", .66, "#80FFFFFF", 1, "#F0FFFFFF"); r["MesaBorda"] = Dark ? Dobra.G(0, 0, 0, 1, 0, "#3CFFFFFF", .2, "#1CFFFFFF", 1, "#12FFFFFF") : r["VidroBorda"];
            r["DestaqueFundo"] = Dark ? Dobra.G(0, 0, .6, 1, 0, "#40FFFFFF", .5, "#22FFFFFF", 1, "#18FFFFFF") : Dobra.G(0, 0, .6, 1, 0, "#FFFFFFFF", 1, "#FFE3E8F2"); r["DestaqueBorda"] = Dark ? Dobra.G(0, 0, .72, 1, 0, "#F0FFFFFF", .4, "#6EFFFFFF", .7, "#48FFFFFF", 1, "#A8FFFFFF") : Dobra.G(0, 0, .72, 1, 0, "#FF101114", .4, "#80101114", .7, "#59101114", 1, "#B3101114");
            r["MesaFundo"] = Dark ? Dobra.G(0, 0, 0, 1, 0, "#A8101114", 1, "#CC08080A") : Dobra.G(0, 0, 0, 1, 0, "#B3FFFFFF", 1, "#CCFFFFFF"); r["FolhaFundo"] = Dark ? Dobra.G(0, 0, 0, 1, 0, "#C4141519", 1, "#E60A0A0C") : Dobra.G(0, 0, 0, 1, 0, "#D9FFFFFF", 1, "#EBFAFBFC");
            r["Nada"] = Brushes.Transparent; r["Cartao"] = B(Dark ? "#1CFFFFFF" : "#94FFFFFF"); r["LuzBase"] = Dark ? Brushes.Black : Dobra.G(0, 0, 1, 1, 0, "#D3D7E0", .5, "#E2E5EB", 1, "#CDD2DC"); r["LuzPe"] = Dark ? Dobra.G(0, 0, 0, 1, 0, "#00000000", .42, "#00000000", .66, "#80000000", 1, "#B0000000") : Dobra.G(0, 0, 0, 1, 0, "#00F4F5F7", .42, "#00F4F5F7", 1, "#8CF4F5F7"); r["LuzSombra"] = Dobra.Canto(Dark); r["LuzFim"] = Dark ? Dobra.G(0, 0, 0, 1, 0, "#00000000", 1, "#FF000000") : Dobra.G(0, 0, 0, 1, 0, "#00F1F2F5", 1, "#FFF1F2F5"); vezes++; if (ThemeChanged != null) ThemeChanged();
        }
        public static void LoadStyles() { ResourceDictionary r = Application.Current.Resources; r["Body"] = Letra.Texto; using (System.IO.Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("Theme.xaml")) Application.Current.Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Load(s)); }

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
        /// <summary>Um grupo de opções, num cartão de vidro.</summary>
        public static Border CardBox(UIElement c) { FrameworkElement f = c as FrameworkElement; if (f != null) f.Margin = new Thickness(f.Margin.Left, f.Margin.Top, f.Margin.Right, 0); Border b = Box(c, "Lane", 18, new Thickness(18, 14, 18, 16)); b.Margin = new Thickness(0, 0, 0, 12); return b; }
        static int group;
        public static FrameworkElement Segment(string[] items, int sel, Action<int> a) { UniformGrid g = new UniformGrid { Rows = 1 }; string gn = "g" + group++; for (int i = 0; i < items.Length; i++) { int k = i; RadioButton r = new RadioButton { Content = items[i], IsChecked = i == sel, GroupName = gn, Style = (Style)Application.Current.FindResource("Seg") }; r.Click += delegate { a(k); }; g.Children.Add(r); } Border b = Box(g, "Field", 16, new Thickness(2)); return b; }
        /// <summary>Quem fez o Klipa, no alto dos créditos dos dois programas.</summary>
        public static FrameworkElement Autoria() { TextBlock t = T("Criado por", 15, "Mut"); Logo n = Logo.Assinatura(); n.Margin = new Thickness(0, 0, 0, 10); StackPanel p = V(t, n); p.Margin = new Thickness(0, 6, 0, 0); System.Windows.Automation.AutomationProperties.SetName(p, "Criado por " + Logo.Autor); return p; }
        /// <summary>Abre o formulário de ideias na página do Klipa.</summary>
        public static Button Sugestao(Action<string> fail) { return Btn("Dar uma sugestão", () => { try { System.Diagnostics.Process.Start(Logo.Ideias); } catch (Exception e) { fail(e.Message); } }); }
        public static Button Pagina(Action<string> fail) { Button b = Btn("Página do Klipa", () => { try { System.Diagnostics.Process.Start(Logo.Pagina); } catch (Exception e) { fail(e.Message); } }); b.ToolTip = Logo.Pagina; return b; }
        /// <summary>Abas escritas, sem caixa: a escolhida fica branca.</summary>
        public static FrameworkElement Tabs(string[] items, int sel, Action<int> a) { StackPanel g = H(0); string gn = "g" + group++; for (int i = 0; i < items.Length; i++) { int k = i; RadioButton r = new RadioButton { Content = items[i], IsChecked = i == sel, GroupName = gn, Style = (Style)Application.Current.FindResource("Tab"), Margin = new Thickness(0, 0, 18, 0) }; r.Click += delegate { a(k); }; g.Children.Add(r); } return g; }
        /// <summary>Texto que abre um menu.</summary>
        public static Button Drop(string s, string name, Func<ContextMenu> m) { Button b = null; b = Btn(s, () => { ContextMenu c = m(); c.PlacementTarget = b; c.Placement = PlacementMode.Bottom; c.IsOpen = true; }, "Quiet"); b.Padding = new Thickness(11, 0, 11, 0); b.ToolTip = name; System.Windows.Automation.AutomationProperties.SetName(b, name); return b; }
        /// <summary>Sobre uma imagem o fundo é sempre escuro: texto branco e botão branco, seja qual for o tema.</summary>
        public static void Night(FrameworkElement e) { ResourceDictionary r = e.Resources; r["Text"] = r["Acc"] = Brushes.White; r["Brand"] = Logo.Claro; r["AccText"] = Brushes.Black; r["Mut"] = B("#CCCCCC"); r["Hover"] = B("#2CFFFFFF"); r["Raise"] = B("#1EFFFFFF"); r["Track"] = B("#46FFFFFF"); }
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

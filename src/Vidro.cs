// O vidro fosco do Klipa: a luz do fundo, o título gigante, os painéis que o embaçam, o menu flutuante e as boas-vindas.
// Nada é desfocado ao vivo: a luz já nasce macia e o título é embaçado uma vez só, quando muda de lugar.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shell;

namespace Klipa
{
    /// <summary>A luz do fundo. Anda devagar, e só com a janela na frente: parada, minimizada ou atrás de um jogo, não gasta nada.</summary>
    public sealed class Luzes : Grid
    {
        readonly TranslateTransform perto = new TranslateTransform(), longe = new TranslateTransform(); AnimationClock[] anda; bool indo; Window win; Grid now; string key = "", want = "";
        readonly bool parada; string kind = ""; static readonly Brush grao = Grao();
        static Brush Grao() { byte[] b = new byte[160 * 160 * 4]; Random r = new Random(7); for (int i = 0; i < b.Length; i += 4) { double v = r.NextDouble() * 2 - 1; byte a = (byte)(Math.Abs(v) * 9); b[i] = b[i + 1] = b[i + 2] = v > 0 ? a : (byte)0; b[i + 3] = a; } BitmapSource s = BitmapSource.Create(160, 160, 96, 96, PixelFormats.Pbgra32, null, b, 640); s.Freeze(); ImageBrush k = new ImageBrush(s) { TileMode = TileMode.Tile, ViewportUnits = BrushMappingMode.Absolute, Viewport = new Rect(0, 0, 160, 160) }; k.Freeze(); return k; }
        /// <param name="parada">nunca anda: é desenhada uma vez e fica atrás de onde se trabalha</param>
        public Luzes(bool parada = false)
        {
            this.parada = parada; ClipToBounds = true; IsHitTestVisible = false; SetResourceReference(BackgroundProperty, "LuzBase"); foreach (string b in new[] { "LuzSombra", "LuzPe" }) { Border x = new Border(); x.SetResourceReference(Border.BackgroundProperty, b); Children.Add(x); } Children.Add(new Border { Background = grao }); U.Veste(this, () => Mostrar(kind)); SizeChanged += delegate { if (now != null) Larga(now); };
            Loaded += delegate { Liga(Window.GetWindow(this)); }; Unloaded += delegate { Liga(null); }; IsVisibleChanged += delegate { Anda(); };
        }
        /// <summary>Qual luz está na tela: prata, ligada ou gravando.</summary>
        public string Key { get { return key; } }
        public bool Andando { get { return indo; } }
        /// <summary>Só para medir: anda mesmo sem a janela na frente.</summary>
        internal static bool Sempre;
        /// <summary>Troca a luz com uma passagem suave.</summary>
        public void Mostrar(string k) { if (k == "") return; bool claro = !U.Dark; string id = (claro ? "clara-" : "") + k; kind = k; if (id == want) return; want = id; Arte.Pedir("luz-" + id, true, () => Arte.Fundos(k, claro), a => { if (want == id) Por(k, a); }); }
        void Por(string k, BitmapSource[] a)
        {
            Grid old = now; bool first = key == ""; key = k; now = new Grid(); for (int i = 0; i < 2; i++) now.Children.Add(new Image { Source = a[i], Stretch = Stretch.Fill, RenderTransform = i == 0 ? perto : longe }); Larga(now); Children.Insert(old == null ? 0 : 1, now); Anda();
            if (first || !SystemParameters.ClientAreaAnimation || !IsVisible) { if (old != null) Children.Remove(old); return; } Duration d = TimeSpan.FromMilliseconds(700); DoubleAnimation x = new DoubleAnimation(1, 0, d); x.Completed += delegate { Children.Remove(old); }; now.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, d) { FillBehavior = FillBehavior.Stop }); old.BeginAnimation(OpacityProperty, x);
        }
        /// <summary>A imagem sobra dos dois lados, para a luz ter por onde andar.</summary>
        void Larga(Grid g) { double s = ActualWidth * Arte.Sobra; g.Margin = new Thickness(-s, 0, -s, 0); }
        void Liga(Window w) { if (w != win) { if (win != null) { win.Activated -= Muda; win.Deactivated -= Muda; win.StateChanged -= Muda; } win = w; if (win != null) { win.Activated += Muda; win.Deactivated += Muda; win.StateChanged += Muda; } } Anda(); }
        void Muda(object o, EventArgs e) { Anda(); }
        static AnimationClock Passo(TranslateTransform t, double far, double secs)
        {
            DoubleAnimationUsingKeyFrames k = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromSeconds(secs), RepeatBehavior = RepeatBehavior.Forever }; Func<EasingMode, SineEase> e = m => new SineEase { EasingMode = m }; k.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromPercent(0))); k.KeyFrames.Add(new EasingDoubleKeyFrame(far, KeyTime.FromPercent(.25), e(EasingMode.EaseOut))); k.KeyFrames.Add(new EasingDoubleKeyFrame(-far, KeyTime.FromPercent(.75), e(EasingMode.EaseInOut))); k.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromPercent(1), e(EasingMode.EaseIn))); Timeline.SetDesiredFrameRate(k, 30); AnimationClock c = k.CreateClock(); t.ApplyAnimationClock(TranslateTransform.XProperty, c); return c;
        }
        void Anda()
        {
            bool go = !parada && now != null && IsVisible && win != null && (win.IsActive || Sempre) && win.WindowState != WindowState.Minimized && SystemParameters.ClientAreaAnimation && RenderCapability.Tier >> 16 > 1; if (go == indo || parada) return; indo = go;
            if (anda == null) { anda = new[] { Passo(perto, 58, 26), Passo(longe, -74, 37) }; return; } foreach (AnimationClock c in anda) if (go) c.Controller.Resume(); else c.Controller.Pause();
        }
    }

    /// <summary>Painel de vidro: translúcido, com a borda acesa em cima. O pedaço do título que passa por trás aparece embaçado.</summary>
    public sealed class Vidro : Decorator
    {
        static DependencyProperty P(string n) { return DependencyProperty.Register(n, typeof(Brush), typeof(Vidro), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender)); } static readonly DependencyProperty FundoProperty = P("Fundo"), TintaProperty = P("Tinta"), ClaroProperty = P("Claro"), BordaProperty = P("Borda"), FocoProperty = P("Foco"), LinhaProperty = P("Linha"); Brush Cor(DependencyProperty p) { return (Brush)GetValue(p); } static Pen Caneta(Brush b, double w) { Pen p = new Pen(b, w); if (p.CanFreeze) p.Freeze(); return p; }
        static readonly DependencyProperty BrilhoProperty = DependencyProperty.Register("Brilho", typeof(double), typeof(Vidro), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));
        FrameworkElement fora; Rect lugar, onde; ImageSource atras; bool aceso, marcado, cheio; public double Raio = 32;
        /// <param name="tipo">Vidro, nas telas de luz forte; Mesa, onde se trabalha; Folha, nas janelas de dentro; Cheio, sem transparência, para o que chama</param>
        public Vidro(string tipo = "Vidro") { fora = this; cheio = tipo == "Cheio"; SetResourceReference(FundoProperty, cheio ? "Text" : tipo + "Fundo"); if (tipo == "Vidro") SetResourceReference(TintaProperty, "VidroTinta"); SetResourceReference(ClaroProperty, "VidroBrilho"); SetResourceReference(BordaProperty, tipo == "Mesa" ? "MesaBorda" : "VidroBorda"); SetResourceReference(FocoProperty, "VidroFoco"); SetResourceReference(LinhaProperty, "VidroLinha"); }
        ImageSource foto; static readonly Brush sombra = Dobra.G(0, 0, 0, 1, 0, "#40000000", .3, "#59000000", .62, "#D9000000", 1, "#F2000000");
        /// <summary>Uma imagem no lugar do vidro, escurecida embaixo, onde fica o texto.</summary>
        public ImageSource Foto { set { foto = value; InvalidateVisual(); } }
        /// <summary>Onde o painel está, na tela em que ele mora.</summary>
        public Rect Lugar { get { return lugar; } }
        public FrameworkElement Fora { get { return fora; } }
        public void Por(double x, double y, double w, double h) { lugar = new Rect(Math.Round(x), Math.Round(y), Math.Round(w), Math.Round(h)); fora.HorizontalAlignment = HorizontalAlignment.Left; fora.VerticalAlignment = VerticalAlignment.Top; fora.Margin = new Thickness(lugar.X, lugar.Y, 0, 0); fora.Width = lugar.Width; fora.Height = lugar.Height; }
        public void Embaca(ImageSource s, Rect r) { atras = s; onde = r; InvalidateVisual(); }
        /// <summary>Clareia: ponteiro em cima, ou algo sendo solto ali.</summary>
        public bool Aceso { get { return aceso; } set { if (aceso == value) return; aceso = value; if (SystemParameters.ClientAreaAnimation && IsVisible) BeginAnimation(BrilhoProperty, new DoubleAnimation(value ? 1 : 0, TimeSpan.FromMilliseconds(140))); else { BeginAnimation(BrilhoProperty, null); SetValue(BrilhoProperty, value ? 1.0 : 0.0); } } }
        /// <summary>Borda branca inteira: escolhido pelo teclado, ou pronto para receber um arquivo.</summary>
        public bool Marcado { get { return marcado; } set { if (marcado == value) return; marcado = value; InvalidateVisual(); } }
        static Brush Escuro(bool noite) { return noite ? Dobra.B("#1A000000") : Dobra.B("#2EFFFFFF"); }
        protected override void OnRender(DrawingContext d)
        {
            double w = ActualWidth, h = ActualHeight; if (w < 4 || h < 4) return; Rect r = new Rect(0, 0, w, h); double q = Math.Min(Raio, h / 2), b = (double)GetValue(BrilhoProperty), e = marcado ? 1.2 : .65; d.PushClip(new RectangleGeometry(r, q, q)); d.DrawRectangle(Cor(FundoProperty), null, r); if (foto != null) { double k = Math.Max(w / foto.Width, h / foto.Height); d.DrawImage(foto, new Rect((w - foto.Width * k) / 2, (h - foto.Height * k) / 3, foto.Width * k, foto.Height * k)); d.DrawRectangle(sombra, null, r); } else { if (atras != null && !cheio) d.DrawImage(atras, onde); d.DrawRectangle(Cor(TintaProperty), null, r); } if (b > 0) { d.PushOpacity(b); d.DrawRectangle(cheio ? Escuro(U.Dark) : Cor(ClaroProperty), null, r); d.Pop(); } d.Pop(); if (!U.Dark) { /* no claro, um fio escuro por fora dá o contorno e o branco fica por dentro */ d.DrawRoundedRectangle(null, Caneta(Cor(LinhaProperty), 1), new Rect(.5, .5, w - 1, h - 1), q - .5, q - .5); e += 1; } d.DrawRoundedRectangle(null, marcado ? Caneta(Cor(FocoProperty), 2.4) : Caneta(Cor(BordaProperty), 1.3), new Rect(e, e, w - 2 * e, h - 2 * e), q - e, q - e);
        }
        /// <summary>O painel inteiro vira um botão.</summary>
        public Button Botao(string name, Action go)
        {
            Button b = U.Btn("", go, "Bare"); b.Content = this; b.HorizontalContentAlignment = HorizontalAlignment.Stretch; b.VerticalContentAlignment = VerticalAlignment.Stretch; b.FocusVisualStyle = null; fora = b; AutomationProperties.SetName(b, name); b.MouseEnter += delegate { Aceso = true; }; b.MouseLeave += delegate { Aceso = false; }; b.GotKeyboardFocus += delegate { Marcado = InputManager.Current.MostRecentInputDevice is KeyboardDevice; }; b.LostKeyboardFocus += delegate { Marcado = false; }; return b;
        }
    }

    /// <summary>O título gigante. Passa por trás dos painéis de vidro e some onde eles começam; o embaçado quem mostra são eles.</summary>
    public sealed class Letreiro : FrameworkElement
    {
        const double Unit = 100, Gap = -5.5; static DependencyProperty P(string n) { return DependencyProperty.Register(n, typeof(Brush), typeof(Letreiro), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender)); } static readonly DependencyProperty CorProperty = P("Cor"), LeiteProperty = P("Leite"); Action outra; string text = ""; Geometry geo, furos; Matrix onde; BitmapSource feito; Matrix feitoEm; string feitoDe = "";
        public Letreiro() { IsHitTestVisible = false; SetResourceReference(CorProperty, "Text"); SetResourceReference(LeiteProperty, "Leite"); U.Veste(this, delegate { if (outra != null) outra(); }); }
        public string Text { get { return text; } }
        void Medir(string t) { if (t == text && geo != null) return; text = t; double w; geo = t == "" ? null : Letra.Linha(t, Letra.Texto, Unit, Gap, out w, FontWeights.SemiBold); AutomationProperties.SetName(this, t); }
        /// <summary>O maior tamanho de letra que cabe na largura.</summary>
        public double Cabe(string t, double most, double width) { Medir(t); return geo == null ? most : Math.Min(most, width / geo.Bounds.Width * Unit); }
        /// <param name="x">centro</param><param name="y">linha de base</param><param name="v">painéis que ficam na frente</param>
        public void Por(string t, double size, double x, double y, double w, params Vidro[] v)
        {
            outra = () => Por(t, size, x, y, w, v); Medir(t); if (geo == null || w < 10) return; double k = size / Unit; onde = new Matrix(k, 0, 0, k, x - (geo.Bounds.X + geo.Bounds.Width / 2) * k, y); GeometryGroup g = new GeometryGroup { FillRule = FillRule.EvenOdd }; double fim = v.Length == 0 ? 6000 : v.Max(p => p.Lugar.Bottom) - 1; g.Children.Add(new RectangleGeometry(new Rect(-60, -900, w + 120, 900 + fim))); foreach (Vidro p in v) { double r = Math.Min(p.Raio, p.Lugar.Height / 2); g.Children.Add(new CombinedGeometry(GeometryCombineMode.Intersect, new RectangleGeometry(new Rect(-60, -900, w + 120, 900 + fim)), new RectangleGeometry(p.Lugar, r, r))); } g.Freeze(); furos = g; InvalidateVisual();
            // embaçado em um quarto do tamanho: é tão macio que ninguém vê a diferença, e sai na hora
            double top = v.Length == 0 ? 0 : v.Min(p => p.Lugar.Y), tall = y + size * .24 - top + 50; if (v.Length == 0 || tall < 4) return; string de = t + top + "/" + w + U.Dark; if (feito == null || feitoEm != onde || feitoDe != de) { DrawingVisual d = new DrawingVisual { Effect = new BlurEffect { Radius = Math.Max(4, size * .036), KernelType = KernelType.Gaussian, RenderingBias = RenderingBias.Quality } }; using (DrawingContext c = d.RenderOpen()) { Matrix m = onde; m.Translate(0, -top); m.Scale(.25, .25); c.PushTransform(new MatrixTransform(m)); c.DrawGeometry(U.R("Leite"), null, geo); c.Pop(); } RenderTargetBitmap r = new RenderTargetBitmap((int)Math.Ceiling(w / 4), (int)Math.Ceiling(tall / 4), 96, 96, PixelFormats.Pbgra32); r.Render(d); r.Freeze(); feito = r; feitoEm = onde; feitoDe = de; }
            foreach (Vidro p in v) p.Embaca(feito, new Rect(-p.Lugar.X, top - p.Lugar.Y, feito.PixelWidth * 4, feito.PixelHeight * 4));
        }
        protected override void OnRender(DrawingContext d) { if (geo == null || furos == null) return; d.PushClip(furos); d.PushTransform(new MatrixTransform(onde)); d.DrawGeometry((Brush)GetValue(CorProperty), null, geo); d.Pop(); d.Pop(); }
    }

    /// <summary>O menu de vidro que flutua no alto: o K, as telas e o botão principal.</summary>
    public static class Topo
    {
        static int n; public static Vidro Menu(string[] nomes, int sel, Action<int> ir, FrameworkElement principal, out RadioButton[] abas)
        {
            Logo k = Logo.Letra_(21); k.Margin = new Thickness(23, 0, 13, 0); k.VerticalAlignment = VerticalAlignment.Center; StackPanel p = U.H(0, k); string gn = "menu" + n++; List<RadioButton> l = new List<RadioButton>(); for (int i = 0; i < nomes.Length; i++) { int q = i; RadioButton r = new RadioButton { Content = nomes[i], Style = (Style)Application.Current.FindResource("Nav"), GroupName = gn, IsChecked = i == sel }; r.Click += delegate { ir(q); }; l.Add(r); p.Children.Add(r); } principal.Margin = new Thickness(14, 0, 6, 0); principal.VerticalAlignment = VerticalAlignment.Center; p.Children.Add(principal); abas = l.ToArray(); Vidro v = new Vidro { Child = p, Raio = 29, Height = 58, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 18, 0, 0) }; WindowChrome.SetIsHitTestVisibleInChrome(v, true); return v;
        }
        /// <summary>O que rola some antes de chegar no menu.</summary>
        public static void Some(ScrollViewer s, double from, double to) { FrameworkElement c = (FrameworkElement)s.Content; Thickness m = c.Margin; s.ScrollChanged += delegate { double h = s.ActualHeight, bar = s.ViewportWidth > 0 ? s.ActualWidth - s.ViewportWidth : 0; c.Margin = new Thickness(m.Left, m.Top, m.Right - bar, m.Bottom); if (s.VerticalOffset < 2 || h < 50) { s.OpacityMask = null; return; } LinearGradientBrush b = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, h), MappingMode = BrushMappingMode.Absolute }; b.GradientStops.Add(new GradientStop(Colors.Transparent, from / h)); b.GradientStops.Add(new GradientStop(Colors.Black, to / h)); b.Freeze(); s.OpacityMask = b; }; }
    }

    /// <summary>Capa com os cantos redondos e o nome escrito nela, sobre uma sombra.</summary>
    public static class Quadro
    {
        static readonly Brush sombra = Dobra.G(0, 0, 0, 1, 0, "#00000000", .4, "#5C000000", 1, "#D0000000"), fio = Dobra.B("#24FFFFFF");
        /// <param name="aro">borda que aparece com o ponteiro em cima</param>
        public static Grid Novo(Image im, string nome, string lado, double raio, double letra, out Border aro)
        {
            Grid g = new Grid(), dentro = new Grid { Background = Dobra.B("#1C1D21") }; im.Stretch = Stretch.UniformToFill; im.HorizontalAlignment = HorizontalAlignment.Center; im.VerticalAlignment = VerticalAlignment.Center; dentro.Children.Add(im); if (nome != null)
            {
                dentro.Children.Add(new Border { Background = sombra, VerticalAlignment = VerticalAlignment.Bottom, Height = letra * 5.4 }); TextBlock t = Txt(nome, letra), w = Txt(lado, letra * .88); w.Opacity = .8; w.Margin = new Thickness(10, 0, 0, 0); w.VerticalAlignment = VerticalAlignment.Bottom; DockPanel d = new DockPanel { VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(raio * .74, 0, raio * .74, raio * .56) }; DockPanel.SetDock(w, Dock.Right); d.Children.Add(w); d.Children.Add(t); dentro.Children.Add(d);
            }
            TextBlock data = nome == null ? null : (TextBlock)((DockPanel)dentro.Children[2]).Children[0]; g.Children.Add(dentro); g.Children.Add(new Border { CornerRadius = new CornerRadius(raio), BorderThickness = new Thickness(1), BorderBrush = fio }); aro = new Border { CornerRadius = new CornerRadius(raio), BorderThickness = new Thickness(2.4), Visibility = Visibility.Hidden }; aro.SetResourceReference(Border.BorderBrushProperty, "Text"); g.Children.Add(aro); g.SizeChanged += delegate { if (data != null) data.Visibility = g.ActualWidth < letra * 14 ? Visibility.Collapsed : Visibility.Visible; /* em capa pequena o nome fica com a linha toda */ dentro.Clip = new RectangleGeometry(new Rect(0, 0, g.ActualWidth, g.ActualHeight), raio, raio); }; return g;
        }
        static TextBlock Txt(string s, double z) { return new TextBlock { Text = s, FontSize = z, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White, TextTrimming = TextTrimming.CharacterEllipsis }; }
        /// <summary>A borda aparece com o ponteiro ou com o teclado.</summary>
        public static void Toque(Button b, Border aro) { b.FocusVisualStyle = null; Action<bool> on = v => aro.Visibility = v ? Visibility.Visible : Visibility.Hidden; b.MouseEnter += delegate { on(true); }; b.MouseLeave += delegate { on(b.IsKeyboardFocused); }; b.GotKeyboardFocus += delegate { on(true); }; b.LostKeyboardFocus += delegate { on(b.IsMouseOver); }; }
    }

    /// <summary>A luz parada dentro de uma janela de vidro, desenhada uma vez.</summary>
    public sealed class Feixe : FrameworkElement
    {
        BitmapSource[] a; readonly double raio;
        public Feixe(double raio) { this.raio = raio; IsHitTestVisible = false; Action pede = delegate { bool c = !U.Dark; Arte.Pedir("luz-" + (c ? "clara-" : "") + "mesa", true, () => Arte.Fundos("mesa", c), x => { a = x; InvalidateVisual(); }); }; U.Veste(this, pede); pede(); }
        protected override void OnRender(DrawingContext d) { double w = ActualWidth, h = ActualHeight; if (a == null || w < 4 || h < 4) return; d.PushClip(new RectangleGeometry(new Rect(0, 0, w, h), raio, raio)); foreach (BitmapSource b in a) d.DrawImage(b, new Rect(-w * Arte.Sobra, 0, w * (1 + 2 * Arte.Sobra), h)); d.Pop(); }
    }

    /// <summary>Os dois temas, cada um num quadro que mostra como o programa fica.</summary>
    public sealed class Temas : UniformGrid
    {
        sealed class Quadrinho : FrameworkElement
        {
            readonly bool claro; BitmapSource[] luz; public Quadrinho(bool c) { claro = c; Arte.Pedir("luz-" + (c ? "clara-" : "") + "ligada", true, () => Arte.Fundos("ligada", c), a => { luz = a; InvalidateVisual(); }); }
            protected override void OnRender(DrawingContext d)
            {
                double w = ActualWidth, h = ActualHeight; if (w < 20 || h < 20) return; Rect all = new Rect(0, 0, w, h); d.PushClip(new RectangleGeometry(all, 14, 14)); d.DrawRectangle(claro ? Dobra.G(0, 0, 1, 1, 0, "#D3D7E0", .5, "#E2E5EB", 1, "#CDD2DC") : Brushes.Black, null, all); if (luz != null) foreach (BitmapSource b in luz) d.DrawImage(b, new Rect(-w * Arte.Sobra, 0, w * (1 + 2 * Arte.Sobra), h));
                double z, size = h * .5; Geometry g = Letra.Linha("Klipa", Letra.Texto, size, -size * .055, out z, FontWeights.SemiBold); double y = h * .6; d.PushClip(new RectangleGeometry(new Rect(0, 0, w, h * .56))); d.PushTransform(new TranslateTransform((w - g.Bounds.Width) / 2 - g.Bounds.X, y)); d.DrawGeometry(claro ? Brushes.Black : Brushes.White, null, g); d.Pop(); d.Pop();
                Brush f = Dobra.B(claro ? "#99FFFFFF" : "#73101114"), l = Dobra.B(claro ? "#FFFFFFFF" : "#59FFFFFF"); double m = w * .07, k = (w - 2 * m - 12) / 3; for (int i = 0; i < 3; i++) d.DrawRoundedRectangle(f, new Pen(l, 1), new Rect(m + i * (k + 6) + .5, h * .56 + .5, k, h * .31), 7, 7); d.Pop();
            }
        }
        public Temas(int now, Action<int> go)
        {
            Rows = 1; string[] n = { "Escuro", "Claro" }; Border[] aros = new Border[2]; for (int i = 0; i < 2; i++)
            {
                int k = i; Quadrinho q = new Quadrinho(i == 1); Border aro = aros[i] = new Border { CornerRadius = new CornerRadius(18), BorderThickness = new Thickness(2), Padding = new Thickness(4), Child = q }; aro.SetResourceReference(Border.BorderBrushProperty, i == now ? "Text" : "Line"); TextBlock t = U.T(n[i], 14, i == now ? "Text" : "Mut"); t.HorizontalAlignment = HorizontalAlignment.Center; t.Margin = new Thickness(0, 9, 0, 0); DockPanel p = new DockPanel { Margin = new Thickness(i == 0 ? 0 : 7, 0, i == 0 ? 7 : 0, 0) }; DockPanel.SetDock(t, Dock.Bottom); p.Children.Add(t); p.Children.Add(aro);
                Button b = U.Btn("", () => { if (k != now) go(k); }, "Bare"); b.Content = p; b.HorizontalContentAlignment = HorizontalAlignment.Stretch; b.VerticalContentAlignment = VerticalAlignment.Stretch; AutomationProperties.SetName(b, "Tema " + n[i].ToLower()); AutomationProperties.SetItemStatus(b, i == now ? "Em uso" : ""); Children.Add(b);
            }
            SizeChanged += delegate { foreach (Border x in aros) x.Height = Math.Round((ActualWidth / 2 - 7) * .56); };
        }
    }

    /// <summary>Um cartão das boas-vindas.</summary>
    public sealed class Cartao { public string Icone, Nome, Texto; /* este cartão é o próprio botão de começar */ public bool Comeca; }

    /// <summary>Boas-vindas numa tela só: o que o programa faz, em poucos cartões, e um botão. Aparece uma vez.</summary>
    public sealed class Boasvindas : Grid
    {
        readonly Letreiro big = new Letreiro(); readonly Luzes luz = new Luzes(); readonly List<Vidro> cards = new List<Vidro>(); readonly string title; readonly Button go; readonly bool solto; readonly TextBlock line; readonly Grid page = new Grid(); double alto;
        public Boasvindas(string titulo, string linha, Cartao[] l, Action fim)
        {
            title = titulo; Children.Add(luz); luz.Mostrar("ligada"); page.Children.Add(big); foreach (Cartao c in l)
            {
                Border i = new Border { Width = 48, Height = 48, CornerRadius = new CornerRadius(24), Child = U.Glyph(c.Icone, 21) }; i.SetResourceReference(Border.BackgroundProperty, "Pilula"); ((TextBlock)i.Child).HorizontalAlignment = HorizontalAlignment.Center; TextBlock n = U.T(c.Nome, 21, "Text"), t = U.T(c.Texto, 15, "Mut"); i.HorizontalAlignment = HorizontalAlignment.Left; i.VerticalAlignment = VerticalAlignment.Top; t.LineHeight = 21; t.Margin = new Thickness(0, 8, 0, 0); StackPanel s = U.V(n, t); s.VerticalAlignment = VerticalAlignment.Bottom; Grid g = new Grid { Margin = new Thickness(24, 22, 20, 24) }; g.Children.Add(i); g.Children.Add(s); Vidro v = new Vidro(c.Comeca ? "Cheio" : "Vidro") { Child = g }; cards.Add(v); if (!c.Comeca) { page.Children.Add(v); continue; }
                n.FontSize = 30; n.FontWeight = FontWeights.SemiBold; foreach (TextBlock x in new[] { n, t, (TextBlock)i.Child }) x.SetResourceReference(TextBlock.ForegroundProperty, x == t ? "Bg" : x == n ? "Bg" : "Text"); t.Opacity = .72; i.SetResourceReference(Border.BackgroundProperty, "Bg"); go = v.Botao(c.Nome, fim); page.Children.Add(go);
            }
            line = U.T(linha, 17, "Text"); line.TextAlignment = TextAlignment.Center; line.HorizontalAlignment = HorizontalAlignment.Center; line.VerticalAlignment = VerticalAlignment.Top; page.Children.Add(line); solto = go == null; if (solto) { go = U.Btn("Começar", fim, "Pill"); go.Height = 56; go.FontSize = 17; go.Padding = new Thickness(38, 0, 38, 0); go.HorizontalAlignment = HorizontalAlignment.Center; go.VerticalAlignment = VerticalAlignment.Top; page.Children.Add(go); } go.IsDefault = true; go.IsCancel = true; Children.Add(page); KeyboardNavigation.SetTabNavigation(this, KeyboardNavigationMode.Cycle); SizeChanged += delegate { Fit(); }; Loaded += delegate { go.Focus(); };
        }
        /// <summary>Imagens para os cartões que contam algo, uma em cada. O de começar fica liso.</summary>
        public void Fotos(params ImageSource[] l) { int n = 0; foreach (Vidro v in cards) { if (n == l.Length || go != null && v.Fora == go) continue; v.Foto = l[n++]; Grid g = (Grid)v.Child; StackPanel s = (StackPanel)g.Children[1]; ((TextBlock)s.Children[0]).Foreground = Brushes.White; ((TextBlock)s.Children[1]).Foreground = Dobra.B("#D2D5DC"); Border i = (Border)g.Children[0]; i.Background = Dobra.B("#99000000"); ((TextBlock)i.Child).Foreground = Brushes.White; } }
        public void Fechar() { go.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)); }
        void Fit()
        {
            double w = ActualWidth, h = ActualHeight; if (w < 60) return; int n = cards.Count; double cw = Math.Min(316, (w - 72 - 16 * (n - 1)) / n), size = big.Cabe(title, w * .15, w - 90), ch = 0; foreach (Vidro v in cards) { v.Child.Measure(new Size(cw, 9999)); Grid g = (Grid)v.Child; ch = Math.Max(ch, g.Children[1].DesiredSize.Height + 22 + 24 + 48 + 26); } alto = ch = Math.Max(alto, Math.Max(ch, Math.Min(280, h * .33)));
            double up = size * .56, all = up + ch + 30 + 24 + (solto ? 28 + 56 : 0), y = Math.Max(size * .6 + 20, (h - all) * .5 + up), x = (w - cw * n - 16 * (n - 1)) / 2; foreach (Vidro v in cards) { v.Por(x, y, cw, ch); x += cw + 16; } line.Margin = new Thickness(36, y + ch + 30, 36, 0); if (solto) go.Margin = new Thickness(0, y + ch + 30 + 24 + 28, 0, 0); big.Por(title, size, w / 2, y + size * .13, w, cards.ToArray());
        }
    }
}

// O visual do Klipa, usado pelos dois programas e pelo instalador: letras, logo com rastro, título gigante, fundo com imagem e capas dos vídeos.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Threading;
using System.Windows.Threading;

namespace Klipa
{
    /// <summary>As três letras do Klipa. Vão dentro do programa; nada é instalado no Windows.</summary>
    public static class Letra
    {
        public static string Raiz = "pack://application:,,,/"; static readonly string pack = System.IO.Packaging.PackUriHelper.UriSchemePack; static FontFamily texto, titulo, marca;
        static string[] nomes;
        /// <summary>Todas as letras que vão dentro do Klipa: as três da casa e qualquer outra posta na pasta fontes.</summary>
        public static string[] Nomes
        {
            get
            {
                if (nomes != null) return nomes; List<string> l = new List<string> { "Archivo", "Archivo Expanded", "Shrikhand" }; if (pack != null) try { foreach (FontFamily f in Fonts.GetFontFamilies(new Uri(Raiz), "./fontes/")) { string n = f.Source.Substring(f.Source.IndexOf('#') + 1); if (!n.StartsWith("Archivo") && !l.Contains(n)) l.Add(n); } } catch (Exception) { /* sem as extras, ficam as três */ } return nomes = l.ToArray();
            }
        }
        static FontFamily F(string n, string back) { return pack == null ? null : new FontFamily(new Uri(Raiz), "./fontes/#" + n + back); }
        public static FontFamily Texto { get { return texto ?? (texto = F("Archivo", ", Segoe UI")); } }
        public static FontFamily Titulo { get { return titulo ?? (titulo = F("Archivo Expanded", ", Segoe UI Black")); } }
        public static FontFamily Marca { get { return marca ?? (marca = F("Shrikhand", ", Segoe UI Black")); } }
        /// <summary>Letra pelo nome guardado no projeto: uma das do Klipa ou uma instalada no Windows. O WPF também aceita um endereço no lugar do nome; aqui, não.</summary>
        public static FontFamily De(string n) { return n.IndexOfAny(new[] { '/', '\\', '#', ':' }) >= 0 ? Texto : n == Nomes[0] ? Texto : n == Nomes[1] ? Titulo : n == Nomes[2] ? Marca : Array.IndexOf(Nomes, n) > 2 ? F(n, "") : new FontFamily(n); }

        /// <summary>A larga só existe em preto e expandida; sem pedir as duas coisas o Windows devolve a Archivo comum.</summary>
        public static Typeface Tipo(FontFamily f, FontStyle s, FontWeight w) { return f == Titulo ? new Typeface(f, s, FontWeights.Black, FontStretches.Expanded) : new Typeface(f, s, w, FontStretches.Normal); }
        /// <summary>Texto corrido na letra larga.</summary>
        public static TextBlock Larga(string s, double size, string color) { TextBlock t = new TextBlock { Text = s, FontFamily = Titulo, FontWeight = FontWeights.Black, FontStretch = FontStretches.Expanded, FontSize = size, TextTrimming = TextTrimming.CharacterEllipsis }; t.SetResourceReference(TextBlock.ForegroundProperty, color); return t; }
        static FormattedText T(string s, FontFamily f, double size) { return new FormattedText(s, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, Tipo(f, FontStyles.Normal, FontWeights.Normal), size, Brushes.Black, null, TextFormattingMode.Ideal, 1); }
        /// <summary>Uma linha com o espaço entre letras escolhido. A linha de base fica em y = 0.</summary>
        public static Geometry Linha(string s, FontFamily f, double size, double gap, out double width)
        {
            GeometryGroup g = new GeometryGroup { FillRule = FillRule.Nonzero }; StringInfo t = new StringInfo(s); width = 0; for (int i = 0; i < t.LengthInTextElements; i++) { FormattedText one = T(t.SubstringByTextElements(i, 1), f, size); double end = T(t.SubstringByTextElements(0, i + 1), f, size).WidthIncludingTrailingWhitespace, x = end - one.WidthIncludingTrailingWhitespace + i * gap; g.Children.Add(one.BuildGeometry(new Point(x, -one.Baseline))); width = end + i * gap; } g.Freeze(); return g;
        }
    }

    /// <summary>Título gigante. Quebra em duas linhas, equilibra as duas e encolhe até caber.</summary>
    public sealed class Titulo : FrameworkElement
    {
        const double Unit = 100, Gap = -4.7, Lead = .84; string text = ""; double max; readonly int lines; double used; List<Geometry> geo; readonly Dictionary<string, KeyValuePair<Geometry, double>> cache = new Dictionary<string, KeyValuePair<Geometry, double>>();
        public static readonly DependencyProperty CorProperty = DependencyProperty.Register("Cor", typeof(Brush), typeof(Titulo), new FrameworkPropertyMetadata(Brushes.White, FrameworkPropertyMetadataOptions.AffectsRender));
        public Titulo(string t, double size, int maxLines = 1) { max = size; lines = maxLines; HorizontalAlignment = HorizontalAlignment.Left; SetResourceReference(CorProperty, "Text"); Text = t; }
        public string Text { get { return text; } set { if (text == value && value != "") return; text = value ?? ""; InvalidateMeasure(); InvalidateVisual(); AutomationProperties.SetName(this, text); } }
        public Brush Cor { get { return (Brush)GetValue(CorProperty); } set { SetValue(CorProperty, value); } }
        /// <summary>Maior tamanho que a letra pode ter.</summary>
        public double Max { get { return max; } set { if (Math.Abs(max - value) < .5) return; max = value; InvalidateMeasure(); InvalidateVisual(); } }
        /// <summary>Se couber numa linha só com pelo menos este tamanho, não quebra.</summary>
        public double OneLine = double.MaxValue;
        /// <summary>Tamanho que a letra ficou depois de caber.</summary>
        public double Used { get { return used; } }
        KeyValuePair<Geometry, double> L(string s) { KeyValuePair<Geometry, double> r; if (cache.TryGetValue(s, out r)) return r; if (cache.Count > 60) cache.Clear(); double w; Geometry g = Letra.Linha(s, Letra.Titulo, Unit, Gap, out w); return cache[s] = new KeyValuePair<Geometry, double>(g, w); }
        /// <summary>Melhor jeito de dividir as palavras em n linhas: o que deixa a linha mais larga menor.</summary>
        string[] Split(string[] w, int n)
        {
            if (n == 1) return new[] { string.Join(" ", w) }; string[] best = null; double bw = 1e9; for (int i = 1; i <= w.Length - n + 1; i++) { string[] rest = Split(w.Skip(i).ToArray(), n - 1), all = new[] { string.Join(" ", w.Take(i)) }.Concat(rest).ToArray(); double m = all.Max(x => L(x).Value); if (m < bw) { bw = m; best = all; } } return best;
        }
        protected override Size MeasureOverride(Size a)
        {
            string[] w = text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); if (w.Length == 0) { geo = null; used = max; return new Size(0, max * Lead); } if (w.Length > 9) { w = w.Take(9).ToArray(); w[8] += "…"; }
            double aw = double.IsInfinity(a.Width) ? 1e6 : a.Width, ah = double.IsInfinity(a.Height) ? 1e6 : a.Height; string[] pick = null; used = 0; for (int n = 1; n <= Math.Min(lines, w.Length); n++) { if (n == 3 && used > max * .5) break; string[] s = Split(w, n); double z = Math.Min(max, Math.Min(aw / s.Max(x => L(x).Value + 3) * Unit, ah / (n * Lead + .1))); if (z >= used) { used = z; pick = s; } if (n == 1 && used >= OneLine) break; }
            used = Math.Max(9, used); geo = pick.Select(x => L(x).Key).ToList(); return new Size(Math.Min(aw, pick.Max(x => L(x).Value) * used / Unit), used * (Lead * pick.Length + (pick[pick.Length - 1].IndexOfAny("gjpqyçQ,".ToCharArray()) >= 0 ? .13 : 0)));
        }
        protected override void OnRender(DrawingContext d)
        {
            if (geo == null) return; Brush b = Cor; for (int i = 0; i < geo.Count; i++) { double k = used / Unit; MatrixTransform m = new MatrixTransform(k, 0, 0, k, -geo[i].Bounds.X * k, used * (Lead * i + .75)); m.Freeze(); d.PushTransform(m); d.DrawGeometry(b, null, geo[i]); d.Pop(); }
        }
    }

    /// <summary>A palavra klipa (ou outra) em creme, com o rastro vindo da borda esquerda. A letra é vetor; o rastro é uma imagem feita uma vez.</summary>
    public sealed class Logo : FrameworkElement
    {
        public static readonly Brush Creme = Fixed("#FFF4E6"); public static readonly DependencyProperty CorProperty = DependencyProperty.Register("Cor", typeof(Brush), typeof(Logo), new FrameworkPropertyMetadata(Creme, FrameworkPropertyMetadataOptions.AffectsRender)); static Brush Fixed(string s) { Brush b = (Brush)new BrushConverter().ConvertFromString(s); b.Freeze(); return b; }
        /// <summary>Quem fez o Klipa. Mudou aqui, muda em tudo: telas, instalador e propriedades dos arquivos.</summary>
        public const string Autor = "LebrowInc", Pagina = "https://github.com/LebrowInc/klipa";
        /// <summary>O nome de quem fez, com a letra e a luz do Klipa.</summary>
        public static Logo Assinatura() { LinearGradientBrush m = new LinearGradientBrush(Colors.Transparent, Colors.Black, new Point(0, 0), new Point(.15, 0)); m.Freeze(); return new Logo(Autor, 54, 392, 80, 64, 57, .2, 46, .5) { HorizontalAlignment = HorizontalAlignment.Left, IsHitTestVisible = false, OpacityMask = m }.Tinta(); }
        readonly double w, h, x, y, len, k; readonly Geometry g; BitmapSource trail; double made;
        /// <summary>O logo pequeno do alto das janelas.</summary>
        public static Logo Pequeno() { return new Logo("klipa", 36, 168, 60, 64, 43, .2, 30, .5) { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false }.Tinta(); } Logo Tinta() { SetResourceReference(CorProperty, "Brand"); return this; }
        /// <summary>A luz do rastro em faixa: acesa à direita, apagada à esquerda. Barra de progresso da exportação.</summary>
        public static readonly Brush Luz = Luz_(); static Brush Luz_() { LinearGradientBrush b = new LinearGradientBrush { StartPoint = new Point(1, 0), EndPoint = new Point(0, 0) }; string[] c = { "#E0FFC070", "#B0FF5A1E", "#66E0260C", "#008A0C04" }; double[] o = { 0, .14, .42, 1 }; for (int i = 0; i < 4; i++) b.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(c[i]), o[i])); b.Freeze(); return b; }
        /// <summary>O logo gigante da abertura: ocupa a largura toda da janela.</summary>
        public static Logo Gigante() { return new Logo("klipa", 372, 1440, 400, 372, 296, -9, 290, 1); }
        public Logo(string t, double size, double width, double height, double left, double baseline, double gap, double trailLen, double strength) { w = width; h = height; x = left; y = baseline; len = trailLen; k = strength; double z; g = Letra.Linha(t, Letra.Marca, size, gap, out z); AutomationProperties.SetName(this, t); }
        protected override Size MeasureOverride(Size a) { double q = Scale(a.Width, a.Height); return new Size(w * q, h * q); }
        double Scale(double aw, double ah) { return w < 400 ? 1 : Math.Min(double.IsInfinity(aw) ? 1 : aw / w, double.IsInfinity(ah) ? 9 : ah / h); }
        protected override void OnRender(DrawingContext d)
        {
            double q = Scale(ActualWidth, ActualHeight), dpi = VisualTreeHelper.GetDpi(this).DpiScaleX, want = Math.Min(2, w < 400 ? dpi : Math.Max(.6, Math.Ceiling(q * dpi * 4) / 4)); if (trail == null || Math.Abs(made - want) > .01) { trail = Rastro_(want); made = want; } d.PushTransform(new ScaleTransform(q, q)); d.DrawImage(trail, new Rect(0, 0, w, h)); d.PushTransform(new TranslateTransform(x, y)); d.DrawGeometry((Brush)GetValue(CorProperty) ?? Creme, null, g); d.Pop(); d.Pop();
        }
        BitmapSource Rastro_(double s) { return Trail(g, w, h, x, y, len, k, s); }
        public static BitmapSource Trail(Geometry g, double w, double h, double x, double y, double len, double k, double s, bool silver = false)
        {
            int pw = Math.Max(1, (int)Math.Round(w * s)), ph = Math.Max(1, (int)Math.Round(h * s)); DrawingVisual v = new DrawingVisual(); using (DrawingContext d = v.RenderOpen()) { d.PushTransform(new MatrixTransform(s, 0, 0, s, x * s, y * s)); d.DrawGeometry(Brushes.White, null, g); } RenderTargetBitmap r = new RenderTargetBitmap(pw, ph, 96, 96, PixelFormats.Pbgra32); r.Render(v); byte[] b = new byte[pw * ph * 4]; r.CopyPixels(b, pw * 4, 0); Rastro.Acender(b, pw, ph, (float)(len * s), (float)k, (float)(3 * s), silver); BitmapSource o = BitmapSource.Create(pw, ph, 96, 96, PixelFormats.Pbgra32, null, b, pw * 4); o.Freeze(); return o;
        }
        /// <summary>Entra da esquerda, como algo que passou rápido. Uma vez só.</summary>
        public void Entrar() { if (!SystemParameters.ClientAreaAnimation) return; TranslateTransform t = new TranslateTransform(); RenderTransform = t; Duration u = TimeSpan.FromMilliseconds(420); CubicEase e = new CubicEase { EasingMode = EasingMode.EaseOut }; t.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(-260, 0, u) { EasingFunction = e }); BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(180))); }

        /// <summary>O K do ícone. Quanto menor, maior a letra e mais simples o desenho.</summary>
        public static BitmapSource Icone(int n, bool recorder)
        {
            bool s = n < 40; double z; Geometry g = Letra.Linha("k", Letra.Marca, n * (recorder ? (s ? 1 : .9) : s ? .96 : .86), 0, out z); double px = n * (recorder ? (s ? .18 : .22) : s ? .24 : .3), py = n * (recorder ? (s ? .82 : .79) : s ? .81 : .775); DrawingVisual v = new DrawingVisual();
            using (DrawingContext d = v.RenderOpen()) { d.PushClip(new RectangleGeometry(new Rect(0, 0, n, n), n * .22, n * .22)); d.DrawRectangle(Fixed(recorder ? "#FF3D12" : "#0A0606"), null, new Rect(0, 0, n, n)); if (!recorder) d.DrawImage(Trail(g, n, n, px, py, n * (s ? .2 : .3), s ? .55 : 1.1, 1), new Rect(0, 0, n, n)); d.PushTransform(new TranslateTransform(px, py)); d.DrawGeometry(Creme, null, g); d.Pop(); d.Pop(); }
            RenderTargetBitmap r = new RenderTargetBitmap(n, n, 96, 96, PixelFormats.Pbgra32); r.Render(v); r.Freeze(); return r;
        }
    }

    /// <summary>A arte do Klipa: o K em silhueta preta com a luz passando por trás. Prateada em repouso, acesa quando a Live Screen liga.</summary>
    public static class Arte
    {
        static Brush L(double ax, double ay, double bx, double by, params object[] s) { LinearGradientBrush b = new LinearGradientBrush { StartPoint = new Point(ax, ay), EndPoint = new Point(bx, by) }; for (int i = 0; i < s.Length; i += 2) b.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString((string)s[i]), (double)s[i + 1])); b.Freeze(); return b; }
        static Brush Sombra(double ax, double ay, double bx, double by, double k) { LinearGradientBrush b = new LinearGradientBrush(Color.FromArgb(0, 0, 0, 0), Color.FromArgb((byte)(255 * k), 0, 0, 0), new Point(ax, ay), new Point(bx, by)); b.Freeze(); return b; }
        /// <param name="size">altura da letra</param><param name="x">início da letra</param><param name="y">linha de base</param><param name="force">força da luz</param><param name="low">quanto escurece embaixo, para o texto ler bem</param><param name="right">quanto escurece à direita</param>
        public static BitmapSource K(int w, int h, double size, double x, double y, bool on, double force = 1, double low = 0, double right = 0, Brush back = null)
        {
            double z; Geometry g = Letra.Linha("k", Letra.Marca, size, 0, out z); BitmapSource t = Logo.Trail(g, w, h, x, y, size * .62, force, 1, !on); DrawingVisual v = new DrawingVisual(); using (DrawingContext d = v.RenderOpen())
            {
                Rect all = new Rect(0, 0, w, h); d.DrawRectangle(back ?? Brushes.Black, null, all); d.DrawImage(t, all); d.PushTransform(new TranslateTransform(x, y)); Pen rim = new Pen(on ? L(0, .3, 1, .5, "#FFFFE9C4", 0.0, "#FFFF9A4A", .35, "#40FFB070", 1.0) : L(0, .3, 1, .5, "#FFFFFFFF", 0.0, "#FFA9ACB6", .35, "#38C8CCD6", 1.0), Math.Max(1, size / 420)); rim.Freeze(); d.DrawGeometry(L(0, 1, 1, 0, "#FF000000", 0.0, "#FF060607", .5, on ? "#FF1B1210" : "#FF17181B", 1.0), rim, g); d.Pop(); if (low > 0) d.DrawRectangle(Sombra(0, .34, 0, .74, low), null, all); if (right > 0) d.DrawRectangle(Sombra(.5, 0, .66, 0, right), null, all);
            }
            RenderTargetBitmap r = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32); r.Render(v); r.Freeze(); return r;
        }
        /// <summary>O K com luz também em volta: num fundo todo preto, metade dos filtros e efeitos não teria onde aparecer.</summary>
        /// <param name="fria">fundo azulado atrás do K aceso: com quente e frio juntos dá para ver o que cada filtro faz</param>
        public static BitmapSource Amostra(bool fria = false, int q = 1)
        {
            if (fria) return K(384 * q, 216 * q, 196 * q, 104 * q, 172 * q, true, 1, 0, 0, L(.2, 0, 1, 1, "#FF7B3A20", 0.0, "#FF8FA3B4", .42, "#FF3F6B74", .72, "#FF1C3038", 1.0)); RadialGradientBrush b = new RadialGradientBrush { GradientOrigin = new Point(.42, .5), Center = new Point(.42, .5), RadiusX = .85, RadiusY = .95 }; b.GradientStops.Add(new GradientStop(Color.FromRgb(0xC2, 0x4A, 0x16), 0)); b.GradientStops.Add(new GradientStop(Color.FromRgb(0x7C, 0x22, 0x0C), .45)); b.GradientStops.Add(new GradientStop(Color.FromRgb(0x2A, 0x0B, 0x08), 1)); b.Freeze(); return K(384 * q, 216 * q, 196 * q, 104 * q, 172 * q, true, 1, 0, 0, b);
        }
        /// <summary>A mesma imagem em quadradões de n pontos: mostra o que uma resolução menor perde.</summary>
        public static BitmapSource Mosaico(BitmapSource s, int n)
        {
            int w = s.PixelWidth, h = s.PixelHeight; byte[] b = new byte[w * h * 4]; s.CopyPixels(b, w * 4, 0); for (int y = 0; y < h; y += n) for (int x = 0; x < w; x += n) { int x1 = Math.Min(w, x + n), y1 = Math.Min(h, y + n), c = (x1 - x) * (y1 - y), r = 0, g = 0, a = 0; for (int j = y; j < y1; j++) for (int i = x; i < x1; i++) { int p = (j * w + i) * 4; a += b[p]; g += b[p + 1]; r += b[p + 2]; } for (int j = y; j < y1; j++) for (int i = x; i < x1; i++) { int p = (j * w + i) * 4; b[p] = (byte)(a / c); b[p + 1] = (byte)(g / c); b[p + 2] = (byte)(r / c); } } BitmapSource o = BitmapSource.Create(w, h, 96, 96, PixelFormats.Pbgra32, null, b, w * 4); o.Freeze(); return o;
        }
        static readonly Dictionary<string, BitmapSource[]> prontas = new Dictionary<string, BitmapSource[]>();
        /// <summary>Desenha fora da janela e entrega pronto, para nada travar. Com keep, repetir a mesma arte sai na hora.</summary>
        public static void Pedir(string key, bool keep, Func<BitmapSource[]> make, Action<BitmapSource[]> done)
        {
            BitmapSource[] r; if (prontas.TryGetValue(key, out r)) { done(r); return; } Dispatcher ui = Dispatcher.CurrentDispatcher; Thread t = new Thread(delegate ()
            {
                BitmapSource[] x = null; try { x = make(); } catch (Exception) { /* sem a arte, fica o fundo preto */ } Dispatcher.CurrentDispatcher.InvokeShutdown(); ui.BeginInvoke(new Action(delegate { if (x == null) return; if (keep) prontas[key] = x; done(x); }));
            }); t.IsBackground = true; t.SetApartmentState(ApartmentState.STA); t.Start();
        }
        public static void Soltar() { prontas.Clear(); }
    }

    /// <summary>Imagem que enche a janela, escurecida embaixo e em cima para o texto branco sempre ler bem. Trocar de imagem é uma passagem suave.</summary>
    public sealed class Fundo : Grid
    {
        Image now; string key = "";
        static Brush G(double angle, params double[] s) { LinearGradientBrush b = new LinearGradientBrush { StartPoint = angle == 0 ? new Point(0, 1) : angle == 180 ? new Point(0, 0) : new Point(1, 0), EndPoint = angle == 0 ? new Point(0, 0) : angle == 180 ? new Point(0, 1) : new Point(0, 0) }; for (int i = 0; i < s.Length; i += 2) b.GradientStops.Add(new GradientStop(Color.FromArgb((byte)s[i], 0, 0, 0), s[i + 1])); b.Freeze(); return b; }
        /// <param name="shade">escurece em cima, embaixo e à direita</param>
        public Fundo(bool shade = true) { ClipToBounds = true; IsHitTestVisible = false; Background = Brushes.Black; if (shade) foreach (Brush b in new[] { G(0, 255, .02, 176, .24, 0, .58), G(180, 187, 0, 0, .16), G(270, 130, 0, 0, .3) }) Children.Add(new Border { Background = b }); }
        public string Key { get { return key; } }
        public void Mostrar(string k, ImageSource s)
        {
            if (k == key) return; bool first = key == ""; key = k; Image old = now; now = s == null ? null : new Image { Source = s, Stretch = Stretch.UniformToFill, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; if (now != null) { RenderOptions.SetBitmapScalingMode(now, BitmapScalingMode.HighQuality); Children.Insert(old == null ? 0 : 1, now); }
            if (first || !SystemParameters.ClientAreaAnimation || !IsVisible) { if (old != null) Children.Remove(old); return; } DoubleAnimation a = now != null ? new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(350)) : new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(350)); a.FillBehavior = FillBehavior.Stop; a.Completed += delegate { if (old != null) Children.Remove(old); }; Image who = now ?? old; if (who != null) who.BeginAnimation(OpacityProperty, a);
        }
    }

    /// <summary>Capa de um vídeo, a mesma que o Windows mostra na pasta.</summary>
    public static class Cover
    {
        [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IFactory { [PreserveSig] int GetImage(SZ s, int flags, out IntPtr bmp); }
        [StructLayout(LayoutKind.Sequential)] struct SZ { public int W, H; }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHCreateItemFromParsingName(string p, IntPtr b, ref Guid i, [MarshalAs(UnmanagedType.Interface)] out IFactory f);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr h);
        /// <summary>O ícone de um programa.</summary>
        public static BitmapSource Icon(string path, int size) { return Of(path, size, size, 0x1 | 0x4); }
        /// <summary>Pode demorar: chame fora da thread da janela.</summary>
        public static BitmapSource Of(string path, int w, int h, int how = 0x1 | 0x8)
        {
            IFactory f; Guid g = new Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"); if (SHCreateItemFromParsingName(path, IntPtr.Zero, ref g, out f) < 0) return null; IntPtr b = IntPtr.Zero;
            try { if (f.GetImage(new SZ { W = w, H = h }, how, out b) < 0) return null; BitmapSource s = Imaging.CreateBitmapSourceFromHBitmap(b, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()); s.Freeze(); return s; } finally { if (b != IntPtr.Zero) DeleteObject(b); Marshal.ReleaseComObject(f); }
        }
    }
}

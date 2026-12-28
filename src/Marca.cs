// O visual do Klipa, usado pelos dois programas e pelo instalador: letras, o K dobrado, a luz do fundo, título, fundo com imagem e capas dos vídeos.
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
        /// <summary>Texto corrido de título.</summary>
        public static TextBlock Larga(string s, double size, string color) { TextBlock t = new TextBlock { Text = s, FontFamily = Texto, FontWeight = FontWeights.SemiBold, FontSize = size, TextTrimming = TextTrimming.CharacterEllipsis }; t.SetResourceReference(TextBlock.ForegroundProperty, color); return t; }
        static FormattedText T(string s, FontFamily f, double size, FontWeight p) { return new FormattedText(s, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, Tipo(f, FontStyles.Normal, p), size, Brushes.Black, null, TextFormattingMode.Ideal, 1); }
        /// <summary>Uma linha com o espaço entre letras escolhido. A linha de base fica em y = 0.</summary>
        public static Geometry Linha(string s, FontFamily f, double size, double gap, out double width, FontWeight? peso = null)
        {
            FontWeight p = peso ?? FontWeights.Normal; GeometryGroup g = new GeometryGroup { FillRule = FillRule.Nonzero }; StringInfo t = new StringInfo(s); width = 0; for (int i = 0; i < t.LengthInTextElements; i++) { FormattedText one = T(t.SubstringByTextElements(i, 1), f, size, p); double end = T(t.SubstringByTextElements(0, i + 1), f, size, p).WidthIncludingTrailingWhitespace, x = end - one.WidthIncludingTrailingWhitespace + i * gap; g.Children.Add(one.BuildGeometry(new Point(x, -one.Baseline))); width = end + i * gap; } g.Freeze(); return g;
        }
    }

    /// <summary>Título gigante. Quebra em duas linhas, equilibra as duas e encolhe até caber.</summary>
    public sealed class Titulo : FrameworkElement
    {
        const double Unit = 100, Gap = -5, Lead = .92; string text = ""; double max; readonly int lines; double used; List<Geometry> geo; readonly Dictionary<string, KeyValuePair<Geometry, double>> cache = new Dictionary<string, KeyValuePair<Geometry, double>>();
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
        KeyValuePair<Geometry, double> L(string s) { KeyValuePair<Geometry, double> r; if (cache.TryGetValue(s, out r)) return r; if (cache.Count > 60) cache.Clear(); double w; Geometry g = Letra.Linha(s, Letra.Texto, Unit, Gap, out w, FontWeights.SemiBold); return cache[s] = new KeyValuePair<Geometry, double>(g, w); }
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

    /// <summary>A bandeirinha de um momento marcado: um risco fino com a ponta em cima. A mesma na fita, no corte e no Editor.</summary>
    public static class Bandeira
    {
        /// <summary>O roxo do Recorder marca os momentos em todo lugar.</summary>
        public static readonly Brush Cor = Dobra.B("#9A6BFF"), Aceso = Dobra.B("#C9B2FF");
        static readonly Brush shade = Shade(); static Brush Shade() { Brush b = new SolidColorBrush(Color.FromArgb(120, 0, 0, 0)); b.Freeze(); return b; } static readonly Geometry tip = Tip(); static Geometry Tip() { StreamGeometry g = new StreamGeometry(); using (StreamGeometryContext c = g.Open()) { c.BeginFigure(new Point(-1, 0), true, true); c.LineTo(new Point(13, 0), true, false); c.LineTo(new Point(9, 6), true, false); c.LineTo(new Point(13, 12), true, false); c.LineTo(new Point(-1, 12), true, false); } g.Freeze(); return g; }
        public static void Draw(DrawingContext d, double x, double y, double h, bool lit) { x = Math.Round(x); Brush b = lit ? Aceso : Cor; d.DrawRectangle(shade, null, new Rect(x - 2, y, 4, h)); d.DrawRectangle(b, null, new Rect(x - 1, y, 2, h)); d.PushTransform(new TranslateTransform(x, y)); d.DrawGeometry(shade, new Pen(shade, 2), tip); d.DrawGeometry(b, null, tip); d.Pop(); }
    }

    /// <summary>O K do Klipa: uma fita dobrada em três chapas. O braço de baixo é o avesso dela, por isso é mais apagado.</summary>
    public static class Dobra
    {
        public static Brush G(double ax, double ay, double bx, double by, params object[] s) { LinearGradientBrush b = new LinearGradientBrush { StartPoint = new Point(ax, ay), EndPoint = new Point(bx, by) }; for (int i = 0; i < s.Length; i += 2) b.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString((string)s[i + 1]), Convert.ToDouble(s[i]))); b.Freeze(); return b; }
        /// <summary>O canto de cima, à esquerda, mais calmo.</summary>
        public static Brush Canto(bool dark) { byte v = dark ? (byte)0 : (byte)244; RadialGradientBrush b = new RadialGradientBrush { Center = new Point(.24, .14), GradientOrigin = new Point(.24, .14), RadiusX = .62, RadiusY = .7 }; b.GradientStops.Add(new GradientStop(Color.FromArgb(dark ? (byte)185 : (byte)110, v, v, v), 0)); b.GradientStops.Add(new GradientStop(Color.FromArgb(dark ? (byte)120 : (byte)60, v, v, v), .5)); b.GradientStops.Add(new GradientStop(Color.FromArgb(0, v, v, v), 1)); b.Freeze(); return b; }
        public static Brush B(string c) { Brush b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(c)); b.Freeze(); return b; }
        // haste, braço de baixo e braço de cima, na ordem em que são pintados
        public static readonly Brush[] Aco = { G(0, 0, 1, .5, 0, "#FFFFFF", .3, "#D6D8DD", .55, "#80838B", .7, "#C4C7CD", .86, "#55585F", 1, "#1D1E21"), G(0, 0, 1, .8, 0, "#0C0D0E", .3, "#2C2E32", .62, "#70737B", .8, "#A7AAB2", 1, "#4A4D54"), G(1, 0, .05, 1, 0, "#FFFFFF", .45, "#F1F2F4", 1, "#B4B7BF") },
            Chapado = { B("#D3D5DA"), B("#7C8088"), B("#FFFFFF") }, Branco = { B("#FFFFFF"), B("#A8FFFFFF"), B("#FFFFFF") }, Gelo = { G(0, 0, 1, 1, 0, "#4CFFFFFF", 1, "#0CFFFFFF"), G(0, 0, 1, 1, 0, "#0AFFFFFF", 1, "#26FFFFFF"), G(1, 0, 0, 1, 0, "#6AFFFFFF", 1, "#1AFFFFFF") };
        static Geometry P(params double[] p) { StreamGeometry g = new StreamGeometry(); using (StreamGeometryContext c = g.Open()) { c.BeginFigure(new Point(p[0], p[1]), true, true); for (int i = 2; i < p.Length; i += 2) c.LineTo(new Point(p[i], p[i + 1]), true, false); } g.Freeze(); return g; }
        /// <summary>Largura do K para uma altura de 1.</summary>
        public const double Largo = 89 / 90.0;
        public static Geometry[] Chapas(double x, double y, double h) { double u = h / 90, m = y + h / 2, t = x + 28 * u, s = 25 * u, a = 36 * u; return new[] { P(x, y, x + 30 * u, y, x + 30 * u, y + h, x, y + h), P(t, m, t + a, m, t + a + s, y + h, t + s, y + h), P(t + s, y, t + s + a, y, t + a, m, t, m) }; }
        public static void K(DrawingContext d, double x, double y, double h, Brush[] cor, Pen aro = null) { Geometry[] g = Chapas(x, y, h); for (int i = 0; i < 3; i++) d.DrawGeometry(cor[i], aro, g[i]); }
    }

    /// <summary>O K em movimento: a haste sobe, os dois braços se desdobram do meio e uma luz passa.</summary>
    public sealed class KVivo : FrameworkElement
    {
        static readonly DependencyProperty FaseProperty = DependencyProperty.Register("Fase", typeof(double), typeof(KVivo), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender)), LuzProperty = DependencyProperty.Register("Luz", typeof(double), typeof(KVivo), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));
        static double Parte(double f, double a, double b) { double t = Math.Max(0, Math.Min(1, (f - a) / (b - a))); return 1 - Math.Pow(1 - t, 3); }
        protected override void OnRender(DrawingContext d)
        {
            double h = Math.Min(ActualHeight, ActualWidth), x = (ActualWidth - h * 89 / 90) / 2, y = (ActualHeight - h) / 2, f = (double)GetValue(FaseProperty), l = (double)GetValue(LuzProperty); Geometry[] g = Dobra.Chapas(x, y, h); double[] q = { Parte(f, 0, .5), Parte(f, .5, 1), Parte(f, .25, .75) }, eixo = { y + h, y + h / 2, y + h / 2 };
            for (int i = 0; i < 3; i++) if (q[i] > .001) { d.PushTransform(new ScaleTransform(1, q[i], 0, eixo[i])); d.DrawGeometry(Dobra.Aco[i], null, g[i]); d.Pop(); }
            if (l <= 0 || l >= 1) return; double c = -.4 + 1.8 * l; LinearGradientBrush b = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, .5) }; b.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 255, 255), c - .22)); b.GradientStops.Add(new GradientStop(Color.FromArgb(235, 255, 255, 255), c)); b.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 255, 255), c + .22)); GeometryGroup t = new GeometryGroup { FillRule = FillRule.Nonzero }; foreach (Geometry e in g) t.Children.Add(e); d.DrawGeometry(b, null, t);
        }
        static DoubleAnimationUsingKeyFrames Linha(double total, params double[] p) { DoubleAnimationUsingKeyFrames k = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(total) }; for (int i = 0; i < p.Length; i += 2) k.KeyFrames.Add(new LinearDoubleKeyFrame(p[i + 1], KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(p[i])))); return k; }
        /// <summary>Desdobra uma vez, a luz passa, e avisa.</summary>
        public void Abre(Action depois) { if (!SystemParameters.ClientAreaAnimation) { Parado(); Dispatcher.BeginInvoke(DispatcherPriority.Background, depois); return; } DoubleAnimationUsingKeyFrames a = Linha(1500, 0, 0, 200, 0, 1000, 1, 1500, 1); a.Completed += delegate { depois(); }; BeginAnimation(LuzProperty, Linha(1500, 0, 0, 850, 0, 1450, 1)); BeginAnimation(FaseProperty, a); }
        /// <summary>Já aberto, a luz passa, dobra e desdobra, sem parar: é o andamento.</summary>
        public void Repete() { if (!SystemParameters.ClientAreaAnimation) { Parado(); return; } DoubleAnimationUsingKeyFrames f = Linha(2600, 0, 1, 1000, 1, 1600, 0, 1800, 0, 2600, 1), l = Linha(2600, 0, 0, 200, 0, 900, 1, 2600, 1); f.RepeatBehavior = l.RepeatBehavior = RepeatBehavior.Forever; BeginAnimation(FaseProperty, f); BeginAnimation(LuzProperty, l); }
        public void Parado() { BeginAnimation(FaseProperty, null); BeginAnimation(LuzProperty, null); SetValue(FaseProperty, 1.0); }
        /// <summary>Para num ponto do movimento: só para as fotos de teste.</summary>
        public void Congela(double fase, double luz) { BeginAnimation(FaseProperty, null); BeginAnimation(LuzProperty, null); SetValue(FaseProperty, fase); SetValue(LuzProperty, luz); }
    }

    /// <summary>O nome do Klipa, com o K dobrado na frente, ou outro nome na mesma letra.</summary>
    public sealed class Logo : FrameworkElement
    {
        public static readonly Brush Claro = Brushes.White; public static readonly DependencyProperty CorProperty = DependencyProperty.Register("Cor", typeof(Brush), typeof(Logo), new FrameworkPropertyMetadata(Claro, FrameworkPropertyMetadataOptions.AffectsRender));
        /// <summary>Quem fez o Klipa. Mudou aqui, muda em tudo: telas, instalador e propriedades dos arquivos.</summary>
        public const string Autor = "LebrowInc", Pagina = "https://github.com/LebrowInc/klipa", Ideias = Pagina + "/issues/new?template=2-ideia.yml";
        readonly double w, h, x, y, cap, q, at; readonly bool k; readonly Geometry g;
        /// <param name="k">a primeira letra é o K dobrado</param><param name="cap">altura das letras altas</param><param name="x">espaço dos dois lados</param><param name="y">espaço em cima</param>
        public Logo(string t, bool k, double cap, double x, double y, double h)
        {
            this.k = k; this.cap = cap; this.x = x; this.y = y; this.h = h; string s = k ? t.Substring(1) : t; double z = 0, one; if (s != "") { g = Letra.Linha(s, Letra.Titulo, 100, -4.7, out z); q = cap / -Letra.Linha("l", Letra.Titulo, 100, 0, out one).Bounds.Top; } at = k ? cap * (Dobra.Largo + .155) - (g == null ? 0 : g.Bounds.X * q) : 0; w = x * 2 + (g == null ? cap * Dobra.Largo : at + g.Bounds.Right * q); IsHitTestVisible = false; HorizontalAlignment = HorizontalAlignment.Left; VerticalAlignment = VerticalAlignment.Top; SetResourceReference(CorProperty, "Brand"); AutomationProperties.SetName(this, t);
        }
        /// <summary>O logo pequeno do alto das janelas.</summary>
        public static Logo Pequeno() { return new Logo("Klipa", true, 20, 24, 20, 60); }
        /// <summary>Só o K, para o menu.</summary>
        public static Logo Letra_(double cap) { return new Logo("K", true, cap, 0, 0, cap); }
        /// <summary>O nome de quem fez, com a letra do Klipa.</summary>
        public static Logo Assinatura() { return new Logo(Autor, false, 28, 0, 8, 48); }
        /// <summary>Barra de progresso da exportação: a luz do Klipa, acesa na ponta.</summary>
        public static readonly Brush Luz = Dobra.G(1, 0, 0, 0, 0, "#F4F6FBFF", .1, "#B4C2C9DA", .45, "#5C8F98AD", 1, "#103C4354");
        protected override Size MeasureOverride(Size a) { return new Size(w, h); }
        protected override void OnRender(DrawingContext d)
        {
            Brush c = (Brush)GetValue(CorProperty) ?? Claro; if (k) { Geometry[] p = Dobra.Chapas(x, y, cap); d.DrawGeometry(c, null, p[0]); d.PushOpacity(.56); d.DrawGeometry(c, null, p[1]); d.Pop(); d.DrawGeometry(c, null, p[2]); } if (g == null) return; d.PushTransform(new MatrixTransform(q, 0, 0, q, x + at, y + cap)); d.DrawGeometry(c, null, g); d.Pop();
        }

        /// <summary>O K do ícone. Quanto menor, maior a letra e mais simples o desenho.</summary>
        public static BitmapSource Icone(int n, bool recorder)
        {
            bool s = n < 40; double z = n * (s ? .66 : .58), px = (n - z * Dobra.Largo) / 2, py = (n - z) / 2; if (s) { z = Math.Round(z / 2) * 2; px = Math.Round((n - z * Dobra.Largo) / 2); py = Math.Round((n - z) / 2); } DrawingVisual v = new DrawingVisual();
            using (DrawingContext d = v.RenderOpen()) { Rect all = new Rect(0, 0, n, n); d.PushClip(new RectangleGeometry(all, n * .22, n * .22)); d.DrawRectangle(recorder ? Dobra.G(0, 0, 1, 1, 0, "#9A6BFF", 1, "#5420DB") : Dobra.G(0, 0, 1, 1, 0, "#26282D", .5, "#0B0C0E", 1, "#000000"), null, all); Dobra.K(d, px, py, z, recorder ? Dobra.Branco : s ? Dobra.Chapado : Dobra.Aco); d.Pop(); }
            RenderTargetBitmap r = new RenderTargetBitmap(n, n, 96, 96, PixelFormats.Pbgra32); r.Render(v); r.Freeze(); return r;
        }
    }

    /// <summary>A arte do Klipa: feixes de luz desfocados na diagonal e o K de vidro na frente deles. Prateada em repouso, laranja gravando.</summary>
    public static class Arte
    {
        // ---- a luz: cada feixe é centro x, centro y, largura, comprimento e força, todos no mesmo ângulo do braço do K ----
        const double Seno = .4848, Cosseno = .8746; const int N = 1024;
        static readonly byte[] fria = Rampa(false, "#000000 0 #14171E .12 #343A48 .3 #7D869B .55 #C3CAD9 .78 #FFFFFF 1"), quente = Rampa(false, "#000000 0 #240602 .1 #5E1305 .28 #C42A08 .52 #FF5A2A .78 #FFC4A6 1"),
            /* no tema claro a luz cobre em vez de somar */ friaClara = Rampa(true, "#00FFFFFF 0 #38FFFFFF .2 #99FFFFFF .5 #E6FFFFFF .8 #FFFFFFFF 1"), quenteClara = Rampa(true, "#00FFB794 0 #33FFC4A6 .16 #8CFF9C6E .42 #D9FF6B33 .7 #F5FF5A1F 1");
        static byte[] Rampa(bool cobre, string s) { string[] p = s.Split(' '); byte[] r = new byte[(N + 1) * 4]; for (int i = 0; i <= N; i++) { double v = i / (double)N; int k = 2; while (k < p.Length - 2 && v > Num(p[k + 1])) k += 2; Color a = (Color)ColorConverter.ConvertFromString(p[k - 2]), b = (Color)ColorConverter.ConvertFromString(p[k]); double t = (v - Num(p[k - 1])) / (Num(p[k + 1]) - Num(p[k - 1])); double f = cobre ? (a.A + (b.A - a.A) * t) / 255 : 1; int o = i * 4; r[o] = (byte)((a.B + (b.B - a.B) * t) * f); r[o + 1] = (byte)((a.G + (b.G - a.G) * t) * f); r[o + 2] = (byte)((a.R + (b.R - a.R) * t) * f); r[o + 3] = cobre ? (byte)(255 * f) : Math.Max(r[o], Math.Max(r[o + 1], r[o + 2])); } return r; }
        static double Num(string s) { return double.Parse(s, CultureInfo.InvariantCulture); }
        /// <summary>Só a luz, transparente onde é escuro.</summary>
        /// <param name="scale">quantos pontos da imagem valem um ponto das medidas dos feixes</param><param name="left">onde a imagem começa, nas medidas dos feixes</param>
        public static BitmapSource Feixes(int w, int h, double scale, double left, bool on, params double[][] f) { return Feixes(w, h, scale, left, on ? quente : fria, f); }
        static BitmapSource Feixes(int w, int h, double scale, double left, byte[] lut, double[][] f)
        {
            byte[] px = new byte[w * h * 4]; System.Threading.Tasks.Parallel.For(0, h, j =>
            {
                uint r = (uint)(j * 7919 + 13); double y = (j + .5) / scale; for (int i = 0; i < w; i++)
                {
                    double x = (i + .5) / scale + left, sum = 0; foreach (double[] b in f) { double dx = x - b[0], dy = y - b[1], u = (dx * Cosseno + dy * Seno) / b[2], v = (dx * Seno - dy * Cosseno) / b[3], e = (u * u + v * v) * .5; if (e < 9) sum += b[4] * Math.Exp(-e); }
                    if (sum < .002) continue; /* um chuvisco bem fraco evita degraus na luz */ r = (uint)((ulong)r * 16807 % 2147483647); double k = (1 - Math.Exp(-sum)) * (.965 + .07 * (r / 2147483647.0)); int o = Math.Min(N, (int)(k * N + r % 97 / 97.0)) * 4, q = (j * w + i) * 4; px[q] = lut[o]; px[q + 1] = lut[o + 1]; px[q + 2] = lut[o + 2]; px[q + 3] = lut[o + 3];
                }
            }); BitmapSource s = BitmapSource.Create(w, h, 96, 96, PixelFormats.Pbgra32, null, px, w * 4); s.Freeze(); return s;
        }
        /// <summary>Os feixes do fundo das telas, na medida de uma janela de 1440 por 880. São duas camadas, que andam em ritmos diferentes.</summary>
        static readonly double[][] perto = { new double[] { 1262, 20, 62, 330, 1.7 }, new double[] { 1216, 110, 150, 380, .62 } }, longe = { new double[] { 566, 480, 92, 330, .42 }, new double[] { 500, 560, 210, 420, .16 }, new double[] { 1470, 780, 180, 330, .3 }, new double[] { 96, 930, 170, 260, .2 } };
        public const double Sobra = .1;
        /// <param name="how">prata, ligada, gravando ou mesa, a mais fraca, de onde se trabalha</param><param name="claro">para o tema claro</param>
        public static BitmapSource[] Fundos(string how, bool claro = false) { bool on = how == "gravando"; double k = how == "mesa" ? .46 : how == "prata" ? .72 : 1.1; if (claro) k = Math.Max(.8, k); byte[] on_ = claro ? on ? quenteClara : friaClara : on ? quente : fria; return new[] { perto, longe }.Select(l => Feixes(864, 440, .5, -144, on_, l.Select(b => new[] { b[0], b[1], b[2], b[3], b[4] * k }).ToArray())).ToArray(); }

        static Brush L(double ax, double ay, double bx, double by, params object[] s) { LinearGradientBrush b = new LinearGradientBrush { StartPoint = new Point(ax, ay), EndPoint = new Point(bx, by) }; for (int i = 0; i < s.Length; i += 2) b.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString((string)s[i]), (double)s[i + 1])); b.Freeze(); return b; }
        static Brush Sombra(double ax, double ay, double bx, double by, double k) { LinearGradientBrush b = new LinearGradientBrush(Color.FromArgb(0, 0, 0, 0), Color.FromArgb((byte)(255 * k), 0, 0, 0), new Point(ax, ay), new Point(bx, by)); b.Freeze(); return b; }
        /// <param name="tall">altura do K</param><param name="x">começo do K</param><param name="y">alto do K</param><param name="force">força da luz</param><param name="low">quanto escurece embaixo, para o texto ler bem</param><param name="right">quanto escurece à direita</param><param name="solid">K de metal em vez de vidro</param>
        public static BitmapSource K(int w, int h, double tall, double x, double y, bool on, double force = 1, double low = 0, double right = 0, Brush back = null, bool solid = false)
        {
            double cx = x + tall * .5, cy = y + tall * .5, k = w > 900 ? .5 : 1; BitmapSource t = Feixes((int)(w * k), (int)(h * k), k, 0, on, new[] { cx + tall * .32, cy - tall * .1, tall * .1, tall * .72, 1.7 * force }, new[] { cx + tall * .22, cy, tall * .26, tall * .8, .6 * force }, new[] { cx - tall * .62, cy + tall * .3, tall * .17, tall * .6, .34 * force }); DrawingVisual v = new DrawingVisual(); using (DrawingContext d = v.RenderOpen())
            {
                Rect all = new Rect(0, 0, w, h); d.DrawRectangle(back ?? Brushes.Black, null, all); d.DrawImage(t, all); Pen rim = new Pen(L(1, 0, 0, 1, "#F0FFFFFF", 0.0, "#5CFFFFFF", .4, "#1EFFFFFF", .7, "#70FFFFFF", 1.0), Math.Max(1, tall / 300)); rim.Freeze(); Dobra.K(d, x, y, tall, solid ? Dobra.Aco : Dobra.Gelo, solid ? null : rim); if (low > 0) d.DrawRectangle(Sombra(0, .34, 0, .74, low), null, all); if (right > 0) d.DrawRectangle(Sombra(.36, 0, .62, 0, right), null, all);
            }
            RenderTargetBitmap r = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32); r.Render(v); r.Freeze(); return r;
        }
        /// <summary>O K com luz também em volta: num fundo todo preto, metade dos filtros e efeitos não teria onde aparecer.</summary>
        /// <param name="fria">fundo azulado atrás da luz laranja: com quente e frio juntos dá para ver o que cada filtro faz</param>
        public static BitmapSource Amostra(bool fria = false, int q = 1)
        {
            if (fria) return K(384 * q, 216 * q, 118 * q, 132 * q, 49 * q, true, .9, 0, 0, L(.2, 0, 1, 1, "#FF7B3A20", 0.0, "#FF8FA3B4", .42, "#FF3F6B74", .72, "#FF1C3038", 1.0), true); RadialGradientBrush b = new RadialGradientBrush { GradientOrigin = new Point(.42, .5), Center = new Point(.42, .5), RadiusX = .85, RadiusY = .95 }; b.GradientStops.Add(new GradientStop(Color.FromRgb(0xC2, 0x4A, 0x16), 0)); b.GradientStops.Add(new GradientStop(Color.FromRgb(0x7C, 0x22, 0x0C), .45)); b.GradientStops.Add(new GradientStop(Color.FromRgb(0x2A, 0x0B, 0x08), 1)); b.Freeze(); return K(384 * q, 216 * q, 118 * q, 132 * q, 49 * q, true, .9, 0, 0, b, true);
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

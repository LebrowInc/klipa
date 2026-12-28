// Setas e formas desenhadas pelo Klipa, e as áreas que borram, destacam ou ampliam um pedaço da imagem.
using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Klipa
{
    /// <summary>Forma: Clip.Path é "klipa:forma/nome", Fill é a cor do traço, StrokeW a grossura, Box e BoxAlpha o fundo. Área: Clip.Area numa caixinha de efeito, FilterAmt é a força.
    /// As duas têm tamanho próprio, em parte do quadro (Clip.LW e Clip.LH).</summary>
    public static class Formas
    {
        public const string Pre = "klipa:forma/";
        public static readonly string[][] Todas = { new[] { "seta", "Seta" }, new[] { "curva", "Seta curva" }, new[] { "linha", "Linha" }, new[] { "circulo", "Círculo" }, new[] { "retangulo", "Retângulo" }, new[] { "sublinhado", "Sublinhado" }, new[] { "marca", "Marca-texto" }, new[] { "balao", "Balão" }, new[] { "certo", "Certo" }, new[] { "errado", "Errado" }, new[] { "estrela", "Estrela" } };
        public static readonly string[][] Areas = { new[] { "borrar", "Desfocar área", "Força" }, new[] { "pixel", "Pixelar área", "Tamanho do pixel" }, new[] { "destaque", "Destacar área", "Escurecer em volta" }, new[] { "lupa", "Ampliar área", "Aumento" } };
        public static bool TemFundo(string id) { return id == "circulo" || id == "retangulo" || id == "balao" || id == "estrela"; }
        static string Nome(string[][] l, string id) { string[] x = l.FirstOrDefault(q => q[0] == id); return x == null ? "" : x[1]; }

        /// <summary>O quadro pode ser deitado ou em pé: as medidas saem do lado menor, para um círculo nascer redondo.</summary>
        public static Clip Forma(Project p, string id)
        {
            double m = Math.Min(p.W, p.H), w = .42, h = .16; switch (id) { case "curva": w = .36; h = .3; break; case "linha": h = .06; break; case "circulo": case "estrela": case "certo": case "errado": w = h = .32; break; case "retangulo": w = .5; h = .3; break; case "sublinhado": w = .5; h = .09; break; case "marca": w = .5; h = .12; break; case "balao": w = .46; h = .32; break; }
            /* nasce sem animação: no começo dela ainda não haveria nada para ver nem arrastar */ return new Clip { Kind = MediaKind.Image, Path = Pre + id, Name = Nome(Todas, id), Dur = 3, SrcW = 100, SrcH = 100, LW = w * m / p.W, LH = h * m / p.H, Fill = id == "marca" ? "#FFE14D" : id == "balao" ? "#14161A" : "#FFFFFF", Box = "#FFFFFF", BoxAlpha = id == "balao" ? 1 : 0, StrokeW = .5, Shadow = .5 };
        }
        public static Clip Area(Project p, string id)
        {
            double m = Math.Min(p.W, p.H), w = id == "destaque" ? .7 : .4, h = .4; return new Clip { Kind = MediaKind.Effect, Fit = FitMode.Preencher, Area = id, Name = Nome(Areas, id), Dur = 4, LW = w * m / p.W, LH = h * m / p.H, Corner = id == "lupa" ? 1 : id == "destaque" ? .12 : .08, FilterAmt = id == "lupa" ? .35 : id == "destaque" ? .65 : id == "pixel" ? .35 : .7, StrokeW = id == "lupa" ? .4 : 0, Stroke = "#FFFFFF" };
        }

        static Pen P(Brush b, double t) { return new Pen(b, t) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }; }
        static Geometry Traco(string s) { return Geometry.Parse(s); }
        static string N(double v) { return v.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture); }
        /// <summary>As linhas da forma numa caixa de w por h, com o traço de grossura t inteiro dentro dela.</summary>
        static Geometry Linhas(string id, double w, double h, double t, double round)
        {
            double e = t / 2 + 1, x0 = Math.Min(e, w / 2), y0 = Math.Min(e, h / 2), x1 = w - x0, y1 = h - y0, cx = w / 2, cy = h / 2; switch (id)
            {
                case "seta": { double a = Math.Max(1, cy - y0), l = Math.Min(a * 1.15, (x1 - x0) * .6); return Traco("M" + N(x0) + "," + N(cy) + " L" + N(x1) + "," + N(cy) + " M" + N(x1 - l) + "," + N(cy - a) + " L" + N(x1) + "," + N(cy) + " L" + N(x1 - l) + "," + N(cy + a)); }
                case "curva":
                    {
                        double s = Math.Min(x1 - x0, y1 - y0), l = s * .34, tx = x1 - l * .72; /* sai de baixo à esquerda e chega apontando para cima */ return Traco("M" + N(x0) + "," + N(y1) + " C" + N(x0 + (tx - x0) * .62) + "," + N(y1) + " " + N(tx) + "," + N(y0 + (y1 - y0) * .72) + " " + N(tx) + "," + N(y0) + " M" + N(tx - l * .72) + "," + N(y0 + l * .82) + " L" + N(tx) + "," + N(y0) + " L" + N(tx + l * .72) + "," + N(y0 + l * .82));
                    }
                case "linha": return Traco("M" + N(x0) + "," + N(cy) + " L" + N(x1) + "," + N(cy));
                case "circulo": return new EllipseGeometry(new Point(cx, cy), Math.Max(.5, cx - x0), Math.Max(.5, cy - y0));
                case "retangulo": { double r = round * Math.Min(x1 - x0, y1 - y0) / 2; return new RectangleGeometry(new Rect(x0, y0, Math.Max(1, x1 - x0), Math.Max(1, y1 - y0)), r, r); }
                case "sublinhado": return Traco("M" + N(x0) + "," + N(y0 + (y1 - y0) * .45) + " C" + N(w * .3) + "," + N(y0) + " " + N(w * .7) + "," + N(y0) + " " + N(x1) + "," + N(y0 + (y1 - y0) * .2) + " C" + N(w * .75) + "," + N(y0 + (y1 - y0) * .45) + " " + N(w * .5) + "," + N(y0 + (y1 - y0) * .7) + " " + N(w * .32) + "," + N(y1));
                case "marca": return Traco("M" + N(w * .012) + "," + N(h * .1) + " L" + N(w * .992) + "," + N(h * .02) + " L" + N(w * .985) + "," + N(h * .92) + " L" + N(w * .004) + "," + N(h * .98) + " Z");
                case "balao": { double b = y0 + (y1 - y0) * .8, r = Math.Min((x1 - x0) / 2, (b - y0) / 2) * .62; Func<double, double, string> q = (x, y) => N(x) + "," + N(y); string a = " A" + N(r) + "," + N(r) + " 0 0 1 "; return Traco("M" + q(x0 + r, y0) + " L" + q(x1 - r, y0) + a + q(x1, y0 + r) + " L" + q(x1, b - r) + a + q(x1 - r, b) + " L" + q(x0 + (x1 - x0) * .42, b) + " L" + q(x0 + (x1 - x0) * .2, y1) + " L" + q(x0 + (x1 - x0) * .24, b) + " L" + q(x0 + r, b) + a + q(x0, b - r) + " L" + q(x0, y0 + r) + a + q(x0 + r, y0) + " Z"); }
                case "certo": return Traco("M" + N(x0) + "," + N(y0 + (y1 - y0) * .56) + " L" + N(x0 + (x1 - x0) * .36) + "," + N(y0 + (y1 - y0) * .88) + " L" + N(x1) + "," + N(y0 + (y1 - y0) * .14));
                case "errado": { double k = .09; return Traco("M" + N(x0 + (x1 - x0) * k) + "," + N(y0 + (y1 - y0) * k) + " L" + N(x1 - (x1 - x0) * k) + "," + N(y1 - (y1 - y0) * k) + " M" + N(x1 - (x1 - x0) * k) + "," + N(y0 + (y1 - y0) * k) + " L" + N(x0 + (x1 - x0) * k) + "," + N(y1 - (y1 - y0) * k)); }
                default: { string s = ""; for (int i = 0; i < 10; i++) { double a = -Math.PI / 2 + i * Math.PI / 5, q = i % 2 == 0 ? 1 : .46; s += (i == 0 ? "M" : " L") + N(cx + Math.Cos(a) * (cx - x0) * q) + "," + N(cy + Math.Sin(a) * (cy - y0) * q); } return Traco(s + " Z"); }
            }
        }
        /// <param name="unit">o lado menor do quadro, em pontos da imagem que vai ser feita: a grossura sai dele e não muda quando a forma estica</param>
        public static BitmapSource Desenho(Clip c, int w, int h, double unit)
        {
            string id = c.Forma; double t = Math.Max(1, c.StrokeW * .045 * unit), dark = c.Shadow > 0 ? Math.Max(1, t * .22) : 0; t = Math.Min(t, Math.Min(w, h) * .6); Func<string, double, Brush> ink = (s, a) => { float[] q = Compositor.Rgb(s); return new SolidColorBrush(Color.FromArgb((byte)(255 * a), (byte)(q[0] * 255), (byte)(q[1] * 255), (byte)(q[2] * 255))); }; DrawingVisual v = new DrawingVisual(); using (DrawingContext d = v.RenderOpen())
            {
                if (id == "marca") d.DrawGeometry(ink(c.Fill, .5), null, Linhas(id, w, h, 0, 0));
                else { Geometry g = Linhas(id, w, h, t + dark * 2, c.Corner > 0 ? c.Corner : .12); if (TemFundo(id) && c.BoxAlpha > 0) d.DrawGeometry(ink(c.Box, Math.Min(1, c.BoxAlpha)), null, g); if (c.StrokeW > .001) { if (dark > 0) { d.PushOpacity(Math.Min(1, c.Shadow)); d.DrawGeometry(null, P(ink("#000000", .8), t + dark * 2), g); d.Pop(); } d.DrawGeometry(null, P(ink(c.Fill, 1), t), g); } }
            }
            RenderTargetBitmap b = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32); b.Render(v); FormatConvertedBitmap f = new FormatConvertedBitmap(b, PixelFormats.Pbgra32, null, 0); f.Freeze(); return f;
        }
    }
}

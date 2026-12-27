// As imagens de jogo que aparecem no Recorder. São a arte que a loja já guardou neste computador, dos jogos que a pessoa tem: nada é baixado e nada vem dentro do programa.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Klipa
{
    public sealed class Heroi
    {
        public string Nome; public BitmapSource Arte; /* de 0 a 1, onde está o personagem */ public double Foco = .5;
        /// <summary>Um pedaço na proporção pedida, em volta do personagem.</summary>
        public BitmapSource Corta(double ratio) { int w = Arte.PixelWidth, h = Arte.PixelHeight, cw = Math.Min(w, (int)(h * ratio)), ch = Math.Min(h, (int)(cw / ratio)), x = (int)Math.Max(0, Math.Min(w - cw, Foco * w - cw / 2.0)); CroppedBitmap c = new CroppedBitmap(Arte, new Int32Rect(x, (h - ch) / 3, cw, ch)); c.Freeze(); return c; }
    }

    public static class Herois
    {
        /// <summary>Nos testes que fazem fotos para a página do Klipa fica desligado: aquela arte não é nossa.</summary>
        public static bool Fora; static readonly Dictionary<string, Heroi> feitos = new Dictionary<string, Heroi>(StringComparer.OrdinalIgnoreCase);
        static string So(string s) { return new string(s.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray()); }
        public static bool Mesmo(string a, string b) { a = So(a); b = So(b); return a == b || Math.Min(a.Length, b.Length) >= 4 && (a.StartsWith(b) || b.StartsWith(a)); }
        /// <summary>Só jogos conhecidos entram sem a pessoa ter gravado: ninguém quer a biblioteca inteira à mostra.</summary>
        static bool Conhecido(string n) { return Mesmo(n, "Grand Theft Auto") || Acervo.Famosos.Values.Any(f => Mesmo(n, f)); }
        /// <summary>Entrega até n artes na linha da janela, primeiro a do jogo pedido. Lista vazia se não houver nenhuma.</summary>
        /// <param name="exe">programa do jogo, se já se sabe</param><param name="so">só serve a do jogo pedido</param>
        public static void Pedir(string game, string exe, bool so, List<string> not, int n, Action<List<Heroi>> got)
        {
            Dispatcher ui = Dispatcher.CurrentDispatcher; if (Fora) { got(new List<Heroi>()); return; } string[] no = not.ToArray(); ThreadPool.QueueUserWorkItem(delegate
            {
                List<Heroi> r = new List<Heroi>(); try
                {
                    Owned run = string.IsNullOrEmpty(exe) ? null : Acervo.Find(exe); List<Owned> l = Acervo.All().Where(o => o.Hero != "" && !o.Tool && !no.Any(x => Games.Touch(o.Key, x))).ToList(); Func<Owned, bool> me = o => run != null ? o == run : game != "" && Mesmo(o.Name, game);
                    foreach (Owned o in l.Where(o => me(o) || !so && Conhecido(o.Name)).OrderByDescending(me).ThenBy(o => o.Name, StringComparer.CurrentCultureIgnoreCase)) { Heroi h = Abre(o); if (h != null) r.Add(h); if (r.Count == n) break; }
                }
                catch (Exception e) { Log.Write("arte dos jogos", e); }
                ui.BeginInvoke(new Action(() => got(r)));
            });
        }
        static int vez = -1;
        /// <summary>Uma imagem de jogo diferente a cada pedido, já em 16 por 9: a arte dos jogos da pessoa e um quadro de cada vídeo do fundo. Null se não houver nenhuma.</summary>
        public static void Vez(List<string> not, bool videos, Action<BitmapSource> got)
        {
            Dispatcher ui = Dispatcher.CurrentDispatcher; if (Fora) { got(null); return; } string[] no = not.ToArray(); if (vez < 0) vez = new Random().Next(1000); vez++; int at = vez; ThreadPool.QueueUserWorkItem(delegate
            {
                BitmapSource r = null; try
                {
                    List<Func<BitmapSource>> l = new List<Func<BitmapSource>>(); List<string> names = new List<string>(); foreach (Owned o in Acervo.All().Where(o => o.Hero != "" && !o.Tool && !no.Any(x => Games.Touch(o.Key, x)) && Conhecido(o.Name)).OrderBy(o => o.Name, StringComparer.CurrentCultureIgnoreCase)) { Owned k = o; if (names.Any(n => Mesmo(n, o.Name))) continue; names.Add(o.Name); l.Add(() => { Heroi h = Abre(k); return h == null ? null : h.Corta(16 / 9.0); }); }
                    if (videos) foreach (KeyValuePair<string, string> c in Cenas.Tem()) { string f = c.Value; if (!names.Any(n => Mesmo(n, c.Key))) l.Add(() => Quadro_(f)); } for (int i = 0; i < l.Count && r == null; i++) r = l[(at + i) % l.Count]();
                }
                catch (Exception e) { Log.Write("imagem do cartão", e); }
                ui.BeginInvoke(new Action(() => got(r)));
            });
        }
        /// <summary>Um quadro do vídeo, sem as faixas pretas de cinema.</summary>
        static BitmapSource Quadro_(string file) { BitmapSource s = Cover.Of(file, 1280, 720); if (s == null) return null; int w = (int)(s.PixelWidth * .78), h = (int)(s.PixelHeight * .78); CroppedBitmap c = new CroppedBitmap(s, new Int32Rect((s.PixelWidth - w) / 2, (s.PixelHeight - h) / 2, w, h)); c.Freeze(); return c; }
        static Heroi Abre(Owned o)
        {
            lock (feitos)
            {
                Heroi h; if (feitos.TryGetValue(o.Hero, out h)) return h; try { BitmapImage b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.UriSource = new Uri(o.Hero); b.EndInit(); if (b.PixelWidth >= 900 && b.PixelHeight >= 280) h = Veste(o.Name, b); } catch (Exception e) { Log.Write("arte de " + o.Name, e); }
                feitos[o.Hero] = h; return h;
            }
        }
        /// <summary>Tira um pouco da cor, para a arte conversar com a luz prateada, e acha o personagem.</summary>
        public static Heroi Veste(string name, BitmapSource s)
        {
            FormatConvertedBitmap f = new FormatConvertedBitmap(s, PixelFormats.Bgr32, null, 0); int w = f.PixelWidth, h = f.PixelHeight; byte[] b = new byte[w * h * 4]; f.CopyPixels(b, w * 4, 0); const int G = 24; int gw = w / G, gh = h / G; double[] cell = new double[gw * gh];
            for (int y = 0; y < h; y++) for (int x = 0, i = y * w * 4; x < w; x++, i += 4) { double g = .0722 * b[i] + .7152 * b[i + 1] + .2126 * b[i + 2]; if (x < gw * G && y < gh * G) cell[y / G * gw + x / G] += g / (G * G); b[i] = (byte)(g + (b[i] - g) * .62); b[i + 1] = (byte)(g + (b[i + 1] - g) * .62); b[i + 2] = (byte)(g + (b[i + 2] - g) * .62); }
            double[] col = new double[gw]; for (int y = 1; y < gh; y++) for (int x = 1; x < gw; x++) col[x] += Math.Abs(cell[y * gw + x] - cell[y * gw + x - 1]) + Math.Abs(cell[y * gw + x] - cell[(y - 1) * gw + x]);
            int span = Math.Max(1, Math.Min(gw, gh)), best = 0; double top = -1; for (int x = 0; x + span <= gw; x++) { double v = 0; for (int k = 0; k < span; k++) v += col[x + k]; if (v > top) { top = v; best = x; } }
            BitmapSource r = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgr32, null, b, w * 4); r.Freeze(); return new Heroi { Nome = name, Arte = r, Foco = (best + span / 2.0) / gw };
        }
    }
}

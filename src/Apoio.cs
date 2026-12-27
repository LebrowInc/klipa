// O apoio por Pix e o lugar das sugestões. Nada aqui usa a internet: o código é desenhado no próprio computador.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Klipa
{
    /// <summary>O texto de um Pix sem valor preso, no formato do Banco Central ("copia e cola").</summary>
    public static class Pix
    {
        static string F(string id, string v) { return id + v.Length.ToString("00") + v; }
        /// <summary>A conta de conferência do fim do código: CRC-16, polinômio 0x1021, começando em FFFF.</summary>
        public static string Crc(string s) { int c = 0xFFFF; foreach (byte b in Encoding.ASCII.GetBytes(s)) { c ^= b << 8; for (int i = 0; i < 8; i++) c = (c & 0x8000) != 0 ? (c << 1 ^ 0x1021) & 0xFFFF : c << 1 & 0xFFFF; } return c.ToString("X4"); }
        /// <param name="value">em reais; 0 deixa a pessoa escolher no banco</param>
        public static string Code(string key, string name, string city, decimal value) { string s = F("00", "01") + F("26", F("00", "br.gov.bcb.pix") + F("01", key)) + F("52", "0000") + F("53", "986") + (value > 0 ? F("54", value.ToString("0.00", CultureInfo.InvariantCulture)) : "") + F("58", "BR") + F("59", name) + F("60", city) + F("62", F("05", "***")) + "6304"; return s + Crc(s); }
    }

    /// <summary>Desenha um código QR (ISO 18004): bytes, correção média, versões 1 a 10. Basta para um Pix.</summary>
    public static class Qr
    {
        static readonly int[] Ecc = { 0, 10, 16, 26, 18, 24, 16, 18, 22, 22, 26 }, Many = { 0, 1, 1, 1, 2, 2, 4, 4, 4, 5, 5 };
        static int Raw(int v) { int r = (16 * v + 128) * v + 64; if (v >= 2) { int n = v / 7 + 2; r -= (25 * n - 10) * n - 55; if (v >= 7) r -= 36; } return r / 8; }
        static int Mul(int a, int b) { int r = 0; for (int i = 7; i >= 0; i--) { r = r << 1 ^ (r >> 7) * 0x11D; r ^= (b >> i & 1) * a; } return r; }
        /// <summary>Os bytes de correção de um bloco (Reed-Solomon).</summary>
        public static byte[] Rest(byte[] d, int n) { byte[] g = new byte[n], r = new byte[n]; g[n - 1] = 1; int root = 1; for (int i = 0; i < n; i++) { for (int j = 0; j < n; j++) { g[j] = (byte)Mul(g[j], root); if (j + 1 < n) g[j] ^= g[j + 1]; } root = Mul(root, 2); } foreach (byte b in d) { int f = b ^ r[0]; Array.Copy(r, 1, r, 0, n - 1); r[n - 1] = 0; for (int i = 0; i < n; i++) r[i] ^= (byte)Mul(g[i], f); } return r; }
        public static int Format(int mask) { int x = mask, r = x; for (int i = 0; i < 10; i++) r = r << 1 ^ (r >> 9) * 0x537; return (x << 10 | r) ^ 0x5412; }
        public static int Version(int v) { int r = v; for (int i = 0; i < 12; i++) r = r << 1 ^ (r >> 11) * 0x1F25; return v << 12 | r; }
        public static bool Mask(int k, int x, int y) { switch (k) { case 0: return (x + y) % 2 == 0; case 1: return y % 2 == 0; case 2: return x % 3 == 0; case 3: return (x + y) % 3 == 0; case 4: return (x / 3 + y / 2) % 2 == 0; case 5: return x * y % 2 + x * y % 3 == 0; case 6: return (x * y % 2 + x * y % 3) % 2 == 0; default: return ((x + y) % 2 + x * y % 3) % 2 == 0; } }
        /// <summary>Preto é verdadeiro. [coluna, linha], sem a margem branca.</summary>
        public static bool[,] Make(string text)
        {
            byte[] d = Encoding.UTF8.GetBytes(text); int v = 1; while (v <= 10 && (Raw(v) - Ecc[v] * Many[v]) * 8 < 4 + (v < 10 ? 8 : 16) + d.Length * 8) v++; if (v > 10) throw new ArgumentException("Texto grande demais para o código."); int cap = Raw(v) - Ecc[v] * Many[v], size = v * 4 + 17;
            List<bool> bits = new List<bool>(); Action<int, int> put = (x, n) => { for (int i = n - 1; i >= 0; i--) bits.Add((x >> i & 1) != 0); }; put(4, 4); put(d.Length, v < 10 ? 8 : 16); foreach (byte b in d) put(b, 8); put(0, Math.Min(4, cap * 8 - bits.Count)); put(0, (8 - bits.Count % 8) % 8); for (int p = 0xEC; bits.Count < cap * 8; p ^= 0xEC ^ 0x11) put(p, 8); byte[] all = new byte[cap]; for (int i = 0; i < bits.Count; i++) if (bits[i]) all[i / 8] |= (byte)(128 >> i % 8);
            int blocks = Many[v], ecc = Ecc[v], few = blocks - Raw(v) % blocks, len = Raw(v) / blocks - ecc; List<byte[]> data = new List<byte[]>(), fix = new List<byte[]>(); for (int i = 0, at = 0; i < blocks; i++) { byte[] b = new byte[len + (i < few ? 0 : 1)]; Array.Copy(all, at, b, 0, b.Length); at += b.Length; data.Add(b); fix.Add(Rest(b, ecc)); } List<byte> o = new List<byte>(); for (int i = 0; i <= len; i++) foreach (byte[] b in data) if (i < b.Length) o.Add(b[i]); for (int i = 0; i < ecc; i++) foreach (byte[] b in fix) o.Add(b[i]);
            bool[,] m = new bool[size, size], f = new bool[size, size]; Action<int, int, bool> set = (x, y, on) => { if (x >= 0 && y >= 0 && x < size && y < size) { m[x, y] = on; f[x, y] = true; } };
            for (int i = 0; i < size; i++) { set(6, i, i % 2 == 0); set(i, 6, i % 2 == 0); } foreach (int[] c in new[] { new[] { 3, 3 }, new[] { size - 4, 3 }, new[] { 3, size - 4 } }) for (int y = -4; y <= 4; y++) for (int x = -4; x <= 4; x++) { int q = Math.Max(Math.Abs(x), Math.Abs(y)); set(c[0] + x, c[1] + y, q != 2 && q != 4); }
            if (v > 1) { int n = v / 7 + 2, step = (v * 4 + n * 2 + 1) / (n * 2 - 2) * 2; int[] a = new int[n]; a[0] = 6; for (int i = n - 1, p = size - 7; i > 0; i--, p -= step) a[i] = p; for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) if (!(i == 0 && j == 0 || i == 0 && j == n - 1 || i == n - 1 && j == 0)) for (int y = -2; y <= 2; y++) for (int x = -2; x <= 2; x++) set(a[i] + x, a[j] + y, Math.Max(Math.Abs(x), Math.Abs(y)) != 1); }
            Action<int> form = k => { int b = Format(k); Func<int, bool> on = i => (b >> i & 1) != 0; for (int i = 0; i <= 5; i++) set(8, i, on(i)); set(8, 7, on(6)); set(8, 8, on(7)); set(7, 8, on(8)); for (int i = 9; i < 15; i++) set(14 - i, 8, on(i)); for (int i = 0; i < 8; i++) set(size - 1 - i, 8, on(i)); for (int i = 8; i < 15; i++) set(8, size - 15 + i, on(i)); set(8, size - 8, true); }; form(0);
            if (v >= 7) { int b = Version(v); for (int i = 0; i < 18; i++) { bool on = (b >> i & 1) != 0; int p = size - 11 + i % 3, q = i / 3; set(p, q, on); set(q, p, on); } }
            int z = 0; for (int r = size - 1; r >= 1; r -= 2) { if (r == 6) r = 5; for (int k = 0; k < size; k++) for (int j = 0; j < 2; j++) { int x = r - j, y = (r + 1 & 2) == 0 ? size - 1 - k : k; if (!f[x, y] && z < o.Count * 8) { m[x, y] = (o[z >> 3] >> 7 - (z & 7) & 1) != 0; z++; } } }
            bool[,] best = null; int low = int.MaxValue; for (int k = 0; k < 8; k++) { form(k); bool[,] t = (bool[,])m.Clone(); for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) if (!f[x, y] && Mask(k, x, y)) t[x, y] ^= true; int s = Ugly(t, size); if (s < low) { low = s; best = t; } } return best;
        }
        /// <summary>Quanto o desenho atrapalha a câmera: listras, blocos e coisas parecidas com os cantos.</summary>
        static int Ugly(bool[,] m, int n)
        {
            int s = 0, dark = 0; for (int way = 0; way < 2; way++) for (int y = 0; y < n; y++) { int run = 0, line = 0; bool was = false; for (int x = 0; x < n; x++) { bool b = way == 0 ? m[x, y] : m[y, x]; if (way == 0 && b) dark++; if (x > 0 && b == was) { run++; if (run == 5) s += 3; else if (run > 5) s++; } else { was = b; run = 1; } line = line << 1 & 0x7FF | (b ? 1 : 0); if (x >= 10 && (line == 0x5D0 || line == 0x05D)) s += 40; } }
            for (int y = 0; y < n - 1; y++) for (int x = 0; x < n - 1; x++) if (m[x, y] == m[x + 1, y] && m[x, y] == m[x, y + 1] && m[x, y] == m[x + 1, y + 1]) s += 3; return s + Math.Abs(dark * 20 - n * n * 10) / (n * n) * 10;
        }
    }

    /// <summary>O código na tela, sempre preto no branco e em pixels inteiros, para qualquer câmera ler.</summary>
    public sealed class QrView : FrameworkElement
    {
        bool[,] m; readonly double side; public QrView(double s) { side = s; SnapsToDevicePixels = true; AutomationProperties.SetName(this, "Código QR do Pix"); } public void Show(string t) { m = Qr.Make(t); InvalidateVisual(); }
        protected override Size MeasureOverride(Size a) { return new Size(side, side); }
        protected override void OnRender(DrawingContext d)
        {
            d.DrawRoundedRectangle(Brushes.White, null, new Rect(0, 0, side, side), 10, 10); if (m == null) return; int n = m.GetLength(0); double dpi = VisualTreeHelper.GetDpi(this).DpiScaleX, c = Math.Max(1, Math.Floor(side * dpi / (n + 6))) / dpi, o = Math.Round((side - c * n) / 2 * dpi) / dpi; GuidelineSet g = new GuidelineSet(); for (int i = 0; i <= n; i++) { g.GuidelinesX.Add(o + i * c); g.GuidelinesY.Add(o + i * c); }
            d.PushGuidelineSet(g); for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) if (m[x, y]) { int k = x; while (k + 1 < n && m[k + 1, y]) k++; d.DrawRectangle(Brushes.Black, null, new Rect(o + x * c, o + y * c, (k - x + 1) * c, c)); x = k; } d.Pop();
        }
    }

    public static class Apoio
    {
        /// <summary>A chave Pix de quem fez o Klipa. Vazia, o pedido de apoio não aparece em lugar nenhum.</summary>
        public static string Chave = "cb8fb6a1-55b0-4120-8636-da849bc397ad";
        const string Nome = "LEBROWINC", Cidade = "BRASIL"; public static bool On { get { return Chave != ""; } } static string Day(int more) { return DateTime.Today.AddDays(more).ToString("yyyy-MM-dd"); }
        /// <summary>Está na hora de aparecer? No máximo uma vez por dia; "Agora não" descansa um mês.</summary>
        public static bool Due(Settings s) { return On && string.CompareOrdinal(Day(0), s.SupportAfter ?? "") >= 0; }
        static void Rest(Settings s, int days) { s.SupportAfter = Day(days); s.Save(); }
        static readonly decimal[] Vals = { 5, 10, 25, 0 };
        /// <summary>O pedido depois de um vídeo pronto: chega devagar, e some com um clique.</summary>
        public static FrameworkElement Cartao(Settings s, Action<string, bool> say)
        {
            Rest(s, 1); ContentControl box = new ContentControl { Focusable = false }; TextBlock h = U.T("O Klipa é de graça", 19, "Text"), t = U.T("Gostou? Qualquer valor ajuda ele a crescer.", 15, "Mut"); h.FontWeight = FontWeights.Bold; t.Margin = new Thickness(0, 3, 0, 0); StackPanel says = U.V(h, t); says.VerticalAlignment = VerticalAlignment.Center;
            Button no = U.Btn("Agora não", () => { Rest(s, 30); Fade(box, 0, 0, () => box.Visibility = Visibility.Collapsed); }, "Quiet"), yes = U.Btn("Apoiar", () => { Rest(s, 90); box.Content = Wrap(Painel(say)); Fade(box, 1, 0, null); }); yes.SetResourceReference(Control.BackgroundProperty, "Hover"); StackPanel b = U.H(8, no, yes); b.VerticalAlignment = VerticalAlignment.Center; DockPanel p = new DockPanel(); DockPanel.SetDock(b, Dock.Right); p.Children.Add(b); p.Children.Add(says); box.Content = Wrap(p); box.Margin = new Thickness(0, 26, 0, 0); Fade(box, 1, 450, null); return box;
        }
        static Border Wrap(UIElement c) { return U.Box(c, "Raise", 12, new Thickness(22, 18, 18, 18)); }
        static void Fade(FrameworkElement e, double to, int wait, Action done) { if (!SystemParameters.ClientAreaAnimation) { e.Opacity = to; if (done != null) done(); return; } DoubleAnimation a = new DoubleAnimation(to > 0 ? 0 : 1, to, TimeSpan.FromMilliseconds(to > 0 ? 420 : 160)) { BeginTime = TimeSpan.FromMilliseconds(wait), EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } }; if (to > 0) e.Opacity = 0; if (done != null) a.Completed += delegate { done(); }; e.BeginAnimation(UIElement.OpacityProperty, a); }
        /// <summary>O código para a câmera do celular, os valores e o botão de copiar.</summary>
        public static FrameworkElement Painel(Action<string, bool> say)
        {
            QrView q = new QrView(196); string code = ""; Action<int> pick = i => { code = Pix.Code(Chave, Nome, Cidade, Vals[i]); q.Show(code); }; pick(1); TextBlock h = U.T("Apoie com Pix", 19, "Text"), t = U.T("Aponte a câmera do app do seu banco", 15, "Mut"); h.FontWeight = FontWeights.Bold; t.Margin = new Thickness(0, 3, 0, 16); WrapPanel v = U.Chips(new[] { "R$ 5", "R$ 10", "R$ 25", "Outro valor" }, 1, pick);
            Button c = U.Btn("Copiar código Pix", () => { try { Clipboard.SetDataObject(code, true); say("Código copiado. Cole no app do seu banco.", false); } catch (Exception e) { Log.Write("copiar o Pix", e); say("O Windows não deixou copiar. Tente de novo.", true); } }, "Primary"); c.HorizontalAlignment = HorizontalAlignment.Left; c.Margin = new Thickness(0, 16, 0, 0); StackPanel r = U.V(h, t, v, c); r.VerticalAlignment = VerticalAlignment.Center; r.Margin = new Thickness(24, 0, 0, 0); DockPanel p = new DockPanel { MaxWidth = 640, HorizontalAlignment = HorizontalAlignment.Left }; DockPanel.SetDock(q, Dock.Left); p.Children.Add(q); p.Children.Add(r); return p;
        }
    }
}

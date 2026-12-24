// Atalhos de teclado: ler, mostrar com nome de gente e registrar no Windows.
using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Input;

namespace Klipa
{
    public static class Teclas
    {
        /// <summary>Duração escrita curta: 30 s, 5 min, 1 min 20 s.</summary>
        public static string Span(double s) { int n = Math.Max(1, (int)Math.Round(s)); return n < 60 ? n + " s" : n % 3600 == 0 ? (n == 3600 ? "1 hora" : n / 3600 + " horas") : n / 60 + " min" + (n % 60 > 0 ? " " + n % 60 + " s" : ""); }
        public static string Pretty(string k) { return k.Replace("PageUp", "Pág. acima").Replace("Next", "Pág. abaixo").Replace("PageDown", "Pág. abaixo").Replace("NumPad", "Num ").Replace("Insert", "Ins").Replace("OemPlus", "+").Replace("OemMinus", "-").Replace("Space", "Espaço").Replace("Delete", "Del").Replace("Left", "←").Replace("Right", "→").Replace("Up", "↑").Replace("Down", "↓"); }
        /// <summary>Nome do que foi apertado, ou null se foi só Ctrl, Alt ou Shift.</summary>
        public static string Gesture(KeyEventArgs e)
        {
            Key k = e.Key == Key.System ? e.SystemKey : e.Key;
            if (k == Key.LeftCtrl || k == Key.RightCtrl || k == Key.LeftShift || k == Key.RightShift || k == Key.LeftAlt || k == Key.RightAlt || k == Key.LWin || k == Key.RWin || k == Key.None) return null;
            if (k == Key.Add) k = Key.OemPlus; if (k == Key.Subtract) k = Key.OemMinus; if (k == Key.Back) k = Key.Delete; ModifierKeys m = Keyboard.Modifiers;
            return ((m & ModifierKeys.Control) != 0 ? "Ctrl+" : "") + ((m & ModifierKeys.Shift) != 0 ? "Shift+" : "") + ((m & ModifierKeys.Alt) != 0 ? "Alt+" : "") + k;
        }
        /// <summary>Serve como atalho global? Letra sozinha não, porque roubaria a digitação.</summary>
        public static bool Usable(string g) { return g.Contains("+") || Regex.IsMatch(g, "^(F\\d+|Insert|Home|End|PageUp|PageDown|Next|Prior|Pause|Scroll|NumPad\\d|Multiply|Divide|Decimal)$"); }
        public static bool Register(IntPtr hwnd, int id, string g)
        {
            if (string.IsNullOrEmpty(g)) return true; uint m = 0x4000; string[] p = g.Split('+'); foreach (string s in p.Take(p.Length - 1)) m |= s == "Ctrl" ? 2u : s == "Shift" ? 4u : s == "Alt" ? 1u : 0;
            Key k; return Enum.TryParse(p[p.Length - 1], out k) && Native.RegisterHotKey(hwnd, id, m, (uint)KeyInterop.VirtualKeyFromKey(k));
        }
    }
}

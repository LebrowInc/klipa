// A janela cabe em qualquer tela e abre onde e do tamanho que a pessoa deixou, com os painéis na medida dela. Fica num arquivo próprio, porque os ajustes do Recorder são do motor.
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Shell;

namespace Klipa
{
    public static class Lugar
    {
        /// <summary>O desenho precisa deste tamanho. Numa janela menor, ele encolhe inteiro, na proporção, e nada fica cortado.</summary>
        public static void Encaixa(Window w, FrameworkElement tudo, double largura, double altura)
        {
            w.MinWidth = 480; w.MinHeight = 300; double caption = WindowChrome.GetWindowChrome(w).CaptionHeight, now = 1; Action fit = delegate
            {
                double b = w.WindowState == WindowState.Maximized ? 14 : 0, k = Math.Min(1, Math.Min((w.ActualWidth - b) / largura, (w.ActualHeight - b) / altura)); if (w.ActualWidth < 50 || w.WindowState == WindowState.Minimized || Math.Abs(k - now) < .002) return; now = k; tudo.LayoutTransform = k == 1 ? Transform.Identity : new ScaleTransform(k, k); WindowChrome.GetWindowChrome(w).CaptionHeight = caption * k;
            };
            w.SizeChanged += delegate { fit(); }; w.StateChanged += delegate { fit(); };
        }
        /// <summary>As telinhas do canto têm a altura do que mostram; se passar da tela, encolhem.</summary>
        public static void Encolhe(Window w, double largura)
        {
            FrameworkElement c = (FrameworkElement)w.Content; double was = w.Width / largura, k = Math.Min(1, (Altura - 26) / Math.Max(1, w.ActualHeight / was)); if (Math.Abs(k - was) < .004) return; c.LayoutTransform = k == 1 ? Transform.Identity : new ScaleTransform(k, k); w.Width = largura * k; w.UpdateLayout();
        }
        /// <summary>Nos testes: os botões, campos e barras que ficaram cortados e que nem rolando aparecem.</summary>
        internal static System.Collections.Generic.List<string> Cortados(Window w)
        {
            System.Collections.Generic.List<string> l = new System.Collections.Generic.List<string>(); FrameworkElement tudo = (FrameworkElement)w.Content; w.UpdateLayout(); Rect all = tudo.TransformToAncestor(w).TransformBounds(new Rect(tudo.RenderSize)); if (all.Left < -1 || all.Top < -1 || all.Right > w.ActualWidth + 1 || all.Bottom > w.ActualHeight + 1) l.Add("a janela inteira"); Ver(tudo, tudo, l); return l;
        }
        static void Ver(DependencyObject o, FrameworkElement tudo, System.Collections.Generic.List<string> l)
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++)
            {
                DependencyObject c = VisualTreeHelper.GetChild(o, i); System.Windows.Controls.Control e = c as System.Windows.Controls.Control; bool conta = e != null && e.IsVisible && e.ActualWidth > 0 && (e is System.Windows.Controls.Primitives.ButtonBase && !(e is System.Windows.Controls.Primitives.RepeatButton) || e is System.Windows.Controls.Slider || e is System.Windows.Controls.TextBox || e is System.Windows.Controls.ComboBox);
                if (conta && !Alcanca(e, tudo)) { string n = System.Windows.Automation.AutomationProperties.GetName(e); l.Add(n != "" ? n : e is System.Windows.Controls.ContentControl ? "" + ((System.Windows.Controls.ContentControl)e).Content : e.GetType().Name); } if (!conta) Ver(c, tudo, l);
            }
        }
        static bool Alcanca(FrameworkElement e, FrameworkElement tudo)
        {
            Rect r = new Rect(e.RenderSize); /* margem negativa é só o respiro do botão, sem nada dentro */ double esq = Math.Max(0, -e.Margin.Left); r.X += esq; r.Width = Math.Max(0, r.Width - esq); Visual at = e; while (at != tudo)
            {
                FrameworkElement f = at as FrameworkElement; if (f != null) { Geometry g = System.Windows.Controls.Primitives.LayoutInformation.GetLayoutClip(f); if (g != null && !Dentro(r, g.Bounds)) return false; }
                Visual up = (Visual)VisualTreeHelper.GetParent(at); r = at.TransformToAncestor(up).TransformBounds(r); System.Windows.Controls.ScrollContentPresenter sp = up as System.Windows.Controls.ScrollContentPresenter; System.Windows.Controls.ScrollViewer sv = sp == null ? null : sp.TemplatedParent as System.Windows.Controls.ScrollViewer;
                if (sv != null) { Rect v = new Rect(sp.RenderSize); if (v.Height < 24 || v.Width < 24) return false; bool y = sv.VerticalScrollBarVisibility != System.Windows.Controls.ScrollBarVisibility.Disabled, x = sv.HorizontalScrollBarVisibility != System.Windows.Controls.ScrollBarVisibility.Disabled; if (!x && (r.Left < -6 || r.Right > v.Right + 6) || !y && (r.Top < -2 || r.Bottom > v.Bottom + 2)) return false; /* as miniaturas encostam na borda de propósito: a folga delas é de 4 */ if (y) { r.Y = 0; r.Height = Math.Min(r.Height, v.Height); } if (x) { r.X = 0; r.Width = Math.Min(r.Width, v.Width); } }
                else { UIElement u = up as UIElement; if (u != null && u.ClipToBounds && !Dentro(r, new Rect(u.RenderSize))) return false; } at = up;
            }
            return Dentro(r, new Rect(tudo.RenderSize));
        }
        static bool Dentro(Rect r, Rect v) { return r.Left >= v.Left - 6 && r.Top >= v.Top - 2 && r.Right <= v.Right + 6 && r.Bottom <= v.Bottom + 2; }
        /// <summary>Nos testes: tamanhos de janela que as telas de verdade dão, já descontada a barra do Windows. De 1280×720 com letras em 200% até ultralarga.</summary>
        internal static readonly int[][] Telas = { new[] { 640, 312 }, new[] { 853, 432 }, new[] { 1024, 552 }, new[] { 1093, 566 }, new[] { 1280, 672 }, new[] { 1366, 720 }, new[] { 768, 1300 }, new[] { 2560, 1392 }, new[] { 3440, 1392 } };
        /// <summary>Nos testes, uma tela mais baixa que a de verdade.</summary>
        internal static double Finge; static double Altura { get { return Finge > 0 ? Finge : SystemParameters.WorkArea.Height; } }
        static string File_(string nome) { return Path.Combine(Log.Dir, "janela-" + nome + ".txt"); }
        /// <summary>Põe a janela no lugar de antes e devolve as medidas dos painéis, se houver.</summary>
        public static double[] Volta(Window w, string nome)
        {
            try
            {
                if (!File.Exists(File_(nome))) return new double[0]; double[] v = File.ReadAllText(File_(nome)).Split('|').Select(x => double.Parse(x, CultureInfo.InvariantCulture)).ToArray(); if (v.Length < 5 || v.Any(x => double.IsNaN(x) || double.IsInfinity(x))) return new double[0];
                double k = Regua; System.Drawing.Rectangle a = System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point((int)((v[0] + v[2] / 2) * k), (int)((v[1] + v[3] / 2) * k))).WorkingArea; /* a resolução pode ter mudado */ w.Width = Math.Max(w.MinWidth, Math.Min(v[2], a.Width / k)); w.Height = Math.Max(w.MinHeight, Math.Min(v[3], a.Height / k));
                /* o monitor de antes pode não estar mais ligado: aí ela abre no meio, só com o tamanho */ if (Cabe(v[0] + 60, v[1] + 20) && Cabe(v[0] + w.Width - 60, v[1] + 20)) { w.WindowStartupLocation = WindowStartupLocation.Manual; w.Left = Math.Max(a.Left / k, Math.Min(v[0], a.Right / k - w.Width)); w.Top = Math.Max(a.Top / k, Math.Min(v[1], a.Bottom / k - w.Height)); }
                if (v[4] > 0) w.WindowState = WindowState.Maximized; return v.Skip(5).ToArray();
            }
            catch (Exception e) { Log.Write("lugar da janela", e); return new double[0]; }
        }
        /// <summary>O ponto está em algum monitor ligado? As medidas da tela principal servem de régua.</summary>
        static double Regua { get { return System.Windows.Forms.Screen.PrimaryScreen.Bounds.Width / Math.Max(1, SystemParameters.PrimaryScreenWidth); } }
        static bool Cabe(double x, double y) { double k = Regua; System.Drawing.Point p = new System.Drawing.Point((int)(x * k), (int)(y * k)); return System.Windows.Forms.Screen.AllScreens.Any(s => s.WorkingArea.Contains(p)); }
        public static void Guarda(Window w, string nome, params double[] paineis)
        {
            try { Rect r = w.RestoreBounds; if (r.IsEmpty || r.Width < 100) return; Directory.CreateDirectory(Log.Dir); File.WriteAllText(File_(nome), string.Join("|", new[] { r.Left, r.Top, r.Width, r.Height, w.WindowState == WindowState.Maximized ? 1 : 0 }.Concat(paineis).Select(x => x.ToString("0.##", CultureInfo.InvariantCulture)))); } catch (Exception e) { Log.Write("lugar da janela", e); }
        }
    }
}

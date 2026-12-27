// Gravar direto: a pessoa aponta o que quer gravar, uma tela ou um programa, com ou sem som. A mesma lista serve na janela, no canto da tela e na telinha do relógio.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shell;

namespace Klipa
{
    public sealed class Escolha : StackPanel
    {
        /// <summary>Uma coisa que dá para gravar.</summary>
        public sealed class Item { public string Que = "", Nome = "", Sub = ""; public long Wnd; public ImageSource Pic; }
        readonly Settings s; readonly Action<string, long, bool> go; readonly StackPanel rows = new StackPanel(); readonly TextBlock why; readonly CheckBox som; List<Item> items = new List<Item>(); readonly List<Action> paint = new List<Action>(); Item now; int turn;
        /// <summary>Nos testes, a lista é de mentira.</summary>
        internal static Func<List<Item>> Falsa;
        /// <param name="alto">altura da lista antes de rolar</param><param name="start">recebe o que gravar, a janela e se é com som</param>
        public Escolha(Settings set, double alto, Action<string, long, bool> start)
        {
            s = set; go = start; ScrollViewer sv = U.Scroll(rows); sv.MaxHeight = alto; rows.Margin = new Thickness(0, 0, 4, 0); Children.Add(sv);
            why = U.T("", 14, "Mut"); som = U.Toggle("Com som", s.DirSom, v => Why()); som.FontSize = 15; som.Margin = new Thickness(0, 14, 0, 0); Children.Add(som); why.Margin = new Thickness(0, 3, 0, 0); Children.Add(why);
            System.Windows.Shapes.Ellipse dot = new System.Windows.Shapes.Ellipse { Width = 12, Height = 12, VerticalAlignment = VerticalAlignment.Center }; dot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, "Rec"); Button b = U.Btn("", Vai, "Pill"); b.Content = U.H(10, dot, new TextBlock { Text = "Começar a gravar" }); b.Height = 46; b.FontSize = 15.5; b.Margin = new Thickness(0, 16, 0, 0); b.HorizontalAlignment = HorizontalAlignment.Stretch; AutomationProperties.SetName(b, "Começar a gravar"); Children.Add(b);
            PreviewKeyDown += (o, e) => { if (e.Key == Key.Up || e.Key == Key.Down) { Move(e.Key == Key.Up ? -1 : 1); e.Handled = true; } };
        }
        /// <summary>Começa com o que está marcado.</summary>
        public void Vai() { if (now != null) go(now.Que, now.Wnd, som.IsChecked == true); }
        void Move(int d) { int i = items.IndexOf(now) + d; if (i < 0 || i >= items.Count) return; now = items[i]; Mostra(); ((FrameworkElement)rows.Children[i]).BringIntoView(); }
        void Mostra() { foreach (Action a in paint) a(); Why(); }
        void Why() { bool on = som.IsChecked == true, win = now != null && now.Wnd != 0; why.Text = !on ? "O vídeo sai mudo" : (win && SomDe.Works ? "Só o som deste programa" : "Tudo o que toca no computador") + (s.Mic ? " e o seu microfone" : ""); }
        static string Exe(Item i) { return i.Que.StartsWith("janela|") ? i.Que.Substring(7) : ""; }

        static List<Item> Busca()
        {
            List<Item> l = new List<Item>(); try { List<MonitorItem> m = ScreenGrabber.Monitors(); foreach (MonitorItem x in m) l.Add(new Item { Que = "tela|" + x.Adapter + "|" + x.Output, Nome = m.Count == 1 ? "Tela inteira" : "Tela " + (l.Count + 1), Sub = x.W + "×" + x.H + (m.Count > 1 && x.Name.Contains("principal") ? ", a principal" : "") }); } catch (Exception e) { Log.Write("telas", e); }
            if (WindowGrab.Works) foreach (Vista v in Games.Janelas().Take(24)) { ImageSource pic = null; string n = v.Title; try { n = Games.NameOf(v.Exe, IntPtr.Zero); if (Path.IsPathRooted(v.Exe)) pic = Cover.Icon(v.Exe, 48); } catch (Exception e) { Log.Write("ícone do programa", e); } l.Add(new Item { Que = "janela|" + v.Exe, Wnd = v.Wnd.ToInt64(), Nome = n, Sub = v.Title, Pic = pic }); } return l;
        }
        /// <summary>Lê de novo o que está aberto, sem segurar a tela.</summary>
        public void Atualiza() { int mine = ++turn; som.IsChecked = s.DirSom; if (Falsa != null) { Poe(Falsa()); return; } ThreadPool.QueueUserWorkItem(delegate { Com.InitThread(); List<Item> l = Busca(); Dispatcher.BeginInvoke(new Action(delegate { if (mine == turn) Poe(l); })); }); }
        void Poe(List<Item> l)
        {
            items = l; rows.Children.Clear(); paint.Clear(); now = l.FirstOrDefault(i => i.Que == s.DirQue) ?? l.FirstOrDefault(); foreach (Item x in l) rows.Children.Add(Linha_(x)); Mostra();
        }
        FrameworkElement Linha_(Item x)
        {
            FrameworkElement pic; if (x.Pic != null) { Image i = new Image { Source = x.Pic, Width = 26, Height = 26 }; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); pic = i; } else { TextBlock g = U.Glyph(x.Wnd == 0 ? "\uE7F4" : "\uE737", 21); g.HorizontalAlignment = HorizontalAlignment.Center; pic = g; }
            Border box = new Border { Child = pic, Width = 34, Margin = new Thickness(0, 0, 12, 0) }; TextBlock a = U.T(x.Nome, 15, "Text"), c = U.T(x.Sub, 13, "Mut"); foreach (TextBlock t in new[] { a, c }) { t.TextWrapping = TextWrapping.NoWrap; t.TextTrimming = TextTrimming.CharacterEllipsis; } StackPanel v = U.V(a, x.Sub == "" || x.Sub == x.Nome ? null : c); v.VerticalAlignment = VerticalAlignment.Center;
            TextBlock ok = U.Glyph("\uE73E", 15); ok.Margin = new Thickness(10, 0, 0, 0); DockPanel d = new DockPanel(); DockPanel.SetDock(box, Dock.Left); DockPanel.SetDock(ok, Dock.Right); d.Children.Add(box); d.Children.Add(ok); d.Children.Add(v); Border r = new Border { Child = d, Height = 54, CornerRadius = new CornerRadius(14), Padding = new Thickness(10, 0, 14, 0), BorderThickness = new Thickness(1.6) };
            Button b = U.Btn("", () => { now = x; Mostra(); }, "Bare"); b.Content = r; b.HorizontalContentAlignment = HorizontalAlignment.Stretch; b.VerticalContentAlignment = VerticalAlignment.Stretch; b.Margin = new Thickness(0, 0, 0, 5); b.ToolTip = x.Sub; b.MouseDoubleClick += delegate { Vai(); }; AutomationProperties.SetName(b, "Gravar " + x.Nome + (x.Sub == "" ? "" : ", " + x.Sub));
            paint.Add(delegate { bool me = now == x; ok.Visibility = me ? Visibility.Visible : Visibility.Hidden; r.SetResourceReference(Border.BackgroundProperty, me ? "DestaqueFundo" : "Cartao"); if (me) r.SetResourceReference(Border.BorderBrushProperty, "DestaqueBorda"); else r.BorderBrush = Brushes.Transparent; }); return b;
        }
    }

    /// <summary>A janelinha que abre no canto de cima quando a pessoa aperta a tecla de gravar direto fora de um jogo.</summary>
    public sealed class DiretoTela : Window
    {
        readonly Escolha pick; readonly StackPanel all; readonly Settings s; public bool Aberta; public Action Fechou;
        public DiretoTela(Settings set, Action<string, long, bool> go)
        {
            s = set; Title = "Gravar direto"; Width = 372; SizeToContent = SizeToContent.Height; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; Topmost = true; WindowStartupLocation = WindowStartupLocation.Manual; Left = Top = -9000; UseLayoutRounding = true; SnapsToDevicePixels = true; FontFamily = Letra.Texto; FontWeight = FontWeights.SemiBold; SetResourceReference(BackgroundProperty, "Bg"); WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = 0, ResizeBorderThickness = new Thickness(0), GlassFrameThickness = new Thickness(0, 0, 0, 1), CornerRadius = new CornerRadius(0), UseAeroCaptionButtons = false });
            Titulo t = new Titulo("Gravar direto", 30); Button x = U.Icon("\uE711", "Fechar", Esconde); DockPanel top = new DockPanel { Margin = new Thickness(0, 0, 0, 14) }; DockPanel.SetDock(x, Dock.Right); top.Children.Add(x); top.Children.Add(t); pick = new Escolha(s, 300, (q, w, a) => { Esconde(); go(q, w, a); }); all = U.V(top, pick); all.Margin = new Thickness(20, 16, 20, 20); Grid root = new Grid(); root.SetResourceReference(Panel.BackgroundProperty, "Bg"); root.SetResourceReference(System.Windows.Documents.TextElement.ForegroundProperty, "Text"); root.Children.Add(all); Content = root;
            SizeChanged += delegate { if (Aberta) Place(); }; Deactivated += delegate { if (Aberta) Esconde(); }; PreviewKeyDown += (o, e) => { if (e.Key == Key.Escape) Esconde(); else if (e.Key == Key.Enter) { pick.Vai(); e.Handled = true; } }; SourceInitialized += delegate { Cantinho.Cantos_(this); };
        }
        void Place() { Rect r = SystemParameters.WorkArea; Left = r.Right - ActualWidth - 14; Top = r.Top + 14; }
        /// <summary>Abre ou, se a pessoa apertou a tecla de novo, começa com o que está marcado.</summary>
        public void Abre() { if (Aberta) { pick.Vai(); return; } Aberta = true; pick.Atualiza(); Show(); Place(); Activate(); Native.SetForegroundWindow(new WindowInteropHelper(this).Handle); Cantinho.Chega(all, -18); }
        void Esconde() { if (!Aberta) return; Aberta = false; Hide(); if (Fechou != null) Fechou(); }
    }
}

// O cantinho: clicou no K perto do relógio, abre este painel com o que está gravando e os últimos clipes. Clicou fora, some.
// É um processo que só existe enquanto o painel está aberto, então não pesa nada durante o jogo.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using System.Windows.Threading;

namespace Klipa
{
    /// <summary>O que o Recorder diz sobre o que está acontecendo, igual na janela e no cantinho.</summary>
    public static class Falas
    {
        /// <param name="h">letra grande</param><param name="a">estado</param><param name="u">explicação, pode vir vazia</param>
        public static void De(RecState St, Settings S, out string h, out string a, out string u)
        {
            string key = Teclas.Pretty(S.HotSave), last = Ultimos(S); u = "";
            if (St.Error != "") { h = "Parou"; a = St.Error; u = "Tentando de novo…"; }
            else if (St.Long) { h = U.Short(St.LongFor); a = "Gravando direto"; u = (St.Game != "" ? St.Game + ", até" : "Até") + " você parar com " + Teclas.Pretty(S.HotRec) + "."; }
            else if (!St.On) { h = "Live Screen"; a = "Desligada"; }
            else if (St.Game != "") { h = St.Game; a = "Live Screen gravando"; u = St.Hidden ? "Fora do jogo, sua tela não é gravada." : key + " salva " + last + "." + (St.Match > 1 ? " Partida inteira: " + U.Short(St.Match) + "." : ""); }
            else if (St.Frozen) { h = "Ainda dá tempo"; a = "Ligada, esperando um jogo"; u = "A fita fica aqui por mais 2 minutos."; }
            else if (St.Running) { h = "Sua tela"; a = "Live Screen gravando"; u = key + " salva " + last + "."; }
            else if (St.Near != "") { h = St.Near; a = "Ligada, esperando você voltar"; u = "O jogo está em segundo plano."; }
            else { h = "Live Screen"; a = "Ligada, esperando um jogo"; u = "Nada é gravado até um jogo abrir."; }
            if (St.Making != "" && St.Game == "" && !St.Long) u = "Guardando a partida de " + St.Making + "…"; if (St.KeyError != "") u = "A tecla " + Teclas.Pretty(St.KeyError) + " já é de outro programa. Troque nos Ajustes.";
        }
        public static string Ultimos(Settings S) { return "os últimos " + Teclas.Span(S.ReplayMin * 60); }
        /// <summary>O caminho como a pessoa vê no Explorador: Vídeos\Klipa.</summary>
        public static string Curto(string p) { try { string v = Environment.GetFolderPath(Environment.SpecialFolder.MyVideos); p = p.TrimEnd('\\'); if (v != "" && p.StartsWith(v + "\\", StringComparison.OrdinalIgnoreCase)) return "Vídeos" + p.Substring(v.Length); string[] s = p.Split('\\'); return s.Length <= 3 ? p : "…\\" + s[s.Length - 2] + "\\" + s[s.Length - 1]; } catch (Exception) { return p; } }
    }

    /// <summary>Capa clicável de um clipe. Dá para arrastar direto para uma conversa ou para uma pasta.</summary>
    public static class Capas
    {
        static readonly Dictionary<string, BitmapSource> covers = new Dictionary<string, BitmapSource>(); static readonly Dictionary<string, double> lens = new Dictionary<string, double>(); /// <summary>Tem um arquivo sendo arrastado para fora.</summary>
        public static bool Dragging;
        public static Button Nova(ClipFile c, Grid pic, UIElement below, Action open)
        {
            Image im = new Image { Stretch = Stretch.UniformToFill, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; Border back = U.Box(null, "Raise", 6, new Thickness(0)), ring = new Border { CornerRadius = new CornerRadius(6), BorderThickness = new Thickness(2), Visibility = Visibility.Hidden }; ring.SetResourceReference(Border.BorderBrushProperty, "Text"); Grid stack = new Grid(); stack.Children.Add(im); pic.Children.Add(back); pic.Children.Add(stack);
            TextBlock tag = null; if (c.Match) { tag = new TextBlock { Text = Tag(c), FontSize = 13, FontWeight = FontWeights.Bold, Foreground = Brushes.White }; pic.Children.Add(new Border { Child = tag, Background = new SolidColorBrush(Color.FromArgb(208, 0, 0, 0)), CornerRadius = new CornerRadius(5), Padding = new Thickness(8, 3, 8, 4), Margin = new Thickness(8), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Bottom }); }
            pic.Children.Add(ring); pic.SizeChanged += delegate { stack.Clip = new RectangleGeometry(new Rect(0, 0, pic.ActualWidth, pic.ActualHeight), 6, 6); };
            Grid all = new Grid(); all.RowDefinitions.Add(new RowDefinition()); all.Children.Add(pic); if (below != null) { all.RowDefinitions.Add(new RowDefinition { Height = new GridLength(46) }); Grid.SetRow(below, 1); all.Children.Add(below); } Button b = U.Btn("", open, "Bare"); b.Content = all; b.HorizontalContentAlignment = HorizontalAlignment.Stretch; b.VerticalContentAlignment = VerticalAlignment.Stretch; AutomationProperties.SetName(b, (c.Match ? "Abrir partida " : "Abrir clipe ") + c.Name); b.ToolTip = c.Name; Action<bool> on = v => ring.Visibility = v ? Visibility.Visible : Visibility.Hidden; b.MouseEnter += delegate { on(true); }; b.MouseLeave += delegate { on(b.IsKeyboardFocused); }; b.GotKeyboardFocus += delegate { on(true); }; b.LostKeyboardFocus += delegate { on(b.IsMouseOver); };
            BitmapSource s; bool have = covers.TryGetValue(c.Path, out s); if (have) im.Source = s; if (!have || c.Match && !lens.ContainsKey(c.Path)) ThreadPool.QueueUserWorkItem(delegate { BitmapSource x = null; double len = 0; try { Com.InitThread(); if (c.Match) { MF.Startup(); len = MediaFile.Probe(c.Path).Dur; } } catch (Exception e) { Log.Write("tamanho da partida", e); } try { x = Cover.Of(c.Path, 640, 360); } catch (Exception e) { Log.Write("capa", e); } im.Dispatcher.BeginInvoke(new Action(delegate { if (x != null) { covers[c.Path] = x; im.Source = x; } if (len > 0) { lens[c.Path] = len; tag.Text = Tag(c); } }), DispatcherPriority.Background); });
            Point from = new Point(); bool held = false; b.PreviewMouseLeftButtonDown += (o, e) => { from = e.GetPosition(b); held = true; }; b.PreviewMouseLeftButtonUp += delegate { held = false; }; b.PreviewMouseMove += (o, e) => { if (!held || e.LeftButton != MouseButtonState.Pressed) return; Point p = e.GetPosition(b); if (Math.Abs(p.X - from.X) < 8 && Math.Abs(p.Y - from.Y) < 8) return; held = false; Dragging = true; try { b.ReleaseMouseCapture(); DragDrop.DoDragDrop(b, new DataObject(DataFormats.FileDrop, new[] { c.Path }), DragDropEffects.Copy); } catch (Exception x) { Log.Write("arrastar clipe", x); } finally { Dragging = false; } e.Handled = true; }; return b;
        }
        static string Tag(ClipFile c) { double d; return (c.Kept ? "Guardada" : "Partida inteira") + (lens.TryGetValue(c.Path, out d) ? "  " + U.Short(d) : ""); }
    }

    public sealed class Cantinho : Window
    {
        readonly Settings S; public RecState St = new RecState(); readonly Fundo back = new Fundo(); readonly Titulo head = new Titulo("", 44, 2) { MaxHeight = 92, OneLine = 30 }; readonly TextBlock state, sub, none; readonly CheckBox live; readonly Button main, lng; readonly UniformGrid thumbs = new UniformGrid { Columns = 2, Margin = new Thickness(0, 18, -10, 0) }; readonly Grid acts = new Grid { Margin = new Thickness(0, 18, 0, 0) }; readonly DispatcherTimer beat = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) }; readonly Queue<RecAsk> queue = new Queue<RecAsk>(); bool asking, gone; bool? asked; int serial = -1; string lit = ""; public bool Quiet;
        public static int Open(string[] a)
        {
            bool first; using (Mutex m = new Mutex(true, Wire.Id + ".canto", out first)) { if (!first) return 0; RecApp.Wake(); Application app = new Application(); Settings s = Agent.LoadSettings(); RecApp.Setup(s); app.DispatcherUnhandledException += (o, e) => { Log.Write("cantinho", e.Exception); e.Handled = true; }; return app.Run(new Cantinho(s)); }
        }
        public Cantinho(Settings s)
        {
            S = s; St.On = s.Replay; Title = "Klipa"; Width = 392; SizeToContent = SizeToContent.Height; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; Topmost = true; WindowStartupLocation = WindowStartupLocation.Manual; Left = Top = -9000; UseLayoutRounding = true; SnapsToDevicePixels = true; FontFamily = Letra.Texto; FontWeight = FontWeights.SemiBold; Background = Brushes.Black; WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = 0, ResizeBorderThickness = new Thickness(0), GlassFrameThickness = new Thickness(0, 0, 0, 1), CornerRadius = new CornerRadius(0), UseAeroCaptionButtons = false });
            Grid root = new Grid { Background = Brushes.Black }; U.Night(root); root.SetResourceReference(System.Windows.Documents.TextElement.ForegroundProperty, "Text"); StackPanel all = new StackPanel(); root.Children.Add(all);
            // ---- a arte e o nome do jogo ----
            Grid top = new Grid { Height = 172, ClipToBounds = true }; top.Children.Add(back); top.Children.Add(Logo.Pequeno()); Button set = U.Icon("\uE713", "Ajustes", () => Go("?ajustes")), off = U.Icon("\uE7E8", "Fechar de vez", () => { Send("sair"); gone = true; Dispatcher.BeginInvoke(new Action(Close), DispatcherPriority.Background); }); StackPanel tr = U.H(2, set, off); tr.HorizontalAlignment = HorizontalAlignment.Right; tr.VerticalAlignment = VerticalAlignment.Top; tr.Margin = new Thickness(0, 10, 10, 0); top.Children.Add(tr); head.MaxWidth = 352; head.VerticalAlignment = VerticalAlignment.Bottom; head.Margin = new Thickness(20, 0, 20, 4); top.Children.Add(head); all.Children.Add(top);
            // ---- a chave e os botões ----
            state = U.T("", 16, "Text"); state.FontWeight = FontWeights.Bold; sub = U.T("", 14, "Mut"); live = new CheckBox { Style = (Style)Application.Current.FindResource("Live"), VerticalAlignment = VerticalAlignment.Center, LayoutTransform = new ScaleTransform(.74, .74), Margin = new Thickness(0, 0, 18, 0) }; AutomationProperties.SetName(live, "Live Screen"); live.Click += delegate { asked = live.IsChecked == true; Send("ligar", asked == true ? 1 : 0); }; StackPanel says = U.V(state, sub); says.VerticalAlignment = VerticalAlignment.Center; DockPanel sw = new DockPanel { MinHeight = 40 }; DockPanel.SetDock(live, Dock.Left); sw.Children.Add(live); sw.Children.Add(says);
            main = U.Btn("", () => Send(St.Long ? "direto" : "clipar"), "Pill"); System.Windows.Shapes.Ellipse dot = new System.Windows.Shapes.Ellipse { Width = 11, Height = 11, VerticalAlignment = VerticalAlignment.Center }; dot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, "Rec"); lng = U.Btn("", () => Send("direto"), "Glass"); lng.Content = U.H(10, dot, new TextBlock { Text = "Gravar direto" }); AutomationProperties.SetName(lng, "Gravar direto"); main.Height = lng.Height = 44; main.FontSize = lng.FontSize = 15; main.Padding = lng.Padding = new Thickness(12, 0, 12, 0); acts.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.25, GridUnitType.Star) }); acts.ColumnDefinitions.Add(new ColumnDefinition()); acts.Children.Add(main); acts.Children.Add(lng);
            // ---- os últimos, e a pasta ----
            none = U.T("Nenhum clipe ainda", 14, "Mut"); none.Margin = new Thickness(0, 18, 0, 0); Button dir = Pasta(S.ClipFolder, () => { RecWindow.Folder(S.ClipFolder); Close(); }), app = U.Btn("Abrir o Recorder", () => Go(""), "Quiet"); app.Height = 34; app.FontSize = 14; app.Padding = new Thickness(10, 0, 10, 0); app.Margin = new Thickness(0, 0, -10, 0); DockPanel foot = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 8, 0, 0) }; DockPanel.SetDock(app, Dock.Right); foot.Children.Add(app); foot.Children.Add(dir); StackPanel body = U.V(sw, acts, none, thumbs, foot); body.Margin = new Thickness(20, 12, 20, 14); all.Children.Add(body); Content = root;
            SizeChanged += delegate { Place(); }; Deactivated += delegate { if (!Quiet && !Capas.Dragging) Quit(); }; PreviewKeyDown += (o, e) => { if (e.Key == Key.Escape) Quit(); }; beat.Tick += delegate { Poll(); }; Closing += delegate { gone = true; }; Closed += delegate { beat.Stop(); if (!Quiet) try { Wire.Ask(new RecAsk { C = "cantofoi" }, 300); } catch (Exception) { } };
            SourceInitialized += delegate { IntPtr p = new WindowInteropHelper(this).Handle; int v = 1; Native.DwmSetWindowAttribute(p, 20, ref v, 4); v = 2; Native.DwmSetWindowAttribute(p, 33, ref v, 4); }; ContentRendered += delegate { if (Quiet) return; Activate(); Native.SetForegroundWindow(new WindowInteropHelper(this).Handle); beat.Start(); Poll(); };
            Loaded += delegate { if (Quiet || !SystemParameters.ClientAreaAnimation) return; TranslateTransform t = new TranslateTransform(); all.RenderTransform = t; CubicEase ease = new CubicEase { EasingMode = EasingMode.EaseOut }; t.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(22, 0, TimeSpan.FromMilliseconds(190)) { EasingFunction = ease }); all.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(140))); }; Paint(); Rescan();
        }
        /// <summary>Botão com o caminho da pasta onde tudo é salvo.</summary>
        public static Button Pasta(string folder, Action open) { Button b = U.IconText("\uE838", Falas.Curto(folder), open, "Quiet"); b.Height = 34; b.FontSize = 14; b.Padding = new Thickness(10, 0, 10, 0); b.Margin = new Thickness(-10, 0, 0, 0); b.MaxWidth = 232; b.HorizontalAlignment = HorizontalAlignment.Left; b.ToolTip = folder; AutomationProperties.SetName(b, "Abrir a pasta"); return b; }
        void Place() { if (Quiet) return; Rect r = SystemParameters.WorkArea; Left = r.Right - ActualWidth - 12; Top = Math.Max(r.Top, r.Bottom - ActualHeight - 12); }
        void Quit() { if (gone) return; gone = true; Close(); }
        void Go(string what) { RecApp.Abrir(what); Quit(); }
        void Send(string c, double a = 0) { lock (queue) queue.Enqueue(new RecAsk { C = c, A = a }); Poll(); }
        void Poll()
        {
            if (asking || Quiet) return; asking = true; RecAsk q; lock (queue) q = queue.Count > 0 ? queue.Dequeue() : new RecAsk(); ThreadPool.QueueUserWorkItem(delegate { RecState s = null; try { s = Wire.Ask(q, 1200); } catch (Exception e) { if (!(e is IOException || e is TimeoutException)) Log.Write("cantinho", e); } Dispatcher.BeginInvoke(new Action(delegate { asking = false; if (gone) return; if (s == null) { RecApp.Wake(); return; } if (q.C == "ligar") asked = null; Got(s); lock (queue) if (queue.Count > 0) Poll(); })); });
        }
        public void Got(RecState s) { St = s; Paint(); if (s.Serial != serial) { serial = s.Serial; Rescan(); } }
        void Paint()
        {
            string h, a, u; Falas.De(St, S, out h, out a, out u); head.Text = h; state.Text = a; sub.Text = u.Replace(". Partida", ".\nPartida"); sub.Visibility = u == "" ? Visibility.Collapsed : Visibility.Visible; live.IsChecked = asked ?? St.On; live.Visibility = St.Long ? Visibility.Collapsed : Visibility.Visible;
            bool run = St.Running || St.Long || St.Saving; main.Content = St.Long ? "Parar e salvar" : St.Saving ? "Salvando…" : "Salvar " + Teclas.Span(S.ReplayMin * 60); main.IsEnabled = !St.Saving; main.Visibility = run ? Visibility.Visible : Visibility.Collapsed; main.Margin = new Thickness(0, 0, St.Long ? 0 : 10, 0); lng.Visibility = St.Long ? Visibility.Collapsed : Visibility.Visible; Grid.SetColumnSpan(main, St.Long ? 2 : 1); Grid.SetColumn(lng, run ? 1 : 0); Grid.SetColumnSpan(lng, run ? 1 : 2);
            string want = St.Long || St.Running && !St.Frozen ? "gravando" : (asked ?? St.On) ? "ligada" : "prata"; if (want == lit) return; lit = want; Arte.Pedir("canto-" + want, false, () => new[] { Arte.K(784, 344, 470, 372, 300, want != "prata", want == "gravando" ? .95 : want == "ligada" ? .62 : .5, want == "gravando" ? .86 : .6) }, x => { if (lit == want) back.Mostrar(want, x[0]); });
        }
        public void Rescan() { string f = S.ClipFolder; int fit = SystemParameters.WorkArea.Height < 700 ? 2 : 4; ThreadPool.QueueUserWorkItem(delegate { List<ClipFile> l; try { l = Clips.Scan(f).Take(fit).ToList(); } catch (Exception e) { Log.Write("clipes", e); return; } Dispatcher.BeginInvoke(new Action(delegate { thumbs.Children.Clear(); none.Visibility = l.Count == 0 ? Visibility.Visible : Visibility.Collapsed; foreach (ClipFile c in l) { ClipFile k = c; Button b = Capas.Nova(c, new Grid { Height = 96 }, null, () => Go(k.Path)); b.Margin = new Thickness(0, 0, 10, 10); b.ToolTip = c.Game + ", " + Clips.When(c.When); thumbs.Children.Add(b); } })); }); }
    }
}

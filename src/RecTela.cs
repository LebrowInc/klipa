// Janela do Klipa Recorder: o nome do jogo em letra gigante, passando por trás do painel de vidro com a fita e os botões, e os clipes embaixo.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using System.Windows.Threading;
using IOPath = System.IO.Path;
[assembly: System.Reflection.AssemblyTitle("Klipa Recorder")]
[assembly: System.Reflection.AssemblyProduct("Klipa")]
[assembly: System.Reflection.AssemblyDescription("Guarda os últimos minutos do seu jogo")]
[assembly: System.Reflection.AssemblyCompany(Klipa.Logo.Autor)]
[assembly: System.Reflection.AssemblyCopyright("© 2026 " + Klipa.Logo.Autor)]
[assembly: System.Reflection.AssemblyVersion("0.25.0.0")]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]

namespace Klipa
{
    public static class RecApp
    {
        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern int RegisterWindowMessage(string s);
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, int m, IntPtr w, IntPtr l);
        public static readonly int ShowMsg = RegisterWindowMessage("Klipa.Recorder.Mostrar"); static string me { get { return System.Reflection.Assembly.GetExecutingAssembly().Location; } }

        [STAThread]
        static int Main(string[] a)
        {
            Seguro.Portas(); if (a.Contains("--fundo")) Queda.Espera(a); int i = Array.IndexOf(a, "--dados"); if (i >= 0 && i + 1 < a.Length) Log.Dir = IOPath.GetFullPath(a[i + 1]); else Log.Bring(); if (i >= 0) Jogadas.Porta++; if (a.Contains("--fundo")) return Agent.Run(i >= 0); if (a.Contains("--limpar")) return Agent.Limpar(i >= 0); if (a.Length > 1 && a[0] == "--montar") return Partidas.Child(a[1], Wire.Id, Agent.LoadSettings(), Games.Folder, i >= 0 ? 3 : Partidas.Curta); if (a.Contains("--sair")) return Leave(); if (a.Contains("--canto")) return Cantinho_(a); return Window_(a);
        }
        /// <summary>O instalador usa isto para fechar o motor com calma antes de trocar o arquivo.</summary>
        static int Leave() { try { Wire.Ask(new RecAsk { C = "sair" }, 1500); } catch (Exception) { /* o motor já não está; o cantinho pode estar */ } bool foi = Sumiu(".motor", 90); Wire.Aviso("sai").Set(); Sumiu(".canto", 20); return foi ? 0 : 1; }
        static bool Sumiu(string quem, int vezes) { for (int n = 0; n < vezes; n++) { bool gone; using (Mutex m = new Mutex(false, Wire.Id + quem, out gone)) if (gone) return true; Thread.Sleep(100); } return false; }
        // separado de Main para o motor em segundo plano nunca carregar a parte de janelas
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        static int Window_(string[] a)
        {
            Novo.Qual = "Recorder";             if (a.Length > 1 && a[0] == "--teste-rec") return RecTest.Run(a[1], a.Length > 2 ? a[2] : "");
            bool first; using (Mutex m = new Mutex(true, Wire.Id + ".janela", out first))
            {
                if (!first) { PostMessage((IntPtr)0xffff, ShowMsg, IntPtr.Zero, IntPtr.Zero); return 0; } AppDomain.CurrentDomain.UnhandledException += (o, e) => Log.Write("erro fatal: " + e.ExceptionObject); Wake(); Application app = new Application(); Settings s = Agent.LoadSettings(); Setup(s); RecWindow w = new RecWindow(s); if (!a.Contains("--dados")) { Lugar.Volta(w, "recorder"); w.Closing += delegate { Lugar.Guarda(w, "recorder"); }; } app.DispatcherUnhandledException += (o, e) => { Log.Write("tela", e.Exception); e.Handled = true; w.Notice("Algo deu errado: " + e.Exception.Message, true); }; return app.Run(w);
            }
        }
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)] static int Cantinho_(string[] a) { return Cantinho.Open(a); }
        /// <summary>Abre a janela, ou traz a que já está aberta, no clipe pedido.</summary>
        public static void Abrir(string what) { try { if (what != "") File.WriteAllText(IOPath.Combine(Log.Dir, "abrir.txt"), what, System.Text.Encoding.UTF8); Process.Start(new ProcessStartInfo(me, Dados) { UseShellExecute = false }).Dispose(); } catch (Exception e) { Log.Write("abrir a janela", e); } }
        public static string Pedido() { try { string f = IOPath.Combine(Log.Dir, "abrir.txt"); if (!File.Exists(f)) return ""; string s = File.ReadAllText(f, System.Text.Encoding.UTF8); File.Delete(f); return s; } catch (IOException) { return ""; } }
        public static void Setup(Settings s) { U.LoadStyles(); U.ApplyTheme(s); }
        public static string Dados { get { return Log.Dir == IOPath.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Klipa") ? "" : " --dados \"" + Log.Dir + "\""; } }
        /// <summary>Garante que o motor está de pé.</summary>
        public static void Wake() { bool there; using (Mutex m = new Mutex(false, Wire.Id + ".motor", out there)) if (!there) return; try { Process.Start(new ProcessStartInfo(me, "--fundo" + Dados) { UseShellExecute = false }).Dispose(); } catch (Exception e) { Log.Write("ligar o motor", e); } }
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        public static bool WithWindows { get { using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunKey)) return k != null && k.GetValue("Klipa Recorder") != null; } set { using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RunKey)) if (value) k.SetValue("Klipa Recorder", "\"" + me + "\" --fundo"); else k.DeleteValue("Klipa Recorder", false); } }
    }

    /// <summary>Mosaico: o clipe mais novo ocupa quatro espaços, os outros um.</summary>
    public sealed class Mosaic : Panel
    {
        const double Gap = 16; int cols; double cw, ch;
        void Plan(double w) { cols = Math.Max(2, (int)((w + Gap) / (236 + Gap))); cw = (w - Gap * (cols - 1)) / cols; ch = cw * 9 / 16; }
        Rect Slot(int i, bool lead) { if (lead && i == 0) return new Rect(0, 0, cw * 2 + Gap, ch * 2 + Gap); int side = lead ? cols - 2 : 0; if (lead) { i--; if (i < side * 2) return new Rect((2 + i % side) * (cw + Gap), i / side * (ch + Gap), cw, ch); i -= side * 2; } int row = i / cols + (lead ? 2 : 0); return new Rect(i % cols * (cw + Gap), row * (ch + Gap), cw, ch); }
        bool Lead { get { return cols >= 3 && Children.Count >= 3; } }
        protected override Size MeasureOverride(Size a) { double w = double.IsInfinity(a.Width) ? 900 : a.Width, h = 0; Plan(w); for (int i = 0; i < Children.Count; i++) { Rect r = Slot(i, Lead); Children[i].Measure(r.Size); h = Math.Max(h, r.Bottom); } return new Size(w, h); }
        protected override Size ArrangeOverride(Size a) { Plan(a.Width); for (int i = 0; i < Children.Count; i++) Children[i].Arrange(Slot(i, Lead)); return a; }
    }

    public sealed class RecWindow : Window
    {
        public Settings S; public RecState St = new RecState(); public readonly Film Film = new Film(); public readonly Luzes Back_ = new Luzes(); readonly Grid root = new Grid(), night = new Grid(), area = new Grid(), over = new Grid { Visibility = Visibility.Collapsed }; readonly Letreiro head = new Letreiro(); readonly Vidro dock = new Vidro { Raio = 44 }, tela = new Vidro { Raio = 44 }; readonly Button telaB; readonly TextBlock telaSub; readonly ContentControl telaKey = new ContentControl { Focusable = false, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) }; bool lado; readonly ScrollViewer page; readonly TextBlock state, sub; readonly System.Windows.Shapes.Ellipse rec; readonly CheckBox live; readonly Button main, mark, lng, lens, wrong; readonly TextBlock wholeSub, lngText; bool? asked; /// <summary>Chegou notícia do motor.</summary>
        public event Action Fresh; readonly RadioButton[] tabs; readonly Button match; bool matches; readonly Mosaic grid = new Mosaic(); readonly WrapPanel chips = new WrapPanel(); readonly TextBlock none, total; readonly Border toast; readonly DispatcherTimer beat = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) }, toastTimer = new DispatcherTimer(); bool asking; int serial = -1, lost; string only = ""; List<ClipFile> clips = new List<ClipFile>(); public bool Quiet, Capturing; Button maxBtn; Action overClosed, before; int scan;

        public RecWindow(Settings s)
        {
            S = s; St.On = s.Replay; Title = "Klipa Recorder"; Width = Math.Min(1280, SystemParameters.WorkArea.Width * 0.94); Height = Math.Min(820, SystemParameters.WorkArea.Height * 0.94); WindowStartupLocation = WindowStartupLocation.CenterScreen; UseLayoutRounding = true; SnapsToDevicePixels = true; FontFamily = Letra.Texto; FontWeight = FontWeights.SemiBold; SetResourceReference(BackgroundProperty, "Panel"); SetResourceReference(ForegroundProperty, "Text");
            using (Stream i = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("klipa.ico")) Icon = BitmapFrame.Create(i, BitmapCreateOptions.None, BitmapCacheOption.OnLoad); WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = 56, ResizeBorderThickness = new Thickness(6), GlassFrameThickness = new Thickness(0, 0, 0, 1), CornerRadius = new CornerRadius(0), UseAeroCaptionButtons = false });
            root.Children.Add(Back_);
            // ---- o que está acontecendo ----
            rec = new System.Windows.Shapes.Ellipse { Width = 10, Height = 10, Fill = Dobra.B("#FF4A22"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 1, 9, 0) }; state = U.T("", 18, "Text"); state.TextWrapping = TextWrapping.NoWrap; sub = U.T("", 14.5, "Mut"); sub.Margin = new Thickness(0, 1, 0, 0); sub.MaxHeight = 40; sub.TextTrimming = TextTrimming.CharacterEllipsis; live = Key_("Live Screen"); live.Margin = new Thickness(0, 0, 18, 0); live.Click += delegate { Turn(live.IsChecked == true); };
            main = U.Btn("", Press, "Pill"); mark = U.Btn("", () => Send("marcar"), "Glass"); mark.ToolTip = Marca_; lng = U.Btn("", Direto, "Glass"); System.Windows.Shapes.Ellipse dot = new System.Windows.Shapes.Ellipse { Width = 11, Height = 11, VerticalAlignment = VerticalAlignment.Center }; dot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, "Rec"); lng.Content = U.H(0, dot, lngText = new TextBlock { Text = "Gravar direto", Margin = new Thickness(10, 0, 0, 0) }); AutomationProperties.SetName(lng, "Gravar direto"); lng.ToolTip = "Gravar direto";
            lens = U.Drop("", "Guardar os últimos", () => U.Menu(Settings.Spans.Select(v => (object)U.Item(Settings.SpanName(v), null, () => Keep(v), true, v == S.ReplayMin)).ToArray())); lens.Style = (Style)Application.Current.FindResource("Glass"); wrong = U.Btn("", null, "Plain"); wrong.Click += delegate { string[] p = ((string)wrong.Tag).Split('|'); Mark(p[1], p[0] == "jogo" ? 1 : 0); }; foreach (Button b in new[] { wrong, lng, lens, mark, main }) { b.Height = 52; b.FontSize = 15.5; b.Margin = new Thickness(8, 0, 0, 0); } main.Padding = new Thickness(26, 0, 24, 0);
            StackPanel first = U.H(0, rec, state), says = U.V(first, sub); says.VerticalAlignment = VerticalAlignment.Center; StackPanel acts = U.H(0, wrong, lng, lens, mark, main); acts.VerticalAlignment = VerticalAlignment.Center; DockPanel row = new DockPanel { Height = 56, Margin = new Thickness(24, 20, 20, 20) }; DockPanel.SetDock(acts, Dock.Right); DockPanel.SetDock(live, Dock.Left); row.Children.Add(acts); row.Children.Add(live); row.Children.Add(says); DockPanel.SetDock(row, Dock.Top); DockPanel in_ = new DockPanel(); in_.Children.Add(row); Film.Margin = new Thickness(20, 0, 20, 20); in_.Children.Add(Film); dock.Child = in_; area.Children.Add(heroi); area.Children.Add(head); area.Children.Add(dock); Film.Picked += Paint;
            // ---- gravar a tela, sem jogo: um painel só dele, enquanto nada está sendo gravado ----
            System.Windows.Shapes.Ellipse big = new System.Windows.Shapes.Ellipse { Width = 16, Height = 16 }; big.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, "Rec"); Border round = new Border { Width = 48, Height = 48, CornerRadius = new CornerRadius(24), Child = big, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 15, 0) }; round.SetResourceReference(Border.BackgroundProperty, "Pilula"); telaSub = U.T("", 14.5, "Mut"); telaSub.TextWrapping = TextWrapping.NoWrap; TextBlock tn = U.T("Gravar direto", 18, "Text"); tn.TextWrapping = TextWrapping.NoWrap; StackPanel ts = U.V(tn, telaSub); ts.VerticalAlignment = VerticalAlignment.Center; DockPanel tp = new DockPanel { Margin = new Thickness(24, 0, 24, 0) }; DockPanel.SetDock(round, Dock.Left); DockPanel.SetDock(telaKey, Dock.Right); tp.Children.Add(round); tp.Children.Add(telaKey); tp.Children.Add(ts); tela.Child = tp; telaB = tela.Botao("Gravar direto", Direto); area.Children.Add(telaB);
            // ---- a partida inteira, sempre à vista ----
            TextBlock wn = U.T("Gravar a partida inteira", 15.5, "Text"), seta = U.Glyph("\uE76C", 12); wn.TextWrapping = TextWrapping.NoWrap; wn.VerticalAlignment = VerticalAlignment.Center; wholeSub = U.T("", 14.5, "Mut"); wholeSub.VerticalAlignment = VerticalAlignment.Center; wholeSub.Margin = new Thickness(12, 0, 14, 0); seta.Opacity = .7; match = U.Btn("", () => ShowSettings("Partida inteira"), "Glass"); match.Content = U.H(0, wn, wholeSub, seta); match.Height = 46; match.Padding = new Thickness(20, 0, 17, 0); AutomationProperties.SetName(match, "Ajustar a gravação da partida inteira");
            // ---- os clipes ----
            total = U.T("", 14.5, "Mut"); chips.Margin = new Thickness(0, 0, 0, 0); chips.VerticalAlignment = VerticalAlignment.Center; none = U.T("", 17, "Mut"); none.HorizontalAlignment = HorizontalAlignment.Center; none.TextAlignment = TextAlignment.Center; none.Margin = new Thickness(36, 44, 36, 30); list = U.T("", 23, "Text"); StackPanel lt = U.V(list, total); lt.VerticalAlignment = VerticalAlignment.Center; lt.Margin = new Thickness(0, 0, 22, 0); DockPanel bar = new DockPanel { Margin = new Thickness(38, 26, 36, 18), MinHeight = 46 }; DockPanel.SetDock(match, Dock.Right); match.VerticalAlignment = VerticalAlignment.Center; bar.Children.Add(match); bar.Children.Add(lt); bar.Children.Add(chips); grid.Margin = new Thickness(36, 0, 36, 36); page = U.Scroll(U.V(area, bar, none, grid)); Topo.Some(page, 66, 104); night.Children.Add(page);
            Button dir = U.Btn("Abrir pasta", () => Folder(S.ClipFolder), "Pill"); dir.Height = 46; dir.FontSize = 15; where = dir; night.Children.Add(Topo.Menu(new[] { "Clipes", "Partidas", "Ajustes" }, 0, i => { if (i == 2) { tabs[matches ? 1 : 0].IsChecked = true; ShowSettings(); } else ShowWall(i == 1); }, dir, out tabs)); night.Children.Add(Bar()); root.Children.Add(night);
            Panel.SetZIndex(over, 5); root.Children.Add(over); novo = new NovoCartao(s, SaveSettings, Notice) { Calma = "Seus clipes e ajustes ficam.", Espera = () => St.Long || St.Saving || St.Making != "" || St.Running && St.Game != "" ? "Entra quando o jogo fechar." : null, Reiniciar = () => { if (Quiet) return; Grid adeus = null; adeus = NovoCartao.Despede(root, () => { if (Novo.Instalar(true)) { trocou = true; Close(); } else root.Children.Remove(adeus); }); } }; Panel.SetZIndex(novo, 9); root.Children.Add(novo); toast = U.Box(null, "Pop", 22, new Thickness(22, 12, 22, 13)); toast.HorizontalAlignment = HorizontalAlignment.Center; toast.VerticalAlignment = VerticalAlignment.Bottom; toast.Margin = new Thickness(0, 0, 0, 30); toast.Visibility = Visibility.Collapsed; toast.MaxWidth = 620; Panel.SetZIndex(toast, 9); root.Children.Add(toast); toastTimer.Tick += delegate { toastTimer.Stop(); toast.Visibility = Visibility.Collapsed; };
            Content = root; Lugar.Encaixa(this, root, 860, 600); beat.Tick += delegate { Poll(); }; beat.Start(); Paint(); Rescan(); StateChanged += delegate { root.Margin = WindowState == WindowState.Maximized ? new Thickness(7) : new Thickness(0); maxBtn.Content = WindowState == WindowState.Maximized ? "\uE923" : "\uE922"; }; Activated += delegate { Rescan(); Anda(); }; Deactivated += delegate { Anda(); }; StateChanged += delegate { Anda(); }; IsVisibleChanged += delegate { Anda(); }; over.IsVisibleChanged += delegate { Anda(); }; Closed += delegate { Solta(); if (fundo != null) fundo.Fecha(); };
            SourceInitialized += delegate { IntPtr p = new WindowInteropHelper(this).Handle; int dark = U.Dark ? 1 : 0; Native.DwmSetWindowAttribute(p, 20, ref dark, 4); HwndSource.FromHwnd(p).AddHook(delegate (IntPtr a, int msg, IntPtr b, IntPtr c, ref bool done) { if (msg == RecApp.ShowMsg) { if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal; Activate(); Native.SetForegroundWindow(p); Asked(); done = true; } return IntPtr.Zero; }); };
            root.SizeChanged += delegate { Paint(); }; PreviewKeyDown += (o, e) => { if (Capturing) return; if (novo.Aberta && e.Key == Key.Escape) { novo.Fecha(); e.Handled = true; return; } if (e.Key == Key.Escape && solto != null) { Larga(); e.Handled = true; return; } if (e.Key == Key.Escape && over.Visibility == Visibility.Visible) { Back(); e.Handled = true; } }; Closed += delegate { if (!Quiet && !trocou && novo.AoFechar) Novo.Instalar(false); beat.Stop(); before = null; Back(); /* o motor segue no cantinho, sem avisar: quem quiser vê o K lá */ }; ContentRendered += delegate { Asked(); if (!Quiet) novo.Comecar(); };
        }
        readonly Button where; readonly TextBlock list; static CheckBox Key_(string n) { CheckBox c = new CheckBox { Style = (Style)Application.Current.FindResource("Live"), VerticalAlignment = VerticalAlignment.Center }; AutomationProperties.SetName(c, n); return c; }
        public static void Folder(string p) { try { Directory.CreateDirectory(p); Process.Start(p); } catch (Exception e) { Log.Write("abrir a pasta", e); } }
        /// <summary>O nome fica do maior tamanho que cabe, e o painel de vidro cobre o pé dele.</summary>
        void Fit()
        {
            double w = root.ActualWidth, h = root.ActualHeight; if (w < 50) return; bool film = Film.Visibility == Visibility.Visible; string t = say; double size = Math.Max(54, Math.Min(head.Cabe(t, w * .164, w - 132), h * .3)), top = Math.Round(76 + Math.Max(16, h * .03) + size * .56), tall = 96 + (film ? 92 : 0); bool mais = St.Seen != "" && St.Near == ""; /* o botão "é um jogo" precisa de lugar */ double tw = !lado ? 0 : mais && w < 1080 ? 256 : Math.Round((w - 72 - 14) / 2); bool caps = tw > 330; dock.Por(36, top, w - 72 - (lado ? tw + 14 : 0), tall); telaB.Visibility = lado ? Visibility.Visible : Visibility.Collapsed; if (lado) { tela.Por(w - 36 - tw, top, tw, tall); telaKey.Visibility = caps ? Visibility.Visible : Visibility.Collapsed; string k = Teclas.Pretty(S.HotRec); telaSub.Text = caps ? "Sua tela, agora" : k.Replace("+", " + "); if (!Equals(telaKey.Tag, k)) { telaKey.Tag = k; telaKey.Content = U.Caps(k); AutomationProperties.SetHelpText(telaB, k); } head.Por(t, size, w / 2, top + size * .13, w, dock, tela); } else head.Por(t, size, w / 2, top + size * .13, w, dock); area.Height = top + tall; heroi.Height = top; heroi.Width = w;
            bool wide = w > 1180, mid = w > 1000; lngText.Visibility = wide || !(St.Running && !St.Long) ? Visibility.Visible : Visibility.Collapsed; lng.Width = lngText.Visibility == Visibility.Visible ? double.NaN : 52; lng.Padding = lngText.Visibility == Visibility.Visible ? new Thickness(20, 0, 20, 0) : new Thickness(0); keys = mid;
        }
        /// <summary>A arte do jogo que está sendo gravado, ou do último que virou clipe. Fica atrás do título e some antes dos painéis.</summary>
        readonly Border heroi = new Border { IsHitTestVisible = false, VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Center, OpacityMask = Dobra.G(0, 0, 0, 1, 0, "#80000000", .3, "#FF000000", .6, "#A0000000", 1, "#00000000") }; string deQuem;
        /// <summary>Os vídeos do fundo. Só andam com a janela na frente e sem jogo aberto; fora isso ficam parados, sem gastar nada.</summary>
        public static bool Sempre; Cena fundo; readonly List<Cena> cartoes = new List<Cena>(); public Cena Fundo { get { return fundo; } } public int Cartoes { get { return cartoes.Count; } }
        bool Mexe { get { return S.Scenes && !Herois.Fora && SystemParameters.ClientAreaAnimation; } }
        public void Anda() { bool ok = (IsActive || Sempre) && IsVisible && WindowState != WindowState.Minimized && St.Game == ""; if (fundo != null) fundo.Toca(ok && hello == null && over.Visibility != Visibility.Visible); foreach (Cena c in cartoes) c.Toca(ok && hello != null); }
        void Solta() { foreach (Cena c in cartoes) c.Fecha(); cartoes.Clear(); }
        /// <summary>Ligou ou desligou os vídeos em Ajustes.</summary>
        public void Videos() { if (fundo != null) fundo.Fecha(); fundo = null; deQuem = null; if (!S.Scenes) Cenas.Apaga(); Paint(); }
        /// <summary>O jogo de agora ou, sem nenhum aberto, o do clipe mais novo.</summary>
        public string Ultimo { get { return St.Game != "" ? St.Game : clips.Count == 0 ? "" : clips.OrderByDescending(x => x.When).First().Game; } }
        void Heroi_()
        {
            bool run = St.Game != ""; ClipFile c = run || clips.Count == 0 ? null : clips.OrderByDescending(x => x.When).First(); string g = run ? St.Game : c != null ? c.Game : "", key = g + "|" + run; heroi.Opacity = U.Dark ? .36 : .3; Anda(); if (key == deQuem) return; deQuem = key; if (fundo != null && !run) { heroi.Background = Pinta(fundo.Imagem); return; }
            Herois.Pedir(g, run ? St.Exe : "", run, S.NotGames, 1, l => { if (key != deQuem) return; ImageBrush had = heroi.Background as ImageBrush; if (run || had == null || !(had.ImageSource is DrawingImage)) heroi.Background = l.Count > 0 ? Pinta(l[0].Arte) : null; });
            if (!run && Mexe) Cenas.Pedir(g, l => { if (!Mexe || key != deQuem) return; if (fundo != null) fundo.Fecha(); Cena v = fundo = new Cena(l); v.Pronta += () => { if (fundo == v && St.Game == "") heroi.Background = Pinta(v.Imagem); }; Anda(); });
        }
        static Brush Pinta(ImageSource s) { return new ImageBrush(s) { Stretch = Stretch.UniformToFill, AlignmentY = s is DrawingImage ? AlignmentY.Center : AlignmentY.Top }; }
        bool keys = true; string say = "";
        /// <summary>O apoio fica quieto no alto: só fora do jogo, e só para quem já tem alguns clipes.</summary>
        Button help; void Help_() { help.Visibility = Apoio.On && hello == null && St.Game == "" && !St.Long && clips.Count >= 5 ? Visibility.Visible : Visibility.Collapsed; }
        FrameworkElement Bar()
        {
            Button mn = Cap("\uE921", "Minimizar", () => WindowState = WindowState.Minimized), cl = Cap("\uE8BB", "Fechar a janela", Close); maxBtn = Cap("\uE922", "Maximizar", () => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized); help = U.Btn("Apoiar", () => ShowSettings("Sobre"), "Quiet"); help.Visibility = Visibility.Collapsed; help.HorizontalAlignment = HorizontalAlignment.Left; help.VerticalAlignment = VerticalAlignment.Top; help.Margin = new Thickness(24, 28, 0, 0); help.Height = 38; WindowChrome.SetIsHitTestVisibleInChrome(help, true); StackPanel r = U.H(0, Seta(), mn, maxBtn, cl); r.HorizontalAlignment = HorizontalAlignment.Right; r.VerticalAlignment = VerticalAlignment.Top; Border rb = new Border { Child = r, CornerRadius = new CornerRadius(20), Height = 40, Padding = new Thickness(4, 0, 4, 0), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 9, 10, 0) }; rb.SetResourceReference(Border.BackgroundProperty, "Pilula"); r.VerticalAlignment = VerticalAlignment.Center; Grid g = new Grid(); g.Children.Add(help); g.Children.Add(rb); return g;
        }
        Button Cap(string g, string tip, Action a) { Button b = U.Btn(g, a, "Cap"); b.ToolTip = tip; AutomationProperties.SetName(b, tip); WindowChrome.SetIsHitTestVisibleInChrome(b, true); return b; }

        /// <summary>O cantinho pediu para abrir num clipe, ou nos Ajustes.</summary>
        Boasvindas hello; readonly NovoCartao novo; bool trocou; NovoBotao Seta() { return new NovoBotao(S, SaveSettings, () => novo) { Margin = new Thickness(0, 0, 4, 0) }; } public NovoCartao Novidade { get { return novo; } }
        /// <summary>Boas-vindas: uma tela só, na primeira vez, e de novo em Sobre.</summary>
        public void Hello()
        {
            if (hello != null) return; Back(); before = null; hello = new Boasvindas("Só jogue", "Seus clipes ficam em " + Falas.Curto(S.ClipFolder) + ".", new[] { new Cartao { Icone = "\uE81C", Nome = "Salve o que passou", Texto = "Fez uma jogada boa? Fique tranquilo, você ainda pode salvar." }, new Cartao { Icone = "\uE945", Nome = "Jogue sem travar", Texto = "Capture os melhores momentos do seu jogo com um programa super leve." }, new Cartao { Icone = "\uE72A", Nome = "Começar", Texto = "Ligue a Live Screen e abra um jogo.", Comeca = true } }, Bye); Boasvindas mine = hello; Herois.Pedir("", "", false, S.NotGames, 2, l => { if (l.Count == 2) mine.Fotos(l.Select(x => (ImageSource)x.Corta(1.05)).ToArray()); });
            if (Mexe) Cenas.Pedir("", l => { if (hello != mine || l.Count < 2) return; Solta(); Cena a = new Cena(l.Take(1)), b = new Cena(l.Skip(1).Take(1)); int n = 0; Action ok = () => { if (++n == 2 && hello == mine) mine.Fotos(a.Imagem, b.Imagem); }; a.Pronta += ok; b.Pronta += ok; cartoes.Add(a); cartoes.Add(b); Anda(); });
            night.Children.Insert(night.Children.Count - 1, hello); page.Visibility = Visibility.Hidden; Back_.Visibility = Visibility.Hidden; Help_();
        }
        void Bye() { if (hello == null) return; night.Children.Remove(hello); hello = null; Solta(); page.Visibility = Back_.Visibility = Visibility.Visible; if (!S.Welcomed) { S.Welcomed = true; SaveSettings(); } Paint(); }
        void Asked() { string p = RecApp.Pedido(); if (p == "") { if (!S.Welcomed) Hello(); return; } Bye(); if (p == "?ajustes") { ShowSettings(); return; } string f = S.ClipFolder; ThreadPool.QueueUserWorkItem(delegate { ClipFile c = null; try { c = Clips.Scan(f).FirstOrDefault(x => string.Equals(x.Path, p, StringComparison.OrdinalIgnoreCase)); } catch (Exception e) { Log.Write("clipes", e); } if (c != null) Dispatcher.BeginInvoke(new Action(delegate { ShowClip(c); })); }); }

        // ---------------- conversa com o motor ----------------
        void Poll()
        {
            if (asking || Quiet) return; asking = true; RecAsk q; lock (queue) q = queue.Count > 0 ? queue.Dequeue() : new RecAsk(); ThreadPool.QueueUserWorkItem(delegate { RecState s = null; try { s = Wire.Ask(q, 1500); } catch (Exception e) { if (!(e is IOException || e is TimeoutException)) Log.Write("pergunta", e); } Dispatcher.BeginInvoke(new Action(delegate { asking = false; if (s == null) { if (++lost == 2 || lost % 15 == 0) RecApp.Wake(); if (q.C != "estado") lock (queue) queue.Enqueue(q); return; } lost = 0; Got(s); if (q.C != "estado") { Action<RecState> d; if (answers.TryGetValue(q, out d)) { answers.Remove(q); d(s); } Poll(); } else lock (queue) if (queue.Count > 0) Poll(); })); });
        }
        readonly Queue<RecAsk> queue = new Queue<RecAsk>(); readonly Dictionary<RecAsk, Action<RecState>> answers = new Dictionary<RecAsk, Action<RecState>>();
        public void Send(string c, double a = 0, double b = 0, string t = "", Action<RecState> done = null) { RecAsk q = new RecAsk { C = c, A = a, B = b, T = t }; if (done != null) answers[q] = done; lock (queue) queue.Enqueue(q); Poll(); }
        /// <summary>1 é jogo, 0 não é, -1 volta ao automático. Vale aqui e no motor.</summary>
        public void Mark(string path, int how) { Games.Mark(S, path, how); Send(how == 1 ? "jogo" : how == 0 ? "naojogo" : "automatico", 0, 0, path); }
        public void SaveSettings() { Send("ajustar", 0, 0, new JavaScriptSerializer().Serialize(S)); }
        public void Got(RecState s) { bool make = s.Making != St.Making || s.Wait != St.Wait; St = s; if (make) Empty_(); if (WindowState == WindowState.Minimized) return; Paint(); if (Fresh != null) Fresh(); if (s.Serial != serial) { bool fresh = serial >= 0; serial = s.Serial; Rescan(); if (fresh && !Quiet && WindowState != WindowState.Minimized) Notice(Clips.IsMatch(s.Last) ? "Partida guardada" : "Clipe salvo", false); } }

        /// <summary>A chave da Live Screen, a mesma na tela inicial e nos Ajustes.</summary>
        public void Turn(bool on) { asked = on; Send("ligar", on ? 1 : 0, 0, "", r => { asked = null; Paint(); if (Fresh != null) Fresh(); }); }
        public bool Lit { get { return asked ?? St.On; } } public string Says { get { return state.Text; } } public string Why { get { return sub.Text; } }
        // ---------------- o que está acontecendo ----------------
        void Paint()
        {
            novo.Casa = hello == null; Help_(); bool on = St.On, idle = St.On && !St.Running && !St.Long, run = St.Running && !St.Long, live_ = St.Long || St.Running && !St.Frozen && !St.Hidden; string h, a, u; Falas.De(St, S, out h, out a, out u); if (run && St.Game != "" && !St.Hidden && St.KeyError == "" && St.Match > 1) u = "Partida inteira: " + U.Short(St.Match) + " até agora"; else if (run && keys && St.Game != "" && u.StartsWith(Teclas.Pretty(S.HotSave) + " salva")) u = ""; /* o botão ao lado já diz a tecla */
            if (St.Max <= 0) St.Max = S.ReplayMin * 60; Film.Feed(St); if (Film.Has) u = "O pedaço começa há " + U.Short(St.Now - Film.A) + ". Esc desfaz."; Film.Visibility = St.Have > 0 && !St.Frozen && (St.Game != "" || St.Long || !S.OnlyGames) ? Visibility.Visible : Visibility.Collapsed; say = h; state.Text = a; rec.Visibility = live_ ? Visibility.Visible : Visibility.Collapsed; sub.Text = u; sub.Visibility = u == "" ? Visibility.Collapsed : Visibility.Visible; if (asked == null) live.IsChecked = on; live.Visibility = St.Long ? Visibility.Collapsed : Visibility.Visible; where.ToolTip = S.ClipFolder; lado = !St.Long && !St.Running && !St.Saving && St.Have <= 0; Fit();
            string span = Teclas.Span(S.ReplayMin * 60); if (St.Long) Main("Parar e salvar", keys ? Teclas.Pretty(S.HotRec) : ""); else if (St.Saving) Main("Salvando…", ""); else if (Film.Has) Main("Salvar " + U.Short(Film.B - Film.A), ""); else Main("Salvar " + span, keys ? Teclas.Pretty(S.HotSave) : ""); main.IsEnabled = !St.Saving; main.Visibility = run || St.Long || St.Saving ? Visibility.Visible : Visibility.Collapsed;
            mark.Visibility = run && St.Game != "" ? Visibility.Visible : Visibility.Collapsed; Two(mark, "Marcar", keys ? Teclas.Pretty(S.HotMark) : ""); lng.Visibility = St.Long || lado ? Visibility.Collapsed : Visibility.Visible; Two(lens, run ? "" : "Guardar " + span, "\uE70D"); lens.Width = run ? 52 : double.NaN; lens.Padding = new Thickness(run ? 0 : 20, 0, run ? 0 : 18, 0); wholeSub.Text = S.Matches ? "Ligada" : "Desligada";
            string seen = idle && St.Near == "" ? St.Seen : ""; wrong.Visibility = seen != "" || St.Game != "" && !St.Long && ActualWidth > 1240 ? Visibility.Visible : Visibility.Collapsed; if (seen != "") { Set(wrong, IOPath.GetFileNameWithoutExtension(seen) + " é um jogo"); wrong.Tag = "jogo|" + seen; } else if (St.Game != "") { Set(wrong, "Não é jogo"); wrong.Tag = "naojogo|" + St.Exe; } lens.Visibility = St.Long || lado && (wrong.Visibility == Visibility.Visible || ActualWidth < 1080) ? Visibility.Collapsed : Visibility.Visible; Scene(); Heroi_();
        }
        /// <summary>Quanto tempo a Live Screen guarda. Trocar não apaga o que já está na fita.</summary>
        public void Keep(double min) { S.ReplayMin = min; SaveSettings(); Paint(); }
        /// <summary>Botão com um texto e, menor e mais apagado, a tecla ou a seta.</summary>
        static void Two(Button b, string s, string k) { string key = s + "|" + k; if (Equals(b.Tag, key)) return; b.Tag = key; bool arrow = k == "\uE70D"; TextBlock t = new TextBlock { Text = s }, q = new TextBlock { Text = k.Replace('+', ' '), FontSize = arrow ? 12 : 13, Opacity = .66, Margin = new Thickness(s == "" ? 0 : 11, 1, 0, 0), VerticalAlignment = VerticalAlignment.Center }; if (arrow) q.FontFamily = U.Icons; b.Content = k == "" ? (object)s : s == "" ? q : (object)U.H(0, t, q); if (!arrow) AutomationProperties.SetName(b, s); }
        void Main(string s, string k) { Two(main, s, k); }
        static void Set(Button b, string s) { if (Equals(b.Content, s)) return; b.Content = s; AutomationProperties.SetName(b, s); }
        /// <summary>Para que serve marcar, igual aqui e nos Ajustes.</summary>
        internal const string Marca_ = "Foi boa? Aperte, e a partida guarda onde ela está";
        /// <summary>Um painel pequeno pergunta o que gravar. Só a tecla começa sem perguntar.</summary>
        void Direto()
        {
            if (St.Long) { Send("direto"); return; } if (solto != null) return; Grid g = solto = new Grid { Background = new SolidColorBrush(Color.FromArgb(150, 0, 0, 0)) }; g.MouseLeftButtonDown += (o, e) => { if (e.OriginalSource == g) Larga(); }; Escolha pick = new Escolha(S, Math.Max(170, Math.Min(330, root.ActualHeight - 362)), (q, h, sons) => { S.DirQue = q; Larga(); Send("direto", h, sons, q); }); lista = pick; Titulo t = new Titulo("Gravar direto", 38); Button x = U.Icon("\uE711", "Fechar", Larga); DockPanel top = new DockPanel { Margin = new Thickness(0, 0, 0, 16) }; DockPanel.SetDock(x, Dock.Right); top.Children.Add(x); top.Children.Add(t); Border b = U.Box(U.V(top, pick), "Panel", 26, new Thickness(26, 20, 26, 26)); b.Width = 440; b.HorizontalAlignment = HorizontalAlignment.Center; b.VerticalAlignment = VerticalAlignment.Center; b.BorderThickness = new Thickness(1.4); b.SetResourceReference(Border.BorderBrushProperty, "DestaqueBorda"); g.Children.Add(b); Panel.SetZIndex(g, 7); KeyboardNavigation.SetTabNavigation(g, KeyboardNavigationMode.Cycle); root.Children.Add(g); Cantinho.Chega(b, 16); pick.Atualiza(); x.Focus();
        }
        Grid solto; Escolha lista; /* a pessoa abriu um programa e voltou: ele entra na lista */ protected override void OnActivated(EventArgs e) { base.OnActivated(e); if (solto != null && lista != null) lista.Atualiza(true); }
        public bool Escolhendo { get { return solto != null; } } public void Larga() { if (solto == null) return; root.Children.Remove(solto); solto = null; lista = null; }
        void Press() { if (St.Long) Send("direto"); else if (Film.Has) { Send("clipar", Film.A, Film.B); Film.Clear(); } else Send("clipar"); }
        /// <summary>A luz do fundo: prateada e fraca com a Live Screen desligada, mais forte ligada, laranja gravando.</summary>
        void Scene() { Back_.Mostrar(St.Long || St.Running && !St.Frozen ? "gravando" : Lit ? "ligada" : "prata"); }
        public void Notice(string s, bool error) { toast.Child = U.T(s, 14, error ? "Err" : "Text"); toast.Visibility = Visibility.Visible; toastTimer.Stop(); toastTimer.Interval = TimeSpan.FromSeconds(error ? 7 : 3); toastTimer.Start(); }

        // ---------------- clipes ----------------
        public void Rescan() { int n = ++scan; string f = S.ClipFolder; ThreadPool.QueueUserWorkItem(delegate { List<ClipFile> l; try { l = Clips.Scan(f); } catch (Exception e) { Log.Write("clipes", e); return; } Dispatcher.BeginInvoke(new Action(delegate { if (n != scan || clips.Count == l.Count && first && clips.Zip(l, (a, b) => a.Path == b.Path && a.Size == b.Size).All(x => x)) return; first = true; clips = l; Show_(); Help_(); })); }); } bool first;
        void Show_()
        {
            tabs[0].IsChecked = !matches; tabs[1].IsChecked = matches; List<ClipFile> mine = clips.Where(c => c.Match == matches).ToList(); List<string> games = mine.Select(c => c.Game).Distinct().ToList(); if (!games.Contains(only)) only = ""; chips.Children.Clear(); if (games.Count > 1) { games.Insert(0, "Tudo"); chips.Children.Add(U.Chips(games.Take(8).ToArray(), only == "" ? 0 : Math.Max(0, games.IndexOf(only)), i => { only = i == 0 ? "" : games[i]; Cards(); })); }
            list.Text = matches ? "Partidas" : "Clipes"; total.Text = mine.Count == 0 ? "" : mine.Count + (matches ? mine.Count == 1 ? " partida, " : " partidas, " : mine.Count == 1 ? " clipe, " : " clipes, ") + U.Bytes(mine.Sum(c => (double)c.Size)) + (matches ? " de " + S.MatchLimit.ToString("0") + " GB" : ""); total.Visibility = mine.Count == 0 ? Visibility.Collapsed : Visibility.Visible; Empty_(); Cards(); Paint();
        }
        void Empty_() { bool any = clips.Any(c => c.Match == matches), off = matches && !S.Matches, making = matches && (St.Making != "" || St.Wait != ""); none.Text = matches && St.Making != "" ? "Guardando a partida de " + St.Making + "…" : making ? "Uma partida fica pronta quando este jogo fechar" : off ? "Gravar a partida inteira está desligado" : matches ? "Quando o jogo fechar, a partida inteira aparece aqui" : "Nenhum clipe ainda"; none.Visibility = any && !making ? Visibility.Collapsed : Visibility.Visible; }
        /// <summary>Partida que não entra mais na conta do limite, ou que volta para ela.</summary>
        public string Hold(ClipFile c) { string p = Partidas.Keep(c, !c.Kept); Rescan(); Notice(c.Kept ? "Volta a sair quando faltar espaço" : "Esta partida não sai mais", false); return p; }
        void Cards() { grid.Children.Clear(); foreach (ClipFile c in clips.Where(x => x.Match == matches).Where(x => only == "" || x.Game == only).Take(120)) grid.Children.Add(Card(c)); }
        /// <summary>Capa clicável de um clipe, com borda branca quando o ponteiro ou o teclado chega nela.</summary>
        Button Thumb(ClipFile c, Grid pic, bool named)
        {
            Button b = Capas.Nova(c, pic, named, () => ShowClip(c));
            b.ContextMenu = U.Menu(U.Item("Assistir e cortar", null, () => ShowClip(c)), U.Item("Editar no Klipa Editor", null, () => Edit(c.Path)), U.Item("Copiar para colar no chat", null, () => Copy(c.Path)), U.Item("Mostrar na pasta", null, () => Reveal(c.Path)), c.Match ? U.Item("Nunca apagar", null, () => { try { Hold(c); } catch (Exception e) { Notice(e.Message, true); } }, true, c.Kept) : null, new Separator(), U.Item("Mandar para a lixeira", null, () => Trash(c.Path))); return b;
        }
        FrameworkElement Card(ClipFile c) { return Thumb(c, new Grid(), true); }
        public void Copy(string p) { try { System.Collections.Specialized.StringCollection l = new System.Collections.Specialized.StringCollection(); l.Add(p); Clipboard.SetFileDropList(l); Notice("Copiado", false); } catch (Exception e) { Log.Write("copiar", e); Notice("O Windows não deixou copiar agora. Tente de novo.", true); } }
        public static void Reveal(string p) { try { Process.Start(IOPath.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), "/select,\"" + p + "\""); } catch (Exception e) { Log.Write("mostrar na pasta", e); } }
        public void Trash(string p) { if (Clips.Trash(p)) { Back(); Rescan(); Notice("Foi para a lixeira", false); } else Notice("Não deu para apagar. O clipe está aberto em outro programa?", true); }
        public void Edit(string p) { string e = Clips.EditorExe; if (e == null) { Notice("O Klipa Editor não está instalado.", false); return; } try { Process.Start(e, "\"" + p + "\""); } catch (Exception x) { Notice(x.Message, true); } }

        // ---------------- telas por cima ----------------
        void Open(FrameworkElement e, Action closed) { Shut(); overClosed = closed; Grid g = new Grid(); Luzes z = new Luzes(true); z.Mostrar("mesa"); g.Children.Add(z); g.Children.Add(e); over.Children.Add(g); over.Visibility = Visibility.Visible; KeyboardNavigation.SetTabNavigation(over, KeyboardNavigationMode.Cycle); }
        void Shut() { Action a = overClosed; overClosed = null; foreach (Grid g in over.Children.OfType<Grid>()) g.Children.Clear(); over.Children.Clear(); over.Visibility = Visibility.Collapsed; if (a != null) a(); }
        /// <summary>Volta para a tela de onde a pessoa veio: do clipe para a lista.</summary>
        public void Back() { Action b = before; before = null; Shut(); if (b != null) b(); }
        public void ShowClip(ClipFile c) { before = null; ClipView v = new ClipView(this, c); Open(v, v.Stop); }
        /// <summary>Os clipes, ou as partidas inteiras, embaixo do painel.</summary>
        public void ShowWall(bool m) { Back(); if (matches != m) { matches = m; only = ""; page.ScrollToTop(); } Show_(); }
        /// <summary>Rola até os clipes.</summary>
        public void Down() { page.ScrollToVerticalOffset(area.Height - 90); }
        public void ShowSettings() { ShowSettings(null); }
        public void ShowSettings(string page) { before = null; RecSettings v = new RecSettings(this, page); Open(v, v.Stop); }
        public List<ClipFile> Clips_ { get { return clips; } }
        /// <summary>A barra da janela do Windows acompanha o tema.</summary>
        public void Recolor() { int d = U.Dark ? 1 : 0; Native.DwmSetWindowAttribute(new WindowInteropHelper(this).Handle, 20, ref d, 4); }
        /// <summary>Topo das telas por cima: voltar, título e os botões da janela.</summary>
        public FrameworkElement Head(FrameworkElement title) { Button b = U.IconText("\uE72B", "Voltar", Back, "Quiet"); b.Height = 38; b.FontSize = 15; WindowChrome.SetIsHitTestVisibleInChrome(b, true); DockPanel d = new DockPanel { Height = 66, Margin = new Thickness(22, 10, 14, 0) }; StackPanel r = U.H(0); r.VerticalAlignment = VerticalAlignment.Top; bool big = WindowState == WindowState.Maximized; Button mx = null; mx = Cap(big ? "\uE923" : "\uE922", "Maximizar", () => { bool was = WindowState == WindowState.Maximized; WindowState = was ? WindowState.Normal : WindowState.Maximized; mx.Content = was ? "\uE922" : "\uE923"; }); r.Children.Add(Seta()); r.Children.Add(Cap("\uE921", "Minimizar", () => WindowState = WindowState.Minimized)); r.Children.Add(mx); r.Children.Add(Cap("\uE8BB", "Fechar a janela", Close)); DockPanel.SetDock(r, Dock.Right); d.Children.Add(r); DockPanel.SetDock(b, Dock.Left); d.Children.Add(b); title.Margin = new Thickness(14, 0, 14, 0); title.VerticalAlignment = VerticalAlignment.Center; title.HorizontalAlignment = HorizontalAlignment.Left; d.Children.Add(title); return d; }
    }

    /// <summary>Barra de corte: quadros do clipe, duas pontas e a agulha.</summary>
    public sealed class TrimBar : FrameworkElement
    {
        readonly string path; readonly double dur; static readonly Brush ink = Brushes.White; public double A, B, Pos, From, To; /* o trecho à vista; numa partida longa, um momento abre a barra em volta dele */ public double[] Marks = new double[0]; public event Action<double> Marked; int grab; double over = -99; public event Action<double> Seek; public event Action Changed; Previews.Strip strip; static readonly Brush black = Brushes.Black, dim = new SolidColorBrush(Color.FromArgb(178, 0, 0, 0)); public Point? Fake;
        public TrimBar(string p, double d) { path = p; dur = Math.Max(0.1, d); To = B = dur; Height = 76; Cursor = Cursors.Hand; strip = Previews.GetStrip(p, MediaKind.Video, d); AutomationProperties.SetName(this, "Corte do clipe"); }
        const double M = 14; double X(double t) { return M + (t - From) / (To - From) * (ActualWidth - 2 * M); } double T(double x) { return Math.Max(From, Math.Min(To, From + (x - M) / Math.Max(1, ActualWidth - 2 * M) * (To - From))); }
        /// <summary>Mostra só um trecho, para cortar com precisão.</summary>
        public void View(double from, double to) { From = Math.Max(0, Math.Min(from, dur - 1)); To = Math.Max(From + Math.Min(1, dur), Math.Min(dur, to)); InvalidateVisual(); } public bool Near { get { return From > 0 || To < dur; } }
        protected override void OnRender(DrawingContext d)
        {
            double w = ActualWidth, h = ActualHeight, y = 6, th = h - 12; if (w < 40) return; d.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, w, h)); Rect all = new Rect(M, y, w - 2 * M, th); d.PushClip(new RectangleGeometry(all, 6, 6)); d.DrawRectangle(black, null, all); double cw = th * 16 / 9; for (double x = M; x < w - M; x += cw) { int i = Math.Min(strip.Img.Length - 1, (int)(T(x + cw / 2) / strip.Step)); BitmapSource s = null; for (int j = i; j >= 0 && s == null; j--) s = strip.Img[j]; if (s != null) { double k = Math.Max(cw / s.Width, th / s.Height); d.PushClip(new RectangleGeometry(new Rect(x, y, cw, th))); d.DrawImage(s, new Rect(x + (cw - s.Width * k) / 2, y + (th - s.Height * k) / 2, s.Width * k, s.Height * k)); d.Pop(); } }
            d.DrawRectangle(dim, null, new Rect(M, y, Math.Max(0, X(A) - M), th)); d.DrawRectangle(dim, null, new Rect(Math.Max(M, X(B)), y, Math.Max(0, w - M - Math.Max(M, X(B))), th)); foreach (double t in Marks) if (t >= From && t <= To) Bandeira.Draw(d, X(t), y, th, Math.Abs(X(t) - over) < 9); d.Pop(); d.DrawRoundedRectangle(null, new Pen(ink, 4), new Rect(X(A), y, Math.Max(1, X(B) - X(A)), th), 4, 4); foreach (double t in new[] { A, B }) { double x = X(t); d.DrawRoundedRectangle(ink, null, new Rect(x - 8, y - 4, 16, th + 8), 5, 5); d.DrawLine(new Pen(black, 2), new Point(x - 2, h / 2 - 8), new Point(x - 2, h / 2 + 8)); d.DrawLine(new Pen(black, 2), new Point(x + 2, h / 2 - 8), new Point(x + 2, h / 2 + 8)); } if (Pos >= From - .01 && Pos <= To + .01) d.DrawRoundedRectangle(Brushes.White, new Pen(black, 1.5), new Rect(X(Pos) - 2, 0, 4, h), 2, 2);
        }
        Point P(MouseEventArgs e) { return Fake ?? e.GetPosition(this); } void Go(double x) { double t = T(x); if (grab == 1) { A = Math.Min(t, B - Math.Min(1, dur)); A = Math.Max(0, A); Pos = A; } else if (grab == 2) { B = Math.Max(t, A + Math.Min(1, dur)); B = Math.Min(dur, B); Pos = B; } else Pos = t; if (Seek != null) Seek(Pos); if (grab != 3 && Changed != null) Changed(); InvalidateVisual(); }
        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { double x = P(e).X; grab = Math.Abs(x - X(A)) < 13 ? 1 : Math.Abs(x - X(B)) < 13 ? 2 : 3; if (grab == 3 && Marked != null) foreach (double t in Marks) if (t >= From && t <= To && Math.Abs(X(t) - x) < 9) { grab = 0; e.Handled = true; Marked(t); return; } CaptureMouse(); Go(x); e.Handled = true; } protected override void OnMouseMove(MouseEventArgs e) { double was = over; over = P(e).X; if (grab != 0) Go(over); else if (Marks.Any(t => Math.Abs(X(t) - over) < 9 != Math.Abs(X(t) - was) < 9)) InvalidateVisual(); } protected override void OnMouseLeave(MouseEventArgs e) { over = -99; InvalidateVisual(); } protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { grab = 0; ReleaseMouseCapture(); }
    }

    /// <summary>A linha da partida inteira: o que já passou, o pedaço escolhido e um ponto roxo com a hora em cada momento.</summary>
    public sealed class Momentos : FrameworkElement
    {
        readonly TrimBar bar; readonly double dur; readonly double[] marks; int over = -1; bool held; public Point? Fake; public event Action<double> Marked, Seek; const double Y = 14;
        public Momentos(TrimBar b, double d, double[] m) { bar = b; dur = Math.Max(.1, d); marks = m; Height = 48; Cursor = Cursors.Hand; AutomationProperties.SetName(this, "Partida inteira, " + (m.Length == 0 ? "sem momentos marcados" : m.Length == 1 ? "1 momento marcado" : m.Length + " momentos marcados")); }
        public double X(double t) { return t / dur * ActualWidth; } int Hit(Point p) { int r = -1; double best = 12; for (int i = 0; i < marks.Length; i++) { double q = Math.Abs(X(marks[i]) - p.X); if (q < best) { best = q; r = i; } } return r; }
        protected override void OnRender(DrawingContext d)
        {
            double w = ActualWidth; if (w < 40) return; d.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, w, ActualHeight)); Brush off = (Brush)TryFindResource("Track"), on = (Brush)TryFindResource("Text"), bg = (Brush)TryFindResource("Bg"); d.DrawRoundedRectangle(off, null, new Rect(0, Y - 3, w, 6), 3, 3); if (bar.Near) { d.PushOpacity(.35); d.DrawRoundedRectangle(Bandeira.Cor, null, new Rect(X(bar.A), Y - 9, Math.Max(4, X(bar.B) - X(bar.A)), 18), 5, 5); d.Pop(); } double at = X(Math.Max(0, Math.Min(dur, bar.Pos))); if (at > 1) d.DrawRoundedRectangle(on, null, new Rect(0, Y - 3, at, 6), 3, 3);
            double end = -99; for (int i = 0; i < marks.Length; i++) { double x = X(marks[i]); bool me = i == over; d.DrawEllipse(me ? Bandeira.Aceso : Bandeira.Cor, new Pen(bg, 2.5), new Point(x, Y), me ? 10 : 8, me ? 10 : 8); FormattedText f = new FormattedText(U.Short(marks[i]), System.Globalization.CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, Letra.Tipo(Letra.Texto, FontStyles.Normal, FontWeights.SemiBold), 13, (Brush)TryFindResource(me ? "Text" : "Mut"), VisualTreeHelper.GetDpi(this).PixelsPerDip); double fx = Math.Max(0, Math.Min(w - f.Width, x - f.Width / 2)); if (fx < end + 8) continue; d.DrawText(f, new Point(fx, Y + 15)); end = fx + f.Width; }
            d.DrawRoundedRectangle(on, new Pen(bg, 1.5), new Rect(at - 2.5, Y - 11, 5, 22), 2.5, 2.5);
        }
        Point P(MouseEventArgs e) { return Fake ?? e.GetPosition(this); } void To(Point p) { if (Seek != null) Seek(Math.Max(0, Math.Min(dur - .1, p.X / Math.Max(1, ActualWidth) * dur))); }
        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { Point p = P(e); int i = Hit(p); e.Handled = true; if (i >= 0) { if (Marked != null) Marked(marks[i]); return; } held = true; if (Fake == null) CaptureMouse(); To(p); }
        protected override void OnMouseMove(MouseEventArgs e) { if (held) { To(P(e)); return; } int i = Hit(P(e)); if (i != over) { over = i; InvalidateVisual(); } } protected override void OnMouseLeave(MouseEventArgs e) { over = -1; InvalidateVisual(); } protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { held = false; ReleaseMouseCapture(); }
    }

    /// <summary>Um clipe aberto: assistir, cortar, copiar, renomear, mandar para o Editor.</summary>
    public sealed class ClipView : DockPanel
    {
        readonly RecWindow win; ClipFile c; readonly MediaElement m = new MediaElement { LoadedBehavior = MediaState.Manual, UnloadedBehavior = MediaState.Close, ScrubbingEnabled = true, Stretch = Stretch.Uniform }; readonly DispatcherTimer tick = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(40) }; public TrimBar Bar; public Momentos Line; double[] marks = new double[0]; Button all; public static double Longo = 90; bool playing; readonly Button play, cut; readonly TextBlock info; double dur; public bool Failed; public bool Ready;
        public ClipView(RecWindow w, ClipFile f)
        {
            win = w; c = f; try { MF.Startup(); dur = MediaFile.Probe(f.Path).Dur; } catch (Exception e) { Log.Write("abrir clipe", e); Failed = true; }
            Titulo t = new Titulo(f.Game, 34); FrameworkElement h = w.Head(t); SetDock(h, Dock.Top); Children.Add(h); TextBox name = new TextBox { Text = f.Name, MaxWidth = 420, MinWidth = 220, FontSize = 15, Height = 38, VerticalContentAlignment = VerticalAlignment.Center }; AutomationProperties.SetName(name, "Nome do clipe"); Button pin = null; Action hue = delegate { if (pin != null) { pin.Visibility = c.Match ? Visibility.Visible : Visibility.Collapsed; pin.SetResourceReference(Control.BackgroundProperty, c.Kept ? "Acc" : "Raise"); pin.SetResourceReference(Control.ForegroundProperty, c.Kept ? "AccText" : "Text"); } }; Action<Func<string>> move = how => { try { Stop(); m.Close(); m.Source = null; string p = how(); c = new ClipFile { Path = p, Name = IOPath.GetFileNameWithoutExtension(p), Game = c.Game, When = c.When, Size = c.Size, Match = Clips.IsMatch(p), Kept = IOPath.GetFileName(p).StartsWith("Partida guardada ") }; name.Text = c.Name; hue(); Load_(); win.Rescan(); } catch (Exception e) { name.Text = c.Name; Load_(); win.Notice(e.Message, true); } }; Action ren = delegate { if (name.Text != c.Name) move(() => Clips.Rename(c.Path, name.Text)); }; pin = U.Icon("\uE718", "Nunca apagar", () => move(() => win.Hold(c))); hue(); name.LostKeyboardFocus += delegate { if (IsVisible) ren(); }; name.PreviewKeyDown += (o, e) => { if (e.Key == Key.Enter) { ren(); e.Handled = true; } };
            play = U.Btn("\uF5B0", Toggle, "Play"); AutomationProperties.SetName(play, "Tocar ou pausar"); info = U.T("", 14, "Mut"); info.VerticalAlignment = VerticalAlignment.Center; cut = U.IconText("\uE8C6", "Salvar corte", Cut, "Primary"); cut.Height = 38; cut.IsEnabled = false; Button ed = U.IconText("\uE70F", "Editar no Klipa", () => win.Edit(c.Path)), cp = U.IconText("\uE8C8", "Copiar", () => win.Copy(c.Path)), sh = U.Icon("\uE838", "Mostrar na pasta", () => RecWindow.Reveal(c.Path)), tr = U.Icon("\uE74D", "Mandar para a lixeira", () => { string p = c.Path; m.Close(); win.Trash(p); }); foreach (Button b in new[] { ed, cp, sh, tr, pin }) { b.Height = 38; if (b.Width > 0) b.Width = 38; }
            DockPanel row = new DockPanel { Margin = new Thickness(36, 10, 36, 26) }; StackPanel right = U.H(8, cp, ed, cut); SetDock(right, Dock.Right); row.Children.Add(right); row.Children.Add(U.H(8, name, pin, sh, tr)); SetDock(row, Dock.Bottom); Children.Add(row); if (dur > 0) { Bar = new TrimBar(f.Path, dur); Bar.Seek += x => { m.Position = TimeSpan.FromSeconds(x); }; Bar.Changed += delegate { cut.IsEnabled = Bar.A > 0.05 || Bar.B < dur - 0.05; Info(); }; DockPanel line = new DockPanel { Margin = new Thickness(36, 14, 22, 0) }; SetDock(play, Dock.Left); play.Margin = new Thickness(0, 0, 8, 0); line.Children.Add(play); SetDock(info, Dock.Right); info.MinWidth = 96; info.TextAlignment = TextAlignment.Right; line.Children.Add(info); marks = Marcas.Read(f.Path).Where(x => x <= dur).ToArray(); Bar.Marks = marks; Bar.Marked += Go;
                if (marks.Length > 0)
                { // de um momento para o outro, sem procurar na barra
                    Button bk = U.Icon("\uE892", "Momento anterior", () => Step(-1)), fw = U.Icon("\uE893", "Próximo momento", () => Step(1)); TextBlock n = U.T(marks.Length + (marks.Length == 1 ? " momento" : " momentos"), 14, "Mut"); n.VerticalAlignment = VerticalAlignment.Center; n.Margin = new Thickness(6, 0, 0, 0); all = U.Btn("Vídeo inteiro", Inteiro, "Quiet"); all.Height = 32; all.FontSize = 14; all.Margin = new Thickness(8, 0, 0, 0); all.Visibility = Visibility.Collapsed; foreach (Button b in new[] { bk, fw }) b.Width = b.Height = 34; StackPanel nav = U.H(2, bk, fw, n, all); nav.Margin = new Thickness(84, 12, 36, 0); SetDock(nav, Dock.Bottom); Children.Add(nav);
                } line.Children.Add(Bar); SetDock(line, Dock.Bottom); Children.Add(line);
                if (f.Match) { // a partida toda, sempre à vista, com cada momento no lugar dele
                    Line = new Momentos(Bar, dur, marks) { Margin = new Thickness(98, 18, 132, 0) }; Line.Marked += Go; Line.Seek += x => { if (Bar.Near || x < Bar.A || x > Bar.B) Inteiro(); Bar.Pos = x; m.Position = TimeSpan.FromSeconds(x); at = -1; Bar.InvalidateVisual(); Info(); }; SetDock(Line, Dock.Bottom); Children.Add(Line);
                } Previews.Changed += Redraw; }
            Border stage = new Border { Background = Brushes.Black, Child = m }; Children.Add(stage); stage.MouseLeftButtonUp += delegate { Toggle(); }; m.MediaOpened += delegate { Ready = true; }; m.MediaFailed += (o, e) => { Failed = true; Log.Write("tocar clipe: " + e.ErrorException.Message); TextBlock x = U.T("Este clipe não toca aqui. O arquivo está salvo.", 15, "Text"); x.HorizontalAlignment = HorizontalAlignment.Center; x.VerticalAlignment = VerticalAlignment.Center; x.MaxWidth = 420; stage.Child = x; }; m.MediaEnded += delegate { Pause(); };
            tick.Tick += delegate { if (Bar == null || !playing) return; double p = m.Position.TotalSeconds; if (p >= Bar.B - 0.03) { Pause(); p = Bar.B; } Bar.Pos = p; Bar.InvalidateVisual(); Info(); }; Load_(); Info(); if (!Failed) Toggle(); PreviewKeyDown += (o, e) => { if (e.Key == Key.Space && !(e.OriginalSource is TextBox)) { Toggle(); e.Handled = true; } }; Focusable = true; Loaded += delegate { Focus(); };
        }
        void Inteiro() { Bar.View(0, dur); Bar.A = 0; Bar.B = dur; cut.IsEnabled = false; if (all != null) all.Visibility = Visibility.Collapsed; Info(); }
        /// <summary>Vai a um momento. Num vídeo longo já deixa o pedaço em volta dele pronto para salvar.</summary>
        void Go(double t)
        {
            if (dur > Longo) { Bar.View(t - 75, t + 30); Bar.A = Math.Max(0, t - Film.Antes); Bar.B = Math.Min(dur, t + Film.Depois); cut.IsEnabled = true; all.Visibility = Visibility.Visible; Bar.Pos = Bar.A; } else Bar.Pos = Math.Max(Bar.A, t - Film.Depois); m.Position = TimeSpan.FromSeconds(Bar.Pos); Bar.InvalidateVisual(); Info(); if (!playing) Toggle(); at = t;
        }
        double at = -1; void Step(int d) { double now = at >= 0 && Bar.Pos >= at - Film.Antes - 1 && Bar.Pos <= at + Film.Depois + 1 ? at : Bar.Pos; double[] l = marks.Where(x => d > 0 ? x > now + .1 : x < now - .1).ToArray(); if (l.Length > 0) Go(d > 0 ? l[0] : l[l.Length - 1]); else Go(d > 0 ? marks[marks.Length - 1] : marks[0]); }
        void Load_() { m.Source = new Uri(c.Path); m.Play(); if (!playing) m.Pause(); }
        void Redraw() { Dispatcher.BeginInvoke(new Action(delegate { if (Bar != null) Bar.InvalidateVisual(); }), DispatcherPriority.Background); }
        void Info() { if (Bar == null) return; if (Line != null) Line.InvalidateVisual(); info.Text = U.Short(Bar.Pos) + " / " + U.Short(Bar.B - Bar.A); }
        public void Toggle() { if (playing) { Pause(); return; } if (Bar != null && (Bar.Pos >= Bar.B - 0.1 || Bar.Pos < Bar.A)) { Bar.Pos = Bar.A; m.Position = TimeSpan.FromSeconds(Bar.A); } playing = true; m.Play(); tick.Start(); play.Content = "\uF8AE"; }
        void Pause() { playing = false; m.Pause(); tick.Stop(); play.Content = "\uF5B0"; }
        void Cut() { Pause(); cut.IsEnabled = false; string p = c.Path; double a = Bar.A, b = Bar.B; ThreadPool.QueueUserWorkItem(delegate { string f = null, err = null; try { f = Clips.Cut(p, a, b); } catch (Exception e) { Log.Write("cortar clipe", e); err = e.Message; } Dispatcher.BeginInvoke(new Action(delegate { cut.IsEnabled = true; if (err != null) win.Notice("Não deu para cortar: " + err, true); else { win.Notice("Corte salvo como um clipe novo", false); win.Rescan(); } })); }); }
        public void Stop() { Previews.Changed -= Redraw; playing = false; tick.Stop(); m.Pause(); if (!IsVisible || Parent == null) m.Close(); }
    }
}

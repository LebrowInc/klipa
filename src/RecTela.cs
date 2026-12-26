// Janela do Klipa Recorder: o jogo enche a tela, o nome dele em letra gigante, a fita embaixo e os últimos clipes do lado.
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
[assembly: System.Reflection.AssemblyVersion("0.18.0.0")]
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
            Seguro.Portas(); int i = Array.IndexOf(a, "--dados"); if (i >= 0 && i + 1 < a.Length) Log.Dir = IOPath.GetFullPath(a[i + 1]); else Log.Bring(); if (a.Contains("--fundo")) return Agent.Run(i >= 0); if (a.Length > 1 && a[0] == "--montar") return Partidas.Child(a[1], Wire.Id, Agent.LoadSettings(), Games.Folder, i >= 0 ? 3 : Partidas.Curta); if (a.Contains("--sair")) return Leave(); if (a.Contains("--canto")) return Cantinho_(a); return Window_(a);
        }
        /// <summary>O instalador usa isto para fechar o motor com calma antes de trocar o arquivo.</summary>
        static int Leave() { try { Wire.Ask(new RecAsk { C = "sair" }, 1500); } catch (Exception) { return 0; } for (int n = 0; n < 90; n++) { bool gone; using (Mutex m = new Mutex(false, Wire.Id + ".motor", out gone)) if (gone) return 0; Thread.Sleep(100); } return 1; }
        // separado de Main para o motor em segundo plano nunca carregar a parte de janelas
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        static int Window_(string[] a)
        {
            if (a.Length > 1 && a[0] == "--teste-rec") return RecTest.Run(a[1], a.Length > 2 ? a[2] : "");
            bool first; using (Mutex m = new Mutex(true, Wire.Id + ".janela", out first))
            {
                if (!first) { PostMessage((IntPtr)0xffff, ShowMsg, IntPtr.Zero, IntPtr.Zero); return 0; } AppDomain.CurrentDomain.UnhandledException += (o, e) => Log.Write("erro fatal: " + e.ExceptionObject); Wake(); Application app = new Application(); Settings s = Agent.LoadSettings(); Setup(s); RecWindow w = new RecWindow(s); app.DispatcherUnhandledException += (o, e) => { Log.Write("tela", e.Exception); e.Handled = true; w.Notice("Algo deu errado: " + e.Exception.Message, true); }; return app.Run(w);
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
        const double Gap = 14, Low = 46; int cols; double cw, ch;
        void Plan(double w) { cols = Math.Max(2, (int)((w + Gap) / (212 + Gap))); cw = (w - Gap * (cols - 1)) / cols; ch = cw * 9 / 16 + Low; }
        Rect Slot(int i, bool lead) { if (lead && i == 0) return new Rect(0, 0, cw * 2 + Gap, ch * 2 + Gap); int side = lead ? cols - 2 : 0; if (lead) { i--; if (i < side * 2) return new Rect((2 + i % side) * (cw + Gap), i / side * (ch + Gap), cw, ch); i -= side * 2; } int row = i / cols + (lead ? 2 : 0); return new Rect(i % cols * (cw + Gap), row * (ch + Gap), cw, ch); }
        bool Lead { get { return cols >= 3 && Children.Count >= 3; } }
        protected override Size MeasureOverride(Size a) { double w = double.IsInfinity(a.Width) ? 900 : a.Width, h = 0; Plan(w); for (int i = 0; i < Children.Count; i++) { Rect r = Slot(i, Lead); Children[i].Measure(r.Size); h = Math.Max(h, r.Bottom); } return new Size(w, h); }
        protected override Size ArrangeOverride(Size a) { Plan(a.Width); for (int i = 0; i < Children.Count; i++) Children[i].Arrange(Slot(i, Lead)); return a; }
    }

    public sealed class RecWindow : Window
    {
        public Settings S; public RecState St = new RecState(); public readonly Film Film = new Film(); public readonly Fundo Back_ = new Fundo(); readonly Grid root = new Grid(), night = new Grid(), over = new Grid { Visibility = Visibility.Collapsed }; readonly Titulo head = new Titulo("", 148, 2); readonly TextBlock state, sub, info; readonly CheckBox live; readonly StackPanel lens; readonly Button main, lng, wrong; bool? asked; double lensAt = -1; /// <summary>Chegou notícia do motor.</summary>
        public event Action Fresh; readonly StackPanel side = new StackPanel(), thumbs = new StackPanel(); readonly Logo small = Logo.Pequeno(); readonly DockPanel wall = new DockPanel(); readonly RadioButton tabC, tabM; readonly Button allow; FrameworkElement lastHead; bool matches; readonly Mosaic grid = new Mosaic(); readonly WrapPanel chips = new WrapPanel(); readonly TextBlock none, total; readonly Border toast; readonly DispatcherTimer beat = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) }, toastTimer = new DispatcherTimer(); bool asking; int serial = -1, lost; string only = "", loading = ""; List<ClipFile> clips = new List<ClipFile>(); public bool Quiet, Capturing; Button maxBtn; Action overClosed, before; int scan;

        public RecWindow(Settings s)
        {
            S = s; St.On = s.Replay; Title = "Klipa Recorder"; Width = Math.Min(1280, SystemParameters.WorkArea.Width * 0.94); Height = Math.Min(820, SystemParameters.WorkArea.Height * 0.94); MinWidth = 860; MinHeight = 600; WindowStartupLocation = WindowStartupLocation.CenterScreen; UseLayoutRounding = true; SnapsToDevicePixels = true; FontFamily = Letra.Texto; FontWeight = FontWeights.SemiBold; SetResourceReference(BackgroundProperty, "Panel"); SetResourceReference(ForegroundProperty, "Text");
            using (Stream i = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("klipa.ico")) Icon = BitmapFrame.Create(i, BitmapCreateOptions.None, BitmapCacheOption.OnLoad); WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = 56, ResizeBorderThickness = new Thickness(6), GlassFrameThickness = new Thickness(0, 0, 0, 1), CornerRadius = new CornerRadius(0), UseAeroCaptionButtons = false });
            root.Children.Add(Back_); root.Children.Add(small); U.Night(small); U.Night(night); night.RowDefinitions.Add(new RowDefinition()); night.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            // ---- o que está acontecendo ----
            state = U.T("", 19, "Text"); state.FontWeight = FontWeights.Bold; sub = U.T("", 15, "Text"); sub.Opacity = .82; sub.Margin = new Thickness(0, 1, 0, 0); live = new CheckBox { Style = (Style)Application.Current.FindResource("Live"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 18, 0) }; AutomationProperties.SetName(live, "Live Screen"); live.Click += delegate { Turn(live.IsChecked == true); }; info = U.T("", 15, "Text"); info.Opacity = .82; info.VerticalAlignment = VerticalAlignment.Center; info.TextAlignment = TextAlignment.Right; info.TextWrapping = TextWrapping.NoWrap; info.TextTrimming = TextTrimming.CharacterEllipsis; info.Margin = new Thickness(18, 0, 0, 0);
            main = U.Btn("", Press, "Pill"); main.Margin = new Thickness(0, 0, 10, 0); System.Windows.Shapes.Ellipse dot = new System.Windows.Shapes.Ellipse { Width = 11, Height = 11, VerticalAlignment = VerticalAlignment.Center }; dot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, "Rec"); lng = U.Btn("", () => Send("direto"), "Glass"); lng.Content = U.H(10, dot, new TextBlock { Text = "Gravar direto" }); AutomationProperties.SetName(lng, "Gravar direto"); lng.Margin = new Thickness(0, 0, 6, 0); wrong = U.Btn("", null, "Plain"); wrong.Click += delegate { string[] p = ((string)wrong.Tag).Split('|'); Mark(p[1], p[0] == "jogo" ? 1 : 0); }; DockPanel acts = new DockPanel { Margin = new Thickness(0, 18, 0, 0) }; StackPanel al = U.H(0, main, lng, wrong); DockPanel.SetDock(al, Dock.Left); acts.Children.Add(al); acts.Children.Add(info);
            StackPanel says = U.V(state, sub); says.VerticalAlignment = VerticalAlignment.Center; DockPanel sw = new DockPanel { Margin = new Thickness(0, 22, 0, 0) }; DockPanel.SetDock(live, Dock.Left); sw.Children.Add(live); sw.Children.Add(says); lens = U.H(0); lens.Margin = new Thickness(0, 18, 0, 0); StackPanel left = U.V(head, sw, lens, acts); left.VerticalAlignment = VerticalAlignment.Bottom; left.Margin = new Thickness(32, 0, 36, 28); night.Children.Add(left); Grid.SetRow(Film, 1); night.Children.Add(Film); Film.Picked += Paint;
            // ---- últimos clipes ----
            where = new ContentControl { Focusable = false }; TextBlock lh = U.T("Últimos clipes", 14, "Text"); lh.FontWeight = FontWeights.Bold; Button all = U.Btn("Ver todos", ShowWall, "Quiet"); all.Height = 28; all.FontSize = 13; all.Padding = new Thickness(10, 0, 10, 0); all.Margin = new Thickness(0, 0, -10, 0); DockPanel lb = new DockPanel { Margin = new Thickness(0, 0, 0, 6), LastChildFill = false }; DockPanel.SetDock(all, Dock.Right); lh.VerticalAlignment = VerticalAlignment.Center; lb.Children.Add(all); lb.Children.Add(lh); lastHead = lb; side.Children.Add(lb); side.Children.Add(thumbs); side.Children.Add(where); side.Width = 232; side.HorizontalAlignment = HorizontalAlignment.Right; side.VerticalAlignment = VerticalAlignment.Top; side.Margin = new Thickness(0, 76, 36, 0); night.Children.Add(side); night.Children.Add(Bar()); root.Children.Add(night);
            // ---- todos os clipes ----
            total = U.T("", 14, "Mut"); total.VerticalAlignment = VerticalAlignment.Center; none = U.T("", 16, "Mut"); none.Margin = new Thickness(36, 8, 36, 14); none.MaxWidth = 560; none.HorizontalAlignment = HorizontalAlignment.Left; chips.Margin = new Thickness(36, 6, 36, 12); grid.Margin = new Thickness(36, 0, 24, 30); tabC = Tab("Clipes", false); tabM = Tab("Partidas", true); allow = U.Btn("Ligar", () => { S.Matches = true; SaveSettings(); Show_(); }, "Primary"); allow.HorizontalAlignment = HorizontalAlignment.Left; allow.Margin = new Thickness(36, 2, 0, 0); total.Margin = new Thickness(4, 9, 0, 0); StackPanel wh = U.H(20, tabC, tabM, total, whereToo = new ContentControl { Focusable = false, Margin = new Thickness(0, 9, 0, 0) }); FrameworkElement wt = Head(wh); foreach (FrameworkElement e in new FrameworkElement[] { wt, chips, none, allow }) { DockPanel.SetDock(e, Dock.Top); wall.Children.Add(e); } wall.Children.Add(U.Scroll(grid));
            Panel.SetZIndex(over, 5); root.Children.Add(over); toast = U.Box(null, "Pop", 22, new Thickness(22, 12, 22, 13)); toast.HorizontalAlignment = HorizontalAlignment.Center; toast.VerticalAlignment = VerticalAlignment.Bottom; toast.Margin = new Thickness(0, 0, 0, 30); toast.Visibility = Visibility.Collapsed; toast.MaxWidth = 620; Panel.SetZIndex(toast, 9); root.Children.Add(toast); toastTimer.Tick += delegate { toastTimer.Stop(); toast.Visibility = Visibility.Collapsed; };
            Content = root; beat.Tick += delegate { Poll(); }; beat.Start(); Paint(); Rescan(); StateChanged += delegate { root.Margin = WindowState == WindowState.Maximized ? new Thickness(7) : new Thickness(0); maxBtn.Content = WindowState == WindowState.Maximized ? "\uE923" : "\uE922"; }; Activated += delegate { Rescan(); };
            SourceInitialized += delegate { IntPtr p = new WindowInteropHelper(this).Handle; int dark = U.Dark ? 1 : 0; Native.DwmSetWindowAttribute(p, 20, ref dark, 4); HwndSource.FromHwnd(p).AddHook(delegate (IntPtr a, int msg, IntPtr b, IntPtr c, ref bool done) { if (msg == RecApp.ShowMsg) { if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal; Activate(); Native.SetForegroundWindow(p); Asked(); done = true; } return IntPtr.Zero; }); };
            SizeChanged += delegate { Fit(); }; PreviewKeyDown += (o, e) => { if (Capturing) return; if (e.Key == Key.Escape && over.Visibility == Visibility.Visible) { Back(); e.Handled = true; } }; Closed += delegate { beat.Stop(); before = null; Back(); if (!Quiet) try { Wire.Ask(new RecAsk { C = "fechou" }, 400); } catch (Exception) { /* sem motor, não tem cantinho */ } }; ContentRendered += delegate { Asked(); };
        }
        readonly ContentControl where, whereToo; string whereAt; RadioButton Tab(string n, bool m) { RadioButton r = new RadioButton { Content = n, Style = (Style)Application.Current.FindResource("Word"), GroupName = "parede", FontSize = 32, IsChecked = m == matches, VerticalAlignment = VerticalAlignment.Center }; WindowChrome.SetIsHitTestVisibleInChrome(r, true); r.Click += delegate { matches = m; only = ""; Show_(); }; return r; }
        /// <summary>A pasta onde tudo é salvo, sempre à vista.</summary>
        void Where_() { if (whereAt == S.ClipFolder) return; whereAt = S.ClipFolder; foreach (ContentControl c in new[] { where, whereToo }) { Button b = Cantinho.Pasta(S.ClipFolder, () => Folder(S.ClipFolder)); if (c == whereToo) { b.Margin = new Thickness(0); WindowChrome.SetIsHitTestVisibleInChrome(b, true); } c.Content = b; } }
        public static void Folder(string p) { try { Directory.CreateDirectory(p); Process.Start(p); } catch (Exception e) { Log.Write("abrir a pasta", e); } }
        /// <summary>O nome nunca passa por baixo da coluna de clipes, e só aparecem os clipes que cabem.</summary>
        void Fit() { double w = ActualWidth, h = ActualHeight; head.Max = Math.Max(84, Math.Min(148, w * .104)); head.MaxWidth = Math.Max(300, w - 32 - 36 - 232 - 40); head.MaxHeight = h * .32; int n = Math.Max(1, Math.Min(3, (int)((h - 110 - 104 - 110 - 36) / 142))); for (int i = 0; i < thumbs.Children.Count; i++) thumbs.Children[i].Visibility = i < n ? Visibility.Visible : Visibility.Collapsed; }
        FrameworkElement Bar()
        {
            Button set = U.Btn("Ajustes", ShowSettings, "Quiet"), mn = Cap("\uE921", "Minimizar", () => WindowState = WindowState.Minimized), cl = Cap("\uE8BB", "Fechar a janela", Close); WindowChrome.SetIsHitTestVisibleInChrome(set, true); set.Margin = new Thickness(0, 0, 10, 0); maxBtn = Cap("\uE922", "Maximizar", () => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized); StackPanel r = U.H(0, set, mn, maxBtn, cl); r.HorizontalAlignment = HorizontalAlignment.Right; r.VerticalAlignment = VerticalAlignment.Top; r.Margin = new Thickness(0, 10, 14, 0); return r;
        }
        Button Cap(string g, string tip, Action a) { Button b = U.Btn(g, a, "Cap"); b.ToolTip = tip; AutomationProperties.SetName(b, tip); WindowChrome.SetIsHitTestVisibleInChrome(b, true); return b; }

        /// <summary>O cantinho pediu para abrir num clipe, ou nos Ajustes.</summary>
        void Asked() { string p = RecApp.Pedido(); if (p == "") return; if (p == "?ajustes") { ShowSettings(); return; } string f = S.ClipFolder; ThreadPool.QueueUserWorkItem(delegate { ClipFile c = null; try { c = Clips.Scan(f).FirstOrDefault(x => string.Equals(x.Path, p, StringComparison.OrdinalIgnoreCase)); } catch (Exception e) { Log.Write("clipes", e); } if (c != null) Dispatcher.BeginInvoke(new Action(delegate { ShowClip(c); })); }); }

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
        public void Got(RecState s) { bool make = s.Making != St.Making; St = s; if (make) Empty_(); if (WindowState == WindowState.Minimized) return; Paint(); if (Fresh != null) Fresh(); if (s.Serial != serial) { bool fresh = serial >= 0; serial = s.Serial; Rescan(); if (fresh && !Quiet && WindowState != WindowState.Minimized) Notice(Clips.IsMatch(s.Last) ? "Partida guardada" : "Clipe salvo", false); } }

        /// <summary>A chave da Live Screen, a mesma na tela inicial e nos Ajustes.</summary>
        public void Turn(bool on) { asked = on; Send("ligar", on ? 1 : 0, 0, "", r => { asked = null; Paint(); if (Fresh != null) Fresh(); }); }
        public bool Lit { get { return asked ?? St.On; } } public string Says { get { return state.Text; } } public string Why { get { return sub.Text; } }
        // ---------------- o que está acontecendo ----------------
        void Paint()
        {
            Where_(); bool on = St.On, idle = St.On && !St.Running && !St.Long; string key = Teclas.Pretty(S.HotSave), last = Falas.Ultimos(S), h, a, u; Falas.De(St, S, out h, out a, out u);
            head.Text = h; state.Text = a; sub.Text = u; sub.Visibility = u == "" ? Visibility.Collapsed : Visibility.Visible; if (asked == null) live.IsChecked = on; live.Visibility = St.Long ? Visibility.Collapsed : Visibility.Visible; Lens();
            bool run = St.Running && !St.Long; if (St.Long) Main("Parar e salvar", Teclas.Pretty(S.HotRec)); else if (St.Saving) Main("Salvando…", ""); else if (Film.Has) Main("Salvar esse pedaço", U.Short(Film.B - Film.A)); else Main("Salvar " + last, key); main.IsEnabled = !St.Saving; main.Visibility = run || St.Long || St.Saving ? Visibility.Visible : Visibility.Collapsed;
            lng.Visibility = St.Long ? Visibility.Collapsed : Visibility.Visible;
            string seen = idle && St.Near == "" ? St.Seen : ""; wrong.Visibility = seen != "" || St.Game != "" && !St.Long ? Visibility.Visible : Visibility.Collapsed; if (seen != "") { Set(wrong, IOPath.GetFileNameWithoutExtension(seen) + " é um jogo"); wrong.Tag = "jogo|" + seen; } else if (St.Game != "") { Set(wrong, "Isso não é jogo"); wrong.Tag = "naojogo|" + St.Exe; }
            if (St.Max <= 0) St.Max = S.ReplayMin * 60; Film.Feed(St); Film.Visibility = St.Have > 0 ? Visibility.Visible : Visibility.Collapsed; info.Text = !run || St.Have <= 0 ? "" : Film.Has ? "Começa há " + U.Short(St.Now - Film.A) + ". Esc desfaz." : U.Short(Math.Min(St.Have, St.Max)) + " na fita." + (St.Have > 3 && ActualWidth > 1040 ? " Arraste para escolher um pedaço." : ""); Scene();
        }
        /// <summary>Quanto tempo a Live Screen guarda, ali mesmo na tela inicial. Trocar não apaga o que já está na fita.</summary>
        void Lens()
        {
            lens.Visibility = St.Long ? Visibility.Collapsed : Visibility.Visible; if (lensAt == S.ReplayMin) return; lensAt = S.ReplayMin; lens.Children.Clear(); TextBlock t = U.T("Guardar os últimos", 15, "Text"); t.Margin = new Thickness(0, 9, 14, 0); lens.Children.Add(t); WrapPanel c = U.Chips(Settings.Spans.Select(Settings.SpanName).ToArray(), Array.IndexOf(Settings.Spans, S.ReplayMin), i => { lensAt = S.ReplayMin = Settings.Spans[i]; SaveSettings(); Paint(); }); c.MaxWidth = 760; lens.Children.Add(c);
        }
        string mainKey; void Main(string s, string k) { if (mainKey == s + k) return; mainKey = s + k; TextBlock a = new TextBlock { Text = s }, b = new TextBlock { Text = k.Replace('+', ' '), FontSize = 13, FontWeight = FontWeights.SemiBold, Opacity = .62, Margin = new Thickness(12, 1, 0, 0), VerticalAlignment = VerticalAlignment.Center }; main.Content = k == "" ? (object)s : U.H(0, a, b); AutomationProperties.SetName(main, s); }
        static void Set(Button b, string s) { if (Equals(b.Content, s)) return; b.Content = s; AutomationProperties.SetName(b, s); }
        void Press() { if (St.Long) Send("direto"); else if (Film.Has) { Send("clipar", Film.A, Film.B); Film.Clear(); } else Send("clipar"); }
        /// <summary>O fundo é sempre a arte do Klipa: prateada com a Live Screen desligada, acesa quando liga, mais forte gravando.</summary>
        void Scene()
        {
            string want = St.Long || St.Running && !St.Frozen ? "gravando" : Lit ? "ligada" : "prata"; if (want == loading) return; loading = want; Arte.Pedir(want, false, () => new[] { Arte.K(1600, 1025, 1130, 640, 760, want != "prata", want == "gravando" ? .95 : want == "ligada" ? .62 : .5, want == "gravando" ? .86 : .6) }, a => { if (loading == want) Back_.Mostrar(want, a[0]); });
        }
        public void Notice(string s, bool error) { toast.Child = U.T(s, 14, error ? "Err" : "Text"); toast.Visibility = Visibility.Visible; toastTimer.Stop(); toastTimer.Interval = TimeSpan.FromSeconds(error ? 7 : 3); toastTimer.Start(); }

        // ---------------- clipes ----------------
        public void Rescan() { int n = ++scan; string f = S.ClipFolder; ThreadPool.QueueUserWorkItem(delegate { List<ClipFile> l; try { l = Clips.Scan(f); } catch (Exception e) { Log.Write("clipes", e); return; } Dispatcher.BeginInvoke(new Action(delegate { if (n != scan || clips.Count == l.Count && first && clips.Zip(l, (a, b) => a.Path == b.Path && a.Size == b.Size).All(x => x)) return; first = true; clips = l; Show_(); })); }); } bool first;
        void Show_()
        {
            tabC.IsChecked = !matches; tabM.IsChecked = matches; List<ClipFile> mine = clips.Where(c => c.Match == matches).ToList(); List<string> games = mine.Select(c => c.Game).Distinct().ToList(); if (!games.Contains(only)) only = ""; chips.Children.Clear(); if (games.Count > 1) { games.Insert(0, "Tudo"); chips.Children.Add(U.Chips(games.Take(12).ToArray(), only == "" ? 0 : Math.Max(0, games.IndexOf(only)), i => { only = i == 0 ? "" : games[i]; Cards(); })); }
            total.Text = mine.Count == 0 ? "" : mine.Count + (matches ? mine.Count == 1 ? " partida, " : " partidas, " : mine.Count == 1 ? " clipe, " : " clipes, ") + U.Bytes(mine.Sum(c => (double)c.Size)) + (matches ? " de " + S.MatchLimit.ToString("0") + " GB" : ""); Empty_(); Cards(); lastHead.Visibility = thumbs.Visibility = clips.Count == 0 ? Visibility.Collapsed : Visibility.Visible; thumbs.Children.Clear(); foreach (ClipFile c in clips.Take(3)) { ClipFile k = c; Button b = Thumb(c, new Grid { Width = 232, Height = 130 }); b.Margin = new Thickness(0, 0, 0, 12); b.ToolTip = c.Game + ", " + Clips.When(c.When); thumbs.Children.Add(b); } Fit(); Paint();
        }
        void Empty_() { bool any = clips.Any(c => c.Match == matches), off = matches && !S.Matches; allow.Visibility = off && !any && St.Making == "" ? Visibility.Visible : Visibility.Collapsed; none.Text = matches && St.Making != "" ? "Guardando a partida de " + St.Making + "…" : off ? "Guardar a partida inteira está desligado" : matches ? "Quando o jogo fechar, a partida inteira aparece aqui" : "Nenhum clipe ainda"; none.Visibility = any && !(matches && St.Making != "") ? Visibility.Collapsed : Visibility.Visible; }
        /// <summary>Partida que não entra mais na conta do limite, ou que volta para ela.</summary>
        public string Hold(ClipFile c) { string p = Partidas.Keep(c, !c.Kept); Rescan(); Notice(c.Kept ? "Volta a sair quando faltar espaço" : "Esta partida não sai mais", false); return p; }
        void Cards() { grid.Children.Clear(); foreach (ClipFile c in clips.Where(x => x.Match == matches).Where(x => only == "" || x.Game == only).Take(120)) grid.Children.Add(Card(c)); }
        /// <summary>Capa clicável de um clipe, com borda branca quando o ponteiro ou o teclado chega nela.</summary>
        Button Thumb(ClipFile c, Grid pic, UIElement below = null)
        {
            Button b = Capas.Nova(c, pic, below, () => ShowClip(c));
            b.ContextMenu = U.Menu(U.Item("Assistir e cortar", null, () => ShowClip(c)), U.Item("Editar no Klipa Editor", null, () => Edit(c.Path)), U.Item("Copiar para colar no chat", null, () => Copy(c.Path)), U.Item("Mostrar na pasta", null, () => Reveal(c.Path)), c.Match ? U.Item("Nunca apagar", null, () => { try { Hold(c); } catch (Exception e) { Notice(e.Message, true); } }, true, c.Kept) : null, new Separator(), U.Item("Mandar para a lixeira", null, () => Trash(c.Path))); return b;
        }
        FrameworkElement Card(ClipFile c)
        {
            TextBlock g = U.T(c.Game, 15, "Text"), w = U.T(Clips.When(c.When), 13, "Mut"); g.TextWrapping = w.TextWrapping = TextWrapping.NoWrap; g.TextTrimming = TextTrimming.CharacterEllipsis; w.Margin = new Thickness(10, 1, 0, 0); DockPanel cap = new DockPanel { Margin = new Thickness(0, 8, 0, 0) }; DockPanel.SetDock(w, Dock.Right); cap.Children.Add(w); cap.Children.Add(g); return Thumb(c, new Grid { ClipToBounds = true }, cap);
        }
        public void Copy(string p) { try { System.Collections.Specialized.StringCollection l = new System.Collections.Specialized.StringCollection(); l.Add(p); Clipboard.SetFileDropList(l); Notice("Copiado", false); } catch (Exception e) { Log.Write("copiar", e); Notice("O Windows não deixou copiar agora. Tente de novo.", true); } }
        public static void Reveal(string p) { try { Process.Start(IOPath.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), "/select,\"" + p + "\""); } catch (Exception e) { Log.Write("mostrar na pasta", e); } }
        public void Trash(string p) { if (Clips.Trash(p)) { Back(); Rescan(); Notice("Foi para a lixeira", false); } else Notice("Não deu para apagar. O clipe está aberto em outro programa?", true); }
        public void Edit(string p) { string e = Clips.EditorExe; if (e == null) { Notice("O Klipa Editor não está instalado.", false); return; } try { Process.Start(e, "\"" + p + "\""); } catch (Exception x) { Notice(x.Message, true); } }

        // ---------------- telas por cima ----------------
        void Open(FrameworkElement e, Action closed) { Shut(); small.Resources.Clear(); overClosed = closed; Grid g = new Grid(); g.SetResourceReference(Panel.BackgroundProperty, "Panel"); g.Children.Add(e); over.Children.Add(g); over.Visibility = Visibility.Visible; KeyboardNavigation.SetTabNavigation(over, KeyboardNavigationMode.Cycle); }
        void Shut() { Action a = overClosed; overClosed = null; foreach (Grid g in over.Children.OfType<Grid>()) g.Children.Clear(); over.Children.Clear(); over.Visibility = Visibility.Collapsed; U.Night(small); if (a != null) a(); }
        /// <summary>Volta para a tela de onde a pessoa veio: do clipe para a lista, da lista para o jogo.</summary>
        public void Back() { Action b = before; before = null; Shut(); if (b != null) b(); }
        public void ShowClip(ClipFile c) { before = wall.Parent != null ? ShowWall : (Action)null; ClipView v = new ClipView(this, c); Open(v, v.Stop); }
        public void ShowWall() { before = null; Open(wall, null); } public void ShowWall(bool m) { matches = m; only = ""; Show_(); ShowWall(); }
        public void ShowSettings() { ShowSettings(null); }
        public void ShowSettings(string page) { before = null; RecSettings v = new RecSettings(this, page); Open(v, v.Stop); }
        public List<ClipFile> Clips_ { get { return clips; } }
        /// <summary>As cores mudaram: a tela sobre a imagem acompanha o destaque escolhido.</summary>
        public void Recolor() { U.Night(night); if (over.Visibility != Visibility.Visible) U.Night(small); }
        /// <summary>Topo das telas por cima: voltar, título e os botões da janela.</summary>
        public FrameworkElement Head(FrameworkElement title) { Button b = U.IconText("\uE72B", "Voltar", Back, "Quiet"); b.Height = 38; b.FontSize = 15; WindowChrome.SetIsHitTestVisibleInChrome(b, true); DockPanel d = new DockPanel { Height = 66, Margin = new Thickness(22, 10, 14, 0) }; StackPanel r = U.H(0); r.VerticalAlignment = VerticalAlignment.Top; bool big = WindowState == WindowState.Maximized; Button mx = null; mx = Cap(big ? "\uE923" : "\uE922", "Maximizar", () => { bool was = WindowState == WindowState.Maximized; WindowState = was ? WindowState.Normal : WindowState.Maximized; mx.Content = was ? "\uE922" : "\uE923"; }); r.Children.Add(Cap("\uE921", "Minimizar", () => WindowState = WindowState.Minimized)); r.Children.Add(mx); r.Children.Add(Cap("\uE8BB", "Fechar a janela", Close)); DockPanel.SetDock(r, Dock.Right); d.Children.Add(r); DockPanel.SetDock(b, Dock.Left); d.Children.Add(b); title.Margin = new Thickness(14, 0, 14, 0); title.VerticalAlignment = VerticalAlignment.Center; title.HorizontalAlignment = HorizontalAlignment.Left; d.Children.Add(title); return d; }
    }

    /// <summary>Barra de corte: quadros do clipe, duas pontas e a agulha.</summary>
    public sealed class TrimBar : FrameworkElement
    {
        readonly string path; readonly double dur; static readonly Brush ink = Brushes.White; public double A, B, Pos; int grab; public event Action<double> Seek; public event Action Changed; Previews.Strip strip; static readonly Brush black = Brushes.Black, dim = new SolidColorBrush(Color.FromArgb(178, 0, 0, 0)); public Point? Fake;
        public TrimBar(string p, double d) { path = p; dur = Math.Max(0.1, d); B = dur; Height = 76; Cursor = Cursors.Hand; strip = Previews.GetStrip(p, MediaKind.Video, d); AutomationProperties.SetName(this, "Corte do clipe"); }
        const double M = 14; double X(double t) { return M + t / dur * (ActualWidth - 2 * M); } double T(double x) { return Math.Max(0, Math.Min(dur, (x - M) / Math.Max(1, ActualWidth - 2 * M) * dur)); }
        protected override void OnRender(DrawingContext d)
        {
            double w = ActualWidth, h = ActualHeight, y = 6, th = h - 12; if (w < 40) return; d.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, w, h)); Rect all = new Rect(M, y, w - 2 * M, th); d.PushClip(new RectangleGeometry(all, 6, 6)); d.DrawRectangle(black, null, all); double cw = th * 16 / 9; for (double x = M; x < w - M; x += cw) { int i = Math.Min(strip.Img.Length - 1, (int)(T(x + cw / 2) / strip.Step)); BitmapSource s = null; for (int j = i; j >= 0 && s == null; j--) s = strip.Img[j]; if (s != null) { double k = Math.Max(cw / s.Width, th / s.Height); d.PushClip(new RectangleGeometry(new Rect(x, y, cw, th))); d.DrawImage(s, new Rect(x + (cw - s.Width * k) / 2, y + (th - s.Height * k) / 2, s.Width * k, s.Height * k)); d.Pop(); } }
            d.DrawRectangle(dim, null, new Rect(M, y, Math.Max(0, X(A) - M), th)); d.DrawRectangle(dim, null, new Rect(X(B), y, Math.Max(0, w - M - X(B)), th)); d.Pop(); d.DrawRoundedRectangle(null, new Pen(ink, 4), new Rect(X(A), y, Math.Max(1, X(B) - X(A)), th), 4, 4); foreach (double t in new[] { A, B }) { double x = X(t); d.DrawRoundedRectangle(ink, null, new Rect(x - 8, y - 4, 16, th + 8), 5, 5); d.DrawLine(new Pen(black, 2), new Point(x - 2, h / 2 - 8), new Point(x - 2, h / 2 + 8)); d.DrawLine(new Pen(black, 2), new Point(x + 2, h / 2 - 8), new Point(x + 2, h / 2 + 8)); } d.DrawRoundedRectangle(Brushes.White, new Pen(black, 1.5), new Rect(X(Pos) - 2, 0, 4, h), 2, 2);
        }
        Point P(MouseEventArgs e) { return Fake ?? e.GetPosition(this); } void Go(double x) { double t = T(x); if (grab == 1) { A = Math.Min(t, B - Math.Min(1, dur)); A = Math.Max(0, A); Pos = A; } else if (grab == 2) { B = Math.Max(t, A + Math.Min(1, dur)); B = Math.Min(dur, B); Pos = B; } else Pos = t; if (Seek != null) Seek(Pos); if (grab != 3 && Changed != null) Changed(); InvalidateVisual(); }
        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { double x = P(e).X; grab = Math.Abs(x - X(A)) < 13 ? 1 : Math.Abs(x - X(B)) < 13 ? 2 : 3; CaptureMouse(); Go(x); e.Handled = true; } protected override void OnMouseMove(MouseEventArgs e) { if (grab != 0) Go(P(e).X); } protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { grab = 0; ReleaseMouseCapture(); }
    }

    /// <summary>Um clipe aberto: assistir, cortar, copiar, renomear, mandar para o Editor.</summary>
    public sealed class ClipView : DockPanel
    {
        readonly RecWindow win; ClipFile c; readonly MediaElement m = new MediaElement { LoadedBehavior = MediaState.Manual, UnloadedBehavior = MediaState.Close, ScrubbingEnabled = true, Stretch = Stretch.Uniform }; readonly DispatcherTimer tick = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(40) }; public TrimBar Bar; bool playing; readonly Button play, cut; readonly TextBlock info; double dur; public bool Failed; public bool Ready;
        public ClipView(RecWindow w, ClipFile f)
        {
            win = w; c = f; try { MF.Startup(); dur = MediaFile.Probe(f.Path).Dur; } catch (Exception e) { Log.Write("abrir clipe", e); Failed = true; }
            Titulo t = new Titulo(f.Game, 34); FrameworkElement h = w.Head(t); SetDock(h, Dock.Top); Children.Add(h); TextBox name = new TextBox { Text = f.Name, MaxWidth = 420, MinWidth = 220, FontSize = 15, Height = 38, VerticalContentAlignment = VerticalAlignment.Center }; AutomationProperties.SetName(name, "Nome do clipe"); Button pin = null; Action hue = delegate { if (pin != null) { pin.Visibility = c.Match ? Visibility.Visible : Visibility.Collapsed; pin.SetResourceReference(Control.BackgroundProperty, c.Kept ? "Acc" : "Raise"); pin.SetResourceReference(Control.ForegroundProperty, c.Kept ? "AccText" : "Text"); } }; Action<Func<string>> move = how => { try { Stop(); m.Close(); m.Source = null; string p = how(); c = new ClipFile { Path = p, Name = IOPath.GetFileNameWithoutExtension(p), Game = c.Game, When = c.When, Size = c.Size, Match = Clips.IsMatch(p), Kept = IOPath.GetFileName(p).StartsWith("Partida guardada ") }; name.Text = c.Name; hue(); Load_(); win.Rescan(); } catch (Exception e) { name.Text = c.Name; Load_(); win.Notice(e.Message, true); } }; Action ren = delegate { if (name.Text != c.Name) move(() => Clips.Rename(c.Path, name.Text)); }; pin = U.Icon("\uE718", "Nunca apagar", () => move(() => win.Hold(c))); hue(); name.LostKeyboardFocus += delegate { if (IsVisible) ren(); }; name.PreviewKeyDown += (o, e) => { if (e.Key == Key.Enter) { ren(); e.Handled = true; } };
            play = U.Btn("\uF5B0", Toggle, "Play"); AutomationProperties.SetName(play, "Tocar ou pausar"); info = U.T("", 14, "Mut"); info.VerticalAlignment = VerticalAlignment.Center; cut = U.IconText("\uE8C6", "Salvar corte", Cut, "Primary"); cut.Height = 38; cut.IsEnabled = false; Button ed = U.IconText("\uE70F", "Editar no Klipa", () => win.Edit(c.Path)), cp = U.IconText("\uE8C8", "Copiar", () => win.Copy(c.Path)), sh = U.Icon("\uE838", "Mostrar na pasta", () => RecWindow.Reveal(c.Path)), tr = U.Icon("\uE74D", "Mandar para a lixeira", () => { string p = c.Path; m.Close(); win.Trash(p); }); foreach (Button b in new[] { ed, cp, sh, tr, pin }) { b.Height = 38; if (b.Width > 0) b.Width = 38; }
            DockPanel row = new DockPanel { Margin = new Thickness(36, 10, 36, 26) }; StackPanel right = U.H(8, cp, ed, cut); SetDock(right, Dock.Right); row.Children.Add(right); row.Children.Add(U.H(8, name, pin, sh, tr)); SetDock(row, Dock.Bottom); Children.Add(row); if (dur > 0) { Bar = new TrimBar(f.Path, dur); Bar.Seek += x => { m.Position = TimeSpan.FromSeconds(x); }; Bar.Changed += delegate { cut.IsEnabled = Bar.A > 0.05 || Bar.B < dur - 0.05; Info(); }; DockPanel line = new DockPanel { Margin = new Thickness(36, 14, 22, 0) }; SetDock(play, Dock.Left); play.Margin = new Thickness(0, 0, 8, 0); line.Children.Add(play); SetDock(info, Dock.Right); info.MinWidth = 96; info.TextAlignment = TextAlignment.Right; line.Children.Add(info); line.Children.Add(Bar); SetDock(line, Dock.Bottom); Children.Add(line); Previews.Changed += Redraw; }
            Border stage = new Border { Background = Brushes.Black, Child = m }; Children.Add(stage); stage.MouseLeftButtonUp += delegate { Toggle(); }; m.MediaOpened += delegate { Ready = true; }; m.MediaFailed += (o, e) => { Failed = true; Log.Write("tocar clipe: " + e.ErrorException.Message); TextBlock x = U.T("Este clipe não toca aqui. O arquivo está salvo.", 15, "Text"); x.HorizontalAlignment = HorizontalAlignment.Center; x.VerticalAlignment = VerticalAlignment.Center; x.MaxWidth = 420; stage.Child = x; }; m.MediaEnded += delegate { Pause(); };
            tick.Tick += delegate { if (Bar == null || !playing) return; double p = m.Position.TotalSeconds; if (p >= Bar.B - 0.03) { Pause(); p = Bar.B; } Bar.Pos = p; Bar.InvalidateVisual(); Info(); }; Load_(); Info(); if (!Failed) Toggle(); PreviewKeyDown += (o, e) => { if (e.Key == Key.Space && !(e.OriginalSource is TextBox)) { Toggle(); e.Handled = true; } }; Focusable = true; Loaded += delegate { Focus(); };
        }
        void Load_() { m.Source = new Uri(c.Path); m.Play(); if (!playing) m.Pause(); }
        void Redraw() { Dispatcher.BeginInvoke(new Action(delegate { if (Bar != null) Bar.InvalidateVisual(); }), DispatcherPriority.Background); }
        void Info() { if (Bar == null) return; info.Text = U.Short(Bar.Pos) + " / " + U.Short(Bar.B - Bar.A); }
        public void Toggle() { if (playing) { Pause(); return; } if (Bar != null && (Bar.Pos >= Bar.B - 0.1 || Bar.Pos < Bar.A)) { Bar.Pos = Bar.A; m.Position = TimeSpan.FromSeconds(Bar.A); } playing = true; m.Play(); tick.Start(); play.Content = "\uF8AE"; }
        void Pause() { playing = false; m.Pause(); tick.Stop(); play.Content = "\uF5B0"; }
        void Cut() { Pause(); cut.IsEnabled = false; string p = c.Path; double a = Bar.A, b = Bar.B; ThreadPool.QueueUserWorkItem(delegate { string f = null, err = null; try { f = Clips.Cut(p, a, b); } catch (Exception e) { Log.Write("cortar clipe", e); err = e.Message; } Dispatcher.BeginInvoke(new Action(delegate { cut.IsEnabled = true; if (err != null) win.Notice("Não deu para cortar: " + err, true); else { win.Notice("Corte salvo como um clipe novo", false); win.Rescan(); } })); }); }
        public void Stop() { Previews.Changed -= Redraw; playing = false; tick.Stop(); m.Pause(); if (!IsVisible || Parent == null) m.Close(); }
    }
}

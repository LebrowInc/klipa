// Instalador do Klipa. O mesmo código vira três programas: o do Editor, o do Recorder e o que remove. Cada um mexe só no seu; o outro, se existir, fica como está.
// Copia para a pasta do usuário, sem pedir administrador. Quieto: Instalar-Klipa-Editor.exe --quieto [--pasta <pasta>]   ou   "Remover Klipa Editor.exe" --remover --quieto
// Chamado pelo próprio programa ao se atualizar: --atualizar --espera <processo> mostra o andamento e abre o programa de novo; com --quieto no lugar, troca em silêncio.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using Klipa;
using Microsoft.Win32;
#if EDITOR
[assembly: AssemblyTitle("Instalador do Klipa Editor")]
#elif RECORDER
[assembly: AssemblyTitle("Instalador do Klipa Recorder")]
#else
[assembly: AssemblyTitle("Remover o Klipa")]
#endif
[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
[assembly: AssemblyProduct("Klipa")]
[assembly: AssemblyCompany(Klipa.Logo.Autor)]
[assembly: AssemblyCopyright("© 2026 " + Klipa.Logo.Autor)]
[assembly: AssemblyVersion("0.22.0.0")]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]

namespace Klipa { static class U { public static Brush B(string s) { Brush b = (Brush)new BrushConverter().ConvertFromString(s); b.Freeze(); return b; } } }

sealed class App_
{
    public string File, Name, Note, Stays; public string Key { get { return Setup.Keys + Name; } } public string Out { get { return Path.Combine(Setup.Dir, "Remover " + File); } } public string Exe { get { return Path.Combine(Setup.Dir, File); } } public bool Here { get { return System.IO.File.Exists(Exe); } }
    public string Menu { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), Name + ".lnk"); } } public string Desk { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Name + ".lnk"); } }
    public bool Running() { bool r = false; foreach (Process p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(File))) { try { r |= string.Equals(p.MainModule.FileName, Exe, StringComparison.OrdinalIgnoreCase); } catch (Exception) { } p.Dispose(); } return r; }
}

static class Setup
{
    public const string Keys = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\"; const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run"; public static string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\Klipa"); static bool system = true; static string data; static string Me { get { return Assembly.GetExecutingAssembly().Location; } }
    static readonly App_ editor = new App_ { File = "Klipa Editor.exe", Name = "Klipa Editor", Note = "Corta, monta e exporta seus vídeos.", Stays = "Seus vídeos e projetos ficam." }, recorder = new App_ { File = "Klipa Recorder.exe", Name = "Klipa Recorder", Note = "Salva os melhores momentos.", Stays = "Seus clipes ficam." };
    /// <summary>O instalador cuida do programa que leva dentro; quem remove, do que está escrito no próprio nome.</summary>
    static readonly App_ mine = Has(recorder.File) || !Has(editor.File) && Path.GetFileName(Me).Contains("Recorder") ? recorder : editor, other = mine == editor ? recorder : editor;

    [DllImport("kernel32.dll")] static extern bool SetDefaultDllDirectories(uint f);
    /// <summary>O instalador costuma ser aberto na pasta de downloads: antes de tudo, nenhuma DLL pode vir de lá.</summary>
    [STAThread]
    static int Main(string[] a) { SetDefaultDllDirectories(0x800); return Go(a); }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static int Go(string[] a)
    {
        bool remove = a.Contains("--remover") || !Has(mine.File), quiet = a.Contains("--quieto"); int i = Array.IndexOf(a, "--pasta"); if (i >= 0 && i + 1 < a.Length) { Dir = Path.GetFullPath(a[i + 1]); system = false; } int dd = Array.IndexOf(a, "--dados"); if (dd >= 0 && dd + 1 < a.Length) data = Path.GetFullPath(a[dd + 1]); int ph = Array.IndexOf(a, "--fotos"); if (ph >= 0 && ph + 1 < a.Length) return Photos(a[ph + 1]);
        if (remove && i < 0) { string d = Path.GetDirectoryName(Me); if (File.Exists(Path.Combine(d, mine.File))) Dir = d; }
        int es = Array.IndexOf(a, "--espera"), pid; if (es >= 0 && es + 1 < a.Length && int.TryParse(a[es + 1], out pid)) old = pid; if (a.Contains("--atualizar") && !remove) return new Application().Run(Renew());
        if (quiet) { try { Leaving(); if (remove) Remove(); else Install(false, Boots()); return 0; } catch (Exception e) { File.WriteAllText(Path.Combine(Path.GetTempPath(), "klipa-instalador.txt"), e.ToString()); return 1; } } return new Application().Run(remove ? Bye() : Choose());
    }

    static int old;
    /// <summary>Quem nos chamou está fechando: espera ele sair, para o arquivo ficar livre.</summary>
    static void Leaving() { if (old == 0) return; try { using (Process p = Process.GetProcessById(old)) p.WaitForExit(60000); } catch (ArgumentException) { } catch (InvalidOperationException) { } old = 0; }
    /// <summary>A atualização pedida dentro do programa: sem escolhas, e ele abre de novo no fim.</summary>
    static Tela Renew(bool foto = false)
    {
        Tela w = new Tela(true); KVivo viva = new KVivo { Width = 132, Height = 132, HorizontalAlignment = HorizontalAlignment.Center }; TextBlock t = Say("Atualizando", 26, paper), p = Say("O " + mine.Name + " abre sozinho.", 16, soft); t.TextAlignment = p.TextAlignment = TextAlignment.Center; Button go = null, no = B("Voltar ao Klipa", false, delegate { w.Close(); }); bool busy = false, falhou = false; w.Closed += delegate { /* não deu: a versão de antes continua no lugar, e a pessoa volta para ela */ if (falhou) Again(); }; w.Closing += (o, e) => { if (busy) e.Cancel = true; }; Action run = null;
        run = delegate
        {
            busy = true; falhou = false; t.Text = "Atualizando"; p.Text = "O " + mine.Name + " abre sozinho."; p.Foreground = soft; go.Visibility = no.Visibility = Visibility.Collapsed; viva.Repete(); if (foto) return; Exception bad = null; Stopwatch conta = Stopwatch.StartNew();
            Thread h = new Thread(delegate () { try { Leaving(); Install(false, Boots()); /* uma volta inteira do K, para não ser um pisca */ int falta = 2600 - (int)conta.ElapsedMilliseconds; if (falta > 0) Thread.Sleep(falta); } catch (Exception e) { bad = e; } w.Dispatcher.BeginInvoke(new Action(delegate { busy = false; if (bad == null) { Again(); w.Close(); return; } falhou = true; viva.Parado(); t.Text = "Não atualizou"; p.Text = bad.Message; p.Foreground = wrong; go.Visibility = no.Visibility = Visibility.Visible; })); }); h.SetApartmentState(ApartmentState.STA); h.IsBackground = true; h.Start();
        };
        go = B("Tentar de novo", true, delegate { run(); }); go.IsDefault = true; w.Put(viva, Low(t, 34), Low(p, 8), Low(go, 22), no); go.Visibility = no.Visibility = Visibility.Collapsed; w.ContentRendered += delegate { run(); }; return w;
    }
    /// <summary>Numa pasta de teste, só abre com a pasta de dados de teste: nunca com os dados da pessoa.</summary>
    static void Again() { if (system || data != null) Process.Start(new ProcessStartInfo(mine.Exe, data == null ? "" : "--dados \"" + data + "\"") { UseShellExecute = false, WorkingDirectory = Dir }).Dispose(); }

    // ---------------- instalar e remover ----------------
    /// <summary>O Recorder não tem nada por salvar: motor e janela fecham quando pedimos. O Editor pode ter um projeto aberto, então quem fecha é a pessoa.</summary>
    static void Free()
    {
        if (!mine.Running()) return; if (mine == recorder)
        {
            // a janela primeiro: enquanto ela está aberta, religa o motor sozinha
            foreach (Process w in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(mine.File))) { try { if (string.Equals(w.MainModule.FileName, mine.Exe, StringComparison.OrdinalIgnoreCase) && w.CloseMainWindow()) w.WaitForExit(4000); } catch (Exception) { } w.Dispose(); }
            // numa pasta de teste, só fala com o motor se vier a pasta de dados dele: sem isso o pedido iria para o Recorder da pessoa
            bool livre = false; if (system || data != null) try { using (Process q = Process.Start(new ProcessStartInfo(mine.Exe, "--sair" + (data == null ? "" : " --dados \"" + data + "\"")) { UseShellExecute = false })) livre = q.WaitForExit(12000) && q.ExitCode == 0; } catch (Exception) { } for (int n = 0; n < 30 && mine.Running(); n++) { /* o motor já saiu com calma. O que sobra é o cantinho escondido, que até a 0.24 não saía junto e não guarda nada */ if (livre && n >= 5) Sobras(); Thread.Sleep(100); }
        }
        if (mine.Running()) throw new Exception(mine == recorder ? "O Klipa Recorder não fechou a tempo. Tente de novo." : "O " + mine.Name + " está aberto. Feche ele e tente de novo.");
    }
    static void Sobras() { foreach (Process p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(mine.File))) { try { if (string.Equals(p.MainModule.FileName, mine.Exe, StringComparison.OrdinalIgnoreCase)) { p.Kill(); p.WaitForExit(2000); } } catch (Exception) { } p.Dispose(); } }
    static bool Has(string res) { return Assembly.GetExecutingAssembly().GetManifestResourceInfo(res) != null; }
    static void Put(string res, string to) { string tmp = to + ".novo"; using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(res)) using (FileStream f = File.Create(tmp)) s.CopyTo(f); if (File.Exists(to)) File.Replace(tmp, to, null); else File.Move(tmp, to); }
    static string Papers { get { return Path.Combine(Dir, "Licenças.txt"); } }
    static void RunValue(string name, string v) { using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey)) if (v != null) k.SetValue(name, v); else k.DeleteValue(name, false); }
    static void Tie(bool on)
    {
        if (!on) { Registry.CurrentUser.DeleteSubKeyTree(@"Software\Classes\.klipa", false); Registry.CurrentUser.DeleteSubKeyTree(@"Software\Classes\Klipa.Projeto", false); return; } using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\Classes\.klipa")) k.SetValue("", "Klipa.Projeto"); using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\Classes\Klipa.Projeto")) { k.SetValue("", "Projeto do Klipa"); using (RegistryKey i = k.CreateSubKey("DefaultIcon")) i.SetValue("", editor.Exe + ",0"); using (RegistryKey c = k.CreateSubKey(@"shell\open\command")) c.SetValue("", "\"" + editor.Exe + "\" \"%1\""); }
    }
    /// <summary>A pessoa já tinha escolhido abrir junto com o Windows? A atualização silenciosa respeita.</summary>
    static bool Boots() { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey)) return k != null && k.GetValue("Klipa Recorder") != null; }
    /// <summary>A linha do programa em Aplicativos instalados.</summary>
    static void Register(App_ p) { using (RegistryKey k = Registry.CurrentUser.CreateSubKey(p.Key)) { Version v = AssemblyName.GetAssemblyName(p.Exe).Version; k.SetValue("DisplayName", p.Name); k.SetValue("DisplayVersion", v.ToString(3)); k.SetValue("Publisher", Logo.Autor); k.SetValue("URLInfoAbout", Logo.Pagina); k.SetValue("DisplayIcon", p.Exe); k.SetValue("InstallLocation", Dir); k.SetValue("UninstallString", "\"" + p.Out + "\" --remover"); k.SetValue("EstimatedSize", (int)((new FileInfo(p.Exe).Length + new FileInfo(p.Out).Length) / 1024)); k.SetValue("NoModify", 1); k.SetValue("NoRepair", 1); } }
    /// <summary>Até a versão 0.7 um instalador só cuidava dos dois. O outro programa, se já estava aqui, ganha o próprio jeito de ser removido.</summary>
    static void Part()
    {
        string un = Path.Combine(Dir, "Remover Klipa.exe"); if (!File.Exists(un)) return; if (other.Here && !File.Exists(other.Out)) { Put("remover", other.Out); if (system) Register(other); } File.Delete(un); if (system) Registry.CurrentUser.DeleteSubKeyTree(Keys + "Klipa", false);
    }
    static void Install(bool desk, bool boot)
    {
        bool was = mine.Running(); Free(); Directory.CreateDirectory(Dir); Put(mine.File, mine.Exe); Put("licencas.txt", Papers); Put("remover", mine.Out); Part(); if (!system) return; if (was) Process.Start(new ProcessStartInfo(mine.Exe, "--fundo") { UseShellExecute = false }).Dispose();
        Link(mine, mine.Menu); if (desk) Link(mine, mine.Desk); if (mine == editor) Tie(true); else { RunValue("Klipa", null); RunValue("Klipa Recorder", boot ? "\"" + mine.Exe + "\" --fundo" : null); } Register(mine); Icons(true);
    }
    [System.Runtime.InteropServices.DllImport("shell32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern void SHChangeNotify(int what, uint how, string a, IntPtr b);
    /// <summary>O Windows guarda uma cópia do ícone de cada programa e continua mostrando a antiga depois da troca. Isto manda ele ler de novo, na área de trabalho, no menu Iniciar e nos projetos.</summary>
    static void Icons(bool here) { try { if (here) foreach (string f in new[] { mine.Exe, mine.Out, mine.Menu, mine.Desk }) if (File.Exists(f)) SHChangeNotify(0x2000, 0x1005, f, IntPtr.Zero); SHChangeNotify(0x08000000, 0x1000, null, IntPtr.Zero); } catch (Exception) { /* o ícone velho não impede de usar */ } }
    static void Link(App_ a, string p) { Type t = Type.GetTypeFromProgID("WScript.Shell"); object sh = Activator.CreateInstance(t), l = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, sh, new object[] { p }); Type u = l.GetType(); Action<string, object> set = (n, v) => u.InvokeMember(n, BindingFlags.SetProperty, null, l, new[] { v }); set("TargetPath", a.Exe); set("WorkingDirectory", Dir); set("Description", a.Note); u.InvokeMember("Save", BindingFlags.InvokeMethod, null, l, null); }
    /// <summary>O reconhecedor de fala que o Editor baixou. São centenas de MB que não servem a mais ninguém.</summary>
    static void Speech() { string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Klipa\Fala"); try { foreach (string f in new[] { "klipa-fala-1.bin", "klipa-fala-1.bin.parte" }) File.Delete(Path.Combine(d, f)); Directory.Delete(d); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
    /// <summary>Apaga só o que o instalador deste programa pôs, e o reconhecedor de fala. Vídeos, clipes, projetos e ajustes ficam.</summary>
    static void Remove()
    {
        Free(); if (system && mine == recorder && File.Exists(mine.Exe)) try { using (Process q = Process.Start(new ProcessStartInfo(mine.Exe, "--limpar") { UseShellExecute = false })) q.WaitForExit(10000); } catch (Exception) { } if (File.Exists(mine.Exe)) File.Delete(mine.Exe); if (!other.Here && File.Exists(Papers)) File.Delete(Papers); if (system) { File.Delete(mine.Menu); File.Delete(mine.Desk); Registry.CurrentUser.DeleteSubKeyTree(mine.Key, false); if (mine == editor) { Tie(false); Speech(); } else RunValue("Klipa Recorder", null); Icons(false); }
        // um programa não apaga a si mesmo: o Windows faz isso logo depois de ele fechar. Os dois comandos vão com o caminho completo, para não serem trocados por outros de mesmo nome
        string sys = Environment.SystemDirectory; if (string.Equals(Me, mine.Out, StringComparison.OrdinalIgnoreCase)) Process.Start(new ProcessStartInfo(Path.Combine(sys, "cmd.exe"), "/d /c \"\"" + Path.Combine(sys, "ping.exe") + "\" -n 3 127.0.0.1 >nul & del \"" + mine.Out + "\" & rmdir \"" + Dir + "\"\"") { CreateNoWindow = true, UseShellExecute = false, WorkingDirectory = sys }).Dispose(); else { if (File.Exists(mine.Out)) File.Delete(mine.Out); if (Directory.Exists(Dir) && Directory.GetFileSystemEntries(Dir).Length == 0) Directory.Delete(Dir); }
    }

    // ---------------- tela ----------------
    static readonly Brush black = Brushes.Black, paper = Brushes.White, soft = U.B("#B4B6BC"), wrong = U.B("#FF9A91"); const string Ns = " xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'";
    static ControlTemplate X(string s) { return (ControlTemplate)XamlReader.Parse(s); }
    static readonly ControlTemplate button = X("<ControlTemplate TargetType='Button'" + Ns + "><Border x:Name='b' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='2' CornerRadius='26' Padding='22,0'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Opacity' Value='0.86'/></Trigger><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='BorderBrush' Value='#8E9098'/></Trigger><Trigger Property='IsEnabled' Value='False'><Setter TargetName='b' Property='Opacity' Value='0.45'/></Trigger></ControlTemplate.Triggers></ControlTemplate>"),
        cap = X("<ControlTemplate TargetType='Button'" + Ns + "><Border x:Name='b' Background='Transparent' CornerRadius='8'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Background' Value='#33FFFFFF'/></Trigger><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='b' Property='Background' Value='#33FFFFFF'/></Trigger></ControlTemplate.Triggers></ControlTemplate>"),
        /* a linha inteira é a chave */ line = X("<ControlTemplate TargetType='ToggleButton'" + Ns + "><Border x:Name='r' Background='Transparent' CornerRadius='12' Padding='{TemplateBinding Padding}' Margin='-14,0'><DockPanel><Border x:Name='t' DockPanel.Dock='Right' Width='50' Height='28' CornerRadius='14' Background='#3A3C42' VerticalAlignment='Center' Margin='16,0,0,0'><Ellipse x:Name='k' Width='20' Height='20' Fill='White' HorizontalAlignment='Left' Margin='4,0'><Ellipse.RenderTransform><TranslateTransform x:Name='m'/></Ellipse.RenderTransform></Ellipse></Border><ContentPresenter x:Name='c' VerticalAlignment='Center' Opacity='0.6'/></DockPanel></Border><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='r' Property='Background' Value='#1AFFFFFF'/></Trigger><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='r' Property='Background' Value='#1AFFFFFF'/></Trigger><Trigger Property='IsChecked' Value='True'><Trigger.EnterActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName='m' Storyboard.TargetProperty='X' To='22' Duration='0:0:0.16'/></Storyboard></BeginStoryboard></Trigger.EnterActions><Trigger.ExitActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName='m' Storyboard.TargetProperty='X' To='0' Duration='0:0:0.16'/></Storyboard></BeginStoryboard></Trigger.ExitActions><Setter TargetName='t' Property='Background' Value='White'/><Setter TargetName='k' Property='Fill' Value='Black'/><Setter TargetName='c' Property='Opacity' Value='1'/></Trigger><Trigger Property='IsEnabled' Value='False'><Setter TargetName='r' Property='Opacity' Value='0.35'/></Trigger></ControlTemplate.Triggers></ControlTemplate>");
    static Button B(string t, bool main, Action a) { Button b = new Button { Content = t, Height = 52, FontSize = 17, FontWeight = FontWeights.Bold, Background = main ? paper : U.B("#26FFFFFF"), BorderBrush = Brushes.Transparent, Foreground = main ? black : paper, Cursor = System.Windows.Input.Cursors.Hand, Template = button, Margin = new Thickness(0, 10, 0, 0), FocusVisualStyle = null }; b.Click += delegate { a(); }; return b; }
    static TextBlock Say(string s, double z, Brush b) { return new TextBlock { Text = s, FontSize = z, Foreground = b, TextWrapping = TextWrapping.Wrap }; }
    static ToggleButton Line(UIElement c, string name, bool on, double pad) { ToggleButton t = new ToggleButton { Content = c, IsChecked = on, Template = line, Foreground = paper, Padding = new Thickness(14, pad, 14, pad), Cursor = System.Windows.Input.Cursors.Hand, FocusVisualStyle = null }; AutomationProperties.SetName(t, name); return t; }

    /// <summary>A janela do instalador: a arte do Klipa à esquerda e uma coluna só de escolhas à direita. Prateada, acende quando termina.</summary>
    sealed class Tela : Window
    {
        readonly int W_ = 1000, H_ = 620; readonly Fundo back = new Fundo(false); public readonly StackPanel Col = new StackPanel { Width = 384, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 26, 52, 0) }; public string Luz { get { return back.Key; } }
        /// <param name="curta">só o K se dobrando, numa janela pequena: a atualização pedida dentro do programa</param>
        public Tela(bool curta = false)
        {
            if (curta) { W_ = 460; H_ = 420; Col.HorizontalAlignment = HorizontalAlignment.Center; Col.Margin = new Thickness(0, 20, 0, 0); }
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("klipa.ico")) Icon = BitmapFrame.Create(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad); Title = "Klipa"; /* em tela pequena, a janela encolhe inteira */ double k = Math.Min(1, Math.Min(SystemParameters.WorkArea.Width * .96 / W_, SystemParameters.WorkArea.Height * .96 / H_)); Width = W_ * k; Height = H_ * k; ResizeMode = ResizeMode.CanMinimize; WindowStartupLocation = WindowStartupLocation.CenterScreen; Background = black; FontFamily = Letra.Texto; FontWeight = FontWeights.SemiBold; UseLayoutRounding = true;
            WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = 64 * k, ResizeBorderThickness = new Thickness(0), GlassFrameThickness = new Thickness(0, 0, 0, 1), CornerRadius = new CornerRadius(0), UseAeroCaptionButtons = false });
            StackPanel r = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 12, 12, 0) }; foreach (string g in new[] { "\uE921", "\uE8BB" }) { bool min = g == "\uE921"; Button b = new Button { Content = new TextBlock { Text = g, FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"), FontSize = 11, Foreground = paper }, Width = 42, Height = 34, Template = cap, FocusVisualStyle = null, Focusable = false }; AutomationProperties.SetName(b, min ? "Minimizar" : "Fechar"); WindowChrome.SetIsHitTestVisibleInChrome(b, true); b.Click += delegate { if (min) WindowState = WindowState.Minimized; else Close(); }; r.Children.Add(b); }
            Grid all = new Grid { Background = black }; all.Children.Add(back); all.Children.Add(Col); all.Children.Add(r); TextBlock by = Say("Criado por " + Logo.Autor, 14, soft); by.Width = 384; by.HorizontalAlignment = HorizontalAlignment.Right; by.VerticalAlignment = VerticalAlignment.Bottom; by.Margin = new Thickness(0, 0, 52, 24); if (!curta) all.Children.Add(by); if (k < 1) all.LayoutTransform = new ScaleTransform(k, k); Content = all; PreviewKeyDown += (o, e) => { if (e.Key == System.Windows.Input.Key.Escape) Close(); }; if (!curta) Acender(false);
        }
        public void Acender(bool on) { string k = on ? "acesa" : "prata"; Arte.Pedir(k, false, () => new[] { Arte.K(W_ * 2, H_ * 2, 700, 190, 270, on, on ? 1 : .8, 0, .8) }, a => back.Mostrar(k, a[0])); }
        /// <summary>Troca o que está na coluna, com uma passagem curta.</summary>
        public void Put(params UIElement[] l) { Col.Children.Clear(); foreach (UIElement e in l) Col.Children.Add(e); if (IsVisible && SystemParameters.ClientAreaAnimation) Col.BeginAnimation(OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(260))); }
    }
    static UIElement Low(FrameworkElement e, double top) { e.Margin = new Thickness(e.Margin.Left, top, e.Margin.Right, e.Margin.Bottom); return e; }

    static UIElement Face() { Image ic = new Image { Source = Logo.Icone(160, mine == recorder), Width = 76, Height = 76, HorizontalAlignment = HorizontalAlignment.Left }; RenderOptions.SetBitmapScalingMode(ic, BitmapScalingMode.HighQuality); return ic; }
    static Tela Choose()
    {
        Tela w = new Tela(); bool any = mine.Here; Button go = null; ToggleButton desk = Line(Say("Atalho na área de trabalho", 16, paper), "Atalho na área de trabalho", !any || File.Exists(mine.Desk), 9), boot = Line(Say("Abrir com o Windows", 16, paper), "Abrir com o Windows", !any || Boots(), 9); TextBlock note = Say("", 14, wrong); note.TextAlignment = TextAlignment.Center; string verb = any ? "Atualizar" : "Instalar"; if (mine == editor) boot.Visibility = Visibility.Collapsed;
        go = B(verb, true, delegate
        {
            bool k = desk.IsChecked == true, z = boot.IsChecked == true; go.Content = any ? "Atualizando…" : "Instalando…"; note.Text = ""; w.Col.IsEnabled = false; Exception bad = null;
            Thread t = new Thread(delegate () { try { Install(k, z); } catch (Exception e) { bad = e; } w.Dispatcher.BeginInvoke(new Action(delegate { w.Col.IsEnabled = true; go.Content = verb; if (bad != null) note.Text = bad.Message; else Done(w, any); })); }); t.SetApartmentState(ApartmentState.STA); t.IsBackground = true; t.Start();
        }); go.IsDefault = true; w.Put(Face(), Low(new Titulo(mine.Name, 58), 20), Low(Say(mine.Note, 17, soft), 12), Low(desk, 26), boot, Low(go, 24), Low(note, 12)); return w;
    }
    static void Done(Tela w, bool again)
    {
        w.Acender(true); Button o = B("Abrir", true, delegate { Process.Start(mine.Exe); w.Close(); }); o.IsDefault = true; w.Put(Face(), Low(new Titulo(again ? "Atualizado" : "Tudo pronto", 58), 20), Low(Say("Está no menu Iniciar.", 17, soft), 12), Low(o, 30));
    }
    static Tela Bye()
    {
        Tela w = new Tela(); Titulo t = new Titulo("Remover o " + mine.Name + "?", 46); TextBlock p = Say(mine.Stays, 17, soft); Button go = null, no = B("Cancelar", false, delegate { w.Close(); }); bool done = false; go = B("Remover", true, delegate { if (done) { w.Close(); return; } try { Remove(); done = true; t.Text = "Removido"; p.Text = mine.Stays; p.Foreground = soft; go.Content = "Fechar"; no.Visibility = Visibility.Collapsed; } catch (Exception e) { p.Text = e.Message; p.Foreground = wrong; } }); go.IsDefault = true; w.Put(Face(), Low(t, 20), Low(p, 12), Low(go, 28), no); return w;
    }
    /// <summary>Fotos das telas para conferir o desenho, sem instalar nada.</summary>
    static int Photos(string to)
    {
        Application app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown }; Func<Tela>[] all = { Choose, delegate { Tela w = Choose(); Done(w, false); return w; }, Bye, delegate { return Renew(true); } }; string[] luz = { "prata", "acesa", "prata", null };
        for (int n = 0; n < all.Length; n++)
        {
            Tela w = all[n](); w.WindowStartupLocation = WindowStartupLocation.Manual; w.Left = -6000; w.ShowActivated = false; w.ShowInTaskbar = false; w.Show(); Stopwatch s = Stopwatch.StartNew(); while (s.ElapsedMilliseconds < 5000 && (w.Luz != luz[n] || s.ElapsedMilliseconds < 1100)) { w.Dispatcher.Invoke(new Action(delegate { }), System.Windows.Threading.DispatcherPriority.ContextIdle); Thread.Sleep(20); }
            FrameworkElement c = (FrameworkElement)w.Content; RenderTargetBitmap b = new RenderTargetBitmap((int)c.ActualWidth, (int)c.ActualHeight, 96, 96, PixelFormats.Pbgra32); b.Render(c); PngBitmapEncoder e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(b)); using (FileStream f = File.Create(Path.Combine(to, mine.Name.Substring(6) + "-" + n + ".png"))) e.Save(f); w.Close();
        }
        app.Shutdown(); return 0;
    }
}

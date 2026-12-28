using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
[assembly: System.Reflection.AssemblyTitle("Klipa Editor")]
[assembly: System.Reflection.AssemblyProduct("Klipa")]
[assembly: System.Reflection.AssemblyDescription("Editor de vídeo")]
[assembly: System.Reflection.AssemblyCompany(Klipa.Logo.Autor)]
[assembly: System.Reflection.AssemblyCopyright("© 2026 " + Klipa.Logo.Autor)]
[assembly: System.Reflection.AssemblyVersion("0.23.1.0")]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]

namespace Klipa
{
    public static class App
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int RegisterWindowMessage(string s);
        [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, int m, IntPtr w, IntPtr l);
        public static readonly int ShowMsg = RegisterWindowMessage("Klipa.Mostrar"); static string Inbox { get { return Path.Combine(Log.Dir, "abrir.txt"); } }
        public static void TakeFiles(Action<string[]> a) { try { if (!File.Exists(Inbox)) return; string[] f = File.ReadAllLines(Inbox).Where(File.Exists).ToArray(); File.Delete(Inbox); if (f.Length > 0) a(f); } catch (IOException) { } }

        [STAThread]
        static int Main(string[] args) { Seguro.Portas(); return Go(args); }
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        static int Go(string[] args)
        {
            if (args.Length > 1 && args[0] == "--teste-tela") return UiTest.Run(args[1], args.Length > 2 ? args[2] : "", args.Length > 3 ? int.Parse(args[3]) : 1);
            Log.Bring(); bool first; using (Mutex m = new Mutex(true, "Klipa.Unico", out first))
            {
                if (!first) { try { if (args.Length > 0 && File.Exists(args[0])) File.WriteAllLines(Inbox, args); } catch (IOException) { } PostMessage((IntPtr)0xffff, ShowMsg, IntPtr.Zero, IntPtr.Zero); return 0; }
                AppDomain.CurrentDomain.UnhandledException += (o, e) => Log.Write("erro fatal: " + e.ExceptionObject); Application app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose }; Settings s = Settings.Load(); Setup(app, s); MainWindow w = new MainWindow(s); app.MainWindow = w; w.Paineis(Lugar.Volta(w, "editor")); w.Closing += delegate { Lugar.Guarda(w, "editor", w.Paineis()); };
                app.DispatcherUnhandledException += (o, e) => { Log.Write("tela", e.Exception); e.Handled = true; w.Notice("Algo deu errado: " + e.Exception.Message + " Seu trabalho continua aberto.", true); }; w.Show(); w.Started(args.Where(a => !a.StartsWith("--")).ToArray()); return app.Run();
            }
        }
        public static void Setup(Application app, Settings s) { U.LoadStyles(); U.ApplyTheme(s); MF.Startup(); }
    }
}

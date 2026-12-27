// O driver da placa de vídeo roda dentro do motor. Se ele cair, o Windows encerra o programa inteiro: aqui o motor deixa outro no lugar antes de sair.
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Klipa
{
    public static unsafe class Queda
    {
        delegate int Filtro(IntPtr p); static Filtro keep; static IntPtr app, cmd, si, pi; static int one; static StringBuilder name = new StringBuilder(260); static bool volta;
        [DllImport("kernel32.dll")] static extern IntPtr SetUnhandledExceptionFilter(IntPtr f);
        [DllImport("kernel32.dll")] static extern int CreateProcessW(IntPtr app, IntPtr cmd, IntPtr a, IntPtr b, int inherit, int flags, IntPtr env, IntPtr dir, IntPtr si, IntPtr pi);
        [DllImport("kernel32.dll")] static extern int GetModuleHandleExW(int flags, IntPtr at, out IntPtr h);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern int GetModuleFileNameW(IntPtr h, StringBuilder s, int n);
        [DllImport("kernel32.dll")] static extern IntPtr CreateThread(IntPtr a, IntPtr stack, IntPtr start, IntPtr arg, int flags, IntPtr id);
        static string File_ { get { return Path.Combine(Log.Dir, "quedas.txt"); } }
        static string[][] Todas() { try { return File.Exists(File_) ? File.ReadAllLines(File_).Select(l => l.Split('|')).Where(p => p.Length == 3).ToArray() : new string[0][]; } catch (IOException) { return new string[0][]; } }
        static double Dias(string[] p) { DateTime d; return DateTime.TryParse(p[0], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out d) ? (DateTime.UtcNow - d.ToUniversalTime()).TotalDays : 999; }
        /// <summary>O driver já derrubou o motor gravando em HEVC no último mês? Então o formato antigo, que é outra peça do driver, é mais seguro.</summary>
        public static void Aprende() { RecordOptions.SemHevc = Todas().Any(p => p[2] == "hevc" && Dias(p) < 30); }

        /// <summary>Deixa tudo pronto antes, porque no meio de uma queda quase nada pode ser feito.</summary>
        public static void Vigia(string exe, string args)
        {
            Aprende(); /* caindo sem parar, insistir só atrapalha */ volta = Todas().Count(p => Dias(p) < 10 / 1440.0) < 3;
            app = Marshal.StringToHGlobalUni(exe); cmd = Marshal.StringToHGlobalUni("\"" + exe + "\" --fundo --voltou " + System.Diagnostics.Process.GetCurrentProcess().Id + args); si = Marshal.AllocHGlobal(104); pi = Marshal.AllocHGlobal(24); for (int i = 0; i < 104; i++) ((byte*)si)[i] = 0; *(int*)si = 104;
            foreach (string m in new[] { "CreateProcessW", "GetModuleHandleExW", "GetModuleFileNameW" }) Marshal.Prelink(typeof(Queda).GetMethod(m, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)); foreach (string m in new[] { "Caiu", "Anota" }) RuntimeHelpers.PrepareMethod(typeof(Queda).GetMethod(m, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).MethodHandle);
            keep = Caiu; SetUnhandledExceptionFilter(Marshal.GetFunctionPointerForDelegate(keep));
        }
        static int Caiu(IntPtr p) { IntPtr at = IntPtr.Zero; try { at = *(IntPtr*)(*(byte**)p + 16); } catch (Exception) { } Sai(at); return 0; /* segue o caminho normal, e o Windows registra a queda */ }
        /// <summary>Põe outro motor no lugar e anota de quem foi a culpa.</summary>
        public static void Sai(IntPtr at) { if (app == IntPtr.Zero || Interlocked.Exchange(ref one, 1) != 0) return; Anota(at); if (volta) CreateProcessW(app, cmd, IntPtr.Zero, IntPtr.Zero, 0, 0, IntPtr.Zero, IntPtr.Zero, si, pi); }
        static void Anota(IntPtr at) { try { IntPtr h; string who = ""; if (at != IntPtr.Zero && GetModuleHandleExW(6, at, out h) != 0) { GetModuleFileNameW(h, name, 260); who = Path.GetFileName(name.ToString()); } File.AppendAllText(File_, DateTime.UtcNow.ToString("o") + "|" + who + "|" + (Recorder.EmHevc ? "hevc" : "") + "\n"); Log.Write("o motor caiu em " + (who == "" ? "lugar desconhecido" : who)); } catch (Exception) { } }
        /// <summary>O motor que caiu ainda pode estar terminando de sair: espera por ele.</summary>
        public static void Espera(string[] a) { int i = Array.IndexOf(a, "--voltou"), pid; if (i < 0 || i + 1 >= a.Length || !int.TryParse(a[i + 1], out pid)) return; try { using (System.Diagnostics.Process p = System.Diagnostics.Process.GetProcessById(pid)) p.WaitForExit(30000); } catch (Exception) { } Log.Write("o motor voltou sozinho"); }
        /// <summary>Só nos testes: uma queda igual à de um driver, numa linha que não é nossa.</summary>
        internal static void Finge() { CreateThread(IntPtr.Zero, IntPtr.Zero, (IntPtr)16, IntPtr.Zero, 0, IntPtr.Zero); }
    }
}

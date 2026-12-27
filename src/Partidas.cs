// A partida inteira: enquanto o jogo roda, a fita só deixa de apagar o que já gravou. Quando ele fecha, os pedaços viram um MP4,
// sem recodificar a imagem. Se o PC desligar no meio, os pedaços ficam no disco e a partida é montada na próxima vez.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Klipa
{
    public static class Partidas
    {
        public const double Curta = 60; /* abrir e fechar o jogo não é uma partida */ const double GB = 1024.0 * 1024 * 1024;
        /// <summary>As partidas mais antigas que passam do limite. As guardadas, as renomeadas e as usadas num projeto do Editor nunca saem.</summary>
        public static List<ClipFile> Over(string folder, double bytes)
        {
            List<ClipFile> r = new List<ClipFile>(), l = Clips.Scan(folder).Where(c => c.Match && !c.Kept).OrderBy(c => c.When).ToList(); double sum = l.Sum(c => (double)c.Size); if (sum <= bytes || l.Count == 0) return r; string used = Clips.InProjects();
            foreach (ClipFile c in l) { if (sum <= bytes) break; if (used.Contains(c.Name)) continue; r.Add(c); sum -= c.Size; } return r;
        }
        internal static Action<string> Out = File.Delete;
        /// <summary>Abre espaço para uma partida nova. Devolve quantas antigas saíram.</summary>
        public static int Trim(string folder, double limitGB, double coming) { int n = 0; try { foreach (ClipFile c in Over(folder, Math.Max(0, limitGB * GB - coming))) try { Out(c.Path); n++; } catch (Exception e) { if (!(e is IOException || e is UnauthorizedAccessException)) throw; Log.Write("partida antiga em uso: " + e.Message); } if (n > 0) Log.Write("limite das partidas: " + n + " antigas saíram"); } catch (Exception e) { Log.Write("limite das partidas", e); } return n; }
        /// <summary>Tira ou põe a partida na conta do limite. Quem diz é o nome do arquivo, então vale mesmo se a pasta mudar de lugar.</summary>
        public static string Keep(ClipFile c, bool on) { return Clips.Rename(c.Path, on ? c.Name.Replace("Partida ", "Partida guardada ") : c.Name.Replace("Partida guardada ", "Partida ")); }

        /// <summary>Monta a partida que está nos pedaços. Devolve o arquivo, ou null se ela foi curta demais.</summary>
        public static string Make(string dir, string folder, Func<string, string> named, double limitGB, double min)
        {
            using (Recorder r = Recorder.Open(dir))
            {
                if (r.MatchFor < (r.Direta ? 1 : min)) return null; string to = Path.Combine(folder, named(r.Match)); Directory.CreateDirectory(to); if (!r.Direta) Trim(folder, limitGB, r.Bytes); r.Fit(Free(to) - 1 * GB); return r.SaveMatch(to);
            }
        }
        const string Pronta = "pronta.txt";
        /// <summary>O arquivo que já foi montado com estes pedaços, "" se a partida era curta, ou null se ainda não foi.</summary>
        public static string Ready(string dir) { try { string f = Path.Combine(dir, Pronta); return File.Exists(f) ? File.ReadAllText(f, System.Text.Encoding.UTF8) : null; } catch (IOException) { return null; } }
        /// <summary>O trabalho do processo à parte, na menor prioridade do Windows. Assim montar uma partida longa não aparece no uso do PC.</summary>
        public static int Child(string dir, string id, Settings s, Func<string, string> named, double min)
        {
            using (System.Diagnostics.Process me = System.Diagnostics.Process.GetCurrentProcess()) me.PriorityClass = System.Diagnostics.ProcessPriorityClass.Idle; Native.SetThreadPriority(Native.GetCurrentThread(), 0x10000); Recorder.Calm = true;
            using (System.Threading.Mutex one = new System.Threading.Mutex(false, id + ".montar")) { try { one.WaitOne(); } catch (System.Threading.AbandonedMutexException) { } try { if (Ready(dir) != null) return 0; Com.InitThread(); MF.Startup(); string f = Make(dir, s.ClipFolder, named, s.MatchLimit, min); File.WriteAllText(Path.Combine(dir, Pronta), f ?? "", System.Text.Encoding.UTF8); return 0; } catch (Exception e) { Log.Write("montar a partida", e); return 1; } finally { one.ReleaseMutex(); } }
        }
        public static double Free(string path) { try { return new DriveInfo(Path.GetPathRoot(Path.GetFullPath(path))).AvailableFreeSpace; } catch (Exception) { return double.MaxValue; /* pasta de rede: quem reclama é a cópia */ } }
        public static bool SameDisk(string a, string b) { return string.Equals(Path.GetPathRoot(Path.GetFullPath(a)), Path.GetPathRoot(Path.GetFullPath(b)), StringComparison.OrdinalIgnoreCase); }
    }
}

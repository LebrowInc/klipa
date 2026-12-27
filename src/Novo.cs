// Versão nova: pergunta ao GitHub qual é a última, baixa o instalador se a pessoa quiser, confere e abre. Nada é baixado sem um clique.
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;

namespace Klipa
{
    public static class Novo
    {
        public enum Passo { Nada, Procurando, Tem, Baixando, Pronto, Falhou }
        /// <summary>De onde as versões vêm. Só os testes trocam, por um servidor desta máquina.</summary>
        public static string Base = "https://github.com/LebrowInc/klipa/releases";
        /// <summary>Editor ou Recorder: cada um cuida do seu instalador.</summary>
        public static string Qual = "Editor"; public static Version Atual = Tres(System.Reflection.Assembly.GetExecutingAssembly().GetName().Version);
        static Version Tres(Version v) { return new Version(v.Major, v.Minor, Math.Max(0, v.Build)); }
        const long Teto = 400000000; static volatile bool stop; static volatile Passo agora; static string sum;
        public static Passo Agora { get { return agora; } } public static Version Versao; public static string Erro; public static long Veio, Todo;
        /// <summary>Avisa, fora da janela, que algo mudou.</summary>
        public static event Action Changed; static void Vai(Passo p) { agora = p; Tell(); } static void Tell() { Action a = Changed; if (a != null) a(); }
        public static string Dir { get { return Path.Combine(Log.Dir, "Atualizar"); } } static string File_ { get { return Path.Combine(Dir, "Klipa-" + Qual + "-" + Versao + ".exe"); } }
        /// <summary>Este é o programa instalado? Uma cópia solta não procura sozinha.</summary>
        public static bool Instalado { get { string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\Klipa"); return string.Equals(Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location), d, StringComparison.OrdinalIgnoreCase); } }
        sealed class Bad : Exception { public Bad(string s) : base(s) { } } sealed class Stopped : Exception { }

        // ---- a pergunta ----
        /// <summary>Descobre a versão mais nova. O endereço da última versão responde só com o nome dela.</summary>
        public static void Procurar()
        {
            if (agora == Passo.Procurando || agora == Passo.Baixando || agora == Passo.Pronto) return; Erro = null; Vai(Passo.Procurando);
            Fio(delegate
            {
                Passo p = Passo.Nada; try { Version v = Ultima(); if (v > Atual) { Versao = v; p = Passo.Tem; } } catch (Exception e) { Log.Write("procurar versão nova", e); Erro = "Não deu para procurar agora. Veja se há internet."; } Vai(p);
            });
        }
        static void Fio(Action a) { new Thread(delegate () { a(); }) { IsBackground = true, Priority = ThreadPriority.BelowNormal }.Start(); }
        static HttpWebRequest Pede(string url) { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; HttpWebRequest q = (HttpWebRequest)WebRequest.Create(url); q.UserAgent = "Klipa"; q.Timeout = q.ReadWriteTimeout = 15000; return q; }
        static Version Ultima()
        {
            HttpWebRequest q = Pede(Base + "/latest"); q.Method = "HEAD"; q.AllowAutoRedirect = false; using (WebResponse r = q.GetResponse()) return Nome(r.Headers["Location"]);
        }
        /// <summary>Só vale o endereço da nossa página, com três números. Qualquer outra coisa é recusada.</summary>
        internal static Version Nome(string to) { Match m = Regex.Match(to ?? "", "^" + Regex.Escape(Base) + @"/tag/v([0-9]{1,4})\.([0-9]{1,4})\.([0-9]{1,4})\z"); if (!m.Success) throw new Bad("resposta inesperada"); return new Version(int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value), int.Parse(m.Groups[3].Value)); }

        // ---- o arquivo ----
        public static void Baixar()
        {
            if (Versao == null || agora == Passo.Baixando || agora == Passo.Pronto || agora == Passo.Procurando) return; stop = false; Erro = null; Veio = Todo = 0; Vai(Passo.Baixando);
            Fio(delegate
            {
                Passo p = Passo.Pronto; try { Pega(); } catch (Stopped) { p = Passo.Tem; } catch (Exception e) { Log.Write("baixar versão nova", e); p = Passo.Falhou; Erro = e is Bad ? e.Message : e is WebException || e.InnerException is System.Net.Sockets.SocketException ? "A internet falhou no meio." : e is IOException || e is UnauthorizedAccessException ? "Não deu para gravar no disco." : "Não deu para baixar."; }
                if (p != Passo.Pronto) try { File.Delete(File_ + ".parte"); } catch (IOException) { } catch (UnauthorizedAccessException) { } Vai(p);
            });
        }
        public static void Cancelar() { stop = true; }
        static WebResponse Abre(string url) { WebResponse r = Pede(url).GetResponse(); /* o GitHub manda para outro endereço dele: nunca por uma ligação sem proteção */ if (Base.StartsWith("https:") && r.ResponseUri.Scheme != "https") { r.Close(); throw new Bad("O endereço do arquivo não é seguro."); } return r; }
        static string Soma(string f) { using (SHA256 h = SHA256.Create()) using (FileStream s = File.OpenRead(f)) return Hex(h.ComputeHash(s)); } static string Hex(byte[] b) { return string.Concat(b.Select(x => x.ToString("x2"))); }
        static void Pega()
        {
            string dir = Base + "/download/v" + Versao + "/", name = "Instalar-Klipa-" + Qual + ".exe", list; using (WebResponse r = Abre(dir + "SHA256.txt")) using (StreamReader s = new StreamReader(r.GetResponseStream())) { char[] b = new char[4096]; int n = s.ReadBlock(b, 0, b.Length); list = new string(b, 0, n); }
            Match m = Regex.Match(list, @"^([0-9a-f]{64})  " + Regex.Escape(name) + @"\r?$", RegexOptions.Multiline); if (!m.Success) throw new Bad("A versão nova ainda não está completa. Tente mais tarde."); sum = m.Groups[1].Value; Directory.CreateDirectory(Dir); string to = File_, part = to + ".parte"; if (File.Exists(to)) { if (Soma(to) == sum) return; File.Delete(to); }
            using (WebResponse r = Abre(dir + name))
            {
                long all = r.ContentLength; if (all <= 0 || all > Teto) throw new Bad("O arquivo da versão nova não é o esperado."); Todo = all; if (new DriveInfo(Path.GetPathRoot(Path.GetFullPath(Dir))).AvailableFreeSpace < all * 3) throw new Bad("Falta espaço no disco: precisa de " + all * 3 / 1000000 + " MB livres."); Stopwatch w = Stopwatch.StartNew(); long told = -1000;
                using (Stream s = r.GetResponseStream()) using (FileStream f = File.Create(part)) { byte[] b = new byte[1 << 16]; int n; while ((n = s.Read(b, 0, b.Length)) > 0) { if (stop) throw new Stopped(); if (Veio + n > all) throw new Bad("O arquivo da versão nova não é o esperado."); f.Write(b, 0, n); Veio += n; if (w.ElapsedMilliseconds - told > 100) { told = w.ElapsedMilliseconds; Tell(); } } }
                if (Veio != all) throw new WebException("veio menos do que o prometido");
            }
            if (stop) throw new Stopped(); if (Soma(part) != sum) { File.Delete(part); throw new Bad("O arquivo chegou estragado e foi apagado."); } File.Move(part, to);
        }

        // ---- a troca ----
        /// <summary>Abre o instalador, que espera este programa fechar. Quem chama fecha logo em seguida.</summary>
        /// <param name="reabrir">mostra o andamento e abre o programa de novo; senão troca em silêncio</param>
        public static bool Instalar(bool reabrir, string mais = "")
        {
            // o arquivo fica preso contra troca entre a conferência e a abertura
            try { using (FileStream f = new FileStream(File_, FileMode.Open, FileAccess.Read, FileShare.Read)) { using (SHA256 h = SHA256.Create()) if (sum == null || Hex(h.ComputeHash(f)) != sum) throw new Bad("o instalador mudou depois de baixado"); int me; using (Process p = Process.GetCurrentProcess()) me = p.Id; Process.Start(new ProcessStartInfo(File_, (reabrir ? "--atualizar" : "--quieto") + " --espera " + me + mais) { UseShellExecute = false, WorkingDirectory = Environment.SystemDirectory }).Dispose(); } return true; }
            catch (Exception e) { Log.Write("instalar versão nova", e); try { File.Delete(File_); } catch (IOException) { } catch (UnauthorizedAccessException) { } Erro = "Não deu para abrir o instalador."; Vai(Passo.Falhou); return false; }
        }
        /// <summary>Apaga os instaladores que já serviram.</summary>
        public static void Limpar() { try { if (!Directory.Exists(Dir)) return; foreach (string f in Directory.GetFiles(Dir, "Klipa-" + Qual + "-*")) { Match m = Regex.Match(Path.GetFileName(f), @"-([0-9.]+)\.exe\z"); Version v; if (m.Success && Version.TryParse(m.Groups[1].Value, out v) && v > Atual) continue; try { File.Delete(f); } catch (IOException) { } catch (UnauthorizedAccessException) { } } if (Directory.GetFileSystemEntries(Dir).Length == 0) Directory.Delete(Dir); } catch (Exception e) { Log.Write("limpar instaladores", e); } }
        /// <summary>Volta ao começo: só os testes usam.</summary>
        internal static void Zera() { agora = Passo.Nada; Versao = null; Erro = null; sum = null; }

        // ---- quando avisar ----
        static string Dia(int mais) { return DateTime.Today.AddDays(mais).ToString("yyyy-MM-dd"); }
        /// <summary>"Agora não" vale por três dias, e só para aquela versão.</summary>
        public static bool Calado(Settings s) { string[] p = (s.NewsAfter ?? "").Split(' '); return p.Length == 2 && Versao != null && p[0] == Versao.ToString() && string.CompareOrdinal(Dia(0), p[1]) < 0; }
        public static void Depois(Settings s) { s.NewsAfter = Versao + " " + Dia(3); }
    }
}

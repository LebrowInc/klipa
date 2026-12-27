// O reconhecedor de fala que a pessoa baixa se quiser, e quem ouve o projeto com ele.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Threading;

namespace Klipa
{
    /// <summary>O reconhecedor de fala: um arquivo que só vem da internet se a pessoa aceitar, conferido antes de usar.</summary>
    public static class Baixa
    {
        public const string Name = "Parakeet TDT 0.6B v3", License = "https://creativecommons.org/licenses/by/4.0/deed.pt-br", Card = "https://huggingface.co/nvidia/parakeet-tdt-0.6b-v3";
        public static string Url = "https://github.com/LebrowInc/klipa/releases/download/fala-1/klipa-fala-1.bin", Sum = "1e4c037f0376465d942ea031ed85481afad3883104663b2ee402eef64f23e865"; public static long Size = 436854434;
        public static string Dir { get { return Path.Combine(Log.Dir, "Fala"); } } public static string File_ { get { return Path.Combine(Dir, "klipa-fala-1.bin"); } } static string Part { get { return File_ + ".parte"; } }
        public static bool Has { get { try { return new FileInfo(File_).Length == Size; } catch (IOException) { return false; } } }
        static volatile bool stop; static Thread th; /// <summary>Avisa, fora da janela, que o andamento mudou.</summary>
        public static event Action Changed; public static bool Busy { get { return th != null; } } public static long Done; public static double Rate; public static string Error;
        static void Tell() { Action a = Changed; if (a != null) a(); }
        public static void Start() { if (Busy || Has) return; stop = false; Error = null; Done = 0; Rate = 0; th = new Thread(Run) { IsBackground = true, Priority = ThreadPriority.BelowNormal }; th.Start(); Tell(); }
        public static void Cancel() { stop = true; }
        public static void Remove() { foreach (string f in new[] { File_, Part }) try { File.Delete(f); } catch (Exception e) { if (!(e is DirectoryNotFoundException)) Log.Write("apagar reconhecedor", e); } }
        /// <summary>Quanto já está guardado de uma tentativa anterior.</summary>
        public static long Kept { get { try { return new FileInfo(Part).Length; } catch (IOException) { return 0; } } }
        static void Run()
        {
            try { Get(); } catch (Stopped) { } catch (Exception e) { Log.Write("baixar reconhecedor", e); Error = e is Bad ? e.Message : e is IOException && !(e.InnerException is System.Net.Sockets.SocketException) ? "Não deu para gravar no disco." : "A internet falhou no meio. O que já veio está guardado."; } th = null; Tell();
        }
        sealed class Stopped : Exception { } sealed class Bad : Exception { public Bad(string s) : base(s) { } }
        static void Get()
        {
            Directory.CreateDirectory(Dir); long have = Kept; if (have > Size) { File.Delete(Part); have = 0; } if (new DriveInfo(Path.GetPathRoot(Path.GetFullPath(Dir))).AvailableFreeSpace < Size - have + 300000000) throw new Bad("Falta espaço no disco: precisa de " + (Size - have + 300000000) / 1000000 + " MB livres.");
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; System.Diagnostics.Stopwatch w = System.Diagnostics.Stopwatch.StartNew(); long told = 0; int fails = 0; while (have < Size)
            {
                long before = have; try { have = Pull(have, w, ref told); } catch (WebException e) { HttpWebResponse r = e.Response as HttpWebResponse; if (r != null) { int code = (int)r.StatusCode; r.Close(); if (code == 416) { File.Delete(Part); have = 0; } else if (code == 404 || code == 403 || code == 410) throw new Bad("O arquivo não está mais no lugar. Procure uma versão nova do Klipa."); } have = Kept; if (stop) throw new Stopped(); if (e.Status == WebExceptionStatus.NameResolutionFailure || e.Status == WebExceptionStatus.ConnectFailure) { if (++fails > 1) throw new Bad("Sem internet." + (have > 0 ? " O que já veio está guardado." : "")); } else if (++fails > 4 && have == before) throw; } catch (IOException) { have = Kept; if (stop) throw new Stopped(); if (++fails > 4 && have == before) throw; }
                if (have > before) fails = 0; if (have < Size) for (int i = 0; i < fails * 10 && !stop; i++) Thread.Sleep(100); if (stop) throw new Stopped();
            }
            Done = Size; Rate = 0; Tell(); string sum; using (SHA256 h = SHA256.Create()) using (FileStream f = File.OpenRead(Part)) sum = string.Concat(h.ComputeHash(f).Select(b => b.ToString("x2"))); if (sum != Sum) { File.Delete(Part); throw new Bad("O arquivo chegou estragado e foi apagado. Tente de novo."); } if (stop) throw new Stopped(); if (File.Exists(File_)) File.Delete(File_); File.Move(Part, File_);
        }
        static long Pull(long have, System.Diagnostics.Stopwatch w, ref long told)
        {
            HttpWebRequest q = (HttpWebRequest)WebRequest.Create(Url); q.UserAgent = "Klipa"; q.Timeout = 20000; q.ReadWriteTimeout = 20000; if (have > 0) q.AddRange(have);
            using (HttpWebResponse r = (HttpWebResponse)q.GetResponse()) using (Stream s = r.GetResponseStream())
            {
                if (have > 0 && r.StatusCode != HttpStatusCode.PartialContent) have = 0; /* o servidor não continua do meio: começa de novo */ long all = have + r.ContentLength; if (r.ContentLength >= 0 && all != Size) throw new Bad("O arquivo do outro lado não é o que o Klipa espera. Procure uma versão nova.");
                using (FileStream f = new FileStream(Part, have > 0 ? FileMode.Append : FileMode.Create, FileAccess.Write, FileShare.Read, 1 << 16)) { byte[] b = new byte[1 << 16]; int n; long mark = have; while ((n = s.Read(b, 0, b.Length)) > 0) { if (stop) throw new Stopped(); if (have + n > Size) throw new Bad("O arquivo do outro lado não é o que o Klipa espera. Procure uma versão nova."); f.Write(b, 0, n); have += n; Done = have; long ms = w.ElapsedMilliseconds; if (ms - told > 400) { double v = (have - mark) * 1000.0 / (ms - told); Rate = Rate == 0 ? v : Rate * .8 + v * .2; told = ms; mark = have; Tell(); } } }
            }
            return have;
        }
    }

    /// <summary>Ouve o projeto e escreve o que foi dito, por trás, enquanto a pessoa continua editando.</summary>
    public static class Ouvido
    {
        static volatile bool stop; static Thread th; public static float Progress; public static bool Busy { get { return th != null; } } /// <summary>Avisa, fora da janela, que o andamento mudou.</summary>
        public static event Action Changed; static void Tell() { Action a = Changed; if (a != null) a(); }
        internal static bool Song(Clip c) { return c.Path.StartsWith("klipa:") || c.Path.StartsWith(Music.Dir, StringComparison.OrdinalIgnoreCase); }
        /// <summary>O clipe tem jogo e voz em faixas separadas, ou a pessoa já separou os dois.</summary>
        public static bool HasVoice(Project p) { return p.All.Any(c => c.Sounds && !c.Mute && (c.Kind == MediaKind.Video && c.RevOf == null && Trilhas.Voice(c.Path) > 0 || c.Kind == MediaKind.Audio && c.Name == Trilhas.Voz)); }
        /// <summary>O projeto como o reconhecedor deve ouvir: sem as músicas e efeitos do Klipa e, se a pessoa quiser, sem o som do jogo.</summary>
        public static Project Ear(Project p, bool voice)
        {
            Project q = p.Clone(); q.Volume = 1; foreach (Track t in q.Tracks) foreach (Clip c in t.Clips) { if (!c.Sounds) continue; if (Song(c)) c.Mute = true; else if (voice && c.Kind == MediaKind.Audio && (c.Name == Trilhas.Jogo || c.Name == Trilhas.Programas)) c.Mute = true; else if (voice && c.Kind == MediaKind.Video && c.RevOf == null && Trilhas.Voice(c.Path) > 0) c.AudioTrack = Trilhas.Voice(c.Path); c.Denoise = 0; c.VoiceBoost = false; } return q;
        }
        public static double Until(Project ear) { double z = 0; foreach (Track t in ear.Tracks) if (!t.Muted) foreach (Clip c in t.Clips) if (c.Sounds && !c.Mute) z = Math.Max(z, c.End); return z; }
        /// <param name="done">recebe as palavras, ou nulo com o erro; nulo sem erro é quando a pessoa parou</param>
        public static void Start(Project p, bool voice, Action<List<Dita>, Exception> done)
        {
            if (Busy) return; stop = false; Progress = 0; Project ear = Ear(p, voice); th = new Thread(delegate () { List<Dita> l = null; Exception bad = null; try { Com.InitThread(); l = Listen(ear, Baixa.File_, v => { Progress = (float)v; Tell(); }, () => stop); if (stop) l = null; } catch (Exception e) { bad = e; Log.Write("legendas automáticas", e); } th = null; GC.Collect(); Tell(); done(l, bad); }) { IsBackground = true, Priority = ThreadPriority.BelowNormal }; th.Start(); Tell();
        }
        public static void Cancel() { stop = true; }
        public static List<Dita> Listen(Project ear, string pack, Action<double> progress, Func<bool> quit)
        {
            double z = Until(ear); if (z <= 0) return new List<Dita>(); using (Fala f = Fala.Open(pack, v => { progress(v * 0.12); return !quit(); })) using (Mixer m = new Mixer())
            {
                if (f == null) return new List<Dita>(); const int N = 4800; float[] b = new float[N * 2]; long at = 0, all = (long)(z * 48000); Terco d = new Terco(); float[] rest = new float[N]; int have = 0, from = 0;
                return f.Transcribe((to, o, n) => { if (have == 0) { if (at >= all) return 0; m.Render(ear, at, b, N); at += N; have = d.Run(b, N, rest); from = 0; } int k = Math.Min(n, have); Array.Copy(rest, from, to, o, k); from += k; have -= k; return k; }, z, v => progress(0.12 + 0.88 * v), quit);
            }
        }
    }

    /// <summary>De 48 mil para 16 mil amostras por segundo, num canal só, sem deixar os agudos virarem chiado.</summary>
    public sealed class Terco
    {
        const int T = 96; readonly float[] tap = new float[T], hist = new float[T * 2]; int at, phase;
        public Terco() { double s = 0; for (int i = 0; i < T; i++) { double x = i - (T - 1) / 2.0, f = 7300.0 / 48000 * 2, w = .42 - .5 * Math.Cos(2 * Math.PI * i / (T - 1)) + .08 * Math.Cos(4 * Math.PI * i / (T - 1)); tap[i] = (float)(Math.Sin(Math.PI * f * x) / (Math.PI * x) * w); s += tap[i]; } for (int i = 0; i < T; i++) tap[i] /= (float)s; }
        /// <param name="stereo">n quadros de esquerda e direita</param>
        public int Run(float[] stereo, int n, float[] mono) { int o = 0; for (int i = 0; i < n; i++) { hist[at] = hist[at + T] = (stereo[i * 2] + stereo[i * 2 + 1]) * .5f; at = (at + 1) % T; if (++phase < 3) continue; phase = 0; float s = 0; for (int k = 0; k < T; k++) s += hist[at + k] * tap[k]; mono[o++] = s; } return o; }
    }
}

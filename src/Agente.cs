// Klipa Recorder em segundo plano: um processo pequeno, sem janela, que vigia o jogo, grava, atende as teclas e mostra o aviso.
// A janela é outro processo do mesmo programa e conversa com este por um canal local. Fechou a janela, a memória dela some.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace Klipa
{
    public sealed class RecState
    {
        public bool On, Running, Frozen, Long, Saving, Hidden; public string Error = "", Game = "", Exe = "", Dir = "", Last = "", Encoder = "", KeyError = ""; public double Have, Max, Now, LongFor; public float Sys, Mic; public double[] Frames = new double[0]; public int Serial, W, H; public string Seen = "", Near = "", Making = ""; /* momentos marcados que ainda estão na fita */ public double[] Marks = new double[0]; /* o que a gravação direta está gravando, e a partida que espera o jogo fechar para ficar pronta */ public string Que = "", Wait = ""; /* segundos da partida até agora */ public double Match;
    }
    public sealed class RecAsk { public string C = "estado", T = ""; public double A, B; }

    /// <summary>Canal entre a janela e o motor. Só a própria conta do Windows consegue usar.</summary>
    public static class Wire
    {
        static string Name { get { uint h = 2166136261; foreach (char c in Log.Dir.ToLowerInvariant()) h = (h ^ c) * 16777619; return "Klipa.Recorder." + Process.GetCurrentProcess().SessionId + "." + h.ToString("x"); } }
        public static string Id { get { return Name; } }
        static readonly Dictionary<string, EventWaitHandle> avisos = new Dictionary<string, EventWaitHandle>();
        /// <summary>Um toque no ombro do programa que cuida das telas pequenas: abrir uma delas ou sair da memória.</summary>
        public static EventWaitHandle Aviso(string n) { lock (avisos) { EventWaitHandle e; if (!avisos.TryGetValue(n, out e)) avisos[n] = e = new EventWaitHandle(false, EventResetMode.AutoReset, Name + ".canto." + n); return e; } }
        static JavaScriptSerializer J { get { return new JavaScriptSerializer { MaxJsonLength = 8000000 }; } }
        public static RecState Ask(RecAsk q, int ms)
        {
            using (NamedPipeClientStream p = new NamedPipeClientStream(".", Name, PipeDirection.InOut, PipeOptions.None, TokenImpersonationLevel.Identification)) { p.Connect(ms); IdentityReference own = p.GetAccessControl().GetOwner(typeof(SecurityIdentifier)); if (!own.Equals(WindowsIdentity.GetCurrent().User) && !own.Equals(new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null))) throw new IOException("O canal é de outra conta."); StreamWriter w = new StreamWriter(p, new UTF8Encoding(false)); w.WriteLine(J.Serialize(q)); w.Flush(); string l = new StreamReader(p, Encoding.UTF8).ReadLine(); if (l == null) throw new IOException("O motor fechou no meio da pergunta."); return J.Deserialize<RecState>(l); }
        }
        public static void Serve(Func<RecAsk, RecState> f, Func<bool> quit)
        {
            Thread t = new Thread(delegate ()
            {
                PipeSecurity sec = new PipeSecurity(); /* nem com a senha certa dá para entrar por outro computador */ sec.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.NetworkSid, null), PipeAccessRights.FullControl, AccessControlType.Deny)); sec.AddAccessRule(new PipeAccessRule(WindowsIdentity.GetCurrent().User, PipeAccessRights.FullControl, AccessControlType.Allow));
                while (!quit()) try { using (NamedPipeServerStream p = new NamedPipeServerStream(Name, PipeDirection.InOut, 4, PipeTransmissionMode.Byte, PipeOptions.None, 65536, 65536, sec)) { p.WaitForConnection(); string l = new StreamReader(p, Encoding.UTF8).ReadLine(); if (l == null) continue; RecState s = f(J.Deserialize<RecAsk>(l)); StreamWriter w = new StreamWriter(p, new UTF8Encoding(false)); w.WriteLine(J.Serialize(s)); w.Flush(); p.WaitForPipeDrain(); } }
                    catch (IOException) { Thread.Sleep(20); } catch (Exception e) { Log.Write("canal", e); Thread.Sleep(200); }
            }); t.IsBackground = true; t.Start();
        }
    }

    public sealed class Agent : NativeWindow
    {
        public const double Grace = 120; // segundos que a fita continua disponível depois que o jogo fecha
        Settings S; Recorder R; IntPtr rMon; Game game; string lastGame = "", error = "", keyError = "", last = "", seen = ""; bool wantLong, saving, quit; int serial; DateTime graceEnd, retryAt, polled = DateTime.UtcNow; readonly System.Windows.Forms.Timer tick = new System.Windows.Forms.Timer { Interval = 1000 }; NotifyIcon tray; Sticker bubble; SynchronizationContext ui; readonly bool test; bool paused; System.Media.SoundPlayer clack;

        public static int Run(bool test)
        {
            bool first; using (Mutex m = new Mutex(true, Wire.Id + ".motor", out first))
            {
                if (!first) return 0; AppDomain.CurrentDomain.UnhandledException += (o, e) => { Log.Write("erro fatal no motor: " + e.ExceptionObject); Queda.Sai(IntPtr.Zero); }; Queda.Vigia(System.Reflection.Assembly.GetExecutingAssembly().Location, RecApp.Dados); Application.ThreadException += (o, e) => Log.Write("motor", e.Exception); Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException); Application.EnableVisualStyles(); new Agent(test); Application.Run(); return 0;
            }
        }
        Agent(bool t)
        {
            test = t; CreateHandle(new CreateParams { Caption = "Klipa Recorder motor", Parent = IntPtr.Zero }); SynchronizationContext.SetSynchronizationContext(ui = new WindowsFormsSynchronizationContext()); S = LoadSettings(); MF.Startup(); Keys_(); if (!test) Tray();
            ThreadPool.QueueUserWorkItem(delegate { List<string> lost = Recorder.CleanOld(Path.Combine(Log.Dir, "Gravando")); if (lost.Count > 0) ui.Post(delegate { foreach (string d in lost) { string k = d; bool door = false; try { using (Recorder r = Recorder.Open(k)) door = Games.Lancador(r.Match); } catch (Exception e) { Log.Write("ler a partida que sobrou", e); } if (door) Wipe(k); else Keep(k); } }, null); }); Wire.Serve(Answer, () => quit); tick.Tick += delegate { try { Tick(); } catch (Exception e) { Log.Write("vigia", e); } }; tick.Start(); Listen(); Tick();
        }
        /// <summary>Na primeira vez aproveita o que a pessoa já tinha escolhido no Klipa.</summary>
        public static Settings LoadSettings()
        {
            Settings.FileName = "gravador.json"; Queda.Aprende(); if (File.Exists(Path.Combine(Log.Dir, Settings.FileName))) { Settings g = Settings.Load(); /* a Live Screen é só para jogos; a tela se grava com Gravar direto */ g.OnlyGames = true; return g; } Settings.FileName = "ajustes.json"; Settings s = Settings.Load(); Settings.FileName = "gravador.json"; s.Recent.Clear(); s.Keys.Clear(); s.Save(); return s;
        }

        /// <summary>O programa está sendo removido: tira o que foi posto na pasta do CS2.</summary>
        public static int Limpar(bool test) { try { foreach (string g in Jogadas.Pedem) Jogadas.Pedir(g, Onde(g, "", test), false); return 0; } catch (Exception e) { Log.Write("limpar", e); return 1; } }

        // ---------------- vigia ----------------
        void Tick()
        {
            DateTime now = DateTime.UtcNow; bool soon = false; IntPtr fg = Games.GetForegroundWindow(); int pid = Games.Owner(fg); Game g = Games.Front(S);
            // tela cheia de um programa desconhecido: precisa ficar firme por 2 s e nunca toma o lugar de um jogo certo que continua aberto
            if (g == null || g.Sure) firm = 0; else if (game == null || game.Pid != g.Pid) { if (game != null && game.Sure && Games.Alive(game)) g = null; else { if (firm != g.Pid) { firm = g.Pid; firmAt = now; } if ((now - firmAt).TotalSeconds < 1.8) { g = null; soon = true; } } }
            if (g != null) { seenAt = now; if (game == null || game.Pid != g.Pid) Enter(g); else { game.Wnd = g.Wnd; game.Monitor = g.Monitor; game.Sure |= g.Sure; } } else if (game != null && Over(now, pid)) Leave(now);
            if (wantLong && !saving && alvo != null && alvo.Wnd != IntPtr.Zero && !WindowGrab.IsWindow(alvo.Wnd)) ToggleLong(); // a janela que estava sendo gravada fechou
            if (R != null && game != null && alvo == null) R.Pid = game.Pid; // o som separado acompanha o jogo
            if (game == null) { string p = Games.PathOf(pid); if (p != "" && Path.IsPathRooted(p) && Games.Plain(p)) seen = p; Game o = S.Replay ? Games.Behind(S) : null; near = o == null ? "" : o.Name; } else near = "";
            if (R != null) R.Hidden = S.HideOutside && S.OnlyGames && game != null && !wantLong && pid != game.Pid && Native.MonitorFromWindow(fg, 2) == game.Monitor;
            Sync(); Plays_(); Make(); Sinal_(); if (game != null) Solta_();
            if (tray != null) { string t = "Klipa Recorder: " + (wantLong ? "gravando direto" : R != null && R.Running ? (game != null ? "gravando " + game.Name : "gravando") : S.Replay ? "esperando um jogo" : "Live Screen desligada"); if (t.Length > 63) t = t.Substring(0, 63); if (tray.Text != t) tray.Text = t; }
            int pace = game != null || R != null || wantLong || soon || now < graceEnd ? 1000 : 4000; if (tick.Interval != pace) tick.Interval = pace; // sem jogo, quem avisa é o Windows; o relógio só confere de vez em quando
        }
        int firm; DateTime firmAt, seenAt, goneAt = DateTime.MaxValue; string near = "";
        /// <summary>O jogo acabou? Janela que some por uns segundos ainda é o mesmo jogo trocando de modo de vídeo.</summary>
        bool Over(DateTime now, int pid)
        {
            if (!Games.Alive(game)) { if (Games.PathOf(game.Pid) != game.Exe) return true; if (goneAt == DateTime.MaxValue) goneAt = now; return (now - goneAt).TotalSeconds > 12; } goneAt = DateTime.MaxValue;
            return !game.Sure && (now - seenAt).TotalSeconds > (pid == game.Pid ? 12 : Grace);
        }
        // ---------------- jogadas ----------------
        Jogadas plays; string playsOf = "";
        /// <summary>A pasta de ajustes do jogo; nos testes, uma de mentira, para nunca mexer no jogo da pessoa.</summary>
        static string Onde(string g, string exe, bool test) { if (test) { if (g != Jogadas.CS2) return ""; string d = Path.Combine(Log.Dir, "cfg"); Directory.CreateDirectory(d); return d; } if (Path.IsPathRooted(exe)) { string c = Jogadas.Pasta(g, exe); if (c != "") return c; } return Acervo.All().Where(x => x.Dir != "").Select(x => Jogadas.Pasta(g, x.Dir)).FirstOrDefault(x => x != "") ?? ""; }
        /// <summary>Põe ou tira o pedido na pasta do CS2, sem segurar o vigia.</summary>
        void Ask_(bool on) { bool t = test; ThreadPool.QueueUserWorkItem(delegate { try { foreach (string g in Jogadas.Pedem) Jogadas.Pedir(g, Onde(g, "", t), on); } catch (Exception e) { Log.Write("jogadas", e); } }); }
        /// <summary>Começa a ouvir quando um jogo que conta os abates abre, e para quando ele fecha.</summary>
        void Plays_()
        {
            string want = S.Plays && game != null && alvo == null && R != null && R.Running && Jogadas.Sabe(game.Name) ? game.Name : ""; if (R != null) R.Olhar = want == Jogadas.Val && plays != null && playsOf == want ? plays.Olhar : (Action<byte[], int, int, double, double>)null; if (want == playsOf) return; playsOf = want; if (plays != null) { plays.Dispose(); plays = null; } if (want == "") return;
            string cfg = ""; if (Jogadas.Pedem.Contains(want)) { cfg = Onde(want, game.Exe, test); Jogadas.Pedir(want, cfg, true); } plays = new Jogadas(want, cfg, ago => { Stopwatch w = Stopwatch.StartNew(); ui.Post(delegate { if (R != null && playsOf != "") R.MarkAgo(ago + w.Elapsed.TotalSeconds); }, null); });
        }
        void Leave(DateTime now) { if (R != null) { R.EndMatch(); over = R.Dir; } lastGame = game.Name; game = null; goneAt = DateTime.MaxValue; graceEnd = now.AddSeconds(Grace); }

        // O Windows avisa quando a janela da frente muda, sem entrar em nenhum programa. Assim a espera não gasta nada.
        delegate void Heard(IntPtr hook, uint ev, IntPtr h, int obj, int child, uint thread, uint time); [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint from, uint to, IntPtr mod, Heard f, uint pid, uint thread, uint flags); [DllImport("user32.dll")] static extern bool UnhookWinEvent(IntPtr h);
        Heard heard; IntPtr ear; readonly System.Windows.Forms.Timer wake = new System.Windows.Forms.Timer { Interval = 300 };
        void Listen() { wake.Tick += delegate { wake.Stop(); try { Tick(); } catch (Exception e) { Log.Write("vigia", e); } }; heard = delegate { wake.Stop(); wake.Start(); }; ear = SetWinEventHook(3, 3, IntPtr.Zero, heard, 0, 0, 2); if (ear == IntPtr.Zero) Log.Write("sem aviso de troca de janela"); }
        void Enter(Game g)
        {
            bool same = g.Name == lastGame && (game != null || DateTime.UtcNow < graceEnd); game = g; lastGame = g.Name; goneAt = DateTime.MaxValue; if (S.Replay && S.OnlyGames && !same) /* o lançador e o jogo costumam ser dois programas com o mesmo nome */ Say(new Sticker.Card { Title = "Live Screen ligada", Keys = Teclas.Pretty(S.HotSave), Sub = "salva " + Teclas.Span(S.ReplayMin * 60) }, 4200);
        }
        /// <summary>Liga ou desliga a gravação conforme o que está acontecendo.</summary>
        void Sync()
        {
            DateTime now = DateTime.UtcNow; bool want = wantLong || S.Replay && (!S.OnlyGames || game != null || now < graceEnd && R != null);
            if (R != null && R.Error != null) { error = R.Error; Drop(); wantLong = false; alvo = null; retryAt = now.AddSeconds(5); return; }
            if (!want) { if (R != null && !saving) Drop(); return; }
            if (R != null && !wantLong && S.OnlyGames && game == null) { if (R.ManualFrom < 0 && !saving) { R.EndMatch(); R.Freeze(); if (R.Match != null && R.Closed) Keep(R.Dir); } return; } if (R != null && R.Frozen) { if (saving) return; Drop(); }
            if (R != null && !wantLong && !saving && S.Matches && (game != null ? R.Match != game.Name || R.Dir == over : R.Match != null && now >= graceEnd)) Drop(); // cada jogo na sua partida
            IntPtr mon = game != null ? game.Monitor : IntPtr.Zero; if (R != null && mon != IntPtr.Zero && rMon != IntPtr.Zero && mon != rMon && !wantLong && !saving) Drop();
            if (R == null && now >= retryAt) { RecordOptions o = S.Record(); o.Frames = true; o.Monitor = rMon = mon; o.Buffer = Path.Combine(Log.Dir, "Gravando"); o.Pid = game != null ? game.Pid : 0; o.Match = S.Matches && game != null ? game.Name : null; o.MatchLimit = S.MatchLimit; if (wantLong && alvo != null) alvo.Vale(o, S); try { R = new Recorder(o); error = ""; } catch (Exception e) { Log.Write("começar a gravar", e); error = e.Message; retryAt = now.AddSeconds(10); } }
            if (R != null && R.Running) { error = ""; if (wantLong && R.ManualFrom < 0) { R.Start(); Say(new Sticker.Card { Title = "Gravando", Dot = true, Keys = Teclas.Pretty(S.HotRec), Sub = "encerra" }, 3000); } }
        }
        void Drop() { Recorder r = R; R = null; if (r != null) ThreadPool.QueueUserWorkItem(delegate { r.Dispose(); if (r.Fica) { string d = r.Dir; ui.Post(delegate { Keep(d); }, null); } r = null; GC.Collect(); }); }

        // ---------------- a partida inteira ----------------
        readonly List<string> line = new List<string>(), done = new List<string>(); string making = "", makingGame = "", over = ""; volatile Process child;
        /// <summary>Põe os pedaços na fila para virar um arquivo só.</summary>
        void Keep(string dir) { if (done.Contains(dir)) { Wipe(dir); return; } if (dir != making && !line.Contains(dir)) line.Add(dir); Make(); }
        static void Wipe(string d) { ThreadPool.QueueUserWorkItem(delegate { try { if (Directory.Exists(d)) Directory.Delete(d, true); } catch (Exception e) { Log.Write("apagar pedaços da partida", e); } }); }
        /// <summary>Monta uma por vez, com a menor prioridade, e nunca começa com um jogo aberto.</summary>
        void Make()
        {
            if (making != "" || line.Count == 0 || wantLong || saving || quit) return; string d = game == null ? line[0] : line.FirstOrDefault(early.Contains); if (d == null) return; bool soon = early.Contains(d); double min = Curta_; line.Remove(d); making = d; string pic = Peek();
            Thread t = new Thread(delegate ()
            {
                string f = null, err = null, name = ""; double len = 0; try { using (Recorder r = Recorder.Open(d)) { name = r.Match; len = r.MatchFor; } ui.Post(delegate { if (len >= min) makingGame = name; }, null); f = Partidas.Ready(d); if (f == null) { using (Process p = Process.Start(new ProcessStartInfo(System.Reflection.Assembly.GetExecutingAssembly().Location, "--montar \"" + d + "\"" + RecApp.Dados) { UseShellExecute = false, CreateNoWindow = true })) { child = p; p.WaitForExit(); child = null; } f = Partidas.Ready(d); if (f == null) err = "não montou"; } if (f == "") f = null; } catch (Exception e) { Log.Write("montar a partida", e); err = e.Message; }
                ui.Post(delegate
                {
                    making = makingGame = ""; if (err == null || Tried(d)) { done.Add(d); if (R != null && R.Dir == d) R.NoMatch(); else Wipe(d); }
                    if (f != null) { last = f; serial++; if (game == null || soon) Say(new Sticker.Card { Title = Clips.IsMatch(f) ? "Partida guardada" : "Gravação guardada", Sub = Teclas.Span(len) + " de " + name, Pic = pic }, 3600); }
                    if (leaving) Exit(); else Make();
                }, null);
            }); t.IsBackground = true; t.Start();
        }
        /// <summary>As partidas que a pessoa fechou com a tecla ficam prontas com o jogo ainda aberto.</summary>
        readonly HashSet<string> early = new HashSet<string>(); double Curta_ { get { return test ? 3 : Partidas.Curta; } }
        /// <summary>Fecha a partida de agora e começa outra, sem sair do jogo.</summary>
        void Outra()
        {
            Recorder r = R; if (saving || r == null || !r.Running || r.Match == null || game == null) { Say(new Sticker.Card { Title = "Nenhuma partida gravando", Sub = S.Matches ? "Começa quando um jogo abrir" : "A partida inteira está desligada" }, 3200); return; } if (wantLong) { Say(new Sticker.Card { Title = "Gravando direto", Sub = "Pare a gravação antes" }, 3200); return; }
            double len = r.MatchFor; if (len < Curta_) { Say(new Sticker.Card { Title = "Partida curta demais", Sub = "Precisa de 1 minuto" }, 3200); return; }
            string pic = Peek(); r.EndMatch(); early.Add(r.Dir); Drop(); Sync(); Say(new Sticker.Card { Title = "Partida fechada", Sub = Teclas.Span(len) + ". A próxima já começou", Pic = pic }, 3600);
        }
        /// <summary>Falhou três vezes: não adianta insistir.</summary>
        static bool Tried(string d) { try { string f = Path.Combine(d, "tentativas.txt"); int n = File.Exists(f) ? File.ReadAllLines(f).Length : 0; File.AppendAllText(f, DateTime.Now.ToString("s") + "\n"); return n >= 2; } catch (Exception) { return !Directory.Exists(d); } }

        // ---------------- salvar ----------------
        string Where() { return Path.Combine(S.ClipFolder, Games.Folder(alvo != null ? alvo.Nome : game != null ? game.Name : DateTime.UtcNow < graceEnd ? lastGame : "Tela")); }
        void Clip(double from, double to)
        {
            Recorder r = R; if (r == null || !r.Running && !r.Frozen) { Say(new Sticker.Card { Title = "Nada para salvar ainda", Sub = S.Replay ? "Começa quando um jogo abrir" : "A Live Screen está desligada" }, 3200); return; } if (saving) return; double sec = to > from ? to - from : Math.Min(r.Available, S.ReplayMin * 60); r.Folder = Where();
            if (to <= from && r.Match != null) r.Mark(); // o que valeu um clipe também fica fácil de achar na partida
            Work(delegate { return to > from ? r.SaveRange(from, to) : r.SaveLast(S.ReplayMin * 60); }, "Clipe salvo", Teclas.Span(sec) + Of());
        }
        /// <summary>Guarda o instante, sem criar vídeo nenhum. Ele aparece na fita, na partida e no Klipa Editor.</summary>
        void Moment()
        {
            Recorder r = R; if (r == null || !r.Running) { Say(new Sticker.Card { Title = "Nada para marcar ainda", Sub = S.Replay ? "Começa quando um jogo abrir" : "A Live Screen está desligada" }, 3200); return; }
            int n = r.Mark(); Say(new Sticker.Card { Title = "Momento marcado", Sub = n + (r.Match != null ? "º desta partida" : "º desta gravação") }, 1500);
        }
        /// <summary>O que a gravação direta grava quando não tem jogo: uma tela ou uma janela, com ou sem som.</summary>
        sealed class Alvo
        {
            public IntPtr Wnd, Mon; public int Pid, Adapter, Output; public bool Som, Voz; public string Nome = "Tela";
            public void Vale(RecordOptions o, Settings s) { o.Monitor = Wnd != IntPtr.Zero ? Native.MonitorFromWindow(Wnd, 2) : Mon; o.Window = Wnd; o.Adapter = Adapter; o.Output = Output; o.Pid = Som && Wnd != IntPtr.Zero && SomDe.Works ? Pid : 0; if (o.Pid != 0) o.SysId = null; o.System_ = Som; o.Mic = Voz; o.Others = false; o.Match = null; o.Nome = Nome; }
        }
        Alvo alvo; bool trocar;
        /// <param name="que">tela|placa|saída ou janela|programa; vazio grava como da outra vez</param>
        void Direto(string que, long wnd, bool som, bool voz)
        {
            if (wantLong || saving || que == "") { ToggleLong(); return; } string[] p = que.Split('|'); Alvo a = new Alvo { Som = som, Voz = voz }; bool jogo = game != null && p[0] == "janela" && p.Length > 1 && string.Equals(p[1], game.Exe, StringComparison.OrdinalIgnoreCase); if (jogo) wnd = game.Wnd.ToInt64();
            Lembra(som, voz); if (jogo && som == S.SysAudio && voz == S.Mic) { ToggleLong(); return; } // o jogo já está na fita com esses sons: a partida continua inteira
            if (jogo && Games.IsIconic(game.Wnd)) { a.Mon = game.Monitor; a.Nome = game.Name; } else
            if (p[0] == "janela") { a.Wnd = (IntPtr)wnd; if (!WindowGrab.IsWindow(a.Wnd)) { Say(new Sticker.Card { Title = "Não deu para gravar", Sub = "Essa janela já fechou" }, 4000); return; } Games.Ergue(a.Wnd); a.Pid = Games.Owner(a.Wnd); a.Nome = Games.NameOf(Games.PathOf(a.Pid), IntPtr.Zero); } else { int x; a.Adapter = p.Length > 1 && int.TryParse(p[1], out x) ? x : 0; a.Output = p.Length > 2 && int.TryParse(p[2], out x) ? x : 0; }
            if (!jogo) { S.DirQue = que; S.Save(); } Mira(a);
        }
        void Lembra(bool som, bool voz) { if (S.DirSom == som && S.Voz == voz) return; S.DirSom = som; S.DirVoz = voz; S.Save(); }
        /// <summary>Com um jogo aberto, o que já foi gravado da partida fica guardado, e ela volta a gravar depois.</summary>
        void Mira(Alvo a) { if (R != null) { R.EndMatch(); Drop(); } alvo = a; ToggleLong(); }
        void ToggleLong()
        {
            Recorder r = R; if (saving) return; if (wantLong && r != null && r.ManualFrom >= 0) { double len = r.Now - r.ManualFrom; r.Folder = Where(); wantLong = false; trocar = alvo != null; /* antes de salvar, senão o vigia recomeça a gravação no meio */ Work(r.StopManual, "Gravação salva", Teclas.Span(len) + Of()); return; }
            if (wantLong) { wantLong = false; if (alvo != null) { alvo = null; Drop(); } Sync(); return; } wantLong = true; retryAt = DateTime.MinValue; Sync(); if (R != null) { int n = 0; System.Windows.Forms.Timer t = new System.Windows.Forms.Timer { Interval = 60 }; t.Tick += delegate { if (R == null || R.Running || R.Error != null || ++n > 100) { t.Dispose(); Sync(); if (R == null && error != "") Say(new Sticker.Card { Title = "Não deu para gravar", Sub = error }, 5000); } }; t.Start(); }
        }
        /// <summary>" de Minecraft", para o cartão dizer de onde veio.</summary>
        string Of() { string g = alvo != null ? (alvo.Wnd != IntPtr.Zero ? alvo.Nome : "") : game != null ? game.Name : DateTime.UtcNow < graceEnd ? lastGame : ""; return g == "" ? "" : " de " + g; }
        /// <summary>O último quadro da fita, para o cartão mostrar o que foi salvo.</summary>
        string Peek() { Recorder r = R; if (r == null) return ""; double[] f = r.FrameTimes; return f.Length == 0 ? "" : Recorder.FrameFile(r.Dir, f[f.Length - 1]); }
        void Work(Func<string> job, string title, string detail)
        {
            saving = true; string pic = Peek(); ThreadPool.QueueUserWorkItem(delegate
            {
                string f = null, err = null; try { f = job(); if (f == null) err = "nada foi gravado"; } catch (Exception e) { Log.Write("salvar clipe", e); err = e.Message; } string all = S.ClipFolder; double most = S.ClipLimit;
                ui.Post(delegate { saving = false; if (trocar) { trocar = false; alvo = null; Drop(); } /* o que vier agora é outra coisa, não aquela tela */ if (err == null) { last = f; serial++; Say(new Sticker.Card { Title = title, Sub = detail, Pic = pic }, 3600); if (S.ClipSound && !test) Clack(); } else { error = err; Say(new Sticker.Card { Title = "Não deu para salvar", Sub = err }, 5000); } if (leaving) Exit(); else Sync(); }, null); if (err == null && most > 0) Clips.Trim(all, most);
            });
        }
        void Clack() { try { if (clack == null) { clack = new System.Media.SoundPlayer(new MemoryStream(Sticker.Clack())); clack.Load(); } clack.Play(); } catch (Exception e) { Log.Write("som", e); } }
        void Say(Sticker.Card c, int ms) { if (!S.Bubble) return; try { if (bubble == null) bubble = new Sticker(); bubble.Show(c, game != null ? game.Monitor : IntPtr.Zero, ms, S.Corner); } catch (Exception e) { Log.Write("aviso", e); } }

        // ---------------- pedidos da janela ----------------
        RecState Answer(RecAsk q)
        {
            RecState r = null; ui.Send(delegate
            {
                polled = DateTime.UtcNow; try
                {
                    switch (q.C)
                    {
                        case "ligar": S.Replay = q.A > 0; S.Save(); error = ""; retryAt = DateTime.MinValue; if (!S.Replay) graceEnd = DateTime.MinValue; Tick(); break;
                        case "clipar": Clip(q.A, q.B); break;
                        case "direto": Direto(q.T ?? "", (long)q.A, ((int)q.B & 1) != 0, ((int)q.B & 2) != 0); break;
                        case "sons": Lembra(((int)q.B & 1) != 0, ((int)q.B & 2) != 0); break;
                        case "outra": Outra(); break;
                        case "tecla": if (test) Atalho(); break;
                        case "cair": if (test) Queda.Finge(); break;
                        case "marcar": Moment(); break;
                        case "ajustar": Adjust(new JavaScriptSerializer().Deserialize<Settings>(q.T)); break;
                        case "jogo": Games.Mark(S, q.T, 1); S.Save(); Tick(); break;
                        case "automatico": Games.Mark(S, q.T, -1); S.Save(); Recheck(); break;
                        case "naojogo": Games.Mark(S, q.T, 0); S.Save(); Recheck(); break;
                        case "cantofoi": cantoEnd = DateTime.UtcNow; break;
                        case "soltar": paused = true; Free_(); break;
                        case "teclas": paused = false; Keys_(); break;
                        case "livre": keyError = Teclas.Register(Handle, 9, q.T) ? "" : q.T; Native.UnregisterHotKey(Handle, 9); break;
                        case "aviso": Say(new Sticker.Card { Title = "Clipe salvo", Sub = "O cartão aparece assim", Pic = Peek() }, 3600); if (S.ClipSound) Clack(); break;
                        case "fingir": if (test) { Games.Pretend = (IntPtr)(long)q.A; Tick(); } break;
                        case "sair": ui.Post(delegate { Exit(true); }, null); break;
                    }
                }
                catch (Exception e) { Log.Write("pedido " + q.C, e); error = e.Message; }
                r = State();
            }, null); return r;
        }
        /// <summary>A pessoa mudou a lista: o programa de agora ainda conta como jogo?</summary>
        void Recheck() { if (game != null && Games.Judge(game.Exe, S) == 0) { if (R != null) R.NoMatch(); game = null; graceEnd = DateTime.MinValue; } Tick(); }
        void Adjust(Settings n)
        {
            string a = Sign(S); if (n.Plays != S.Plays) Ask_(n.Plays); n.MyGames = S.MyGames; n.NotGames = S.NotGames; n.Replay = S.Replay; n.DirQue = S.DirQue; if (n.SysAudio == S.SysAudio) n.DirSom = S.DirSom; else n.DirSom = n.SysAudio; /* quem mexe no microfone dos Ajustes quer isso valendo em tudo */ n.DirVoz = n.Mic == S.Mic ? S.DirVoz : null; S = n; S.Save(); if (!paused) Keys_(); if (R != null) R.Tune(S.ReplayMin, S.SysGain, S.MicGain, S.SplitSound, S.MatchLimit); if (Sign(S) != a && R != null && R.ManualFrom < 0 && !saving) Drop(); Sync();
        }
        /// <summary>Só o que obriga a recomeçar a gravação.</summary>
        static string Sign(Settings s) { return string.Join("|", s.RecFps, s.RecHeight, s.RecQuality, s.RecH264, s.SysId, s.Cursor, s.SysAudio, s.OtherSound, s.Mic, s.MicId, s.MicClean, s.Adapter, s.Output, s.Matches); }
        RecState State()
        {
            Recorder r = R; RecState s = new RecState { On = S.Replay, Saving = saving, Error = error, Game = game != null ? game.Name : "", Exe = game != null ? game.Exe : "", Last = last, Serial = serial, KeyError = keyError, Max = S.ReplayMin * 60, Seen = seen, Near = near, Making = makingGame, Que = wantLong && alvo != null ? alvo.Nome : "", Wait = game != null && line.Count > 0 ? "1" : "" };
            if (r != null) { s.Frozen = r.Frozen; s.Running = r.Running || r.Frozen; s.Long = r.ManualFrom >= 0; s.LongFor = s.Long ? r.Now - r.ManualFrom : 0; s.Hidden = r.Hidden; s.Dir = r.Dir; s.Encoder = r.EncoderName ?? ""; s.Have = r.Available; s.Now = r.Now; s.Sys = r.SysLevel; s.Mic = r.MicLevel; s.Frames = r.FrameTimes; double old = s.Now - s.Have; s.Marks = r.Marks.Where(x => x >= old).ToArray(); s.W = r.W; s.H = r.H; s.Match = r.MatchFor; } else s.Long = false; return s;
        }

        // ---------------- teclas, bandeja e fim ----------------
        void Free_() { Native.UnregisterHotKey(Handle, 1); Native.UnregisterHotKey(Handle, 2); Native.UnregisterHotKey(Handle, 3); Native.UnregisterHotKey(Handle, 4); }
        void Keys_() { Free_(); if (test) return; keyError = ""; if (!Teclas.Register(Handle, 1, S.HotSave)) keyError = S.HotSave; if (!Teclas.Register(Handle, 2, S.HotRec)) keyError = S.HotRec; if (!Teclas.Register(Handle, 3, S.HotMark)) keyError = S.HotMark; if (!Teclas.Register(Handle, 4, S.HotCut)) Log.Write("a tecla de separar as partidas já é de outro programa: " + S.HotCut); }
        protected override void WndProc(ref Message m) { if (m.Msg == 0x0312) { if ((int)m.WParam == 1) Clip(0, 0); else if ((int)m.WParam == 2) Atalho(); else if ((int)m.WParam == 3) Moment(); else if ((int)m.WParam == 4) Outra(); } else if (m.Msg == 0x16 && m.WParam != IntPtr.Zero) { Recorder r = R; R = null; if (r != null) { r.Pressa = true; r.Dispose(); } } base.WndProc(ref m); }
        void Tray()
        {
            tray = new NotifyIcon { Text = "Klipa Recorder" }; using (Stream i = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("klipa.ico")) Sinais(i); tray.Visible = true; tray.MouseClick += (o, e) => { if (e.Button == MouseButtons.Left) Canto(); }; tray.MouseMove += delegate { if (game == null) Telinha(""); }; /* o ponteiro chegou perto: a telinha já fica pronta */ tray.MouseDoubleClick += (o, e) => { if (e.Button == MouseButtons.Left) Window_(); };
            ContextMenuStrip m = new ContextMenuStrip(); m.Items.Add("Abrir o Recorder", null, delegate { Window_(); }); m.Items.Add("Salvar os últimos minutos", null, delegate { Clip(0, 0); }); ToolStripItem lo = m.Items.Add("Gravar direto", null, delegate { Pede(); }), on = m.Items.Add("Ligar a Live Screen", null, delegate { S.Replay = !S.Replay; S.Save(); if (!S.Replay) graceEnd = DateTime.MinValue; Tick(); }); m.Items.Add(new ToolStripSeparator()); m.Items.Add("Fechar de vez", null, delegate { Exit(); }); m.Opening += delegate { on.Text = S.Replay ? "Desligar a Live Screen" : "Ligar a Live Screen"; lo.Text = wantLong ? "Parar de gravar" : "Gravar direto"; }; tray.ContextMenuStrip = m;
        }
        DateTime cantoEnd; [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int pid);
        /// <summary>O painel ao lado do relógio. Se ele acabou de fechar por causa deste mesmo clique, a pessoa queria fechar.</summary>
        void Canto() { if ((DateTime.UtcNow - cantoEnd).TotalMilliseconds < 500) return; Telinha("canto"); }
        /// <summary>O menu do ícone: um clique sempre pergunta o que gravar.</summary>
        void Pede() { if (wantLong || saving) ToggleLong(); else Telinha("direto"); }
        /// <summary>A tecla nunca pergunta: grava o que está na frente. O jogo, o programa ou, se não houver um dos dois, a tela onde a pessoa está.</summary>
        void Atalho()
        {
            IntPtr h = Games.GetForegroundWindow(); int pid = Games.Owner(h); if (wantLong || saving) { ToggleLong(); return; } if (game != null && (h == IntPtr.Zero || pid == game.Pid)) { Direto("janela|" + game.Exe, 0, S.DirSom, S.Voz); return; }
            if (h != IntPtr.Zero && Games.Ours(Games.Bare(Games.PathOf(pid))) && Games.TitleOf(h) == "Gravar direto") { Telinha("direto"); return; } // com a pergunta aberta, a tecla confirma
            Alvo a = new Alvo { Som = S.DirSom, Voz = S.Voz }; Vista v = WindowGrab.Works ? Games.Janelas().FirstOrDefault(x => x.Wnd == h) : null; if (v != null) { a.Wnd = h; a.Pid = pid; a.Nome = Games.NameOf(v.Exe, IntPtr.Zero); } else a.Mon = Native.MonitorFromWindow(h, 1); Mira(a);
        }
        /// <summary>Um programa à parte cuida das telas pequenas, e fica pronto por uns minutos para abrir na hora. Com um jogo aberto ele sai da memória.</summary>
        void Telinha(string what)
        {
            try { AllowSetForegroundWindow(-1); bool none; using (Mutex m = new Mutex(false, Wire.Id + ".canto", out none)) { } if (what != "") Wire.Aviso(what).Set(); if (!none || (DateTime.UtcNow - born).TotalSeconds < 5) return; born = DateTime.UtcNow; Wire.Aviso("sai").Reset(); Process.Start(new ProcessStartInfo(System.Reflection.Assembly.GetExecutingAssembly().Location, "--canto" + RecApp.Dados) { UseShellExecute = false }).Dispose(); } catch (Exception e) { Log.Write("abrir a telinha", e); }
        }
        DateTime born; void Solta_() { if (tray != null) Wire.Aviso("sai").Set(); }

        // ---------------- a bolinha no relógio ----------------
        System.Drawing.Icon[] sinais; [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);
        /// <summary>O K sozinho, com a bolinha verde do jogo, e a vermelha da gravação direta, cheia e vazada, que se alternam como a luz de uma câmera.</summary>
        void Sinais(Stream s) { System.Drawing.Icon k = new System.Drawing.Icon(s, SystemInformation.SmallIconSize); sinais = new[] { k, Bola(k, "#2EE06F", false), Bola(k, "#FF3B30", false), Bola(k, "#FF3B30", true) }; tray.Icon = k; }
        internal static System.Drawing.Icon Bola(System.Drawing.Icon k, string color, bool ring)
        {
            using (System.Drawing.Bitmap b = new System.Drawing.Bitmap(k.Width, k.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
            {
                using (System.Drawing.Graphics g = System.Drawing.Graphics.FromImage(b)) using (System.Drawing.SolidBrush ink = new System.Drawing.SolidBrush(System.Drawing.ColorTranslator.FromHtml(color))) using (System.Drawing.SolidBrush gone = new System.Drawing.SolidBrush(System.Drawing.Color.Transparent))
                {
                    g.DrawIcon(k, new System.Drawing.Rectangle(0, 0, b.Width, b.Height)); g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias; g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality; float n = b.Width, d = n * .5f, e = n * .09f, x = n - d; Action<System.Drawing.Brush, float> put = (q, o) => g.FillEllipse(q, x + o, x + o, d - 2 * o, d - 2 * o);
                    g.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy; put(gone, -e); g.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceOver; put(ink, 0); if (ring) { g.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy; put(gone, d * .27f); }
                }
                return System.Drawing.Icon.FromHandle(b.GetHicon());
            }
        }
        int pisca; void Sinal_() { if (sinais == null || tray == null) return; int n = wantLong && R != null && R.Running ? 2 + (pisca++ & 1) : game != null && R != null && R.Running && !R.Frozen ? 1 : 0; if (tray.Icon != sinais[n]) tray.Icon = sinais[n]; }
        static void Window_() { try { Process.Start(System.Reflection.Assembly.GetExecutingAssembly().Location); } catch (Exception e) { Log.Write("abrir a janela", e); } }
        bool leaving;
        /// <param name="now">o instalador não espera: a partida que falta montar fica para a próxima vez</param>
        void Exit(bool now = false)
        {
            if (quit) return; if (saving || making != "" && !now) { leaving = true; if (tray != null) tray.Visible = false; return; } /* o clipe termina de salvar antes de fechar */ quit = true; if (plays != null) plays.Dispose(); Process k = child; if (k != null) try { k.Kill(); k.WaitForExit(3000); } catch (Exception e) { Log.Write("parar de montar", e); } tick.Stop(); wake.Stop(); if (ear != IntPtr.Zero) UnhookWinEvent(ear); Free_(); if (tray != null) { tray.Visible = false; tray.Dispose(); } Recorder r = R; R = null; if (r != null) { r.Pressa = true; if (r.ManualFrom >= 0) try { r.Folder = Where(); r.StopManual(); } catch (Exception e) { Log.Write("salvar ao sair", e); } r.Dispose(); } if (bubble != null) bubble.Dispose(); /* o cantinho é outro processo: sem este aviso ele ficaria escondido por minutos, segurando o arquivo do programa */ Wire.Aviso("sai").Set(); Application.Exit();
        }
    }
}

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
        public bool On, Running, Frozen, Long, Saving, Hidden; public string Error = "", Game = "", Exe = "", Dir = "", Last = "", Encoder = "", KeyError = ""; public double Have, Max, Now, LongFor; public float Sys, Mic; public double[] Frames = new double[0]; public int Serial, W, H; public string Seen = "", Near = "";
    }
    public sealed class RecAsk { public string C = "estado", T = ""; public double A, B; }

    /// <summary>Canal entre a janela e o motor. Só a própria conta do Windows consegue usar.</summary>
    public static class Wire
    {
        static string Name { get { uint h = 2166136261; foreach (char c in Log.Dir.ToLowerInvariant()) h = (h ^ c) * 16777619; return "Klipa.Recorder." + Process.GetCurrentProcess().SessionId + "." + h.ToString("x"); } }
        public static string Id { get { return Name; } }
        static JavaScriptSerializer J { get { return new JavaScriptSerializer { MaxJsonLength = 8000000 }; } }
        public static RecState Ask(RecAsk q, int ms)
        {
            using (NamedPipeClientStream p = new NamedPipeClientStream(".", Name, PipeDirection.InOut, PipeOptions.None, TokenImpersonationLevel.Identification)) { p.Connect(ms); IdentityReference own = p.GetAccessControl().GetOwner(typeof(SecurityIdentifier)); if (!own.Equals(WindowsIdentity.GetCurrent().User) && !own.Equals(new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null))) throw new IOException("O canal é de outra conta."); StreamWriter w = new StreamWriter(p, new UTF8Encoding(false)); w.WriteLine(J.Serialize(q)); w.Flush(); return J.Deserialize<RecState>(new StreamReader(p, Encoding.UTF8).ReadLine()); }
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
                if (!first) return 0; AppDomain.CurrentDomain.UnhandledException += (o, e) => Log.Write("erro fatal no motor: " + e.ExceptionObject); Application.ThreadException += (o, e) => Log.Write("motor", e.Exception); Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException); Application.EnableVisualStyles(); new Agent(test); Application.Run(); return 0;
            }
        }
        Agent(bool t)
        {
            test = t; CreateHandle(new CreateParams { Caption = "Klipa Recorder motor", Parent = IntPtr.Zero }); SynchronizationContext.SetSynchronizationContext(ui = new WindowsFormsSynchronizationContext()); S = LoadSettings(); MF.Startup(); Keys_(); if (!test) Tray();
            ThreadPool.QueueUserWorkItem(delegate { Recorder.CleanOld(Path.Combine(Log.Dir, "Gravando")); }); Wire.Serve(Answer, () => quit); tick.Tick += delegate { try { Tick(); } catch (Exception e) { Log.Write("vigia", e); } }; tick.Start(); Listen(); Tick();
        }
        /// <summary>Na primeira vez aproveita o que a pessoa já tinha escolhido no Klipa.</summary>
        public static Settings LoadSettings()
        {
            Settings.FileName = "gravador.json"; if (File.Exists(Path.Combine(Log.Dir, Settings.FileName))) return Settings.Load(); Settings.FileName = "ajustes.json"; Settings s = Settings.Load(); Settings.FileName = "gravador.json"; s.Recent.Clear(); s.Keys.Clear(); s.Save(); return s;
        }

        // ---------------- vigia ----------------
        void Tick()
        {
            DateTime now = DateTime.UtcNow; bool soon = false; IntPtr fg = Games.GetForegroundWindow(); int pid = Games.Owner(fg); Game g = Games.Front(S);
            // tela cheia de um programa desconhecido: precisa ficar firme por 2 s e nunca toma o lugar de um jogo certo que continua aberto
            if (g == null || g.Sure) firm = 0; else if (game == null || game.Pid != g.Pid) { if (game != null && game.Sure && Games.Alive(game)) g = null; else { if (firm != g.Pid) { firm = g.Pid; firmAt = now; } if ((now - firmAt).TotalSeconds < 1.8) { g = null; soon = true; } } }
            if (g != null) { seenAt = now; if (game == null || game.Pid != g.Pid) Enter(g); else { game.Wnd = g.Wnd; game.Monitor = g.Monitor; game.Sure |= g.Sure; } } else if (game != null && Over(now, pid)) Leave(now);
            if (game == null) { string p = Games.PathOf(pid); if (p != "" && Path.IsPathRooted(p) && Games.Plain(p)) seen = p; Game o = S.Replay ? Games.Behind(S) : null; near = o == null ? "" : o.Name; } else near = "";
            if (R != null) R.Hidden = S.HideOutside && S.OnlyGames && game != null && !wantLong && pid != game.Pid && Native.MonitorFromWindow(fg, 2) == game.Monitor;
            Sync(); if (!S.Replay && !wantLong && !saving && R == null && (now - polled).TotalSeconds > 6 && (bubble == null || !bubble.Up)) Exit();
            if (tray != null) { string t = "Klipa Recorder: " + (R != null && R.Running ? (game != null ? "gravando " + game.Name : "gravando") : S.Replay ? "esperando um jogo" : "Live Screen desligada"); if (t.Length > 63) t = t.Substring(0, 63); if (tray.Text != t) tray.Text = t; }
            int pace = game != null || R != null || wantLong || soon || now < graceEnd ? 1000 : 4000; if (tick.Interval != pace) tick.Interval = pace; // sem jogo, quem avisa é o Windows; o relógio só confere de vez em quando
        }
        int firm; DateTime firmAt, seenAt, goneAt = DateTime.MaxValue; string near = "";
        /// <summary>O jogo acabou? Janela que some por uns segundos ainda é o mesmo jogo trocando de modo de vídeo.</summary>
        bool Over(DateTime now, int pid)
        {
            if (!Games.Alive(game)) { if (Games.PathOf(game.Pid) != game.Exe) return true; if (goneAt == DateTime.MaxValue) goneAt = now; return (now - goneAt).TotalSeconds > 12; } goneAt = DateTime.MaxValue;
            return !game.Sure && (now - seenAt).TotalSeconds > (pid == game.Pid ? 12 : Grace);
        }
        void Leave(DateTime now) { lastGame = game.Name; game = null; goneAt = DateTime.MaxValue; graceEnd = now.AddSeconds(Grace); }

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
            if (R != null && R.Error != null) { error = R.Error; Drop(); wantLong = false; retryAt = now.AddSeconds(5); return; }
            if (!want) { if (R != null && !saving) Drop(); return; }
            if (R != null && !wantLong && S.OnlyGames && game == null) { if (R.ManualFrom < 0 && !saving) R.Freeze(); return; } if (R != null && R.Frozen) { if (saving) return; Drop(); }
            IntPtr mon = game != null ? game.Monitor : IntPtr.Zero; if (R != null && mon != IntPtr.Zero && rMon != IntPtr.Zero && mon != rMon && !wantLong && !saving) Drop();
            if (R == null && now >= retryAt) { RecordOptions o = S.Record(); o.Frames = true; o.Monitor = rMon = mon; o.Buffer = Path.Combine(Log.Dir, "Gravando"); try { R = new Recorder(o); error = ""; } catch (Exception e) { Log.Write("começar a gravar", e); error = e.Message; retryAt = now.AddSeconds(10); } }
            if (R != null && R.Running) { error = ""; if (wantLong && R.ManualFrom < 0) { R.ManualFrom = R.Now; Say(new Sticker.Card { Title = "Gravando", Dot = true, Keys = Teclas.Pretty(S.HotRec), Sub = "encerra" }, 3000); } }
        }
        void Drop() { Recorder r = R; R = null; if (r != null) ThreadPool.QueueUserWorkItem(delegate { r.Dispose(); r = null; GC.Collect(); }); }

        // ---------------- salvar ----------------
        string Where() { return Path.Combine(S.ClipFolder, Games.Folder(game != null ? game.Name : DateTime.UtcNow < graceEnd ? lastGame : "Tela")); }
        void Clip(double from, double to)
        {
            Recorder r = R; if (r == null || !r.Running && !r.Frozen) { Say(new Sticker.Card { Title = "Nada para salvar ainda", Sub = S.Replay ? "Começa quando um jogo abrir" : "A Live Screen está desligada" }, 3200); return; } if (saving) return; double sec = to > from ? to - from : Math.Min(r.Available, S.ReplayMin * 60); r.Folder = Where();
            Work(delegate { return to > from ? r.SaveRange(from, to) : r.SaveLast(S.ReplayMin * 60); }, "Clipe salvo", Teclas.Span(sec) + Of());
        }
        void ToggleLong()
        {
            Recorder r = R; if (saving) return; if (wantLong && r != null && r.ManualFrom >= 0) { double len = r.Now - r.ManualFrom; r.Folder = Where(); wantLong = false; /* antes de salvar, senão o vigia recomeça a gravação no meio */ Work(r.StopManual, "Gravação salva", Teclas.Span(len) + Of()); return; }
            if (wantLong) { wantLong = false; Sync(); return; } wantLong = true; retryAt = DateTime.MinValue; Sync(); if (R != null) { int n = 0; System.Windows.Forms.Timer t = new System.Windows.Forms.Timer { Interval = 60 }; t.Tick += delegate { if (R == null || R.Running || R.Error != null || ++n > 100) { t.Dispose(); Sync(); if (R == null && error != "") Say(new Sticker.Card { Title = "Não deu para gravar", Sub = error }, 5000); } }; t.Start(); }
        }
        /// <summary>" de Minecraft", para o cartão dizer de onde veio.</summary>
        string Of() { string g = game != null ? game.Name : DateTime.UtcNow < graceEnd ? lastGame : ""; return g == "" ? "" : " de " + g; }
        /// <summary>O último quadro da fita, para o cartão mostrar o que foi salvo.</summary>
        string Peek() { Recorder r = R; if (r == null) return ""; double[] f = r.FrameTimes; return f.Length == 0 ? "" : Recorder.FrameFile(r.Dir, f[f.Length - 1]); }
        void Work(Func<string> job, string title, string detail)
        {
            saving = true; string pic = Peek(); ThreadPool.QueueUserWorkItem(delegate
            {
                string f = null, err = null; try { f = job(); if (f == null) err = "nada foi gravado"; } catch (Exception e) { Log.Write("salvar clipe", e); err = e.Message; } string all = S.ClipFolder; double most = S.ClipLimit;
                ui.Post(delegate { saving = false; if (err == null) { last = f; serial++; Say(new Sticker.Card { Title = title, Sub = detail, Pic = pic }, 3600); if (S.ClipSound && !test) Clack(); } else { error = err; Say(new Sticker.Card { Title = "Não deu para salvar", Sub = err }, 5000); } if (leaving) Exit(); else Sync(); }, null); if (err == null && most > 0) Clips.Trim(all, most);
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
                        case "direto": ToggleLong(); break;
                        case "ajustar": Adjust(new JavaScriptSerializer().Deserialize<Settings>(q.T)); break;
                        case "jogo": Games.Mark(S, q.T, 1); S.Save(); Tick(); break;
                        case "automatico": Games.Mark(S, q.T, -1); S.Save(); Recheck(); break;
                        case "naojogo": Games.Mark(S, q.T, 0); S.Save(); Recheck(); break;
                        case "soltar": paused = true; Free_(); break;
                        case "teclas": paused = false; Keys_(); break;
                        case "livre": keyError = Teclas.Register(Handle, 9, q.T) ? "" : q.T; Native.UnregisterHotKey(Handle, 9); break;
                        case "aviso": Say(new Sticker.Card { Title = "Clipe salvo", Sub = "O cartão aparece assim", Pic = Peek() }, 3600); if (S.ClipSound) Clack(); break;
                        case "fingir": if (test) { Games.Pretend = (IntPtr)(long)q.A; Tick(); } break;
                        case "sair": ui.Post(delegate { Exit(); }, null); break;
                    }
                }
                catch (Exception e) { Log.Write("pedido " + q.C, e); error = e.Message; }
                r = State();
            }, null); return r;
        }
        /// <summary>A pessoa mudou a lista: o programa de agora ainda conta como jogo?</summary>
        void Recheck() { if (game != null && Games.Judge(game.Exe, S) == 0) { game = null; graceEnd = DateTime.MinValue; } Tick(); }
        void Adjust(Settings n)
        {
            string a = Sign(S); n.MyGames = S.MyGames; n.NotGames = S.NotGames; n.Replay = S.Replay; S = n; S.Save(); if (!paused) Keys_(); if (R != null) R.Tune(S.ReplayMin, S.SysGain, S.MicGain, S.SplitSound); if (Sign(S) != a && R != null && R.ManualFrom < 0 && !saving) Drop(); Sync();
        }
        /// <summary>Só o que obriga a recomeçar a gravação.</summary>
        static string Sign(Settings s) { return string.Join("|", s.RecFps, s.RecHeight, s.RecQuality, s.RecH264, s.SysId, s.Cursor, s.SysAudio, s.Mic, s.MicId, s.Adapter, s.Output); }
        RecState State()
        {
            Recorder r = R; RecState s = new RecState { On = S.Replay, Saving = saving, Error = error, Game = game != null ? game.Name : "", Exe = game != null ? game.Exe : "", Last = last, Serial = serial, KeyError = keyError, Max = S.ReplayMin * 60, Seen = seen, Near = near };
            if (r != null) { s.Frozen = r.Frozen; s.Running = r.Running || r.Frozen; s.Long = r.ManualFrom >= 0; s.LongFor = s.Long ? r.Now - r.ManualFrom : 0; s.Hidden = r.Hidden; s.Dir = r.Dir; s.Encoder = r.EncoderName ?? ""; s.Have = r.Available; s.Now = r.Now; s.Sys = r.SysLevel; s.Mic = r.MicLevel; s.Frames = r.FrameTimes; s.W = r.W; s.H = r.H; } else s.Long = false; return s;
        }

        // ---------------- teclas, bandeja e fim ----------------
        void Free_() { Native.UnregisterHotKey(Handle, 1); Native.UnregisterHotKey(Handle, 2); }
        void Keys_() { Free_(); if (test) return; keyError = ""; if (!Teclas.Register(Handle, 1, S.HotSave)) keyError = S.HotSave; if (!Teclas.Register(Handle, 2, S.HotRec)) keyError = S.HotRec; }
        protected override void WndProc(ref Message m) { if (m.Msg == 0x0312) { if ((int)m.WParam == 1) Clip(0, 0); else if ((int)m.WParam == 2) ToggleLong(); } else if (m.Msg == 0x16 && m.WParam != IntPtr.Zero) { Recorder r = R; R = null; if (r != null) r.Dispose(); } base.WndProc(ref m); }
        void Tray()
        {
            tray = new NotifyIcon { Text = "Klipa Recorder" }; using (Stream i = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("klipa.ico")) tray.Icon = new System.Drawing.Icon(i, SystemInformation.SmallIconSize); tray.Visible = true; tray.MouseClick += (o, e) => { if (e.Button == MouseButtons.Left) Window_(); };
            ContextMenuStrip m = new ContextMenuStrip(); m.Items.Add("Abrir o Recorder", null, delegate { Window_(); }); m.Items.Add("Salvar os últimos minutos", null, delegate { Clip(0, 0); }); ToolStripItem lo = m.Items.Add("Gravar direto", null, delegate { ToggleLong(); }), on = m.Items.Add("Ligar a Live Screen", null, delegate { S.Replay = !S.Replay; S.Save(); if (!S.Replay) graceEnd = DateTime.MinValue; Tick(); }); m.Items.Add(new ToolStripSeparator()); m.Items.Add("Fechar de vez", null, delegate { Exit(); }); m.Opening += delegate { on.Text = S.Replay ? "Desligar a Live Screen" : "Ligar a Live Screen"; lo.Text = wantLong ? "Parar de gravar" : "Gravar direto"; }; tray.ContextMenuStrip = m;
        }
        static void Window_() { try { Process.Start(System.Reflection.Assembly.GetExecutingAssembly().Location); } catch (Exception e) { Log.Write("abrir a janela", e); } }
        bool leaving;
        void Exit()
        {
            if (quit) return; if (saving) { leaving = true; return; } /* o clipe termina de salvar antes de fechar */ quit = true; tick.Stop(); wake.Stop(); if (ear != IntPtr.Zero) UnhookWinEvent(ear); Free_(); if (tray != null) { tray.Visible = false; tray.Dispose(); } Recorder r = R; R = null; if (r != null) { if (r.ManualFrom >= 0) try { r.Folder = Where(); r.StopManual(); } catch (Exception e) { Log.Write("salvar ao sair", e); } r.Dispose(); } if (bubble != null) bubble.Dispose(); Application.Exit();
        }
    }
}

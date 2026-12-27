// Marcador automático de jogadas. Nunca entra no jogo: ouve o que ele mesmo conta, pelos caminhos oficiais, ou olha a imagem que já está sendo gravada.
// CS2: Game State Integration, da Valve. O jogo manda o placar da pessoa para um endereço desta máquina. League of Legends: Live Client Data, da Riot, que responde nesta máquina durante a partida. Dota 2: igual ao CS2. Rocket League: Stats API, da Psyonix, que o jogo abre nesta máquina quando se pede no ajuste dele. VALORANT: não conta nada, então vale o desenho do abate (Olho).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

namespace Klipa
{
    /// <summary>Junta abates próximos numa jogada só e decide se ela merece marca.</summary>
    public sealed class Contador
    {
        public const double Junto = 10; readonly List<double> kills = new List<double>(); bool big; int least = 1;
        /// <param name="min">quantos abates seguidos fazem uma jogada</param><param name="sure">vale mesmo que os outros abates tenham sido bem antes</param>
        public void Abate(double t, int n, int min, bool sure) { for (int i = 0; i < n; i++) kills.Add(t); least = min; big |= sure; }
        /// <summary>A jogada só acaba quando passa um tempo sem abate. Devolve o instante do último, ou -1.</summary>
        public double Fecha(double now) { if (kills.Count == 0 || now - kills[kills.Count - 1] < Junto) return -1; double t = kills[kills.Count - 1]; bool ok = big || kills.Count >= least; kills.Clear(); big = false; return ok ? t : -1; }
    }

    public sealed class Jogadas : IDisposable
    {
        public const string CS2 = "Counter-Strike 2", LoL = "League of Legends", Val = "VALORANT", Dota = "Dota 2", Rocket = "Rocket League";
        /// <summary>Os que precisam de um pedido na pasta deles, lido só quando o jogo abre.</summary>
        public static readonly string[] Pedem = { CS2, Dota, Rocket }; const string Nome = "gamestate_integration_klipa.cfg";
        /// <summary>Só os testes trocam.</summary>
        public static int Porta = 40817; public static string UrlLoL = "https://127.0.0.1:2999/liveclientdata/";
        public static bool Sabe(string game) { return game == CS2 || game == LoL || game == Val || game == Dota || game == Rocket; }

        readonly Action<double> made; readonly Contador count = new Contador(); readonly Stopwatch clock = Stopwatch.StartNew(); volatile bool stop; TcpListener ear; readonly string token, jogo; int kills = -1; string who = ""; readonly JavaScriptSerializer js = new JavaScriptSerializer { MaxJsonLength = 1 << 20 }; double Now { get { return clock.Elapsed.TotalSeconds; } }
        /// <param name="game">um dos que Sabe conhece</param><param name="cfg">pasta de ajustes do CS2, onde está a senha</param><param name="jogada">recebe há quantos segundos foi o último abate da jogada; vem de outra linha de execução</param>
        public Jogadas(string game, string cfg, Action<double> jogada)
        {
            made = jogada; jogo = game; if (game == CS2 || game == Dota) { token = Senha(cfg); if (token == "") return; ear = new TcpListener(IPAddress.Loopback, Porta); try { ear.Start(4); } catch (SocketException e) { Log.Write("ouvir o CS2", e); ear = null; return; } Fio(Ouvir); Fio(delegate { while (!stop) { Thread.Sleep(500); Fecha(); } }); } else if (game == LoL) Fio(Perguntar); else if (game == Rocket) { int p = PortaDe(cfg); if (p > 0) Fio(() => Escutar(p)); } else if (game == Val) Fio(delegate { while (!stop) { Thread.Sleep(500); Fecha(); } });
        }
        static void Fio(Action a) { new Thread(delegate () { a(); }) { IsBackground = true, Priority = ThreadPriority.BelowNormal }.Start(); }
        public void Dispose() { stop = true; TcpListener l = ear; ear = null; if (l != null) l.Stop(); }
        void Fecha() { double t, now = Now; lock (count) t = count.Fecha(now); if (t >= 0 && !stop) made(now - t); }

        // ---- VALORANT ----
        readonly Aparece ring = new Aparece();
        /// <summary>Recebe do Recorder o pedaço da tela onde o abate aparece.</summary>
        public void Olhar(byte[] b, int w, int h, double k, double t) { if (!stop) Notou(t, Olho.Nota(b, w, h, k)); }
        internal void Notou(double t, double nota) { double at; lock (count) { at = ring.Ve(t, nota); if (at >= 0) count.Abate(Now - (t - at), 1, 1, false); } }

        // ---- CS2 ----
        void Ouvir()
        {
            TcpListener l = ear; while (!stop) try { using (TcpClient c = l.AcceptTcpClient()) { c.ReceiveTimeout = c.SendTimeout = 1500; using (NetworkStream s = c.GetStream()) { string body = Corpo(s); byte[] r = Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Length: 0\r\nConnection: close\r\n\r\n"); s.Write(r, 0, r.Length); if (body != null) Placar(body); } } } catch (SocketException) { if (!stop) Thread.Sleep(200); } catch (ObjectDisposedException) { } catch (InvalidOperationException) { } catch (IOException) { } catch (Exception e) { Log.Write("placar do CS2", e); Thread.Sleep(1000); }
        }
        static string Corpo(Stream s)
        {
            byte[] b = new byte[1 << 18]; int n = 0, top = -1, len = -1; Stopwatch w = Stopwatch.StartNew(); while (n < b.Length && w.ElapsedMilliseconds < 3000)
            {
                int k = s.Read(b, n, b.Length - n); if (k <= 0) return null; n += k; if (top < 0) { string h = Encoding.ASCII.GetString(b, 0, n); int i = h.IndexOf("\r\n\r\n", StringComparison.Ordinal); if (i < 0) { if (n > 8192) return null; continue; } top = i + 4; Match m = Regex.Match(h.Substring(0, i), @"^content-length:\s*([0-9]{1,6})\s*$", RegexOptions.IgnoreCase | RegexOptions.Multiline); if (!h.StartsWith("POST ") || !m.Success) return null; len = int.Parse(m.Groups[1].Value); if (top + len > b.Length) return null; }
                if (n >= top + len) return Encoding.UTF8.GetString(b, top, len);
            }
            return null;
        }
        static object At(object o, params string[] path) { foreach (string p in path) { IDictionary<string, object> d = o as IDictionary<string, object>; if (d == null || !d.TryGetValue(p, out o)) return null; } return o; }
        static string Str(object o) { return o as string ?? ""; } static int Int(object o) { return o is int ? (int)o : -1; }
        internal void Placar(string json)
        {
            object o; try { o = js.DeserializeObject(json); } catch (ArgumentException) { return; } catch (InvalidOperationException) { return; } if (Str(At(o, "auth", "token")) != token) return; if (jogo == Dota) { DePartida(Str(At(o, "map", "matchid")), Str(At(o, "player", "activity")) == "playing" ? Int(At(o, "player", "kills")) : -1); return; } string me = Str(At(o, "provider", "steamid")); if (me == "" || Str(At(o, "player", "steamid")) != me) return; // depois de morrer, o jogo conta de quem a pessoa está assistindo
            int k = Int(At(o, "player", "match_stats", "kills")), round = Int(At(o, "player", "state", "round_kills")); if (k < 0) return; string map = Str(At(o, "map", "name")) + "|" + Str(At(o, "map", "mode")); bool warm = Str(At(o, "map", "phase")) == "warmup";
            lock (count) { if (map != who || k < kills || kills < 0 || warm) { who = map; kills = k; return; } int more = k - kills; kills = k; if (more > 0) { bool dm = map.EndsWith("deathmatch"); count.Abate(Now, Math.Min(more, 5), dm ? 3 : 2, !dm && round >= 4); } }
        }

        /// <summary>Um placar que só cresce: cada ponto a mais vale. Outra partida, ou o placar voltando, recomeça a conta.</summary>
        void DePartida(string match, int k) { if (k < 0) return; lock (count) { if (match != who || k < kills || kills < 0) { who = match; kills = k; return; } int more = k - kills; kills = k; if (more > 0) count.Abate(Now, Math.Min(more, 5), 1, false); } }

        // ---- Rocket League ----
        void Escutar(int port)
        {
            while (!stop)
            {
                try { using (TcpClient c = new TcpClient()) { c.Connect(IPAddress.Loopback, port); using (NetworkStream s = c.GetStream()) { s.ReadTimeout = 500; Pedacos p = new Pedacos(); byte[] b = new byte[1 << 16]; while (!stop) { int n; try { n = s.Read(b, 0, b.Length); } catch (IOException e) { SocketException x = e.InnerException as SocketException; if (x == null || x.SocketErrorCode != SocketError.TimedOut) break; Fecha(); continue; } if (n <= 0) break; foreach (string j in p.Mais(b, n)) Gol(j); Fecha(); } } } }
                catch (SocketException) { /* o jogo ainda não abriu a porta */ } catch (IOException) { } catch (ObjectDisposedException) { } catch (Exception e) { Log.Write("placar do Rocket League", e); }
                Fecha(); for (int i = 0; i < 6 && !stop; i++) Thread.Sleep(500);
            }
        }
        /// <summary>O jogo manda um JSON atrás do outro, sem nada entre eles. Aqui eles se separam pelas chaves.</summary>
        public sealed class Pedacos
        {
            readonly List<byte> l = new List<byte>(); int deep; bool text, skip; public IEnumerable<string> Mais(byte[] b, int n)
            {
                List<string> r = new List<string>(); for (int i = 0; i < n; i++) { byte c = b[i]; if (deep == 0 && c != '{') continue; l.Add(c); if (text) { if (skip) skip = false; else if (c == '\\') skip = true; else if (c == '"') text = false; } else if (c == '"') text = true; else if (c == '{') deep++; else if (c == '}' && --deep == 0) { r.Add(Encoding.UTF8.GetString(l.ToArray())); l.Clear(); } if (l.Count > 1 << 19) { l.Clear(); deep = 0; text = skip = false; } } return r;
            }
        }
        internal void Gol(string json)
        {
            object o; try { o = js.DeserializeObject(json); if (Str(At(o, "Event")) != "UpdateState") return; o = At(o, "Data"); if (o is string) o = js.DeserializeObject((string)o); } catch (ArgumentException) { return; } catch (InvalidOperationException) { return; }
            string me = Str(At(o, "Game", "Target", "Name")); if (me == "" || true.Equals(At(o, "Game", "bReplay"))) return; int team = Int(At(o, "Game", "Target", "TeamNum")), goals = -1; object[] l = At(o, "Players") as object[]; if (l == null) return;
            foreach (object p in l) { int t = Int(At(p, "TeamNum")); if (t != team && At(p, "Boost") != null) return; /* só quem assiste vê o turbo do outro time */ if (t == team && Str(At(p, "Name")) == me) goals = Int(At(p, "Goals")); } DePartida(Str(At(o, "MatchGuid")) + "|" + me, goals);
        }

        // ---- League of Legends ----
        string Pega(string what) { HttpWebRequest q = (HttpWebRequest)WebRequest.Create(UrlLoL + what); q.Proxy = null; q.Timeout = q.ReadWriteTimeout = 1500; q.AllowAutoRedirect = false; q.ServerCertificateValidationCallback = (a, b, c, d) => q.RequestUri.IsLoopback; /* o jogo usa um certificado próprio, e a conversa não sai desta máquina */ using (WebResponse r = q.GetResponse()) using (StreamReader s = new StreamReader(r.GetResponseStream(), Encoding.UTF8)) return s.ReadToEnd(); }
        static string Sem(string n) { int i = n.IndexOf('#'); return i < 0 ? n : n.Substring(0, i); }
        void Perguntar()
        {
            string me = ""; int last = -1; while (!stop)
            {
                bool on = false; try
                {
                    if (me == "") me = Sem(Str(js.DeserializeObject(Pega("activeplayername")))); object[] l = At(js.DeserializeObject(Pega("eventdata")), "Events") as object[]; if (me != "" && l != null)
                    {
                        on = true; int top = -1, n = 0; foreach (object e in l) { int id = Int(At(e, "EventID")); top = Math.Max(top, id); if (last >= 0 && id > last && Str(At(e, "EventName")) == "ChampionKill" && Sem(Str(At(e, "KillerName"))) == me) n++; }
                        if (top < last) me = ""; /* outra partida */ last = top < 0 ? 0 : top; if (n > 0) lock (count) count.Abate(Now, n, 1, false);
                    }
                }
                catch (WebException) { me = ""; last = -1; /* a partida ainda não começou, ou acabou */ } catch (IOException) { } catch (Exception e) { Log.Write("placar do LoL", e); }
                Fecha(); for (int i = 0; i < (on ? 4 : 20) && !stop; i++) Thread.Sleep(500);
            }
        }

        // ---- o arquivo que pede ao CS2 para contar ----
        /// <summary>A pasta de ajustes a partir da pasta do jogo ou do programa dele.</summary>
        public static string Cfg(string path) { for (string d = path; !string.IsNullOrEmpty(d); d = Path.GetDirectoryName(d)) { string c = Path.Combine(d, @"game\csgo\cfg"); if (Directory.Exists(c)) return c; } return ""; }
        /// <summary>A pasta de ajustes de cada jogo que precisa de um pedido, a partir da pasta ou do programa dele. Vazio se não for ele.</summary>
        public static string Pasta(string game, string path)
        {
            if (game == CS2) return Cfg(path); string sub = game == Dota ? @"game\dota\cfg" : @"TAGame\Config"; for (string d = path; !string.IsNullOrEmpty(d); d = Path.GetDirectoryName(d)) { string c = Path.Combine(d, sub); if (Directory.Exists(c)) return game == Dota ? Path.Combine(c, "gamestate_integration") : c; } return "";
        }
        /// <summary>Põe ou tira o pedido de um jogo. Devolve se mudou algo.</summary>
        public static bool Pedir(string game, string cfg, bool on)
        {
            if (cfg == "") return false; if (game == Rocket) return Taxa(cfg, on); if (game == Dota && on) try { Directory.CreateDirectory(cfg); } catch (IOException) { return false; } catch (UnauthorizedAccessException) { return false; } return Pedir(cfg, on);
        }
        // O Rocket League já tem o arquivo; muda só quantas vezes por segundo ele conta. O valor de antes fica guardado aqui, para voltar.
        static readonly Regex taxa = new Regex(@"^(\s*PacketSendRate\s*=\s*)([0-9.]+)", RegexOptions.Multiline | RegexOptions.IgnoreCase); static string Ini(string cfg) { return new[] { "TAStatsAPI.ini", "DefaultStatsAPI.ini" }.Select(n => Path.Combine(cfg, n)).FirstOrDefault(File.Exists) ?? ""; }
        static int PortaDe(string cfg) { try { string f = cfg == "" ? "" : Ini(cfg); if (f == "") return 0; Match m = Regex.Match(File.ReadAllText(f), @"^\s*Port\s*=\s*([0-9]{1,5})", RegexOptions.Multiline | RegexOptions.IgnoreCase); return m.Success ? int.Parse(m.Groups[1].Value) : 49123; } catch (IOException) { return 0; } catch (UnauthorizedAccessException) { return 0; } }
        static bool Taxa(string cfg, bool on)
        {
            string note = Path.Combine(Log.Dir, "rocket.txt"); try
            {
                if (on) { string f = Ini(cfg); if (f == "") return false; Encoding e; string t = Le(f, out e); Match m = taxa.Match(t); double v; if (!m.Success || double.TryParse(m.Groups[2].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v) && v > 0) return false; File.WriteAllText(note, f + "\n" + m.Groups[2].Value); File.WriteAllText(f, taxa.Replace(t, "${1}2", 1), e); return true; }
                if (!File.Exists(note)) return false; string[] was = File.ReadAllText(note).Split('\n'); if (was.Length == 2 && File.Exists(was[0])) { Encoding e; string t = Le(was[0], out e); Match m = taxa.Match(t); if (m.Success && m.Groups[2].Value == "2") File.WriteAllText(was[0], taxa.Replace(t, "${1}" + was[1], 1), e); } File.Delete(note); return true;
            }
            catch (IOException e) { Log.Write("ajuste do Rocket League", e); return false; } catch (UnauthorizedAccessException e) { Log.Write("ajuste do Rocket League", e); return false; }
        }
        static string Le(string f, out Encoding e) { using (StreamReader r = new StreamReader(f, new UTF8Encoding(false), true)) { string t = r.ReadToEnd(); e = r.CurrentEncoding; if (e is UTF8Encoding) { byte[] b = File.ReadAllBytes(f); e = new UTF8Encoding(b.Length > 2 && b[0] == 0xEF && b[1] == 0xBB); } return t; } }
        static string Senha(string cfg) { try { Match m = Regex.Match(File.ReadAllText(Path.Combine(cfg, Nome)), "\"token\"\\s+\"([0-9a-f]{32})\""); return m.Success ? m.Groups[1].Value : ""; } catch (IOException) { return ""; } catch (UnauthorizedAccessException) { return ""; } catch (ArgumentException) { return ""; } }
        /// <summary>Põe ou tira o arquivo. O CS2 só lê ao abrir. Devolve se mudou algo.</summary>
        public static bool Pedir(string cfg, bool on)
        {
            if (cfg == "" || !Directory.Exists(cfg)) return false; string f = Path.Combine(cfg, Nome); try
            {
                if (!on) { if (!File.Exists(f)) return false; File.Delete(f); return true; } string t = Senha(cfg); if (t == "") { byte[] b = new byte[16]; using (RandomNumberGenerator r = RandomNumberGenerator.Create()) r.GetBytes(b); t = string.Concat(b.Select(x => x.ToString("x2"))); }
                string s = "\"Klipa Recorder\"\n{\n \"uri\" \"http://127.0.0.1:" + Porta + "\"\n \"timeout\" \"2.0\"\n \"buffer\" \"0.1\"\n \"throttle\" \"0.5\"\n \"heartbeat\" \"60.0\"\n \"auth\"\n {\n  \"token\" \"" + t + "\"\n }\n \"data\"\n {\n  \"provider\" \"1\"\n  \"map\" \"1\"\n  \"player_id\" \"1\"\n  \"player_state\" \"1\"\n  \"player_match_stats\" \"1\"\n }\n}\n"; if (File.Exists(f) && File.ReadAllText(f) == s) return false; File.WriteAllText(f, s, new UTF8Encoding(false)); return true;
            }
            catch (IOException e) { Log.Write("arquivo do CS2", e); return false; } catch (UnauthorizedAccessException e) { Log.Write("arquivo do CS2", e); return false; }
        }
    }
}

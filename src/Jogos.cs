// Descobre qual jogo está aberto olhando de fora: o nome do programa, a pasta onde ele mora e a janela dele.
// Nada é injetado nem lido de dentro do jogo, para não esbarrar em anti-cheat.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace Klipa
{
    /// <summary>Sure é falso quando a única pista é estar em foco e em tela cheia.</summary>
    public sealed class Game { public int Pid; public IntPtr Wnd, Monitor; public string Exe = "", Name = ""; public bool Sure; }
    public sealed class Vista { public IntPtr Wnd; public int Pid; public string Exe = "", Title = ""; public bool Min; }
    public sealed class OpenApp { public string Exe = "", Title = ""; }

    public static class Games
    {
        [DllImport("user32.dll", EntryPoint = "GetForegroundWindow")] static extern IntPtr Foreground();
        /// <summary>Janela que os testes fazem de conta que está na frente.</summary>
        public static IntPtr Pretend; public static IntPtr GetForegroundWindow() { return Pretend != IntPtr.Zero ? Pretend : Foreground(); }
        [DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr h, out int pid);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr p, IntPtr after, string cls, string title);
        delegate bool Each(IntPtr h, IntPtr l); [DllImport("user32.dll")] static extern bool EnumWindows(Each f, IntPtr l);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int size);
        [DllImport("shell32.dll")] static extern int SHQueryUserNotificationState(out int s);
        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(int access, bool inherit, int pid);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr p, int flags, StringBuilder s, ref int n);

        static readonly HashSet<string> never = Set(@"explorer applicationframehost searchhost searchapp startmenuexperiencehost shellexperiencehost textinputhost lockapp logonui dwm taskmgr systemsettings consent screenclippinghost snippingtool notepad mspaint calculatorapp mmc regedit cmd powershell pwsh conhost openconsole windowsterminal mstsc msrdc wmplayer video.ui microsoft.media.player photos microsoft.photos gamebar gamebarftserver xboxpcapp xboxapp gamingservices
chrome msedge msedgewebview2 firefox opera opera_gx brave vivaldi arc iexplore chromium librewolf waterfox tor thorium zen
riotclient riotclientelectron riotclientcrashhandler vanguardtray vgtray epicgameslauncherhelper battlenet battle.nethelper rockstarlauncher socialclubhelper minecraft.windowslauncher ubisoftconnectwebcore ubisoftgamelauncher galaxyclienthelper gogalaxy wargamingcenter wgc hoyoplay hyp robloxstudiobeta robloxstudiolauncherbeta bethesdanetlauncher amazongamesui parsecui steam steamwebhelper epicgameslauncher epicwebhelper riotclientservices riotclientux riotclientuxrender leagueclient leagueclientux leagueclientuxrender battle.net origin eadesktop ealauncher upc ubisoftconnect uplaywebcore galaxyclient amazongames itch playnite.desktopapp playnite.fullscreenapp heroic hydra minecraftlauncher curseforge modrinth multitheftautolauncher
discord discordptb discordcanary slack teams ms-teams zoom telegram whatsapp whatsapp.root skype signal guilded ts3client_win64 teamspeak
spotify vlc mpc-hc mpc-hc64 mpc-be64 potplayermini64 potplayer kmplayer mpv smplayer itunes applemusic netflix primevideo disneyplus stremio plex kodi jellyfinmediaplayer tidal deezer popcorn-time
vtube vseeface vroidstudio vnyan warudo animaze facerig 3tene voicemod blitz porofessor faceit faceitclient 3dmark cinebench heaven superposition furmark occt cheatengine-x86_64
obs64 obs32 streamlabs medal medalencoder overwolf outplayed xsplit.core action bandicam fraps nvcontainer nvidia.app nvidiaoverlay nvidiashare radeonsoftware amdrsserv lightshot greenshot sharex flameshot picpick gyazo gyazowin screenpresso snagit32 snagiteditor monosnap powertoys powertoys.screenruler powertoys.colorpickerui rainmeter wallpaper32 wallpaper64 livelywpf translucenttb soundpad msiafterburner rtss hwinfo64
powerpnt winword excel onenote outlook olk acrobat acrord32 foxitpdfreader sumatrapdf calibre ebook-viewer kindle notion obsidian evernote figma canva
code cursor devenv rider64 idea64 pycharm64 webstorm64 clion64 studio64 sublime_text notepad++ unity unityhub ue4editor unrealeditor godot blender maya 3dsmax cinema4d zbrush substance3dpainter photoshop illustrator indesign lightroom afterfx premiere adobeexpress resolve capcut vegas filmora coreldrw krita gimp gimp-2.10 inkscape paintdotnet clipstudiopaint aseprite fl64 fl ableton cubase reaper audacity
claude chatgpt vmware vmplayer virtualboxvm virtualbox parsecd parsec anydesk teamviewer rustdesk moonlight sunshine");
        // peças que moram na pasta do jogo sem ser o jogo
        static readonly string[] parts = { "launcher", "crash", "setup", "install", "unins", "redist", "updater", "patcher", "helper", "anticheat", "battleye", "beservice", "cleanup", "touchup", "activation", "webhelper", "cefprocess", "cefsubprocess", "reporter" };
        static readonly string[] homes = { "\\steamapps\\common\\", "\\epic games\\", "\\riot games\\", "\\xboxgames\\", "\\gog galaxy\\games\\", "\\gog games\\", "\\ubisoft game launcher\\games\\", "\\ea games\\", "\\origin games\\", "\\roblox\\versions\\", "\\battlestate games\\", "\\rockstar games\\", "\\fivem.app\\", "\\tibia\\packages\\", "\\level infinite\\", "\\hoyoplay\\games\\", "\\garena\\games\\" };
        // arquivos e pastas que só um jogo costuma ter ao lado do programa
        static readonly string[] clues = { "UnityPlayer.dll", "GameAssembly.dll", "steam_api64.dll", "steam_api.dll", "EOSSDK-Win64-Shipping.dll", "MicrosoftGame.config", "data.win", "gameinfo.txt", "bink2w64.dll", "binkw32.dll", "binkw64.dll", "fmod64.dll", "fmodex64.dll", "fmodex.dll", "love.dll", "RGSS301.dll", "RGSS300.dll", "www\\js\\rpg_core.js", "js\\rmmz_core.js" }, rooms = { "EasyAntiCheat", "BattlEye", "renpy" };
        // pastas que são só do lançador, mesmo quando moram ao lado dos jogos
        static readonly string[] fronts = { "\\riot client\\", "\\riotclient", "\\launcher\\", "\\battle.net\\", "\\epic games\\launcher\\", "\\ubisoft connect\\", "\\ea desktop\\", "\\rockstar games\\social club\\" };
        /// <summary>O nome é de um lançador, e não de um jogo?</summary>
        public static bool Lancador(string n) { string k = n.Replace(" ", ""); return never.Contains(k) || k.IndexOf("launcher", StringComparison.OrdinalIgnoreCase) >= 0 || k.StartsWith("RiotClient", StringComparison.OrdinalIgnoreCase); }
        static bool Porta(string exe)
        {
            string low = exe.ToLowerInvariant(); if (Lancador(Bare(exe)) || fronts.Any(low.Contains)) return true; if (!File.Exists(exe)) return false; try { FileVersionInfo f = FileVersionInfo.GetVersionInfo(exe); foreach (string s in new[] { f.ProductName, f.FileDescription }) if (!string.IsNullOrWhiteSpace(s) && Lancador(s)) return true; } catch (Exception) { }
            return !low.Contains("\\steamapps\\") && Web(exe) && !Engine(exe); // janela feita com navegador, fora da Steam, é loja ou lançador
        }
        static HashSet<string> Set(string s) { return new HashSet<string>(s.Split(new[] { ' ', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries), StringComparer.OrdinalIgnoreCase); }

        // ---------------- a janela ----------------
        static string ClassOf(IntPtr h) { StringBuilder s = new StringBuilder(128); GetClassName(h, s, 128); return s.ToString(); }
        public static string TitleOf(IntPtr h) { StringBuilder s = new StringBuilder(200); GetWindowText(h, s, 200); return s.ToString().Trim(); }
        /// <summary>De quem é a janela. Os programas da loja do Windows ficam dentro de uma moldura que é de outro processo.</summary>
        public static int Owner(IntPtr h) { int pid; GetWindowThreadProcessId(h, out pid); if (h != IntPtr.Zero && ClassOf(h) == "ApplicationFrameWindow") { IntPtr c = FindWindowEx(h, IntPtr.Zero, "Windows.UI.Core.CoreWindow", null); if (c != IntPtr.Zero) GetWindowThreadProcessId(c, out pid); } return pid; }
        public static string PathOf(int pid)
        {
            if (pid == 0) return ""; IntPtr h = OpenProcess(0x1000, false, pid); if (h != IntPtr.Zero) try { StringBuilder s = new StringBuilder(1024); int n = 1024; if (QueryFullProcessImageName(h, 0, s, ref n)) return s.ToString(); } finally { CloseHandle(h); }
            try { using (Process p = Process.GetProcessById(pid)) return p.ProcessName + ".exe"; } catch (Exception) { return ""; } // anti-cheat que esconde a pasta ainda deixa ver o nome
        }
        static bool Covers(IntPtr h, IntPtr mon) { RECT r; Native.MONITORINFO i = new Native.MONITORINFO(); i.cb = Marshal.SizeOf(i); if (!GetWindowRect(h, out r) || !Native.GetMonitorInfo(mon, ref i)) return false; return r.L <= i.rcMonitor.L && r.T <= i.rcMonitor.T && r.R >= i.rcMonitor.R && r.B >= i.rcMonitor.B; }
        static bool Big(IntPtr h) { RECT r; return GetWindowRect(h, out r) && r.R - r.L >= 640 && r.B - r.T >= 360; }
        static bool Shown(IntPtr h) { int c; return IsWindowVisible(h) && (Native.GetWindowLong(h, -20) & 0x80) == 0 && (DwmGetWindowAttribute(h, 14, out c, 4) != 0 || c == 0); }
        static void Windows(Func<IntPtr, bool> f) { EnumWindows((h, l) => f(h), IntPtr.Zero); }

        // ---------------- o programa ----------------
        static bool Same(string mark, string exe) { return mark.Equals(exe, StringComparison.OrdinalIgnoreCase) || mark.EndsWith("\\") && exe.StartsWith(mark, StringComparison.OrdinalIgnoreCase); }
        /// <summary>Uma marca vale para a outra: o mesmo programa, ou um dentro da pasta do outro.</summary>
        public static bool Touch(string a, string b) { return Same(a, b) || Same(b, a); }
        public static bool Marked(List<string> l, string exe) { return l.Any(m => Same(m, exe)); }
        /// <summary>A escolha da pessoa sobre um programa ou uma pasta: 1 é jogo, 0 não é, -1 volta ao automático.</summary>
        public static void Mark(Settings s, string p, int how) { s.MyGames.RemoveAll(m => Same(p, m)); s.NotGames.RemoveAll(m => Same(p, m) || how == 1 && Same(m, p)); if (how == 1) s.MyGames.Add(p); else if (how == 0) s.NotGames.Add(p); lock (cache) cache.Clear(); }
        public static string Bare(string exe) { return Path.GetFileNameWithoutExtension(exe); }
        /// <summary>Os programas do próprio Klipa, com o instalador e o removedor.</summary>
        public static bool Ours(string n) { return n.StartsWith("Klipa", StringComparison.OrdinalIgnoreCase) || n.StartsWith("Instalar Klipa", StringComparison.OrdinalIgnoreCase) || n.StartsWith("Remover Klipa", StringComparison.OrdinalIgnoreCase) || n.StartsWith("Clipa ", StringComparison.OrdinalIgnoreCase) || n.StartsWith("motor-teste", StringComparison.OrdinalIgnoreCase); }
        /// <summary>Não está em nenhuma lista do que nunca é jogo.</summary>
        public static bool Plain(string exe) { string n = Bare(exe); return !never.Contains(n) && !never.Contains(n.Replace(" ", "")) && !Ours(n) && !parts.Any(p => n.IndexOf(p, StringComparison.OrdinalIgnoreCase) >= 0); }

        static readonly Dictionary<string, int> cache = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase); static DateTime cacheAt;
        /// <summary>2: é jogo. 1: não se sabe, a janela decide. 0: não é. Olha o disco uma vez por programa e guarda a resposta.</summary>
        public static int Judge(string exe, Settings s)
        {
            if (Marked(s.NotGames, exe)) return 0; if (Marked(s.MyGames, exe)) return 2; lock (cache) { if ((DateTime.UtcNow - cacheAt).TotalMinutes > 10) { cache.Clear(); cacheAt = DateTime.UtcNow; } int v; if (cache.TryGetValue(exe, out v)) return v; } int r; try { r = Look(exe); } catch (Exception e) { Log.Write("reconhecer " + Bare(exe), e); r = 1; } lock (cache) cache[exe] = r; return r;
        }
        static int Look(string exe)
        {
            string n = Bare(exe), low = exe.ToLowerInvariant(); if (never.Contains(n) || Ours(n)) return 0; if (n.Equals("javaw", StringComparison.OrdinalIgnoreCase) || n.Equals("java", StringComparison.OrdinalIgnoreCase)) return 1; if (Acervo.Famosos.ContainsKey(n) || n.StartsWith("FiveM", StringComparison.OrdinalIgnoreCase)) return 2; if (!Plain(exe) || Lancador(n)) return 0; if (!Path.IsPathRooted(exe)) return 1; if (Porta(exe)) return 0;
            if (low.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.Windows).ToLowerInvariant() + "\\")) return 0; Owned o = Acervo.Find(exe); if (o != null) return o.Tool ? 0 : 2; if (homes.Any(low.Contains)) return 2; return Engine(exe) ? 2 : Web(exe) ? 0 : 1;
        }
        /// <summary>Marcas dos motores de jogo mais usados: Unity, Unreal, Godot, GameMaker, RPG Maker, Source e Ren'Py.</summary>
        static bool Engine(string exe) { string d = Path.GetDirectoryName(exe), n = Bare(exe); return n.EndsWith("-Shipping", StringComparison.OrdinalIgnoreCase) || Directory.Exists(Path.Combine(d, n + "_Data")) || File.Exists(Path.Combine(d, n + ".pck")) || clues.Any(c => File.Exists(Path.Combine(d, c))) || rooms.Any(c => Directory.Exists(Path.Combine(d, c))); }
        /// <summary>Programa feito com tecnologia de navegador, como os de conversa e de música.</summary>
        static bool Web(string exe) { string d = Path.GetDirectoryName(exe); return File.Exists(Path.Combine(d, "chrome_100_percent.pak")) || File.Exists(Path.Combine(d, "resources\\app.asar")); }
        /// <summary>Programa desconhecido: só conta se tomar a tela toda, sem barra de título e sem ser uma película por cima de tudo, como as dos programas de captura.</summary>
        public static bool Full(int style, int ex, string cls, bool covers, bool exclusive)
        {
            if (cls.StartsWith("Chrome_", StringComparison.Ordinal) || cls == "MozillaWindowClass" || cls == "WorkerW" || cls == "Progman" || !covers) return false; if (exclusive) return true;
            return (ex & (0x80000 | 0x80)) == 0 && (style & 0x00C00000) != 0x00C00000 && (style & 0x01040000) != 0x01040000; // maximizada com borda é programa comum
        }
        static bool Minecraft(string exe, IntPtr h) { string n = Bare(exe), c; if (!n.Equals("javaw", StringComparison.OrdinalIgnoreCase) && !n.Equals("java", StringComparison.OrdinalIgnoreCase)) return false; c = ClassOf(h); return c == "GLFW30" || c == "LWJGL"; }

        static Game See(IntPtr h, Settings s, bool front)
        {
            int pid = Owner(h); if (pid == 0 || pid == Me) return null; string exe = PathOf(pid); if (exe == "") return null; int v = Judge(exe, s); bool craft = v == 1 && Minecraft(exe, h); if (v == 0) return null; bool sure = craft || v == 2 && (Big(h) || Acervo.Famosos.ContainsKey(Bare(exe)));
            if (!sure) { if (v == 2 || !front || !s.Unknown) return null; int q; if (!Full(Native.GetWindowLong(h, -16), Native.GetWindowLong(h, -20), ClassOf(h), Covers(h, Native.MonitorFromWindow(h, 2)), SHQueryUserNotificationState(out q) == 0 && q == 3)) return null; }
            return new Game { Pid = pid, Wnd = h, Exe = exe, Name = craft ? "Minecraft" : NameOf(exe, h), Monitor = Native.MonitorFromWindow(h, 2), Sure = sure };
        }
        static readonly int Me = Process.GetCurrentProcess().Id;
        /// <summary>Jogo que está na frente agora, ou null.</summary>
        public static Game Front(Settings s) { IntPtr h = GetForegroundWindow(); return h == IntPtr.Zero || IsIconic(h) ? null : See(h, s, true); }
        /// <summary>Jogo aberto atrás de outras janelas ou minimizado, ou null.</summary>
        public static Game Behind(Settings s) { Game g = null; if (Pretend != IntPtr.Zero) return null; HashSet<int> done = new HashSet<int>(); Windows(h => { if (!Shown(h) || !IsIconic(h) && !Big(h)) return true; int p = Owner(h); if (p == 0 || p == Me || !done.Add(p)) return true; string exe = PathOf(p); if (exe == "" || Judge(exe, s) != 2 && !Minecraft(exe, h)) return true; g = new Game { Pid = p, Wnd = h, Exe = exe, Sure = true, Name = Minecraft(exe, h) ? "Minecraft" : NameOf(exe, h) }; return false; }); return g; }
        /// <summary>O jogo continua aberto? Alguns trocam de janela no meio, e aí vale a nova.</summary>
        public static bool Alive(Game g)
        {
            if (IsWindow(g.Wnd) && Owner(g.Wnd) == g.Pid) return true; if (!PathOf(g.Pid).Equals(g.Exe, StringComparison.OrdinalIgnoreCase)) return false; IntPtr w = IntPtr.Zero; Windows(h => { if (!Shown(h) || Owner(h) != g.Pid) return true; w = h; return false; }); if (w == IntPtr.Zero) return false; g.Wnd = w; return true;
        }
        /// <summary>Programas com janela aberta agora, para a pessoa apontar qual deles é o jogo.</summary>
        public static List<OpenApp> Running()
        {
            List<OpenApp> l = new List<OpenApp>(); Windows(h => { if (!Shown(h)) return true; int p = Owner(h); if (p == 0 || p == Me) return true; string t = TitleOf(h), exe = PathOf(p); string n = exe == "" ? "" : Bare(exe); if (t == "" || n == "" || Ours(n) || n.Equals("explorer", StringComparison.OrdinalIgnoreCase) || n.Equals("applicationframehost", StringComparison.OrdinalIgnoreCase) || n.Equals("textinputhost", StringComparison.OrdinalIgnoreCase) || n.Equals("systemsettings", StringComparison.OrdinalIgnoreCase) || l.Any(x => x.Exe.Equals(exe, StringComparison.OrdinalIgnoreCase))) return true; l.Add(new OpenApp { Exe = exe, Title = t }); return true; }); return l;
        }

        /// <summary>As janelas que dá para gravar sozinhas, a da frente primeiro.</summary>
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int n);
        /// <summary>Uma janela minimizada não tem imagem para gravar: ela volta para a tela.</summary>
        public static void Ergue(IntPtr h) { if (IsIconic(h)) ShowWindow(h, 9); }
        public static List<Vista> Janelas()
        {
            List<Vista> l = new List<Vista>(); Windows(h => { RECT r; bool min = IsIconic(h); if (!Shown(h) || !min && (!GetWindowRect(h, out r) || r.R - r.L < 200 || r.B - r.T < 120)) return true; int p = Owner(h); if (p == 0 || p == Me) return true; string t = TitleOf(h), exe = PathOf(p), n = exe == "" ? "" : Bare(exe); if (t == "" || n == "" || Ours(n) || ClassOf(h) == "Progman" || Set("applicationframehost textinputhost shellexperiencehost searchhost startmenuexperiencehost lockapp").Contains(n)) return true; l.Add(new Vista { Wnd = h, Pid = p, Exe = exe, Title = t, Min = min }); return true; }); return l;
        }

        // ---------------- o nome ----------------
        public static string NameOf(string exe, IntPtr h)
        {
            string n = Bare(exe), v; if (n.StartsWith("FiveM", StringComparison.OrdinalIgnoreCase)) return "FiveM"; if (Acervo.Famosos.TryGetValue(n, out v)) return v; if (exe.IndexOf("\\tibia\\", StringComparison.OrdinalIgnoreCase) >= 0) return "Tibia"; if (h != IntPtr.Zero) { Owned o = Path.IsPathRooted(exe) ? Acervo.Find(exe) : null; if (o != null && !o.Tool) return o.Name; }
            int i = exe.IndexOf("\\steamapps\\common\\", StringComparison.OrdinalIgnoreCase); if (i >= 0) { string f = exe.Substring(i + 18).Split('\\')[0]; if (f.Length > 1) return f; }
            try { FileVersionInfo f = FileVersionInfo.GetVersionInfo(exe); foreach (string c in new[] { f.ProductName, f.FileDescription }) if (Good(c)) return c.Trim(); } catch (Exception) { }
            if (h != IntPtr.Zero && Good(TitleOf(h))) return TitleOf(h); return n;
        }
        static bool Good(string s) { if (s == null) return false; s = s.Trim(); return s.Length > 1 && s.Length < 48 && s.IndexOf("Bootstrap", StringComparison.OrdinalIgnoreCase) < 0 && s.IndexOf("Unreal", StringComparison.OrdinalIgnoreCase) < 0 && s.IndexOf("Unity", StringComparison.OrdinalIgnoreCase) < 0 && s.IndexOf("Microsoft", StringComparison.OrdinalIgnoreCase) < 0; }
        public static string Folder(string game) { string s = string.Concat(game.Split(Path.GetInvalidFileNameChars())).Trim().TrimEnd('.'); return s == "" ? "Tela" : s; }
    }
}

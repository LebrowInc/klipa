// Os jogos que o Klipa conhece: a lista de títulos famosos e o que cada loja instalou neste computador.
// Só lê arquivos e registros que as próprias lojas deixam abertos. Não abre, não altera e não consulta a internet.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace Klipa
{
    /// <summary>Um título instalado. Dir termina em barra; quando não se sabe a pasta, vale o Exe. Tool é programa vendido em loja de jogos, como o Blender.</summary>
    public sealed class Owned { public string Name = "", Dir = "", Exe = "", Store = "", Pic = "", /* a arte larga da loja */ Hero = ""; public bool Tool; public string Key { get { return Dir != "" ? Dir : Exe; } } }

    public static class Acervo
    {
        /// <summary>programa=Nome. O programa é o nome do arquivo sem ".exe".</summary>
        public static readonly Dictionary<string, string> Famosos = Map(@"
VALORANT-Win64-Shipping=VALORANT|cs2=Counter-Strike 2|csgo=CS:GO|hl=Half-Life|hl2=Half-Life 2|hlvr=Half-Life: Alyx|bms=Black Mesa|tf_win64=Team Fortress 2|gmod=Garry's Mod|left4dead=Left 4 Dead|left4dead2=Left 4 Dead 2|portal2=Portal 2|deadlock=Deadlock|project8=Deadlock
FortniteClient-Win64-Shipping=Fortnite|r5apex=Apex Legends|r5apex_dx12=Apex Legends|Overwatch=Overwatch 2|cod=Call of Duty|cod22-cod=Call of Duty|cod23-cod=Call of Duty|cod24-cod=Call of Duty|cod25-cod=Call of Duty|ModernWarfare=Call of Duty Modern Warfare|BlackOpsColdWar=Call of Duty Cold War|BlackOps4=Call of Duty Black Ops 4|BlackOps3=Call of Duty Black Ops 3
bf3=Battlefield 3|bf4=Battlefield 4|bf1=Battlefield 1|bfv=Battlefield V|BF2042=Battlefield 2042|bf6=Battlefield 6|starwarsbattlefrontii=Star Wars Battlefront II|RainbowSix=Rainbow Six Siege|RainbowSix_Vulkan=Rainbow Six Siege|RainbowSix_DX11=Rainbow Six Siege|TslGame=PUBG|EscapeFromTarkov=Escape from Tarkov|Discovery=THE FINALS|PioneerGame=ARC Raiders|Marvel-Win64-Shipping=Marvel Rivals|helldivers2=Helldivers 2|destiny2=Destiny 2|Warframe.x64=Warframe|HaloInfinite=Halo Infinite|MCC-Win64-Shipping=Halo MCC
DOOMx64=DOOM|DOOMx64vk=DOOM|DOOMEternalx64vk=DOOM Eternal|DOOMTheDarkAges=DOOM The Dark Ages|Titanfall2=Titanfall 2|HuntGame=Hunt Showdown|UAGame=Arena Breakout Infinite|DeltaForceClient-Win64-Shipping=Delta Force|Paladins=Paladins|Smite=SMITE|Hemingway-Win64-Shipping=SMITE 2|crossfire=CrossFire|PointBlank=Point Blank|SquadGame=Squad|InsurgencyClient-Win64-Shipping=Insurgency Sandstorm|ReadyOrNot-Win64-Shipping=Ready or Not|payday2_win32_release=PAYDAY 2|PAYDAY3Client-Win64-Shipping=PAYDAY 3
Borderlands2=Borderlands 2|Borderlands3=Borderlands 3|Borderlands4=Borderlands 4|Back4Blood=Back 4 Blood|arma3=Arma 3|arma3_x64=Arma 3|ArmaReforgerSteam=Arma Reforger|DayZ_x64=DayZ|BattleBit=BattleBit Remastered|aces=War Thunder|WorldOfTanks=World of Tanks|wotblitz=WoT Blitz|WorldOfWarships=World of Warships|WorldOfWarships64=World of Warships|FarCry3=Far Cry 3|FarCry4=Far Cry 4|FarCry5=Far Cry 5|FarCryNewDawn=Far Cry New Dawn|FarCry6=Far Cry 6|Stalker2-Win64-Shipping=S.T.A.L.K.E.R. 2
League of Legends=League of Legends|LoR=Legends of Runeterra|dota2=Dota 2|HeroesOfTheStorm_x64=Heroes of the Storm
gta3=GTA III|gta-vc=GTA Vice City|gta_sa=GTA San Andreas|LibertyCity=GTA III Definitive|ViceCity=GTA Vice City Definitive|SanAndreas=GTA San Andreas Definitive|GTAIV=GTA IV|GTA5=GTA V|GTA5_Enhanced=GTA V|PlayGTAV=GTA V|Multi Theft Auto=MTA San Andreas|altv=alt:V|RDR=Red Dead Redemption|RDR2=Red Dead Redemption 2
Cyberpunk2077=Cyberpunk 2077|witcher3=The Witcher 3|eldenring=Elden Ring|nightreign=Elden Ring Nightreign|DarkSoulsRemastered=Dark Souls|DarkSoulsII=Dark Souls II|DarkSoulsIII=Dark Souls III|sekiro=Sekiro|armoredcore6=Armored Core VI|HogwartsLegacy=Hogwarts Legacy|Starfield=Starfield|TESV=Skyrim|SkyrimSE=Skyrim|Fallout4=Fallout 4|Fallout76=Fallout 76|FalloutNV=Fallout New Vegas|OblivionRemastered-Win64-Shipping=Oblivion Remastered|bg3=Baldur's Gate 3|bg3_dx11=Baldur's Gate 3|KingdomCome=Kingdom Come Deliverance
ACU=Assassin's Creed Unity|ACS=Assassin's Creed Syndicate|ACOrigins=Assassin's Creed Origins|ACOdyssey=Assassin's Creed Odyssey|ACValhalla=Assassin's Creed Valhalla|ACMirage=Assassin's Creed Mirage|ACShadows=Assassin's Creed Shadows|WatchDogs2=Watch Dogs 2|WatchDogsLegion=Watch Dogs Legion
GhostOfTsushima=Ghost of Tsushima|GoW=God of War|GoWR=God of War Ragnarök|HorizonZeroDawn=Horizon Zero Dawn|HorizonForbiddenWest=Horizon Forbidden West|Spider-Man=Marvel's Spider-Man|MilesMorales=Spider-Man Miles Morales|Spider-Man2=Marvel's Spider-Man 2|tlou-i=The Last of Us Part I|tlou-ii=The Last of Us Part II|DaysGone=Days Gone|b1-Win64-Shipping=Black Myth Wukong|SB-Win64-Shipping=Stellar Blade|SandFall-Win64-Shipping=Clair Obscur Expedition 33|Control_DX12=Control|AlanWake2=Alan Wake 2
re2=Resident Evil 2|re3=Resident Evil 3|re4=Resident Evil 4|re7=Resident Evil 7|re8=Resident Evil Village|MonsterHunterWorld=Monster Hunter World|MonsterHunterRise=Monster Hunter Rise|MonsterHunterWilds=Monster Hunter Wilds|DevilMayCry5=Devil May Cry 5|DD2=Dragon's Dogma 2|StreetFighter6=Street Fighter 6|TekkenGame-Win64-Shipping=TEKKEN 7|Polaris-Win64-Shipping=TEKKEN 8|MK10=Mortal Kombat X|MK11=Mortal Kombat 11|MK12=Mortal Kombat 1|GGST-Win64-Shipping=Guilty Gear Strive|RED-Win64-Shipping=Dragon Ball FighterZ|SparkingZERO-Win64-Shipping=Dragon Ball Sparking! ZERO|Brawlhalla=Brawlhalla
Subnautica=Subnautica|SubnauticaZero=Subnautica Below Zero|hollow_knight=Hollow Knight|Hollow Knight Silksong=Hollow Knight Silksong|Cuphead=Cuphead|Celeste=Celeste|Hades=Hades|Hades2=Hades II|deadcells=Dead Cells|Terraria=Terraria|Stardew Valley=Stardew Valley|factorio=Factorio|RimWorldWin64=RimWorld|Palworld-Win64-Shipping=Palworld|ShooterGame=ARK Survival Evolved|ArkAscended=ARK Survival Ascended|RustClient=Rust|valheim=Valheim|TheForest=The Forest|SonsOfTheForest=Sons of the Forest|7DaysToDie=7 Days to Die|Raft=Raft|SCUM=SCUM|ConanSandbox=Conan Exiles|ProjectZomboid64=Project Zomboid|Unturned=Unturned|NMS=No Man's Sky|FactoryGameSteam-Win64-Shipping=Satisfactory|enshrouded=Enshrouded|VRising=V Rising|ONCE_HUMAN=Once Human
Among Us=Among Us|FallGuys_client_game=Fall Guys|Phasmophobia=Phasmophobia|Lethal Company=Lethal Company|REPO=R.E.P.O.|Content Warning=Content Warning|PEAK=PEAK|DeadByDaylight-Win64-Shipping=Dead by Daylight|SoTGame=Sea of Thieves|FSD-Win64-Shipping=Deep Rock Galactic|vermintide2=Vermintide 2|vermintide2_dx12=Vermintide 2|Darktide=Darktide|ItTakesTwo=It Takes Two|SplitFiction=Split Fiction|Stumble Guys=Stumble Guys|Gang Beasts=Gang Beasts|Pummel Party=Pummel Party|Schedule I=Schedule I
RocketLeague=Rocket League|FIFA21=FIFA 21|FIFA22=FIFA 22|FIFA23=FIFA 23|FC24=EA FC 24|FC25=EA FC 25|FC26=EA FC 26|PES2021=PES 2021|eFootball=eFootball|fm=Football Manager|NBA2K24=NBA 2K24|NBA2K25=NBA 2K25|NBA2K26=NBA 2K26|F1_23=F1 23|F1_24=F1 24|F1_25=F1 25|ForzaHorizon4=Forza Horizon 4|ForzaHorizon5=Forza Horizon 5|acs=Assetto Corsa|AC2-Win64-Shipping=Assetto Corsa Competizione|AssettoCorsaEVO=Assetto Corsa EVO|BeamNG.drive.x64=BeamNG.drive|eurotrucks2=Euro Truck Simulator 2|amtrucks=American Truck Simulator|FarmingSimulator2022Game=Farming Simulator 22|FarmingSimulator2025Game=Farming Simulator 25|NeedForSpeedHeat=Need for Speed Heat|NeedForSpeedUnbound=Need for Speed Unbound|TheCrew2=The Crew 2|TheCrewMotorfest=The Crew Motorfest|Trackmania=Trackmania|iRacingSim64DX11=iRacing|FlightSimulator=Flight Simulator|FlightSimulator2024=Flight Simulator 2024
Cities=Cities Skylines|Cities2=Cities Skylines II|CivilizationV=Civilization V|CivilizationVI=Civilization VI|CivilizationVI_DX12=Civilization VI|AoE2DE_s=Age of Empires II|RelicCardinal=Age of Empires IV|hoi4=Hearts of Iron IV|eu4=Europa Universalis IV|ck3=Crusader Kings III|stellaris=Stellaris|victoria3=Victoria 3|TS3W=The Sims 3|TS4_x64=The Sims 4|PlanetZoo=Planet Zoo|Anno1800=Anno 1800|SC2_x64=StarCraft II
Wow=World of Warcraft|WowClassic=World of Warcraft Classic|Diablo IV=Diablo IV|Diablo III64=Diablo III|D2R=Diablo II Resurrected|Hearthstone=Hearthstone|ffxiv_dx11=Final Fantasy XIV|Gw2-64=Guild Wars 2|eso64=The Elder Scrolls Online|NewWorld=New World|LOSTARK=Lost Ark|BlackDesert64=Black Desert|PathOfExile=Path of Exile|PathOfExileSteam=Path of Exile|PathOfExile_x64=Path of Exile|PathOfExile_x64Steam=Path of Exile|Albion-Online=Albion Online|rs2client=RuneScape|osclient=Old School RuneScape|RuneLite=Old School RuneScape|ragexe=Ragnarok Online|GrandChase=GrandChase|elementclient=Perfect World|MapleStory=MapleStory|metin2client=Metin2|NarakaBladepoint=Naraka Bladepoint
GenshinImpact=Genshin Impact|YuanShen=Genshin Impact|StarRail=Honkai Star Rail|ZenlessZoneZero=Zenless Zone Zero|BH3=Honkai Impact 3rd|Client-Win64-Shipping=Wuthering Waves|nikke=NIKKE
RobloxPlayerBeta=Roblox|Minecraft.Windows=Minecraft|osu!=osu!|GeometryDash=Geometry Dash|UNDERTALE=Undertale|DELTARUNE=Deltarune|Balatro=Balatro|VampireSurvivors=Vampire Survivors|SlayTheSpire=Slay the Spire|SlayTheSpire2=Slay the Spire 2|VRChat=VRChat|RecRoom=Rec Room|Beat Saber=Beat Saber|FreeFire=Free Fire
HD-Player=BlueStacks|dnplayer=LDPlayer|MEmu=MEmu|Nox=NoxPlayer|AndroidEmulatorEn=GameLoop|AndroidEmulatorEx=GameLoop|MuMuPlayer=MuMu Player|MuMuNxDevice=MuMu Player|pcsx2-qt=PCSX2|pcsx2=PCSX2|rpcs3=RPCS3|Dolphin=Dolphin|PPSSPPWindows64=PPSSPP|PPSSPPWindows=PPSSPP|duckstation-qt-x64-ReleaseLTCG=DuckStation|ePSXe=ePSXe|Ryujinx=Ryujinx|yuzu=yuzu|Cemu=Cemu|xenia=Xenia|xenia_canary=Xenia|retroarch=RetroArch|Project64=Project64|snes9x-x64=Snes9x|mame=MAME");

        // programas que a Steam vende junto com os jogos
        static readonly HashSet<string> tools = new HashSet<string>("211 228980 250820 280680 363890 365670 388080 404790 431730 431960 629520 908520 993090 1070560 1096900 1161040 1391110 1628350 1905180".Split(' '));
        static readonly string[] toolWords = { "redistributable", "dedicated server", "steam linux runtime", "soundtrack", " sdk", "mod tools", "rpg maker", "wallpaper engine", "3dmark" };

        static Dictionary<string, string> Map(string s) { Dictionary<string, string> r = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); foreach (string x in s.Split(new[] { '|', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)) { int i = x.IndexOf('='); r[x.Substring(0, i)] = x.Substring(i + 1); } return r; }

        static List<Owned> all; static DateTime at; static readonly object gate = new object();
        /// <summary>Tudo que está instalado. A leitura leva poucos milésimos e vale por dois minutos.</summary>
        public static List<Owned> All()
        {
            lock (gate)
            {
                if (all != null && (DateTime.UtcNow - at).TotalMinutes < 2) return all; List<Owned> l = new List<Owned>(); foreach (Action<List<Owned>> f in new Action<List<Owned>>[] { Steam, Epic, Gog, Ubisoft, Ea, Riot, Blizzard, Rockstar, Xbox, Solto })
                    try { f(l); } catch (Exception e) { Log.Write("acervo " + f.Method.Name, e); }
                List<Owned> r = new List<Owned>(); HashSet<string> had = new HashSet<string>(StringComparer.OrdinalIgnoreCase); foreach (Owned o in l) if (o.Key != "" && had.Add(o.Key)) r.Add(o); all = r; at = DateTime.UtcNow; return r;
            }
        }
        public static Owned Find(string exe) { return All().FirstOrDefault(o => o.Dir != "" ? exe.StartsWith(o.Dir, StringComparison.OrdinalIgnoreCase) : o.Exe.Equals(exe, StringComparison.OrdinalIgnoreCase)); }

        // ---------------- cada loja ----------------
        static string Slash(string d) { return string.IsNullOrEmpty(d) ? "" : d.Replace('/', '\\').Replace("\\\\", "\\").TrimEnd('\\') + "\\"; }
        static void Add(List<Owned> l, string store, string name, string dir, string exe = "", string pic = "", bool tool = false) { dir = Slash(dir); if (dir.Length < 4 || !Directory.Exists(dir) || string.IsNullOrEmpty(name)) return; if (!string.IsNullOrEmpty(exe) && !Path.IsPathRooted(exe)) exe = Path.Combine(dir, exe.Replace('/', '\\')); l.Add(new Owned { Store = store, Name = Clean(name), Dir = dir, Exe = exe ?? "", Pic = pic, Tool = tool || Regex.IsMatch(name, @"^Proton (\d|Experimental|Hotfix|Next|Easy|Battl)") || toolWords.Any(w => name.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0) }); }
        static string Clean(string n) { return Regex.Replace(n.Replace("™", "").Replace("®", ""), @"\s+", " ").Trim(); }
        static string Str(RegistryKey k, string n) { return k == null ? "" : k.GetValue(n) as string ?? ""; }
        /// <summary>Percorre as subchaves nas duas vistas do registro, 64 e 32 bits.</summary>
        static void Each(string path, Action<string, RegistryKey> f) { foreach (RegistryView v in new[] { RegistryView.Registry64, RegistryView.Registry32 }) using (RegistryKey b = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, v)) using (RegistryKey k = b.OpenSubKey(path)) if (k != null) foreach (string n in k.GetSubKeyNames()) using (RegistryKey c = k.OpenSubKey(n)) if (c != null) f(n, c); }

        static void Steam(List<Owned> l)
        {
            string root; using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam")) root = Slash(Str(k, "SteamPath")); if (root == "" || !Directory.Exists(root)) return; List<string> libs = new List<string> { root }; string vdf = root + "steamapps\\libraryfolders.vdf";
            if (File.Exists(vdf)) foreach (Match m in Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s+\"([^\"]+)\"")) libs.Add(Slash(m.Groups[1].Value)); foreach (string lib in libs.Distinct(StringComparer.OrdinalIgnoreCase)) if (Directory.Exists(lib + "steamapps")) foreach (string f in Directory.GetFiles(lib + "steamapps", "appmanifest_*.acf"))
                { string t = File.ReadAllText(f), id = Val(t, "appid"); Add(l, "Steam", Val(t, "name"), lib + "steamapps\\common\\" + Val(t, "installdir"), "", Capa(root + "appcache\\librarycache\\", id, "library_600x900.jpg", "library_capsule.jpg"), tools.Contains(id)); if (l.Count > 0) l[l.Count - 1].Hero = Capa(root + "appcache\\librarycache\\", id, "library_hero.jpg"); }
        }
        static string Val(string t, string k) { return Regex.Match(t, "\"" + k + "\"\\s+\"([^\"]*)\"").Groups[1].Value; }
        /// <summary>A capa em pé que a própria Steam já guardou no disco.</summary>
        static string Capa(string cache, string id, params string[] names)
        {
            string d = cache + id; if (File.Exists(d + "_" + names[0])) return d + "_" + names[0]; if (!Directory.Exists(d)) return ""; foreach (string n in names) { string f = Directory.EnumerateFiles(d, n, SearchOption.AllDirectories).FirstOrDefault(); if (f != null) return f; } return "";
        }
        static void Epic(List<Owned> l)
        {
            string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Epic\\EpicGamesLauncher\\Data\\Manifests"); if (!Directory.Exists(d)) return; JavaScriptSerializer j = new JavaScriptSerializer { MaxJsonLength = 64000000 }; foreach (string f in Directory.GetFiles(d, "*.item"))
                try { Dictionary<string, object> o = j.Deserialize<Dictionary<string, object>>(File.ReadAllText(f)); object c; Func<string, string> s = k => o.TryGetValue(k, out c) ? c as string ?? "" : ""; IEnumerable cats = o.TryGetValue("AppCategories", out c) ? c as IEnumerable : null; bool game = cats == null || cats.Cast<object>().Any(x => "games".Equals(x)); Add(l, "Epic", s("DisplayName"), s("InstallLocation"), s("LaunchExecutable"), "", !game); } catch (Exception e) { Log.Write("Epic " + Path.GetFileName(f), e); }
        }
        static void Gog(List<Owned> l) { Each(@"SOFTWARE\GOG.com\Games", (n, k) => Add(l, "GOG", Str(k, "gameName"), Str(k, "path"), Str(k, "exe"))); }
        static void Ubisoft(List<Owned> l) { Each(@"SOFTWARE\Ubisoft\Launcher\Installs", (n, k) => { string d = Slash(Str(k, "InstallDir")); if (d != "") Add(l, "Ubisoft", Path.GetFileName(d.TrimEnd('\\')), d); }); }
        static void Ea(List<Owned> l) { foreach (string p in new[] { @"SOFTWARE\EA Games", @"SOFTWARE\Electronic Arts" }) Each(p, (n, k) => { string d = Str(k, "Install Dir"), t = Str(k, "DisplayName"); if (d != "") Add(l, "EA", t == "" ? n : t, d); }); }
        static void Riot(List<Owned> l)
        {
            string d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Riot Games\\Metadata"); if (!Directory.Exists(d)) return; foreach (string f in Directory.EnumerateFiles(d, "*.product_settings.yaml", SearchOption.AllDirectories))
            { string p = Slash(Regex.Match(File.ReadAllText(f), "product_install_full_path:\\s*\"?([^\"\\r\\n]+)").Groups[1].Value); if (p == "" || p.IndexOf("Riot Client", StringComparison.OrdinalIgnoreCase) >= 0) continue; string n = Path.GetFileName(p.TrimEnd('\\')); if (n.Equals("live", StringComparison.OrdinalIgnoreCase)) n = Path.GetFileName(Path.GetDirectoryName(p.TrimEnd('\\'))); Add(l, "Riot", n, p); }
        }
        static void Blizzard(List<Owned> l) { Each(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall", (n, k) => { if (Str(k, "Publisher").StartsWith("Blizzard", StringComparison.OrdinalIgnoreCase) && Str(k, "DisplayName") != "Battle.net") Add(l, "Battle.net", Str(k, "DisplayName"), Str(k, "InstallLocation")); }); }
        static void Rockstar(List<Owned> l) { Each(@"SOFTWARE\Rockstar Games", (n, k) => { if (n.IndexOf("Launcher", StringComparison.OrdinalIgnoreCase) < 0 && n.IndexOf("Social Club", StringComparison.OrdinalIgnoreCase) < 0) Add(l, "Rockstar", n, Str(k, "InstallFolder")); }); }
        static void Xbox(List<Owned> l) { foreach (DriveInfo v in DriveInfo.GetDrives()) if (v.DriveType == DriveType.Fixed && v.IsReady && Directory.Exists(v.Name + "XboxGames")) foreach (string d in Directory.GetDirectories(v.Name + "XboxGames")) if (Directory.Exists(d + "\\Content") && Path.GetFileName(d) != "GameSave") Add(l, "Xbox", Path.GetFileName(d), d); }
        /// <summary>O que não vem de loja: Roblox, FiveM e o que o próprio Windows já viu rodar como jogo.</summary>
        static void Solto(List<Owned> l)
        {
            string a = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData); if (File.Exists(a + "\\FiveM\\FiveM.exe")) Add(l, "", "FiveM", a + "\\FiveM", "FiveM.exe"); if (Directory.Exists(a + "\\Roblox\\Versions")) { string r = Directory.EnumerateFiles(a + "\\Roblox\\Versions", "RobloxPlayerBeta.exe", SearchOption.AllDirectories).FirstOrDefault(); if (r != null) Add(l, "", "Roblox", a + "\\Roblox\\Versions", r); }
            foreach (string p in Windows_()) if (File.Exists(p) && !l.Any(o => o.Dir != "" && p.StartsWith(o.Dir, StringComparison.OrdinalIgnoreCase)) && Games.Plain(p)) l.Add(new Owned { Name = Games.NameOf(p, IntPtr.Zero), Exe = p });
        }
        /// <summary>Jogos que a Barra de Jogos do Windows já reconheceu nesta conta.</summary>
        static IEnumerable<string> Windows_() { List<string> r = new List<string>(); using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"System\GameConfigStore\Children")) if (k != null) foreach (string n in k.GetSubKeyNames()) using (RegistryKey c = k.OpenSubKey(n)) { string p = Str(c, "MatchedExeFullPath"); if (p != "") r.Add(p); } return r.Distinct(StringComparer.OrdinalIgnoreCase); }
    }
}

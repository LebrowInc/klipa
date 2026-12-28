// Ajustes dos dois programas, gravados em JSON na pasta de dados da pessoa.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

namespace Klipa
{
    public class Settings
    {
        /* 0 escuro, 1 claro */ public int Theme; public int Level = 1; public bool Hw = true; public int Quality = 2; public bool AutoProxy = true;
        public bool Replay; public double ReplayMin = 5; public int RecFps = 60, RecHeight = 1080, RecQuality = 1, Adapter, Output; /* HEVC é o normal; ligado, grava no formato antigo que abre em tudo */ public bool RecH264, Cursor = true, SysAudio = true, Mic, MicClean; public string MicId = "", SysId = ""; public double SysGain = 1, MicGain = 1.3; public bool SplitSound = true, /* chamada, música, navegador: o que toca fora do jogo */ OtherSound = true; /* em GB; 0 = os clipes nunca saem sozinhos */ public double ClipLimit;
        public string ClipFolder = "", HotSave = "Alt+F10", HotRec = "Alt+F9", HotMark = "Alt+F8", HotCut = "Alt+F7", /* o que a gravação direta gravou da última vez: tela|placa|saída ou janela|programa */ DirQue = "", /* até quando o pedido de apoio descansa */ SupportAfter = ""; public bool AutoSave = true, RememberRecent = true, Tray = true, ClipSound = true, LoadClips = true; public List<string> Recent = new List<string>(); public Dictionary<string, string> Keys = new Dictionary<string, string>();
        /* Recorder */ /* a voz na gravação direta; vazio segue o microfone dos Ajustes */ public bool? DirVoz; [ScriptIgnore] public bool Voz { get { return DirVoz ?? Mic; } } public bool DirSom = true, OnlyGames = true, Unknown /* programa que o Klipa não conhece, em tela cheia, conta como jogo? Só se a pessoa quiser */, HideOutside = true, Bubble = true; /* canto do cartão: 0 e 1 em cima, 2 e 3 embaixo; ímpar é à direita */ public int Corner = 1; /* a partida inteira, até este tanto de GB; as mais antigas saem */ public bool Matches = true; public double MatchLimit = 20; public List<string> MyGames = new List<string>(), NotGames = new List<string>();
        /* avisar quando sair versão nova, baixar e trocar sozinho, e a última versão que a pessoa já viu anunciada */ public bool News = true, NewsAuto; /* o próprio jogo conta os abates, e eles viram marcas na partida */ public bool Plays; /* vídeos de jogos no fundo do Recorder */ public bool Scenes = true; public string NewsAfter = ""; public string ExportDir = ""; /* o que a pessoa escolheu da última vez ao exportar; tamanho e quadros em 0 seguem o projeto */ public int ExpFmt, ExpQ = 2, ExpSide; public double ExpFps; /* cortar silêncios, do jeito que a pessoa deixou */ public bool SilFala = true; public double SilMin = .6, SilFolga = .12, SilSom = .4; public bool Welcomed; /* tipo de linha do tempo: 0 vídeo maior, 1 tudo igual, 2 tudo pequeno */ public int Rows; /* o jeito da 0.14: só é lido para virar Rows */ public bool EvenTracks; /* a agulha e os clipes grudam nos cortes */ public bool Stick = true; /* legendas: o último jeito usado, e se a pessoa já respondeu à telinha de baixar */ public int CapStyle; public bool CapAsked; /* rede de onde a pessoa já trouxe arquivos; ver Seguro */ public List<string> Servers = new List<string>();
        /// <summary>Editor e Recorder guardam os ajustes em arquivos separados.</summary>
        public static string FileName = "ajustes.json"; static string File_ { get { return Path.Combine(Log.Dir, FileName); } }
        public static Settings Load()
        {
            Settings s = null; try { if (File.Exists(File_)) s = new JavaScriptSerializer().Deserialize<Settings>(Insiste(() => File.ReadAllText(File_, Encoding.UTF8))); } catch (Exception e) { Log.Write("ler ajustes", e); }
            if (s == null) s = new Settings(); if (s.Servers == null) s.Servers = new List<string>(); if (string.IsNullOrEmpty(s.ClipFolder)) s.ClipFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "Klipa"); if (string.IsNullOrEmpty(s.ExportDir)) s.ExportDir = s.ClipFolder;
            s.ClipLimit = s.ClipLimit > 0 ? Math.Max(1, s.ClipLimit) : 0; s.MatchLimit = Math.Max(5, Math.Min(2000, s.MatchLimit)); s.ReplayMin = Math.Max(0.5, Math.Min(240, s.ReplayMin)); s.Quality = Math.Max(0, Math.Min(3, s.Quality)); s.Level = Math.Max(0, Math.Min(2, s.Level)); if (s.EvenTracks) { if (s.Rows == 0) s.Rows = 1; s.EvenTracks = false; } s.Rows = Math.Max(0, Math.Min(2, s.Rows)); return s;
        }
        public static readonly double[] Spans = { 0.5, 1, 2, 3, 5, 10, 15, 30, 60 }; public static string SpanName(double m) { return m < 1 ? "30 s" : m == 60 ? "1 hora" : m + " min"; }
        public static readonly string[] RecNames = { "Leve", "Boa", "Alta", "Máxima" }; static readonly int[][] rec = { new[] { 720, 30, 1 }, new[] { 1080, 60, 1 }, new[] { 1440, 60, 2 }, new[] { 0, 60, 2 } }; public static readonly string[] RecNotes = { "720p, 30 quadros", "1080p, 60 quadros", "1440p, 60 quadros", "Igual à tela, 60 quadros" };
        /// <summary>Qualidade pronta em uso, ou -1 se a pessoa ajustou por conta própria.</summary>
        [ScriptIgnore] public int RecPreset { get { return Array.FindIndex(rec, x => x[0] == RecHeight && x[1] == RecFps && x[2] == RecQuality); } }
        public void SetRecPreset(int i) { RecHeight = rec[i][0]; RecFps = rec[i][1]; RecQuality = rec[i][2]; }
        /// <summary>O outro processo do Klipa pode estar com o arquivo por um instante. Desistir na leitura faria a pessoa perder os ajustes dela.</summary>
        static T Insiste<T>(Func<T> f) { for (int i = 0; ; i++) try { return f(); } catch (IOException) { if (i >= 20) throw; System.Threading.Thread.Sleep(50); } catch (UnauthorizedAccessException) { if (i >= 20) throw; System.Threading.Thread.Sleep(50); } }
        public void Save() { try { Directory.CreateDirectory(Log.Dir); string t = File_ + ".tmp"; File.WriteAllText(t, new JavaScriptSerializer().Serialize(this), Encoding.UTF8); Insiste(() => { if (File.Exists(File_)) File.Replace(t, File_, null); else File.Move(t, File_); return 0; }); } catch (Exception e) { Log.Write("salvar ajustes", e); } }
        public RecordOptions Record() { return new RecordOptions { Adapter = Adapter, Output = Output, Height = RecHeight, Fps = RecFps, Quality = RecQuality, Cursor = Cursor, System_ = SysAudio, Mic = Mic, MicClean = MicClean, MicId = MicId, SysId = SysId == "" ? null : SysId, SysGain = SysGain, MicGain = MicGain, Split = SplitSound, Others = OtherSound, Minutes = ReplayMin, Hevc = Hevc, Folder = ClipFolder, Buffer = Path.Combine(Log.Dir, "Gravando") }; }
        /// <summary>Dá para gravar o jogo sem misturar com os outros programas? Quem escolheu uma saída de som quer tudo o que sai nela.</summary>
        [ScriptIgnore] public bool Apart { get { return string.IsNullOrEmpty(SysId) && SomDe.Works; } }
        [ScriptIgnore] public bool Hevc { get { return !RecH264 && RecordOptions.CanHevc; } }
        /// <summary>Quanto ocupa em bytes um clipe com o tempo escolhido ou, com fita, o espaço de trabalho enquanto grava. O som da fita fica comprimido sem perda.</summary>
        /// <summary>Quanto ocupa uma hora de partida.</summary>
        public double Hour(int w, int h) { return Bytes(w, h, false) / Math.Max(.01, ReplayMin) * 60; }
        public double Bytes(int w, int h, bool tape) { if (RecHeight > 0 && Math.Min(w, h) > RecHeight) { double k = (double)RecHeight / Math.Min(w, h); w = (int)(w * k); h = (int)(h * k); } return (RecordOptions.Rate(w, h, RecFps, RecQuality, Hevc) / 8.0 + (tape ? (SysAudio ? 120000 : 0) + (Mic ? 60000 : 0) : SplitSound && SysAudio && Apart && OtherSound ? Mic ? 72000 : 60000 : SysAudio && Mic && SplitSound ? 56000 : SysAudio || Mic ? 24000 : 0)) * ReplayMin * 60; }
    }
}

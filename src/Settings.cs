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
        public int Theme; public int Palette; /* vazio = a cor da paleta */ public string MyAccent = "", MyTint = ""; public int Level = 1; public bool Hw = true; public int Quality = 2; public bool AutoProxy = true;
        public bool Replay; public double ReplayMin = 5; public int RecFps = 60, RecHeight = 1080, RecQuality = 1, Adapter, Output; /* HEVC é o normal; ligado, grava no formato antigo que abre em tudo */ public bool RecH264, Cursor = true, SysAudio = true, Mic; public string MicId = "", SysId = ""; public double SysGain = 1, MicGain = 1.3; public bool SplitSound = true; /* em GB; 0 = os clipes nunca saem sozinhos */ public double ClipLimit;
        public string ClipFolder = "", HotSave = "Alt+F10", HotRec = "Alt+F9"; public bool AutoSave = true, RememberRecent = true, Tray = true, ClipSound = true, LoadClips = true; public List<string> Recent = new List<string>(); public Dictionary<string, string> Keys = new Dictionary<string, string>();
        /* Recorder */ public bool OnlyGames = true, FullGames = true, HideOutside = true, Bubble = true; /* canto do cartão: 0 e 1 em cima, 2 e 3 embaixo; ímpar é à direita */ public int Corner = 1; public List<string> MyGames = new List<string>(), NotGames = new List<string>();
        public string ExportDir = ""; public bool Welcomed; /* legendas: o último jeito usado, e se a pessoa já respondeu à telinha de baixar */ public int CapStyle; public bool CapAsked; /* rede de onde a pessoa já trouxe arquivos; ver Seguro */ public List<string> Servers = new List<string>();
        /// <summary>Editor e Recorder guardam os ajustes em arquivos separados.</summary>
        public static string FileName = "ajustes.json"; static string File_ { get { return Path.Combine(Log.Dir, FileName); } }
        public static Settings Load()
        {
            Settings s = null; try { if (File.Exists(File_)) s = new JavaScriptSerializer().Deserialize<Settings>(File.ReadAllText(File_, Encoding.UTF8)); } catch (Exception e) { Log.Write("ler ajustes", e); }
            if (s == null) s = new Settings(); if (s.Servers == null) s.Servers = new List<string>(); if (string.IsNullOrEmpty(s.ClipFolder)) s.ClipFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "Klipa"); if (string.IsNullOrEmpty(s.ExportDir)) s.ExportDir = s.ClipFolder;
            s.ClipLimit = s.ClipLimit > 0 ? Math.Max(1, s.ClipLimit) : 0; s.ReplayMin = Math.Max(0.5, Math.Min(240, s.ReplayMin)); s.Quality = Math.Max(0, Math.Min(3, s.Quality)); s.Level = Math.Max(0, Math.Min(2, s.Level)); return s;
        }
        public static readonly double[] Spans = { 0.5, 1, 2, 3, 5, 10, 15, 30, 60 }; public static string SpanName(double m) { return m < 1 ? "30 s" : m == 60 ? "1 hora" : m + " min"; }
        public static readonly string[] RecNames = { "Leve", "Boa", "Alta", "Máxima" }; static readonly int[][] rec = { new[] { 720, 30, 1 }, new[] { 1080, 60, 1 }, new[] { 1440, 60, 2 }, new[] { 0, 60, 2 } }; public static readonly string[] RecNotes = { "720p, 30 quadros", "1080p, 60 quadros", "1440p, 60 quadros", "Igual à tela, 60 quadros" };
        /// <summary>Qualidade pronta em uso, ou -1 se a pessoa ajustou por conta própria.</summary>
        [ScriptIgnore] public int RecPreset { get { return Array.FindIndex(rec, x => x[0] == RecHeight && x[1] == RecFps && x[2] == RecQuality); } }
        public void SetRecPreset(int i) { RecHeight = rec[i][0]; RecFps = rec[i][1]; RecQuality = rec[i][2]; }
        public void Save() { try { Directory.CreateDirectory(Log.Dir); string t = File_ + ".tmp"; File.WriteAllText(t, new JavaScriptSerializer().Serialize(this), Encoding.UTF8); if (File.Exists(File_)) File.Replace(t, File_, null); else File.Move(t, File_); } catch (Exception e) { Log.Write("salvar ajustes", e); } }
        public RecordOptions Record() { return new RecordOptions { Adapter = Adapter, Output = Output, Height = RecHeight, Fps = RecFps, Quality = RecQuality, Cursor = Cursor, System_ = SysAudio, Mic = Mic, MicId = MicId, SysId = SysId == "" ? null : SysId, SysGain = SysGain, MicGain = MicGain, Split = SplitSound, Minutes = ReplayMin, Hevc = Hevc, Folder = ClipFolder, Buffer = Path.Combine(Log.Dir, "Gravando") }; }
        [ScriptIgnore] public bool Hevc { get { return !RecH264 && RecordOptions.CanHevc; } }
        /// <summary>Quanto ocupa em bytes um clipe com o tempo escolhido ou, com fita, o espaço de trabalho enquanto grava. O som da fita fica comprimido sem perda.</summary>
        public double Bytes(int w, int h, bool tape) { if (RecHeight > 0 && Math.Min(w, h) > RecHeight) { double k = (double)RecHeight / Math.Min(w, h); w = (int)(w * k); h = (int)(h * k); } return (RecordOptions.Rate(w, h, RecFps, RecQuality, Hevc) / 8.0 + (tape ? (SysAudio ? 120000 : 0) + (Mic ? 60000 : 0) : SysAudio && Mic && SplitSound ? 56000 : SysAudio || Mic ? 24000 : 0)) * ReplayMin * 60; }
    }
}

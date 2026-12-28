// O projeto: faixas, clipes e tudo que se pode mudar neles. Sem nenhuma dependência de tela.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

namespace Klipa
{
    public enum MediaKind { Video, Image, Audio, Text, Effect }
    public enum FitMode { Ajustar, Preencher, FundoDesfocado }

    public class KeyPoint { public double T, V; }

    public class Clip
    {
        public string Id = Guid.NewGuid().ToString("N");
        public MediaKind Kind; public string Path = ""; public string Name = "";
        public double Start, Dur, In, Speed = 1;      // Start e Dur na linha do tempo; In no arquivo
        public double SrcDur;                         // duração do arquivo (0 = sem limite)
        public bool Smooth = true;                    // câmera lenta com quadros criados no meio
        public int AudioTrack; /* qual faixa de som do arquivo; 0 é a principal */ [ScriptIgnore] public int Sound { get { return RevOf != null ? 0 : AudioTrack; } } // o arquivo virado só tem uma
        public string RevOf; public double RevA, RevB; // ao contrário: Path é o arquivo virado; o original e o trecho dele ficam aqui
        public bool Frozen;                           // quadro parado: In é o quadro, e a duração é livre
        public int SrcW, SrcH, Rot; public bool HasAudio;

        // enquadramento
        public FitMode Fit; public double X, Y, Scale = 1, Angle, Opacity = 1, Corner;
        public string Area; /* o que fazer com o pedaço da imagem: ver Formas */ public double LW, LH; /* tamanho de áreas e formas, em parte do quadro */ public double CropL, CropT, CropR, CropB; public bool FlipH, FlipV; public int BlendMode; // 0 normal 1 somar 2 tela 3 multiplicar
        public Dictionary<string, List<KeyPoint>> Keys = new Dictionary<string, List<KeyPoint>>();

        // cor
        public Dictionary<string, double> Color = new Dictionary<string, double>();
        public int Filter; public double FilterAmt = 1; public string Lut; // Lut: arquivo .cube, quando Filter é Catalog.OwnFilter
        public bool Chroma; public string ChromaColor = "#00FF00"; public double ChromaTol = 0.18, ChromaSoft = 0.1, ChromaSpill = 1, ChromaEdge; public bool ChromaManual, ChromaMatte;
        public double Stab; // 0 = desligada
        public Dictionary<string, double> Fx = new Dictionary<string, double>();

        // entrada e saída
        public int AnimIn, AnimOut, AnimLoop; public double AnimInDur = 0.6, AnimOutDur = 0.6;

        // passagem: como este clipe entra por cima do anterior, na faixa principal (vazio = corte seco)
        public string Cut, CutInk; public double CutDur = 0.8; public int CutFlip; // CutFlip: 1 espelha, 2 vira de cabeça para baixo, 3 os dois; CutInk: cor, nas transições que têm cor

        /* presos: quem tem a mesma Liga é cortado e movido junto; quem tem o mesmo Grupo é escolhido junto */ public string Liga, Grupo;

        // som
        public double Volume = 1, FadeIn, FadeOut, Duck; /* Duck: de 0 a 1, quanto este som abaixa quando alguém fala */ public bool Mute, VoiceBoost; public double Denoise, Low, Mid, High;
        // voz: 0 o som como veio, 1 só a voz, 2 a voz com som de estúdio; VozForca é o quanto do resto sai e VozEco o quanto do eco
        public int Voz; public double VozForca = 1, VozEco = 1;

        // texto
        public string Text = ""; public string Font = "Segoe UI"; public double Size = 90; public string Fill = "#FFFFFF", Stroke = "#000000", Box = "#000000";
        public double StrokeW, Shadow = 0.5, BoxAlpha, LineGap = 1.1; public bool Bold = true, Italic, Upper; public int Align = 1; public double Wrap; // Wrap: largura máxima da caixa, em parte do quadro; 0 = a linha nunca quebra sozinha
        // legenda: as palavras com o tempo de cada uma, contado do começo do clipe. A lista nunca é mudada no lugar, só trocada.
        public bool Cap; public List<Dita> Words; public int WordFx; public string WordInk = "#FFE14D"; // WordFx: na palavra que está sendo dita, 1 muda a cor, 2 põe uma caixa atrás, 3 as palavras aparecem conforme são ditas
        /// <summary>GIF: foto que se mexe, e por isso tem velocidade.</summary>
        [ScriptIgnore] public bool IsGif { get { return Kind == MediaKind.Image && Path.EndsWith(".gif", StringComparison.OrdinalIgnoreCase); } }

        [ScriptIgnore] public double End { get { return Start + Dur; } }
        [ScriptIgnore] public bool Visual { get { return Kind != MediaKind.Audio; } }
        /// <summary>Tem imagem própria (vídeo ou foto).</summary>
        [ScriptIgnore] public bool Pic { get { return Kind == MediaKind.Video || Kind == MediaKind.Image && Forma == null; } }
        /// <summary>Qual seta ou forma é; nulo em todo o resto.</summary>
        [ScriptIgnore] public string Forma { get { return Kind == MediaKind.Image && Path.StartsWith(Formas.Pre, StringComparison.Ordinal) ? Path.Substring(Formas.Pre.Length) : null; } }
        /// <summary>Tem largura e altura livres.</summary>
        [ScriptIgnore] public bool Livre { get { return LW > 0 && (Area != null || Forma != null); } }
        /// <summary>Caixinha de efeito ou filtro: muda tudo o que estiver nas faixas de baixo enquanto durar.</summary>
        [ScriptIgnore] public bool IsFx { get { return Kind == MediaKind.Effect; } }
        [ScriptIgnore] public bool HasFile { get { return Kind != MediaKind.Text && Kind != MediaKind.Effect && Forma == null; } }
        [ScriptIgnore] public bool Sounds { get { return Kind == MediaKind.Audio || (Kind == MediaKind.Video && HasAudio && !Frozen); } }
        /// <summary>Tempo no arquivo para um instante da linha do tempo.</summary>
        public double SrcTime(double t) { if (Frozen) return In; if (Ramp == 0) return In + (t - Start) * Speed; return In + Curve((t - Start) / Math.Max(1e-6, Dur)) * Dur * Speed; }
        /// <summary>O mesmo, valendo também um pouco antes do começo e depois do fim: usa a sobra do arquivo e, onde não há sobra, repete o último quadro.</summary>
        public double SrcNear(double t) { if (Ramp != 0) t = Math.Max(Start, Math.Min(End - 1e-3, t)); double s = SrcTime(t); if (SrcDur > 0 && t > End - 1e-6) s = Math.Min(s, SrcDur - 0.03); return Math.Max(0, s); }
        /// <summary>Velocidade naquele instante, já com a rampa.</summary>
        public double SpeedAt(double t) { return Ramp == 0 ? Speed : Math.Max(0.05, (SrcTime(t + 0.005) - SrcTime(t - 0.005)) / 0.01); }

        // Rampa: curva de 0 a 1 que sempre começa e termina no mesmo ponto, então a duração não muda.
        public int Ramp; public double RampAmt = 0.7, RampA, RampB = 1;
        public static readonly string[] Ramps = { "Constante", "Acelerar", "Desacelerar", "Câmera lenta no meio", "Impacto no meio" };
        double Raw(double u)
        {
            double a = Math.Max(0, Math.Min(0.9, RampAmt));
            switch (Ramp) { case 1: return u + a * (u * u - u); case 2: return u - a * (u * u - u); case 3: return u + a * Math.Sin(2 * Math.PI * u) / (2 * Math.PI); case 4: return u - a * Math.Sin(2 * Math.PI * u) / (2 * Math.PI); default: return u; }
        }
        double Curve(double u) { double a = Raw(RampA), b = Raw(RampB); return (Raw(RampA + u * (RampB - RampA)) - a) / Math.Max(1e-6, b - a); }

        public double Col(string k) { double v; return Color.TryGetValue(k, out v) ? v : 0; }
        public double FxAmt(string k) { double v; return Fx.TryGetValue(k, out v) ? v : 0; }

        public Clip Clone(bool newId)
        {
            Clip c = (Clip)MemberwiseClone();
            c.Color = new Dictionary<string, double>(Color); c.Fx = new Dictionary<string, double>(Fx);
            c.Keys = new Dictionary<string, List<KeyPoint>>();
            foreach (var k in Keys) c.Keys[k.Key] = k.Value.Select(x => new KeyPoint { T = x.T, V = x.V }).ToList();
            if (newId) c.Id = Guid.NewGuid().ToString("N");
            return c;
        }

        // ---- quadros-chave (T relativo ao começo do clipe) ----
        public static readonly string[] Animatable = { "X", "Y", "Scale", "Angle", "Opacity", "Volume" };
        public double Base(string p)
        {
            switch (p) { case "X": return X; case "Y": return Y; case "Scale": return Scale; case "Angle": return Angle; case "Opacity": return Opacity; default: return Volume; }
        }
        public void SetBase(string p, double v)
        {
            switch (p) { case "X": X = v; break; case "Y": Y = v; break; case "Scale": Scale = v; break; case "Angle": Angle = v; break; case "Opacity": Opacity = v; break; default: Volume = v; break; }
        }
        public bool Keyed(string p) { List<KeyPoint> l; return Keys.TryGetValue(p, out l) && l.Count > 0; }
        public double Val(string p, double t)
        {
            List<KeyPoint> l;
            if (!Keys.TryGetValue(p, out l) || l.Count == 0) return Base(p);
            double r = t - Start;
            if (r <= l[0].T) return l[0].V;
            for (int i = 1; i < l.Count; i++)
                if (r <= l[i].T)
                {
                    double f = (r - l[i - 1].T) / Math.Max(1e-6, l[i].T - l[i - 1].T); f = f * f * (3 - 2 * f);
                    return l[i - 1].V + (l[i].V - l[i - 1].V) * f;
                }
            return l[l.Count - 1].V;
        }
        /// <summary>Muda o valor: cria ou atualiza um quadro-chave se a propriedade já for animada.</summary>
        public void SetVal(string p, double v, double t) { if (Keyed(p)) PutKey(p, v, t); else SetBase(p, v); }
        public void PutKey(string p, double v, double t)
        {
            List<KeyPoint> l; if (!Keys.TryGetValue(p, out l)) Keys[p] = l = new List<KeyPoint>();
            double r = Math.Max(0, Math.Min(Dur, t - Start));
            KeyPoint k = l.FirstOrDefault(x => Math.Abs(x.T - r) < 0.02);
            if (k == null) { l.Add(new KeyPoint { T = r, V = v }); l.Sort((a, b) => a.T.CompareTo(b.T)); } else k.V = v;
        }
        public bool ToggleKey(string p, double t)
        {
            double v = Val(p, t), r = t - Start; List<KeyPoint> l;
            if (Keys.TryGetValue(p, out l) && l.RemoveAll(x => Math.Abs(x.T - r) < 0.02) > 0)
            { if (l.Count == 0) { Keys.Remove(p); SetBase(p, v); } return false; }
            PutKey(p, v, t); return true;
        }
        public void ShiftKeys(double d) { foreach (var l in Keys.Values) foreach (KeyPoint k in l) k.T += d; }
    }

    public class Track
    {
        public bool Audio, Main, Muted, Hidden, Locked;
        public List<Clip> Clips = new List<Clip>();
        public Track Clone() { Track t = (Track)MemberwiseClone(); t.Clips = Clips.Select(c => c.Clone(false)).ToList(); return t; }
        public bool Free(double a, double b, Clip except) { return !Clips.Any(c => c != except && c.Start < b - 1e-4 && c.End > a + 1e-4); }
    }

    public class MediaItem { public string Path = ""; public string Name = ""; public MediaKind Kind; public double Dur; public int W, H, Rot; public double Fps; public bool HasAudio; public string Codec = ""; }

    public class Project
    {
        public string Name = "Sem título"; /* sorteado: junta as versões de um projeto que ainda não tem arquivo */ public string Id; public int W = 1920, H = 1080; public double Fps = 30; public string Back = "#000000"; public double Volume = 1;
        public double De, Ate; /* o trecho marcado para exportar; Ate 0 é nenhum */ public bool Magnet = true; public bool AutoSize = true; /* mudar uma legenda não muda as outras */ public bool CapLoose; public Clip CapLook; /* 0 frases, 1 curtas, 2 uma palavra */ public int CapSize;
        public List<Track> Tracks = new List<Track>(); // de cima (frente) para baixo; áudio no fim
        public List<MediaItem> Media = new List<MediaItem>();
        public List<double> Markers = new List<double>();

        public static Project New() { Project p = new Project { Id = Guid.NewGuid().ToString("N") }; p.Tracks.Add(new Track { Main = true }); return p; }
        public Project Clone()
        {
            Project p = (Project)MemberwiseClone();
            p.Tracks = Tracks.Select(t => t.Clone()).ToList(); p.Media = new List<MediaItem>(Media); p.Markers = new List<double>(Markers); if (CapLook != null) p.CapLook = CapLook.Clone(false); return p;
        }
        [ScriptIgnore] public double Duration { get { double d = 0; foreach (Track t in Tracks) foreach (Clip c in t.Clips) if (!c.IsFx) d = Math.Max(d, c.End); return d; } }
        [ScriptIgnore] public bool Trecho { get { double d = Duration; return Ate > De + .04 && De < d - .04 && (De > .001 || Ate < d - .001); } }
        [ScriptIgnore] public Track Main { get { return Tracks.First(t => t.Main); } }
        [ScriptIgnore] public IEnumerable<Clip> All { get { return Tracks.SelectMany(t => t.Clips); } }
        public Clip Find(string id) { foreach (Track t in Tracks) foreach (Clip c in t.Clips) if (c.Id == id) return c; return null; }
        /// <summary>O clipe que entra em c por uma transição: precisa estar encostado antes dele, na faixa principal. Nulo quando é corte seco.</summary>
        public Clip Joint(Clip c) { return c.Cut == null ? null : Touching(c); }
        /// <summary>Os clipes da faixa principal que começam encostados no anterior: é onde cabe uma transição. Cada par é (sai, entra).</summary>
        public List<Clip[]> Seams() { List<Clip[]> r = new List<Clip[]>(); Clip a = null; foreach (Clip c in Main.Clips.OrderBy(x => x.Start)) { if (a != null && Math.Abs(a.End - c.Start) < 0.02) r.Add(new[] { a, c }); a = c; } return r; }
        public Clip Touching(Clip c) { List<Clip> l = Main.Clips; if (!l.Contains(c)) return null; foreach (Clip x in l) if (x != c && Math.Abs(x.End - c.Start) < 0.02) return x; return null; }
        /// <summary>O clipe que entra logo depois de c por uma transição.</summary>
        public Clip Next(Clip c) { foreach (Clip x in Main.Clips) if (x.Cut != null && x != c && Math.Abs(c.End - x.Start) < 0.02) return Main.Clips.Contains(c) ? x : null; return null; }
        /// <summary>Metade da duração: nunca passa do meio de nenhum dos dois clipes, para duas transições seguidas não se atropelarem.</summary>
        public static double Half(Clip a, Clip b) { return Math.Max(0.01, Math.Min(b.CutDur, Math.Min(a.Dur, b.Dur)) / 2); }
        [ScriptIgnore] public List<Clip> Caps { get { return All.Where(c => c.Cap).OrderBy(c => c.Start).ToList(); } }
        public Track TrackOf(Clip k) { return Tracks.FirstOrDefault(t => t.Clips.Contains(k)); }

        static JavaScriptSerializer Json() { return new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 64 }; }
        public string ToJson() { return Json().Serialize(this); }
        /// <param name="file">de onde veio, para achar os vídeos que estiverem ao lado</param>
        public static Project FromJson(string s, string file = null)
        {
            if (s.Length > 100000000) throw new InvalidDataException("O arquivo é grande demais para ser um projeto."); Project p = Json().Deserialize<Project>(s);
            if (p == null || p.Tracks == null || p.Tracks.Count == 0) throw new InvalidDataException("O arquivo não é um projeto do Klipa.");
            Seguro.Limpar(p, file); return p;
        }

        // ---------------- edição ----------------
        /// <summary>Acha (ou cria) uma faixa livre para o intervalo.</summary>
        public Track Place(Clip c, bool audio)
        {
            Track t;
            if (audio)
            {
                t = Tracks.FirstOrDefault(x => x.Audio && !x.Locked && x.Free(c.Start, c.End, null));
                if (t == null) Tracks.Add(t = new Track { Audio = true });
            }
            else if (c.IsFx)
            {   // efeitos têm faixa própria, logo acima do vídeo; títulos e sobreposições ficam por cima, sem mudar
                int main = Tracks.IndexOf(Main); t = null;
                for (int i = main - 1; i >= 0; i--) if (!Tracks[i].Locked && Tracks[i].Clips.Count > 0 && Tracks[i].Clips.All(x => x.IsFx) && Tracks[i].Free(c.Start, c.End, null)) { t = Tracks[i]; break; }
                if (t == null) { while (main > 0 && Tracks[main - 1].Clips.Count > 0 && Tracks[main - 1].Clips.All(x => x.IsFx)) main--; Tracks.Insert(main, t = new Track()); }
            }
            else
            {
                int main = Tracks.IndexOf(Main); t = null;
                for (int i = main - 1; i >= 0; i--) if (!Tracks[i].Locked && Tracks[i].Free(c.Start, c.End, null)) { t = Tracks[i]; break; }
                if (t == null) Tracks.Insert(0, t = new Track());
            }
            t.Clips.Add(c); return t;
        }

        /// <summary>Faixa principal sem buracos; o que está por cima acompanha o clipe de baixo.</summary>
        public void Pack()
        {
            Track m = Main; m.Clips.Sort((a, b) => a.Start.CompareTo(b.Start));
            if (!Magnet) return;
            double at = 0; var moves = new List<double[]>(); var lag = Vinculo.Folgas(this); HashSet<string> tied = new HashSet<string>(lag.Select(f => f.Id));
            foreach (Clip c in m.Clips)
            {
                if (Math.Abs(c.Start - at) > 1e-6) { moves.Add(new double[] { c.Start, c.End, at - c.Start }); c.Start = at; }
                at = c.End;
            }
            if (moves.Count == 0) return;
            foreach (Track t in Tracks) if (!t.Main && !t.Locked) foreach (Clip c in t.Clips)
                        if (!tied.Contains(c.Id)) foreach (double[] v in moves) if (c.Start >= v[0] - 1e-4 && c.Start < v[1] - 1e-4) { c.Start = Math.Max(0, c.Start + v[2]); break; }
            Vinculo.Manter(this, lag);
        }

        /// <summary>Remove faixas vazias e sobreposições dentro da mesma faixa.</summary>
        public void Tidy()
        {
            Pack(); { var lag = Vinculo.Folgas(this); List<Clip> m = Main.Clips; m.Sort((a, b) => a.Start.CompareTo(b.Start)); for (int i = 1; i < m.Count; i++) if (m[i].Start < m[i - 1].End) m[i].Start = m[i - 1].End; Vinculo.Manter(this, lag); }
            foreach (Track t in Tracks.ToList())
            {
                if (t.Main) continue; t.Clips.Sort((a, b) => a.Start.CompareTo(b.Start));
                for (int i = 1; i < t.Clips.Count; i++)
                    if (t.Clips[i].Start < t.Clips[i - 1].End - 1e-4) { Clip c = t.Clips[i], b = t.Clips[i - 1]; if (c.Cap && b.Cap) { if (c.Start - b.Start > 0.08) b.Dur = c.Start - b.Start; else t.Clips.RemoveAt(--i); continue; } t.Clips.RemoveAt(i--); Place(c, t.Audio); }
            }
            Tracks.RemoveAll(t => !t.Main && t.Clips.Count == 0); foreach (Clip c in All) if (c.Cut != null && Joint(c) == null) c.Cut = null; Vinculo.Limpar(this);
        }

        public Clip Split(Clip c, double t)
        {
            if (t <= c.Start + 0.02 || t >= c.End - 0.02) return null;
            Track tr = TrackOf(c); Clip r = c.Clone(true); double cut = t - c.Start;
            foreach (string p in c.Keys.Keys.ToList())
            {
                double v = c.Val(p, t);
                c.Keys[p].RemoveAll(k => k.T > cut); r.Keys[p].RemoveAll(k => k.T < cut);
                c.Keys[p].Add(new KeyPoint { T = cut, V = v }); r.Keys[p].Insert(0, new KeyPoint { T = cut, V = v });
            }
            r.ShiftKeys(-cut);
            double end = c.SrcTime(c.End), mid = c.SrcTime(t);
            if (c.Kind == MediaKind.Video || c.Kind == MediaKind.Audio)
            {
                r.In = mid;
                if (c.Ramp != 0) { double u = c.RampA + cut / c.Dur * (c.RampB - c.RampA); r.RampA = u; c.RampB = u; r.Speed = (end - mid) / (c.Dur - cut); c.Speed = (mid - c.In) / cut; }
            }
            else if (c.IsGif) r.In = mid;
            r.Start = t; r.Dur = c.Dur - cut; c.Dur = cut;
            c.AnimOut = 0; c.FadeOut = 0; r.AnimIn = 0; r.FadeIn = 0; r.Cut = null; Legendas.Halve(c, r, cut);
            tr.Clips.Insert(tr.Clips.IndexOf(c) + 1, r); return r;
        }

        public void SetSpeed(Clip c, double s)
        {
            s = Math.Max(0.1, Math.Min(10, s)); double f = c.Speed / s;
            c.Dur *= f; foreach (var l in c.Keys.Values) foreach (KeyPoint k in l) k.T *= f; c.Speed = s; Vinculo.Ritmo(this, c, f);
        }
    }

    /// <summary>Nomes e receitas de filtros, efeitos e animações, num lugar só.</summary>
    public static class Catalog
    {
        public static readonly string[] Filters = { "Nenhum", "Preto e branco", "Sépia", "Vintage", "Cinema", "Quente", "Frio", "Noir", "Vívido", "Desbotado", "Neon", "Pôr do sol", "Floresta",
            "Película", "Prata", "Noite", "Dourado", "Outono", "Pastel", "Cereja", "Menta", "Cyberpunk", "Instantânea", "Anos 70", "Café", "Azul e gelo", "Vermelho", "Partida", "Gelo", "Grafite", "Giz",
            "Filme frio", "Filme quente", "Fosco", "Concreto", "Rua", "Tungstênio", "Macio", "Céu escuro", "Limpo" };
        /// <summary>Filtro que veio de um arquivo .cube da pessoa. Na biblioteca a chave dele é "lut:" e o caminho.</summary>
        public const int OwnFilter = 999; /// <summary>Filtro de filtros.txt: a chave dele fica em Lut, sem caminho nenhum.</summary>
        public const int Recipe = 998;
        public static string FilterName(Clip c) { return c.Filter == Recipe ? Receitas.Name(c.Lut) : c.Filter == OwnFilter ? System.IO.Path.GetFileNameWithoutExtension(c.Lut ?? "Meu filtro") : Filters[Math.Max(0, Math.Min(c.Filter, Filters.Length - 1))]; }
        public static void SetFilter(Clip c, string id) { int n; if (id.StartsWith("lut:")) { c.Filter = OwnFilter; c.Lut = id.Substring(4); } else if (id.StartsWith("k:")) { c.Lut = id.Substring(2); c.Filter = Receitas.Has(c.Lut) ? Recipe : 0; if (c.Filter == 0) c.Lut = null; } else { int.TryParse(id, out n); c.Filter = Math.Max(0, Math.Min(Filters.Length - 1, n)); c.Lut = null; } }
        public static string NameOf(string key) { Clip c = new Clip(); SetFilter(c, key); return FilterName(c); }
        public static string FilterKey(Clip c) { return c.Filter == Recipe ? "k:" + c.Lut : c.Filter == OwnFilter ? "lut:" + c.Lut : c.Filter.ToString(); }
        /// <summary>Título e números dos filtros de cada grupo, na ordem em que aparecem.</summary>
        public static readonly string[][] FilterGroups = Receitas.Groups;
        /// <summary>Os primeiros que a pessoa vê; todos também estão no grupo deles.</summary>
        public static readonly string[] FilterBest = { "39", "k:estreia", "k:retrato400", "k:competitivo", "k:ipanema", "4", "k:noturno800", "k:tardinha", "k:heroi", "k:ouro200", "k:letreiro", "k:inimigo", "k:veludo", "k:paisagem50", "k:classico400", "k:oceano", "k:fita90", "k:pessego" };
        /// <summary>Saíram da biblioteca por serem bregas, mas continuam funcionando em projeto antigo que já usa.</summary>
        public static readonly string[] OldFilters = { "2", "10", "19", "20", "21", "24", "25", "26" }, OldEffects = { "wave", "swirl", "heat", "snow", "rain", "ember", "neon", "sketch", "dots", "poster", "kaleido" };
        public static readonly string[][] EffectGroups = Efeitos.Groups;
        public static readonly string[] EffectBest = { "camgira", "balanco3d", "explosao", "giroritmo", "zoomfoco", "drone", "batida", "focus", "halo", "bokeh", "super8", "velozes", "sol", "vhs", "persiana", "estrelas", "pintura", "cartao", "molhado", "sonho", "holograma", "nevando", "risografia", "adrenalina", "rec", "tranco" };
        // chave, nome
        public static readonly string[][] Effects = new string[][] {
            new[]{"blur","Desfoque"}, new[]{"glow","Brilho"}, new[]{"glitch","Glitch"}, new[]{"rgb","Aberração RGB"}, new[]{"shake","Tremor"}, new[]{"pixel","Pixelar"},
            new[]{"vhs","VHS"}, new[]{"mirror","Espelho"}, new[]{"fish","Olho de peixe"}, new[]{"grain","Granulado"}, new[]{"pulse","Zoom pulsante"}, new[]{"kaleido","Caleidoscópio"},
            new[]{"zoomb","Arrancada"}, new[]{"side","Borrão lateral"}, new[]{"focus","Foco no meio"}, new[]{"leak","Luz vazada"}, new[]{"rays","Raios de luz"}, new[]{"film","Filme antigo"}, new[]{"crt","TV de tubo"}, new[]{"dots","Quadrinhos"}, new[]{"poster","Pôster"},
            new[]{"neon","Contorno neon"}, new[]{"sketch","Lápis"}, new[]{"wave","Ondas"}, new[]{"swirl","Redemoinho"}, new[]{"flash","Flash"}, new[]{"snow","Neve"}, new[]{"rain","Chuva"}, new[]{"ember","Faíscas"}, new[]{"quad","Tela dividida"}, new[]{"bars","Barras pretas"}, new[]{"invert","Negativo"}, new[]{"heat","Câmera térmica"}, new[]{"night","Visão noturna"},
            new[]{"halo","Halação"}, new[]{"mist","Névoa suave"}, new[]{"anam","Anamórfico"}, new[]{"hand","Câmera na mão"}, new[]{"reed","Vidro canelado"}, new[]{"tilt","Miniatura"} }.Concat(Efeitos.All.Select(x => new[] { x.Id, x.Name })).ToArray();
        /// <summary>Força com que cada efeito entra.</summary>
        public static double Amount(string id) { Efeitos.Item own = Efeitos.Of(id); if (own != null) return own.Amt; switch (id) { case "mirror": case "invert": case "heat": case "night": case "sketch": return 1; case "neon": case "leak": case "rays": case "crt": case "film": return 0.85; case "halo": case "tilt": case "anam": return 0.75; default: return 0.6; } }
        public static string EffectName(string k) { foreach (string[] e in Effects) if (e[0] == k) return e[1]; return k; }
        public static readonly string[] Anims = { "Nenhuma", "Fade", "Da esquerda", "Da direita", "De cima", "De baixo", "Aproximar", "Afastar", "Girar", "Cortina", "Desfocar", "Clarão", "Quicar", "Digitar", "Virar", "Elástico", "Deslizar suave", "Subir suave", "Descer suave", "Carimbo", "Zoom desfocado", "Rolar", "Pêndulo", "Virar para cima", "Esticar", "Espremer", "Lâmpada", "Tremer", "Estilingue", "Estilingue de lado", "Espiral", "Zoom com clarão" };
        public static readonly string[] AnimsOut = { "Nenhuma", "Fade", "À esquerda", "À direita", "Para cima", "Para baixo", "Encolher", "Crescer", "Girar", "Cortina", "Desfocar", "Clarão", "Saltar", "Apagar", "Virar", "Elástico", "Deslizar suave", "Descer suave", "Subir suave", "Carimbo", "Zoom desfocado", "Rolar", "Pêndulo", "Virar para cima", "Esticar", "Espremer", "Lâmpada", "Tremer", "Estilingue", "Estilingue de lado", "Espiral", "Zoom com clarão" };
        /// <summary>Movimento que se repete enquanto o clipe está na tela.</summary>
        public static readonly string[] Loops = { "Nenhum", "Flutuar", "Pulsar", "Balançar", "Tremer", "Piscar", "Dançar", "Respirar", "Batida", "Vai e vem", "Girar", "Órbita", "Aproximar devagar", "Afastar devagar", "Mau contato" };
        public const int Typing = 13; // só faz sentido em texto
        // ---- transições ----
        public static bool HasCut(string id) { return id != null && Gpu.Has("T_" + id); }
        /// <summary>Título e transições de cada grupo, na ordem em que aparecem.</summary>
        public static readonly string[][] CutGroups = {
            new[]{"Suaves","Fade","FadeColor","FadeGrayscale","DefocusBlur","BokehDissolve","BloomDissolve","Overexposure","DirectionalWipe","CircleOpen","HorizontalOpen","VerticalOpen","CrossWarp"},
            new[]{"Câmera","WhipPan","WhipTilt","Cam360","CamDiagonal","CamDupla","CamCurva","CamVoo","CamGrua","CamOlhar","CamImpacto","CamCaida","CamFoco","CamExposicao","CamLente","CameraShake","LensPush","SplitDiopter","ParallaxPush","LightStreaks","Viewfinder","EyeBlink"},
            new[]{"Giros","WhipSpin","GiroDuplo","GiroRetorno","GiroQuarto","GiroZoom","GiroEspiral","GiroLente","GiroClarao","GiroEco","GiroCanto","GiroBalanco","GiroOrbita","GiroTambor","GiroQueda","TangentMotionBlur"},
            new[]{"Zoom","CrossZoom","ZoomRetorno","ZoomInfinito","ZoomVertigem","ZoomPassos","ZoomSatelite","ZoomBlocos","SimpleZoom","Fisheye","WarpSpeed","Tunnel"},
            new[]{"Montagem","LumaLuzes","LumaSombras","PainelDiagonal","Prisma","DuplaExposicao"},
            new[]{"Empurrar","PushSide","DirectionalEased","LeftRight","TopBottom","DirectionalScaled","EchoSlide","StretchSlide","Bounce","SlotReels","SplitSlideInHorizontal","SplitSlideOutVertical","CardSwipe","PopIn","FilmStrip","Comb","BandWipe","ParallaxSlices","DominoFall"},
            new[]{"Formas","ClockWipe","CircleIris","DiamondWipe","CurvedWipe","ApertureWipe","WindowSlices","KineticStripes","RingsWipe","RingSpin","Honeycomb","TruchetWipe","PolkaDotsCurtain","SlashSplit","ColorPanelWipe","CircleBurst","Capsules","LayoutGrid","Subdivide"},
            new[]{"3D","Cube","InsideCube","Doorway","Swap","Gallery","GridFlip","Prisms","BookFlip","Accordion","Runway","WallFlyby","TriangleFlip","PuzzleCube","TileShuffle","ShardPush"},
            new[]{"Glitch e TV","BadBytes","GlitchFlicker","GlitchMemories","StripDatamoshGlitch","VhsTracking","TvTurnOff","TvRoll","HorizontalHold","Hologram","Pixelize","Anaglyph","LedWall","Ascii","PixelStretch","ProgressiveLoad","SlitScan","DotMatrix","SplitFlap","StaticFade"},
            new[]{"Luz e filme","FilmBurn","FlashFade","LensFlare","LightWipe","LightRays","LightningFlash","FilmLeader","PhotoDevelop","Snapshot","StrobeToss","SlideProjector","Gels","DuotoneFade","ImpactFrames","SpeedLines","DarkAdapt","SpotlightWipe"},
            new[]{"Materiais","InkBleed","SmokeDissolve","PaperTear","Crumple","LiquidFill","WaterDrop","FrostWipe","Condensation","Quicksilver","ReededGlass","Refraction","Shatter","PaintDissolve","WatercolorDissolve","BrushWipe","SketchDissolve","Woodcut","Halftone","Disintegrate","Wind","Vaporize","Drape","FlowDissolve","GravityLens","Wormhole","Swirl","Shockwave","TileBlast"} };
        /// <summary>As primeiras que a pessoa vê; todas também estão no grupo delas.</summary>
        public static readonly string[] CutBest = { "Fade","GiroRetorno","WhipPan","GiroZoom","CrossZoom","Cam360","ZoomRetorno","CamVoo","CamImpacto","GiroLente","FadeColor","PushSide","SlashSplit","LensPush","FilmBurn","GlitchFlicker","InkBleed","Cube","ImpactFrames","Shatter","SplitDiopter","WarpSpeed","PaperTear" };
        /// <summary>1 = faz sentido trocar o lado; 2 = trocar em cima e embaixo; 3 = os dois; 0 = nas outras não mudaria nada que se note.</summary>
        public static int CutSides(string id) { return (" Cam360 CamCaida CamCurva CamDiagonal CamDupla CamLente CamVoo GiroBalanco GiroCanto GiroClarao GiroDuplo GiroEco GiroEspiral GiroLente GiroOrbita GiroQuarto GiroQueda GiroRetorno GiroZoom PainelDiagonal ZoomSatelite Accordion BookFlip BrushWipe Capsules CardSwipe ClockWipe ColorPanelWipe CrossWarp Crumple Cube DirectionalWipe Disintegrate DominoFall EchoSlide FilmBurn FlowDissolve Gallery Gels GridFlip InkBleed InsideCube KineticStripes LayoutGrid LedWall LeftRight LensFlare LensPush LightWipe ParallaxPush ParallaxSlices PixelStretch PolkaDotsCurtain Prisms PushSide PuzzleCube ReededGlass RingSpin ShardPush Shockwave SlashSplit SlitScan SlotReels SplitDiopter SplitSlideInHorizontal StretchSlide StrobeToss Swap Swirl TangentMotionBlur TriangleFlip WallFlyby WhipPan WhipSpin Wind WindowSlices Wormhole ".Contains(" " + id + " ") ? 1 : 0) | (" CamCurva CamDiagonal CamDupla CamGrua CamOlhar CamVoo GiroCanto GiroTambor Bounce BrushWipe Capsules CardSwipe CurvedWipe DirectionalEased DirectionalScaled DirectionalWipe Drape FilmBurn FilmStrip Gels GridFlip Hologram InkBleed LayoutGrid LiquidFill PolkaDotsCurtain ProgressiveLoad PuzzleCube Runway ShardPush SlideProjector Snapshot SplitSlideOutVertical TopBottom TriangleFlip TvRoll Vaporize VhsTracking WallFlyby WhipTilt ".Contains(" " + id + " ") ? 2 : 0); }
        // chave, nome
        static readonly string[][] cuts = {
            new[]{"Fade","Dissolver"}, new[]{"FadeColor","Fade com cor"}, new[]{"FadeGrayscale","Fade cinza"}, new[]{"DefocusBlur","Desfocar"}, new[]{"BokehDissolve","Bokeh"}, new[]{"BloomDissolve","Clarão"}, new[]{"Overexposure","Estouro de luz"}, new[]{"DirectionalWipe","Véu"}, new[]{"CircleOpen","Círculo macio"}, new[]{"HorizontalOpen","Abrir em faixa"}, new[]{"VerticalOpen","Abrir ao meio"}, new[]{"CrossWarp","Derreter"},
            new[]{"WhipPan","Chicote"}, new[]{"WhipTilt","Chicote vertical"}, new[]{"WhipSpin","Giro rápido"}, new[]{"CrossZoom","Zoom com rastro"}, new[]{"SimpleZoom","Mergulho"}, new[]{"CameraShake","Tremida"}, new[]{"LensPush","Lente curva"}, new[]{"Fisheye","Olho de peixe"}, new[]{"TangentMotionBlur","Rodopio"}, new[]{"LightStreaks","Rastro de luz"}, new[]{"WarpSpeed","Hipervelocidade"}, new[]{"Tunnel","Túnel"}, new[]{"SplitDiopter","Foco dividido"}, new[]{"Viewfinder","Visor"}, new[]{"EyeBlink","Piscar"}, new[]{"ParallaxPush","Passou na frente"},
            new[]{"GiroDuplo","Giro duplo"}, new[]{"GiroRetorno","Giro com retorno"}, new[]{"GiroQuarto","Quarto de volta"}, new[]{"GiroZoom","Giro com zoom"}, new[]{"GiroEspiral","Espiral"}, new[]{"GiroLente","Giro com lente"}, new[]{"GiroClarao","Giro com clarão"}, new[]{"GiroEco","Giro com rastro"}, new[]{"GiroCanto","Giro pelo canto"}, new[]{"GiroBalanco","Balanço"}, new[]{"GiroOrbita","Órbita"}, new[]{"GiroTambor","Cilindro"}, new[]{"GiroQueda","Queda livre"}, new[]{"Cam360","Panorâmica 360"}, new[]{"CamDiagonal","Chicote diagonal"}, new[]{"CamDupla","Chicote em L"}, new[]{"CamCurva","Chicote em curva"}, new[]{"CamVoo","Drone"}, new[]{"CamGrua","Grua"}, new[]{"CamOlhar","Olhar para cima"}, new[]{"CamImpacto","Impacto de câmera"}, new[]{"CamCaida","Câmera caída"}, new[]{"CamFoco","Busca de foco"}, new[]{"CamExposicao","Longa exposição"}, new[]{"CamLente","Troca de lente"}, new[]{"ZoomRetorno","Zoom com retorno"}, new[]{"ZoomInfinito","Zoom infinito"}, new[]{"ZoomVertigem","Vertigem"}, new[]{"ZoomPassos","Zoom em passos"}, new[]{"ZoomSatelite","Satélite"}, new[]{"ZoomBlocos","Zoom em blocos"}, new[]{"LumaLuzes","Pelas luzes"}, new[]{"LumaSombras","Pelas sombras"}, new[]{"PainelDiagonal","Painéis diagonais"}, new[]{"Prisma","Prisma"}, new[]{"DuplaExposicao","Dupla exposição"},
            new[]{"PushSide","Empurrar"}, new[]{"DirectionalEased","Elevador"}, new[]{"LeftRight","Cobrir"}, new[]{"TopBottom","Cobrir de baixo"}, new[]{"DirectionalScaled","Recuar e trocar"}, new[]{"EchoSlide","Eco"}, new[]{"StretchSlide","Elástico"}, new[]{"Bounce","Quicar"}, new[]{"SlotReels","Bobinas"}, new[]{"SplitSlideInHorizontal","Metades"}, new[]{"SplitSlideOutVertical","Metades em pé"}, new[]{"CardSwipe","Carta"}, new[]{"PopIn","Saltar"}, new[]{"FilmStrip","Rolo de filme"}, new[]{"Comb","Pente"}, new[]{"BandWipe","Faixas"}, new[]{"ParallaxSlices","Faixas soltas"}, new[]{"DominoFall","Dominó"},
            new[]{"ClockWipe","Relógio"}, new[]{"CircleIris","Íris"}, new[]{"DiamondWipe","Losango"}, new[]{"CurvedWipe","Curva"}, new[]{"ApertureWipe","Diafragma"}, new[]{"WindowSlices","Persiana"}, new[]{"KineticStripes","Listras curvas"}, new[]{"RingsWipe","Anéis"}, new[]{"RingSpin","Anéis girando"}, new[]{"Honeycomb","Colmeia"}, new[]{"TruchetWipe","Labirinto"}, new[]{"PolkaDotsCurtain","Bolinhas"}, new[]{"SlashSplit","Corte de lâmina"}, new[]{"ColorPanelWipe","Painéis de cor"}, new[]{"CircleBurst","Círculos de cor"}, new[]{"Capsules","Traços de cor"}, new[]{"LayoutGrid","Revista"}, new[]{"Subdivide","Mosaico"},
            new[]{"Cube","Cubo"}, new[]{"InsideCube","Canto da sala"}, new[]{"Doorway","Porta"}, new[]{"Swap","Trocar de lugar"}, new[]{"Gallery","Galeria"}, new[]{"GridFlip","Painéis girando"}, new[]{"Prisms","Placas giratórias"}, new[]{"BookFlip","Virar a página"}, new[]{"Accordion","Sanfona"}, new[]{"Runway","Tombar"}, new[]{"WallFlyby","Parede de telas"}, new[]{"TriangleFlip","Triângulos"}, new[]{"PuzzleCube","Cubo mágico"}, new[]{"TileShuffle","Embaralhar"}, new[]{"ShardPush","Lascas"},
            new[]{"BadBytes","Corrompido"}, new[]{"GlitchFlicker","Falha de sinal"}, new[]{"GlitchMemories","Falha de cor"}, new[]{"StripDatamoshGlitch","Cabo solto"}, new[]{"VhsTracking","Fita VHS"}, new[]{"TvTurnOff","Desligar a TV"}, new[]{"TvRoll","Imagem rolando"}, new[]{"HorizontalHold","Sem sincronia"}, new[]{"Hologram","Holograma"}, new[]{"Pixelize","Pixels"}, new[]{"Anaglyph","Óculos 3D"}, new[]{"LedWall","Painel de LED"}, new[]{"Ascii","Letrinhas"}, new[]{"PixelStretch","Pixels esticados"}, new[]{"ProgressiveLoad","Carregando"}, new[]{"SlitScan","Scanner"}, new[]{"DotMatrix","Portátil antigo"}, new[]{"SplitFlap","Aeroporto"}, new[]{"StaticFade","Chuvisco"},
            new[]{"FilmBurn","Filme queimado"}, new[]{"FlashFade","Flash"}, new[]{"LensFlare","Reflexo de lente"}, new[]{"LightWipe","Feixe de luz"}, new[]{"LightRays","Raios de luz"}, new[]{"LightningFlash","Relâmpago"}, new[]{"FilmLeader","Contagem"}, new[]{"PhotoDevelop","Revelar a foto"}, new[]{"Snapshot","Foto instantânea"}, new[]{"StrobeToss","Fotos na mesa"}, new[]{"SlideProjector","Slides"}, new[]{"Gels","Gelatinas"}, new[]{"DuotoneFade","Duas cores"}, new[]{"ImpactFrames","Impacto"}, new[]{"SpeedLines","Linhas de ação"}, new[]{"DarkAdapt","Luz apagada"}, new[]{"SpotlightWipe","Lanterna"},
            new[]{"InkBleed","Tinta"}, new[]{"SmokeDissolve","Fumaça"}, new[]{"PaperTear","Papel rasgado"}, new[]{"Crumple","Papel amassado"}, new[]{"LiquidFill","Encher de água"}, new[]{"WaterDrop","Gota"}, new[]{"FrostWipe","Gelo"}, new[]{"Condensation","Vidro embaçado"}, new[]{"Quicksilver","Mercúrio"}, new[]{"ReededGlass","Vidro canelado"}, new[]{"Refraction","Vidro grosso"}, new[]{"Shatter","Vidro quebrado"}, new[]{"PaintDissolve","Pinceladas"}, new[]{"WatercolorDissolve","Aquarela"}, new[]{"BrushWipe","Pincel"}, new[]{"SketchDissolve","Esboço"}, new[]{"Woodcut","Gravura"}, new[]{"Halftone","Retícula"}, new[]{"Disintegrate","Virar pó"}, new[]{"Wind","Vento"}, new[]{"Vaporize","Vapor"}, new[]{"Drape","Pano"}, new[]{"FlowDissolve","Correnteza"}, new[]{"GravityLens","Buraco negro"}, new[]{"Wormhole","Portal"}, new[]{"Swirl","Redemoinho"}, new[]{"Shockwave","Onda de choque"}, new[]{"TileBlast","Explosão"} };
        public static string CutName(string id) { foreach (string[] c in cuts) if (c[0] == id) return c[1]; return "Transição"; }
        /// <summary>Cor de fábrica das transições que têm cor; nulo nas outras.</summary>
        public static string CutInk(string id)
        {
            switch (id) { case "FadeColor": return "#000000"; case "FlashFade": return "#FFFFFF"; case "ColorPanelWipe": case "CircleBurst": case "Capsules": return "#D9DDE1"; case "LayoutGrid": return "#E5443B"; case "DuotoneFade": return "#FF739E"; case "ImpactFrames": return "#F21A29"; case "LightWipe": return "#FFDBA8"; case "LensFlare": return "#5999FF"; case "Hologram": return "#33BFFF"; default: return null; }
        }
        /// <summary>Cria a caixinha de um filtro ("filter") ou efeito ("effect").</summary>
        public static Clip Fx(string kind, string id)
        {
            Clip c = new Clip { Kind = MediaKind.Effect, Dur = 3, Fit = FitMode.Preencher };
            if (kind == "filter") { SetFilter(c, id); if (c.Filter == 0) c.Filter = 1; c.Name = FilterName(c); } else { c.Fx[id] = Amount(id); c.Name = EffectName(id); }
            return c;
        }
        // chave, nome, mínimo
        public static readonly string[][] Colors = {
            new[]{"exp","Exposição","-1"}, new[]{"con","Contraste","-1"}, new[]{"sat","Saturação","-1"}, new[]{"vib","Vibração","-1"}, new[]{"temp","Temperatura","-1"}, new[]{"tint","Matiz","-1"},
            new[]{"high","Luzes","-1"}, new[]{"shad","Sombras","-1"}, new[]{"hue","Girar cores","-1"}, new[]{"fade","Filme lavado","0"}, new[]{"sharp","Nitidez","0"}, new[]{"vig","Vinheta","0"} };
    }

    /// <summary>Filtros .cube, o formato aberto que os programas de cor trocam entre si.</summary>
    public static class CubeFile
    {
        public static string Dir { get { return System.IO.Path.Combine(Log.Dir, "Filtros"); } }
        public static List<string> Mine() { try { return System.IO.Directory.Exists(Dir) ? System.IO.Directory.GetFiles(Dir, "*.cube").OrderBy(f => f, StringComparer.CurrentCultureIgnoreCase).ToList() : new List<string>(); } catch (System.IO.IOException) { return new List<string>(); } }
        /// <summary>Confere o arquivo e guarda uma cópia, para o filtro continuar existindo se a pasta de downloads for limpa.</summary>
        public static string Import(string path)
        {
            int n; byte[] a = Strip(path, out n); System.IO.Directory.CreateDirectory(Dir); string name = System.IO.Path.GetFileNameWithoutExtension(path), to = System.IO.Path.Combine(Dir, name + ".cube"); for (int i = 2; System.IO.File.Exists(to); i++) { int m; try { if (Strip(to, out m).SequenceEqual(a)) return to; } catch (FormatException) { } to = System.IO.Path.Combine(Dir, name + " " + i + ".cube"); } System.IO.File.Copy(path, to); return to;
        }
        /// <summary>Lê o .cube e devolve N quadros de N x N lado a lado, em RGBA. Arquivo só de curvas (1D) vira cubo também.</summary>
        public static byte[] Strip(string path, out int n)
        {
            if (new System.IO.FileInfo(path).Length > 60000000) throw new FormatException("o arquivo é grande demais para ser um filtro."); int size = 0; bool flat = false; List<float> v = new List<float>(); float[] lo = { 0, 0, 0 }, hi = { 1, 1, 1 }; System.Globalization.CultureInfo inv = System.Globalization.CultureInfo.InvariantCulture; char[] gap = { ' ', '\t' };
            foreach (string raw in System.IO.File.ReadLines(path))
            {
                string l = raw.Trim(); if (l.Length == 0 || l[0] == '#') continue; string[] w = l.Split(gap, StringSplitOptions.RemoveEmptyEntries); char f = w[0][0];
                if (f == '-' || f == '+' || f == '.' || char.IsDigit(f)) { if (w.Length < 3) continue; for (int i = 0; i < 3; i++) { float x; if (!float.TryParse(w[i], System.Globalization.NumberStyles.Float, inv, out x)) throw new FormatException("há uma linha que não dá para ler."); v.Add(x); } continue; }
                if (w[0] == "LUT_3D_SIZE" || w[0] == "LUT_1D_SIZE") { flat = w[0] == "LUT_1D_SIZE"; if (w.Length < 2 || !int.TryParse(w[1], out size)) size = 0; }
                else if ((w[0] == "DOMAIN_MIN" || w[0] == "DOMAIN_MAX") && w.Length > 3) for (int i = 0; i < 3; i++) float.TryParse(w[i + 1], System.Globalization.NumberStyles.Float, inv, out (w[0] == "DOMAIN_MIN" ? lo : hi)[i]);
            }
            long need = flat ? size : (long)size * size * size; if (size < 2 || size > (flat ? 65536 : 256) || v.Count < need * 3) throw new FormatException("não parece um filtro .cube completo.");
            n = flat ? 33 : Math.Min(64, size); byte[] o = new byte[n * n * n * 4]; Func<int, double, int, double> curve = (i, x, ch) => { double p = Math.Max(0, Math.Min(1, x)) * (size - 1); int a = (int)p, b = Math.Min(size - 1, a + 1); return v[a * 3 + ch] + (v[b * 3 + ch] - v[a * 3 + ch]) * (p - a); };
            for (int b = 0; b < n; b++) for (int g = 0; g < n; g++) for (int r = 0; r < n; r++)
            {
                int at = (g * n * n + b * n + r) * 4; double[] q = { (double)r / (n - 1), (double)g / (n - 1), (double)b / (n - 1) }; for (int i = 0; i < 3; i++) q[i] = hi[i] > lo[i] ? (q[i] - lo[i]) / (hi[i] - lo[i]) : q[i];
                for (int ch = 0; ch < 3; ch++) { double x; if (flat) x = curve(0, q[ch], ch); else if (n == size && lo.All(z => z == 0) && hi.All(z => z == 1)) x = v[((b * size + g) * size + r) * 3 + ch]; else x = Mix(v, size, q, ch); o[at + ch] = (byte)Math.Max(0, Math.Min(255, x * 255 + 0.5)); } o[at + 3] = 255;
            }
            return o;
        }
        static double Mix(List<float> v, int s, double[] q, int ch)
        {
            double t = 0; int[] a = new int[3]; double[] f = new double[3]; for (int i = 0; i < 3; i++) { double p = Math.Max(0, Math.Min(1, q[i])) * (s - 1); a[i] = Math.Min(s - 2, (int)p); f[i] = p - a[i]; }
            for (int k = 0; k < 8; k++) { int r = a[0] + (k & 1), g = a[1] + (k >> 1 & 1), b = a[2] + (k >> 2); t += v[((b * s + g) * s + r) * 3 + ch] * ((k & 1) == 1 ? f[0] : 1 - f[0]) * ((k & 2) == 2 ? f[1] : 1 - f[1]) * ((k & 4) == 4 ? f[2] : 1 - f[2]); } return t;
        }
    }
}

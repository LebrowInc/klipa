// Estado do editor: ajustes, projeto aberto, seleção, desfazer e comandos. A tela só mostra e chama isto.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Threading;

namespace Klipa
{
    public sealed class Editor
    {
        public Project P = Project.New(); public Settings S; public Player Player; public readonly HashSet<string> Sel = new HashSet<string>(); public string FilePath; public bool Dirty;
        public event Action Changed, SelectionChanged, TimeChanged, MediaChanged, FileChanged; public event Action<string, bool> Notice;
        sealed class Snap { public Project P; public string Key; public DateTime At; } readonly List<Snap> undo = new List<Snap>(), redo = new List<Snap>(); Project before; List<Clip> clipboard = new List<Clip>(); double clipAt;
        double time;

        public Editor(Settings s) { S = s; Seguro.Casa = s.Servers; Player = new Player(s.Hw, s.Quality); Player.SetProject(P); }
        public double Time { get { return time; } }
        // ---- experimentar antes de pôr: mostra na prévia sem mexer no projeto ----
        public Clip Trial; public string TrialKey = ""; public event Action TrialChanged; double rangeEnd = -1, rangeBack; public bool Showing { get { return rangeEnd >= 0; } }
        string trialSeam; void Send() { Project q = P.Clone(); if (Trial != null && trialSeam == null) q.Place(Trial.Clone(false), false); if (Trial != null && trialSeam != null) { Clip x = q.Find(trialSeam); if (x != null) Dress(x, TrialKey.Substring(4)); } if (rangeEnd >= 0) q.Volume = 0; Player.SetProject(q); }
        /// <summary>Toca só um pedaço, sem som, e devolve a agulha para onde estava.</summary>
        public void ShowRange(double a, double b) { if (rangeEnd < 0) { if (Player.Playing) Player.Pause(); rangeBack = time; } else Player.Pause(); rangeEnd = Math.Min(b, P.Duration); a = Math.Max(0, Math.Min(a, rangeEnd - 0.05)); Send(); Player.Seek(a); SetTime(a, false); Player.Play(); }
        void StopRange(bool back) { if (rangeEnd < 0) return; rangeEnd = -1; Player.Pause(); if (back) SetTime(rangeBack, true); }
        /// <summary>Chamado a cada batida da janela: encerra o pedaço quando ele acaba.</summary>
        public void Pump() { if (rangeEnd >= 0 && (!Player.Playing || time >= rangeEnd - 0.02)) { StopRange(true); Send(); } }
        public Clip MakeFx(string kind, string id, double t)
        {
            double d = P.Duration; if (d <= 0) return null; Clip c = Catalog.Fx(kind, id); Clip m = P.Main.Clips.FirstOrDefault(x => t >= x.Start - 1e-4 && t < x.End - 1e-4) ?? P.Main.Clips.LastOrDefault();
            if (kind == "filter" && m != null) { c.Start = m.Start; c.Dur = m.Dur; } else { c.Start = Math.Max(0, Math.Min(t, d - 1)); c.Dur = Math.Max(0.1, Math.Min(3, d - c.Start)); } return c;
        }
        public void Try(string kind, string id)
        {
            if (kind == "cut") { TryCut(id); return; } trialSeam = null; double t = rangeEnd >= 0 ? rangeBack : time; Clip c = MakeFx(kind, id, t); if (c == null) { Say("Ponha um vídeo na linha do tempo primeiro.", false); return; } Trial = c; TrialKey = kind + "|" + id; double a = Math.Max(c.Start, Math.Min(t, c.End - 1.2)); ShowRange(a, Math.Min(c.End, a + 3)); if (TrialChanged != null) TrialChanged();
        }
        public void EndTrial() { if (Trial == null) return; Trial = null; trialSeam = null; TrialKey = ""; StopRange(true); Send(); if (TrialChanged != null) TrialChanged(); }
        /// <summary>Uma seta, forma ou área, já escolhida e pronta para arrastar na tela.</summary>
        public void AddForma(string kind, string id, double t) { Clip c = kind == "area" ? Formas.Area(P, id) : Formas.Forma(P, id); double end = P.Duration; if (kind == "area" && end <= 0) { Say("Ponha um vídeo na linha do tempo primeiro.", false); return; } if (end > 0 && t > end - .2) t = Math.Max(0, end - c.Dur); if (kind == "area") c.Dur = Math.Min(c.Dur, Math.Max(.2, end - t)); c.Start = t; AddClip(c, false); }
        public void AddFx(string kind, string id, double t) { if (kind == "cut") { AddCut(id, trialSeam != null && TrialKey == "cut|" + id ? P.Find(trialSeam) : SeamClip ?? NearSeam(t)); return; } Clip c = Trial != null && TrialKey == kind + "|" + id ? Trial : MakeFx(kind, id, t); if (c == null) { Say("Ponha um vídeo na linha do tempo primeiro.", false); return; } AddClip(c.Clone(true), false); }

        // ---- transições: moram na emenda, guardadas no clipe que entra ----
        /// <summary>Emenda escolhida na linha do tempo (o clipe que entra por ela).</summary>
        public string Seam; public Clip SeamClip { get { Clip c = Seam == null ? null : P.Find(Seam); return c != null && P.Joint(c) != null ? c : null; } }
        public void SelectSeam(string id) { Sel.Clear(); Seam = id; if (SelectionChanged != null) SelectionChanged(); }
        public Clip NearSeam(double t) { Clip[] s = P.Seams().OrderBy(x => Math.Abs(x[1].Start - t)).FirstOrDefault(); return s == null ? null : s[1]; }
        const string NoSeam = "A transição fica entre dois clipes.";
        /// <summary>Trocar de transição guarda a duração; a cor e o sentido voltam ao de fábrica da nova.</summary>
        static void Dress(Clip c, string id) { if (c.Cut == id) return; if (c.Cut == null) c.CutDur = 0.8; c.Cut = id; c.CutFlip = 0; c.CutInk = null; }
        void TryCut(string id)
        {
            Clip c = SeamClip ?? NearSeam(rangeEnd >= 0 ? rangeBack : time); if (c == null) { Say(NoSeam, false); return; } Trial = new Clip { Kind = MediaKind.Effect, Name = Catalog.CutName(id) }; trialSeam = c.Id; TrialKey = "cut|" + id; ShowCut(c, c.Cut == null ? 0.8 : c.CutDur); if (TrialChanged != null) TrialChanged();
        }
        void ShowCut(Clip c, double dur) { double h = Math.Min(dur, Math.Min(c.Dur, P.Touching(c).Dur)) / 2; ShowRange(c.Start - h - 0.45, c.Start + h + 0.45); }
        /// <summary>Toca a emenda escolhida.</summary>
        public void ShowSeam() { Clip c = SeamClip; if (c != null) ShowCut(c, c.CutDur); }
        public void AddCut(string id, Clip c) { if (c == null || P.Touching(c) == null) { Say(NoSeam, false); return; } if (P.Main.Locked) { Say("A faixa do vídeo está travada.", false); return; } string k = c.Id; Edit(delegate { Dress(P.Find(k), id); }); SelectSeam(k); }
        /// <summary>A mesma transição em todas as emendas; vindo de uma já pronta, leva a duração, o sentido e a cor dela.</summary>
        public void CutAll(string id, Clip from)
        {
            List<Clip[]> s = P.Seams(); if (s.Count == 0) { Say(NoSeam, false); return; } if (P.Main.Locked) { Say("A faixa do vídeo está travada.", false); return; } Edit(delegate { foreach (Clip[] x in P.Seams()) { Clip c = x[1]; Dress(c, id); if (from != null) { c.CutDur = from.CutDur; c.CutFlip = from.CutFlip; c.CutInk = from.CutInk; } } }); Say(s.Count == 1 ? "Transição posta no único corte do vídeo." : "Transição posta nos " + s.Count + " cortes.", false);
        }
        public void DropCut() { Clip c = SeamClip; if (c == null || P.Main.Locked) return; Edit(delegate { P.Find(c.Id).Cut = null; }); SelectSeam(null); }

        string voices = ""; int retry;
        /// <summary>Pede a voz separada do que o projeto usa e ainda não tem, começando pela agulha.</summary>
        void Voices() { List<VozFila.Pedido> l = VozFila.Of(P, time); string k = l.Count == 0 ? "" : retry + "|" + (int)(time / 5) + "|" + string.Join("|", l.Select(x => x.Path + x.Track + " " + (int)x.A + " " + (int)x.B)); if (k == voices) return; voices = k; VozFila.Later(l); }
        /// <summary>Quanto da voz deste clipe já está separado, de 0 a 1; -1 se não deu certo.</summary>
        /// <summary>Quanto da fala já foi achada, para a música saber quando abaixar; -1 se nada pôde ser ouvido e 2 se ninguém fala no projeto.</summary>
        public double Talking() { List<Clip> l = Falado.Quem(P); return l.Count == 0 ? 2 : VozFila.Part(l.SelectMany(c => VozFila.Of(c, true))); }
        public double Voicing(Clip c) { return VozFila.Part(VozFila.Of(c)); }
        /// <summary>0 som como veio, 1 só a voz, 2 som de estúdio.</summary>
        public void SetVoice(IEnumerable<Clip> l, int mode) { List<string> ids = l.Select(c => c.Id).ToList(); foreach (Clip c in l) { VozFeita v = VozFeita.Of(c.Path, c.Sound); if (v != null) v.Error = null; } retry++; Edit(delegate { foreach (string i in ids) P.Find(i).Voz = mode; }); }
        public void SetTime(double t, bool seek) { time = Math.Max(0, t); if (seek) { Player.Seek(time); if (voices != "") Voices(); } if (TimeChanged != null) TimeChanged(); }
        public void Seek(double t) { if (rangeEnd >= 0) { StopRange(false); Send(); } SetTime(Math.Max(0, Math.Min(Math.Max(P.Duration, 0), t)), true); }
        // ---- o trecho que vai ser exportado ----
        public void Range(bool start) { double t = time, d = P.Duration; if (d <= 0) return; if (start ? t >= d - .04 : t <= .04) { Say(start ? "O começo precisa vir antes do fim do vídeo." : "O fim precisa vir depois do começo do vídeo.", false); return; } Edit(delegate { bool had = P.Trecho; if (start) { P.De = t; if (!had || P.Ate <= t + .04) P.Ate = d; } else { P.Ate = t; if (!had || P.De >= t - .04) P.De = 0; } }); }
        public void SetRange(double a, double b) { Edit("trecho", delegate { P.De = Math.Max(0, a); P.Ate = b; }); }
        public void NoRange() { if (P.Ate > 0) Edit(delegate { P.De = P.Ate = 0; }); }
        public double Frame { get { return 1 / P.Fps; } }
        public double Snapped(double t) { return Math.Round(t * P.Fps) / P.Fps; }
        public void Say(string s, bool error) { if (Notice != null) Notice(s, error); }

        // ---- desfazer: sem limite de passos ----
        void Notify() { Dirty = true; StopRange(true); bool had = Trial != null; Trial = null; trialSeam = null; TrialKey = ""; Player.SetProject(P.Clone()); Voices(); Sel.RemoveWhere(i => P.Find(i) == null); if (Seam != null && SeamClip == null) Seam = null; if (Changed != null) Changed(); if (had && TrialChanged != null) TrialChanged(); }
        void Push(Project p, string key) { undo.Add(new Snap { P = p, Key = key, At = DateTime.UtcNow }); redo.Clear(); }
        public void Edit(Action a) { Edit(null, a); }
        /// <param name="key">Edições seguidas com a mesma chave (arrastar um controle) viram um passo só.</param>
        public void Edit(string key, Action a)
        {
            Snap l = undo.Count > 0 ? undo[undo.Count - 1] : null; if (key == null || l == null || l.Key != key || (DateTime.UtcNow - l.At).TotalSeconds > 1.2) Push(P.Clone(), key); else l.At = DateTime.UtcNow;
            a(); Settle(undo[undo.Count - 1].P); Notify();
        }
        void Settle(Project was) { P.Pack(); Legendas.Follow(was, P); P.Tidy(); Legendas.Refit(was, P); Legendas.Fix(P); }
        public void Begin() { before = P.Clone(); }
        public void Live() { Notify(); }
        public Project Before { get { return before; } }
        public void End(bool changed) { if (before == null) return; Project b = before; before = null; if (changed) { Push(b, null); Settle(b); Notify(); } }
        public void Cancel() { if (before == null) return; P = before; before = null; Notify(); }
        public bool CanUndo { get { return undo.Count > 0; } } public bool CanRedo { get { return redo.Count > 0; } }
        public void Undo() { Swap(undo, redo); } public void Redo() { Swap(redo, undo); }
        void Swap(List<Snap> from, List<Snap> to) { if (from.Count == 0 || before != null) return; Snap s = from[from.Count - 1]; from.RemoveAt(from.Count - 1); to.Add(new Snap { P = P }); List<MediaItem> m = P.Media; P = s.P; P.Media = m; Notify(); if (SelectionChanged != null) SelectionChanged(); if (time > P.Duration) Seek(P.Duration); }

        // ---- seleção ----
        public void Select(string id, bool add) { Seam = null; if (!add) Sel.Clear(); if (id != null) { bool off = add && Sel.Contains(id); foreach (string i in Turma(id)) if (off) Sel.Remove(i); else Sel.Add(i); } if (SelectionChanged != null) SelectionChanged(); }
        public void SelectMany(IEnumerable<string> ids) { Seam = null; Sel.Clear(); foreach (string i in ids) Sel.Add(i); if (SelectionChanged != null) SelectionChanged(); }
        /// <summary>O clipe e os do mesmo grupo.</summary>
        IEnumerable<string> Turma(string id) { Clip c = P.Find(id); return c == null || c.Grupo == null ? new[] { id } : P.All.Where(x => x.Grupo == c.Grupo).Select(x => x.Id).ToArray(); }
        /// <summary>Só este, mesmo que ele esteja num grupo.</summary>
        public void Only(string id) { SelectMany(new[] { id }); }
        public void SelectAlso(IEnumerable<string> ids) { SelectMany(ids.SelectMany(Turma).Distinct().ToList()); }
        List<Clip> Free_ { get { return Vinculo.Com(P, Selected.Where(c => !P.TrackOf(c).Locked)); } }
        public bool Linked { get { List<Clip> s = Selected; return s.Count > 0 && s[0].Liga != null && s.All(c => c.Liga == s[0].Liga); } }
        public bool Grouped { get { List<Clip> s = Selected; return s.Count > 0 && s[0].Grupo != null && s.All(c => c.Grupo == s[0].Grupo); } }
        /// <summary>Prende o áudio ao vídeo, ou solta. Com um clipe só escolhido, acha o par dele.</summary>
        public void Link()
        {
            List<Clip> s = Selected.Where(c => !P.TrackOf(c).Locked).ToList(); if (Linked) { Edit(delegate { foreach (Clip c in Vinculo.Com(P, s)) c.Liga = null; }); if (SelectionChanged != null) SelectionChanged(); Say("Desvinculados.", false); return; }
            if (s.Count == 1) { Clip k = Vinculo.Par(P, s[0]); if (k != null) s.Add(k); } if (s.Count < 2) { Say("Selecione o vídeo e o áudio.", false); return; } int n = 0; Edit(delegate { n = Vinculo.Vincular(P, s); }); if (SelectionChanged != null) SelectionChanged(); Say(n == 0 ? "Nada para vincular aqui." : n == 1 ? "Vinculados." : n + " vídeos vinculados ao áudio.", false);
        }
        public void Group()
        {
            if (Grouped) { Ungroup(); return; } List<Clip> s = Vinculo.Com(P, Selected); if (s.Count < 2) { Say("Selecione dois clipes ou mais.", false); return; } string g = Guid.NewGuid().ToString("N"); Edit(delegate { foreach (Clip c in s) c.Grupo = g; }); SelectMany(s.Select(c => c.Id).ToList()); Say("Agrupados.", false);
        }
        public void Ungroup() { List<Clip> s = Selected.Where(c => c.Grupo != null).ToList(); if (s.Count == 0) return; HashSet<string> g = new HashSet<string>(s.Select(c => c.Grupo)); Edit(delegate { foreach (Clip c in P.All) if (c.Grupo != null && g.Contains(c.Grupo)) c.Grupo = null; }); if (SelectionChanged != null) SelectionChanged(); Say("Desagrupados.", false); }
        public List<Clip> Selected { get { return P.All.Where(c => Sel.Contains(c.Id)).ToList(); } }
        public Clip One { get { List<Clip> s = Selected; return s.Count == 1 ? s[0] : null; } }
        /// <summary>Clipe selecionado ou, sem seleção, o que está na tela agora.</summary>
        public Clip Focus { get { Clip c = Selected.FirstOrDefault(x => x.Pic); if (c != null) return c; foreach (Track t in P.Tracks) if (!t.Audio && !t.Hidden) foreach (Clip k in t.Clips) if (k.Pic && time >= k.Start && time < k.End) return k; return null; } }

        // ---- arquivos ----
        public MediaItem Import(string path)
        {
            MediaItem m = P.Media.FirstOrDefault(x => string.Equals(x.Path, path, StringComparison.OrdinalIgnoreCase)); if (m != null) return m; m = MediaFile.Probe(path); P.Media.Add(m); Dirty = true;
            if (S.AutoProxy && Proxy.Worth(m)) Proxy.Make(m); if (MediaChanged != null) MediaChanged(); return m;
        }
        /// <summary>Põe na lista de mídia arquivos que já foram abertos. O que já estava lá não repete.</summary>
        public void Take(List<MediaItem> l)
        {
            bool saw = false; foreach (MediaItem m in l) { saw |= Seguro.Conhecer(m.Path); if (P.Media.Any(x => string.Equals(x.Path, m.Path, StringComparison.OrdinalIgnoreCase))) continue; P.Media.Add(m); Dirty = true; if (S.AutoProxy && Proxy.Worth(m)) Proxy.Make(m); } if (saw) S.Save(); if (l.Count > 0 && MediaChanged != null) MediaChanged();
        }
        /// <summary>Muda a cada projeto aberto ou novo.</summary>
        public int Opened { get; private set; }
        /// <summary>Quem abre arquivos sem travar a janela. Quem usa o Editor sem janela fica com o jeito direto.</summary>
        public Action<string[], Action<List<MediaItem>>> Bring;
        public void Fetch(string[] f, Action<List<MediaItem>> then) { if (Bring != null) Bring(f, then); else then(ImportAll(f)); }
        /// <summary>Um filtro .cube da pessoa acabou de ser guardado.</summary>
        public event Action<string> FilterAdded;
        public List<MediaItem> ImportAll(IEnumerable<string> paths)
        {
            var r = new List<MediaItem>(); var files = new List<string>(); foreach (string p in paths) { if (Directory.Exists(p)) files.AddRange(Directory.GetFiles(p).Where(MediaFile.Known).OrderBy(x => x, StringComparer.CurrentCultureIgnoreCase)); else files.Add(p); }
            foreach (string f in files) try { if (f.EndsWith(".cube", StringComparison.OrdinalIgnoreCase)) { string to = CubeFile.Import(f); if (FilterAdded != null) FilterAdded("lut:" + to); Say("Filtro guardado: " + Path.GetFileNameWithoutExtension(to), false); continue; } Known(f); r.Add(Import(f)); } catch (Exception e) { Log.Write("importar " + Path.GetExtension(f), e); Say(Path.GetFileName(f) + ": " + e.Message, true); } return r;
        }
        public static Clip FromMedia(MediaItem m) { return new Clip { Kind = m.Kind, Path = m.Path, Name = m.Name, Dur = m.Kind != MediaKind.Image ? Math.Max(0.04, m.Dur) : m.Dur > 0 ? m.Dur * Math.Max(1, Math.Ceiling(3 / m.Dur)) /* GIF curto entra repetido, sempre em voltas inteiras */ : 4, SrcDur = m.Kind == MediaKind.Image ? 0 : m.Dur, SrcW = m.W, SrcH = m.H, Rot = m.Rot, HasAudio = m.HasAudio }; }
        void Adapt(MediaItem m) { if (P.AutoSize && m.Kind == MediaKind.Video && !P.All.Any(c => c.Kind == MediaKind.Video)) { P.AutoSize = false; int a = m.W, b = m.H; double k = Math.Min(1, 3840.0 / Math.Max(a, b)); P.W = (int)(a * k / 2) * 2; P.H = (int)(b * k / 2) * 2; if (m.Fps > 1) P.Fps = m.Fps > 50 ? 60 : m.Fps > 27 ? 30 : m.Fps > 24.5 ? 25 : 24; } }
        /// <summary>Coloca mídias na linha do tempo a partir de t; "track" nulo = faixa principal ou a primeira de som.</summary>
        public void AddMedia(IEnumerable<MediaItem> items, double t, Track track, bool above)
        {
            List<MediaItem> l = items.ToList(); if (l.Count == 0) return; var ids = new List<string>();
            Edit(delegate
            {
                double at = Math.Max(0, t); foreach (MediaItem m in l)
                {
                    Adapt(m); Clip c = FromMedia(m); c.Start = at; ids.Add(c.Id);
                    if (m.Kind == MediaKind.Audio) { if (track != null && track.Audio && !track.Locked && P.Tracks.Contains(track) && track.Free(c.Start, c.End, null)) track.Clips.Add(c); else P.Place(c, true); }
                    else if (above) P.Place(c, false); else if (track != null && !track.Audio && !track.Main && track.Free(c.Start, c.End, null)) track.Clips.Add(c); else InsertMain(c);
                    at = c.End;
                }
            }); SelectMany(ids);
        }
        public void InsertMain(Clip c)
        {
            Track m = P.Main; Clip hit = m.Clips.FirstOrDefault(x => x != c && c.Start > x.Start + 1e-4 && c.Start < x.End - 1e-4); if (hit != null) c.Start = c.Start < (hit.Start + hit.End) / 2 ? hit.Start - 1e-4 : hit.End - 1e-4; if (P.Magnet && hit == null && m.Clips.Count > 0 && c.Start > m.Clips.Max(x => x.End)) c.Start = m.Clips.Max(x => x.End);
            Clip same = m.Clips.FirstOrDefault(x => x != c && Math.Abs(x.Start - c.Start) < 1e-3); if (same != null) c.Start = same.Start - 1e-4; if (!m.Clips.Contains(c)) m.Clips.Add(c); m.Clips.Sort((a, b) => a.Start.CompareTo(b.Start)); if (c.Start < 0 && !P.Magnet) c.Start = 0;
        }
        public Clip AddClip(Clip c, bool audio) { Edit(delegate { P.Place(c, audio); }); Select(c.Id, false); return c; }

        // ---- comandos ----
        public void Split()
        {
            List<Clip> s = P.All.Where(c => time > c.Start + 0.02 && time < c.End - 0.02 && !P.TrackOf(c).Locked).ToList(); List<Clip> k = s.Where(c => Sel.Contains(c.Id)).ToList(); if (k.Count == 0) { k = s.Where(c => P.TrackOf(c).Main).ToList(); if (k.Count == 0) k = s; } if (k.Count == 0) { Say("Não há clipe na agulha.", false); return; }
            /* parada em cima de outro corte, corta exatamente nele; senão, no quadro mais perto */ double at = P.All.Any(c => Math.Abs(c.Start - time) < 1e-4 || Math.Abs(c.End - time) < 1e-4) ? time : Snapped(time); var ids = new List<string>(); if (k.Any(c => at <= c.Start + 0.02 || at >= c.End - 0.02)) at = time; Edit(delegate { foreach (KeyValuePair<Clip, Clip> x in Vinculo.Cortar(P, k, at)) if (k.Contains(x.Key)) ids.Add(x.Value.Id); }); SelectMany(ids);
        }
        public void TrimTo(bool left)
        {
            Clip c = Selected.FirstOrDefault(x => time > x.Start && time < x.End) ?? P.Main.Clips.FirstOrDefault(x => time > x.Start && time < x.End); if (c == null || P.TrackOf(c).Locked) return; double t = time, go = c.Start; Clip lead = Vinculo.Com(P, new[] { c }).FirstOrDefault(x => P.TrackOf(x).Main); bool wasMain = lead != null; if (wasMain) go = lead.Start;
            Edit(delegate
            {
                var two = Vinculo.Cortar(P, new[] { c }, t); if (!two.ContainsKey(c)) return; if (!left) { foreach (Clip r in two.Values) P.TrackOf(r).Clips.Remove(r); return; }
                foreach (KeyValuePair<Clip, Clip> x in two) { Clip o = x.Key, r = x.Value; r.AnimIn = o.AnimIn; r.FadeIn = o.FadeIn; r.Cut = o.Cut; P.TrackOf(o).Clips.Remove(o); } var lag = Vinculo.Folgas(P); if (P.Magnet) foreach (KeyValuePair<Clip, Clip> x in two) if (P.TrackOf(x.Value).Main) x.Value.Start = x.Key.Start; Vinculo.Manter(P, lag);
            }); if (left && P.Magnet && wasMain) Seek(go);
        }
        public void Delete(bool ripple)
        {
            if (Sel.Count == 0 && SeamClip != null) { DropCut(); return; }
            List<Clip> s = Free_; if (s.Count == 0) return;
            Edit(delegate { var lag = Vinculo.Folgas(P); foreach (Clip c in s) { Track t = P.TrackOf(c); t.Clips.Remove(c); if (ripple && !(t.Main && P.Magnet)) foreach (Clip x in t.Clips) if (x.Start >= c.End - 1e-4) x.Start -= c.Dur; } Vinculo.Manter(P, lag); }); Select(null, false); if (time > P.Duration) Seek(P.Duration);
        }
        public void Copy() { clipboard = Vinculo.Com(P, Selected).Select(c => c.Clone(true)).ToList(); if (clipboard.Count > 0) clipAt = clipboard.Min(c => c.Start); }
        public void Cut() { Copy(); Delete(false); }
        public void Paste() { if (clipboard.Count == 0) return; PasteAt(clipboard, time); }
        void PasteAt(List<Clip> l, double at) { double o = l.Min(c => c.Start); var ids = new List<string>(); Edit(delegate { List<Clip> now = l.Select(k => { Clip c = k.Clone(true); c.Cut = null; c.Start = at + k.Start - o; return c; }).ToList(); Vinculo.Outros(now); var lag = Vinculo.Folgas(P, now); foreach (Clip c in now) { if (now.Count == 1 || c.Liga == null || !lag.Any(f => f.Id == c.Id)) ids.Add(c.Id); if (c.Kind == MediaKind.Audio) P.Place(c, true); else if (!c.Pic || P.Main.Clips.Any(x => x.Start < c.End && x.End > c.Start) && !P.Magnet) P.Place(c, false); else InsertMain(c); } Vinculo.Manter(P, lag); }); SelectMany(ids); }
        public void Duplicate() { List<Clip> s = Vinculo.Com(P, Selected); if (s.Count > 0) PasteAt(s, s.Max(c => c.End)); }
        public void Detach()
        {
            Clip c = One; if (c == null || c.Kind != MediaKind.Video || !c.HasAudio || c.Mute) return; string[] many = c.RevOf != null ? new string[0] : Trilhas.Names(c.Path); bool two = many.Length > 1 && Trilhas.Split(c.Path); int from = two ? 1 : 0, to = many.Length > 1 ? many.Length : 1; var ids = new List<string> { c.Id }; Edit(delegate { for (int i = from; i < to; i++) { Clip a = c.Clone(true); a.Kind = MediaKind.Audio; a.AudioTrack = i; a.Name = two ? many[i] : c.Name + (to > 1 ? " (som " + (i + 1) + ")" : " (som)"); a.Keys = new Dictionary<string, List<KeyPoint>>(); if (c.Keyed("Volume")) a.Keys["Volume"] = c.Keys["Volume"].Select(k => new KeyPoint { T = k.T, V = k.V }).ToList(); P.Place(a, true); ids.Add(a.Id); } c.Mute = true; }); SelectMany(ids); Say(two ? "Faixas separadas." : "Som separado.", false);
        }
        /// <summary>Para a imagem na agulha: o vídeo é cortado ali e o quadro fica parado no meio por dois segundos.</summary>
        public void Freeze()
        {
            Func<Clip, bool> can = x => (x.Kind == MediaKind.Video || x.IsGif) && !x.Frozen && time >= x.Start - 1e-6 && time < x.End && !P.TrackOf(x).Locked; Clip c = Selected.FirstOrDefault(can) ?? P.Main.Clips.FirstOrDefault(can) ?? P.All.FirstOrDefault(can); if (c == null) { Say("Posicione a agulha sobre um vídeo.", false); return; } string id = null; double at = Snapped(time);
            Edit(delegate
            {
                Track tr = P.TrackOf(c); Clip f = c.Clone(true); id = f.Id; var v = c.Keys.Keys.ToDictionary(k => k, k => c.Val(k, at)); f.Keys.Clear(); foreach (var k in v) f.SetVal(k.Key, k.Value, 0); f.In = Math.Max(0, Math.Min(c.SrcTime(at), c.SrcTime(c.End) - 1 / P.Fps)); f.Frozen = true; f.HasAudio = false; f.Speed = 1; f.Ramp = 0; f.RampA = 0; f.RampB = 1; f.Stab = 0; f.Dur = 2; f.AnimIn = f.AnimOut = 0; f.FadeIn = f.FadeOut = 0; f.Cut = null; f.Liga = null;
                Clip r; Vinculo.Cortar(P, new[] { c }, at).TryGetValue(c, out r); var lag = Vinculo.Folgas(P); bool first = r == null && at - c.Start < c.Dur / 2; if (r == null) at = first ? c.Start : c.End; f.Start = first ? at - 1e-4 : at; if (!first && r == null) f.Start = at - 1e-4;
                if (tr.Main && P.Magnet) { if (r != null) r.Start += 1e-4; } else foreach (Clip x in tr.Clips) if (x.Start >= at - 1e-3) x.Start += f.Dur; Vinculo.Manter(P, lag); tr.Clips.Add(f);
            }); Select(id, false);
        }
        /// <summary>Faz o clipe tocar de trás para a frente, ou desfaz. Virar leva um tempo; o clipe só troca quando o arquivo está pronto.</summary>
        public void Reverse(Clip c, bool on) { foreach (Clip x in Vinculo.Com(P, new[] { c })) if (x == c || (x.Kind == MediaKind.Video || x.Kind == MediaKind.Audio) && !x.Frozen) Turn(x, on); }
        void Turn(Clip c, bool on)
        {
            if (!on) { string w; if (turning.TryGetValue(c.Id, out w)) { Reverso.Cancel(w); turning.Remove(c.Id); } if (c.RevOf == null) return; MediaItem m = P.Media.FirstOrDefault(x => x.Path == c.RevOf); try { if (m == null) m = MediaFile.Probe(c.RevOf); } catch (Exception e) { Say("O original não foi encontrado: " + e.Message, true); return; } Edit(delegate { Reverso.Undo(c, m); }); return; }
            if (c.RevOf != null || turning.ContainsKey(c.Id) || c.Kind != MediaKind.Video && c.Kind != MediaKind.Audio || c.Frozen) return; double a, b; Reverso.Range(c, c.SrcDur, out a, out b); string id = c.Id, from = c.Path; bool sound = c.Kind == MediaKind.Audio; int track = c.AudioTrack; string to = Reverso.Name(from, a, b, sound, track); turning[id] = to; var ui = System.Windows.Threading.Dispatcher.CurrentDispatcher;
            Reverso.Make(from, a, b, sound, e => ui.BeginInvoke(new Action(delegate
            {
                string mine; if (!turning.TryGetValue(id, out mine) || mine != to) return; turning.Remove(id); Clip k = P.All.FirstOrDefault(x => x.Id == id); if (e == "cancelado") return; if (e != null) { Say("Não foi possível virar: " + e, true); if (Changed != null) Changed(); return; }
                if (k == null || k.Path != from || k.RevOf != null) return; if (k.In < a - 0.01 || k.SrcTime(k.End) > b + 0.05) { Turn(k, true); return; } Edit(delegate { Reverso.Apply(k, to, a, b); });
            })), track);
        }
        readonly Dictionary<string, string> turning = new Dictionary<string, string>(); /// <summary>Quanto falta para virar este clipe, de 0 a 1; -1 se não está virando.</summary>
        public float Turning(Clip c) { string f; return c != null && turning.TryGetValue(c.Id, out f) ? Math.Max(0, Reverso.Progress(f)) : -1; }
        public void Marker() { double t = Snapped(time); Edit(delegate { if (P.Markers.RemoveAll(m => Math.Abs(m - t) < 0.02) == 0) { P.Markers.Add(t); P.Markers.Sort(); } }); }
        public void Jump(int dir) { var e = new List<double> { 0, P.Duration }; foreach (Clip c in P.All) { e.Add(c.Start); e.Add(c.End); } e.AddRange(P.Markers); foreach (Clip c in P.All) e.AddRange(Marcas.On(c)); e.Sort(); if (dir < 0) Seek(e.LastOrDefault(x => x < time - 0.01)); else { double n = e.FirstOrDefault(x => x > time + 0.01); Seek(n > 0 ? n : P.Duration); } }
        public void PlayPause() { if (rangeEnd >= 0) { StopRange(true); Send(); return; } if (Player.Playing) { Player.Pause(); SetTime(Player.Position, false); } else { Player.Play(); } if (TimeChanged != null) TimeChanged(); }

        public void Apply(Clip c, Action<Clip> a) { if (c == null) { Say("Escolha um clipe primeiro.", false); return; } List<Clip> s = Selected.Where(x => x.Visual).ToList(); if (!s.Contains(c)) s = new List<Clip> { c }; Edit(delegate { foreach (Clip x in s) a(x); }); if (!Sel.Contains(c.Id)) Select(c.Id, false); }

        // ---- projeto em disco ----
        /// <summary>Projetos feitos quando o programa ainda se chamava Clipa também abrem.</summary>
        public static bool IsProject(string p) { return p.EndsWith(".klipa", StringComparison.OrdinalIgnoreCase) || p.EndsWith(".clipa", StringComparison.OrdinalIgnoreCase); }
        static string Recovery { get { return Path.Combine(Log.Dir, "recuperacao.klipa"); } } static string RecoveryOf { get { return Path.Combine(Log.Dir, "recuperacao.txt"); } }
        /// <summary>Com que endereço as versões deste projeto são guardadas, mesmo antes de ele ter um arquivo.</summary>
        public string Key { get { return FilePath ?? Path.Combine(Log.Dir, "sem nome", P.Id + ".klipa"); } }
        bool fresh = true; /* o projeto acabou de ser aberto: o que estava no disco vira versão antes da primeira gravação */ void KeepOld(string path) { Versoes.Keep(path, fresh); fresh = false; }
        /// <summary>Volta o projeto a uma versão guardada. Entra no desfazer, como qualquer mudança.</summary>
        public bool GoBack(Versao v) { try { Project q = Project.FromJson(File.ReadAllText(v.File, Encoding.UTF8), FilePath); foreach (MediaItem m in P.Media) if (!q.Media.Any(x => string.Equals(x.Path, m.Path, StringComparison.OrdinalIgnoreCase))) q.Media.Add(m); Versoes.Put(Key, P.ToJson()); Edit(delegate { P = q; }); Select(null, false); if (MediaChanged != null) MediaChanged(); if (time > P.Duration) Seek(P.Duration); return true; } catch (Exception e) { Log.Write("abrir versão", e); Say("Não foi possível abrir essa versão: " + e.Message, true); return false; } }
        void Write(string path) { string t = path + ".tmp"; byte[] b = Encoding.UTF8.GetBytes(P.ToJson()); using (FileStream f = File.Create(t)) { f.Write(b, 0, b.Length); f.Flush(true); /* no disco de verdade antes de trocar: se faltar luz, sobra o antigo ou o novo inteiro */ } if (File.Exists(path)) { try { File.Replace(t, path, null); return; } catch (IOException) { /* pasta de rede ou pendrive que não troca de uma vez */ } File.Delete(path); } File.Move(t, path); }
        /// <summary>A pessoa escolheu este arquivo: se ele está na rede, o servidor passa a ser conhecido.</summary>
        void Known(string p) { if (Seguro.Conhecer(p)) S.Save(); }
        public bool Save(string path) { try { Known(path); P.Name = Path.GetFileNameWithoutExtension(path); if (path != FilePath) fresh = true; if (FilePath == null) Versoes.Move(Key, path); KeepOld(path); Write(path); FilePath = path; Dirty = false; Remember(path); ClearRecovery(); backed = null; if (FileChanged != null) FileChanged(); return true; } catch (Exception e) { Log.Write("salvar", e); Say("Não foi possível salvar: " + e.Message, true); return false; } }
        void Remember(string p) { if (!S.RememberRecent) return; S.Recent.Remove(p); S.Recent.Insert(0, p); if (S.Recent.Count > 80) S.Recent.RemoveRange(80, S.Recent.Count - 80); S.Save(); }
        /// <summary>Roda a cada 20 segundos. Projeto com arquivo é salvo nele. Sem arquivo, com "Salvar sozinho" desligado ou se o disco recusar, vai para o backup, que o Klipa oferece de volta ao abrir.</summary>
        public void AutoSave()
        {
            if (!Dirty || before != null || (FilePath == null && !P.All.Any() && P.Media.Count == 0)) return;
            if (S.AutoSave && FilePath != null) try { KeepOld(FilePath); Write(FilePath); Dirty = false; ClearRecovery(); backed = null; if (FileChanged != null) FileChanged(); return; } catch (Exception e) { Log.Write("salvar sozinho", e); }
            try { string now = P.ToJson(); if (now == backed) return; Directory.CreateDirectory(Log.Dir); Write(Recovery); if (FilePath != null) File.WriteAllText(RecoveryOf, FilePath, Encoding.UTF8); else File.Delete(RecoveryOf); backed = now; Versoes.Step(Key, now); } catch (Exception e) { Log.Write("backup", e); }
        }
        string backed; static string Volta_ { get { return Path.Combine(Log.Dir, "voltar.txt"); } }
        /// <summary>O programa vai reiniciar sozinho: guarda tudo, até o que não foi salvo, para voltar como estava. O arquivo da pessoa não é tocado.</summary>
        public bool Guarda()
        {
            try { if (before != null) return false; Directory.CreateDirectory(Log.Dir); if (FilePath == null && !P.All.Any() && P.Media.Count == 0) { ClearRecovery(); return true; } Write(Recovery); if (FilePath != null) File.WriteAllText(RecoveryOf, FilePath, Encoding.UTF8); else File.Delete(RecoveryOf); File.WriteAllText(Volta_, (Dirty ? "1|" : "0|") + Time.ToString("R", System.Globalization.CultureInfo.InvariantCulture) + "|" + Novo.Atual); return true; } catch (Exception e) { Log.Write("guardar para reiniciar", e); return false; }
        }
        /// <summary>A versão que guardou era outra? Só então o Klipa diz que foi atualizado.</summary>
        public bool Trocou { get; private set; }
        /// <summary>Traz de volta o que Guarda deixou. Falso se não havia nada.</summary>
        public bool Voltar()
        {
            try { if (!File.Exists(Volta_)) return false; string[] v = File.ReadAllText(Volta_).Split('|'); File.Delete(Volta_); Trocou = v.Length > 2 && v[2] != Novo.Atual.ToString(); if (!HasRecovery) return false; Recover(); if (v[0] == "0") { Dirty = false; ClearRecovery(); if (FileChanged != null) FileChanged(); } double t; if (v.Length > 1 && double.TryParse(v[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out t)) Seek(t); return true; } catch (Exception e) { Log.Write("voltar ao projeto", e); return false; }
        }
        public static bool HasRecovery { get { return File.Exists(Recovery); } }
        public static void ClearRecovery() { try { File.Delete(Recovery); File.Delete(RecoveryOf); File.Delete(Volta_); } catch (Exception e) { if (!(e is DirectoryNotFoundException)) Log.Write("limpar backup", e); } }
        public void Recover() { string of = null; try { if (File.Exists(RecoveryOf)) of = File.ReadAllText(RecoveryOf, Encoding.UTF8); if (of != null && !File.Exists(of)) of = null; } catch (Exception e) { Log.Write("de quem era o backup", e); } Load(Project.FromJson(File.ReadAllText(Recovery, Encoding.UTF8), of), of); Dirty = true; if (FileChanged != null) FileChanged(); }
        public bool Open(string path) { try { Known(path); Load(Project.FromJson(File.ReadAllText(path, Encoding.UTF8), path), path); Remember(path); return true; } catch (Exception e) { Log.Write("abrir projeto", e); Say("Não foi possível abrir o projeto: " + e.Message, true); return false; } }
        public void New(int w = 0, int h = 0) { Project p = Project.New(); if (w > 0) { p.W = w; p.H = h; p.AutoSize = false; } Load(p, null); }
        void Load(Project p, string path)
        {
            Player.Pause(); P = p; Opened++; Proxy.Keep(p.Media.Select(m => m.Path)); FilePath = path; fresh = true; backed = null; undo.Clear(); redo.Clear(); Sel.Clear(); Seam = null; before = null; foreach (MediaItem m in P.Media) if (S.AutoProxy && Proxy.Worth(m) && File.Exists(m.Path)) Proxy.Make(m); turning.Clear(); var ui = System.Windows.Threading.Dispatcher.CurrentDispatcher; Reverso.Restore(P, f => ui.BeginInvoke(new Action(delegate { Previews.Forget(f); if (P == p || P.All.Any(c => c.Path == f)) Notify(); }))); Notify(); Dirty = false; Seek(0); if (MediaChanged != null) MediaChanged(); if (SelectionChanged != null) SelectionChanged(); if (FileChanged != null) FileChanged();
            int miss = P.All.Where(c => c.HasFile && !File.Exists(c.Path) && Reverso.Progress(c.Path) < 0).Select(c => c.Path).Distinct().Count(); if (miss > 0) Say(miss == 1 ? "1 arquivo não foi encontrado. Localize na aba Mídia." : miss + " arquivos não foram encontrados. Localize na aba Mídia.", true);
        }
        public void Relocate(string old, string now) { Known(now); MediaItem m = MediaFile.Probe(now); Edit(delegate { foreach (Clip c in P.All) if (c.RevOf == old) { c.RevOf = now; Clip k = c; Reverso.Make(now, c.RevA, c.RevB, c.Kind == MediaKind.Audio, e => { }, c.AudioTrack); k.Path = Reverso.Name(now, c.RevA, c.RevB, c.Kind == MediaKind.Audio, c.AudioTrack) ?? k.Path; } else if (c.Path == old) { c.Path = now; c.SrcDur = m.Kind == MediaKind.Image ? 0 : m.Dur; c.SrcW = m.W; c.SrcH = m.H; c.Rot = m.Rot; c.HasAudio = m.HasAudio; } }); int i = P.Media.FindIndex(x => x.Path == old); if (i >= 0) P.Media[i] = m; if (MediaChanged != null) MediaChanged(); }
        public void RemoveMedia(MediaItem m) { P.Media.Remove(m); Dirty = true; if (MediaChanged != null) MediaChanged(); }
    }
}

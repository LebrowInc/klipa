// Legendas: do que foi dito aos blocos na linha do tempo, os jeitos prontos e os arquivos SRT.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace Klipa
{
    /// <summary>Uma palavra dita, com o começo e o fim em segundos.</summary>
    public class Dita { public string W = ""; public double A, B; }

    /// <summary>Um jeito pronto de legenda: letra, cor, tamanho dos blocos e o que acontece com a palavra que está sendo dita.</summary>
    public sealed class CapStyle
    {
        public string Name; public int Size; /* 0 frases, 1 curtas, 2 uma palavra */ readonly Action<Clip> set;
        CapStyle(string name, int size, string font, double body, Action<Clip> how = null) { Name = name; Size = size; set = c => { c.Font = font; c.Size = body; c.Bold = font.StartsWith("Archivo"); if (how != null) how(c); }; }
        public Clip Make() { Clip c = new Clip { Kind = MediaKind.Text, Cap = true, Name = "Legenda", Shadow = 0, Wrap = 0.86, Y = 0.36, AnimIn = 0, AnimOut = 0 }; set(c); return c; }
        static void Now(Clip c, int fx, string ink) { c.WordFx = fx; c.WordInk = ink; } static void Line(Clip c, double w) { c.StrokeW = w; } static void Box(Clip c, string ink, double a, string fill = "#FFFFFF") { c.Box = ink; c.BoxAlpha = a; c.Fill = fill; }
        /// <summary>Qual jeito pronto esta legenda está usando; -1 se a pessoa fez o dela.</summary>
        public static int Of(Clip c) { return c == null ? -1 : Array.FindIndex(All, s => { Clip k = s.Make(); return k.Font == c.Font && k.Fill == c.Fill && k.Upper == c.Upper && k.Bold == c.Bold && k.WordFx == c.WordFx && (k.WordFx == 0 || k.WordFx == 3 || k.WordInk == c.WordInk) && k.StrokeW > 0 == c.StrokeW > 0 && k.BoxAlpha > 0 == c.BoxAlpha > 0 && (k.BoxAlpha == 0 || k.Box == c.Box); }); }
        public static readonly CapStyle[] All = {
            new CapStyle("Limpa", 0, "Archivo", 54, c => Line(c, 0.35)),
            new CapStyle("Faixa", 0, "Archivo", 50, c => Box(c, "#000000", 0.78)),
            new CapStyle("Destaque", 1, "Archivo Expanded", 66, c => { Line(c, 0.4); Now(c, 1, "#FFE14D"); }),
            new CapStyle("Marca-texto", 1, "Archivo", 74, c => { Line(c, 0.3); Now(c, 2, "#FFFFFF"); }),
            new CapStyle("Uma por vez", 2, "Anton", 150, c => { c.Upper = true; c.Y = 0.28; Line(c, 0.3); }),
            new CapStyle("Cartaz", 1, "Bebas Neue", 118, c => { c.Upper = true; c.Y = 0.3; Line(c, 0.25); Now(c, 1, "#D9FF3F"); }),
            new CapStyle("De filme", 0, "Archivo", 48, c => { c.Bold = false; c.Fill = "#F4EFE2"; c.Shadow = 0.9; c.Y = 0.4; }),
            new CapStyle("Amarela", 0, "Archivo", 56, c => { c.Fill = "#FFE14D"; Line(c, 0.4); }),
            new CapStyle("Falando", 1, "Archivo Expanded", 60, c => { Line(c, 0.35); Now(c, 3, "#FFFFFF"); }),
            new CapStyle("Editorial", 1, "DM Serif Display", 82, c => { c.Shadow = 0.5; }),
            new CapStyle("Etiqueta", 1, "Archivo", 60, c => { Box(c, "#FFFFFF", 1, "#111111"); Now(c, 1, "#D2361E"); }),
            new CapStyle("Máquina", 1, "Special Elite", 58, c => { Box(c, "#000000", 0.7, "#F4EFE2"); Now(c, 3, "#FFFFFF"); })
        };
    }

    public static class Legendas
    {
        // ---------------- das palavras aos blocos ----------------
        /// <summary>Quantas letras cabem numa linha, com a letra e o quadro deste projeto.</summary>
        static int Room(Project p, Clip look) { double px = Compositor.TextPx(p, look) * look.Scale, per = look.Font == "Anton" || look.Font == "Bebas Neue" ? 0.42 : look.Font == "Archivo Expanded" ? 0.68 : look.Font == "Special Elite" ? 0.6 : 0.53; return (int)Math.Max(8, Math.Min(38, look.Wrap * p.W / (px * per) - 2)); }
        /// <param name="size">0 frases em até duas linhas, 1 curtas, 2 uma palavra por vez</param>
        public static List<Clip> Group(Project p, List<Dita> said, Clip look, int size)
        {
            var all = new List<Clip>(); int room = Room(p, look), most = size == 0 ? room * 2 - 4 : size == 1 ? Math.Min(room, 20) : 1; var run = new List<Dita>();
            for (int i = 0; i < said.Count; i++)
            {
                run.Add(said[i]); bool last = i == said.Count - 1; char z = said[i].W.TrimEnd('"', '”', ')', '\'').LastOrDefault();
                if (last || ".?!…".IndexOf(z) >= 0 || said[i + 1].A - said[i].B > 0.65) { Cut(run, most, size, all, p, look, room); run.Clear(); }
            }
            // termina junto com a fala, mas sem piscar entre um bloco e outro
            for (int i = 0; i < all.Count; i++) { Clip c = all[i]; double next = i + 1 < all.Count ? all[i + 1].Start : double.MaxValue, end = Math.Max(c.End + 0.12, c.Start + 0.5); if (next - end < 0.3) end = next; c.Dur = Math.Max(0.04, Math.Min(end, next) - c.Start); }
            return all;
        }
        static int Len(List<Dita> w, int a, int b) { int n = -1; for (int i = a; i < b; i++) n += w[i].W.Length + 1; return n; }
        /// <summary>Parte uma frase em blocos parecidos, de preferência nas vírgulas.</summary>
        static void Cut(List<Dita> w, int most, int size, List<Clip> to, Project p, Clip look, int room)
        {
            int a = 0; while (a < w.Count)
            {
                int left = Len(w, a, w.Count), b = w.Count; double span = w[w.Count - 1].B - w[a].A; int parts = size == 2 ? w.Count - a : Math.Max((left + most) / (most + 1), (int)Math.Ceiling(span / 6.5));
                if (size == 2) b = a + 1; else if (parts > 1)
                {
                    double want = left / (double)parts, best = double.MaxValue; b = a + 1; for (int i = a + 1; i < w.Count; i++) { int n = Len(w, a, i); if (n > most && i > a + 1) break; double e = Math.Abs(n - want); if (",;:".IndexOf(w[i - 1].W[w[i - 1].W.Length - 1]) >= 0) e -= want * 0.35; if (w[i].A - w[i - 1].B > 0.25) e -= want * 0.25; if (w[i - 1].W.Length <= 2) e += want * 0.2; /* "de", "o", "e" ficam com a palavra seguinte */ if (e < best) { best = e; b = i; } }
                }
                Clip c = look.Clone(true); c.Start = w[a].A; c.Dur = Math.Max(0.04, w[b - 1].B - c.Start); double zero = c.Start; c.Words = w.Skip(a).Take(b - a).Select(x => new Dita { W = x.W, A = x.A - zero, B = x.B - zero }).ToList(); c.Text = Lines(c.Words, room); to.Add(c); a = b;
            }
        }
        /// <summary>Se não cabe numa linha, quebra perto do meio.</summary>
        static string Lines(List<Dita> w, int room)
        {
            int all = Len(w, 0, w.Count), cut = 0; if (all > room && w.Count > 1) { double best = double.MaxValue; for (int i = 1; i < w.Count; i++) { double e = Math.Abs(Len(w, 0, i) - all / 2.0) + (w[i - 1].W.Length <= 2 ? 4 : 0) - (w[i - 1].W.EndsWith(",") ? 5 : 0); if (e < best) { best = e; cut = i; } } }
            StringBuilder s = new StringBuilder(); for (int i = 0; i < w.Count; i++) { if (i > 0) s.Append(i == cut ? '\n' : ' '); s.Append(w[i].W); } return s.ToString();
        }
        /// <summary>O mesmo texto com a quebra no melhor lugar para esta legenda.</summary>
        public static string Lines(Project p, Clip c, string s) { string[] t = Tokens(s); return t.Length < 2 ? s : Lines(t.Select(x => new Dita { W = x }).ToList(), Room(p, c)); }
        static string[] Tokens(string s) { return s.Split(new[] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries); }
        /// <summary>Divide um tempo entre palavras, na proporção das letras.</summary>
        static IEnumerable<Dita> Spread(string[] t, double a, double b) { double n = t.Sum(x => x.Length + 1.0), at = a; foreach (string x in t) { double e = at + (b - a) * (x.Length + 1) / n; yield return new Dita { W = x, A = at, B = e }; at = e; } }
        /// <summary>Depois que a pessoa corrige o texto: o que não mudou mantém o tempo, o que mudou ocupa o lugar do que saiu.</summary>
        static void Align(Clip c)
        {
            string[] t = Tokens(c.Text); List<Dita> w = c.Words ?? new List<Dita>(); if (t.Length == w.Count) { int same = 0; while (same < t.Length && t[same] == w[same].W) same++; if (same == t.Length) return; c.Words = t.Select((x, i) => new Dita { W = x, A = w[i].A, B = w[i].B }).ToList(); return; }
            if (w.Count == 0) { c.Words = Spread(t, 0, c.Dur).ToList(); return; } int a = 0, z = 0; while (a < t.Length && a < w.Count && t[a] == w[a].W) a++; while (z < t.Length - a && z < w.Count - a && t[t.Length - 1 - z] == w[w.Count - 1 - z].W) z++;
            double from = a < w.Count ? w[a].A : w[w.Count - 1].B, to = z > 0 ? w[w.Count - z].A : Math.Max(w[w.Count - 1].B, from + 0.1); if (a > 0 && a == w.Count - z) { from = w[a - 1].A + (w[a - 1].B - w[a - 1].A) / 2; } List<Dita> r = w.Take(a).ToList(); r.AddRange(Spread(t.Skip(a).Take(t.Length - a - z).ToArray(), from, Math.Max(from, to))); r.AddRange(w.Skip(w.Count - z)); c.Words = r;
        }
        /// <summary>Corta a legenda em duas: cada metade fica com as suas palavras.</summary>
        public static void Halve(Clip c, Clip r, double cut)
        {
            if (c.Words == null) return; List<Dita> a = c.Words.Where(x => (x.A + x.B) / 2 < cut).ToList(), b = c.Words.Skip(a.Count).Select(x => new Dita { W = x.W, A = Math.Max(0, x.A - cut), B = x.B - cut }).ToList(); if (a.Count == 0 || b.Count == 0) { r.Words = Shift(r.Words, -cut); return; } c.Words = a; r.Words = b; c.Text = string.Join(" ", a.Select(x => x.W)); r.Text = string.Join(" ", b.Select(x => x.W));
        }
        /// <summary>Junta a segunda legenda na primeira.</summary>
        public static void Join(Project p, Clip a, Clip b) { a.Words = a.Words.Concat(Shift(b.Words, b.Start - a.Start)).ToList(); a.Text = (a.Text.TrimEnd() + " " + b.Text.TrimStart()).Trim(); a.Dur = Math.Max(a.Dur, b.End - a.Start); p.TrackOf(b).Clips.Remove(b); }
        public static List<Dita> Shift(List<Dita> w, double d, double k = 1) { return w == null ? null : w.Select(x => new Dita { W = x.W, A = x.A * k + d, B = x.B * k + d }).ToList(); }
        /// <summary>Tudo o que foi dito, no tempo do vídeo, já com as correções da pessoa.</summary>
        public static List<Dita> Said(Project p) { return p.Caps.SelectMany(c => c.Words == null || c.Words.Count == 0 ? Spread(Tokens(c.Text), c.Start, c.End) : Shift(c.Words, c.Start)).ToList(); }

        // ---------------- as legendas acompanham o vídeo ----------------
        static bool Near(double a, double b) { return Math.Abs(a - b) < 1e-6; }
        static double Lerp(Clip c, double s) { double a = c.Start, b = c.End; for (int i = 0; i < 40; i++) { double m = (a + b) / 2; if (c.SrcTime(m) < s) a = m; else b = m; } return a; }
        /// <summary>O vídeo foi cortado, aparado, acelerado ou trocado de lugar: cada legenda vai para onde a fala dela foi parar, e some se a fala saiu.</summary>
        public static void Follow(Project was, Project now)
        {
            List<Clip> a = was.Main.Clips, b = now.Main.Clips; if (a.Count == b.Count && !a.Where((c, i) => c.Id != b[i].Id || c.Path != b[i].Path || !Near(c.Start, b[i].Start) || !Near(c.Dur, b[i].Dur) || !Near(c.In, b[i].In) || !Near(c.Speed, b[i].Speed) || c.Ramp != b[i].Ramp || !Near(c.RampAmt, b[i].RampAmt)).Any()) return;
            Dictionary<string, Clip> old = was.Caps.ToDictionary(c => c.Id); if (old.Count == 0) return; foreach (Track t in now.Tracks) foreach (Clip c in t.Clips.Where(x => x.Cap).ToList())
            {
                Clip o, x; if (!old.TryGetValue(c.Id, out o)) continue; double m = o.Start + o.Dur / 2, at, k; if ((x = a.FirstOrDefault(q => m >= q.Start && m < q.End)) == null) continue; Clip y = b.FirstOrDefault(q => q.Id == x.Id);
                if (y != null && (x.Frozen || y.Frozen || y.Path != x.Path)) { k = y.Dur / x.Dur; at = y.Start + (m - x.Start) * k; }
                else { double s = x.SrcTime(m); y = b.Where(q => q.Path == x.Path && !q.Frozen && s >= q.SrcTime(q.Start) - 1e-6 && s < q.SrcTime(q.End) + 1e-6).OrderBy(q => q.Id == x.Id ? 0 : 1).ThenBy(q => Math.Abs(q.Start - x.Start)).FirstOrDefault(); if (y == null) { t.Clips.Remove(c); continue; } at = Lerp(y, s); k = x.SpeedAt(m) / Math.Max(0.01, y.SpeedAt(at)); }
                c.Dur = o.Dur * k; c.Start = Math.Max(0, at - c.Dur / 2); c.Words = Near(k, 1) ? o.Words : Shift(o.Words, 0, k);
            }
        }
        static bool Equal(Dictionary<string, double> a, Dictionary<string, double> b) { if (a.Count != b.Count) return false; foreach (var k in a) { double v; if (!b.TryGetValue(k.Key, out v) || v != k.Value) return false; } return true; }
        /// <summary>As duas têm a mesma cara? Roda para cada legenda a cada edição, por isso compara campo a campo.</summary>
        static bool Same(Clip c, Clip k)
        {
            return c.Font == k.Font && c.Size == k.Size && c.Fill == k.Fill && c.Stroke == k.Stroke && c.Box == k.Box && c.StrokeW == k.StrokeW && c.Shadow == k.Shadow && c.BoxAlpha == k.BoxAlpha && c.LineGap == k.LineGap && c.Bold == k.Bold && c.Italic == k.Italic && c.Upper == k.Upper && c.Align == k.Align && c.Wrap == k.Wrap && c.X == k.X && c.Y == k.Y && c.Scale == k.Scale && c.Angle == k.Angle && c.Opacity == k.Opacity
                && c.AnimIn == k.AnimIn && c.AnimOut == k.AnimOut && c.AnimLoop == k.AnimLoop && c.AnimInDur == k.AnimInDur && c.AnimOutDur == k.AnimOutDur && c.WordFx == k.WordFx && c.WordInk == k.WordInk && c.Filter == k.Filter && c.FilterAmt == k.FilterAmt && Equal(c.Fx, k.Fx) && Equal(c.Color, k.Color);
        }
        /// <summary>Veste uma legenda com a cara de outra, sem mexer no texto nem no tempo.</summary>
        public static void Wear(Clip c, Clip k)
        {
            c.Font = k.Font; c.Size = k.Size; c.Fill = k.Fill; c.Stroke = k.Stroke; c.Box = k.Box; c.StrokeW = k.StrokeW; c.Shadow = k.Shadow; c.BoxAlpha = k.BoxAlpha; c.LineGap = k.LineGap; c.Bold = k.Bold; c.Italic = k.Italic; c.Upper = k.Upper; c.Align = k.Align; c.Wrap = k.Wrap; c.X = k.X; c.Y = k.Y; c.Scale = k.Scale; c.Angle = k.Angle; c.Opacity = k.Opacity;
            c.AnimIn = k.AnimIn; c.AnimOut = k.AnimOut; c.AnimLoop = k.AnimLoop; c.AnimInDur = k.AnimInDur; c.AnimOutDur = k.AnimOutDur; c.WordFx = k.WordFx; c.WordInk = k.WordInk; c.Filter = k.Filter; c.FilterAmt = k.FilterAmt; c.Lut = k.Lut; c.Fx = new Dictionary<string, double>(k.Fx); c.Color = new Dictionary<string, double>(k.Color);
        }
        /// <summary>O quadro mudou de formato, de deitado para em pé por exemplo: as frases são repartidas para caber.</summary>
        public static void Refit(Project was, Project now) { if (now.CapLoose || now.CapSize < 0 || Math.Abs((double)was.W / was.H - (double)now.W / now.H) < 0.02 || now.Caps.Count == 0) return; Dress(now, now.CapLook ?? now.Caps[0], now.CapSize, true); }
        /// <summary>Depois de cada edição: as palavras batem com o texto e, se a pessoa quer todas iguais, mudar uma muda todas.</summary>
        public static void Fix(Project p)
        {
            List<Clip> l = p.Caps; if (l.Count == 0) { p.CapLook = null; return; } foreach (Clip c in l) Align(c); if (p.CapLoose) return; if (p.CapLook == null) p.CapLook = l[0].Clone(true); Clip odd = l.FirstOrDefault(c => !Same(c, p.CapLook)); if (odd == null) return; p.CapLook = odd.Clone(true); foreach (Clip c in l) if (c != odd) Wear(c, odd);
        }
        /// <summary>Põe as legendas numa faixa só delas, por cima de tudo, no lugar das que houver.</summary>
        public static void Put(Project p, List<Clip> l) { foreach (Track t in p.Tracks) t.Clips.RemoveAll(c => c.Cap); p.Tracks.RemoveAll(t => !t.Main && t.Clips.Count == 0); if (l.Count == 0) return; Track n = new Track(); n.Clips.AddRange(l); p.Tracks.Insert(0, n); p.CapLook = l[0].Clone(true); }
        /// <summary>Troca o jeito de todas. Se o tamanho dos blocos muda, as frases são repartidas de novo.</summary>
        public static void Dress(Project p, Clip look, int size, bool again) { List<Clip> l = p.Caps; if (l.Count == 0) return; p.CapSize = size; if (again) Put(p, Group(p, Said(p), look, size)); else { foreach (Clip c in l) Wear(c, look); p.CapLook = look.Clone(true); } }

        // ---------------- arquivos SRT ----------------
        static string Stamp(double t) { long ms = (long)Math.Round(Math.Max(0, t) * 1000); return string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}:{2:00},{3:000}", ms / 3600000, ms / 60000 % 60, ms / 1000 % 60, ms % 1000); }
        public static string ToSrt(IEnumerable<Clip> caps) { StringBuilder s = new StringBuilder(); int n = 1; foreach (Clip c in caps.OrderBy(x => x.Start)) if (c.Text.Trim() != "") s.Append(n++).Append("\r\n").Append(Stamp(c.Start)).Append(" --> ").Append(Stamp(c.End)).Append("\r\n").Append(c.Text.Trim().Replace("\r", "").Replace("\n", "\r\n")).Append("\r\n\r\n"); return s.ToString(); }
        static readonly Regex when = new Regex(@"^\s*(?:(\d{1,3}):)?(\d{1,2}):(\d{1,2})[,.](\d{1,3})\s*-->\s*(?:(\d{1,3}):)?(\d{1,2}):(\d{1,2})[,.](\d{1,3})", RegexOptions.CultureInvariant), tag = new Regex(@"<[^<>]{0,200}>|\{\\[^{}]{0,200}\}", RegexOptions.CultureInvariant);
        static double Read(Match m, int g) { Func<int, double> n = i => m.Groups[i].Success ? int.Parse(m.Groups[i].Value, CultureInfo.InvariantCulture) : 0; return n(g) * 3600 + n(g + 1) * 60 + n(g + 2) + int.Parse(m.Groups[g + 3].Value.PadRight(3, '0'), CultureInfo.InvariantCulture) / 1000.0; }
        /// <summary>Lê SRT e VTT, com ou sem número, e devolve cada bloco com texto e tempo.</summary>
        public static List<Clip> FromSrt(byte[] file, Clip look)
        {
            string s; try { s = new UTF8Encoding(false, true).GetString(file); } catch (DecoderFallbackException) { s = Encoding.GetEncoding(1252).GetString(file); } if (file.Length > 1 && (file[0] == 0xFF && file[1] == 0xFE || file[0] == 0xFE && file[1] == 0xFF)) s = (file[0] == 0xFF ? Encoding.Unicode : Encoding.BigEndianUnicode).GetString(file);
            string[] l = s.TrimStart('\uFEFF').Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'); var all = new List<Clip>(); for (int i = 0; i < l.Length && all.Count < 20000; i++)
            {
                Match m = l[i].Length > 200 ? Match.Empty : when.Match(l[i]); if (!m.Success) continue; double a = Read(m, 1), b = Read(m, 5); List<string> t = new List<string>(); int j = i + 1; for (; j < l.Length && l[j].Trim() != "" && t.Count < 12; j++) t.Add(tag.Replace(l[j].Length > 1000 ? l[j].Substring(0, 1000) : l[j], "").Trim()); i = j - 1; string text = WebUtility.HtmlDecode(string.Join("\n", t.Where(x => x != ""))).Trim(); if (text == "" || b <= a || b > 360000) continue;
                Clip c = look.Clone(true); c.Start = a; c.Dur = b - a; c.Text = text; c.Words = null; Align(c); all.Add(c);
            }
            all.Sort((x, y) => x.Start.CompareTo(y.Start)); for (int i = 0; i + 1 < all.Count; i++) if (all[i].End > all[i + 1].Start) all[i].Dur = Math.Max(0.04, all[i + 1].Start - all[i].Start); return all;
        }
    }
}

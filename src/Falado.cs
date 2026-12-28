// Onde alguém fala: serve para baixar a música sozinha e para cortar as pausas.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Klipa
{
    /// <summary>A fala é medida na voz já separada (VozFeita), então jogo, música e barulho não contam como fala.</summary>
    public static class Falado
    {
        const int Cell = AudioReader.Rate / 100, Many = VozFeita.Block / Cell; static readonly Dictionary<string, bool[]> mem = new Dictionary<string, bool[]>();
        /// <summary>Em que centésimos de segundo há fala num bloco. Null enquanto a voz dele não foi separada.</summary>
        static bool[] Of(VozFeita v, int i)
        {
            if (i < 0 || !v.Has(i)) return null; string k = v.Folder + "|" + i; bool[] r; lock (mem) if (mem.TryGetValue(k, out r)) return r; short[] s = v.Load(i); if (s == null) return null; double[] e = new double[Many];
            for (int c = 0; c < Many; c++) { double q = 0; for (int j = c * Cell; j < (c + 1) * Cell; j++) q += (double)s[j] * s[j]; e[c] = Math.Sqrt(q / Cell) / 32767 * VozFeita.Room; } double[] o = e.OrderBy(x => x).ToArray(); double top = o[(int)(Many * .97)], lim = Math.Max(.004, top * .1); r = new bool[Many]; for (int c = 0; c < Many; c++) r[c] = e[c] > lim;
            Fill(r, true, 12); Fill(r, false, 8); lock (mem) { if (mem.Count > 3000) mem.Clear(); mem[k] = r; } return r;
        }
        /// <summary>Buracos curtos entre duas falas viram fala (on), e estalos sozinhos deixam de ser.</summary>
        static void Fill(bool[] b, bool on, int most) { for (int i = 0; i < b.Length;) { int j = i; while (j < b.Length && b[j] == b[i]) j++; if (b[i] != on && j - i < most && i > 0 && j < b.Length) for (int k = i; k < j; k++) b[k] = on; i = j; } }

        static bool Musica(Clip c) { return c.Path.StartsWith("klipa:") || c.Path.StartsWith(Music.Dir, StringComparison.OrdinalIgnoreCase); }
        /// <summary>Algum clipe do projeto abaixa quando alguém fala.</summary>
        public static bool Baixa(Project p) { foreach (Track t in p.Tracks) if (!t.Muted) foreach (Clip c in t.Clips) if (c.Duck > 0 && c.Sounds && !c.Mute) return true; return false; }
        /// <summary>Os clipes em que pode haver fala. Se há voz gravada separada, só ela conta.</summary>
        public static List<Clip> Quem(Project p) { List<Clip> l = p.Tracks.Where(t => !t.Muted).SelectMany(t => t.Clips).Where(c => c.Sounds && !c.Mute && c.Duck <= 0 && c.Path != "" && !Musica(c)).ToList(), v = l.Where(c => c.Kind == MediaKind.Audio && c.Name == Trilhas.Voz).ToList(); return v.Count > 0 ? v : l; }
        static bool Talks(VozFeita v, Clip c, double t) { if (t < c.Start || t >= c.End) return false; long f = (long)(c.SrcTime(t) * AudioReader.Rate); if (f < 0) return false; bool[] b = Of(v, (int)(f / VozFeita.Block)); return b != null && b[(int)(f % VozFeita.Block) / Cell]; }

        const double Antes = .24, Segura = .4, Volta = .7;
        /// <summary>De 0 a 1, quanto abaixar neste instante: começa um pouco antes da fala, espera ela acabar e volta devagar.</summary>
        public static double Quanto(List<Clip> who, double t)
        {
            double best = 0; foreach (Clip c in who)
            {
                if (t < c.Start - Antes || t > c.End + Segura + Volta) continue; VozFeita v = VozFeita.Of(c.Path, c.Sound); if (v == null) continue;
                for (double d = 0; d <= Segura + Volta && best < 1; d += .02) { double w = d <= Segura ? 1 : 1 - (d - Segura) / Volta; if (w <= best) break; if (Talks(v, c, t - d)) best = w; }
                for (double d = .02; d <= Antes && best < 1; d += .02) { double w = 1 - d / Antes; if (w <= best) break; if (Talks(v, c, t + d)) best = w; }
            }
            return best * best * (3 - 2 * best);
        }

        // ---- pausas ----
        /// <summary>De onde sai a fala de um clipe: do som vinculado a ele, da faixa de voz do arquivo ou dele mesmo.</summary>
        public static Clip Ouvir(Project p, Clip c)
        {
            List<Clip> l = Vinculo.Com(p, new[] { c }).Where(x => x.Sounds && !x.Mute).ToList(); Clip s = l.FirstOrDefault(x => x.Name == Trilhas.Voz) ?? (l.Contains(c) ? c : l.FirstOrDefault()); if (s == null) return null; s = s.Clone(false); int v = s.Kind == MediaKind.Video && s.RevOf == null ? Trilhas.Voice(s.Path) : -1; if (v > 0) s.AudioTrack = v; return s;
        }
        /// <summary>O volume de um clipe a cada centésimo de segundo da linha do tempo, de 0 a 1.</summary>
        public static float[] Niveis(Clip s, Func<double, bool> go)
        {
            int n = Math.Max(1, (int)(s.Dur * 100)); float[] r = new float[n]; double a = Math.Max(0, s.In), b = Math.Max(a + .02, s.SrcTime(s.End - 1e-6)); int cells = (int)Math.Ceiling((b - a) * 100) + 1; float[] e = new float[cells], buf = new float[Cell * 2 * 50]; using (AudioReader rd = new AudioReader(s.Path, s.Sound)) { rd.Seek((long)(a * AudioReader.Rate)); for (int i = 0; i < cells; i += 50) { if (!go((double)i / cells)) return null; rd.Read(buf, 0, Cell * 50); for (int k = 0; k < 50 && i + k < cells; k++) { double q = 0; for (int j = k * Cell * 2; j < (k + 1) * Cell * 2; j++) q += buf[j] * buf[j]; e[i + k] = (float)Math.Sqrt(q / (Cell * 2)); } } }
            for (int i = 0; i < n; i++) r[i] = e[Math.Max(0, Math.Min(cells - 1, (int)((s.SrcTime(s.Start + i * .01) - a) * 100)))]; return r;
        }
        /// <summary>Onde há fala, no mesmo passo de Niveis. A voz precisa já estar separada.</summary>
        public static bool[] Falas(Clip s) { bool[] r = new bool[Math.Max(1, (int)(s.Dur * 100))]; VozFeita v = VozFeita.Of(s.Path, s.Sound); if (v != null) for (int i = 0; i < r.Length; i++) r[i] = Talks(v, s, s.Start + i * .01 + 1e-6); return r; }
        /// <summary>Com som: acima de um limite entre o fundo e as partes fortes desta gravação.</summary>
        /// <param name="sense">0 corta pouco, 1 corta muito</param>
        public static bool[] Sons(float[] n, double sense) { if (n.Length == 0) return new bool[0]; float[] o = n.OrderBy(x => x).ToArray(); double low = Math.Max(1e-4, o[o.Length / 20]), top = Math.Max(low * 1.01, o[(int)(o.Length * .97)]), lim = Math.Max(.0012, top < .0012 ? .0012 : low * Math.Pow(top / low, .12 + .6 * sense)); if (top / low < 2.5) lim = top < .0012 ? 1 : 0; /* som igual do começo ao fim: não há pausa */ bool[] r = n.Select(x => x > lim).ToArray(); Fill(r, true, 12); Fill(r, false, 6); return r; }
        /// <summary>Os trechos a tirar, em segundos contados do começo do clipe.</summary>
        public static List<double[]> Pausas(bool[] on, double dur, double min, double folga, double fps)
        {
            var r = new List<double[]>(); for (int i = 0; i < on.Length;)
            {
                int j = i; while (j < on.Length && on[j] == on[i]) j++; if (!on[i] && (j - i) * .01 >= min) { double a = i == 0 ? 0 : i * .01 + folga, b = j == on.Length ? dur : j * .01 - folga; if (i > 0) a = Math.Ceiling(a * fps - 1e-6) / fps; if (j < on.Length) b = Math.Floor(b * fps + 1e-6) / fps; if (b - a >= Math.Max(.08, 2 / fps) && b - a < dur - .05) r.Add(new[] { a, b }); } i = j;
            }
            return r;
        }
        /// <summary>Tira os trechos do clipe e dos vinculados a ele, e fecha o espaço.</summary>
        public static void Tirar(Project p, Clip c, List<double[]> cut)
        {
            double at = c.Start; bool pull = !(p.TrackOf(c).Main && p.Magnet); List<Clip> now = Vinculo.Com(p, new[] { c }); var gone = new HashSet<string>(); var back = new Dictionary<string, double>(); // em qual instante cada pedaço ficou
            foreach (double[] x in cut.OrderByDescending(q => q[0])) { double a = at + x[0], b = at + x[1]; var r = Vinculo.Cortar(p, now.Take(1), b); Clip right; if (r.TryGetValue(now[0], out right)) foreach (Clip k in r.Values) back[k.Id] = b; var m = Vinculo.Cortar(p, now.Take(1), a); if (m.Count > 0) foreach (Clip k in m.Values) gone.Add(k.Id); else foreach (Clip k in now) if (k.Start >= a - 1e-3) gone.Add(k.Id); }
            foreach (Track t in p.Tracks) t.Clips.RemoveAll(k => gone.Contains(k.Id)); if (!pull) return; foreach (var k in back) { Clip z = p.Find(k.Key); if (z != null) z.Start -= cut.Where(q => at + q[1] <= k.Value + 1e-3).Sum(q => q[1] - q[0]); }
        }
    }
}

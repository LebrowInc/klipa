using System;
using System.Collections.Generic;
using System.Linq;

namespace Klipa
{
    /// <summary>Clipes presos um ao outro. Vincular (Clip.Liga): cortar, aparar, mover, apagar e mudar a velocidade de um vale para o outro.
    /// Agrupar (Clip.Grupo): clicar em um escolhe todos, e só.</summary>
    public static class Vinculo
    {
        static string Novo { get { return Guid.NewGuid().ToString("N"); } }
        static bool Midia(Clip c) { return (c.Kind == MediaKind.Video || c.Kind == MediaKind.Audio) && !c.Frozen; }
        /// <summary>Os clipes e os que estão vinculados a eles, fora os de faixa travada.</summary>
        public static List<Clip> Com(Project p, IEnumerable<Clip> s)
        {
            List<Clip> l = s.ToList(); HashSet<string> k = new HashSet<string>(l.Where(c => c.Liga != null).Select(c => c.Liga)); if (k.Count == 0) return l;
            HashSet<Clip> has = new HashSet<Clip>(l); foreach (Track t in p.Tracks) if (!t.Locked) foreach (Clip c in t.Clips) if (c.Liga != null && k.Contains(c.Liga) && has.Add(c)) l.Add(c); return l;
        }

        /// <summary>A que distância do seu guia está cada clipe vinculado. O guia é o da faixa principal; sem ele, o que tem imagem.</summary>
        public sealed class Folga { public string Id, Guia; public double D; }
        public static List<Folga> Folgas(Project p, IEnumerable<Clip> all = null)
        {
            List<Folga> r = new List<Folga>(); foreach (var g in (all ?? p.All).Where(c => c.Liga != null).GroupBy(c => c.Liga)) { Clip a = g.OrderBy(c => p.Main.Clips.Contains(c) ? 0 : c.Pic ? 1 : c.Visual ? 2 : 3).ThenBy(c => c.Start).First(); foreach (Clip c in g) if (c != a) r.Add(new Folga { Id = c.Id, Guia = a.Id, D = c.Start - a.Start }); } return r;
        }
        /// <summary>Depois que os guias mudaram de lugar, cada um volta para a mesma distância do seu.</summary>
        public static void Manter(Project p, List<Folga> l)
        {
            foreach (Folga f in l)
            {
                Clip c = p.Find(f.Id), a = p.Find(f.Guia); if (c == null || a == null || c.Liga == null || c.Liga != a.Liga) continue; Track t = p.TrackOf(c); if (t.Main || t.Locked) continue; double at = a.Start + f.D; if (at >= 0) { c.Start = at; continue; }
                /* não cabe antes do começo do vídeo: perde o pedaço de antes, para não sair do lugar */ c.Start = 0; if (Midia(c) && c.Dur + at > 0.04) { c.In += -at * c.Speed; c.Dur += at; c.ShiftKeys(at); }
            }
        }
        /// <summary>Corta em t os clipes dados e os vinculados a eles. Devolve, para cada um cortado, a parte da direita.</summary>
        public static Dictionary<Clip, Clip> Cortar(Project p, IEnumerable<Clip> s, double t)
        {
            var r = new Dictionary<Clip, Clip>(); foreach (Clip c in Com(p, s)) { Clip d = p.Split(c, t); if (d != null) r[c] = d; } /* o lado direito passa a ser outro vínculo e outro grupo */
            foreach (string g in r.Values.Select(c => c.Liga).Where(x => x != null).Distinct().ToList()) { string n = Novo; foreach (Clip c in p.All) if (c.Liga == g && c.Start >= t - 1e-4) c.Liga = n; }
            foreach (string g in r.Values.Select(c => c.Grupo).Where(x => x != null).Distinct().ToList()) { string n = Novo; foreach (Clip c in p.All) if (c.Grupo == g && c.Start >= t - 1e-4) c.Grupo = n; } return r;
        }
        /// <summary>Quem ficou sozinho não está mais preso a nada.</summary>
        public static void Limpar(Project p)
        {
            foreach (var g in p.All.Where(c => c.Liga != null).GroupBy(c => c.Liga).Where(g => g.Count() < 2).ToList()) foreach (Clip c in g) c.Liga = null;
            foreach (var g in p.All.Where(c => c.Grupo != null).GroupBy(c => c.Grupo).Where(g => g.Count() < 2).ToList()) foreach (Clip c in g) c.Grupo = null;
        }
        /// <summary>Cópias não podem ficar presas aos originais.</summary>
        public static void Outros(List<Clip> l)
        {
            var de = new Dictionary<string, string>(); Func<string, string> f = k => { if (k == null) return null; string n; if (!de.TryGetValue(k, out n)) de[k] = n = Novo; return n; }; foreach (Clip c in l) { c.Liga = f(c.Liga); c.Grupo = f(c.Grupo); }
        }

        static double Junto(Clip a, Clip b) { return Math.Min(a.End, b.End) - Math.Max(a.Start, b.Start); }
        /// <summary>Para um clipe escolhido sozinho: o som que saiu dele, ou o que ocupa quase o mesmo tempo.</summary>
        public static Clip Par(Project p, Clip c)
        {
            if (!c.Pic && c.Kind != MediaKind.Audio) return null; Func<Clip, double> zero = x => x.Start - x.In / x.Speed; List<Clip> l = p.Tracks.Where(t => !t.Locked).SelectMany(t => t.Clips).Where(x => x != c && (c.Pic ? x.Kind == MediaKind.Audio : x.Pic) && Junto(x, c) > 0.05).ToList();
            return l.Where(x => x.Path == c.Path && Math.Abs(zero(x) - zero(c)) < 0.05).OrderByDescending(x => Junto(x, c)).FirstOrDefault() ?? l.Where(x => x.Liga == null && Junto(x, c) > .8 * Math.Max(x.Dur, c.Dur)).OrderByDescending(x => Junto(x, c)).FirstOrDefault();
        }
        /// <summary>Um vídeo e os sons dele viram um vínculo. Com vários vídeos, cada som é cortado onde os vídeos são, e cada parte fica com o seu.</summary>
        public static int Vincular(Project p, List<Clip> s)
        {
            foreach (Clip c in s) c.Liga = null; List<Clip> pics = s.Where(c => c.Pic).ToList(), lead = pics.Where(p.Main.Clips.Contains).ToList(); if (lead.Count == 0) lead = pics; if (lead.Count < 2) { string n = Novo; foreach (Clip c in s) c.Liga = n; return s.Count > 1 ? 1 : 0; }
            List<Clip> rest = s.Where(c => !lead.Contains(c)).ToList(); double[] at = lead.SelectMany(c => new[] { c.Start, c.End }).OrderBy(x => x).ToArray(); foreach (Clip c in rest.Where(x => x.Kind == MediaKind.Audio).ToList()) { if (lead.Count(v => Junto(v, c) > 0.05) < 2) continue; Clip k = c; foreach (double t in at) { Clip d = p.Split(k, t); if (d != null) { rest.Add(d); k = d; } } }
            int many = 0; var own = rest.Select(c => new { C = c, V = lead.OrderByDescending(v => Junto(v, c)).First() }).Where(x => Junto(x.V, x.C) > 0.02).ToList(); foreach (var g in own.GroupBy(x => x.V)) { string n = Novo; g.Key.Liga = n; foreach (var x in g) x.C.Liga = n; many++; } return many;
        }
        /// <summary>A curva de velocidade só acompanha quem ocupa exatamente o mesmo tempo.</summary>
        public static void Rampa(Project p, Clip c) { if (c.Liga != null) foreach (Clip x in Com(p, new[] { c })) if (x != c && Midia(x) && Math.Abs(x.Start - c.Start) < 1e-3 && Math.Abs(x.Dur - c.Dur) < 1e-3) { x.Ramp = c.Ramp; x.RampAmt = c.RampAmt; x.RampA = c.RampA; x.RampB = c.RampB; } }
        /// <summary>c mudou de duração por f: os vinculados mudam junto.</summary>
        public static void Ritmo(Project p, Clip c, double f) { if (c.Liga != null) foreach (Clip x in Com(p, new[] { c })) if (x != c && Midia(x)) { x.Start = Math.Max(0, c.Start + (x.Start - c.Start) * f); x.Dur *= f; x.Speed = Math.Max(0.1, Math.Min(10, x.Speed / f)); foreach (var l in x.Keys.Values) foreach (KeyPoint k in l) k.T *= f; } }

        /// <summary>Puxar uma ponta: os vinculados que terminam (ou começam) no mesmo lugar vão junto, até onde todos têm arquivo.</summary>
        public static List<Clip> NaPonta(Project was, Project p, Clip c, bool left) { Clip o = was.Find(c.Id); return Com(p, new[] { c }).Where(x => { if (x == c) return false; Clip b = was.Find(x.Id); return b != null && Math.Abs(left ? b.Start - o.Start : b.End - o.End) < 0.06; }).ToList(); }
    }
}

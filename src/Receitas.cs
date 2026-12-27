// Filtros prontos do Klipa: cada um é uma linha de filtros.txt, uma lista curta de contas de cor. Na hora de usar, a linha vira um cubo de cor
// (o mesmo caminho dos filtros .cube), então cem filtros a mais não pesam no programa nem na placa de vídeo.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

namespace Klipa
{
    /// <summary>Efeitos com programa próprio na placa (efeitos.hlsl). A lista vem de efeitos.txt, que o build tira do mesmo arquivo.</summary>
    public static class Efeitos
    {
        public sealed class Item { public string Id, Name; public double Amt, At = 1.1; public bool Blur, Span; /* Span: o efeito acompanha a duração da caixinha */ }
        static readonly Dictionary<string, Item> by = new Dictionary<string, Item>(); public static readonly List<Item> All = new List<Item>();
        /// <summary>Título e chaves de cada grupo, já com os efeitos antigos, que moram em shaders.hlsl.</summary>
        public static readonly string[][] Groups = Load();
        public static Item Of(string id) { Item i; return id != null && by.TryGetValue(id, out i) ? i : null; }
        static string[][] Load()
        {
            var r = new List<List<string>>(); using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("efeitos.txt"))
            {
                if (s == null) return new string[0][]; StreamReader f = new StreamReader(s, Encoding.UTF8); string l; while ((l = f.ReadLine()) != null)
                {
                    if (l.StartsWith("//= ")) { string[] g = l.Substring(4).Split(':'); r.Add(new List<string> { g[0].Trim() }); r[r.Count - 1].AddRange(g[1].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)); }
                    else if (l.StartsWith("//# "))
                    {
                        string[] p = l.Substring(4).Split('|'); Item i = new Item { Id = p[0].Trim(), Name = p[1].Trim(), Amt = double.Parse(p[2].Trim(), CultureInfo.InvariantCulture) };
                        if (p.Length > 3) foreach (string x in p[3].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) if (x == "b") i.Blur = true; else if (x == "d") i.Span = true; else if (x[0] == '@') i.At = double.Parse(x.Substring(1), CultureInfo.InvariantCulture);
                        by.Add(i.Id, i); All.Add(i); r[r.Count - 1].Add(i.Id);
                    }
                }
            }
            return r.Select(x => x.ToArray()).ToArray();
        }
    }

    public static class Receitas
    {
        public const int N = 33;
        sealed class Item { public string Id, Name, Group, Ops; }
        static readonly List<Item> all = new List<Item>(); static readonly Dictionary<string, Item> by = new Dictionary<string, Item>();
        /// <summary>Título e chaves de cada grupo. Chave só com número é filtro antigo, que mora em shaders.hlsl; as outras começam com "k:".</summary>
        public static readonly string[][] Groups = Load();
        public static bool Has(string id) { return id != null && by.ContainsKey(id); }
        public static string Name(string id) { Item i; return id != null && by.TryGetValue(id, out i) ? i.Name : "Filtro"; }
        public static IEnumerable<string> Ids { get { return all.Select(x => x.Id); } }

        static string[][] Load()
        {
            var r = new List<List<string>>(); using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("filtros.txt"))
            {
                if (s == null) return new string[0][]; /* o Recorder não leva os filtros */ StreamReader f = new StreamReader(s, Encoding.UTF8); string l; while ((l = f.ReadLine()) != null)
                {
                    l = l.Trim(); if (l == "" || l[0] == '#') continue; if (l[0] == '[') { r.Add(new List<string> { l.Trim('[', ']') }); continue; }
                    if (l[0] == '=') { r[r.Count - 1].AddRange(l.Substring(1).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)); continue; }
                    string[] p = l.Split('|'); Item i = new Item { Id = p[0].Trim(), Name = p[1].Trim(), Group = r[r.Count - 1][0], Ops = p[2].Trim() }; by.Add(i.Id, i); all.Add(i); r[r.Count - 1].Add("k:" + i.Id);
                }
            }
            return r.Select(x => x.ToArray()).ToArray();
        }

        // ---------------- as contas ----------------
        delegate void Op(double[] k);
        static double C1(double v) { return v < 0 ? 0 : v > 1 ? 1 : v; }
        static void Clamp(double[] k) { k[0] = C1(k[0]); k[1] = C1(k[1]); k[2] = C1(k[2]); }
        static double Lu(double[] k) { return k[0] * .2126 + k[1] * .7152 + k[2] * .0722; }
        static double[] Hex(string h) { int v = int.Parse(h.TrimStart('#'), NumberStyles.HexNumber, CultureInfo.InvariantCulture); return new[] { (v >> 16) / 255.0, (v >> 8 & 255) / 255.0, (v & 255) / 255.0 }; }
        static double Smooth(double a, double b, double x) { x = C1((x - a) / (b - a)); return x * x * (3 - 2 * x); }
        static double Lin(double v) { return v <= .04045 ? v / 12.92 : Math.Pow((v + .055) / 1.055, 2.4); }
        static double Enc(double v) { v = C1(v); return v <= .0031308 ? v * 12.92 : 1.055 * Math.Pow(v, 1 / 2.4) - .055; }

        /// <summary>Curva que passa pelos pontos sem inventar ondas entre eles (cúbica monótona).</summary>
        static Func<double, double> Curve(double[] p)
        {
            int n = p.Length / 2; double[] x = new double[n], y = new double[n], m = new double[n], h = new double[n], d = new double[n]; for (int i = 0; i < n; i++) { x[i] = p[i * 2]; y[i] = p[i * 2 + 1]; }
            for (int i = 0; i < n - 1; i++) { h[i] = x[i + 1] - x[i]; d[i] = (y[i + 1] - y[i]) / h[i]; } m[0] = d[0]; m[n - 1] = d[n - 2];
            for (int i = 1; i < n - 1; i++) if (d[i - 1] * d[i] > 0) { double a = 2 * h[i] + h[i - 1], b = h[i] + 2 * h[i - 1]; m[i] = (a + b) / (a / d[i - 1] + b / d[i]); }
            double[] t = new double[1025]; for (int q = 0; q <= 1024; q++)
            { // uma tabela sai mais barata do que refazer a conta em cada cor
                double v = Math.Max(x[0], Math.Min(x[n - 1], q / 1024.0)); int k = 0; while (k < n - 2 && v > x[k + 1]) k++; double u = (v - x[k]) / h[k], u2 = u * u, u3 = u2 * u; t[q] = (2 * u3 - 3 * u2 + 1) * y[k] + (u3 - 2 * u2 + u) * h[k] * m[k] + (-2 * u3 + 3 * u2) * y[k + 1] + (u3 - u2) * h[k] * m[k + 1];
            }
            return v => { double q = C1(v) * 1024; int a = Math.Min(1023, (int)q); return t[a] + (t[a + 1] - t[a]) * (q - a); };
        }
        static Op Matrix(params double[] m) { return k => { double r = k[0], g = k[1], b = k[2]; k[0] = r * m[0] + g * m[1] + b * m[2]; k[1] = r * m[3] + g * m[4] + b * m[5]; k[2] = r * m[6] + g * m[7] + b * m[8]; Clamp(k); }; }
        static Op Blend_(string how, double[] c, double a)
        {
            Func<double, double, double> f; switch (how)
            {
                case "mult": f = (b, s) => b * s; break; case "tela": f = (b, s) => 1 - (1 - b) * (1 - s); break; case "claro": f = Math.Max; break; case "escuro": f = Math.Min; break;
                case "sobre": f = (b, s) => b <= .5 ? 2 * b * s : 1 - 2 * (1 - b) * (1 - s); break;
                case "macio": f = (b, s) => s <= .5 ? b - (1 - 2 * s) * b * (1 - b) : b + (2 * s - 1) * ((b <= .25 ? ((16 * b - 12) * b + 4) * b : Math.Sqrt(b)) - b); break; default: f = (b, s) => s; break;
            }
            return k => { for (int i = 0; i < 3; i++) k[i] = C1(k[i] + (f(k[i], c[i]) - k[i]) * a); };
        }
        static Op Parse(string[] w)
        {
            string o = w[0]; if (o == "mult" || o == "tela" || o == "claro" || o == "escuro" || o == "sobre" || o == "macio" || o == "cor") return Blend_(o, Hex(w[1]), w.Length > 2 ? D(w[2]) : 1);
            if (o == "sombra" || o == "luz")
            { // tinge só o escuro, ou só o claro, sem mudar o quanto é claro
                double[] c = Hex(w[1]); double a = D(w[2]), l0 = Lu(c); bool dark = o == "sombra"; return k => { double l = Lu(k), q = dark ? (1 - l) * (1 - l) : l * l * (3 - 2 * l); for (int i = 0; i < 3; i++) k[i] = C1(k[i] + (c[i] - l0) * a * q); };
            }
            if (o == "mapa")
            { // do escuro ao claro, pelas cores dadas; o último número é quanto disso entra
                double[][] c = w.Skip(1).Where(x => x[0] == '#').Select(Hex).ToArray(); double a = w[w.Length - 1][0] == '#' ? 1 : D(w[w.Length - 1]); return k => { double l = C1(Lu(k)) * (c.Length - 1); int i = Math.Min(c.Length - 2, (int)l); l -= i; for (int j = 0; j < 3; j++) k[j] += (c[i][j] + (c[i + 1][j] - c[i][j]) * l - k[j]) * a; };
            }
            double[] v = w.Skip(1).Select(D).ToArray(); double x0 = v.Length > 0 ? v[0] : 0;
            switch (o)
            {
                // as mesmas contas dos filtros da web
                case "sepia": { double t = 1 - x0; return Matrix(.393 + .607 * t, .769 - .769 * t, .189 - .189 * t, .349 - .349 * t, .686 + .314 * t, .168 - .168 * t, .272 - .272 * t, .534 - .534 * t, .131 + .869 * t); }
                case "sat": return Matrix(.213 + .787 * x0, .715 - .715 * x0, .072 - .072 * x0, .213 - .213 * x0, .715 + .285 * x0, .072 - .072 * x0, .213 - .213 * x0, .715 - .715 * x0, .072 + .928 * x0);
                case "gira": { double a = x0 * Math.PI / 180, c = Math.Cos(a), s = Math.Sin(a); return Matrix(.213 + c * .787 - s * .213, .715 - c * .715 - s * .715, .072 - c * .072 + s * .928, .213 - c * .213 + s * .143, .715 + c * .285 + s * .140, .072 - c * .072 - s * .283, .213 - c * .213 - s * .787, .715 - c * .715 + s * .715, .072 + c * .928 + s * .072); }
                case "con": return k => { for (int i = 0; i < 3; i++) k[i] = C1((k[i] - .5) * x0 + .5); };
                case "bri": return k => { for (int i = 0; i < 3; i++) k[i] = C1(k[i] * x0); };
                // as do Klipa
                case "gama": return k => { for (int i = 0; i < 3; i++) k[i] = Math.Pow(C1(k[i]), 1 / x0); };
                case "exp": { double e = Math.Pow(2, x0); return k => { for (int i = 0; i < 3; i++) { double q = Lin(k[i]) * e; k[i] = Enc(q <= .6 ? q : .6 + .4 * (1 - Math.Exp(-(q - .6) / .4))); } }; }
                case "temp": return k => { k[0] = C1(k[0] * (1 + x0 * .2)); k[2] = C1(k[2] * (1 - x0 * .2)); };
                case "verde": return k => { k[0] = C1(k[0] * (1 - x0 * .08)); k[1] = C1(k[1] * (1 + x0 * .1)); k[2] = C1(k[2] * (1 - x0 * .08)); };
                case "vib": return k => { double a = Math.Max(k[0], Math.Max(k[1], k[2])), b = Math.Min(k[0], Math.Min(k[1], k[2])), l = Lu(k), s = 1 + x0 * (1 - (a - b)); for (int i = 0; i < 3; i++) k[i] = C1(l + (k[i] - l) * s); };
                case "fosco": return k => { for (int i = 0; i < 3; i++) k[i] = k[i] * (1 - x0 * 1.35) + x0; };
                case "abre": return k => { double l = Lu(k), q = 1 + x0 * Math.Pow(1 - C1(l), 4); for (int i = 0; i < 3; i++) k[i] = C1(k[i] * q); };
                case "curva": case "cr": case "cg": case "cb": { Func<double, double> f = Curve(v); int only = o == "cr" ? 0 : o == "cg" ? 1 : o == "cb" ? 2 : -1; return k => { for (int i = 0; i < 3; i++) if (only < 0 || only == i) k[i] = C1(f(k[i])); }; }
                case "s": { return k => { for (int i = 0; i < 3; i++) { double q = k[i]; k[i] = q + (q * q * (3 - 2 * q) - q) * x0; } }; }
                case "tom":
                    { // mexe só nas cores perto de um matiz: centro, largura, saturação, luz, giro
                        double c0 = v[0], wide = v[1], ds = v[2], dl = v[3], dh = v.Length > 4 ? v[4] : 0; return k =>
                        {
                            double a = Math.Max(k[0], Math.Max(k[1], k[2])), b = Math.Min(k[0], Math.Min(k[1], k[2])), d = a - b; if (d < 1e-4) return; double h = a == k[0] ? (k[1] - k[2]) / d : a == k[1] ? 2 + (k[2] - k[0]) / d : 4 + (k[0] - k[1]) / d; h = (h * 60 + 360) % 360; double off = Math.Abs(h - c0); if (off > 180) off = 360 - off;
                            double q = (1 - Smooth(wide * .5, wide, off)) * Smooth(.02, .22, d); if (q <= 0) return; if (dh != 0) { double z = (h + dh * q + 360) % 360 / 60, x = d * (1 - Math.Abs(z % 2 - 1)); int g = (int)z; double[] t = g == 0 ? new[] { d, x, 0 } : g == 1 ? new[] { x, d, 0 } : g == 2 ? new[] { 0, d, x } : g == 3 ? new[] { 0, x, d } : g == 4 ? new[] { x, 0, d } : new[] { d, 0, x }; for (int i = 0; i < 3; i++) k[i] = t[i] + b; }
                            double l = Lu(k), s = 1 + ds * q, m = 1 + dl * q; for (int i = 0; i < 3; i++) k[i] = C1((l + (k[i] - l) * s) * m);
                        };
                    }
                // as dos filmes de rolo, na ordem do GlassMeter
                case "mix": return Matrix(v);
                case "pb": return k => { double y = Enc(v[0] * Lin(k[0]) + v[1] * Lin(k[1]) + v[2] * Lin(k[2])); k[0] = k[1] = k[2] = y; };
                case "fr": case "fg": case "fb": { int i = o == "fr" ? 0 : o == "fg" ? 1 : 2; int n = v.Length / 2; return k => { double q = k[i] * 255; int j = 0; while (j < n - 2 && q > v[j * 2 + 2]) j++; k[i] = C1((v[j * 2 + 1] + (v[j * 2 + 3] - v[j * 2 + 1]) * C1((q - v[j * 2]) / (v[j * 2 + 2] - v[j * 2]))) / 255); }; }
                case "fs": return k => { double l = Lu(k); for (int i = 0; i < 3; i++) k[i] = l + (k[i] - l) * (1 + x0); };
                case "papel": return k => { for (int i = 0; i < 3; i++) k[i] = C1((k[i] - .5) * (1 + 1.85 * x0) + .5); };
                case "filme": { double toe = v[0], top = 1 - v[2]; return Parse(new[] { "curva", "0", F(toe), "0.25", F(Math.Min(Math.Max(.5 - .25 * v[1], toe + .02), .45)), "0.5", "0.5", "0.78", F(Math.Max(Math.Min(.5 + .28 * v[1], top - .02), .55)), "1", F(top) }); }
            }
            throw new FormatException("conta desconhecida: " + o);
        }
        static double D(string s) { return double.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture); }
        static string F(double v) { return v.ToString("0.#####", CultureInfo.InvariantCulture); }

        /// <summary>O filtro aberto numa faixa de N quadros de N x N lado a lado, em RGBA, como CubeFile.Strip.</summary>
        public static byte[] Strip(string id)
        {
            Item it; if (id == null || !by.TryGetValue(id, out it)) throw new FormatException("filtro desconhecido: " + id); Op[] ops = it.Ops.Split(';').Select(x => x.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)).Where(x => x.Length > 0).Select(Parse).ToArray(); byte[] o = new byte[N * N * N * 4];
            System.Threading.Tasks.Parallel.For(0, N, () => new double[3], (b, st, k) => { for (int g = 0; g < N; g++) for (int r = 0; r < N; r++) { k[0] = r / (N - 1.0); k[1] = g / (N - 1.0); k[2] = b / (N - 1.0); for (int i = 0; i < ops.Length; i++) ops[i](k); int at = ((g * N + b) * N + r) * 4; for (int i = 0; i < 3; i++) o[at + i] = (byte)(C1(k[i]) * 255 + .5); o[at + 3] = 255; } return k; }, k => { }); return o;
        }
    }
}

using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text; using System.Threading; using Windows.AI.MachineLearning;

// Separa a voz do resto, dentro deste computador. A rede é a DeepFilterNet3, de Hendrik Schröter (MIT), e os pesos vão dentro do programa.
// Quem faz as contas é o executor de redes que já vem no Windows. O desenho da rede é montado aqui, só com operações antigas do ONNX.
namespace Klipa
{
    /// <summary>A rede que isola a voz. Uma só serve a várias linhas de execução: a memória de cada trecho fica com quem chama.</summary>
    sealed class RedeVoz : IDisposable
    {
        /// <summary>Quantos quadros de 10 ms por vez, faixas de frequência e quantas frequências graves são refeitas uma a uma.</summary>
        public const int S = 50 /* meio segundo cabe no cache do processador; com mais, os núcleos brigam pela memória */, Bands = 32, Low = 96, Ctx = 2; readonly LearningModelSession net; public static uint Cores = 1;
        public sealed class Memoria { internal object[] H = Enumerable.Range(0, 5).Select(i => (object)TensorFloat.CreateFromArray(new long[] { 1, 1, 256 }, new float[256])).ToArray(); internal object C = TensorFloat.CreateFromArray(new long[] { 1, 64, 4, Low }, new float[64 * 4 * Low]); }
        public RedeVoz() { using (Stream s = typeof(RedeVoz).Assembly.GetManifestResourceStream("voz.bin")) { byte[] b = new byte[s.Length]; int n = 0, r; while (n < b.Length && (r = s.Read(b, n, b.Length - n)) > 0) n += r; net = Fala.Open(Draw(b), new LearningModelDevice(LearningModelDeviceKind.Cpu), Cores); } }
        public void Dispose() { net.Dispose(); }
        /// <param name="erb">S+2 quadros de 32 faixas</param><param name="spec">2 x (S+2) x 96: parte real e depois a imaginária</param>
        public void Go(float[] erb, float[] spec, Memoria m, float[] mask, float[] coef, float[] talk)
        {
            // Tudo é solto na hora: são muitas voltas por minuto, e esperar o coletor de lixo encheria a memória.
            List<object> old = new List<object>(m.H) { m.C }; object e = TensorFloat.CreateFromArray(new long[] { 1, 1, S + Ctx, Bands }, erb), s = TensorFloat.CreateFromArray(new long[] { 1, 2, S + Ctx, Low }, spec); old.Add(e); old.Add(s);
            LearningModelBinding b = new LearningModelBinding(net); b.Bind("erb", e); b.Bind("spec", s); for (int i = 0; i < 5; i++) b.Bind("h" + i, m.H[i]); b.Bind("c", m.C);
            var o = net.Evaluate(b, "").Outputs; for (int i = 0; i < 5; i++) m.H[i] = o["nh" + i]; m.C = o["nc"]; foreach (var w in new[] { new KeyValuePair<string, float[]>("mask", mask), new KeyValuePair<string, float[]>("coef", coef), new KeyValuePair<string, float[]>("talk", talk) }) { object v = o[w.Key]; Fala.Copy(v, w.Value); old.Add(v); }
            foreach (object x in old) { IDisposable d = x as IDisposable; if (d != null) d.Dispose(); }
        }
        static Grafo Draw(byte[] file)
        {
            var dims = new Dictionary<string, int[]>(); var at = new Dictionary<string, int>(); int e = 0; while (file[e] != 10 || file[e + 1] != 10) e++; string[] rows = Encoding.ASCII.GetString(file, 0, e).Split('\n'); if (rows[0] != "KLVOZ1") throw new InvalidDataException("pesos da voz estragados"); int o = e + 2; foreach (string r in rows.Skip(1)) { string[] w = r.Trim().Split(' '); int[] d = w.Skip(1).Select(int.Parse).ToArray(); dims[w[0]] = d; at[w[0]] = o; o += d.Aggregate(1, (a, b) => a * b) * 2; } if (o != file.Length) throw new InvalidDataException("pesos da voz estragados");
            Grafo g = new Grafo(9); Func<string, string> W = n => { float[] v = new float[dims[n].Aggregate(1, (a, b) => a * b)]; for (int i = 0; i < v.Length; i++) v[i] = Pacote.Up(BitConverter.ToUInt16(file, at[n] + i * 2)); return g.Data(n, dims[n], v); };
            Func<string, int[], string> flip = (x, p) => g.Op("Transpose", x, "perm", p), fold = (x, p) => g.Op("Reshape", x + " " + g.Shape(p)); int[] one = { 1, 1 }, none = { 0, 0, 0, 0 }, side = { 0, 1, 0, 1 }; Func<string, string> relu = x => g.Op("Relu", x);
            // Uma convolução por canal e depois uma que mistura os canais; "step" 2 reduz as frequências pela metade.
            Func<string, string, string> mix = (x, n) => g.Op("Conv", x + " " + W(n + ".w") + " " + W(n + ".b"), "kernel_shape", one, "group", 1, "pads", none, "strides", one, "dilations", one);
            Func<string, string, int, string> down = (x, n, step) => relu(mix(g.Op("Conv", x + " " + W(n + ".d"), "kernel_shape", new[] { 1, 3 }, "group", 64, "pads", side, "strides", new[] { 1, step }, "dilations", one), n));
            Func<string, string, string> up = (x, n) => relu(mix(g.Op("ConvTranspose", x + " " + W(n + ".d"), "kernel_shape", new[] { 1, 3 }, "group", 64, "pads", side, "strides", new[] { 1, 2 }, "output_padding", new[] { 0, 1 }, "dilations", one), n));
            Func<string, string, string> pass = (x, n) => relu(g.Op("Conv", x + " " + W(n + ".w") + " " + W(n + ".b"), "kernel_shape", one, "group", 64, "pads", none, "strides", one, "dilations", one));
            Func<string, string, string> lin = (x, n) => { int[] d = dims[n]; return fold(flip(g.Op("MatMul", flip(fold(x, new[] { S, d[0], d[1] }), new[] { 1, 0, 2 }) + " " + W(n)), new[] { 1, 0, 2 }), new[] { 1, S, d[0] * d[2] }); };
            int state = 0; Func<string, string, string> gru = (x, n) => { int k = state++; string[] y = g.Many("GRU", fold(x, new[] { S, 1, 256 }) + " " + W(n + ".w") + " " + W(n + ".r") + " " + W(n + ".b") + " . " + g.In("h" + k, Grafo.F32, 1, 1, 256), 2, "hidden_size", 256, "linear_before_reset", 1); g.Out(y[1], "nh" + k, Grafo.F32, 1, 1, 256); return fold(y[0], new[] { 1, S, 256 }); };
            // o que entra: o volume de cada faixa e as frequências graves, com dois quadros de antes
            string e0 = relu(g.Op("Conv", g.In("erb", Grafo.F32, 1, 1, S + Ctx, Bands) + " " + W("e0.w") + " " + W("e0.b"), "kernel_shape", new[] { 3, 3 }, "group", 1, "pads", side, "strides", one, "dilations", one)), e1 = down(e0, "e1", 2), e2 = down(e1, "e2", 2), e3 = down(e2, "e3", 1);
            string c0 = relu(mix(g.Op("Conv", g.In("spec", Grafo.F32, 1, 2, S + Ctx, Low) + " " + W("c0.d"), "kernel_shape", new[] { 3, 3 }, "group", 2, "pads", side, "strides", one, "dilations", one), "c0")), c1 = down(c0, "c1", 2);
            string emb = g.Op("Add", fold(flip(e3, new[] { 0, 2, 3, 1 }), new[] { 1, S, 512 }) + " " + relu(lin(fold(flip(c1, new[] { 0, 2, 3, 1 }), new[] { 1, S, 3072 }), "ce"))); emb = relu(lin(gru(relu(lin(emb, "ei")), "eg"), "eo"));
            g.Out(g.Op("Sigmoid", g.Op("Add", g.Op("MatMul", emb + " " + W("l.w")) + " " + W("l.b"))), "talk", Grafo.F32, 1, S, 1);
            // quanto fica de cada faixa
            string d3 = flip(fold(relu(lin(gru(gru(relu(lin(emb, "di")), "dg"), "dh"), "do")), new[] { 1, S, 8, 64 }), new[] { 0, 3, 1, 2 }), x3 = down(g.Op("Add", pass(e3, "p3") + " " + d3), "t3", 1), x2 = up(g.Op("Add", pass(e2, "p2") + " " + x3), "t2"), x1 = up(g.Op("Add", pass(e1, "p1") + " " + x2), "t1");
            g.Out(g.Op("Sigmoid", g.Op("Conv", g.Op("Add", pass(e0, "p0") + " " + x1) + " " + W("m.w") + " " + W("m.b"), "kernel_shape", new[] { 1, 3 }, "group", 1, "pads", side, "strides", one, "dilations", one)), "mask", Grafo.F32, 1, 1, S, Bands);
            // o filtro das frequências graves: 5 quadros vizinhos somados com pesos que a rede escolhe
            string y1 = g.Op("Add", gru(gru(relu(lin(emb, "fi")), "fg"), "fh") + " " + lin(emb, "fs")), c = g.Op("Concat", g.In("c", Grafo.F32, 1, 64, 4, Low) + " " + c0, "axis", 2); g.Out(g.Op("Slice", c, "axes", new[] { 2 }, "starts", new[] { S }, "ends", new[] { S + 4 }), "nc", Grafo.F32, 1, 64, 4, Low);
            string w5 = relu(mix(g.Op("Conv", c + " " + W("fp.d"), "kernel_shape", new[] { 5, 1 }, "group", 2, "pads", none, "strides", one, "dilations", one), "fp")); g.Out(g.Op("Add", fold(g.Op("Tanh", lin(y1, "fo")), new[] { 1, S, Low, 10 }) + " " + flip(w5, new[] { 0, 2, 3, 1 })), "coef", Grafo.F32, 1, S, Low, 10);
            return g;
        }
    }

    /// <summary>Do som para a rede e de volta, com um canal. Guarda o espaço de trabalho, então cada linha de execução tem o seu.</summary>
    sealed unsafe class Isolar
    {
        const int N = Onda960.N, H = Onda960.H, Bins = Onda960.Bins, Bands = RedeVoz.Bands, Low = RedeVoz.Low, S = RedeVoz.S; static readonly int[] Band = Mesa.Bins; readonly RedeVoz net; readonly float[] spec, erb, low; readonly Onda960 f = new Onda960();
        readonly float[] t = new float[N], tail = new float[H], mean = new float[Bands], unit = new float[Low], ie = new float[(S + 2) * Bands], ic = new float[2 * (S + 2) * Low], mask = new float[S * Bands], coef = new float[S * Low * 10], talk = new float[S], z = new float[Bins * 2], pw = new float[Bands]; public readonly float[] Out;
        /// <param name="max">o maior trecho, em amostras</param>
        public Isolar(RedeVoz net, int max) { this.net = net; int all = ((max + H - 1) / H + S) / S * S + 4; spec = new float[all * Bins * 2]; erb = new float[all * Bands]; low = new float[all * Low * 2]; Out = new float[max]; }
        /// <summary>Quanto aumentar antes da rede, que emudece gravação baixa: as partes mais fortes vão para perto de -20 dB. O volume volta ao que era na saída.</summary>
        static float Level(float[] x, int len) { List<float> l = new List<float>(); for (int i = 0; i + H <= len; i += H) { float e = 0; for (int k = i; k < i + H; k++) e += x[k] * x[k]; if (e > H * 1e-10f) l.Add(e / H); } if (l.Count < 10) return 1; l.Sort(); return (float)Math.Max(0.1, Math.Min(300, 0.1 / Math.Sqrt(l[l.Count * 9 / 10]))); }
        /// <summary>Isola a voz de um trecho e deixa em Out, alinhada com a entrada. O retrato soma os quadros entre "a" e "b" (em amostras).</summary>
        public bool Go(float[] x, int len, Func<bool> stop, Retrato face = null, int a = 0, int b = int.MaxValue)
        {
            int frames = (len + H - 1) / H + 1, ready = 0; float full = 0, up = Level(x, len), dn = 1 / up; RedeVoz.Memoria mem = new RedeVoz.Memoria(); Array.Clear(tail, 0, H); for (int i = 0; i < Bands; i++) mean[i] = -60 - 30f * i / (Bands - 1); for (int i = 0; i < Low; i++) unit[i] = 0.001f - 0.0009f * i / (Low - 1);
            fixed (float* sp = spec) fixed (float* er = erb) fixed (float* lo = low) fixed (float* tp = t) fixed (float* zp = z) fixed (float* co = coef) fixed (float* pp = pw)
                for (int at = 0; at < frames; at += S)
                {
                    if (stop != null && stop()) return false;
                    for (; ready < at + S + 4; ready++)
                    {
                        int from = (ready - 1) * H; for (int i = 0; i < N; i++) { int k = from + i; tp[i] = k >= 0 && k < len ? x[k] * Onda960.Win[i] * up : 0; } float* s = sp + ready * Bins * 2; f.Go(tp, s, 1f / N); float* c = s; float* eo = er + ready * Bands; float* l = lo + ready * Low * 2;
                        for (int j = 0; j < Bands; j++) { float p = 0; int n = Band[j]; for (int i = 0; i < n; i++, c += 2) p += c[0] * c[0] + c[1] * c[1]; float db = (float)(Math.Log10(p / n + 1e-10f) * 10); mean[j] = db * 0.01f + mean[j] * 0.99f; eo[j] = (db - mean[j]) / 40; }
                        for (int i = 0; i < Low; i++) { float u = s[i * 2], w = s[i * 2 + 1]; unit[i] = (float)Math.Sqrt(u * u + w * w) * 0.01f + unit[i] * 0.99f; float g = 1 / (float)Math.Sqrt(unit[i]); l[i * 2] = u * g; l[i * 2 + 1] = w * g; }
                    }
                    // a rede olha dois quadros à frente: o quadro t recebe de t a t+2
                    for (int i = 0; i < S + 2; i++) { Array.Copy(erb, (at + i) * Bands, ie, i * Bands, Bands); float* l = lo + (at + i) * Low * 2; for (int k = 0; k < Low; k++) { ic[i * Low + k] = l[k * 2]; ic[(S + 2 + i) * Low + k] = l[k * 2 + 1]; } } net.Go(ie, ic, mem, mask, coef, talk);
                    for (int i = 0; i < S && at + i < frames; i++)
                    {
                        int fr = at + i, k = 0; float* s = sp + fr * Bins * 2; for (int j = 0; j < Bands; j++) { float g = mask[i * Bands + j]; for (int n = 0; n < Band[j]; n++, k++) { zp[k * 2] = s[k * 2] * g; zp[k * 2 + 1] = s[k * 2 + 1] * g; } }
                        for (k = 0; k < Low; k++) { float re = 0, im = 0; float* c = co + (i * Low + k) * 10; for (int o = 0; o < 5; o++) { int q = fr - 2 + o; if (q < 0) continue; float* v = sp + (q * Bins + k) * 2; re += v[0] * c[o * 2] - v[1] * c[o * 2 + 1]; im += v[0] * c[o * 2 + 1] + v[1] * c[o * 2]; } zp[k * 2] = re; zp[k * 2 + 1] = im; }
                        // onde sobrou pouco, tira mais um pouco (o acabamento de Valin)
                        for (k = 0; k < Bins; k++) { float e = zp[k * 2] * zp[k * 2] + zp[k * 2 + 1] * zp[k * 2 + 1], w = s[k * 2] * s[k * 2] + s[k * 2 + 1] * s[k * 2 + 1] + 1e-20f; if (e >= w) continue; e /= w; float g = 1.02f / (1 + 0.02f / (e * (3 - 2 * (float)Math.Sqrt(e)) + 1e-9f)); zp[k * 2] *= g; zp[k * 2 + 1] *= g; }
                        float lowE = 1e-20f, rest = 0; for (k = 0; k < 4; k++) lowE += zp[k * 2] * zp[k * 2] + zp[k * 2 + 1] * zp[k * 2 + 1]; for (k = 4; k < 80; k++) rest += zp[k * 2] * zp[k * 2] + zp[k * 2 + 1] * zp[k * 2 + 1]; full = Math.Max(rest, full * 0.8f); if (lowE > full * 8) { float g = (float)Math.Sqrt(full * 8 / lowE); for (k = 0; k < 8; k++) zp[k] *= g; } zp[0] = zp[1] = 0; zp[2] *= 0.25f; zp[3] *= 0.25f; // ronco: voz nenhuma é só grave
                        for (k = 0; k < Bins * 2; k++) zp[k] *= dn;
                        if (face != null && fr * H >= a && fr * H < b) { k = 0; for (int j = 0; j < Bands; j++) { float p = 0; for (int n = 0; n < Band[j]; n++, k++) p += zp[k * 2] * zp[k * 2] + zp[k * 2 + 1] * zp[k * 2 + 1]; pp[j] = p / Band[j]; } face.Frame(pp, talk[i]); }
                        f.Back(zp, tp); int to = (fr - 1) * H; if (fr > 0) for (int n = 0; n < H && to + n < len; n++) Out[to + n] = tail[n] + tp[n] * Onda960.Win[n]; for (int n = 0; n < H; n++) tail[n] = tp[H + n] * Onda960.Win[H + n];
                    }
                }
            return true;
        }
    }

    /// <summary>A fila que separa a voz por trás enquanto a pessoa edita. Começa pelo que está perto da agulha e usa um núcleo por bloco.</summary>
    public static class VozFila
    {
        /// <summary>Um pedaço de arquivo que o projeto usa, em segundos do arquivo, e a distância dele até a agulha.</summary>
        public sealed class Pedido { public string Path; public int Track; public double A, B, Dur, Far; }
        sealed class Parte { public VozFeita V; public int I; public double Far; } const int Rate = AudioReader.Rate, Warm = 2 * Rate; static readonly object key = new object(); static List<Parte> want = new List<Parte>(); static readonly HashSet<string> doing = new HashSet<string>(); static int hands; static RedeVoz net; public static int Hands = Math.Max(1, Math.Min(8, Environment.ProcessorCount / 2));
        /// <summary>Um bloco ficou pronto ou não deu certo. Chega em outra linha de execução.</summary>
        public static event Action Changed;
        /// <summary>O que um projeto precisa, a partir da agulha.</summary>
        public static List<Pedido> Of(Project p, double now)
        {
            var l = new List<Pedido>(); HashSet<Clip> talk = new HashSet<Clip>(Falado.Baixa(p) ? Falado.Quem(p) : new List<Clip>()); foreach (Track t in p.Tracks) foreach (Clip c in t.Clips) foreach (Pedido q in Of(c, talk.Contains(c))) { q.Far = now < c.Start ? c.Start - now : now > c.End ? (now - c.End) * 2 + 5 : -Math.Min(1e6, c.SrcTime(now)); l.Add(q); } return l;
        }
        /// <summary>O pedaço de arquivo de um clipe, com um segundo de sobra de cada lado para as transições. Vazio se ele não usa a voz separada.</summary>
        public static IEnumerable<Pedido> Of(Clip c, bool any = false) { if ((any || c.Voz > 0) && c.Sounds && !c.Mute && c.Path != "") { double a = c.In, b = c.SrcTime(c.End - 1e-6); yield return new Pedido { Path = c.Path, Track = c.Sound, A = Math.Max(0, Math.Min(a, b) - 1), B = Math.Max(a, b) + 1, Dur = c.SrcDur }; } }
        static IEnumerable<int> Blocks(Pedido p) { double b = p.Dur > 0 ? Math.Min(p.B, p.Dur) : p.B; int z = (int)((long)(b * Rate - 1) / VozFeita.Block); for (int i = (int)((long)(p.A * Rate) / VozFeita.Block); i <= z; i++) yield return i; }
        static int ask; static List<Pedido> last = new List<Pedido>(); static readonly object turn = new object();
        /// <summary>O mesmo, sem segurar quem chama: só o último pedido vale.</summary>
        public static void Later(List<Pedido> all) { int me = Interlocked.Increment(ref ask); ThreadPool.QueueUserWorkItem(delegate { lock (turn) if (me == ask) try { last = all; Want(all); } catch (Exception e) { Log.Write("fila da voz", e); } Action a = Changed; if (a != null) a(); }); }
        static readonly List<List<Pedido>> firm = new List<List<Pedido>>(); // o que as exportações esperam: continua na fila mesmo que o projeto aberto mude
        /// <summary>O nome do arquivo e o motivo, uma vez por arquivo.</summary>
        public static event Action<string, string> Failed;
        /// <summary>Troca a lista do que falta. O que já está sendo feito termina.</summary>
        public static void Want(List<Pedido> all)
        {
            var l = new List<Parte>(); var seen = new HashSet<string>(); lock (firm) all = all.Concat(firm.SelectMany(x => x)).ToList(); foreach (Pedido p in all) { VozFeita v = VozFeita.Of(p.Path, p.Track); if (v == null || v.Error != null) continue; double here = p.Far < 0 ? -p.Far : 0; foreach (int i in Blocks(p)) if (!v.Has(i) && seen.Add(v.Folder + i)) { double at = i * (double)VozFeita.Block / Rate, far = p.Far < 0 ? (at + 20 < here ? here - at + 60 : Math.Max(0, at - here)) : p.Far + Math.Max(0, at - p.A); l.Add(new Parte { V = v, I = i, Far = far }); } }
            l.Sort((a, b) => a.Far.CompareTo(b.Far)); lock (key) { want = l; Monitor.PulseAll(key); while (hands < Math.Min(Hands, want.Count)) { hands++; Thread t = new Thread(Work); t.IsBackground = true; t.Priority = ThreadPriority.BelowNormal; t.Name = "voz"; t.Start(); } }
        }
        /// <summary>De 0 a 1, quanto do pedido já está pronto; -1 se este arquivo não pôde ser separado.</summary>
        public static double Part(IEnumerable<Pedido> all) { int n = 0, k = 0; foreach (Pedido p in all) { VozFeita v = VozFeita.Of(p.Path, p.Track); if (v == null) continue; if (v.Error != null) return -1; foreach (int i in Blocks(p)) { n++; if (v.Has(i)) k++; } } return n == 0 ? 1 : (double)k / n; }
        /// <summary>Espera tudo ficar pronto, para exportar. "go" recebe de 0 a 1 e responde se é para continuar.</summary>
        public static bool Finish(Project p, Func<double, bool> go) { List<Pedido> l = Of(p, 0); if (l.Count == 0) return true; lock (firm) firm.Add(l); try { lock (turn) Want(last); while (true) { double d = Part(l); if (!go(Math.Max(0, d))) return false; if (l.All(x => { double q = Part(new[] { x }); return q >= 1 || q < 0; })) return true; Thread.Sleep(50); } } finally { lock (firm) firm.Remove(l); } }
        static void Work()
        {
            Com.InitThread(); AudioReader r = null; VozFeita of = null; Isolar iso = null; int max = Warm + VozFeita.Block + VozFeita.Seam; float[] st = new float[max * 2], mono = new float[max];
            try
            {
                while (true)
                {
                    Parte p = null; lock (key) { for (int wait = 0; ; wait++) { while (want.Count > 0) { Parte q = want[0]; want.RemoveAt(0); if (q.V.Error == null && !q.V.Has(q.I) && doing.Add(q.V.Folder + q.I)) { p = q; break; } } if (p != null || wait > 0) break; Monitor.Wait(key, 8000); } if (p == null) { hands--; if (hands == 0 && net != null) { net.Dispose(); net = null; } return; } }
                    try
                    {
                        lock (typeof(RedeVoz)) if (net == null) net = new RedeVoz(); if (iso == null) iso = new Isolar(net, max); if (of != p.V) { if (r != null) r.Dispose(); r = null; r = new AudioReader(p.V.Path_, p.V.Track); of = p.V; }
                        long at = (long)p.I * VozFeita.Block; int warm = (int)Math.Min(Warm, at), len = warm + VozFeita.Block + VozFeita.Seam; r.Seek(at - warm); r.Read(st, 0, len); One(st, mono, len); Retrato face = new Retrato(); iso.Go(mono, len, null, face, warm, warm + VozFeita.Block); p.V.Save(p.I, iso.Out, warm, face);
                    }
                    catch (Exception e) { Log.Write("separar a voz", e); bool first = p.V.Error == null; p.V.Error = ExportJob.IsDisk(e) ? "Falta espaço no disco." : !File.Exists(p.V.Path_) ? "O arquivo não foi encontrado." : e.Message; Action<string, string> f = Failed; if (first && f != null) f(Path.GetFileName(p.V.Path_), p.V.Error); if (r != null) r.Dispose(); r = null; of = null; }
                    finally { lock (key) doing.Remove(p.V.Folder + p.I); } Action a = Changed; if (a != null) a();
                }
            }
            finally { if (r != null) r.Dispose(); }
        }
        /// <summary>De dois canais para um. Se um lado está mudo ou os lados se anulam, vale só o mais forte: assim a voz gravada num ouvido só vai para o meio.</summary>
        internal static void One(float[] s, float[] m, int n) { double l = 1e-9, r = 1e-9, x = 0; for (int i = 0; i < n; i++) { double a = s[i * 2], b = s[i * 2 + 1]; l += a * a; r += b * b; x += a * b; } bool alone = l < r * 0.01 || r < l * 0.01 || x < -0.3 * Math.Sqrt(l * r); float gl = alone ? (l > r ? 1 : 0) : 0.5f, gr = alone ? 1 - gl : 0.5f; for (int i = 0; i < n; i++) m[i] = s[i * 2] * gl + s[i * 2 + 1] * gr; }
    }
}

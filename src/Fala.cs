using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text; using System.Threading; using System.Threading.Tasks; using System.Web.Script.Serialization; using System.Runtime.InteropServices; using Windows.AI.MachineLearning; using Windows.Foundation; using Windows.Storage.Streams;

// Transcreve fala dentro deste computador. A rede é a Parakeet TDT 0.6B v3, da NVIDIA (CC BY 4.0), que a pessoa baixa se quiser.
// Quem faz as contas é o executor de redes que já vem no Windows, na placa de vídeo quando dá e no processador quando não dá.
// O pacote só tem números. O desenho da rede é montado aqui, só com operações antigas do ONNX, para funcionar também em Windows mais velhos.
namespace Klipa
{

    /// <summary>O arquivo baixado: os pesos da rede, comprimidos, e o vocabulário. Quem monta é ferramentas/fala.js.</summary>
    sealed unsafe class Pacote : IDisposable
    {
        sealed class Peso { public int[] D; public int K, L; public long O; }
        readonly FileStream f; readonly Dictionary<string, Peso> all = new Dictionary<string, Peso>(); readonly long at; readonly int block; public readonly string[] Vocab;
        public Pacote(string path)
        {
            f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16);
            try
            {
                byte[] h = Read(0, 12); if (Encoding.ASCII.GetString(h, 0, 8) != "KLFALA1\n") throw new InvalidDataException("não é um pacote de fala"); int n = BitConverter.ToInt32(h, 8); if (n < 2 || n > 1 << 24) throw new InvalidDataException("pacote de fala estragado"); at = 12 + n;
                var j = new JavaScriptSerializer { MaxJsonLength = 1 << 25 }.Deserialize<Dictionary<string, object>>(Encoding.UTF8.GetString(Read(12, n))); block = (int)j["bloco"]; if (block != 64) throw new InvalidDataException("pacote de fala de outra versão"); Vocab = ((System.Collections.IEnumerable)j["vocab"]).Cast<string>().ToArray();
                foreach (Dictionary<string, object> p in (System.Collections.IEnumerable)j["pesos"]) { Peso w = new Peso { D = ((System.Collections.IEnumerable)p["d"]).Cast<int>().ToArray(), K = (int)p["k"], L = (int)p["l"], O = Convert.ToInt64(p["o"]) }; if (w.K < 2 || w.K > 16 || w.O < 0 || w.L < 0 || at + w.O + w.L > f.Length || w.D.Any(d => d < 1) || w.L != (w.K == 16 ? Size(w.D) * 2 : (Size(w.D) + block - 1) / block * 2 + (Size(w.D) * w.K + 7) / 8)) throw new InvalidDataException("pacote de fala estragado"); all[(string)p["n"]] = w; }
            }
            catch { f.Dispose(); throw; }
        }
        static long Size(int[] d) { long n = 1; foreach (int x in d) n *= x; return n; }
        byte[] Read(long o, int n) { byte[] b = new byte[n]; lock (f) { f.Position = o; int k = 0, r; while (k < n && (r = f.Read(b, k, n - k)) > 0) k += r; if (k < n) throw new EndOfStreamException("pacote de fala incompleto"); } return b; }
        /// <summary>O formato do peso. "nome#0" e "nome#1" são a primeira e a segunda metade das colunas.</summary>
        public int[] Dims(string n) { int i = n.IndexOf('#'); if (i < 0) return all[n].D; int[] d = all[n.Substring(0, i)].D; return new[] { d[0], d[1] / 2 }; }
        /// <summary>O peso em precisão simples.</summary>
        public float[] Full(string n)
        {
            int cut = n.IndexOf('#'); if (cut >= 0) { float[] a = Full(n.Substring(0, cut)); int[] d = Dims(n); float[] half = new float[d[0] * d[1]]; for (int i = 0; i < d[0]; i++) Array.Copy(a, (i * 2 + n[cut + 1] - '0') * d[1], half, i * d[1], d[1]); return half; }
            Peso w = all[n]; byte[] b = Read(at + w.O, w.L); int c = (int)Size(w.D); float[] r = new float[c];
            fixed (byte* p = b) fixed (float* o = r) { if (w.K == 16) { ushort* h = (ushort*)p; for (int i = 0; i < c; i++) o[i] = Up(h[i]); } else Open(p, w.K, c, o); } return r;
        }
        /// <summary>O peso em meia precisão, do jeito que vai para a placa de vídeo.</summary>
        public byte[] Half(string n) { Peso w; if (all.TryGetValue(n, out w) && w.K == 16) return Read(at + w.O, w.L); return Half(Full(n)); }
        public static byte[] Half(float[] v) { byte[] r = new byte[v.Length * 2]; Many(v.Length, (a, b) => { fixed (byte* p = r) fixed (float* s = v) { ushort* o = (ushort*)p; for (int i = a; i < b; i++) o[i] = Down(s[i]); } }); return r; }
        /// <summary>Os pesos em 8 bits (0 a 255, com o zero em 128) e a escala de cada coluna, do jeito que o processador multiplica mais rápido.</summary>
        public byte[] Tiny(string n, out float[] scale)
        {
            float[] v = Full(n), s = new float[Dims(n)[1]]; int w = s.Length; byte[] q = new byte[v.Length];
            Many(v.Length, (a, b) => { float[] m = new float[w]; fixed (float* p = v) fixed (float* t = m) for (int r = a / w; r < (b + w - 1) / w; r++) { float* x = p + r * w; for (int c = 0; c < w; c++) { float f = x[c] < 0 ? -x[c] : x[c]; if (f > t[c]) t[c] = f; } } lock (s) for (int c = 0; c < w; c++) if (m[c] > s[c]) s[c] = m[c]; });
            for (int c = 0; c < w; c++) s[c] = Math.Max(s[c] / 127, 1e-9f); float[] i = s.Select(x => 1 / x).ToArray(); Many(v.Length, (a, b) => { fixed (float* p = v) fixed (float* t = i) fixed (byte* o = q) for (int k = a, c = a % w; k < b; k++) { o[k] = (byte)(int)(p[k] * t[c] + 128.5f); if (++c == w) c = 0; } }); scale = s; return q;
        }
        /// <summary>Divide a conta entre os núcleos, em pedaços de 256 mil números.</summary>
        static void Many(int n, Action<int, int> go) { const int U = 1 << 18; Parallel.For(0, (n + U - 1) / U, g => go(g * U, Math.Min(n, (g + 1) * U))); }
        void Open(byte* p, int k, int c, float* o)
        {
            ushort* scale = (ushort*)p; byte* from = p + (c + block - 1) / block * 2; int top = 1 << (k - 1), mask = (1 << k) - 1, size = block; /* cada bloco tem 64 números, então começa num byte inteiro */
            Many(c, (a, z) => { byte* q = from + (long)a * k / 8; int n = 0; uint ac = 0; for (int i = a; i < z; ) { float s = Up(scale[i / size]); int e = Math.Min(z, i + size); for (; i < e; i++) { while (n < k) { ac |= (uint)*q++ << n; n += 8; } o[i] = ((int)(ac & mask) - top) * s; ac >>= k; n -= k; } } });
        }
        internal static float Up(ushort h) { uint s = (uint)(h & 0x8000) << 16; int e = h >> 10 & 31, m = h & 1023; if (e == 0) { float f = m * 5.9604645e-8f; return s != 0 ? -f : f; } uint b = s | (e == 31 ? 0x7F800000u : (uint)(e + 112) << 23) | (uint)m << 13; return *(float*)&b; }
        static ushort Down(float v) { uint s = *(uint*)&v >> 16 & 0x8000; float a = Math.Min(Math.Abs(v), 65504f) * 1.92592994e-34f /* 2^-112 */; uint u = *(uint*)&a; return (ushort)(s | (u + 0xFFF + (u >> 13 & 1)) >> 13); }
        public void Dispose() { f.Dispose(); }
    }

    /// <summary>Escreve o desenho de uma rede no formato ONNX (protobuf).</summary>
    sealed class Grafo
    {
        sealed class Pb
        {
            public readonly MemoryStream M = new MemoryStream(); public Pb Var(ulong v) { while (v > 127) { M.WriteByte((byte)(v | 128)); v >>= 7; } M.WriteByte((byte)v); return this; }
            public Pb Num(int f, long v) { Var((ulong)f << 3); return Var((ulong)v); } public Pb Raw(int f, byte[] b) { Var((ulong)f << 3 | 2); Var((ulong)b.Length); M.Write(b, 0, b.Length); return this; }
            public Pb Txt(int f, string s) { return Raw(f, Encoding.UTF8.GetBytes(s)); } public Pb Sub(int f, Pb p) { return Raw(f, p.M.ToArray()); } public Pb Real(int f, float v) { Var((ulong)f << 3 | 5); M.Write(BitConverter.GetBytes(v), 0, 4); return this; }
        }
        public const int F32 = 1, U8 = 2, I8 = 3, I32 = 6, I64 = 7, F16 = 10; readonly Pb graph = new Pb(); readonly List<KeyValuePair<byte[], byte[]>> big = new List<KeyValuePair<byte[], byte[]>>(); readonly HashSet<string> have = new HashSet<string>(); int n; readonly int opset;
        public Grafo(int opset) { this.opset = opset; }
        /// <summary>Uma operação. As entradas vão separadas por espaço (um ponto é uma entrada vazia) e os atributos em pares nome, valor. Devolve o nome da saída, ou "nome:0", "nome:1" quando são várias.</summary>
        public string Op(string op, string inputs, params object[] a) { return Many(op, inputs, 1, a)[0]; }
        public string[] Many(string op, string inputs, int outs, params object[] a)
        {
            Pb p = new Pb(); foreach (string i in inputs.Split(' ')) p.Txt(1, i == "." ? "" : i); string[] o = Enumerable.Range(0, outs).Select(i => "n" + n + "_" + i).ToArray(); n++; foreach (string s in o) p.Txt(2, s); p.Txt(4, op);
            for (int i = 0; i < a.Length; i += 2)
            {
                Pb q = new Pb().Txt(1, (string)a[i]); object v = a[i + 1]; if (v is int) q.Num(3, (int)v).Num(20, 2); else if (v is float) q.Real(2, (float)v).Num(20, 1); else { foreach (int x in (int[])v) q.Num(8, x); q.Num(20, 7); } p.Sub(5, q);
            }
            graph.Sub(1, p); return o;
        }
        public string Data(string name, int type, int[] dims, byte[] raw) { if (!have.Add(name)) return name; Pb t = new Pb(); foreach (int d in dims) t.Num(1, d); t.Num(2, type).Txt(8, name).Var(9 << 3 | 2).Var((ulong)raw.Length); big.Add(new KeyValuePair<byte[], byte[]>(t.M.ToArray(), raw)); return name; }
        public string Data(string name, int[] dims, float[] v) { byte[] b = new byte[v.Length * 4]; System.Buffer.BlockCopy(v, 0, b, 0, b.Length); return Data(name, F32, dims, b); }
        public bool Has(string name) { return have.Contains(name); }
        public string Shape(params int[] d) { byte[] b = new byte[d.Length * 8]; for (int i = 0; i < d.Length; i++) BitConverter.GetBytes((long)d[i]).CopyTo(b, i * 8); return Data("s" + string.Join("x", d), I64, new[] { d.Length }, b); }
        public string In(string name, int type, params int[] d) { graph.Sub(11, Info(name, type, d)); return name; }
        public void Out(string from, string name, int type, params int[] d) { graph.Sub(1, new Pb().Txt(1, from).Txt(2, name).Txt(4, "Identity")); graph.Sub(12, Info(name, type, d)); }
        static Pb Info(string name, int type, int[] d) { Pb s = new Pb(); foreach (int x in d) s.Sub(1, new Pb().Num(1, x)); return new Pb().Txt(1, name).Sub(2, new Pb().Sub(1, new Pb().Num(1, type).Sub(2, s))); }
        /// <summary>O arquivo pronto, em pedaços para juntar.</summary>
        public IEnumerable<byte[]> Done()
        {
            graph.Txt(2, "klipa"); long size = graph.M.Length; List<byte[]> heads = new List<byte[]>(); foreach (var b in big) { long l = b.Key.Length + b.Value.Length; byte[] h = new Pb().Var(5 << 3 | 2).Var((ulong)l).M.ToArray(); heads.Add(h); size += h.Length + l; }
            byte[] top = new Pb().Num(1, 4).Txt(2, "Klipa").Sub(8, new Pb().Txt(1, "").Num(2, opset)).Var(7 << 3 | 2).Var((ulong)size).M.ToArray(); yield return top; yield return graph.M.ToArray(); for (int i = 0; i < big.Count; i++) { yield return heads[i]; yield return big[i].Key; yield return big[i].Value; big[i] = new KeyValuePair<byte[], byte[]>(null, null); }
        }
    }

    /// <summary>Do som para o desenho que a rede lê: 128 faixas de frequência, 100 vezes por segundo.</summary>
    static class Mel
    {
        public const int Rate = 16000, Hop = 160, N = 512, Bands = 128; static readonly float[][] bank; static readonly int[] first; static readonly double[] win = new double[N], cos = new double[N / 2], sin = new double[N / 2]; static readonly int[] rev = new int[N];
        static Mel()
        {
            for (int i = 0; i < 400; i++) win[56 + i] = .5 - .5 * Math.Cos(2 * Math.PI * i / 399); for (int i = 0; i < N / 2; i++) { cos[i] = Math.Cos(2 * Math.PI * i / N); sin[i] = -Math.Sin(2 * Math.PI * i / N); } for (int i = 0; i < N; i++) { int r = 0; for (int b = 0; b < 9; b++) if ((i >> b & 1) != 0) r |= 256 >> b; rev[i] = r; }
            Func<double, double> hz = m => m < 15 ? m * 200 / 3 : 1000 * Math.Exp((m - 15) * Math.Log(6.4) / 27); double top = 15 + Math.Log(8) / (Math.Log(6.4) / 27); double[] f = Enumerable.Range(0, Bands + 2).Select(i => hz(top * i / (Bands + 1))).ToArray(); bank = new float[Bands][]; first = new int[Bands];
            for (int b = 0; b < Bands; b++) { float[] w = new float[N / 2 + 1]; for (int k = 0; k <= N / 2; k++) { double x = k * (double)Rate / N; w[k] = (float)(Math.Max(0, Math.Min((x - f[b]) / (f[b + 1] - f[b]), (f[b + 2] - x) / (f[b + 2] - f[b + 1]))) * 2 / (f[b + 2] - f[b])); } int a = Array.FindIndex(w, v => v > 0), z = Array.FindLastIndex(w, v => v > 0); first[b] = Math.Max(0, a); bank[b] = a < 0 ? new float[0] : w.Skip(a).Take(z - a + 1).ToArray(); }
        }
        /// <summary>Preenche "to" ([quadros, faixas]) e devolve quantos quadros têm som de verdade.</summary>
        public static int Make(float[] pcm, int at, int count, float[] to, int row)
        {
            int frames = count / Hop; if (frames < 2) return 0; float[] x = new float[count + N]; x[N / 2] = pcm[at]; for (int i = 1; i < count; i++) x[N / 2 + i] = pcm[at + i] - .97f * pcm[at + i - 1];
            Parallel.For(0, (frames + 63) / 64, g =>
            {
                double[] re = new double[N], im = new double[N]; float[] pw = new float[N / 2 + 1];
                for (int t = g * 64; t < Math.Min(frames, g * 64 + 64); t++)
                {
                    for (int i = 0; i < N; i++) { re[rev[i]] = x[t * Hop + i] * win[i]; im[i] = 0; }
                    for (int s = 1, step = N / 2; s < N; s <<= 1, step >>= 1) for (int k = 0; k < N; k += s << 1) for (int j = 0, w = 0; j < s; j++, w += step) { int a = k + j, b = a + s; double r = re[b] * cos[w] - im[b] * sin[w], q = re[b] * sin[w] + im[b] * cos[w]; re[b] = re[a] - r; im[b] = im[a] - q; re[a] += r; im[a] += q; }
                    for (int k = 0; k <= N / 2; k++) pw[k] = (float)(re[k] * re[k] + im[k] * im[k]); for (int b = 0; b < Bands; b++) { float e = 0; float[] w = bank[b]; for (int k = 0; k < w.Length; k++) e += w[k] * pw[first[b] + k]; to[row + t * Bands + b] = (float)Math.Log(e + 5.9604645e-8); }
                }
            });
            for (int b = 0; b < Bands; b++) { double m = 0, v = 0; for (int t = 0; t < frames; t++) m += to[row + t * Bands + b]; m /= frames; for (int t = 0; t < frames; t++) { double d = to[row + t * Bands + b] - m; v += d * d; } v = Math.Sqrt(v / (frames - 1)) + 1e-5; for (int t = 0; t < frames; t++) to[row + t * Bands + b] = (float)((to[row + t * Bands + b] - m) / v); } return frames;
        }
    }

    /// <summary>O reconhecedor aberto e pronto para usar.</summary>
    public sealed class Fala : IDisposable
    {
        const int Layers = 24, D = 1024, Heads = 8, Per = 4, J = 640, Blank = 8192, Ahead = 4; public const int Chunk = 24; const int Tm = Chunk * 100, T1 = Tm / 2, T2 = Tm / 4, T = Tm / 8; const float Hidden = -10000;
        public enum Onde { Placa, Processador, Simples } public readonly Onde Where; readonly string[] vocab; readonly LearningModelSession[] enc = new LearningModelSession[Layers / Per]; LearningModelSession pred, joint; public string Times = "";

        /// <summary>Abre do melhor jeito que este Windows aceitar. O processador vem primeiro: nesta rede ele é quase tão rápido quanto a placa, gasta menos memória e não depende do driver.</summary>
        /// <param name="go">recebe de 0 a 1 e responde se é para continuar; se não for, o resultado é nulo</param>
        public static Fala Open(string path, Func<double, bool> go)
        {
            Exception bad = null; foreach (Onde w in new[] { Onde.Processador, Onde.Placa, Onde.Simples }) { Fala f = null; try { f = new Fala(path, w, go); if (f.quit) { f.Dispose(); return null; } if (w == Onde.Placa) f.Check(); return f; } catch (Exception e) { if (f != null) f.Dispose(); if (e is InvalidDataException || e is IOException || e is OutOfMemoryException) throw; Klipa.Log.Write("reconhecedor em " + w, e); bad = e; } } throw new NotSupportedException("Este Windows não consegue rodar o reconhecedor de fala.", bad);
        }
        bool quit;
        public Fala(string path, Onde where, Func<double, bool> go = null)
        {
            Where = where; try
            {
                using (Pacote p = new Pacote(path))
                {
                    vocab = p.Vocab; LearningModelDevice d = new LearningModelDevice(where == Onde.Placa ? LearningModelDeviceKind.DirectXHighPerformance : LearningModelDeviceKind.Cpu), cpu = new LearningModelDevice(LearningModelDeviceKind.Cpu); pred = Open(Predictor(p), cpu); joint = Open(Joint(p), cpu);
                    for (int i = 0; i < enc.Length; i++) { enc[i] = Open(Encoder(p, where, i), d); GC.Collect(); if (go != null && !go((i + 1.0) / enc.Length)) { quit = true; return; } }
                }
            }
            catch { Dispose(); throw; }
        }
        [ComImport, Guid("5B0D3235-4DBA-4D44-865E-8F1D0E4FD04D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IBytes { void Get(out IntPtr p, out uint size); }
        /// <summary>Copia um resultado de uma vez. Pela lista que o Windows oferece seria um número por vez.</summary>
        internal static void Copy(object tensor, float[] to) { Copy(tensor, (p, n) => Marshal.Copy(p, to, 0, Math.Min(to.Length, n / 4))); }
        static void Copy(object tensor, Action<IntPtr, int> to) { using (IMemoryBufferReference r = ((IMemoryBuffer)tensor).CreateReference()) { IntPtr p; uint n; ((IBytes)r).Get(out p, out n); to(p, (int)n); } }
        /// <summary>Abre sem guardar uma segunda cópia dos pesos na memória.</summary>
        static LearningModelSession Lean(LearningModel l, LearningModelDevice d, uint cores) { LearningModelSessionOptions o = new LearningModelSessionOptions { CloseModelOnSessionCreation = true }; if (cores > 0) { INucleos n = (object)o as INucleos; int r = n == null ? -1 : n.Set(cores); if (r < 0) Klipa.Log.Write("o executor não deixa escolher os núcleos"); } return new LearningModelSession(l, d, o); }
        [ComImport, Guid("C71E953F-37B4-4564-8658-D8396866DB0D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface INucleos { [PreserveSig] int Set(uint n); }
        internal static LearningModelSession Open(Grafo g, LearningModelDevice d, uint cores = 0)
        {
            LearningModel l; using (InMemoryRandomAccessStream m = new InMemoryRandomAccessStream()) { using (DataWriter w = new DataWriter(m)) { foreach (byte[] b in g.Done()) { w.WriteBytes(b); IAsyncOperation<uint> go = w.StoreAsync(); while (go.Status == AsyncStatus.Started) Thread.Sleep(0); if (go.Status == AsyncStatus.Error) throw go.ErrorCode; } w.DetachStream(); } m.Seek(0); l = LearningModel.LoadFromStream(RandomAccessStreamReference.CreateFromStream(m)); }
            try { try { return Lean(l, d, cores); } catch (Exception e) { if (!(e is MissingMethodException || e is TypeLoadException || e is InvalidCastException)) throw; return new LearningModelSession(l, d); /* Windows de antes de 2020 */ } } finally { l.Dispose(); }
        }
        public void Dispose() { foreach (LearningModelSession s in enc.Concat(new[] { pred, joint })) if (s != null) s.Dispose(); }

        // ---------------- o desenho da rede ----------------
        /// <summary>O codificador, em pedaços de 4 camadas: a memória para abrir fica pequena e nenhum envio à placa de vídeo demora.</summary>
        static Grafo Encoder(Pacote p, Onde where, int part)
        {
            bool half = where == Onde.Placa, tiny = where == Onde.Processador; int type = half ? Grafo.F16 : Grafo.F32; Grafo g = new Grafo(tiny ? 11 : 9);
            Func<string, string, int[], string> W = (n, name, dims) => { if (g.Has(name)) return name; dims = dims ?? p.Dims(n); return half ? g.Data(name, type, dims, p.Half(n)) : g.Data(name, dims, p.Full(n)); };
            Func<string, float, string> K = (name, v) => half ? g.Data(name, type, new int[0], Pacote.Half(new[] { v })) : g.Data(name, new int[0], new[] { v });
            Func<string, string, string> lin = (x, n) =>
            {
                if (!tiny) return g.Op("MatMul", x + " " + W(n, n, null)); int[] d = p.Dims(n); float[] s; byte[] q = p.Tiny(n, out s);
                string[] z = g.Many("DynamicQuantizeLinear", x, 3); string y = g.Op("MatMulInteger", z[0] + " " + g.Data(n + ".q", Grafo.U8, d, q) + " " + z[2] + " " + g.Data("meio", Grafo.U8, new int[0], new byte[] { 128 })); return g.Op("Mul", g.Op("Cast", y, "to", Grafo.F32) + " " + g.Op("Mul", z[1] + " " + g.Data(n + ".s", new[] { d[1] }, s)));
            };
            Func<string, string> swish = x => g.Op("Mul", x + " " + g.Op("Sigmoid", x));
            Func<string, string, string> norm = (x, n) =>
            {
                if (half) x = g.Op("Cast", x, "to", Grafo.F32); string d = g.Op("Sub", x + " " + g.Op("ReduceMean", x, "axes", new[] { 2 })), v = g.Op("ReduceMean", g.Op("Mul", d + " " + d), "axes", new[] { 2 }); x = g.Op("Div", d + " " + g.Op("Sqrt", g.Op("Add", v + " " + g.Data("eps", new int[0], new[] { 1e-5f }))));
                x = g.Op("Add", g.Op("Mul", x + " " + g.Data(n + ".w", p.Dims(n + ".w"), p.Full(n + ".w"))) + " " + g.Data(n + ".b", p.Dims(n + ".b"), p.Full(n + ".b"))); return half ? g.Op("Cast", x, "to", type) : x;
            };
            Func<string, string, string, string> feed = (x, n, m) => g.Op("Add", x + " " + g.Op("Mul", lin(swish(lin(norm(x, m), n + ".linear1.w")), n + ".linear2.w") + " " + K("meia", .5f)));
            Func<string, int[], string> flip = (x, o) => g.Op("Transpose", x, "perm", o); Func<string, int[], string> fold = (x, s) => g.Op("Reshape", x + " " + g.Shape(s)); int per = D / Heads; string h, mask = g.In("mask", type, 1, 1, 1, T), keep = g.In("keep", type, 1, T, 1);
            if (part == 0)
            {
                string c = "pre_encode.conv.conv."; Func<string, int, int, int, string> conv = (x, i, k, s) => g.Op("Conv", x + " " + W(c + i + ".w", c + i + ".w", null) + " " + W(c + i + ".b", c + i + ".b", null), "kernel_shape", new[] { k, k }, "strides", new[] { s, s }, "pads", k == 3 ? new[] { 1, 1, 1, 1 } : new int[4], "group", k == 3 && i > 0 ? 256 : 1, "dilations", new[] { 1, 1 });
                h = g.Op("Relu", conv(g.In("mel", type, 1, 1, Tm, 128), 0, 3, 2)); h = g.Op("Mul", h + " " + g.In("m1", type, 1, 1, T1, 1)); h = g.Op("Relu", conv(conv(h, 2, 3, 2), 3, 1, 1)); h = g.Op("Mul", h + " " + g.In("m2", type, 1, 1, T2, 1)); h = g.Op("Relu", conv(conv(h, 5, 3, 2), 6, 1, 1));
                h = g.Op("Add", lin(fold(flip(h, new[] { 0, 2, 1, 3 }), new[] { 1, T, 4096 }), "pre_encode.out.w") + " " + W("pre_encode.out.bias", "pre_encode.out.bias", null));
            }
            else h = g.In("x", type, 1, T, D);
            float[] pe = new float[(2 * T - 1) * D]; for (int i = 0; i < 2 * T - 1; i++) for (int k = 0; k < D; k += 2) { double a = (T - 1 - i) * Math.Exp(-k * Math.Log(10000) / D); pe[i * D + k] = (float)Math.Sin(a); pe[i * D + k + 1] = (float)Math.Cos(a); }
            string where_ = half ? g.Data("pos", type, new[] { 2 * T - 1, D }, Pacote.Half(pe)) : g.Data("pos", new[] { 2 * T - 1, D }, pe), zero = half ? g.Data("zero", type, new[] { 1, Heads, T, 1 }, new byte[Heads * T * 2]) : g.Data("zero", new[] { 1, Heads, T, 1 }, new float[Heads * T]), scale = K("escala", (float)(1 / Math.Sqrt(per)));
            for (int l = part * Per; l < (part + 1) * Per; l++)
            {
                string n = "layers." + l + "."; h = feed(h, n + "feed_forward1", n + "norm_feed_forward1"); string a = n + "self_attn.", x = norm(h, n + "norm_self_att"); int[] parts = { 1, T, Heads, per }, bias = { 1, 1, Heads, per };
                string q = fold(lin(x, a + "linear_q.w"), parts), key = flip(fold(lin(x, a + "linear_k.w"), parts), new[] { 0, 2, 3, 1 }), val = flip(fold(lin(x, a + "linear_v.w"), parts), new[] { 0, 2, 1, 3 }), pos = flip(fold(lin(where_, a + "linear_pos.w"), new[] { 1, 2 * T - 1, Heads, per }), new[] { 0, 2, 3, 1 });
                Func<string, string> ask = b => flip(g.Op("Mul", g.Op("Add", q + " " + W(a + "pos_bias_" + b, a + b, bias)) + " " + scale), new[] { 0, 2, 1, 3 }); string rel = g.Op("Concat", zero + " " + g.Op("MatMul", ask("v") + " " + pos), "axis", 3);
                rel = g.Many("Split", fold(rel, new[] { 1, Heads, 2 * T, T }), 2, "axis", 2, "split", new[] { 1, 2 * T - 1 })[1]; rel = g.Many("Split", fold(rel, new[] { 1, Heads, T, 2 * T - 1 }), 2, "axis", 3, "split", new[] { T, T - 1 })[0];
                string at = g.Op("Softmax", g.Op("Add", g.Op("Add", g.Op("MatMul", ask("u") + " " + key) + " " + rel) + " " + mask), "axis", 3); h = g.Op("Add", h + " " + lin(fold(flip(g.Op("MatMul", at + " " + val), new[] { 0, 2, 1, 3 }), new[] { 1, T, D }), a + "linear_out.w"));
                // As duas metades saem de duas contas. Com uma conta só e um Split, o Windows confunde isto com x * sigmoid(x) na placa de vídeo e usa a metade errada.
                string c = n + "conv."; x = norm(h, n + "norm_conv"); x = g.Op("Mul", g.Op("Mul", lin(x, c + "pointwise_conv1.w#0") + " " + g.Op("Sigmoid", lin(x, c + "pointwise_conv1.w#1"))) + " " + keep);
                x = g.Op("Conv", flip(x, new[] { 0, 2, 1 }) + " " + W(c + "depthwise_conv.w", c + "w", null) + " " + W(c + "depthwise_conv.b", c + "b", null), "kernel_shape", new[] { 9 }, "pads", new[] { 4, 4 }, "group", D, "strides", new[] { 1 }, "dilations", new[] { 1 });
                h = g.Op("Add", h + " " + lin(swish(flip(x, new[] { 0, 2, 1 })), c + "pointwise_conv2.w")); h = norm(feed(h, n + "feed_forward2", n + "norm_feed_forward2"), n + "norm_out");
            }
            if (part < Layers / Per - 1) g.Out(h, "y", type, 1, T, D); else { h = g.Op("Add", g.Op("MatMul", h + " " + W("joint.enc.w", "je", null)) + " " + W("joint.enc.bias", "jb", null)); g.Out(half ? g.Op("Cast", h, "to", Grafo.F32) : h, "y", Grafo.F32, 1, T, J); } return g;
        }
        /// <summary>A memória do que já foi dito: anda um passo a cada pedaço de palavra.</summary>
        static Grafo Predictor(Pacote p)
        {
            Grafo g = new Grafo(9); Func<string, string> W = n => g.Data(n, p.Dims(n), p.Full(n)); string x = g.Op("Reshape", g.Op("Gather", W("decoder.prediction.embed.weight") + " " + g.In("t", Grafo.I64, 1), "axis", 0) + " " + g.Shape(1, 1, J));
            foreach (string l in new[] { "a", "b" }) { string n = "decoder.dec_rnn.lstm." + l; string[] o = g.Many("LSTM", x + " " + W(n + "W") + " " + W(n + "R") + " " + W(n + "B") + " . " + g.In("h" + l, Grafo.F32, 1, 1, J) + " " + g.In("c" + l, Grafo.F32, 1, 1, J), 3, "hidden_size", J); x = o[1]; g.Out(o[1], "nh" + l, Grafo.F32, 1, 1, J); g.Out(o[2], "nc" + l, Grafo.F32, 1, 1, J); }
            g.Out(g.Op("Add", g.Op("MatMul", g.Op("Reshape", x + " " + g.Shape(1, J)) + " " + W("joint.pred.w")) + " " + W("joint.pred.bias")), "g", Grafo.F32, 1, J); return g;
        }
        /// <summary>Junta o som com o que já foi dito e responde qual pedaço vem e quanto ele dura, para alguns quadros de uma vez.</summary>
        static Grafo Joint(Pacote p)
        {
            Grafo g = new Grafo(9); Func<string, string> W = n => g.Data(n, p.Dims(n), p.Full(n)); string x = g.Op("Relu", g.Op("Add", g.In("e", Grafo.F32, Ahead, J) + " " + g.In("g", Grafo.F32, 1, J))); x = g.Op("Add", g.Op("MatMul", x + " " + W("joint.joint_net.joint_net.2.w")) + " " + W("joint.joint_net.2.bias"));
            string[] o = g.Many("Split", x, 2, "axis", 1, "split", new[] { Blank + 1, 5 }); g.Out(g.Op("ArgMax", o[0], "axis", 1, "keepdims", 0), "k", Grafo.I64, Ahead); g.Out(g.Op("ArgMax", o[1], "axis", 1, "keepdims", 0), "d", Grafo.I64, Ahead); return g;
        }

        // ---------------- transcrever ----------------
        /// <summary>Um som de mentira com resposta conhecida: pega a placa de vídeo que faz a conta errada sem avisar.</summary>
        internal float[] Probe() { float[] s = new float[48000], mel = new float[Tm * Mel.Bands]; for (int i = 0; i < s.Length; i++) { double t = i / 16000.0; s[i] = (float)(.2 * Math.Sin(2 * Math.PI * (180 + 60 * Math.Sin(t * 9)) * t) * (1 + Math.Sin(t * 25)) + .08 * Math.Sin(2 * Math.PI * (900 + 500 * t) * t)); } float[] e = Encode(mel, Mel.Make(s, 0, s.Length, mel, 0)); return Enumerable.Range(0, 24).Select(i => e[(3 + i) * J + i * 23]).ToArray(); }
        static readonly float[] known = { -.5165f, -.2289f, -.3913f, -.0807f, -.3814f, -.0319f, -.0823f, -.2442f, -.2527f, -.0411f, .0090f, -.4196f, -.0545f, .0982f, -.2275f, -.2203f, -.1521f, -.0050f, -.0017f, .0469f, .0012f, .0256f, .0006f, -.1307f };
        internal void Check() { float[] p = Probe(); double d = 0, s = 0; for (int i = 0; i < known.Length; i++) { d += (p[i] - known[i]) * (p[i] - known[i]); s += known[i] * known[i]; } if (!(d < s * .04)) throw new NotSupportedException("a placa de vídeo errou a conta de conferência: " + Math.Sqrt(d / s)); }
        /// <param name="read">enche o vetor a partir de uma posição, com som em um canal só a 16 mil amostras por segundo, e devolve quantas pôs; 0 é o fim</param>
        public List<Dita> Transcribe(Func<float[], int, int, int> read, double seconds, Action<double> progress = null, Func<bool> stop = null)
        {
            const int Max = Chunk * Mel.Rate; List<Dita> all = new List<Dita>(); float[] b = new float[Max]; int have = 0; long at = 0; bool end = false;
            while (stop == null || !stop())
            {
                while (have < Max && !end) { int n = read(b, have, Max - have); if (n <= 0) end = true; else have += n; } if (have < Mel.Hop * 4) break;
                int cut = end ? have : Quiet(b); if (Loud(b, cut)) all.AddRange(Piece(b, 0, cut, at / (double)Mel.Rate)); at += cut; have -= cut; Array.Copy(b, cut, b, 0, have); if (progress != null) progress(Math.Min(1, at / (seconds * Mel.Rate)));
            }
            return all;
        }
        public List<Dita> Transcribe(float[] pcm) { int p = 0; return Transcribe((b, o, n) => { n = Math.Min(n, pcm.Length - p); Array.Copy(pcm, p, b, o, n); p += n; return n; }, pcm.Length / (double)Mel.Rate); }
        /// <summary>Se em algum momento há som de verdade. Silêncio não precisa passar pela rede.</summary>
        static bool Loud(float[] b, int n) { const int U = 800; for (int i = 0; i + U <= n; i += U) { double e = 0; for (int k = i; k < i + U; k++) e += b[k] * b[k]; if (e > U * 1e-6) return true; } return false; }
        /// <summary>Onde cortar: no momento mais quieto entre 14 e 24 segundos, para não partir uma palavra.</summary>
        static int Quiet(float[] b) { const int U = 320; double best = double.MaxValue; int cut = b.Length; for (int s = 14 * Mel.Rate; s + 15 * U <= b.Length; s += U) { double e = 0; for (int i = 0; i < 15 * U; i++) { float v = b[s + i]; e += v * v; } if (e <= best) { best = e; cut = s + 15 * U / 2; } } return cut; }
        static TensorFloat Zero() { return TensorFloat.CreateFromArray(new long[] { 1, 1, J }, new float[J]); }
        object Feed(float[] v, params long[] shape) { return Where == Onde.Placa ? (object)TensorFloat16Bit.CreateFromArray(shape, v) : TensorFloat.CreateFromArray(shape, v); }
        static float[] Ones(int size, int on, float yes, float no) { float[] r = new float[size]; for (int i = 0; i < size; i++) r[i] = i < on ? yes : no; return r; }
        /// <summary>Roda o codificador num trecho de até 24 segundos e devolve 640 números para cada 80 milissegundos.</summary>
        internal float[] Encode(float[] mel, int len)
        {
            int l1 = (len + 1) / 2, l2 = (l1 + 1) / 2, l3 = (l2 + 1) / 2; object x = null, mask = Feed(Ones(T, l3, 0, Hidden), 1, 1, 1, T), keep = Feed(Ones(T, l3, 1, 0), 1, T, 1); float[] e = new float[T * J];
            for (int i = 0; i < enc.Length; i++)
            {
                LearningModelBinding b = new LearningModelBinding(enc[i]); if (i == 0) { b.Bind("mel", Feed(mel, 1, 1, Tm, Mel.Bands)); b.Bind("m1", Feed(Ones(T1, l1, 1, 0), 1, 1, T1, 1)); b.Bind("m2", Feed(Ones(T2, l2, 1, 0), 1, 1, T2, 1)); } else b.Bind("x", x); b.Bind("mask", mask); b.Bind("keep", keep); x = enc[i].Evaluate(b, "").Outputs["y"];
            }
            Copy(x, (p, n) => Marshal.Copy(p, e, 0, Math.Min(e.Length, n / 4))); return e;
        }
        List<Dita> Piece(float[] pcm, int at, int count, double when)
        {
            float[] mel = new float[Tm * Mel.Bands]; System.Diagnostics.Stopwatch w = System.Diagnostics.Stopwatch.StartNew(); int len = Mel.Make(pcm, at, count, mel, 0); double t0 = w.Elapsed.TotalMilliseconds; if (len == 0) return new List<Dita>(); int l3 = (len + 7) / 8; float[] e = Encode(mel, len); double t1 = w.Elapsed.TotalMilliseconds; int steps = 0, joins = 0;
            var said = new List<int[]>(); object[] s = { Zero(), Zero(), Zero(), Zero() }, next = null; object gg = null; int token = Blank, t = 0, same = 0, from = -1; long[] ks = new long[Ahead], ds = new long[Ahead];
            while (t < l3)
            {
                if (gg == null) { LearningModelBinding b = new LearningModelBinding(pred); b.Bind("t", TensorInt64Bit.CreateFromArray(new long[] { 1 }, new long[] { token })); b.Bind("ha", s[0]); b.Bind("ca", s[1]); b.Bind("hb", s[2]); b.Bind("cb", s[3]); var o = pred.Evaluate(b, "").Outputs; next = new[] { o["nha"], o["nca"], o["nhb"], o["ncb"] }; gg = o["g"]; from = -1; steps++; }
                if (from < 0 || t >= from + Ahead) { float[] some = new float[Ahead * J]; Array.Copy(e, t * J, some, 0, Math.Min(Ahead, T - t) * J); LearningModelBinding b = new LearningModelBinding(joint); b.Bind("e", TensorFloat.CreateFromArray(new long[] { Ahead, J }, some)); b.Bind("g", gg); var o = joint.Evaluate(b, "").Outputs; Copy(o["k"], (p, n) => Marshal.Copy(p, ks, 0, Ahead)); Copy(o["d"], (p, n) => Marshal.Copy(p, ds, 0, Ahead)); from = t; joins++; }
                int k = (int)ks[t - from], d = (int)ds[t - from]; if (k != Blank) { said.Add(new[] { k, t, d }); token = k; s = next; gg = null; same++; } if (d > 0) { t += d; same = 0; } else if (k == Blank || same >= 10) { t++; same = 0; }
            }
            if (Times.Length < 4000) Times += string.Format("{0:0.0}s: som {1:0} rede {2:0} texto {3:0} ms ({4}+{5})\n", count / 16000.0, t0, t1 - t0, w.Elapsed.TotalMilliseconds - t1, steps, joins); return Words(said, when);
        }
        List<Dita> Words(List<int[]> said, double at)
        {
            List<Dita> l = new List<Dita>(); foreach (int[] s in said)
            {
                string v = vocab[s[0]]; if (v.StartsWith("<")) continue; bool starts = v.StartsWith("\u2581"); if (starts) v = v.Substring(1); if (starts || l.Count == 0) l.Add(new Dita { A = at + s[1] * .08, B = at + s[1] * .08 }); Dita p = l[l.Count - 1]; p.W += v; if (v.Any(char.IsLetterOrDigit)) p.B = at + (s[1] + Math.Max(1, s[2])) * .08;
            }
            l.RemoveAll(p => p.W.Length == 0); return l;
        }
    }
}

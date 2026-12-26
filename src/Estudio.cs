using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Security.Cryptography; using System.Text;

// A voz já separada, guardada em blocos, e a mesa de som que dá a ela cara de estúdio. Quem separa é src/Voz.cs, só no Editor.
namespace Klipa
{
    /// <summary>De onde sai o som: um arquivo ou a voz tratada dele.</summary>
    public interface IFonte : IDisposable { void Seek(long f); void Read(float[] d, int off, int n); }

    /// <summary>Transformada de 960 pontos reais, a janela que a rede usa (20 ms a 48 kHz).</summary>
    sealed unsafe class Onda960
    {
        public const int N = 960, H = 480, Bins = H + 1; static readonly int[] Steps = { 4, 4, 2, 3, 5 }; static readonly float[][] turn = new float[5][]; static readonly float[] cs = new float[Bins * 2]; public static readonly float[] Win = new float[N];
        readonly float[] a = new float[N], b = new float[N];
        static Onda960()
        {
            int n = H; for (int s = 0; s < 5; s++) { int p = Steps[s], m = n / p; float[] w = turn[s] = new float[m * p * 2]; for (int q = 0; q < m; q++) for (int r = 0; r < p; r++) { double t = -2 * Math.PI * q * r / n; w[(q * p + r) * 2] = (float)Math.Cos(t); w[(q * p + r) * 2 + 1] = (float)Math.Sin(t); } n = m; }
            for (int i = 0; i < Bins; i++) { cs[i * 2] = (float)Math.Cos(-2 * Math.PI * i / N); cs[i * 2 + 1] = (float)Math.Sin(-2 * Math.PI * i / N); } for (int i = 0; i < N; i++) { double s = Math.Sin(0.5 * Math.PI * (i + 0.5) / H); Win[i] = (float)Math.Sin(0.5 * Math.PI * s * s); }
        }
        /// <summary>480 pontos complexos: 4 x 4 x 2 x 3 x 5, sem embaralhar no fim. Devolve onde ficou o resultado.</summary>
        static float* Go(float* x, float* y)
        {
            int n = H, s = 1; const float h = 0.8660254f, c1 = 0.30901699f, c2 = -0.80901699f, s1 = 0.95105652f, s2 = 0.58778525f;
            for (int k = 0; k < 5; k++)
            {
                int p = Steps[k], m = n / p, d = m * s * 2; fixed (float* tw = turn[k]) for (int q = 0; q < m; q++)
                {
                    float* w = tw + q * p * 2, i = x + q * s * 2, o = y + q * p * s * 2;
                    for (int j = 0; j < s; j++, i += 2, o += 2)
                    {
                        float ar = i[0], ai = i[1], br = i[d], bi = i[d + 1]; if (p == 2) { o[0] = ar + br; o[1] = ai + bi; Put(o + s * 2, ar - br, ai - bi, w + 2); continue; }
                        float cr = i[2 * d], ci = i[2 * d + 1]; if (p == 3) { float tr = br + cr, ti = bi + ci, ur = ar - tr * .5f, ui = ai - ti * .5f, vr = (bi - ci) * h, vi = (cr - br) * h; o[0] = ar + tr; o[1] = ai + ti; Put(o + s * 2, ur + vr, ui + vi, w + 2); Put(o + s * 4, ur - vr, ui - vi, w + 4); continue; }
                        float er = i[3 * d], ei = i[3 * d + 1]; if (p == 4) { float tr = ar + cr, ti = ai + ci, ur = ar - cr, ui = ai - ci, vr = br + er, vi = bi + ei, zr = bi - ei, zi = er - br; o[0] = tr + vr; o[1] = ti + vi; Put(o + s * 2, ur + zr, ui + zi, w + 2); Put(o + s * 4, tr - vr, ti - vi, w + 4); Put(o + s * 6, ur - zr, ui - zi, w + 6); continue; }
                        float fr = i[4 * d], fi = i[4 * d + 1], t1r = br + fr, t1i = bi + fi, t2r = cr + er, t2i = ci + ei, t3r = bi - fi, t3i = fr - br, t4r = ci - ei, t4i = er - cr; o[0] = ar + t1r + t2r; o[1] = ai + t1i + t2i;
                        float p1r = ar + c1 * t1r + c2 * t2r, p1i = ai + c1 * t1i + c2 * t2i, p2r = ar + c2 * t1r + c1 * t2r, p2i = ai + c2 * t1i + c1 * t2i, q1r = s1 * t3r + s2 * t4r, q1i = s1 * t3i + s2 * t4i, q2r = s2 * t3r - s1 * t4r, q2i = s2 * t3i - s1 * t4i;
                        Put(o + s * 2, p1r + q1r, p1i + q1i, w + 2); Put(o + s * 4, p2r + q2r, p2i + q2i, w + 4); Put(o + s * 6, p2r - q2r, p2i - q2i, w + 6); Put(o + s * 8, p1r - q1r, p1i - q1i, w + 8);
                    }
                }
                float* z = x; x = y; y = z; n = m; s *= p;
            }
            return x;
        }
        static void Put(float* o, float r, float i, float* w) { o[0] = r * w[0] - i * w[1]; o[1] = r * w[1] + i * w[0]; }
        /// <summary>De 960 amostras já com a janela para 481 frequências (real, imaginário).</summary>
        public void Go(float* x, float* f, float gain)
        {
            fixed (float* p = a) fixed (float* q = b) fixed (float* c = cs)
            {
                for (int i = 0; i < N; i++) p[i] = x[i]; float* z = Go(p, q); for (int k = 0; k <= H; k++) { float* u = z + (k == H ? 0 : k) * 2, v = z + (k == 0 ? 0 : H - k) * 2; float er = (u[0] + v[0]) * .5f, ei = (u[1] - v[1]) * .5f, or = (u[1] + v[1]) * .5f, oi = (v[0] - u[0]) * .5f, wr = c[k * 2], wi = c[k * 2 + 1]; f[k * 2] = (er + or * wr - oi * wi) * gain; f[k * 2 + 1] = (ei + or * wi + oi * wr) * gain; }
            }
        }
        /// <summary>De volta: a ida e a volta juntas multiplicam por 960.</summary>
        public void Back(float* f, float* x)
        {
            fixed (float* p = a) fixed (float* q = b) fixed (float* c = cs)
            {
                for (int k = 0; k < H; k++) { float* u = f + k * 2, v = f + (H - k) * 2; float er = u[0] + v[0], ei = u[1] - v[1], dr = u[0] - v[0], di = u[1] + v[1], wr = c[k * 2], wi = -c[k * 2 + 1], or = dr * wr - di * wi, oi = dr * wi + di * wr; /* z = e + i o, conjugado */ p[k * 2] = er - oi; p[k * 2 + 1] = -(ei + or); }
                float* z = Go(p, q); for (int i = 0; i < H; i++) { x[i * 2] = z[i * 2]; x[i * 2 + 1] = -z[i * 2 + 1]; }
            }
        }
    }

    /// <summary>O retrato de uma voz: quanto ela tem de cada frequência, o volume e quanto a sala ecoa. Os retratos de vários blocos se somam.</summary>
    public sealed class Retrato
    {
        public const int Bands = 32, Levels = 20, Drops = 30, Rooms = Drops * 2; public readonly double[] Power = new double[Levels * Bands], Count = new double[Levels], Room = new double[Rooms];
        public const int Size = Levels * Bands + Levels + Rooms;
        public void Add(Retrato o) { for (int i = 0; i < Power.Length; i++) Power[i] += o.Power[i]; for (int i = 0; i < Levels; i++) Count[i] += o.Count[i]; for (int i = 0; i < Rooms; i++) Room[i] += o.Room[i]; }
        public void Write(BinaryWriter w) { foreach (double[] a in new[] { Power, Count, Room }) foreach (double v in a) w.Write((float)v); }
        public static Retrato Read(BinaryReader r) { Retrato t = new Retrato(); foreach (double[] a in new[] { t.Power, t.Count, t.Room }) for (int i = 0; i < a.Length; i++) a[i] = r.ReadSingle(); return t; }
        readonly float[] past = new float[Far]; int at; double peak = -200; const int Near = 10, Far = 20;
        /// <summary>Soma um quadro de 10 ms.</summary>
        internal unsafe void Frame(float* band, double talk)
        {
            double all = 1e-12; for (int b = 1; b < Bands; b++) all += band[b] * Mesa.Bins[b]; int l = (int)Math.Floor(-10 * Math.Log10(all) / 4); if (talk > 0.3 && l < Levels) { l = Math.Max(0, l); Count[l]++; for (int b = 0; b < Bands; b++) Power[l * Bands + b] += band[b]; }
            // eco: quanto o som cai em 100 e em 200 ms. Na boca, cai de uma vez; numa sala, só até onde o eco deixa.
            double e = 1e-12; for (int b = 0; b < Bands; b++) if (Mesa.Hz[b] > 500 && Mesa.Hz[b] < 4000) e += band[b] * Mesa.Bins[b]; float db = (float)(10 * Math.Log10(e)); peak = Math.Max(db, peak - 0.05);
            if (at >= Far) for (int k = 0; k < 2; k++) { float was = past[(at - (k == 0 ? Near : Far)) % Far]; if (was > peak - 14 && was > -75) Room[k * Drops + Math.Max(0, Math.Min(Drops - 1, (int)((was - db) / 2)))]++; } past[at++ % Far] = db;
        }
        /// <summary>A queda que só 1 em cada 25 quadros passa, em dB: k = 0 depois de 100 ms, 1 depois de 200 ms.</summary>
        internal double Drop(int k) { double n = 0, c = 0; for (int i = 0; i < Drops; i++) n += Room[k * Drops + i]; if (n < 80) return 60; for (int i = Drops - 1; i >= 0; i--) { double v = Room[k * Drops + i]; if (c + v >= n * 0.04) return 2 * (i + 1 - (n * 0.04 - c) / v); c += v; } return 0; }
    }

    /// <summary>Os ajustes da mesa para uma voz, tirados do retrato dela.</summary>
    sealed class Ajuste
    {
        public readonly float[] Eq = new float[Onda960.Bins]; public float Gain = 1, Tail = 0.5f, Kap = 0.05f, Echo; public readonly float[] Mean = new float[Retrato.Bands]; public bool Ok;
        // A fala média de muita gente gravada de perto, em terços de oitava (Byrne e outros, 1994), e o que um microfone de estúdio põe por cima: menos caixa em 400 Hz, mais presença e ar.
        static readonly double[] Hz = { 63, 100, 160, 200, 250, 315, 400, 500, 630, 800, 1000, 1250, 1600, 2000, 2500, 3150, 4000, 5000, 6300, 8000, 10000, 12500, 16000, 20000 }, Speech = { 42, 56, 58, 60, 60.3, 59, 61, 62.1, 60.5, 56.8, 53.7, 53, 52, 48.7, 48.1, 46.8, 45.6, 44.5, 44.3, 43.7, 43.4, 41.3, 40.7, 36 }, Mic = { 0, 1, 1, 0.5, 0, -1, -1.5, -1.5, -1, -0.5, 0, 0, 0.5, 1, 2, 3, 4, 4.5, 5, 5.5, 6, 6, 5, 2 };
        static double At(double[] v, double hz) { if (hz <= Hz[0]) return v[0]; for (int i = 1; i < Hz.Length; i++) if (hz <= Hz[i]) { double t = Math.Log(hz / Hz[i - 1]) / Math.Log(Hz[i] / Hz[i - 1]); return v[i - 1] + (v[i] - v[i - 1]) * t; } return v[v.Length - 1]; }
        /// <summary>O peso que o ouvido dá a cada frequência na medida de volume (ITU-R BS.1770).</summary>
        internal static double Ear(double hz) { double lo = Math.Pow(hz / 38, 4) / (1 + Math.Pow(hz / 38, 4)), hi = 1 + (Math.Pow(10, 0.4) - 1) * Math.Pow(hz / 1500, 2.6) / (1 + Math.Pow(hz / 1500, 2.6)); return lo * hi; }
        public Ajuste(Retrato r)
        {
            const int B = Retrato.Bands; double[] sum = new double[B]; double n = 0; for (int i = 0; i < Eq.Length; i++) Eq[i] = Math.Min(1, i / 2f); if (r.Count.Sum() < 60) return; Ok = true;
            // só a fala de verdade: fica o que está até 14 dB abaixo do volume médio
            double all = 0, cnt = r.Count.Sum(); for (int l = 0; l < Retrato.Levels; l++) for (int b = 1; b < B; b++) all += r.Power[l * B + b] * Mesa.Bins[b]; int cut = (int)Math.Floor((-10 * Math.Log10(all / cnt + 1e-12) + 14) / 4); for (int l = 0; l <= Math.Min(cut, Retrato.Levels - 1); l++) { n += r.Count[l]; for (int b = 0; b < B; b++) sum[b] += r.Power[l * B + b]; } for (int b = 0; b < B; b++) Mean[b] = (float)(sum[b] / n);
            double[] d = new double[B], hz = Mesa.Hz; double mid = 0, w = 0; for (int b = 0; b < B; b++) { d[b] = At(Speech, hz[b]) + At(Mic, hz[b]) - 10 * Math.Log10(hz[b] * 0.2316) - 10 * Math.Log10(Mean[b] + 1e-13); if (hz[b] > 200 && hz[b] < 4000) { mid += d[b]; w++; } } mid /= w; for (int b = 0; b < B; b++) d[b] -= mid;
            // onde a gravação não tem nada (voz aguda não tem grave, microfone sem fio não tem agudo), aumentar só traria chiado
            for (int b = 0; b < B; b++) { double max = hz[b] < 220 ? 4 : 10, miss = hz[b] < 220 ? 12 : 26; if (d[b] > miss) d[b] = Math.Max(0, max - (d[b] - miss)); d[b] = Math.Max(-10, Math.Min(max, Math.Sign(d[b]) * Math.Max(0, Math.Abs(d[b]) - 1.5) * 0.9)); } double[] s = new double[B]; for (int b = 0; b < B; b++) { double a = 0, k = 0; for (int i = Math.Max(1, b - 3); i <= Math.Min(B - 1, b + 3); i++) { double g = Math.Exp(-(i - b) * (i - b) / 2.5); a += d[i] * g; k += g; } s[b] = a / k; }
            double loud = 0; for (int i = 0; i < Eq.Length; i++) { double f = i * 50, g = s[B - 1]; for (int b = 1; b < B; b++) if (f <= hz[b]) { double t = Math.Max(0, (f - hz[b - 1]) / (hz[b] - hz[b - 1])); g = s[b - 1] + (s[b] - s[b - 1]) * t; break; } double low = Math.Pow(f / 72, 6); Eq[i] = (float)(Math.Pow(10, g / 20) * Math.Sqrt(low / (1 + low))); }
            for (int b = 0, i = 0; b < B; b++) for (int k = 0; k < Mesa.Bins[b]; k++, i++) loud += Mean[b] * Eq[i] * Eq[i] * Ear(i * 50); Gain = (float)Math.Pow(10, (Mesa.Aim - 2.3 - 10 * Math.Log10(loud * Mesa.Scale + 1e-12)) / 20); Gain = Math.Min(Gain, 300);
            // O eco da sala: a cauda cai Tail por quadro e começa Kap abaixo da voz. Numa gravação de perto a voz some mais de 34 dB em 100 ms, e aí não há o que tirar.
            double d1 = r.Drop(0), d2 = Math.Max(d1 + 3, r.Drop(1)); Tail = (float)Math.Pow(10, -Math.Min(2, (d2 - d1) / 10) / 10); double z = Math.Pow(10, -d1 / 10) / Math.Pow(Tail, 10); Kap = (float)Math.Max(0.02, Math.Min(0.9, z * (1 - Tail) / Math.Max(0.02, Tail * (1 - z)))); Echo = (float)Math.Max(0, Math.Min(1, (36 - d1) / 14));
        }
    }

    /// <summary>
    /// A mesa de estúdio: tira o eco, acerta as frequências, segura os "sss", iguala o volume e comprime. Um canal, em pedaços de 10 ms.
    /// Leva 1 milésimo do tempo do som, então roda na hora, na prévia e na exportação.
    /// </summary>
    sealed unsafe class Mesa
    {
        const int N = Onda960.N, H = Onda960.H, B = Retrato.Bands, Ahead = 120, Late = 4; /// <summary>Quantas amostras a saída vem depois da entrada.</summary>
        public const int Delay = H + Ahead; /// <summary>Volume médio que entra no compressor, em LUFS; na saída fica perto de -16.</summary>
        public const double Aim = -19;
        internal static readonly int[] Bins = Isolamento(); internal static readonly double[] Hz = Centers(); /// <summary>Da energia somada das frequências para a energia do som.</summary>
        internal const double Scale = 4;
        readonly Onda960 f = new Onda960(); readonly float[] hist = new float[N], fr = new float[N], tail = new float[H], spec = new float[Onda960.Bins * 2], pw = new float[B], sm = new float[B], rev = new float[B], old = new float[B * Late], gd = new float[B], ge = new float[B], delay = new float[Ahead]; int at, dp; double level, comp, lim = 1, ess; bool warm;
        public Ajuste Set; public float Eco = 1;
        /// <summary>Quantas frequências cabem em cada faixa: estreitas no grave e largas no agudo, como no ouvido. É a divisão que a rede usa.</summary>
        static int[] Isolamento()
        {
            const double k = 9.265, q = 24.7 * k; double top = k * Math.Log(1 + 24000 / q); int[] r = new int[B]; int prev = 0, over = 0;
            for (int i = 1; i <= B; i++) { int c = (int)Math.Round((float)(q * (Math.Exp(i * top / B / k) - 1)) / 50, MidpointRounding.AwayFromZero), n = c - prev - over; if (n < 2) { over = 2 - n; n = 2; } else over = 0; r[i - 1] = n; prev = c; } r[B - 1]++; r[B - 1] -= Math.Max(0, r.Sum() - Onda960.Bins); return r;
        }
        static double[] Centers() { double[] r = new double[B]; int a = 0; for (int b = 0; b < B; b++) { r[b] = Math.Max(30, (a + (Bins[b] - 1) * 0.5) * 50); a += Bins[b]; } return r; }
        public void Clear() { foreach (float[] a in new[] { hist, tail, sm, rev, old, delay }) Array.Clear(a, 0, a.Length); for (int b = 0; b < B; b++) gd[b] = ge[b] = 1; at = dp = 0; level = comp = ess = 0; lim = 1; warm = false; }
        public Mesa() { Clear(); }
        /// <summary>Trata 480 amostras no lugar.</summary>
        public void Go(float* d)
        {
            Ajuste a = Set; fixed (float* h = hist) fixed (float* x = fr) fixed (float* s = spec) fixed (float* e = a.Eq)
            {
                for (int i = 0; i < H; i++) { h[i] = h[i + H]; h[i + H] = d[i]; } for (int i = 0; i < N; i++) x[i] = h[i] * Onda960.Win[i]; f.Go(x, s, 1f / N);
                // eco: o que a sala ainda devolve do som de 40 ms atrás
                float al = a.Tail, kap = a.Kap, far = (float)Math.Pow(al, Late - 1), floor = (float)Math.Pow(10, -16 * Eco * a.Echo / 20), sib = 0; int slot = at % Late * B; float* c = s;
                for (int b = 0; b < B; b++)
                {
                    float p = 0; int n = Bins[b]; for (int i = 0; i < n; i++, c += 2) p += c[0] * c[0] + c[1] * c[1]; p /= n; pw[b] = p; sm[b] += (p - sm[b]) * (warm ? 0.5f : 1); float late = old[slot + b] * far; rev[b] = al * ((1 - kap) * rev[b] + kap * sm[b]); old[slot + b] = rev[b];
                    float g = Math.Max(floor, 1 - (float)Math.Sqrt(Math.Min(1, late / (sm[b] + 1e-14f)))); gd[b] += (g - gd[b]) * (g > gd[b] ? 0.7f : 0.4f); float m = a.Mean[b] + 1e-13f; if (Hz[b] > 4800 && Hz[b] < 11000) sib = Math.Max(sib, p / m);
                }
                // "sss": quando o agudo passa muito do normal desta voz enquanto o resto está quieto
                double over = 10 * Math.Log10(sib + 1e-9) - 7, want = over > 0 ? Math.Min(8, over * 0.55) : 0; ess += (want - ess) * (want > ess ? 0.8 : 0.35); float sg = (float)Math.Pow(10, -ess / 20); warm = true; at++;
                int k = 0; for (int b = 0; b < B; b++) { float g0 = gd[b], g1 = b + 1 < B ? gd[b + 1] : g0; int n = Bins[b]; bool hi = Hz[b] > 4300 && Hz[b] < 13000; for (int i = 0; i < n; i++, k++) { float g = (g0 + (g1 - g0) * i / n) * e[k] * (hi ? sg : 1); s[k * 2] *= g; s[k * 2 + 1] *= g; } }
                f.Back(s, x); for (int i = 0; i < H; i++) { d[i] = (tail[i] + x[i] * Onda960.Win[i]) * a.Gain; tail[i] = x[H + i] * Onda960.Win[H + i]; }
            }
            // volume: uma mão lenta que aproxima as frases umas das outras e um compressor que segura as sílabas
            double pwr = 1e-9; for (int i = 0; i < H; i++) pwr += d[i] * d[i]; double db = 10 * Math.Log10(pwr * 2 / H), aim = Aim - 0.5; if (db > aim - 16) level += (Math.Max(-7, Math.Min(7, (aim + 2 - db) * 0.6)) - level) * 0.02; double hand = Math.Pow(10, level / 20);
            for (int i = 0; i < H; i++)
            {
                double v = d[i] * hand, m = Math.Abs(v); comp += (m - comp) * (m > comp ? 0.012 : 0.00028); double g = comp > 0.1 ? Math.Pow(comp / 0.1, -0.6) : 1; v *= g * 2.05; float o = delay[dp]; delay[dp] = (float)v; if (++dp == Ahead) dp = 0;
                double top = Math.Abs(v) > 0.84 ? 0.84 / Math.Abs(v) : 1; lim = top < lim ? lim + (top - lim) * 0.06 : lim + (1 - lim) * 0.0004; double y = o * lim; d[i] = (float)(y > 0.88 ? 0.88 : y < -0.88 ? -0.88 : y);
            }
        }
    }

    /// <summary>A voz separada de uma faixa de som, em blocos de 20 segundos na pasta "Voz". Um bloco só aparece quando está inteiro, então fechar o Klipa no meio não estraga nada.</summary>
    public sealed class VozFeita
    {
        public static string Dir = Path.Combine(Log.Dir, "Voz"); public const int Block = 20 * AudioReader.Rate, Seam = 1440; const int Magic = 0x31564C4B, Head = 8 + Retrato.Size * 4; public const float Room = 2; // Room: folga para a voz passar de 1 sem cortar
        static readonly Dictionary<string, VozFeita> open = new Dictionary<string, VozFeita>(); public readonly string Folder, Path_; public readonly int Track; readonly HashSet<int> ready = new HashSet<int>(); readonly Retrato all = new Retrato(); Ajuste set; public string Error;
        static readonly Dictionary<string, KeyValuePair<int, VozFeita>> near = new Dictionary<string, KeyValuePair<int, VozFeita>>();
        /// <summary>Null se o arquivo não existe mais. O nome da pasta muda se o arquivo mudar; isso é conferido a cada 2 segundos, porque a tela pergunta muito.</summary>
        public static VozFeita Of(string path, int track)
        {
            string q = path + "|" + track; KeyValuePair<int, VozFeita> w; lock (near) if (near.TryGetValue(q, out w) && Environment.TickCount - w.Key < 2000) return w.Value; VozFeita v = Find(path, track); lock (near) near[q] = new KeyValuePair<int, VozFeita>(Environment.TickCount, v); return v;
        }
        static VozFeita Find(string path, int track)
        {
            FileInfo f; try { f = new FileInfo(path); if (!f.Exists) return null; } catch (Exception) { return null; } string k = path.ToLowerInvariant() + "|" + f.Length + "|" + f.LastWriteTimeUtc.Ticks + "|" + track + "|1"; string name; using (MD5 m = MD5.Create()) name = BitConverter.ToString(m.ComputeHash(Encoding.UTF8.GetBytes(k))).Replace("-", ""); name = Path.Combine(Dir, name); lock (open) { VozFeita v; if (!open.TryGetValue(name, out v)) open[name] = v = new VozFeita(name, path, track); return v; }
        }
        VozFeita(string folder, string path, int track) { Folder = folder; Path_ = path; Track = track; if (Directory.Exists(folder)) { foreach (string f in Directory.GetFiles(folder, "*.v")) { int i; if (!int.TryParse(Path.GetFileNameWithoutExtension(f), out i) || !f.EndsWith(".v", StringComparison.OrdinalIgnoreCase)) continue; try { using (FileStream s = File.OpenRead(f)) using (BinaryReader r = new BinaryReader(s)) { if (s.Length != Head + (Block + Seam) * 2 || r.ReadInt32() != Magic || r.ReadInt32() != i) continue; all.Add(Retrato.Read(r)); ready.Add(i); } } catch (IOException) { } } try { Directory.SetLastWriteTimeUtc(folder, DateTime.UtcNow); } catch (Exception) { } } }
        string Name(int i) { return Path.Combine(Folder, i.ToString("0000") + ".v"); }
        public bool Has(int i) { lock (ready) return ready.Contains(i); }
        internal Retrato Face { get { return all; } }
        internal Ajuste Set { get { lock (ready) return set ?? (set = new Ajuste(all)); } }
        /// <summary>Guarda um bloco: a voz e um pedacinho do bloco seguinte, para a emenda ser uma passagem.</summary>
        internal void Save(int i, float[] v, int from, Retrato r)
        {
            Directory.CreateDirectory(Folder); string tmp = Name(i) + "." + Guid.NewGuid().ToString("N").Substring(0, 6); byte[] b = new byte[(Block + Seam) * 2]; for (int k = 0; k < Block + Seam; k++) { int q = (int)Math.Round(Math.Max(-1f, Math.Min(1f, v[from + k] / Room)) * 32767); b[k * 2] = (byte)q; b[k * 2 + 1] = (byte)(q >> 8); }
            try { using (BinaryWriter w = new BinaryWriter(File.Create(tmp))) { w.Write(Magic); w.Write(i); r.Write(w); w.Write(b); } if (File.Exists(Name(i))) File.Delete(Name(i)); File.Move(tmp, Name(i)); } catch { try { File.Delete(tmp); } catch (Exception) { } throw; } lock (ready) if (ready.Add(i)) { all.Add(r); set = null; }
        }
        /// <summary>Null se o bloco sumiu do disco: aí ele volta a faltar.</summary>
        internal short[] Load(int i) { try { byte[] b = File.ReadAllBytes(Name(i)); if (b.Length != Head + (Block + Seam) * 2) throw new IOException("bloco de voz incompleto"); short[] r = new short[Block + Seam]; System.Buffer.BlockCopy(b, Head, r, 0, r.Length * 2); return r; } catch (Exception e) { if (!(e is IOException || e is UnauthorizedAccessException)) throw; lock (ready) ready.Remove(i); return null; } }
        /// <summary>Apaga a voz de arquivos que ninguém usa há um mês.</summary>
        public static void Clean() { try { if (Directory.Exists(Dir)) foreach (string d in Directory.GetDirectories(Dir)) try { if (DateTime.UtcNow - Directory.GetLastWriteTimeUtc(d) > TimeSpan.FromDays(30)) Directory.Delete(d, true); else foreach (string f in Directory.GetFiles(d)) if (!f.EndsWith(".v") && DateTime.UtcNow - File.GetLastWriteTimeUtc(f) > TimeSpan.FromHours(1)) File.Delete(f); /* bloco pela metade */ } catch (IOException) { } catch (UnauthorizedAccessException) { } } catch (IOException) { } }
        /// <summary>Quanto ocupa no disco.</summary>
        public static long Bytes(IEnumerable<string> but = null) { try { HashSet<string> k = new HashSet<string>(but ?? new string[0], StringComparer.OrdinalIgnoreCase); return Directory.Exists(Dir) ? new DirectoryInfo(Dir).GetFiles("*", SearchOption.AllDirectories).Where(f => !k.Contains(f.DirectoryName)).Sum(f => f.Length) : 0; } catch (Exception) { return 0; } }
        /// <summary>Apaga tudo, menos o que está em uso.</summary>
        public static void Clear(IEnumerable<string> keep) { HashSet<string> k = new HashSet<string>(keep, StringComparer.OrdinalIgnoreCase); lock (near) near.Clear(); lock (open) foreach (string d in open.Keys.Where(d => !k.Contains(d)).ToList()) open.Remove(d); try { if (Directory.Exists(Dir)) foreach (string d in Directory.GetDirectories(Dir)) if (!k.Contains(d)) try { Directory.Delete(d, true); } catch (IOException) { } catch (UnauthorizedAccessException) { } } catch (IOException) { } }
    }

    /// <summary>Lê um arquivo com a voz tratada no lugar do som. Onde ela ainda não está pronta, sai o som original.</summary>
    sealed unsafe class LeitorVoz : IFonte
    {
        readonly VozFeita v; readonly AudioReader raw; readonly bool studio; long frame; readonly int[] num = { -1, -1 }; readonly short[][] mem = new short[2][]; int turn; float[] org = new float[0], tmp = new float[0]; readonly Mesa mesa; readonly float[] piece = new float[Onda960.H]; int left; float on; bool begun; long next; /// <summary>Quanto do resto sai (1 = tudo) e quanto do eco.</summary>
        public float Force = 1, Eco = 1;
        public LeitorVoz(string path, int track, bool studio) { raw = new AudioReader(path, track); try { v = VozFeita.Of(path, track); this.studio = studio; if (studio) mesa = new Mesa(); } catch { raw.Dispose(); throw; } Seek(0); }
        public void Dispose() { raw.Dispose(); }
        short[] Get(int i)
        {
            if (i < 0) return null; for (int k = 0; k < 2; k++) if (num[k] == i) return mem[k]; if (!v.Has(i)) return null; short[] b = v.Load(i); if (b == null) return null; num[turn] = i; mem[turn] = b; turn ^= 1; return b;
        }
        bool Ready(long f) { return f < 0 || v.Has((int)(f / VozFeita.Block)); }
        /// <summary>A voz separada, um canal. Antes do começo e onde não há bloco, silêncio.</summary>
        void Voice(long at, float* d, int n)
        {
            while (n > 0)
            {
                if (at < 0) { int z = (int)Math.Min(n, -at); for (int i = 0; i < z; i++) d[i] = 0; at += z; d += z; n -= z; continue; } int b = (int)(at / VozFeita.Block), o = (int)(at % VozFeita.Block), k = Math.Min(n, VozFeita.Block - o); short[] s = Get(b); const float q = VozFeita.Room / 32767;
                if (s == null) for (int i = 0; i < k; i++) d[i] = 0; else { for (int i = 0; i < k; i++) d[i] = s[o + i] * q; if (o < VozFeita.Seam && b > 0) { short[] p = Get(b - 1); if (p != null) for (int i = 0; i < k && o + i < VozFeita.Seam; i++) { float w = (float)(o + i) / VozFeita.Seam; d[i] = d[i] * w + p[VozFeita.Block + o + i] * q * (1 - w); } } } at += k; d += k; n -= k;
            }
        }
        public void Seek(long f)
        {
            f = Math.Max(0, f); if (f == frame && begun) return; begun = true; frame = f; on = v != null && Ready(f) ? 1 : 0; left = 0; if (!studio || v == null) return;
            // a mesa precisa ouvir um pouco antes para já chegar no volume certo
            mesa.Clear(); mesa.Set = v.Set; mesa.Eco = Eco; long from = f + Mesa.Delay - Onda960.H * 150; fixed (float* p = piece) { for (int i = 0; i < 150; i++) { Voice(from + i * Onda960.H, p, Onda960.H); mesa.Go(p); } } next = from + 150 * Onda960.H;
        }
        void Studio(float* d, int n) { fixed (float* p = piece) while (n > 0) { if (left == 0) { Ajuste s = v.Set; mesa.Set = s; mesa.Eco = Eco; Voice(next, p, Onda960.H); mesa.Go(p); next += Onda960.H; left = Onda960.H; } int k = Math.Min(n, left); for (int i = 0; i < k; i++) d[i] = p[Onda960.H - left + i]; d += k; n -= k; left -= k; } }
        public void Read(float[] d, int off, int n)
        {
            for (; n > 0; ) { int k = Math.Min(n, 4800); Part(d, off, k); off += k * 2; n -= k; }
        }
        void Part(float[] d, int off, int n)
        {
            if (org.Length < n * 2) { org = new float[n * 2]; tmp = new float[n * 2]; } bool here = v != null && Ready(frame) && Ready(frame + n - 1); float want = here ? 1 : 0; bool other = Force < 0.999f || want < 1 || on < 1; if (other) { raw.Seek(frame); raw.Read(org, 0, n); } if (v == null) { Array.Copy(org, 0, d, off, n * 2); frame += n; return; }
            fixed (float* c = tmp) fixed (float* o = org) fixed (float* z = &d[off])
            {
                float* m = c + n; if (studio) { Studio(m, n); if (Force < 0.999f) Voice(frame, c, n); } else { Voice(frame, c, n); for (int i = 0; i < n; i++) m[i] = c[i]; } float g = studio ? Math.Min(8, v.Set.Gain) : 1, rest = 1 - Force;
                for (int i = 0; i < n; i++) { if (on != want) on = want > on ? Math.Min(1, on + 1f / 960) : Math.Max(0, on - 1f / 960); float a = m[i], l = a, r = a; if (rest > 0.001f) { l += (o[i * 2] - c[i]) * rest * g; r += (o[i * 2 + 1] - c[i]) * rest * g; } if (on < 1) { l = l * on + o[i * 2] * (1 - on); r = r * on + o[i * 2 + 1] * (1 - on); } z[i * 2] = l; z[i * 2 + 1] = r; }
            }
            frame += n;
        }
    }
}

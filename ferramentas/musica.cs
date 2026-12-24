// Ferramenta de casa: mede uma música e a prepara para ir dentro do Editor (trecho, volume igualado, fim suave, AAC). Não vai no programa.
// musica.exe medir <arquivos...>   |   musica.exe fazer <lista.txt>   (cada linha: entrada|saída|começo|duração|kbps; "~15" acha a batida mais forte perto dos 15 s)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Klipa
{
    static class Prepara
    {
        static float[] Ler(string f) { using (AudioReader r = new AudioReader(f)) { List<float[]> l = new List<float[]>(); while (!r.Ended && l.Count < 900) { float[] b = new float[96000]; r.Read(b, 0, 48000); l.Add(b); } return l.SelectMany(x => x).ToArray(); } }
        static double Rms(float[] d, int a, int n) { double s = 0; int c = 0; for (int i = a * 2; i < Math.Min(d.Length, (a + n) * 2); i++) { s += d[i] * d[i]; c++; } return Math.Sqrt(s / Math.Max(1, c)); }
        static string Db(double v) { return (20 * Math.Log10(Math.Max(1e-6, v))).ToString("0"); }
        static string Medir(string f)
        {
            float[] d = Ler(f); int n = d.Length / 2; double all = Rms(d, 0, n); float pk = d.Max(x => Math.Abs(x)); string prof = string.Join(" ", Enumerable.Range(0, n / 240000 + 1).Select(i => Db(Rms(d, i * 240000, 240000))));
            // batida: autocorrelação do quanto a energia sobe a cada 10 ms
            int m = n / 480; double[] e = new double[m]; double lp = 0, low = 0, tot = 0; for (int i = 0; i < m; i++) { double s = 0; for (int k = 0; k < 480; k++) { double x = d[(i * 480 + k) * 2]; lp += (x - lp) * 0.02; s += lp * lp; low += lp * lp; tot += x * x; } e[i] = Math.Log(1e-7 + s); } double[] o = new double[m]; for (int i = 1; i < m; i++) o[i] = Math.Max(0, e[i] - e[i - 1]); double best = 0; int lag = 0; for (int L = 33; L < 100; L++) { double s = 0; for (int i = L; i < m; i++) s += o[i] * o[i - L]; if (s > best) { best = s; lag = L; } }
            return Path.GetFileNameWithoutExtension(f) + ": " + (n / 48000) + " s, média " + Db(all) + " dB, pico " + pk.ToString("0.00") + ", grave " + (100 * low / tot).ToString("0") + "%, " + (6000.0 / Math.Max(1, lag)).ToString("0") + " bpm | a cada 5 s: " + prof;
        }
        /// <summary>O ponto, a até 2,5 s do pedido, em que o som mais cresce: começar ali não corta uma nota no meio.</summary>
        static int Entrada(float[] d, int a) { double best = 0; int at = a; for (int i = Math.Max(4800, a - 120000); i < Math.Min(d.Length / 2 - 24000, a + 120000); i += 240) { double r = Math.Log((1e-5 + Rms(d, i, 2400)) / (1e-5 + Rms(d, i - 2400, 2400))) * Math.Pow(Rms(d, i, 24000), 1.5); if (r > best) { best = r; at = i; } } return Math.Max(0, at - 240); }
        static string Fazer(string linha)
        {
            string[] p = linha.Split('|'); float[] d = Ler(p[0]); System.Globalization.CultureInfo c = System.Globalization.CultureInfo.InvariantCulture; int n = d.Length / 2; while (n > 0 && Math.Abs(d[n * 2 - 1]) < 1e-3 && Math.Abs(d[n * 2 - 2]) < 1e-3) n--; int a = (int)(double.Parse(p[2].TrimStart('~'), c) * 48000); if (p[2][0] == '~') a = Entrada(d, a); if (a == 0) while (a < n && Math.Abs(d[a * 2]) < 2e-3) a++; int q = Math.Min(n - a, (int)(double.Parse(p[3], c) * 48000)); bool cut = a + q < n - 4800; float[] o = new float[q * 2]; Array.Copy(d, a * 2, o, 0, q * 2);
            double loud = Math.Pow(10, -15 / 20.0) / Math.Max(1e-6, Rms(o, 0, q)); float pk = o.Max(x => Math.Abs(x)); loud = Math.Min(loud, 0.93 / pk); int fade = cut ? 4 * 48000 : 2400, open = a > 0 && p[2] != "0" ? 960 : 48; for (int i = 0; i < q; i++) { double g = loud; if (i < open) g *= (double)i / open; if (q - i < fade) { double u = (double)(q - i) / fade; g *= u * u * (3 - 2 * u); } o[i * 2] *= (float)g; o[i * 2 + 1] *= (float)g; }
            Directory.CreateDirectory(Path.GetDirectoryName(p[1])); using (Encoder e = new Encoder(p[1], new Encoder.Options { Audio = G.AAC, AudioKbps = int.Parse(p[4]) }, null)) { for (int i = 0; i < q; i += 4800) e.Audio(o, i * 2, Math.Min(4800, q - i)); e.Finish(); } return Path.GetFileName(p[1]) + ": " + (q / 48000.0).ToString("0.0") + " s, " + new FileInfo(p[1]).Length / 1000 + " KB, ganho " + Db(loud) + " dB" + (cut ? ", com fim suave" : ", inteira");
        }
        [STAThread] static int Main(string[] a)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8; string[] job = a[0] == "medir" ? a.Skip(1).ToArray() : File.ReadAllLines(a[1]).Where(l => l.Trim() != "").ToArray(); string[] r = new string[job.Length]; System.Threading.Tasks.Parallel.For(0, job.Length, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 6 }, i => { Com.InitThread(); try { r[i] = a[0] == "medir" ? Medir(job[i]) : Fazer(job[i]); } catch (Exception e) { r[i] = "FALHA " + job[i] + ": " + e.Message; } }); foreach (string s in r) Console.WriteLine(s); return r.Any(s => s.StartsWith("FALHA")) ? 1 : 0;
        }
    }
}

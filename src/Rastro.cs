// Rastro de luz da marca: borrão de movimento de um lado só, linha por linha. Não depende de janela, por isso serve também ao aviso do Recorder.
using System;
using System.IO;
using System.Reflection;
using System.Resources;
using System.Threading.Tasks;

namespace Klipa
{
    public static class Rastro
    {
        static readonly float[][] ramp = { new[] { 0f, 120, 6, 4 }, new[] { .25f, 196, 18, 10 }, new[] { .55f, 255, 61, 18 }, new[] { .82f, 255, 150, 50 }, new[] { 1f, 255, 214, 140 } }; static readonly float[][] prata = { new[] { 0f, 30, 31, 35 }, new[] { .3f, 74, 76, 84 }, new[] { .6f, 142, 145, 155 }, new[] { .85f, 206, 209, 216 }, new[] { 1f, 246, 247, 250 } }; static readonly byte[] quente = Lut(ramp), fria = Lut(prata); const int N = 1024;
        /// <summary>Intensidade para cor já multiplicada pela transparência (azul, verde, vermelho, alfa).</summary>
        static byte[] Lut(float[][] ramp)
        {
            byte[] r = new byte[(N + 1) * 4]; for (int i = 0; i <= N; i++) { float v = i / (float)N; int k = 1; while (k < 4 && v > ramp[k][0]) k++; float t = Math.Max(0, Math.Min(1, (v - ramp[k - 1][0]) / (ramp[k][0] - ramp[k - 1][0]))), a = Math.Min(1, v * 330 / 255); for (int c = 0; c < 3; c++) r[i * 4 + 2 - c] = (byte)((ramp[k - 1][c + 1] + (ramp[k][c + 1] - ramp[k - 1][c + 1]) * t) * a); r[i * 4 + 3] = (byte)(a * 255); } return r;
        }
        /// <summary>Troca a máscara (só o alfa importa) pelo rastro que ela deixa para a esquerda.</summary>
        /// <param name="len">comprimento em pixels</param><param name="k">força</param><param name="grain">altura das faixas, em pixels</param><param name="silver">luz prateada em vez da laranja</param>
        public static void Acender(byte[] px, int w, int h, float len, float k, float grain, bool silver = false)
        {
            byte[] lut = silver ? fria : quente;
            float d1 = (float)Math.Exp(-1 / len), d2 = (float)Math.Exp(-1 / (len * .22)); uint s = 7; float[] n = new float[(int)(h / grain) + 3]; for (int i = 0; i < n.Length; i++) { s = (uint)((ulong)s * 16807 % 2147483647); n[i] = s / 2147483647f; }
            Parallel.For(0, h, j =>
            {
                float q = j / grain; int b = (int)q; float gain = (.62f + .5f * (n[b] + (n[b + 1] - n[b]) * (q - b))) * k, a1 = 0, a2 = 0; uint r = (uint)(j * 7919 + 13);
                for (int i = w - 1; i >= 0; i--)
                {
                    int p = (j * w + i) * 4; float a = px[p + 3] / 255f; a1 = a1 * d1 + a * (1 - d1); a2 = a2 * d2 + a * (1 - d2); if (a1 < .0008f && a2 < .0008f) { px[p] = px[p + 1] = px[p + 2] = px[p + 3] = 0; continue; }
                    r = (uint)((ulong)r * 16807 % 2147483647); float v = (float)(1 - Math.Exp(-(a1 * 2.3f + a2 * 1.5f) * gain)) * (.94f + .12f * (r / 2147483647f)); int o = Math.Min(N, (int)(v * N)) * 4; px[p] = lut[o]; px[p + 1] = lut[o + 1]; px[p + 2] = lut[o + 2]; px[p + 3] = lut[o + 3];
                }
            });
        }
        /// <summary>Arquivo de letra que vai dentro do programa.</summary>
        public static byte[] Fonte(string file)
        {
            Assembly a = Assembly.GetExecutingAssembly(); using (Stream s = a.GetManifestResourceStream(a.GetName().Name + ".g.resources")) using (ResourceReader r = new ResourceReader(s)) foreach (System.Collections.DictionaryEntry e in r) if ((string)e.Key == "fontes/" + file) { Stream f = (Stream)e.Value; byte[] b = new byte[f.Length]; int n = 0, g; while (n < b.Length && (g = f.Read(b, n, b.Length - n)) > 0) n += g; return b; } return null;
        }
    }
}

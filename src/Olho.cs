// Reconhece na imagem gravada o desenho que o VALORANT mostra quando a pessoa abate alguém: um anel claro e fino, sempre no mesmo ponto, embaixo no meio da tela.
// O miolo muda com a skin da arma; o anel fica. Por isso procuramos só o anel, sem guardar nenhuma imagem do jogo.
using System;

namespace Klipa
{
    public static unsafe class Olho
    {
        /// <summary>O pedaço da tela que interessa, medido numa tela de 1080 linhas. Quem joga em 4:3 esticado vê o anel oval, e ele também cabe.</summary>
        public static void Lugar(int w, int h, out int x, out int y, out int bw, out int bh) { double k = h / 1080.0; bw = Math.Min(w, (int)(180 * k) / 2 * 2); bh = Math.Min(h, (int)(144 * k) / 2 * 2); x = (w - bw) / 2; y = Math.Min(h - bh, (int)(869 * k) - bh / 2); }
        public const double Tem = .25;
        /// <summary>De 0 a 1: quanto do anel aparece. Nas imagens de partida que medimos, sem abate ficou até 0,03, e com abate quase sempre passou de 0,3.</summary>
        /// <param name="b">BGRA, do tamanho que Lugar devolve</param><param name="k">altura da tela dividida por 1080</param>
        public static double Nota(byte[] b, int w, int h, double k)
        {
            float[] l = new float[w * h]; for (int i = 0; i < l.Length; i++) l[i] = .0722f * b[i * 4] + .7152f * b[i * 4 + 1] + .2126f * b[i * 4 + 2];
            double best = 0; int[] sec = new int[8]; fixed (float* p = l) for (int dy = -2; dy <= 2; dy++) for (int oval = 0; oval < 2; oval++) for (int r = 46; r <= 60; r++)
                        {
                            Array.Clear(sec, 0, 8); int ok = 0; double cx = w / 2.0, cy = h / 2.0 + dy * 1.5 * k; for (int a = 0; a < 64; a++)
                            {
                                double c = cos[a] * (oval == 1 ? 1.33 : 1) * k, s = sin[a] * k; float on = At(p, w, h, cx + c * r, cy + s * r) - 10; if (on > At(p, w, h, cx + c * (r - 5), cy + s * (r - 5)) && on > At(p, w, h, cx + c * (r + 5), cy + s * (r + 5))) { ok++; sec[a >> 3]++; }
                            }
                            int all = 0; foreach (int q in sec) if (q >= 2) all++; best = Math.Max(best, ok / 64.0 * all / 8); // um risco reto acende um lado só; o anel, a volta toda
                        }
            return best;
        }
        static readonly double[] cos = new double[64], sin = new double[64]; static Olho() { for (int a = 0; a < 64; a++) { cos[a] = Math.Cos(a * Math.PI / 32); sin[a] = Math.Sin(a * Math.PI / 32); } }
        static float At(float* l, int w, int h, double x, double y) { if (x < 0 || y < 0 || x >= w - 1 || y >= h - 1) return 0; int a = (int)x, b = (int)y; float f = (float)(x - a), g = (float)(y - b); float* p = l + b * w + a; return (p[0] * (1 - f) + p[1] * f) * (1 - g) + (p[w] * (1 - f) + p[w + 1] * f) * g; }
    }

    /// <summary>Separa o abate do resto: o anel aparece, fica pouco tempo e some. O que não some é tela parada, não jogada.</summary>
    public sealed class Aparece
    {
        const double Max = 15; double from = -1, seen = -1; int n;
        /// <summary>Devolve o instante em que o anel apareceu, quando ele some; ou -1.</summary>
        public double Ve(double t, double nota)
        {
            if (nota >= Olho.Tem) { if (from < 0) { from = t; n = 0; } n++; seen = t; return -1; }
            if (from < 0 || t - seen < .7) return -1; double r = n >= 2 && seen - from <= Max ? from : -1; from = -1; return r;
        }
    }
}

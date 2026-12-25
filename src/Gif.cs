// GIF animado: lê o arquivo e monta os quadros na ordem, um por vez. Na memória ficam só o arquivo e o quadro atual.
using System;
using System.Collections.Generic;
using System.IO;

namespace Klipa
{
    public sealed class Gif
    {
        struct Pic { public int X, Y, W, H, Pal, Colors, Data, Clear, After; public bool Laced; public double At; }
        readonly byte[] d; readonly List<Pic> l = new List<Pic>(); readonly uint[] page; uint[] kept; int now = -1; public readonly int W, H; public double Dur;

        /// <summary>Abre se for um GIF com mais de um quadro; se for parado ou não der para ler, devolve null e ele segue como foto.</summary>
        public static Gif Open(string path)
        {
            if (!path.EndsWith(".gif", StringComparison.OrdinalIgnoreCase)) return null;
            try { FileInfo f = new FileInfo(path); if (!f.Exists || f.Length > 400000000) return null; Gif g = new Gif(File.ReadAllBytes(path)); return g.l.Count > 1 && g.Dur > 0 ? g : null; } catch (Exception e) { Log.Write("ler GIF", e); return null; }
        }
        int U16(int i) { return d[i] | d[i + 1] << 8; }
        int Skip(int i) { while (i < d.Length && d[i] != 0) i += d[i] + 1; return i + 1; }
        Gif(byte[] b)
        {
            d = b; if (d.Length < 14 || d[0] != 'G' || d[1] != 'I' || d[2] != 'F') throw new InvalidDataException("não é GIF"); W = U16(6); H = U16(8); if (W < 1 || H < 1 || (long)W * H > 40000000) throw new InvalidDataException("tamanho " + W + "x" + H);
            int i = 13, pal = 0, n = 0, wait = 10, clear = -1, after = 0; if ((d[10] & 0x80) != 0) { pal = 13; n = 2 << (d[10] & 7); i += n * 3; }
            while (i + 1 < d.Length && l.Count < 30000)
            {
                if (d[i] == 0x3B) break;
                if (d[i] == 0x21) { if (d[i + 1] == 0xF9 && i + 7 < d.Length) { after = d[i + 3] >> 2 & 7; wait = U16(i + 4); if (wait < 2) wait = 10; /* os navegadores também fazem assim */ clear = (d[i + 3] & 1) != 0 ? d[i + 6] : -1; } i = Skip(i + 2); continue; }
                if (d[i] != 0x2C || i + 10 >= d.Length) break;
                Pic p = new Pic { X = U16(i + 1), Y = U16(i + 3), W = U16(i + 5), H = U16(i + 7), Pal = pal, Colors = n, Clear = clear, After = after, At = Dur, Laced = (d[i + 9] & 0x40) != 0 }; int g = d[i + 9]; i += 10; if ((g & 0x80) != 0) { p.Pal = i; p.Colors = 2 << (g & 7); i += p.Colors * 3; }
                if (p.Colors == 0 || i + 1 >= d.Length || p.Pal + p.Colors * 3 > d.Length) break; p.Data = i; l.Add(p); Dur += wait / 100.0; i = Skip(i + 1); wait = 10; clear = -1; after = 0;
            }
            page = new uint[W * H];
        }
        /// <summary>O quadro de um instante; o GIF recomeça sozinho quando acaba.</summary>
        public int At(double t) { t = Dur <= 0 ? 0 : t % Dur; if (t < 0) t += Dur; int a = 0, b = l.Count - 1; while (a < b) { int m = (a + b + 1) / 2; if (l[m].At <= t + 1e-6) a = m; else b = m - 1; } return a; }
        /// <summary>A imagem inteira do quadro i, em BGRA. Vale até o próximo pedido.</summary>
        public uint[] Frame(int i)
        {
            if (i < now) now = -1; if (now < 0) Array.Clear(page, 0, page.Length);
            while (now < i)
            {
                if (now >= 0) { Pic o = l[now]; if (o.After == 2) for (int y = Math.Max(0, o.Y); y < Math.Min(H, o.Y + o.H); y++) Array.Clear(page, y * W + Math.Min(W, o.X), Math.Max(0, Math.Min(W, o.X + o.W) - Math.Min(W, o.X))); else if (o.After == 3 && kept != null) Array.Copy(kept, page, page.Length); }
                now++; if (l[now].After == 3) { if (kept == null) kept = new uint[page.Length]; Array.Copy(page, kept, page.Length); } Draw(l[now]);
            }
            return page;
        }
        readonly short[] prev = new short[4096]; readonly byte[] tail = new byte[4096], pile = new byte[4097];
        void Draw(Pic p)
        {
            int size = d[p.Data]; if (size < 1 || size > 11 || p.W == 0 || p.H == 0) return; int at = p.Data + 1, left = 0, bits = 0, acc = 0, stop = 1 << size, end = stop + 1, next = stop + 2, wide = size + 1, old = -1; byte first = 0; for (int k = 0; k < stop; k++) { prev[k] = -1; tail[k] = (byte)k; }
            int x = 0, y = 0, pass = 0, lines = 0; uint[] ink = new uint[256]; for (int k = 0; k < p.Colors && k < 256; k++) ink[k] = 0xFF000000u | (uint)(d[p.Pal + k * 3] << 16 | d[p.Pal + k * 3 + 1] << 8 | d[p.Pal + k * 3 + 2]);
            while (true)
            {
                while (bits < wide) { if (left == 0) { if (at >= d.Length || d[at] == 0) return; left = d[at++]; } if (at >= d.Length) return; acc |= d[at++] << bits; bits += 8; left--; }
                int code = acc & (1 << wide) - 1; acc >>= wide; bits -= wide; if (code == stop) { wide = size + 1; next = stop + 2; old = -1; continue; } if (code == end) return;
                int c = code, n = 0; if (old < 0) { if (code >= stop) return; first = (byte)code; pile[n++] = first; }
                else { if (code > next) return; if (code == next) { pile[n++] = first; c = old; } while (c >= stop) { pile[n++] = tail[c]; c = prev[c]; } first = tail[c]; pile[n++] = first; if (next < 4096) { prev[next] = (short)old; tail[next] = first; if (++next == 1 << wide && wide < 12) wide++; } }
                old = code;
                while (n > 0)
                {
                    byte q = pile[--n]; if (q != p.Clear) { int px = p.X + x, py = p.Y + y; if (px < W && py < H) page[py * W + px] = ink[q]; } if (++x < p.W) continue; x = 0; if (++lines >= p.H) return;
                    if (!p.Laced) y++; else { y += pass == 0 ? 8 : pass == 1 ? 8 : pass == 2 ? 4 : 2; while (y >= p.H && pass < 3) { pass++; y = pass == 1 ? 4 : pass == 2 ? 2 : 1; } }
                }
            }
        }
    }
}

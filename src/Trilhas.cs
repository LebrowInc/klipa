using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Klipa
{
    /// <summary>
    /// As faixas de som de um MP4. O clipe do Recorder leva até quatro: tudo junto, só o jogo, só os outros programas e só a voz. A primeira é a que todo programa toca;
    /// as outras ficam marcadas como desligadas, com nome, para o Klipa Editor e outros editores acharem.
    /// </summary>
    public static class Trilhas
    {
        public const string Jogo = "Jogo", Programas = "Programas", Voz = "Voz";
        internal sealed class Box { public string Type; public long At, Body, End; }
        static uint U32(FileStream f, long at) { byte[] b = new byte[4]; f.Position = at; for (int n = 0, k; n < 4; n += k) if ((k = f.Read(b, n, 4 - n)) <= 0) throw new EndOfStreamException(); return (uint)(b[0] << 24 | b[1] << 16 | b[2] << 8 | b[3]); }
        internal static IEnumerable<Box> Boxes(FileStream f, long at, long end)
        {
            for (int guard = 0; at + 8 <= end && guard < 100000; guard++) { long size = U32(f, at); byte[] t = new byte[4]; if (f.Read(t, 0, 4) < 4) yield break; long head = 8; if (size == 1) { long hi = U32(f, at + 8), lo = U32(f, at + 12); size = hi << 32 | lo; head = 16; } else if (size == 0) size = end - at; if (size < head || size > end - at) yield break; yield return new Box { Type = Encoding.ASCII.GetString(t), At = at, Body = at + head, End = at + size }; at += size; }
        }
        static Box Child(FileStream f, Box b, string type) { return b == null ? null : Boxes(f, b.Body, b.End).FirstOrDefault(x => x.Type == type); }
        /// <summary>As faixas de som, na ordem do arquivo, com o cartão de visita (tkhd) e o nome (hdlr) de cada uma.</summary>
        static List<Box[]> Sounds(FileStream f) { var r = new List<Box[]>(); Box moov = Boxes(f, 0, f.Length).FirstOrDefault(x => x.Type == "moov"); if (moov != null) foreach (Box k in Boxes(f, moov.Body, moov.End)) if (k.Type == "trak") { Box h = Child(f, k, "tkhd"), d = Child(f, k, "mdia"), n = Child(f, d, "hdlr"); if (h != null && n != null && n.End - n.Body >= 24 && U32(f, n.Body + 8) == 0x736F756E) r.Add(new[] { h, n, d }); } return r; }

        /// <summary>Dá nome às faixas de som depois da primeira e as deixa desligadas: quem só toca o vídeo ouve uma vez cada coisa.</summary>
        public static bool Mark(string path, params string[] names)
        {
            using (FileStream f = new FileStream(path, FileMode.Open, FileAccess.ReadWrite))
            {
                List<Box[]> l = Sounds(f); if (l.Count < 2) return false; for (int i = 0; i < l.Count; i++)
                {
                    Box h = l[i][0], n = l[i][1]; uint v = U32(f, h.Body); bool wide = v >> 24 == 1; if (i > 0) { v &= ~1u; f.Position = h.Body + 3; f.WriteByte((byte)v); } f.Position = h.Body + (wide ? 32 + 12 : 20 + 12) + 2 /* pula o cabeçalho, a duração, a reserva e a camada */; f.WriteByte(0); f.WriteByte(1); // mesmo grupo: são alternativas uma da outra
                    long room = n.End - n.Body - 24; if (i > 0 && i <= names.Length && room > 1) { byte[] b = Encoding.UTF8.GetBytes(names[i - 1]), w = new byte[room]; Array.Copy(b, w, Math.Min(b.Length, room - 1)); f.Position = n.Body + 24; f.Write(w, 0, w.Length); }
                } return true;
            }
        }
        static readonly Dictionary<string, KeyValuePair<long, string[]>> seen = new Dictionary<string, KeyValuePair<long, string[]>>();
        /// <summary>O nome de cada faixa de som. Vazio se não for MP4 ou não der para ler.</summary>
        public static string[] Names(string path)
        {
            try
            {
                long when = File.GetLastWriteTimeUtc(path).Ticks; KeyValuePair<long, string[]> k; lock (seen) if (seen.TryGetValue(path, out k) && k.Key == when) return k.Value; string[] r; using (FileStream f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) r = Sounds(f).Select(x => { int n = (int)Math.Min(200, x[1].End - x[1].Body - 24); byte[] b = new byte[Math.Max(0, n)]; f.Position = x[1].Body + 24; n = f.Read(b, 0, b.Length); string s = Encoding.UTF8.GetString(b, 0, n); int z = s.IndexOf('\0'); return (z >= 0 ? s.Substring(0, z) : s).Trim(); }).ToArray(); lock (seen) seen[path] = new KeyValuePair<long, string[]>(when, r); return r;
            }
            catch (Exception) { return new string[0]; }
        }
        /// <summary>A taxa de cada faixa de som, em bits por segundo, na ordem do arquivo. 0 quando o arquivo não diz.</summary>
        public static uint[] Rates(string path)
        {
            try { using (FileStream f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) return Sounds(f).Select(x => { Box mdia = new Box { Body = x[2].Body, End = x[2].End }, st = Child(f, Child(f, Child(f, mdia, "minf"), "stbl"), "stsd"); if (st == null) return 0u; byte[] b = new byte[(int)Math.Min(400, st.End - st.Body)]; f.Position = st.Body; int n = f.Read(b, 0, b.Length); for (int i = 0; i + 13 < n; i++) if (b[i] == 0x40 && b[i + 1] == 0x15) return (uint)(b[i + 9] << 24 | b[i + 10] << 16 | b[i + 11] << 8 | b[i + 12]); return 0u; }).ToArray(); } catch (Exception) { return new uint[0]; }
        }
        /// <summary>É um clipe com o jogo, os programas ou a voz em faixas próprias?</summary>
        public static bool Split(string path) { string[] n = Names(path); return n.Length > 2 && n[1] == Jogo && n.Skip(2).All(x => x == Programas || x == Voz); }
        /// <summary>Em que faixa está a voz da pessoa, ou -1.</summary>
        public static int Voice(string path) { return Split(path) ? Array.IndexOf(Names(path), Voz) : -1; }
    }

    /// <summary>
    /// Os momentos que a pessoa marcou enquanto jogava. Viajam dentro do próprio MP4, numa caixa que os outros programas pulam,
    /// então continuam lá se o arquivo mudar de nome, de pasta ou de computador.
    /// </summary>
    public static class Marcas
    {
        static readonly byte[] id = new Guid("5f1d2c86-0f0b-4b1e-9d0a-4b6c69706d31").ToByteArray(); static readonly System.Globalization.CultureInfo Inv = System.Globalization.CultureInfo.InvariantCulture;
        static readonly Dictionary<string, KeyValuePair<long, double[]>> seen = new Dictionary<string, KeyValuePair<long, double[]>>(StringComparer.OrdinalIgnoreCase);
        /// <summary>Põe os momentos, em segundos do vídeo, no fim do arquivo. Se algo sair errado, o arquivo volta a ser o que era.</summary>
        public static void Write(string path, IEnumerable<double> when)
        {
            double[] t = when.Where(x => x >= 0).OrderBy(x => x).Take(2000).ToArray(); if (t.Length == 0) return; byte[] s = Encoding.ASCII.GetBytes(string.Join("|", t.Select(x => x.ToString("0.###", Inv)))); int n = 24 + s.Length; byte[] b = new byte[n]; b[0] = (byte)(n >> 24); b[1] = (byte)(n >> 16); b[2] = (byte)(n >> 8); b[3] = (byte)n; Encoding.ASCII.GetBytes("uuid", 0, 4, b, 4); id.CopyTo(b, 8); s.CopyTo(b, 24); long was;
            using (FileStream f = new FileStream(path, FileMode.Open, FileAccess.ReadWrite)) { was = f.Length; f.Position = was; f.Write(b, 0, n); f.Flush(); if (Look(f).Length != t.Length) f.SetLength(was); } lock (seen) seen.Remove(path);
        }
        static double[] Look(FileStream f)
        {
            foreach (Trilhas.Box x in Trilhas.Boxes(f, 0, f.Length)) { if (x.Type != "uuid" || x.End - x.Body < 17 || x.End - x.Body > 65536) continue; byte[] b = new byte[x.End - x.Body]; f.Position = x.Body; for (int n = 0, k; n < b.Length; n += k) if ((k = f.Read(b, n, b.Length - n)) <= 0) return new double[0]; if (!b.Take(16).SequenceEqual(id)) continue; double v; return Encoding.ASCII.GetString(b, 16, b.Length - 16).Split('|').Select(q => double.TryParse(q, System.Globalization.NumberStyles.Float, Inv, out v) && v >= 0 && v < 1e6 ? v : -1).Where(q => q >= 0).ToArray(); } return new double[0];
        }
        static readonly Dictionary<string, double[]> known = new Dictionary<string, double[]>(StringComparer.OrdinalIgnoreCase); /// <summary>Terminou de olhar um arquivo que tem momentos.</summary>
        public static event Action Found;
        /// <summary>Onde os momentos deste clipe caem na linha do tempo. A primeira vez olha o arquivo por trás, sem segurar a tela.</summary>
        public static List<double> On(Clip c)
        {
            List<double> r = new List<double>(); if (c.Kind != MediaKind.Video || c.RevOf != null || c.Frozen || string.IsNullOrEmpty(c.Path)) return r; double[] m; string p = c.Path; lock (known) if (!known.TryGetValue(p, out m)) { known[p] = m = new double[0]; System.Threading.ThreadPool.QueueUserWorkItem(delegate { double[] x = Read(p); if (x.Length == 0) return; lock (known) known[p] = x; if (Found != null) Found(); }); }
            foreach (double t in m) { double a = c.Start, b = c.End; if (t < c.SrcTime(a) - 1e-6 || t > c.SrcTime(b) + 1e-6) continue; for (int i = 0; i < 40; i++) { double q = (a + b) / 2; if (c.SrcTime(q) < t) a = q; else b = q; } r.Add((a + b) / 2); } return r;
        }
        /// <summary>Os momentos marcados neste vídeo, em segundos. Vazio se não houver.</summary>
        public static double[] Read(string path)
        {
            try { long w = File.GetLastWriteTimeUtc(path).Ticks; KeyValuePair<long, double[]> k; lock (seen) if (seen.TryGetValue(path, out k) && k.Key == w) return k.Value; double[] r; using (FileStream f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) r = Look(f); lock (seen) seen[path] = new KeyValuePair<long, double[]>(w, r); return r; } catch (Exception) { return new double[0]; }
        }
    }
}

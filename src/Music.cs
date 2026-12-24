// As músicas da biblioteca: gravações em domínio público (CC0), que vão prontas dentro do Editor, e as que o próprio programa compõe e toca. Nenhuma tem direitos a pagar.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Klipa
{
    public sealed class Song { public string Name, Mood, File, By;  public int Bpm, Seed; public int[][] Chords; public string Drums, Bass, Pad, Lead; public double Swing, Wet; }

    public static class Music
    {
        const int R = 48000;
        static int[] C(params int[] n) { return n; }
        public static readonly Song[] All = {
            new Song { Name = "Tarde de chuva", Mood = "Lo-fi calmo", Bpm = 78, Seed = 3, Chords = new[]{C(50,57,60,65,69),C(43,59,62,65,69),C(48,55,59,64,67),C(45,55,60,64,67)}, Drums = "lofi", Bass = "soft", Pad = "ep", Lead = "bell", Swing = 0.16, Wet = 0.25 },
            new Song { Name = "Neon na chuva", Mood = "Synthwave", Bpm = 100, Seed = 8, Chords = new[]{C(45,57,60,64),C(41,57,60,65),C(48,55,60,64),C(43,55,59,62)}, Drums = "retro", Bass = "eight", Pad = "saw", Lead = "saw", Wet = 0.3 },
            new Song { Name = "Fase bônus", Mood = "8 bits", Bpm = 140, Seed = 5, Chords = new[]{C(48,60,64,67),C(43,59,62,67),C(45,60,64,69),C(41,60,65,69)}, Drums = "chip", Bass = "square", Pad = "arp", Lead = "square", Wet = 0.05 },
            new Song { Name = "Horizonte", Mood = "Ambiente", Bpm = 66, Seed = 11, Chords = new[]{C(41,57,60,64,67),C(48,55,59,62,64),C(50,57,60,64,65),C(43,55,60,62,67)}, Drums = "", Bass = "drone", Pad = "air", Lead = "bell", Wet = 0.6 },
            new Song { Name = "Asfalto", Mood = "Trap", Bpm = 142, Seed = 21, Chords = new[]{C(37,61,64,68),C(37,61,64,68),C(33,61,64,69),C(35,59,63,66)}, Drums = "trap", Bass = "808", Pad = "dark", Lead = "bell", Wet = 0.3 },
            new Song { Name = "Pista cheia", Mood = "House", Bpm = 124, Seed = 14, Chords = new[]{C(45,57,60,64,67),C(38,57,60,65),C(43,55,59,62,65),C(48,55,59,64)}, Drums = "house", Bass = "off", Pad = "stab", Lead = "", Wet = 0.2 },
            new Song { Name = "Última muralha", Mood = "Épico", Bpm = 88, Seed = 31, Chords = new[]{C(38,57,62,65),C(34,58,62,65),C(41,57,60,65),C(36,55,60,64)}, Drums = "epic", Bass = "strings", Pad = "strings", Lead = "strings", Wet = 0.45 },
            new Song { Name = "Varanda", Mood = "Violão leve", Bpm = 96, Seed = 41, Chords = new[]{C(43,55,59,62,67),C(40,55,59,64,67),C(48,55,60,64,67),C(38,57,62,66)}, Drums = "shaker", Bass = "soft", Pad = "pluck", Lead = "", Swing = 0.05, Wet = 0.18 },
            new Song { Name = "Corredor escuro", Mood = "Suspense", Bpm = 72, Seed = 51, Chords = new[]{C(36,55,60,63),C(36,56,60,63),C(37,56,61,65),C(35,54,59,62)}, Drums = "heart", Bass = "drone", Pad = "dark", Lead = "bell", Wet = 0.55 },
            new Song { Name = "Calçadão", Mood = "Bossa animada", Bpm = 118, Seed = 61, Chords = new[]{C(50,57,60,64,65),C(43,59,62,65,69),C(48,55,59,62,64),C(45,55,61,64,67)}, Drums = "bossa", Bass = "bossa", Pad = "pluck", Lead = "flute", Wet = 0.2 },
            new Song { Name = "Tokyo Sunset", Mood = "Lo-fi tranquilo", File = "tokyo-sunset", By = "HoliznaCC0" },
            new Song { Name = "When Time Called Me Darling", Mood = "Lo-fi relaxante", File = "when-time-called-me-darling", By = "HoliznaCC0" },
            new Song { Name = "Waiting Around", Mood = "Lo-fi calmo", File = "waiting-around", By = "HoliznaCC0" },
            new Song { Name = "Roof Tops", Mood = "Lo-fi de verão", File = "roof-tops", By = "HoliznaCC0" },
            new Song { Name = "One Night In France", Mood = "Lo-fi nostálgico", File = "one-night-in-france", By = "HoliznaCC0" },
            new Song { Name = "New Shoes", Mood = "Lo-fi leve", File = "new-shoes", By = "HoliznaCC0" },
            new Song { Name = "Mutant Club", Mood = "Eletrônica de pista", File = "mutant-club", By = "HoliznaCC0" },
            new Song { Name = "Retro Synths", Mood = "Synth anos 80", File = "retro-synths", By = "HoliznaCC0" },
            new Song { Name = "Back In The 80s", Mood = "Pop anos 80", File = "back-in-the-80s", By = "HoliznaCC0" },
            new Song { Name = "Drama", Mood = "Synth dramático", File = "drama", By = "HoliznaCC0" },
            new Song { Name = "Day Dreams", Mood = "Synth sonhador", File = "day-dreams", By = "HoliznaCC0" },
            new Song { Name = "50 Over The Speed Limit", Mood = "Acelerada", File = "50-over-the-speed-limit", By = "HoliznaCC0" },
            new Song { Name = "Only Human", Mood = "Phonk", File = "only-human", By = "HoliznaCC0" },
            new Song { Name = "Pantheon", Mood = "Phonk", File = "pantheon", By = "HoliznaCC0" },
            new Song { Name = "Phonk Ish", Mood = "Phonk", File = "phonk-ish", By = "HoliznaCC0" },
            new Song { Name = "Fase 6", Mood = "Ação", File = "fase-6", By = "SubspaceAudio" },
            new Song { Name = "Fase 9", Mood = "Ação", File = "fase-9", By = "SubspaceAudio" },
            new Song { Name = "Órbita", Mood = "Espacial animada", File = "orbita", By = "SubspaceAudio" },
            new Song { Name = "Monstro", Mood = "Batalha", File = "monstro", By = "SubspaceAudio" },
            new Song { Name = "Tela inicial", Mood = "Menu tranquilo", File = "tela-inicial", By = "SubspaceAudio" } };
        /// <summary>O que aparece na biblioteca. As compostas que imitam instrumento de verdade ficam de fora: perdem feio para as gravadas.</summary>
        public static readonly string[][] Groups = { new[] { "Calmas", "10", "11", "12", "13", "14", "15" }, new[] { "Eletrônicas", "16", "17", "18", "19", "20", "21" }, new[] { "Phonk", "22", "23", "24" }, new[] { "De game", "25", "26", "27", "28", "29" }, new[] { "Feitas pelo Klipa", "4", "5", "3", "8", "6" } };
        public static int[] Listed { get { return Groups.SelectMany(g => g.Skip(1)).Select(int.Parse).ToArray(); } }

        public static string Dir = Path.Combine(Log.Dir, "Músicas");
        static readonly object[] gates = Gates(); static object[] Gates() { object[] g = new object[All.Length]; for (int i = 0; i < g.Length; i++) g[i] = new object(); return g; }
        /// <summary>A pasta 2 é a versão que já começa tocando. As antigas ficam onde estão: um projeto salvo pode estar usando.</summary>
        public static string PathOf(int i) { return All[i].File != null ? Path.Combine(Dir, "3", All[i].Name + ".m4a") : Path.Combine(Dir, "2", All[i].Name + ".wav"); }
        /// <summary>Põe a música num arquivo na primeira vez que é usada: a gravada só é copiada, a composta é tocada.</summary>
        public static string Ensure(int i) { lock (gates[i]) { string p = PathOf(i); if (File.Exists(p)) return p; Directory.CreateDirectory(Path.GetDirectoryName(p)); string t = p + ".tmp"; if (All[i].File != null) using (Stream s = typeof(Music).Assembly.GetManifestResourceStream("musica/" + All[i].File + ".m4a")) using (FileStream w = File.Create(t)) s.CopyTo(w); else { float[] b = Render(All[i]); using (WavWriter w = new WavWriter(t)) w.Write(b, b.Length / 2); } File.Move(t, p); return p; } }
        static int warm;
        /// <summary>Prepara as compostas que faltam em segundo plano, para o botão de ouvir responder na hora.</summary>
        public static void Warm()
        {
            if (System.Threading.Interlocked.Exchange(ref warm, 1) == 1) return; int next = -1; int[] own = Listed.Where(x => All[x].File == null).ToArray(); int n = Math.Max(1, Math.Min(4, Environment.ProcessorCount / 3)); for (int k = 0; k < n; k++) { System.Threading.Thread t = new System.Threading.Thread(delegate () { int i; while ((i = System.Threading.Interlocked.Increment(ref next)) < own.Length) try { Ensure(own[i]); } catch (Exception e) { Log.Write("preparar música", e); warm = 0; return; } }); t.IsBackground = true; t.Priority = System.Threading.ThreadPriority.BelowNormal; t.Start(); }
        }

        static double Hz(double n) { return 440 * Math.Pow(2, (n - 69) / 12); }
        sealed class Mix { public float[] Dry, Send; public Random Rnd; public int N; }
        static double Osc(string w, double ph, double hz)
        {
            double f = ph - Math.Floor(ph);
            switch (w)
            {
                case "sine": return Math.Sin(2 * Math.PI * f);
                case "tri": return 1 - 4 * Math.Abs(f - 0.5);
                case "square": return Blep(f, hz) - Blep((f + 0.5) % 1, hz);
                default: return Blep(f, hz);
            }
        }
        static double Blep(double f, double hz) { double dt = hz / R, v = 2 * f - 1; if (f < dt) { double t = f / dt; v -= t + t - t * t - 1; } else if (f > 1 - dt) { double t = (f - 1) / dt; v -= t * t + t + t + 1; } return v; }

        /// <summary>Uma nota: forma de onda, envelope ADSR simples e passa-baixa com envelope.</summary>
        static void Note(Mix m, double t, double len, double n, string wave, double amp, double pan, double att, double rel, double cut, double cutEnv, double det, double send)
        {
            int a = (int)(t * R), c = (int)((len + rel) * R); double hz = Hz(n), l1 = 0, l2 = 0; double pl = Math.Cos((pan + 1) * Math.PI / 4), pr = Math.Sin((pan + 1) * Math.PI / 4), p0 = m.Rnd.NextDouble(), p1 = m.Rnd.NextDouble(), k = 0, open = 1, fall = Math.Exp(-6.0 * 16 / R);
            for (int i = 0; i < c; i++)
            {
                double s = (double)i / R, e = Math.Min(1, s / att) * (s > len ? Math.Max(0, 1 - (s - len) / rel) : 1); e *= e; double v = Osc(wave, p0 + s * hz, hz); if (det > 0) v = (v + Osc(wave, p1 + s * hz * (1 + det), hz) + Osc(wave, p0 + 0.3 + s * hz * (1 - det), hz)) * 0.45;
                if ((i & 15) == 0) { k = 1 - Math.Exp(-2 * Math.PI * Math.Min(16000, cut + cutEnv * open) / R); open *= fall; } /* o filtro se move devagar: basta acertar a cada 16 pontos */ l1 += (v - l1) * k; l2 += (l1 - l2) * k; Put(m, a + i, l2 * e * amp, pl, pr, send);
            }
        }
        static void Bell(Mix m, double t, double n, double amp, double pan, double dec, double ratio, double idx, double send) { int a = (int)(t * R), c = (int)(dec * 4 * R); double hz = Hz(n), pl = Math.Cos((pan + 1) * Math.PI / 4), pr = Math.Sin((pan + 1) * Math.PI / 4); double fade = 1, step = Math.Exp(-1.0 / R / dec); for (int i = 0; i < c; i++) { double s = (double)i / R, e = fade * Math.Min(1, s * 400), e2 = fade * fade; fade *= step; Put(m, a + i, Math.Sin(2 * Math.PI * hz * s + idx * e2 * Math.Sin(2 * Math.PI * hz * ratio * s)) * e * amp, pl, pr, send); } }
        static void Pluck(Mix m, double t, double n, double amp, double pan, double dec, double send)
        {
            double hz = Hz(n); int p = (int)(R / hz); double[] d = new double[p]; double lp = 0; for (int i = 0; i < p; i++) { lp += (m.Rnd.NextDouble() * 2 - 1 - lp) * 0.5; d[i] = lp; } int a = (int)(t * R), c = (int)(dec * R), k = 0; double g = Math.Pow(0.001, p / (dec * R)), pl = Math.Cos((pan + 1) * Math.PI / 4), pr = Math.Sin((pan + 1) * Math.PI / 4);
            for (int i = 0; i < c; i++) { double v = d[k]; int q = (k + 1) % p; d[k] = (d[k] * 0.5 + d[q] * 0.5) * g; k = q; Put(m, a + i, v * amp * Math.Min(1, (c - i) / 2000.0), pl, pr, send); }
        }
        // as pontas dão a volta: a música emenda nela mesma sem buraco
        static void Put(Mix m, int i, double v, double l, double r, double send) { i %= m.N; if (i < 0) i += m.N; float a = (float)(v * l), b = (float)(v * r); m.Dry[i * 2] += a; m.Dry[i * 2 + 1] += b; if (send > 0) { m.Send[i * 2] += (float)(a * send); m.Send[i * 2 + 1] += (float)(b * send); } }
        static void Kick(Mix m, double t, double amp, double lo, double dec) { int a = (int)(t * R), c = (int)(dec * 5 * R); double ph = 0; for (int i = 0; i < c; i++) { double s = (double)i / R; ph += (lo + 130 * Math.Exp(-s * 38)) / R; Put(m, a + i, Math.Tanh(Math.Sin(2 * Math.PI * ph) * 1.6) * Math.Exp(-s / dec) * amp * Math.Min(1, s * 1500), 0.707, 0.707, 0); } }
        static void Noise(Mix m, double t, double amp, double dec, double hp, double lp, double pan, double send) { int a = (int)(t * R), c = (int)(dec * 6 * R); double h = 0, l = 0, kh = 1 - Math.Exp(-2 * Math.PI * hp / R), kl = 1 - Math.Exp(-2 * Math.PI * lp / R), pl = Math.Cos((pan + 1) * Math.PI / 4), pr = Math.Sin((pan + 1) * Math.PI / 4); for (int i = 0; i < c; i++) { double n = m.Rnd.NextDouble() * 2 - 1; h += (n - h) * kh; l += (n - h - l) * kl; Put(m, a + i, l * Math.Exp(-(double)i / R / dec) * amp, pl, pr, send); } }
        static void Snare(Mix m, double t, double amp, double send) { Noise(m, t, amp, 0.07, 900, 9000, 0.05, send); int a = (int)(t * R); for (int i = 0; i < 6000; i++) { double s = (double)i / R; Put(m, a + i, Math.Sin(2 * Math.PI * (185 * s + 1.6 * (1 - Math.Exp(-s * 40)))) * Math.Exp(-s * 28) * amp * 0.55, 0.707, 0.707, send * 0.4); } }
        static void Clap(Mix m, double t, double amp, double send) { for (int i = 0; i < 3; i++) Noise(m, t + i * 0.011, amp * 0.6, 0.008, 900, 6000, 0, send); Noise(m, t + 0.034, amp, 0.075, 900, 6000, 0, send); }

        public static float[] Render(Song s)
        {
            double beat = 60.0 / s.Bpm, bar = beat * 4; int bars = Math.Max(16, (int)Math.Round(64 / (bar * 8)) * 8); Mix m = new Mix(); m.N = (int)Math.Round(bars * bar * R); m.Dry = new float[m.N * 2]; m.Send = new float[m.N * 2]; m.Rnd = new Random(s.Seed); Random rn = new Random(s.Seed * 7);
            int[] motif = new int[8]; for (int i = 0; i < 8; i++) motif[i] = rn.Next(0, 5); bool[] on = new bool[8]; for (int i = 0; i < 8; i++) on[i] = rn.NextDouble() < 0.62; on[0] = true;
            for (int b = 0; b < bars; b++)
            {
                double t = b * bar; int[] ch = s.Chords[b % s.Chords.Length]; int root = ch[0], sec = b * 4 / bars; bool full = sec >= 1, lead = sec == 1 || sec == 3, thin = sec == 2 && b % 4 < 2; Func<int, double> S = i => t + i * beat / 4 + (i % 2 == 1 ? s.Swing * beat / 4 : 0);
                for (int k = 1; k < ch.Length; k++)
                {
                    double pan = (k - ch.Length / 2.0) * 0.28; int n = ch[k];
                    switch (s.Pad)
                    {
                        case "ep": Bell(m, S(0) + k * 0.012, n, 0.085, pan, 0.9, 1, 1.1, 0.5); if (b % 2 == 1) Bell(m, S(10), n, 0.05, pan, 0.5, 1, 0.9, 0.5); break;
                        case "saw": Note(m, t, bar * 0.98, n, "saw", 0.055, pan, 0.08, 0.4, 900 + sec * 500, 800, 0.006, 0.6); break;
                        case "air": Note(m, t, bar, n, "tri", 0.1, pan, 1.2, 2.2, 1400, 0, 0.003, 0.9); Note(m, t, bar, n + 12, "sine", 0.03, -pan, 1.8, 2.4, 6000, 0, 0.004, 1); break;
                        case "dark": Note(m, t, bar, n - 12, "saw", 0.05, pan, 0.5, 1.2, 420, 200, 0.008, 0.8); break;
                        case "strings": Note(m, t, bar * 0.99, n, "saw", 0.055, pan, 0.22, 0.6, 1500 + sec * 450, 0, 0.005, 0.7); if (full) for (int q = 0; q < 8; q++) if (k == 1 + q % (ch.Length - 1)) Note(m, S(q * 2), beat * 0.2, n - 12, "saw", 0.09, pan, 0.01, 0.12, 1300, 1500, 0.004, 0.4); break;
                        case "stab": foreach (int q in new[] { 2, 5, 8, 11, 14 }) if (!thin) Note(m, S(q), beat * 0.16, n + 12, "saw", 0.045, pan, 0.004, 0.12, 700 + 2200 * sec / 3.0, 2600, 0.005, 0.5); break;
                        case "arp": for (int q = k - 1; q < 16; q += ch.Length - 1) Note(m, S(q), beat * 0.18, n + 12, "square", 0.045, pan, 0.002, 0.03, 9000, 0, 0, 0.1); break;
                        case "pluck": { int[] pat = s.Drums == "bossa" ? new[] { 0, 3, 6, 10, 13 } : new[] { (k - 1) * 2, 8 + (k - 1) * 2 }; foreach (int q in pat) Pluck(m, S(q) + (s.Drums == "bossa" ? k * 0.006 : 0), n, s.Drums == "bossa" ? 0.2 : 0.34, pan, 1.6, 0.35); } break;
                    }
                }
                if (s.Pad == "pluck" && s.Drums != "bossa") Pluck(m, t, root, 0.4, 0, 2.2, 0.2);
                switch (s.Bass)
                {
                    case "soft": Note(m, S(0), beat * 1.6, root - 12 + 12 * (root < 40 ? 1 : 0), "tri", 0.26, 0, 0.01, 0.15, 500, 400, 0, 0); Note(m, S(10), beat * 1.1, root - 12 + 12 * (root < 40 ? 1 : 0), "tri", 0.2, 0, 0.01, 0.15, 500, 300, 0, 0); break;
                    case "eight": for (int q = 0; q < 8; q++) Note(m, S(q * 2), beat * 0.4, root - 12 + (q % 4 == 3 ? 12 : 0), "saw", 0.2, 0, 0.004, 0.05, 260, 1300, 0.002, 0); break;
                    case "square": foreach (int q in new[] { 0, 3, 6, 8, 11, 14 }) Note(m, S(q), beat * 0.3, root - (q % 6 == 0 ? 12 : 0), "tri", 0.3, 0, 0.002, 0.03, 4000, 0, 0, 0); break;
                    case "drone": Note(m, t, bar, root, "tri", 0.2, 0, 0.8, 1.5, 300, 0, 0.002, 0.2); Note(m, t, bar, root - 12, "sine", 0.18, 0, 0.8, 1.5, 300, 0, 0, 0); break;
                    case "808": if (full) foreach (int q in b % 2 == 0 ? new[] { 0, 7, 10 } : new[] { 0, 6, 12 }) { int a = (int)(S(q) * R); double hz = Hz(root - 1 + 1); for (int i = 0; i < R * 0.8; i++) { double x = (double)i / R; Put(m, a + i, Math.Tanh(Math.Sin(2 * Math.PI * hz * x) * 2.2) * Math.Exp(-x * 3) * 0.3 * Math.Min(1, x * 300), 0.707, 0.707, 0); } } break;
                    case "off": if (full) foreach (int q in new[] { 2, 6, 10, 14 }) Note(m, S(q), beat * 0.36, root - (root > 43 ? 12 : 0), "saw", 0.26, 0, 0.004, 0.06, 240, 900, 0, 0); break;
                    case "strings": Note(m, t, bar, root, "saw", 0.13, 0, 0.12, 0.4, 420, 0, 0.004, 0.3); break;
                    case "bossa": foreach (int q in new[] { 0, 6, 8, 14 }) Note(m, S(q), beat * (q % 8 == 0 ? 1.2 : 0.4), root - 12 + (q >= 8 ? 7 : 0), "tri", 0.3, 0, 0.008, 0.08, 600, 300, 0, 0); break;
                }
                for (int q = 0; q < 16; q++)
                {
                    double x = S(q); bool dn = q % 4 == 0;
                    switch (s.Drums)
                    {
                        case "lofi": if (q == 0 || q == 7 || (q == 10 && b % 2 == 1)) Kick(m, x, 0.5, 48, 0.09); if (q == 4 || q == 12) Snare(m, x + 0.01, 0.2, 0.25); if (q % 2 == 0) Noise(m, x, 0.05, 0.018, 6000, 9000, 0.2, 0); break;
                        case "retro": if (q == 0 || q == 8 || (q == 10 && b % 2 == 1)) Kick(m, x, 0.62, 47, 0.1); if (q == 4 || q == 12) Snare(m, x, 0.32, 0.8); if (full && q % 2 == 0) Noise(m, x, 0.06, 0.02, 7000, 12000, 0.2, 0); break;
                        case "chip": if (dn && q % 8 == 0) Kick(m, x, 0.5, 60, 0.05); if (q % 8 == 4) Noise(m, x, 0.2, 0.04, 500, 9000, 0, 0); if (q % 2 == 0) Noise(m, x, 0.05, 0.01, 6000, 14000, 0, 0); break;
                        case "trap": if (full && (q == 0 || q == 7 || q == 10)) Kick(m, x, 0.55, 44, 0.09); if (q == 8) Clap(m, x, 0.4, 0.4); if (q % 2 == 0 || (b % 4 == 3 && q > 9)) Noise(m, x, 0.075, 0.014, 7500, 14000, -0.15, 0); if (b % 2 == 1 && q == 14) for (int r = 1; r < 4; r++) Noise(m, x + r * beat / 12, 0.05, 0.012, 7500, 14000, 0.2, 0); break;
                        case "house": if (dn && !thin) Kick(m, x, 0.72, 48, 0.1); if (full && q % 8 == 4) Clap(m, x, 0.3, 0.3); if (q % 4 == 2) Noise(m, x, 0.11, 0.045, 7000, 13000, 0.1, 0); if (full && !dn) Noise(m, x, 0.035, 0.012, 8000, 14000, -0.2, 0); break;
                        case "epic": if (full && (q == 0 || q == 6 || q == 8 || q == 14)) { Kick(m, x, 0.75, 42, 0.2); Noise(m, x, 0.12, 0.12, 80, 700, 0, 0.7); } if (b % 8 == 7 && q >= 8) Noise(m, x, 0.03 + q * 0.008, 0.05, 200, 1500, 0, 0.7); if (b % 8 == 0 && q == 0 && full) Noise(m, x, 0.12, 0.7, 3000, 12000, 0, 0.6); break;
                        case "shaker": Noise(m, x, q % 4 == 0 ? 0.05 : 0.028, 0.022, 5000, 10000, 0.25, 0); if (full && (q == 0 || q == 10)) Kick(m, x, 0.32, 50, 0.08); if (full && q % 8 == 4) Noise(m, x, 0.09, 0.03, 1500, 5000, -0.1, 0.2); break;
                        case "heart": if (q == 0 || q == 3) Kick(m, x, q == 0 ? 0.5 : 0.35, 40, 0.12); if (b % 4 == 3 && q == 12) Noise(m, x, 0.06, 0.5, 400, 2500, 0, 0.9); break;
                        case "bossa": if (q == 0 || q == 6 || q == 8 || q == 14) Kick(m, x, 0.3, 50, 0.07); if ((b % 2 == 0 && (q == 0 || q == 6 || q == 12)) || (b % 2 == 1 && (q == 4 || q == 10))) Noise(m, x, 0.13, 0.018, 1800, 4500, 0.15, 0.2); Noise(m, x, 0.03, 0.02, 6500, 11000, -0.25, 0); break;
                    }
                }
                if (lead && s.Lead != "")
                    for (int q = 0; q < 8; q++)
                    {
                        int j = (q + (b % 4 == 3 ? 3 : 0)) % 8; if (!on[j]) continue; int n = ch[1 + motif[j] % (ch.Length - 1)] + 12 + (motif[j] == 4 ? 12 : 0); double x = S(q * 2);
                        switch (s.Lead) { case "bell": if (q % 2 == 0 || s.Bpm > 120) Bell(m, x, n, 0.075, 0.25, 0.7, 3.5, 0.8, 0.8); break; case "saw": Note(m, x, beat * 0.45, n, "saw", 0.075, 0.1, 0.02, 0.25, 2600, 1500, 0.004, 0.8); break; case "square": Note(m, x, beat * 0.4, n, "square", 0.075, 0.1, 0.003, 0.04, 9000, 0, 0, 0.15); break; case "strings": if (q % 4 == 0) Note(m, x, beat * 1.9, n, "saw", 0.075, 0, 0.12, 0.6, 2600, 0, 0.005, 0.8); break; case "flute": Note(m, x, beat * 0.5, n, "tri", 0.12, -0.1, 0.05, 0.15, 3500, 0, 0.001, 0.5); break; }
                    }
            }
            Reverb(m, s.Wet); float pk = 0; double rms = 0; for (int i = 0; i < m.Dry.Length; i++) { m.Dry[i] = (float)Math.Tanh(m.Dry[i] * 1.15); pk = Math.Max(pk, Math.Abs(m.Dry[i])); rms += m.Dry[i] * m.Dry[i]; } rms = Math.Sqrt(rms / m.Dry.Length); float g = (float)Math.Min(0.89 / Math.Max(0.01, pk), 0.17 / Math.Max(0.001, rms)); for (int i = 0; i < m.Dry.Length; i++) m.Dry[i] *= g;
            // a música dá a volta em si mesma, então pode começar em qualquer compasso: começa no segundo quarto, com tudo tocando, e a parte calma vira o fim
            int cut = (int)Math.Round((bars + 3) / 4 * bar * R) * 2; float[] o = new float[m.Dry.Length]; Array.Copy(m.Dry, cut, o, 0, o.Length - cut); Array.Copy(m.Dry, 0, o, o.Length - cut, cut); for (int i = 0; i < 288; i++) { o[i * 2] *= i / 288f; o[i * 2 + 1] *= i / 288f; } return o;
        }
        static void Reverb(Mix m, double wet)
        {
            if (wet <= 0) return; int[] cb = { 1557, 1617, 1491, 1422, 1277, 1356 }, ap = { 225, 556, 441 };
            for (int ch = 0; ch < 2; ch++)
            {
                double[][] c = new double[6][], a = new double[3][]; double[] lp = new double[6]; for (int i = 0; i < 6; i++) c[i] = new double[cb[i] * 2 + ch * 46]; for (int i = 0; i < 3; i++) a[i] = new double[ap[i] + ch * 23]; int[] ic = new int[6], ia = new int[3];
                for (int pass = 0; pass < 2; pass++) for (int i = pass == 0 ? Math.Max(0, m.N - R * 4) : 0; i < m.N; i++) // primeira volta aquece a cauda para emendar
                    { double x = m.Send[i * 2 + ch] * 0.5, y = 0; for (int k = 0; k < 6; k++) { double v = c[k][ic[k]]; lp[k] = v * 0.7 + lp[k] * 0.3; c[k][ic[k]] = x + lp[k] * 0.84; if (++ic[k] >= c[k].Length) ic[k] = 0; y += v; } y /= 3; for (int k = 0; k < 3; k++) { double v = a[k][ia[k]]; double o = v - y * 0.5; a[k][ia[k]] = y + o * 0.5; if (++ia[k] >= a[k].Length) ia[k] = 0; y = o; } if (pass == 1) m.Dry[i * 2 + ch] += (float)(y * wet * 1.6); }
            }
        }
    }
}

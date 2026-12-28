// Som: mistura das faixas, mudança de velocidade sem mudar o tom, saída e captura pelo WASAPI.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Klipa
{
    /// <summary>Estica ou encurta o som mantendo o tom (WSOLA).</summary>
    public sealed class TimeStretch
    {
        const int Hop = 720, Search = 360; readonly IFonte src; double speed;
        float[] win = new float[0]; long winStart; int winLen; double at; long natural; bool first; readonly float[] tail = new float[Hop * 2]; readonly float[] outp = new float[Hop * 2]; int op = Hop;
        public TimeStretch(IFonte r) { src = r; }
        public double Speed { set { speed = value; } }
        public double At { get { return at - (Hop - op) * speed; } }
        public void Reset(double srcFrame, double sp) { speed = sp; at = Math.Max(0, srcFrame); winStart = (long)Math.Max(0, at - Search); src.Seek(winStart); winLen = 0; first = true; op = Hop; }
        void Need(long a, long b)
        {
            if (a > winStart)
            {
                int drop = (int)Math.Min(winLen, a - winStart); Array.Copy(win, drop * 2, win, 0, (winLen - drop) * 2); winLen -= drop; winStart += drop;
                if (a > winStart && winLen == 0) { src.Seek(a); winStart = a; }
            }
            int need = (int)(b - winStart); if (win.Length < need * 2) Array.Resize(ref win, need * 2 + 4096);
            if (need > winLen) { src.Read(win, winLen * 2, need - winLen); winLen = need; }
        }
        void Next()
        {
            long c = (long)at; long lo = Math.Max(0, c - Search); long from = first ? lo : Math.Max(winStart, Math.Min(lo, natural));
            Need(from, Math.Max(c + Search, natural) + Hop * 2 + 1); long best = Math.Max(c, winStart);
            if (!first)
            {
                double bs = double.MinValue;
                for (long d = Math.Max(lo, winStart); d <= c + Search; d += 4)
                {
                    double s = 0, e = 1e-6; int x = (int)(d - winStart) * 2, y = (int)(natural - winStart) * 2;
                    for (int i = 0; i < Hop * 2; i += 12) { s += win[x + i] * win[y + i]; e += win[x + i] * win[x + i]; }
                    s /= Math.Sqrt(e); if (s > bs) { bs = s; best = d; }
                }
            }
            int o = (int)(best - winStart) * 2;
            for (int i = 0; i < Hop; i++)
            {
                float f = first ? 1 : (float)i / Hop;
                outp[i * 2] = tail[i * 2] * (1 - f) + win[o + i * 2] * f; outp[i * 2 + 1] = tail[i * 2 + 1] * (1 - f) + win[o + i * 2 + 1] * f;
            }
            Array.Copy(win, o + Hop * 2, tail, 0, Hop * 2); natural = best + Hop; at += Hop * speed; first = false; op = 0;
        }
        public void Read(float[] d, int off, int n)
        {
            while (n > 0) { if (op >= Hop) Next(); int k = Math.Min(n, Hop - op); Array.Copy(outp, op * 2, d, off, k * 2); op += k; off += k * 2; n -= k; }
        }
    }

    /// <summary>Filtro de equalização estéreo.</summary>
    public sealed class Biquad
    {
        double b0 = 1, b1, b2, a1, a2, gain = double.NaN; readonly double[] z = new double[8];
        void Set(double B0, double B1, double B2, double A0, double A1, double A2) { b0 = B0 / A0; b1 = B1 / A0; b2 = B2 / A0; a1 = A1 / A0; a2 = A2 / A0; }
        public void Peak(double f, double db, double q) { if (db == gain) return; gain = db; double A = Math.Pow(10, db / 40), w = 2 * Math.PI * f / 48000, al = Math.Sin(w) / (2 * q), c = Math.Cos(w); Set(1 + al * A, -2 * c, 1 - al * A, 1 + al / A, -2 * c, 1 - al / A); }
        public void Shelf(double f, double db, bool low)
        {
            if (db == gain) return; gain = db; double A = Math.Pow(10, db / 40), w = 2 * Math.PI * f / 48000, c = Math.Cos(w), s = Math.Sin(w) / Math.Sqrt(2) * 2 * Math.Sqrt(A); double k = low ? 1 : -1;
            Set(A * ((A + 1) - k * (A - 1) * c + s), k * 2 * A * ((A - 1) - k * (A + 1) * c), A * ((A + 1) - k * (A - 1) * c - s), (A + 1) + k * (A - 1) * c + s, k * -2 * ((A - 1) + k * (A + 1) * c), (A + 1) + k * (A - 1) * c - s);
        }
        public void Run(float[] d, int n)
        {
            for (int ch = 0; ch < 2; ch++) { int o = ch * 4; double x1 = z[o], x2 = z[o + 1], y1 = z[o + 2], y2 = z[o + 3]; for (int i = ch; i < n * 2; i += 2) { double x = d[i], y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2; x2 = x1; x1 = x; y2 = y1; y1 = y; d[i] = (float)y; } z[o] = x1; z[o + 1] = x2; z[o + 2] = y1; z[o + 3] = y2; }
        }
    }

    /// <summary>Redução de ruído de fundo: aprende o chão de ruído em cada frequência e abaixa só ele.</summary>
    /// <summary>O microfone limpo enquanto grava. O som sai um pouco atrasado da conta, então a hora dele volta o mesmo tanto e a voz continua no lugar.</summary>
    public sealed class MicLimpo { readonly Denoiser dn = new Denoiser { Mono = true }; public double Passar(float[] d, int n, double t) { /* quase todo microfone manda o mesmo som nos dois lados: metade da conta basta */ if (dn.Mono) for (int i = 0; i < n; i++) if (d[i * 2] != d[i * 2 + 1]) { dn.Dois(); break; } dn.Process(d, n, .85f); return t - Denoiser.Delay / 48000.0; } }
    public sealed class Denoiser
    {
        const int N = 1024, Hop = 256; public const int Delay = N; static readonly float[] win = new float[N], cosT = new float[N / 2], sinT = new float[N / 2]; static readonly int[] rev = new int[N];
        sealed class Ch { public float[] In = new float[N], Out = new float[N], Floor = new float[N / 2 + 1], Smooth = new float[N / 2 + 1], G = new float[N / 2 + 1]; } readonly Ch[] ch = { new Ch(), new Ch() }; int fill, frames; readonly float[] re = new float[N], im = new float[N];
        static Denoiser() { for (int i = 0; i < N; i++) { win[i] = (float)Math.Sqrt(0.5 - 0.5 * Math.Cos(2 * Math.PI * i / N)); int r = 0; for (int b = 0; b < 10; b++) if ((i & (1 << b)) != 0) r |= 1 << (9 - b); rev[i] = r; } for (int i = 0; i < N / 2; i++) { cosT[i] = (float)Math.Cos(2 * Math.PI * i / N); sinT[i] = (float)Math.Sin(2 * Math.PI * i / N); } }
        public bool Mono; public void Dois() { Mono = false; Ch a = ch[0], b = ch[1]; b.In = (float[])a.In.Clone(); b.Out = (float[])a.Out.Clone(); b.Floor = (float[])a.Floor.Clone(); b.Smooth = (float[])a.Smooth.Clone(); b.G = (float[])a.G.Clone(); }
        public void Clear() { foreach (Ch c in ch) { Array.Clear(c.In, 0, N); Array.Clear(c.Out, 0, N); } fill = 0; }
        void Fft(bool inv)
        {
            for (int i = 0; i < N; i++) { int j = rev[i]; if (j > i) { float t = re[i]; re[i] = re[j]; re[j] = t; t = im[i]; im[i] = im[j]; im[j] = t; } }
            for (int len = 2; len <= N; len <<= 1) { int h = len / 2, st = N / len; for (int i = 0; i < N; i += len) for (int k = 0; k < h; k++) { float wr = cosT[k * st], wi = inv ? sinT[k * st] : -sinT[k * st]; int a = i + k, b = a + h; float xr = re[b] * wr - im[b] * wi, xi = re[b] * wi + im[b] * wr; re[b] = re[a] - xr; im[b] = im[a] - xi; re[a] += xr; im[a] += xi; } }
        }
        public void Process(float[] d, int n, float amt)
        {
            for (int i = 0; i < n; i++)
            {
                for (int c = 0; c < 2; c++) { Ch k = ch[c]; k.In[N - Hop + fill] = d[i * 2 + c]; d[i * 2 + c] = (Mono ? ch[0] : k).Out[fill]; }
                if (++fill < Hop) continue; fill = 0; frames++;
                foreach (Ch k in ch)
                {
                    if (Mono && k == ch[1]) break; for (int j = 0; j < N; j++) { re[j] = k.In[j] * win[j]; im[j] = 0; } Fft(false);
                    for (int b = 0; b <= N / 2; b++)
                    {
                        float p = re[b] * re[b] + im[b] * im[b]; k.Smooth[b] += (p - k.Smooth[b]) * (frames < 4 ? 1 : 0.2f); float f = k.Floor[b];
                        if (frames < 4 || k.Smooth[b] < f) f = frames < 4 ? k.Smooth[b] : f + (k.Smooth[b] - f) * 0.3f; else f *= 1.0022f; k.Floor[b] = Math.Max(f, 1e-9f);
                        float snr = k.Smooth[b] / (k.Floor[b] * (2 + 5 * amt)); float g = snr <= 1 ? 0 : 1 - 1 / snr; float min = 1 - 0.96f * amt; g = Math.Max(min, g); k.G[b] += (g - k.G[b]) * (g > k.G[b] ? 0.7f : 0.25f);
                    }
                    for (int b = 0; b <= N / 2; b++) { float g = b == 0 || b == N / 2 ? k.G[b] : (k.G[b - 1] + 2 * k.G[b] + k.G[b + 1]) * 0.25f; re[b] *= g; im[b] *= g; if (b > 0 && b < N / 2) { re[N - b] *= g; im[N - b] *= g; } }
                    Fft(true); Array.Copy(k.Out, Hop, k.Out, 0, N - Hop); Array.Clear(k.Out, N - Hop, Hop); for (int j = 0; j < N; j++) k.Out[j] += re[j] * win[j] / (N * 2f); Array.Copy(k.In, Hop, k.In, 0, N - Hop);
                }
            }
        }
    }

    sealed class Voice : IDisposable
    {
        public string Path; public IFonte R; TimeStretch s; int kind; public long Next = long.MinValue; public double Speed, In; public int Use;
        float hpX1, hpX2, hpY1, hpY2, hqX1, hqX2, hqY1, hqY2; float env; readonly float[] pk = new float[8];
        public readonly int Track; public Voice(string p, int track) { Path = p; Track = track; R = new AudioReader(p, track); }
        /// <summary>De onde sai o som: do arquivo ou da voz tratada dele. Mudar o que é não corta o som, só troca a fonte.</summary>
        void From(Clip c)
        {
            if (kind != c.Voz) { IFonte n = c.Voz == 0 ? (IFonte)new AudioReader(Path, Track) : new LeitorVoz(Path, Track, c.Voz == 2); R.Dispose(); R = n; s = null; Next = long.MinValue; kind = c.Voz; } LeitorVoz v = R as LeitorVoz; if (v != null) { v.Force = (float)c.VozForca; v.Eco = (float)c.VozEco; }
        }
        static bool Clean(Clip c) { return c.Voz == 0 && c.Denoise > 0.01; }
        public void Read(Clip c, long rel, float[] b, int n)
        {
            From(c); double tm = c.Start + (double)rel / AudioReader.Rate; int lead = Clean(c) ? Denoiser.Delay : 0;
            if (c.Ramp != 0)
            {
                double want = c.SrcTime(tm) * AudioReader.Rate + lead; double sp = c.SpeedAt(tm + n * 0.5 / AudioReader.Rate); if (s == null) { s = new TimeStretch(R); Next = long.MinValue; }
                if (rel != Next || Math.Abs(s.At - want) > 4800) { s.Reset(want - lead * sp, sp); Prime(c, lead, true); } s.Speed = sp; s.Read(b, 0, n); Next = rel + n; Speed = -1; Effects(c, b, n); return;
            }
            if (rel != Next || Speed != c.Speed || In != c.In || lead != lastLead)
            {
                lastLead = lead;
                double sf = c.In * AudioReader.Rate + rel * c.Speed; Speed = c.Speed; In = c.In;
                if (Math.Abs(c.Speed - 1) < 1e-6) R.Seek((long)Math.Round(sf)); else { if (s == null) s = new TimeStretch(R); s.Reset(sf, c.Speed); }
                Prime(c, lead, Math.Abs(c.Speed - 1) >= 1e-6);
            }
            if (Math.Abs(c.Speed - 1) < 1e-6) R.Read(b, 0, n); else s.Read(b, 0, n);
            Next = rel + n;
            Effects(c, b, n);
        }
        /// <summary>Enche o atraso interno do redutor de ruído, para o som não atrasar nem começar mudo.</summary>
        void Prime(Clip c, int lead, bool stretched)
        {
            if (dn != null) dn.Clear(); if (lead == 0) return; if (dn == null) dn = new Denoiser(); float[] t = new float[lead * 2]; if (stretched) s.Read(t, 0, lead); else R.Read(t, 0, lead); dn.Process(t, lead, (float)c.Denoise);
        }
        Denoiser dn; int lastLead; readonly Biquad[] eq = { new Biquad(), new Biquad(), new Biquad() };
        void Effects(Clip c, float[] b, int n)
        {
            if (Clean(c)) { if (dn == null) dn = new Denoiser(); dn.Process(b, n, (float)c.Denoise); }
            if (c.Low != 0) { eq[0].Shelf(140, c.Low * 12, true); eq[0].Run(b, n); } if (c.Mid != 0) { eq[1].Peak(1200, c.Mid * 10, 0.8); eq[1].Run(b, n); } if (c.High != 0) { eq[2].Shelf(6500, c.High * 12, false); eq[2].Run(b, n); }
            if (c.VoiceBoost && c.Voz == 0) Boost(b, n);
        }
        void Boost(float[] b, int n)
        {
            // passa-alta 95 Hz, presença em 3,4 kHz (+4 dB) e compressor
            const float q = 0.9912f; double A = Math.Pow(10, 4.0 / 40), w = 2 * Math.PI * 3400 / 48000, al = Math.Sin(w) / 1.8, a0 = 1 + al / A;
            float b0 = (float)((1 + al * A) / a0), b1 = (float)(-2 * Math.Cos(w) / a0), b2 = (float)((1 - al * A) / a0), a2 = (float)((1 - al / A) / a0);
            for (int i = 0; i < n; i++)
            {
                float l = b[i * 2], r = b[i * 2 + 1]; float yl = q * (hpY1 + l - hpX1), yr = q * (hpY2 + r - hpX2); hpX1 = l; hpX2 = r; hpY1 = yl; hpY2 = yr;
                float zl = b0 * yl + b1 * hqX1 + b2 * pk[0] - b1 * hqY1 - a2 * pk[1]; pk[0] = hqX1; hqX1 = yl; pk[1] = hqY1; hqY1 = zl;
                float zr = b0 * yr + b1 * hqX2 + b2 * pk[2] - b1 * hqY2 - a2 * pk[3]; pk[2] = hqX2; hqX2 = yr; pk[3] = hqY2; hqY2 = zr;
                float a = Math.Max(Math.Abs(zl), Math.Abs(zr)); env += (a - env) * (a > env ? 0.02f : 0.0004f);
                float g = env > 0.12f ? (float)Math.Pow(env / 0.12f, -0.62) : 1; b[i * 2] = zl * g * 1.7f; b[i * 2 + 1] = zr * g * 1.7f;
            }
        }
        public void Dispose() { R.Dispose(); }
    }

    /// <summary>Mistura do projeto. Uma instância por thread.</summary>
    public sealed class Mixer : IDisposable
    {
        readonly Dictionary<string, Voice> voices = new Dictionary<string, Voice>(); readonly Dictionary<string, int> bad = new Dictionary<string, int>(); float[] tmp = new float[0]; float lim = 1;

        public void Render(Project p, long frame, float[] dst, int n)
        {
            Array.Clear(dst, 0, n * 2); if (p == null) return; List<Clip> who = null; if (tmp.Length < n * 2) tmp = new float[n * 2]; const int R = AudioReader.Rate;
            foreach (Track tr in p.Tracks)
            {
                if (tr.Muted) continue;
                foreach (Clip c in tr.Clips)
                {
                    if (!c.Sounds || c.Mute) continue;
                    long zero = (long)Math.Round(c.Start * R), a = zero, b = (long)Math.Round(c.End * R); if (frame + n <= a - 10 * R || frame >= b + 10 * R) continue;
                    double inAt = 0, inHalf = 0, outAt = 0, outHalf = 0; if (tr.Main) { Clip x = p.Joint(c), y = p.Next(c); if (x != null && !Same(x, c)) { inHalf = Project.Half(x, c); inAt = c.Start; if (Hears(x)) a -= (long)(Math.Min(inHalf, Before(c)) * R); } if (y != null && !Same(c, y)) { outHalf = Project.Half(c, y); outAt = y.Start; if (Hears(y)) b += (long)(Math.Min(outHalf, After(c)) * R); } }
                    if (frame + n <= a || frame >= b) continue;
                    long from = Math.Max(a, frame), to = Math.Min(b, frame + n); int off = (int)(from - frame), cnt = (int)(to - from);
                    Voice v;
                    if (!voices.TryGetValue(c.Id, out v) || v.Path != c.Path || v.Track != c.Sound)
                    {
                        int when; if (bad.TryGetValue(c.Path, out when) && Environment.TickCount - when < 5000) continue; if (v != null) v.Dispose();
                        try { v = new Voice(c.Path, c.Sound); } catch (Exception e) { Log.Write("som", e); bad[c.Path] = Environment.TickCount; voices.Remove(c.Id); continue; }
                        voices[c.Id] = v; Trim(c.Id);
                    }
                    v.Use = Environment.TickCount; v.Read(c, from - zero, tmp, cnt);
                    double t0 = (double)from / R, t1 = (double)to / R; float g0 = Gain(c, t0), g1 = Gain(c, t1); if (inHalf > 0) { g0 *= Cross((t0 - inAt) / inHalf); g1 *= Cross((t1 - inAt) / inHalf); } if (outHalf > 0) { g0 *= Cross((outAt - t0) / outHalf); g1 *= Cross((outAt - t1) / outHalf); }
                    if (c.Duck > 0) { if (who == null) who = Falado.Quem(p); if (who.Count > 0) { g0 *= (float)(1 - c.Duck * Falado.Quanto(who, t0)); g1 *= (float)(1 - c.Duck * Falado.Quanto(who, t1)); } }
                    // rampa mínima nas pontas para não estalar
                    for (int i = 0; i < cnt; i++)
                    {
                        float g = g0 + (g1 - g0) * i / cnt; long ea = from + i - a, eb = b - (from + i); long e = Math.Min(ea, eb); if (e < 96) g *= e / 96f;
                        dst[(off + i) * 2] += tmp[i * 2] * g; dst[(off + i) * 2 + 1] += tmp[i * 2 + 1] * g;
                    }
                }
            }
            float mv = (float)p.Volume;
            for (int i = 0; i < n; i++)
            {
                float l = dst[i * 2] * mv, r = dst[i * 2 + 1] * mv, m = Math.Max(Math.Abs(l), Math.Abs(r)); float want = m > 0.98f ? 0.98f / m : 1;
                lim = want < lim ? want : lim + (1 - lim) * 0.0002f; if (lim * m > 0.98f) lim = 0.98f / m; dst[i * 2] = l * lim; dst[i * 2 + 1] = r * lim;
            }
        }
        // ---- transição: o som de um lado some enquanto o do outro aparece, usando a sobra dos arquivos ----
        static bool Hears(Clip c) { return c.Sounds && !c.Mute; }
        /// <summary>Dois pedaços seguidos da mesma gravação: o som continua como está, sem cruzar.</summary>
        static bool Same(Clip a, Clip b) { return a.Path == b.Path && a.Sound == b.Sound && a.Path != "" && Math.Abs(a.SrcTime(a.End) - b.In) < 0.05; }
        static double Before(Clip c) { return c.Ramp != 0 ? 0 : c.In / c.Speed; }
        static double After(Clip c) { return c.Ramp != 0 || c.SrcDur <= 0 ? 0 : Math.Max(0, (c.SrcDur - c.In) / c.Speed - c.Dur); }
        /// <summary>De -1 a 1: potência constante, para o volume não cair no meio.</summary>
        static float Cross(double x) { return x >= 1 ? 1 : x <= -1 ? 0 : (float)Math.Sin((x + 1) * Math.PI / 4); }
        static float Gain(Clip c, double t)
        {
            double g = c.Val("Volume", t); double a = t - c.Start, b = c.End - t;
            if (c.FadeIn > 0 && a < c.FadeIn) g *= Math.Max(0, a / c.FadeIn); if (c.FadeOut > 0 && b < c.FadeOut) g *= Math.Max(0, b / c.FadeOut); return (float)g;
        }
        void Trim(string keep)
        {
            while (voices.Count > 16) { string old = null; int best = int.MaxValue; foreach (var k in voices) if (k.Key != keep && k.Value.Use < best) { best = k.Value.Use; old = k.Key; } if (old == null) return; voices[old].Dispose(); voices.Remove(old); }
        }
        public void Reset() { foreach (Voice v in voices.Values) v.Dispose(); voices.Clear(); bad.Clear(); }
        public void Dispose() { Reset(); }
    }

    public sealed class AudioDevice { public string Id, Name; public override string ToString() { return Name; } }

    public static unsafe class Wasapi
    {
        const string EnumClsid = "BCDE0395-E52F-467C-8E3D-C4579291692E", EnumIid = "A95664D2-9614-4F35-A746-DE8DB63617E6";
        public static WAVEFORMATEX Format { get { WAVEFORMATEX f = new WAVEFORMATEX(); f.tag = 3; f.channels = 2; f.rate = 48000; f.bits = 32; f.blockAlign = 8; f.avgBytes = 384000; return f; } }

        /// <param name="capture">true = microfones; false = saídas.</param>
        public static List<AudioDevice> List(bool capture)
        {
            var r = new List<AudioDevice>(); IntPtr en = Com.Create(EnumClsid, EnumIid), col;
            try
            {
                if (Com.Call(en, 3, Com.N(capture ? 1 : 0), Com.N(1), &col) < 0) return r; int n; Com.Call(col, 3, &n);
                for (int i = 0; i < n; i++)
                {
                    IntPtr d; if (Com.Call(col, 4, Com.N(i), &d) < 0) continue; IntPtr id, ps; AudioDevice a = new AudioDevice { Name = "Dispositivo " + (i + 1) };
                    if (Com.Call(d, 5, &id) >= 0) { a.Id = Marshal.PtrToStringUni(id); Marshal.FreeCoTaskMem(id); }
                    if (Com.Call(d, 4, Com.N(0), &ps) >= 0)
                    {
                        byte* key = stackalloc byte[20]; *(Guid*)key = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"); *(int*)(key + 16) = 14; PropVariant v = new PropVariant();
                        if (Com.Call(ps, 5, key, &v) >= 0 && v.vt == 31) a.Name = Marshal.PtrToStringUni(v.ptr); Native.PropVariantClear(ref v); Com.Release(ref ps);
                    }
                    Com.Release(ref d); r.Add(a);
                }
                Com.Release(ref col);
            }
            finally { Com.Release(ref en); }
            return r;
        }

        public static IntPtr Client(bool capture, string id)
        {
            IntPtr en = Com.Create(EnumClsid, EnumIid), d = IntPtr.Zero, c; int hr = -1;
            if (!string.IsNullOrEmpty(id)) fixed (char* s = id) hr = Com.Call(en, 5, s, &d);
            if (hr < 0) hr = Com.Call(en, 4, Com.N(capture ? 1 : 0), Com.N(0), &d);
            Com.Release(ref en); Com.Check(hr, "Dispositivo de som");
            Guid g = new Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2"); hr = Com.Call(d, 3, &g, Com.N(23), null, &c); Com.Release(ref d); Com.Check(hr, "IAudioClient"); return c;
        }
        public static void Init(IntPtr client, uint flags, long buffer)
        {
            WAVEFORMATEX f = Format; // AUTOCONVERTPCM | SRC_DEFAULT_QUALITY: o Windows converte para 48 kHz estéreo
            Com.Check(Com.Call(client, 3, Com.N(0), Com.N(flags | 0x88000000), Com.N(buffer), null, &f, null), "Iniciar som");
        }
        public static IntPtr Service(IntPtr client, string iid) { Guid g = new Guid(iid); IntPtr p; Com.Check(Com.Call(client, 14, &g, &p), "Serviço de som"); return p; }
    }

    /// <summary>O som de um programa só, ou o de todos menos ele. Quem separa é o próprio Windows: nada entra no jogo.</summary>
    public static unsafe class SomDe
    {
        [ComImport, Guid("72A22D78-CDE4-431D-B8CC-843A71199B6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IPedido { [PreserveSig] int Result(out int hr, out IntPtr unk); }
        [ComImport, Guid("41D949AB-9862-444A-80F6-C261334DA5EB"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IPronto { [PreserveSig] int Completed(IntPtr op); }
        [ComImport, Guid("94EA2B94-E9CC-49E0-C0FF-EE64CA8F5B90"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IAgil { }
        sealed class Pronto : IPronto, IAgil { public readonly ManualResetEvent Ev = new ManualResetEvent(false); public int Completed(IntPtr op) { Ev.Set(); return 0; } }
        [DllImport("mmdevapi.dll", CharSet = CharSet.Unicode, ExactSpelling = true)] static extern int ActivateAudioInterfaceAsync(string path, ref Guid iid, void* how, IPronto done, out IPedido op);

        /// <param name="others">tudo o que toca no PC, menos este programa e os que ele abriu</param>
        public static IntPtr Client(int pid, bool others)
        {
            int* a = stackalloc int[3]; a[0] = 1; a[1] = pid; a[2] = others ? 1 : 0; byte* v = stackalloc byte[24]; *(long*)v = 65; *(long*)(v + 8) = 12; *(IntPtr*)(v + 16) = (IntPtr)a; Guid g = new Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2"); Pronto p = new Pronto(); IPedido op;
            Com.Check(ActivateAudioInterfaceAsync("VAD\\Process_Loopback", ref g, v, p, out op), "Som do programa"); if (!p.Ev.WaitOne(4000)) throw new Exception("O Windows não respondeu ao pedido do som do programa."); int hr; IntPtr u; Com.Check(op.Result(out hr, out u), "Som do programa"); GC.KeepAlive(p); Com.Check(hr, "Som do programa"); IntPtr c = Com.Query(u, "1CB9AD4C-DBFA-4c32-B178-C2F568A703B2"); Com.Release(ref u); return c;
        }
        static int works; /// <summary>Só o Windows 10 de 2020 em diante sabe separar. Nos outros, o som do PC vai todo junto, como sempre foi.</summary>
        public static bool Works { get { if (works == 0) { IntPtr c = IntPtr.Zero; try { c = Client(Process.GetCurrentProcess().Id, false); Wasapi.Init(c, 0x20000, 2000000); works = 1; } catch (Exception e) { Log.Write("este Windows não separa o som dos programas: " + e.Message); works = 2; } Com.Release(ref c); } return works == 1; } }
    }

    /// <summary>Saída de som e relógio mestre da reprodução.</summary>
    public sealed unsafe class AudioOut : IDisposable
    {
        public volatile Project Project; public volatile float Level; public bool HasDevice;
        readonly Thread th; readonly object gate = new object(); readonly AutoResetEvent wake = new AutoResetEvent(false);
        bool quit, playing, restart; long frame; double basePos; long baseTick; bool fresh;

        public AudioOut() { th = new Thread(Run); th.IsBackground = true; th.Priority = ThreadPriority.Highest; th.Start(); }
        public void Play(double t) { lock (gate) { frame = (long)Math.Round(t * AudioReader.Rate); basePos = t; baseTick = 0; playing = true; restart = true; fresh = true; } wake.Set(); }
        public void Stop() { lock (gate) { playing = false; restart = true; } Level = 0; wake.Set(); }

        /// <summary>Instante que está saindo no alto-falante agora.</summary>
        public double Position { get { lock (gate) { if (baseTick == 0) return basePos; return basePos + (Stopwatch.GetTimestamp() - baseTick) / (double)Stopwatch.Frequency; } } }

        void Run()
        {
            Com.InitThread(); uint ix = 0; try { Native.AvSetMmThreadCharacteristics("Pro Audio", ref ix); } catch (Exception) { }
            Mixer mix = new Mixer(); IntPtr cl = IntPtr.Zero, rs = IntPtr.Zero; int size = 0; long retry = 0; float[] b = new float[4800 * 2]; bool running = false; double written = 0;
            while (!quit)
            {
                bool pl, re; long f0; lock (gate) { pl = playing; re = restart; restart = false; f0 = frame; }
                if (re && cl != IntPtr.Zero) { if (running) Com.Call(cl, 11); Com.Call(cl, 12); running = false; }
                if (re) written = f0;
                if (!pl) { wake.WaitOne(500); continue; }
                if (cl == IntPtr.Zero && Environment.TickCount - retry > 1500)
                {
                    try { cl = Wasapi.Client(false, null); Wasapi.Init(cl, 0, 1200000); int n; Com.Check(Com.Call(cl, 4, &n), "Buffer"); size = n; rs = Wasapi.Service(cl, "F294ACFC-3146-4483-A7BF-ADDCA7C260E2"); HasDevice = true; running = false; }
                    catch (Exception e) { Log.Write("saída de som", e); Com.Release(ref rs); Com.Release(ref cl); HasDevice = false; retry = Environment.TickCount; }
                }
                if (cl == IntPtr.Zero)
                { // sem alto-falante: o vídeo continua no relógio do sistema
                    lock (gate) if (baseTick == 0) baseTick = Stopwatch.GetTimestamp(); wake.WaitOne(20); continue;
                }
                int pad; int hr = Com.Call(cl, 6, &pad);
                if (hr < 0) { Com.Release(ref rs); Com.Release(ref cl); running = false; retry = Environment.TickCount - 1200; lock (gate) { if (!restart) frame = (long)(Position * AudioReader.Rate); restart = true; } continue; }
                int free = Math.Min(size - pad, 1920);
                if (free >= 480)
                {
                    long f; lock (gate) { if (restart) continue; f = frame; }
                    try { mix.Render(Project, f, b, free); } catch (Exception e) { Log.Write("mistura", e); Array.Clear(b, 0, free * 2); }
                    byte* d; lock (gate) { if (restart) continue; frame = f + free; }
                    if (Com.Call(rs, 3, Com.N(free), &d) >= 0) { Marshal.Copy(b, 0, (IntPtr)d, free * 2); Com.Call(rs, 4, Com.N(free), null); pad += free; }
                    float m = 0; for (int i = 0; i < free * 2; i++) { float a = Math.Abs(b[i]); if (a > m) m = a; } Level = Math.Max(m, Level * 0.8f); written = f + free;
                    if (!running && pad >= Math.Min(size, 3840)) { Com.Call(cl, 10); running = true; }
                    if (running)
                        lock (gate) if (!restart)
                            {
                                double now = (written - pad) / AudioReader.Rate; long tk = Stopwatch.GetTimestamp();
                                double est = baseTick == 0 ? now : basePos + (tk - baseTick) / (double)Stopwatch.Frequency;
                                if (fresh || Math.Abs(est - now) > 0.08) { basePos = now; fresh = false; } else basePos = est + (now - est) * 0.05; baseTick = tk;
                            }
                    continue;
                }
                wake.WaitOne(8);
            }
            if (cl != IntPtr.Zero) Com.Call(cl, 11); Com.Release(ref rs); Com.Release(ref cl); mix.Dispose();
        }
        public void Dispose() { quit = true; wake.Set(); th.Join(1500); }
    }

    /// <summary>Captura do microfone ou do som do computador (loopback).</summary>
    public sealed unsafe class AudioCapture : IDisposable
    {
        readonly Thread th; volatile bool quit; public volatile float Level; public string Error; readonly Action<float[], int, long> sink; readonly bool loop, others; readonly string id; readonly Func<int> of; int pid;
        /// <param name="onData">dados intercalados, quadros, instante do primeiro quadro em 100 ns (relógio do sistema)</param>
        public AudioCapture(bool loopback, string device, Action<float[], int, long> onData) { loop = loopback; id = device; sink = onData; th = new Thread(Run); th.IsBackground = true; th.Priority = ThreadPriority.AboveNormal; th.Start(); }
        /// <summary>O som de um programa, ou de todos menos ele. Se o jogo trocar de processo, acompanha.</summary>
        public AudioCapture(Func<int> program, bool allButIt, Action<float[], int, long> onData) { loop = true; of = program; others = allButIt; sink = onData; th = new Thread(Run); th.IsBackground = true; th.Priority = ThreadPriority.AboveNormal; th.Start(); }
        void Run()
        {
            Com.InitThread(); float[] b = new float[9600];
            while (!quit)
            {
                IntPtr c = IntPtr.Zero, s = IntPtr.Zero;
                try
                {
                    c = of != null ? SomDe.Client(pid = of(), others) : Wasapi.Client(!loop, id); Wasapi.Init(c, loop ? 0x20000u : 0u, 2000000); s = Wasapi.Service(c, "C8ADBD64-E71E-48a0-A4DE-185C395CD317"); Com.Check(Com.Call(c, 10), "Start"); Error = null;
                    while (!quit)
                    {
                        if (of != null && of() != pid) break; int next; int hr = Com.Call(s, 5, &next); if (hr < 0) break; if (next == 0) { Thread.Sleep(8); Level *= 0.9f; continue; }
                        byte* d; int n; uint fl; long dp, qp; if (Com.Call(s, 3, &d, &n, &fl, &dp, &qp) < 0) break;
                        if (b.Length < n * 2) b = new float[n * 2];
                        if ((fl & 2) != 0) Array.Clear(b, 0, n * 2); else Marshal.Copy((IntPtr)d, b, 0, n * 2); Com.Call(s, 4, Com.N(n));
                        float m = 0; for (int i = 0; i < n * 2; i++) { float a = Math.Abs(b[i]); if (a > m) m = a; } Level = Math.Max(m, Level * 0.85f); sink(b, n, qp);
                    }
                    Com.Call(c, 11);
                }
                catch (Exception e) { Error = e.Message; Log.Write("captura de som", e); }
                Com.Release(ref s); Com.Release(ref c); if (of != null && of() != pid) continue; for (int i = 0; i < 20 && !quit; i++) Thread.Sleep(50);
            }
        }
        public void Dispose() { quit = true; th.Join(1500); }
    }

    /// <summary>Arquivo WAV PCM de 16 bits, 48 kHz.</summary>
    public sealed class WavWriter : IDisposable
    {
        readonly FileStream f; long n; byte[] b = new byte[0];
        public double Seconds { get { return n / 192000.0; } }
        public WavWriter(string path) { f = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read); Header(); }
        void Header()
        {
            f.Position = 0; BinaryWriter w = new BinaryWriter(f, Encoding.ASCII, true); w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write((uint)Math.Min(uint.MaxValue, 36 + n)); w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            w.Write(16); w.Write((short)1); w.Write((short)2); w.Write(48000); w.Write(192000); w.Write((short)4); w.Write((short)16); w.Write(Encoding.ASCII.GetBytes("data")); w.Write((uint)Math.Min(uint.MaxValue, n)); w.Flush();
        }
        public static void ToPcm(float[] s, int off, byte[] d, int n) { for (int i = 0; i < n * 2; i++) { int v = (int)(Math.Max(-1f, Math.Min(1f, s[off + i])) * 32767); d[i * 2] = (byte)v; d[i * 2 + 1] = (byte)(v >> 8); } }
        public void Write(float[] s, int frames) { if (b.Length < frames * 4) b = new byte[frames * 4]; ToPcm(s, 0, b, frames); f.Write(b, 0, frames * 4); n += frames * 4; }
        public void Dispose() { Header(); f.Dispose(); }
    }
}

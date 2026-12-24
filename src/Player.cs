// Reprodução da prévia: thread própria, segue o relógio do som e entrega cada quadro à janela.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Klipa
{
    public static class Log
    {
        public static string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Klipa");
        static readonly object gate = new object();
        /// <summary>O programa já se chamou Clipa. Na primeira vez traz os ajustes daquela pasta; ela fica como estava.</summary>
        public static void Bring()
        {
            try { string old = Path.Combine(Path.GetDirectoryName(Dir), "Clipa"); if (Path.GetFileName(Dir) != "Klipa" || Directory.Exists(Dir) || !Directory.Exists(old)) return; Directory.CreateDirectory(Dir); foreach (string n in new[] { "ajustes.json", "gravador.json" }) if (File.Exists(Path.Combine(old, n))) File.Copy(Path.Combine(old, n), Path.Combine(Dir, n), false); string r = Path.Combine(old, "recuperacao.clipa"); if (File.Exists(r)) File.Copy(r, Path.Combine(Dir, "recuperacao.klipa"), false); }
            catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
        public static void Write(string what, Exception e) { Write(what + ": " + (e is HResultException || e is IOException ? e.Message : e.ToString())); }
        public static void Write(string s)
        {
            lock (gate) try
                {
                    Directory.CreateDirectory(Dir); string p = Path.Combine(Dir, "registro.txt"); FileInfo f = new FileInfo(p);
                    if (f.Exists && f.Length > 1000000) f.Delete(); File.AppendAllText(p, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + s + "\r\n", Encoding.UTF8);
                }
                catch (Exception) { }
        }
    }

    public sealed unsafe class Player : IDisposable
    {
        public readonly AudioOut Audio = new AudioOut();
        public event Action<IntPtr, int, int, int> Presented;   // textura compartilhada (na thread do motor)
        public event Action Ended; public event Action<string> Failed;
        readonly Thread th; readonly AutoResetEvent wake = new AutoResetEvent(false); readonly object gate = new object(); readonly Queue<Action<Compositor>> jobs = new Queue<Action<Compositor>>();
        volatile Project proj; volatile bool quit, playing, hw = true; double pos; int version, quality = 2; volatile bool rebuild, drop;
        Tex shared; IntPtr handle; public volatile string GpuName = ""; public volatile bool GpuHardware; public volatile int DroppedFrames, ShownFrames; public double LastMs;

        public Player(bool useHw, int q) { hw = useHw; quality = q; th = new Thread(Run); th.IsBackground = true; th.Name = "Motor"; th.Priority = ThreadPriority.AboveNormal; th.Start(); }
        public bool Playing { get { return playing; } }
        public double Position { get { return playing ? Math.Max(0, Audio.Position) : pos; } }
        public void SetProject(Project p) { proj = p; Audio.Project = p; Touch(); }
        void Touch() { Interlocked.Increment(ref version); wake.Set(); }
        public void Seek(double t) { t = Math.Max(0, t); pos = t; if (playing) Audio.Play(t); Touch(); }
        public void Play() { if (playing || proj == null) return; double d = proj.Duration; if (d <= 0) return; if (pos >= d - 0.03) pos = 0; Audio.Play(pos); playing = true; wake.Set(); }
        public void Pause() { if (!playing) return; pos = Math.Min(Position, proj.Duration); playing = false; Audio.Stop(); Touch(); }
        public void Configure(bool useHw, int q) { if (useHw != hw) { hw = useHw; rebuild = true; } if (q != quality) { quality = q; drop = true; } Touch(); }
        public int Quality { get { return quality; } }
        public void Post(Action<Compositor> a) { lock (gate) jobs.Enqueue(a); wake.Set(); }

        public static void SizeFor(Project p, int q, out int w, out int h, out int limit)
        {
            limit = q == 0 ? 360 : q == 1 ? 540 : q == 2 ? 1080 : 0; int side = Math.Min(p.W, p.H); double k = limit == 0 || side <= limit ? 1 : (double)limit / side;
            k = Math.Min(k, 8192.0 / Math.Max(p.W, p.H)); w = Math.Max(2, (int)Math.Round(p.W * k / 2) * 2); h = Math.Max(2, (int)Math.Round(p.H * k / 2) * 2);
        }

        void Run()
        {
            Com.InitThread(); Native.timeBeginPeriod(1); Gpu g = null; Compositor c = null; int seen = -1; double last = -1; int fails = 0;
            while (!quit)
            {
                try
                {
                    if (rebuild && c != null) { DropShared(); c.Dispose(); g.Dispose(); c = null; rebuild = false; }
                    if (c == null) { rebuild = false; g = new Gpu(IntPtr.Zero, hw); c = new Compositor(g); c.HwDecode = hw; GpuName = g.Name; GpuHardware = g.Hardware; seen = -1; }
                    if (drop) { drop = false; c.DropReaders(); seen = -1; }
                    // amostras e análises andam em fatias curtas, para a prévia nunca esperar a fila inteira
                    Stopwatch turn = Stopwatch.StartNew(); bool more; while (true) { Action<Compositor> a = null; lock (gate) if (jobs.Count > 0) a = jobs.Dequeue(); if (a != null) try { a(c); } catch (Exception e) { Log.Write("tarefa do motor", e); } lock (gate) more = jobs.Count > 0; if (!more || turn.ElapsedMilliseconds > 8) break; }
                    Project p = proj; if (p == null) { if (!more) wake.WaitOne(200); continue; }
                    bool pl = playing; int v = version; double t = Position, frame = 1.0 / Math.Min(60, Math.Max(10, p.Fps));
                    if (pl)
                    {
                        double d = p.Duration;
                        if (t >= d) { playing = false; pos = d; Audio.Stop(); seen = -1; Action en = Ended; if (en != null) en(); continue; }
                        double tick = Math.Floor(t / frame) * frame; if (tick == last && v == seen) { if (!more) wake.WaitOne(Math.Max(1, (int)((tick + frame - t) * 1000))); continue; }
                        if (last >= 0 && tick - last > frame * 1.5 && tick - last < 0.5) DroppedFrames += (int)Math.Round((tick - last) / frame) - 1; last = tick; t = tick;
                    }
                    else { last = -1; if (v == seen) { if (!more) wake.WaitOne(400); continue; } if (t >= p.Duration && p.Duration > 0) t = Math.Max(0, p.Duration - frame * 0.5); }
                    int w, h, lim; SizeFor(p, quality, out w, out h, out lim); c.SrcLimit = lim; Stopwatch sw = Stopwatch.StartNew();
                    c.LastError = null; c.Render(p, t, w, h, pl ? (Func<bool>)null : delegate { return version != v; }); seen = v; Present(g, c); LastMs = sw.Elapsed.TotalMilliseconds; ShownFrames++;
                    if (pl) c.Warm(p, t);
                    if (c.LastError != null) { Action<string> f = Failed; if (f != null) f(c.LastError); }
                    int removed = Com.Call(g.Device, 39); if (removed < 0) throw new HResultException("A placa de vídeo reiniciou", removed); fails = 0;
                }
                catch (Exception e)
                {
                    Log.Write("motor", e); rebuild = true; if (++fails > 2) hw = false; Thread.Sleep(200 * Math.Min(10, fails)); seen = -1;
                    if (fails == 3) { Action<string> f = Failed; if (f != null) f("A placa de vídeo falhou; a prévia continua pelo processador."); }
                }
            }
            DropShared(); if (c != null) { c.Dispose(); g.Dispose(); }
        }
        int gen; void DropShared() { gen++; if (shared != null) shared.Dispose(); shared = null; handle = IntPtr.Zero; }
        void Present(Gpu g, Compositor c)
        {
            Tex s = c.Canvas;
            if (shared == null || shared.W != s.W || shared.H != s.H)
            {
                DropShared(); shared = g.Create(s.W, s.H, Gpu.BGRA, true, true); IntPtr r = Com.Query(shared.Ptr, "035f3ab4-482e-4e50-b41f-8a7f8bd8960b"), hd;
                Com.Check(Com.Call(r, 8, &hd), "SharedHandle"); handle = hd; Com.Release(ref r);
            }
            g.Copy(s, shared); g.Finish(); Action<IntPtr, int, int, int> a = Presented; if (a != null) a(handle, s.W, s.H, gen);
        }
        public void Dispose() { quit = true; wake.Set(); th.Join(3000); Audio.Dispose(); }
    }
}

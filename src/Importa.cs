// Traz arquivos para o projeto sem parar a janela: abre cada um por trás e, se houver vídeo pesado, mostra quanto falta para ele ficar leve de editar.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Klipa
{
    public sealed class Importador
    {
        sealed class Job { public volatile bool Stop; public volatile int Done, Total; public volatile string Name = ""; }
        readonly MainWindow win; readonly Queue<Action> wait = new Queue<Action>(); Job job; ImportarSheet sheet; List<MediaItem> heavy = new List<MediaItem>(); DateTime since;
        public Importador(MainWindow w) { win = w; }
        public bool Busy { get { return job != null; } }
        /// <summary>Só nos testes: segura cada arquivo por este tempo, para dar para ver a telinha.</summary>
        internal static int Slow;

        /// <summary>Abre os arquivos e entrega o que deu certo, na ordem. Se outro projeto for aberto no meio, não entrega nada.</summary>
        public void Bring(string[] paths, Action<List<MediaItem>> then)
        {
            if (Busy) { wait.Enqueue(() => Bring(paths, then)); return; }
            Job j = job = new Job { Total = paths.Length }; int book = win.Ed.Opened; Dictionary<string, MediaItem> had = new Dictionary<string, MediaItem>(StringComparer.OrdinalIgnoreCase); foreach (MediaItem m in win.Ed.P.Media) had[m.Path] = m;
            DispatcherTimer late = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) }; late.Tick += delegate { late.Stop(); if (job == j && !win.SheetOpen) Show(); }; late.Start();
            ThreadPool.QueueUserWorkItem(delegate
            {
                Com.InitThread(); win.Preview.Warm(); List<MediaItem> got = new List<MediaItem>(); List<string> luts = new List<string>(), bad = new List<string>(); string why = "";
                try
                {
                    List<string> files = new List<string>(); foreach (string p in paths) { if (Directory.Exists(p)) files.AddRange(Directory.GetFiles(p).Where(MediaFile.Known).OrderBy(x => x, StringComparer.CurrentCultureIgnoreCase)); else files.Add(p); } j.Total = files.Count;
                    foreach (string f in files)
                    {
                        if (j.Stop) return; j.Name = Path.GetFileName(f); if (Slow > 0) Thread.Sleep(Slow); MediaItem m;
                        try { if (f.EndsWith(".cube", StringComparison.OrdinalIgnoreCase)) luts.Add(f); else { if (!had.TryGetValue(f, out m)) m = MediaFile.Probe(f); if (Proxy.Worth(m)) MediaFile.Ten(f); got.Add(m); } } catch (Exception e) { Log.Write("importar " + Path.GetExtension(f), e); bad.Add(j.Name); why = e.Message; } j.Done++;
                    }
                }
                catch (Exception e) { Log.Write("importar pasta", e); bad.Add(Path.GetFileName(paths[0])); why = e.Message; }
                finally
                {
                    win.Dispatcher.BeginInvoke(new Action(delegate
                    {
                        late.Stop(); if (job != j) return; job = null; bool same = !j.Stop && win.Ed.Opened == book; if (same)
                        {
                            foreach (string f in luts) win.Ed.ImportAll(new[] { f }); win.Ed.Take(got); if (bad.Count > 0) win.Ed.Say(bad.Count == 1 ? bad[0] + ": " + why : bad.Count + " arquivos não abriram: " + string.Join(", ", bad.Take(4)) + (bad.Count > 4 ? "…" : ""), true); then(got);
                            heavy = got.Where(m => Proxy.Progress(m.Path) >= 0).ToList(); since = DateTime.UtcNow;
                        }
                        if (sheet != null && (!same || heavy.Count == 0)) win.CloseSheet(); else if (same && heavy.Count > 0 && !win.SheetOpen) Show(); if (sheet != null) sheet.Tick(); if (wait.Count > 0) wait.Dequeue()();
                    }));
                }
            });
        }
        public void Cancel() { if (job == null) return; job.Stop = true; job = null; if (wait.Count > 0) wait.Dequeue()(); }
        void Show() { sheet = new ImportarSheet(win, this); win.ShowSheet(sheet, 520, double.NaN, true, delegate { sheet = null; Cancel(); }); }

        /// <summary>Quanto já foi, de 0 a 1, e o que dizer. Null quando acabou.</summary>
        internal string State(out double part)
        {
            Job j = job; if (j != null) { part = j.Total == 0 ? 0 : j.Done / (double)j.Total; return j.Name == "" ? "Abrindo" : Math.Min(j.Total, j.Done + 1) + " de " + j.Total + ": " + j.Name; }
            double all = 0, done = 0; int left = 0; foreach (MediaItem m in heavy) { double w = Math.Max(0.1, m.Dur) * Math.Max(1, m.Fps) * m.W * m.H; float p = Proxy.Progress(m.Path); all += w; done += w * (p < 0 ? 1 : p); if (p >= 0) left++; } part = all > 0 ? done / all : 1; if (left == 0) return null;
            double s = (DateTime.UtcNow - since).TotalSeconds, more = s > 2 && part > 0.02 ? s * (1 - part) / part : -1; return "Preparando " + (left == 1 ? "1 vídeo pesado" : left + " vídeos pesados") + (more < 0 ? "" : more < 60 ? ", falta menos de 1 min" : ", faltam " + Math.Ceiling(more / 60) + " min");
        }
    }

    /// <summary>A telinha que aparece enquanto os arquivos entram. Some sozinha.</summary>
    public sealed class ImportarSheet : StackPanel
    {
        readonly MainWindow win; readonly Importador all; readonly Faixa bar = new Faixa(40) { Margin = new Thickness(0, 14, 0, 0) }; readonly TextBlock say = U.T("", 15, "Text"); readonly Button off, go; readonly DispatcherTimer tick = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        public ImportarSheet(MainWindow w, Importador i)
        {
            win = w; all = i; Margin = new Thickness(28, 22, 28, 24); Children.Add(new Titulo("Importando", 46)); Children.Add(bar); say.Margin = new Thickness(0, 16, 0, 0); say.TextWrapping = TextWrapping.NoWrap; say.TextTrimming = TextTrimming.CharacterEllipsis; Children.Add(say); TextBlock n = U.T("O Klipa pode ficar mais lento até terminar.", 15, "Mut"); n.Margin = new Thickness(0, 4, 0, 0); Children.Add(n);
            off = U.Btn("Cancelar", win.CloseSheet, "Quiet"); go = U.Btn("Continuar editando", win.CloseSheet, "Primary"); StackPanel f = U.H(8, off, go); f.HorizontalAlignment = HorizontalAlignment.Right; f.Margin = new Thickness(0, 22, 0, 0); Children.Add(f); tick.Tick += delegate { Tick(); }; Loaded += delegate { tick.Start(); }; Unloaded += delegate { tick.Stop(); }; Tick();
        }
        public void Tick() { double v; string s = all.State(out v); if (s == null) { win.CloseSheet(); return; } bar.Value = v; say.Text = s; off.Visibility = all.Busy ? Visibility.Visible : Visibility.Collapsed; go.Visibility = all.Busy ? Visibility.Collapsed : Visibility.Visible; }
    }
}

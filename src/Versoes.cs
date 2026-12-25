// Versões anteriores do projeto: antes de gravar por cima, o que estava no disco é guardado. Assim sempre dá para voltar.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using IOPath = System.IO.Path;

namespace Klipa
{
    public sealed class Versao { public string File; public DateTime When; }

    public static class Versoes
    {
        const string Form = "yyyy-MM-dd HH-mm-ss"; const int Most = 60;
        static string Root { get { return IOPath.Combine(Log.Dir, "Versões"); } }
        /// <summary>Cada projeto tem a sua pasta, com nome tirado do endereço dele.</summary>
        static string Of_(string project) { using (MD5 m = MD5.Create()) return IOPath.Combine(Root, BitConverter.ToString(m.ComputeHash(Encoding.UTF8.GetBytes(IOPath.GetFullPath(project).ToLowerInvariant())), 0, 8).Replace("-", "")); }
        public static List<Versao> Of(string project)
        {
            List<Versao> r = new List<Versao>(); string d = Of_(project); if (!Directory.Exists(d)) return r;
            foreach (string f in Directory.GetFiles(d, "*.klipa")) { DateTime t; if (DateTime.TryParseExact(IOPath.GetFileNameWithoutExtension(f), Form, CultureInfo.InvariantCulture, DateTimeStyles.None, out t)) r.Add(new Versao { File = f, When = t }); } return r.OrderByDescending(x => x.When).ToList();
        }
        /// <summary>Guarda o que está no disco agora. Entre uma versão e outra passa pelo menos 1 minuto, a não ser que "sure" peça na hora.</summary>
        public static void Keep(string project, bool sure)
        {
            try
            {
                FileInfo now = new FileInfo(project); if (!now.Exists || now.Length == 0) return; DateTime at = now.LastWriteTime; List<Versao> l = Of(project);
                if (l.Count > 0) { if (!sure && (at - l[0].When).TotalSeconds < 59) return; if (new FileInfo(l[0].File).Length == now.Length && File.ReadAllBytes(l[0].File).SequenceEqual(File.ReadAllBytes(project))) return; }
                string d = Of_(project); Directory.CreateDirectory(d); string to = IOPath.Combine(d, at.ToString(Form, CultureInfo.InvariantCulture) + ".klipa"); if (File.Exists(to)) return; File.Copy(project, to); l.Insert(0, new Versao { File = to, When = at }); Thin(l);
            }
            catch (Exception e) { Log.Write("guardar versão", e); } // sem versão guardada, salvar continua funcionando
        }
        static void Thin(List<Versao> l) { foreach (Versao v in Extra(l, DateTime.Now)) File.Delete(v.File); }
        /// <summary>O backup de quem ainda não salvou, ou desligou "Salvar sozinho": uma versão por minuto, sem tocar no arquivo da pessoa.</summary>
        public static void Step(string project, string text) { try { List<Versao> l = Of(project); if (l.Count > 0 && (DateTime.Now - l[0].When).TotalSeconds < 59) return; Put(project, text); Thin(Of(project)); } catch (Exception e) { Log.Write("backup", e); } }
        /// <summary>O projeto ganhou um nome: as versões de quando ele não tinha vão junto.</summary>
        public static void Move(string from, string to) { try { string a = Of_(from), b = Of_(to); if (!Directory.Exists(a)) return; Directory.CreateDirectory(b); foreach (string f in Directory.GetFiles(a)) { string t = IOPath.Combine(b, IOPath.GetFileName(f)); if (!File.Exists(t)) File.Move(f, t); } Directory.Delete(a, true); } catch (Exception e) { Log.Write("levar versões", e); } }
        /// <summary>Antes de voltar a uma versão, o projeto como está na tela também vira versão.</summary>
        public static void Put(string project, string text)
        {
            try { List<Versao> l = Of(project); if (l.Count > 0 && File.ReadAllText(l[0].File, Encoding.UTF8) == text) return; string d = Of_(project); Directory.CreateDirectory(d); DateTime at = DateTime.Now; string to; while (File.Exists(to = IOPath.Combine(d, at.ToString(Form, CultureInfo.InvariantCulture) + ".klipa"))) at = at.AddSeconds(1); File.WriteAllText(to, text, Encoding.UTF8); } catch (Exception e) { Log.Write("guardar versão", e); }
        }
        /// <summary>O que já pode sair: dos últimos 15 minutos fica tudo, das últimas 2 horas uma a cada 5 minutos, dos últimos 2 dias uma por hora, e depois uma por dia.</summary>
        public static List<Versao> Extra(List<Versao> l, DateTime now)
        {
            List<Versao> go = new List<Versao>(); HashSet<string> seen = new HashSet<string>(); int kept = 0;
            foreach (Versao v in l.OrderByDescending(x => x.When)) { double h = (now - v.When).TotalHours; string slot = h < .25 ? null : h < 2 ? v.When.ToString("yyyyMMddHH") + v.When.Minute / 5 : v.When.ToString(h < 48 ? "yyyyMMddHH" : "yyyyMMdd"); if (kept >= Most || slot != null && !seen.Add(slot)) go.Add(v); else kept++; } return go;
        }
        /// <summary>Projetos em que ninguém mexe há meio ano não precisam mais das versões.</summary>
        public static void Clean() { try { if (Directory.Exists(Root)) foreach (string d in Directory.GetDirectories(Root)) if ((DateTime.Now - Directory.GetLastWriteTime(d)).TotalDays > 180) Directory.Delete(d, true); } catch (Exception e) { Log.Write("limpar versões", e); } }
    }

    /// <summary>As versões guardadas, cada uma com a imagem que tinha onde a agulha está.</summary>
    public sealed class VersionsSheet : StackPanel
    {
        volatile bool closed; readonly MainWindow win; const int W = 208, H = 117;
        public VersionsSheet(MainWindow w)
        {
            win = w; Editor ed = w.Ed; Margin = new Thickness(28, 22, 22, 24); Children.Add(new Titulo("Versões anteriores", 46)); List<Versao> l = Versoes.Of(ed.Key);
            if (l.Count == 0) { TextBlock none = U.T("Nenhuma ainda. A primeira aparece quando o projeto mudar.", 15, "Mut"); none.Margin = new Thickness(0, 14, 0, 6); Children.Add(none); return; }
            WrapPanel g = Tiles.Wrap(); g.Margin = new Thickness(-4, 18, 0, 0); List<Image> pics = new List<Image>(); List<TextBlock> infos = new List<TextBlock>();
            foreach (Versao v in l)
            {
                Versao k = v; Image im = new Image { Stretch = Stretch.UniformToFill, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Opacity = 0 }; pics.Add(im); Button b = Tiles.Make(im, When(v.When), W, H, false, () => Go(k), null); b.Margin = new Thickness(0, 0, 8, 12); b.ToolTip = null;
                StackPanel s = (StackPanel)b.Content; TextBlock n = (TextBlock)s.Children[1], i = U.T(" ", 12.5, "Mut"); n.FontSize = 14.5; n.SetResourceReference(TextBlock.ForegroundProperty, "Text"); n.FontWeight = FontWeights.Bold; i.Margin = new Thickness(4, 1, 0, 2); s.Children.Add(i); infos.Add(i); g.Children.Add(b);
            }
            ScrollViewer sv = U.Scroll(g); sv.MaxHeight = 520; Children.Add(sv); string file = ed.FilePath; double at = ed.Time; bool hw = win.S.Hw; Thread t = new Thread(delegate () { Com.InitThread(); try { Paint(l, file, at, hw, pics, infos); } catch (Exception e) { Log.Write("imagens das versões", e); } }); t.IsBackground = true; t.Priority = ThreadPriority.BelowNormal; t.Start();
        }
        public static string When(DateTime t) { string h = t.ToString("HH:mm"); return t.Date == DateTime.Today ? "Hoje, " + h : t.Date == DateTime.Today.AddDays(-1) ? "Ontem, " + h : t.ToString(t.Year == DateTime.Now.Year ? "d 'de' MMM" : "d 'de' MMM yyyy") + ", " + h; }
        void Paint(List<Versao> l, string file, double at, bool hw, List<Image> pics, List<TextBlock> infos)
        {
            using (Gpu g = new Gpu(IntPtr.Zero, hw)) using (Compositor c = new Compositor(g) { HwDecode = hw, SrcLimit = 360 }) for (int i = 0; i < l.Count && !closed; i++)
            {
                BitmapSource b = null; string say; try { Project p = Project.FromJson(File.ReadAllText(l[i].File, Encoding.UTF8), file); double d = p.Duration; int n = p.All.Count(); say = n == 0 ? "Vazio" : U.Short(d) + ", " + n + (n == 1 ? " clipe" : " clipes"); if (n > 0) { double k = Math.Min((double)W * 2 / p.W, (double)H * 2 / p.H); int w = Math.Max(2, (int)(p.W * k)), h = Math.Max(2, (int)(p.H * k)); b = U.Bitmap(c.Snap(p, at < d ? at : d / 2, w, h), w, h); } } catch (Exception e) { Log.Write("ler versão", e); say = "Não abre"; }
                int j = i; Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(delegate { infos[j].Text = say; if (b != null) { pics[j].Source = b; pics[j].BeginAnimation(OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(1, TimeSpan.FromMilliseconds(160))); } }));
            }
        }
        void Go(Versao v) { if (!win.Ed.GoBack(v)) return; win.CloseSheet(); win.Notice("De volta a " + When(v.When).ToLower() + ".", false); }
        public void Closed() { closed = true; }
    }
}

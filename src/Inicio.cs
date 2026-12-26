// Tela inicial do Editor: sempre a mesma, com o logo gigante. O projeto aberto é o primeiro da fileira de baixo, com borda e o nome "Aberto agora"; nunca é o fundo da tela.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using IOPath = System.IO.Path;

namespace Klipa
{
    public sealed class Home : Grid
    {
        sealed class Item { public string Path, Name, Pic, Side, Group; public bool Project, Open; }
        readonly MainWindow win; readonly Logo giant = Logo.Gigante(); readonly Grid night = new Grid(); readonly StackPanel acts; readonly Fileira cells = new Fileira(); readonly Border edge = new Border { BorderBrush = Brushes.White, BorderThickness = new Thickness(4), Visibility = Visibility.Collapsed, IsHitTestVisible = false }; readonly TextBlock drop, by = U.T("Criado por " + Logo.Autor, 14, "Mut"); int scan; bool over, came; readonly Button go;
        public Home(MainWindow w)
        {
            win = w; Background = Brushes.Black; giant.HorizontalAlignment = HorizontalAlignment.Left; giant.VerticalAlignment = VerticalAlignment.Top; Children.Add(giant); U.Night(night); Children.Add(night); Children.Add(edge);
            go = U.Btn("", () => { if (win.Working) win.Resume(); else win.ImportDialog(); }, "Pill"); drop = U.T("Pode soltar", 16, "Text"); drop.Margin = new Thickness(1, 22, 0, 0); drop.Visibility = Visibility.Hidden; acts = U.V(U.H(10, go, U.Btn("Novo projeto", win.StartEmpty, "Plain"), U.Btn("Abrir projeto", win.OpenDialog, "Plain")), drop); acts.HorizontalAlignment = HorizontalAlignment.Left; acts.VerticalAlignment = VerticalAlignment.Top; night.Children.Add(acts); by.HorizontalAlignment = HorizontalAlignment.Right; by.VerticalAlignment = VerticalAlignment.Top; by.Visibility = Visibility.Collapsed; night.Children.Add(by);
            cells.VerticalAlignment = VerticalAlignment.Bottom; cells.Margin = new Thickness(0, 0, 0, 24); night.Children.Add(cells); acts.Visibility = giant.Visibility = Visibility.Collapsed;
            AllowDrop = true; DragEnter += (o, e) => Hold(e); DragOver += (o, e) => Hold(e); DragLeave += (o, e) => { Point p = e.GetPosition(this); if (p.X <= 1 || p.Y <= 1 || p.X >= ActualWidth - 1 || p.Y >= ActualHeight - 1) Calm(); }; Drop += (o, e) => { string[] f = e.Data.GetData(DataFormats.FileDrop) as string[]; Calm(); if (f != null) win.OpenFiles(f); e.Handled = true; }; IsVisibleChanged += delegate { if (IsVisible) Fill(); }; SizeChanged += delegate { Fit(); };
        }
        void Hold(DragEventArgs e) { bool ok = e.Data.GetDataPresent(DataFormats.FileDrop); e.Effects = ok ? DragDropEffects.Copy : DragDropEffects.None; e.Handled = true; if (ok) Excite(); }
        /// <summary>Arquivo em cima da janela.</summary>
        public void Excite() { if (over) return; over = true; edge.Visibility = drop.Visibility = Visibility.Visible; }
        public void Calm() { if (!over) return; over = false; edge.Visibility = Visibility.Collapsed; drop.Visibility = Visibility.Hidden; }
        void Fit()
        {
            double w = ActualWidth, h = ActualHeight; if (w < 50) return; double strip = cells.Count > 0 ? 224 : 0, free = h - strip, q = Math.Max(.4, Math.Min(w / 1440, (free - 160) / 446)), y = Math.Max(56, free * .533 - 296 * q); giant.Width = 1440 * q; giant.Height = 400 * q; giant.Margin = new Thickness(0, y, 0, 0); acts.Margin = new Thickness(Math.Min(372 * q, w - 520), y + 446 * q, 0, 0);
            /* termina onde o "a" do logo termina ou, sem espaço ali, na beirada da janela; se nem assim couber ao lado dos botões, some */ by.Visibility = Visibility.Visible; by.Margin = new Thickness(0); by.Measure(new Size(9999, 999)); acts.Measure(new Size(9999, 999)); double room = acts.DesiredSize.Width + by.DesiredSize.Width + 30, end = 1353 * q; if (room > end) end = w - 36; by.Margin = new Thickness(0, y + 446 * q + 17, w - end, 0); if (acts.Visibility != Visibility.Visible || room > end) by.Visibility = Visibility.Collapsed;
        }

        // ---- o projeto aberto, os outros projetos e, no espaço que sobrar, os clipes do Recorder ----
        internal static string ClipFolder(Settings s) { try { string f = IOPath.Combine(Log.Dir, "gravador.json"); if (File.Exists(f)) { Settings r = new JavaScriptSerializer().Deserialize<Settings>(File.ReadAllText(f, Encoding.UTF8)); if (!string.IsNullOrEmpty(r.ClipFolder)) return r.ClipFolder; } } catch (Exception e) { Log.Write("pasta do Recorder", e); } return s.ClipFolder; }
        static string First(Project q) { Clip c = q.Main.Clips.OrderBy(x => x.Start).Concat(q.All).FirstOrDefault(x => x.Pic && x.HasFile && File.Exists(x.Path)); return c == null ? null : c.Path; }
        static Item Read(string p)
        {
            Item i = new Item { Path = p, Name = IOPath.GetFileNameWithoutExtension(p), Project = true, Side = "", Group = "Projetos" }; try { Project q = Project.FromJson(File.ReadAllText(p, Encoding.UTF8), p); i.Side = U.Short(q.Duration); i.Pic = First(q); } catch (Exception e) { Log.Write("capa do projeto", e); } return i;
        }
        public void Fill()
        {
            int n = ++scan; Item open = null; if (win.Working) open = new Item { Path = win.Ed.FilePath ?? "", Name = win.Ed.FilePath == null ? "Projeto sem nome" : IOPath.GetFileNameWithoutExtension(win.Ed.FilePath), Project = true, Open = true, Side = win.Ed.Dirty ? "não salvo" : U.Short(win.Ed.P.Duration), Pic = First(win.Ed.P), Group = "Aberto agora" }; go.Content = open != null ? "Voltar ao projeto" : "Escolher um vídeo"; AutomationProperties.SetName(go, (string)go.Content);
            List<string> pr = win.S.Recent.Where(x => open == null || !x.Equals(open.Path, StringComparison.OrdinalIgnoreCase)).ToList(); string folder = ClipFolder(win.S); ThreadPool.QueueUserWorkItem(delegate
            {
                // primeiro o que cabe na janela, para abrir na hora; o resto entra na fila logo depois
                List<string> all = pr.Where(File.Exists).ToList(); int fit = open == null ? 6 : 5; foreach (int take in all.Count > fit ? new[] { fit, all.Count } : new[] { all.Count })
                {
                    List<Item> l = new List<Item>(); try { l = all.Take(take).Select(Read).ToList(); if (open != null) l.Insert(0, open); if (take == all.Count) l.AddRange(Clips.Scan(folder).Take(Math.Max(4, 12 - l.Count)).Select(c => new Item { Path = c.Path, Pic = c.Path, Name = c.Game == "Tela" ? c.Name : c.Game, Side = Clips.When(c.When), Group = "Clipes do Recorder" })); } catch (Exception e) { Log.Write("início", e); }
                    Dispatcher.BeginInvoke(new Action(delegate { if (n == scan && IsVisible) Show_(l); /* se a edição já abriu, a tela inicial não mexe mais na janela */ }));
                }
            });
        }
        void Show_(List<Item> l)
        {
            acts.Visibility = giant.Visibility = Visibility.Visible; if (!came) { came = true; giant.Entrar(); } win.Marca = false; string g = null; List<Button> b = new List<Button>(); foreach (Item i in l) { b.Add(Cell(i, i.Group != g, g != null)); g = i.Group; } cells.Set(b); Fit();
        }
        void Pic(string p, int w, int h, Action<BitmapSource> got) { ThreadPool.QueueUserWorkItem(delegate { BitmapSource x = null; try { Com.InitThread(); x = Cover.Of(p, w, h); } catch (Exception e) { Log.Write("capa", e); } if (x != null) Dispatcher.BeginInvoke(new Action(delegate { got(x); }), DispatcherPriority.Background); }); }
        /// <param name="head">o primeiro de cada grupo leva o nome do grupo em cima</param>
        Button Cell(Item i, bool head, bool gap)
        {
            Image im = new Image { Stretch = Stretch.UniformToFill, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; Grid g = new Grid { Height = 136 }, st = new Grid(); st.Children.Add(im); Border ring = new Border { BorderThickness = new Thickness(i.Open ? 3 : 2), BorderBrush = Brushes.White, CornerRadius = new CornerRadius(6), Visibility = i.Open ? Visibility.Visible : Visibility.Hidden }; g.Children.Add(U.Box(null, "Raise", 6, new Thickness(0))); g.Children.Add(st); g.Children.Add(ring); g.SizeChanged += delegate { st.Clip = new RectangleGeometry(new Rect(0, 0, g.ActualWidth, g.ActualHeight), 6, 6); };
            TextBlock t = U.T(i.Name, 14, "Text"), w = U.T(i.Side, 14, "Mut"), top = U.T(head ? i.Group : " ", 14, i.Open ? "Text" : "Mut"); foreach (TextBlock x in new[] { t, w, top }) { x.TextWrapping = TextWrapping.NoWrap; x.TextTrimming = TextTrimming.CharacterEllipsis; } w.Margin = new Thickness(8, 0, 0, 0); top.Margin = new Thickness(0, 0, 0, 9); DockPanel d = new DockPanel { Margin = new Thickness(0, 7, 0, 0) }; DockPanel.SetDock(w, Dock.Right); d.Children.Add(w); d.Children.Add(t);
            Button b = U.Btn("", () => { if (i.Open) win.Resume(); else win.OpenFiles(new[] { i.Path }); }, "Bare"); b.Content = U.V(top, g, d); b.HorizontalContentAlignment = HorizontalAlignment.Stretch; b.Margin = new Thickness(head && gap ? 22 : 0, 0, 14, 0); if (i.Pic != null) b.Tag = new Action(() => Pic(i.Pic, 480, 270, s => im.Source = s)); if (i.Project && !i.Open) b.ContextMenu = U.Menu(U.Item("Mostrar na pasta", null, () => MainWindow.Reveal(i.Path)), U.Item("Tirar desta lista", null, () => { win.S.Recent.Remove(i.Path); win.S.Save(); Fill(); })); if (i.Path != "") b.ToolTip = i.Path; AutomationProperties.SetName(b, (i.Open ? "Voltar para " : "Abrir ") + i.Name); Action<bool> on = v => ring.Visibility = v || i.Open ? Visibility.Visible : Visibility.Hidden; b.MouseEnter += delegate { on(true); }; b.MouseLeave += delegate { on(b.IsKeyboardFocused); }; b.GotKeyboardFocus += delegate { on(true); }; b.LostKeyboardFocus += delegate { on(b.IsMouseOver); }; return b;
        }
    }

    /// <summary>Fileira que rola para o lado, com a roda do mouse, as setas das pontas ou o teclado. A capa de cada item só é buscada quando ele chega perto da vista.</summary>
    public sealed class Fileira : Grid
    {
        const double Lado = 36; readonly StackPanel row = new StackPanel { Orientation = Orientation.Horizontal }; readonly ScrollViewer sv; readonly Button back, next; double want; bool going; TimeSpan at; public int Count { get { return row.Children.Count; } } public double Offset { get { return sv.HorizontalOffset; } } public double Rest { get { return sv.ScrollableWidth; } }
        public Fileira()
        {
            sv = new ScrollViewer { Content = row, HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false, CanContentScroll = false, PanningMode = PanningMode.HorizontalOnly }; row.Margin = new Thickness(Lado, 0, Lado - 14, 0); Children.Add(sv); back = Arrow("\uE76B", "Projetos anteriores", -1); next = Arrow("\uE76C", "Mais projetos", 1);
            sv.ScrollChanged += delegate { if (!going) want = sv.HorizontalOffset; Edges(); }; SizeChanged += delegate { Lay(); }; PreviewMouseWheel += (o, e) => { if (sv.ScrollableWidth < 1) return; Go(want - e.Delta * 1.5); e.Handled = true; }; Unloaded += delegate { Stop(); };
        }
        Button Arrow(string g, string name, int dir)
        {
            Button b = U.Icon(g, name, () => Page(dir)); b.Width = b.Height = 44; b.FontSize = 15; b.VerticalAlignment = VerticalAlignment.Top; b.Margin = new Thickness(12, 74, 12, 0); b.HorizontalAlignment = dir < 0 ? HorizontalAlignment.Left : HorizontalAlignment.Right; b.SetResourceReference(Control.BackgroundProperty, "Pop"); b.Visibility = Visibility.Collapsed; Children.Add(b); return b;
        }
        public void Page(int dir) { Go(want + dir * Math.Max(200, sv.ViewportWidth * .8)); }
        public void Set(List<Button> l) { double keep = sv.HorizontalOffset; row.Children.Clear(); foreach (Button b in l) row.Children.Add(b); Lay(); sv.ScrollToHorizontalOffset(keep); }
        /// <summary>Quando não cabe tudo, o último da vista aparece cortado: é o convite para rolar.</summary>
        void Lay() { double w = ActualWidth - Lado * 2 + 14; foreach (Button b in row.Children) w -= b.Margin.Left; if (w < 100) return; int n = w < 1040 ? 4 : w < 1800 ? 5 : 7; double c = Math.Floor(w / (Count > n ? n + .38 : n)); foreach (Button b in row.Children) b.Width = c - 14; Dispatcher.BeginInvoke(new Action(Edges), DispatcherPriority.Loaded); }
        void Edges()
        {
            double a = sv.HorizontalOffset, r = sv.ScrollableWidth - a, w = sv.ViewportWidth; back.Visibility = a > 4 ? Visibility.Visible : Visibility.Collapsed; next.Visibility = r > 4 ? Visibility.Visible : Visibility.Collapsed;
            if (w > 100) { double e = Math.Min(.2, 110 / w); LinearGradientBrush m = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) }; Color on = Colors.Black, off = Color.FromArgb(40, 0, 0, 0); m.GradientStops.Add(new GradientStop(a > 4 ? off : on, 0)); m.GradientStops.Add(new GradientStop(on, e)); m.GradientStops.Add(new GradientStop(on, 1 - e)); m.GradientStops.Add(new GradientStop(r > 4 ? off : on, 1)); m.Freeze(); sv.OpacityMask = a > 4 || r > 4 ? m : null; }
            double x = 0; foreach (Button b in row.Children) { double q = b.Width + 14 + b.Margin.Left; if (b.Tag is Action && x < a + w + 500 && x + q > a - 500) { Action go = (Action)b.Tag; b.Tag = null; go(); } x += q; }
        }
        void Go(double x) { want = Math.Max(0, Math.Min(sv.ScrollableWidth, x)); if (!SystemParameters.ClientAreaAnimation || !IsVisible) { sv.ScrollToHorizontalOffset(want); return; } if (going) return; going = true; at = TimeSpan.Zero; CompositionTarget.Rendering += Step; }
        void Stop() { if (!going) return; going = false; CompositionTarget.Rendering -= Step; }
        void Step(object o, EventArgs e) { TimeSpan t = ((RenderingEventArgs)e).RenderingTime; if (t == at) return; double dt = at == TimeSpan.Zero ? .006 : Math.Min(.05, (t - at).TotalSeconds), x = sv.HorizontalOffset, d = want - x; at = t; if (Math.Abs(d) < .6) { sv.ScrollToHorizontalOffset(want); Stop(); return; } sv.ScrollToHorizontalOffset(x + d * (1 - Math.Exp(-dt * 13))); }
    }
}

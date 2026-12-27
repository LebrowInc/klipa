// Tela inicial do Editor, em vidro: começar um vídeo, os projetos e os clipes do Recorder. O projeto aberto vira a barra de baixo; nunca é o fundo da tela.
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
        sealed class Item { public string Path, Name, Pic, Side, Group; public bool Project; }
        const double M = 36; readonly MainWindow win; readonly Luzes luz = new Luzes(); readonly Letreiro big = new Letreiro(); readonly Grid inicio = new Grid(), lista = new Grid { Visibility = Visibility.Collapsed }; readonly Vidro start = new Vidro(), bar = new Vidro { Raio = 36 }, busca = new Vidro { Raio = 32 }; readonly List<Vidro> cards = new List<Vidro>(); readonly List<Border> shapes = new List<Border>(); readonly List<TextBlock> notes = new List<TextBlock>(); readonly Fileira cells = new Fileira(); readonly TextBlock lead, drop, by = U.T("Criado por " + Logo.Autor, 14, "Mut"), barName, barSide, count, none; readonly Button find; readonly RadioButton[] abas; readonly TextBox word; readonly ScrollViewer sv; readonly Grade all = new Grade(); readonly Image face = new Image { Stretch = Stretch.UniformToFill }; string faceOf; int scan, tab; bool over; List<Item> projects = new List<Item>(), clips = new List<Item>();
        /// <summary>Nome, uso, largura, altura e o tamanho do desenho no cartão.</summary>
        static readonly object[][] Formatos = { new object[] { "Horizontal", "YouTube", "16:9", 1920, 1080, 190.0, 107.0, 282.0 }, new object[] { "Vertical", "TikTok", "9:16", 1080, 1920, 82.0, 146.0, 178.0 }, new object[] { "Quadrado", "Feed", "1:1", 1080, 1080, 124.0, 124.0, 188.0 }, new object[] { "Retrato", "Instagram", "4:5", 1080, 1350, 112.0, 140.0, 188.0 } };
        public Home(MainWindow w)
        {
            win = w; SetResourceReference(BackgroundProperty, "Bg"); Children.Add(luz); luz.Mostrar("ligada"); Children.Add(big); Children.Add(inicio); Children.Add(lista);
            // ---- começar ----
            lead = U.T("Comece com\num vídeo", 34, "Text"); lead.VerticalAlignment = VerticalAlignment.Top; Button go = U.Btn("Escolher vídeo", win.ImportDialog, "Pill"); drop = U.T("ou solte aqui", 15, "Mut"); drop.TextWrapping = TextWrapping.NoWrap; drop.VerticalAlignment = VerticalAlignment.Center; drop.Margin = new Thickness(18, 0, 0, 0); StackPanel low = U.H(0, go, drop); low.VerticalAlignment = VerticalAlignment.Bottom; Grid sg = new Grid(); sg.Children.Add(lead); sg.Children.Add(low); start.Child = sg; inicio.Children.Add(start);
            foreach (object[] f in Formatos)
            {
                object[] q = f; Vidro v = new Vidro(); TextBlock n = U.T((string)f[0], 18, "Text"), t = U.T("", 14, "Mut"); n.TextWrapping = t.TextWrapping = TextWrapping.NoWrap; Border sh = new Border { Opacity = .85, BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(11), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; sh.SetResourceReference(Border.BorderBrushProperty, "Text"); StackPanel tx = U.V(n, t); DockPanel d = new DockPanel(); DockPanel.SetDock(tx, Dock.Bottom); d.Children.Add(tx); d.Children.Add(sh); v.Child = d; cards.Add(v); shapes.Add(sh); notes.Add(t); Button b = v.Botao("Novo vídeo " + ((string)f[0]).ToLower() + ", " + f[2], () => win.StartWith((int)q[3], (int)q[4])); inicio.Children.Add(b);
            }
            cells.VerticalAlignment = VerticalAlignment.Bottom; inicio.Children.Add(cells); find = U.IconText("\uE721", "Buscar", delegate { Ir(1); word.Focus(); }, "Quiet"); find.Height = 36; find.FontSize = 15; find.HorizontalAlignment = HorizontalAlignment.Right; find.VerticalAlignment = VerticalAlignment.Bottom; find.SetResourceReference(Control.ForegroundProperty, "Mut"); inicio.Children.Add(find);
            // ---- o projeto aberto ----
            Border round = new Border { Width = 56, Height = 56, CornerRadius = new CornerRadius(28), Background = Dobra.G(0, 0, 1, 1, 0, "#3A3D45", 1, "#121317"), Child = face, Margin = new Thickness(8, 0, 18, 0), Clip = new EllipseGeometry(new Point(28, 28), 28, 28) }; barName = U.T("", 22, "Text"); barSide = U.T("", 15, "Mut"); foreach (TextBlock x in new[] { barName, barSide }) { x.TextWrapping = TextWrapping.NoWrap; x.TextTrimming = TextTrimming.CharacterEllipsis; x.VerticalAlignment = VerticalAlignment.Center; } barSide.Margin = new Thickness(18, 2, 18, 0); TextBlock ar = U.Glyph("\uE72A", 17); ar.HorizontalAlignment = HorizontalAlignment.Center; Border arrow = new Border { Width = 56, Height = 56, CornerRadius = new CornerRadius(28), Child = ar, Margin = new Thickness(0, 0, 8, 0) }; arrow.SetResourceReference(Border.BackgroundProperty, "Acc"); ar.SetResourceReference(TextBlock.ForegroundProperty, "AccText"); DockPanel line = new DockPanel { LastChildFill = false }; DockPanel.SetDock(arrow, Dock.Right); line.Children.Add(arrow); line.Children.Add(round); line.Children.Add(barName); line.Children.Add(barSide); bar.Child = line; inicio.Children.Add(bar.Botao("Voltar ao projeto", win.Resume));
            // ---- todos os projetos, ou todos os clipes ----
            word = new TextBox { Background = Brushes.Transparent, FontSize = 19, Padding = new Thickness(0), VerticalContentAlignment = VerticalAlignment.Center }; AutomationProperties.SetName(word, "Buscar"); word.TextChanged += delegate { Lista(); }; count = U.T("", 15, "Mut"); count.VerticalAlignment = VerticalAlignment.Center; count.Margin = new Thickness(16, 0, 26, 0); TextBlock lupa = U.Glyph("\uE721", 18); lupa.Margin = new Thickness(26, 0, 14, 0); DockPanel bl = new DockPanel(); DockPanel.SetDock(count, Dock.Right); bl.Children.Add(count); bl.Children.Add(lupa); bl.Children.Add(word); busca.Child = bl; lista.Children.Add(busca); all.Margin = new Thickness(M, 10, M, 36); sv = U.Scroll(all); lista.Children.Insert(0, sv); Topo.Some(sv, 0, 26); sv.ScrollChanged += delegate { Ver(); }; none = U.T("", 17, "Mut"); none.HorizontalAlignment = HorizontalAlignment.Center; none.VerticalAlignment = VerticalAlignment.Center; lista.Children.Add(none);
            by.HorizontalAlignment = HorizontalAlignment.Left; by.VerticalAlignment = VerticalAlignment.Top; by.Margin = new Thickness(M, 36, 0, 0); Children.Add(by); Button open = U.Btn("Abrir projeto", win.OpenDialog, "Pill"); open.Height = 46; open.FontSize = 15; Children.Add(Topo.Menu(new[] { "Início", "Projetos", "Clipes" }, 0, Ir, open, out abas));
            AllowDrop = true; DragEnter += (o, e) => Hold(e); DragOver += (o, e) => Hold(e); DragLeave += (o, e) => { Point p = e.GetPosition(this); if (p.X <= 1 || p.Y <= 1 || p.X >= ActualWidth - 1 || p.Y >= ActualHeight - 1) Calm(); }; Drop += (o, e) => { string[] f = e.Data.GetData(DataFormats.FileDrop) as string[]; Calm(); if (f != null) win.OpenFiles(f); e.Handled = true; }; IsVisibleChanged += delegate { if (IsVisible) { Ir(0); Fill(); } }; SizeChanged += delegate { Fit(); };
        }
        void Hold(DragEventArgs e) { bool ok = e.Data.GetDataPresent(DataFormats.FileDrop); e.Effects = ok ? DragDropEffects.Copy : DragDropEffects.None; e.Handled = true; if (ok) Excite(); }
        /// <summary>Arquivo em cima da janela: o cartão de começar se acende.</summary>
        public void Excite() { if (over) return; over = true; Ir(0); start.Aceso = start.Marcado = true; drop.Text = "Pode soltar"; drop.Visibility = Visibility.Visible; drop.SetResourceReference(TextBlock.ForegroundProperty, "Text"); }
        public void Calm() { if (!over) return; over = false; start.Aceso = start.Marcado = false; drop.Text = "ou solte aqui"; drop.SetResourceReference(TextBlock.ForegroundProperty, "Mut"); Fit(); }
        /// <summary>0 é o começo, 1 os projetos, 2 os clipes do Recorder.</summary>
        public void Ir(int t) { abas[t].IsChecked = true; if (t == tab) return; tab = t; inicio.Visibility = t == 0 ? Visibility.Visible : Visibility.Collapsed; lista.Visibility = t > 0 ? Visibility.Visible : Visibility.Collapsed; if (word.Text != "") word.Text = ""; else if (t > 0) Lista(); sv.ScrollToTop(); Fit(); }
        void Fit()
        {
            double w = ActualWidth, h = ActualHeight; if (w < 50 || h < 50) return; by.Visibility = w > 820 ? Visibility.Visible : Visibility.Collapsed; if (tab > 0)
            {
                string t = tab == 1 ? "Projetos" : "Clipes"; double z = Math.Min(big.Cabe(t, w * .15, w - 2 * M - 60), h * .3), top = 76 + 18 + z * .56; busca.Por(M, top, w - 2 * M, 64); big.Por(t, z, w / 2, top + z * .13, w, busca); sv.Margin = new Thickness(0, top + 64 + 10, 0, 0); none.Margin = new Thickness(0, top + 64, 0, 0); return;
            }
            bool on = win.Working, strip = cells.Count > 0; double pic = Math.Max(96, Math.Min(220, Math.Min(h * .17, ((w - 2 * M) / 5 - 16) * .5625))), foot = 24, barY = h - foot - 72, base_ = on ? barY - 18 : h - foot, row = strip ? pic + 46 : 0, free = base_ - row - (strip ? 24 : 0) - 76;
            double ch = Math.Max(168, Math.Min(320, free * .56)), size = Math.Max(60, Math.Min(big.Cabe("Novo vídeo", w * .164, w - 2 * M - 60), (free - ch - 14) / .56)), up = size * .56, rest = Math.Max(0, free - ch - up), y = 76 + up + rest * (strip || on ? .66 : .42), k = (w - 2 * M - 64) / 1304, x = M; bar.Fora.Visibility = on ? Visibility.Visible : Visibility.Collapsed; if (on) { bar.Por(M, barY, w - 2 * M, 72); barName.MaxWidth = w * .45; }
            cells.Visibility = find.Visibility = strip ? Visibility.Visible : Visibility.Collapsed; cells.Alto = pic; cells.Margin = new Thickness(0, 0, 0, h - base_); find.Margin = new Thickness(0, 0, M - 14, h - base_ + pic + 8);
            double c0 = Math.Round(468 * k); start.Por(x, y, c0, ch); x += c0 + 16; double pad = ch > 230 && k > .8 ? 30 : 22; ((Grid)start.Child).Margin = new Thickness(pad, pad - 3, pad, pad); lead.FontSize = Math.Max(23, Math.Min(36, ch * .125)); lead.LineHeight = lead.FontSize * 1.1; if (!over) drop.Visibility = c0 - 2 * pad > 280 ? Visibility.Visible : Visibility.Collapsed;
            double fit = 1.2; for (int i = 0; i < 4; i++) fit = Math.Min(fit, Math.Min(((double)Formatos[i][7] * k - 2 * (k > .8 ? 24 : 16)) / (double)Formatos[i][5], (ch - 122) / 146)); fit = Math.Max(.3, fit); for (int i = 0; i < 4; i++) { double cw = i == 3 ? w - M - x : Math.Round((double)Formatos[i][7] * k); cards[i].Por(x, y, cw, ch); x += cw + 16; double q = k > .8 ? 24 : 16; ((DockPanel)cards[i].Child).Margin = new Thickness(q, 16, 4, 20); shapes[i].Margin = new Thickness(0, 0, q - 4, 8); shapes[i].Width = (double)Formatos[i][5] * fit; shapes[i].Height = (double)Formatos[i][6] * fit; notes[i].Text = cw > 150 ? Formatos[i][1] + ", " + Formatos[i][2] : (string)Formatos[i][2]; }
            big.Por("Novo vídeo", size, w / 2, y + size * .13, w, new[] { start }.Concat(cards).ToArray());
        }

        // ---- os projetos e, no espaço que sobrar, os clipes do Recorder ----
        internal static string ClipFolder(Settings s) { try { string f = IOPath.Combine(Log.Dir, "gravador.json"); if (File.Exists(f)) { Settings r = new JavaScriptSerializer().Deserialize<Settings>(File.ReadAllText(f, Encoding.UTF8)); if (!string.IsNullOrEmpty(r.ClipFolder)) return r.ClipFolder; } } catch (Exception e) { Log.Write("pasta do Recorder", e); } return s.ClipFolder; }
        static string First(Project q) { Clip c = q.Main.Clips.OrderBy(x => x.Start).Concat(q.All).FirstOrDefault(x => x.Pic && x.HasFile && File.Exists(x.Path)); return c == null ? null : c.Path; }
        static Item Read(string p)
        {
            Item i = new Item { Path = p, Name = IOPath.GetFileNameWithoutExtension(p), Project = true, Side = "", Group = "Projetos" }; try { i.Side = Clips.When(File.GetLastWriteTime(p)); Project q = Project.FromJson(File.ReadAllText(p, Encoding.UTF8), p); i.Pic = First(q); } catch (Exception e) { Log.Write("capa do projeto", e); } return i;
        }
        public void Fill()
        {
            int n = ++scan; string mine = win.Working ? win.Ed.FilePath ?? "" : null; if (mine != null)
            {
                barName.Text = mine == "" ? "Projeto sem nome" : IOPath.GetFileNameWithoutExtension(mine); barSide.Text = "Aberto agora, " + (win.Ed.Dirty ? "não salvo" : U.Short(win.Ed.P.Duration)); string pic = First(win.Ed.P); if (pic != faceOf) { faceOf = pic; face.Source = null; if (pic != null) Pic(pic, 160, 160, s => { if (faceOf == pic) face.Source = s; }); }
            }
            List<string> pr = win.S.Recent.Where(x => mine == null || !x.Equals(mine, StringComparison.OrdinalIgnoreCase)).ToList(); string folder = ClipFolder(win.S); ThreadPool.QueueUserWorkItem(delegate
            {
                // primeiro o que cabe na janela, para abrir na hora; o resto entra na fila logo depois
                List<string> has = pr.Where(File.Exists).ToList(); foreach (int take in has.Count > 6 ? new[] { 6, has.Count } : new[] { has.Count })
                {
                    List<Item> l = new List<Item>(), c = null; try { l = has.Take(take).Select(Read).ToList(); if (take == has.Count) c = Clips.Scan(folder).Take(400).Select(x => new Item { Path = x.Path, Pic = x.Path, Name = x.Game == "Tela" ? x.Name : x.Game, Side = Clips.When(x.When), Group = "Clipes do Recorder" }).ToList(); } catch (Exception e) { Log.Write("início", e); }
                    Dispatcher.BeginInvoke(new Action(delegate { if (n != scan || !IsVisible) return; /* se a edição já abriu, a tela inicial não mexe mais na janela */ projects = l; if (c != null) clips = c; List<Button> b = new List<Button>(); string g = null; foreach (Item i in l.Concat(c == null ? new List<Item>() : c.Take(Math.Max(4, 12 - l.Count)).ToList())) { b.Add(Cell(i, i.Group != g ? i.Group : " ", g != null && i.Group != g)); g = i.Group; } cells.Set(b); Fit(); if (tab > 0) Lista(); }));
                }
            });
        }
        /// <summary>A página com todos: filtra pelo que a pessoa escreve.</summary>
        void Lista()
        {
            if (tab == 0) return; List<Item> l = tab == 1 ? projects : clips; string q = word.Text.Trim(); List<Item> f = q == "" ? l : l.Where(i => System.Globalization.CultureInfo.CurrentCulture.CompareInfo.IndexOf(i.Name, q, System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace) >= 0).ToList(); all.Children.Clear(); foreach (Item i in f) all.Children.Add(Cell(i, null, false)); string what = tab == 1 ? "projeto" : "clipe"; count.Text = f.Count == 0 ? "" : f.Count + " " + what + (f.Count == 1 ? "" : "s"); none.Text = f.Count > 0 ? "" : q != "" ? "Nada com esse nome" : "Nenhum " + what + " ainda"; Dispatcher.BeginInvoke(new Action(Ver), DispatcherPriority.Loaded);
        }
        /// <summary>Só busca a capa de quem está perto da vista.</summary>
        void Ver() { for (int i = 0; i < all.Children.Count; i++) { Button b = (Button)all.Children[i]; Rect r = all.Slot(i, all.ActualWidth); if (b.Tag is Action && r.Bottom > sv.VerticalOffset - 400 && r.Top < sv.VerticalOffset + sv.ViewportHeight + 400) { Action go = (Action)b.Tag; b.Tag = null; go(); } } }
        void Pic(string p, int w, int h, Action<BitmapSource> got) { ThreadPool.QueueUserWorkItem(delegate { BitmapSource x = null; try { Com.InitThread(); x = Cover.Of(p, w, h); } catch (Exception e) { Log.Write("capa", e); } if (x != null) Dispatcher.BeginInvoke(new Action(delegate { got(x); }), DispatcherPriority.Background); }); }
        /// <param name="head">o primeiro de cada grupo leva o nome do grupo em cima; nulo numa lista só de um tipo</param>
        Button Cell(Item i, string head, bool gap)
        {
            Image im = new Image(); Border aro; Grid g = Quadro.Novo(im, i.Name, i.Side, 24, 16, out aro); Button b = U.Btn("", () => win.OpenFiles(new[] { i.Path }), "Bare"); if (head == null) b.Content = g; else { TextBlock top = U.T(head, 23, "Text"); top.TextWrapping = TextWrapping.NoWrap; top.Height = 46; top.IsHitTestVisible = false; DockPanel d = new DockPanel(); DockPanel.SetDock(top, Dock.Top); d.Children.Add(top); d.Children.Add(g); b.Content = d; } b.HorizontalContentAlignment = HorizontalAlignment.Stretch; b.VerticalContentAlignment = VerticalAlignment.Stretch; b.Margin = head == null ? new Thickness(0) : new Thickness(gap ? 22 : 0, 0, 16, 0); Quadro.Toque(b, aro);
            if (i.Pic != null) b.Tag = new Action(() => Pic(i.Pic, 640, 360, s => im.Source = s)); if (i.Project) b.ContextMenu = U.Menu(U.Item("Mostrar na pasta", null, () => MainWindow.Reveal(i.Path)), U.Item("Remover da lista", null, () => { win.S.Recent.Remove(i.Path); win.S.Save(); Fill(); })); b.ToolTip = i.Path; AutomationProperties.SetName(b, "Abrir " + i.Name); return b;
        }
    }

    /// <summary>Capas iguais em colunas, de cima para baixo.</summary>
    public sealed class Grade : Panel
    {
        const double Gap = 16; public Rect Slot(int i, double w) { int n = Math.Max(2, (int)((w + Gap) / (270 + Gap))); double c = Math.Max(10, (w - Gap * (n - 1)) / n), h = c * 9 / 16; return new Rect(i % n * (c + Gap), i / n * (h + Gap), c, h); }
        protected override Size MeasureOverride(Size a) { double w = double.IsInfinity(a.Width) ? 900 : a.Width, h = 0; for (int i = 0; i < Children.Count; i++) { Rect r = Slot(i, w); Children[i].Measure(r.Size); h = r.Bottom; } return new Size(w, h); }
        protected override Size ArrangeOverride(Size a) { for (int i = 0; i < Children.Count; i++) Children[i].Arrange(Slot(i, a.Width)); return a; }
    }

    /// <summary>Fileira que rola para o lado, com a roda do mouse, as setas das pontas ou o teclado. A capa de cada item só é buscada quando ele chega perto da vista.</summary>
    public sealed class Fileira : Grid
    {
        const double Lado = 36; readonly StackPanel row = new StackPanel { Orientation = Orientation.Horizontal }; readonly ScrollViewer sv; readonly Button back, next; double want; bool going; TimeSpan at; double alto = 136; /// <summary>Altura das capas.</summary>
        public double Alto { get { return alto; } set { if (Math.Abs(alto - value) < .5) return; alto = value; Lay(); } } public int Count { get { return row.Children.Count; } } public double Offset { get { return sv.HorizontalOffset; } } public double Rest { get { return sv.ScrollableWidth; } }
        public Fileira()
        {
            sv = new ScrollViewer { Content = row, HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false, CanContentScroll = false, PanningMode = PanningMode.HorizontalOnly }; row.Margin = new Thickness(Lado, 0, Lado - 16, 0); Children.Add(sv); back = Arrow("\uE76B", "Projetos anteriores", -1); next = Arrow("\uE76C", "Mais projetos", 1);
            sv.ScrollChanged += delegate { if (!going) want = sv.HorizontalOffset; Edges(); }; SizeChanged += delegate { Lay(); }; PreviewMouseWheel += (o, e) => { if (sv.ScrollableWidth < 1) return; Go(want - e.Delta * 1.5); e.Handled = true; }; Unloaded += delegate { Stop(); };
        }
        Button Arrow(string g, string name, int dir)
        {
            Button b = U.Icon(g, name, () => Page(dir)); b.Width = b.Height = 44; b.FontSize = 15; b.VerticalAlignment = VerticalAlignment.Top; b.Margin = new Thickness(12, 0, 12, 0); b.HorizontalAlignment = dir < 0 ? HorizontalAlignment.Left : HorizontalAlignment.Right; b.SetResourceReference(Control.BackgroundProperty, "Pop"); b.Visibility = Visibility.Collapsed; Children.Add(b); return b;
        }
        public void Page(int dir) { Go(want + dir * Math.Max(200, sv.ViewportWidth * .8)); }
        public void Set(List<Button> l) { double keep = sv.HorizontalOffset; row.Children.Clear(); foreach (Button b in l) row.Children.Add(b); Lay(); sv.ScrollToHorizontalOffset(keep); }
        /// <summary>Quando não cabe tudo, o último da vista aparece cortado: é o convite para rolar.</summary>
        void Lay() { double w = ActualWidth - Lado * 2 + 16; foreach (Button b in row.Children) w -= b.Margin.Left; if (w < 100) return; int n = w < 1040 ? 4 : w < 1800 ? 5 : 7; double c = Math.Floor(w / (Count > n ? n + .38 : n)); foreach (Button b in row.Children) { b.Width = c - 16; b.Height = alto + 46; } back.Margin = next.Margin = new Thickness(12, 46 + alto / 2 - 22, 12, 0); Dispatcher.BeginInvoke(new Action(Edges), DispatcherPriority.Loaded); }
        void Edges()
        {
            double a = sv.HorizontalOffset, r = sv.ScrollableWidth - a, w = sv.ViewportWidth; back.Visibility = a > 4 ? Visibility.Visible : Visibility.Collapsed; next.Visibility = r > 4 ? Visibility.Visible : Visibility.Collapsed;
            if (w > 100) { double e = Math.Min(.2, 110 / w); LinearGradientBrush m = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) }; Color on = Colors.Black, off = Color.FromArgb(40, 0, 0, 0); m.GradientStops.Add(new GradientStop(a > 4 ? off : on, 0)); m.GradientStops.Add(new GradientStop(on, e)); m.GradientStops.Add(new GradientStop(on, 1 - e)); m.GradientStops.Add(new GradientStop(r > 4 ? off : on, 1)); m.Freeze(); sv.OpacityMask = a > 4 || r > 4 ? m : null; }
            double x = 0; foreach (Button b in row.Children) { double q = b.Width + 16 + b.Margin.Left; if (b.Tag is Action && x < a + w + 500 && x + q > a - 500) { Action go = (Action)b.Tag; b.Tag = null; go(); } x += q; }
        }
        void Go(double x) { want = Math.Max(0, Math.Min(sv.ScrollableWidth, x)); if (!SystemParameters.ClientAreaAnimation || !IsVisible) { sv.ScrollToHorizontalOffset(want); return; } if (going) return; going = true; at = TimeSpan.Zero; CompositionTarget.Rendering += Step; }
        void Stop() { if (!going) return; going = false; CompositionTarget.Rendering -= Step; }
        void Step(object o, EventArgs e) { TimeSpan t = ((RenderingEventArgs)e).RenderingTime; if (t == at) return; double dt = at == TimeSpan.Zero ? .006 : Math.Min(.05, (t - at).TotalSeconds), x = sv.HorizontalOffset, d = want - x; at = t; if (Math.Abs(d) < .6) { sv.ScrollToHorizontalOffset(want); Stop(); return; } sv.ScrollToHorizontalOffset(x + d * (1 - Math.Exp(-dt * 13))); }
    }
}

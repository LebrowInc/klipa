// Painel da esquerda: mídia, textos, músicas, filtros, efeitos e gravação.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Klipa
{
    public sealed class Library : DockPanel
    {
        readonly Editor ed; readonly MainWindow win; readonly Grid host = new Grid(); readonly StackPanel rail = new StackPanel(); string tab = "media"; readonly DispatcherTimer swatchTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) }; readonly List<LiveTile> live = new List<LiveTile>(); MediaPlayer song; int playing = -1; internal int Playing { get { return playing; } }
        static readonly string[][] Tabs = { new[] { "media", "\uE8B7", "Mídia" }, new[] { "text", "\uE8D2", "Textos" }, new[] { "cap", "\uE7F0", "Legendas" }, new[] { "cut", "\uE8AB", "Transições" }, new[] { "effect", "\uE945", "Efeitos" }, new[] { "filter", "\uE790", "Filtros" }, new[] { "shape", "\uE76D", "Formas" }, new[] { "music", "\uE8D6", "Sons" }, new[] { "rec", "\uE720", "Voz" } };

        public Library(Editor e, MainWindow w)
        {
            ed = e; win = w; ScrollViewer rs = new ScrollViewer { Content = rail, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden, Focusable = false }; StackPanel foot = U.V(Foot("\uE80F", "Início", win.GoHome), Clips.RecorderExe == null ? null : Foot("\uE7C8", "Gravar a tela", win.OpenRecorder)); foot.Margin = new Thickness(0, 8, 0, 6); DockPanel rd = new DockPanel(); SetDock(foot, Dock.Bottom); rd.Children.Add(foot); rd.Children.Add(rs); SizeChanged += delegate { foot.Visibility = ActualHeight < 358 ? Visibility.Collapsed : Visibility.Visible; }; Border r = new Border { Child = rd, Padding = new Thickness(26, 0, 0, 0), Background = Brushes.Transparent }; SetDock(r, Dock.Left); r.Width = 168; Children.Add(r); foreach (string[] t in Tabs) { string k = t[0]; RadioButton b = new RadioButton { Content = t[2], Style = (Style)Application.Current.FindResource("Word"), GroupName = "rail", IsChecked = k == tab }; b.Click += delegate { Show(k); if (k == "cap" && !Baixa.Has && !Baixa.Busy && !win.S.CapAsked) win.Caps.Offer(false); }; rail.Children.Add(b); }
            Border h = new Border { Child = host, Padding = new Thickness(6, 2, 2, 0), Background = Brushes.Transparent }; Children.Add(h); ed.TrialChanged += TrialBar; swatchTimer.Tick += delegate { swatchTimer.Stop(); Stills(); }; ed.FilterAdded += delegate(string id) { Show("filter"); ed.Try("filter", id); };
            ed.MediaChanged += delegate { if (tab == "media") Build(); }; ed.SelectionChanged += Ask; ed.TimeChanged += delegate { if (!ed.Player.Playing) Ask(); }; ed.Changed += Ask; IsVisibleChanged += delegate { Ask(); }; Proxy.Changed += p => Dispatcher.BeginInvoke(new Action(delegate { TextBlock t; float v = Proxy.Progress(p); if (tab != "media" || !tags.TryGetValue(p, out t)) return; if (v >= 0) t.Text = Getting(v); else Build(); }), DispatcherPriority.Background); ed.FileChanged += delegate { if (book == ed.Opened) return; book = ed.Opened; if (!shelfOpen) return; shelfOpen = false; if (tab == "media") Build(); }; Previews.Changed += delegate { Dispatcher.BeginInvoke(new Action(FillThumbs), DispatcherPriority.Background); };
            AllowDrop = true; DragOver += (o, a) => { a.Effects = a.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None; a.Handled = true; }; base.Drop += (o, a) => { string[] f = a.Data.GetData(DataFormats.FileDrop) as string[]; if (f != null) { string srt = f.FirstOrDefault(Legendador.IsCaps); f = f.Where(x => !Legendador.IsCaps(x)).ToArray(); if (f.Length > 0) ed.Fetch(f, l => { if (l.Count > 0) Show("media"); }); if (srt != null) win.Caps.Import(srt); } a.Handled = true; }; Build();
        }
        public void Show(string k) { ed.EndTrial(); tab = k; for (int i = 0; i < Tabs.Length; i++) ((RadioButton)rail.Children[i]).IsChecked = Tabs[i][0] == k; StopSong(); Build(); }
        static Button Foot(string g, string s, Action a) { Button b = U.IconText(g, s, a, "Quiet"); b.HorizontalAlignment = HorizontalAlignment.Left; b.Padding = new Thickness(10, 0, 10, 0); b.Margin = new Thickness(-10, 0, 0, 0); b.SetResourceReference(Control.ForegroundProperty, "Mut"); return b; }
        public string Current { get { return tab; } }
        /// <summary>No máximo desta largura, encostado à esquerda; em painel estreito, encolhe junto.</summary>
        internal static Grid Slim(UIElement e, double most) { Grid g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition { MaxWidth = most }); g.Children.Add(e); return g; }
        void Put(UIElement e) { host.Children.Clear(); host.Children.Add(e); }
        public void Build()
        {
            live.Clear(); todo.Clear(); thumbs.Clear(); tags.Clear(); if (tab != "rec") { win.Rec = null; } switch (tab) { case "media": Media(); break; case "text": Texts(); break; case "cap": Put(new CapPane(win)); break; case "music": Songs(); break; case "filter": case "effect": Effects(tab); break; case "cut": Cuts(); break; case "shape": Shapes(); break; case "rec": win.Rec = new RecordPane(ed, win); Grid rg = new Grid(); rg.ColumnDefinitions.Add(new ColumnDefinition { MaxWidth = 300 }); rg.Children.Add(win.Rec); Put(U.Scroll(rg)); break; }
        }
        internal static void Drag(FrameworkElement e, Func<string> data, Action click)
        {
            Point p = new Point(); bool down = false; e.PreviewMouseLeftButtonDown += (o, a) => { if (U.Find<ButtonBase>((DependencyObject)a.OriginalSource) != null && U.Find<ButtonBase>((DependencyObject)a.OriginalSource) != e) return; p = a.GetPosition(e); down = true; }; e.PreviewMouseMove += (o, a) => { if (!down || a.LeftButton != MouseButtonState.Pressed || (a.GetPosition(e) - p).Length < 6) return; down = false; DataObject d = new DataObject("klipa", data()); if (data().StartsWith("media|")) d.SetData(DataFormats.FileDrop, data().Split('|').Skip(1).ToArray()); e.ReleaseMouseCapture(); DragDrop.DoDragDrop(e, d, DragDropEffects.Copy); }; e.PreviewMouseLeftButtonUp += delegate { down = false; };
        }

        /// <summary>Largura fixa de cada miniatura: alargar o painel mostra mais colunas, nunca miniaturas maiores.</summary>
        const double Cell = 114;
        // ---- mídia ----
        readonly Dictionary<string, Image> thumbs = new Dictionary<string, Image>(); readonly Dictionary<string, TextBlock> tags = new Dictionary<string, TextBlock>(); static string Getting(float v) { return "preparando " + (int)(v * 100) + "%"; }
        void FillThumbs() { foreach (var t in thumbs) if (t.Value.Source == null) { MediaItem m = ed.P.Media.FirstOrDefault(x => x.Path == t.Key); if (m != null && m.Kind != MediaKind.Audio) t.Value.Source = Previews.GetStrip(m.Path, m.Kind, Math.Max(0.1, m.Dur)).Img.FirstOrDefault(x => x != null); } }
        void Media()
        {
            DockPanel d = new DockPanel(); Button add = U.IconText("\uE710", "Importar", win.ImportDialog, "Primary"); add.Height = 40; add.Margin = new Thickness(0, 0, 8, 12); Grid ag = new Grid(); ag.ColumnDefinitions.Add(new ColumnDefinition { MaxWidth = Cell * 2 }); ag.Children.Add(add); SetDock(ag, Dock.Top); d.Children.Add(ag);
            if (ed.P.Media.Count == 0) { TextBlock t = U.T("Solte seus vídeos aqui", 15, "Text"); t.FontWeight = FontWeights.Bold; StackPanel em = U.V(t); em.Width = Cell * 2 - 8; em.HorizontalAlignment = HorizontalAlignment.Left; em.Margin = new Thickness(0, 0, 0, 14); d.Children.Add(U.Scroll(U.V(em, Shelf()))); Put(d); return; }
            WrapPanel g = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
            foreach (MediaItem m in ed.P.Media)
            {
                MediaItem k = m; Grid box = new Grid { Height = 72, Width = Cell - 8 }; Image im = new Image { Stretch = Stretch.UniformToFill, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; Border fr = U.Box(im, m.Kind == MediaKind.Audio ? "Raise" : "Stage", 5, new Thickness(0)); fr.Clip = new RectangleGeometry(new Rect(0, 0, Cell - 8, 72), 5, 5); box.Children.Add(fr); if (m.Kind == MediaKind.Audio) { TextBlock q = U.Glyph("\uE8D6", 24); q.HorizontalAlignment = HorizontalAlignment.Center; box.Children.Add(q); } else thumbs[m.Path] = im; bool miss = !File.Exists(m.Path); float pr = Proxy.Progress(m.Path);
                string tag = miss ? "não encontrado" : pr >= 0 ? Getting(pr) : m.Kind == MediaKind.Image ? (m.Dur > 0 ? "GIF" : m.W + "×" + m.H) : U.Short(m.Dur); Border tg = new Border { Background = new SolidColorBrush(Color.FromArgb(170, 0, 0, 0)), CornerRadius = new CornerRadius(4), Padding = new Thickness(5, 1, 5, 2), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(4), Child = tags[m.Path] = new TextBlock { Text = tag, FontSize = 12, Foreground = Brushes.White } }; box.Children.Add(tg);
                Button plus = U.Icon("\uE710", "Adicionar à linha do tempo", () => ed.AddMedia(new[] { k }, k.Kind == MediaKind.Audio ? ed.Time : ed.P.Main.Clips.Count == 0 ? 0 : ed.P.Main.Clips.Max(c => c.End), null, false)); plus.Width = plus.Height = 26; plus.HorizontalAlignment = HorizontalAlignment.Right; plus.VerticalAlignment = VerticalAlignment.Top; plus.Margin = new Thickness(3); plus.SetResourceReference(BackgroundProperty, "Pop"); plus.Visibility = Visibility.Collapsed; box.Children.Add(plus);
                TextBlock nm = U.T(m.Name, 12, "Text"); nm.TextWrapping = TextWrapping.NoWrap; nm.TextTrimming = TextTrimming.CharacterEllipsis; nm.Margin = new Thickness(2, 4, 0, 0); StackPanel s = U.V(box, nm); s.Width = Cell - 8; s.Margin = new Thickness(0, 0, 8, 12); s.Background = Brushes.Transparent; s.Cursor = Cursors.Hand; s.ToolTip = m.Name + (m.W > 0 ? "\n" + m.W + "×" + m.H + (m.Fps > 0 ? ", " + m.Fps.ToString("0.##") + " qps" : "") + (m.Codec != "" ? ", " + m.Codec : "") : ""); s.MouseEnter += delegate { plus.Visibility = Visibility.Visible; }; s.MouseLeave += delegate { plus.Visibility = Visibility.Collapsed; };
                s.MouseLeftButtonDown += (o, a) => { if (a.ClickCount == 2 && U.Find<ButtonBase>((DependencyObject)a.OriginalSource) == null) plus.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)); }; Drag(s, () => "media|" + k.Path, null);
                s.ContextMenu = U.Menu(U.Item("Adicionar à linha do tempo", null, () => plus.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent))), U.Item("Sobrepor na agulha", null, () => ed.AddMedia(new[] { k }, ed.Time, null, true), k.Kind != MediaKind.Audio), k.Kind == MediaKind.Video ? U.Item("Criar versão leve", null, () => { Proxy.Make(k); Build(); }, !Proxy.Has(k.Path) && Proxy.Progress(k.Path) < 0 && !miss) : null, new Separator(), U.Item("Localizar arquivo…", null, () => win.Relocate(k)), U.Item("Mostrar na pasta", null, () => MainWindow.Reveal(k.Path), !miss), U.Item("Remover da lista", null, () => ed.RemoveMedia(k), !ed.P.All.Any(c => c.Path == k.Path))); g.Children.Add(s);
            }
            g.Margin = new Thickness(0, 0, 0, 8); d.Children.Add(U.Scroll(U.V(g, Shelf()))); Put(d); FillThumbs();
        }
        // ---- o que o Recorder gravou, pronto para usar ----
        List<ClipFile> shelf = new List<ClipFile>(); DateTime shelfAt; bool shelfBusy, shelfOpen; /* fechada em todo projeto novo: aberta, parecia que ele já vinha com arquivos */ int book; static readonly Dictionary<string, BitmapSource> covers = new Dictionary<string, BitmapSource>();
        void Rescan()
        {
            if (shelfBusy || (DateTime.UtcNow - shelfAt).TotalSeconds < 6) return; shelfBusy = true; string f = Home.ClipFolder(win.S); ThreadPool.QueueUserWorkItem(delegate
            {
                List<ClipFile> l = new List<ClipFile>(); try { l = Clips.Scan(f).Take(24).ToList(); } catch (Exception e) { Log.Write("clipes do Recorder", e); }
                Dispatcher.BeginInvoke(new Action(delegate { shelfBusy = false; shelfAt = DateTime.UtcNow; if (l.Select(x => x.Path).SequenceEqual(shelf.Select(x => x.Path))) return; shelf = l; if (tab == "media") Build(); }));
            });
        }
        UIElement Shelf()
        {
            Rescan(); List<ClipFile> l = shelf.Where(x => !ed.P.Media.Any(m => string.Equals(m.Path, x.Path, StringComparison.OrdinalIgnoreCase))).Take(8).ToList(); if (l.Count == 0) return null; TextBlock q = U.Glyph(shelfOpen ? "\uE70E" : "\uE70D", 11); q.Margin = new Thickness(8, 2, 0, 0); Button h = U.Btn("", () => { shelfOpen = !shelfOpen; Build(); }, "Quiet"); h.Content = U.H(0, U.T("Clipes do Recorder", 14, "Text"), q); h.HorizontalAlignment = HorizontalAlignment.Left; h.Margin = new Thickness(-12, 0, 0, 8); System.Windows.Automation.AutomationProperties.SetName(h, "Clipes do Recorder"); if (!shelfOpen) return h; WrapPanel g = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Left };
            foreach (ClipFile c in l)
            {
                ClipFile k = c; Image im = new Image { Stretch = Stretch.UniformToFill, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; Border fr = U.Box(im, "Raise", 5, new Thickness(0)); fr.Clip = new RectangleGeometry(new Rect(0, 0, Cell - 8, 72), 5, 5); Grid box = new Grid { Height = 72, Width = Cell - 8 }; box.Children.Add(fr); BitmapSource got; if (covers.TryGetValue(k.Path, out got)) im.Source = got; else ThreadPool.QueueUserWorkItem(delegate { BitmapSource x = null; try { Com.InitThread(); x = Cover.Of(k.Path, 224, 144); } catch (Exception e) { Log.Write("capa", e); } if (x != null) Dispatcher.BeginInvoke(new Action(delegate { covers[k.Path] = x; im.Source = x; }), DispatcherPriority.Background); });
                TextBlock plus = U.Glyph("\uE710", 13); Border pb = U.Box(plus, "Pop", 13, new Thickness(0)); plus.HorizontalAlignment = HorizontalAlignment.Center; pb.Width = pb.Height = 26; pb.HorizontalAlignment = HorizontalAlignment.Right; pb.VerticalAlignment = VerticalAlignment.Top; pb.Margin = new Thickness(3); pb.Visibility = Visibility.Collapsed; box.Children.Add(pb);
                TextBlock n = U.T(k.Game == "Tela" ? "Tela" : k.Game, 12, "Text"), w = U.T((k.Match ? "Partida, " : "") + Clips.When(k.When), 11, "Mut"); n.TextWrapping = w.TextWrapping = TextWrapping.NoWrap; n.TextTrimming = w.TextTrimming = TextTrimming.CharacterEllipsis; n.Margin = new Thickness(2, 4, 0, 0); w.Margin = new Thickness(2, 0, 0, 0); StackPanel s = U.V(box, n, w); s.Width = Cell - 8;
                Button b = U.Btn("", () => ed.Fetch(new[] { k.Path }, m => { if (m.Count > 0) { bool one = !ed.P.All.Any(); ed.AddMedia(m, ed.P.Main.Clips.Count == 0 ? 0 : ed.P.Main.Clips.Max(z => z.End), null, false); if (one) win.Line.ZoomFit(); } }), "Bare"); b.Content = s; b.Margin = new Thickness(0, 0, 8, 12); b.ToolTip = k.Name; System.Windows.Automation.AutomationProperties.SetName(b, "Usar clipe " + k.Name); b.MouseEnter += delegate { pb.Visibility = Visibility.Visible; }; b.MouseLeave += delegate { pb.Visibility = Visibility.Collapsed; }; Drag(b, () => "media|" + k.Path, null); g.Children.Add(b);
            }
            return U.V(h, g);
        }

        // ---- textos ----
        public static Clip TextPreset(int i, bool moving = true) { return TextModel.All[Math.Max(0, Math.Min(TextModel.All.Length - 1, i))].Make(moving); }
        /// <summary>Parado: o texto entra na linha do tempo sem movimento. No arrasto, o número ganha um "p" no fim.</summary>
        static bool textStill;
        void Texts()
        {
            StackPanel all = new StackPanel(); foreach (string group in TextModel.Groups)
            {
                WrapPanel g = Klipa.Tiles.Wrap(); for (int i = 0; i < TextModel.All.Length; i++)
                {
                    if (TextModel.All[i].Group != group) continue; int k = i; string n = TextModel.All[i].Name; Film f = new Film(0.55); f.Ask = () => Reels.Text(ed, k, f.Load); Reels.TextStill(ed, i, f.Still); Button t = Klipa.Tiles.Make(f, n, 98, 60, false, () => Drop(ed, "text", k + (textStill ? "p" : ""), ed.Time, null), v => { if (v && !textStill) f.Play(true); else f.Stop(); }); System.Windows.Automation.AutomationProperties.SetName(t, "Texto " + n); Drag(t, () => "text|" + k + (textStill ? "p" : ""), null); g.Children.Add(t);
                }
                TextBlock h = U.Head(group); if (all.Children.Count == 0) h.Margin = new Thickness(0, 4, 0, 8); all.Children.Add(h); all.Children.Add(g);
            }
            Page(null, all); FrameworkElement how = U.Segment(new[] { "Animados", "Estáticos" }, textStill ? 1 : 0, i => textStill = i == 1); how.Margin = new Thickness(0, 2, 0, 12); Dock_(Slim(how, Cell * 2 - 8));
        }
        void Page(string note, UIElement e) { if (note == null) { Put(U.Scroll(e)); return; } TextBlock n = U.Note(note); n.MaxWidth = 420; n.HorizontalAlignment = HorizontalAlignment.Left; Put(U.Scroll(U.V(n, e))); }

        // ---- músicas ----
        internal void StopSong() { if (song != null) { song.Stop(); song.Close(); } song = null; playing = -1; }
        /// <summary>Quantos segundos da música em prova já tocaram.</summary>
        public double Heard { get { return song == null ? 0 : song.Position.TotalSeconds; } }
        static bool sfx; /* a aba Sons mostra as músicas ou os efeitos */ internal const int Fx0 = 1000; // de 1000 para cima, o número é de um efeito
        void Songs()
        {
            if (sfx) { Sons.Warm(); Put(new SonsPane(this, ed)); host.Tag = "sfx"; Which(); return; } Music.Warm(); StackPanel s = new StackPanel(); foreach (string[] g in Music.Groups)
            {
                TextBlock h = U.Head(g[0]); if (s.Children.Count == 0) h.Margin = new Thickness(0, 4, 0, 8); s.Children.Add(h); foreach (int k in g.Skip(1).Select(int.Parse)) s.Children.Add(SongRow(k));
            } double at = host.Children.Count > 0 && host.Children[0] is ScrollViewer && host.Tag as string == "music" ? ((ScrollViewer)host.Children[0]).VerticalOffset : 0; Page("Todas livres", Slim(s, 228)); host.Tag = "music"; ((ScrollViewer)host.Children[0]).ScrollToVerticalOffset(at); Which();
        }
        void Which()
        {
            FrameworkElement how = U.Segment(new[] { "Músicas", "Efeitos" }, sfx ? 1 : 0, i => { StopSong(); sfx = i == 1; host.Tag = null; Songs(); }); how.Margin = new Thickness(0, 2, 0, 12); Dock_(Slim(how, Cell * 2 - 8));
        }
        Grid SongRow(int k)
        {
            Song m = Music.All[k]; Grid r = new Grid { Height = 48, Background = Brushes.Transparent, Cursor = Cursors.Hand }; r.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); r.ColumnDefinitions.Add(new ColumnDefinition()); r.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); Button p = U.Icon(playing == k ? "\uE769" : "\uE768", playing == k ? "Parar" : "Ouvir", null); System.Windows.Automation.AutomationProperties.SetName(p, "Ouvir " + m.Name); p.Click += delegate { bool same = playing == k; StopSong(); if (same) { Songs(); return; } Listen(k, () => { if (tab == "music") Songs(); }); Songs(); }; r.Children.Add(p);
            TextBlock a = U.T(m.Name, 13, "Text"), b = U.T(m.Mood ?? "", 12, "Mut"); a.TextWrapping = b.TextWrapping = TextWrapping.NoWrap; a.TextTrimming = TextTrimming.CharacterEllipsis; StackPanel t = U.V(a, b); t.VerticalAlignment = VerticalAlignment.Center; t.Margin = new Thickness(8, 0, 0, 0); Grid.SetColumn(t, 1); r.Children.Add(t); r.ToolTip = m.Name + "\n" + (m.By ?? "Klipa"); Button plus = U.Icon("\uE710", "Adicionar na agulha", () => { StopSong(); Songs(); Drop(ed, "music", k.ToString(), ed.Time, null); }); System.Windows.Automation.AutomationProperties.SetName(plus, "Adicionar " + m.Name); Grid.SetColumn(plus, 2); r.Children.Add(plus); Drag(r, () => "music|" + k, null); return r;
        }
        /// <summary>Toca uma música ou um efeito da biblioteca. No fim, chama <paramref name="over"/>.</summary>
        internal void Listen(int k, Action over) { playing = k; Need(k, f => { if (playing != k) return; song = new MediaPlayer(); song.Open(new Uri(f)); song.Volume = 0.7; song.MediaEnded += delegate { if (playing != k) return; StopSong(); over(); }; song.Play(); }); }
        static void Need(int i, Action<string> done) { Dispatcher ui = Application.Current.Dispatcher; string at = i >= Fx0 ? Sons.PathOf(i - Fx0) : Music.PathOf(i); if (File.Exists(at)) { done(at); return; } ThreadPool.QueueUserWorkItem(delegate { try { string f = i >= Fx0 ? Sons.Ensure(i - Fx0) : Music.Ensure(i); ui.BeginInvoke(new Action(delegate { done(f); })); } catch (Exception e) { Log.Write("música", e); } }); }

        // ---- filtros e efeitos: ver primeiro, pôr depois ----
        Border trial; readonly Dictionary<string, Button> fx = new Dictionary<string, Button>();
        void Effects(string kind)
        {
            bool filter = kind == "filter"; fx.Clear(); StackPanel all = new StackPanel(); List<string> mine = filter ? CubeFile.Mine() : new List<string>(); List<string[]> gs = new List<string[]> { new[] { "Destaques" }.Concat(filter ? Catalog.FilterBest : Catalog.EffectBest).ToArray() }; if (mine.Count > 0) gs.Add(new[] { "Seus filtros" }.Concat(mine.Select(f => "lut:" + f)).ToArray()); gs.AddRange(filter ? Catalog.FilterGroups : Catalog.EffectGroups);
            string at; group.TryGetValue(kind, out at); int on = Math.Max(0, gs.FindIndex(g => g[0] == at)); Group(all, null, gs[on].Skip(1).Select(n => new[] { kind, n, filter ? Catalog.NameOf(n) : Catalog.EffectName(n) }));
            if (filter && (on == 0 || gs[on][0] == "Seus filtros")) { Button get = U.IconText("\uE896", "Trazer filtro .cube", win.FilterDialog); get.HorizontalAlignment = HorizontalAlignment.Left; get.Margin = new Thickness(0, 8, 0, 16); all.Children.Add(get); }
            Page(null, all); Dock_(Klipa.Tiles.Chips(gs.Select(g => g[0]), on, filter ? "Filtros: " : "Efeitos: ", i => { ed.EndTrial(); group[kind] = gs[i][0]; Build(); }));
        }
        /// <summary>O grupo aberto em cada aba. São muitos: aparece um grupo por vez.</summary>
        readonly Dictionary<string, string> group = new Dictionary<string, string>();
        /// <summary>A lista rola no meio; em cima fica o que filtra a lista e embaixo a faixa do que está sendo experimentado.</summary>
        void Dock_(UIElement top)
        {
            UIElement page = host.Children[0]; host.Children.Clear(); DockPanel d = new DockPanel(); trial = new Border { Visibility = Visibility.Collapsed }; SetDock(trial, Dock.Bottom); d.Children.Add(trial); if (top != null) { SetDock(top, Dock.Top); d.Children.Add(top); } d.Children.Add(page); host.Children.Add(d); TrialBar(); Dispatcher.BeginInvoke(new Action(Stills), DispatcherPriority.Loaded);
        }
        // ---- setas, formas e áreas ----
        void Shapes()
        {
            StackPanel all = new StackPanel(); foreach (string kind in new[] { "forma", "area" })
            {
                string kd = kind; WrapPanel g = Klipa.Tiles.Wrap(); foreach (string[] it in kind == "area" ? Formas.Areas : Formas.Todas) { string id = it[0]; Image im = new Image { Stretch = Stretch.UniformToFill }; Reels.Forma(ed, kind, id, b => im.Source = b); Button q = Klipa.Tiles.Make(im, it[1], 98, 60, false, () => Drop(ed, kd, id, ed.Time, null), null); Drag(q, () => kd + "|" + id, null); g.Children.Add(q); }
                TextBlock h = U.Head(kind == "area" ? "Áreas" : "Setas e formas"); if (all.Children.Count == 0) h.Margin = new Thickness(0, 4, 0, 8); all.Children.Add(h); all.Children.Add(g);
            }
            Page(null, all);
        }
        // ---- transições: um grupo por vez, porque são muitas ----
        int cutGroup;
        void Cuts()
        {
            fx.Clear(); List<string[]> gs = new List<string[]> { new[] { "Destaques" }.Concat(Catalog.CutBest).ToArray() }; gs.AddRange(Catalog.CutGroups);
            StackPanel all = new StackPanel(); Group(all, null, gs[cutGroup].Skip(1).Select(n => new[] { "cut", n, Catalog.CutName(n) })); Page(null, all); Dock_(Klipa.Tiles.Chips(gs.Select(g => g[0]), cutGroup, "Transições: ", i => { ed.EndTrial(); cutGroup = i; Build(); }));
        }
        void Group(StackPanel all, string title, IEnumerable<string[]> items)
        {
            WrapPanel g = Klipa.Tiles.Wrap(); foreach (string[] it in items) { string kind = it[0], id = it[1]; LiveTile l = new LiveTile(ed, kind, id); live.Add(l); Button q = Klipa.Tiles.Make(l, it[2], 98, 76, false, () => ed.Try(kind, id), l.Hover); Klipa.Tiles.Plus(q, "Adicionar " + it[2], () => ed.AddFx(kind, id, ed.Time)); q.MouseDoubleClick += delegate { ed.AddFx(kind, id, ed.Time); }; if (id.StartsWith("lut:")) { q.ToolTip = it[2]; q.ContextMenu = U.Menu(U.Item("Mostrar na pasta", null, () => MainWindow.Reveal(id.Substring(4)))); } Drag(q, () => kind + "|" + id, null); fx[kind + "|" + id] = q; g.Children.Add(q); }
            if (title != null) { TextBlock h = U.Head(title); if (all.Children.Count == 0) h.Margin = new Thickness(0, 4, 0, 8); all.Children.Add(h); } all.Children.Add(g);
        }
        // As amostras saem todas, sem esperar a rolagem: poucas por vez, e sempre primeiro a que está mais perto da vista.
        readonly HashSet<LiveTile> todo = new HashSet<LiveTile>(); int flying;
        void Stills() { todo.Clear(); foreach (LiveTile l in live) todo.Add(l); Pump(); }
        void Pump()
        {
            if (!IsVisible) return; while (flying < 4 && todo.Count > 0)
            {
                LiveTile best = null; double near = double.MaxValue; foreach (LiveTile l in todo) { double d = 1e6; if (l.IsVisible) { Rect r = l.TransformToAncestor(host).TransformBounds(new Rect(0, 0, l.ActualWidth, l.ActualHeight)); d = Math.Max(0, Math.Max(-r.Bottom, r.Top - host.ActualHeight)) * 1000 + Math.Max(0, r.Top) + r.Left / 1000; } if (d < near) { near = d; best = l; } }
                todo.Remove(best); if (best.Still(delegate { flying--; Pump(); })) flying++;
            }
        }
        /// <summary>Faixa que aparece enquanto um efeito está sendo experimentado na tela.</summary>
        void TrialBar()
        {
            if (trial == null || (tab != "filter" && tab != "effect" && tab != "cut")) return; foreach (KeyValuePair<string, Button> b in fx) b.Value.SetResourceReference(Control.BackgroundProperty, b.Key == ed.TrialKey ? "SegOn" : "Nada"); Clip c = ed.Trial; if (c == null) { trial.Visibility = Visibility.Collapsed; return; }
            string[] a = ed.TrialKey.Split('|'); TextBlock n = U.T(c.Name, 15, "Text"), m = U.T("Prévia", 12, "Mut"); n.FontWeight = FontWeights.Bold; m.TextWrapping = n.TextWrapping = TextWrapping.NoWrap; m.TextTrimming = TextTrimming.CharacterEllipsis; Button add = U.IconText("\uE710", "Adicionar", () => ed.AddFx(a[0], a[1], ed.Time), "Primary"), again = U.Icon("\uE72C", "Repetir", () => ed.Try(a[0], a[1])), no = U.Icon("\uE711", "Descartar", ed.EndTrial); StackPanel r = U.H(4, add, again, no); r.Margin = new Thickness(0, 9, 0, 0); Button every = null; if (a[0] == "cut" && ed.P.Seams().Count > 1) { every = U.Btn("Aplicar a todos os cortes", () => ed.CutAll(a[1], null), "Quiet"); every.HorizontalAlignment = HorizontalAlignment.Left; every.Margin = new Thickness(-15, 4, 0, -4); } Border x = U.Box(U.V(n, m, r, every), "Raise", 10, new Thickness(13, 10, 10, 11)); x.MaxWidth = 380; x.HorizontalAlignment = HorizontalAlignment.Left; x.MinWidth = 222; x.Margin = new Thickness(0, 8, 0, 0); trial.Child = x; trial.Visibility = Visibility.Visible;
        }
        void Ask() { if (live.Count == 0 || !IsVisible) return; swatchTimer.Stop(); swatchTimer.Start(); }

        /// <summary>Aplica um item da biblioteca num ponto da linha do tempo ou num clipe.</summary>
        public static new void Drop(Editor ed, string kind, string id, double t, Clip c)
        {
            int n; int.TryParse(id.TrimEnd('p'), out n); switch (kind)
            {
                case "text": { Clip x = TextPreset(n, !id.EndsWith("p")); x.Start = t; ed.AddClip(x, false); break; }
                case "music": ed.Say(Music.All[n].File != null || File.Exists(Music.PathOf(n)) ? "" : "Preparando a música…", false); Need(n, f => { MediaItem m = MediaFile.Probe(f); Clip x = Editor.FromMedia(m); x.Name = Music.All[n].Name; x.Start = t; x.Volume = 0.6; double left = ed.P.Duration - t; if (left > 1 && left < x.Dur) { x.Dur = left; x.FadeOut = Math.Min(2, left / 3); } ed.AddClip(x, true); }); break;
                case "sfx": if (n < 0 || n >= Sons.All.Length) break; Need(n + Fx0, f => { Clip x = Editor.FromMedia(MediaFile.Probe(f)); x.Name = Sons.All[n].Name; x.Start = t; ed.AddClip(x, true); }); break;
                case "filter": case "effect": ed.AddFx(kind, id, t); break;
                case "area": case "forma": ed.AddForma(kind, id, t); break;
                case "cut": ed.AddCut(id, ed.NearSeam(t)); break;
            }
        }
    }

    /// <summary>Aba Voz: grava em cima do vídeo.</summary>
    public sealed class RecordPane : StackPanel
    {
        readonly Editor ed; readonly MainWindow win; readonly Meter mv = new Meter(); Button voice;
        public RecordPane(Editor e, MainWindow w) { ed = e; win = w; Margin = new Thickness(0, 0, 8, 0); Build(); }
        public void Build()
        {
            Children.Clear(); voice = U.Btn("", win.ToggleVoice, "Primary"); voice.Height = 46; voice.FontSize = 15; Children.Add(voice); StackPanel k = U.H(8, U.Note("Atalho"), U.Caps(win.KeyOf(win.Commands.First(c => c.Id == "voice")))); ((TextBlock)k.Children[0]).VerticalAlignment = VerticalAlignment.Center; k.Margin = new Thickness(0, 12, 0, 10); Children.Add(k); Children.Add(mv); Tick();
        }
        public void Tick() { mv.Visibility = win.Voice == null ? Visibility.Collapsed : Visibility.Visible; string v = win.Voice != null ? "Parar  " + U.Short(win.VoiceSeconds) : "Gravar na agulha"; if (!Equals(voice.Content, v)) voice.Content = v; mv.Level = win.Voice == null ? 0 : win.Voice.Level; }
    }
}

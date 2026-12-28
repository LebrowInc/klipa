// A aba Legendas: escolher o jeito, ouvir o vídeo, corrigir as falas, e a telinha que baixa o reconhecedor.
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

namespace Klipa
{
    /// <summary>Barra de andamento: o rastro do logo avançando até o fim.</summary>
    public sealed class Faixa : Grid
    {
        readonly Border ink = new Border { Background = Logo.Luz, BorderBrush = Logo.Claro, BorderThickness = new Thickness(0, 0, 3, 0), HorizontalAlignment = HorizontalAlignment.Left }; double v;
        public Faixa(double tall) { Height = tall; ClipToBounds = true; SetResourceReference(BackgroundProperty, "Raise"); Children.Add(ink); SizeChanged += delegate { Value = v; }; }
        public double Value { get { return v; } set { v = value; ink.Width = Math.Max(3, ActualWidth * v); } }
    }

    /// <summary>Cuida do trabalho que continua mesmo com a aba fechada: baixar, ouvir e pôr as legendas no projeto.</summary>
    public sealed class Legendador
    {
        readonly MainWindow win; readonly Editor ed; bool create, loading, only; Project heard; /// <summary>Quando há jogo e voz separados, ouvir só a voz.</summary>
        public bool Voice = true; /// <summary>O andamento mudou; já na janela.</summary>
        public event Action Changed;
        public Legendador(MainWindow w)
        {
            win = w; ed = w.Ed; Action down = Down, tell = Tell; Baixa.Changed += delegate { win.Dispatcher.BeginInvoke(down); }; Ouvido.Changed += delegate { win.Dispatcher.BeginInvoke(tell); }; ed.FileChanged += delegate { if (heard != null && ed.P.Id != heard.Id) Ouvido.Cancel(); };
        }
        void Tell() { if (Changed != null) Changed(); }
        void Down() { if (Baixa.Busy) loading = true; else if (loading) { loading = false; if (Baixa.Has) { if (create) Create(); else win.Notice("Pronto para criar legendas.", false); } else if (Baixa.Error != null && !win.SheetOpen) win.Notice(Baixa.Error, true); } Tell(); }
        /// <param name="go">criar as legendas assim que terminar de baixar</param>
        public void Offer(bool go) { create = go; BaixarSheet s = new BaixarSheet(win); win.ShowSheet(s, 600, double.NaN, true, s.Closed); }
        public void Create()
        {
            if (Ouvido.Busy) return; if (Ouvido.Until(Ouvido.Ear(ed.P, false)) <= 0) { win.Notice("Ponha um vídeo com som na linha do tempo.", false); return; } if (Baixa.Busy) { create = true; return; } if (!Baixa.Has) { Offer(true); return; }
            Project was = heard = ed.P.Clone(); only = Voice && Ouvido.HasVoice(was); Ouvido.Start(was, only, (l, bad) => win.Dispatcher.BeginInvoke(new Action(() => Finish(was, l, bad))));
        }
        void Finish(Project was, List<Dita> l, Exception bad)
        {
            if (ed.Before != null) { DispatcherTimer t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) }; t.Tick += delegate { t.Stop(); Finish(was, l, bad); }; t.Start(); return; /* no meio de um arrasto */ }
            heard = null; Tell(); if (ed.P.Id != was.Id || l == null && bad == null) return; if (bad != null) { win.Notice(bad is InvalidDataException ? "O reconhecedor está estragado. Apague em Configurações, Privacidade, e baixe de novo." : bad is OutOfMemoryException ? "Faltou memória para ouvir o vídeo. Feche outros programas e tente de novo." : "Não deu para ouvir o vídeo: " + bad.Message, true); return; } if (l.Count == 0) { win.Notice(only ? "Não achei nenhuma fala na sua voz. Escolha Tudo para ouvir o jogo também." : "Não achei nenhuma fala.", false); return; }
            // a pessoa pode ter cortado o vídeo enquanto o Klipa ouvia: as legendas nascem no vídeo de antes e vão para onde as falas estão agora
            CapStyle st = Style; List<Clip> caps = Legendas.Group(was, l, st.Make(), st.Size); ed.Edit(delegate { Legendas.Put(was, caps); Legendas.Put(ed.P, caps.Select(c => c.Clone(false)).ToList()); ed.P.CapSize = st.Size; Legendas.Follow(was, ed.P); }); int n = ed.P.Caps.Count; win.Notice(n == 1 ? "1 legenda pronta." : n + " legendas prontas.", false); if (!win.IsActive && win.S.ClipSound) System.Media.SystemSounds.Asterisk.Play();
        }
        public CapStyle Style { get { return CapStyle.All[Math.Max(0, Math.Min(CapStyle.All.Length - 1, win.S.CapStyle))]; } }
        /// <summary>Muda o jeito. Com legendas soltas umas das outras, muda só as escolhidas.</summary>
        public void Dress(int i)
        {
            Clip old = ed.P.CapLook; int was = old == null ? -1 : CapStyle.Of(old); win.S.CapStyle = i; win.S.Save(); CapStyle st = Style; if (ed.P.Caps.Count == 0) return; Clip look = st.Make(), from = was < 0 ? null : CapStyle.All[was].Make(); if (old != null && (from == null || old.X != from.X || old.Y != from.Y)) { look.X = old.X; look.Y = old.Y; /* a pessoa já tinha escolhido o lugar */ }
            List<Clip> some = ed.P.CapLoose ? ed.Selected.Where(c => c.Cap).ToList() : new List<Clip>(); ed.Edit(delegate { if (some.Count > 0) foreach (Clip c in some) Legendas.Wear(c, look); else Legendas.Dress(ed.P, look, st.Size, st.Size != ed.P.CapSize); });
        }
        public void Resize(int size) { if (ed.P.Caps.Count > 0 && size != ed.P.CapSize) ed.Edit(delegate { Legendas.Dress(ed.P, ed.P.CapLook ?? ed.P.Caps[0], size, true); }); }
        public void Clear() { ed.Edit(delegate { Legendas.Put(ed.P, new List<Clip>()); }); ed.Select(null, false); }
        public static bool IsCaps(string f) { string x = Path.GetExtension(f).ToLowerInvariant(); return x == ".srt" || x == ".vtt"; }
        public void Import(string f)
        {
            try { if (new FileInfo(f).Length > 20000000) throw new InvalidDataException("o arquivo é grande demais"); List<Clip> l = Legendas.FromSrt(File.ReadAllBytes(f), ed.P.CapLook ?? Style.Make()); if (l.Count == 0) { win.Notice("Não achei legendas nesse arquivo.", true); return; } ed.Edit(delegate { Legendas.Put(ed.P, l); ed.P.CapSize = -1; }); win.Lib.Show("cap"); win.Notice(l.Count + (l.Count == 1 ? " legenda." : " legendas."), false); }
            catch (Exception e) { Log.Write("abrir legendas", e); win.Notice("Não deu para abrir: " + e.Message, true); }
        }
        public void ImportDialog() { OpenFileDialog d = new OpenFileDialog { Title = "Trazer legendas", Filter = "Legendas|*.srt;*.vtt" }; if (d.ShowDialog(win) == true) Import(d.FileName); }
        public void SaveDialog() { SaveFileDialog d = new SaveFileDialog { Filter = "Legendas SRT|*.srt", FileName = ed.FilePath == null ? "Legendas" : Path.GetFileNameWithoutExtension(ed.FilePath), InitialDirectory = Directory.Exists(win.S.ExportDir) ? win.S.ExportDir : "" }; if (d.ShowDialog(win) != true) return; try { Save(d.FileName); win.Notice("Legendas salvas.", false); } catch (Exception e) { Log.Write("salvar legendas", e); win.Notice("Não deu para salvar: " + e.Message, true); } }
        public void Save(string f) { File.WriteAllText(f, Legendas.ToSrt(ed.P.Caps), new UTF8Encoding(true)); }
    }

    /// <summary>Uma fala na lista.</summary>
    public sealed class CapRow : INotifyPropertyChanged
    {
        readonly CapPane pane; public readonly string Id; string text, when; bool now; public event PropertyChangedEventHandler PropertyChanged; void Tell(string n) { if (PropertyChanged != null) PropertyChanged(this, new PropertyChangedEventArgs(n)); }
        public CapRow(CapPane p, Clip c) { pane = p; Id = c.Id; Load(c); } string raw;
        public void Load(Clip c) { if (raw != c.Text) { raw = c.Text; string s = pane.Flat(c); if (text == null || s != text && s != text.Trim()) { text = s; Tell("Text"); } } string w = U.Short(Math.Floor(c.Start)); if (when != w) { when = w; Tell("When"); } }
        public string Text { get { return text; } set { value = value.Replace("\r", ""); if (text == value) return; text = value; pane.Typed(Id, value); } }
        public string When { get { return when; } } public bool Now { get { return now; } set { if (now == value) return; now = value; Tell("Now"); } }
    }

    public sealed class CapPane : DockPanel
    {
        const double Wide = 220; readonly MainWindow win; readonly Editor ed; readonly Legendador job; static int page; bool on; string look = "?"; Faixa bar; TextBlock num; ListBox list; readonly ObservableCollection<CapRow> rows = new ObservableCollection<CapRow>(); CapRow now; readonly ContentControl body = new ContentControl { Focusable = false, Margin = new Thickness(-4, 0, 0, 0) };
        public CapPane(MainWindow w)
        {
            win = w; ed = w.Ed; job = w.Caps; Loaded += delegate { if (on) return; on = true; ed.Changed += Sync; ed.TimeChanged += Track_; ed.SelectionChanged += Track_; job.Changed += Sync; Sync(); }; Unloaded += delegate { if (!on) return; on = false; ed.Changed -= Sync; ed.TimeChanged -= Track_; ed.SelectionChanged -= Track_; job.Changed -= Sync; }; Sync();
        }
        /// <summary>Só remonta quando muda o que a aba mostra; senão, atualiza as linhas e o andamento.</summary>
        void Sync()
        {
            List<Clip> caps = ed.P.Caps; bool any = caps.Count > 0, down = Baixa.Busy, hear = Ouvido.Busy; string k = any + "|" + down + "|" + hear + "|" + page + "|" + (any ? ed.P.CapSize + "|" + ed.P.CapLoose + "|" + CapStyle.Of(ed.P.CapLook) : win.S.CapStyle + "|" + Ouvido.HasVoice(ed.P)); if (k != look) { look = k; Build(any, down, hear); }
            if (bar != null) { double v = down ? Baixa.Done / (double)Baixa.Size : Ouvido.Progress; bar.Value = v; num.Text = down ? U.Bytes(Baixa.Done) + " de " + U.Bytes(Baixa.Size) : (int)(v * 100) + "%"; }
            if (list == null) return; if (!rows.Select(r => r.Id).SequenceEqual(caps.Select(c => c.Id))) { Dictionary<string, CapRow> old = rows.ToDictionary(r => r.Id); List<CapRow> want = caps.Select(c => { CapRow r; return old.TryGetValue(c.Id, out r) ? r : new CapRow(this, c); }).ToList(); Patch(want); } for (int i = 0; i < caps.Count; i++) rows[i].Load(caps[i]); Track_();
        }
        /// <summary>Troca só o trecho que mudou, para a lista não piscar nem perder onde a pessoa estava.</summary>
        void Patch(List<CapRow> want)
        {
            int a = 0, z = 0; while (a < rows.Count && a < want.Count && rows[a].Id == want[a].Id) a++; while (z < rows.Count - a && z < want.Count - a && rows[rows.Count - 1 - z].Id == want[want.Count - 1 - z].Id) z++; if (rows.Count - a - z > 40 || want.Count - a - z > 40) { rows.Clear(); list.ItemsSource = null; foreach (CapRow r in want) rows.Add(r); list.ItemsSource = rows; return; }
            while (rows.Count - z > a) rows.RemoveAt(a); for (int i = a; i < want.Count - z; i++) rows.Insert(i, want[i]);
        }
        static FrameworkElement Left(FrameworkElement e, double top = 0, double bottom = 0) { e.Margin = new Thickness(0, top, 0, bottom); return Library.Slim(e, Wide); }
        void Build(bool any, bool down, bool hear)
        {
            Children.Clear(); body.Content = null; bar = null; list = null; StackPanel top = new StackPanel(); SetDock(top, Dock.Top); Children.Add(top); Children.Add(body);
            if (down || hear)
            {
                TextBlock t = U.T(down ? "Baixando" : "Ouvindo o vídeo", 14.5, "Text"); t.FontWeight = FontWeights.Bold; t.VerticalAlignment = VerticalAlignment.Center; num = U.T("", 13, "Mut"); num.VerticalAlignment = VerticalAlignment.Center; num.Margin = new Thickness(0, 0, 4, 0); Button x = U.Icon("\uE711", down ? "Parar de baixar" : "Parar de ouvir", () => { if (Baixa.Busy) Baixa.Cancel(); else Ouvido.Cancel(); }); x.Width = x.Height = 28; x.FontSize = 12; DockPanel h = new DockPanel(); SetDock(x, Dock.Right); SetDock(num, Dock.Right); h.Children.Add(x); h.Children.Add(num); h.Children.Add(t); bar = new Faixa(10); top.Children.Add(Left(h, 2, 6)); top.Children.Add(Left(bar, 0, 18));
            }
            else if (!any)
            {
                if (Ouvido.HasVoice(ed.P)) top.Children.Add(Left(U.Segment(new[] { "Só a voz", "Tudo" }, job.Voice ? 0 : 1, i => job.Voice = i == 0), 2, 10)); Button go = U.IconText("\uE7F0", "Criar legendas", job.Create, "Primary"); go.Height = 40; top.Children.Add(Left(go, 0, 6)); Button f = U.IconText("\uE8E5", "Abrir arquivo SRT", job.ImportDialog, "Quiet"); f.Height = 34; top.Children.Add(Left(f, 0, 14));
            }
            if (any)
            {
                Button more = null; more = U.Icon("\uE712", "Mais", () => { ContextMenu m = U.Menu(U.Item("Ouvir de novo", null, job.Create, !Ouvido.Busy && !Baixa.Busy), new Separator(), U.Item("Salvar arquivo SRT…", null, job.SaveDialog), U.Item("Abrir arquivo SRT…", null, job.ImportDialog), new Separator(), U.Item("Apagar as legendas", null, job.Clear)); m.PlacementTarget = more; m.Placement = PlacementMode.Bottom; m.IsOpen = true; }); more.Width = more.Height = 32; more.Margin = new Thickness(8, 0, 0, 0);
                FrameworkElement seg = U.Segment(new[] { "Falas", "Estilo" }, page, i => { page = i; Sync(); }); seg.Width = Wide - 40; StackPanel h = U.H(0, seg, more); h.HorizontalAlignment = HorizontalAlignment.Left; h.Margin = new Thickness(0, 2, 0, 12); top.Children.Add(h);
            }
            if (any && page == 0) Lines(); else Styles(any);
        }

        // ---- estilos ----
        void Styles(bool any)
        {
            StackPanel all = new StackPanel { Margin = new Thickness(4, 0, 0, 0) }; if (any) { all.Children.Add(Left(U.Segment(new[] { "Frases", "Curtas", "Palavras" }, ed.P.CapSize, job.Resize), 0, 14)); }
            WrapPanel g = Tiles.Wrap(); int mine = any ? CapStyle.Of(ed.P.CapLook) : Math.Max(0, Array.IndexOf(CapStyle.All, job.Style)); for (int i = 0; i < CapStyle.All.Length; i++) { int k = i; string n = CapStyle.All[i].Name; Film f = new Film(0.4); f.Ask = () => Reels.Cap(ed, k, f.Load); Reels.CapStill(ed, i, f.Still); Button t = Tiles.Make(f, n, 98, 60, i == mine, () => { job.Dress(k); Sync(); }, v => { if (v) f.Play(true); else f.Stop(); }); AutomationProperties.SetName(t, "Legenda " + n); g.Children.Add(t); }
            all.Children.Add(g); if (any) { CheckBox same = U.Toggle("Mudar todas juntas", !ed.P.CapLoose, v => ed.Edit(delegate { ed.P.CapLoose = !v; if (v) { Clip c = ed.Selected.FirstOrDefault(x => x.Cap); if (c != null) ed.P.CapLook = c.Clone(true); foreach (Clip x in ed.P.Caps) Legendas.Wear(x, ed.P.CapLook); } })); all.Children.Add(Left(same, 8, 16)); } body.Content = U.Scroll(all);
        }

        // ---- falas ----
        const string Row = @"<DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
<Grid x:Name='g' Background='Transparent'><Grid.ColumnDefinitions><ColumnDefinition Width='42'/><ColumnDefinition/><ColumnDefinition Width='30'/></Grid.ColumnDefinitions>
<TextBlock x:Name='w' Text='{Binding When}' FontSize='13' Foreground='{DynamicResource Mut}' Margin='0,8,0,0'/>
<TextBox x:Name='t' Grid.Column='1' Text='{Binding Text, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged}' AcceptsReturn='True' TextWrapping='Wrap' FontSize='14.5' Background='Transparent' Padding='6,6,6,6' MinHeight='34' TextBlock.LineHeight='19' TextBlock.LineStackingStrategy='BlockLineHeight' AutomationProperties.Name='Fala' VerticalScrollBarVisibility='Disabled'/>
<Button x:Name='x' Grid.Column='2' Style='{DynamicResource Icon}' Content='&#xE711;' FontSize='11' Width='26' Height='26' VerticalAlignment='Top' Margin='0,4,0,0' ToolTip='Apagar' AutomationProperties.Name='Apagar a fala' Visibility='Hidden' Focusable='False'/></Grid>
<DataTemplate.Triggers><DataTrigger Binding='{Binding Now}' Value='True'><Setter TargetName='t' Property='Background' Value='{DynamicResource Raise}'/><Setter TargetName='w' Property='Foreground' Value='{DynamicResource Text}'/></DataTrigger><Trigger SourceName='g' Property='IsMouseOver' Value='True'><Setter TargetName='x' Property='Visibility' Value='Visible'/></Trigger></DataTemplate.Triggers></DataTemplate>";
        const string Item = @"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ListBoxItem'><Setter Property='Focusable' Value='False'/><Setter Property='HorizontalContentAlignment' Value='Stretch'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ListBoxItem'><ContentPresenter Margin='0,0,0,2'/></ControlTemplate></Setter.Value></Setter></Style>";
        static DataTemplate row; static Style item;
        void Lines()
        {
            if (row == null) { row = (DataTemplate)XamlReader.Parse(Row); item = (Style)XamlReader.Parse(Item); }
            rows.Clear(); now = null; list = new ListBox { ItemTemplate = row, ItemContainerStyle = item, Background = Brushes.Transparent, BorderThickness = new Thickness(0), Padding = new Thickness(0), Focusable = false, MaxWidth = 460, HorizontalAlignment = HorizontalAlignment.Stretch }; ScrollViewer.SetHorizontalScrollBarVisibility(list, ScrollBarVisibility.Disabled); VirtualizingPanel.SetIsVirtualizing(list, true); VirtualizingPanel.SetVirtualizationMode(list, VirtualizationMode.Recycling); VirtualizingPanel.SetScrollUnit(list, ScrollUnit.Pixel); KeyboardNavigation.SetTabNavigation(list, KeyboardNavigationMode.Continue); AutomationProperties.SetName(list, "Falas");
            foreach (Clip c in ed.P.Caps) rows.Add(new CapRow(this, c)); list.ItemsSource = rows; list.AddHandler(Keyboard.GotKeyboardFocusEvent, new KeyboardFocusChangedEventHandler((o, e) => { TextBox t = e.NewFocus as TextBox; if (t != null) Enter((CapRow)t.DataContext); })); list.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler((o, e) => { FrameworkElement b = e.OriginalSource as FrameworkElement; CapRow r = b == null ? null : b.DataContext as CapRow; if (r != null && b is Button) Drop(r); })); list.PreviewKeyDown += Keys; Grid lim = new Grid { Margin = new Thickness(4, 0, 0, 0) }; lim.ColumnDefinitions.Add(new ColumnDefinition { MaxWidth = 460 }); lim.Children.Add(list); body.Content = lim;
        }
        public void Typed(string id, string s) { Clip c = ed.P.Find(id); if (c != null) ed.Edit("fala" + id, delegate { c.Text = s.IndexOf('\n') >= 0 ? s : Legendas.Lines(ed.P, c, s); }); }
        /// <summary>Na lista a fala aparece corrida. A quebra só aparece se foi a pessoa que pôs.</summary>
        public string Flat(Clip c) { string s = c.Text.Replace('\n', ' '); return c.Text.IndexOf('\n') >= 0 && Legendas.Lines(ed.P, c, s) != c.Text ? c.Text : s; }
        void Drop(CapRow r) { Clip c = ed.P.Find(r.Id); if (c != null) ed.Edit(delegate { ed.P.TrackOf(c).Clips.Remove(c); }); }
        /// <summary>A pessoa entrou numa fala: a agulha vai até ela, para ver o quadro em que é dita.</summary>
        void Enter(CapRow r) { Clip c = ed.P.Find(r.Id); if (c == null) return; if (ed.Player.Playing) ed.PlayPause(); if (ed.Time < c.Start || ed.Time >= c.End) ed.Seek(Math.Min(c.End, c.Start + 0.5 / ed.P.Fps)); if (!ed.Sel.Contains(c.Id) || ed.Sel.Count > 1) ed.Select(c.Id, false); }
        bool Typing { get { return list != null && list.IsKeyboardFocusWithin; } }
        void Track_()
        {
            if (list == null || rows.Count == 0) return; Clip one = ed.One; string id = null; if (!ed.Player.Playing && one != null && one.Cap) id = one.Id; else foreach (Track t in ed.P.Tracks) foreach (Clip c in t.Clips) if (c.Cap && ed.Time >= c.Start && ed.Time < c.End) id = c.Id; if (now != null && now.Id == id) return; if (now != null) now.Now = false; now = id == null ? null : rows.FirstOrDefault(r => r.Id == id); if (now == null) return; now.Now = true; if (!Typing) list.ScrollIntoView(now);
        }
        TextBox Box(CapRow r) { list.ScrollIntoView(r); list.UpdateLayout(); DependencyObject c = list.ItemContainerGenerator.ContainerFromItem(r); return c == null ? null : Look(c); }
        static TextBox Look(DependencyObject o) { TextBox t = o as TextBox; for (int i = 0; t == null && i < VisualTreeHelper.GetChildrenCount(o); i++) t = Look(VisualTreeHelper.GetChild(o, i)); return t; }
        void Focus(int i, int caret) { if (i < 0 || i >= rows.Count) return; TextBox t = Box(rows[i]); if (t == null) return; t.Focus(); t.CaretIndex = caret < 0 ? t.Text.Length : Math.Min(caret, t.Text.Length); }
        /// <summary>A lista se comporta como um texto só: Enter no meio reparte a fala, no fim vai para a próxima, e apagar na ponta junta com a vizinha.</summary>
        void Keys(object o, KeyEventArgs e)
        {
            TextBox t = e.OriginalSource as TextBox; CapRow r = t == null ? null : t.DataContext as CapRow; if (r == null) return; int i = rows.IndexOf(r), at = t.CaretIndex; bool none = t.SelectionLength == 0; ModifierKeys m = Keyboard.Modifiers;
            if (e.Key == Key.Enter && m == ModifierKeys.None) { e.Handled = true; if (t.Text.Substring(at).Trim() == "") Focus(i + 1, 0); else if (Cut(r, t.Text.Substring(0, at), t.Text)) Focus(i + 1, 0); }
            else if (e.Key == Key.Escape) { e.Handled = true; win.Focus(); }
            else if (none && m == ModifierKeys.None && (e.Key == Key.Back && at == 0 && i > 0 || e.Key == Key.Delete && at == t.Text.Length && i < rows.Count - 1)) { e.Handled = true; int a = e.Key == Key.Back ? i - 1 : i; Clip x = ed.P.Find(rows[a].Id), y = ed.P.Find(rows[a + 1].Id); int join = x.Text.TrimEnd().Length; ed.Edit(delegate { Legendas.Join(ed.P, x, y); }); Focus(a, join + (y.Text.Trim() == "" ? 0 : 1)); }
            else if (none && m == ModifierKeys.None && e.Key == Key.Up && t.GetLineIndexFromCharacterIndex(at) == 0 && i > 0) { e.Handled = true; Focus(i - 1, -1); }
            else if (none && m == ModifierKeys.None && e.Key == Key.Down && t.GetLineIndexFromCharacterIndex(at) == t.LineCount - 1 && i < rows.Count - 1) { e.Handled = true; Focus(i + 1, 0); }
        }
        bool Cut(CapRow r, string head, string whole) { Clip c = ed.P.Find(r.Id); if (c == null || c.Words == null) return false; int n = head.Split(new[] { ' ', '\n' }, StringSplitOptions.RemoveEmptyEntries).Length; if (head.Length > 0 && !char.IsWhiteSpace(head[head.Length - 1]) && whole.Length > head.Length && !char.IsWhiteSpace(whole[head.Length])) n--; /* no meio de uma palavra: ela vai inteira para baixo */ if (n < 1 || n >= c.Words.Count) return false; Clip b = null; double t = c.Start + Math.Max(0.03, Math.Min(c.Dur - 0.03, c.Words[n].A)); ed.Edit(delegate { b = ed.P.Split(c, t); }); return b != null; }
        /// <summary>Para o teste, que roda numa janela sem foco: põe o cursor numa fala e aperta uma tecla.</summary>
        public TextBox TestKey(int i, int caret, Key? k) { TextBox t = Box(rows[i]); Enter(rows[i]); t.CaretIndex = caret < 0 ? t.Text.Length : caret; if (k != null) t.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(this), 0, k.Value) { RoutedEvent = Keyboard.PreviewKeyDownEvent }); return t; } public int TestRows { get { return rows.Count; } }
    }

    /// <summary>A telinha que diz o que vai ser baixado, de quem é, e baixa se a pessoa aceitar.</summary>
    public sealed class BaixarSheet : StackPanel, IRodape
    {
        readonly MainWindow win; readonly Titulo head = new Titulo("Legendas automáticas", 46); readonly StackPanel body = new StackPanel(); readonly Border pe = new Border { Margin = new Thickness(28, 0, 28, 24) }; public FrameworkElement Rodape { get { return pe; } } Faixa bar; TextBlock left; bool going;
        public BaixarSheet(MainWindow w) { win = w; Margin = new Thickness(28, 22, 28, 0); Children.Add(head); Children.Add(body); win.Caps.Changed += Tick; if (Baixa.Busy) Running(); else About(); }
        public void Closed() { win.Caps.Changed -= Tick; if (!Baixa.Busy && !Baixa.Has) { win.S.CapAsked = true; win.S.Save(); } }
        static void Go(string url) { try { Process.Start(url); } catch (Exception e) { Log.Write("abrir página", e); } }
        static TextBlock Link(string s, string url) { TextBlock t = U.T("", 14.5, "Text"); Hyperlink h = new Hyperlink(new Run(s)); h.SetResourceReference(TextElement.ForegroundProperty, "Text"); h.Click += delegate { Go(url); }; h.ToolTip = url; t.Inlines.Add(h); return t; }
        void Foot_(params UIElement[] b) { StackPanel f = U.H(8, b); f.HorizontalAlignment = HorizontalAlignment.Right; f.Margin = new Thickness(0, 22, 0, 0); foreach (UIElement e in b) ((FrameworkElement)e).VerticalAlignment = VerticalAlignment.Center; pe.Child = f; }
        void About()
        {
            going = false; head.Text = "Legendas automáticas"; body.Children.Clear(); TextBlock say = U.T("O Klipa ouve o vídeo e escreve as falas. Para isso, baixa um reconhecedor de fala uma vez só.", 15, "Text"); say.Margin = new Thickness(0, 14, 0, 16); say.LineHeight = 22; body.Children.Add(say); Grid g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(118) }); g.ColumnDefinitions.Add(new ColumnDefinition());
            Action<string, FrameworkElement> line = (k, v) => { int n = g.RowDefinitions.Count; g.RowDefinitions.Add(new RowDefinition()); TextBlock l = U.T(k, 14.5, "Mut"); l.Margin = new Thickness(0, 5, 0, 5); v.Margin = l.Margin; Grid.SetRow(l, n); Grid.SetRow(v, n); Grid.SetColumn(v, 1); g.Children.Add(l); g.Children.Add(v); };
            line("Nome", Link(Baixa.Name, Baixa.Card)); line("Feito por", U.T("NVIDIA", 14.5, "Text")); line("Licença", Link("CC BY 4.0", Baixa.License)); line("Tamanho", U.T(U.Bytes(Baixa.Size), 14.5, "Text")); line("Línguas", U.T("Português e mais 24", 14.5, "Text")); line("Memória", U.T("Até 2 GB, só enquanto ouve", 14.5, "Text")); line("Seu vídeo", U.T("Não sai deste computador", 14.5, "Text")); body.Children.Add(g);
            TextBlock small = U.Note("Versão comprimida pelo Klipa. A NVIDIA não participa do Klipa nem o recomenda."); small.Margin = new Thickness(0, 12, 0, 0); body.Children.Add(small); long kept = Baixa.Kept; Foot_(U.Btn("Agora não", win.CloseSheet, "Quiet"), U.Btn(kept > 0 ? "Continuar, faltam " + U.Bytes(Baixa.Size - kept) : "Baixar", Begin, "Pill"));
        }
        void Begin() { Baixa.Start(); Running(); }
        void Running() { going = true; body.Children.Clear(); bar = new Faixa(40) { Margin = new Thickness(0, 14, 0, 0) }; left = U.T("Preparando", 15, "Text"); left.Margin = new Thickness(0, 16, 0, 0); body.Children.Add(bar); body.Children.Add(left); Foot_(U.Btn("Cancelar", () => { Baixa.Cancel(); left.Text = "Cancelando"; }, "Quiet"), U.Btn("Continuar editando", win.CloseSheet, "Primary")); Tick(); }
        void Tick()
        {
            if (!going) return; if (Baixa.Busy) { double v = Baixa.Done / (double)Baixa.Size; bar.Value = v; head.Text = (int)(v * 100) + "%"; double s = Baixa.Rate > 1000 ? (Baixa.Size - Baixa.Done) / Baixa.Rate : 0; left.Text = U.Bytes(Baixa.Done) + " de " + U.Bytes(Baixa.Size) + (s <= 0 ? "" : s < 60 ? ", falta menos de 1 min" : ", faltam " + Math.Ceiling(s / 60) + " min"); return; }
            going = false; if (Baixa.Has) { win.CloseSheet(); return; } if (Baixa.Error == null) { About(); return; } head.Text = "Não baixou"; body.Children.Clear(); TextBlock t = U.T(Baixa.Error, 15, "Err"); t.Margin = new Thickness(0, 16, 0, 0); body.Children.Add(t); Foot_(U.Btn("Fechar", win.CloseSheet, "Quiet"), U.Btn("Tentar de novo", Begin, "Primary"));
        }
    }
}

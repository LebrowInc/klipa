// O cantinho: clicou no K perto do relógio, abre este painel com o que está gravando e os últimos clipes. Clicou fora, some.
// É um processo que só existe enquanto o painel está aberto, então não pesa nada durante o jogo.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using System.Windows.Threading;

namespace Klipa
{
    /// <summary>O que o Recorder diz sobre o que está acontecendo, igual na janela e no cantinho.</summary>
    public static class Falas
    {
        /// <param name="h">letra grande</param><param name="a">estado</param><param name="u">explicação, pode vir vazia</param>
        public static void De(RecState St, Settings S, out string h, out string a, out string u)
        {
            string key = Teclas.Pretty(S.HotSave), last = Ultimos(S); u = "";
            if (St.Error != "") { h = "Parou"; a = St.Error; u = "Tentando de novo…"; }
            else if (St.Long) { h = U.Short(St.LongFor); a = "Gravando direto"; u = (St.Que != "" && St.Que != "Tela" ? St.Que + ", até" : St.Que == "" && St.Game != "" ? St.Game + ", até" : "Até") + " você parar com " + Teclas.Pretty(S.HotRec) + "."; }
            else if (!St.On) { h = "Live Screen"; a = "Desligada"; u = "Ligue para salvar os seus jogos."; }
            else if (St.Game != "") { h = St.Game; a = "Live Screen gravando"; u = St.Hidden ? "Fora do jogo, sua tela não é gravada." : key + " salva " + last + "." + (St.Match > 1 ? " Partida inteira: " + U.Short(St.Match) + "." : ""); }
            else if (St.Frozen) { h = "Ainda dá tempo"; a = "O jogo fechou"; u = "Dá para salvar " + last + " por mais um instante."; }
            else if (St.Running) { h = "Sua tela"; a = "Live Screen gravando"; u = key + " salva " + last + "."; }
            else if (St.Near != "") { h = St.Near; a = "Ligada, esperando você voltar"; u = "O jogo está em segundo plano."; }
            else { h = "Live Screen"; a = "Ligada, esperando um jogo"; u = "Nada é gravado até um jogo abrir."; }
            if (St.Making != "" && St.Game == "" && !St.Long) u = "Guardando a partida de " + St.Making + "…"; if (St.KeyError != "") u = "A tecla " + Teclas.Pretty(St.KeyError) + " já é de outro programa. Troque nos Ajustes.";
        }
        public static string Ultimos(Settings S) { return "os últimos " + Teclas.Span(S.ReplayMin * 60); }
        /// <summary>Pasta escrita na foto do projeto, no lugar da de teste.</summary>
        internal static string Foto;
        /// <summary>O caminho como a pessoa vê no Explorador: Vídeos\Klipa.</summary>
        public static string Curto(string p) { if (Foto != null) return Foto; try { string v = Environment.GetFolderPath(Environment.SpecialFolder.MyVideos); p = p.TrimEnd('\\'); if (v != "" && p.StartsWith(v + "\\", StringComparison.OrdinalIgnoreCase)) return "Vídeos" + p.Substring(v.Length); string[] s = p.Split('\\'); return s.Length <= 3 ? p : "…\\" + s[s.Length - 2] + "\\" + s[s.Length - 1]; } catch (Exception) { return p; } }
    }

    /// <summary>Capa clicável de um clipe. Dá para arrastar direto para uma conversa ou para uma pasta.</summary>
    public static class Capas
    {
        static readonly Dictionary<string, BitmapSource> covers = new Dictionary<string, BitmapSource>(); static readonly Dictionary<string, double> lens = new Dictionary<string, double>(); /// <summary>Tem um arquivo sendo arrastado para fora.</summary>
        public static bool Dragging;
        /// <summary>Capa e duração já feitas ficam guardadas, porque abrir cada vídeo de novo demora.</summary>
        static string Guardada(string p, string ext) { FileInfo f = new FileInfo(p); uint h = 2166136261, g = 16777619; foreach (char c in p.ToLowerInvariant() + "|" + f.Length + "|" + f.LastWriteTimeUtc.Ticks) { h = (h ^ c) * 16777619; g = (g ^ c) * 1099511627 + 7; } string d = System.IO.Path.Combine(Log.Dir, "Capas"); Directory.CreateDirectory(d); return System.IO.Path.Combine(d, h.ToString("x8") + g.ToString("x8") + ext); }
        static BitmapSource Capa(string p)
        {
            string f = Guardada(p, ".jpg"); if (File.Exists(f)) try { BitmapImage b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.UriSource = new Uri(f); b.EndInit(); b.Freeze(); return b; } catch (Exception e) { if (!(e is IOException || e is NotSupportedException || e is FormatException)) throw; }
            BitmapSource s = Cover.Of(p, 640, 360); if (s != null) try { JpegBitmapEncoder e = new JpegBitmapEncoder { QualityLevel = 88 }; e.Frames.Add(BitmapFrame.Create(s)); string t = f + "." + Guid.NewGuid().ToString("N"); using (FileStream o = File.Create(t)) e.Save(o); if (File.Exists(f)) File.Delete(t); else File.Move(t, f); foreach (FileInfo old in new DirectoryInfo(System.IO.Path.GetDirectoryName(f)).GetFiles().OrderByDescending(x => x.LastWriteTimeUtc).Skip(800)) old.Delete(); } catch (Exception e) { if (!(e is IOException || e is UnauthorizedAccessException)) throw; } return s;
        }
        static double Dura(string p)
        {
            string f = Guardada(p, ".txt"); double d; try { if (File.Exists(f) && double.TryParse(File.ReadAllText(f), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out d) && d > 0) return d; } catch (IOException) { }
            Com.InitThread(); MF.Startup(); d = MediaFile.Probe(p).Dur; try { if (d > 0) File.WriteAllText(f, d.ToString("R", System.Globalization.CultureInfo.InvariantCulture)); } catch (IOException) { } return d;
        }
        /// <summary>Capa já pronta, para as fotos do projeto.</summary>
        internal static void Pronta(string p, BitmapSource s) { covers[p] = s; }
        /// <param name="named">o nome do jogo e a data escritos na capa</param>
        public static Button Nova(ClipFile c, Grid pic, bool named, Action open)
        {
            Image im = new Image(); Border aro; pic.Children.Add(Quadro.Novo(im, named ? c.Game : null, Clips.When(c.When), named ? 22 : 12, 16, out aro)); TextBlock tag = null; if (c.Match) { tag = new TextBlock { Text = Tag(c, named), FontSize = 13, FontWeight = FontWeights.Bold, Foreground = Brushes.White }; pic.Children.Add(new Border { Child = tag, Background = new SolidColorBrush(Color.FromArgb(190, 0, 0, 0)), CornerRadius = new CornerRadius(13), Padding = new Thickness(11, 4, 11, 5), Margin = new Thickness(named ? 12 : 8), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top }); }
            Button b = U.Btn("", open, "Bare"); b.Content = pic; b.HorizontalContentAlignment = HorizontalAlignment.Stretch; b.VerticalContentAlignment = VerticalAlignment.Stretch; AutomationProperties.SetName(b, (c.Match ? "Abrir partida " : "Abrir clipe ") + c.Name); b.ToolTip = c.Name; Quadro.Toque(b, aro);
            BitmapSource s; bool have = covers.TryGetValue(c.Path, out s); if (have) im.Source = s; if (!have || c.Match && !lens.ContainsKey(c.Path)) ThreadPool.QueueUserWorkItem(delegate { BitmapSource x = null; double len = 0; if (File.Exists(c.Path)) { try { if (c.Match) len = Dura(c.Path); } catch (Exception e) { Log.Write("tamanho da partida", e); } try { x = Capa(c.Path); } catch (Exception e) { Log.Write("capa", e); } } im.Dispatcher.BeginInvoke(new Action(delegate { if (x != null) { covers[c.Path] = x; im.Source = x; } if (len > 0) { lens[c.Path] = len; tag.Text = Tag(c, named); } }), DispatcherPriority.Background); });
            Point from = new Point(); bool held = false; b.PreviewMouseLeftButtonDown += (o, e) => { from = e.GetPosition(b); held = true; }; b.PreviewMouseLeftButtonUp += delegate { held = false; }; b.PreviewMouseMove += (o, e) => { if (!held || e.LeftButton != MouseButtonState.Pressed) return; Point p = e.GetPosition(b); if (Math.Abs(p.X - from.X) < 8 && Math.Abs(p.Y - from.Y) < 8) return; held = false; Dragging = true; try { b.ReleaseMouseCapture(); DragDrop.DoDragDrop(b, new DataObject(DataFormats.FileDrop, new[] { c.Path }), DragDropEffects.Copy); } catch (Exception x) { Log.Write("arrastar clipe", x); } finally { Dragging = false; } e.Handled = true; }; return b;
        }
        static string Tag(ClipFile c, bool wide) { double d; int n = c.Match && wide ? Marcas.Read(c.Path).Length : 0; return (c.Kept ? "Guardada" : "Partida inteira") + (lens.TryGetValue(c.Path, out d) ? "  " + U.Short(d) : "") + (n == 0 ? "" : n == 1 ? "  1 momento" : "  " + n + " momentos"); }
    }

    public sealed class Cantinho : Window
    {
        Settings S; public RecState St = new RecState(); readonly StackPanel all = new StackPanel(); readonly Escolha pick; readonly ContentControl pasta = new ContentControl { Focusable = false }; readonly DockPanel foot; List<ClipFile> seen; public bool Aberta; public Action Fechou; readonly Luzes back = new Luzes(); readonly Titulo head = new Titulo("", 44, 2) { MaxHeight = 92, OneLine = 30 }; readonly TextBlock state, sub, none; readonly CheckBox live; readonly Button main, lng; readonly UniformGrid thumbs = new UniformGrid { Columns = 2, Margin = new Thickness(0, 18, -10, 0) }; readonly Grid acts = new Grid { Margin = new Thickness(0, 18, 0, 0) }; readonly DispatcherTimer beat = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) }; readonly Queue<RecAsk> queue = new Queue<RecAsk>(); bool asking, gone; bool? asked; int serial = -1; string lit = ""; public bool Quiet;
/// <summary>Um programa só cuida das telas pequenas. Depois de usado ele fica escondido e pronto por três minutos, e sai antes disso se um jogo abrir.</summary>
        public static int Open(string[] a)
        {
            bool first; using (Mutex m = new Mutex(true, Wire.Id + ".canto", out first))
            {
                if (!first) return 0; try { /* o Windows aprende o que este programa usa ao abrir, e prepara tudo ao mesmo tempo na próxima vez */ string d = System.IO.Path.Combine(Log.Dir, "Partida-rapida"); Directory.CreateDirectory(d); System.Runtime.ProfileOptimization.SetProfileRoot(d); System.Runtime.ProfileOptimization.StartProfile("canto"); } catch (Exception e) { Log.Write("partida rápida", e); }
                Application app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown }; app.DispatcherUnhandledException += (o, e) => { Log.Write("cantinho", e.Exception); e.Handled = true; }; Settings s = Agent.LoadSettings(); RecApp.Setup(s); Cantinho k = new Cantinho(s); DiretoTela t = null; bool sai = false;
                DispatcherTimer idle = new DispatcherTimer { Interval = TimeSpan.FromMinutes(3) }; Func<bool> livre = () => !k.Aberta && (t == null || !t.Aberta); Action fim = delegate { idle.Stop(); if (sai && livre()) app.Shutdown(); else idle.Start(); }; idle.Tick += delegate { if (livre()) app.Shutdown(); }; k.Fechou = fim;
                Action<int> faz = n => { if (n == 2) { sai = true; if (livre()) app.Shutdown(); return; } sai = false; idle.Stop(); if (n == 0) { k.Abre(); return; } /* as cores ou a lista podem ter mudado desde a última vez */ if (t == null || !t.Aberta) { if (t != null) t.Close(); Settings z = Agent.LoadSettings(); RecApp.Setup(z); t = new DiretoTela(z, (q, w, som) => k.Send("direto", w, som ? 1 : 0, q)) { Fechou = fim }; } t.Abre(); };
                WaitHandle[] w8 = { Wire.Aviso("canto"), Wire.Aviso("direto"), Wire.Aviso("sai") }; Thread ear = new Thread(delegate () { while (true) { int n = WaitHandle.WaitAny(w8); app.Dispatcher.BeginInvoke(new Action(() => faz(n))); } }); ear.IsBackground = true; ear.Start(); idle.Start(); app.Dispatcher.BeginInvoke(new Action(k.Aquece), DispatcherPriority.Background); return app.Run();
            }
        }
        /// <summary>Monta a telinha fora da vista, para o primeiro clique já encontrar tudo pronto.</summary>
        void Aquece() { if (Aberta || quente) return; quente = true; ShowActivated = false; Show(); if (!Aberta) Hide(); ShowActivated = true; }
        bool quente;
        public void Abre()
        {
            if (Aberta) { Quit(); return; } Settings n = Agent.LoadSettings(); bool look = n.Theme != S.Theme, dir = n.ClipFolder != S.ClipFolder; S = n; if (look) { U.ApplyTheme(S); lit = ""; } if (dir) { seen = null; Pasta_(); } St.On = S.Replay; pick.Visibility = Visibility.Collapsed; Partes(); Aberta = true; gone = false; asked = null; Paint(); quente = true; Show(); Place(); Activate(); Native.SetForegroundWindow(new WindowInteropHelper(this).Handle); Chega(all, 22); beat.Start(); Poll(); Rescan();
        }
        /// <summary>A entrada curta das telas pequenas.</summary>
        internal static void Chega(FrameworkElement e, double from) { if (!SystemParameters.ClientAreaAnimation) return; TranslateTransform t = new TranslateTransform(); e.RenderTransform = t; t.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(from, 0, TimeSpan.FromMilliseconds(170)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } }); e.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(120))); }
        /// <summary>Cantos redondos e a cor da moldura do Windows.</summary>
        internal static void Cantos_(Window w) { IntPtr p = new WindowInteropHelper(w).Handle; int v = U.Dark ? 1 : 0; Native.DwmSetWindowAttribute(p, 20, ref v, 4); v = 2; Native.DwmSetWindowAttribute(p, 33, ref v, 4); }
        public Cantinho(Settings s)
        {
            S = s; St.On = s.Replay; Title = "Klipa"; Width = 392; SizeToContent = SizeToContent.Height; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; Topmost = true; WindowStartupLocation = WindowStartupLocation.Manual; Left = Top = -9000; UseLayoutRounding = true; SnapsToDevicePixels = true; FontFamily = Letra.Texto; FontWeight = FontWeights.SemiBold; SetResourceReference(BackgroundProperty, "Bg"); WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = 0, ResizeBorderThickness = new Thickness(0), GlassFrameThickness = new Thickness(0, 0, 0, 1), CornerRadius = new CornerRadius(0), UseAeroCaptionButtons = false });
            Grid root = new Grid(); root.SetResourceReference(Panel.BackgroundProperty, "Bg"); root.SetResourceReference(System.Windows.Documents.TextElement.ForegroundProperty, "Text"); root.Children.Add(all);
            // ---- a arte e o nome do jogo ----
            Grid top = new Grid { Height = 172, ClipToBounds = true }; top.Children.Add(back); /* a luz termina macia no preto do painel */ Border fim = new Border { Height = 90, VerticalAlignment = VerticalAlignment.Bottom, IsHitTestVisible = false }; fim.SetResourceReference(Border.BackgroundProperty, "LuzFim"); top.Children.Add(fim); top.Children.Add(Logo.Pequeno()); Button set = U.Icon("\uE713", "Ajustes", () => Go("?ajustes")), off = U.Icon("\uE7E8", "Fechar de vez", () => { Quit(); ThreadPool.QueueUserWorkItem(delegate { try { Wire.Ask(new RecAsk { C = "sair" }, 1500); } catch (Exception e) { Log.Write("fechar de vez", e); } Wire.Aviso("sai").Set(); }); }), min = U.Icon("\uE921", "Minimizar", Quit); StackPanel tr = U.H(2, set, off, min); tr.HorizontalAlignment = HorizontalAlignment.Right; tr.VerticalAlignment = VerticalAlignment.Top; tr.Margin = new Thickness(0, 10, 10, 0); top.Children.Add(tr); head.MaxWidth = 352; head.VerticalAlignment = VerticalAlignment.Bottom; head.Margin = new Thickness(20, 0, 20, 4); top.Children.Add(head); all.Children.Add(top);
            // ---- a chave e os botões ----
            state = U.T("", 16, "Text"); state.FontWeight = FontWeights.Bold; sub = U.T("", 14, "Mut"); live = new CheckBox { Style = (Style)Application.Current.FindResource("Live"), VerticalAlignment = VerticalAlignment.Center, LayoutTransform = new ScaleTransform(.74, .74), Margin = new Thickness(0, 0, 18, 0) }; AutomationProperties.SetName(live, "Live Screen"); live.Click += delegate { asked = live.IsChecked == true; Send("ligar", asked == true ? 1 : 0); }; StackPanel says = U.V(state, sub); says.VerticalAlignment = VerticalAlignment.Center; DockPanel sw = new DockPanel { MinHeight = 40 }; DockPanel.SetDock(live, Dock.Left); sw.Children.Add(live); sw.Children.Add(says);
            main = U.Btn("", () => Send(St.Long ? "direto" : "clipar"), "Pill"); System.Windows.Shapes.Ellipse dot = new System.Windows.Shapes.Ellipse { Width = 11, Height = 11, VerticalAlignment = VerticalAlignment.Center }; dot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, "Rec"); lng = U.Btn("", () => { if (St.Game != "" || St.Long) { Send("direto"); return; } bool open = pick.Visibility != Visibility.Visible; pick.Visibility = open ? Visibility.Visible : Visibility.Collapsed; if (open) pick.Atualiza(); Partes(); }, "Glass"); lng.Content = U.H(10, dot, new TextBlock { Text = "Gravar direto" }); AutomationProperties.SetName(lng, "Gravar direto"); main.Height = lng.Height = 44; main.FontSize = lng.FontSize = 15; main.Padding = lng.Padding = new Thickness(12, 0, 12, 0); acts.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.25, GridUnitType.Star) }); acts.ColumnDefinitions.Add(new ColumnDefinition()); acts.Children.Add(main); acts.Children.Add(lng);
            // ---- os últimos, e a pasta ----
            none = U.T("Nenhum clipe ainda", 14, "Mut"); none.Margin = new Thickness(0, 18, 0, 0); pick = new Escolha(S, 226, (q, w, som) => { Quit(); Send("direto", w, som ? 1 : 0, q); }) { Margin = new Thickness(0, 16, 0, 6), Visibility = Visibility.Collapsed }; Pasta_(); Button app = U.Btn("Abrir o Recorder", () => Go(""), "Quiet"); app.Height = 34; app.FontSize = 14; app.Padding = new Thickness(10, 0, 10, 0); app.Margin = new Thickness(0, 0, -10, 0); foot = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 8, 0, 0) }; DockPanel.SetDock(app, Dock.Right); foot.Children.Add(app); foot.Children.Add(pasta); StackPanel body = U.V(sw, acts, pick, none, thumbs, foot); body.Margin = new Thickness(20, 12, 20, 14); all.Children.Add(body); Content = root;
            SizeChanged += delegate { Place(); }; Deactivated += delegate { if (!Quiet && !Capas.Dragging) Quit(); }; PreviewKeyDown += (o, e) => { if (e.Key == Key.Escape) Quit(); }; beat.Tick += delegate { Poll(); }; Closing += delegate { gone = true; }; Closed += delegate { beat.Stop(); };
            SourceInitialized += delegate { Cantos_(this); };
            Paint(); Rescan();
        }
        void Pasta_() { pasta.Content = Pasta(S.ClipFolder, () => { RecWindow.Folder(S.ClipFolder); Quit(); }); }
        /// <summary>Escolhendo o que gravar, os clipes dão lugar à lista.</summary>
        void Partes() { bool p = pick.Visibility == Visibility.Visible; thumbs.Visibility = foot.Visibility = p ? Visibility.Collapsed : Visibility.Visible; none.Visibility = p || seen == null || seen.Count > 0 ? Visibility.Collapsed : Visibility.Visible; }
        /// <summary>Botão com o caminho da pasta onde tudo é salvo.</summary>
        public static Button Pasta(string folder, Action open) { Button b = U.IconText("\uE838", Falas.Curto(folder), open, "Quiet"); b.Height = 34; b.FontSize = 14; b.Padding = new Thickness(10, 0, 10, 0); b.Margin = new Thickness(-10, 0, 0, 0); b.MaxWidth = 232; b.HorizontalAlignment = HorizontalAlignment.Left; b.ToolTip = folder; AutomationProperties.SetName(b, "Abrir a pasta"); return b; }
        void Place() { if (Quiet || !Aberta) return; Rect r = SystemParameters.WorkArea; Left = r.Right - ActualWidth - 12; Top = Math.Max(r.Top, r.Bottom - ActualHeight - 12); }
        void Quit() { if (Quiet || !Aberta) return; Aberta = false; gone = true; beat.Stop(); Hide(); ThreadPool.QueueUserWorkItem(delegate { try { Wire.Ask(new RecAsk { C = "cantofoi" }, 300); } catch (Exception) { } }); if (Fechou != null) Fechou(); }
        void Go(string what) { RecApp.Abrir(what); Quit(); }
        void Send(string c, double a = 0, double b = 0, string t = "") { lock (queue) queue.Enqueue(new RecAsk { C = c, A = a, B = b, T = t }); Poll(); }
        void Poll()
        {
            if (asking || Quiet) return; asking = true; RecAsk q; lock (queue) q = queue.Count > 0 ? queue.Dequeue() : new RecAsk(); ThreadPool.QueueUserWorkItem(delegate { RecState s = null; try { s = Wire.Ask(q, 1200); } catch (Exception e) { if (!(e is IOException || e is TimeoutException)) Log.Write("cantinho", e); } Dispatcher.BeginInvoke(new Action(delegate { asking = false; if (gone) { lock (queue) if (queue.Count > 0) Poll(); return; } if (s == null) { ThreadPool.QueueUserWorkItem(delegate { RecApp.Wake(); }); return; } if (q.C == "ligar") asked = null; Got(s); lock (queue) if (queue.Count > 0) Poll(); })); });
        }
        public void Got(RecState s) { St = s; Paint(); if (s.Serial != serial) { serial = s.Serial; Rescan(); } }
        void Paint()
        {
            string h, a, u; Falas.De(St, S, out h, out a, out u); head.Text = h; state.Text = a; sub.Text = u.Replace(". Partida", ".\nPartida"); sub.Visibility = u == "" ? Visibility.Collapsed : Visibility.Visible; live.IsChecked = asked ?? St.On; live.Visibility = St.Long ? Visibility.Collapsed : Visibility.Visible;
            bool run = St.Running || St.Long || St.Saving; main.Content = St.Long ? "Parar e salvar" : St.Saving ? "Salvando…" : "Salvar " + Teclas.Span(S.ReplayMin * 60); main.IsEnabled = !St.Saving; main.Visibility = run ? Visibility.Visible : Visibility.Collapsed; main.Margin = new Thickness(0, 0, St.Long ? 0 : 10, 0); lng.Visibility = St.Long ? Visibility.Collapsed : Visibility.Visible; Grid.SetColumnSpan(main, St.Long ? 2 : 1); Grid.SetColumn(lng, run ? 1 : 0); Grid.SetColumnSpan(lng, run ? 1 : 2);
            string want = St.Long || St.Running && !St.Frozen ? "gravando" : (asked ?? St.On) ? "ligada" : "prata"; if (want == lit) return; lit = want; back.Mostrar(want);
        }
        public void Rescan() { string f = S.ClipFolder; int fit = SystemParameters.WorkArea.Height < 700 ? 2 : 4; ThreadPool.QueueUserWorkItem(delegate { List<ClipFile> l; try { l = Clips.Scan(f).Take(fit).ToList(); } catch (Exception e) { Log.Write("clipes", e); return; } Dispatcher.BeginInvoke(new Action(delegate { if (seen != null && seen.Count == l.Count && seen.Zip(l, (x, y) => x.Path == y.Path && x.Size == y.Size).All(x => x)) return; seen = l; Partes(); thumbs.Children.Clear(); foreach (ClipFile c in l) { ClipFile k = c; Button b = Capas.Nova(c, new Grid { Height = 96 }, false, () => Go(k.Path)); b.Margin = new Thickness(0, 0, 10, 10); b.ToolTip = c.Game + ", " + Clips.When(c.When); thumbs.Children.Add(b); } })); }); }
    }
}

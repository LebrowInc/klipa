// Exportar e Configurações.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

namespace Klipa
{
    public sealed class ExportSheet : StackPanel, IRodape
    {
        readonly MainWindow win; readonly Editor ed; int fmt, res = -1, fps, q = 2; string name; bool some; Tira tira; ExportJob job; readonly StackPanel form = new StackPanel(); readonly Border pe = new Border { Margin = new Thickness(28, 0, 28, 0) }; public FrameworkElement Rodape { get { return pe; } } TextBlock info, warn; Button go; static readonly bool hevc = MF.HardwareEncoder(G.HEVC) != null, av1 = MF.HardwareEncoder(G.AV1) != null, h264 = MF.HardwareEncoder(G.H264) != null;
        static readonly int[] Sides = { 480, 720, 1080, 1440, 2160, 4320 }; static readonly string[] SideNames = { "480p", "720p", "1080p Full HD", "1440p 2K", "2160p 4K", "4320p 8K" }; static readonly double[] Fps = { 24, 25, 30, 50, 60 };
        public ExportSheet(MainWindow w)
        {
            win = w; ed = w.Ed; some = ed.P.Trecho; Margin = new Thickness(24, 20, 24, 22); name = ed.FilePath == null ? "Meu vídeo" : Path.GetFileNameWithoutExtension(ed.FilePath); /* o jeito da última vez, sem passar do que o projeto tem */ double pf = win.S.ExpFps > 0 ? Math.Min(win.S.ExpFps, ed.P.Fps) : ed.P.Fps; fps = Array.IndexOf(Fps, pf); if (fps < 0) fps = Math.Max(0, Array.IndexOf(Fps, ed.P.Fps)); if (Array.IndexOf(Fps, ed.P.Fps) < 0 && Array.IndexOf(Fps, pf) < 0) fps = 2; q = Math.Max(0, Math.Min(3, win.S.ExpQ)); fmt = Math.Max(0, Math.Min(F.Length - 1, win.S.ExpFmt)); if (fmt == 1 && !hevc || fmt == 2 && !av1) fmt = 0; Cabe(); Margin = new Thickness(0); head.Margin = new Thickness(28, 22, 28, 0); Children.Add(head); band.SetResourceReference(BackgroundProperty, "Raise"); band.Children.Add(ink); band.SizeChanged += delegate { band.Clip = new RectangleGeometry(new Rect(0, 0, band.ActualWidth, band.ActualHeight), 12, 12); Fill(); }; Children.Add(band); form.Margin = new Thickness(28, 16, 28, 0); Children.Add(form); if (win.Job == null) Form(); else Follow();
        }
        /// <summary>Exportando, a barra é o rastro do logo avançando até o fim.</summary>
        readonly Grid band = new Grid { Height = 40, ClipToBounds = true, Margin = new Thickness(28, 14, 28, 0), Visibility = Visibility.Collapsed }; readonly Titulo head = new Titulo("Exportar", 46); readonly Border ink = new Border { Background = Logo.Luz, BorderBrush = Logo.Claro, BorderThickness = new Thickness(0, 0, 3, 0), HorizontalAlignment = HorizontalAlignment.Left, Width = 0 }; double done;
        void Fill() { ink.Width = Math.Max(3, band.ActualWidth * done); }
        /// <summary>O tamanho que a pessoa escolheu ou, sem escolha, o do projeto; nunca maior que ele.</summary>
        void Cabe() { int side = Math.Min(ed.P.W, ed.P.H); if (win.S.ExpSide > 0) side = Math.Min(side, win.S.ExpSide); res = 0; for (int i = 0; i < Sides.Length; i++) if (Sides[i] <= side + 8) res = i; if (res == 5 && F[fmt] == OutFormat.H264) res = 4; }
        static readonly OutFormat[] F = { OutFormat.H264, OutFormat.HEVC, OutFormat.AV1, OutFormat.Gif, OutFormat.Mp3, OutFormat.M4a, OutFormat.Wav };
        void Size(out int w, out int h) { double k = (double)Sides[res] / Math.Min(ed.P.W, ed.P.H); if (F[fmt] == OutFormat.Gif) k = Math.Min(k, 480.0 / Math.Min(ed.P.W, ed.P.H)); w = (int)Math.Round(ed.P.W * k / 2) * 2; h = (int)Math.Round(ed.P.H * k / 2) * 2; double m = Math.Min(1, (F[fmt] == OutFormat.H264 ? 4096.0 : 8192.0) / Math.Max(w, h)); if (m < 1) { w = (int)(w * m / 2) * 2; h = (int)(h * m / 2) * 2; } }
        void Form()
        {
            head.Text = "Exportar"; done = 0; Fill(); band.Visibility = Visibility.Collapsed; form.Children.Clear(); OutFormat f = F[fmt]; bool v = ExportJob.HasVideo(f); if (f == OutFormat.Gif) res = 0; Func<string, UIElement, StackPanel> part = (t, e) => { TextBlock h = U.T(t, 14, "Text"); h.FontWeight = FontWeights.Bold; h.Margin = new Thickness(0, 0, 0, 6); StackPanel p = U.V(h, e); p.Margin = new Thickness(0, 0, 0, 10); return p; };
            string[] fn = { "MP4", "MP4 leve", "AV1", "GIF", "MP3", "M4A", "WAV" }, fd = { "Abre em tudo", "Arquivo menor, para aparelhos novos", "O menor de todos, para aparelhos novos", "Sem som", "Só o som", "Só o som, arquivo menor", "Só o som, sem perda" };
            Func<int, bool> can = i => !(i == 1 && !hevc || i == 2 && !av1); TextBlock about = U.Note(fd[fmt]); about.Margin = new Thickness(0, 0, 0, 0); form.Children.Add(U.CardBox(part("Formato", U.V(U.Chips(fn, fmt, i => { bool gif = F[fmt] == OutFormat.Gif; fmt = i; if (gif) Cabe(); if (F[fmt] == OutFormat.H264 && res == 5) res = 4; win.S.ExpFmt = fmt; win.S.Save(); Form(); }, can), about))));
            if (v) { string[] sn = { "480p", "720p", "Full HD", "2K", "4K", "8K" }; StackPanel p = part("Tamanho", U.Chips(sn, res, i => { res = i; if (f != OutFormat.Gif) { win.S.ExpSide = Sides[i]; win.S.Save(); } if (res == 5 && F[fmt] == OutFormat.H264) { fmt = hevc ? 1 : 2; Form(); return; } Calc(); }, i => (i != 5 || hevc || av1) && (f != OutFormat.Gif || i == 0))); if (f != OutFormat.Gif) { WrapPanel two = new WrapPanel { Margin = new Thickness(0, 14, 0, 0) }; StackPanel ql = part("Qualidade", U.Chips(new[] { "Leve", "Boa", "Alta", "Máxima" }, q, i => { win.S.ExpQ = q = i; win.S.Save(); Calc(); })), fp = part("Quadros por segundo", U.Chips(Fps.Select(z => z.ToString()).ToArray(), fps, i => { fps = i; win.S.ExpFps = Fps[i]; win.S.Save(); Calc(); })); ql.Margin = new Thickness(0, 0, 28, 0); fp.Margin = new Thickness(0); two.Children.Add(ql); two.Children.Add(fp); p.Children.Add(two); } ((FrameworkElement)p.Children[p.Children.Count - 1]).Margin = new Thickness(0); form.Children.Add(U.CardBox(p)); }
            if (ed.P.Duration > .3) { double a0 = some && ed.P.Trecho ? ed.P.De : 0, b0 = some && ed.P.Trecho ? Math.Min(ed.P.Ate, ed.P.Duration) : ed.P.Duration; if (tira != null) { a0 = tira.A; b0 = tira.B; } StackPanel p = part("Trecho", U.Chips(new[] { "Vídeo inteiro", "Só um trecho" }, some ? 1 : 0, i => { some = i == 1; Form(); })); if (some) { Tira k = tira = new Tira(ed, a0, b0) { Margin = new Thickness(-9, 10, -9, 4) }; TextBlock at = U.T("", 13, "Mut"); Action tell = delegate { at.Text = Exato(k.A) + " a " + Exato(k.B); }; k.Moved += delegate { tell(); Calc(); }; tell(); p.Children.Add(k); p.Children.Add(at); } p.Margin = new Thickness(0); form.Children.Add(U.CardBox(p)); }
            TextBox n = new TextBox { Text = name }; n.TextChanged += delegate { name = n.Text; Calc(); }; TextBlock pl = U.T(win.S.ExportDir, 12, "Mut"); pl.TextTrimming = TextTrimming.CharacterEllipsis; pl.TextWrapping = TextWrapping.NoWrap; pl.VerticalAlignment = VerticalAlignment.Center; DockPanel dp = new DockPanel(); Button br = U.Btn("Trocar", () => { string s = SettingsSheet.Folder(win.S.ExportDir); if (s != null) { win.S.ExportDir = s; win.S.Save(); pl.Text = s; } }); br.SetResourceReference(Control.BackgroundProperty, "Hover"); DockPanel.SetDock(br, Dock.Right); br.Margin = new Thickness(8, 0, 0, 0); dp.Children.Add(br); dp.Children.Add(pl); form.Children.Add(U.CardBox(U.V(U.Field("Nome", n), U.Field("Pasta", dp))));
            info = U.T("", 16, "Text"); info.FontWeight = FontWeights.Bold; warn = U.Note(""); warn.Margin = new Thickness(0, 4, 0, 0); go = U.Btn("Exportar", Start, "Pill"); System.Windows.Automation.AutomationProperties.SetName(go, "Exportar agora"); go.VerticalAlignment = VerticalAlignment.Center; Button no = U.Btn("Cancelar", win.CloseSheet, "Quiet"); no.VerticalAlignment = VerticalAlignment.Center; StackPanel r = U.H(8, no, go); DockPanel end = new DockPanel { Margin = new Thickness(0, 14, 0, 22) }; DockPanel.SetDock(r, Dock.Right); end.Children.Add(r); StackPanel tx = U.V(info, warn); tx.VerticalAlignment = VerticalAlignment.Center; end.Children.Add(tx); pe.Child = end; Calc();
        }
        static string Exato(double t) { return (int)(t / 60) + ":" + (t % 60).ToString("00.0"); } double Len { get { return some && tira != null ? tira.B - tira.A : ed.P.Duration; } }
        void Calc()
        {
            if (info == null) return; OutFormat f = F[fmt]; double d = Len; int w, h; Size(out w, out h); double b = f == OutFormat.Mp3 ? 40000 * d : f == OutFormat.M4a ? 24000 * d : f == OutFormat.Wav ? 192000 * d : f == OutFormat.Gif ? w * (double)h * Math.Min(25, ed.P.Fps) * d * 0.35 : (ExportJob.SuggestBitrate(f, w, h, Fps[fps], q) + 192000) / 8.0 * d; info.Text = (ExportJob.HasVideo(f) ? w + "×" + h + ",  " : "") + U.Short(d) + ",  até " + U.Bytes(b); string s = "";
            if (ExportJob.HasVideo(f)) { int big = ed.P.All.Where(c => c.Kind == MediaKind.Video || c.Kind == MediaKind.Image).Select(c => Math.Min(c.SrcW, c.SrcH)).DefaultIfEmpty(0).Max(); if (res == 5) s = "8K deixa o PC lento enquanto exporta. "; if (big > 0 && Math.Min(w, h) > big * 1.15) s += "Seus vídeos têm no máximo " + big + "p. "; if (f != OutFormat.Gif && !(win.S.Hw && (f == OutFormat.H264 ? h264 : f == OutFormat.HEVC ? hevc : av1))) s += win.S.Hw ? "Sua placa não acelera este formato. " : "A placa de vídeo está desligada nas Configurações. "; if (f == OutFormat.Gif && d > 20) s += "GIF longo fica enorme. "; } warn.Text = s;
            try { DriveInfo di = new DriveInfo(Path.GetPathRoot(win.S.ExportDir)); if (di.AvailableFreeSpace < b * 1.05) warn.Text += "Falta espaço: restam " + U.Bytes(di.AvailableFreeSpace) + " nesse disco."; } catch (Exception) { } go.IsEnabled = name.Trim().Length > 0;
        }
        void Start()
        {
            OutFormat f = F[fmt]; string n = string.Join("-", name.Trim().Split(Path.GetInvalidFileNameChars())), dir = win.S.ExportDir; try { Directory.CreateDirectory(dir); } catch (Exception e) { warn.Text = "Não foi possível usar essa pasta: " + e.Message; return; } string p = Path.Combine(dir, n + ExportJob.Ext(f)); for (int i = 2; File.Exists(p); i++) p = Path.Combine(dir, n + " (" + i + ")" + ExportJob.Ext(f)); int w, h; Size(out w, out h);
            if (some && tira != null && (Math.Abs(ed.P.De - tira.A) > .001 || Math.Abs(ed.P.Ate - tira.B) > .001)) ed.SetRange(tira.A, tira.B);
            job = new ExportJob { From = some && tira != null ? tira.A : 0, To = some && tira != null ? tira.B : 0, Path = p, Format = f, W = w, H = h, Fps = f == OutFormat.Gif ? 15 : Fps[fps], Hardware = win.S.Hw, Bitrate = ExportJob.SuggestBitrate(f, Math.Max(2, w), Math.Max(2, h), Fps[fps], q) }; win.Export(job); Follow(); job.Start(ed.P);
        }
        /// <summary>A exportação pertence à janela: esta folha só mostra, e pode fechar e abrir de novo no meio.</summary>
        void Follow() { job = win.Job; Running(job.Path); job.Changed += Heard; Progress(); }
        void Heard() { Dispatcher.BeginInvoke(new Action(Progress)); }
        bool going; TextBlock left; StackPanel foot;
        void Running(string p)
        {
            form.Children.Clear(); pe.Child = null; going = true; head.Text = "0%"; band.Visibility = Visibility.Visible; left = U.T("Preparando", 15, "Text"); TextBlock w = U.Note(Path.GetFileName(p)); w.Margin = new Thickness(0, 12, 0, 0); Button keep = U.Btn("Continuar editando", win.CloseSheet, "Primary"); keep.Margin = new Thickness(8, 0, 0, 0); keep.TabIndex = 0; Button stop = U.Btn("Cancelar", () => { job.Cancel = true; left.Text = "Cancelando"; }, "Quiet"); stop.TabIndex = 1; foot = U.H(0, stop, keep); foot.HorizontalAlignment = HorizontalAlignment.Right; foot.Margin = new Thickness(0, 18, 0, 24); foreach (UIElement e in new UIElement[] { left, w, foot }) form.Children.Add(e);
        }
        void Progress()
        {
            if (!going) return; done = job.Progress; Fill(); head.Text = (int)(job.Progress * 100) + "%"; left.Text = job.Status; if (!job.Finished || foot.Tag != null) return; foot.Tag = 1; foot.Children.Clear();
            if (job.Error == "cancelado") { Leave(); Form(); return; } if (job.Error != null) { head.Text = "Não exportou"; done = 0; Fill(); band.Visibility = Visibility.Collapsed; left.Text = job.Error; left.SetResourceReference(TextBlock.ForegroundProperty, "Err"); foot.Children.Add(U.Btn("Voltar", () => { Leave(); Form(); })); return; }
            head.Text = "Vídeo pronto"; done = 1; Fill(); string t = job.Elapsed < 60 ? job.Elapsed.ToString("0.0") + " s" : U.Short(job.Elapsed) + " min"; left.Text = "Feito em " + t + ",  " + U.Bytes(new FileInfo(job.Path).Length); string p = job.Path; Button a = U.Btn("Mostrar na pasta", () => MainWindow.Reveal(p)), b = U.Btn("Assistir", () => { try { Process.Start(p); } catch (Exception e) { win.Notice(e.Message, true); } }, "Primary"); a.Margin = new Thickness(8, 0, 0, 0); b.Margin = new Thickness(8, 0, 0, 0); foot.Children.Add(U.Btn("Fechar", win.CloseSheet, "Quiet")); foot.Children.Add(a); foot.Children.Add(b); if (Apoio.Due(win.S)) form.Children.Add(Apoio.Cartao(win.S, win.Notice)); if (!win.IsActive && win.S.ClipSound) System.Media.SystemSounds.Asterisk.Play();
        }
        void Leave() { going = false; if (job != null) { job.Changed -= Heard; if (job.Finished) win.Export(null); } }
        public void Closed() { Leave(); }
        public ExportJob Job { get { return job; } } public void TestStart() { Start(); }
    }

    public sealed class SettingsSheet : DockPanel
    {
        readonly MainWindow win; readonly Settings s; readonly StackPanel nav = new StackPanel(), page = new StackPanel { Margin = new Thickness(24, 18, 24, 24) }; readonly ScrollViewer sv; static readonly string[][] P = { new[] { "geral", "Geral" }, new[] { "som", "Som" }, new[] { "keys", "Atalhos" }, new[] { "perf", "Desempenho" }, new[] { "priv", "Privacidade" }, new[] { "about", "Sobre" } }; AudioCapture test; readonly DispatcherTimer meter = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
        public SettingsSheet(MainWindow w, string p)
        {
            win = w; s = w.S; nav.Margin = new Thickness(28, 26, 0, 12); nav.Width = 186; DockPanel.SetDock(nav, Dock.Left); Children.Add(nav); foreach (string[] q in P) { string k = q[0]; RadioButton r = new RadioButton { Content = q[1], Style = (Style)Application.Current.FindResource("Word"), GroupName = "cfg", IsChecked = k == p }; r.Click += delegate { Show(k); }; nav.Children.Add(r); }
            Grid g = new Grid(); sv = U.Scroll(page); g.Children.Add(sv); Button x = U.Icon("\uE8BB", "Fechar", win.CloseSheet); x.FontSize = 11; x.HorizontalAlignment = HorizontalAlignment.Right; x.VerticalAlignment = VerticalAlignment.Top; x.Margin = new Thickness(0, 12, 14, 0); g.Children.Add(x); Children.Add(g); DispatcherTimer bt = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) }; bt.Tick += delegate { if (beat != null) beat(); }; bt.Start(); Unloaded += delegate { bt.Stop(); Stop(); }; Show(p);
        }
        string now = ""; void Stop() { meter.Stop(); beat = null; AudioCapture t = test; test = null; if (t != null) System.Threading.ThreadPool.QueueUserWorkItem(delegate { t.Dispose(); }); }
        StackPanel card; Action beat;
        /// <summary>Cada título abre um cartão; o que vem depois entra nele.</summary>
        void A(UIElement e) { if (card == null) Card_(); card.Children.Add(e); }
        void Card_() { card = new StackPanel(); page.Children.Add(U.CardBox(card)); }
        void H(string t) { if (page.Children.Count == 0) { Titulo b = new Titulo(t, 40) { Margin = new Thickness(-1, 0, 40, 14) }; page.Children.Add(b); card = null; return; } Card_(); TextBlock h = U.Head(t); h.Margin = new Thickness(0, 0, 0, 6); card.Children.Add(h); }
        void T(string t, bool v, Action<bool> a) { A(U.Toggle(t, v, x => { a(x); s.Save(); })); }
        public static string Folder(string now) { using (System.Windows.Forms.FolderBrowserDialog d = new System.Windows.Forms.FolderBrowserDialog { SelectedPath = Directory.Exists(now) ? now : "" }) return d.ShowDialog() == System.Windows.Forms.DialogResult.OK ? d.SelectedPath : null; }
        public void Show(string k) { Stop(); page.Children.Clear(); card = null; now = k; sv.ScrollToTop(); switch (k) { case "geral": General(); break; case "perf": Perf(); break; case "som": Sound(); break; case "keys": Keys(); break; case "priv": Priv(); break; case "about": About(); break; } }
        void General()
        {
            H("Geral"); H("Aparência"); A(new Temas(s.Theme, i => { win.Theme(i); Show("geral"); }) { Margin = new Thickness(0, 2, 0, 14) }); A(U.Field("Controles visíveis", U.Segment(new[] { "Rápido", "Completo", "Pro" }, s.Level, win.SetLevel)));
            H("Projeto"); T("Salvar sozinho", s.AutoSave, v => s.AutoSave = v);
        }
        void Perf()
        {
            H("Desempenho"); H("Placa de vídeo"); T("Usar a placa de vídeo", s.Hw, v => { s.Hw = v; Proxy.Hardware = v; win.Ed.Player.Configure(v, s.Quality); }); A(U.Note("Desligue só se a imagem falhar.")); string h = MF.HardwareEncoder(G.H264), e = MF.HardwareEncoder(G.HEVC), a = MF.HardwareEncoder(G.AV1); A(U.Note("Placa: " + (win.Ed.Player.GpuName == "" ? "nenhuma" : win.Ed.Player.GpuName) + "\nExporta pela placa: " + (string.Join(", ", new[] { h != null ? "H.264" : null, e != null ? "HEVC" : null, a != null ? "AV1" : null }.Where(x => x != null).DefaultIfEmpty("nada")))));
            H("Vídeos 4K"); T("Editar com uma versão leve", s.AutoProxy, v => s.AutoProxy = v); long sz = 0; try { if (Directory.Exists(Proxy.Dir)) sz = new DirectoryInfo(Proxy.Dir).GetFiles().Sum(f => f.Length); } catch (IOException) { } Button b = U.Btn("Apagar versões leves" + (sz > 0 ? " (" + U.Bytes(sz) + ")" : ""), () => { Proxy.Clear(); win.Ed.Player.Configure(s.Hw, s.Quality); Show("perf"); }); b.HorizontalAlignment = HorizontalAlignment.Left; b.IsEnabled = sz > 0; A(b);
            H("Vozes separadas"); Func<List<string>> used = () => win.Ed.P.All.Where(c => c.Voz > 0).Concat(Falado.Quem(win.Ed.P)).Select(c => VozFeita.Of(c.Path, c.Sound)).Where(v => v != null).Select(v => v.Folder).ToList(); long vs = VozFeita.Bytes(used()); Button q = U.Btn("Apagar as que não estão em uso" + (vs > 0 ? " (" + U.Bytes(vs) + ")" : ""), () => { VozFeita.Clear(used()); Show("perf"); }); q.HorizontalAlignment = HorizontalAlignment.Left; q.IsEnabled = vs > 0; A(q);
        }
        Button KeyBtn(string now, Func<string, string> took)
        {
            Button b = new Button { Content = now, MinWidth = 110 }; bool wait = false; b.Click += delegate { wait = true; b.Content = "Aperte a tecla"; }; b.PreviewKeyDown += (o, e) => { if (!wait) return; e.Handled = true; string g = Teclas.Gesture(e); if (g == null) return; wait = false; b.Content = g == "Escape" ? now : took(g); now = (string)b.Content; }; b.LostKeyboardFocus += delegate { if (wait) { wait = false; b.Content = now; } }; b.SetResourceReference(Control.BackgroundProperty, "Hover"); return b;
        }
        void Sound()
        {
            H("Som"); H("Microfone"); List<AudioDevice> l = new List<AudioDevice>(); try { l = Wasapi.List(true); } catch (Exception e) { Log.Write("microfones", e); } if (l.Count == 0) { A(U.Note("Nenhum microfone encontrado.")); } else { List<object> it = new List<object> { "Padrão do Windows" }; it.AddRange(l); A(U.Field("Microfone", U.Combo(it, 1 + l.FindIndex(x => x.Id == s.MicId), i => { s.MicId = i == 0 ? "" : l[i - 1].Id; s.Save(); Show("som"); }))); Meter m = new Meter { Margin = new Thickness(0, 8, 0, 4) }; TextBlock n = U.Note(""); Button b = null; b = U.Btn("Testar", () => { if (test != null) { Stop(); m.Level = 0; b.Content = "Testar"; return; } test = new AudioCapture(false, s.MicId, (d, c, q) => { }); b.Content = "Parar"; meter.Tick += delegate { if (test == null) return; m.Level = test.Level; n.Visibility = test.Error == null ? Visibility.Collapsed : Visibility.Visible; if (test.Error != null) n.Text = "O microfone não respondeu: " + test.Error; }; meter.Start(); }); b.HorizontalAlignment = HorizontalAlignment.Left; A(m); A(n); A(b); }
        }
        void Keys()
        {
            H("Atalhos"); foreach (Command c in win.Commands.Where(x => !x.Hidden)) { Command k = c; Button b = null; b = KeyBtn(win.KeyOf(k), g => { Command other = win.Commands.FirstOrDefault(x => x != k && win.RawKey(x) == g); if (other != null) { win.Notice(Teclas.Pretty(g) + " já serve para " + other.Name.ToLower() + ".", true); return win.KeyOf(k); } s.Keys[k.Id] = g; s.Save(); win.MapKeys(); return win.KeyOf(k); }); b.HorizontalAlignment = HorizontalAlignment.Right; FrameworkElement f = U.Field(k.Name, b); f.Margin = new Thickness(0, 1, 0, 1); A(f); } foreach (string[] m in new[] { new[] { "Aproximar", "Ctrl + roda" }, new[] { "Rolar para os lados", "Alt + roda" }, new[] { "Arrastar a linha do tempo", "Botão do meio" } }) { TextBlock v = U.T(m[1], 13, "Mut"); v.HorizontalAlignment = HorizontalAlignment.Right; FrameworkElement f = U.Field(m[0], v); f.Margin = new Thickness(0, 7, 0, 7); A(f); } Button r = U.Btn("Voltar todos ao padrão", () => { s.Keys.Clear(); s.Save(); win.MapKeys(); Show("keys"); }); r.Margin = new Thickness(0, 14, 0, 0); r.HorizontalAlignment = HorizontalAlignment.Left; A(r);
        }
        void Priv()
        {
            H("Privacidade"); A(U.Note("Seus vídeos nunca saem deste computador. O Klipa usa a internet para ver se saiu versão nova e, se você pedir, para baixar.")); T("Avisar quando sair versão nova", s.News, v => s.News = v); T("Lembrar os últimos projetos", s.RememberRecent, v => { s.RememberRecent = v; if (!v) s.Recent.Clear(); }); Button b = U.Btn("Limpar lista de projetos", () => { s.Recent.Clear(); s.Save(); win.Notice("Lista limpa.", false); }), c = U.Btn("Abrir a pasta de dados", () => { Directory.CreateDirectory(Log.Dir); Process.Start("explorer.exe", "\"" + Log.Dir + "\""); }); StackPanel p = U.H(8, b, c); p.Margin = new Thickness(0, 10, 0, 0); A(p); if (!Baixa.Has && Baixa.Kept == 0) return; H("Legendas automáticas"); Button z = U.Btn("Apagar o reconhecedor de fala (" + U.Bytes(Baixa.Has ? Baixa.Size : Baixa.Kept) + ")", () => { if (Baixa.Busy || Ouvido.Busy) { win.Notice("Ele está em uso agora.", false); return; } Baixa.Remove(); Show("priv"); }); z.HorizontalAlignment = HorizontalAlignment.Left; A(z);
        }
        void About() { H("Klipa Editor"); A(U.Note("Versão " + System.Reflection.Assembly.GetExecutingAssembly().GetName().Version.ToString(3))); Button up = U.Btn("Procurar atualização", () => { win.CloseSheet(); win.Procurar(); }); up.HorizontalAlignment = HorizontalAlignment.Left; up.Margin = new Thickness(0, 4, 0, 0); A(up); if (Apoio.On) A(U.Box(Apoio.Painel(win.Notice), "Raise", 12, new Thickness(20))); H("Créditos"); A(U.Autoria()); A(U.Note("Voz separada: DeepFilterNet3, de Hendrik Schröter\nReconhecedor de fala: Parakeet TDT 0.6B v3, da NVIDIA, CC BY 4.0\nMúsicas: HoliznaCC0 e SubspaceAudio\nEfeitos sonoros: acervo FSD50K\nTransições: gl-transitions\nFiltros de rolo: GlassMeter, de Glass Works (glass-works.ai), CC BY 4.0\nFiltros Brasil: a partir do Instagram.css, de Yan Zhu\nLetras: " + string.Join(", ", Letra.Nomes))); Button lic = U.Btn("Ver as licenças", delegate { string f = System.IO.Path.Combine(Log.Dir, "Licenças.txt"); try { using (System.IO.Stream z = typeof(SettingsSheet).Assembly.GetManifestResourceStream("licencas.txt")) using (System.IO.FileStream w = System.IO.File.Create(f)) z.CopyTo(w); System.Diagnostics.Process.Start(System.IO.Path.Combine(Environment.SystemDirectory, "notepad.exe"), "\"" + f + "\""); } catch (Exception e) { win.Notice(e.Message, true); } }); StackPanel two = U.H(8, U.Sugestao(m => win.Notice(m, true)), U.Pagina(m => win.Notice(m, true)), lic); two.Margin = new Thickness(0, 6, 0, 0); A(two); }
    }
}

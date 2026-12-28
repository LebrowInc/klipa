// Versão nova, igual nos dois programas: um cartão no canto da tela inicial, com um brilho em volta, e um botão discreto ao lado do minimizar para quando a pessoa quiser. Reinicia o programa já atualizado, com o K se dobrando.
using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shell;
using System.Windows.Threading;

namespace Klipa
{
    /// <summary>O círculo com a setinha. Só existe quando há versão nova; a seta desce algumas vezes quando o cartão se recolhe, para mostrar onde ele foi parar, e depois sossega.</summary>
    public sealed class NovoBotao : Button
    {
        readonly Settings s; readonly Action save; readonly TextBlock seta = U.Glyph("\uE74B", 11); readonly TranslateTransform cai = new TranslateTransform(); readonly System.Windows.Shapes.Ellipse aro = new System.Windows.Shapes.Ellipse { Width = 24, Height = 24, StrokeThickness = 1.5, Opacity = .45 }; readonly System.Windows.Shapes.Path anda = new System.Windows.Shapes.Path { Width = 24, Height = 24, StrokeThickness = 2 }; public bool Animando { get; private set; }
        readonly Func<NovoCartao> dono; Novo.Passo seen = Novo.Passo.Nada;
        public NovoBotao(Settings set, Action keep, Func<NovoCartao> cartao)
        {
            s = set; save = keep; dono = cartao; Style = (Style)Application.Current.FindResource("Icon"); Click += delegate { Sossega(); if (dono().Aberta) dono().Fecha(); else dono().Abre(); }; Visibility = Visibility.Collapsed; VerticalAlignment = VerticalAlignment.Center; WindowChrome.SetIsHitTestVisibleInChrome(this, true);
            seta.HorizontalAlignment = HorizontalAlignment.Center; seta.RenderTransform = cai; aro.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, "Text"); anda.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, "Text"); Grid dentro = new Grid { Width = 24, Height = 24, Clip = new EllipseGeometry(new Point(12, 12), 11, 11) }; dentro.Children.Add(seta); Grid g = new Grid { Width = 24, Height = 24 }; g.Children.Add(aro); g.Children.Add(dentro); g.Children.Add(anda); Content = g;
            Action hear = () => Dispatcher.BeginInvoke(new Action(Ver), DispatcherPriority.Background); Loaded += delegate { Novo.Changed -= hear; Novo.Changed += hear; NovoCartao.Recolhido -= Anima; NovoCartao.Recolhido += Anima; Ver(); }; Unloaded += delegate { Novo.Changed -= hear; NovoCartao.Recolhido -= Anima; };
        }
        public void Ver()
        {
            Novo.Passo p = Novo.Agora; bool fresh = p != seen; seen = p; bool on = p == Novo.Passo.Tem || p == Novo.Passo.Baixando || p == Novo.Passo.Pronto || p == Novo.Passo.Falhou && Novo.Versao != null; Visibility = on ? Visibility.Visible : Visibility.Collapsed; if (!on) { Sossega(); return; }
            string tip = p == Novo.Passo.Baixando ? "Baixando a atualização" : p == Novo.Passo.Pronto ? "Atualização pronta" : "Atualizar para a " + Novo.Versao; ToolTip = tip; AutomationProperties.SetName(this, tip); double v = p == Novo.Passo.Baixando && Novo.Todo > 0 ? Math.Min(.999, Novo.Veio / (double)Novo.Todo) : 0; anda.Data = v > 0 ? Arco(v) : null;
            if (p == Novo.Passo.Tem && fresh && !s.NewsAuto && !dono().Casa && !Novo.Visto(s)) { Novo.Ver(s); save(); Anima(); } else if (p != Novo.Passo.Tem) Sossega();
        }
        static Geometry Arco(double v) { double a = v * Math.PI * 2; StreamGeometry g = new StreamGeometry(); using (StreamGeometryContext c = g.Open()) { c.BeginFigure(new Point(12, 1), false, false); c.ArcTo(new Point(12 + 11 * Math.Sin(a), 12 - 11 * Math.Cos(a)), new Size(11, 11), 0, v > .5, SweepDirection.Clockwise, true, false); } g.Freeze(); return g; }
        /// <summary>A seta sai por baixo do círculo e entra de novo por cima, seis vezes.</summary>
        void Anima()
        {
            if (!IsVisible || Animando || !SystemParameters.ClientAreaAnimation) return; Animando = true; CubicEase sai = new CubicEase { EasingMode = EasingMode.EaseIn }, entra = new CubicEase { EasingMode = EasingMode.EaseOut };
            DoubleAnimationUsingKeyFrames k = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(1500), RepeatBehavior = new RepeatBehavior(6) }; k.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.Zero))); k.KeyFrames.Add(new EasingDoubleKeyFrame(20, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(320)), sai)); k.KeyFrames.Add(new DiscreteDoubleKeyFrame(-20, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(321)))); k.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(760)), entra)); k.Completed += delegate { Sossega(); };
            cai.BeginAnimation(TranslateTransform.YProperty, k); aro.BeginAnimation(OpacityProperty, new DoubleAnimation(.45, 1, TimeSpan.FromMilliseconds(750)) { AutoReverse = true, RepeatBehavior = new RepeatBehavior(6) });
        }
        void Sossega() { if (!Animando) return; Animando = false; cai.BeginAnimation(TranslateTransform.YProperty, null); aro.BeginAnimation(OpacityProperty, null); }
    }

    /// <summary>O cartão da versão nova. Aparece sozinho só na tela inicial, no canto; "Agora não" o recolhe para o botão, e ele não volta sozinho naquela versão.</summary>
    public sealed class NovoCartao : Grid
    {
        /// <summary>A pessoa disse "Agora não".</summary>
        public static event Action Recolhido;
        readonly Settings s; readonly Action save; readonly Action<string, bool> say; readonly TextBlock head = U.T("", 19, "Text"), body = U.T("", 15, "Mut"), link = U.T("", 14, "Mut"); readonly StackPanel foot = U.H(8); readonly DockPanel pe = new DockPanel { LastChildFill = false, Margin = new Thickness(0, 18, 0, 0) }; readonly ContentControl sozinho = new ContentControl { Focusable = false, Margin = new Thickness(0, 14, 0, 0) };
        readonly Border halo = new Border { CornerRadius = new CornerRadius(24), IsHitTestVisible = false }, fio = new Border { CornerRadius = new CornerRadius(24), BorderThickness = new Thickness(2), IsHitTestVisible = false, Opacity = 0 }, box, rail = new Border { Height = 6, CornerRadius = new CornerRadius(3), Margin = new Thickness(0, 14, 0, 2) }, ink = new Border { Height = 6, CornerRadius = new CornerRadius(3), HorizontalAlignment = HorizontalAlignment.Left, Width = 6 };
        Novo.Passo seen = Novo.Passo.Nada; bool asked, aceitou, correu, casa = true, pediu; readonly DispatcherTimer olha = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        /// <summary>Trocar em silêncio quando o programa fechar: a pessoa escolheu, agora ou de uma vez por todas.</summary>
        public bool AoFechar { get { return !desligando && (depois || s.NewsAuto) && Novo.Agora == Novo.Passo.Pronto && Espera() == null; } } bool depois, desligando;
        public bool Aberta { get { return Visibility == Visibility.Visible; } }
        /// <summary>A tela inicial está à vista? Só nela o cartão aparece sem ser chamado, e só nela o programa reinicia sem perguntar de novo.</summary>
        public bool Casa { get { return casa; } set { if (casa == value) return; casa = value; if (!casa && Aberta && !pediu && Novo.Agora == Novo.Passo.Tem) Visibility = Visibility.Collapsed; else Ver(); } }
        /// <summary>Nulo quando dá para reiniciar agora; senão, por que ainda não.</summary>
        public Func<string> Espera = () => null; /// <summary>Fecha o programa, já com o instalador esperando.</summary>
        public Action Reiniciar; /// <summary>O que acontece com o que está aberto.</summary>
        public string Calma = "";

        public NovoCartao(Settings set, Action keep, Action<string, bool> notice)
        {
            s = set; save = keep; say = notice; Visibility = Visibility.Collapsed; Width = 392; HorizontalAlignment = HorizontalAlignment.Right; Lugar_(false);
            head.FontWeight = FontWeights.Bold; body.Margin = new Thickness(0, 4, 0, 0); body.LineHeight = 21; rail.SetResourceReference(Border.BackgroundProperty, "Raise"); ink.SetResourceReference(Border.BackgroundProperty, "Text"); rail.Child = ink; rail.SizeChanged += delegate { Anda(); };
            System.Windows.Documents.Hyperlink h = new System.Windows.Documents.Hyperlink(new System.Windows.Documents.Run("O que mudou")); h.SetResourceReference(System.Windows.Documents.TextElement.ForegroundProperty, "Mut"); h.Click += delegate { try { Process.Start(Novo.Pagina); } catch (Exception e) { Log.Write("abrir página da versão", e); } }; link.Inlines.Add(h); link.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(foot, Dock.Right); pe.Children.Add(foot); pe.Children.Add(link);
            box = new Border { Child = U.V(head, body, rail, sozinho, pe), CornerRadius = new CornerRadius(24), BorderThickness = new Thickness(1.4), Padding = new Thickness(22, 19, 18, 17) }; box.SetResourceReference(Border.BackgroundProperty, "Pop"); box.SetResourceReference(Border.BorderBrushProperty, "DestaqueBorda"); halo.SetResourceReference(Border.BackgroundProperty, "Pop"); Children.Add(halo); Children.Add(box); Children.Add(fio); AutomationProperties.SetName(this, "Atualização"); AutomationProperties.SetLiveSetting(body, AutomationLiveSetting.Polite);
            Action hear = () => Dispatcher.BeginInvoke(new Action(Ver), DispatcherPriority.Background); Loaded += delegate { Novo.Changed -= hear; Novo.Changed += hear; Ver(); }; Unloaded += delegate { Novo.Changed -= hear; olha.Stop(); }; olha.Tick += delegate { olha.Stop(); Ver(); }; if (Application.Current != null) Application.Current.SessionEnding += delegate { desligando = true; /* o Windows está desligando: não é hora de trocar arquivos */ };
        }
        /// <summary>Sozinho, fica embaixo; chamado pelo botão, abre logo abaixo dele.</summary>
        void Lugar_(bool botao) { VerticalAlignment = botao ? VerticalAlignment.Top : VerticalAlignment.Bottom; Margin = botao ? new Thickness(0, 62, 14, 0) : new Thickness(0, 0, 24, 24); }
        /// <summary>As duas escolhas sobre versões novas, para os Ajustes. Atualizar sozinho precisa do aviso, e tirar o aviso desliga as duas.</summary>
        public static FrameworkElement Escolhas(Settings s, Action save)
        {
            CheckBox avisa = null, auto = null; avisa = U.Toggle("Avisar quando sair versão nova", s.News, v => { s.News = v; if (!v) { s.NewsAuto = false; auto.IsChecked = false; } save(); }); auto = U.Toggle("Atualizar sozinho", s.NewsAuto, v => { s.NewsAuto = v; if (v) { s.News = true; avisa.IsChecked = true; } save(); }); auto.Margin = new Thickness(0, 10, 0, 0); TextBlock n = U.T("Baixa em silêncio e troca quando você fechar o Klipa", 14, "Mut"); n.Margin = new Thickness(0, 2, 60, 0); return U.V(avisa, auto, n);
        }
        /// <summary>Procura sozinho, uma vez, um pouco depois de abrir, para não disputar com a abertura. Durante a edição, nunca.</summary>
        public void Comecar() { DispatcherTimer t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) }; t.Tick += delegate { t.Stop(); System.Threading.ThreadPool.QueueUserWorkItem(delegate { Novo.Limpar(); }); if (s.News && Novo.Instalado) Novo.Procurar(); }; t.Start(); }
        /// <summary>A pessoa pediu para procurar: a resposta vem sempre, mesmo que seja "nada novo".</summary>
        public void Pedir() { if (Novo.Agora == Novo.Passo.Nada || Novo.Agora == Novo.Passo.Falhou && Novo.Versao == null) { asked = true; say("Procurando", false); Novo.Procurar(); } else if (Novo.Agora != Novo.Passo.Procurando) Abre(); else asked = true; }
        /// <summary>A pessoa chamou.</summary>
        public void Abre() { if (Aberta) return; pediu = true; Mostra(true); }
        void Mostra(bool botao)
        {
            Lugar_(botao); seen = Novo.Passo.Procurando; Visibility = Visibility.Visible; Ver(); if (!Aberta) return; Brilha(!botao && !correu); if (!SystemParameters.ClientAreaAnimation) return; TranslateTransform m = new TranslateTransform(); RenderTransform = m; m.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(botao ? -14 : 26, 0, TimeSpan.FromMilliseconds(320)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } }); BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(240)));
        }
        /// <summary>O brilho em volta. Na primeira vez uma luz dá três voltas na borda; depois fica só o halo, parado.</summary>
        void Brilha(bool corre)
        {
            halo.Effect = new System.Windows.Media.Effects.DropShadowEffect { ShadowDepth = 0, BlurRadius = 46, Color = U.Dark ? Color.FromRgb(214, 226, 255) : Color.FromRgb(58, 78, 120), Opacity = U.Dark ? .5 : .55 }; fio.BeginAnimation(OpacityProperty, null); fio.Opacity = 0; halo.BeginAnimation(OpacityProperty, null); if (!corre || !SystemParameters.ClientAreaAnimation) return; correu = true;
            Color c = U.Dark ? Colors.White : Color.FromRgb(20, 28, 48), t = Color.FromArgb(0, c.R, c.G, c.B); RotateTransform r = new RotateTransform(0, .5, .5); LinearGradientBrush b = new LinearGradientBrush { StartPoint = new Point(0, .5), EndPoint = new Point(1, .5), RelativeTransform = r }; b.GradientStops.Add(new GradientStop(t, 0)); b.GradientStops.Add(new GradientStop(t, .55)); b.GradientStops.Add(new GradientStop(c, 1)); fio.BorderBrush = b;
            r.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(-90, 990, TimeSpan.FromSeconds(7.5))); DoubleAnimationUsingKeyFrames o = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromSeconds(7.5) }; foreach (double[] k in new[] { new[] { 0.0, 0 }, new[] { .5, 1 }, new[] { 6.3, 1 }, new[] { 7.5, 0 } }) o.KeyFrames.Add(new LinearDoubleKeyFrame(k[1], KeyTime.FromTimeSpan(TimeSpan.FromSeconds(k[0])))); o.Completed += delegate { fio.BorderBrush = null; }; fio.BeginAnimation(OpacityProperty, o);
            halo.BeginAnimation(OpacityProperty, new DoubleAnimation(.35, 1, TimeSpan.FromSeconds(1.25)) { AutoReverse = true, RepeatBehavior = new RepeatBehavior(3), EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }, FillBehavior = FillBehavior.Stop });
        }
        /// <summary>Recolhe para o botão. O que está baixando continua, e depois disso nada reinicia sem a pessoa pedir.</summary>
        public void Fecha() { if (!Aberta) return; bool novidade = Novo.Agora == Novo.Passo.Tem && !Novo.Visto(s); aceitou = pediu = false; olha.Stop(); Visibility = Visibility.Collapsed; if (Novo.Versao != null && !Novo.Visto(s)) { Novo.Ver(s); save(); } Action a = Recolhido; if (novidade && a != null) a(); }
        void Anda() { double v = Novo.Todo > 0 ? Novo.Veio / (double)Novo.Todo : 0; ink.Width = Math.Max(6, rail.ActualWidth * v); }
        void Botoes(params Button[] b) { foot.Children.Clear(); for (int i = 0; i < b.Length; i++) { b[i].VerticalAlignment = VerticalAlignment.Center; if (i > 0) b[i].Margin = new Thickness(8, 0, 0, 0); foot.Children.Add(b[i]); } pe.Visibility = b.Length > 0 ? Visibility.Visible : Visibility.Collapsed; }
        void Pega() { aceitou = pediu = true; depois = false; Novo.Baixar(); }
        /// <summary>Redesenha pelo estado. Chamado também quando o que impedia de reiniciar pode ter acabado.</summary>
        public void Ver()
        {
            Novo.Passo p = Novo.Agora; if (p == Novo.Passo.Tem && s.NewsAuto && !Aberta && !asked) { Novo.Baixar(); return; }
            if (asked && (p == Novo.Passo.Nada || p == Novo.Passo.Tem)) { asked = false; if (p == Novo.Passo.Nada) say(Novo.Erro ?? "Você já tem a versão mais nova.", Novo.Erro != null); else { Abre(); return; } }
            if (!Aberta && p == Novo.Passo.Tem && casa && IsLoaded && !Novo.Visto(s)) { pediu = false; Mostra(false); return; }
            if (!Aberta) { seen = p; return; } bool fresh = p != seen; seen = p; rail.Visibility = p == Novo.Passo.Baixando ? Visibility.Visible : Visibility.Collapsed; sozinho.Visibility = link.Visibility = p == Novo.Passo.Tem ? Visibility.Visible : Visibility.Collapsed;
            if (p == Novo.Passo.Nada) { pediu = false; Visibility = Visibility.Collapsed; }
            else if (p == Novo.Passo.Tem) { if (fresh) { aceitou = false; head.Text = "Klipa " + Novo.Qual + " " + Novo.Versao; body.Text = "Saiu uma versão nova. " + Calma; sozinho.Content = U.Toggle("Atualizar sozinho", s.NewsAuto, v => { s.NewsAuto = v; if (v) s.News = true; save(); }); ((FrameworkElement)sozinho.Content).ToolTip = "Baixa em silêncio e troca quando você fechar o Klipa"; Botoes(U.Btn("Agora não", Fecha, "Quiet"), U.Btn("Atualizar", Pega, "Primary")); } }
            else if (p == Novo.Passo.Baixando) { if (fresh) { head.Text = "Baixando a atualização"; Botoes(U.Btn("Cancelar", Novo.Cancelar, "Quiet")); } body.Text = Novo.Todo > 0 ? U.Bytes(Novo.Veio) + " de " + U.Bytes(Novo.Todo) : "Preparando"; Anda(); }
            else if (p == Novo.Passo.Pronto)
            {
                string wait = Espera(); if (wait != null) { olha.Start(); if (fresh || body.Text != wait) { head.Text = "Atualização pronta"; body.Text = wait; Botoes(U.Btn("Fechar", Fecha, "Quiet")); } }
                else if (aceitou && casa) Vai();
                else if (fresh || foot.Children.Count != 2) { aceitou = false; head.Text = "Atualização pronta"; body.Text = Calma; Botoes(U.Btn("Quando eu fechar", () => { depois = true; Fecha(); }, "Quiet"), U.Btn("Reiniciar agora", Vai, "Primary")); }
            }
            else if (p == Novo.Passo.Falhou) { if (fresh) { aceitou = false; head.Text = "Não atualizou"; body.Text = Novo.Erro; Botoes(U.Btn("Fechar", Fecha, "Quiet"), U.Btn("Tentar de novo", Pega, "Primary")); } }
        }
        void Vai() { if (Espera() != null) { seen = Novo.Passo.Procurando; Ver(); return; } aceitou = pediu = false; olha.Stop(); Visibility = Visibility.Collapsed; Reiniciar(); }
        /// <summary>A despedida antes de reiniciar: a janela escurece e o K se desdobra. O instalador continua o mesmo movimento.</summary>
        public static Grid Despede(Grid root, Action depois)
        {
            Grid g = new Grid { Background = Brushes.Black, Focusable = true }; Grid.SetRowSpan(g, 9); Grid.SetColumnSpan(g, 9); Panel.SetZIndex(g, 99); KVivo k = new KVivo { Width = 150, Height = 150, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; g.Children.Add(k); root.Children.Add(g); g.Focus(); if (SystemParameters.ClientAreaAnimation) g.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(260))); k.Abre(depois); return g;
        }
    }
}

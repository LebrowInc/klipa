// Versão nova, igual nos dois programas: um botão discreto ao lado do minimizar e a tela que ele abre, que baixa com andamento e reinicia o programa já atualizado.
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
    /// <summary>O círculo com a setinha. Só existe quando há versão nova; a seta desce algumas vezes, uma vez por versão, e depois sossega.</summary>
    public sealed class NovoBotao : Button
    {
        readonly Settings s; readonly Action save; readonly TextBlock seta = U.Glyph("\uE74B", 11); readonly TranslateTransform cai = new TranslateTransform(); readonly System.Windows.Shapes.Ellipse aro = new System.Windows.Shapes.Ellipse { Width = 24, Height = 24, StrokeThickness = 1.5, Opacity = .45 }; readonly System.Windows.Shapes.Path anda = new System.Windows.Shapes.Path { Width = 24, Height = 24, StrokeThickness = 2 }; public bool Animando { get; private set; }
        public NovoBotao(Settings set, Action keep, Action abre)
        {
            s = set; save = keep; Style = (Style)Application.Current.FindResource("Icon"); Click += delegate { Sossega(); abre(); }; Visibility = Visibility.Collapsed; VerticalAlignment = VerticalAlignment.Center; WindowChrome.SetIsHitTestVisibleInChrome(this, true);
            seta.HorizontalAlignment = HorizontalAlignment.Center; seta.RenderTransform = cai; aro.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, "Text"); anda.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, "Text"); Grid dentro = new Grid { Width = 24, Height = 24, Clip = new EllipseGeometry(new Point(12, 12), 11, 11) }; dentro.Children.Add(seta); Grid g = new Grid { Width = 24, Height = 24 }; g.Children.Add(aro); g.Children.Add(dentro); g.Children.Add(anda); Content = g;
            Action hear = () => Dispatcher.BeginInvoke(new Action(Ver), DispatcherPriority.Background); Loaded += delegate { Novo.Changed -= hear; Novo.Changed += hear; Ver(); }; Unloaded += delegate { Novo.Changed -= hear; };
        }
        public void Ver()
        {
            Novo.Passo p = Novo.Agora; bool on = p == Novo.Passo.Tem || p == Novo.Passo.Baixando || p == Novo.Passo.Pronto || p == Novo.Passo.Falhou && Novo.Versao != null; Visibility = on ? Visibility.Visible : Visibility.Collapsed; if (!on) { Sossega(); return; }
            string tip = p == Novo.Passo.Baixando ? "Baixando a atualização" : p == Novo.Passo.Pronto ? "Atualização pronta" : "Atualizar para a " + Novo.Versao; ToolTip = tip; AutomationProperties.SetName(this, tip); double v = p == Novo.Passo.Baixando && Novo.Todo > 0 ? Math.Min(.999, Novo.Veio / (double)Novo.Todo) : 0; anda.Data = v > 0 ? Arco(v) : null;
            if (p == Novo.Passo.Tem && !s.NewsAuto && !Animando && !Novo.Visto(s)) Anima(); else if (p != Novo.Passo.Tem) Sossega();
        }
        static Geometry Arco(double v) { double a = v * Math.PI * 2; StreamGeometry g = new StreamGeometry(); using (StreamGeometryContext c = g.Open()) { c.BeginFigure(new Point(12, 1), false, false); c.ArcTo(new Point(12 + 11 * Math.Sin(a), 12 - 11 * Math.Cos(a)), new Size(11, 11), 0, v > .5, SweepDirection.Clockwise, true, false); } g.Freeze(); return g; }
        /// <summary>A seta sai por baixo do círculo e entra de novo por cima, seis vezes.</summary>
        void Anima()
        {
            if (!IsVisible) return; Novo.Ver(s); save(); if (!SystemParameters.ClientAreaAnimation) return; Animando = true; CubicEase sai = new CubicEase { EasingMode = EasingMode.EaseIn }, entra = new CubicEase { EasingMode = EasingMode.EaseOut };
            DoubleAnimationUsingKeyFrames k = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(1500), RepeatBehavior = new RepeatBehavior(6) }; k.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.Zero))); k.KeyFrames.Add(new EasingDoubleKeyFrame(20, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(320)), sai)); k.KeyFrames.Add(new DiscreteDoubleKeyFrame(-20, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(321)))); k.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(760)), entra)); k.Completed += delegate { Sossega(); };
            cai.BeginAnimation(TranslateTransform.YProperty, k); aro.BeginAnimation(OpacityProperty, new DoubleAnimation(.45, 1, TimeSpan.FromMilliseconds(750)) { AutoReverse = true, RepeatBehavior = new RepeatBehavior(6) });
        }
        void Sossega() { if (!Animando) return; Animando = false; cai.BeginAnimation(TranslateTransform.YProperty, null); aro.BeginAnimation(OpacityProperty, null); }
    }

    /// <summary>A tela da versão nova. Só abre quando a pessoa pede.</summary>
    public sealed class NovoCartao : Grid
    {
        readonly Settings s; readonly Action save; readonly Action<string, bool> say; readonly Titulo head = new Titulo("Versão nova", 44); readonly TextBlock body = U.T("", 16, "Mut"), link = U.T("", 14.5, "Text"); readonly StackPanel foot = U.H(8), all; readonly ContentControl sozinho = new ContentControl { Focusable = false }; readonly Border box, rail = new Border { Height = 6, CornerRadius = new CornerRadius(3), Margin = new Thickness(0, 18, 0, 2) }, ink = new Border { Height = 6, CornerRadius = new CornerRadius(3), HorizontalAlignment = HorizontalAlignment.Left, Width = 6 };
        Novo.Passo seen = Novo.Passo.Nada; bool asked, aceitou; readonly DispatcherTimer olha = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        /// <summary>Trocar em silêncio quando o programa fechar: a pessoa escolheu, agora ou de uma vez por todas.</summary>
        public bool AoFechar { get { return !desligando && (depois || s.NewsAuto) && Novo.Agora == Novo.Passo.Pronto && Espera() == null; } } bool depois, desligando;
        public bool Aberta { get { return Visibility == Visibility.Visible; } }
        /// <summary>Nulo quando dá para reiniciar agora; senão, por que ainda não.</summary>
        public Func<string> Espera = () => null; /// <summary>Fecha o programa, já com o instalador esperando.</summary>
        public Action Reiniciar; /// <summary>O que acontece com o que está aberto.</summary>
        public string Calma = "";

        public NovoCartao(Settings set, Action keep, Action<string, bool> notice)
        {
            s = set; save = keep; say = notice; Visibility = Visibility.Collapsed; Border veu = new Border(); veu.SetResourceReference(Border.BackgroundProperty, "Veu"); veu.MouseLeftButtonDown += (o, e) => { e.Handled = true; Fecha(); }; Children.Add(veu);
            body.Margin = new Thickness(0, 10, 0, 0); body.LineHeight = 23; rail.SetResourceReference(Border.BackgroundProperty, "Raise"); ink.SetResourceReference(Border.BackgroundProperty, "Text"); rail.Child = ink; rail.SizeChanged += delegate { Anda(); }; foot.HorizontalAlignment = HorizontalAlignment.Right; foot.Margin = new Thickness(0, 24, 0, 0); sozinho.Margin = new Thickness(0, 20, 0, 0);
            System.Windows.Documents.Hyperlink h = new System.Windows.Documents.Hyperlink(new System.Windows.Documents.Run("Ver o que mudou")); h.SetResourceReference(System.Windows.Documents.TextElement.ForegroundProperty, "Text"); h.Click += delegate { try { Process.Start(Novo.Pagina); } catch (Exception e) { Log.Write("abrir página da versão", e); } }; link.Inlines.Add(h); link.Margin = new Thickness(0, 12, 0, 0);
            all = U.V(head, body, link, rail, sozinho, foot); box = U.Box(U.Scroll(all), "Panel", 26, new Thickness(30, 26, 30, 26)); box.MaxWidth = 500; box.Margin = new Thickness(40); box.HorizontalAlignment = HorizontalAlignment.Center; box.VerticalAlignment = VerticalAlignment.Center; box.Width = 500; box.BorderThickness = new Thickness(1.4); box.SetResourceReference(Border.BorderBrushProperty, "DestaqueBorda"); Children.Add(box); AutomationProperties.SetName(this, "Atualização"); AutomationProperties.SetLiveSetting(body, AutomationLiveSetting.Polite); KeyboardNavigation.SetTabNavigation(this, KeyboardNavigationMode.Cycle);
            Action hear = () => Dispatcher.BeginInvoke(new Action(Ver), DispatcherPriority.Background); Loaded += delegate { Novo.Changed -= hear; Novo.Changed += hear; Ver(); }; Unloaded += delegate { Novo.Changed -= hear; olha.Stop(); }; olha.Tick += delegate { olha.Stop(); Ver(); }; if (Application.Current != null) Application.Current.SessionEnding += delegate { desligando = true; /* o Windows está desligando: não é hora de trocar arquivos */ };
        }
        /// <summary>As duas escolhas sobre versões novas, para os Ajustes. Atualizar sozinho precisa do aviso, e tirar o aviso desliga as duas.</summary>
        public static FrameworkElement Escolhas(Settings s, Action save)
        {
            CheckBox avisa = null, auto = null; avisa = U.Toggle("Avisar quando sair versão nova", s.News, v => { s.News = v; if (!v) { s.NewsAuto = false; auto.IsChecked = false; } save(); }); auto = U.Toggle("Atualizar sozinho", s.NewsAuto, v => { s.NewsAuto = v; if (v) { s.News = true; avisa.IsChecked = true; } save(); }); auto.Margin = new Thickness(0, 10, 0, 0); TextBlock n = U.T("Baixa em silêncio e troca quando você fechar o Klipa", 14, "Mut"); n.Margin = new Thickness(0, 2, 60, 0); return U.V(avisa, auto, n);
        }
        /// <summary>Procura sozinho, uma vez, um pouco depois de abrir, para não disputar com a abertura.</summary>
        public void Comecar() { DispatcherTimer t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) }; t.Tick += delegate { t.Stop(); System.Threading.ThreadPool.QueueUserWorkItem(delegate { Novo.Limpar(); }); if (s.News && Novo.Instalado) Novo.Procurar(); }; t.Start(); }
        /// <summary>A pessoa pediu para procurar: a resposta vem sempre, mesmo que seja "nada novo".</summary>
        public void Pedir() { if (Novo.Agora == Novo.Passo.Nada || Novo.Agora == Novo.Passo.Falhou && Novo.Versao == null) { asked = true; say("Procurando", false); Novo.Procurar(); } else if (Novo.Agora != Novo.Passo.Procurando) Abre(); else asked = true; }
        public void Abre()
        {
            if (Aberta) return; if (Novo.Versao != null && !Novo.Visto(s)) { Novo.Ver(s); save(); } seen = Novo.Passo.Procurando; Visibility = Visibility.Visible; Ver(); Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() => box.MoveFocus(new TraversalRequest(FocusNavigationDirection.Last))));
            if (!SystemParameters.ClientAreaAnimation) return; TranslateTransform m = new TranslateTransform(); box.RenderTransform = m; m.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(18, 0, TimeSpan.FromMilliseconds(260)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } }); BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(180)));
        }
        /// <summary>Fechar no meio não cancela: o que está baixando continua no botão, e nada reinicia sem a pessoa ver.</summary>
        public void Fecha() { if (!Aberta) return; aceitou = false; olha.Stop(); Visibility = Visibility.Collapsed; }
        void Anda() { double v = Novo.Todo > 0 ? Novo.Veio / (double)Novo.Todo : 0; ink.Width = Math.Max(6, rail.ActualWidth * v); }
        void Botoes(params Button[] b) { foot.Children.Clear(); for (int i = 0; i < b.Length; i++) { b[i].VerticalAlignment = VerticalAlignment.Center; if (i > 0) b[i].Margin = new Thickness(8, 0, 0, 0); foot.Children.Add(b[i]); } foot.Visibility = b.Length > 0 ? Visibility.Visible : Visibility.Collapsed; }
        void Pega() { aceitou = true; depois = false; Novo.Baixar(); }
        /// <summary>Redesenha pelo estado. Chamado também quando o que impedia de reiniciar pode ter acabado.</summary>
        public void Ver()
        {
            Novo.Passo p = Novo.Agora; if (p == Novo.Passo.Tem && s.NewsAuto && !Aberta && !asked) { Novo.Baixar(); return; }
            if (asked && (p == Novo.Passo.Nada || p == Novo.Passo.Tem)) { asked = false; if (p == Novo.Passo.Nada) say(Novo.Erro ?? "Você já tem a versão mais nova.", Novo.Erro != null); else Abre(); }
            if (!Aberta) { seen = p; return; } bool fresh = p != seen; seen = p; rail.Visibility = p == Novo.Passo.Baixando ? Visibility.Visible : Visibility.Collapsed; sozinho.Visibility = link.Visibility = p == Novo.Passo.Tem ? Visibility.Visible : Visibility.Collapsed;
            if (p == Novo.Passo.Nada) Fecha();
            else if (p == Novo.Passo.Tem) { if (fresh) { aceitou = false; head.Text = "Versão nova"; body.Text = "O Klipa " + Novo.Qual + " " + Novo.Versao + " já pode ser instalado. " + Calma; StackPanel q = U.V(U.Toggle("Atualizar sozinho", s.NewsAuto, v => { s.NewsAuto = v; if (v) s.News = true; save(); }), U.T("Baixa em silêncio e troca quando você fechar o Klipa", 14, "Mut")); ((FrameworkElement)q.Children[1]).Margin = new Thickness(0, 2, 60, 0); sozinho.Content = q; Botoes(U.Btn("Depois", Fecha, "Quiet"), U.Btn("Atualizar agora", Pega, "Pill")); } }
            else if (p == Novo.Passo.Baixando) { if (fresh) { head.Text = "Baixando"; Botoes(U.Btn("Cancelar", Novo.Cancelar, "Quiet"), U.Btn("Continuar usando", Fecha, "Primary")); } body.Text = Novo.Todo > 0 ? U.Bytes(Novo.Veio) + " de " + U.Bytes(Novo.Todo) : "Preparando"; Anda(); }
            else if (p == Novo.Passo.Pronto)
            {
                string wait = Espera(); if (wait != null) { olha.Start(); if (fresh || body.Text != wait) { head.Text = "Tudo pronto"; body.Text = wait; Botoes(U.Btn("Fechar", Fecha, "Quiet")); } }
                else if (aceitou) { aceitou = false; head.Text = "Atualizando"; body.Text = Calma; Botoes(); Reiniciar(); }
                else { head.Text = "Tudo pronto"; body.Text = "O Klipa fecha e abre de novo, já atualizado. " + Calma; Botoes(U.Btn("Quando eu fechar", () => { depois = true; Fecha(); }, "Quiet"), U.Btn("Atualizar agora", () => { aceitou = true; Ver(); }, "Pill")); }
            }
            else if (p == Novo.Passo.Falhou) { if (fresh) { aceitou = false; head.Text = "Não atualizou"; body.Text = Novo.Erro; Botoes(U.Btn("Fechar", Fecha, "Quiet"), U.Btn("Tentar de novo", Pega, "Primary")); } }
        }
    }
}

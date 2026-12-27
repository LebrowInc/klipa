// O cartão "saiu uma versão nova", igual nos dois programas: oferece, baixa com andamento e reinicia o programa já atualizado.
using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace Klipa
{
    public sealed class NovoCartao : Border
    {
        readonly Settings s; readonly Action save; readonly Action<string, bool> say; readonly TextBlock head = U.T("", 19, "Text"), body = U.T("", 15, "Mut"); readonly StackPanel foot = U.H(8); readonly Border rail = new Border { Height = 6, CornerRadius = new CornerRadius(3), Margin = new Thickness(0, 14, 0, 2) }, ink = new Border { Height = 6, CornerRadius = new CornerRadius(3), HorizontalAlignment = HorizontalAlignment.Left, Width = 6 };
        Novo.Passo seen = Novo.Passo.Nada; bool asked, fechado, casa = true; readonly DispatcherTimer olha = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) }; /// <summary>A pessoa escolheu atualizar quando fechar.</summary>
        public bool AoFechar { get; private set; }
        /// <summary>Nulo quando dá para reiniciar agora; senão, por que ainda não.</summary>
        public Func<string> Espera = () => null; /// <summary>Dá para reiniciar sem perguntar? Só se não houver nada aberto.</summary>
        public Func<bool> Livre = () => true; /// <summary>Fecha o programa, já com o instalador esperando.</summary>
        public Action Reiniciar; /// <summary>O programa costuma ficar aberto o dia todo: atualizar ao fechar faz sentido?</summary>
        public bool PodeDepois;

        public NovoCartao(Settings set, Action keep, Action<string, bool> notice)
        {
            s = set; save = keep; say = notice; Width = 372; Padding = new Thickness(22, 19, 18, 17); CornerRadius = new CornerRadius(24); BorderThickness = new Thickness(1); HorizontalAlignment = HorizontalAlignment.Right; VerticalAlignment = VerticalAlignment.Bottom; Margin = new Thickness(0, 0, 24, 24); Visibility = Visibility.Collapsed; SetResourceReference(BackgroundProperty, "Pop"); SetResourceReference(BorderBrushProperty, "Line");
            head.FontWeight = FontWeights.Bold; body.Margin = new Thickness(0, 4, 0, 0); body.LineHeight = 21; rail.SetResourceReference(BackgroundProperty, "Raise"); ink.SetResourceReference(BackgroundProperty, "Text"); rail.Child = ink; rail.SizeChanged += delegate { Anda(); }; foot.HorizontalAlignment = HorizontalAlignment.Right; foot.Margin = new Thickness(0, 16, 0, 0); Child = U.V(head, body, rail, foot); AutomationProperties.SetName(this, "Atualização"); AutomationProperties.SetLiveSetting(body, AutomationLiveSetting.Polite);
            Action hear = () => Dispatcher.BeginInvoke(new Action(Ver), DispatcherPriority.Background); Loaded += delegate { Novo.Changed -= hear; Novo.Changed += hear; Ver(); }; Unloaded += delegate { Novo.Changed -= hear; olha.Stop(); }; olha.Tick += delegate { olha.Stop(); Ver(); };
        }
        /// <summary>Procura sozinho, uma vez, um pouco depois de abrir, para não disputar com a abertura.</summary>
        public void Comecar() { DispatcherTimer t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) }; t.Tick += delegate { t.Stop(); System.Threading.ThreadPool.QueueUserWorkItem(delegate { Novo.Limpar(); }); if (s.News && Novo.Instalado) Novo.Procurar(); }; t.Start(); }
        /// <summary>A pessoa pediu para procurar: a resposta vem sempre, mesmo que seja "nada novo".</summary>
        public void Pedir() { asked = true; fechado = AoFechar = false; if (Novo.Agora == Novo.Passo.Nada || Novo.Agora == Novo.Passo.Falhou) { say("Procurando", false); Novo.Procurar(); } else Ver(); }
        /// <summary>A oferta só aparece na tela inicial. Depois de aceita, o andamento segue a pessoa.</summary>
        public bool Casa { get { return casa; } set { if (casa == value) return; casa = value; Mostra(); } }
        void Mostra() { Novo.Passo p = Novo.Agora; bool on = !fechado && (p == Novo.Passo.Tem && (asked || casa && !Novo.Calado(s)) || p == Novo.Passo.Baixando || p == Novo.Passo.Pronto && !AoFechar || p == Novo.Passo.Falhou); if (on == (Visibility == Visibility.Visible)) return; Visibility = on ? Visibility.Visible : Visibility.Collapsed; if (on && SystemParameters.ClientAreaAnimation) { TranslateTransform m = new TranslateTransform(); RenderTransform = m; CubicEase e = new CubicEase { EasingMode = EasingMode.EaseOut }; m.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(26, 0, TimeSpan.FromMilliseconds(320)) { EasingFunction = e }); BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(260))); } }
        void Anda() { double v = Novo.Todo > 0 ? Novo.Veio / (double)Novo.Todo : 0; ink.Width = Math.Max(6, rail.ActualWidth * v); }
        void Botoes(params Button[] b) { foot.Children.Clear(); for (int i = 0; i < b.Length; i++) { if (i > 0) b[i].Margin = new Thickness(8, 0, 0, 0); foot.Children.Add(b[i]); } foot.Visibility = b.Length > 0 ? Visibility.Visible : Visibility.Collapsed; }
        void Fecha() { fechado = true; Mostra(); }
        /// <summary>Redesenha pelo estado. Chamado também quando o que impedia de reiniciar pode ter acabado.</summary>
        public void Ver()
        {
            Novo.Passo p = Novo.Agora; bool fresh = p != seen; seen = p; rail.Visibility = p == Novo.Passo.Baixando ? Visibility.Visible : Visibility.Collapsed;
            if (p == Novo.Passo.Nada) { if (fresh && asked) { asked = false; say(Novo.Erro ?? "Você já tem a versão mais nova.", Novo.Erro != null); } }
            else if (p == Novo.Passo.Tem) { if (fresh) { head.Text = "Klipa " + Novo.Qual + " " + Novo.Versao; body.Text = "Saiu uma versão nova. Quer atualizar?"; Botoes(U.Btn("Agora não", () => { asked = false; Novo.Depois(s); save(); Fecha(); }, "Quiet"), U.Btn("Atualizar", Novo.Baixar, "Primary")); } }
            else if (p == Novo.Passo.Baixando) { if (fresh) { fechado = false; head.Text = "Baixando a atualização"; Botoes(U.Btn("Cancelar", Novo.Cancelar, "Quiet")); } body.Text = Novo.Todo > 0 ? U.Bytes(Novo.Veio) + " de " + U.Bytes(Novo.Todo) : "Preparando"; Anda(); }
            else if (p == Novo.Passo.Pronto) { string wait = Espera(); if (wait != null) olha.Start(); if (wait == null && Livre() && !AoFechar) { if (fresh || body.Tag != null) { body.Tag = null; Reiniciar(); } } else if (wait != null) { if (fresh || body.Text != wait) { body.Tag = "espera"; head.Text = "Atualização pronta"; body.Text = wait; Botoes(); } } else if (fresh || body.Tag != null) { body.Tag = null; head.Text = "Atualização pronta"; body.Text = "O Klipa fecha e abre de novo, já atualizado."; Button go = U.Btn("Reiniciar agora", () => Reiniciar(), "Primary"); if (PodeDepois) Botoes(U.Btn("Quando eu fechar", () => { AoFechar = true; Mostra(); }, "Quiet"), go); else Botoes(go); } }
            else if (p == Novo.Passo.Falhou) { if (fresh) { fechado = false; AoFechar = false; head.Text = "Não atualizou"; body.Text = Novo.Erro; Botoes(U.Btn("Fechar", Fecha, "Quiet"), U.Btn("Tentar de novo", Novo.Baixar, "Primary")); } }
            Mostra();
        }
    }
}

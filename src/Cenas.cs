// Os vídeos do fundo: as prévias curtas e sem som que a loja da Steam faz da propaganda oficial de cada jogo. Nada disso vem no programa: cada computador pega da Steam, uma vez, e guarda.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace Klipa
{
    public static class Cenas
    {
        /// <summary>Desligado nos testes: eles põem os próprios vídeos na pasta.</summary>
        public static bool Rede = true; const string Loja = "https://video.akamai.steamstatic.com/store_trailers/";
        static readonly string[][] lista = {
            new[] { "Counter-Strike 2", "730/612468/aa5a28c78f12232e6b6839034550c28b162fad3e/1748810724" }, new[] { "Grand Theft Auto V", "3240220/478153532/b74a7322cbaece3aac7ef4f5a07d498d92d1633b/1765478654" },
            new[] { "PUBG: BATTLEGROUNDS", "578080/1309225277/08ba54c8ba10768fa42079088e766a37ae14b242/1758181273" } };
        static readonly object um = new object(); static bool tentou;
        public static string Dir { get { return Path.Combine(Log.Dir, "Cenas"); } }
        static string Arquivo(string[] l) { return Path.Combine(Dir, l[1].Split('/')[0] + ".mp4"); }
        /// <summary>Os vídeos que já estão neste computador, com o nome do jogo.</summary>
        public static List<KeyValuePair<string, string>> Tem() { return lista.Select(l => new KeyValuePair<string, string>(l[0], Arquivo(l))).Where(x => File.Exists(x.Value)).ToList(); }
        /// <summary>Entrega os vídeos na linha da janela, começando pelo do jogo pedido. Chama de novo quando chegar o que faltava.</summary>
        public static void Pedir(string game, Action<List<string>> got)
        {
            Dispatcher ui = Dispatcher.CurrentDispatcher; ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    Func<List<string>> have = () => lista.OrderByDescending(l => game != "" && Herois.Mesmo(l[0], game)).Select(Arquivo).Where(File.Exists).ToList(); List<string> a = have(); if (a.Count > 0) ui.BeginInvoke(new Action(() => got(a))); if (!Rede || a.Count == lista.Length) return;
                    lock (um) { if (!tentou) { tentou = true; Directory.CreateDirectory(Dir); foreach (string[] l in lista) if (!File.Exists(Arquivo(l))) try { Baixa(Loja + l[1] + "/microtrailer.mp4", Arquivo(l)); } catch (WebException) { /* sem internet, ou a loja trocou o vídeo: fica a imagem */ } catch (IOException e) { Log.Write("vídeo do fundo", e); } } }
                    List<string> b = have(); if (b.Count > a.Count) ui.BeginInvoke(new Action(() => got(b)));
                }
                catch (Exception e) { Log.Write("vídeos do fundo", e); }
            });
        }
        static void Baixa(string url, string file)
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; HttpWebRequest q = (HttpWebRequest)WebRequest.Create(url); q.UserAgent = "Klipa"; q.Timeout = q.ReadWriteTimeout = 15000; const int most = 8 << 20; byte[] all;
            using (WebResponse r = q.GetResponse()) using (Stream s = r.GetResponseStream()) using (MemoryStream m = new MemoryStream()) { byte[] b = new byte[1 << 16]; int n; while ((n = s.Read(b, 0, b.Length)) > 0) { m.Write(b, 0, n); if (m.Length > most) return; } if (r.ContentLength > 0 && r.ContentLength != m.Length) return; all = m.ToArray(); }
            if (all.Length < 1000 || all[4] != 'f' || all[5] != 't' || all[6] != 'y' || all[7] != 'p') return; File.WriteAllBytes(file + ".parte", all); File.Move(file + ".parte", file);
        }
        /// <summary>Desligou: os vídeos saem do computador.</summary>
        public static void Apaga() { ThreadPool.QueueUserWorkItem(delegate { lock (um) { tentou = false; for (int i = 0; i < 10 && Directory.Exists(Dir); i++) try { Directory.Delete(Dir, true); } catch (IOException) { Thread.Sleep(300); } catch (UnauthorizedAccessException) { Thread.Sleep(300); } } }); }
    }

    /// <summary>Uma imagem que se mexe: toca os vídeos um atrás do outro, sem som e sem emenda. São dois tocadores: enquanto um aparece, o outro já deixa o próximo aberto.</summary>
    public sealed class Cena
    {
        readonly MediaPlayer[] p = new MediaPlayer[2]; readonly DrawingGroup[] g = new DrawingGroup[2]; readonly bool[] pronto = new bool[2]; readonly string[] files; int on, next, bad; bool play, fim; public readonly DrawingImage Imagem; public event Action Pronta;
        public Cena(IEnumerable<string> l)
        {
            files = l.ToArray(); DrawingGroup all = new DrawingGroup { ClipGeometry = new RectangleGeometry(new Rect(0, 0, 854, 480)) }; all.Children.Add(new GeometryDrawing(Brushes.Black, null, new RectangleGeometry(new Rect(0, 0, 854, 480)))); for (int i = 0; i < 2; i++)
            {
                int k = i; p[i] = new MediaPlayer { Volume = 0, IsMuted = true, ScrubbingEnabled = true }; g[i] = new DrawingGroup { Opacity = i == 0 ? 1 : 0 }; g[i].Children.Add(new VideoDrawing { Rect = new Rect(-113, -64, 1080, 608) /* corta as faixas pretas de cinema */, Player = p[i] }); all.Children.Add(g[i]);
                p[i].MediaOpened += delegate { if (fim) return; pronto[k] = true; bad = 0; if (k == on) { if (play) p[k].Play(); if (Pronta != null) { Action a = Pronta; Pronta = null; a(); } } }; p[i].MediaEnded += delegate { if (k == on) Troca(); }; p[i].MediaFailed += (o, e) => { if (fim) return; if (++bad > files.Length) { Log.Write("vídeo do fundo", e.ErrorException); return; } Abre(k); };
            }
            Imagem = new DrawingImage(all); Abre(0); Abre(1);
        }
        void Abre(int k) { pronto[k] = false; p[k].Open(new Uri(files[next++ % files.Length])); p[k].Pause(); }
        void Troca() { if (fim) return; int a = on, b = 1 - on; if (!pronto[b]) { p[a].Position = TimeSpan.Zero; if (play) p[a].Play(); return; } on = b; if (play) p[b].Play(); g[b].Opacity = 1; g[a].Opacity = 0; Abre(a); }
        public bool Tocando { get { return play && !fim; } } public TimeSpan Onde { get { return p[on].Position; } }
        public void Toca(bool v) { if (v == play || fim) return; play = v; if (!pronto[on]) return; if (v) p[on].Play(); else p[on].Pause(); }
        public void Fecha() { if (fim) return; fim = true; foreach (MediaPlayer m in p) { m.Stop(); m.Close(); } }
    }
}

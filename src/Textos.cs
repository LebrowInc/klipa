// Os textos prontos da biblioteca, separados pelo que a pessoa quer fazer. Cada um é só um ponto de partida: frase, letra, cor e movimento mudam depois.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Klipa
{
    public sealed class TextModel
    {
        public string Group, Name; readonly Action<Clip> set;
        TextModel(string group, string name, Action<Clip> how) { Group = group; Name = name; set = how; }
        /// <param name="moving">Cada texto existe dos dois jeitos: com entrada e saída, ou parado. O que não tem movimento próprio entra e sai num fade curto.</param>
        public Clip Make(bool moving) { Clip c = new Clip { Kind = MediaKind.Text, Dur = 4, Name = "Texto", AnimInDur = 0.4, AnimOutDur = 0.3, Wrap = 0.9 }; set(c); if (!moving) c.AnimIn = c.AnimOut = c.AnimLoop = 0; else if (c.AnimIn == 0) { c.AnimIn = c.AnimOut = Fade; c.AnimInDur = 0.3; } return c; }

        // movimentos de entrada, com os números de Catalog.Anims
        const int Fade = 1, Left = 2, Up = 5, Near = 6, Far = 7, Curtain = 9, Blur = 10, Flash = 11, Bounce = 12, Type = 13, Flip = 14, Spring = 15, SoftLeft = 16, SoftUp = 17, Stamp = 19, Zoom = 20, FlipUp = 23, Lamp = 26, Sling = 28, SlingSide = 29;
        static void T(Clip c, string text, string font, double size, int anim = 0, double dur = 0.4)
        {
            c.Text = text; c.Font = font; c.Size = size; c.Bold = font.StartsWith("Archivo") || font == "Space Mono"; c.Shadow = 0; c.AnimIn = anim; c.AnimInDur = dur; c.AnimOut = anim == 0 ? 0 : anim == Left || anim == Blur || anim == Curtain ? anim : Fade;
        }
        static void Box(Clip c, string color, double alpha, string fill = "#FFFFFF") { c.Box = color; c.BoxAlpha = alpha; c.Fill = fill; }
        static void Line(Clip c, double w, string color = "#000000") { c.StrokeW = w; c.Stroke = color; }

        public static readonly TextModel[] All = {
            new TextModel("Títulos", "Direto", c => { T(c, "Título", "Archivo Expanded", 150); c.Shadow = 0.3; }),
            new TextModel("Títulos", "Cartaz", c => T(c, "CARTAZ", "Anton", 210, Curtain, 0.6)),
            new TextModel("Títulos", "Alto", c => T(c, "BEM ALTO", "Bebas Neue", 220, Up, 0.5)),
            new TextModel("Títulos", "Elegante", c => T(c, "Elegante", "Instrument Serif", 190, Blur, 0.8)),
            new TextModel("Títulos", "Com calma", c => { T(c, "com calma", "Instrument Serif", 180, Blur, 1); c.Italic = true; }),
            new TextModel("Títulos", "Revista", c => T(c, "Revista", "Abril Fatface", 170)),
            new TextModel("Títulos", "Editorial", c => T(c, "Editorial", "DM Serif Display", 160, Fade, 0.7)),
            new TextModel("Títulos", "Contorno", c => { T(c, "CONTORNO", "Anton", 200, Curtain, 0.6); c.Fill = "#00FFFFFF"; Line(c, 0.12, "#FFFFFF"); }),
            new TextModel("Títulos", "Etiqueta", c => { T(c, "Etiqueta", "Archivo Expanded", 100, Curtain, 0.5); Box(c, "#FFFFFF", 1, "#111111"); }),
            new TextModel("Títulos", "Manchete", c => { T(c, "MANCHETE", "Anton", 170, Stamp, 0.5); Box(c, "#C8232C", 1); }),
            new TextModel("Títulos", "Duas linhas", c => { T(c, "A HISTÓRIA\nDE HOJE", "Bebas Neue", 210, Sling, 0.8); c.LineGap = 0.86; }),
            new TextModel("Títulos", "Capítulo", c => { T(c, "Capítulo 1\nO começo", "Instrument Serif", 130, SoftUp, 0.9); c.LineGap = 0.98; }),
            new TextModel("Títulos", "Gigante", c => T(c, "OI", "Anton", 480, Zoom, 0.6)),
            new TextModel("Títulos", "Fio", c => { T(c, "Só o fio", "DM Serif Display", 190, SoftLeft, 0.8); c.Fill = "#00FFFFFF"; Line(c, 0.05, "#FFFFFF"); }),

            new TextModel("Rodapé", "Simples", c => { T(c, "Legenda do vídeo", "Archivo", 58); c.Y = 0.36; Line(c, 0.35); }),
            new TextModel("Rodapé", "Faixa preta", c => { T(c, "Legenda discreta", "Archivo", 54); c.Y = 0.36; Box(c, "#000000", 0.78); }),
            new TextModel("Rodapé", "Faixa branca", c => { T(c, "Legenda clara", "Archivo", 54); c.Y = 0.36; Box(c, "#FFFFFF", 1, "#111111"); }),
            new TextModel("Rodapé", "Amarela", c => { T(c, "Legenda amarela", "Archivo", 58); c.Y = 0.36; c.Fill = "#FFE14D"; Line(c, 0.4); }),
            new TextModel("Rodapé", "Palavra forte", c => { T(c, "PALAVRA FORTE", "Anton", 110, Far, 0.18); c.Y = 0.28; Line(c, 0.3); }),
            new TextModel("Rodapé", "De filme", c => { T(c, "Você demorou.", "Archivo", 50); c.Bold = false; c.Y = 0.4; c.Fill = "#F4EFE2"; c.Shadow = 0.9; }),
            new TextModel("Rodapé", "Com marca-texto", c => { T(c, "o mais importante", "Archivo", 56, Curtain, 0.4); c.Y = 0.34; Box(c, "#D9FF3F", 1, "#111111"); }),
            new TextModel("Rodapé", "Serifada", c => { T(c, "uma legenda mais calma", "Instrument Serif", 74, SoftUp, 0.6); c.Y = 0.36; c.Shadow = 0.8; }),
            new TextModel("Rodapé", "Sombra forte", c => { T(c, "Lê isso aqui", "Archivo Expanded", 66, SoftUp, 0.35); c.Y = 0.33; c.Shadow = 1; }),

            new TextModel("Redes", "Siga para mais", c => { T(c, "Siga para mais", "Archivo", 66, Spring, 0.7); Box(c, "#FFFFFF", 1, "#111111"); c.Y = 0.3; }),
            new TextModel("Redes", "Parte 1", c => { T(c, "PARTE 1", "Anton", 120, Stamp, 0.45); Box(c, "#101114", 0.92); c.Y = -0.34; }),
            new TextModel("Redes", "Espera o final", c => { T(c, "espera o final", "Archivo Expanded", 84, SoftUp, 0.4); Line(c, 0.35); c.Y = -0.3; }),
            new TextModel("Redes", "Link na bio", c => { T(c, "Link na bio", "Archivo", 60, SlingSide, 0.8); Box(c, "#2B4BFF", 1); c.Y = 0.32; }),
            new TextModel("Redes", "Resposta", c => { T(c, "Respondendo a @nome\nsua pergunta aqui", "Archivo", 48, Spring, 0.6); Box(c, "#FFFFFF", 1, "#111111"); c.Align = 0; c.LineGap = 1.2; c.Y = -0.28; }),
            new TextModel("Redes", "Três dicas", c => { T(c, "3 DICAS\nque ninguém conta", "Archivo Expanded", 88, SoftUp, 0.5); c.LineGap = 1.02; Line(c, 0.25); }),
            new TextModel("Redes", "Antes", c => { T(c, "antes", "Archivo", 58, SoftLeft, 0.4); Box(c, "#000000", 0.8); c.X = -0.34; c.Y = -0.38; }),
            new TextModel("Redes", "Depois", c => { T(c, "depois", "Archivo", 58, SoftLeft, 0.4); Box(c, "#FFFFFF", 1, "#111111"); c.X = -0.34; c.Y = -0.38; }),

            new TextModel("Viagem e datas", "Lugar", c => { T(c, "Rio de Janeiro\n22,9° S, 43,2° O", "Space Mono", 54, Type, 1.4); c.LineGap = 1.25; c.Shadow = 0.5; }),
            new TextModel("Viagem e datas", "Dia 1", c => { T(c, "Dia 1", "Instrument Serif", 200, SoftUp, 0.9); c.Italic = true; c.Shadow = 0.3; }),
            new TextModel("Viagem e datas", "Hora", c => { T(c, "05:42", "Bebas Neue", 230, Fade, 0.6); c.Shadow = 0.4; }),
            new TextModel("Viagem e datas", "Verão", c => { T(c, "Verão 2026", "Shrikhand", 150, Spring, 0.8); c.Fill = "#FFD27A"; }),
            new TextModel("Viagem e datas", "Cartão-postal", c => { T(c, "Saudades daqui", "Yellowtail", 160, Curtain, 1); c.Angle = -5; c.Shadow = 0.5; }),
            new TextModel("Viagem e datas", "Anos depois", c => { T(c, "Dez anos depois", "DM Serif Display", 110, Fade, 1.2); c.AnimOutDur = 1; }),

            new TextModel("Nomes e créditos", "Nome e função", c => { T(c, "Seu nome\nO que você faz", "Archivo", 48); c.X = -0.3; c.Y = 0.32; c.Align = 0; c.LineGap = 1.2; Box(c, "#000000", 0.78); }),
            new TextModel("Nomes e créditos", "Nome que entra", c => { T(c, "Nome da pessoa", "Archivo", 54, Left, 0.6); c.X = -0.27; c.Y = 0.34; c.Align = 0; Box(c, "#000000", 0.75); }),
            new TextModel("Nomes e créditos", "Nome elegante", c => { T(c, "Seu nome", "Instrument Serif", 96, Curtain, 0.8); c.X = -0.3; c.Y = 0.34; c.Align = 0; c.Shadow = 0.3; }),
            new TextModel("Nomes e créditos", "Lugar e data", c => { T(c, "São Paulo, 1998", "Special Elite", 60, Type, 1.4); c.X = -0.27; c.Y = 0.36; c.Align = 0; c.Shadow = 0.4; }),
            new TextModel("Nomes e créditos", "Um filme de", c => { T(c, "Um filme de\nSeu nome", "Instrument Serif", 92, Blur, 1.4); c.LineGap = 1.05; c.AnimOutDur = 1; }),
            new TextModel("Nomes e créditos", "Citação", c => { T(c, "“Uma frase que\nvale a pena guardar”", "Instrument Serif", 92, Fade, 0.8); c.Italic = true; c.LineGap = 1; }),
            new TextModel("Nomes e créditos", "Créditos", c => { T(c, "Direção\nSeu nome\n\nMúsica\nQuem tocou", "Archivo", 46, Fade, 0.6); c.LineGap = 1.35; }),
            new TextModel("Nomes e créditos", "Fim", c => { T(c, "Fim", "Instrument Serif", 230, Fade, 1.2); c.Italic = true; c.AnimOutDur = 1.2; }),

            new TextModel("Games", "Ace", c => T(c, "ACE", "Black Ops One", 230, Far, 0.25)),
            new TextModel("Games", "Clutch", c => { T(c, "CLUTCH", "Anton", 220, Left, 0.3); c.Italic = true; c.Fx["rgb"] = 0.35; }),
            new TextModel("Games", "Placar", c => { T(c, "13 x 7", "Bebas Neue", 160, Flip, 0.5); Box(c, "#101114", 0.92); }),
            new TextModel("Games", "Recorde", c => { T(c, "Novo recorde", "Archivo Expanded", 92, Curtain, 0.5); Box(c, "#D9FF3F", 1, "#111111"); }),
            new TextModel("Games", "GG", c => { T(c, "GG", "Luckiest Guy", 260, Bounce, 0.7); c.Fill = "#FFE14D"; Line(c, 0.5, "#1B1238"); }),
            new TextModel("Games", "Fase", c => T(c, "FASE 1", "Press Start 2P", 110, Type, 0.8)),
            new TextModel("Games", "Arcade", c => { T(c, "Round 1", "Righteous", 170, Flip, 0.5); c.Fill = "#8FE9FF"; }),
            new TextModel("Games", "Quadrinho", c => { T(c, "BANG!", "Bangers", 230, Far, 0.22); c.Angle = -6; Line(c, 0.45); }),
            new TextModel("Games", "Vitória", c => { T(c, "VITÓRIA", "Black Ops One", 200, Stamp, 0.5); c.Fill = "#FFD94A"; Line(c, 0.2, "#2A1B00"); }),
            new TextModel("Games", "Derrota", c => { T(c, "DERROTA", "Black Ops One", 200, Zoom, 0.8); c.Fill = "#E0503A"; }),
            new TextModel("Games", "Na cabeça", c => { T(c, "NA CABEÇA", "Anton", 190, Stamp, 0.35); c.Italic = true; Line(c, 0.2); }),
            new TextModel("Games", "Mais um", c => { T(c, "+1", "Archivo Expanded", 200, Sling, 0.6); c.Fill = "#D9FF3F"; }),
            new TextModel("Games", "Chefão", c => { T(c, "CHEFÃO", "Press Start 2P", 120, Lamp, 0.9); c.Fill = "#FF6B5E"; }),

            new TextModel("Com personalidade", "Pincel", c => { T(c, "olha só isso", "Permanent Marker", 120, Curtain, 0.5); c.Angle = -4; }),
            new TextModel("Com personalidade", "Caderno", c => T(c, "feito à mão", "Caveat", 170, Curtain, 0.9)),
            new TextModel("Com personalidade", "Letreiro", c => { T(c, "Boa noite", "Yellowtail", 200, Flash, 0.6); c.Fill = "#FFD9C2"; c.Fx["glow"] = 0.6; }),
            new TextModel("Com personalidade", "Neon", c => { T(c, "NEON", "Monoton", 190, Flash, 0.6); c.Fill = "#9BE8FF"; c.Fx["glow"] = 0.8; }),
            new TextModel("Com personalidade", "Bons tempos", c => { T(c, "Bons tempos", "Shrikhand", 150, Up, 0.5); c.Fill = "#FFE9C4"; }),
            new TextModel("Com personalidade", "Domingo", c => { T(c, "Domingo", "Bowlby One", 150, Near, 0.4); c.Fill = "#F2C879"; }),
            new TextModel("Com personalidade", "Carimbo", c => { T(c, "ARQUIVADO", "Special Elite", 120, Far, 0.2); c.Angle = -7; c.Fill = "#E0503A"; }),
            new TextModel("Com personalidade", "Digitando", c => { T(c, "digitando", "Space Mono", 84, Type, 1.2); Box(c, "#000000", 0.85); }),
            new TextModel("Com personalidade", "Bilhete", c => { T(c, "não esquece!", "Permanent Marker", 92, Spring, 0.6); c.Angle = -3; Box(c, "#FFE68A", 1, "#2A2414"); }),
            new TextModel("Com personalidade", "Letreiro falhando", c => { T(c, "ABERTO", "Righteous", 190, Lamp, 1); c.Fill = "#FF9AA8"; c.Fx["glow"] = 0.8; }),

            new TextModel("Com defeito", "Sem sinal", c => { T(c, "SEM SINAL", "VT323", 210); c.Fx["vhs"] = 1; c.Fx["rgb"] = 0.7; }),
            new TextModel("Com defeito", "Falha", c => { T(c, "FALHA", "Archivo Expanded", 160); c.Fx["glitch"] = 0.8; c.Fx["rgb"] = 0.5; }),
            new TextModel("Com defeito", "Debaixo d'água", c => { T(c, "debaixo d'água", "Instrument Serif", 160, Blur, 1); c.Italic = true; c.Fill = "#CFEFF5"; c.Fx["wave"] = 0.45; }),
            new TextModel("Com defeito", "Gravando", c => { T(c, "REC 00:12:48", "VT323", 110, Lamp, 0.7); c.X = -0.3; c.Y = -0.4; c.Fx["vhs"] = 0.6; }),
            new TextModel("Com defeito", "Fita", c => { T(c, "PLAY", "VT323", 260, Lamp, 0.6); c.Fx["vhs"] = 0.8; })
        };
        public static string[] Groups { get { return All.Select(x => x.Group).Distinct().ToArray(); } }
    }
}

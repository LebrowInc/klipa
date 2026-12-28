# Como o Klipa funciona por dentro

Dois programas para Windows 10 (1903 ou mais novo) e 11, 64 bits. Usam só o que já vem no Windows.

- **Klipa Editor**: corta, monta e exporta vídeos.
- **Klipa Recorder**: com a Live Screen ligada, guarda os últimos minutos do jogo (de 30 segundos a 1 hora) e salva com um botão.

## Pasta `dist/`

- `Instalar-Klipa-Editor.exe` e `Instalar-Klipa-Recorder.exe`: um instalador para cada programa. Saem do mesmo código, `instalador/Setup.cs`, e cada um mexe só no seu. Instalam na conta do usuário, sem administrador.
- `Klipa Editor.exe` e `Klipa Recorder.exe`: abrem direto, sem instalar.
- `SHA256.txt`: a soma dos instaladores, para publicar junto.

Os dois vão para a mesma pasta, `%LOCALAPPDATA%\Programs\Klipa`. É assim que um acha o outro. Cada um tem a própria linha em Aplicativos instalados e o próprio `Remover Klipa ….exe`. Quem vem da versão 0.7, que tinha um instalador só, passa para o jeito novo na primeira atualização.

Instalação silenciosa: `Instalar-Klipa-Editor.exe --quieto [--pasta <pasta>]`. Para remover: `"Remover Klipa Editor.exe" --remover --quieto`.

## Atualização

`src/Novo.cs` procura, baixa e confere; `src/NovoCartao.cs` tem o cartão da tela inicial e o botão com a setinha, ao lado do minimizar, iguais nos dois programas. A procura acontece uma vez, dois segundos depois de abrir, e nunca durante a edição. Uma luz dá três voltas na borda do cartão e para. "Agora não" o recolhe para a setinha, e ele não volta sozinho naquela versão. Ao reiniciar, o K se desdobra (`KVivo`, em `src/Marca.cs`) e o instalador continua o movimento. A pergunta é um `HEAD` em `releases/latest`: o GitHub responde com o endereço da última versão, e só vale um endereço desta página com três números, maior que a versão de agora. O instalador vem por HTTPS e é conferido com o `SHA256.txt` da mesma versão, ao chegar e de novo na hora de abrir. Isso garante que o arquivo chegou inteiro; não é uma assinatura, então a segurança dele é a da conta do GitHub. Toda versão publicada precisa dos dois instaladores e do `SHA256.txt`.

O instalador recebe `--atualizar --espera <processo>`: espera o programa fechar, troca e abre de novo. Com `--quieto` no lugar, troca em silêncio, para quem escolheu "Quando eu fechar". Com "Atualizar sozinho", que vem desligado, o instalador é baixado em silêncio e entra do mesmo jeito, ao fechar. Antes de reiniciar, o Editor guarda o projeto no backup, sem tocar no arquivo da pessoa, e o abre de novo na mesma hora do vídeo. Uma cópia fora da pasta de instalação não procura sozinha, e o motor do Recorder nunca procura.

## Segurança

- `src/Seguro.cs` confere todo projeto antes de abrir: caminhos, cores, letras e números. Caminho de rede só vale se a pessoa já trouxe algo daquele servidor (`Settings.Servers`). Campo novo em `Clip` ou `Project` que aceite caminho, cor ou nome de letra precisa passar por lá. A prova é "projeto de fora", na parte 5 de `testar.sh`.
- `Seguro.Portas` é a primeira linha de cada programa: depois dela, DLL só vem do Windows. Medido com 45 DLLs plantadas ao lado do instalador: nenhuma foi carregada.
- Outro programa se chama sempre pelo caminho completo.

## Textos nas telas

Legenda só quando a pessoa ficaria sem saber algo, e em poucas palavras ("Todas livres", "Sem abrir janela"). Nada de explicar como usar.

Nome de botão e de menu é o que um editor profissional usaria: Remover, Aparar, Silenciar, Substituir, Aplicar a todos. Nada de "tirar", "pôr", "tudo pequeno" ou "deixar pra lá".

## Tela inicial do Editor

`src/Inicio.cs`. O título gigante passa por trás de cinco cartões de vidro: começar com um vídeo, ou um projeto vazio em um dos quatro formatos (`MainWindow.StartWith`). Embaixo ficam os projetos e os clipes do Recorder; "Projetos" e "Clipes", no menu do alto, abrem a lista inteira com busca. Com um projeto aberto, ele aparece na barra de baixo, em "Aberto agora", e nunca vira fundo da tela.

Na primeira vez, os dois programas mostram as boas-vindas (`Boasvindas`, em `src/Vidro.cs`): uma tela só, que não volta (`Settings.Welcomed`) e que se abre de novo em Ajuda, no Editor, ou em Sobre, no Recorder.

## Como o Recorder sabe que é um jogo

Na ordem, e a primeira resposta vale:

1. O que a pessoa marcou em Ajustes > Jogos, ligado ou ignorado.
2. A lista de títulos famosos em `src/Acervo.cs`. Para incluir um, basta `programa=Nome`.
   Antes das outras respostas, os lançadores ficam de fora (`Jogos.Lancador` e `Porta`): pelo nome, pela pasta e pelo que o próprio arquivo diz ser. Eles ficam na pasta dos jogos e não fecham junto com eles, então a partida nunca terminaria.
3. O que está instalado por Steam, Epic, GOG, Ubisoft, EA, Riot, Battle.net, Rockstar e Xbox, e o que a Barra de Jogos do Windows já viu.
4. Arquivos de motor de jogo ao lado do programa: Unity, Unreal, Godot, GameMaker, RPG Maker, Source.
5. Só se a pessoa ligar em Ajustes > Jogos (vem desligado): programa desconhecido em foco e em tela cheia por 2 segundos. Navegadores, players e películas ficam de fora.

Nada é lido de dentro do jogo. Sem jogo aberto não há captura, nem opção para isso: a Live Screen dorme, e o Windows avisa quando a janela da frente muda. Quando o jogo fecha, a gravação para na hora e a fita fica disponível por 2 minutos.

## Formato e tamanho

O Recorder grava em HEVC com taxa variável quando a placa codifica e o Windows abre esse formato; senão, em H.264. Em Ajustes > Qualidade, "Formato que abre em tudo" força o H.264. O som da fita temporária é comprimido sem perda (`Aperto`, em `src/Recorder.cs`), e o do clipe sai em AAC de 192 kb/s. Quando há mais de um som, o clipe leva também uma faixa para cada: o jogo (160 kb/s), os outros programas (128 kb/s) e a voz (96 kb/s).

Medido com um clipe de CS2: o HEVC ocupou cerca de 20% menos em ação e 80% menos em cena parada. Cinco minutos em 720p, 60 quadros, passaram de 269 MB de fita para cerca de 180 MB, e o clipe fica com cerca de 130 MB.

### Faixas separadas

`src/Trilhas.cs` marca as faixas extras como desligadas e do mesmo grupo da principal: todo tocador toca só a mistura. O leitor do Windows lista as faixas em outra ordem, então `MediaFile.SoundStreams` casa cada uma pela taxa de som. Por isso as taxas precisam ser todas diferentes. No Editor, "Separar faixas de áudio" cria um clipe de som para cada.

Quem separa o som do jogo do som dos outros programas é o próprio Windows (`SomDe`, em `src/Audio.cs`): uma captura só com o jogo e os programas que ele abriu, outra com todo o resto. Nada entra no jogo. Pede o Windows 10 de 2020 (versão 2004) ou mais novo. Antes dele, sem jogo aberto, ou com uma saída de som escolhida em Ajustes, o som do PC vai todo junto, como era.

### Microfone limpo

`MicLimpo`, em `src/Audio.cs`, tira chiado e zumbido enquanto grava. Vem desligado. Atrasa o som em 21 ms, e a hora gravada volta o mesmo tanto. Medido: 1% de um núcleo.

### Jogadas sozinhas

`src/Jogadas.cs` nunca entra no jogo. No CS2 usa a Game State Integration: o jogo manda o placar para `127.0.0.1`, com uma senha sorteada que fica no arquivo de ajustes, e só contam os abates da própria pessoa. Dois abates com menos de 10 s entre eles (três no mata-mata), ou o quarto da rodada, viram uma marca no último. No League of Legends pergunta à Live Client Data a cada 2 s, e cada abate vale. No Dota 2 é a mesma integração do CS2, e o jogo só conta se tiver `-gamestateintegration` nas opções de inicialização. No Rocket League é a [Stats API](https://www.rocketleague.com/en/developer/stats-api) oficial: um JSON atrás do outro em `127.0.0.1:49123`, duas vezes por segundo, e cada gol da própria pessoa vale. O Recorder só troca o `PacketSendRate` se ele estiver em 0, e devolve o valor ao desligar.

O VALORANT não conta os abates a outros programas, então `src/Olho.cs` procura o desenho do abate na imagem que já está sendo gravada. Quatro vezes por segundo o Recorder lê um pedaço de 180×144 (em 1080p), embaixo no meio, e procura um anel claro e fino. O miolo muda com a skin da arma, o anel não. A nota vai de 0 a 1 e vale a partir de 0,25: em 50 imagens de partida sem abate a maior foi 0,03, e das 50 com o desenho 46 passaram. As imagens são de dois conjuntos públicos do Roboflow Universe (CC BY 4.0), [valorant-kill-detector](https://universe.roboflow.com/raphaels-workspace-0kiv9/valorant-kill-detector) e [valorant](https://universe.roboflow.com/daniels-magonis-0pjzx/valorant-9ufcp); nenhuma vai no programa. O anel tem que aparecer em duas leituras e sumir em até 15 s. Não sabemos ainda se ele aparece também ao assistir a um colega.

Nos outros jogos fica o Alt+F8.

### Momentos

Alt+F8 guarda só o instante, sem criar vídeo. Durante a partida ele vai para `partida.txt`; no vídeo pronto, para uma caixa própria no fim do MP4 (`Marcas`, em `src/Trilhas.cs`), que os outros programas pulam. Por isso os momentos continuam no arquivo se ele mudar de nome ou de pasta, e um corte leva os que estão dentro dele. Salvar um clipe durante a partida também marca. No Editor eles ficam presos ao clipe (`Marcas.On`), então andam junto quando ele é cortado, movido ou acelerado.

### A partida inteira

A fita já é gravada em pedaços de 12 segundos. Com `Settings.Matches`, ela só deixa de apagar os antigos: durante o jogo não há nada a mais para a placa nem para o processador. Cada pedaço fechado entra em `partida.txt`, então um PC desligado no meio perde no máximo 12 segundos; na próxima abertura, `Recorder.CleanOld` acha a pasta e a partida é montada.

- Quem monta é outro processo (`--montar`, em `src/Partidas.cs`), na menor prioridade do Windows e parando metade do tempo. Nunca começa com um jogo aberto. A imagem é copiada, não recodificada. Medido: 18 minutos e 1,5 GB em 19 segundos, com 2 dos 12 núcleos do Ryzen 5 5600G. Sem as pausas, 4,6 GB levaram 13 segundos.
- Limite: `MatchLimit`, 20 GB de fábrica. Passou, `Partidas.Trim` apaga as mais antigas de vez. Durante o jogo, o começo da fita sai se ela passar do limite ou se o disco chegar perto de 8 GB livres, contando o espaço para montar.
- O nome do arquivo diz tudo: `Partida <data>` pode sair, `Partida guardada <data>` nunca sai, e qualquer outro nome é um vídeo da pessoa. Menos de 1 minuto de jogo não vira partida.
- Cada jogo é uma partida. Trocar de monitor ou de qualidade no meio começa outra.

### Separar a partida

Alt+F7 (`Agent.Outra`) fecha a partida em um vídeo e começa outra sem sair do jogo. A que fechou é montada com o jogo aberto, na menor prioridade.

### Gravar direto

O clique sempre pergunta o que gravar: uma tela ou uma janela, com ou sem o som do PC e a voz (`src/Escolha.cs`), e guarda a escolha. A mesma lista aparece na janela, no cantinho e, pelo menu do ícone, no alto da tela; com um jogo aberto, ele vem marcado. Alt+F9 nunca pergunta (`Agent.Atalho`): grava o jogo, o programa da frente ou a tela, com o som da última escolha. Gravar outra coisa com o jogo aberto fecha a partida ali e começa outra depois. Uma janela só é gravada pelo Windows.Graphics.Capture (`src/Janela.cs`), que pede o Windows 10 de 2018 (versão 1803) ou mais novo; se ela fechar, o vídeo é salvo ali.

### Quando o driver da placa cai

Quem codifica é a placa de vídeo, pelo Media Foundation do Windows, e o driver roda dentro do nosso processo: se ele quebra, leva o Recorder junto. `src/Queda.cs` anota em `quedas.txt` onde foi, abre o motor de novo e a partida é montada com o que já estava no disco. Depois de uma queda no HEVC, o Recorder usa H.264 por 30 dias. Três quedas em 10 minutos e ele para de insistir. Abrir e fechar codificadores passa por uma trava só (`Recorder.Placa`).

### O cantinho

`src/Cantinho.cs` é um processo (`--canto`) que começa quando o mouse chega no ícone, fora de um jogo. Pronto, ele abre em cerca de 15 ms; do zero, em 0,3 segundo. Some ao clicar fora, espera 3 minutos escondido e sai da memória. Se um jogo abre, sai na hora. Ele e a janela dizem as mesmas frases (`Falas`) e usam as mesmas capas (`Capas`), que dá para arrastar para uma conversa. O motor continua sem janela nenhuma: parado, ocupa 25 MB e não usa o processador.

### Limite dos clipes

Vem desligado. Com um limite, `Clips.Trim` roda depois de cada clipe salvo e manda os mais antigos para a lixeira. Só entra na conta o que tem o nome que o Recorder deu. Nunca saem: o mais novo, os renomeados, os cortes e os usados em projetos recentes do Editor. Sem lixeira no disco, ou se um projeto não puder ser lido, nada sai. A lixeira também ocupa espaço até ser esvaziada.

## Vincular e agrupar

`src/Vinculo.cs`. `Clip.Liga` prende o áudio ao vídeo: cortar, aparar, mover, mudar a velocidade ou apagar um faz o mesmo no outro, e cada metade de um corte ganha o próprio par. A seleção continua só no clipe clicado. `Clip.Grupo` é outra coisa: clicar em um escolhe todos.

## Trecho, fala e silêncios

- **Trecho**: `Project.De` e `Project.Ate`, marcados com I e O, na régua ou na janela de exportar.
- **Música que baixa**: `Clip.Duck`. `src/Falado.cs` lê onde há fala nos blocos da voz separada, então barulho de jogo não conta. A curva sai do tempo do projeto e é a mesma na prévia e no arquivo.
- **Cortar silêncios**: `Falado.Pausas` acha, `Falado.Tirar` corta e leva junto o que está vinculado.

## Formas e áreas

`src/Formas.cs`. Uma forma é um clipe de imagem com o caminho `klipa:forma/nome`, desenhada no tamanho em que aparece. Uma área (`Clip.Area`) é um efeito que só mexe num pedaço da imagem que já está pronta embaixo dela (`Compositor.DrawArea`). `LW` e `LH` são o tamanho, em parte do quadro.

## Tempo: lento, parado e ao contrário

- **Câmera lenta**: `Compositor.Between` acha para onde cada pedaço da imagem andou entre dois quadros e desenha o que falta. Onde não tem certeza, mistura os dois. Custa cerca de 3 ms por quadro em 720p. Desliga em "Movimento liso".
- **Quadro parado**: `Clip.Frozen`. O clipe mostra sempre o quadro de `In`, sem som.
- **Ao contrário**: `src/Reverso.cs` faz uma cópia virada em `%LOCALAPPDATA%\Klipa\Ao contrário` e o clipe passa a usá-la. O projeto guarda o original (`RevOf`); se a cópia sumir, é refeita. Cópias sem uso há 90 dias são apagadas.

## Importar

- `src/Importa.cs` abre os arquivos fora da janela, na ordem, e junta os que não abriram num aviso só. Passou de um quarto de segundo, aparece a telinha com o andamento. Se outro projeto for aberto no meio, o que estava chegando é ignorado.
- Vídeo acima de Full HD ganha uma versão leve em 540p, usada só na prévia. A telinha fica até ela terminar; "Continuar editando" deixa isso por trás. Abrir outro projeto para o que ele não usa (`Proxy.Keep`).
- **Vídeo de celular**: o Windows gira sozinho o que foi filmado em pé; `MediaFile.KeepTurn` desliga isso, porque quem gira é o Compositor. O HDR de 10 bits é lido como está no arquivo e convertido pelo programa `Dez` de `shaders.hlsl`: até a metade do brilho nada muda, dali para cima ele é dobrado para caber numa tela comum. Pedir ao Windows já convertido era de quatro a cinco vezes mais lento.
- **Saltos**: em vídeo de iPhone o Windows pode cair até um segundo depois do ponto pedido. `VideoReader.Go` confere e volta mais, até cair antes.
- Os clipes do Recorder ficam atrás de um botão na aba Mídia, fechado a cada projeto novo.
- O painel do projeto passa por cima da prévia, e a imagem já fica fora do alcance dele (`PreviewPane.Shift`): abrir e fechar não mexe no vídeo.

## Versões e exportação

- `src/Versoes.cs`: antes de gravar por cima, o projeto do disco vai para `%LOCALAPPDATA%\Klipa\Versões`. A cada 20 segundos o Editor vê se algo mudou e, no máximo uma vez por minuto, guarda uma versão, mesmo em projeto que ainda não tem nome. Fica tudo dos últimos 15 minutos, uma a cada 5 minutos por 2 horas, uma por hora por 2 dias, depois uma por dia, até 60. Voltar a uma versão guarda antes o que está na tela.
- A exportação trabalha numa cópia do projeto (`MainWindow.Job`). Fechar a folha não cancela; o andamento fica no botão Exportar.

## Legendas

- `src/Fala.cs` é o reconhecedor. A rede é a Parakeet TDT 0.6B v3, da NVIDIA (CC BY 4.0). Quem faz as contas é o executor de redes do próprio Windows (`Windows.AI.MachineLearning`): primeiro no processador, com números de 8 bits; se o Windows não aceitar, na placa de vídeo, depois de uma conta de conferência (`Check`); por último, no processador com números comuns.
- O arquivo baixado só tem os pesos, em 5 bits, e o vocabulário. O desenho da rede é montado na hora, só com operações antigas do ONNX. Quem faz o arquivo é `ferramentas/fala.js`. Trocar o arquivo pede nome, tamanho e soma novos em `Baixa`.
- Medido em 79 frases do FLEURS em português: 6,0% de palavras erradas (5,7% sem comprimir), 14,5% com ruído forte. Em um Ryzen 5 5600G, 14 vezes mais rápido que o vídeo, com até 2 GB de memória, só enquanto ouve.
- `src/Ouvido.cs` baixa o arquivo (`Baixa`: continua de onde parou, confere a soma) e ouve o projeto pelo mesmo `Mixer` da prévia, sem as músicas e efeitos do Klipa. Com jogo e voz separados, dá para ouvir só a voz.
- `src/Legendas.cs` reparte as palavras em blocos, lê e grava SRT e faz a legenda seguir a fala quando o vídeo é cortado (`Follow`). `CapStyle` tem os jeitos prontos. Cada legenda é um clipe de texto comum com `Cap` ligado e o tempo de cada palavra em `Words`.
- `src/CapTela.cs` é a aba e a telinha de baixar.

## Linha do tempo

- Bolinhas (`Dots`, em `src/Timeline.cs`): uma em cada ponta do clipe, no meio da altura. No som mudam `FadeIn` e `FadeOut`; na imagem, no texto e no efeito, a duração da entrada e da saída, e criam um fade se não houver animação. Vídeo com a onda à vista tem as duas. Aparecem no clipe escolhido ou debaixo do ponteiro, em clipes com 68 pontos de largura ou mais. Onde há transição não há bolinha de imagem, porque a transição toma o lugar da animação.
- Encaixe automático (`Settings.Stick`, tecla N): a agulha gruda a 7 pontos de corte, marcador, começo e fim (`Needled`), e o que é arrastado, a 9 (`Snap`). Clipe com menos de 24 pontos na tela não puxa a agulha. Ctrl segurado solta. Não confundir com a faixa principal magnética (`Project.Magnet`), que fecha os espaços.
- Visualização das faixas (`Settings.Rows`): 0 Foco no vídeo, cada tipo com a sua altura; 1 Uniforme, todas com 60; 2 Compacta, todas com 28 e sem a onda embaixo do vídeo. O botão fica ao lado do microfone e abre o painel de `src/Visao.cs`, com as três em miniatura e as duas chaves. O botão direito no vazio só tem ações.
- Cor das camadas (`ClipT`, `ClipE`, `ClipF`, `ClipA`, `ClipS`, em `src/Ui.cs`): texto, efeito, filtro, som e voz, todas com a mesma claridade. `L` na frente do nome é a faixa atrás dos clipes; `I`, a onda por cima. O desenho na beirada diz o que há na faixa e vira "..." com o ponteiro em cima.
- Gota da agulha (`Head`, `OnNeedle`): pega a 11 pontos na régua e a 4 na linha. Por cima dos clipes, a borda, a bolinha e a transição têm a vez; um clique sem arrastar escolhe o clipe de baixo. As mãos (`Mao`) são desenhadas aqui, porque o Windows não tem esses ponteiros.

## Voz separada

- `src/Voz.cs` tira tudo que não é voz. A rede é a DeepFilterNet3, de Hendrik Schröter (MIT ou Apache 2.0), e roda no mesmo executor de redes do Windows das legendas. Os pesos vão dentro do Editor (`voz/voz.bin`, 4 MB, feito por `ferramentas/voz.js`); licença em `voz/DE-ONDE-VEIO.txt`.
- O som é dividido em blocos de 20 segundos, com 2 segundos de aquecimento antes de cada um. Cada núcleo cuida de um bloco, em prioridade baixa, a partir da agulha (`VozFila`). Enquanto um bloco não chega, toca o som original.
- O volume de cada bloco é acertado antes da rede e devolvido depois: ela emudece gravação baixa.
- A voz pronta fica em `%LOCALAPPDATA%\Klipa\Voz`, 345 MB por hora de som usado. O que passa 30 dias parado sai sozinho; dá para apagar em Desempenho.
- `src/Estudio.cs` é a mesa de som, aplicada na hora de tocar: tira o eco da sala, corrige o timbre pela média da própria voz, segura o "s", nivela, comprime e limita. Sai perto de -16 LUFS. Mudar os controles não separa de novo.
- A exportação espera a voz de que precisa (`ExportJob.Before`), mesmo que o projeto aberto mude no meio.
- Medido em um Ryzen 5 5600G: 109 vezes mais rápido que o som, contando a leitura do arquivo; 20 minutos em 11 segundos. A mesa custa 0,26% do tempo. Com o barulho na mesma altura da voz, ela sai 19,5 dB acima dele.

## Arte

`Dobra`, em `src/Marca.cs`, é o K: uma fita dobrada em três chapas. `Arte` desenha a luz: feixes desfocados, prateados em repouso e laranja quando algo está gravando. Nenhuma tela usa foto do jogo como fundo.

`src/Vidro.cs` tem o resto do visual: `Luzes` (a luz que anda devagar), `Vidro` (o painel), `Letreiro` (o título gigante) e o menu do alto. Há dois temas, escuro e claro, e a mesma luz passa por trás da edição, dos ajustes e das janelas; nessas telas ela fica parada. Nada é desfocado ao vivo: a luz já é desenhada macia, e o título é embaçado uma vez só, quando muda de tamanho. A luz para com a janela atrás de outra, minimizada, com as animações do Windows desligadas ou sem placa de vídeo.

## Quem fez

`Logo.Autor`, em `src/Marca.cs`, é o nome de quem fez o Klipa. Dali ele vai para a tela inicial do Editor, a página Sobre dos dois programas, o instalador, as propriedades dos arquivos e a lista de aplicativos do Windows. No README e no `build.ps1` (arquivo de licenças) o nome está escrito à parte.

## Efeitos, filtros, transições, textos e músicas

- Regra da casa: nada brega. O que saiu por isso está em `Catalog.OldFilters` e `Catalog.OldEffects`: some da biblioteca, mas projeto antigo que usa continua igual.
- Filtros: 178 em 12 grupos. Os 145 mais novos são receitas em `src/filtros.txt`, uma por linha (matriz de cor, curvas, tons de sombra e luz), lidas por `src/Receitas.cs` e transformadas num cubo de cor igual ao de um `.cube`. Filtro novo é uma linha. No projeto, ele é `Filter = 998` com o nome da receita em `Lut`. As origens e licenças estão em `src/filtros-licenca.txt`.
- Efeitos: 158 em 10 grupos. Os mais novos ficam em `src/efeitos.hlsl`, cada um com uma linha `//# chave | nome | força`, e só rodam quando estão em uso, um depois do outro. O mais pesado custa 3 ms por quadro em 1080p. Efeito novo é uma função e a linha dele.
- A biblioteca mostra um grupo por vez (`Tiles.Chips`), então a quantidade não pesa na rolagem.
- Transições: 179. 36 foram escritas para o Klipa e ficam em `src/passagens.hlsl`: giros, câmera, zoom e montagem, com a borda espelhada, o corte no pico da velocidade e o borrão feito de várias poses da câmera. As outras 143 ficam em `src/transicoes/`, uma por arquivo, vindas do gl-transitions (MIT). `ferramentas/transicoes.js` converte de GLSL para HLSL. Nome, grupo, cor e lado ficam em `Catalog`. A transição mora no clipe que entra (`Clip.Cut`) e não muda o tempo do vídeo.
- Textos prontos: `src/Textos.cs`, separados por uso.
- Músicas gravadas: `musicas/*.m4a`, em domínio público, com a origem em `musicas/DE-ONDE-VIERAM.txt`. `ferramentas/musica.cs` mede, corta e iguala o volume. As outras cinco são tocadas pelo próprio programa em `src/Music.cs`.
- Efeitos sonoros: 243 em 12 tipos. São 192 gravações em domínio público, do acervo FSD50K, em `sons/*.m4a`, com autor e endereço de cada uma em `sons/DE-ONDE-VIERAM.txt`. Os outros 51 são feitos por conta em `src/Sons.cs`, sem gravação de ninguém.
- `sons/efeitos.txt` é o catálogo: tipo, nome, arquivo, segundos, a forma da onda em 36 alturas (de 0 a f) e as palavras que a busca também acha. A ordem das linhas é a ordem na tela, e o som com `*` dá o desenho do tipo. Para pôr outro som: o `.m4a` na pasta, uma linha no catálogo e o autor na lista. O teste `efeitos sonoros` confere a duração e escreve a onda certa se a do catálogo não bater.
- A tela é `src/SonsTela.cs`. O som só sai de dentro do programa para o disco quando alguém ouve ou usa.
- Texto: `Clip.Wrap` é a largura da linha em relação ao quadro; 0 não quebra, que é como os projetos antigos abrem.

- Nomes, grupos e força de entrada ficam em `Catalog`, em `src/Model.cs`. As contas ficam em `src/shaders.hlsl`: os 12 primeiros efeitos em `Main`, os outros em `MainX`, que só roda quando um deles está em uso.
- A montagem já deixa os programas da placa prontos na pasta `placa/` e os embute. Compilar na abertura custava de 1 a 3 segundos.
- Filtros `.cube` de qualquer site entram por "Trazer filtro" ou soltando o arquivo na janela. Uma cópia fica em `%LOCALAPPDATA%\Klipa\Filtros`.
- As amostras usam o vídeo da pessoa; sem vídeo, usam a arte do K (`Arte.Amostra`). Ao abrir uma aba, todas são desenhadas de uma vez, começando pelas que estão à vista, em cerca de 0,2 segundo.
- Letra nova: basta pôr o `.ttf` em `fontes/extras/` e montar de novo. Ela aparece sozinha na lista do Editor. Guarde a licença ao lado, como `OFL-Nome.txt` ou `Apache-Nome.txt`.

## Compilar e testar

- `build.ps1`: compila tudo. Não baixa nada. `-So editor` ou `-So recorder` compila um só; `-SoMotor` compila o testador do motor.
- `testar.sh`: motor de vídeo e som. A parte 6 é a da voz separada, com uma fala feita por conta; a 7, a da partida inteira.
- `testar-tela.sh`: janela do Editor, com fotos em `teste/ui`. A parte 3 mede se a agulha anda lisa na velocidade do monitor; a 4 é a das transições; a 5 mede a rolagem das listas; a 6 refaz as fotos de `docs/fotos`; a 7 confere o que entrou na 0.9; a 8, as legendas; a 9 usa o reconhecedor de verdade, com o caminho dele em `KLIPA_FALA` e uma pasta de falas em WAV em `KLIPA_VOZ`. A 10 confere importar, projeto novo e painel do projeto; a 11 mede com arquivos de verdade, um caminho por linha no arquivo de `KLIPA_LISTA`; a 12 é a tela dos efeitos sonoros, a 13, a da voz separada, a 14, a das bolinhas de surgir e sumir e das faixas iguais, a 15, a de grudar nos cortes, a 16, a da gota da agulha, das cores e dos tipos de linha do tempo, e a 17, a dos filtros e efeitos. Com `KLIPA_FALA` e `KLIPA_VOZ`, a parte "fala" do motor também roda. A 21 abre cada tela em nove tamanhos de janela e procura botão cortado ou fora de alcance.
- `testar-rec.sh`: Recorder. As partes 1 e 3 só fotografam as telas; a 2 grava a tela por alguns segundos com um jogo de mentira e apaga os clipes no fim.
- `testar-instalador.sh`: instala e remove os dois numa pasta de teste, sem mexer no registro.
- `icone.ps1`: desenha os ícones.

Projetos são arquivos `.klipa`; os antigos `.clipa` também abrem. Na primeira vez, os ajustes de `%LOCALAPPDATA%\Clipa` são copiados para `Klipa`, sem mexer nos originais.

Letras: Archivo e Shrikhand, em `fontes/`, são as da casa e vão nos dois programas. As de `fontes/extras/` são para os textos do vídeo e vão só no Editor. A montagem junta todas as licenças num texto só, que abre em Ajuda > Sobre o Klipa e é instalado como `Licenças.txt`.

## Código em `src/`

- Motor, usado pelos dois: `Seguro`, `Gpu`, `Compositor`, `shaders.hlsl`, `Media`, `Audio`, `Player`, `Export`, `Recorder`, `Assist`, `Music`, `Sons` (e `SonsTela`, só no Editor), `Gif`, `Reverso`, `Trilhas`, `Legendas`.
- Visual, usado pelos dois: `Ui`, `Theme.xaml`, `Marca` (letras, logo e luz), `Vidro` (painéis, título, menu e boas-vindas).
- Editor: `App`, `MainWindow`, `Inicio`, `Library`, `Textos`, `Samples`, `Inspector`, `Timeline`, `Preview`, `Sheets`, `Versoes`, `Importa`, `Fala`, `Ouvido`, `CapTela`.
- Recorder: `Agente` (motor em segundo plano), `Jogos` (o que conta como jogo), `Acervo` (títulos famosos e jogos instalados), `Aviso` (o cartão no canto do jogo), `RecTela`, `RecAjustes`, `Fita`, `Clipes`, `Teclas`.
- `Apoio`, usado pelos dois: o código Pix e o QR, desenhados no próprio computador. Sem uma chave em `Apoio.Chave`, nada disso aparece.

# Privacidade

O Klipa não coleta nada. Seus vídeos, seus sons e o que você fala neles nunca saem do seu computador.

## Quando ele usa a internet

**Para saber se saiu versão nova.** Ao abrir, cada programa pergunta à página do Klipa no GitHub qual é a última versão. A pergunta não leva nada sobre você nem sobre os seus vídeos; como em qualquer visita a um site, o GitHub vê o seu endereço de internet. Se houver versão nova, ele oferece, e só baixa se você clicar em "Atualizar". Para desligar: Configurações > Privacidade, no Editor, e Ajustes > Sobre, no Recorder.

**Para baixar o reconhecedor de fala, no Editor.** Quando você pede legendas automáticas pela primeira vez, o Editor mostra o que precisa baixar, de quem é e quanto pesa. Só se você aceitar, ele baixa esse arquivo (437 MB) da página do Klipa no GitHub, uma vez só. O Klipa não manda nada junto.

Depois disso, as legendas são feitas no seu computador, mesmo sem internet. Para apagar o arquivo: Configurações > Privacidade.

**Para os vídeos do fundo, no Recorder.** Na primeira vez, ele baixa da loja da Steam três trechos curtos da propaganda oficial de jogos (8 MB) e guarda no computador. A Steam vê o seu endereço de internet, como em qualquer visita. Os vídeos são dos donos de cada jogo e não vêm dentro do Klipa. Para não baixar, ou apagar: Ajustes > Aparência.

Fora isso, nenhum dos dois usa a internet. "Dar uma sugestão" e "Página do Klipa" só abrem o seu navegador.

## Quando ele conversa com um jogo

Só se você ligar "Marcar as jogadas sozinho", no Recorder. No CS2, ele põe um arquivo pequeno na pasta de ajustes do jogo (`gamestate_integration_klipa.cfg`, o caminho oficial da Valve), e o jogo passa a contar os seus abates para o Recorder. No League of Legends, ele pergunta ao próprio jogo. No Dota 2 é como no CS2, com o arquivo na pasta dele. No Rocket League, ele liga a opção oficial de estatísticas do jogo (`PacketSendRate`, no `TAStatsAPI.ini` ou no `DefaultStatsAPI.ini`). No VALORANT, ele não fala com o jogo: olha, na imagem que já está gravando, só o pedaço onde aparece o aviso de abate, e não guarda esse pedaço. A conversa acontece dentro do seu computador, e dela só fica a marca na partida. Ao desligar, ou ao remover o Recorder, os arquivos saem e o ajuste do Rocket League volta ao que era.

## O que fica no seu computador

| Onde | O quê |
|---|---|
| `Vídeos\Klipa` | Seus clipes, suas partidas inteiras e os vídeos exportados. Dá para trocar a pasta. |
| `%LOCALAPPDATA%\Klipa` | Ajustes, capas dos clipes, projeto a recuperar, versões anteriores dos projetos, cópias leves e cópias ao contrário dos vídeos, filtros trazidos o registro de erros e a lista de quedas do driver de vídeo (`quedas.txt`). |
| `%LOCALAPPDATA%\Klipa\Fala` | O reconhecedor de fala das legendas, se você baixou. Sai junto quando você remove o Editor. |
| `%LOCALAPPDATA%\Klipa\Atualizar` | O instalador da versão nova, só entre baixar e instalar. |
| `%LOCALAPPDATA%\Klipa\Gravando` | A partida em andamento, enquanto a Live Screen grava. Quando o jogo fecha, ela vira um vídeo na sua pasta e isto some. |

Fora o reconhecedor de fala, remover o programa não apaga essas pastas. Para apagar tudo, apague as duas.

## Bom saber

- O microfone vem desligado no Recorder. Quando você liga, o clipe leva também uma faixa só com a sua voz. Dá para desligar isso em Ajustes > Som.
- O clipe leva o que toca no PC durante o jogo, inclusive uma chamada. Para gravar só o jogo, desligue "Gravar os outros programas" em Ajustes > Som.
- O Recorder vem guardando a partida inteira de cada jogo, em até 20 GB. Quando enche, as partidas mais antigas são apagadas de vez, sem passar pela lixeira. As que você marcou com "Nunca apagar", as renomeadas e as usadas em projetos do Editor ficam. Para mudar ou desligar: Ajustes > Partida inteira.
- O limite dos clipes vem desligado. Com ele, os mais antigos vão para a lixeira do Windows.
- Fechar a janela do Recorder não fecha o programa: ele fica ao lado do relógio. Para fechar, clique nele com o botão direito e em "Fechar de vez".
- A Live Screen só grava com um jogo aberto. "Escurecer se eu sair do jogo" vem ligado; sem ele, o que estiver na sua tela pode entrar no clipe. "Gravar direto" grava a tela ou o programa que você escolher, até você parar.
- Um projeto `.klipa` guarda o caminho dos seus vídeos, que costuma ter o seu nome de usuário. Lembre disso antes de mandar para alguém.
- O registro de erros (`registro.txt`) também pode ter caminhos e nomes de arquivos. Leia antes de colar em uma conversa.

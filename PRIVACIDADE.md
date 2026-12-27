# Privacidade

O Klipa não coleta nada. Seus vídeos, seus sons e o que você fala neles nunca saem do seu computador.

## A única vez que ele usa a internet

Quando você pede legendas automáticas pela primeira vez, o Editor mostra o que precisa baixar, de quem é e quanto pesa. Só se você aceitar, ele baixa esse arquivo (437 MB) da página do Klipa no GitHub, uma vez só. Como em qualquer download, o GitHub vê o seu endereço de internet. O Klipa não manda mais nada junto.

Depois disso, as legendas são feitas no seu computador, mesmo sem internet. Para apagar o arquivo: Configurações > Privacidade. O Recorder nunca usa a internet. "Dar uma sugestão" e "Página do Klipa" só abrem o seu navegador.

## O que fica no seu computador

| Onde | O quê |
|---|---|
| `Vídeos\Klipa` | Seus clipes, suas partidas inteiras e os vídeos exportados. Dá para trocar a pasta. |
| `%LOCALAPPDATA%\Klipa` | Ajustes, projeto a recuperar, versões anteriores dos projetos, cópias leves e cópias ao contrário dos vídeos, filtros trazidos e o registro de erros. |
| `%LOCALAPPDATA%\Klipa\Fala` | O reconhecedor de fala das legendas, se você baixou. Sai junto quando você remove o Editor. |
| `%LOCALAPPDATA%\Klipa\Gravando` | A partida em andamento, enquanto a Live Screen grava. Quando o jogo fecha, ela vira um vídeo na sua pasta e isto some. |

Fora o reconhecedor de fala, remover o programa não apaga essas pastas. Para apagar tudo, apague as duas.

## Bom saber

- O microfone vem desligado no Recorder. Quando você liga, o clipe leva também uma faixa só com a sua voz. Dá para desligar isso em Ajustes > Som.
- O clipe leva o que toca no PC durante o jogo, inclusive uma chamada. Para gravar só o jogo, desligue "Gravar os outros programas" em Ajustes > Som.
- O Recorder vem guardando a partida inteira de cada jogo, em até 20 GB. Quando enche, as partidas mais antigas são apagadas de vez, sem passar pela lixeira. As que você marcou com "Nunca apagar", as renomeadas e as usadas em projetos do Editor ficam. Para mudar ou desligar: Ajustes > Clipes.
- O limite dos clipes vem desligado. Com ele, os mais antigos vão para a lixeira do Windows.
- Fechar a janela do Recorder não fecha o programa: ele fica ao lado do relógio. Para fechar, clique nele com o botão direito e em "Fechar de vez".
- "Gravar só quando um jogo abrir" e "Escurecer se eu sair do jogo" vêm ligados. Sem eles, o que estiver na sua tela pode entrar no clipe.
- Um projeto `.klipa` guarda o caminho dos seus vídeos, que costuma ter o seu nome de usuário. Lembre disso antes de mandar para alguém.
- O registro de erros (`registro.txt`) também pode ter caminhos e nomes de arquivos. Leia antes de colar em uma conversa.

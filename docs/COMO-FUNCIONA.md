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

## Segurança

- `src/Seguro.cs` confere todo projeto antes de abrir: caminhos, cores, letras e números. Caminho de rede só vale se a pessoa já trouxe algo daquele servidor (`Settings.Servers`). Campo novo em `Clip` ou `Project` que aceite caminho, cor ou nome de letra precisa passar por lá. A prova é "projeto de fora", na parte 5 de `testar.sh`.
- `Seguro.Portas` é a primeira linha de cada programa: depois dela, DLL só vem do Windows. Medido com 45 DLLs plantadas ao lado do instalador: nenhuma foi carregada.
- Outro programa se chama sempre pelo caminho completo.

## Textos nas telas

Legenda só quando a pessoa ficaria sem saber algo, e em poucas palavras ("Todas livres", "Sem abrir janela"). Nada de explicar como usar.

## Tela inicial do Editor

É sempre a mesma: logo gigante e três botões no mesmo lugar. Com um projeto aberto, o primeiro botão vira "Voltar ao projeto", e o projeto é o primeiro cartão da fileira, com borda, em "Aberto agora". Ele nunca vira fundo da tela.

## Como o Recorder sabe que é um jogo

Na ordem, e a primeira resposta vale:

1. O que a pessoa marcou em Ajustes > Jogos, ligado ou ignorado.
2. A lista de títulos famosos em `src/Acervo.cs`. Para incluir um, basta `programa=Nome`.
3. O que está instalado por Steam, Epic, GOG, Ubisoft, EA, Riot, Battle.net, Rockstar e Xbox, e o que a Barra de Jogos do Windows já viu.
4. Arquivos de motor de jogo ao lado do programa: Unity, Unreal, Godot, GameMaker, RPG Maker, Source.
5. Programa desconhecido em foco e em tela cheia por 2 segundos. Navegadores, players e películas ficam de fora.

Nada é lido de dentro do jogo. Sem jogo aberto não há captura: o Windows avisa quando a janela da frente muda. Quando o jogo fecha, a gravação para na hora e a fita fica disponível por 2 minutos.

## Formato e tamanho

O Recorder grava em HEVC com taxa variável quando a placa codifica e o Windows abre esse formato; senão, em H.264. Em Ajustes > Qualidade, "Formato que abre em tudo" força o H.264. O som da fita temporária é comprimido sem perda (`Aperto`, em `src/Recorder.cs`), e o do clipe sai em AAC de 192 kb/s.

Medido com um clipe de CS2: o HEVC ocupou cerca de 20% menos em ação e 80% menos em cena parada. Cinco minutos em 720p, 60 quadros, passaram de 269 MB de fita para cerca de 180 MB, e o clipe fica com cerca de 130 MB.

## Arte

`Arte`, em `src/Marca.cs`, desenha o K em silhueta com a luz por trás. Prateada em repouso e acesa quando algo está ligado: fundo do Recorder, Qualidade, Cartão e instalador. Nenhuma tela usa foto do jogo como fundo.

## Efeitos, filtros, transições, textos e músicas

- Regra da casa: nada brega. O que saiu por isso está em `Catalog.OldFilters` e `Catalog.OldEffects`: some da biblioteca, mas projeto antigo que usa continua igual.
- Transições: 143, em `src/transicoes/`, uma por arquivo, vindas do gl-transitions (MIT). `ferramentas/transicoes.js` converte de GLSL para HLSL. Nome, grupo, cor e lado ficam em `Catalog`. A transição mora no clipe que entra (`Clip.Cut`) e não muda o tempo do vídeo.
- Textos prontos: `src/Textos.cs`, separados por uso.
- Músicas gravadas: `musicas/*.m4a`, em domínio público, com a origem em `musicas/DE-ONDE-VIERAM.txt`. `ferramentas/musica.cs` mede, corta e iguala o volume. As outras cinco são tocadas pelo próprio programa em `src/Music.cs`.

- Nomes, grupos e força de entrada ficam em `Catalog`, em `src/Model.cs`. As contas ficam em `src/shaders.hlsl`: os 12 primeiros efeitos em `Main`, os outros em `MainX`, que só roda quando um deles está em uso.
- A montagem já deixa os programas da placa prontos na pasta `placa/` e os embute. Compilar na abertura custava de 1 a 3 segundos.
- Filtros `.cube` de qualquer site entram por "Trazer filtro" ou soltando o arquivo na janela. Uma cópia fica em `%LOCALAPPDATA%\Klipa\Filtros`.
- As amostras usam o vídeo da pessoa; sem vídeo, usam a arte do K (`Arte.Amostra`). Ao abrir uma aba, todas são desenhadas de uma vez, começando pelas que estão à vista, em cerca de 0,2 segundo.
- Letra nova: basta pôr o `.ttf` em `fontes/extras/` e montar de novo. Ela aparece sozinha na lista do Editor. Guarde a licença ao lado, como `OFL-Nome.txt` ou `Apache-Nome.txt`.

## Compilar e testar

- `build.ps1`: compila tudo. Não baixa nada. `-So editor` ou `-So recorder` compila um só; `-SoMotor` compila o testador do motor.
- `testar.sh`: motor de vídeo e som.
- `testar-tela.sh`: janela do Editor, com fotos em `teste/ui`. A parte 3 mede se a agulha anda lisa na velocidade do monitor; a 4 é a das transições; a 5 mede a rolagem das listas; a 6 refaz as fotos de `docs/fotos`.
- `testar-rec.sh`: Recorder. As partes 1 e 3 só fotografam as telas; a 2 grava a tela por alguns segundos com um jogo de mentira e apaga os clipes no fim.
- `testar-instalador.sh`: instala e remove os dois numa pasta de teste, sem mexer no registro.
- `icone.ps1`: desenha os ícones.

Projetos são arquivos `.klipa`; os antigos `.clipa` também abrem. Na primeira vez, os ajustes de `%LOCALAPPDATA%\Clipa` são copiados para `Klipa`, sem mexer nos originais.

Letras: Archivo e Shrikhand, em `fontes/`, são as da casa e vão nos dois programas. As de `fontes/extras/` são para os textos do vídeo e vão só no Editor. A montagem junta todas as licenças num texto só, que abre em Ajuda > Sobre o Klipa e é instalado como `Licenças.txt`.

## Código em `src/`

- Motor, usado pelos dois: `Seguro`, `Gpu`, `Compositor`, `shaders.hlsl`, `Media`, `Audio`, `Player`, `Export`, `Recorder`, `Assist`, `Music`.
- Visual, usado pelos dois: `Ui`, `Theme.xaml`, `Marca` (letras, logo e imagem de fundo), `Rastro` (a luz do logo).
- Editor: `App`, `MainWindow`, `Inicio`, `Library`, `Textos`, `Samples`, `Inspector`, `Timeline`, `Preview`, `Sheets`.
- Recorder: `Agente` (motor em segundo plano), `Jogos` (o que conta como jogo), `Acervo` (títulos famosos e jogos instalados), `Aviso` (o cartão no canto do jogo), `RecTela`, `RecAjustes`, `Fita`, `Clipes`, `Teclas`.

Próximo passo: legendas automáticas.

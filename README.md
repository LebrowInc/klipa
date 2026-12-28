# Klipa

![Tela inicial do Klipa Editor](docs/fotos/inicio.png)

Um editor de vídeo e um gravador de jogos para Windows. De graça, sem conta e sem marca d'água. Seus vídeos nunca saem do seu computador.

## Baixar

### [Baixar o Klipa Editor](../../releases/latest/download/Instalar-Klipa-Editor.exe)

Corta, monta e exporta seus vídeos.

### [Baixar o Klipa Recorder](../../releases/latest/download/Instalar-Klipa-Recorder.exe)

Salva os últimos minutos do jogo com um botão, e guarda a partida inteira.

São independentes: baixe um ou os dois. Quando sai versão nova, uma setinha aparece ao lado do minimizar; se você quiser, o programa se atualiza sozinho. Com os dois instalados, os clipes do Recorder aparecem no Editor.

Windows 10 (1903 ou mais novo) ou 11, 64 bits. Não pede senha de administrador.

**O Windows vai mostrar um aviso azul.** O Klipa ainda não tem assinatura digital, que é paga. Clique em "Mais informações" e em "Executar assim mesmo". Para ter certeza de que o arquivo é o daqui, compare a soma dele com o `SHA256.txt` da [página da versão](../../releases/latest):

```powershell
Get-FileHash .\Instalar-Klipa-Editor.exe
```

## Klipa Editor

![Editando um vídeo com texto, filtro e música](docs/fotos/editor.png)

- Vídeo, foto, música, voz e texto na mesma linha do tempo
- Legendas automáticas em português e mais 24 línguas, feitas no seu computador, com 12 estilos e arquivos SRT
- 178 filtros, 158 efeitos e 179 transições, separados por grupo
- 73 textos prontos, 31 animações e músicas livres
- Vertical, quadrado ou do tamanho que você quiser, até 8K
- Câmera lenta lisa, vídeo ao contrário, quadro congelado, chroma key e estabilização
- 243 efeitos sonoros por tipo, com busca, todos livres
- Separa a voz do barulho e deixa com som de estúdio, no seu computador
- Vincula o áudio ao vídeo: cortou um, cortou o outro. E agrupa os clipes que andam juntos
- Corta os silêncios sozinho e baixa a música quando alguém fala
- Desfoca, pixela, destaca ou amplia uma parte da imagem
- Setas, balões e formas
- Exporta o vídeo inteiro ou só um trecho
- Quadros-chave
- Exporta enquanto você continua editando
- Guarda uma cópia do projeto a cada minuto
- Exporta em MP4, AV1, GIF, MP3, M4A e WAV, usando a placa de vídeo
- Três jeitos de usar: Rápido, Completo e Pro

![Transições](docs/fotos/transicoes.png)

## Klipa Recorder

![Tela inicial do Klipa Recorder](docs/fotos/recorder.png)

- Guarda de 30 segundos a 1 hora e salva quando você aperta Alt+F10
- Guarda a partida inteira: se você não salvou nenhum clipe, ela está lá depois
- Fechou a janela, ele continua no cantinho, ao lado do relógio, com os últimos clipes
- Marca um momento com Alt+F8, para achar a jogada depois sem procurar
- Em alguns jogos, marca as suas jogadas sozinho, se você ligar
- Fecha uma partida e começa outra sem sair do jogo, com Alt+F7
- Grava direto a tela inteira ou só um programa, com ou sem som. Alt+F9 grava na hora o que está na sua frente
- Só grava com um jogo aberto, e para sozinho quando ele fecha. Lançadores não contam
- Se o driver da placa de vídeo cair, volta sozinho e salva o que já tinha gravado
- Esconde a sua tela se você sair do jogo
- Guarda o jogo, os outros programas e a sua voz em faixas separadas, ou grava só o jogo
- Reduz o ruído do microfone enquanto grava
- Grava em HEVC, com arquivos menores
- Limite de espaço para os clipes e para as partidas

## Achou um problema ou teve uma ideia?

[Conte aqui](../../issues/new/choose). As ideias que já chegaram estão [nesta lista](../../issues?q=is%3Aopen+label%3Aideia+sort%3Areactions-%2B1-desc): deixe um 👍 nas que você também quer. Se for uma falha de segurança, veja [SECURITY.md](SECURITY.md).

## Apoiar

![Apoie com Pix: aponte a câmera do app do seu banco para o código](docs/fotos/apoiar.png)

<details>
<summary>Copiar o código Pix</summary>

```
00020126580014br.gov.bcb.pix0136cb8fb6a1-55b0-4120-8636-da849bc397ad5204000053039865802BR5909LEBROWINC6006BRASIL62070503***6304CDBB
```

</details>

## Privacidade

Nada sai do seu computador. O que fica guardado, e onde, está em [PRIVACIDADE.md](PRIVACIDADE.md).

## Montar a partir do código

Não precisa baixar nada, só ter o Windows:

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

Os programas e os instaladores saem em `dist`. Como tudo funciona por dentro: [docs/COMO-FUNCIONA.md](docs/COMO-FUNCIONA.md).

## Licença

[GPL-3.0](LICENSE). Use, mude e distribua à vontade. Quem distribuir uma versão modificada precisa abrir o código dela também. O programa vem sem garantia.

## Créditos

Criado por [LebrowInc](https://github.com/LebrowInc).

Músicas de HoliznaCC0 e SubspaceAudio, em domínio público. Transições do [gl-transitions](https://gl-transitions.com), licença MIT. Filtros de rolo a partir do [GlassMeter Film Looks](https://github.com/TrondW/glassmeter-film-looks), de Glass Works (glass-works.ai), licença [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/), e os do grupo Brasil a partir do [Instagram.css](https://github.com/picturepan2/instagram.css), de Yan Zhu, licença MIT. O que mudou neles está em `src/filtros-licenca.txt`. Letras sob OFL e Apache 2.0. Efeitos sonoros do acervo [FSD50K](https://zenodo.org/records/4060432), em domínio público. A voz é separada pela [DeepFilterNet3](https://github.com/Rikorose/DeepFilterNet), de Hendrik Schröter, licença MIT. As legendas automáticas usam o [Parakeet TDT 0.6B v3](https://huggingface.co/nvidia/parakeet-tdt-0.6b-v3), da NVIDIA, licença [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/deed.pt-br), comprimido para o Klipa a partir da [conversão para ONNX](https://huggingface.co/istupakov/parakeet-tdt-0.6b-v3-onnx) de istupakov. A NVIDIA não participa do Klipa. A licença de cada coisa está ao lado dela, em `musicas`, `src/transicoes` e `fontes`.

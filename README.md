# Klipa

![Tela inicial do Klipa Editor](docs/fotos/inicio.png)

Um editor de vídeo e um gravador de jogos para Windows. De graça, sem conta e sem marca d'água. Seus vídeos nunca saem do seu computador.

## Baixar

### [Baixar o Klipa Editor](../../releases/latest/download/Instalar-Klipa-Editor.exe)

Corta, monta e exporta seus vídeos.

### [Baixar o Klipa Recorder](../../releases/latest/download/Instalar-Klipa-Recorder.exe)

Salva os últimos minutos do jogo com um botão.

São independentes: baixe um ou os dois. Com os dois instalados, os clipes do Recorder aparecem no Editor.

Windows 10 (1903 ou mais novo) ou 11, 64 bits. Não pede senha de administrador.

**O Windows vai mostrar um aviso azul.** O Klipa ainda não tem assinatura digital, que é paga. Clique em "Mais informações" e em "Executar assim mesmo". Para ter certeza de que o arquivo é o daqui, compare a soma dele com o `SHA256.txt` da [página da versão](../../releases/latest):

```powershell
Get-FileHash .\Instalar-Klipa-Editor.exe
```

## Klipa Editor

![Editando um vídeo com texto, filtro e música](docs/fotos/editor.png)

- Vídeo, foto, música, voz e texto na mesma linha do tempo
- Legendas automáticas em português e mais 24 línguas, feitas no seu computador, com 12 estilos e arquivos SRT
- 143 transições, além de efeitos, filtros, textos prontos e músicas livres
- Vertical, quadrado ou do tamanho que você quiser, até 8K
- Câmera lenta lisa, vídeo ao contrário, quadro congelado, chroma key e estabilização
- 243 efeitos sonoros por tipo, com busca, todos livres
- Separa a voz do barulho e deixa com som de estúdio, no seu computador
- Quadros-chave
- Exporta enquanto você continua editando
- Guarda uma cópia do projeto a cada minuto
- Exporta em MP4, AV1, GIF, MP3, M4A e WAV, usando a placa de vídeo
- Três jeitos de usar: Rápido, Completo e Pro

![Transições](docs/fotos/transicoes.png)

## Klipa Recorder

![Tela inicial do Klipa Recorder](docs/fotos/recorder.png)

- Guarda de 30 segundos a 1 hora e salva quando você aperta Alt+F10
- Só grava com um jogo aberto, e para sozinho quando ele fecha
- Esconde a sua tela se você sair do jogo
- Guarda o som do jogo e a sua voz em faixas separadas
- Grava em HEVC, com arquivos menores
- Limite de espaço, se você quiser

## Achou um problema ou teve uma ideia?

[Conte aqui](../../issues/new/choose). Se for uma falha de segurança, veja [SECURITY.md](SECURITY.md).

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

Músicas de HoliznaCC0 e SubspaceAudio, em domínio público. Transições do [gl-transitions](https://gl-transitions.com), licença MIT. Letras sob OFL e Apache 2.0. As legendas automáticas usam o [Parakeet TDT 0.6B v3](https://huggingface.co/nvidia/parakeet-tdt-0.6b-v3), da NVIDIA, licença [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/deed.pt-br), comprimido para o Klipa a partir da [conversão para ONNX](https://huggingface.co/istupakov/parakeet-tdt-0.6b-v3-onnx) de istupakov. A NVIDIA não participa do Klipa. A licença de cada coisa está ao lado dela, em `musicas`, `src/transicoes` e `fontes`.

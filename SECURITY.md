# Segurança

## Achou uma falha?

Não abra uma conversa pública. Na aba **Security** deste repositório, use **Report a vulnerability**: só quem cuida do Klipa lê.

Diga a versão, o que acontece e como repetir. Correções saem sempre na versão mais nova.

## O que o Klipa faz para proteger você

- **Não usa a internet.** Não tem conta, anúncio, estatística nem atualização automática.
- **Não pede administrador.** Instala só na sua conta, em `%LOCALAPPDATA%\Programs\Klipa`.
- **Desconfia de projeto dos outros.** Todo `.klipa` passa por `src/Seguro.cs` antes de abrir. Endereço de internet ou de rede desconhecida é recusado, porque só de procurar o arquivo o Windows mostraria a sua conta ao servidor.
- **Só carrega DLL do Windows.** Um arquivo malicioso na pasta de downloads não entra junto com o instalador.
- **Não entra nos jogos.** O Recorder captura a tela pelo Windows, sem ler memória nem injetar nada.
- **Conversa interna fechada.** A janela e o motor do Recorder só se falam dentro da sua conta do Windows.

## O que ele não resolve

- Os programas não têm assinatura digital. Baixe só da página de versões deste repositório e confira a soma SHA-256.
- Vídeos, fotos e sons são abertos pelos leitores do próprio Windows. Mantenha o Windows atualizado.

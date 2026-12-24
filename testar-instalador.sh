#!/bin/bash
# Instala numa pasta de teste, sem tocar no registro nem no menu Iniciar. Cada instalador só pode mexer no próprio programa.
P="${PASTA:-dist}"; D="$PWD/teste/instalado"; rm -rf "$D"; W=$(cygpath -w "$D"); E="./$P/Instalar-Klipa-Editor.exe"; R="./$P/Instalar-Klipa-Recorder.exe"; ok() { [ "$1" = "$2" ] && echo "OK    $3" || echo "FALHA $3: [$1]"; }; ls_() { ls "$D" 2>/dev/null | tr '\n' ','; }
some() { for i in $(seq 40); do [ -e "$D/$1" ] || return 0; sleep .2; done; }; quantos() { powershell -NoProfile -Command "@(Get-Process 'Klipa Recorder' -ErrorAction SilentlyContinue | Where-Object Path -like '*teste*instalado*').Count"; }
SOE="Klipa Editor.exe,Licenças.txt,Remover Klipa Editor.exe,"; SOR="Klipa Recorder.exe,Licenças.txt,Remover Klipa Recorder.exe,"; DOIS="Klipa Editor.exe,Klipa Recorder.exe,Licenças.txt,Remover Klipa Editor.exe,Remover Klipa Recorder.exe,"
"$E" --quieto --pasta "$W"; ok "$(ls_)" "$SOE" "o do Editor põe só o Editor"
"$R" --quieto --pasta "$W"; ok "$(ls_)" "$DOIS" "o do Recorder entra ao lado, sem mexer no Editor"
cmp -s "$D/Klipa Editor.exe" "$P/Klipa Editor.exe" && cmp -s "$D/Klipa Recorder.exe" "$P/Klipa Recorder.exe" && echo "OK    arquivos idênticos" || echo "FALHA arquivos diferentes"
n=$(stat -c %s "$D/Remover Klipa Editor.exe"); [ $n -lt 3000000 ] && echo "OK    o que remove ocupa $((n/1000)) KB" || echo "FALHA o que remove ocupa $n"
# com a janela do Recorder aberta (minimizada, com dados de teste), atualizar o Recorder fecha ela e segue; atualizar o Editor nem encosta
X=$(cygpath -w "$PWD/teste/instalado-dados"); cmd //c start "" //min "$W\\Klipa Recorder.exe" --dados "$X"; sleep 4; n=$(quantos); "$E" --quieto --pasta "$W"; m=$(quantos); [ "$n" -ge 1 ] && [ "$n" = "$m" ] && echo "OK    atualizar o Editor não fecha o Recorder" || echo "FALHA atualizar o Editor: antes $n, depois $m"
"$R" --quieto --pasta "$W" --dados "$X"; r=$?; m=$(quantos); [ "$r$m" = 00 ] && echo "OK    atualizar com o Recorder aberto" || echo "FALHA atualizar com o Recorder aberto: saída $r, depois $m"; rm -rf teste/instalado-dados
# cada um se remove de dentro da pasta, até o próprio arquivo, e o outro fica
"$D/Remover Klipa Editor.exe" --remover --quieto --pasta "$W"; some "Remover Klipa Editor.exe"; ok "$(ls_)" "$SOR" "remover o Editor deixa o Recorder"
"$D/Remover Klipa Recorder.exe" --quieto --pasta "$W"; some "Remover Klipa Recorder.exe"; sleep .5; ok "$(ls_)" "" "remover o último limpa a pasta"; [ -d "$D" ] && echo "FALHA a pasta vazia ficou"
# quem tinha a versão 0.7, de um instalador só, passa para o jeito novo sem perder nada
mkdir -p "$D"; cp "$P/Klipa Recorder.exe" "$D/"; echo antigo > "$D/Remover Klipa.exe"; "$E" --quieto --pasta "$W"; ok "$(ls_)" "$DOIS" "vindo da versão antiga"; rm -rf "$D"

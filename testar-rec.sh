#!/bin/bash
# Klipa Recorder em três partes simultâneas: 1 e 3 fotografam cada estado; 2 usa o motor de verdade com um jogo de mentira. Fotos em teste/rec/<parte>. "bash testar-rec.sh 1 3" não captura a tela. A 4 só refaz a foto de docs/fotos.
P=${PASTA:-dist}; S="${*:-1 2 3}"; rm -rf teste/rec; CSC="$WINDIR/Microsoft.NET/Framework64/v4.0.30319/csc.exe"
for n in $S; do mkdir -p teste/rec/$n/clipes/{VALORANT,Minecraft,"Rocket League"}; i=0; for j in VALORANT Minecraft "Rocket League" VALORANT Minecraft; do i=$((i+1)); f="teste/rec/$n/clipes/$j/Clipe $i.mp4"; cp teste/base.mp4 "$f"; touch -d "$((i*17)) hours ago" "$f"; done; done
[[ "$S" == *2* ]] && "$CSC" -nologo -target:winexe "-out:$(cygpath -w teste/rec/2/cs2.exe)" "$(cygpath -w teste/jogo.cs)" > /dev/null && cp teste/rec/2/cs2.exe teste/rec/2/coisa-nova.exe
[[ "$S" == *1* ]] && timeout 110 "./$P/Klipa Recorder.exe" --teste-rec "$(cygpath -w "$PWD/teste/rec/1")" &
[[ "$S" == *3* ]] && timeout 170 "./$P/Klipa Recorder.exe" --teste-rec "$(cygpath -w "$PWD/teste/rec/3")" 3 &
[[ "$S" == *4* ]] && { rm -rf teste/rec/4/clipes/*; i=0; for j in "Ilha Norte" "Pista 9" Arena "Ilha Norte" Arena "Pista 9" "Ilha Norte"; do i=$((i+1)); mkdir -p "teste/rec/4/clipes/$j"; f="teste/rec/4/clipes/$j/Clipe $i.mp4"; cp teste/base.mp4 "$f"; touch -d "$((i*13)) hours ago" "$f"; done; timeout 60 "./$P/Klipa Recorder.exe" --teste-rec "$(cygpath -w "$PWD/teste/rec/4")" 4 && cp teste/rec/4/{recorder,apoiar}.png docs/fotos/; }
[[ "$S" == *2* ]] && timeout 330 "./$P/Klipa Recorder.exe" --teste-rec "$(cygpath -w "$PWD/teste/rec/2")" usar & wait
for n in $S; do cut -c1-600 teste/rec/$n/rec.txt; [ -f teste/rec/$n/dados/registro.txt ] && cut -c1-400 teste/rec/$n/dados/registro.txt; rm -rf teste/rec/$n/f? teste/rec/$n/dados/Gravando; done
rm -rf "teste/rec/2/clipes" # são gravações da tela de verdade

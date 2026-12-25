#!/bin/bash
# Roda a bateria em partes simultâneas. A exportação 8K fica separada da gravação para uma não distorcer a outra.
# Uso: bash testar.sh [1 2 3 4 5]
D="$(cygpath -w "$PWD")\\teste"; P=("" "precisão de quadro,efeitos e filtros,caixinhas e animações,estabilização,GIF e linhas" "músicas,edição,som,transições,efeitos sonoros,limite de espaço" "exportação,transições no arquivo,legendas no arquivo,proxy,câmera lenta" "gravação de tela,faixas de som" "quadros-chave,som sem perda,projeto de fora,ao contrário,legendas,baixar,fala")
go() { rm -rf "teste/$1"; mkdir -p "teste/$1"; timeout 75 ./${PASTA:-dist}/motor-teste.exe "$D\\$1" "${P[$1]}"; }
S="${*:-1 2 3 4 5}"
for i in $S; do [ $i != 3 ] && go $i & done; wait
[[ "$S" == *3* ]] && go 3
for i in $S; do cat teste/$i/resultado.txt; [ -f teste/$i/registro.txt ] && cut -c1-400 teste/$i/registro.txt | head -12; done | grep -vE "ms\]$|^H264:|vídeo lido"
rm -rf teste/4/clipes* teste/4/buffer*

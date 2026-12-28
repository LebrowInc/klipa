#!/bin/bash
# Roda a bateria em partes simultâneas. A exportação 8K fica separada da gravação para uma não distorcer a outra.
# 7 é a partida inteira. 6 é a voz separada e roda sozinha, porque mede velocidade.
# Uso: bash testar.sh [1 2 4 5 7 3 6]
D="$(cygpath -w "$PWD")\\teste"; P=("" "formas e áreas,microfone limpo,precisão de quadro,efeitos e filtros,caixinhas e animações,estabilização,GIF e linhas" "músicas,edição,som,transições,efeitos sonoros,limite de espaço" "exportação,transições no arquivo,legendas no arquivo,proxy,câmera lenta" "gravação de tela,faixas de som,som de um programa" "quadros-chave,som sem perda,projeto de fora,ao contrário,legendas,baixar,atualizar,jogadas,jogadas em outros jogos,jogadas pela imagem,fala,vídeo em pé,cores de 10 bits" "voz,fala e pausas" "partida inteira,jogo; programas e voz,apoio")
go() { rm -rf "teste/$1"; mkdir -p "teste/$1"; timeout 150 ./${PASTA:-dist}/motor-teste.exe "$D\\$1" "${P[$1]}"; }
S="${*:-1 2 4 5 7 3 6}"
for i in $S; do [[ $i == [36] ]] || go $i & done; wait
for i in $S; do [[ $i == [36] ]] && go $i; done
for i in $S; do cat teste/$i/resultado.txt; [ -f teste/$i/registro.txt ] && cut -c1-400 teste/$i/registro.txt | head -12; done | grep -vE "ms\]$|^H264:|vídeo lido"
rm -rf teste/[47]/clipes* teste/[47]/buffer* teste/[47]/partidas* teste/[47]/dados-partidas

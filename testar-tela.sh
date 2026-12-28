#!/bin/bash
# Usa a janela de verdade, fora da área visível. As fotos ficam em teste/ui/<parte>.
# 1, 2 e 4 (transições) rodam juntas. 3, 5 e 18 rodam sozinhas, porque medem: a linha do tempo, a lista de efeitos e o gasto da luz da tela inicial. 6 tira as fotos de docs/fotos. 7 confere o que entrou na 0.9, 8 as legendas e 9 as legendas com o reconhecedor de verdade (caminho dele em KLIPA_FALA e pasta de vozes em KLIPA_VOZ). 10 confere importar, projeto novo e painel do projeto; 11 mede com os arquivos listados em KLIPA_LISTA. 12 é a tela dos efeitos sonoros 13 a da voz separada e 14 a das bolinhas de surgir e sumir e das faixas iguais, 19 a de vincular e agrupar, 20 a de trecho, silêncios, áreas e formas, 15 a de grudar nos cortes e 16 a da gota, das cores e dos tipos de linha do tempo e 17 a dos filtros e efeitos.
# Uso: bash testar-tela.sh [1 2 4 7 8 9 10 11 12 13 14 15 16 17 3 5 6 18]
[ -f teste/base.mp4 ] || { echo "rode antes: bash testar.sh 1"; exit 1; }
S="${*:-1 2 4 7 8 9 10 12 13 14 15 16 17 19 20 21 3 5 18}"; V=$(cygpath -w "$PWD/teste/base.mp4")
go() { rm -rf "teste/ui/$1"; mkdir -p "teste/ui/$1"; timeout 100 "./${PASTA:-dist}/Klipa Editor.exe" --teste-tela "$(cygpath -w "$PWD/teste/ui/$1")" "$V" $1; }
for i in $S; do [[ $i =~ ^(3|5|18)$ ]] || go $i & done; wait
for i in $S; do [[ $i =~ ^(3|5|18)$ ]] && go $i; done
for i in $S; do cut -c1-700 teste/ui/$i/tela.txt; rm -rf teste/ui/$i/saida teste/ui/$i/dados/Gravando; [ -f teste/ui/$i/dados/registro.txt ] && cut -c1-300 teste/ui/$i/dados/registro.txt | grep -E "^20"; done
[[ "$S" == *6* ]] && mkdir -p docs/fotos && cp teste/ui/6/{inicio,editor,transicoes}.png docs/fotos/
exit 0

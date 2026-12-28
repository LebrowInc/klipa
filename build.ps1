# Compila o Klipa com o compilador que já vem no Windows. Não baixa nada.
# Saem os dois programas, um instalador para cada um e a soma SHA-256 dos instaladores.
param([switch]$SoMotor,[string]$Pasta="dist",[ValidateSet('tudo','editor','recorder')][string]$So='tudo')
$ErrorActionPreference = 'Stop'
$raiz = $PSScriptRoot; $fw = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"; $out = Join-Path $raiz $Pasta; New-Item -ItemType Directory -Force $out | Out-Null
$refs = 'System.dll','System.Core.dll','System.Xaml.dll','System.Web.Extensions.dll','System.Drawing.dll','System.Windows.Forms.dll','WPF\WindowsBase.dll','WPF\PresentationCore.dll','WPF\PresentationFramework.dll' | ForEach-Object { "/r:$fw\$_" }
$motor = 'Vinculo','Falado','Formas','Seguro','Interop','Gpu','Model','Receitas','Gif','Media','Compositor','Audio','Estudio','Player','Export','Assist','Reverso','Trilhas','Olho','Janela','Recorder','Partidas','Music','Sons','Legendas'
# O reconhecedor de fala usa o executor de redes do próprio Windows. A descrição dele também já vem no Windows.
$fala = @('Windows.AI','Windows.Foundation','Windows.Storage','Windows.Media','Windows.Graphics' | ForEach-Object { "/r:$env:WINDIR\System32\WinMetadata\$_.winmd" }) + @('System.Runtime','System.Collections','System.Runtime.WindowsRuntime','System.Runtime.InteropServices.WindowsRuntime' | ForEach-Object { "/r:$fw\$_.dll" })
$listas = @{
  motor    = $motor + 'Fala','Ouvido','Voz','SelfTest','Settings','EngineMain','Clipes','Marca','Ui','Apoio','Novo','Jogadas'
  recorder = $motor + 'Queda','Escolha','Settings','Lugar','Teclas','Jogos','Acervo','Herois','Cenas','Aviso','Agente','Ui','Marca','Vidro','Apoio','Fita','Clipes','Novo','NovoCartao','Jogadas','RecTela','Cantinho','RecAjustes','RecTest'
  editor   = @(Get-ChildItem "$raiz\src\*.cs" | ForEach-Object BaseName | Where-Object { $_ -notin 'EngineMain','Queda','Escolha','Jogos','Acervo','Herois','Cenas','Aviso','Agente','Jogadas','Fita','RecTela','Cantinho','RecAjustes','RecTest','SelfTest' })
}
# As letras vão dentro de cada programa, no formato que o Windows usa para achar recursos (<programa>.g.resources).
# As de fontes\extras são para os textos do vídeo, então só o Editor carrega.
function Letras($programa, [switch]$Extras) {
  $f = "$out\$programa.g.resources"; $w = New-Object Resources.ResourceWriter $f; $abertos = foreach ($t in @(Get-ChildItem "$raiz\fontes\*.ttf") + @(if ($Extras) { Get-ChildItem "$raiz\fontes\extras\*.ttf" })) { $s = [IO.File]::OpenRead($t.FullName); $w.AddResource(("fontes/" + $t.Name.ToLowerInvariant()), $s); $s }; $w.Generate(); $w.Close(); $abertos | ForEach-Object Close; "/resource:$f,$programa.g.resources"
}
# Os programas da placa de vídeo saem daqui prontos. Compilar na abertura custava 1 a 3 segundos; só refaz o que mudou em shaders.hlsl, efeitos.hlsl, passagens.hlsl e transicoes.
function Placa {
  $pasta = "$raiz\placa"; $sha = [Security.Cryptography.SHA256]::Create(); New-Item -ItemType Directory -Force $pasta | Out-Null; $fila = @()
  $desenho = [IO.File]::ReadAllText("$raiz\src\shaders.hlsl"); foreach ($e in 'VS','Copy','Mosaico','Blur','Main','MainX','Menor','Mover','Alisar','Meio','Mistura','Dez') { $fila += ,@($e, $e, $(if ($e -eq 'VS') { 'vs_4_0' } else { 'ps_4_0' }), $desenho) }
  $base = [IO.File]::ReadAllText("$raiz\src\transicoes\_base.hlsl"); foreach ($t in Get-ChildItem "$raiz\src\transicoes\*.hlsl") { if ($t.BaseName -ne '_base') { $fila += ,@("T_$($t.BaseName)", 'T', 'ps_4_0', ($base + [IO.File]::ReadAllText($t.FullName))) } }
  $nossas = [regex]::Split([IO.File]::ReadAllText("$raiz\src\passagens.hlsl"), '(?m)^(?=//# )'); foreach ($t in $nossas) { if ($t -match '^//# (\w+)') { $fila += ,@("T_$($Matches[1])", 'T', 'ps_4_0', ($base + $nossas[0] + $t.Substring($t.IndexOf("`n")))) } }
  $efeitos = [regex]::Split([IO.File]::ReadAllText("$raiz\src\efeitos.hlsl"), '(?m)^(?=//[#=] )'); foreach ($e in $efeitos) { if ($e -match '^//# (\w+) ') { $fila += ,@("E_$($Matches[1])", 'Main', 'ps_4_0', ($efeitos[0] + $e.Substring($e.IndexOf("`n")))) } }
  [IO.File]::WriteAllLines("$pasta\efeitos.txt", [string[]]($efeitos | Select-Object -Skip 1 | ForEach-Object { ($_ -split "`n")[0].Trim() }))
  foreach ($f in $fila) {
    $texto = [Text.Encoding]::UTF8.GetBytes($f[3]); $marca = [BitConverter]::ToString($sha.ComputeHash($texto)); $bin = "$pasta\$($f[0]).bin"; $sinal = "$pasta\$($f[0]).marca"; if ((Test-Path $bin) -and (Test-Path $sinal) -and [IO.File]::ReadAllText($sinal) -eq $marca) { continue }
    if (-not ('Placa.D3D' -as [type])) { Add-Type -Namespace Placa -Name D3D -MemberDefinition '[DllImport("d3dcompiler_47.dll")] public static extern int D3DCompile(byte[] s, IntPtr n, string nome, IntPtr d, IntPtr i, string entrada, string alvo, uint a, uint b, out IntPtr codigo, out IntPtr erro); [DllImport("d3dcompiler_47.dll", CharSet = CharSet.Unicode)] public static extern int D3DWriteBlobToFile(IntPtr blob, string f, bool sobre);' }
    $c = [IntPtr]::Zero; $x = [IntPtr]::Zero; $r = [Placa.D3D]::D3DCompile($texto, [IntPtr]$texto.Length, 'shaders', [IntPtr]::Zero, [IntPtr]::Zero, $f[1], $f[2], 32768, 0, [ref]$c, [ref]$x)
    if ($r -lt 0) { if ($x -ne [IntPtr]::Zero) { [Placa.D3D]::D3DWriteBlobToFile($x, "$pasta\erro.txt", $true) | Out-Null; Get-Content "$pasta\erro.txt" | Out-Host }; throw "$($f[0]) não compilou." }; [Placa.D3D]::D3DWriteBlobToFile($c, $bin, $true) | Out-Null; [IO.File]::WriteAllText($sinal, $marca)
  }
  $fila | ForEach-Object { "/resource:$pasta\$($_[0]).bin,$($_[0]).bin" }
}
$placa = Placa
function Compila($nome,$lista,$extra) {
  $a = @('/nologo','/unsafe','/optimize+','/highentropyva+','/platform:x64','/codepage:65001','/nowarn:0649,0414,0169','/target:winexe',"/out:$out\$nome","/resource:$raiz\src\shaders.hlsl,shaders.hlsl") + $(if ($nome -like '*Recorder*') { $placa -notmatch ',[TE]_' } else { $placa }) + $extra + $refs + ($lista | ForEach-Object { "$raiz\src\$_.cs" })
  $rsp = "$out\$nome.rsp"; [IO.File]::WriteAllLines($rsp, [string[]]($a | Where-Object { $_ -ne '/noconfig' } | ForEach-Object { '"' + $_ + '"' })) # numa linha de comando não caberia tudo
  & "$fw\csc.exe" "@$rsp"; $deu = $LASTEXITCODE; Remove-Item $rsp; if ($deu -ne 0) { throw "$nome não compilou." }; Write-Output "Pronto: $nome"
}
# Tudo o que veio de fora, com a licença de cada coisa. Vai dentro do Editor (Ajuda > Sobre) e na pasta de quem instala.
function Licencas {
  $r = '=' * 78; $t = New-Object Text.StringBuilder; $ler = { param($f) [IO.File]::ReadAllText($f).Replace("`r`n", "`n").Trim() }; $fim = { param($s) [void]$t.Append($s.Replace("`n", "`r`n") + "`r`n`r`n") }
  & $fim "KLIPA`n`nCopyright (C) 2026 LebrowInc`nPrograma livre, sob a GNU General Public License, versão 3. Vem sem garantia. O texto completo está no fim.`nCódigo: https://github.com/LebrowInc/klipa"
  & $fim "$r`nO QUE O KLIPA USA DE OUTRAS PESSOAS`n$r`n`nTudo aqui é livre para usar em qualquer vídeo, inclusive para ganhar dinheiro."
  & $fim "$r`nMÚSICAS, em domínio público (CC0 1.0)`n$r`n`n$(& $ler "$raiz\musicas\DE-ONDE-VIERAM.txt")"
  & $fim "$r`nEFEITOS SONOROS, em domínio público (CC0 1.0), pelo acervo FSD50K (CC BY 4.0)`n$r`n`n$(& $ler "$raiz\sons\DE-ONDE-VIERAM.txt")"
  & $fim "$r`nTRANSIÇÕES: gl-transitions, https://gl-transitions.com`n$r`n`n$(& $ler "$raiz\src\transicoes\LICENCA.txt")"
  & $fim "$r`nFILTROS PRONTOS`n$r`n`n$(& $ler "$raiz\src\filtros-licenca.txt")"
  & $fim "$r`nREDE QUE SEPARA A VOZ: DeepFilterNet3`n$r`n`n$(& $ler "$raiz\voz\DE-ONDE-VEIO.txt")"
  & $fim "$r`nRECONHECEDOR DE FALA: Parakeet TDT 0.6B v3, da NVIDIA`n$r`n`nNão vem com o Klipa: só é baixado se a pessoa aceitar, para as legendas automáticas.`nLicença: Creative Commons Atribuição 4.0 Internacional, https://creativecommons.org/licenses/by/4.0/`nOriginal: https://huggingface.co/nvidia/parakeet-tdt-0.6b-v3`nConversão para ONNX usada como partida: https://huggingface.co/istupakov/parakeet-tdt-0.6b-v3-onnx`nO que o Klipa mudou: os números da rede foram arredondados para 5 bits e postos em outro formato de arquivo. O treino é o mesmo.`nA NVIDIA não participa do Klipa nem o recomenda."
  $ofl = @(Get-ChildItem "$raiz\fontes\OFL-*.txt") + @(Get-ChildItem "$raiz\fontes\extras\OFL-*.txt"); $corpo = ''; $nomes = foreach ($f in $ofl) { $x = & $ler $f.FullName; $k = $x.IndexOf('This Font Software is licensed'); $corpo = $x.Substring($k); $f.BaseName.Substring(4) + ': ' + (($x.Substring(0, $k).Trim() -split "`n" | ForEach-Object Trim) -join ' ') }
  & $fim "$r`nLETRAS, sob a SIL Open Font License 1.1`n$r`n`n$($nomes -join "`n")`n`n$corpo"
  $apa = @(Get-ChildItem "$raiz\fontes\extras\Apache-*.txt"); & $fim "$r`nLETRAS, sob a Apache License 2.0`n$r`n`n$(($apa | ForEach-Object { $_.BaseName.Substring(7) }) -join ', ')`n`n$(& $ler $apa[0].FullName)"
  & $fim "$r`nLICENÇA DO KLIPA`n$r`n`n$(& $ler "$raiz\LICENSE")"
  $f = "$out\licencas.txt"; [IO.File]::WriteAllText($f, $t.ToString(), (New-Object Text.UTF8Encoding $true)); "/resource:$f,licencas.txt"
}
function Cara($ico) { "/win32manifest:$raiz\src\app.manifest","/win32icon:$raiz\src\$ico","/resource:$raiz\src\Theme.xaml,Theme.xaml","/resource:$raiz\src\$ico,klipa.ico" }
$musicas = Get-ChildItem "$raiz\musicas\*.m4a" | ForEach-Object { "/resource:$($_.FullName),musica/$($_.Name)" }
$sons = @(Get-ChildItem "$raiz\sons\*.m4a") + @(Get-Item "$raiz\sons\efeitos.txt") | ForEach-Object { "/resource:$($_.FullName),som/$($_.Name)" }
$voz = "/resource:$raiz\voz\voz.bin,voz.bin"
$visual = "/resource:$raiz\src\filtros.txt,filtros.txt","/resource:$raiz\placa\efeitos.txt,efeitos.txt"
if ($SoMotor) { Compila 'motor-teste.exe' $listas.motor ($musicas + $sons + $fala + $voz + $visual); return }
if ($So -ne 'recorder') { Compila 'Klipa Editor.exe' $listas.editor ((Cara 'klipa.ico') + (Letras 'Klipa Editor' -Extras) + $musicas + $sons + $fala + $voz + $visual + (Licencas)) }
if ($So -ne 'editor') { Compila 'Klipa Recorder.exe' $listas.recorder ((Cara 'recorder.ico') + (Letras 'Klipa Recorder')) }
if ($So -eq 'tudo') {
  # Os três saem do mesmo código. Quem remove vai sem programa dentro, para ficar pequeno, e é guardado com o nome do programa que ele remove.
  function Instalador($nome, $qual, $ico, $leva) {
    $letras = Letras ($nome -replace '\.exe$'); & "$fw\csc.exe" /nologo /optimize+ /highentropyva+ /platform:x64 /codepage:65001 /target:winexe "/define:$qual" "/out:$out\$nome" "/win32manifest:$raiz\src\app.manifest" "/win32icon:$raiz\src\$ico" "/resource:$raiz\src\$ico,klipa.ico" $leva $letras @refs "$raiz\instalador\Setup.cs" "$raiz\src\Marca.cs"; if ($LASTEXITCODE -ne 0) { throw "$nome não compilou." }
  }
  Instalador 'Remover-Klipa.exe' 'REMOVER' 'klipa.ico' @(); $somas = foreach ($p in @('Editor','klipa.ico'), @('Recorder','recorder.ico')) {
    $nome = "Instalar-Klipa-$($p[0]).exe"; Instalador $nome $p[0].ToUpper() $p[1] @("/resource:$out\Klipa $($p[0]).exe,Klipa $($p[0]).exe", "/resource:$out\Remover-Klipa.exe,remover", "/resource:$out\licencas.txt,licencas.txt"); (Get-FileHash "$out\$nome").Hash.ToLower() + "  $nome"; Write-Host "Pronto: $nome"
  }
  [IO.File]::WriteAllText("$out\SHA256.txt", ($somas -join "`n") + "`n"); Remove-Item "$out\Remover-Klipa.exe"
}
Remove-Item "$out\*.g.resources", "$out\licencas.txt" -ErrorAction SilentlyContinue

# Gera src\klipa.ico e src\recorder.ico: o K da marca. Cada tamanho é desenhado à parte; quanto menor, maior a letra e mais simples o desenho.
# -Folha <png> grava só uma folha de comparação.
param([string]$Folha)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationCore,PresentationFramework,WindowsBase,System.Xaml,UIAutomationTypes,UIAutomationProvider
$fw="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"; $dll=Join-Path $env:TEMP ("klipa-marca-"+$PID+".dll")
& "$fw\csc.exe" /nologo /target:library /codepage:65001 "/out:$dll" "/r:$fw\System.Xaml.dll" "/r:$fw\WPF\WindowsBase.dll" "/r:$fw\WPF\PresentationCore.dll" "/r:$fw\WPF\PresentationFramework.dll" "$PSScriptRoot\src\Rastro.cs" "$PSScriptRoot\src\Marca.cs"; if($LASTEXITCODE){ throw 'A marca não compilou.' }
[Reflection.Assembly]::Load([IO.File]::ReadAllBytes($dll)) | Out-Null; Remove-Item $dll
[Klipa.Letra]::Raiz = ([Uri]"$PSScriptRoot\").AbsoluteUri
function Png($b,$s){ $e=New-Object Windows.Media.Imaging.PngBitmapEncoder; $e.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($b)); $e.Save($s) }
if($Folha){
  $v=New-Object Windows.Media.DrawingVisual; $d=$v.RenderOpen(); $y=0
  foreach($f in '#F3F4F6','#202124'){ foreach($r in $false,$true){ $d.DrawRectangle((New-Object Windows.Media.SolidColorBrush ([Windows.Media.ColorConverter]::ConvertFromString($f))),$null,(New-Object Windows.Rect 0,$y,860,190)); $x=30
    foreach($n in 160,64,48,32,24,20,16){ $d.DrawImage([Klipa.Logo]::Icone($n,$r),(New-Object Windows.Rect $x,($y+95-[int]($n/2)),$n,$n)); $x+=$n+30 }; $d.DrawImage([Klipa.Logo]::Cena(240,135),(New-Object Windows.Rect ($x-10),($y+28),240,135)); $y+=190 } }
  $d.Close(); $r=New-Object Windows.Media.Imaging.RenderTargetBitmap 860,760,96,96,([Windows.Media.PixelFormats]::Pbgra32); $r.Render($v); $s=[IO.File]::Create($Folha); Png $r $s; $s.Close(); return }
foreach ($par in @('klipa.ico',$false),@('recorder.ico',$true)) {
$pngs = foreach ($n in 16,20,24,32,40,48,64,256) { $ms=New-Object IO.MemoryStream; Png ([Klipa.Logo]::Icone($n,$par[1])) $ms; ,@($n,$ms.ToArray()) }
$o = New-Object IO.MemoryStream; $w = New-Object IO.BinaryWriter $o; $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$pngs.Count); $off = 6+16*$pngs.Count
foreach ($x in $pngs) { $s=[byte]($x[0] -band 255); $w.Write($s); $w.Write($s); $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$x[1].Length); $w.Write([uint32]$off); $off += $x[1].Length }
foreach ($x in $pngs) { $w.Write([byte[]]$x[1]) }
[IO.File]::WriteAllBytes("$PSScriptRoot\src\$($par[0])",$o.ToArray()) }

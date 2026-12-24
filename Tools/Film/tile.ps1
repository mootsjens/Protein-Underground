# tile.ps1 out.jpg a.png b.png ...: puts pictures side by side, two per row.
param([string]$Out, [Parameter(ValueFromRemainingArguments)][string[]]$In)
Add-Type -AssemblyName System.Drawing
$w=960; $h=540; $rows=[math]::Ceiling($In.Count/2)
$b=New-Object Drawing.Bitmap ($w*2),($h*$rows); $g=[Drawing.Graphics]::FromImage($b)
for($i=0;$i -lt $In.Count;$i++){ $p=[Drawing.Image]::FromFile((Resolve-Path $In[$i])); $g.DrawImage($p,($i%2)*$w,[math]::Floor($i/2)*$h,$w,$h); $p.Dispose() }
$b.Save((Join-Path (Get-Location) $Out),[Drawing.Imaging.ImageFormat]::Jpeg)

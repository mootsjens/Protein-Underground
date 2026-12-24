# Sheet.ps1 clip.mp4 [-Times 0.5,1,...] [-Cols 4]: contact sheet JPG, stream facts and a loudness line per clip. Uses Windows' own media tools.
param([string]$Clip, [double[]]$Times, [int]$Cols = 4, [int]$Count = 16, [int]$W = 640, [string]$Out)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Runtime.WindowsRuntime, System.Drawing
$null = [Windows.Storage.StorageFile,Windows.Storage,ContentType=WindowsRuntime]
$null = [Windows.Media.Editing.MediaComposition,Windows.Media,ContentType=WindowsRuntime]
$null = [Windows.Media.Editing.MediaClip,Windows.Media,ContentType=WindowsRuntime]
$null = [Windows.Media.MediaProperties.MediaEncodingProfile,Windows.Media,ContentType=WindowsRuntime]
$null = [Windows.Media.Transcoding.MediaTranscoder,Windows.Media,ContentType=WindowsRuntime]
$null = [Windows.Graphics.Imaging.BitmapDecoder,Windows.Graphics,ContentType=WindowsRuntime]
$m = [System.WindowsRuntimeSystemExtensions].GetMethods()
$op = ($m | ? { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' })[0]
$prog = ($m | ? { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncActionWithProgress`1' })[0]
function Await($o, $t) { $k = $op.MakeGenericMethod($t).Invoke($null, @($o)); $null = $k.Wait(30000); $k.Result }
$path = (Resolve-Path $Clip).Path
$file = Await ([Windows.Storage.StorageFile]::GetFileFromPathAsync($path)) ([Windows.Storage.StorageFile])
$p = Await ([Windows.Media.MediaProperties.MediaEncodingProfile]::CreateFromFileAsync($file)) ([Windows.Media.MediaProperties.MediaEncodingProfile])
$media = Await ([Windows.Media.Editing.MediaClip]::CreateFromFileAsync($file)) ([Windows.Media.Editing.MediaClip])
$len = $media.OriginalDuration.TotalSeconds
$fps = $p.Video.FrameRate.Numerator / $p.Video.FrameRate.Denominator
'{0}: {1:F2}s {2} {3}x{4} {5:F1}fps {6} {7}Hz {8}ch {9:F1}MB' -f (Split-Path $path -Leaf), $len, $p.Video.Subtype, $p.Video.Width, $p.Video.Height, $fps, $p.Audio.Subtype, $p.Audio.SampleRate, $p.Audio.ChannelCount, ((Get-Item $path).Length/1MB)
# sound
$tmp = Join-Path $env:TEMP ('film_' + [IO.Path]::GetFileNameWithoutExtension($path) + '.wav'); [IO.File]::WriteAllBytes($tmp, @())
$wav = Await ([Windows.Storage.StorageFile]::GetFileFromPathAsync($tmp)) ([Windows.Storage.StorageFile])
$wp = [Windows.Media.MediaProperties.MediaEncodingProfile]::CreateWav([Windows.Media.MediaProperties.AudioEncodingQuality]::High)
$t = Await ((New-Object Windows.Media.Transcoding.MediaTranscoder).PrepareFileTranscodeAsync($file, $wav, $wp)) ([Windows.Media.Transcoding.PrepareTranscodeResult])
if ($t.CanTranscode) {
  $null = $prog.MakeGenericMethod([double]).Invoke($null, @($t.TranscodeAsync())).Wait(30000)
  Add-Type -TypeDefinition 'public static class Loud { public static string Line(string f){ var b=System.IO.File.ReadAllBytes(f); int i=12, ch=2, sr=48000; for(;;){ var id=System.Text.Encoding.ASCII.GetString(b,i,4); if(id=="data") break; if(id=="fmt "){ ch=System.BitConverter.ToInt16(b,i+10); sr=System.BitConverter.ToInt32(b,i+12);} i+=8+System.BitConverter.ToInt32(b,i+4); } i+=8; int step=sr*ch*2/5; var s=new System.Text.StringBuilder("loudness dB per 0.2s:"); for(;i+step<=b.Length;i+=step){ double e=0; for(int k=0;k<step;k+=2){ double v=System.BitConverter.ToInt16(b,i+k)/32768.0; e+=v*v;} s.Append(" "+(10*System.Math.Log10(e/(step/2)+1e-10)).ToString("F0")); } return s.ToString(); } }'
  [Loud]::Line($tmp)
} else { "NO SOUND: $($t.FailureReason)" }
# pictures
if (-not $Times) { $Times = 0..($Count-1) | % { $len * ($_ + .5) / $Count } }
$comp = New-Object Windows.Media.Editing.MediaComposition; $null = [System.Collections.Generic.ICollection[Windows.Media.Editing.MediaClip]].GetMethod("Add").Invoke($comp.Clips, @($media))
$H = [int]($W * 9 / 16); $rows = [math]::Ceiling($Times.Count / $Cols)
$sheet = New-Object Drawing.Bitmap ($W*$Cols), ($H*$rows); $g = [Drawing.Graphics]::FromImage($sheet); $font = [Drawing.Font]::new('Arial', [single]18)
$as = [System.IO.WindowsRuntimeStreamExtensions]
for ($i = 0; $i -lt $Times.Count; $i++) {
  $s = Await ($comp.GetThumbnailAsync([TimeSpan]::FromSeconds([math]::Min($Times[$i], $len-.04)), $W, $H, [Windows.Media.Editing.VideoFramePrecision]::NearestFrame)) ([Windows.Graphics.Imaging.ImageStream])
  $img = [Drawing.Image]::FromStream([System.IO.WindowsRuntimeStreamExtensions]::AsStreamForRead($s))
  $x = ($i % $Cols)*$W; $y = [math]::Floor($i/$Cols)*$H
  $g.DrawImage($img, $x, $y, $W, $H); $g.FillRectangle([Drawing.Brushes]::Black, $x+$W/2-40, $y, 80, 28); $g.DrawString(('{0:F2}' -f $Times[$i]), $font, [Drawing.Brushes]::Yellow, $x+$W/2-34, $y); $img.Dispose()
}
if (-not $Out) { $Out = [IO.Path]::ChangeExtension($path, 'jpg') }
$sheet.Save($Out, [Drawing.Imaging.ImageFormat]::Jpeg); Remove-Item $tmp

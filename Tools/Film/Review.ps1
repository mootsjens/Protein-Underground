# Review.ps1 clip.mp4 [-OutDir Art/Source/Gameplay/review]: small copy for review, 960x540, 30 fps, 2 Mbit/s, with sound. No ffmpeg needed.
param([string]$Clip, [string]$OutDir = "$PSScriptRoot\..\..\Art\Source\Gameplay\review")
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Runtime.WindowsRuntime
$null = [Windows.Storage.StorageFile,Windows.Storage,ContentType=WindowsRuntime]
$null = [Windows.Media.MediaProperties.MediaEncodingProfile,Windows.Media,ContentType=WindowsRuntime]
$null = [Windows.Media.Transcoding.MediaTranscoder,Windows.Media,ContentType=WindowsRuntime]
$m = [System.WindowsRuntimeSystemExtensions].GetMethods()
$op = ($m | ? { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' })[0]
$prog = ($m | ? { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncActionWithProgress`1' })[0]
function Await($o, $t) { $k = $op.MakeGenericMethod($t).Invoke($null, @($o)); $null = $k.Wait(30000); $k.Result }
$null = New-Item -ItemType Directory -Force $OutDir
$in = (Resolve-Path $Clip).Path
$out = Join-Path (Resolve-Path $OutDir).Path (Split-Path $in -Leaf)
[IO.File]::WriteAllBytes($out, @())
$a = Await ([Windows.Storage.StorageFile]::GetFileFromPathAsync($in)) ([Windows.Storage.StorageFile])
$b = Await ([Windows.Storage.StorageFile]::GetFileFromPathAsync($out)) ([Windows.Storage.StorageFile])
$p = [Windows.Media.MediaProperties.MediaEncodingProfile]::CreateMp4([Windows.Media.MediaProperties.VideoEncodingQuality]::HD720p)
$p.Video.Width = 960; $p.Video.Height = 540; $p.Video.Bitrate = 2000000
$p.Video.FrameRate.Numerator = 30; $p.Video.FrameRate.Denominator = 1
$t = Await ((New-Object Windows.Media.Transcoding.MediaTranscoder).PrepareFileTranscodeAsync($a, $b, $p)) ([Windows.Media.Transcoding.PrepareTranscodeResult])
if (-not $t.CanTranscode) { throw "Cannot transcode: $($t.FailureReason)" }
if (-not $prog.MakeGenericMethod([double]).Invoke($null, @($t.TranscodeAsync())).Wait(100000)) { throw 'Transcode timed out' }
$q = Await ([Windows.Media.MediaProperties.MediaEncodingProfile]::CreateFromFileAsync($b)) ([Windows.Media.MediaProperties.MediaEncodingProfile])
'{0}: {1}x{2} {3:F1}fps {4} {5}Hz {6:F2}MB' -f (Split-Path $out -Leaf), $q.Video.Width, $q.Video.Height, ($q.Video.FrameRate.Numerator/$q.Video.FrameRate.Denominator), $q.Audio.Subtype, $q.Audio.SampleRate, ((Get-Item $out).Length/1MB)

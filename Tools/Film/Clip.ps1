# Clip.ps1 clip.mp4 [-Name v2_01] [-OutDir Art/Source/Gameplay/clips]: editing copy, 1920x1080, constant 30 fps, H.264 10 Mbit/s, AAC 192k. No ffmpeg needed.
param([string]$Clip, [string]$OutDir = "$PSScriptRoot\..\..\Art\Source\Gameplay\clips", [string]$Name)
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
$out = Join-Path (Resolve-Path $OutDir).Path $(if ($Name) { "$Name.mp4" } else { Split-Path $in -Leaf })
[IO.File]::WriteAllBytes($out, @())
$a = Await ([Windows.Storage.StorageFile]::GetFileFromPathAsync($in)) ([Windows.Storage.StorageFile])
$b = Await ([Windows.Storage.StorageFile]::GetFileFromPathAsync($out)) ([Windows.Storage.StorageFile])
$p = [Windows.Media.MediaProperties.MediaEncodingProfile]::CreateMp4([Windows.Media.MediaProperties.VideoEncodingQuality]::HD1080p)
$p.Video.Width = 1920; $p.Video.Height = 1080; $p.Video.Bitrate = 10000000
$p.Video.FrameRate.Numerator = 30; $p.Video.FrameRate.Denominator = 1
$p.Audio.Bitrate = 192000; $p.Audio.SampleRate = 48000; $p.Audio.ChannelCount = 2
$t = Await ((New-Object Windows.Media.Transcoding.MediaTranscoder).PrepareFileTranscodeAsync($a, $b, $p)) ([Windows.Media.Transcoding.PrepareTranscodeResult])
if (-not $t.CanTranscode) { throw "Cannot transcode: $($t.FailureReason)" }
if (-not $prog.MakeGenericMethod([double]).Invoke($null, @($t.TranscodeAsync())).Wait(100000)) { throw 'Transcode timed out' }
$q = Await ([Windows.Media.MediaProperties.MediaEncodingProfile]::CreateFromFileAsync($b)) ([Windows.Media.MediaProperties.MediaEncodingProfile])
'{0}: {1}x{2} {3:F1}fps {4} {5}Hz {6:F2}MB' -f (Split-Path $out -Leaf), $q.Video.Width, $q.Video.Height, ($q.Video.FrameRate.Numerator/$q.Video.FrameRate.Denominator), $q.Audio.Subtype, $q.Audio.SampleRate, ((Get-Item $out).Length/1MB)

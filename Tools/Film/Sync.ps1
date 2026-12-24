# Sync.ps1 name name=clip ...: how far the sound of clips/<name>.mp4 is from Recordings/<name>.mp4, by cross-correlation.
param([Parameter(ValueFromRemainingArguments)][string[]]$Names)
Add-Type -AssemblyName System.Runtime.WindowsRuntime
$null=[Windows.Storage.StorageFile,Windows.Storage,ContentType=WindowsRuntime];$null=[Windows.Media.MediaProperties.MediaEncodingProfile,Windows.Media,ContentType=WindowsRuntime];$null=[Windows.Media.Transcoding.MediaTranscoder,Windows.Media,ContentType=WindowsRuntime]
$m=[System.WindowsRuntimeSystemExtensions].GetMethods()|?{$_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1}
$op=($m|?{$_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1'})[0];$prog=($m|?{$_.GetParameters()[0].ParameterType.Name -eq 'IAsyncActionWithProgress`1'})[0]
function Await($o,$t){$k=$op.MakeGenericMethod($t).Invoke($null,@($o));$null=$k.Wait(30000);$k.Result}
function Wav($f,$n){$tmp=Join-Path $env:TEMP $n;[IO.File]::WriteAllBytes($tmp,@());$a=Await ([Windows.Storage.StorageFile]::GetFileFromPathAsync((Resolve-Path $f).Path)) ([Windows.Storage.StorageFile]);$b=Await ([Windows.Storage.StorageFile]::GetFileFromPathAsync($tmp)) ([Windows.Storage.StorageFile])
$p=[Windows.Media.MediaProperties.MediaEncodingProfile]::CreateWav('High');$p.Audio.SampleRate=48000;$t=Await ((New-Object Windows.Media.Transcoding.MediaTranscoder).PrepareFileTranscodeAsync($a,$b,$p)) ([Windows.Media.Transcoding.PrepareTranscodeResult]);$null=$prog.MakeGenericMethod([double]).Invoke($null,@($t.TranscodeAsync())).Wait(30000);$tmp}
Add-Type -TypeDefinition @'
public static class Corr{ static float[] L(string f){var b=System.IO.File.ReadAllBytes(f);int i=12,ch=2;while(System.Text.Encoding.ASCII.GetString(b,i,4)!="data"){if(System.Text.Encoding.ASCII.GetString(b,i,4)=="fmt ")ch=b[i+10];i+=8+System.BitConverter.ToInt32(b,i+4);}i+=8;var r=new float[(b.Length-i)/2/ch];for(int k=0;k<r.Length;k++)r[k]=System.BitConverter.ToInt16(b,i+k*2*ch);return r;}
public static string Lag(string f,string g){var a=L(f);var b=L(g);int m=4800,n=System.Math.Min(a.Length,b.Length)-2*m;double best=-1;int at=0;for(int s=-m;s<=m;s+=4){double x=0,y=0,z=0;for(int k=m;k<m+n;k+=7){double p=a[k],q=b[k+s];x+=p*q;y+=p*p;z+=q*q;}x/=System.Math.Sqrt(y*z)+1;if(x>best){best=x;at=s;}}return (at/48.0).ToString("F2")+" ms, match "+best.ToString("F3");}}
'@
foreach($n in $Names){$r,$c=$n.Split("="); if(-not $c){$c=$r}; "$c sound offset: "+[Corr]::Lag((Wav "Recordings/$r.mp4" "a_$c.wav"),(Wav "Art/Source/Gameplay/clips/$c.mp4" "b_$c.wav"))}

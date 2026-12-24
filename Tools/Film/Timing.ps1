# Timing.ps1 a.mp4 b.mp4 ...: per file, each track's length, start offset (edit list) and frame durations, read straight from the MP4 boxes.
param([Parameter(ValueFromRemainingArguments)][string[]]$Files)
Add-Type -TypeDefinition @'
using System; using System.IO; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Boxes {
  static uint U(byte[] b,long i){ return (uint)(b[i]<<24|b[i+1]<<16|b[i+2]<<8|b[i+3]); }
  static StringBuilder o; static uint ts; static string kind, edit;
  public static string Read(string f){ o=new StringBuilder(Path.GetFileName(f)+":"); var b=File.ReadAllBytes(f); Walk(b,0,b.Length); return o.ToString(); }
  static void Walk(byte[] b,long i,long end){
    while(i+8<=end){ long n=U(b,i), h=8; var t=Encoding.ASCII.GetString(b,(int)i+4,4);
      if(n==1){ n=((long)U(b,i+8)<<32)+U(b,i+12); h=16; } if(n==0) n=end-i; if(n<8) return; long p=i+h;
      if(t=="trak"){ kind=""; edit="none"; }
      if("moov trak mdia minf stbl edts".Split(' ').Contains(t)) Walk(b,p,i+n);
      if(t=="mdhd") ts=b[p]==1?U(b,p+20):U(b,p+12);
      if(t=="hdlr") kind=Encoding.ASCII.GetString(b,(int)p+8,4);
      if(t=="elst"){ edit=""; for(uint k=0;k<U(b,p+4);k++){ long q=p+8+k*12; edit+=(int)U(b,q+4)+" "; } }
      if(t=="stts"){ double len=0; long frames=0; var d=new SortedDictionary<uint,long>(); for(uint k=0;k<U(b,p+4);k++){ uint c=U(b,p+8+k*8), s=U(b,p+12+k*8); frames+=c; len+=(double)c*s; long v; d.TryGetValue(s,out v); d[s]=v+c; }
        o.Append(" | "+kind+" "+(len/ts).ToString("F3")+"s n="+frames+" edit="+edit.Trim()+" step/"+ts+"="+string.Join(",",d.Take(4).Select(x=>x.Key+"x"+x.Value))); }
      i+=n; } } }
'@
foreach ($f in $Files) { [Boxes]::Read((Resolve-Path $f).Path) }

"""Cuts the gameplay video from the filmed clips: python3 edit.py <clips folder> <out.mp4>. Needs ffmpeg, numpy and node with playwright.
Music and extra effects reuse the synths in ../Intro/mix.py; everything else you hear is the game."""
import json, os, subprocess, sys, wave, numpy as np
HERE=os.path.dirname(os.path.abspath(__file__)); SRC,OUT=sys.argv[1:3]; TMP='/tmp/gameplay-edit'; os.makedirs(TMP,exist_ok=True); FPS=30
# id, clip (or card), in, out, gain in dB, extra video filter
EDL=[
 ('flip','v2_01',0,2.47,0,''),('fall','v2_01c',2.4,4.1,0,''),('search','v2_01',3.4,5.5,0,''),
 ('title','#title',0,2.4,0,''),
 ('gary','shot02_take3',2.0,5.2,11,''),
 ('sale','v2_03a',.4,6.6,2,''),('flex','v2_03b',4.2,6.6,2,''),
 ('vegan','v2_04',.4,4.6,2,''),
 ('cop1','v2_05',2.9,5.2,2,''),('cop2','v2_05',6.3,8.0,0,''),('cop3','v2_05',8.65,10.9,0,''),
 ('run','v2_06e',0,2.4,0,''),('dodge','v2_06f',.9,2.6,0,''),('flop','v2_06g',1.87,4.1,0,''),
 ('eggs','v2_06a',.3,3.4,0,''),('bin','shot06b_take3',2.4,6.7,0,''),('duck','v2_06c',.7,4.4,0,''),('yoga','v2_06d',.3,3.3,4,''),
 ('raid','v2_07',.2,5.0,0,'eq=gamma=1.12'),
 ('heist','v2_08',.4,5.8,9,'eq=gamma=1.3:saturation=1.1'),
 ('m0','v2_09_m0',.45,1.65,0,''),('m50','v2_09_m50',.45,1.55,0,''),('m100','v2_09_m100',.45,1.55,0,''),('m150','v2_09_m150',.45,2.05,0,''),
 ('flip2','v2_10',0,5.0,0,''),('down','v2_10c',4.6,6.6,0,''),
 ('poster','v2_11',1.8,5.2,6,''),('end','#end',0,3.8,0,'')]
SOUND={'flop':('v2_06f',2.6)}  # picture from the side, sound from the player's own view of the same moment
T={}; t=0
for a,b,i,o,*_ in EDL: n=round((o-i)*FPS); T[a]=(t,t+n/FPS); t+=n/FPS
TOTAL=t; s=lambda k,d=0:T[k][0]+d
# text, start, end, who
CAPS=[('"Slowly. No sudden gains."',s('search',.1),T['search'][1],'law'),
 ('They banned protein. So now we deal eggs.',s('sale',.15),s('sale',3.7),'ron'),
 ('"I\'d forgotten that smell."',s('sale',4.3),T['sale'][1],'town'),('"Tell nobody. Tell everybody."',s('flex'),T['flex'][1]-.1,'town'),
 ('"EXPLAIN THIS TO A CHICKPEA!"',s('vegan',1.55),T['vegan'][1],'town'),
 ('"I am a normal citizen. I would like to do a crime with you."',s('cop1',.1),T['cop1'][1],'town'),('"GOTCHA! Undercover!"',s('cop2',.3),T['cop2'][1],'law'),
 ('Rule one. Never run in a straight line.',s('run',.1),s('run',2.9),'ron'),
 ('"Compost doesn\'t sneeze, citizen."',s('bin',2.7),T['bin'][1],'law'),
 ('Do not eat the evidence. This means you, Gary.',s('heist',.5),s('heist',3.6),'law'),
 ('Rule two. Eat your own product.',s('m0',.25),s('m0',3.0),'ron')]
VOICE=[('ron-1-eggs',s('sale',.2)),('ron-2-rule-one',s('run',.15)),('ron-3-rule-two',s('m0',.3))]
# ---------------------------------------------------------------- sound
os.chdir(HERE+'/../Intro'); exec(open('mix.py').read().split('# 1 town')[0]); os.chdir(os.getcwd())
os.chdir(HERE); N=int(TOTAL*SR)+1; mus,fx,vo=(np.zeros(N) for _ in range(3)); game=np.zeros((N,2)); f5=int(.012*SR)
def load(path,ch,ss=0,d=None):
    c=['ffmpeg','-v','error','-ss',str(ss),'-i',path]+(['-t',str(d)] if d else [])+['-ac',str(ch),'-ar',str(SR),'-f','f32le','-']
    return np.frombuffer(subprocess.run(c,capture_output=True,check=True).stdout,'<f4').reshape(-1,ch).astype(float)
for a,b,i,o,g,_ in EDL:
    if b[0]=='#': continue
    c,ss=SOUND.get(a,(b,i)); x=load(f'{SRC}/{c}.mp4',2,ss,o-i)*10**(g/20); r=np.linspace(0,1,f5)[:,None]; x[:f5]*=r; x[-f5:]*=r[::-1]; j=int(T[a][0]*SR); x=x[:N-j]; game[j:j+len(x)]+=x
def chase(a,z):
    beat=.158; bas=[45,45,57,45,43,45,57,52]; mel=[69,72,76,75,76,72,69,None,69,72,77,76,77,74,71,None]; t=a;i=0
    while t<z-.05:
        k=[0,0,-2,-2,3,3,2,2][(i//16)%8]; add(mus,tone(bas[i%8]+k,.17,'tuba',9),t,.2)
        if i%4==0: add(mus,sweep(120,48,.16,16),t,.4)
        if i%4==2: add(mus,noise(.09,40),t,.13)
        add(mus,noise(.03,90),t,.04); m=mel[(i//2)%16] if i%2==0 else None
        if m: add(mus,tone(m+k,.24,'pluck',7),t,.15); add(mus,tone(m+k,.2,'brass',7),t,.045)
        i+=1;t+=beat
q=s('title'); thud(q+.02,1.3); add(fx,tone(36,2,'brass',1.6),q+.02,.2); add(fx,tone(43,2,'brass',1.6),q+.02,.14)
sneak(q+.9,s('vegan',1.35)); add(fx,sweep(700,160,.3,6),s('vegan',1.35),.13)             # the music trips over
sneak(s('vegan',2.9),s('cop2',.2)); chase(s('run'),s('dodge',1.45)); chase(s('flop',1.0),s('bin',.1)); chase(s('duck'),s('duck',.8)); chase(s('yoga',2.6),T['yoga'][1])
sneak(s('raid',.5),s('raid',2.9)); sneak(s('heist'),T['heist'][1])
for n,k in enumerate(('m0','m50','m100','m150')): thud(s(k),.5+.2*n); [add(mus,tone(p+n*2,.9,'brass',2.4),s(k),.1+.02*n) for p in (48,55,60,64)]
march(s('down',.35),T['end'][1]-1.0,1.25); q=T['end'][1]-1.0; [add(mus,tone(p,1,'brass',2.6),q,.12) for p in (36,48,55,60,64,72)]; thud(q,1); thud(s('end'),.8)
for name,q in VOICE: add(vo,load(f'voice/{name}.wav',1)[:,0],q,.8)
def follow(x,w=.25): k=int(w*SR); c=np.cumsum(np.concatenate([np.zeros(k),x**2,np.zeros(k)])); return np.sqrt(np.maximum(0,c[2*k:]-c[:-2*k])/(2*k))[:len(x)]
duck=1/(1+6*follow(vo)+3*follow(game.mean(1))); mix=game*(1/(1+4*follow(vo)))[:,None]+(mus*.75*duck+fx*.8+vo)[:,None]
mix=np.tanh(mix*1.25)*.89
w=wave.open(TMP+'/mix.wav','wb'); w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes((mix*32767).astype('<i2').tobytes()); w.close()
# ---------------------------------------------------------------- picture
json.dump([dict(cap=c[0],who=c[3]) for c in CAPS],open(TMP+'/caps.json','w')); subprocess.run(['node',HERE+'/cards.js',TMP],check=True)
inp,fl=[],[]
for k,(a,b,i,o,g,vf) in enumerate(EDL):
    n=round((o-i)*FPS)
    if b[0]=='#': inp+=['-loop','1','-framerate',str(FPS),'-t',f'{n/FPS+.2:.3f}','-i',f'{TMP}/{b[1:]}.png']
    else: inp+=['-ss',str(i),'-t',f'{o-i+.2:.3f}','-i',f'{SRC}/{b}.mp4']
    fl.append(f"[{k}:v]fps={FPS},scale=1920:1080:flags=lanczos,setsar=1,{vf+',' if vf else ''}tpad=stop_mode=clone:stop_duration=1,trim=end_frame={n},setpts=PTS-STARTPTS,format=yuv420p[s{k}]")
fl.append(''.join(f'[s{k}]' for k in range(len(EDL)))+f'concat=n={len(EDL)}:v=1:a=0[v0]'); K=len(EDL)
for j,(c,a,z,_) in enumerate(CAPS):
    inp+=['-i',f'{TMP}/cap{j}.png']; fl.append(f"[v{j}][{K+j}:v]overlay=enable='between(t,{a:.3f},{z-.02:.3f})'[v{j+1}]")
inp+=['-i',TMP+'/mix.wav']; q=T['end'][1]
fl.append(f"[v{len(CAPS)}]fade=t=out:st={q-.4:.2f}:d=0.4,format=yuv420p[out]")
subprocess.run(['ffmpeg','-v','error','-y',*inp,'-filter_complex',';'.join(fl),'-map','[out]','-map',f'{K+len(CAPS)}:a','-t',f'{TOTAL:.3f}','-c:v','libx264','-preset','medium','-crf','19','-c:a','aac','-b:a','192k','-movflags','+faststart',OUT],check=True)
print('%.2f s'%TOTAL,{k:round(v[0],2) for k,v in T.items()})

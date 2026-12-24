"""The intro's soundtrack: music, effects and voices, all synthesised here. Writes intro.wav, 44.1 kHz stereo-ready mono."""
import json, wave, numpy as np
SR=44100; TL={s['id']:s for s in json.load(open('timeline.json'))}; rng=np.random.default_rng(3)
N=int(max(s['start']+s['dur'] for s in TL.values())*SR); mus,fx,vo=(np.zeros(N) for _ in range(3))
def env(n,a,d): t=np.arange(n)/SR; return np.minimum(1,t/a)*np.exp(-t*d)
hz=lambda m:440*2**((m-69)/12)
def tone(m,d,kind='bell',dec=3.):
    n=int(d*SR); t=np.arange(n)/SR; f=hz(m); w=2*np.pi*f*t
    if kind=='bell': x=np.sin(w)+.4*np.sin(3.01*w)*np.exp(-t*9)+.2*np.sin(2*w)
    elif kind=='brass': x=sum(np.sin(k*w+.12*np.sin(2*np.pi*5*t))/k**1.15 for k in range(1,9))*.6
    elif kind=='tuba': x=np.sin(w)+.5*np.sin(2*w)+.3*np.sin(3*w)
    elif kind=='pad': x=sum(np.sin(w*(1+q)) for q in(-.003,0,.004))*.5+.2*np.sin(2*w)
    elif kind=='pluck': x=np.sin(w)+.5*np.sin(2*w)*np.exp(-t*8)+.25*np.sin(4*w)*np.exp(-t*20)
    elif kind=='guitar': x=np.tanh(3*sum(np.sin(k*w*(1+q))/k for k in range(1,7) for q in(-.002,.002)))*.7
    e=env(n,.35 if kind=='pad' else .012 if kind=='brass' else .004,dec); r=min(n,int(.05*SR)); e[-r:]*=np.linspace(1,0,r); return x*e
def noise(d,dec): n=int(d*SR); return rng.standard_normal(n)*env(n,.001,dec)
def sweep(a,b,d,dec=2,wob=0): n=int(d*SR); t=np.arange(n)/SR; f=a*(b/a)**(t/d)*(1+wob*np.sin(2*np.pi*9*t)); return np.sin(2*np.pi*np.cumsum(f)/SR)*env(n,.004,dec)
def add(b,x,t,g):
    i=int(t*SR)
    if 0<=i<N: x=x[:N-i]; b[i:i+len(x)]+=x*g
def band(x,a,c): F=np.fft.rfft(x); f=np.fft.rfftfreq(len(x),1/SR); return np.fft.irfft(F/np.sqrt(1+(a/np.maximum(f,1))**4)/np.sqrt(1+(f/c)**6),len(x))
def crowd(d,a=300,c=1800): n=int(d*SR); q=np.linspace(0,1,n); return band(rng.standard_normal(n)*(1+.5*np.sin(np.arange(n)/SR*41)),a,c)*np.minimum(1,q*8)*np.minimum(1,(1-q)*2.5)
S=lambda i:TL[i]['start']; L=lambda i,k:TL[i]['lines'][k]; at=lambda i,k,e='s':S(i)+L(i,k)[e]; end=lambda i:S(i)+TL[i]['dur']
thud=lambda t,g=.5:(add(fx,sweep(130,42,.35,9),t,g),add(fx,noise(.12,35),t,g*.35))
pop=lambda t,g=.2:add(fx,sweep(380,900,.09,18),t,g)
ding=lambda t,g=.12:[add(fx,tone(k,1,'bell',4),t+i*.09,g) for i,k in enumerate((84,88))]
clink=lambda t,g=.07:[add(fx,tone(k,.4,'bell',9),t+i*.02,g) for i,k in enumerate((91,98))]
whoosh=lambda t,d=.5,g=.25:add(fx,band(rng.standard_normal(int(d*SR)),300,2500)*np.sin(np.linspace(0,np.pi,int(d*SR)))**2,t,g)

def march(a,z,g=1.):  # the proud town
    beat=.25; roots=[48,48,53,53,55,55,48,43]; mel=[67,72,76,79,None,76,79,84,81,81,77,81,79,None,76,72,74,79,83,86,None,83,79,74,76,79,84,79,76,72,67,None]; t=a;i=0
    while t<z:
        r=roots[(i//4)%8]; add(mus,tone(r-(0 if i%2==0 else 5),.24,'tuba',6),t,.2*g)
        if i%2: [add(mus,tone(r+k,.14,'brass',9),t,.035*g) for k in(12,16,19)]; add(mus,noise(.1,45),t,.05*g)
        if i%8 in(6,7): add(mus,noise(.05,70),t+beat/2,.05*g)
        if i%4==0: add(mus,sweep(110,48,.2,14),t,.25*g)
        m=mel[i%32]
        if m: add(mus,tone(m,.34,'brass',3.2),t,.085*g); add(mus,tone(m-12,.3,'brass',4),t,.04*g)
        i+=1;t+=beat
def sneak(a,z):
    beat=.29; mel=[69,None,72,None,71,69,68,None,69,None,76,None,75,None,None,None,69,None,72,None,71,69,68,None,64,65,68,None,69,None,None,None]; bas=[45,None,52,None,45,None,51,50]; t=a;i=0
    while t<z:
        if bas[i%8]: add(mus,tone(bas[i%8],.4,'tuba',6),t,.2)
        if mel[i%32]: add(mus,tone(mel[i%32],.3,'pluck',9),t,.14); add(mus,tone(mel[i%32]+12,.2,'pluck',14),t,.04)
        if i%4==2: add(mus,noise(.04,80),t,.045)
        i+=1;t+=beat
def decline(a,z):  # the same march in minor, getting slower, thinner and greyer
    mel=[69,72,76,81,None,76,72,69,77,None,74,77,76,None,72,69,71,74,77,80,None,77,74,71,72,None,69,None,64,None,None,None]; roots=[45,45,50,50,52,52,45,40]; t=a;i=0
    while t<z:
        u=(t-a)/(z-a); beat=.24+.3*u*u; r=roots[(i//4)%8]; q=1-u*.75
        add(mus,tone(r if i%2==0 else r-5,.26,'tuba',6),t,.2*(1-u*.5))
        if i%2 and u<.65: add(mus,noise(.09,45),t,.05*q)
        m=mel[i%32]
        if m: add(mus,tone(m,.34,'brass',3.2),t,.08*max(0,1-u*1.6)); add(mus,tone(m,.6,'pluck',4),t,.12*min(1,u*1.6))
        add(fx,sweep(2300,1900,.03,60),t,.06); i+=1;t+=beat

# 1 town
march(.15,end('town'),1)
for i in range(9): thud(.4+i*.55,.13)
add(fx,sweep(160,90,1.2,.7,.05),S('town')+2.6,.16)                       # the lamp post
for i in range(4): clink(at('town',1)+i*.55)
q=at('town',2)-.35; thud(q,.9); add(fx,noise(.7,5),q,.35); add(fx,sweep(420,120,.5,4,.1),q,.15)
for i in range(4): add(fx,noise(.06,40),q+.3+i*.13,.15)
add(fx,sweep(600,480,.12,12),q+1.5,.15)
# 2 campaign
c=S('campaign'); b=at('campaign',1)-.25; march(c,b,1); whoosh(c-.15); add(fx,crowd(4.6),c,.12); add(fx,crowd(1.7,400,3000),at('campaign',0,'e')-.1,.35); ding(at('campaign',0,'e')+.15,.12)
add(fx,sweep(500,120,.5,3),b-.05,.18)                                       # the music falls over
for i in range(9): add(fx,np.concatenate([sweep(4300,4200,.035,8),np.zeros(900),sweep(4300,4200,.035,8)]),b+.7+i*.62,.03)
for i,m in enumerate((72,None,71,None,69,67,None,None,72)):
    if m: add(mus,tone(m,.5,'pluck',5),b+.6+i*.42,.09)
q=at('campaign',2,'e'); add(fx,noise(.03,60),q+.25,.12)
for i in range(9): whoosh(q+.35+i*.12,.12,.14)
pop(q+.8,.25)
# 3 vote
c=S('vote'); march(c,end('vote')-.4,.75); whoosh(c-.15); a=at('vote',0,'e')+.35
add(fx,noise(.05,60),a+.38,.6); add(fx,sweep(1500,700,.06,30),a+.38,.25); thud(a+1.0,.8); thud(a+2.35,.35)
for i in range(16): add(fx,band(noise(.05,50),1500,7000),a+2.4+i*.15,.25)
# 4 cheat
c=S('cheat'); sneak(c+.5,at('cheat',3)-.1)
for i in range(3): add(fx,sweep(3900,3700,.05,6),c+.1+i*.13,.03)
add(fx,band(noise(2.2,1.2),900,6000),c+1.7,.3)
for i in range(6): thud(c+4.4+i*.58+.13,.42); ding(c+4.4+i*.58+.2,.03)
for q in(7.9,9.0,L('cheat',2)['s']-.25,11.8): pop(c+q+.05,.26); add(fx,band(noise(.1,30),1200,6000),c+q+.72,.2)
whoosh(c+14.4,.5,.3); whoosh(c+14.7,.5,.3); ding(c+15.3,.13)
q=at('cheat',3); [add(mus,tone(m,3.0,'pad',.3),q-.2,.06) for m in(45,52,57,60)]; q=at('cheat',3,'e'); add(fx,sweep(200,520,.45,1.5),q+.35,.12); add(fx,noise(.25,16),q+.8,.5); thud(q+.82,.4)
# 5 result
c=S('result'); [add(fx,noise(.06,45),c+.15+i*.055,.07+.004*i) for i in range(30)]; add(fx,crowd(1.9,250,1200),c,.07)
for i,(m,d) in enumerate(((67,.16),(67,.16),(72,.9))): add(fx,tone(m,d,'brass',1.6),c+1.9+[0,.17,.34][i],.12)
q=at('result',0,'e'); thud(q+1.2,1.0); clink(q+1.22,.16); clink(q+1.5,.07); clink(q+1.66,.04)
b=at('result',1)-1.7; [add(fx,tone(m,.2,'brass',5),b+i*.13,.09) for i,m in enumerate((67,72,76,79))]
for i in range(3): add(fx,sweep(900,500,.05,30),b+.35+i*.3,.25)
add(fx,sweep(700,220,.35,3),b+1.15,.2); add(fx,sweep(180,90,.25,8),b+2.2,.3)
[add(mus,tone(m,5.8,'pad',.12),b+1.9,.05) for m in(41,48,53,56,60)]; [add(mus,tone(m,1.2,'bell',2.4),b+2.2+i*1.5,.04) for i,m in enumerate((77,75,72,68))]
# 6 takeover
c=S('takeover'); decline(c+.1,at('takeover',3)-.6); whoosh(c-.2,.5,.3)
for k,e in((0,'e'),(1,'e')): add(fx,sweep(300,160,.15,12),S('takeover')+L('takeover',k)[e]-.1,.35); thud(S('takeover')+L('takeover',k)[e]-.05,.3)
for i in range(8): add(fx,noise(.05,55),at('takeover',2)-.1+i*.2,.45); add(fx,sweep(420,260,.06,25),at('takeover',2)-.1+i*.2,.25)
q=at('takeover',3); [add(mus,tone(m,3.6,'pad',.2),q-.5,.055) for m in(45,52,57,60)]; e=at('takeover',3,'e'); n=int(1.5*SR); add(fx,band(rng.standard_normal(n),350,1100)*np.sin(np.linspace(0,np.pi,n))**2,e+.2,.45); add(fx,sweep(700,250,.45,2),e+.75,.13); add(fx,sweep(160,70,.15,14),e+1.22,.35)
# 7 job
c=S('job'); fin=at('job',1,'e')+1.15
for q in(c,c+3.8,c+7.4): [add(mus,tone(m,4.2,'pad',.25),q,.05) for m in(33,45,48,52)]
for i in range(9): add(fx,noise(.04,60),c+.35+i*.27,.2)
add(fx,sweep(600,240,.35,3),c+2.9,.12); add(fx,sweep(150,60,.2,12),c+3.22,.4)
for i in range(16): add(fx,noise(.05,45),c+4.35+i*.072,.22); add(fx,sweep(260,200,.05,25),c+4.35+i*.072,.1)
q=at('job',0)-.75; add(fx,tone(96,.9,'bell',4),q,.06); add(fx,tone(103,.9,'bell',4),q+.05,.04)
for i in range(3): add(fx,noise(.04,90),fin-.28+i*.05,.55)
for k,(d,m) in enumerate(((0,40),(.4,43),(.8,45),(1.15,40))): [add(mus,tone(x,2.9 if k==3 else .38,'guitar',.9 if k==3 else 2),fin+d,.13) for x in(m,m+7,m+12)]; thud(fin+d,1.0)
for i in range(8): add(mus,sweep(120,45,.2,14),fin+1.55+i*.3,.32); add(mus,noise(.08,45),fin+1.7+i*.3,.09)
add(fx,noise(1.6,2.6),fin+1.15,.14)

duck=np.ones(N)
for s in TL.values():
    for l in s['lines']:
        w=wave.open(l['wav']); r=w.getframerate(); x=np.frombuffer(w.readframes(w.getnframes()),'<i2')/32768; m=int(len(x)*SR/r); x=np.interp(np.arange(m)*r/SR,np.arange(len(x)),x)
        x=x/np.sqrt(np.mean(x[abs(x)>.02]**2))*.19; lo,hi=dict(ron=(70,7000),tv=(350,4200)).get(l['who'],(120,7000)); x=band(x,lo,hi)
        t=s['start']+l['s']; add(vo,x,t,1); duck[int((t-.12)*SR):int((s['start']+l['e']+.15)*SR)]=.34
k=int(.12*SR); duck=np.convolve(duck,np.ones(k)/k,'same'); bed=mus*duck*.75+fx*.8*(.45+.55*duck)
mix=np.tanh((np.tanh(vo*1.5)/1.2+bed)*1.2); mix*=.85/abs(mix).max(); f=int(.6*SR); mix[-f:]*=np.linspace(1,0,f)
w=wave.open('intro.wav','wb'); w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((mix*32767).astype('<i2').tobytes()); w.close()
for s in TL.values():
    a,z=int(s['start']*SR),int((s['start']+s['dur'])*SR); print(s['id'],'rms %.3f'%np.std(mix[a:z]),'voice over bed dB',[round(20*np.log10(np.std(vo[int((s['start']+l['s'])*SR):int((s['start']+l['e'])*SR)])/np.std(bed[int((s['start']+l['s'])*SR):int((s['start']+l['e'])*SR)])),1) for l in s['lines']])

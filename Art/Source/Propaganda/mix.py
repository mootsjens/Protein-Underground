"""Music, effects and the tannoy voice for each film: everything is synthesised here. Writes <id>.wav, 44.1 kHz mono."""
import json, wave, numpy as np
SR=44100; tl=json.load(open('timeline.json')); rng=np.random.default_rng(7)
def env(n,a=.005,d=3.): t=np.arange(n)/SR; return np.minimum(1,t/a)*np.exp(-t*d)
def hz(m): return 440*2**((m-69)/12)
def tone(m,d,kind='bell',dec=3.):
    n=int(d*SR); t=np.arange(n)/SR; f=hz(m)
    if kind=='bell': x=np.sin(2*np.pi*f*t)+.4*np.sin(2*np.pi*f*3.01*t)*np.exp(-t*9)+.2*np.sin(2*np.pi*f*2*t)
    elif kind=='brass': x=sum(np.sin(2*np.pi*f*k*t+.12*np.sin(2*np.pi*5*t))/k**1.15 for k in range(1,9))*.6
    elif kind=='tuba': x=np.sin(2*np.pi*f*t)+.5*np.sin(4*np.pi*f*t)+.3*np.sin(6*np.pi*f*t)
    elif kind=='pad': x=sum(np.sin(2*np.pi*f*(1+q)*t) for q in(-.003,0,.004))*.5+.2*np.sin(4*np.pi*f*t)
    elif kind=='pluck': x=np.sin(2*np.pi*f*t)+.5*np.sin(4*np.pi*f*t)*np.exp(-t*8)+.25*np.sin(8*np.pi*f*t)*np.exp(-t*20)
    e=env(n,.35 if kind=='pad' else .012 if kind=='brass' else .004,dec); r=min(n,int(.05*SR)); e[-r:]*=np.linspace(1,0,r); return x*e
def noise(d,dec): n=int(d*SR); return rng.standard_normal(n)*env(n,.001,dec)
def sweep(f0,f1,d,dec=2,wob=0): n=int(d*SR); t=np.arange(n)/SR; f=f0*(f1/f0)**(t/d)*(1+wob*np.sin(2*np.pi*9*t)); return np.sin(2*np.pi*np.cumsum(f)/SR)*env(n,.004,dec)
def add(b,x,t,g):
    i=int(t*SR)
    if 0<=i<len(b): x=x[:len(b)-i]; b[i:i+len(x)]+=x*g
def lp(x,fc): # one-pole through the FFT
    F=np.fft.rfft(x); f=np.fft.rfftfreq(len(x),1/SR); return np.fft.irfft(F/np.sqrt(1+(f/fc)**4),len(x))
def bp(x,a,c): F=np.fft.rfft(x); f=np.fft.rfftfreq(len(x),1/SR); return np.fft.irfft(F*(1/np.sqrt(1+(a/np.maximum(f,1))**4))/np.sqrt(1+(f/c)**6),len(x))
def march(b,a,z,minor=False):
    beat=.30; roots=[48,43,45,41] if not minor else [45,40,41,40]; mel=[72,76,79,76,74,77,79,74,72,76,81,79,77,74,71,74] if not minor else [69,72,76,72,71,74,76,68,69,72,77,76,74,71,68,71]
    i=0; t=a
    while t<z:
        r=roots[(i//4)%4]; add(b,tone(r if i%2==0 else r+7,.24,'tuba',7),t,.20)
        if i%2: add(b,noise(.08,55),t,.05)
        if i%4==3: add(b,noise(.05,70),t+beat/2,.04)
        add(b,tone(mel[i%16],.26,'pluck',8),t,.10); i+=1; t+=beat
def waltz(b,a,z):
    beat=.27; ch=[(48,[64,67,72]),(53,[65,69,72]),(55,[62,67,71]),(48,[64,67,72])]; mel=[79,None,76,77,79,None,81,None,77,79,81,None,79,None,74,76,77,None,76,None,79,84,None,None]; i=0;t=a
    while t<z:
        r,c=ch[(i//3)%4]
        if i%3==0: add(b,tone(r,.3,'tuba',6),t,.16)
        else: [add(b,tone(k,.18,'pluck',12),t,.045) for k in c]
        if mel[i%24]: add(b,tone(mel[i%24],.5,'bell',6),t,.10)
        i+=1; t+=beat
def pads(b,a,z):
    t=a;i=0
    while t<z:
        for k in [(50,57,62,66),(47,54,59,62),(43,55,59,64),(45,57,61,64)][i%4]: add(b,tone(k,min(4.2,z-t+.6),'pad',.35),t,.05)
        for j,k in enumerate([86,81,78,74]): add(b,tone(k,1.6,'bell',2.6),t+.4+j*.42,.035)
        t+=3.4;i+=1
def noir(b,a,z): # an interrogation: walking bass, brushes and a clock
    t=a;i=0;bass=[45,48,50,51,52,51,50,48]
    while t<z:
        add(b,tone(bass[i%8],.5,'tuba',4),t,.2); add(b,noise(.12,30),t+.25,.025); add(b,sweep(2300,1900,.03,60),t,.12 if i%2 else .07)
        if i%8==5: add(b,tone(69,1.1,'brass',2.2),t,.05); add(b,tone(63,1.1,'brass',2.2),t,.045)
        t+=.5;i+=1
pop=lambda b,t,g=.22:add(b,sweep(380,900,.09,18),t,g)
ding=lambda b,t,g=.2:[add(b,tone(k,1.0,'bell',4),t+i*.09,g) for i,k in enumerate((84,88))]
honk=lambda b,t,g=.2:[add(b,tone(k,.32,'brass',2),t+i*.3,g) for i,k in enumerate((58,53))]
def lines(c): return tl[c]['lines']
for cid,c in tl.items():
    n=int(c['dur']*SR); mus=np.zeros(n); fx=np.zeros(n); vo=np.zeros(n); L=c['lines']; end=c['end']
    for i,(m,d) in enumerate([(67,.16),(67,.16),(72,.2),(76,.75)]): t=.06+[0,.17,.34,.56][i]; add(fx,tone(m,d,'brass',1.5),t,.17); add(fx,tone(m-12,d,'brass',1.5),t,.12)
    if cid=='tofu': pads(mus,1.4,end)
    elif cid=='egg': noir(mus,1.6,end)
    elif cid in('oat','lentil','chickpea'): waltz(mus,1.6,end)
    else: march(mus,1.6,end,cid in('neighbour','gary','mirror','porridge'))
    for q in(1.5,end): add(fx,lp(noise(.35,9),3000),q-.2,.35)
    # end card: two stomps and a flourish
    for k,(q,m) in enumerate(((end+.12,(48,60,64)),(end+.5,(43,59,67)),(end+.95,(48,64,72)))): [add(fx,tone(x,1.6 if k==2 else .35,'brass',1.6 if k==2 else 3),q,.11) for x in m]; add(fx,sweep(120,45,.25,12),q,.5)
    if cid=='gary':
        pop(fx,L[1]['s']+.6); add(fx,sweep(90,420,1.2,.6,.12),L[1]['e']+.15,.35); add(fx,noise(.12,30),L[1]['e']+1.2,.2)
        for i in range(5): add(fx,sweep(700,520,.08,20),L[2]['s']+.3+i*.45,.12)
        honk(fx,L[3]['e']-.1,.12)
    if cid=='tofu':
        for q in(L[0]['s']-.3,L[1]['s'],L[1]['s']+1.3,L[2]['s']+.8,L[3]['s']+.2): ding(fx,q,.1)
    if cid=='gym':
        t=1.5
        while t<L[2]['s']: add(fx,sweep(150,60,.2,14),t+3.2*.9,.5); add(fx,noise(.1,40),t+3.2*.9,.12); add(fx,sweep(200,420,.5,3),t+.1,.06); t+=3.2
        honk(fx,L[2]['e']+.05); [ding(fx,L[3]['s']+.5+i*.7,.09) for i in range(3)]
    if cid=='test': ding(fx,L[1]['e']-1.4); honk(fx,L[2]['e']-1.0); [add(fx,tone(k,.5,'bell',5),L[3]['s']+i*.09,.1) for i,k in enumerate((72,76,79,84,88))]
    if cid=='oat':
        ding(fx,L[1]['s']-.4,.12); q=L[2]['s']+.45; nn=int(.9*SR); tt=np.arange(nn)/SR; f=np.interp(tt,[0,.2,.9],[150,185,120]); ph=2*np.pi*np.cumsum(f)/SR
        add(fx,bp(sum(np.sin(ph*k)/k for k in range(1,14)),180,1100)*np.sin(np.pi*tt/.9)**.6,q+.6,.22); pop(fx,q)
    if cid=='neighbour':
        for i in(1,2,3): add(fx,sweep(300,150,.18,9),L[i]['s']+.5,.25); add(fx,sweep(90,220,.4,2,.1),L[i]['s']-.25,.2)
        for i in range(3): pop(fx,L[3]['s']+.35+i*.45)
        q=L[4]['s']+1.1
        for i in range(3): add(fx,sweep(620,980,.35,.5),q+i*.7,.07); add(fx,sweep(980,620,.35,.5),q+.35+i*.7,.07)
    if cid=='egg':
        add(fx,sweep(260,150,.12,20),L[1]['e']-.1,.4)
        for i in range(8): add(fx,sweep(2300,1900,.03,60),L[3]['s']-.4+i*.17,.25)
        for i in range(5): add(fx,noise(.05,90),L[3]['s']+1.1+i*(L[3]['e']-L[3]['s']-1)/5,.35)
        honk(fx,L[4]['s']-.9,.14)
    if cid=='porridge':
        pop(fx,L[0]['s']+1); pop(fx,L[0]['s']+2.6)
        for i in range(9): add(fx,sweep(210+(i*37%90),80,.13,14),L[1]['s']+.7+i*.27,.3)
        add(fx,sweep(260,820,.4,1.5),L[2]['s']+.7,.15); add(fx,sweep(130,50,.25,10),L[2]['s']+1.45,.5); add(fx,noise(.14,26),L[2]['s']+1.9,.35)
        q=L[2]['s']+2; nn=int((L[4]['e']+.5-q)*SR); w=lp(rng.standard_normal(nn),700)*np.linspace(.15,1,nn); w+=(rng.random(nn)>.9994)*rng.uniform(1,4,nn); add(fx,w,q,.22)
        for d in(1.35,1.6): pop(fx,L[3]['s']+d)
        for i in range(6): add(fx,tone(88 if i%2 else 93,.16,'brass',3),L[4]['s']+i*.4,.05)
        nn=int(1.3*SR); add(fx,bp(rng.standard_normal(nn),900,6000)*np.minimum(1,np.linspace(4,0,nn)),L[4]['e']+.05,.3); ding(fx,L[5]['s']+.9,.14)
    if cid=='lentil':
        for q in(1.5,L[2]['s']-.25,L[3]['s']-.25): add(fx,noise(.16,18),q,.12); ding(fx,q+.1,.08)
        for i in range(3): pop(fx,L[1]['s']+i*(L[1]['e']-L[1]['s'])/3)
        add(fx,sweep(180,240,.5,2,.08),L[4]['s']+.7,.25)
    if cid=='mirror':
        add(fx,sweep(110,330,.6,1,.06),L[1]['s']+1.5,.3); ding(fx,L[1]['s']+2.1,.12)
        for d in(.9,1.45): pop(fx,L[2]['s']+d)
        for i,k in enumerate((72,76,79,84)): add(fx,tone(k,.6,'bell',4),L[3]['s']-.3+i*.08,.08)
        add(fx,lp(noise(.9,3.5),2200),L[4]['s']+.2,.35)
    if cid=='chickpea':
        for i,(k,d) in enumerate(((67,.14),(72,.14),(76,.14),(79,.5))): add(fx,tone(k,d,'brass',2),L[0]['s']-.35+i*.14,.13)
        c=L[1]; mid=c['s']+(c['e']-c['s'])/2
        add(fx,sweep(300,900,.45,1.5),c['s'],.16); add(fx,sweep(900,160,.35,1.5),c['s']+.45,.16); add(fx,sweep(130,50,.25,10),c['s']+.72,.5); add(fx,noise(.12,30),c['s']+.72,.15)
        for i in range(4): add(fx,sweep(420,470,.09,14),mid+.15+i*.22,.1)
        pop(fx,L[2]['s']+.4); pop(fx,L[2]['s']+1.9); add(fx,sweep(520,120,1.4,1,.05),L[3]['s'],.16); ding(fx,L[3]['s']+1.9,.12)
    if cid=='dumbbell':
        for i in(1,2,3): add(fx,sweep(170,70,.2,12),L[i]['s']-.3,.4); add(fx,tone(91,.5,'bell',7),L[i]['s']-.3,.05)
        add(fx,noise(.3,9),L[3]['s']+.4,.12)
        for i in range(6): add(fx,tone(96+(i%2),.12,'bell',22),L[3]['s']+.5+i*.24,.06)
        add(fx,sweep(500,1000,.5,2),L[4]['s']+.2,.1); add(fx,sweep(140,55,.3,9),L[4]['s']+1.2,.5); add(fx,tone(84,.8,'bell',5),L[4]['s']+1.2,.08); add(fx,sweep(300,760,1,.8,.03),L[4]['s']+1.6,.1)
    if cid=='weather':
        for i in range(3): pop(fx,L[0]['s']+1.9+i*.25)
        for i in range(6): add(fx,tone((88,84,81,86,79,83)[i],.4,'bell',8),L[1]['s']+i*.3,.04)
        add(fx,lp(noise(1.6,1.6),260),L[2]['s'],1.1)
        for i in range(3): add(fx,sweep(640,640,.16,3),L[2]['s']+2.2+i*.35,.06); pop(fx,L[3]['s']+.4+i*.2)
        nn=int(2.2*SR); w=lp(rng.standard_normal(nn),900)*np.sin(np.linspace(0,np.pi,nn))*(.7+.3*np.sin(np.linspace(0,22,nn))); add(fx,w,L[3]['s']+1.5,.35)
    duck=np.ones(n)
    for l in L:
        w=wave.open(l['wav']); r=w.getframerate(); x=np.frombuffer(w.readframes(w.getnframes()),'<i2')/32768; m=int(len(x)*SR/r); x=np.interp(np.arange(m)*r/SR,np.arange(len(x)),x)
        x=x/np.sqrt(np.mean(x[abs(x)>.02]**2))*.17; add(vo,x,l['s'],1); a,z=int((l['s']-.12)*SR),int((l['e']+.15)*SR); duck[a:z]=.42
    k=int(.12*SR); duck=np.convolve(duck,np.ones(k)/k,'same')
    v=bp(vo,170,5200); v=np.tanh(v*1.6)/1.25     # a street loudspeaker...
    for d,gn in((.085,.16),(.17,.07)): i=int(d*SR); v[i:]+=v[:-i]*gn   # ...with a slap off the buildings
    mix=v+mus*duck*.62+fx*.7*(.5+.5*duck); mix=np.tanh(mix*1.25); mix*=.8/abs(mix).max(); f=int(.2*SR); mix[-f:]*=np.linspace(1,0,f)
    w=wave.open(cid+'.wav','wb'); w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((mix*32767).astype('<i2').tobytes()); w.close()
    a=slice(int(L[0]['s']*SR),int(L[0]['e']*SR)); print(cid,'voice/bed dB in line 1: %.1f'%(20*np.log10(np.std(v[a])/np.std((mus*duck*.62+fx*.7)[a]))), 'rms %.3f'%np.std(mix))

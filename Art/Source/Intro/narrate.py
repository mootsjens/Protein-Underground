"""The intro's script. Speaks every line with flite and writes timeline.json: scene lengths, line times, a mouth value per frame."""
import json, os, subprocess, wave, numpy as np
FPS=24
# voice, pitch, stretch, playback speed (below 1 = a bigger person)
R=dict(v='awb',f0=84,st=.98,sp=.93); T=dict(v='rms',f0=92,st=1.08,sp=1); W=dict(v='rms',f0=80,st=1.1,sp=1)
A=dict(v='slt',f0=180,st=1.05,sp=1); K=dict(v='slt',f0=150,st=1.12,sp=.94); V=dict(v='kal16',f0=105,st=1.0,sp=1)
# scene: (shortest length, silence after the last line, [(who, voice, spoken, caption, start: a number = gap after the last line, '@n' = at n s)])
SCENES={
 'town':(0,1.9,[('ron',R,'This was the Burrows. Best town in the world.','This was the Burrows. Best town in the world.',1.6),
   ('ron',R,'We had two gyms. And four butchers.','We had two gyms. And four butchers.',.8),
   ('ron',R,'And no working doors.','And no working doors.',1.1)]),
 'campaign':(0,1.9,[('ron',R,'Then came the election. On one side, me.','Then came the election. On one side: me.',.4),
   ('ron',R,'On the other side, Basil Thyme. Minister of Side Salads.','On the other side: Basil Thyme. Minister of Side Salads.',1.8),
   ('thyme',T,'Vote for less!','VOTE FOR LESS!',.5)]),
 'vote':(0,1.7,[('ron',R,'Everybody voted for me.','Everybody voted for me.',.7),
   ('ron',R,'I know, because I asked them. All of them.','I know, because I asked them. All of them.',1.3)]),
 'cheat':(18.6,1.7,[('thyme',W,'Quickly. Into the compost.','Quickly! Into the compost!',1.0),
   ('river',V,'Hello. I am a different man.','Hello. I am a different man.','@8.2'),
   ('river',V,'Hello. I am also a different man.','Hello. I am ALSO a different man.',.5),
   ('thyme',W,'A fair, and honest, election.','A fair and honest election.','@16.0')]),
 'result':(0,1.3,[('tv',A,'And the winner is, Basil Thyme!','And the winner is... BASIL THYME!',1.2),
   ('kale',K,'Thank you, Basil. I will take it from here.','Thank you, Basil. I will take it from here.',4.2),
   ('kale',K,'Citizens. Please put down your eggs.','Citizens. Please put down your eggs.',.9)]),
 'takeover':(0,2.6,[('ron',R,'First, they took the bacon.','First they took the bacon.',1.0),
   ('ron',R,'Then, they took the eggs.','Then they took the eggs.',1.7),
   ('ron',R,'Then, the gyms.','Then the gyms.',2.2),
   ('ron',R,'And then, they took Kevin.','And then... they took Kevin.',4.0)]),
 'job':(0,5.4,[('ron',R,'You. Yeah, you.','You. Yeah, you.',6.8),
   ('ron',R,'Want a job, kid?','Want a job, kid?',.9)]),
}
os.makedirs('voice',exist_ok=True); tl=[]; start=0
for sid,(least,tail,script) in SCENES.items():
    t=0; out=[]
    for i,(who,v,say,cap,gap) in enumerate(script):
        p=f'voice/{sid}{i}.wav'
        subprocess.run(['flite','-voice',v['v'],'--setf',f"int_f0_target_mean={v['f0']}",'--setf',f"duration_stretch={v['st']}",'-t',say,'-o',p],check=True)
        w=wave.open(p); sr=w.getframerate(); x=np.frombuffer(w.readframes(w.getnframes()),'<i2').astype(float)/32768
        nz=np.flatnonzero(abs(x)>.015); x=x[max(0,nz[0]-400):nz[-1]+1200]
        n=int(len(x)/v['sp']); x=np.interp(np.arange(n)*v['sp'],np.arange(len(x)),x)
        w=wave.open(p,'wb'); w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr); w.writeframes((x*32767).astype('<i2').tobytes()); w.close()
        k=sr//FPS; env=[float(np.sqrt(np.mean(x[j:j+k]**2))) for j in range(0,len(x),k)]; m=max(env)
        t=max(t+.1,float(gap[1:])) if isinstance(gap,str) else t+gap
        d=len(x)/sr; out.append(dict(who=who,s=round(t,3),e=round(t+d,3),cap=cap,wav=p,mouth=[round(min(1,q/m*1.25),2) for q in env])); t+=d
    dur=round(max(least,t+tail)*FPS)/FPS
    tl.append(dict(id=sid,start=start,dur=dur,lines=out)); print(sid,'%.2f'%start,dur,[(l['s'],l['e']) for l in out]); start+=dur
print('total',start); json.dump(tl,open('timeline.json','w'))

"""Speaks every line with flite and writes timeline.json: line times and a mouth-opening value per frame."""
import json, subprocess, wave, numpy as np, os
FPS=24; IDENT=1.5; END=3.0
T=dict(v='rms',f0=92,st=1.12); A=dict(v='slt',f0=172,st=1.12)
# (voice, spoken, caption, gap before)
CLIPS={
 'gary':[(T,'Attention, citizens. This is Gary.','Attention, citizens. This is Gary.',.2),
   (T,'Gary tried one scoop of protein.','Gary tried ONE scoop of protein.',.5),
   (T,'Now Gary cannot scratch his own nose.','Now Gary cannot scratch his own nose.',1.7),
   (T,'His own mother cannot hug him. We measured.','His own mother cannot hug him. We measured.',.6),
   (T,'Do not be Gary.','Do not be Gary.',.6)],
 'tofu':[(A,'Tofu.','Tofu.',.9),
   (A,'It has no smell. It has no taste.','It has no smell. It has no taste.',.9),
   (A,'It has never once disagreed with the Ministry.','It has never once disagreed with the Ministry.',.7),
   (A,'Be more like tofu.','Be more like tofu.',1.0)],
 'gym':[(T,'Every day, confused citizens pick up heavy things.','Every day, confused citizens pick up heavy things.',.2),
   (T,'Then they put them down again. In the same place.','Then they put them down again. In the same place.',.5),
   (T,'Total distance travelled. None.','Total distance travelled: none.',.6),
   (T,'I, meanwhile, have mastered the chair.','I, meanwhile, have mastered the chair.',.9),
   (T,'Sit down, citizen.','Sit down, citizen.',.6)],
 'test':[(T,'A fair and honest test. Kale, against steak.','A fair and honest test. Kale against steak.',.2),
   (T,'Kale. Crisp. Noble. Loyal. Ten out of ten.','Kale. Crisp. Noble. Loyal. Ten out of ten.',.6),
   (T,'Steak. I did not taste it. It was flexing at me.','Steak. I did not taste it. It was flexing at me.',.6),
   (T,'Kale wins. Kale always wins.','Kale wins. Kale always wins.',.8)],
 'oat':[(A,'Good morning, citizen!','Good morning, citizen!',.3),
   (A,'Oat milk is milk. We have decided.','Oat milk is milk. We have decided.',.5),
   (A,'The cow has been thanked, and asked to leave.','The cow has been thanked, and asked to leave.',.6),
   (A,'Oat milk. It asks no questions. Neither should you.','Oat milk. It asks no questions. Neither should you.',1.0)],
 'neighbour':[(T,'Is your neighbour getting bigger? Know the signs.','Is your neighbour getting bigger? Know the signs.',.2),
   (T,'One. No sleeves, in December.','1. No sleeves. In December.',.5),
   (T,'Two. All the shopping, in one trip.','2. All the shopping. In one trip.',.5),
   (T,'Three. He calls you, bro.','3. He calls you "bro".',.5),
   (T,'You are not his bro. Call the Ministry.','You are not his bro. Call the Ministry.',.7)],
}
os.makedirs('voice',exist_ok=True); tl={}
for cid,lines in CLIPS.items():
    t=IDENT; out=[]
    for i,(v,say,cap,gap) in enumerate(lines):
        p=f'voice/{cid}{i}.wav'
        subprocess.run(['flite','-voice',v['v'],'--setf',f"int_f0_target_mean={v['f0']}",'--setf',f"duration_stretch={v['st']}",'-t',say,'-o',p],check=True)
        w=wave.open(p); sr=w.getframerate(); x=np.frombuffer(w.readframes(w.getnframes()),'<i2').astype(float)/32768
        nz=np.flatnonzero(abs(x)>.015); x=x[max(0,nz[0]-400):nz[-1]+1200]
        w=wave.open(p,'wb'); w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr); w.writeframes((x*32767).astype('<i2').tobytes()); w.close()
        n=sr//FPS; env=[float(np.sqrt(np.mean(x[k:k+n]**2))) for k in range(0,len(x),n)]; m=max(env)
        t+=gap; d=len(x)/sr
        out.append(dict(s=round(t,3),e=round(t+d,3),cap=cap,wav=p,mouth=[round(min(1,q/m*1.25),2) for q in env])); t+=d
    tl[cid]=dict(lines=out,end=round(t+.7,3),dur=round((t+.7+END)*FPS)/FPS)
    print(cid,tl[cid]['dur'],[ (l['s'],l['e']) for l in out])
json.dump(tl,open('timeline.json','w'))

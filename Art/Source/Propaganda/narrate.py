"""Speaks every line with Kokoro (see ../Intro/narrate.py for the model files) and writes timeline.json: line times and a mouth-opening
value per frame. Minister Thyme speaks every film, in the same voice as in the intro."""
import json, wave, numpy as np, os
from kokoro_onnx import Kokoro
FPS=24; IDENT=1.5; END=3.0
D=os.environ.get('KOKORO','../Intro/kokoro'); K=Kokoro(D+'/kokoro-v1.0.onnx',D+'/voices-v1.0.bin')
T=A='bm_fable'  # A: the adverts, which could have an announcer of their own (bf_emma)
# (voice, spoken, caption, gap before)
# How long each line takes, in seconds. The jokes in draw.js and mix.py are timed to these.
LENGTH={"gary": [2.56, 2.64, 2.82, 2.91, 1.17],
 "tofu": [0.62, 2.47, 2.79, 1.48],
 "gym": [3.63, 3.63, 2.3, 2.92, 1.7],
 "test": [3.71, 4.0, 3.48, 2.44],
 "oat": [1.54, 2.64, 2.41, 4.13],
 "neighbour": [3.24, 2.47, 2.57, 2.05, 2.56],
 "egg": [2.72, 3.35, 2.58, 2.43, 1.45],
 "lentil": [1.5, 1.92, 1.74, 2.31, 2.25],
 "mirror": [1.52, 2.81, 2.33, 2.89, 1.77],
 "chickpea": [1.9, 2.29, 2.63, 2.43],
 "dumbbell": [3.88, 1.86, 2.22, 2.49, 2.64],
 "porridge": [3.59, 3.11, 2.83, 3.03, 2.32, 2.52],
 "weather": [2.74, 1.93, 3.28, 3.39]}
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
   (T,'One. No sleeves. In December.','1. No sleeves. In December.',.5),
   (T,'Two. All the shopping, in one trip.','2. All the shopping. In one trip.',.5),
   (T,'Three. He calls you "bro".','3. He calls you "bro".',.5),
   (T,'You are not his bro. Call the Ministry.','You are not his bro. Call the Ministry.',.7)],
 'egg':[(T,'This egg was found in a coat pocket.','This egg was found in a coat pocket.',.2),
   (T,'I asked it one question. Who do you work for?','I asked it one question. WHO do you work for?',.5),
   (T,'It said nothing. Very suspicious.','It said nothing. Very suspicious.',.9),
   (T,'After four hours, it cracked.','After four hours, it cracked.',.7),
   (T,'They always crack.','They always crack.',1.3)],
 'lentil':[(A,'Tonight, lentil loaf!','Tonight: lentil loaf!',.4),
   (A,'Soft. Brown. Reliable.','Soft. Brown. Reliable.',.6),
   (A,'Tomorrow, lentil loaf.','Tomorrow: lentil loaf.',.8),
   (A,'And on your birthday? You guessed it.','And on your birthday? You guessed it.',.8),
   (A,'Smile. The loaf can see you.','Smile. The loaf can see you.',.9)],
 'mirror':[(T,'It begins with a mirror.','It begins with a mirror.',.2),
   (T,'First he looks. Then he flexes.','First he looks. Then he FLEXES.',.6),
   (T,'Soon he has named his arms.','Soon he has named his arms.',.9),
   (T,'Kale has no mirror. Kale knows who it is.','Kale has no mirror. Kale knows who it is.',.9),
   (T,'Cover your mirror, citizen.','Cover your mirror, citizen.',.7)],
 'chickpea':[(A,'Look! It is Captain Chickpea!','Look! It is Captain Chickpea!',.4),
   (A,'He cannot fly. He cannot lift.','He cannot fly. He cannot lift.',.7),
   (A,'But he is round, and he is full of fibre.','But he is round, and he is full of fibre!',.7),
   (A,'Muscles run out. Beans are for ever.','Muscles run out. Beans are for ever.',.8)],
 'dumbbell':[(T,'Good news. We have found jobs for your dumbbells.','Good news. We have found jobs for your dumbbells.',.2),
   (T,'This one holds a door.','This one holds a door.',.6),
   (T,'This one guards my leaflets.','This one guards my leaflets.',.6),
   (T,'This one refused to cooperate.','This one refused to cooperate.',.6),
   (T,'Hand in your weights. Feel lighter.','Hand in your weights. Feel lighter.',1.1)],
 'porridge':[(T,'Fire safety. This is a duvet. This is porridge.','Fire safety. This is a duvet. This is porridge.',.2),
   (T,'Protein freaks throw the porridge in the duvet.','Protein freaks throw the porridge IN the duvet.',.6),
   (T,'Then they throw the duvet in the oven.','Then they throw the duvet in the OVEN.',.7),
   (T,'We asked them why. They said: gains!','We asked them why. They said: "gains".',1.0),
   (T,'This is such a fire hazard.','This is SUCH a fire hazard.',.7),
   (T,'Porridge goes in a bowl, citizen.','Porridge goes in a bowl, citizen.',2.1)],
 'weather':[(T,'And now, the weather. It will be green.','And now, the weather. It will be green.',.2),
   (T,'Scattered kale in the north.','Scattered kale in the north.',.6),
   (T,'A cloud of whey over the Burrows. Do not inhale.','A cloud of whey over the Burrows. Do NOT inhale.',.6),
   (T,'Tomorrow, beans. Followed by strong winds.','Tomorrow: beans. Followed by strong winds.',.7)],
}
os.makedirs('voice',exist_ok=True); tl={}
for cid,lines in CLIPS.items():
    t=IDENT; out=[]
    for i,(v,say,cap,gap) in enumerate(lines):
        p=f'voice/{cid}{i}.wav'
        def go(speed): x,sr=K.create(say,voice=v,speed=speed,lang='en-gb'); nz=np.flatnonzero(abs(x)>.01); return x[max(0,nz[0]-240):nz[-1]+1400],sr
        x,sr=go(1); x,sr=go(float(np.clip(len(x)/sr/LENGTH[cid][i],.82,1.12)))
        w=wave.open(p,'wb'); w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr); w.writeframes((x/abs(x).max()*.9*32767).astype('<i2').tobytes()); w.close()
        n=sr//FPS; env=[float(np.sqrt(np.mean(x[k:k+n]**2))) for k in range(0,len(x),n)]; m=max(env)
        t+=gap; d=len(x)/sr
        out.append(dict(s=round(t,3),e=round(t+d,3),cap=cap,wav=p,mouth=[round(min(1,q/m*1.25),2) for q in env])); t+=d
    tl[cid]=dict(lines=out,end=round(t+.7,3),dur=round((t+.7+END)*FPS)/FPS)
    print(cid,tl[cid]['dur'],[ (l['s'],l['e']) for l in out])
json.dump(tl,open('timeline.json','w'))

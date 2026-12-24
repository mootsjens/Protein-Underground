"""The intro's script. Speaks every line with Kokoro, an open voice model (Apache 2.0), and writes timeline.json: scene lengths,
line times and a mouth value per frame. Needs `pip install kokoro-onnx` and, in $KOKORO (default ./kokoro), kokoro-v1.0.onnx and
voices-v1.0.bin from github.com/thewh1teagle/kokoro-onnx/releases/tag/model-files-v1.0."""
import json, os, sys, wave, numpy as np
from kokoro_onnx import Kokoro
FPS=24; D=os.environ.get('KOKORO','kokoro'); K=Kokoro(D+'/kokoro-v1.0.onnx',D+'/voices-v1.0.bin')
# who: (voice, language, playback speed: below 1 = deeper, a bigger person)
WHO=dict(ron=(os.environ.get('RON','am_michael'),'en-us',.92),thyme=(os.environ.get('THYME','bm_fable'),'en-gb',1),river=('am_puck','en-us',1.04),tv=('bf_emma','en-gb',1))
# scene: (length, [(who, start, about how long, spoken, caption or None when it is the same)]). The film is cut to these times.
SCENES={
 'town':(12,[('ron',1.6,2.64,'This was the Burrows. Best town in the world.',None),('ron',5.038,2.45,'We had two gyms. And four butchers.',None),('ron',8.584,1.5,'And no working doors.',None)]),
 'campaign':(12.375,[('ron',.4,2.64,'Then came the election. On one side: me.',None),('ron',4.841,3.93,'On the other side: Basil Thyme. Minister of Side Salads.',None),('thyme',9.276,1.21,'Vote for less!','VOTE FOR LESS!')]),
 'vote':(194/24,[('ron',.7,1.47,'Everybody voted for me.',None),('ron',3.467,2.9,'I know, because I asked them. All of them.',None)]),
 'cheat':(439/24,[('thyme',1.0,2.06,'Quickly! Into the compost!',None),('river',8.2,1.8,'Hello. I am a different man.',None),('river',10.596,2.1,'Hello. I am also a different man.','Hello. I am ALSO a different man.'),('thyme',14.2,2.37,'A fair, and honest, election.','A fair and honest election.')]),
 'result':(14.75,[('tv',1.2,1.82,'And the winner is... Basil Thyme!','And the winner is... BASIL THYME!'),('thyme',7.422,2.02,'At last. A proper chair.',None),('thyme',10.641,2.79,'Citizens. Please put down your eggs.',None)]),
 'takeover':(18,[('ron',1.0,1.73,'First they took the bacon.',None),('ron',4.435,1.7,'Then they took the eggs.',None),('ron',8.451,1.25,'Then the gyms.',None),('ron',13.705,1.69,'And then... they took Kevin.',None)]),
 'job':(15.625,[('ron',6.8,1.11,'You. Yeah, you.',None),('ron',8.805,1.42,'Want a job, kid?',None)]),
}
def speak(who,text,length):
    v,lang,sp=WHO[who]
    def go(speed):
        x,sr=K.create(text,voice=v,speed=speed,lang=lang); nz=np.flatnonzero(abs(x)>.01); x=x[max(0,nz[0]-240):nz[-1]+1400]
        n=int(len(x)/sp); return np.interp(np.arange(n)*sp,np.arange(len(x)),x),sr
    x,sr=go(1); return go(float(np.clip(len(x)/sr/length,.82,1.12)))   # as close to the planned length as sounds natural
if __name__=='__main__':
    os.makedirs('voice',exist_ok=True); tl=[]; start=0
    for sid,(dur,script) in SCENES.items():
        out=[]
        for i,(who,s,length,say,cap) in enumerate(script):
            x,sr=speak(who,say,length); p=f'voice/{sid}{i}.wav'
            w=wave.open(p,'wb'); w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr); w.writeframes((x/abs(x).max()*.9*32767).astype('<i2').tobytes()); w.close()
            k=sr//FPS; env=[float(np.sqrt(np.mean(x[j:j+k]**2))) for j in range(0,len(x),k)]; m=max(env)
            out.append(dict(who=who,s=s,e=round(s+len(x)/sr,3),cap=cap or say,wav=p,mouth=[round(min(1,q/m*1.25),2) for q in env]))
        tl.append(dict(id=sid,start=start,dur=dur,lines=out)); print(sid,'%.2f'%start,dur,[(l['s'],l['e'],q[2]) for l,q in zip(out,script)]); start+=dur
    print('total',start); json.dump(tl,open('timeline.json','w'))

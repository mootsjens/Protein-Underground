"""Minister Thyme, four times life size, as they would like to be remembered. Same head, hat and tailcoat as the walking Minister
(MinisterThymeModel.Shapes.cs), in one smooth casting. Hands: MakeHuman (CC0 1.0). Centimetres at life size."""
import sys
from sdf import *
from common import *
rot=S.rot
Y=lambda x,y,z:y
lerp=lambda t,a,b:a+(b-a)*np.clip(t,0,1)
G={}   # name: (function, low corner, high corner, grid, triangles, metal)

# ---------------------------------------------------------------- legs
def leg(hip,knee,ankle):
    h,k,a=map(np.array,(hip,knee,ankle))
    trouser=union(3,limb([(*h,7.6),(*k,6.0)]),limb([(*k,6.0),(*(k+(a-k)*.5),5.7),(*a,5.9)]))
    f=[(*(h+(0,0,7.0)),.8),(*(k+(0,0,5.3)),.75),(*(k+(a-k)*.5+(0,0,5.2)),.75),(*(a+(0,0,5.5)),.7)]  # pressed
    folds=[oval(k+np.array((0,d,4.6)),(5.2,.8,1.7),rot((0,0,1),s)) for d,s in((2.6,12),(-1.6,-9))]
    folds+=[oval(a+np.array((0,d,3.8)),(5.2,1.0,2.9),rot((0,0,1),s)) for d,s in((3.8,-9),(1.2,8))]
    return union(1.6,trouser,limb(f),*folds)
def shoe(a,yaw):
    x,_,z=a; R=rot((0,1,0),yaw)
    body=union(3.,limb([(x,5.5,z-3,4.8),(x,4.4,z+6,4.9),(x,3.4,z+15,4.7),(x,3.1,z+18,4.1)]),limb([(x,5,z-3,4.8),(x,12,z-1,5.0)]))
    upper=both(body,lambda p,q,r:1.6-q,.5)
    sole=both(grow(limb([(x,1,z-3.6,4.9),(x,1,z+7,4.7),(x,1,z+16.5,5.0)]),.5),lambda p,q,r:np.abs(q-.9)-.95,.35)
    sole=cut(sole,box((x,-.2,z+4.2),(9,1.0,3.4),.3),.3)
    strap=both(grow(body,.7),lambda p,q,r:np.abs((r-z-7.5)*.8+(q-6.5)*.35)-2.1,.4)
    strap=both(strap,lambda p,q,r:3.5-q,.4)
    return turned(union(.35,upper,sole,strap),R,(x,0,z)), turned(cut(box((x,9.0,z+8.2),(3.2,2.4,.8),.6,rot((1,0,0),-52)),box((x,9.0,z+8.2),(1.9,1.2,3),.3,rot((1,0,0),-52)),.2),R,(x,0,z))
LH,LK,LA=(7.6,93,0),(8.4,51,1.5),(8.8,9,-1.5)
RH,RK,RA=(-7.6,93,0),(-10.4,52,8.0),(-12.6,9,6.5)
sl,bl=shoe(LA,8); sr,br=shoe(RA,-20)
G['trousers']=(union(1.5,leg(LH,LK,LA),leg(RH,RK,RA)),(-24,6,-14),(22,101,18),.55,6500,'dark')
G['shoes']=(union(0,sl,sr),(-32,-1,-13),(26,18,31),.4,4200,'bronze')
G['buckles']=(union(0,bl,br),(-32,3,0),(26,15,24),.3,900,'gold')

# ---------------------------------------------------------------- coat
RINGS=[(50,17.6,14.6,-1.2),(70,17.0,13.8,-.8),(88,16.0,12.6,-.2),(97,14.9,11.6,.1),(106,12.9,10.0,.3),(113,12.2,9.4,.5),(121,13.4,10.0,.9),(130,16.0,11.2,1.6),(137,17.6,11.6,1.7),(143,17.4,10.2,.7),(148,13.6,8.2,0),(153,7.0,6.6,0)]
skin=loft(RINGS,2.25,1.)
opening=PchipInterpolator([50,70,84,92,100,107,113,118,126,136,145,150,154],[30,22,14.5,9.5,5.2,1.9,.35,1.2,3.3,5.3,6.8,7.2,7.2])
def front(x,y,z): return np.maximum(np.abs(x)-opening(np.clip(y,50,154)),-1.5-z)      # below 0: where the coat is open
def hem(x,y,z):                                                                       # rounded cutaway into two tails
    return np.interp(z,[-14,-6,0,8,13],[52,56,72,88,93])-y
shell=both(grow(skin,1.0),lambda x,y,z:-(skin(x,y,z)+1.3),.4)
coat=both(shell,hem,1.0); coat=both(coat,lambda x,y,z:-front(x,y,z),.8)
vent=lambda x,y,z:np.maximum(np.maximum(np.abs(x)-.55,z+3),y-92)
coat=cut(coat,vent,.5)
# folds in the tails, and a waist seam
coat0=coat
coat=lambda x,y,z:coat0(x,y,z)-.75*np.sin(np.arctan2(x,-z)*13)*np.clip((92-y)/25,0,1)*(z<4)*np.clip((5-z)/4,0,1)
seam=lambda x,y,z:np.exp(-((y-(108-.12*np.minimum(z,0)))/.55)**2)*.45
coat1=coat; coat=lambda x,y,z:coat1(x,y,z)+seam(x,y,z)
def lapel(x,y,z):
    a=np.abs(x); o=opening(np.clip(y,50,154)); w=np.interp(y,[113,116,128,139.4,139.6,142,142.2,151],[0,.9,5.2,8.6,8.6,5.2,6.2,4.4])
    return np.maximum(np.maximum(a-o-w,o-a-.2),np.maximum(113.5-y,-z-2))
lap=both(both(grow(skin,2.1),lambda x,y,z:-(skin(x,y,z)+.2),.3),lapel,.55)
collar=both(both(grow(loft([(143,14,8.6,-.6),(149,10.2,8.0,-.9),(156,7.9,7.6,-.9)],2,.6),1.0),lambda x,y,z:-loft([(140,14,8.6,-.6),(149,9.6,7.4,-.9),(160,7.3,7.0,-.9)],2,.6)(x,y,z),.4),lambda x,y,z:np.maximum(z-3.2,146-y),.6)
pocket=both(both(grow(skin,2.0),lambda x,y,z:-(skin(x,y,z)+.2)),lambda x,y,z:np.maximum(np.abs(y-99.5-.12*(np.abs(x)-10))-1.5,np.abs(np.abs(x)-11.2)-3.6),.5)
G['coat']=(union(.4,coat,lap,collar,pocket),(-22,48,-19),(22,160,18),.5,11000,'bronze')
vest=both(grow(skin,-.3),lambda x,y,z:np.maximum(np.interp(np.abs(x),[0,3.2,9],[95.5,92.5,99])-y,y-147),.8)
vest=both(vest,lambda x,y,z:-z-3,.5); vest=cut(vest,lambda x,y,z:np.maximum(np.abs(x)-.22,3-z),.35)
shirtV=lambda x,y,z:np.maximum(np.abs(x)-np.interp(y,[121,147],[.2,7.4]),121-y)
vest=cut(vest,both(grow(skin,3),shirtV),.4)
G['waistcoat']=(vest,(-18,88,-6),(18,150,17),.45,2600,'dark')
shirt=both(both(grow(skin,-1.2),lambda x,y,z:np.maximum(118-y,-z)),lambda x,y,z:np.abs(x)-9,.5)
wings=[box((s*3.6,152.6,6.3),(3.2,3.6,.75),.6,rot((0,0,1),s*24)@rot((0,1,0),s*28)) for s in(-1,1)]
neckband=loft([(146,7.2,7.0,-.2),(152,6.5,6.5,.2),(157,6.1,6.2,.6)],2,.6)
cravat=[oval((0,148.6,9.6),(2.3,2.2,1.9))]+[oval((s*4.2,148.8+.3*s,9.0),(3.7,2.7,1.7),rot((0,0,1),s*12)) for s in(-1,1)]
cravat+=[curve([(s*.6,147,10,1.5),(s*1.4,141,11.6,2.0),(s*1.0,134,13.0,2.2),(s*.7,129,13.0,1.5)]) for s in(-1,1)]
G['linen']=(union(.4,shirt,neckband,*wings,*cravat),(-13,117,-9),(13,160,17),.4,3600,'bronze')

def onfront(x,y):                       # how far forward the coat is here
    z=np.linspace(0,20,400); f=skin(np.full_like(z,x),np.full_like(z,y),z); return z[np.argmax(f>0)]
buttons=[]
for y in (112.4,): buttons+=[oval((0,y,onfront(0,y)+1.6),(1.7,1.7,1.0))]
for y in (106,100.5): buttons+=[oval((0,y,onfront(0,y)+.2),(1.1,1.1,.8))]
for y in (108.5,): buttons+=[oval((s*4.2,y,-9.9),(1.4,1.4,1.0)) for s in(-1,1)]
# the sash: over the left shoulder, down to the right hip
sashd=lambda x,y:(x*.60+(y-131)*-.80)      # across it
def sash(x,y,z):
    d=(x*-.62+(y-130.5)*.785); w=np.abs(d)-3.6; off=skin(x,y,z)-(2.75+.35*np.cos(np.clip(d/3.6,-1,1)*np.pi*3)); inner=-(skin(x,y,z)+.0)
    return smax(smax(off,inner,.3),w,.5)
rosette=lambda x,y,z:oval((-9.6,120.4,onfront(-9.6,120.4)+3.2),(4.6,4.6,1.7))(x,y,z)-.45*np.cos(12*np.arctan2(y-120.4,x+9.6))
mx,my=9.8,130.2; mz=onfront(mx,my)+2.2
medal=[oval((mx,my-.8,mz),(4.0,4.0,1.2)),box((mx,my+4.8,mz-.1),(1.7,2.6,.6),.4)]
broc=[box((mx,my-1.6,mz+1.2),(.75,2.1,.8),.3)]+[oval((mx+d*1.5,my+(d==0)*1.0,mz+1.4),(1.25,1.2,1.1)) for d in(-1,0,1)]
G['gold']=(union(.25,sash,rosette,*buttons,*medal,*broc),(-21,92,-14),(21,152,22),.36,7500,'gold')

# ---------------------------------------------------------------- arms
def sleeve(sh,el,wr):
    s,e,w=map(np.array,(sh,el,wr)); d=(w-e)/np.linalg.norm(w-e); u=(e-s)/np.linalg.norm(e-s); inside=(d-u); inside/=np.linalg.norm(inside)
    f=union(2.5,limb([(*s,6.6),(*(s+(e-s)*.45),6.1),(*e,5.2)]),limb([(*e,5.2),(*(e+(w-e)*.4),5.0),(*w,4.5)]))
    n=np.cross(u,d); n/=np.linalg.norm(n)
    folds=[oval(e+inside*4.0+dd,(1.0,4.2,1.7),np.stack([(u if i<2 else d),n,inside],1)) for i,dd in enumerate((-u*5.4,-u*2.3,d*2.6,d*5.6))]
    f=union(1.8,f,*folds)
    end=lambda x,y,z:(x-w[0])*d[0]+(y-w[1])*d[1]+(z-w[2])*d[2]
    f=both(f,end,.6)
    cuff=both(limb([(*(w-d*7),5.6),(*(w+d*3),5.5)]),lambda x,y,z:np.maximum(end(x,y,z)-.3,-end(x,y,z)-6),.6)
    linen=both(limb([(*(w-d*3),4.3),(*(w+d*5),4.2)]),lambda x,y,z:np.maximum(end(x,y,z)-2.2,-end(x,y,z)-3),.5)
    linen=cut(linen,limb([(*(w+d*1.2),3.3),(*(w+d*6),3.3)]),.4)
    band=both(limb([(*(w-d*7),6.0),(*(w+d*3),5.9)]),lambda x,y,z:np.abs(end(x,y,z)+4.6)-.55,.3)
    return union(.5,f,cuff),linen,band,d
SL,EL,WL=(16.5,141.5,0),(38,150,5),(39,176,11)
SR,ER,WR=(-16.5,141.5,0),(-32,117,-1),(-27.5,134,21)
a1=sleeve(SL,EL,WL); a2=sleeve(SR,ER,WR)
G['sleeve_l']=(a1[0],(6,130,-10),(48,180,19),.5,3200,'bronze'); G['sleeve_r']=(a2[0],(-42,107,-10),(-6,152,28),.5,3200,'bronze')
G['cuffs']=(union(0,a1[1],a2[1]),(-36,126,3),(47,182,29),.36,1200,'dark')
G['bands']=(union(0,a1[2],a2[2]),(-36,122,-1),(47,178,27),.36,1000,'gold')

# ---------------------------------------------------------------- head, chin up
HC=np.array((0,184,3.)); HR=rot((1,0,0),-7)@rot((0,1,0),6)
H=lambda f:(lambda x,y,z:f(x-HC[0],y-HC[1],z-HC[2])); 
def head(f): return turned(H(f),HR,HC-np.array((0,14,0)))
face0=loft([(-23,3.6,3.8,7.6),(-20.5,6.4,6.4,6.0),(-17,8.0,8.6,4.4),(-13,9.4,10.4,2.6),(-8,11.2,11.4,1),(-4,12.4,12.2,.4),(1,13.1,13,0),(7,13,13.4,0),(13,12.6,13,0),(18,9.6,10,0)],2.15,3)
def face(x,y,z):
    a=np.abs(x); f=face0(x,y,z); t=np.clip(z/6,0,1); t=t*t*(3-2*t)   # t fades in from the ears: a hard edge there tears the jaw
    f=f-1.9*np.exp(-((a-7.6)**2+(y+3.8)**2)/16)*t          # cheekbones
    f=f+1.2*np.exp(-((a-8.4)**2+(y+11.5)**2)/16)*t         # hollow cheeks
    f=f+1.8*np.exp(-((a-5.4)**2/13+(y-.9)**2/7))*t         # eye sockets
    return f
parts=[face,oval((0,-21,11.0),(4.4,2.9,3.2)),
  curve([(0,4.6,12.2,1.7),(0,0,14.6,1.9),(0,-3.6,17.2,2.3),(0,-5.3,18.2,2.5)]),oval((-2.2,-5.6,15.6),(1.7,1.5,2.0)),oval((2.2,-5.6,15.6),(1.7,1.5,2.0))]
skinhead=union(1.6,*parts)
nostrils=[oval((s*1.5,-7.2,16.6),(.7,.6,1.1)) for s in(-1,1)]
for q in nostrils: skinhead=cut(skinhead,q,.5)
mouth=curve([(-5.2,-11.3,11.2,.45),(-2,-12.3,13.2,.55),(1.5,-12.2,13.4,.55),(4.8,-10.9,12.0,.5),(6.3,-9.7,10.6,.35)])
lip=oval((.2,-14.0,12.0),(3.9,1.25,1.7)); skinhead=cut(union(.9,skinhead,lip),mouth,.5)
brows=[curve([(-10.6,6.4,9.4,.7),(-8,8.2,11.6,1.25),(-4.6,7.2,13.4,1.3),(-2.0,5.6,14.0,.9)]),curve([(2.0,6.8,14.2,.9),(4.8,9.4,13.6,1.3),(8.0,9.8,11.8,1.25),(10.6,7.6,9.3,.7)])]
eyes=[oval((s*5.4,.7,9.6),(3.5,2.6,3.6)) for s in(-1,1)]
pupils=[both(torus((s*5.2+.3,.9,13.0),1.35,.28),lambda x,y,z:-z) for s in(-1,1)]+[oval((s*5.2+.3,.9,13.3),(.65,.65,.6)) for s in(-1,1)]
eyeball=union(0,*eyes)
for q in pupils: eyeball=cut(eyeball,q,.15)
lids=[]
for s in(-1,1):
    e=oval((s*5.4,.7,9.6),(3.95,3.1,4.1)); low=1.5 if s>0 else 1.15
    lids+=[both(e,lambda x,y,z,l=low:l-y,.3),both(e,lambda x,y,z:y+1.15,.3)]
ears=[]
for s in(-1,1):
    e=oval((s*13.6,-1.6,-.6),(1.9,5.2,3.3),rot((0,1,0),s*-24)); e=cut(e,oval((s*15.2,-1.2,.6),(1.4,3.5,1.9),rot((0,1,0),s*-24)),.7); ears.append(union(.6,e,oval((s*14.6,-1.9,1.3),(.8,1.5,.9))))
neck=loft([(-38,6.0,6.0,-2.6),(-30,5.4,5.6,-1.4),(-22,5.8,6.2,0),(-14,7.4,7.6,0)],2,1)
G['head']=(head(union(.7,union(1.8,skinhead,neck),*lids,*ears)),(-21,140,-17),(21,210,33),.34,9500,'bronze')
G['eyes']=(head(eyeball),(-13,172,3),(14,196,28),.2,1800,'bronze')
hairv=lambda x,y,z:np.minimum(1,1)*(oval((0,4.5,-4.6),(14.2,15.5,11.2))(x,y,z)-.35*np.sin((y+z*.6)*2.1))
burns=[union(1.,oval((s*12.5,6.2,2.2),(2.0,8.8,5.0)),oval((s*12.2,-3.5,3.6),(1.6,4.2,1.9))) for s in(-1,1)]
quiff=[curve([(9,12.6,8.6,1.6),(4,14.0,12.0,2.5),(-3,13.2,13.4,2.6),(-8.6,10.6,11.2,1.3)])]
stache=[curve([(s*.3,-8.4,17.0,1.1),(s*2.8,-9.6,16.6,1.75),(s*6.0,-10.6,14.8,1.55),(s*9.8,-11.0,12.6,1.15),(s*13.4,-9.4,11.8,.85),(s*14.8,-6.9,12.2,.65),(s*13.6,-5.6,12.8,.5)],40) for s in(-1,1)]
G['hair']=(head(union(.7,hairv,*burns,*quiff,*brows,*stache)),(-21,166,-21),(21,206,33),.32,6500,'dark')
brim0=loft([(-1.2,20.6,19.2,0),(1.2,20.8,19.4,0)],2,.9)
brim=lambda x,y,z:brim0(x,y-15.6-.0135*x*x+.004*z*z,z)
crown=loft([(13,13.9,14,0),(16,13.9,14,0),(26,13.3,13.4,0),(34,14.2,14.2,0),(41,15.6,15.4,0)],2,1.0)
top=oval((0,41.6,0),(13.4,1.6,13.2))
hatf=union(.9,brim,crown); hatf=cut(hatf,top,.5)
G['hat']=(head(hatf),(-25,190,-24),(25,234,30),.45,4200,'dark')
stem=curve([(10.5,17.5,10.4,.55),(13.6,26,10.2,.5),(15.2,37,9.6,.4)])
G['hatband']=(head(union(.3,both(loft([(14.5,14.5,14.6,0),(21.2,14.3,14.3,0)],2,.5),lambda x,y,z:15.8+.0135*x*x-.004*z*z-y,.2),stem,cut(box((0,19,14.6),(3.2,2.7,.9),.5),box((0,19,14.6),(1.9,1.4,3),.3),.2))),(-20,194,-19),(22,228,24),.34,2200,'gold')
def leaf(c,l,w,R):
    f=oval(c,(w,l,.85),R)
    def g(x,y,z):
        p=np.stack([x-c[0],y-c[1],z-c[2]],-1)@R; return f(x,y,z)+.22*np.exp(-(p[...,0]/.45)**2)
    return g
hl=[]
for i in range(6):
    s=1 if i%2==0 else -1; hl.append(leaf((13.0+i*.45+s*2.6,22.5+i*2.9,11.2),3.9,1.7,rot((0,0,1),-s*48)))
G['hatleaves']=(head(union(0,*hl)),(2,196,0),(28,232,26),.3,1500,'patina')

# ---------------------------------------------------------------- what they hold up
def hand_mesh(side,wrist,axis,palm,scale):
    """A closed hand from the MakeHuman body. axis: which way the forearm points; palm: which way the palm faces."""
    P,_,R=HANDS; h='l' if side>0 else 'r'
    rig=S.JOINTS; w=rig[f'hand_{h}']; f0=S.norm(rig[f'middle_01_{h}']-w); a0=rig[f'pinky_01_{h}']-rig[f'index_01_{h}']; a0=S.norm(a0-f0*(a0@f0)); p0=np.cross(a0,f0)*side
    f1=S.norm(np.array(axis,float)); p1=np.array(palm,float); p1=S.norm(p1-f1*(p1@f1)); a1=np.cross(f1,p1)*side
    M=np.stack([a1,p1,f1],1)@np.stack([a0,p0,f0],1).T
    mask=np.zeros(len(P),bool)
    d=(P-w)@f0; x=P[:,0]*side
    mask=(d>-.45)&(np.linalg.norm(P-w,axis=1)<2.4)&(x>0)
    fs=[f for g,f in S.F if g=='body' and all(mask[i] for i in f)]
    Q=((P-w)@M.T)*10*scale+np.array(wrist)
    # the middle of the grip
    grip=(sum(rig[f'{k}_02_{h}'] for k in('index','middle','ring','pinky'))/4+sum(rig[f'{k}_01_{h}'] for k in('index','middle','ring','pinky'))/4+sum(rig[f'{k}_03_{h}'] for k in('index','middle','ring','pinky'))/4)/3
    return Q,fs,((grip-w)@M.T)*10*scale+np.array(wrist),a1

S.V[:]=S.V  # the body the hands come from: an ordinary man's
def hands():
    global HANDS
    S.target('macrodetails/caucasian-male-young',1); S.target('macrodetails/universal-male-young-averagemuscle-averageweight',1)
    P0=dict(S.POSE)
    for f,a in dict(index=(58,76,40),middle=(62,78,42),ring=(66,78,42),pinky=(70,76,42)).items():
        for i,d in enumerate(a): P0[f'{f}_0{i+1}']=('curl',d)
    P0.update({'hand':('curl',0),'thumb_01':('hand',(.05,.8,.6)),'thumb_02':('hand',(.45,.6,.6)),'thumb_03':('hand',(.9,.25,.3))})
    HANDS=S.pose(P0)
hands()
dl,dr=a1[3],a2[3]
PL=hand_mesh(1,np.array(WL)+dl*3.2,dl+np.array((-.05,0,.12)),(-.55,-.1,.8),1.32)
PR=hand_mesh(-1,np.array(WR)+dr*3.2,dr*.8+np.array((.0,.15,.3)),(.75,-.2,.35),1.32)
gl,al=PL[2],PL[3]; gr,ar=PR[2],PR[3]
if __name__=='__main__': print('grips',gl,al,gr,ar)
# a sprig of thyme, upright whatever the hand does
def sprig(at):
    b=np.array(at,float); st=[(*(b+(1.0,-9,-1)),.75),(*b,.8),(*(b+(.6,14,.6)),.7),(*(b+(-.8,30,1.5)),.6),(*(b+(1.2,46,2.0)),.35)]
    out=[curve(st)]
    from scipy.interpolate import CubicSpline
    p=np.array(st)[:,:3]; c=CubicSpline(p[:,1],p)
    for i in range(9):
        y=b[1]+9+i*4.2; q=c(y); s=1 if i%2==0 else -1; k=1.12-.06*i
        for s in (-1,1):
            R=rot((0,1,0),(i%2)*70-35)@rot((0,0,1),-s*56); d=R@np.array((0,1.,0)); out.append(leaf(q+d*4.6*k,4.9*k,2.0*k,R))
    out.append(leaf(c(b[1]+46)+np.array((0,3.6,0)),4.2,1.8,rot((0,1,0),20)))
    return union(.35,*out)
G['sprig']=(sprig(gl),(20,160,-10),(62,252,34),.42,5000,'patina')
# the inspection glass: he watches what you eat
gdir=ar if ar[1]>0 else -ar; gdir=S.norm(gdir*.5+np.array((-.12,1,.05))); ring=gr+gdir*24.5
side_=S.norm(np.cross(gdir,(0,0,1.))); nrm=np.cross(side_,gdir); GR=np.stack([side_,gdir,nrm],1)
rim=turned(torus(ring,9.4,1.05),GR,ring)
G['glass_rim']=(union(.5,rim,limb([(*(gr+gdir*8.5),2.3),(*(gr+gdir*10),1.6),(*(gr+gdir*14.6),1.2)]),oval(gr-gdir*9.6,(2.1,2.1,2.1))),(-52,120,8),(-2,196,52),.36,3000,'gold')
G['glass_grip']=(limb([(*(gr-gdir*9),1.6),(*(gr+gdir*9),1.8)]),(-52,120,8),(-2,172,52),.36,700,'dark')

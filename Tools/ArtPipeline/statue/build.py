from common import *
from PIL import Image, ImageDraw
from scipy import ndimage, sparse
bpy.ops.wm.read_factory_settings(use_empty=True)
S.shape(); S.target('mouth/mouth-angles-up',.5); P,_,_=S.pose(S.POSE)
SUB=2
for sd,m in(('left',P[:13380,0]>1.5),('right',P[:13380,0]<-1.5)): print('sole',sd,P[:13380][m&(P[:13380,1]<-6.5),1].min())
body=mesh('body',up(P),[f for g,f in S.F if g=='body'],SUB)
eyes=mesh('eyes',up(P),[f for g,f in S.F if g in('helper-l-eye','helper-r-eye')],1)

# ---------------------------------------------------------------- muscles, painted as pillows on the front and the back
RES=64; X0,X1,Y0,Y1=-.5,6.,-9.,11.
def field(shapes, blur=.045):
    H=np.zeros((int((Y1-Y0)*RES),int((X1-X0)*RES)))
    for a,w,pts in shapes:
        im=Image.new('1',(H.shape[1],H.shape[0])); ImageDraw.Draw(im).polygon([((x-X0)*RES,(y-Y0)*RES) for x,y in smooth(pts)],fill=1)
        d=ndimage.distance_transform_edt(np.array(im))/RES
        t=np.clip(d/w,0,1); H=np.maximum(H,a*np.sqrt(1-(1-t)**2))
    return ndimage.gaussian_filter(H,blur*RES)
def smooth(p,n=3):                       # Chaikin: no corners
    p=np.array(p,float)
    for _ in range(n):
        q=np.roll(p,-1,0); p=np.stack([.8*p+.2*q,.2*p+.8*q],1).reshape(-1,2)
    return p
def oval(x,y,a,b,deg=0):
    t=np.linspace(0,2*np.pi,24,endpoint=False); c,s=np.cos(np.radians(deg)),np.sin(np.radians(deg)); u,v=a*np.cos(t),b*np.sin(t)
    return np.stack([x+c*u-s*v,y+s*u+c*v],1)
ARM_F=[(.14,.3,[(1.95,6.9),(2.6,7.12),(3.05,6.95),(3.2,6.45),(2.95,5.95),(2.68,6.2),(2.1,6.55)]),
  (.15,.25,[(3.12,6.7),(3.3,7.15),(3.8,7.4),(4.25,7.1),(4.35,6.85),(4.0,6.5),(3.4,6.38)]),
  (.10,.2,[(3.0,6.28),(3.4,6.3),(4.0,6.4),(4.6,6.55),(4.1,5.9),(3.4,5.6),(2.85,5.7)]),
  (.08,.2,[(4.55,7.0),(4.95,7.0),(4.95,7.6),(4.5,8.5),(4.1,9.0),(4.15,8.4),(4.45,7.6)]),
  (.08,.2,[(4.0,7.3),(4.45,7.05),(4.35,7.7),(4.05,8.4),(3.85,8.9),(3.8,8.4)])]
FRONT=ARM_F+[
  (.26,.42,[(.05,5.95),(.5,6.3),(1.2,6.42),(2.05,6.45),(2.62,6.12),(2.35,5.6),(1.95,5.1),(1.45,4.78),(.8,4.7),(.05,4.92)]),
  (.13,.14,[(.04,4.62),(.45,4.6),(.62,4.35),(.6,4.1),(.04,4.1)]),
  (.13,.14,[(.04,4.04),(.62,4.04),(.64,3.54),(.04,3.54)]),
  (.13,.14,[(.04,3.48),(.64,3.48),(.62,2.96),(.04,2.96)]),
  (.11,.14,[(.09,2.9),(.61,2.9),(.58,2.38),(.12,2.38)]),
  (.07,.2,[(.04,2.25),(.56,2.3),(.5,1.6),(.2,1.0),(.04,.9)]),
  (.10,.22,[(.76,3.55),(1.45,3.3),(1.62,2.6),(1.5,2.1),(1.0,1.75),(.72,2.3)]),
  (.09,.14,oval(1.62,4.55,.4,.17,28)),(.09,.14,oval(1.45,4.15,.4,.17,28)),(.09,.14,oval(1.25,3.76,.38,.16,28)),
  (.15,.32,[(1.15,.75),(1.6,.95),(1.98,.3),(2.05,-.8),(1.98,-2.1),(1.65,-2.3),(1.3,-.9)]),
  (.15,.26,[(1.15,-1.0),(1.5,-2.0),(1.62,-2.6),(1.45,-2.88),(1.1,-2.5),(.8,-1.7),(.85,-1.1)]),
  (.13,.24,[(2.1,.2),(2.5,-.6),(2.45,-1.8),(2.25,-2.6),(2.06,-2.3),(2.13,-.9)]),
  (.10,.2,oval(1.95,-3.02,.27,.3)),
  (.10,.24,[(1.3,-3.7),(1.75,-3.75),(2.05,-4.9),(2.15,-6.0),(1.7,-5.6),(1.2,-4.5)]),
  (.09,.2,[(2.2,-3.6),(2.75,-3.9),(2.85,-4.9),(2.65,-6.3),(2.45,-6.3),(2.18,-4.8)])]
BACK=[(.12,.3,[(.04,7.2),(.6,6.95),(1.5,6.75),(1.95,6.55),(.95,5.85),(.04,4.4)]),
  (.13,.25,[(1.1,5.9),(1.95,6.4),(2.4,6.1),(2.1,5.55),(1.2,5.3)]),
  (.14,.28,[(2.05,6.6),(2.6,7.05),(3.1,6.85),(3.15,6.25),(2.5,6.12)]),
  (.14,.4,[(.12,4.3),(.95,5.25),(2.0,5.42),(2.6,5.2),(2.3,4.4),(1.5,3.6),(.6,2.75),(.2,3.2)]),
  (.07,.18,[(.05,4.0),(.42,3.2),(.5,2.5),(.05,2.3)]),
  (.12,.2,[(2.95,6.3),(3.25,6.75),(4.1,6.75),(4.45,6.55),(3.6,6.3)]),
  (.12,.2,[(2.9,6.18),(3.6,6.2),(4.5,6.45),(4.0,5.9),(3.3,5.55)]),
  (.08,.22,[(4.45,7.0),(4.95,7.0),(4.95,7.7),(4.4,8.7),(4.1,9.0),(4.2,8.2)]),
  (.11,.3,[(.6,.3),(1.4,.35),(1.55,-2.3),(1.25,-2.7),(.75,-1.5)]),
  (.11,.3,[(1.5,.35),(2.35,.2),(2.45,-1.5),(2.0,-2.8),(1.68,-2.4)]),
  (.14,.28,[(1.3,-3.75),(1.95,-3.5),(2.05,-5.1),(1.8,-5.6),(1.25,-4.6)]),
  (.13,.28,[(2.08,-3.5),(2.65,-3.7),(2.85,-4.6),(2.5,-5.4),(2.1,-5.0)])]
HF,HB=field(FRONT),field(BACK)
def sample(H,x,y): return ndimage.map_coordinates(H,[(y-Y0)*RES,(x-X0)*RES],order=1,mode='nearest')
def step(t,a,b): t=np.clip((t-a)/(b-a),0,1); return t*t*(3-2*t)

v=get(body); n=normals(body)
x,y,z=v[:,0].copy(),v[:,2].copy(),-v[:,1].copy(); nz,ny=-n[:,1],n[:,2]
ax=np.abs(x)-np.where(x<0,np.interp(-y,[-.9,3,7.4],[0,.18,.3]),0)
headless=1-step(y,6.75,7.1)*(np.abs(x)<1.3)
h=(sample(HF,ax,y)*step(nz,0,.55)+sample(HB,ax,y)*step(-nz,0,.55))*headless
g=lambda cx,cy,r:np.exp(-((np.abs(x)-cx)**2+(y-cy)**2)/(2*r*r))
h+=.30*g(3.72,7.25,.32)*step(ny,-.1,.7)       # the peak of the biceps
h+=.14*g(3.5,5.75,.4)*step(-ny,-.1,.7)        # the triceps hangs
h+=.12*g(2.6,7.0,.42)*step(ny,-.1,.7)         # a round shoulder
v=v+n*h[:,None]
# a statue needs no nipples: smooth them away
e=np.empty(len(body.data.edges)*2,np.int32); body.data.edges.foreach_get('vertices',e); e=e.reshape(-1,2); m=len(v)
A=sparse.coo_matrix((np.ones(len(e)),(e[:,0],e[:,1])),(m,m)).tocsr(); A=A+A.T; D=np.asarray(A.sum(1)).ravel()[:,None]
k=(np.exp(-(np.hypot(ax-.9,y-4.95)/.26)**4)*(nz>0)+np.exp(-((y-1.86)/.24)**4)*(ax<2))[:,None]
for _ in range(60): v=v+k*.7*((A@v)/D-v)
put(body,v)

# ---------------------------------------------------------------- things worn: cut out of the skin with a clean edge, and lifted off it
def clip(o,f,lift,name,relax=0,inset=.06,taper=None):
    """The part of the surface where f(x, y, z) > 0, cut exactly along f = 0, lifted off the skin and closed at its edge."""
    me=o.data; me.calc_loop_triangles(); T=np.array([t.vertices[:] for t in me.loop_triangles]); v=get(o); n=normals(o)
    s=f(v[:,0],v[:,2],-v[:,1]); s=np.where(np.abs(s)<1e-5,1e-5,s); keep=(s[T]>0).any(1); T=T[keep]
    vv=[*v]; nn=[*n]; ss=[*s]; cut={}; tri=[]
    def mid(a,b):
        k=(min(a,b),max(a,b))
        if k not in cut:
            t=s[a]/(s[a]-s[b]); vv.append(v[a]+(v[b]-v[a])*t); q=n[a]+(n[b]-n[a])*t; nn.append(q/np.linalg.norm(q)); ss.append(0); cut[k]=len(vv)-1
        return cut[k]
    for t in T:
        p=[]
        for i in range(3):
            a,b=t[i],t[(i+1)%3]
            if s[a]>0: p.append(a)
            if (s[a]>0)!=(s[b]>0): p.append(mid(a,b))
        for i in range(1,len(p)-1): tri.append((p[0],p[i],p[i+1]))
    used,inv=np.unique(np.array(tri),return_inverse=True); tri=inv.reshape(-1,3); vv=np.array(vv)[used]; nn=np.array(nn)[used]; ss=np.array(ss)[used]
    m=len(vv); e=np.concatenate([tri[:,[0,1]],tri[:,[1,2]],tri[:,[2,0]]]); A=sparse.coo_matrix((np.ones(len(e)),(e[:,0],e[:,1])),(m,m)).tocsr(); A=((A+A.T)>0).astype(float); D=np.asarray(A.sum(1)).ravel()
    edge=ss==0; w=vv.copy()
    for _ in range(relax):                 # cloth: spans hollows instead of following them
        a=(A@w)/D[:,None]; w=np.where(edge[:,None],w,w+.6*(a-w)); q=((w-vv)*nn).sum(1); w=np.where((q<0)[:,None],w-nn*(q[:,None]),w)
    L=lift*(taper(ss) if taper else 1.); top=w+nn*(np.ones(m)*L)[:,None]
    ek={}; 
    for a,b in e: ek[(a,b)]=1
    faces=[tuple(t) for t in tri]; pts=[*top]; low={}
    if inset:
        for a,b in e:
            if edge[a] and edge[b] and (b,a) not in ek:
                for i in (a,b):
                    if i not in low: low[i]=len(pts); pts.append(vv[i]-nn[i]*inset)
                faces.append((b,a,low[a],low[b]))
    return mesh(name,np.array(pts),faces)
def trunks(x,y,z):
    b=step(-z,-.4,.5); a=np.abs(x); leg=(.47+np.maximum(a-.3,0)*.84)*(1-b)+(.42+np.maximum(a-.3,0)*.66)*b
    return np.minimum(1.88-.10*np.exp(-(a/.8)**2)*(1-b)-y,np.where(a<.1,2,y-leg+2*(1-step(a,.1,.2))))
def band(x,y,z): t=trunks(x,y,z); b=step(-z,-.4,.5); top=1.93-.10*np.exp(-(np.abs(x)/.8)**2)*(1-b)-y; return np.where(y<3,np.minimum(top,.2-top),-1)
from scipy.interpolate import PchipInterpolator
LINE=PchipInterpolator([-1.4,-.75,-.5,-.12,.0,.1,.22,.42,.75,1.1],[7.58,7.62,7.9,8.02,8.12,8.38,8.62,8.76,8.92,8.95])
def hair(x,y,z):
    a=np.abs(x); ear=(np.hypot((y-7.95)/.44,(z+.36)/.33)-1)*.35
    f=np.minimum(y-LINE(z)-.05*np.sin(np.clip(a/.6,0,1)*np.pi)**2*step(z,.3,.7),np.where(a>.45,ear,1))
    return np.where((y>7)&(a<1.2),f,-1)
tr=clip(body,trunks,.045,'trunks',relax=25); bd=clip(body,band,.085,'band',relax=6)
hr=clip(body,hair,.085,'hair',inset=.03,taper=lambda s:step(s,-.02,.22))
br=mat('bronze',(.55,.29,.08)); dk=mat('patina',(.10,.24,.19),.6,.2); hd=mat('dark',(.27,.13,.045),.5)
for o,k in((body,br),(eyes,br),(tr,dk),(bd,hd),(hr,hd)): o.data.materials.append(k)

if __name__=='__main__':
    shots({'f':(0,0,(0,1.2,0),19.8,.6),'q':(35,0,(0,1.2,0),19.8,.6),'b':(180,0,(0,1.2,0),19.8,.6),'t':(20,-12,(0,1.0,0),4.5,.9),'h':(20,3,(0,8.1,0),3.4,.7)},'b1',900)

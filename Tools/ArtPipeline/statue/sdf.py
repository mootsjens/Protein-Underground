"""Clay in numbers: signed distances that can be melted together, cut and turned into one smooth surface. Centimetres; x their left, y up, z front."""
import numpy as np
from scipy.interpolate import PchipInterpolator
from skimage import measure
length=lambda *a: np.sqrt(sum(b*b for b in a))
def smin(a,b,k):
    if k<=0: return np.minimum(a,b)
    h=np.clip(.5+.5*(b-a)/k,0,1); return b+(a-b)*h-k*h*(1-h)
def smax(a,b,k): return -smin(-a,-b,k)
def union(k,*f):
    def g(x,y,z):
        r=f[0](x,y,z)
        for q in f[1:]: r=smin(r,q(x,y,z),k)
        return r
    return g
def cut(a,b,k=0): return lambda x,y,z: smax(a(x,y,z),-b(x,y,z),k)
def both(a,b,k=0): return lambda x,y,z: smax(a(x,y,z),b(x,y,z),k)
def grow(a,r): return lambda x,y,z: a(x,y,z)-r
def oval(c,r,R=None):
    c=np.array(c,float); r=np.array(r,float)
    def f(x,y,z):
        p=np.stack([x-c[0],y-c[1],z-c[2]],-1)
        if R is not None: p=p@R
        k0=np.sqrt(((p/r)**2).sum(-1)); k1=np.sqrt(((p/(r*r))**2).sum(-1)); return k0*(k0-1)/np.maximum(k1,1e-6)
    return f
def box(c,h,r,R=None):
    c=np.array(c,float); h=np.array(h,float)-r
    def f(x,y,z):
        p=np.stack([x-c[0],y-c[1],z-c[2]],-1)
        if R is not None: p=p@R
        q=np.abs(p)-h; return np.sqrt((np.maximum(q,0)**2).sum(-1))+np.minimum(q.max(-1),0)-r
    return f
def limb(pts,k=0):
    """A chain of cones: (x, y, z, radius)."""
    pts=np.array(pts,float)
    def seg(a,b):
        d=b[:3]-a[:3]; L=d@d
        def f(x,y,z):
            t=np.clip(((x-a[0])*d[0]+(y-a[1])*d[1]+(z-a[2])*d[2])/L,0,1)
            return length(x-a[0]-t*d[0],y-a[1]-t*d[1],z-a[2]-t*d[2])-(a[3]+(b[3]-a[3])*t)
        return f
    return union(k,*[seg(a,b) for a,b in zip(pts,pts[1:])])
def curve(pts,n=24):
    """A smooth line through (x, y, z, radius)."""
    p=np.array(pts,float); t=np.concatenate([[0],np.cumsum(np.linalg.norm(np.diff(p[:,:3],axis=0),axis=1))])
    from scipy.interpolate import CubicSpline
    s=np.linspace(0,t[-1],n); q=CubicSpline(t,p[:,:3])(s); r=np.interp(s,t,p[:,3]); return limb(np.column_stack([q,r]))
def loft(rings,power=2,cap=1.):
    """Oval sections: (y, half width, half depth, z)."""
    r=np.array(rings,float); W,Dp,Z=[PchipInterpolator(r[:,0],r[:,i]) for i in (1,2,3)]; lo,hi=r[0,0],r[-1,0]
    def f(x,y,z):
        t=np.clip(y,lo,hi); w,d=W(t),Dp(t)
        e=(np.abs(x/w)**power+np.abs((z-Z(t))/d)**power)**(1/power); e=(e-1)*np.minimum(w,d)*np.where(e>1,1,1)
        return smax(e,np.maximum(lo-y,y-hi),cap)
    return f
def torus(c,R_,r,axis=2):
    def f(x,y,z):
        p=[x-c[0],y-c[1],z-c[2]]; a=p.pop(axis); return length(length(*p)-R_,a)-r
    return f
def turned(f,R,about):
    a=np.array(about,float)
    def g(x,y,z):
        p=np.stack([x-a[0],y-a[1],z-a[2]],-1)@R; return f(p[...,0]+a[0],p[...,1]+a[1],p[...,2]+a[2])
    return g
def surface(f,lo,hi,h):
    ax=[np.arange(a,b+h,h) for a,b in zip(lo,hi)]
    V=np.empty([len(a) for a in ax],np.float32)
    for i in range(0,len(ax[1]),24):
        g=np.meshgrid(ax[0],ax[1][i:i+24],ax[2],indexing='ij'); V[:,i:i+24]=f(*g)
    v,t,_,_=measure.marching_cubes(V,0,spacing=(h,)*3); v+=np.array(lo)
    # normals from the clay itself
    e=h*.6; n=np.stack([f(v[:,0]+e*(i==0),v[:,1]+e*(i==1),v[:,2]+e*(i==2))-f(v[:,0]-e*(i==0),v[:,1]-e*(i==1),v[:,2]-e*(i==2)) for i in range(3)],1)
    # marching cubes winds with the values; make sure outwards is outwards
    c=np.cross(v[t[:,1]]-v[t[:,0]],v[t[:,2]]-v[t[:,0]])
    if (c*n[t[:,0]]).sum()<0: t=t[:,::-1]
    return v,t

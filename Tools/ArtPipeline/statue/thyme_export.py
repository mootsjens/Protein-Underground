"""Thins Minister Thyme's statue and writes it in metres, feet at 0, front +z: bronze, dark bronze, gold, green."""
from thyme import *
from scipy import sparse
bpy.ops.wm.read_factory_settings(use_empty=True)
SCALE=.03; SHARE=float(os.environ.get('SHARE','.7')) if (os:=__import__('os')) else 1
def slope(f,v,e=.12):
    g=np.stack([f(v[:,0]+e*(i==0),v[:,1]+e*(i==1),v[:,2]+e*(i==2))-f(v[:,0]-e*(i==0),v[:,1]-e*(i==1),v[:,2]-e*(i==2)) for i in range(3)],1)/(2*e); l=np.linalg.norm(g,axis=1,keepdims=True); return g,l
def relax(f,v,t,n=6):
    """Evens out the steps of the grid, then puts every point back on the clay."""
    e=np.concatenate([t[:,[0,1]],t[:,[1,2]],t[:,[2,0]]]); m=len(v); A=sparse.coo_matrix((np.ones(len(e)),(e[:,0],e[:,1])),(m,m)).tocsr(); A=((A+A.T)>0).astype(float); D=np.asarray(A.sum(1)).ravel()[:,None]
    for _ in range(n):
        v=v+.6*((A@v)/D-v)
        for _ in range(2):
            g,l=slope(f,v); d=f(*v.T)[:,None]/np.maximum(l,.35); v=v-np.clip(d,-.3,.3)*g/np.maximum(l,.35)
    return v
ORDER=['bronze','dark','gold','patina']; out={k:[] for k in ORDER}; total=0
def thin(name,v,t,n):
    o=mesh(name,v,[tuple(q) for q in t]); d=o.modifiers.new('d','DECIMATE'); d.ratio=min(1,n/len(t)); tr=o.modifiers.new('t','TRIANGULATE')
    me=bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); o.modifiers.clear(); o.data=me; v=get(o); me.calc_loop_triangles(); t=np.array([q.vertices[:] for q in me.loop_triangles]); return o,v,t
for k,(f,lo,hi,h,n,m) in G.items():
    v,t=surface(f,lo,hi,h*(.8 if m in('gold','patina') else 1)); v=relax(f,v,t)
    o,v,t=thin(k,v,t,n*SHARE); g,l=slope(f,v,.2); nr=g/np.maximum(l,1e-6)
    own=normals(o); own*=np.sign((own*nr).sum(1).mean() or 1); bad=(own*nr).sum(1)<.3; nr[bad]=own[bad]   # hollow or razor-thin places
    c=np.cross(v[t[:,1]]-v[t[:,0]],v[t[:,2]]-v[t[:,0]]); w=(c*nr[t].sum(1)).sum(1)<0; t[w]=t[w][:,::-1]
    out[m].append((v,nr,t)); total+=len(t); print(k,len(t),'bad',int(bad.sum()))
for nm,(Q,fs,_,_) in (('hand_l',PL),('hand_r',PR)):
    o=mesh(nm,Q,fs,2); q=o.data; q.calc_loop_triangles(); hv,hn=get(o),normals(o); T=np.array([x.vertices[:] for x in q.loop_triangles])
    o,v,t=thin(nm,hv,T,4200*SHARE)
    from scipy.spatial import cKDTree
    nr=hn[cKDTree(hv).query(v)[1]]; c=np.cross(v[t[:,1]]-v[t[:,0]],v[t[:,2]]-v[t[:,0]]); print(nm,len(t),'outwards',((c*nr[t].sum(1)).sum(1)>0).mean(),((v-v.mean(0))*nr).sum(1).mean()); out['bronze'].append((v,nr,t)); total+=len(t)
print('triangles',total)
L=["# Minister Thyme's statue. Made by Tools/ArtPipeline/statue. Hands: MakeHuman (CC0 1.0).",'mtllib ThymeStatue.mtl']; b=1
for m in ORDER:
    L.append('usemtl '+m)
    for v,n,t in out[m]:
        L+=['v %.4f %.4f %.4f'%tuple(p) for p in v*SCALE]; L+=['vn %.3f %.3f %.3f'%tuple(p) for p in n]; L+=['f '+' '.join(f'{i+b}//{i+b}' for i in q) for q in t]; b+=len(v)
open('ThymeStatue.obj','w').write('\n'.join(L)+'\n')
open('ThymeStatue.mtl','w').write('# Only the names count: without this file Unity makes one submesh of the four. The game has its own materials (Ministry.cs).\n'+''.join(f'newmtl {m}\n' for m in ORDER))
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.wm.obj_import(filepath='ThymeStatue.obj')
C={'bronze':(.50,.25,.07),'dark':(.22,.10,.04),'gold':(.85,.50,.08),'patina':(.12,.36,.14)}
for o in bpy.context.scene.objects:
    v=get(o); print(v.min(0),v.max(0)); put(o,v)
    for i,q in enumerate(o.data.materials): o.data.materials[i]=mat('x',C[q.name.split('.')[0]],.4,.4)
CLIP[0]=-200; s=SCALE; c=lambda x,y,z=0:(x*s,y*s,z*s)
V={'a':{'f':(0,0,c(0,125),260*s,.5),'q':(40,0,c(0,125),260*s,.5),'sd':(90,0,c(0,90),130*s,.7),'q2':(-50,0,c(0,90),130*s,.7),'md':(10,0,c(6,128),40*s,.8)}}
for k in V: shots(V[k],'t'+k,900)

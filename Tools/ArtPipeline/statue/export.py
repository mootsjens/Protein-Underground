"""Joins, thins and writes the statue in metres, feet at 0, front +z."""
from build import *
M={}
for o in (body,eyes,tr,bd,hr):
    k=o.data.materials[0].name; M.setdefault(k,[]).append(o)
NORM={}; total=0
SCALE=.165; low=get(body)[:,2].min()
budget={'body':34000,'eyes':300,'trunks':1800,'band':900,'hair':1500}
for o in (body,eyes,tr,bd,hr):
    bpy.context.view_layer.objects.active=o
    t=o.modifiers.new('t','TRIANGULATE'); d=o.modifiers.new('d','DECIMATE'); o.data.calc_loop_triangles(); d.ratio=min(1,budget[o.name]/len(o.data.loop_triangles))
    if o.name=='body':                     # the face and the hands keep their detail
        q=get(o); w=np.maximum(step(q[:,2],6.9,7.3)*(np.abs(q[:,0])<1.1),step(q[:,2],8.8,9.2)); vg=o.vertex_groups.new(name='k')
        for i in range(len(q)): vg.add([i],float(1-.35*w[i]),'REPLACE')
        d.vertex_group='k'; d.vertex_group_factor=1
    hv,hn=get(o),normals(o)
    me=bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); nm=o.name; o.modifiers.clear(); o.data=me
    v=get(o); 
    if nm in('body','hair','eyes'):        # shaded like the full sculpture, so the thinning doesn't show
        from scipy.spatial import cKDTree
        dd,ii=cKDTree(hv).query(v,k=4); own=normals(o); q=hn[ii]; ww=(1/(dd+1e-4))[:,:,None]*((q*own[:,None]).sum(2,keepdims=True)>.2)
        q=(q*ww).sum(1)+own*1e-3; NORM[nm]=q/np.linalg.norm(q,axis=1,keepdims=True)
    if nm=='trunks' or nm=='band': o.data.set_sharp_from_angle(angle=math.radians(50))
    print(nm,len(me.polygons)); total+=len(me.polygons)
print('triangles',total)
lines=['# The crew\'s statue. Made by Tools/ArtPipeline/statue. Body: MakeHuman (CC0 1.0).','mtllib CrewStatue.mtl']; nv=nn=0; order=['bronze','patina','dark']
for k in order:
    lines.append(f'usemtl {k}')
    for o in M[k]:
        me=o.data; v=get(o); v=np.stack([v[:,0],v[:,2]-low,-v[:,1]],1)*SCALE
        cn=np.empty(len(me.loops)*3,np.float32); me.corner_normals.foreach_get('vector',cn); cn=cn.reshape(-1,3); cn=NORM[o.name][[l.vertex_index for l in me.loops]] if o.name in NORM else cn; cn=np.stack([cn[:,0],cn[:,2],-cn[:,1]],1).round(3)
        u,inv=np.unique(cn,axis=0,return_inverse=True); inv=inv.ravel()
        lines+=[f'v {a:.4f} {b:.4f} {c:.4f}' for a,b,c in v]+[f'vn {a:.3f} {b:.3f} {c:.3f}' for a,b,c in u]
        for p in me.polygons: lines.append('f '+' '.join(f'{me.loops[l].vertex_index+1+nv}//{inv[l]+1+nn}' for l in p.loop_indices))
        nv+=len(v); nn+=len(u)
open('CrewStatue.obj','w').write('\n'.join(lines)+'\n')
open('CrewStatue.mtl','w').write('# Only the names count: without this file Unity makes one submesh of the three. The game has its own materials (CrewStatue.cs).\n'+''.join(f'newmtl {k}\n' for k in order))
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.wm.obj_import(filepath='CrewStatue.obj'); 
for o in bpy.context.scene.objects:
    v=get(o); print(o.name,v.min(0),v.max(0)); put(o,v)
    for m in o.data.materials:
        b=m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value={'bronze':(.55,.29,.08,1),'patina':(.10,.24,.19,1),'dark':(.27,.13,.045,1)}[m.name.split('.')[0]]; b.inputs['Metallic'].default_value=.3; b.inputs['Roughness'].default_value=.45
CLIP[0]=1
s=SCALE; c=lambda y,x=0:(x*s,(y+8.09)*s,0)
shots({'f':(0,0,c(1.2),19.8*s,.6),'q':(35,0,c(1.2),19.8*s,.6),'b':(180,0,c(1.2),19.8*s,.6),'t':(20,-8,c(1),4.5*s,.7),'h':(20,3,c(8.1),3.4*s,.7),'x':(-30,10,c(9.3,3.3),4*s,.7)},'e1',900)

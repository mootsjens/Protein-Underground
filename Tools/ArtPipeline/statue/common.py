
import numpy as np, bpy, math
import sculpt as S
def mesh(name, v, faces, sub=0):
    used=sorted({i for f in faces for i in f}); m={o:n for n,o in enumerate(used)}
    me=bpy.data.meshes.new(name); me.from_pydata(v[used].tolist(),[],[[m[i] for i in f] for f in faces]); o=bpy.data.objects.new(name,me); bpy.context.scene.collection.objects.link(o)
    if sub:
        q=o.modifiers.new('s','SUBSURF'); q.levels=q.render_levels=sub
        me=bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); o.modifiers.clear(); o.data=me
    for p in o.data.polygons: p.use_smooth=True
    return o
def get(o):
    n=len(o.data.vertices); a=np.empty(n*3,np.float32); o.data.vertices.foreach_get('co',a); return a.reshape(n,3).astype(float)
def put(o,v): o.data.vertices.foreach_set('co',v.astype(np.float32).ravel()); o.data.update()
def normals(o):
    n=len(o.data.vertices); a=np.empty(n*3,np.float32); o.data.vertex_normals.foreach_get('vector',a); return a.reshape(n,3).astype(float)
def up(v): return np.stack([v[:,0],-v[:,2],v[:,1]],1)   # MakeHuman to Blender axes
def mat(name,c,rough=.45,metal=.35):
    mt=bpy.data.materials.new(name); mt.use_nodes=True; b=mt.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value=(*c,1); b.inputs['Roughness'].default_value=rough; b.inputs['Metallic'].default_value=metal; return mt
CLIP=[50]
def shots(views,out,size=640,samples=10,sun=(50,35)):
    """name: (yaw, pitch, centre xyz, height of the picture), orthographic, in decimetres"""
    from mathutils import Vector
    s=bpy.context.scene; s.render.engine='CYCLES'; s.cycles.samples=samples; s.cycles.use_denoising=True; s.view_settings.view_transform='Standard'
    s.render.resolution_y=size
    w=bpy.data.worlds.new('w'); s.world=w; w.use_nodes=True; b=w.node_tree.nodes['Background']; b.inputs[0].default_value=(.55,.68,.85,1); b.inputs[1].default_value=.45
    l=bpy.data.lights.new('sun','SUN'); l.energy=3.2; l.angle=.05; lo=bpy.data.objects.new('sun',l); s.collection.objects.link(lo)
    cam=bpy.data.cameras.new('c'); cam.type='ORTHO'; cam.clip_end=900; cam.clip_start=max(1,CLIP[0]); co=bpy.data.objects.new('c',cam); s.collection.objects.link(co); s.camera=co
    fs=[]
    for name,(yaw,pitch,c,h,asp) in views.items():
        s.render.resolution_x=int(size*asp); cam.ortho_scale=h*max(1,asp)
        a=math.radians(yaw); p=math.radians(pitch); t=Vector((c[0],-c[2],c[1])); d=Vector((math.sin(a)*math.cos(p),-math.cos(a)*math.cos(p),math.sin(p)))
        co.location=t+d*300 if CLIP[0]<0 else t+d*60; co.rotation_euler=(-d).to_track_quat('-Z','Y').to_euler()
        lo.rotation_euler=(math.radians(sun[0]),0,a+math.radians(sun[1]))
        s.render.filepath=f'{out}_{name}.png'; bpy.ops.render.render(write_still=True); fs.append(s.render.filepath)
    from PIL import Image
    im=[Image.open(f).convert('RGB') for f in fs]; o=Image.new('RGB',(sum(i.width for i in im),size)); x=0
    for i in im: o.paste(i,(x,0)); x+=i.width
    o.save(out+'.png')

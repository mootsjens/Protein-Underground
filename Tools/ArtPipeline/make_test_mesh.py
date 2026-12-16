"""
Makes a fake "image-to-3D" model to test optimize_model.py on: a crate of about 200,000 triangles with lumpy noise, a
painted texture, a few floating specks and an odd size and rotation, exported as a GLB with a sidecar json.

    blender -b --factory-startup -P Tools/ArtPipeline/make_test_mesh.py -- Art/Source/_PipelineTest
"""

import json
import math
import os
import sys

import bpy

out_dir = os.path.abspath(sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else "Art/Source/_PipelineTest")
os.makedirs(out_dir, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)

# The body: a cube with UVs, subdivided to ~200k triangles, then lumpy like a generated mesh.
bpy.ops.mesh.primitive_cube_add(size=2.0)
crate = bpy.context.active_object
crate.name = "crate"
crate.scale = (1.3, 0.9, 0.8)
bpy.ops.object.transform_apply(scale=True)
sub = crate.modifiers.new("Sub", "SUBSURF")
sub.subdivision_type = "SIMPLE"
sub.levels = sub.render_levels = 7
bpy.ops.object.modifier_apply(modifier=sub.name)
noise = bpy.data.textures.new("Lumps", "CLOUDS")
noise.noise_scale = 0.15
disp = crate.modifiers.new("Disp", "DISPLACE")
disp.texture = noise
disp.strength = 0.03
disp.mid_level = 0.5
bpy.ops.object.modifier_apply(modifier=disp.name)

# A painted texture: wooden planks with a green "TOFU" band, so a bad bake shows.
size = 512
image = bpy.data.images.new("crate_albedo", width=size, height=size, alpha=False)
pixels = []
for y in range(size):
    for x in range(size):
        plank = (y // 48) % 2
        grain = 0.04 * math.sin(x * 0.11 + y * 0.03)
        r, g, b = (0.62 + grain, 0.43 + grain, 0.24) if plank else (0.52 + grain, 0.35 + grain, 0.19)
        if 220 < y < 290:
            r, g, b = 0.35, 0.7, 0.3
        pixels += (r, g, b, 1.0)
image.pixels.foreach_set(pixels)
image.filepath_raw = os.path.join(out_dir, "crate_albedo.png")
image.file_format = "PNG"
image.save()
mat = bpy.data.materials.new("crate_mat")
mat.use_nodes = True
tex = mat.node_tree.nodes.new("ShaderNodeTexImage")
tex.image = image
mat.node_tree.links.new(tex.outputs["Color"], mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"])
crate.data.materials.append(mat)

# Floating specks the generator "left behind".
for i in range(5):
    bpy.ops.mesh.primitive_ico_sphere_add(radius=0.01, subdivisions=1, location=(1.5 + i * 0.05, 0.2 * i, 0.3))

# Random import size and rotation: 37x too big and turned.
for o in bpy.context.scene.objects:
    o.select_set(True)
bpy.context.view_layer.objects.active = crate
bpy.ops.object.join()
crate.scale = (37.0, 37.0, 37.0)
crate.rotation_euler = (0.0, 0.0, math.radians(90))

glb = os.path.join(out_dir, "crate_raw.glb")
bpy.ops.export_scene.gltf(filepath=glb, export_format="GLB", use_selection=False)
tris = sum(len(p.vertices) - 2 for p in crate.data.polygons)
with open(os.path.join(out_dir, "model.json"), "w", encoding="utf-8") as f:
    json.dump({"name": "PipelineTestCrate", "source": "crate_raw.glb", "category": "prop",
               "target_height": 0.6, "triangles": 1200, "rotate_z": -90}, f, indent=2)
print(f"[make_test_mesh] wrote {glb}: {tris} triangles")

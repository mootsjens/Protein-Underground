"""
Workbench retexture (run in Blender, headless) after Tools/ArtPipeline/optimize_model.py:

    blender -b --factory-startup -P Art/Source/Workbench/retexture_workbench.py

The source's own texture is dark and blotchy: the image-to-3D tool painted the boxes and tools that stood on the bench
into it, so the baked colour came out as a camouflage of black, grey and brown. This script keeps the optimised model
(Workbench_clean.blend: same mesh, same UVs, same LODs) and paints new textures onto its existing UVs:

- wood (planks along the length, with grain, seams and a little per-plank tint) on the top slab and the shelf boards;
- dark iron (with faint wear) on everything else: the legs, the rails and the middle posts.

It writes Assets/_Project/Art/Models/Workbench/Workbench_Albedo.png and Workbench_MetallicSmooth.png (red = metallic,
alpha = smoothness, so the iron catches a little light and the wood stays matte). The FBX is not touched.
"""
import json
import os
import sys

import bpy
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", "..", ".."))
CLEAN = os.path.join(HERE, "Workbench_clean.blend")
OUT = os.path.join(REPO, "Assets", "_Project", "Art", "Models", "Workbench")
SIZE = 1024
PREVIEW = "--preview" in sys.argv  # flat colours only, for checking which faces are wood

WOOD_LIGHT = (0.44, 0.23, 0.085)   # linear colours (the PNG is sRGB, so these look lighter there)
WOOD_DARK = (0.21, 0.095, 0.03)
IRON = (0.030, 0.031, 0.035)
IRON_WORN = (0.075, 0.075, 0.08)
RUST = (0.15, 0.06, 0.025)
PLANK = 0.12          # plank width in metres (across the bench)
TOP_FROM = 0.925      # normalised height above which everything is the wooden top
BOARD_BAND = 0.024    # normalised thickness band under each shelf top that is a board


def wood_faces(obj):
    """Indices of the faces that are wood: the top slab, and the shelf boards (the flat Keep_ boxes from the prep)."""
    with open(os.path.join(HERE, "shelves.json")) as f:
        shelves = json.load(f)
    me = obj.data
    xs = [v.co.x for v in me.vertices]
    ys = [v.co.y for v in me.vertices]
    zs = [v.co.z for v in me.vertices]
    mn = (min(xs), min(ys), min(zs))
    ext = (max(xs) - mn[0], max(ys) - mn[1], max(zs) - mn[2])
    x0, x1 = shelves["inner_x"]
    y0, y1 = shelves["inner_y"]
    wood = set()
    for p in me.polygons:
        hs = [(me.vertices[i].co.z - mn[2]) / ext[2] for i in p.vertices]
        us = [(me.vertices[i].co.x - mn[0]) / ext[0] for i in p.vertices]
        vs = [(me.vertices[i].co.y - mn[1]) / ext[1] for i in p.vertices]
        if min(hs) >= TOP_FROM:
            wood.add(p.index)
            continue
        for top in shelves["shelf_tops"]:
            if (min(hs) >= top - BOARD_BAND and max(hs) <= top + 0.004
                    and min(us) >= x0 - 0.012 and max(us) <= x1 + 0.012
                    and min(vs) >= y0 - 0.02 and max(vs) <= y1 + 0.02):
                wood.add(p.index)
                break
    return wood


def emit_material(name, build):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    emit = nt.nodes.new("ShaderNodeEmission")
    nt.links.new(emit.outputs["Emission"], out.inputs["Surface"])
    nt.links.new(build(nt), emit.inputs["Color"])
    return mat


def flat(colour):
    def build(nt):
        rgb = nt.nodes.new("ShaderNodeRGB")
        rgb.outputs[0].default_value = (*colour, 1.0)
        return rgb.outputs[0]
    return build


def ramp(nt, fac, stops):
    node = nt.nodes.new("ShaderNodeValToRGB")
    els = node.color_ramp.elements
    els[0].position, els[0].color = stops[0][0], (*stops[0][1], 1.0)
    els[1].position, els[1].color = stops[-1][0], (*stops[-1][1], 1.0)
    for pos, col in stops[1:-1]:
        e = els.new(pos)
        e.color = (*col, 1.0)
    nt.links.new(fac, node.inputs["Fac"])
    return node.outputs["Color"]


def wood(nt):
    coord = nt.nodes.new("ShaderNodeTexCoord").outputs["Object"]
    sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    nt.links.new(coord, sep.inputs[0])
    # Plank index across the bench (Y), and a per-plank shade from a 1D white noise of it.
    scale = nt.nodes.new("ShaderNodeMath"); scale.operation = "DIVIDE"; scale.inputs[1].default_value = PLANK
    nt.links.new(sep.outputs["Y"], scale.inputs[0])
    plank = nt.nodes.new("ShaderNodeMath"); plank.operation = "FLOOR"
    nt.links.new(scale.outputs[0], plank.inputs[0])
    white = nt.nodes.new("ShaderNodeTexWhiteNoise"); white.noise_dimensions = "1D"
    nt.links.new(plank.outputs[0], white.inputs["W"])
    # Grain: noise stretched along the planks (X), then a ramp from dark to light wood.
    mapping = nt.nodes.new("ShaderNodeMapping")
    mapping.inputs["Scale"].default_value = (1.5, 30.0, 30.0)
    nt.links.new(coord, mapping.inputs["Vector"])
    noise = nt.nodes.new("ShaderNodeTexNoise")
    noise.inputs["Scale"].default_value = 3.0
    noise.inputs["Detail"].default_value = 6.0
    noise.inputs["Distortion"].default_value = 0.6
    nt.links.new(mapping.outputs[0], noise.inputs["Vector"])
    grain = ramp(nt, noise.outputs["Fac"], [(0.3, WOOD_DARK), (0.55, WOOD_LIGHT), (0.75, WOOD_DARK)])
    # Plank tint: lighten or darken each plank a little.
    tint = nt.nodes.new("ShaderNodeMix"); tint.data_type = "RGBA"; tint.blend_type = "MULTIPLY"
    tint.inputs["Factor"].default_value = 1.0
    shade = ramp(nt, white.outputs["Value"], [(0.0, (0.82, 0.82, 0.82)), (1.0, (1.12, 1.1, 1.06))])
    nt.links.new(grain, tint.inputs[6]); nt.links.new(shade, tint.inputs[7])
    # Seams: a dark line where planks meet.
    frac = nt.nodes.new("ShaderNodeMath"); frac.operation = "FRACT"
    nt.links.new(scale.outputs[0], frac.inputs[0])
    ping = nt.nodes.new("ShaderNodeMath"); ping.operation = "PINGPONG"; ping.inputs[1].default_value = 0.5
    nt.links.new(frac.outputs[0], ping.inputs[0])
    seam = nt.nodes.new("ShaderNodeMath"); seam.operation = "LESS_THAN"; seam.inputs[1].default_value = 0.03
    nt.links.new(ping.outputs[0], seam.inputs[0])
    dark = nt.nodes.new("ShaderNodeMix"); dark.data_type = "RGBA"; dark.blend_type = "MIX"
    dark.inputs[7].default_value = (0.05, 0.025, 0.01, 1.0)
    nt.links.new(seam.outputs[0], dark.inputs["Factor"])
    nt.links.new(tint.outputs[2], dark.inputs[6])
    return dark.outputs[2]


def iron(nt):
    coord = nt.nodes.new("ShaderNodeTexCoord").outputs["Object"]
    wear = nt.nodes.new("ShaderNodeTexNoise")
    wear.inputs["Scale"].default_value = 14.0
    wear.inputs["Detail"].default_value = 8.0
    nt.links.new(coord, wear.inputs["Vector"])
    base = ramp(nt, wear.outputs["Fac"], [(0.35, IRON), (0.62, IRON_WORN)])
    rust = nt.nodes.new("ShaderNodeTexNoise")
    rust.inputs["Scale"].default_value = 40.0
    rust.inputs["Detail"].default_value = 4.0
    nt.links.new(coord, rust.inputs["Vector"])
    spots = nt.nodes.new("ShaderNodeMath"); spots.operation = "GREATER_THAN"; spots.inputs[1].default_value = 0.68
    nt.links.new(rust.outputs["Fac"], spots.inputs[0])
    mix = nt.nodes.new("ShaderNodeMix"); mix.data_type = "RGBA"
    mix.inputs[7].default_value = (*RUST, 1.0)
    nt.links.new(spots.outputs[0], mix.inputs["Factor"])
    nt.links.new(base, mix.inputs[6])
    return mix.outputs[2]


def bake(obj, wood_mat, iron_mat, wood_set, name):
    me = obj.data
    me.materials.clear()
    me.materials.append(wood_mat)
    me.materials.append(iron_mat)
    for p in me.polygons:
        p.material_index = 0 if p.index in wood_set else 1
    image = bpy.data.images.new(name, width=SIZE, height=SIZE, alpha=False)
    for mat in (wood_mat, iron_mat):
        tex = mat.node_tree.nodes.new("ShaderNodeTexImage")
        tex.image = image
        mat.node_tree.nodes.active = tex
    for o in bpy.context.scene.objects:
        o.select_set(o == obj)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.bake(type="EMIT", use_selected_to_active=False, margin=8)
    return image


def save(image, path, pixels=None):
    if pixels is not None:
        image.pixels.foreach_set(pixels.ravel())
    image.filepath_raw = path
    image.file_format = "PNG"
    image.save()
    print("saved", path)


def main():
    bpy.ops.wm.open_mainfile(filepath=CLEAN)
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = 1
    scene.render.bake.margin = 8
    lod0 = bpy.data.objects["Workbench_LOD0"]
    for o in scene.objects:
        o.hide_render = o != lod0
    wood_set = wood_faces(lod0)
    print(f"wood faces: {len(wood_set)} of {len(lod0.data.polygons)}")

    if PREVIEW:
        # Flat colours, rendered from three sides, to check which faces count as wood.
        out_dir = sys.argv[sys.argv.index("--preview") + 1]
        w = bpy.data.materials.new("PW"); w.diffuse_color = (*WOOD_LIGHT, 1)
        i = bpy.data.materials.new("PI"); i.diffuse_color = (0.15, 0.15, 0.18, 1)
        me = lod0.data
        me.materials.clear(); me.materials.append(w); me.materials.append(i)
        for p in me.polygons:
            p.material_index = 0 if p.index in wood_set else 1
        scene.render.engine = "BLENDER_WORKBENCH"
        scene.display.shading.color_type = "MATERIAL"
        scene.render.resolution_x, scene.render.resolution_y = 640, 480
        cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
        scene.collection.objects.link(cam)
        scene.camera = cam
        from mathutils import Vector
        centre = Vector((0, 0, 0.5))
        for name, d in (("front", (0, -1, 0.35)), ("back", (0, 1, 0.35)), ("q", (-0.7, -1, 0.8))):
            cam.location = centre + Vector(d).normalized() * 3.2
            cam.rotation_euler = (centre - cam.location).to_track_quat("-Z", "Y").to_euler()
            scene.render.filepath = os.path.join(out_dir, f"wbprev_{name}.png")
            bpy.ops.render.render(write_still=True)
        return

    albedo = bake(lod0, emit_material("Wood", wood), emit_material("Iron", iron), wood_set, "Workbench_Albedo")
    save(albedo, os.path.join(OUT, "Workbench_Albedo.png"))

    # Metallic (red) and smoothness (alpha) from a white-iron / black-wood mask.
    mask_img = bake(lod0, emit_material("WoodMask", flat((0, 0, 0))), emit_material("IronMask", flat((1, 1, 1))), wood_set, "mask")
    mask = np.array(mask_img.pixels[:], dtype=np.float32).reshape(SIZE, SIZE, 4)[:, :, 0]
    ms = np.zeros((SIZE, SIZE, 4), dtype=np.float32)
    ms[:, :, 0] = mask * 0.65                 # iron is fairly metallic, wood not at all
    ms[:, :, 1] = ms[:, :, 0]
    ms[:, :, 2] = ms[:, :, 0]
    ms[:, :, 3] = 0.18 + mask * 0.27          # wood matte (0.18), iron a little shine (0.45)
    out = bpy.data.images.new("Workbench_MetallicSmooth", width=SIZE, height=SIZE, alpha=True)
    out.colorspace_settings.name = "Non-Color"
    save(out, os.path.join(OUT, "Workbench_MetallicSmooth.png"), ms)


main()

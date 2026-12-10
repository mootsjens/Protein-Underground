"""
Protein Underground: make an image-to-3D model game-ready (run inside Blender, headless).

    blender -b --factory-startup -P Tools/ArtPipeline/optimize_model.py -- Art/Source/<Name>/model.json

The sidecar model.json (next to the source file) says what the model is:

    {
      "name": "Workbench",            // also the folder name in Assets/_Project/Art/Models/
      "source": "workbench_raw.glb",  // .glb .gltf .fbx .obj .blend, relative to the json
      "category": "furniture",        // prop | hero_prop | furniture | character | building (sets the defaults)
      "target_height": 1.0,           // metres, or "target_size": longest side in metres
      "triangles": 3000,              // optional: overrides the category budget
      "texture_size": 1024,           // optional: overrides the category default
      "bake": "auto",                 // auto (when the source has colour) | always | never
      "lods": true,                   // optional: overrides the category default
      "rotate_z": 0                   // optional: degrees, to turn the front towards -Y
    }

Steps: import, join, clean (merge by distance, loose bits, degenerate faces), decimate (Collapse) to the budget,
normals and smooth shading, new UVs and the colour baked from the original onto the low-poly mesh, scale to the target
size, origin at the bottom centre, LODs, then export an FBX (+ albedo PNG) to Assets/_Project/Art/Models/<Name>/, save
the clean .blend next to the source, and write a report (json and text) next to the FBX.
"""

import json
import math
import os
import sys
import time

import bmesh
import bpy
from mathutils import Matrix, Vector

CATEGORIES = {
    #             triangles  texture  lods
    "prop":       (1200,     512,     False),
    "hero_prop":  (3000,     1024,    False),
    "furniture":  (3000,     1024,    True),
    "character":  (8000,     2048,    False),
    "building":   (8000,     2048,    True),
}
LOD_RATIOS = (0.5, 0.2)
# Objects named Keep_... in the source (exact shapes a prep script added, like flat shelf boards) skip the clean-up and
# the decimation: they are moved and scaled with the model, then joined into it before the bake.
KEEP_PREFIX = "Keep_"


def log(message):
    print(f"[optimize_model] {message}", flush=True)


def triangles(obj):
    return sum(len(p.vertices) - 2 for p in obj.data.polygons)


def select_only(objs, active=None):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = active or (objs[0] if objs else None)


def import_source(path):
    ext = os.path.splitext(path)[1].lower()
    if ext in (".glb", ".gltf"):
        bpy.ops.import_scene.gltf(filepath=path)
    elif ext == ".fbx":
        bpy.ops.import_scene.fbx(filepath=path)
    elif ext == ".obj":
        bpy.ops.wm.obj_import(filepath=path)
    elif ext == ".blend":
        with bpy.data.libraries.load(path, link=False) as (src, dst):
            dst.objects = list(src.objects)
        for o in dst.objects:
            if o is not None:
                bpy.context.scene.collection.objects.link(o)
    else:
        raise SystemExit(f"Unsupported source type: {ext}")


def join_meshes(name):
    meshes = [o for o in bpy.context.scene.objects if o.type == "MESH" and not o.name.startswith(KEEP_PREFIX)]
    if not meshes:
        raise SystemExit("The source has no mesh.")
    select_only(meshes)
    bpy.ops.object.parent_clear(type="CLEAR_KEEP_TRANSFORM")
    keep = [o for o in bpy.context.scene.objects if o.type == "MESH" and o.name.startswith(KEEP_PREFIX)]
    for o in keep:
        o.parent = None
    for o in list(bpy.context.scene.objects):
        if o.type != "MESH":
            bpy.data.objects.remove(o, do_unlink=True)
    select_only(meshes)
    if len(meshes) > 1:
        bpy.ops.object.join()
    obj = bpy.context.view_layer.objects.active
    obj.name = name
    obj.data.name = name
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return obj


def size_of(obj):
    xs = [v.co.x for v in obj.data.vertices]
    ys = [v.co.y for v in obj.data.vertices]
    zs = [v.co.z for v in obj.data.vertices]
    return Vector((max(xs) - min(xs), max(ys) - min(ys), max(zs) - min(zs))), Vector((min(xs), min(ys), min(zs))), Vector((max(xs), max(ys), max(zs)))


def has_colour(obj):
    if obj.data.color_attributes:
        return True
    for slot in obj.material_slots:
        mat = slot.material
        if mat and mat.use_nodes and any(n.type == "TEX_IMAGE" and n.image for n in mat.node_tree.nodes):
            return True
    return False


def colour_from_attribute(obj):
    """Some tools (OBJ/PLY exports) give colour per vertex with no texture: wire it into the material so it can be baked."""
    if not obj.data.color_attributes:
        return
    if any(s.material and s.material.use_nodes and any(n.type == "TEX_IMAGE" for n in s.material.node_tree.nodes)
           for s in obj.material_slots):
        return
    mat = bpy.data.materials.new(f"{obj.name}_VertexColour")
    mat.use_nodes = True
    attr = mat.node_tree.nodes.new("ShaderNodeVertexColor")
    attr.layer_name = obj.data.color_attributes[0].name
    mat.node_tree.links.new(attr.outputs["Color"], mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"])
    obj.data.materials.clear()
    obj.data.materials.append(mat)


def clean(obj, merge_distance):
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    before = len(bm.verts)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=merge_distance)
    bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=merge_distance * 0.1)
    loose = [v for v in bm.verts if not v.link_faces]
    bmesh.ops.delete(bm, geom=loose, context="VERTS")
    # Tiny floating islands (specks the generator left around the model).
    bm.verts.ensure_lookup_table()
    seen, specks = set(), []
    total = len(bm.faces)
    for face in bm.faces:
        if face in seen:
            continue
        island, stack = [], [face]
        seen.add(face)
        while stack:
            f = stack.pop()
            island.append(f)
            for e in f.edges:
                for g in e.link_faces:
                    if g not in seen:
                        seen.add(g)
                        stack.append(g)
        if len(island) < max(8, total * 0.0005):
            specks.extend(island)
    if specks:
        bmesh.ops.delete(bm, geom=specks, context="FACES")
    bm.to_mesh(obj.data)
    bm.free()
    obj.data.update()
    log(f"clean: {before} -> {len(obj.data.vertices)} vertices, {len(specks)} speck faces removed")


def decimate(obj, budget):
    for _ in range(3):
        tris = triangles(obj)
        if tris <= budget * 1.05:
            break
        mod = obj.modifiers.new("Decimate", "DECIMATE")
        mod.decimate_type = "COLLAPSE"
        mod.ratio = max(0.0005, budget / tris)
        mod.use_collapse_triangulate = True
        select_only([obj])
        bpy.ops.object.modifier_apply(modifier=mod.name)
    log(f"decimate: {triangles(obj)} triangles (budget {budget})")


def normals(obj):
    select_only([obj])
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.object.mode_set(mode="OBJECT")
    try:
        bpy.ops.object.shade_smooth_by_angle(angle=math.radians(40))
    except Exception:  # older Blender
        bpy.ops.object.shade_smooth()


def bake_colour(high, low, size, image_path, extent):
    """New UVs on the low-poly mesh, then bake the original's colour onto them."""
    select_only([low])
    while low.data.uv_layers:
        low.data.uv_layers.remove(low.data.uv_layers[0])
    low.data.uv_layers.new(name="UVMap")
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.01)
    bpy.ops.object.mode_set(mode="OBJECT")

    image = bpy.data.images.new(f"{low.name}_Albedo", width=size, height=size, alpha=False)
    mat = bpy.data.materials.new(f"{low.name}_Mat")
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    tex = nodes.new("ShaderNodeTexImage")
    tex.image = image
    bsdf = nodes.get("Principled BSDF")
    mat.node_tree.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    nodes.active = tex
    low.data.materials.clear()
    low.data.materials.append(mat)

    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = 1
    scene.render.bake.use_selected_to_active = True
    scene.render.bake.cage_extrusion = extent * 0.02
    scene.render.bake.max_ray_distance = extent * 0.08
    scene.render.bake.margin = 8
    high.hide_render = False
    # A diffuse-colour bake reads black on metal: some tools export everything with Metallic 1. We want the albedo.
    for slot in high.material_slots:
        if slot.material and slot.material.use_nodes:
            for node in slot.material.node_tree.nodes:
                if node.type == "BSDF_PRINCIPLED":
                    metallic = node.inputs["Metallic"]
                    for link in list(metallic.links):
                        slot.material.node_tree.links.remove(link)
                    metallic.default_value = 0.0
    select_only([high, low], active=low)
    bpy.ops.object.bake(type="DIFFUSE", pass_filter={"COLOR"}, use_selected_to_active=True)
    image.filepath_raw = image_path
    image.file_format = "PNG"
    image.save()
    log(f"bake: {size}px colour baked to {os.path.basename(image_path)}")
    return image


def place(obj, cfg, keep=()):
    """Scale to the target size, front towards -Y (via rotate_z), origin at the bottom centre."""
    parts = [obj] + list(keep)
    if cfg.get("rotate_z"):
        # On the mesh data: glTF imports use quaternion rotation, where rotation_euler does nothing.
        for o in parts:
            o.data.transform(Matrix.Rotation(math.radians(cfg["rotate_z"]), 4, "Z"))
    # The size and origin count the Keep_ parts too: they can be the top of the model (a rebuilt bench top).
    bounds = [size_of(o) for o in parts]
    lo = Vector((min(b[1].x for b in bounds), min(b[1].y for b in bounds), min(b[1].z for b in bounds)))
    hi = Vector((max(b[2].x for b in bounds), max(b[2].y for b in bounds), max(b[2].z for b in bounds)))
    dims = hi - lo
    if cfg.get("target_height"):
        scale = cfg["target_height"] / max(dims.z, 1e-6)
    elif cfg.get("target_size"):
        scale = cfg["target_size"] / max(max(dims), 1e-6)
    else:
        scale = 1.0
    centre = Vector(((lo.x + hi.x) * 0.5, (lo.y + hi.y) * 0.5, lo.z))
    for o in parts:
        for v in o.data.vertices:
            v.co = (v.co - centre) * scale
        o.location = (0.0, 0.0, 0.0)
        o.data.update()
    return scale


def make_lods(obj):
    lods = [obj]
    base = triangles(obj)
    for i, ratio in enumerate(LOD_RATIOS, start=1):
        copy = obj.copy()
        copy.data = obj.data.copy()
        bpy.context.scene.collection.objects.link(copy)
        copy.name = f"{obj.name}_LOD{i}"
        decimate(copy, max(64, int(base * ratio)))
        lods.append(copy)
    obj.name = f"{obj.name}_LOD0"
    return lods


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if not argv:
        raise SystemExit("Usage: blender -b -P optimize_model.py -- <model.json>")
    config_path = os.path.abspath(argv[0])
    with open(config_path, encoding="utf-8") as f:
        cfg = json.load(f)
    start = time.time()
    src_dir = os.path.dirname(config_path)
    repo = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
    name = cfg["name"]
    budget, tex_size, lods_default = CATEGORIES.get(cfg.get("category", "prop"), CATEGORIES["prop"])
    budget = int(cfg.get("triangles", budget))
    tex_size = int(cfg.get("texture_size", tex_size))
    want_lods = bool(cfg.get("lods", lods_default))
    out_dir = os.path.join(repo, "Assets", "_Project", "Art", "Models", name)
    os.makedirs(out_dir, exist_ok=True)

    bpy.ops.wm.read_factory_settings(use_empty=True)
    import_source(os.path.join(src_dir, cfg["source"]))
    obj = join_meshes(name)
    keep = [o for o in bpy.context.scene.objects if o.type == "MESH" and o.name.startswith(KEEP_PREFIX)]
    dims_before, _, _ = size_of(obj)
    tris_before = triangles(obj)
    log(f"imported {cfg['source']}: {tris_before} triangles, size {tuple(round(d, 3) for d in dims_before)}")

    # Clean first (distances relative to the size), so specks don't count towards the size and origin; then into metres.
    clean(obj, merge_distance=max(dims_before) * 0.0005)
    place(obj, cfg, keep)

    bake_mode = cfg.get("bake", "auto")
    do_bake = bake_mode == "always" or (bake_mode == "auto" and has_colour(obj))
    high = None
    if do_bake:  # keep the original as the bake source
        high = obj.copy()
        high.data = obj.data.copy()
        high.name = f"{name}_High"
        bpy.context.scene.collection.objects.link(high)
        colour_from_attribute(high)
        for o in keep:  # the exact parts are bake sources too
            part = o.copy()
            part.data = o.data.copy()
            bpy.context.scene.collection.objects.link(part)
            select_only([high, part], active=high)
            bpy.ops.object.join()

    dims, _, _ = size_of(obj)
    extent = max(dims)
    decimate(obj, budget)
    normals(obj)
    if keep:
        select_only([obj] + keep, active=obj)
        bpy.ops.object.join()
        log(f"joined {len(keep)} exact part(s): {triangles(obj)} triangles")

    image_name = None
    if do_bake:
        image_name = f"{name}_Albedo.png"
        bake_colour(high, obj, tex_size, os.path.join(out_dir, image_name), extent)
        bpy.data.objects.remove(high, do_unlink=True)

    if not do_bake:  # no colour to keep: Unity gives it a palette material
        obj.data.materials.clear()
    lod_objs = make_lods(obj) if want_lods else [obj]

    clean_blend = os.path.join(src_dir, f"{name}_clean.blend")
    bpy.ops.wm.save_as_mainfile(filepath=clean_blend, copy=True)  # in the Blender convention: front towards -Y

    # The standard FBX axes put Blender -Y on Unity -Z. Turn half round so the front is on Unity +Z (transform.forward).
    for o in lod_objs:
        o.data.transform(Matrix.Rotation(math.pi, 4, "Z"))
    select_only(lod_objs)
    fbx_path = os.path.join(out_dir, f"{name}.fbx")
    bpy.ops.export_scene.fbx(
        filepath=fbx_path, use_selection=True, object_types={"MESH"}, apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
        use_mesh_modifiers=True, mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False,
        path_mode="STRIP", embed_textures=False)

    final_dims, _, _ = size_of(lod_objs[0])
    report = {
        "name": name,
        "source": cfg["source"],
        "category": cfg.get("category", "prop"),
        "triangles_before": tris_before,
        "triangles_after": [triangles(o) for o in lod_objs],
        "budget": budget,
        "size_before": [round(d, 4) for d in dims_before],
        "size_metres": [round(d, 3) for d in final_dims],
        "texture": f"{image_name} ({tex_size}px)" if image_name else "none (plain material)",
        "fbx": os.path.relpath(fbx_path, repo).replace("\\", "/"),
        "seconds": round(time.time() - start, 1),
        "blender": bpy.app.version_string,
    }
    with open(os.path.join(out_dir, f"{name}_report.json"), "w", encoding="utf-8") as f:
        json.dump(report, f, indent=2)
    log("done: " + json.dumps(report))


if __name__ == "__main__":
    main()

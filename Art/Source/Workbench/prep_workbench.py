"""
Workbench prep (run in Blender, headless) before Tools/ArtPipeline/optimize_model.py:

    blender -b --factory-startup -P Art/Source/Workbench/prep_workbench.py

The source (workbench_raw.fbx, an image-to-3D mesh) comes tilted about 20 degrees and turned about 54 degrees, at 1/100
scale, with the default Blender cube, camera and light exported alongside it, and with its shelves full of boxes and a
scale and a tape dispenser on the top. This script:

1. keeps only the bench mesh, stands it upright (the dominant flat faces become horizontal) and squares it up (smallest
   footprint), long side along X;
2. cuts away the clutter: everything above the underside of the top (the clutter and the scanned top itself, which was
   lumpy and full of holes), and everything inside the shelf bays (the boxes and the old, lumpy shelf boards), keeping
   the legs, the middle post and the rails;
3. adds a clean, flat top where the scanned one was, four clean, flat shelf boards and the middle posts (front and back) in a wood colour, so the shelves are empty and the game can put its own goods on them;
4. saves workbench_prepped.blend, which model.json feeds to the optimiser, and shelves.json with the shelf heights and
   inner extents (normalised 0..1 over the prepped bench), which the Unity setup uses for its prop anchors.
"""
import json
import math
import os

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, "workbench_raw.fbx")

# Measured on the squared-up source, normalised over its full size (clutter included). See the docstring.
TOP_SURFACE = 0.795          # the top of the bench top
SLAB_UNDERSIDE = 0.745
CLUTTER_ABOVE = 0.80
INNER_X = (0.055, 0.935)     # between the legs
POST_X, POST_HALF = 0.69, 0.022
INNER_Y = (0.035, 0.965)
SHELF_TOPS = (0.118, 0.300, 0.440, 0.590)   # bottom board (raised over the old one) and three shelves
BOARD = 0.016
BOARD_COLOUR = (0.30, 0.19, 0.10, 1.0)


def oriented_mesh():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=SRC)
    for o in list(bpy.data.objects):
        if o.name != "mesh_0" and o.type != "EMPTY":
            bpy.data.objects.remove(o)
    obj = bpy.data.objects["mesh_0"]
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.parent_clear(type="CLEAR_KEEP_TRANSFORM")
    for e in [x for x in bpy.data.objects if x.type == "EMPTY"]:
        bpy.data.objects.remove(e)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    me = obj.data
    n = len(me.polygons)
    nr = np.zeros(n * 3); me.polygons.foreach_get("normal", nr); nr = nr.reshape(-1, 3)
    ar = np.zeros(n); me.polygons.foreach_get("area", ar)
    w, v = np.linalg.eigh((nr * ar[:, None]).T @ nr)
    up = v[:, 2]
    for _ in range(3):
        d = nr @ up
        sel = np.abs(d) > 0.9
        up = (nr[sel] * np.sign(d[sel])[:, None] * ar[sel][:, None]).sum(0)
        up /= np.linalg.norm(up)
    if up[2] < 0:
        up = -up
    me.transform(Vector(up.tolist()).rotation_difference(Vector((0, 0, 1))).to_matrix().to_4x4())
    vs = verts(me)
    best = None
    for a in np.arange(0, 90, 0.25):
        t = math.radians(a)
        x = vs[:, 0] * math.cos(t) - vs[:, 1] * math.sin(t)
        y = vs[:, 0] * math.sin(t) + vs[:, 1] * math.cos(t)
        area = (np.percentile(x, 99.5) - np.percentile(x, 0.5)) * (np.percentile(y, 99.5) - np.percentile(y, 0.5))
        if best is None or area < best[0]:
            best = (area, a)
    me.transform(Matrix.Rotation(math.radians(best[1]), 4, "Z"))
    ext = verts(me).max(0) - verts(me).min(0)
    if ext[1] > ext[0]:
        me.transform(Matrix.Rotation(math.radians(90), 4, "Z"))
    me.update()
    return obj


def verts(me):
    vs = np.zeros(len(me.vertices) * 3)
    me.vertices.foreach_get("co", vs)
    return vs.reshape(-1, 3)


def cut_clutter(obj, mn, ext):
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    doomed = []
    for f in bm.faces:
        c = (Vector(f.calc_center_median()) - Vector(mn))
        u = (c.x / ext[0], c.y / ext[1], c.z / ext[2])
        if u[2] > SLAB_UNDERSIDE:  # the clutter on top, and the scanned top itself (lumpy, with holes): replaced by Keep_Top
            doomed.append(f)
            continue
        inside = (INNER_X[0] < u[0] < INNER_X[1] and INNER_Y[0] < u[1] < INNER_Y[1]
                  and SHELF_TOPS[0] - 0.012 < u[2] < SLAB_UNDERSIDE)
        if inside:
            doomed.append(f)
    before = len(bm.faces)
    bmesh.ops.delete(bm, geom=doomed, context="FACES")
    loose = [v for v in bm.verts if not v.link_faces]
    bmesh.ops.delete(bm, geom=loose, context="VERTS")
    bm.to_mesh(obj.data)
    bm.free()
    obj.data.update()
    print(f"[prep] cut {len(doomed)} of {before} faces")


def add_boards(obj, mn, ext):
    mat = bpy.data.materials.new("Workbench_Board")
    mat.use_nodes = True
    mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = BOARD_COLOUR
    # A separate object: the optimiser joins "Keep_" objects after decimating, so the flat boards stay exact.
    boards = bpy.data.objects.new("Keep_Boards", bpy.data.meshes.new("Keep_Boards"))
    bpy.context.scene.collection.objects.link(boards)
    boards.data.materials.append(mat)
    slot = 0
    bm = bmesh.new()
    for top in SHELF_TOPS:
        x0, x1 = mn[0] + INNER_X[0] * ext[0], mn[0] + INNER_X[1] * ext[0]
        y0, y1 = mn[1] + (INNER_Y[0] - 0.01) * ext[1], mn[1] + (INNER_Y[1] + 0.01) * ext[1]
        z1 = mn[2] + top * ext[2]
        z0 = z1 - BOARD * ext[2]
        res = bmesh.ops.create_cube(bm, size=1.0)
        cube = res["verts"]
        bmesh.ops.scale(bm, vec=(x1 - x0, y1 - y0, z1 - z0), verts=cube)
        bmesh.ops.translate(bm, vec=((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), verts=cube)
        for f in {f for v in cube for f in v.link_faces}:
            f.material_index = slot
    # The middle posts, front and back (the old ones were ragged once the boxes behind them went).
    for y in (INNER_Y[0] + 0.005, INNER_Y[1] - 0.005):
        x0, x1 = mn[0] + (POST_X - POST_HALF) * ext[0], mn[0] + (POST_X + POST_HALF) * ext[0]
        y0, y1 = mn[1] + (y - 0.03) * ext[1], mn[1] + (y + 0.03) * ext[1]
        z0, z1 = mn[2] + 0.02 * ext[2], mn[2] + SLAB_UNDERSIDE * ext[2]
        res = bmesh.ops.create_cube(bm, size=1.0)
        cube = res["verts"]
        bmesh.ops.scale(bm, vec=(x1 - x0, y1 - y0, z1 - z0), verts=cube)
        bmesh.ops.translate(bm, vec=((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), verts=cube)
        for f in {f for v in cube for f in v.link_faces}:
            f.material_index = slot
    bm.to_mesh(boards.data)
    bm.free()
    boards.data.update()


def add_top(mn, ext, top_xy):
    """A clean, flat bench top (a Keep_ box, so the optimiser keeps it exact) where the scanned one was."""
    (x0, x1), (y0, y1) = top_xy
    z0, z1 = mn[2] + SLAB_UNDERSIDE * ext[2], mn[2] + TOP_SURFACE * ext[2]
    top = bpy.data.objects.new("Keep_Top", bpy.data.meshes.new("Keep_Top"))
    bpy.context.scene.collection.objects.link(top)
    top.data.materials.append(bpy.data.materials["Workbench_Board"])
    bm = bmesh.new()
    cube = bmesh.ops.create_cube(bm, size=1.0)["verts"]
    bmesh.ops.scale(bm, vec=(x1 - x0, y1 - y0, z1 - z0), verts=cube)
    bmesh.ops.translate(bm, vec=((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), verts=cube)
    bm.to_mesh(top.data)
    bm.free()
    top.data.update()


def top_extent(obj, mn, ext):
    """The scanned top's footprint (x and y, ignoring stray specks), measured before it is cut away."""
    vs = verts(obj.data)
    band = vs[(vs[:, 2] - mn[2]) / ext[2] > SLAB_UNDERSIDE + 0.01]
    band = band[(band[:, 2] - mn[2]) / ext[2] < TOP_SURFACE]
    return ((float(np.percentile(band[:, 0], 0.5)), float(np.percentile(band[:, 0], 99.5))),
            (float(np.percentile(band[:, 1], 0.5)), float(np.percentile(band[:, 1], 99.5))))


def main():
    obj = oriented_mesh()
    # The source wires its texture alpha into the shader; Cycles then sees through it and the colour bake comes out black.
    for mat in obj.data.materials:
        if mat and mat.use_nodes:
            for link in list(mat.node_tree.links):
                if link.to_socket.name == "Alpha":
                    mat.node_tree.links.remove(link)
    vs = verts(obj.data)
    mn, ext = vs.min(0), vs.max(0) - vs.min(0)
    top_xy = top_extent(obj, mn, ext)
    cut_clutter(obj, mn, ext)
    add_boards(obj, mn, ext)
    add_top(mn, ext, top_xy)
    obj.name = "Workbench"
    # Shelf data, normalised over the prepped bench (its height now ends at the top surface).
    height = TOP_SURFACE
    shelves = {
        "note": "Normalised 0..1 over the bench's size in Blender axes (x length, y depth, z height). Written by prep_workbench.py.",
        "shelf_tops": [round(t / height, 4) for t in SHELF_TOPS],
        "shelf_clear_to": [round(t / height, 4) for t in (0.28, 0.42, 0.57, SLAB_UNDERSIDE)],
        "inner_x": list(INNER_X),
        "post_x": POST_X,
        "inner_y": list(INNER_Y),
    }
    with open(os.path.join(HERE, "shelves.json"), "w", encoding="utf-8") as f:
        json.dump(shelves, f, indent=2)
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "workbench_prepped.blend"))
    print("[prep] saved workbench_prepped.blend")


main()

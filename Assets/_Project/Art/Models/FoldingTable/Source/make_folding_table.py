"""Builds the folding packing table (0.1.17) and exports FoldingTable.fbx next to this folder.

Run headless:  blender --background --factory-startup --python make_folding_table.py
A typical white plastic folding table: a blow-moulded top with a rounded edge and a skirt underneath, on grey
steel tube legs that fold (two U-frames, cross bars, fold braces) with black rubber feet.
Units: 1 = 1 m. Pivot: bottom centre. The long side runs along Blender Y (Unity Z after export).
Objects: Top (plastic), Frame (steel), Feet (rubber), so Unity can give each its own material.
"""
import math
import os
import bpy
import bmesh
from mathutils import Vector, Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(os.path.dirname(HERE), "FoldingTable.fbx")

LENGTH = 1.52   # along Y
WIDTH = 0.76    # along X
TOP_Z = 0.74    # top surface height
TOP_T = 0.045   # top thickness
SKIRT = 0.035   # skirt depth under the edge
TUBE_R = 0.0125
SIDES = 8

bpy.ops.wm.read_factory_settings(use_empty=True)


def new_object(name, bm):
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    return obj


def rounded_slab(bm, sx, sy, z0, z1, radius, segments=4):
    """A slab with rounded corners in plan (sx by sy), from z0 to z1."""
    pts = []
    corners = [(sx / 2 - radius, sy / 2 - radius, 0), (-sx / 2 + radius, sy / 2 - radius, 90),
               (-sx / 2 + radius, -sy / 2 + radius, 180), (sx / 2 - radius, -sy / 2 + radius, 270)]
    for cx, cy, start in corners:
        for i in range(segments + 1):
            a = math.radians(start + 90 * i / segments)
            pts.append((cx + radius * math.cos(a), cy + radius * math.sin(a)))
    bottom = [bm.verts.new((x, y, z0)) for x, y in pts]
    top = [bm.verts.new((x, y, z1)) for x, y in pts]
    n = len(pts)
    bm.faces.new(list(reversed(bottom)))
    bm.faces.new(top)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((bottom[i], bottom[j], top[j], top[i]))


def tube(bm, a, b, r=TUBE_R, sides=SIDES, caps=True):
    a, b = Vector(a), Vector(b)
    axis = (b - a)
    length = axis.length
    d = axis.normalized()
    up = Vector((0, 0, 1)) if abs(d.z) < 0.9 else Vector((1, 0, 0))
    u = d.cross(up).normalized()
    v = d.cross(u).normalized()
    ring_a, ring_b = [], []
    for i in range(sides):
        t = 2 * math.pi * i / sides
        off = u * math.cos(t) * r + v * math.sin(t) * r
        ring_a.append(bm.verts.new(a + off))
        ring_b.append(bm.verts.new(b + off))
    for i in range(sides):
        j = (i + 1) % sides
        bm.faces.new((ring_a[i], ring_a[j], ring_b[j], ring_b[i]))
    if caps:
        bm.faces.new(list(reversed(ring_a)))
        bm.faces.new(ring_b)


# --- the top: a rounded slab with a lip, and a skirt and two ribs underneath
bm = bmesh.new()
rounded_slab(bm, WIDTH, LENGTH, TOP_Z - TOP_T, TOP_Z, 0.05, 5)
# a slightly raised rim around the edge, like a moulded table
rounded_slab(bm, WIDTH + 0.006, LENGTH + 0.006, TOP_Z - 0.012, TOP_Z + 0.004, 0.053, 5)
# skirt: four thin walls under the edge
wall = 0.012
z0, z1 = TOP_Z - TOP_T - SKIRT, TOP_Z - TOP_T
for sx, sy, cx, cy in [(WIDTH - 0.04, wall, 0, LENGTH / 2 - 0.03), (WIDTH - 0.04, wall, 0, -LENGTH / 2 + 0.03),
                       (wall, LENGTH - 0.06, WIDTH / 2 - 0.02, 0), (wall, LENGTH - 0.06, -WIDTH / 2 + 0.02, 0)]:
    geom = bmesh.ops.create_cube(bm, size=1.0)
    verts = geom["verts"]
    bmesh.ops.scale(bm, vec=(sx, sy, z1 - z0), verts=verts)
    bmesh.ops.translate(bm, vec=(cx, cy, (z0 + z1) / 2), verts=verts)
# moulded ribs across the underside
for y in (-0.36, 0.0, 0.36):
    geom = bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=(WIDTH - 0.06, 0.02, 0.02), verts=geom["verts"])
    bmesh.ops.translate(bm, vec=(0, y, TOP_Z - TOP_T - 0.01), verts=geom["verts"])
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0001)
top = new_object("Top", bm)

# --- the frame: two U-shaped leg frames, cross bars, rails and fold braces
bm = bmesh.new()
leg_y = LENGTH / 2 - 0.12
leg_x = WIDTH / 2 - 0.07
under = TOP_Z - TOP_T - 0.02
foot = 0.03
for sy in (-1, 1):
    y = sy * leg_y
    # the legs splay out a touch towards the ends
    y_foot = sy * (leg_y + 0.03)
    for sx in (-1, 1):
        tube(bm, (sx * leg_x, y_foot, foot), (sx * leg_x, y, under))
    tube(bm, (-leg_x, y, under), (leg_x, y, under))            # hinge bar under the top
    tube(bm, (-leg_x, y_foot * 0.995, 0.16), (leg_x, y_foot * 0.995, 0.16))  # low cross bar
    # fold brace: from the low cross bar up to the centre rail
    for sx in (-1, 1):
        tube(bm, (sx * (leg_x - 0.02), y_foot * 0.99, 0.17), (sx * (leg_x - 0.02), sy * 0.18, under), r=0.009)
# two long rails under the top, holding the hinges and braces
for sx in (-1, 1):
    tube(bm, (sx * (leg_x - 0.02), -leg_y - 0.04, under + 0.005), (sx * (leg_x - 0.02), leg_y + 0.04, under + 0.005), r=0.011)
# the little lock ring on each brace
for sy in (-1, 1):
    for sx in (-1, 1):
        tube(bm, (sx * (leg_x - 0.02), sy * 0.22, under - 0.012), (sx * (leg_x - 0.02), sy * 0.25, under - 0.016), r=0.016)
frame = new_object("Frame", bm)

# --- rubber feet
bm = bmesh.new()
for sy in (-1, 1):
    for sx in (-1, 1):
        tube(bm, (sx * leg_x, sy * (leg_y + 0.03), 0.0), (sx * leg_x, sy * (leg_y + 0.03), foot + 0.01), r=0.019)
feet = new_object("Feet", bm)

for obj, colour in ((top, (0.9, 0.9, 0.86, 1)), (frame, (0.3, 0.31, 0.33, 1)), (feet, (0.05, 0.05, 0.05, 1))):
    mat = bpy.data.materials.new(f"FoldingTable_{obj.name}")
    mat.diffuse_color = colour
    obj.data.materials.append(mat)
    for poly in obj.data.polygons:
        poly.use_smooth = obj is not top
    obj.data.update()

tris = sum(len(p.vertices) - 2 for o in (top, frame, feet) for p in o.data.polygons)
bpy.ops.object.select_all(action="SELECT")
bpy.ops.export_scene.fbx(filepath=OUT, use_selection=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
                         axis_forward="-Z", axis_up="Y", bake_space_transform=True, object_types={"MESH"},
                         mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False)
print(f"FOLDING_TABLE_OK tris={tris} out={OUT}")

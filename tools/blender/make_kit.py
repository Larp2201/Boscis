"""Models from the free library of BlenderKit (only CC0; who made them: CREDITS.md), made light enough for a Quest and dressed in one picture for all: Resources/Textures/KitA.jpg.
Run: python -I make_kit.py <folder with <id>/m.blend> [names]   The picture is written every time, the models only when named (none = all). Front = -Y (the game's +Z), origin on the floor."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import math, bpy, numpy as np
from mathutils import Matrix, Vector
import kit
SIZE = 2048
# name: id, place in the picture (x, y, size; from the bottom left), triangles, turn, scale
KIT = {
    "KitDesk": ("02615270", (0, 0, 512), 1100, 0, 1), "KitChair": ("4a113164", (512, 0, 512), 900, 0, .92), "KitBed": ("d91eed93", (1024, 0, 512), 2600, 0, .95), "KitWheelchair": ("a155a609", (1536, 0, 512), 4200, 0, .92),
    "KitCabinet": ("0d9f69aa", (0, 512, 512), 700, 0, 1), "KitSofa": ("1c717791", (512, 512, 512), 1100, 0, 1), "KitArmchair": ("96fec414", (1024, 512, 512), 1700, 0, .95), "KitTelly": ("8680a9b0", (1536, 512, 512), 1100, 0, 1.15),
    "KitBarrel": ("96be466e", (0, 1024, 512), 800, 0, 1), "KitShelf": ("9856c0f5", (512, 1024, 512), 1300, 0, 1), "KitBookshelf": ("fe2a1dcf", (1024, 1024, 512), 2200, 0, 1), "KitDayBed": ("a9acd8c6", (1536, 1024, 512), 1700, 0, 1),
    "KitWingChair": ("9e80a12e", (0, 1536, 512), 1500, 0, .92),
    "KitCone": ("9e165b2d", (512, 1536, 256), 500, 0, .7), "KitBin": ("c5ffd9bb", (768, 1536, 256), 340, 0, 1.25), "KitPlant": ("82617122", (512, 1792, 256), 1300, 0, 1.6), "KitExtinguisher": ("19c4abfd", (768, 1792, 256), 1100, 0, 1.9),
    "KitMedBox": ("679b61e7", (1024, 1536, 256), 900, 0, 1), "KitCrutches": ("f9448b78", (1280, 1536, 256), 1400, 0, .9),
}

def load(where):
    """The model as one mesh with one uv, and its colour picture."""
    bpy.ops.wm.open_mainfile(filepath=where, use_scripts=False, load_ui=False)
    dg = bpy.context.evaluated_depsgraph_get(); objs = []; pic = None
    for o in list(bpy.context.scene.objects):
        if o.type != "MESH": continue
        me = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); me.transform(o.matrix_world); objs.append(me)
        for m in o.data.materials:
            for n in m.node_tree.nodes if m and pic is None else ():
                if n.type == "BSDF_PRINCIPLED":
                    todo = [l.from_node for l in n.inputs["Base Color"].links]
                    while todo:
                        q = todo.pop(0)
                        if q.type == "TEX_IMAGE" and q.image: pic = q.image; break
                        todo += [l.from_node for i in q.inputs for l in i.links]
    v, f, u = [], [], []
    for me in objs:
        b = len(v); v += [tuple(p.co) for p in me.vertices]; uv = me.uv_layers.active.data
        for p in me.polygons: f.append([b + i for i in p.vertices]); u += [tuple(uv[l].uv) for l in p.loop_indices]
    if min(a for a, _ in u) >= .999: u = [(a - 1, b) for a, b in u]   # (a second tile)
    n = 512; pic = pic.copy(); pic.scale(n, n); px = np.array(pic.pixels[:], dtype=np.float32).reshape(n, n, -1)[:, :, :3]
    return v, f, u, px

def main(src, names):
    # Quiet bits between the pictures stay mid grey, so the small copies of the picture don't bleed black.
    sheet = np.full((SIZE, SIZE, 3), .35, dtype=np.float32)
    for name, (key, (x, y, s), tris, turn, size) in KIT.items():
        v, f, u, px = load(os.path.join(src, key, "m.blend")); k = 512 // s
        if k > 1: px = px.reshape(s, k, s, k, 3).mean((1, 3))
        sheet[y:y + s, x:x + s] = px
        if names and name not in names: continue
        bpy.ops.wm.read_factory_settings(use_empty=True)
        me = bpy.data.meshes.new("KitA_Body"); me.from_pydata(v, [], f); lay = me.uv_layers.new(name="UVMap"); pad = 1.5
        for i, (a, b) in enumerate(u): lay.data[i].uv = ((x + min(max(a * s, pad), s - pad)) / SIZE, (y + min(max(b * s, pad), s - pad)) / SIZE)
        me.transform(Matrix.Scale(size, 4) @ Matrix.Rotation(math.radians(turn), 4, "Z")); lo = Vector(map(min, zip(*[p.co for p in me.vertices]))); hi = Vector(map(max, zip(*[p.co for p in me.vertices])))
        me.transform(Matrix.Translation((-(lo.x + hi.x) / 2, -(lo.y + hi.y) / 2, -lo.z))); o = bpy.data.objects.new("KitA_Body", me); bpy.context.scene.collection.objects.link(o); bpy.context.view_layer.objects.active = o; o.select_set(True)
        now = sum(len(p.vertices) - 2 for p in me.polygons)
        bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.mesh.remove_doubles(threshold=.0002); bpy.ops.object.mode_set(mode="OBJECT")
        if now > tris: d = o.modifiers.new("d", "DECIMATE"); d.ratio = tris / now; d.use_collapse_triangulate = True; bpy.ops.object.modifier_apply(modifier="d")
        for p in o.data.polygons: p.use_smooth = True
        o.data.set_sharp_from_angle(angle=math.radians(38)); d = o.modifiers.new("e", "EDGE_SPLIT"); d.use_edge_angle = False; bpy.ops.object.modifier_apply(modifier="e")
        kit.shade([o], {}, ao=.35, dist=.5, rays=20, ground=True); kit.export(name, [o])
        print("KIT", name, "%.2f x %.2f x %.2f" % tuple((hi - lo)), flush=True)
    from PIL import Image
    Image.fromarray((np.clip(sheet[::-1], 0, 1) * 255).astype(np.uint8)).save(os.path.join(kit.OUT, "..", "Textures", "KitA.jpg"), quality=88)

main(sys.argv[1], sys.argv[2:])

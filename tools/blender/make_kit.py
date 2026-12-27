"""Models from the free library of BlenderKit (only CC0; who made them: CREDITS.md), made light enough for a Quest and dressed in one picture for all: Resources/Textures/KitA.jpg (and KitB...).
Run: python -I make_kit.py <folder with <id>/m.blend> [names]   A picture is written when one of its models is named (none = all). Front = -Y (the game's +Z), origin on the floor."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import math, bpy, numpy as np
from mathutils import Matrix, Vector
import kit
SIZE = 2048
# name: id, place in the picture (x, y, size; from the bottom left), triangles, turn, scale[, "hang": it comes upside down, and its origin is at the top]
KIT_A = {
    "KitDesk": ("02615270", (0, 0, 512), 1100, 0, 1), "KitChair": ("4a113164", (512, 0, 512), 900, 0, .92), "KitBed": ("d91eed93", (1024, 0, 512), 2600, 0, .95), "KitWheelchair": ("a155a609", (1536, 0, 512), 4200, 0, .92),
    "KitCabinet": ("0d9f69aa", (0, 512, 512), 700, 0, 1), "KitSofa": ("1c717791", (512, 512, 512), 1100, 0, 1), "KitArmchair": ("96fec414", (1024, 512, 512), 1700, 0, .95), "KitTelly": ("8680a9b0", (1536, 512, 512), 1100, 0, 1.15),
    "KitBarrel": ("96be466e", (0, 1024, 512), 800, 0, 1), "KitShelf": ("9856c0f5", (512, 1024, 512), 1300, 0, 1), "KitBookshelf": ("fe2a1dcf", (1024, 1024, 512), 2200, 0, 1), "KitDayBed": ("a9acd8c6", (1536, 1024, 512), 1700, 0, 1),
    "KitWingChair": ("9e80a12e", (0, 1536, 512), 1500, 0, .92),
    "KitCone": ("9e165b2d", (512, 1536, 256), 500, 0, .7), "KitBin": ("c5ffd9bb", (768, 1536, 256), 340, 0, 1.25), "KitPlant": ("82617122", (512, 1792, 256), 1300, 0, 1.6), "KitExtinguisher": ("19c4abfd", (768, 1792, 256), 1100, 0, 1.9),
    "KitMedBox": ("679b61e7", (1024, 1536, 256), 900, 0, 1), "KitCrutches": ("f9448b78", (1280, 1536, 256), 1400, 0, .9),
}
KIT_B = {
    "KitPicnic": ("1890dedc", (0, 0, 512), 1700, 0, 1), "KitBench": ("8e9f05a2", (512, 0, 512), 630, 0, 1.1), "KitStove": ("76e31f48", (1024, 0, 512), 1800, 0, .95), "KitTallClock": ("cdce102f", (1536, 0, 512), 2200, 0, 1),
    "KitCrate": ("ffae7880", (0, 512, 512), 1500, 0, 1), "KitFan": ("b2f5d073", (512, 512, 512), 1500, 0, 1, "hang"), "KitChandelier": ("c092938e", (1024, 512, 512), 3200, 0, 1, "hang"), "KitBoombox": ("e9f4b65a", (0, 1024, 512), 1500, 0, 1),
    "KitTyre": ("263dca5d", (1536, 512, 256), 700, 0, 1.1), "KitPallet": ("751202c6", (1792, 512, 256), 311, 0, 1), "KitGnome": ("c5556210", (1536, 768, 256), 1600, 0, 1), "KitMicrowave": ("cab01678", (1792, 768, 256), 1300, 0, .6), "KitCake": ("efa93d56", (512, 1024, 256), 1700, 0, 2.2),
    "KitPlunger": ("03bf23ca", (768, 1024, 256), 500, 0, 1.2), "KitSmallTelly": ("29ff4185", (512, 1280, 256), 900, 0, .9), "KitLamp": ("4a8af280", (768, 1280, 256), 1500, 0, 1, "hang"), "KitClock": ("e6b0a61b", (1024, 1024, 256), 700, 0, 1.3),
}

def load(where):
    """The model as one mesh with one uv, and its colour picture."""
    bpy.ops.wm.open_mainfile(filepath=where, use_scripts=False, load_ui=False)
    dg = bpy.context.evaluated_depsgraph_get(); pics = []; v, f, u, w = [], [], [], []
    for o in list(bpy.context.scene.objects):
        if o.type != "MESH": continue
        of = []
        for m in o.data.materials:
            pic = None
            for n in m.node_tree.nodes if m else ():
                if n.type == "BSDF_PRINCIPLED" and pic is None:
                    todo = [l.from_node for l in n.inputs["Base Color"].links]
                    while todo:
                        q = todo.pop(0)
                        if q.type == "TEX_IMAGE" and q.image: pic = q.image; break
                        todo += [l.from_node for i in q.inputs for l in i.links]
            if pic and pic not in pics: pics.append(pic)
            of.append(pics.index(pic) if pic else None)
        me = bpy.data.meshes.new_from_object(o.evaluated_get(dg))
        if not me.uv_layers.active: continue
        me.transform(o.matrix_world); b = len(v); v += [tuple(p.co) for p in me.vertices]; uv = me.uv_layers.active.data
        for p in me.polygons:
            k = of[min(p.material_index, len(of) - 1)] if of else None
            if k is None: continue   # (panes of glass, bulbs)
            f.append([b + i for i in p.vertices]); u += [tuple(uv[l].uv) for l in p.loop_indices]; w += [k] * len(p.loop_indices)
    if min(a for a, _ in u) >= .999: u = [(a - 1, b) for a, b in u]   # (a second tile)
    # More than one picture: they share the square, two by two.
    n = 512; px = np.zeros((n, n, 3), dtype=np.float32); h = n if len(pics) == 1 else n // 2; assert len(pics) in (1, 2, 3, 4), len(pics)
    for k, pic in enumerate(pics):
        pic = pic.copy(); pic.scale(h, h); px[k // 2 * h:(k // 2 + 1) * h, k % 2 * h:(k % 2 + 1) * h] = np.array(pic.pixels[:], dtype=np.float32).reshape(h, h, -1)[:, :, :3]
    if len(pics) > 1: u = [((min(max(a, .005), .995) + k % 2) / 2, (min(max(b, .005), .995) + k // 2) / 2) for (a, b), k in zip(u, w)]
    return v, f, u, px

def main(src, names, sheet_name, KIT):
    if names and not set(names) & set(KIT): return
    # Quiet bits between the pictures stay mid grey, so the small copies of the picture don't bleed black.
    sheet = np.full((SIZE, SIZE, 3), .35, dtype=np.float32)
    for name, (key, (x, y, s), tris, turn, size, *how) in KIT.items():
        v, f, u, px = load(os.path.join(src, key, "m.blend")); k = 512 // s
        if k > 1: px = px.reshape(s, k, s, k, 3).mean((1, 3))
        sheet[y:y + s, x:x + s] = px
        if names and name not in names: continue
        bpy.ops.wm.read_factory_settings(use_empty=True)
        me = bpy.data.meshes.new(sheet_name + "_Body"); me.from_pydata(v, [], f); lay = me.uv_layers.new(name="UVMap"); pad = 1.5
        for i, (a, b) in enumerate(u): lay.data[i].uv = ((x + min(max(a * s, pad), s - pad)) / SIZE, (y + min(max(b * s, pad), s - pad)) / SIZE)
        me.transform(Matrix.Scale(size, 4) @ Matrix.Rotation(math.radians(turn), 4, "Z") @ Matrix.Rotation(math.pi if how else 0, 4, "X")); lo = Vector(map(min, zip(*[p.co for p in me.vertices]))); hi = Vector(map(max, zip(*[p.co for p in me.vertices])))
        me.transform(Matrix.Translation((-(lo.x + hi.x) / 2, -(lo.y + hi.y) / 2, -hi.z if how else -lo.z))); o = bpy.data.objects.new(sheet_name + "_Body", me); bpy.context.scene.collection.objects.link(o); bpy.context.view_layer.objects.active = o; o.select_set(True)
        now = sum(len(p.vertices) - 2 for p in me.polygons)
        bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT"); bpy.ops.mesh.remove_doubles(threshold=.0002); bpy.ops.object.mode_set(mode="OBJECT")
        if now > tris: d = o.modifiers.new("d", "DECIMATE"); d.ratio = tris / now; d.use_collapse_triangulate = True; bpy.ops.object.modifier_apply(modifier="d")
        for p in o.data.polygons: p.use_smooth = True
        o.data.set_sharp_from_angle(angle=math.radians(38)); d = o.modifiers.new("e", "EDGE_SPLIT"); d.use_edge_angle = False; bpy.ops.object.modifier_apply(modifier="e")
        kit.shade([o], {}, ao=.35, dist=.5, rays=20, ground=not how); kit.export(name, [o])
        print("KIT", name, "%.2f x %.2f x %.2f" % tuple((hi - lo)), flush=True)
    from PIL import Image
    Image.fromarray((np.clip(sheet[::-1], 0, 1) * 255).astype(np.uint8)).save(os.path.join(kit.OUT, "..", "Textures", sheet_name + ".jpg"), quality=88)

for sheet_name, kit_of in (("KitA", KIT_A), ("KitB", KIT_B)): main(sys.argv[1], sys.argv[2:], sheet_name, kit_of)

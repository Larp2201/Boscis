"""
Builds Boscis' low-poly models and exports them as FBX into Assets/Boscis/Resources/Models.

Run:  python3 tools/blender/make_models.py      (needs: pip install bpy)

Every object is named after the material the game paints it with (prefix before '_'),
e.g. 'Fur_Body' -> Fur. The nose is its own object called 'Nose' so the game can rip it off.
Blender: -Y is the front of the model, +Z is up, 1 unit = 1 metre.
"""
import math
import os
import bpy
from mathutils import Vector

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "Boscis", "Resources", "Models")
PREVIEW = os.path.join(ROOT, "tools", ".out")


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def finish(obj, name, smooth=False):
    obj.name = name
    obj.data.name = name
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    if smooth:
        bpy.ops.object.shade_smooth()
    else:
        bpy.ops.object.shade_flat()
    return obj


def sphere(name, loc, radii, segs=10, rings=7, rot=(0, 0, 0), smooth=False):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segs, ring_count=rings, radius=1, location=loc,
                                         rotation=[math.radians(a) for a in rot])
    o = bpy.context.active_object
    o.scale = radii
    return finish(o, name, smooth)


def cyl(name, a, b, r, verts=8, r2=None):
    """Cylinder (or cone if r2) from point a to point b."""
    a, b = Vector(a), Vector(b)
    d = b - a
    if r2 is None:
        bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=r, depth=d.length, location=(a + b) / 2)
    else:
        bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=r, radius2=r2, depth=d.length, location=(a + b) / 2)
    o = bpy.context.active_object
    o.rotation_mode = "QUATERNION"
    o.rotation_quaternion = Vector((0, 0, 1)).rotation_difference(d.normalized())
    return finish(o, name)


def box(name, loc, size, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc, rotation=[math.radians(x) for x in rot])
    o = bpy.context.active_object
    o.scale = size
    return finish(o, name)


def join(objs, name):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    o = bpy.context.active_object
    o.name = name
    o.data.name = name
    return o


def mirror_x(objs):
    out = []
    for o in objs:
        c = o.copy()
        c.data = o.data.copy()
        bpy.context.collection.objects.link(c)
        c.location.x = -c.location.x
        # mirror geometry
        for v in c.data.vertices:
            v.co.x = -v.co.x
        c.data.flip_normals()
        out.append(c)
    return out


def tail_curve(name, start, segments=7, length=0.75, r=0.03):
    parts = []
    p = Vector(start)
    for i in range(segments):
        t = i / segments
        # hangs down then curls back up a bit
        step = Vector((0, length / segments * 0.9, -length / segments * (0.9 - 1.4 * t)))
        q = p + step
        parts.append(cyl(f"Tail_{i}", p, q, r * (1 - 0.35 * t), verts=6))
        p = q
    return join(parts, name)


def export(path, objs):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, apply_scale_options="FBX_SCALE_ALL",
                             axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False,
                             object_types={"MESH"})
    print("exported", path, sum(len(o.data.polygons) for o in objs), "faces")


# ------------------------------------------------------------------ proboscis monkey
def monkey():
    """Head centre at origin (that's where the player's eyes are). Body hangs below."""
    reset()
    fur = [
        sphere("Fur_Head", (0, 0, 0), (0.13, 0.12, 0.13), 12, 8),
        sphere("Fur_Body", (0, 0.02, -0.34), (0.17, 0.15, 0.22), 12, 8),
        sphere("Fur_Crown", (0, 0.02, 0.09), (0.09, 0.08, 0.05), 8, 5),  # tufty top
    ]
    belly = [sphere("Belly_Pot", (0, -0.07, -0.4), (0.13, 0.1, 0.14), 10, 7)]  # pot belly
    face = [
        sphere("Face_Mask", (0, -0.085, -0.01), (0.095, 0.06, 0.085), 10, 7),
        sphere("Face_EarL", (0.125, 0.0, 0.0), (0.025, 0.02, 0.035), 6, 4),
    ]
    face += mirror_x([face[1]])
    eyes = [sphere("Eye_L", (0.04, -0.135, 0.03), (0.018, 0.012, 0.018), 6, 4)]
    eyes += mirror_x(eyes)
    # No legs: Boscis monkeys get around with their arms only (arms are drawn by the game to each hand).
    shoulders = [sphere("Limb_ShoulderL", (0.16, 0.02, -0.2), (0.05, 0.05, 0.05), 6, 4)]
    shoulders += mirror_x(shoulders)
    tail = [tail_curve("Tail_Tail", (0, 0.14, -0.48))]

    # Proboscis nose: big droopy bulb hanging over the mouth. Pivot = where it joins the face.
    n1 = sphere("Nose_A", (0, -0.15, -0.02), (0.035, 0.035, 0.04), 8, 6)
    n2 = sphere("Nose_B", (0, -0.18, -0.085), (0.05, 0.045, 0.07), 10, 7)
    n3 = sphere("Nose_C", (0, -0.195, -0.135), (0.058, 0.05, 0.05), 10, 7)  # droopy bulb tip
    nose = join([n1, n2, n3], "Nose")
    bpy.context.scene.cursor.location = (0, -0.14, 0.0)
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")

    groups = {
        "Fur_Body": fur, "Belly_Body": belly, "Face_Body": face, "Eye_Body": eyes,
        "Limb_Body": shoulders, "Tail_Body": tail,
    }
    objs = [join(v, k) for k, v in groups.items()] + [nose]
    export(os.path.join(OUT, "ProboscisMonkey.fbx"), objs)
    return objs


def hand():
    """Left hand, palm facing +X (inwards), fingers pointing -Y (forward). Origin = grip point."""
    reset()
    palm = sphere("Limb_Palm", (0, -0.02, 0), (0.035, 0.055, 0.025), 8, 5)
    fingers = [cyl(f"Limb_F{i}", (x, -0.06, 0), (x - 0.004, -0.1, -0.02), 0.011, 5)
               for i, x in enumerate((-0.02, -0.007, 0.007, 0.02))]
    thumb = cyl("Limb_Thumb", (0.03, -0.02, 0), (0.05, -0.06, -0.005), 0.012, 5)
    h = join([palm, thumb] + fingers, "Limb_Hand")
    export(os.path.join(OUT, "MonkeyHand.fbx"), [h])


# ------------------------------------------------------------------ monsters
def brute():
    """~2.3 m hulk. Origin at the feet."""
    reset()
    skin = [
        sphere("Brute_Torso", (0, 0, 1.45), (0.55, 0.42, 0.55), 10, 7),
        sphere("Brute_Hips", (0, 0.05, 0.95), (0.4, 0.33, 0.3), 8, 6),
        sphere("Brute_Head", (0, -0.25, 1.95), (0.2, 0.2, 0.2), 8, 6),
        cyl("Brute_ArmL", (0.6, 0, 1.75), (0.75, -0.15, 0.75), 0.16, 7),
        sphere("Brute_FistL", (0.78, -0.18, 0.6), (0.24, 0.24, 0.22), 8, 5),
        cyl("Brute_LegL", (0.22, 0.05, 0.85), (0.26, 0.05, 0.1), 0.15, 7),
        box("Brute_FootL", (0.26, -0.08, 0.06), (0.24, 0.38, 0.12)),
    ]
    mirrored = mirror_x(skin[3:])
    fur = [sphere("MonsterFur_Back", (0, 0.25, 1.65), (0.5, 0.3, 0.45), 8, 6)]
    eyes = [sphere("MonsterEye_L", (0.08, -0.43, 1.98), (0.04, 0.02, 0.03), 6, 4)]
    eyes += mirror_x(eyes)
    teeth = [box(f"Tail_Tooth{i}", (x, -0.42, 1.86), (0.03, 0.02, 0.05)) for i, x in enumerate((-0.08, -0.03, 0.03, 0.08))]
    objs = [join(skin + mirrored, "Brute_Body"), join(fur, "MonsterFur_Body"),
            join(eyes, "MonsterEye_Body"), join(teeth, "Tail_Teeth")]
    export(os.path.join(OUT, "Brute.fbx"), objs)


def crawler():
    """Low, long, many-legged. Origin at the feet."""
    reset()
    body = [
        sphere("Crawler_Thorax", (0, 0, 0.55), (0.28, 0.6, 0.2), 10, 6),
        sphere("Crawler_Head", (0, -0.7, 0.6), (0.2, 0.22, 0.16), 8, 6),
    ]
    legs = []
    for i, y in enumerate((-0.4, 0.0, 0.4)):
        knee = (0.55, y - 0.05, 0.85)
        legs.append(cyl(f"Crawler_UpperL{i}", (0.2, y, 0.55), knee, 0.04, 5))
        legs.append(cyl(f"Crawler_LowerL{i}", knee, (0.8, y - 0.1, 0.0), 0.035, 5, r2=0.01))
    legs += mirror_x(legs)
    eyes = []
    for x, z in ((0.07, 0.68), (0.13, 0.62), (0.05, 0.6)):
        eyes.append(sphere("MonsterEye_E", (x, -0.88, z), (0.025, 0.02, 0.025), 6, 4))
    eyes += mirror_x(eyes)
    objs = [join(body + legs, "Crawler_Body"), join(eyes, "MonsterEye_Body")]
    export(os.path.join(OUT, "Crawler.fbx"), objs)


def preview():
    """Renders a quick look at the monkey for checking (tools/.out/monkey.png)."""
    import bpy
    os.makedirs(PREVIEW, exist_ok=True)
    reset()
    bpy.ops.import_scene.fbx(filepath=os.path.join(OUT, "ProboscisMonkey.fbx"))
    colors = {"Fur": (0.58, 0.18, 0.04), "Belly": (0.78, 0.56, 0.32), "Face": (0.82, 0.36, 0.2),
              "Nose": (0.76, 0.22, 0.16), "Eye": (0.01, 0.01, 0.01), "Limb": (0.4, 0.39, 0.35),
              "Tail": (0.86, 0.81, 0.69)}
    for o in bpy.context.scene.objects:
        if o.type != "MESH":
            continue
        key = o.name.split("_")[0]
        m = bpy.data.materials.new(key)
        m.diffuse_color = (*colors.get(key, (1, 0, 1)), 1)
        o.data.materials.clear()
        o.data.materials.append(m)
    scn = bpy.context.scene
    scn.render.engine = "BLENDER_WORKBENCH"
    scn.display.shading.color_type = "MATERIAL"
    scn.display.shading.light = "STUDIO"
    scn.render.resolution_x = 640
    scn.render.resolution_y = 640
    scn.world = bpy.data.worlds.new("w")
    cam_data = bpy.data.cameras.new("cam")
    cam = bpy.data.objects.new("cam", cam_data)
    scn.collection.objects.link(cam)
    scn.camera = cam
    for i, (pos, tgt) in enumerate((((0.9, 1.3, 0.1), (0, 0, -0.3)), ((1.2, -0.3, 0.0), (0, 0, -0.3)))):
        # Imported FBX is Y-up converted back to Blender Z-up, front -Y. Camera looks at the monkey.
        cam.location = Vector(pos) * Vector((1, -1, 1))
        d = Vector(tgt) - cam.location
        cam.rotation_mode = "QUATERNION"
        cam.rotation_quaternion = d.to_track_quat("-Z", "Y")
        scn.render.filepath = os.path.join(PREVIEW, f"monkey_{i}.png")
        bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    monkey()
    hand()
    brute()
    crawler()
    preview()

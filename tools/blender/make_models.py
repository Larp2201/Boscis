"""
Builds Boscis' models and exports them as FBX into Assets/Boscis/Resources/Models.

Run:  python3 tools/blender/make_models.py      (needs: pip install bpy)

Rules the game relies on:
- Front of every model is Blender -Y, up is +Z, 1 unit = 1 m.
- Each object is named "<Material>_<Part>" and the game paints it with that material (Fur, Face, Nose, ...).
- Parts that move (monster legs/arms/head, the nose, propeller) are separate objects whose origin is the joint.
- Everything is smooth-shaded with a subdivision pass so nothing looks blocky.
"""
import math
import os
import random
import bpy
import bmesh
from mathutils import Vector

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "Boscis", "Resources", "Models")
PREVIEW = os.path.join(ROOT, "tools", ".out")

COLORS = {"Fur": (0.58, 0.20, 0.05), "Belly": (0.80, 0.58, 0.34), "Face": (0.85, 0.42, 0.28),
          "Nose": (0.80, 0.30, 0.22), "Eye": (0.02, 0.02, 0.02), "EyeWhite": (0.95, 0.95, 0.92),
          "Limb": (0.45, 0.43, 0.40), "Brute": (0.16, 0.18, 0.15), "BruteSkin": (0.42, 0.30, 0.28),
          "Crawler": (0.10, 0.09, 0.12), "MonsterEye": (1.0, 0.1, 0.05), "Teeth": (0.9, 0.88, 0.75),
          "Statue": (0.85, 0.84, 0.80), "Wood": (0.45, 0.28, 0.14), "Metal": (0.5, 0.52, 0.55),
          "Gold": (0.95, 0.75, 0.2), "Red": (0.8, 0.1, 0.1), "Blue": (0.15, 0.35, 0.85),
          "Green": (0.2, 0.6, 0.2), "Black": (0.05, 0.05, 0.05), "White": (0.95, 0.95, 0.95),
          "Glow": (0.2, 0.9, 1.0), "Rock": (0.35, 0.33, 0.32), "Leaf": (0.2, 0.5, 0.18),
          "Orange": (1.0, 0.45, 0.05), "Yellow": (0.95, 0.85, 0.2), "Glass": (0.6, 0.8, 0.9),
          "Rubber": (0.08, 0.08, 0.08), "Paint": (0.7, 0.1, 0.12)}


# ------------------------------------------------------------------ helpers
def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def _select(o):
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.context.view_layer.objects.active = o


def finish(o, name, subdiv=1, smooth=True):
    o.name = name
    o.data.name = name
    _select(o)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    if subdiv > 0:
        m = o.modifiers.new("sub", "SUBSURF")
        m.levels = subdiv
        m.render_levels = subdiv
        bpy.ops.object.modifier_apply(modifier="sub")
    if smooth:
        bpy.ops.object.shade_smooth()
    else:
        bpy.ops.object.shade_flat()
    return o


def sphere(name, loc, radii, segs=12, rings=8, subdiv=1):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segs, ring_count=rings, radius=1, location=loc)
    o = bpy.context.active_object
    o.scale = radii
    return finish(o, name, subdiv)


def blob(name, loc, radii, rot=(0, 0, 0), subdiv=2):
    """Soft rounded blob from a subdivided cube: smooth with few polygons."""
    bpy.ops.mesh.primitive_cube_add(size=2, location=loc, rotation=[math.radians(a) for a in rot])
    o = bpy.context.active_object
    o.scale = radii
    return finish(o, name, subdiv)


def rbox(name, loc, size, rot=(0, 0, 0), bevel=0.02, segments=3):
    """Box with rounded edges: props and furniture."""
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc, rotation=[math.radians(x) for x in rot])
    o = bpy.context.active_object
    o.scale = size
    _select(o)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    m = o.modifiers.new("bev", "BEVEL")
    m.width = bevel
    m.segments = segments
    m.limit_method = "NONE"
    m.harden_normals = True
    bpy.ops.object.modifier_apply(modifier="bev")
    o.name = name
    o.data.name = name
    bpy.ops.object.shade_smooth()
    return o


def cyl(name, a, b, r, verts=12, r2=None, subdiv=0):
    a, b = Vector(a), Vector(b)
    d = b - a
    if r2 is None:
        bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=r, depth=d.length, location=(a + b) / 2)
    else:
        bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=r, radius2=r2, depth=d.length, location=(a + b) / 2)
    o = bpy.context.active_object
    o.rotation_mode = "QUATERNION"
    o.rotation_quaternion = Vector((0, 0, 1)).rotation_difference(d.normalized())
    return finish(o, name, subdiv)


def limb(name, a, b, r1, r2, verts=10):
    """Tapered capsule from a to b with rounded ends."""
    parts = [cyl(name + "_c", a, b, r1, verts, r2=r2),
             sphere(name + "_a", a, (r1, r1, r1), verts, 6, subdiv=0),
             sphere(name + "_b", b, (r2, r2, r2), verts, 6, subdiv=0)]
    o = join(parts, name)
    _select(o)
    bpy.ops.object.shade_smooth()
    return o


def torus(name, loc, major, minor, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_torus_add(location=loc, major_radius=major, minor_radius=minor,
                                     major_segments=24, minor_segments=8,
                                     rotation=[math.radians(a) for a in rot])
    return finish(bpy.context.active_object, name, 0)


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


def mirror(objs):
    out = []
    for o in objs:
        c = o.copy()
        c.data = o.data.copy()
        bpy.context.collection.objects.link(c)
        for v in c.data.vertices:
            v.co.x = -v.co.x
        c.location.x = -c.location.x
        c.data.flip_normals()
        c.name = o.name[:-1] + "R" if o.name.endswith("L") else o.name + "_M"
        out.append(c)
    return out


def set_origin(o, point):
    _select(o)
    bpy.context.scene.cursor.location = point
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")


def export(path, objs):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, apply_scale_options="FBX_SCALE_ALL",
                             axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False,
                             object_types={"MESH"})
    print("exported", os.path.basename(path), sum(len(o.data.polygons) for o in objs), "faces")


# ------------------------------------------------------------------ proboscis monkey
def monkey():
    """Head centre at origin (the player's eyes). No legs, no tail: arms are drawn by the game."""
    reset()
    fur = [
        blob("Fur_Head", (0, 0.01, 0), (0.12, 0.115, 0.125)),
        blob("Fur_Body", (0, 0.03, -0.33), (0.17, 0.15, 0.21)),
        blob("Fur_Neck", (0, 0.03, -0.15), (0.115, 0.105, 0.1)),
        blob("Fur_Crown", (0, 0.035, 0.075), (0.1, 0.095, 0.06)),
        blob("Fur_CheekL", (0.085, -0.05, -0.04), (0.045, 0.04, 0.05)),
    ]
    fur += mirror([fur[-1]])
    belly = [blob("Belly_Pot", (0, -0.06, -0.39), (0.125, 0.1, 0.13))]
    face = [
        blob("Face_Mask", (0, -0.085, -0.005), (0.08, 0.055, 0.075)),
        blob("Face_EarL", (0.118, 0.01, 0.0), (0.018, 0.024, 0.032)),
        blob("Face_Mouth", (0, -0.105, -0.07), (0.05, 0.035, 0.025)),
    ]
    face += mirror([face[1]])
    whites = [sphere("EyeWhite_L", (0.038, -0.128, 0.03), (0.022, 0.014, 0.02), 10, 6)]
    whites += mirror(whites)
    pupils = [sphere("Eye_L", (0.039, -0.141, 0.03), (0.011, 0.006, 0.011), 8, 5, subdiv=0)]
    pupils += mirror(pupils)
    shoulders = [blob("Limb_ShoulderL", (0.15, 0.03, -0.22), (0.05, 0.05, 0.05))]
    shoulders += mirror(shoulders)

    # The proboscis nose: long, bulbous, droops over the mouth. Origin = where it joins the face.
    nose = join([
        blob("Nose_A", (0, -0.148, -0.01), (0.032, 0.03, 0.04)),
        blob("Nose_B", (0, -0.172, -0.07), (0.045, 0.04, 0.065)),
        blob("Nose_C", (0, -0.186, -0.13), (0.056, 0.048, 0.05)),
    ], "Nose")
    set_origin(nose, (0, -0.14, 0.0))

    groups = {"Fur_Body": fur, "Belly_Body": belly, "Face_Body": face, "EyeWhite_Body": whites,
              "Eye_Body": pupils, "Limb_Body": shoulders}
    objs = [join(v, k) for k, v in groups.items()] + [nose]
    export(os.path.join(OUT, "ProboscisMonkey.fbx"), objs)


def hand():
    """Left hand: palm faces +X (inwards), fingers point -Y (forward). Origin = grip point."""
    reset()
    palm = blob("Limb_Palm", (0, -0.02, 0), (0.034, 0.05, 0.022))
    fingers = [limb(f"Limb_F{i}", (x, -0.06, 0.004), (x - 0.004, -0.105, -0.018), 0.011, 0.009, 8)
               for i, x in enumerate((-0.021, -0.007, 0.007, 0.021))]
    thumb = limb("Limb_Thumb", (0.03, -0.015, -0.005), (0.048, -0.055, -0.015), 0.012, 0.01, 8)
    export(os.path.join(OUT, "MonkeyHand.fbx"), [join([palm, thumb] + fingers, "Limb_Hand")])


# ------------------------------------------------------------------ monsters
def brute():
    """~2.4 m hunched beast. Origin at the feet. Arms/legs/head pivot at their joints for animation."""
    reset()
    body = join([
        blob("Brute_Chest", (0, 0.05, 1.45), (0.62, 0.45, 0.48)),
        blob("Brute_Gut", (0, -0.05, 1.05), (0.45, 0.38, 0.35)),
        blob("Brute_Hump", (0, 0.25, 1.75), (0.45, 0.35, 0.3)),
    ], "Brute_Body")
    plate = join([blob("BruteSkin_ChestPlate", (0, -0.3, 1.38), (0.38, 0.12, 0.3))], "BruteSkin_Chest")
    head = join([blob("Brute_Skull", (0, -0.32, 1.85), (0.2, 0.22, 0.2)),
                 blob("BruteSkin_Jaw", (0, -0.45, 1.72), (0.17, 0.14, 0.09))], "Brute_Head")
    eyes = [sphere("MonsterEye_L", (0.08, -0.52, 1.9), (0.035, 0.02, 0.025), 8, 5, subdiv=0)]
    eyes = join(eyes + mirror(eyes), "MonsterEye_Head")
    teeth = join([cyl(f"Teeth_{i}", (x, -0.57, 1.76), (x, -0.585, 1.69), 0.016, 6, r2=0.002)
                  for i, x in enumerate((-0.09, -0.045, 0.0, 0.045, 0.09))], "Teeth_Head")
    for o in (head, eyes, teeth):
        set_origin(o, (0, -0.2, 1.8))  # neck

    def arm(side):
        s = 1 if side == "L" else -1
        sh, el, wr = (0.62 * s, 0.0, 1.65), (0.78 * s, -0.12, 1.1), (0.82 * s, -0.2, 0.55)
        a = join([limb("Brute_Upper", sh, el, 0.2, 0.16), limb("Brute_Fore", el, wr, 0.17, 0.2),
                  blob("Brute_Fist", (0.84 * s, -0.24, 0.38), (0.2, 0.22, 0.18))], "Brute_Arm" + side)
        set_origin(a, sh)
        return a

    def leg(side):
        s = 1 if side == "L" else -1
        hip, kn, an = (0.25 * s, 0.05, 0.85), (0.3 * s, -0.08, 0.45), (0.3 * s, 0.05, 0.1)
        g = join([limb("Brute_Thigh", hip, kn, 0.19, 0.15), limb("Brute_Shin", kn, an, 0.15, 0.12),
                  blob("Brute_Foot", (0.3 * s, -0.1, 0.07), (0.15, 0.24, 0.08))], "Brute_Leg" + side)
        set_origin(g, hip)
        return g

    export(os.path.join(OUT, "Brute.fbx"), [body, plate, head, eyes, teeth, arm("L"), arm("R"), leg("L"), leg("R")])


def crawler():
    """Low spider-thing with 6 long legs (each pivots at the hip). Origin at the feet."""
    reset()
    body = join([blob("Crawler_Thorax", (0, 0.05, 0.6), (0.26, 0.42, 0.2)),
                 blob("Crawler_Abdomen", (0, 0.55, 0.68), (0.32, 0.4, 0.27)),
                 blob("Crawler_HeadBlob", (0, -0.45, 0.6), (0.18, 0.2, 0.15))], "Crawler_Body")
    eyes = [sphere(f"MonsterEye_E{i}", (x, -0.63, z), (0.025, 0.018, 0.025), 8, 5, subdiv=0)
            for i, (x, z) in enumerate(((0.06, 0.68), (0.12, 0.63), (0.04, 0.6), (0.1, 0.57)))]
    eyes += mirror(eyes)
    fangs = [cyl(f"Teeth_F{i}", (x, -0.6, 0.52), (x * 1.3, -0.66, 0.4), 0.018, 6, r2=0.003)
             for i, x in enumerate((-0.05, 0.05))]
    parts = [body, join(eyes, "MonsterEye_Body"), join(fangs, "Teeth_Body")]
    for i, y in enumerate((-0.28, 0.05, 0.38)):
        for s, side in ((1, "L"), (-1, "R")):
            hip, knee, foot = (0.22 * s, y, 0.6), (0.65 * s, y - 0.05, 1.0), (0.95 * s, y - 0.1, 0.0)
            lg = join([limb("Crawler_U", hip, knee, 0.045, 0.035, 8), limb("Crawler_D", knee, foot, 0.035, 0.012, 8)],
                      f"Crawler_Leg{side}{i}")
            set_origin(lg, hip)
            parts.append(lg)
    export(os.path.join(OUT, "Crawler.fbx"), parts)


def statue():
    """Tall faceless mannequin for the Backrooms. Moves only when nobody looks at it."""
    reset()
    parts = [blob("Statue_Head", (0, 0, 2.15), (0.13, 0.15, 0.18)),
             limb("Statue_Neck", (0, 0, 1.95), (0, 0, 2.05), 0.05, 0.05),
             blob("Statue_Chest", (0, 0, 1.65), (0.24, 0.14, 0.3)),
             blob("Statue_Hip", (0, 0, 1.15), (0.2, 0.13, 0.18)),
             limb("Statue_ArmL", (0.27, 0, 1.85), (0.32, -0.1, 0.95), 0.05, 0.04),
             limb("Statue_LegL", (0.11, 0, 1.05), (0.12, 0, 0.05), 0.07, 0.05)]
    parts += mirror(parts[4:6])
    hands = [blob("Statue_HandL", (0.33, -0.12, 0.85), (0.04, 0.03, 0.1))]
    hands += mirror(hands)
    export(os.path.join(OUT, "Statue.fbx"), [join(parts + hands, "Statue_Body")])


# ------------------------------------------------------------------ cosmetics (origin = top of head)
def cosmetics():
    reset()
    export(os.path.join(OUT, "HatParty.fbx"), [join([cyl("Red_Cone", (0, 0, 0), (0, 0, 0.2), 0.08, 16, r2=0.005),
                                                     sphere("Yellow_Pom", (0, 0, 0.205), (0.025, 0.025, 0.025), 8, 6)], "Red_Hat")])

    reset()
    base = cyl("Gold_Band", (0, 0, -0.01), (0, 0, 0.05), 0.09, 20)
    pts = [cyl(f"Gold_P{i}", (0.085 * math.cos(a), 0.085 * math.sin(a), 0.04),
               (0.085 * math.cos(a), 0.085 * math.sin(a), 0.12), 0.022, 6, r2=0.002)
           for i, a in enumerate([k * math.pi / 3 for k in range(6)])]
    gem = sphere("Red_Gem", (0, -0.088, 0.02), (0.015, 0.008, 0.015), 8, 5)
    export(os.path.join(OUT, "HatCrown.fbx"), [join([base] + pts, "Gold_Crown"), gem])

    reset()
    brim = blob("Wood_Brim", (0, 0, 0.0), (0.19, 0.16, 0.012))
    top = blob("Wood_Top", (0, 0, 0.07), (0.09, 0.08, 0.07))
    band = torus("Black_Band", (0, 0, 0.02), 0.09, 0.01)
    export(os.path.join(OUT, "HatCowboy.fbx"), [join([brim, top], "Wood_Cowboy"), band])

    reset()
    export(os.path.join(OUT, "HatBeanie.fbx"), [sphere("Blue_Beanie", (0, 0, -0.03), (0.125, 0.12, 0.1), 16, 8),
                                                sphere("White_Pom", (0, 0, 0.075), (0.035, 0.035, 0.035), 8, 6)])

    reset()
    cap = sphere("Red_Cap", (0, 0, -0.02), (0.12, 0.115, 0.07), 16, 8)
    stem = cyl("Metal_Stem", (0, 0, 0.04), (0, 0, 0.09), 0.008, 8)
    blades = join([rbox("Yellow_B1", (0.07, 0, 0.09), (0.13, 0.025, 0.005), bevel=0.004),
                   rbox("Yellow_B2", (-0.07, 0, 0.09), (0.13, 0.025, 0.005), bevel=0.004)], "Yellow_Prop")
    set_origin(blades, (0, 0, 0.09))
    export(os.path.join(OUT, "HatPropeller.fbx"), [cap, stem, blades])

    reset()  # sunglasses: origin = between the eyes
    lens = [blob("Black_LensL", (0.04, 0, 0), (0.03, 0.006, 0.02))]
    lens += mirror(lens)
    bridge = cyl("Black_Bridge", (-0.012, 0, 0.005), (0.012, 0, 0.005), 0.004, 6)
    export(os.path.join(OUT, "Glasses.fbx"), [join(lens + [bridge], "Black_Glasses")])

    reset()  # VIP badge: gold star, faces -Y
    star = []
    for k in range(5):
        a = math.radians(90 + k * 72)
        star.append(cyl(f"Gold_S{k}", (0, 0, 0), (0.04 * math.cos(a), 0, 0.04 * math.sin(a)), 0.016, 6, r2=0.002))
    disc = cyl("Gold_Disc", (0, -0.004, 0), (0, 0.004, 0), 0.025, 16)
    export(os.path.join(OUT, "VipBadge.fbx"), [join(star + [disc], "Gold_Badge")])


# ------------------------------------------------------------------ tools and props
def tools():
    reset()  # pickaxe: origin = grip, head points forward (-Y) at the top (+Z)
    handle = cyl("Wood_Handle", (0, 0, -0.08), (0, 0, 0.55), 0.018, 10)
    head = join([cyl("Metal_HeadA", (0, 0.0, 0.5), (0, -0.25, 0.42), 0.03, 10, r2=0.006),
                 cyl("Metal_HeadB", (0, 0.0, 0.5), (0, 0.16, 0.46), 0.03, 10, r2=0.012),
                 blob("Metal_Hub", (0, 0, 0.5), (0.035, 0.04, 0.04))], "Metal_PickHead")
    export(os.path.join(OUT, "Pickaxe.fbx"), [handle, head])

    reset()  # spawn gun: origin = grip, barrel forward (-Y)
    body = rbox("Metal_GunBody", (0, -0.08, 0.05), (0.06, 0.26, 0.08), bevel=0.015)
    grip = rbox("Black_Grip", (0, 0.0, -0.04), (0.045, 0.06, 0.13), rot=(-15, 0, 0), bevel=0.012)
    barrel = cyl("Black_Barrel", (0, -0.2, 0.06), (0, -0.3, 0.06), 0.022, 14)
    tip = torus("Glow_Ring", (0, -0.3, 0.06), 0.024, 0.007, rot=(90, 0, 0))
    screen = rbox("Glow_Screen", (0, -0.05, 0.095), (0.045, 0.1, 0.006), bevel=0.003)
    export(os.path.join(OUT, "SpawnGun.fbx"), [body, grip, barrel, tip, screen])


def props():
    reset()
    crate = rbox("Wood_Crate", (0, 0, 0.25), (0.5, 0.5, 0.5), bevel=0.03)
    slats = join([rbox(f"Wood_Slat{i}", (0, -0.252, 0.08 + i * 0.17), (0.48, 0.02, 0.06), bevel=0.008) for i in range(3)], "Wood_Slats")
    export(os.path.join(OUT, "Crate.fbx"), [crate, slats])

    reset()
    barrel = cyl("Red_Barrel", (0, 0, 0), (0, 0, 0.85), 0.29, 20)
    rings = join([torus(f"Metal_R{i}", (0, 0, z), 0.29, 0.015) for i, z in enumerate((0.1, 0.42, 0.75))], "Metal_Rings")
    export(os.path.join(OUT, "Barrel.fbx"), [barrel, rings])

    reset()
    cone = cyl("Orange_Cone", (0, 0, 0.03), (0, 0, 0.7), 0.17, 16, r2=0.025)
    stripe = cyl("White_Stripe", (0, 0, 0.36), (0, 0, 0.46), 0.112, 16, r2=0.095)
    base = rbox("Orange_Base", (0, 0, 0.015), (0.42, 0.42, 0.03), bevel=0.01)
    export(os.path.join(OUT, "Cone.fbx"), [join([cone, base], "Orange_ConeBody"), stripe])

    reset()  # mine cart: origin at the rails, front = -Y
    tub = rbox("Metal_Tub", (0, 0, 0.55), (0.9, 1.3, 0.55), bevel=0.05)
    rim = torus("Wood_Rim", (0, 0, 0.83), 0.6, 0.03)
    rim.scale = (0.78, 1.1, 1)
    _select(rim)
    bpy.ops.object.transform_apply(scale=True)
    wheels = join([cyl(f"Black_W{i}", (x - 0.03 * math.copysign(1, x), y, 0.18), (x + 0.03 * math.copysign(1, x), y, 0.18), 0.17, 16)
                   for i, (x, y) in enumerate(((0.47, 0.42), (-0.47, 0.42), (0.47, -0.42), (-0.47, -0.42)))], "Black_Wheels")
    export(os.path.join(OUT, "MineCart.fbx"), [tub, rim, wheels])

    reset()  # ore rock with crystals
    rock = blob("Rock_Ore", (0, 0, 0.35), (0.55, 0.45, 0.4))
    bm = bmesh.new()
    bm.from_mesh(rock.data)
    random.seed(4)
    for v in bm.verts:
        v.co += v.normal * random.uniform(-0.05, 0.05)
    bm.to_mesh(rock.data)
    bm.free()
    crystals = join([cyl(f"Glow_C{i}", (x, y, 0.45), (x * 1.6, y * 1.6, 0.85 + 0.1 * i), 0.07, 6, r2=0.01)
                     for i, (x, y) in enumerate(((0.2, -0.15), (-0.15, -0.2), (0.05, 0.25)))], "Glow_Crystals")
    export(os.path.join(OUT, "OreRock.fbx"), [rock, crystals])

    reset()
    trunk = cyl("Wood_Trunk", (0, 0, 0), (0, 0, 2.2), 0.18, 10, r2=0.12)
    leaves = join([blob("Leaf_A", (0, 0, 2.6), (1.0, 1.0, 0.8)), blob("Leaf_B", (0.5, 0.3, 2.3), (0.7, 0.6, 0.55)),
                   blob("Leaf_C", (-0.45, -0.3, 2.35), (0.65, 0.65, 0.5))], "Leaf_Crown")
    export(os.path.join(OUT, "Tree.fbx"), [trunk, leaves])

    reset()
    pole = join([cyl("Black_Pole", (0, 0, 0), (0, 0, 4.0), 0.06, 10), cyl("Black_Arm", (0, 0, 3.95), (0, -0.7, 4.05), 0.04, 8)], "Black_Post")
    lamp = blob("Glow_Lamp", (0, -0.72, 3.95), (0.18, 0.12, 0.06))
    export(os.path.join(OUT, "LampPost.fbx"), [pole, lamp])

    reset()
    seat = join([rbox(f"Wood_Plank{i}", (0, -0.15 + i * 0.15, 0.45), (1.6, 0.12, 0.05), bevel=0.01) for i in range(3)]
                + [rbox(f"Wood_Back{i}", (0, 0.26, 0.6 + i * 0.15), (1.6, 0.04, 0.11), bevel=0.01) for i in range(2)], "Wood_Bench")
    legs = join([rbox(f"Black_L{i}", (x, 0, 0.22), (0.06, 0.5, 0.44), bevel=0.01) for i, x in enumerate((-0.7, 0.7))], "Black_Legs")
    export(os.path.join(OUT, "Bench.fbx"), [seat, legs])

    reset()  # car: origin at ground centre, front = -Y
    body = join([rbox("Paint_Lower", (0, 0, 0.55), (1.8, 4.2, 0.6), bevel=0.15),
                 rbox("Paint_Cabin", (0, 0.25, 1.05), (1.6, 2.2, 0.55), bevel=0.2)], "Paint_Car")
    glass = join([rbox("Glass_Front", (0, -0.86, 1.05), (1.5, 0.05, 0.42), rot=(-30, 0, 0), bevel=0.02),
                  rbox("Glass_Side", (0, 0.25, 1.08), (1.62, 1.8, 0.38), bevel=0.02)], "Glass_Windows")
    wheels = join([cyl(f"Rubber_W{i}", (x - 0.12 * math.copysign(1, x), y, 0.36), (x + 0.12 * math.copysign(1, x), y, 0.36), 0.36, 18)
                   for i, (x, y) in enumerate(((0.82, 1.3), (-0.82, 1.3), (0.82, -1.3), (-0.82, -1.3)))], "Rubber_Wheels")
    lights = join([blob("Yellow_HL", (x, -2.1, 0.65), (0.2, 0.03, 0.08)) for x in (-0.6, 0.6)], "Yellow_Lights")
    export(os.path.join(OUT, "Car.fbx"), [body, glass, wheels, lights])

    reset()  # computer terminal: screen faces -Y
    desk = rbox("Wood_Desk", (0, 0, 0.45), (1.4, 0.7, 0.9), bevel=0.03)
    monitor = rbox("Black_Monitor", (0, 0.1, 1.25), (1.1, 0.12, 0.7), bevel=0.04)
    stand = cyl("Black_Stand", (0, 0.12, 0.9), (0, 0.12, 0.92), 0.12, 16)
    export(os.path.join(OUT, "Computer.fbx"), [desk, join([monitor, stand], "Black_Monitor")])


# ------------------------------------------------------------------ preview renders (tools/.out)
def preview(model, out, dist, look_z):
    os.makedirs(PREVIEW, exist_ok=True)
    reset()
    bpy.ops.import_scene.fbx(filepath=os.path.join(OUT, model + ".fbx"))
    for o in bpy.context.scene.objects:
        if o.type != "MESH":
            continue
        key = "Nose" if o.name.startswith("Nose") else o.name.split("_")[0].split(".")[0]
        m = bpy.data.materials.new(key)
        m.diffuse_color = (*COLORS.get(key, (1, 0, 1)), 1)
        o.data.materials.clear()
        o.data.materials.append(m)
    scn = bpy.context.scene
    scn.render.engine = "BLENDER_WORKBENCH"
    scn.display.shading.color_type = "MATERIAL"
    scn.display.shading.light = "STUDIO"
    scn.render.resolution_x = 480
    scn.render.resolution_y = 480
    scn.world = bpy.data.worlds.new("w")
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    scn.collection.objects.link(cam)
    scn.camera = cam
    cam.location = Vector((dist * 0.6, -dist, look_z + 0.25 * dist))
    d = Vector((0, 0, look_z)) - cam.location
    cam.rotation_mode = "QUATERNION"
    cam.rotation_quaternion = d.to_track_quat("-Z", "Y")
    scn.render.filepath = os.path.join(PREVIEW, out + ".png")
    bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    monkey()
    hand()
    brute()
    crawler()
    statue()
    cosmetics()
    tools()
    props()
    preview("ProboscisMonkey", "p_monkey", 0.9, -0.2)
    preview("Brute", "p_brute", 4.2, 1.1)
    preview("Crawler", "p_crawler", 3.2, 0.5)
    preview("Car", "p_car", 7.0, 0.6)

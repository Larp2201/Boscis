"""Builds hats, tools, guns, props and scenery. Run: python3 tools/blender/make_props.py [Name ...]   (pip install bpy)"""
import os, sys, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
from kit import _only


def cyl(a, b, r, r2=None, seg=16, bevel=0.0):
    a, b = V(a), V(b); d = b - a
    bpy.ops.mesh.primitive_cone_add(vertices=seg, radius1=r, radius2=r if r2 is None else r2, depth=d.length, location=(a + b) / 2, rotation=d.to_track_quat("Z", "Y").to_euler())
    o = bpy.context.active_object
    _only(o); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    if bevel:
        m = o.modifiers.new("b", "BEVEL"); m.width = bevel; m.segments = 2; m.limit_method = "ANGLE"
        bpy.ops.object.modifier_apply(modifier="b")
    return o


def lathe(profile, seg=20):
    """Spin a (radius, height) outline round the Z axis."""
    bm = bmesh.new(); rows = []
    for r, z in profile:
        rows.append([bm.verts.new((max(r, 1e-4) * math.cos(k * 2 * math.pi / seg), max(r, 1e-4) * math.sin(k * 2 * math.pi / seg), z)) for k in range(seg)])
    for a, b in zip(rows, rows[1:]):
        for k in range(seg):
            bm.faces.new((a[k], a[(k + 1) % seg], b[(k + 1) % seg], b[k]))
    bm.faces.new(rows[0][::-1]); bm.faces.new(rows[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new("l"); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new("l", me); bpy.context.collection.objects.link(o)
    return o


def crisp(o, angle=35):
    """Smooth curves but keep hard edges sharp."""
    _only(o)
    m = o.modifiers.new("e", "EDGE_SPLIT"); m.split_angle = math.radians(angle)
    bpy.ops.object.modifier_apply(modifier="e")
    bpy.ops.object.shade_smooth()
    return o


def done(name, objs, paints=None, ao=0.5, dist=None, sharp=True):
    objs = flat(objs)
    if sharp:
        for o in objs:
            crisp(o)
    if dist is None:
        dist = max(max(o.dimensions) for o in objs) * 0.25
    shade(objs, paints or {}, ao=ao, dist=dist)
    export(name, objs)


def speck(amount=0.15, scale=30, tint=(1, 1, 1)):
    def f(p, n):
        k = 1 + noise.fractal(p * scale, 1, 2, 3) * amount
        return tuple(k * t for t in tint)
    return f


# ------------------------------------------------------------------ cosmetics (origin = top of head; glasses = between the eyes)
def HatParty():
    reset(); h = join([cyl((0, 0, -0.01), (0, 0, 0.19), 0.075, 0.004, 20)], "Red_Cone")
    dots = join([ball(((0.075 * (1 - z / .19)) * math.cos(a), (0.075 * (1 - z / .19)) * math.sin(a), z), 0.009, sub=1) for z, n, o in ((.02, 7, 0), (.065, 6, .4), (.11, 4, .1)) for a in [o + k * 2 * math.pi / n for k in range(n)]], "Yellow_Dots")
    done("HatParty", [h, dots, join([ball((0, 0, .195), .024, sub=2)], "White_Pom")], sharp=False)

def HatCrown():
    reset(); prof = [(.082, -.015), (.092, -.015), (.092, .045), (.082, .045)]
    band = lathe(prof, 24); pts = [cyl((.088 * math.cos(a), .088 * math.sin(a), .035), (.097 * math.cos(a), .097 * math.sin(a), .115), .021, .002, 5) for a in [k * math.pi / 3 for k in range(6)]]
    balls = [ball((.098 * math.cos(a), .098 * math.sin(a), .118), .009, sub=1) for a in [k * math.pi / 3 for k in range(6)]]
    gems = join([ball((.092 * math.cos(a), .092 * math.sin(a), .015), (.011, .011, .013), sub=1) for a in [math.pi / 6 + k * math.pi / 3 for k in range(6)]], "Red_Gems")
    done("HatCrown", [join([band] + pts + balls, "Gold_Crown"), gems, join([ball((0, 0, .015), (.08, .08, .06), sub=2)], "Purple_Velvet")])

def HatCowboy():
    reset()
    brim = fuse([ball((0, 0, 0), (.18, .15, .010)), both(ball((.15, 0, .026), (.05, .11, .012), (0, -42, 0)))], "b", .006, 3, 900)
    top = fuse([ball((0, 0, .045), (.088, .095, .07)), both(ball((.035, 0, .1), (.045, .08, .028)))], "t", .007, 3, 800)
    done("HatCowboy", [join([brim, top], "Leather_Cowboy"), join([ring((0, 0, .018), .09, .0085)], "Black_Band"), join([ball((0, -.1, .02), (.015, .006, .012), sub=1)], "Gold_Buckle")], {"Leather_Cowboy": speck(.2, 40)}, sharp=False)

def HatBeanie():
    reset(); cap = lathe([(.118, -.045), (.124, -.03), (.121, 0), (.108, .04), (.08, .07), (.04, .086), (.0, .09)], 28)
    for v in cap.data.vertices:
        a = math.atan2(v.co.y, v.co.x); v.co *= 1 + .018 * math.cos(a * 14)
    cuff = lathe([(.121, -.06), (.134, -.055), (.136, -.03), (.124, -.02)], 28)
    pom = fuse([ball((0, 0, .105), .034)], "White_Pom", .007, 0, 400, .009, 60)
    done("HatBeanie", [join([cap], "Blue_Beanie"), join([cuff], "White_Cuff"), pom], sharp=False)

def HatPropeller():
    reset(); q = []
    for k, m in enumerate(("Red", "Yellow", "Blue", "Green")):
        c = ball((0, 0, -.02), (.12, .115, .082), sub=3); bm = bmesh.new(); bm.from_mesh(c.data)
        a0 = k * math.pi / 2
        bmesh.ops.delete(bm, geom=[f for f in bm.faces if not (0 <= (math.atan2(f.calc_center_median().y, f.calc_center_median().x) - a0) % (2 * math.pi) < math.pi / 2) or f.calc_center_median().z < -.045], context="FACES")
        bm.to_mesh(c.data); bm.free(); q.append(join([c], m + "_Cap" + str(k)))
    peak = join([ball((0, -.125, -.03), (.075, .055, .008), (12, 0, 0), sub=2)], "Red_Peak")
    stem = join([cyl((0, 0, .05), (0, 0, .1), .007, seg=8), ball((0, 0, .102), .012, sub=1)], "Metal_Stem")
    bl = join([box((.065, 0, .1), (.12, .032, .005), (16, 0, 0), .002), box((-.065, 0, .1), (.12, .032, .005), (-16, 0, 0), .002)], "Yellow_Prop"); pivot(bl, (0, 0, .1))
    done("HatPropeller", q + [peak, stem, bl], sharp=False)

def Glasses():
    reset(); l = [ball((s * .0385, -.004, 0), (.034, .007, .027), sub=2) for s in (1, -1)]
    fr = [ring((s * .0385, -.003, 0), .031, .0042, (90, 0, 0), 20, 6) for s in (1, -1)] + [cyl((-.012, -.004, .008), (.012, -.004, .008), .0036, seg=8)] + [cyl((s * .068, 0, .006), (s * .108, .1, .006), .0036, seg=6) for s in (1, -1)]
    done("Glasses", [join(l, "Black_Lens"), join(fr, "Gold_Frame")], ao=.2, sharp=False)

def HatMiner():
    reset(); shell = lathe([(.124, -.05), (.129, -.045), (.127, .0), (.112, .045), (.082, .078), (.04, .096), (0, .1)], 28)
    ridge = tube([(0, -.115, .02), (0, -.075, .083), (0, 0, .102), (0, .075, .083), (0, .115, .02)], [.010, .014, .015, .014, .010], 8)
    brim = lathe([(.120, -.052), (.150, -.056), (.152, -.050), (.122, -.042)], 28)
    for v in brim.data.vertices: v.co.y -= .018 * step(0, .15, -v.co.y)
    done("HatMiner", [join([shell, ridge, brim], "Yellow_Helmet"), join([box((0, -.128, .012), (.05, .03, .05), bevel=.008), cyl((0, -.135, .012), (0, -.165, .012), .024, .030, 16, .002)], "Black_Lamp"), join([ball((0, -.166, .012), (.025, .008, .025), sub=2)], "Light_Bulb")])

def HatTop():
    reset(); done("HatTop", [join([lathe([(.0, -.02), (.155, -.026), (.172, -.012), (.166, -.004), (.10, -.004), (.088, .01), (.084, .12), (.098, .185), (.094, .192), (0, .194)], 32)], "Black_Top"), join([lathe([(.087, .004), (.0915, .004), (.0885, .036), (.084, .036)], 32)], "Red_Band")], ao=.35)

def HatWizard():
    reset(); c = tube([(0, 0, -.03), (0, .004, .07), (0, .02, .16), (0, .06, .24), (0, .125, .275)], [.106, .083, .053, .029, .008], 24)
    brim = lathe([(.09, -.03), (.185, -.044), (.19, -.038), (.10, -.012)], 32)
    for v in brim.data.vertices: v.co.z += .012 * math.sin(3 * math.atan2(v.co.y, v.co.x))
    stars = []
    for x, z, r in ((-.045, .045, .016), (.04, .09, .013), (0, .005, .012), (-.012, .125, .011), (.066, .03, .010)):
        y = -math.sqrt(max(0, (.107 - z * .33) ** 2 - x * x)); stars.append(ball((x, y, z), (r, .004, r), (0, 0, math.degrees(math.atan2(x, -y))), sub=1))
    done("HatWizard", [join([c, brim], "Purple_Wizard"), join(stars + [ring((0, .001, -.008), .101, .0075, a=28, b=6)], "Gold_Stars")], sharp=False)

def HatViking():
    reset(); shell = lathe([(.123, -.045), (.127, -.04), (.122, .01), (.1, .058), (.058, .088), (0, .098)], 28)
    bands = [ring((0, 0, -.036), .126, .009, a=28, b=6), tube([(0, -.124, -.03), (0, -.1, .06), (0, 0, .1), (0, .1, .06), (0, .124, -.03)], [.010] * 5, 8), box((0, -.137, -.062), (.022, .012, .062), bevel=.004)]
    horns = both(tube([(.112, 0, .0), (.175, -.004, .02), (.215, -.014, .085), (.205, -.03, .16)], [.032, .028, .019, .004], 12))
    done("HatViking", [join([shell], "Iron_Helmet"), join(bands + [ball((.125 * math.cos(a), .125 * math.sin(a), -.036), .008, sub=1) for a in [k * math.pi / 6 for k in range(12)]] + both(ring((.118, 0, .002), .031, .006, (0, 90, 0), 16, 6)), "Gold_Bands"), join(horns, "Bone_Horns")])

# Masks: made round the head (eyes at the origin, face towards -Y), then moved so the origin is the "Face" slot. The nose sticks out through a hole.
FACE = V((0, .128, -.026))
def _cut(o, tool, op="DIFFERENCE"):
    m = o.modifiers.new("c", "BOOLEAN"); m.operation = op; m.object = tool; m.solver = "EXACT"; _only(o); bpy.ops.object.modifier_apply(modifier="c"); bpy.data.objects.remove(tool); return o

def _shell(z0, z1, r=(.114, .158, .140), eyes=.027, nose=True, thick=.009, back=-.045, eye_z=.026, slant=0):
    """The front of an egg, cut off at the top, bottom and back, with holes for the eyes and the nose."""
    o = ball((0, 0, -.012), r, sub=5); _cut(o, ball((0, 0, -.012), tuple(x - thick for x in r), sub=5))
    _cut(o, box((0, back - .2, (z0 + z1) / 2), (.6, .4, z1 - z0), bevel=0), "INTERSECT")
    for s in (1, -1): _cut(o, ball((s * .039, -.13, eye_z), (eyes, .09, eyes * .82), (0, s * slant, 0), sub=3))
    if nose: _cut(o, box((0, -.16, -.052), (.062, .16, .104), bevel=.02))
    return o

def _onmask(x, z, r=(.114, .158, .140), out=0.0):
    k = max(.02, 1 - (x / r[0]) ** 2 - ((z + .012) / r[2]) ** 2); return V((x, -r[1] * math.sqrt(k) - out, z))

def _mask(name, objs, paints=None, sharp=True):
    objs = flat(objs)
    for o in objs:
        for v in o.data.vertices: v.co += FACE
    done(name, objs, paints or {}, ao=.35, dist=.04, sharp=sharp)

def _band(z, w=.012, r=(.118, .150)):
    o = lathe([(1, -w), (1.03, -w), (1.03, w), (1, w)], 32)
    for v in o.data.vertices: v.co = V((v.co.x * r[0], v.co.y * r[1], v.co.z + z))
    bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.y < -.05], context="VERTS"); bm.to_mesh(o.data); bm.free()   # behind the head only
    return o

def MaskBandit():
    reset(); o = _shell(-.012, .062, eyes=.0265, nose=False, back=.0); thin(o, 1400)
    tails = [box((s * .02, .158, .0), (.022, .004, .075), (14, s * 14, 0), .002) for s in (1, -1)]
    _mask("MaskBandit", [join([o, _band(.025, .030, (.112, .150))] + tails + [ball((0, .152, .026), (.016, .012, .014), sub=2)], "Black_Bandit")])

def MaskHockey():
    reset(); o = _shell(-.125, .098, eyes=.029); thin(o, 2200)
    holes = [ball(_onmask(x, z, out=-.001), (.0052, .004, .0052), sub=1) for x, z in ((-.052, -.03), (-.066, -.052), (-.046, -.066), (.052, -.03), (.066, -.052), (.046, -.066), (-.018, .088), (.018, .088), (-.03, -.098), (0, -.112), (.03, -.098), (-.066, .066), (.066, .066))]
    red = [box(_onmask(0, .072, out=-.002), (.020, .010, .040), (28, 0, 0), .002)] + [box(_onmask(s * .077, -.012, out=-.002), (.036, .008, .013), (0, s * 28, s * 38), .002) for s in (1, -1)]
    _mask("MaskHockey", [join([o], "Bone_Mask"), join(holes, "Black_Holes"), join(red, "Red_Marks"), join([_band(.03, .010, (.116, .15)), _band(-.05, .010, (.112, .145))], "Leather_Straps")], {"Bone_Mask": speck(.12, 30)})

def MaskTiki():
    reset(); r = (.118, .160, .152); o = _shell(-.140, .128, r, eyes=.027); thin(o, 2200)
    brow = [box(_onmask(s * .042, .062, r, .006), (.074, .020, .022), (0, s * -16, s * 14), .006) for s in (1, -1)] + [box(_onmask(0, .10, r, .003), (.03, .014, .05), (30, 0, 0), .006)]
    lips = [box(_onmask(0, -.108, r, .004), (.105, .020, .040), (-24, 0, 0), .010)]
    teeth = [box(_onmask(x, -.106, r, .016), (.012, .010, .026), (-24, 0, 0), .002) for x in (-.034, -.0205, -.007, .007, .0205, .034)]
    leaf = [box(_onmask(x, .118, r, -.03) + V((0, 0, .035 + .02 * math.cos(x * 24))), (.026, .008, .10), (10, x * 330, 0), .006) for x in (-.07, -.042, -.014, .014, .042, .07)]
    stripes = [box(_onmask(s * .083, z, r, -.002), (.026, .008, .009), (0, 0, s * 42), .002) for s in (1, -1) for z in (-.02, -.042, -.064)]
    _mask("MaskTiki", [join([o] + brow, "Wood_Tiki"), join(lips, "Red_Lips"), join(teeth, "Bone_Teeth"), join(leaf, "Leaf_Hair"), join(stripes, "White_Paint"), join([_band(.02, .012, (.118, .152))], "Rope_Strap")], {"Wood_Tiki": speck(.3, 18)})

def MaskSkull():
    reset(); r = (.117, .161, .147); o = _shell(-.104, .125, r, eyes=.031, eye_z=.024, slant=14); thin(o, 2200)
    cheek = both(ball(_onmask(.070, -.032, r, -.012), (.026, .024, .015), (0, 24, 0), sub=2)); brow = both(ball(_onmask(.040, .060, r, -.008), (.034, .018, .012), (0, 12, 0), sub=2))
    teeth = [box(_onmask(x, -.106, r, .001), (.013, .012, .026), (-20, 0, x * -300), .004) for x in (-.052, -.0375, -.0225, -.0075, .0075, .0225, .0375, .052)]
    rims = [ring(_onmask(s * .039, .024, r, .0005), .029, .0045, (90, 0, s * 18), 20, 6) for s in (1, -1)]
    _mask("MaskSkull", [join([o] + cheek + brow + teeth, "Bone_Skull"), join(rims, "Black_Rims"), join([_band(.03, .010, (.116, .15))], "Black_Strap")], {"Bone_Skull": speck(.16, 22)})

def MaskRobot():
    reset(); r = (.119, .162, .146); o = _shell(-.112, .118, r, eyes=.030, back=.0); thin(o, 2200)
    eyes = [ring(_onmask(s * .039, .026, r, -.001), .028, .0048, (90, 0, s * 18), 20, 6) for s in (1, -1)]
    grill = [box(_onmask(x, -.098, r, .0), (.007, .010, .030), (-20, 0, 0), .002) for x in (-.045, -.03, -.015, 0, .015, .03, .045)]
    ears = both(cyl((.112, .0, .02), (.142, .0, .02), .034, .030, 18, .004)); ant = [cyl((.134, 0, .045), (.150, 0, .175), .0035, seg=8)]
    bolts = [ball(_onmask(x, z, r), .0062, sub=1) for x, z in ((-.05, .092), (.05, .092), (-.084, -.05), (.084, -.05), (0, .108))]
    _mask("MaskRobot", [join([o], "Metal_Face"), join(ears + ant + grill, "Gunmetal_Parts"), join(eyes + [ball((.150, 0, .18), .010, sub=2)], "Glow_Eyes"), join(bolts, "Copper_Bolts"), join([_band(.03, .010, (.114, .150))], "Black_Strap")])

def VipBadge():
    reset(); bm = bmesh.new(); pts = []
    for k in range(10):
        a = math.pi / 2 + k * math.pi / 5; r = .042 if k % 2 == 0 else .019; pts.append((r * math.cos(a), r * math.sin(a)))
    f = [bm.verts.new((x, -.003, z)) for x, z in pts]; b = [bm.verts.new((x, .004, z)) for x, z in pts]; c = bm.verts.new((0, -.011, 0))
    for k in range(10):
        j = (k + 1) % 10; bm.faces.new((f[k], f[j], c)); bm.faces.new((f[k], b[k], b[j], f[j]))
    bm.faces.new(b); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); me = bpy.data.meshes.new("s"); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new("s", me); bpy.context.collection.objects.link(o)
    done("VipBadge", [crisp(join([o], "Gold_Badge"), 10)], ao=.1)


# ------------------------------------------------------------------ tools and guns
# Held things: origin = grip, business end forward (-Y), up +Z.
def Pickaxe():
    reset(); h = join([tube([(0, 0, -.12), (0, .004, .1), (0, -.004, .35), (0, 0, .58)], [.0175, .0155, .016, .019], 10)], "Wood_Handle")
    hd = fuse([tube([(0, -.30, .44), (0, -.17, .52), (0, 0, .55), (0, .13, .525), (0, .22, .47)], [.005, .02, .03, .023, .014])], "Metal_Head", .009, 1, 700)
    hub = join([box((0, 0, .55), (.055, .07, .06), bevel=.01)], "Iron_Hub"); wrap = join([ring((0, 0, z), .0165, .005, a=12, b=6) for z in (-.09, -.078, -.066, -.054, -.042)], "Leather_Wrap")
    done("Pickaxe", [h, hd, hub, wrap], {"Wood_Handle": speck(.3, 40)}, dist=.08)

def SpawnGun():
    """Chunky utility gun: fat white body, a coil round the muzzle, a prong either side and a little screen that faces you."""
    reset()
    prong = [box((s * .040, -.285, .066 + t * .028), (.012, .10, .016), (t * 6, 0, s * 5), .004) for s in (1, -1) for t in (1, -1)]
    done("SpawnGun", [
        join([box((0, -.095, .066), (.078, .21, .092), bevel=.022), box((0, .028, .070), (.060, .075, .070), bevel=.018), box((0, -.10, .118), (.044, .13, .022), bevel=.008)], "White_Body"),
        join([box((0, .006, -.036), (.040, .056, .13), (-14, 0, 0), .014), cyl((0, -.195, .066), (0, -.235, .066), .046, .042, 20, .004), box((0, -.095, .018), (.05, .16, .018), bevel=.006), box((0, .058, .070), (.040, .03, .046), bevel=.01)] + prong, "Black_Grip"),
        join([ring((0, -.245 - k * .018, .066), .034 - k * .002, .0052, (90, 0, 0), 20, 6) for k in range(3)] + [ball((0, -.262, .066), (.016, .034, .016), sub=2)] + both(box((.0400, -.10, .076), (.003, .12, .012), bevel=.001), box((.0400, -.10, .054), (.003, .07, .006), bevel=.001)), "Glow_Coil"),
        join([box((0, -.022, .148), (.094, .016, .070), (-24, 0, 0), .007), box((0, -.045, .124), (.03, .04, .03), bevel=.006)], "Black_Frame"),
        join([box((0, -.0128, .1515), (.082, .002, .058), (-24, 0, 0), 0)], "Screen_Display"),
        join([ring((0, -.055, .002), .024, .0042, (0, 90, 0), 14, 6), box((0, -.046, .008), (.008, .010, .026), (18, 0, 0), .003)], "Gunmetal_Guard")], dist=.06)

def OreBag():
    """A sack with its mouth open to the top; origin = the middle of the bottom."""
    reset(); prof = [(.0, .004), (.085, .0), (.135, .03), (.158, .095), (.148, .17), (.112, .225), (.098, .245), (.122, .285)]
    o = lathe(prof + [(.112, .283), (.088, .244), (.08, .23), (.0, .215)], 28)
    for v in o.data.vertices:
        a = math.atan2(v.co.y, v.co.x); k = .045 * step(.05, .25, v.co.z)
        v.co.x *= 1 + k * math.cos(a * 9); v.co.y *= .86 * (1 + k * math.cos(a * 9)); v.co += V((0, 0, 1)) * noise.noise(v.co * 16) * .008
    bag = join([o], "Leather_Sack")
    done("OreBag", [bag, join([ring((0, 0, .242), .099, .0085, a=24, b=6), tube([(.09, -.04, .24), (.12, -.07, .20), (.115, -.085, .14)], [.006, .006, .008], 6)], "Rope_Tie"),
        join([tube([(-.10, .02, .25), (-.13, .03, .36), (0, .04, .44), (.13, .03, .36), (.10, .02, .25)], [.010] * 5, 6)], "Leather_Strap"),
        join([box((0, -.139, .115), (.085, .012, .085), (6, 0, 0), .004)], "Wood_Patch")], {"Leather_Sack": speck(.25, 24)}, dist=.08, sharp=False)

def _barrel(y0, y1, r, z=.045): return cyl((0, y0, z), (0, y1, z), r, seg=14)

def Pistol():
    reset(); done("Pistol", [join([box((0, -.085, .05), (.032, .2, .04), bevel=.006), box((0, -.16, .073), (.006, .012, .01), bevel=.001), box((0, -.0, .073), (.016, .01, .01), bevel=.001)], "Gunmetal_Slide"),
        join([box((0, .004, -.03), (.03, .05, .115), (-13, 0, 0), .009), box((0, -.09, .022), (.028, .15, .022), bevel=.005), ring((0, -.05, .003), .02, .0035, (0, 90, 0), 12, 6)], "Black_Frame"), join([_barrel(-.185, -.2, .010)], "Metal_Muzzle")], dist=.05)

def Revolver():
    reset(); done("Revolver", [join([_barrel(-.05, -.25, .014, .06), box((0, -.03, .045), (.028, .1, .055), bevel=.008), box((0, -.24, .08), (.005, .015, .014), bevel=.001), cyl((0, -.05, .036), (0, -.21, .036), .007, seg=8)], "Gold_Frame"),
        join([cyl((0, -.005, .05), (0, -.065, .05), .027, seg=12, bevel=.004)], "Metal_Cylinder"), join([tube([(0, .02, .03), (0, .035, -.02), (0, .055, -.075)], [.018, .02, .023], 10)], "Wood_Grip"), join([ring((0, -.03, .002), .02, .0035, (0, 90, 0), 12, 6), box((0, .022, .07), (.01, .025, .03), (25, 0, 0), .003)], "Metal_Guard")], dist=.05)

def Shotgun():
    reset(); done("Shotgun", [join([cyl((s * .013, -.12, .055), (s * .013, -.56, .055), .0135, seg=12) for s in (1, -1)] + [box((0, -.08, .05), (.046, .14, .055), bevel=.008)], "Gunmetal_Barrels"),
        join([box((0, -.30, .03), (.045, .17, .032), bevel=.012), tube([(0, -.01, .03), (0, .06, .0), (0, .18, -.02), (0, .27, -.03)], [.02, .022, .03, .034], 10)], "Wood_Stock"), join([ring((0, -.045, .005), .02, .0035, (0, 90, 0), 12, 6)], "Metal_Guard")], {"Wood_Stock": speck(.3, 40)}, dist=.07)

def Sniper():
    reset(); done("Sniper", [join([_barrel(-.2, -.82, .010, .05), cyl((0, -.78, .05), (0, -.86, .05), .017, seg=12), box((0, -.1, .045), (.04, .28, .05), bevel=.008)], "Gunmetal_Barrel"),
        join([box((0, .12, .02), (.036, .26, .065), bevel=.012), box((0, .002, -.035), (.03, .045, .09), (-14, 0, 0), .009), box((0, -.27, .03), (.04, .2, .035), bevel=.01), box((0, -.1, .0), (.024, .06, .06), bevel=.005)], "Camo_Stock"),
        join([cyl((0, .0, .105), (0, -.2, .105), .017, seg=14), cyl((0, -.18, .105), (0, -.235, .105), .019, .026, 14), cyl((0, .03, .105), (0, .0, .105), .021, .018, 14), box((0, -.05, .083), (.012, .02, .03), bevel=.002), box((0, -.14, .083), (.012, .02, .03), bevel=.002)], "Black_Scope"), join([ball((0, -.236, .105), (.023, .004, .023), sub=2)], "Glow_Lens")], dist=.08)

def Minigun():
    reset(); spin = join([cyl((.024 * math.cos(a), -.14, .05 + .024 * math.sin(a)), (.024 * math.cos(a), -.62, .05 + .024 * math.sin(a)), .0095, seg=8) for a in [k * math.pi / 3 for k in range(6)]] + [cyl((0, y, .05), (0, y - .02, .05), .040, seg=18) for y in (-.18, -.38, -.58)], "Metal_Spin"); pivot(spin, (0, -.3, .05))
    done("Minigun", [spin, join([cyl((0, .07, .05), (0, -.15, .05), .056, seg=18, bevel=.01), box((0, -.03, .115), (.03, .13, .035), bevel=.01), box((0, .003, -.035), (.034, .05, .1), (-12, 0, 0), .01)], "Gunmetal_Body"), join([cyl((-.04, -.0, -.01), (-.12, -.0, -.03), .055, seg=18, bevel=.008)], "Olive_AmmoDrum"), join([ring((0, -.02, .05), .058, .006, (90, 0, 0))], "Yellow_Stripe")], dist=.09)

def BananaShape(scale=1.0, origin=(0, 0, 0)):
    s = scale; o = V(origin); pts = [(0, .1, .05), (0, .055, .012), (0, 0, -.002), (0, -.055, .012), (0, -.1, .05)]
    b = tube([o + V(p) * s for p in pts], [r * s for r in (.012, .023, .026, .022, .010)], 5)
    return [b], [cyl(o + V((0, .1, .05)) * s, o + V((0, .118, .078)) * s, .008 * s, .007 * s, 6), ball(o + V((0, -.108, .06)) * s, .0085 * s, sub=1)]

def Banana():
    reset(); y, t = BananaShape(); done("Banana", [join(y, "Banana_Skin"), join(t, "Leather_Tips")], {"Banana_Skin": speck(.14, 26, (1, .98, .9))}, ao=.25, dist=.03, sharp=False)

def BananaGun():
    reset(); y, t = BananaShape(1.9, (0, -.12, .03)); done("BananaGun", [join(y, "Banana_Body"), join(t + [box((0, .003, -.035), (.032, .046, .1), (-14, 0, 0), .01)], "Leather_Grip"), join([ring((0, -.31, .125), .02, .007, (125, 0, 0), 14, 6), ring((0, -.045, -.005), .02, .0035, (0, 90, 0), 12, 6)], "Metal_Muzzle")], {"Banana_Body": speck(.14, 18, (1, .98, .9))}, ao=.3, dist=.06, sharp=False)

def Launcher():
    reset(); done("Launcher", [join([cyl((0, .2, .06), (0, -.38, .06), .05, seg=20), cyl((0, -.36, .06), (0, -.44, .06), .05, .066, 20), cyl((0, .19, .06), (0, .27, .06), .05, .064, 20)], "Olive_Tube"),
        join([box((0, .003, -.035), (.034, .05, .1), (-12, 0, 0), .01), box((0, -.17, -.02), (.03, .04, .08), bevel=.008), box((.05, -.05, .09), (.02, .07, .05), bevel=.005), cyl((0, -.435, .06), (0, -.442, .06), .056, seg=20)], "Black_Parts"), join([ring((0, y, .06), .0515, .004, (90, 0, 0)) for y in (-.3, .12)], "Yellow_Rings")], dist=.09)


# ------------------------------------------------------------------ the roulette cannon and chess pieces
def RouletteCannon():
    """Six-chamber banana cannon that swings round the table. Origin = the turntable, barrel forward."""
    reset(); drum = join([cyl((.13 * math.cos(a), .16, .62 + .13 * math.sin(a)), (.13 * math.cos(a), -.18, .62 + .13 * math.sin(a)), .062, seg=14) for a in [k * math.pi / 3 for k in range(6)]] + [cyl((0, .14, .62), (0, -.16, .62), .14, seg=24, bevel=.02)], "Gold_Drum"); pivot(drum, (0, 0, .62))
    done("RouletteCannon", [drum, join([cyl((0, -.18, .75), (0, -.72, .75), .075, .085, 20), cyl((0, -.7, .75), (0, -.8, .75), .1, .11, 20, .01), cyl((0, .16, .62), (0, .3, .62), .16, .07, 20, .015)], "Red_Barrel"), join([cyl((0, -.795, .75), (0, -.805, .75), .08, seg=20)], "Black_Bore"),
        join([both(box((.23, 0, .4), (.06, .22, .52), bevel=.02)), cyl((0, 0, .0), (0, 0, .09), .42, .38, 28, .015), cyl((0, 0, .08), (0, 0, .2), .3, .26, 24, .015), cyl((-.26, 0, .62), (.26, 0, .62), .035, seg=12)], "Wood_Mount"), join([ring((0, 0, .1), .385, .015, a=32)] + [ring((0, y, .75), .083, .012, (90, 0, 0)) for y in (-.3, -.5)], "Gold_Trim")], dist=.2)

PIECES = {"Pawn": [(0, .15), (.16, .15), (.16, .2), (.12, .24), (.075, .3), (.055, .48), (.075, .52), (.11, .53), (.11, .56), (.06, .57)],
          "Rook": [(0, .15), (.18, .15), (.18, .21), (.14, .25), (.10, .32), (.085, .6), (.11, .65), (.14, .67), (.14, .82), (.10, .82), (.10, .75), (0, .75)],
          "Bishop": [(0, .15), (.17, .15), (.17, .21), (.13, .25), (.08, .32), (.06, .62), (.10, .65), (.10, .68), (.06, .69), (.095, .77), (.09, .86), (.045, .95), (.02, .97), (.032, 1.0), (0, 1.03)],
          "Queen": [(0, .15), (.19, .15), (.19, .22), (.14, .26), (.09, .34), (.065, .74), (.12, .78), (.12, .81), (.075, .83), (.12, 1.02), (.10, 1.02), (.06, .97), (0, 1.0)],
          "King": [(0, .15), (.20, .15), (.20, .22), (.15, .26), (.10, .34), (.075, .8), (.13, .84), (.13, .87), (.08, .89), (.12, 1.06), (.09, 1.09), (0, 1.11)],
          "Knight": [(0, .15), (.17, .15), (.17, .21), (.13, .25), (.10, .32), (.12, .36), (0, .37)]}

def _piece(k):
    reset(); parts = [lathe([(r, z - .15) for r, z in PIECES[k]], 22)]
    if k == "Pawn": parts.append(ball((0, 0, .50), .085))
    if k == "Rook":
        parts = [lathe([(r, z - .15) for r, z in PIECES[k][:7]] + [(.14, .52), (.14, .60), (0, .60)], 22)] + [box((.118 * math.cos(a), .118 * math.sin(a), .635), (.045, .055, .08), (0, 0, math.degrees(a)), .006) for a in [i * math.pi / 3 for i in range(6)]]
    if k == "Queen": parts += [ball((.112 * math.cos(a), .112 * math.sin(a), .885), .02, sub=1) for a in [i * math.pi / 4 for i in range(8)]] + [ball((0, 0, .875), .035, sub=2)]
    if k == "King": parts += [box((0, 0, 1.03), (.03, .03, .15), bevel=.005), box((0, 0, 1.045), (.1, .03, .03), bevel=.005)]
    if k == "Knight": parts.append(fuse([tube([(0, .06, .18), (0, .055, .4), (0, -.0, .55), (0, -.09, .53), (0, -.17, .43)], [.1, .085, .07, .055, .04]), both(cone((.03, .02, .58), (.045, .03, .68), .022)), [cone((0, .10, z), (0, .17, z + .05), .03) for z in (.3, .38, .46, .54)]], "k", .011, 2, 900))
    done("Piece" + k, [join(parts, "Piece_Body")], ao=.5, dist=.15)
for _k in PIECES: globals()["Piece" + _k] = (lambda k: (lambda: _piece(k)))(_k)


# ------------------------------------------------------------------ props
def Crate():
    reset(); core = [box((0, 0, .25), (.46, .46, .46), bevel=.005)]; fr = []
    for s in (1, -1):
        for t in (1, -1): fr += [box((s * .225, t * .225, .25), (.05, .05, .5), bevel=.007), box((0, s * .225, .25 + t * .225), (.397, .046, .046), bevel=.006), box((s * .225, 0, .25 + t * .225), (.046, .397, .046), bevel=.006)]
        fr += [box((0, s * .236, .25), (.56, .02, .055), (0, 38, 0), .004), box((s * .236, 0, .25), (.02, .56, .055), (38, 0, 0), .004)]
    done("Crate", [join(core, "Wood_Core"), join(fr, "Plank_Frame")], {"Wood_Core": speck(.25, 12, (.72, .7, .68)), "Plank_Frame": speck(.3, 16)}, ao=.6, dist=.12)

def Barrel():
    reset(); done("Barrel", [join([lathe([(0, 0), (.27, 0), (.285, .02), (.285, .27), (.30, .285), (.285, .30), (.285, .57), (.30, .585), (.285, .60), (.285, .85), (.27, .87), (.255, .87), (.25, .85), (0, .85)], 26)], "Red_Barrel"), join([cyl((.12, .08, .85), (.12, .08, .875), .035, seg=10), cyl((-.1, -.1, .85), (-.1, -.1, .87), .022, seg=10)], "Metal_Caps"), join([box((0, -.287, .43), (.16, .01, .16), (0, 45, 0), .002)], "Yellow_Sign")], {"Red_Barrel": speck(.22, 7)}, ao=.55, dist=.2)

def Cone():
    reset(); done("Cone", [join([lathe([(.155, .03), (.15, .05), (.112, .24)], 20), lathe([(.085, .38), (.062, .5)], 20), lathe([(.04, .6), (.025, .7), (.015, .71)], 20), box((0, 0, .018), (.42, .42, .036), bevel=.012)], "Orange_Body"), join([lathe([(.112, .24), (.085, .38)], 20), lathe([(.062, .5), (.04, .6)], 20)], "White_Stripe")], {"Orange_Body": speck(.15, 10)}, dist=.15)

def MineCart():
    reset(); bm = bmesh.new(); rows = []
    for w, l, z in ((.36, .5, .32), (.46, .66, .82), (.41, .61, .82), (.31, .45, .37)):
        rows.append([bm.verts.new((x * w, y * l, z)) for x, y in ((1, 1), (-1, 1), (-1, -1), (1, -1))])
    for a, b in zip(rows, rows[1:]):
        for k in range(4): bm.faces.new((a[k], a[(k + 1) % 4], b[(k + 1) % 4], b[k]))
    bm.faces.new(rows[0][::-1]); bm.faces.new(rows[-1]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); me = bpy.data.meshes.new("t"); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new("t", me); bpy.context.collection.objects.link(o)
    bands = [box((s * .425, y, .58), (.03, .06, .52), (0, s * 11, 0), .006) for s in (1, -1) for y in (-.3, .3)] + [box((s * .45, 0, .82), (.05, 1.38, .045), bevel=.012) for s in (1, -1)] + [box((0, s * .65, .82), (.94, .05, .045), bevel=.012) for s in (1, -1)]
    riv = [ball((s * .47, y, z), .015, sub=1) for s in (1, -1) for y in (-.3, .3) for z in (.5, .65, .78)]
    wh = [cyl((s * .43, y, .17), (s * .5, y, .17), .165, seg=20, bevel=.01) for s in (1, -1) for y in (-.36, .36)] + [cyl((-.45, y, .17), (.45, y, .17), .03, seg=8) for y in (-.36, .36)]
    done("MineCart", [join([o], "Rust_Tub"), join(bands + riv, "Iron_Bands"), join(wh, "Gunmetal_Wheels"), join([box((0, 0, .29), (.62, 1.15, .08), bevel=.01)], "Wood_Bed")], {"Rust_Tub": speck(.35, 6)}, ao=.6, dist=.3)

def _stone(loc, r, seed, sub=3, rough=.4):
    o = ball(loc, r, sub=sub); m = max(r)
    for v in o.data.vertices:
        v.co += (v.co - V(loc)) * noise.fractal(V(v.co) * (1.5 / m) + V((seed, 0, seed)), 1, 2, 3) * rough
    d = o.modifiers.new("d", "DECIMATE"); d.decimate_type = "DISSOLVE"; d.angle_limit = math.radians(14); _only(o); bpy.ops.object.modifier_apply(modifier="d")
    return o

def OreRock():
    reset(); rock = join([_stone((0, 0, .32), (.5, .43, .4), 4), _stone((.38, .15, .14), (.24, .22, .2), 6), _stone((-.35, -.2, .13), (.22, .2, .18), 9)], "Rock_Ore"); cr = []
    random.seed(5)
    for x, y, z, r, l in ((.22, -.2, .55, .06, .34), (.1, -.28, .5, .045, .24), (-.2, -.22, .5, .055, .3), (-.05, .1, .66, .07, .38), (.3, .12, .5, .05, .26), (-.3, .1, .48, .045, .24), (.02, -.4, .3, .04, .18)):
        d = V((x, y, max(.1, z - .25))).normalized(); a = V((x, y, z)); cr += [cyl(a - d * .1, a + d * l * .6, r, r * .92, 6), cyl(a + d * l * .6, a + d * l, r * .92, .003, 6)]
    for o in (rock,): _only(o); bpy.ops.object.shade_flat()
    c = join(cr, "Glow_Crystals"); shade([rock, c], {"Rock_Ore": speck(.4, 5)}, ao=.6, dist=.25)
    for o in (rock, c): crisp(o, 5)
    shade([rock, c], {"Rock_Ore": speck(.4, 5)}, ao=.6, dist=.25); export("OreRock", [rock, c])

def Boulder():
    reset(); r = join([_stone((0, 0, .4), (.75, .6, .55), 3), _stone((.55, .2, .2), (.35, .3, .3), 5)], "Rock_Boulder"); crisp(r, 8); shade([r], {"Rock_Boulder": speck(.4, 4)}, ao=.5, dist=.4); export("Boulder", [r])

def Tree():
    reset(); random.seed(3)
    tr = fuse([tube([(0, 0, -.1), (.03, .02, .7), (-.04, 0, 1.4), (.05, 0, 2.1)], [.2, .14, .12, .09]), tube([(0, 0, 1.3), (.3, .1, 1.75), (.55, .15, 2.1)], [.08, .06, .04]), tube([(0, 0, 1.5), (-.3, -.15, 1.9), (-.5, -.2, 2.2)], [.07, .05, .035])] + [tube([(0, 0, .15), (.28 * math.cos(a), .28 * math.sin(a), .02), (.42 * math.cos(a), .42 * math.sin(a), -.06)], [.09, .06, .03]) for a in (.3, 1.7, 2.9, 4.1, 5.3)], "Bark_Trunk", .035, 2, 900, .015, 8)
    lv = [_leafball(p, r, i) for i, (p, r) in enumerate((((0, 0, 2.75), .85), ((.6, .2, 2.4), .6), ((-.55, -.25, 2.45), .62), ((.1, -.6, 2.3), .5), ((-.15, .6, 2.35), .52)))]
    leaf = join(lv, "Leaf_Crown"); shade([tr, leaf], {"Bark_Trunk": speck(.4, 9), "Leaf_Crown": _leafpaint(1.6, 3.5)}, ao=.55, dist=.7); export("Tree", [tr, leaf])

def _leafball(p, r, seed):
    o = ball(p, r, sub=3)
    for v in o.data.vertices:
        d = noise.fractal(V(v.co) * 3.2 + V((seed * 3, 0, 0)), 1, 2, 2); v.co += (v.co - V(p)) * d * .34
    m = o.modifiers.new("d", "DECIMATE"); m.ratio = .55; _only(o); bpy.ops.object.modifier_apply(modifier="d")
    return o

def _leafpaint(z0, z1):
    def f(p, n):
        k = .62 + .5 * step(z0, z1, p.z) + noise.fractal(p * 6, 1, 2, 2) * .22
        return mix((k * .8, k, k * .9), (k, k, k * .7), step(-.2, .9, n.z))
    return f

def JungleTree():
    """Huge trunk for the treehouse map: 16 m tall, 1.6 m thick."""
    reset(); tr = fuse([tube([(0, 0, -1), (0, 0, 2), (.2, .1, 7), (-.1, 0, 12), (0, 0, 16)], [1.35, .95, .8, .75, .6])] + [tube([(.3 * math.cos(a), .3 * math.sin(a), 3.0), (1.2 * math.cos(a), 1.2 * math.sin(a), 1.0), (2.3 * math.cos(a), 2.3 * math.sin(a), -.4)], [.4, .42, .25]) for a in [k * 2 * math.pi / 7 + .2 * math.sin(k * 3) for k in range(7)]] + [tube([(0, 0, z), (1.8 * math.cos(a), 1.8 * math.sin(a), z + 1.0), (3.6 * math.cos(a), 3.6 * math.sin(a), z + 1.5)], [.35, .25, .14]) for z, a in ((12.5, .5), (13.2, 2.4), (13.6, 4.4), (14.4, 5.6))], "Bark_Giant", .13, 2, 2200, .08, 2.2)
    lv = [_leafball(p, r, i) for i, (p, r) in enumerate((((0, 0, 17.5), 3.6), ((3.4, 1.8, 15.6), 2.4), ((-2.9, 2.6, 16), 2.5), ((-1.2, -3.6, 15.8), 2.4), ((3.0, -2.6, 16.2), 2.3)))]
    leaf = join(lv, "Jungle_Crown"); shade([tr, leaf], {"Bark_Giant": speck(.45, 2.4), "Jungle_Crown": _leafpaint(13, 20)}, ao=.55, dist=2.4); export("JungleTree", [tr, leaf])

def _frond(base, a, l, droop, w, bm, rows=8):
    d = V((math.cos(a), math.sin(a), 0)); s = V((-math.sin(a), math.cos(a), 0)); prev = None
    for i in range(rows + 1):
        t = i / rows; c = V(base) + d * l * t + V((0, 0, l * (.35 * t - droop * t * t))); ww = w * math.sin(min(1, t * .92 + .1) * math.pi) ** .6 * (1 if i % 2 else .62) + .004
        r = [bm.verts.new(c + s * ww - V((0, 0, ww * .45))), bm.verts.new(c), bm.verts.new(c - s * ww - V((0, 0, ww * .45)))]
        if prev:
            for k in (0, 1):
                bm.faces.new((prev[k], prev[k + 1], r[k + 1], r[k])); bm.faces.new((bm.verts.new(r[k].co + V((0, 0, -.004))), bm.verts.new(r[k + 1].co + V((0, 0, -.004))), bm.verts.new(prev[k + 1].co + V((0, 0, -.004))), bm.verts.new(prev[k].co + V((0, 0, -.004)))))
        prev = r

def _fronds(base, n, l, droop, w):
    bm = bmesh.new()
    for k in range(n): _frond(base, k * 2 * math.pi / n + .2 * math.sin(k * 7), l * (1 + .15 * math.sin(k * 3)), droop * (1 + .3 * math.sin(k * 5)), w, bm)
    me = bpy.data.meshes.new("f"); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new("f", me); bpy.context.collection.objects.link(o); return o

def Palm():
    reset(); tr = join([tube([(0, 0, -.1), (.12, 0, 1.2), (.38, 0, 2.6), (.75, 0, 3.8)], [.2, .14, .12, .11], 10)], "Bark_Palm")
    lv = join([_fronds((.76, 0, 3.85), 10, 1.9, .85, .24)], "Leaf_Palm"); nuts = join([ball((.76 + .16 * math.cos(a), .16 * math.sin(a), 3.7), .1, sub=2) for a in (0, 2.1, 4.2)], "Leather_Coconuts")
    shade([tr, lv, nuts], {"Bark_Palm": lambda p, n: (lambda k: (k, k, k))(.8 + .25 * math.sin(p.z * 26)), "Leaf_Palm": speck(.35, 4)}, ao=.4, dist=.5); export("Palm", [tr, lv, nuts])

def Fern():
    reset(); lv = join([_fronds((0, 0, .05), 9, .75, .75, .11)], "Jungle_Fern"); shade([lv], {"Jungle_Fern": lambda p, n: (lambda k: (k, k, k))(.6 + step(0, .6, p.length) * .5)}, ao=.3, dist=.3); export("Fern", [lv])

def LampPost():
    reset()
    post = join([lathe([(0, 0), (.16, 0), (.16, .08), (.1, .14), (.075, .5), (.05, .6), (.045, 3.6), (.03, 3.9)], 14),
                 tube([(0, 0, 3.8), (0, -.2, 4.12), (0, -.62, 4.16)], [.032, .03, .026], 8), cyl((0, -.7, 4.02), (0, -.7, 4.16), .19, .06, 16)], "Black_Post")
    done("LampPost", [post, join([ball((0, -.7, 4.0), (.13, .13, .08), sub=2)], "Light_Lamp")], dist=.3)

def Bench():
    reset(); w = [box((0, -.16 + i * .135, .45), (1.6, .115, .045), bevel=.012) for i in range(3)] + [box((0, .245 + i * .035, .62 + i * .15), (1.6, .04, .115), (-13, 0, 0), .012) for i in range(2)]
    l = [tube([(x, -.2, 0), (x, -.18, .25), (x, -.16, .42), (x, .14, .42), (x, .22, .5), (x, .3, .88)], [.026] * 6, 6) for x in (-.68, .68)] + [tube([(x, .22, 0), (x, .16, .25), (x, .14, .42)], [.026] * 3, 6) for x in (-.68, .68)]
    done("Bench", [join(w, "Plank_Seat"), join(l, "Black_Legs")], {"Plank_Seat": speck(.3, 10)}, dist=.15)

def Car():
    reset(); low = [(-2.08, .42), (-2.1, .62), (-1.98, .76), (-1.05, .86), (1.55, .9), (2.02, .84), (2.08, .6), (2.02, .4)]; cab = [(-1.02, .86), (-.42, 1.33), (-.1, 1.4), (.75, 1.4), (1.05, 1.34), (1.62, .9)]
    def slab(p, w0, w1, z0, z1):
        bm = bmesh.new(); f = lambda z: w0 + (w1 - w0) * (z - z0) / (z1 - z0); L = [bm.verts.new((f(z), y, z)) for y, z in p]; R = [bm.verts.new((-f(z), y, z)) for y, z in p]; n = len(p)
        for k in range(n): j = (k + 1) % n; bm.faces.new((L[k], L[j], R[j], R[k]))
        bm.faces.new(L); bm.faces.new(R); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); me = bpy.data.meshes.new("s"); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new("s", me); bpy.context.collection.objects.link(o)
        m = o.modifiers.new("b", "BEVEL"); m.width = .06; m.segments = 3; m.limit_method = "ANGLE"; m.angle_limit = .4; _only(o); bpy.ops.object.modifier_apply(modifier="b"); return o
    body = join([slab(low, .9, .9, .4, .9), slab(cab, .86, .66, .86, 1.4)] + [ring((s * .87, y, .36), .4, .05, (0, 90, 0), 24, 6) for s in (1, -1) for y in (-1.3, 1.3)], "Paint_Car")
    g = [slab([(-.87, .93), (-.38, 1.3), (.0, 1.33), (.0, .93)], .868, .70, .86, 1.4), slab([(.08, .93), (.08, 1.33), (.74, 1.33), (1.0, 1.29), (1.4, .95)], .868, .70, .86, 1.4), slab([(-.985, .92), (-.93, .92), (-.44, 1.315), (-.47, 1.335)], .74, .6, .86, 1.4), slab([(1.53, .96), (1.49, .95), (1.09, 1.31), (1.12, 1.33)], .74, .6, .86, 1.4)]
    wh = [cyl((s * .72, y, .36), (s * .93, y, .36), .35, seg=24, bevel=.04) for s in (1, -1) for y in (-1.3, 1.3)]; hub = [cyl((s * .925, y, .36), (s * .945, y, .36), .2, .16, 10) for s in (1, -1) for y in (-1.3, 1.3)]
    trim = [box((0, -2.09, .42), (1.72, .1, .14), bevel=.04), box((0, 2.07, .42), (1.72, .1, .14), bevel=.04), box((0, -2.09, .6), (.9, .04, .13), bevel=.01), box((0, 0, .36), (1.5, 3.9, .12), bevel=.02)] + both(box((.96, -.72, .98), (.14, .09, .1), bevel=.025))
    done("Car", [body, join(g, "Glass_Windows"), join(wh, "Rubber_Wheels"), join(hub, "Metal_Hubs"), join(trim, "Black_Trim"), join(both(ball((.66, -2.06, .64), (.17, .05, .085), sub=2)), "Light_Head"), join(both(box((.68, 2.055, .68), (.3, .04, .1), bevel=.015)), "Red_Tail")], ao=.6, dist=.5)

def Buggy():
    """The car you can drive: open on top, four seats, a steering wheel, wheels that turn. Driver sits on the left."""
    reset()
    def slab(p, w):
        bm = bmesh.new(); L = [bm.verts.new((w, y, z)) for y, z in p]; R = [bm.verts.new((-w, y, z)) for y, z in p]; n = len(p)
        for k in range(n): j = (k + 1) % n; bm.faces.new((L[k], L[j], R[j], R[k]))
        bm.faces.new(L); bm.faces.new(R); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); me = bpy.data.meshes.new("s"); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new("s", me); bpy.context.collection.objects.link(o); return o
    def bev(o, w):
        m = o.modifiers.new("b", "BEVEL"); m.width = w; m.segments = 3; m.limit_method = "ANGLE"; m.angle_limit = .5; _only(o); bpy.ops.object.modifier_apply(modifier="b"); return o
    o = slab([(-2.06, .40), (-2.1, .62), (-1.96, .80), (-.95, .92), (1.55, .95), (2.0, .90), (2.08, .6), (2.02, .40)], .9)
    _cut(o, box((0, .33, .90), (1.52, 2.14, .92), bevel=0))
    for y in (-1.3, 1.3):
        for s in (1, -1): _cut(o, cyl((s * .60, y, .36), (s * 1.0, y, .36), .43, seg=28))
    body = join([bev(o, .035)], "Paint_Body")
    roll = [tube([(.80, 1.30, .9), (.80, 1.36, 1.42), (.66, 1.38, 1.56), (-.66, 1.38, 1.56), (-.80, 1.36, 1.42), (-.80, 1.30, .9)], [.04] * 6, 8)] + [tube([(s * .80, -.72, .88), (s * .72, -.42, 1.40)], [.032, .028], 8) for s in (1, -1)] + [tube([(-.72, -.42, 1.40), (.72, -.42, 1.40)], [.028] * 2, 8)]
    trim = [box((0, -2.08, .44), (1.74, .12, .15), bevel=.05), box((0, 2.06, .44), (1.74, .12, .15), bevel=.05), box((0, -2.075, .64), (.9, .05, .13), bevel=.01), box((0, .30, .40), (1.56, 2.2, .09), bevel=.01), box((0, 0, .36), (1.2, 3.7, .10), bevel=.02), box((0, -.66, .84), (1.52, .20, .20), bevel=.05), cyl((.38, -.60, .84), (.38, -.44, .95), .022, seg=8)]
    seat = [x for sx in (.39, -.39) for y in (.10, 1.0) for x in (box((sx, y, .52), (.52, .50, .16), bevel=.05), box((sx, y + .26, .80), (.50, .13, .50), (-10, 0, 0), .05))]
    glass = slab([(-.735, .90), (-.715, .90), (-.425, 1.385), (-.445, 1.385)], .73)
    st = join([ring((0, 0, 0), .155, .017, a=28, b=8), cyl((0, 0, -.02), (0, 0, .012), .045, seg=16, bevel=.004), box((0, 0, 0), (.29, .03, .012), bevel=.003), box((0, -.07, 0), (.03, .14, .012), bevel=.003)], "Black_Steer")
    st.data.transform(Matrix.Translation(V((.38, -.42, .965))) @ Matrix.Rotation(math.radians(62), 4, "X")); pivot(st, (.38, -.42, .965))
    parts = [body, join(roll, "Gunmetal_Bars"), join(trim, "Black_Trim"), join(seat, "Leather_Seats"), join([glass], "Glass_Screen"), st,
             join(both(ball((.66, -2.05, .66), (.15, .06, .095), sub=2)), "Light_Head"), join(both(box((.66, 2.035, .70), (.30, .05, .11), bevel=.015)), "Red_Tail")]
    for n, sx, y in (("FL", 1, -1.3), ("FR", -1, -1.3), ("BL", 1, 1.3), ("BR", -1, 1.3)):
        c = (sx * .78, y, .36); a, b = (sx * .64, y, .36), (sx * .92, y, .36)
        w = join([cyl(a, b, .36, seg=26, bevel=.045)] + [box((sx * .78, y + .352 * math.cos(t), .36 + .352 * math.sin(t)), (.24, .05, .03), (math.degrees(t) + 90, 0, 0), 0) for t in [k * math.pi / 8 for k in range(16)]], "Rubber_" + n)
        h = join([cyl((sx * .90, y, .36), (sx * .935, y, .36), .21, .17, 12)] + [box((sx * .937, y, .36), (.012, .30, .035), (k * 60, 0, 0), .003) for k in range(3)], "Metal_" + n)
        pivot(w, c); pivot(h, c); parts += [w, h]
    done("Buggy", parts, ao=.55, dist=.4)

def Table():
    reset(); done("Table", [join([cyl((0, 0, .70), (0, 0, .76), .95, .97, 32, .012), lathe([(0, 0), (.4, 0), (.4, .05), (.14, .12), (.09, .3), (.12, .6), (.3, .7), (0, .7)], 20)], "Wood_Table"), join([cyl((0, 0, .758), (0, 0, .766), .86, seg=32)], "Green_Felt")], {"Wood_Table": speck(.25, 8)}, dist=.3)

def Mast():
    reset(); done("Mast", [join([tube([(0, 0, 0), (0, 0, 6), (0, 0, 13)], [.32, .27, .18], 14), tube([(-4, 0, 9), (0, 0, 9.05), (4, 0, 9)], [.09, .14, .09], 10), tube([(-3, 0, 4.2), (0, 0, 4.25), (3, 0, 4.2)], [.09, .14, .09], 10)], "Wood_Mast")], {"Wood_Mast": speck(.3, 4)}, dist=.6)


ALL = [v for k, v in list(globals().items()) if callable(v) and k[0].isupper() and getattr(v, "__module__", "") == "__main__" and k not in ("BananaShape",)]
if __name__ == "__main__":
    want = sys.argv[1:]
    names = {k: v for k, v in globals().items() if v in ALL}
    for k, f in names.items():
        if not want or k in want: f()

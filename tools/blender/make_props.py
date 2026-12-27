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


# Things a map has many of, or that nobody looks at up close: keep this much of their triangles.
LIGHTER = {"LabBench": .4, "Toilet": .5, "Bench": .45, "LunchTable": .5, "Sink": .55, "Crate": .5, "Hoop": .5, "Bookcase": .55, "Boiler": .35, "Gurney": .55, "Piano": .65, "Vending": .65, "MineCart": .6, "LockersOpen": .65}

def done(name, objs, paints=None, ao=0.5, dist=None, sharp=True):
    objs = flat(objs)
    if name in LIGHTER:
        for o in objs:
            if len(o.data.polygons) > 60:
                _only(o); m = o.modifiers.new("d", "DECIMATE"); m.ratio = LIGHTER[name]; bpy.ops.object.modifier_apply(modifier="d")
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
    reset(); A = lambda z: .078 * (1 - (z + .01) / .215); h = join([lathe([(.074, -.014), (.079, -.012), (.0785, -.006), (.004, .200), (0, .200)], 26)], "Red_Cone")
    swirl = [tube([(A(z) * 1.01 * math.cos(a + z * 34), A(z) * 1.01 * math.sin(a + z * 34), z) for z in [i * .19 / 16 for i in range(17)]], [.0052 * (1 - i / 21) for i in range(17)], 6) for a in (0, math.pi * 2 / 3, math.pi * 4 / 3)]
    frill = [cone(((.080) * math.cos(a), (.080) * math.sin(a), -.008), (.108 * math.cos(a), .108 * math.sin(a), -.020 + .008 * (k % 2)), .012, seg=4) for k, a in enumerate([i * math.tau / 22 for i in range(22)])]
    pom = [cone((0, 0, .196), (.036 * math.cos(a) * math.cos(b), .036 * math.sin(a) * math.cos(b), .196 + .036 * math.sin(b)), .006, seg=4) for b, n in ((-.3, 9), (.25, 9), (.8, 6), (1.4, 2)) for a in [i * math.tau / n + b for i in range(n)]]
    done("HatParty", [h, join(swirl, "Yellow_Swirl"), join(frill, "Blue_Frill"), join(pom, "White_Pom")], sharp=False)

def HatCrown():
    reset(); at = lambda a, r, z: (r * math.cos(a), r * math.sin(a), z); q = []
    band = [lathe([(.084, -.004), (.095, -.002), (.097, .004), (.093, .010), (.094, .030), (.098, .036), (.095, .042), (.085, .042)], 32)]
    for k in range(8):
        a = k * math.tau / 8 + math.pi / 8; big = k % 2 == 1; h = .118 if big else .088
        q += [tube([at(a, .092, .034), at(a, .096, (.034 + h) / 2), at(a, .102, h)], [.019, .011, .004], 8), ball(at(a, .103, h + .006), .0105 if big else .008, sub=2)]
        if big: q += [ball(at(a + d, .098, .078), .0095, sub=2) for d in (.17, -.17)] + [tube([at(a + d, .098, .078), at(a, .098, .070)], [.006, .007], 6) for d in (.17, -.17)]
    fur = lathe([(.086, -.030), (.104, -.026), (.110, -.014), (.105, -.002), (.088, .002)], 34)
    for v in fur.data.vertices: v.co *= 1 + .022 * noise.fractal(v.co * 60, 1, 2, 2)
    spots = [ball(at(a, .1075, -.013 + .005 * (-1) ** i), (.0045, .0045, .007), sub=1) for i, a in enumerate([k * math.tau / 14 for k in range(14)])]
    gem = lambda a, r: ball(at(a, .096, .020), (r, r, r * 1.25), sub=1)
    done("HatCrown", [join(band + q, "Gold_Crown"), join([gem(k * math.tau / 8 + math.pi / 8, .0115) for k in range(1, 8, 2)], "Red_Gems"), join([gem(k * math.tau / 8 + math.pi / 8, .009) for k in range(0, 8, 2)], "Crystal_Gems"), join([fur], "White_Fur"), join(spots, "Black_Spots"), join([ball((0, 0, .030), (.082, .082, .052), sub=3)], "Purple_Velvet")])

def HatCowboy():
    reset()
    brim = fuse([ball((0, 0, 0), (.18, .15, .010)), both(ball((.15, 0, .026), (.05, .11, .012), (0, -42, 0)))], "b", .006, 3, 900)
    top = fuse([ball((0, 0, .045), (.088, .095, .07)), both(ball((.035, 0, .1), (.045, .08, .028)))], "t", .007, 3, 800)
    done("HatCowboy", [join([brim, top], "Leather_Cowboy"), join([ring((0, 0, .018), .09, .0085)], "Black_Band"), join([ball((0, -.1, .02), (.015, .006, .012), sub=1)], "Gold_Buckle")], {"Leather_Cowboy": speck(.2, 40)}, sharp=False)

def HatBeanie():
    reset(); prof = [(.119, -.045), (.126, -.03), (.125, -.012), (.121, .008), (.113, .030), (.100, .050), (.083, .066), (.062, .078), (.038, .086), (.014, .090), (0, .091)]; cap = lathe(prof, 84)
    for v in cap.data.vertices:   # knitted: ribs that twist round each other
        a = math.atan2(v.co.y, v.co.x); k = 1 + (.026 * abs(math.cos(a * 11 + math.sin(v.co.z * 95) * .55)) - .008) * min(1, math.hypot(v.co.x, v.co.y) / .05); v.co.x *= k; v.co.y *= k
    cuff = lathe([(.122, -.064), (.137, -.062), (.142, -.050), (.142, -.030), (.137, -.020), (.124, -.018)], 96)
    for v in cuff.data.vertices: a = math.atan2(v.co.y, v.co.x); k = 1 + .020 * abs(math.cos(a * 24)); v.co.x *= k; v.co.y *= k
    pom = fuse([ball((0, 0, .112), .040)], "White_Pom", .0058, 0, 900, .013, 75)
    done("HatBeanie", [join([cap], "Blue_Beanie"), join([cuff], "White_Cuff"), pom], ao=.6, dist=.03, sharp=False)

def HatSanta():
    """Red felt that flops over to one side, a thick fluffy rim and a bobble that got heavy."""
    reset(); prof = [(0, 0, -.045, .126), (.0, .0, -.01, .124), (.004, .004, .035, .108), (.018, .012, .080, .084), (.046, .020, .116, .060), (.085, .026, .128, .042), (.124, .030, .112, .029), (.150, .032, .078, .020), (.158, .033, .045, .015)]
    cap = tube([(x, y, z) for x, y, z, r in prof], [r for x, y, z, r in prof], 40)
    for v in cap.data.vertices: # creases where it folds
        k = 1 + .035 * math.sin(v.co.x * 95 + v.co.y * 40) * step(.02, .08, v.co.z); v.co.y *= k; v.co.z += .004 * math.sin(v.co.y * 90) * step(.03, .10, v.co.x)
    for v in cap.data.vertices: v.co.z = max(v.co.z, -.052)
    rim = fuse([ring((0, 0, -.045), .128, .024, a=40, b=10)], "White_Rim", .0062, 1, 1500, .011, 85); bob = fuse([ball((.160, .033, .022), .036)], "White_Bobble", .0058, 0, 800, .012, 80)
    done("HatSanta", [join([cap], "Red_Felt"), rim, bob], ao=.6, dist=.05, sharp=False)

def Telly():
    """A big flat television on a low cabinet. The screen (2.4 x 1.35 m, its middle at 0,0,0) looks along -Y; the game draws on it."""
    reset(); W, H = 2.4, 1.35; f = .028
    frame = [box((0, .030, 0), (W + f * 2, .050, H + f * 2), bevel=.010), box((0, .085, -.08), (W * .62, .07, H * .55), bevel=.03)] + [box((0, -.002, s * (H / 2 + f / 2)), (W + f * 2, .022, f), bevel=.005) for s in (1, -1)] + [box((s * (W / 2 + f / 2), -.002, 0), (f, .022, H + f * 2), bevel=.005) for s in (1, -1)]
    foot = [box((0, .05, -H / 2 - .05), (.16, .05, .12), bevel=.01), box((0, .04, -H / 2 - .105), (.95, .30, .022), bevel=.008)]
    z = -H / 2 - .115; tall = 1.1539 + z # stands on the floor when the game makes it 1.3 times as big, its middle at 1.5 m
    cab = [box((0, .06, z - tall / 2 + .02), (2.5, .42, tall - .06), bevel=.012)]; doors = [box((x, -.155, z - tall / 2 + .02), (.80, .014, tall - .12), bevel=.006) for x in (-.82, 0, .82)]; knobs = [ball((x + .32, -.168, z - tall / 2 + .02), .014, sub=1) for x in (-.82, 0, .82)]
    legs = [box((x, y, z - tall + .018), (.06, .06, .036), bevel=.004) for x in (-1.1, 1.1) for y in (-.08, .20)]
    # The stick itself hangs out of the side of the TV, like they all do.
    dongle = [box((W / 2 + f + .055, .045, .22), (.10, .016, .032), bevel=.004), box((W / 2 + f + .004, .045, .22), (.02, .010, .018), bevel=.001)]; lead = tube([(W / 2 + f + .105, .045, .22), (W / 2 + f + .16, .05, .16), (W / 2 + f + .14, .08, -.2), (W / 2 + f + .04, .10, -.6)], [.004] * 4, 6)
    done("Telly", [join(frame + foot, "Black_Frame"), join(cab + legs, "HullDark_Cabinet"), join(doors, "Desk_Doors"), join(knobs, "Metal_Knobs"), join(dongle + [lead], "Black_Dongle"), join([box((W / 2 + f + .055, .0362, .22), (.030, .002, .016), bevel=0)], "NeonOrange_Dongle"), join([ball((W / 2 - .06, -.012, -H / 2 - f / 2), .006, sub=1)], "NeonOrange_Lamp")], ao=.4, dist=.12)

def FlameStick():
    """The remote: a slim black thing with a ring, a flame, and hardly any buttons. Its nose is -Y, you hold it at 0,0,0."""
    reset(); top = .0092
    c = box((0, -.022, 0), (.036, .158, .018), bevel=.008, seg=4); dial = ring((0, -.066, top), .0118, .0022, a=32, b=8); mid = cyl((0, -.066, top - .002), (0, -.066, top + .0012), .0072, seg=24)
    flame = fuse([ball((0, -.0405, top + .0002), (.0036, .0040, .0012)), cone((0, -.0415, top + .0002), (.0012, -.0500, top + .0002), .0030, .0004, 10), cone((-.0022, -.0405, top + .0002), (-.0030, -.0462, top + .0002), .0016, .0003, 8)], "NeonOrange_Flame", .0005, 1, 500)
    keys = [cyl((x, y, top - .002), (x, y, top + .0014), .0040, seg=16) for x in (-.0095, 0, .0095) for y in (-.024, -.010)] + [cyl((0, -.088, top - .002), (0, -.088, top + .001), .0034, seg=16)] + [box((0, .012, top), (.0085, .020, .003), bevel=.002)]
    done("FlameStick", [join([c], "Black_Case"), join([dial], "Metal_Dial"), join([mid] + keys, "HullDark_Keys"), flame], ao=.25, dist=.02)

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
    """Carved out of a palm trunk: heavy square brows, a wide square grin, grooves, and palm leaves on top."""
    reset(); r = (.118, .160, .152); o = _shell(-.140, .128, r, eyes=.030, slant=-10); thin(o, 2400)
    brow = [box(_onmask(s * .046, .070, r, .010), (.088, .030, .030), (0, s * -20, s * -10), .006) for s in (1, -1)] + [box(_onmask(0, .104, r, .003), (.044, .016, .040), (30, 0, 0), .004)]
    crest = [box(_onmask(x, .112 - abs(x) * .22, r, .000), (.018, .016, .030), (34, x * 160, 0), .004) for x in (-.076, -.050, .050, .076)]
    rims = [ring(_onmask(s * .039, .026, r, .001), .032, .0058, (90, 0, s * 18), 8, 5) for s in (1, -1)]
    # the grin: a frame, dark inside, square pegs of teeth
    at = lambda x, z, l=.0: _onmask(x, z, r, l); X = (-.074, -.040, 0, .040, .074)
    frame = [tube([at(x, -.082 + abs(x) * .10, .004) for x in X], [.0085] * 5, 4), tube([at(x, -.130 + abs(x) * .24, .004) for x in X], [.0085] * 5, 4)] + [tube([at(s * .076, -.072, .004), at(s * .077, -.093, .004), at(s * .074, -.113, .004)], [.0085] * 3, 4) for s in (1, -1)]
    gum = [tube([at(x, -.106 + abs(x) * .17, -.015) for x in X], [.019, .021, .022, .021, .019], 8)]
    teeth = [box(at(x, -.106 + abs(x) * .17 + e * .0100, .007), (.0145, .010, .0165), (-20, 0, x * -230), .002) for x in (-.056, -.040, -.024, -.008, .008, .024, .040, .056) for e in (1, -1)]
    groove = [tube([at(s * (.066 + .010 * i), .000 - .013 * i, .0005), at(s * (.082 + .007 * i), -.026 - .015 * i, .0005), at(s * (.078 + .006 * i), -.056 - .010 * i, .0005)], [.0030, .0042, .0018], 5) for s in (1, -1) for i in range(3)]
    def leaf(x, l, lean, back=0):
        p = _onmask(x, .112, r, -.024 - back); q = _slab([(-.004, 0), (-.015, l * .22), (-.021, l * .45), (-.016, l * .72), (0, l), (.016, l * .72), (.021, l * .45), (.015, l * .22), (.004, 0)], .0026, 0)
        for v in q.data.vertices: v.co.x += .16 * (v.co.z ** 2) / max(.05, l); v.co.x -= abs(v.co.y) * .35
        q.data.transform(Matrix.Translation(p) @ Matrix.Rotation(math.radians(lean), 4, "Y") @ Matrix.Rotation(math.radians(-10), 4, "X") @ Matrix.Rotation(math.radians(90), 4, "Z")); return q
    leaves = [leaf(x, l, a) for x, l, a in ((-.080, .095, -64), (-.056, .125, -42), (-.030, .145, -20), (0, .155, 3), (.030, .145, 23), (.056, .125, 44), (.080, .095, 66))]
    dark = [leaf(x, l, a, .012) for x, l, a in ((-.070, .115, -53), (-.044, .140, -31), (-.015, .155, -9), (.015, .155, 13), (.044, .140, 34), (.070, .115, 55))]
    _mask("MaskTiki", [join([o] + brow + crest + frame, "Wood_Tiki"), join(teeth, "Bone_Teeth"), join(gum, "Black_Mouth"), join(groove, "Yellow_Grooves"), join(rims, "Yellow_Rims"), join(leaves, "Leaf_Hair"), join(dark, "Pine_Hair"), join([_band(.02, .012, (.118, .152))], "Rope_Strap")], {"Wood_Tiki": speck(.35, 18)})

def MaskSkull():
    reset(); r = (.117, .161, .147); o = _shell(-.100, .128, r, eyes=.034, eye_z=.022, slant=16); thin(o, 2600)
    cheek = both(tube([_onmask(.030, -.030, r, .000), _onmask(.066, -.024, r, .008), _onmask(.098, .004, r, .002)], [.010, .014, .007], 9)); brow = both(tube([_onmask(.010, .048, r, .002), _onmask(.040, .062, r, .007), _onmask(.080, .050, r, .003), _onmask(.090, .020, r, .000)], [.010, .013, .011, .006], 9))
    up = [box(_onmask(x, -.094, r, .000), (.0135, .013, .026), (-18, 0, x * -300), .004) for x in (-.052, -.0375, -.0225, -.0075, .0225, .0375, .052)]; low = [box(_onmask(x, -.118, r, .004), (.0125, .012, .019), (-28, 0, x * -300), .004) for x in (-.050, -.036, -.0215, -.0072, .0072, .0215, .036, .050)]
    jaw = [tube([_onmask(-.098, -.040, r, .000), _onmask(-.080, -.100, r, .002), _onmask(-.045, -.128, r, .006), _onmask(0, -.134, r, .012), _onmask(.045, -.128, r, .006), _onmask(.080, -.100, r, .002), _onmask(.098, -.040, r, .000)], [.007, .012, .013, .015, .013, .012, .007], 9)]
    dark = [ring(_onmask(s * .039, .022, r, -.002), .030, .0060, (90, 0, s * 18), 22, 6) for s in (1, -1)] + [tube([_onmask(x, z, r, .0005) for x, z in ((.022, .118), (.034, .098), (.026, .084), (.040, .072))], [.0012, .0030, .0022, .0010], 5), tube([_onmask(x, z, r, .0005) for x, z in ((.034, .098), (.054, .094), (.066, .082))], [.0024, .0018, .0008], 5)]
    _mask("MaskSkull", [join([o] + cheek + brow + up + low + jaw, "Bone_Skull"), join(dark, "Black_Rims"), join([box(_onmask(.0075, -.094, r, .001), (.0140, .0135, .026), (-18, 0, -2), .004)], "Gold_Tooth"), join([_band(.03, .010, (.116, .15))], "Black_Strap")], {"Bone_Skull": lambda p, n: tuple(c * (1 + noise.fractal(p * 22, 1, 2, 3) * .16) for c in mix((.72, .60, .44), (1, .98, .93), step(-.13, .0, p.z)))})

def MaskRobot():
    reset(); r = (.119, .162, .146); o = _shell(-.112, .118, r, eyes=.031, back=.0); thin(o, 2400)
    eyes = [ring(_onmask(s * .039, .026, r, -.001), .028, .0045, (90, 0, s * 18), 22, 6) for s in (1, -1)]; rims = [ring(_onmask(s * .039, .026, r, .0025), .0345, .0050, (90, 0, s * 18), 24, 6) for s in (1, -1)]
    plates = [tube([_onmask(0, .112, r, .001), _onmask(0, .090, r, .003), _onmask(0, .068, r, .003)], [.010, .013, .008], 8)] + [box(_onmask(s * .078, -.050, r, .000), (.040, .010, .050), (-8, 0, s * 40), .006) for s in (1, -1)] + [box(_onmask(s * .052, .082, r, .000), (.046, .010, .020), (26, 0, s * 22), .005) for s in (1, -1)]
    slot = [box(_onmask(0, -.094, r, -.003), (.108, .012, .038), (-18, 0, 0), .008)]; grill = [box(_onmask(x, -.094, r, .003), (.0065, .012, .036), (-18, 0, x * -260), .002) for x in (-.045, -.030, -.015, 0, .015, .030, .045)]
    ears = [q for s in (1, -1) for q in (cyl((s * .112, .0, .02), (s * .136, .0, .02), .036, .033, 22, .004), cyl((s * .134, .0, .02), (s * .146, .0, .02), .022, .019, 18, .003))]; ant = [cyl((.138, 0, .045), (.150, 0, .175), .0035, seg=8), cyl((.137, 0, .040), (.141, 0, .072), .0075, seg=10)]
    cable = [tube([_onmask(s * .096, -.050, r, .002), (s * .128, -.060, -.075), (s * .134, -.015, -.045), (s * .126, .005, .000)], [.0055] * 4, 8) for s in (1, -1)]
    bolts = [ball(_onmask(x, z, r, .001), .0055, sub=1) for x, z in ((-.072, .070), (.072, .070), (-.092, -.034), (.092, -.034), (-.066, -.070), (.066, -.070), (0, .118))]
    _mask("MaskRobot", [join([o], "Metal_Face"), join(plates, "White_Plates"), join(ears + ant + grill + rims, "Gunmetal_Parts"), join(slot, "Black_Slot"), join(cable, "Red_Cables"), join(eyes + [ball((.150, 0, .18), .010, sub=2)], "Glow_Eyes"), join(bolts, "Copper_Bolts"), join([_band(.03, .010, (.114, .150))], "Black_Strap")])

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
        join([box((0, .008, -.026), (.028, .044, .118), (20, 0, 0), .011), cyl((0, -.195, .066), (0, -.235, .066), .046, .042, 20, .004), box((0, -.095, .018), (.05, .16, .018), bevel=.006), box((0, .058, .070), (.040, .03, .046), bevel=.01)] + prong, "Black_Grip"),
        join([ring((0, -.245 - k * .018, .066), .034 - k * .002, .0052, (90, 0, 0), 20, 6) for k in range(3)] + [ball((0, -.262, .066), (.016, .034, .016), sub=2)] + both(box((.0400, -.10, .076), (.003, .12, .012), bevel=.001), box((.0400, -.10, .054), (.003, .07, .006), bevel=.001)), "Glow_Coil"),
        join([box((0, -.022, .148), (.094, .016, .070), (24, 0, 0), .007), box((0, -.045, .124), (.03, .04, .03), bevel=.006)], "Black_Frame"),
        join([box((0, -.0142, .1515), (.082, .002, .058), (24, 0, 0), 0)], "Screen_Display"),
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

# Every gun: origin = where the palm wraps round the grip. The trigger finger lies at z 0, the middle finger at z -.03, so the trigger is
# at (0, -.036, .002), the grip leans back 20 degrees and nothing big hangs below z .024 near the hand.
def _barrel(y0, y1, r, z=.045, seg=16): return cyl((0, y0, z), (0, y1, z), r, seg=seg)

def _bore(y, z, r): return cyl((0, y, z), (0, y - .0012, z), r, seg=14)

def _handle(panel, w=.024, d=.042, l=.108, base="Metal", rows=5):
    """Grip, panels with grooves, the plate at the bottom, trigger and guard."""
    def at(y, z):  # along the leaning grip
        a = math.radians(20); return (0, .008 + y * math.cos(a) - z * math.sin(a), -.026 + y * math.sin(a) + z * math.cos(a))
    core = box(at(0, 0), (w, d, l), (20, 0, 0), .008)
    pan = [box((sx * (w * .5), at(0, -.004)[1], at(0, -.004)[2]), (.005, d * .74, l * .70), (20, 0, 0), .002) for sx in (1, -1)]
    lines = [box((sx * (w * .5 + .0022), at(0, z)[1], at(0, z)[2]), (.0016, d * .62, .0022), (20, 0, 0), 0) for sx in (1, -1) for z in [-.034 + k * .058 / (rows - 1) for k in range(rows)]]
    guard = tube([(0, -.012, -.020), (0, -.044, -.0245), (0, -.071, -.015), (0, -.078, .006), (0, -.076, .028)], [.0032] * 5, 8)
    trig = tube([(0, -.031, .022), (0, -.0375, .008), (0, -.0385, -.002), (0, -.034, -.011)], [.0034, .0038, .0036, .0026], 8)
    return [join([core] + [guard], "Black_Grip"), join(pan, panel + "_Panels"), join(lines, "Black_Lines"), join([trig, box(at(0, -l * .5 - .003), (w + .003, d + .003, .008), (20, 0, 0), .003)], base + "_Trigger")]

def _dots(y, z, x=0.0): return box((x, y, z), (.0032, .0014, .0032), bevel=0)

def BananaShape(scale=1.0, origin=(0, 0, 0)):
    s = scale; o = V(origin); pts = [(0, .1, .05), (0, .055, .012), (0, 0, -.002), (0, -.055, .012), (0, -.1, .05)]
    b = tube([o + V(p) * s for p in pts], [r * s for r in (.012, .023, .026, .022, .010)], 5)
    return [b], [cyl(o + V((0, .1, .05)) * s, o + V((0, .118, .078)) * s, .008 * s, .007 * s, 6), ball(o + V((0, -.108, .06)) * s, .0085 * s, sub=1)]

def Banana():
    reset(); y, t = BananaShape(); done("Banana", [join(y, "Banana_Skin"), join(t, "Leather_Tips")], {"Banana_Skin": speck(.14, 26, (1, .98, .9))}, ao=.25, dist=.03, sharp=False)

def BananaGun():
    reset(); y, t = BananaShape(1.9, (0, -.12, .066)); h = _handle("Leather", w=.026)
    done("BananaGun", h + [join(y, "Banana_Body"), join(t, "Leather_Tips"), join([ring((0, -.312, .160), .021, .0068, (125, 0, 0), 18, 8), box((0, -.045, .030), (.022, .085, .014), bevel=.004)] + [ring((0, -.12 + s * .072, .072), .0435, .0036, (90 + s * 24, 0, 0), 22, 6) for s in (1, -1)], "Metal_Muzzle"),
         join([box((0, -.12, .118), (.010, .10, .008), bevel=.002), both(box((.006, -.075, .126), (.005, .008, .009), bevel=.001))], "Black_Rail")], {"Banana_Body": speck(.14, 18, (1, .98, .9))}, ao=.3, dist=.05, sharp=False)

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

def RaidBomb():
    """What the attackers have to switch off: canisters strapped to a case, with a keypad, wires and a clock."""
    reset()
    base = [box((0, 0, .06), (.62, .40, .12), bevel=.02)] + [box((sx * .27, sy * .15, .015), (.07, .07, .03), bevel=.008, seg=1) for sx in (1, -1) for sy in (1, -1)]
    cans = [cyl((-.25, y, .21), (.25, y, .21), .085, seg=20, bevel=.018) for y in (.095, -.085)] + [cyl((-.25, .005, .355), (.25, .005, .355), .085, seg=20, bevel=.018)]
    straps = [box((x, .005, .23), (.045, .40, .34), bevel=.03) for x in (-.165, .165)]
    ends = [cyl((s * .25, y, z), (s * .268, y, z), .045, seg=14) for s in (1, -1) for y, z in ((.095, .21), (-.085, .21), (.005, .355))]
    panel = box((0, -.205, .245), (.25, .05, .24), (-14, 0, 0), .014)
    R = Matrix.Translation(V((0, -.205, .245))) @ Matrix.Rotation(math.radians(-14), 4, "X")
    on = lambda c, s, b=.004: (lambda o: (o.data.transform(R), o)[1])(box(c, s, bevel=b, seg=1))
    screen = on((0, -.027, .070), (.19, .010, .062)); keys = [on((-.055 + .055 * c, -.029, .012 - .036 * r), (.040, .012, .026)) for r in range(3) for c in range(3)]
    def wire(a, b, up, x=0): m = (V(a) + V(b)) / 2 + V((x, -.02, up)); return tube([a, tuple(V(a).lerp(m, .6)), tuple(m), tuple(V(b).lerp(m, .6)), b], [.0075] * 5, 6)
    red = [wire((-.11, -.20, .33), (-.21, -.02, .435), .06), wire((.06, -.20, .36), (.10, .0, .44), .05)]; blue = [wire((-.03, -.19, .365), (-.06, .0, .44), .07)]; yel = [wire((.11, -.20, .32), (.22, -.08, .285), .03, .04)]
    done("RaidBomb", [join(base, "Black_Case"), join(cans, "Red_Cans"), join(straps, "Rubber_Straps"), join(ends, "Metal_Ends"), join([panel], "Gunmetal_Panel"), join([screen], "Black_Screen"), join(keys, "White_Keys"),
         join(red, "Red_Wires"), join(blue, "Blue_Wires"), join(yel, "Yellow_Wires"), join([cyl((0, .0, .438), (0, .0, .475), .026, .020, 14, .005)], "Light_Lamp")], ao=.5, dist=.2)


def Buggy():
    """The car you can drive: an open off-roader with a cage, four seats, a spare wheel on the back. The driver sits on the left."""
    reset()
    def slab(p, w, x=0):
        bm = bmesh.new(); L = [bm.verts.new((x + w, y, z)) for y, z in p]; R = [bm.verts.new((x - w, y, z)) for y, z in p]; n = len(p)
        for k in range(n): j = (k + 1) % n; bm.faces.new((L[k], L[j], R[j], R[k]))
        bm.faces.new(L); bm.faces.new(R); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); me = bpy.data.meshes.new("s"); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new("s", me); bpy.context.collection.objects.link(o); return o
    def bev(o, w, seg=2):
        m = o.modifiers.new("b", "BEVEL"); m.width = w; m.segments = seg; m.limit_method = "ANGLE"; m.angle_limit = .5; _only(o); bpy.ops.object.modifier_apply(modifier="b"); return o
    # The tub round the seats, with low doorways, and the narrower nose between the front wheels.
    tub = slab([(-.86, .42), (-.86, .98), (-.74, 1.00), (-.42, .96), (-.34, .74), (.44, .72), (.56, .94), (1.88, .97), (1.94, .93), (1.96, .46), (1.82, .42)], .80)
    _cut(tub, box((0, .46, .98), (1.44, 2.34, .98), bevel=0))
    for sx in (1, -1): _cut(tub, cyl((sx * .62, 1.3, .36), (sx * 1.0, 1.3, .36), .44, seg=24))
    nose = loft([[(x * w, y, z) for x, z in ((-1, .44), (-1, h - .10), (-.93, h - .03), (-.70, h), (-.36, h + .012), (-.30, h + b), (.30, h + b), (.36, h + .012), (.70, h), (.93, h - .03), (1, h - .10), (1, .44))] for y, w, h, b in
        ((-1.99, .56, .80, .012), (-1.96, .60, .84, .014), (-1.80, .615, .875, .035), (-1.40, .63, .905, .045), (-1.05, .65, .935, .045), (-.92, .66, .955, .020), (-.84, .70, .975, .012))])
    cowl = bev(slab([(-.92, .74), (-.90, .93), (-.82, .985), (-.60, .985), (-.60, .80)], .78), .02)
    def wing(sx, y, x0, x1, r, th, back=0):
        """Follows the wheel, flat on top."""
        rows = []
        for k in range(15):
            a = math.radians(-8 + 196 * k / 14); c, q = math.cos(a), math.sin(a); f = lambda v, e: math.copysign(abs(v) ** e, v)
            o = V((0, y + (r + .02) * 1.04 * f(c, .72), .36 + r * f(q, .72) if q > 0 else .36 + r * q)); i = V((0, y + (r - th) * 1.04 * f(c, .72), .36 + (r - th) * f(q, .72) if q > 0 else .36 + (r - th) * q))
            rows.append([(sx * x0, o.y, o.z), (sx * (x1 - .03), o.y, o.z), (sx * x1, (o.y * .7 + i.y * .3), o.z * .7 + i.z * .3), (sx * x1, i.y, i.z), (sx * x0, i.y, i.z)])
        return loft(rows)
    wings = [wing(sx, -1.3, .50, .90, .53, .05) for sx in (1, -1)] + [wing(sx, 1.3, .70, .88, .52, .05) for sx in (1, -1)]
    flare = [wing(sx, y, .84, .985, .505, .055) for sx in (1, -1) for y in (-1.3, 1.3)]
    skin = _skin(nose); top = _skin(cowl); stripes = []
    for x in (.115, -.115): stripes += [_onto(skin, [(x - .062, -1.955), (x + .062, -1.955), (x + .062, -.90), (x - .062, -.90)], .009, 6, 40), _onto(top, [(x - .062, -.895), (x + .062, -.895), (x + .062, -.745), (x - .062, -.745)], .009, 6, 10)]
    body = join([bev(tub, .022), nose, cowl] + wings, "Paint_Body")
    # The cage: over the front seats and down to the back, with a cross behind, and lamps on top.
    W = .70; cage = [tube([(s * .78, -.60, .96), (s * W, -.36, 1.44), (s * (W - .04), -.24, 1.62), (s * (W - .04), .30, 1.68), (s * (W - .04), .62, 1.67), (s * W, 1.10, 1.56), (s * .76, 1.80, .97)], [.030] * 7, 8) for s in (1, -1)]
    cage += [tube([(s * .77, .60, .94), (s * (W - .03), .60, 1.50), (s * (W - .04), .60, 1.67)], [.030] * 3, 8) for s in (1, -1)]
    cage += [cyl((-W + .04, y, z), (W - .04, y, z), .026, seg=8) for y, z in ((-.24, 1.62), (.60, 1.67), (1.14, 1.545))] + [cyl((-W + .05, .62, 1.62), (.0, 1.13, 1.55), .018, seg=6), cyl((W - .05, .62, 1.62), (0, 1.13, 1.55), .018, seg=6)]
    cage += [tube([(s * .80, -.78, .34), (s * .93, -.70, .31), (s * .93, .66, .31), (s * .80, .74, .34)], [.032] * 4, 8) for s in (1, -1)] # steps
    cage += [tube([(-.46, -2.16, .44), (-.46, -2.22, .74), (-.30, -2.18, .92), (.30, -2.18, .92), (.46, -2.22, .74), (.46, -2.16, .44)], [.026] * 6, 8)] + [cyl((s * .60, 1.92, .60), (s * .16, 2.06, .80), .022, seg=6) for s in (1, -1)]
    trim = flare + [box((0, -2.10, .47), (1.62, .20, .15), bevel=.035), box((0, 2.04, .46), (1.60, .16, .15), bevel=.035), box((0, .46, .47), (1.46, 2.36, .06), bevel=.01, seg=1), box((0, 0, .38), (1.10, 3.76, .12), bevel=.02, seg=1)]
    trim += [box((0, -1.990, z), (.60 - .04 * k, .03, .034), bevel=0) for k, z in enumerate((.755, .700, .645, .590))]
    trim += [box((0, -.655, .86), (1.50, .20, .18), bevel=.04), cyl((.38, -.60, .84), (.38, -.44, .95), .022, seg=8), cyl((0, -.30, .50), (.01, -.36, .70), .012, seg=6), ball((.01, -.36, .715), .026, sub=1)]
    trim += [box((s * .46, -1.44, .925 + .022), (.10, .16, .012), bevel=.003, seg=1) for s in (1, -1)] + [box((s * .33, -1.02, .965), (.02, .10, .02), bevel=.003, seg=1) for s in (1, -1)]
    trim += [cyl((s * .68, -.62, 1.13), (s * .94, -.66, 1.13), .010, seg=6) for s in (1, -1)] + [box((s * .98, -.655, 1.14), (.13, .035, .10), bevel=.012, seg=1) for s in (1, -1)] + [box((0, -.265, 1.685), (1.12, .07, .085), bevel=.012, seg=1)]
    seat = [x for sx in (.39, -.39) for y in (.10, 1.0) for x in (box((sx, y, .55), (.50, .48, .12), bevel=.04), box((sx + .20, y, .60), (.08, .44, .08), bevel=.03), box((sx - .20, y, .60), (.08, .44, .08), bevel=.03), box((sx, y + .25, .82), (.48, .11, .46), (-10, 0, 0), .045), box((sx, y + .305, 1.12), (.26, .09, .14), (-10, 0, 0), .035))]
    glass = slab([(-.735, .97), (-.725, .97), (-.405, 1.46), (-.415, 1.46)], .67)
    fr = [cyl((s * .69, -.735, .96), (s * .69, -.405, 1.47), .022, seg=8) for s in (1, -1)] + [cyl((-.69, -.405, 1.47), (.69, -.405, 1.47), .022, seg=8), cyl((-.69, -.735, .965), (.69, -.735, .965), .022, seg=8)]
    st = join([ring((0, 0, 0), .155, .017, a=28, b=8), cyl((0, 0, -.012), (0, 0, .02), .045, seg=16, bevel=.004), box((0, 0, 0), (.29, .03, .012), bevel=.003), box((0, -.07, 0), (.03, .14, .012), bevel=.003)], "Black_Steer")
    # Leans away from the driver at the top. Car.cs spins it around WheelAxis: it has to be exactly this lean, or it wobbles.
    st.data.transform(Matrix.Translation(V((.38, -.42, .965))) @ Matrix.Rotation(math.radians(-62), 4, "X") @ Matrix.Rotation(math.pi, 4, "Z")); pivot(st, (.38, -.42, .965))
    dials = [cyl((.38 + s * .075, -.552, .885), (.38 + s * .075, -.546, .888), .042, seg=14) for s in (1, -1)]
    lamps = both(cyl((.435, -1.985, .70), (.435, -2.005, .70), .088, .080, 18, .006)) + [box((x, -.303, 1.685), (.16, .012, .055), bevel=.004, seg=1) for x in (-.45, -.27, -.09, .09, .27, .45)]
    rings = both(ring((.435, -1.995, .70), .096, .014, (90, 0, 0), 20, 6))
    def tread(c, r, w):
        x, y, z = c; o = lathe([(r * .60, -w * .42), (r * .70, -w * .50), (r * .90, -w * .50), (r * .965, -w * .40), (r * .965, w * .40), (r * .90, w * .50), (r * .70, w * .50), (r * .60, w * .42)], 24)
        bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.delete(bm, geom=[f for f in bm.faces if len(f.verts) > 4], context="FACES"); bm.to_mesh(o.data); bm.free()
        o.data.transform(Matrix.Translation(V(c)) @ Matrix.Rotation(math.pi / 2, 4, "Y")); out = [o]; n = 15
        for k in range(n):
            t = 2 * math.pi * k / n
            for s in (1, -1): q = t + s * math.pi / n / 2; out.append(box((x + s * w * .27, y + r * .975 * math.cos(q), z + r * .975 * math.sin(q)), (w * .44, r * .20, r * .07), (math.degrees(q) + 90, 0, 0), 0))
        return out
    def rim(c, r, w, sx):
        x, y, z = c; q = x + sx * w * .30
        out = [ring((q, y, z), r * .60, r * .045, (0, 90, 0), 24, 6), cyl((x - sx * w * .4, y, z), (x + sx * w * .02, y, z), r * .615, seg=20), cyl((x, y, z), (q + sx * .012, y, z), r * .15, r * .12, 12)]
        for k in range(5): a = 2 * math.pi * k / 5; out.append(box((q - sx * .012, y + r * .36 * math.cos(a), z + r * .36 * math.sin(a)), (.030, r * .50, r * .17), (math.degrees(a), 0, 0), .006, 1))
        return out
    spare = tread((0, 2.06, .86), .34, .20) + rim((0, 2.06, .86), .34, .20, 1)
    for o in spare: o.data.transform(Matrix.Translation(V((0, 2.10, .92))) @ Matrix.Rotation(math.radians(90), 4, "Z") @ Matrix.Translation(V((0, -2.06, -.86))) @ o.matrix_basis); o.matrix_basis = Matrix()
    parts = [lite(body, .75), lite(join(cage + fr, "Gunmetal_Bars"), .5), lite(join(trim + rings, "Black_Trim"), .62), lite(join(seat, "Leather_Seats"), .5), join([glass], "Glass_Screen"), st, join(dials, "White_Dials"), join(stripes, "White_Stripes"),
             join(lamps, "Light_Head"), join(both(box((.70, 1.975, .74), (.12, .03, .20), bevel=.012)), "Red_Tail"), join(both(box((.60, -2.01, .50), (.12, .02, .05), bevel=.005)), "Orange_Blink")]
    n = len(spare) - 8; parts += [join(spare[:n], "Rubber_Spare"), join(spare[n:], "Metal_Spare")]
    for n, sx, y in (("FL", 1, -1.3), ("FR", -1, -1.3), ("BL", 1, 1.3), ("BR", -1, 1.3)):
        c = (sx * .78, y, .36); w = join(tread(c, .36, .28), "Rubber_" + n); h = join(rim(c, .36, .28, sx), "Metal_" + n); pivot(w, c); pivot(h, c); parts += [w, h]

    done("Buggy", parts, ao=.5, dist=.4)

# ------------------------------------------------------------------ things to ride (Vehicles.cs knows where their wheels, seats and handles are)
def _wheel(name, c, r, w, rim=.55, spokes=5, tyre="Rubber", metal="Metal", seg=22):
    """A tyre and its rim round the X axis, both turning round their own middle."""
    x, y, z = c
    t = lathe([(r * .62, -w / 2), (r * .93, -w / 2), (r, -w * .3), (r, w * .3), (r * .93, w / 2), (r * .62, w / 2)], seg)
    bm = bmesh.new(); bm.from_mesh(t.data); bmesh.ops.delete(bm, geom=[f for f in bm.faces if len(f.verts) > 4], context="FACES")
    bm.verts.ensure_lookup_table(); n = seg # open in the middle, with an inside to look at
    for k in range(n): j = (k + 1) % n; e = [bm.verts[k], bm.verts[j], bm.verts[5 * n + j], bm.verts[5 * n + k]]; bm.faces.new(e[::-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(t.data); bm.free()
    t.data.transform(Matrix.Translation(V(c)) @ Matrix.Rotation(math.pi / 2, 4, "Y"))
    h = [cyl((x - w * .42, y, z), (x + w * .42, y, z), r * .16, seg=10)] + [box((x, y + r * .36 * math.cos(a), z + r * .36 * math.sin(a)), (w * .3, r * .62, r * .12), (math.degrees(a), 0, 0), 0) for a in [k * 2 * math.pi / spokes for k in range(spokes)]]
    h.append(ring(c, r * .64, r * .06, (0, 90, 0), seg, 6))
    a, b = join([t], tyre + "_" + name), join(h, metal + "_" + name)
    pivot(a, c); pivot(b, c)
    return [a, b]

def loft(rings, name=None, caps=(True, True)):
    """A skin over rings of points (all the same count)."""
    bm = bmesh.new(); R = [[bm.verts.new(V(p)) for p in r] for r in rings]; n = len(R[0])
    for a, b in zip(R, R[1:]):
        for k in range(n): bm.faces.new((a[k], a[(k + 1) % n], b[(k + 1) % n], b[k]))
    if caps[0]: bm.faces.new(R[0])
    if caps[1]: bm.faces.new(R[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); me = bpy.data.meshes.new("l"); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new("l", me); bpy.context.collection.objects.link(o); return join([o], name) if name else o

def oval(y, w, h, z, n=20, sq=2.4, x=0):
    """A ring across the Y axis: 2 = an ellipse, higher = squarer."""
    out = []
    for k in range(n):
        c, s = math.cos(k * 2 * math.pi / n), math.sin(k * 2 * math.pi / n); out.append((x + w * math.copysign(abs(c) ** (2 / sq), c), y, z + h * math.copysign(abs(s) ** (2 / sq), s)))
    return out

def part(o, name, test):
    """Cuts the faces where test(middle, normal) says yes out of o, as an object of their own."""
    c = o.copy(); c.data = o.data.copy(); bpy.context.collection.objects.link(c)
    for m, keep in ((o, False), (c, True)):
        bm = bmesh.new(); bm.from_mesh(m.data); bmesh.ops.delete(bm, geom=[f for f in bm.faces if bool(test(f.calc_center_median(), f.normal)) != keep], context="FACES"); bm.to_mesh(m.data); bm.free()
    return join([c], name)

def _mag(name, c, r, w, spokes=6, knobs=0, metal="Metal", disc=0.0, hub=.18, seg=28, wire=False, fat=1, out=0):
    """A cast wheel with split spokes; knobs = tread blocks round the tyre; fat = how thick the spokes are, out = how far they sit to the outside."""
    x, y, z = c; at = lambda a, q, dx=0: V((x + dx, y + q * math.cos(a), z + q * math.sin(a)))
    tyre = loft([[at(a, q, dx) for a in [k * 2 * math.pi / seg for k in range(seg)]] for q, dx in ((r * .70, -w * .40), (r * .86, -w * .52), (r * .96, -w * .42), (r, -w * .18), (r, w * .18), (r * .96, w * .42), (r * .86, w * .52), (r * .70, w * .40))], None, (False, False))
    tr = [tyre] + [box(at(a, r * 1.0, dx), (w * .34, r * .13, r * .055), (math.degrees(a) - 90, 0, 0), 0) for k in range(knobs) for a, dx in ((k * 2 * math.pi / knobs, w * .22), ((k + .5) * 2 * math.pi / knobs, -w * .22))]
    rim = loft([[at(a, q, dx) for a in [k * 2 * math.pi / seg for k in range(seg)]] for q, dx in ((r * .64, -w * .36), (r * .73, -w * .42), (r * .73, w * .42), (r * .64, w * .36), (r * .64, -w * .36))], None, (False, False))
    sp = [tube([at(a, r * hub, out), at(a + d, r * .44, out), at(a + d * 1.7, r * .67, out)], [r * .045 * fat, r * .032 * fat, r * .036 * fat], 6) for k in range(spokes) for a in [k * 2 * math.pi / spokes] for d in (.16, -.16)]
    if wire: sp = [cyl(at(a, r * hub * .8, s * w * .30), at(a + d, r * .66), r * .009, seg=4) for k in range(spokes) for a in [k * 2 * math.pi / spokes] for d, s in ((.30, 1), (-.30, -1))]
    h = [rim] + sp + [cyl((x - w * .55, y, z), (x + w * .55, y, z), r * hub, seg=16, bevel=r * .02)]
    if disc: h += [cyl((x + disc, y, z), (x + disc + math.copysign(.004, disc), y, z), r * .42, seg=22)]
    a, b = join(tr, "Rubber_" + name), join(h, metal + "_" + name); pivot(a, c); pivot(b, c); return [a, b]

def _steer(name, p, lean, r=.13):
    """A steering wheel that leans away from the driver. The game spins it round the same lean."""
    st = join([ring((0, 0, 0), r, .013, a=26, b=8), cyl((0, 0, -.012), (0, 0, .02), .035, seg=14, bevel=.004), box((0, 0, 0), (r * 1.9, .026, .010), bevel=.003), box((0, -r * .45, 0), (.026, r * .9, .010), bevel=.003)], name)
    st.data.transform(Matrix.Translation(V(p)) @ Matrix.Rotation(math.radians(-lean), 4, "X") @ Matrix.Rotation(math.pi, 4, "Z")); pivot(st, p); return st

def _slab(p, w, x=0):
    """An outline seen from the side (y, z), as thick as 2 w."""
    bm = bmesh.new(); L = [bm.verts.new((x + w, y, z)) for y, z in p]; R = [bm.verts.new((x - w, y, z)) for y, z in p]; n = len(p)
    for k in range(n): j = (k + 1) % n; bm.faces.new((L[k], L[j], R[j], R[k]))
    bm.faces.new(L); bm.faces.new(R); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); me = bpy.data.meshes.new("s"); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new("s", me); bpy.context.collection.objects.link(o); return o

def _bev(o, w, seg=2, a=.5):
    m = o.modifiers.new("b", "BEVEL"); m.width = w; m.segments = seg; m.limit_method = "ANGLE"; m.angle_limit = a; _only(o); bpy.ops.object.modifier_apply(modifier="b"); return o

def _skin(o):
    from mathutils.bvhtree import BVHTree
    bm = bmesh.new(); bm.from_mesh(o.data); return BVHTree.FromBMesh(bm)

def _onto(tree, q, lift, nx=9, ny=4):
    """A patch over four corners (x, y seen from above), laid on a body: lights, stripes."""
    me = bpy.data.meshes.new("p"); v = []
    for j in range(ny):
        for i in range(nx):
            t, u = i / (nx - 1), j / (ny - 1); x, y = [(q[0][k] * (1 - t) + q[1][k] * t) * (1 - u) + (q[3][k] * (1 - t) + q[2][k] * t) * u for k in (0, 1)]
            h = tree.ray_cast(V((x, y, 3)), V((0, 0, -1)))[0]; v.append((x, y, (h.z if h else .4) + (lift if 0 < i < nx - 1 and 0 < j < ny - 1 else -.004)))
    up = (q[1][0] - q[0][0]) * (q[3][1] - q[0][1]) - (q[1][1] - q[0][1]) * (q[3][0] - q[0][0]) > 0
    me.from_pydata(v, [], [(j * nx + i, j * nx + i + 1, (j + 1) * nx + i + 1, (j + 1) * nx + i)[::1 if up else -1] for j in range(ny - 1) for i in range(nx - 1)])
    o = bpy.data.objects.new("p", me); bpy.context.collection.objects.link(o); return o

def _curve(keys, n):
    """Smooth in between rows of numbers; the first one is where they are."""
    out = []; cat = lambda a, b, c, d, t: .5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)
    for i in range(len(keys) - 1):
        q = [keys[max(0, i - 1)], keys[i], keys[i + 1], keys[min(len(keys) - 1, i + 2)]]
        out += [[cat(*[r[j] for r in q], k / n) for j in range(len(keys[0]))] for k in range(n)]
    return out + [list(keys[-1])]

def Supercar():
    """Low, wide and open: two seats in the middle, the engine behind them, a wing. The driver sits on the left."""
    reset()
    #        y      wide  under fender deck
    keys = [(-2.16, .66, .19, .36, .345), (-2.08, .80, .15, .44, .41), (-1.80, .92, .14, .62, .50), (-1.30, .965, .14, .765, .585), (-.90, .945, .14, .73, .675), (-.45, .93, .14, .665, .70), (.10, .925, .14, .675, .72), (.55, .945, .14, .755, .80),
            (.90, .975, .14, .845, .895), (1.35, .99, .15, .90, .90), (1.75, .975, .20, .875, .85), (2.06, .93, .30, .83, .80), (2.12, .90, .36, .80, .775)]
    def ring_(y, w, b, f, d):
        m = b + (f - b) * .52
        h = [(w * .90, b), (w * .965, b + .05), (w * .955, b + (f - b) * .28), (w, m), (w * .995, b + (f - b) * .74), (w * .955, f - (f - b) * .07), (w * .86, f), (w * .74, f - .004), (w * .60, (f + d) / 2 - .006), (w * .48, d), (w * .22, d + .012)]
        return [(x, y, z) for x, z in h] + [(-x, y, z) for x, z in h[::-1]]
    body = loft([ring_(*k) for k in _curve(keys, 3)])
    for y in (-1.3, 1.3):
        for s in (1, -1): _cut(body, cyl((s * .60, y, .345), (s * 1.1, y, .345), .385, seg=30))
    _cut(body, _bev(_slab([(-.70, .235), (-.66, 1.3), (.62, 1.3), (.50, .235)], .70), .05))
    # Air: two big mouths in front, a slash in each door that ends in front of the back wheel, slots over the engine.
    for s in (1, -1):
        _cut(body, _slab([(-2.3, .20), (-2.3, .315), (-1.98, .33), (-1.94, .20)], .215, s * .50))
        g = loft([[(s * 1.05, y, z) for y, z in ((.02, .44), (.66, .33), (.80, .64), (.62, .66))], [(s * .80, y, z) for y, z in ((.56, .44), (.78, .36), (.86, .62), (.74, .62))]]); _cut(body, g)
        _cut(body, _slab([(-1.02, .78), (-.86, .78), (-.80, .69), (-.90, .665)], .11, s * .66))
    body = _bev(body, .010, 1, .62)
    # Two humps behind the heads run down over the engine.
    humps = [loft([oval(y, w, h, z, 18, 2.4, s * .36) for y, w, h, z in ((.60, .20, .19, .86), (.66, .235, .235, .87), (.95, .225, .19, .87), (1.35, .18, .11, .87), (1.72, .10, .03, .855))]) for s in (1, -1)]
    lip = _bev(_slab([(-2.24, .125), (-2.235, .15), (-1.7, .155), (-1.7, .125)], .84), .006, 1)
    skirts = [_bev(_slab([(-.86, .10), (-.86, .165), (.88, .175), (.88, .10)], .035, s * .925), .008, 1) for s in (1, -1)]
    wing = loft([[(x, y + 1.96, z + 1.115 + (.015 if abs(x) > .7 else 0)) for y, z in ((-.17, .0), (-.10, .028), (.03, .024), (.15, .058), (.15, .046), (.03, .004), (-.10, -.006))] for x in (-.90, -.70, 0, .70, .90)])
    ends = [_bev(_slab([(1.76, 1.03), (1.76, 1.15), (1.90, 1.19), (2.14, 1.21), (2.14, 1.04)], .010, s * .905), .004, 1) for s in (1, -1)]
    struts = [_bev(_slab([(1.80, .84), (1.90, .84), (2.03, 1.125), (1.90, 1.115)], .014, s * .46), .004, 1) for s in (1, -1)]
    diff = [_bev(_slab([(1.72, .13), (1.72, .19), (2.14, .33), (2.16, .30)], .74), .006, 1)] + [_slab([(1.80, .13), (2.17, .20), (2.17, .35), (1.80, .20)], .010, x) for x in (-.50, -.25, 0, .25, .50)]
    back = [box((0, 2.095, .58), (1.52, .06, .20), (-6, 0, 0), .02)]
    slots = [box((0, 1.10 + k * .135, .915 - k * .010), (.26, .07, .022), (-16, 0, 0), .004, 1) for k in range(5)]
    mouths = [box((s * .50, -2.00, .265), (.42, .02, .12), bevel=0) for s in (1, -1)] + [box((s * .50, -2.06, z), (.42, .06, .010), bevel=0) for s in (1, -1) for z in (.245, .285)]
    side = [box((s * .80, .74, .49), (.02, .26, .26), (12, 0, 0), 0) for s in (1, -1)]
    seam = [tube([(s * .957, -.62, .22), (s * .958, -.70, .42), (s * .945, -.66, .62)], [.0045] * 3, 4) for s in (1, -1)] + [tube([(s * .948, .42, .20), (s * .955, .50, .40)], [.0045] * 2, 4) for s in (1, -1)]
    wells = [cyl((s * .56, y, .345), (s * .64, y, .345), .383, seg=24) for s in (1, -1) for y in (-1.3, 1.3)]
    inside = [box((0, -.08, .245), (1.36, 1.10, .03), bevel=.005, seg=1), _bev(_slab([(-.72, .48), (-.72, .70), (-.62, .765), (-.46, .755), (-.42, .69), (-.50, .60), (-.50, .48)], .69), .02), _bev(_slab([(-.55, .24), (-.50, .52), (-.30, .46), (.40, .44), (.50, .24)], .085), .02),
              cyl((.36, -.50, .60), (.36, -.36, .685), .024, seg=8), box((.36, -.47, .775), (.30, .10, .05), (12, 0, 0), .018)]
    mirrors = [tube([(s * .80, -.60, .72), (s * .92, -.60, .80), (s * .98, -.58, .84)], [.016, .012, .012], 6) for s in (1, -1)] + [ball((s * 1.03, -.575, .865), (.085, .05, .048), sub=2) for s in (1, -1)]
    # The windscreen: bent round, with a frame.
    def pane(t, off): return [(math.sin(a) * (.80 - .13 * t) + 0, -.98 + .50 * t + .34 * (1 - math.cos(a)) * (1 - .25 * t) + off, .675 + .425 * t - .015 * abs(math.sin(a))) for a in [math.radians(-62 + 124 * k / 12) for k in range(13)]]
    glass = loft([pane(.03, 0) + pane(.03, .012)[::-1], pane(.98, 0) + pane(.98, .012)[::-1]])
    fr = [tube(pane(1, .006), [.017] * 13, 6), tube([pane(t, .006)[0] for t in (-.05, .5, 1)], [.022, .019, .017], 6), tube([pane(t, .006)[-1] for t in (-.05, .5, 1)], [.022, .019, .017], 6)]
    seat, belt = [], []
    for x in (.36, -.36):
        seat += [loft([oval(y, w, h, z, 14, 3.5, x) for y, w, h, z in ((-.14, .20, .035, .335), (-.08, .235, .055, .325), (.22, .235, .055, .315), (.32, .22, .06, .32))])]
        b = loft([oval(0, w, h, z, 14, 3.5, 0) for z, w, h in ()]) if False else _bev(_slab([(.26, .30), (.18, .50), (.27, .78), (.36, .97), (.46, .97), (.42, .74), (.38, .30)], .20, x), .045)
        seat += [b] + [_bev(_slab([(.10, .33), (.09, .50), (.18, .76), (.30, .78), (.32, .33)], .032, x + s * .215), .022) for s in (1, -1)]
        belt += [box((x, .20, .56), (.055, .016, .42), (-18, 0, 0), .003, 1)]
    st = _steer("Black_Steer", (.36, -.34, .70), 66, .15)
    # Lights lie on the skin: narrow, swept back, a little proud of it.
    skin = _skin(body); onto = lambda q, lift, nx, ny: _onto(skin, q, lift, nx, ny)
    beds = [onto([(s * .50, -2.055), (s * .845, -1.86), (s * .875, -1.58), (s * .60, -1.90)], .010, 11, 5) for s in (1, -1)]
    lamps = [onto([(s * .545, -2.025), (s * .82, -1.86), (s * .845, -1.72), (s * .60, -1.945)], .018, 11, 4) for s in (1, -1)]
    tail = [box((0, 2.126, .665), (1.56, .024, .030), bevel=.006, seg=1)] + [box((s * .70, 2.122, .60), (.16, .024, .022), bevel=.006, seg=1) for s in (1, -1)]
    pipes = [cyl((x, 2.02, .44), (x, 2.17, .44), .050, seg=16, bevel=.004) for x in (-.13, .13)]; soot = [cyl((x, 2.168, .44), (x, 2.173, .44), .038, seg=14) for x in (-.13, .13)]
    parts = [lite(join([body] + humps, "Paint_Body"), .85), lite(join([lip] + skirts + [wing] + ends + struts + diff + back + slots + mouths + side + seam + wells + inside + mirrors + fr + soot + beds, "Black_Trim"), .8), lite(join(seat, "Leather_Seats"), .7), join(belt, "Red_Belts"), join([glass], "Glass_Screen"), st,
             join(lamps, "Light_Head"), join(tail, "Red_Tail"), join(pipes, "Metal_Pipes"), join([box((.30, -.415, .735), (.20, .012, .055), (-18, 0, 0), .004, 1)], "NeonBlue_Dials")]
    for n, s, y, w in (("FL", 1, -1.3, .24), ("FR", -1, -1.3, .24), ("BL", 1, 1.3, .29), ("BR", -1, 1.3, .29)): parts += _mag(n, (s * .83, y, .345), .345, w, 5, 0, "Metal", s * w * .02, .15, fat=2, out=s * w * .28)
    done("Supercar", parts, ao=.5, dist=.4)

def Jeep():
    """Square and tall, for anywhere: flat wings, a windscreen that stands up straight, a canvas roof, four seats, cans and a spare wheel on the back."""
    reset()
    P = [(-1.86, .60), (-1.86, 1.06), (-.78, 1.12), (-.70, 1.13), (-.50, 1.13), (-.44, .84), (-.38, .78), (.34, .78), (.40, .84), (.46, 1.13), (1.86, 1.13), (1.86, .60), (1.70, .54), (-1.70, .54)]
    tub = _slab([(-.80, .54), (-.80, 1.11), (-.50, 1.13), (-.44, .84), (-.38, .78), (.34, .78), (.40, .84), (.46, 1.13), (1.86, 1.13), (1.86, .62), (1.78, .54)], .76)
    _cut(tub, box((0, .52, 1.22), (1.40, 2.46, 1.20), bevel=0))
    for s in (1, -1): _cut(tub, _slab([(.74, .3), (.84, .86), (.96, .95), (1.64, .95), (1.76, .86), (1.82, .3)], .20, s * .80))
    nose = loft([[(x * w, y, z) for x, z in ((-1, .56), (-1, h - .05), (-.90, h), (0, h + .022), (.90, h), (1, h - .05), (1, .56))] for y, w, h in ((-1.88, .53, 1.03), (-1.84, .54, 1.05), (-.80, .60, 1.115), (-.78, .60, 1.115))])
    cowl = _bev(box((0, -.76, 1.05), (1.52, .20, .15), bevel=0), .02)
    grille = _bev(_slab([(-1.93, .60), (-1.95, .64), (-1.93, 1.05), (-1.90, 1.075), (-1.82, 1.075), (-1.82, .60)], .60), .02)
    boxes = [box((s * .60, 1.30, .98), (.32, 1.10, .10), bevel=.02) for s in (1, -1)]
    # Wings: a flat sheet that folds down at both ends.
    def wing(s, y, x0, x1, w=.56):
        q = [(-w - .10, .66), (-w - .02, .90), (-w * .72, .985), (w * .72, .985), (w + .02, .90), (w + .10, .66)]
        return _bev(loft([[(s * x, y + a, z) for a, z in q] + [(s * x, y + a * .93, z - .035) for a, z in q[::-1]] for x in (x0, x1)]), .010, 1)
    wings = [wing(s, -1.28, .50, .97) for s in (1, -1)]; flares = [wing(s, 1.29, .74, .97) for s in (1, -1)]
    lines = [box((s * .763, y, .98), (.006, .010, .24), bevel=0) for s in (1, -1) for y in (.56, .80)]
    gate = [box((0, 1.885, .88), (1.30, .04, .42), bevel=.015)]
    body = join([_bev(tub, .018), nose, cowl, grille] + boxes + gate + wings, "Paint_Body")
    # Frame of the windscreen, posts and the canvas over the top.
    fr = [cyl((s * .70, -.71, 1.12), (s * .67, -.56, 1.80), .028, seg=8) for s in (1, -1)] + [cyl((-.70, -.71, 1.13), (.70, -.71, 1.13), .024, seg=8), cyl((-.67, -.56, 1.80), (.67, -.56, 1.80), .028, seg=8), cyl((0, -.70, 1.13), (0, -.56, 1.80), .014, seg=6)]
    fr += [tube([(s * .71, .52, 1.10), (s * .70, .52, 1.70), (s * .62, .52, 1.84), (0, .52, 1.88), ], [.026] * 4, 8) for s in (1, -1)] + [tube([(s * .71, 1.78, 1.10), (s * .68, 1.74, 1.66), (s * .60, 1.72, 1.78)], [.026] * 3, 8) for s in (1, -1)]
    glass = _bev(_slab([(-.712, 1.15), (-.700, 1.15), (-.560, 1.79), (-.572, 1.79)], .665), .002, 1)
    def roof(y, z, w, th=.022):
        o = [(w, z - .16), (w * .99, z - .06), (w * .93, z), (w * .5, z + .030), (0, z + .038), (-w * .5, z + .030), (-w * .93, z), (-w * .99, z - .06), (-w, z - .16)]; return [(x, y, q) for x, q in o] + [(x * .965, y, q - th) for x, q in o[::-1]]
    top = loft([roof(*r) for r in ((-.62, 1.83, .72), (-.10, 1.868, .735), (.20, 1.858, .735), (.52, 1.90, .74), (.95, 1.870, .735), (1.35, 1.865, .73), (1.80, 1.80, .72))])
    sides = [loft([[(s * .725, y, z), (s * .705, y, z)] for y, z in ((.56, 1.76), (1.78, 1.70), (1.84, 1.13), (.56, 1.13))]) for s in ()]
    def flap(s):
        q = [(.56, 1.16), (.56, 1.78), (1.18, 1.77), (1.80, 1.70), (1.84, 1.16)]; o = _slab(q, .010, s * .725); return _cut(o, box((s * .725, 1.19, 1.47), (.1, .80, .34), bevel=.02))
    back = _cut(_slab([(1.825, 1.14), (1.845, 1.14), (1.815, 1.72), (1.795, 1.72)], .71), box((0, 1.82, 1.46), (.92, .3, .32), bevel=.03))
    straps = [tube([(x, y - .004, z + .012) for x, y, z in ((-.735, y0, 1.70), (-.73, y0, 1.80), (-.68, y0, z0), (-.36, y0, z0 + .032), (0, y0, z0 + .040), (.36, y0, z0 + .032), (.68, y0, z0), (.73, y0, 1.80), (.735, y0, 1.70))], [.011] * 9, 4) for y0, z0 in ((.30, 1.868), (1.35, 1.862))]
    panes = [box((s * .725, 1.19, 1.47), (.006, .82, .36), bevel=0) for s in (1, -1)] + [box((0, 1.822, 1.46), (.94, .006, .34), (3, 0, 0), 0)]
    # Bumpers of steel, a winch, tow hooks, steps, a snorkel, a shovel.
    iron = flares + [_bev(_slab([(-2.16, .56), (-2.18, .62), (-2.16, .74), (-1.98, .74), (-1.98, .56)], .88), .012, 1), box((0, 1.98, .62), (1.50, .14, .15), bevel=.015), cyl((-.17, -2.10, .79), (.17, -2.10, .79), .052, seg=14), box((.21, -2.09, .79), (.06, .13, .13), bevel=.01, seg=1), box((-.21, -2.09, .79), (.06, .13, .13), bevel=.01, seg=1)]
    iron += [ring((s * .52, -2.20, .62), .040, .012, (0, 90, 0), 12, 6) for s in (1, -1)] + [box((s * .86, 0, .50), (.18, 1.34, .045), bevel=.012, seg=1) for s in (1, -1)] + [box((s * .78, y, .50), (.14, .05, .05), bevel=0) for s in (1, -1) for y in (-.45, .45)]
    iron += [box((0, 0, .49), (1.04, 3.6, .12), bevel=.02, seg=1), box((0, .46, .635), (1.42, 2.40, .05), bevel=.008, seg=1)]
    iron += [cyl((-.655, -.90, .95), (-.66, -.90, 1.12), .035, seg=10), tube([(-.70, -.96, 1.02), (-.775, -.84, 1.10), (-.775, -.70, 1.40), (-.77, -.62, 1.78), (-.77, -.61, 1.90)], [.034] * 5, 8), box((-.77, -.645, 1.95), (.085, .12, .11), bevel=.02)]
    iron += [box((0, -.60, 1.03), (1.42, .18, .20), bevel=.03), cyl((.38, -.54, 1.00), (.38, -.40, 1.11), .022, seg=8), cyl((0, -.22, .64), (.01, -.30, .90), .012, seg=6), ball((.01, -.30, .92), .028, sub=1)] + [box((s * .44, -.83 - .5, 1.092), (.03, .14, .02), bevel=.004, seg=1) for s in (1, -1)]
    iron += [cyl((s * .74, -.70, 1.26), (s * .92, -.72, 1.28), .010, seg=6) for s in (1, -1)] + [box((s * .96, -.715, 1.32), (.13, .035, .19), bevel=.012, seg=1) for s in (1, -1)] + both(ring((.44, -1.955, .90), .112, .014, (90, 0, 0), 22, 6)) + [box((0, 1.93, .92), (.26, .10, .26), bevel=.01, seg=1)]
    iron += [cyl((s * .20 + .0, -.695, 1.135), (s * .20 + .20, -.665, 1.34), .008, seg=4) for s in (-1.6, .6)]
    slats = [box((x, -1.945, .845), (.060, .03, .29), bevel=.012, seg=1) for x in (-.26, -.13, 0, .13, .26)] + both(ring((.44, -1.962, .90), .106, .010, (90, 0, 0), 22, 6))
    # Doors: steel below, a frame round a window above. The hinge is at the front; Car.cs swings everything that ends in DoorL / DoorR.
    doors = []
    for s, n in ((1, "L"), (-1, "R")):
        d = _slab([(.36, .755), (.425, .83), (.49, 1.13), (.49, 1.765), (-.53, 1.765), (-.655, 1.15), (-.53, 1.115), (-.465, .83), (-.40, .755)], .017, s * .782)
        _cut(d, _slab([(.43, 1.20), (.43, 1.705), (-.488, 1.705), (-.588, 1.20)], .1, s * .782)); _bev(d, .007, 1)
        ribs = [box((s * .800, -.03, 1.0), (.012, .72, .020), bevel=.004, seg=1)]
        d = lite(join([d] + ribs, "Paint_Door" + n), .9); g = join([_slab([(.44, 1.19), (.44, 1.715), (-.495, 1.715), (-.60, 1.19)], .004, s * .782)], "Glass_Door" + n)
        h = join([box((s * .815, .34, 1.075), (.03, .15, .035), bevel=.010), box((s * .803, .34, 1.075), (.012, .18, .065), bevel=.008), box((s * .752, .30, 1.05), (.03, .12, .03), bevel=.010)] + [cyl((s * .79, -.545, z), (s * .79, -.545, z + .09), .016, seg=8) for z in (.86, 1.02)], "Metal_Door" + n)
        for o in (d, g, h): pivot(o, (s * .782, -.545, 1.0))
        doors += [d, g, h]
    seat = [x for sx in (.38, -.38) for y in (.12, 1.02) for x in (box((sx, y, .735), (.50, .48, .12), bevel=.035), box((sx, y + .25, 1.01), (.48, .10, .48), (-8, 0, 0), .04), box((sx, y + .30, 1.30), (.25, .085, .13), (-8, 0, 0), .03))]
    can = [_bev(box((s * .52, 1.965, .93), (.24, .14, .34), bevel=0), .022) for s in (1, -1)] + [tube([(s * .52 - .06, 1.965, 1.09), (s * .52 - .04, 1.965, 1.135), (s * .52 + .04, 1.965, 1.135), (s * .52 + .06, 1.965, 1.09)], [.012] * 4, 6) for s in (1, -1)]
    lamps = both(cyl((.44, -1.94, .90), (.44, -1.966, .90), .102, .092, 20, .006)) + both(cyl((.30, -.665, 1.93), (.30, -.70, 1.93), .070, .066, 16, .004)); pods = both(cyl((.30, -.60, 1.93), (.30, -.685, 1.93), .050, .078, 16, .006)) + both(cyl((.30, -.62, 1.80), (.30, -.62, 1.88), .014, seg=6))
    st = _steer("Black_Steer", (.38, -.38, 1.12), 62, .165)
    spade = [cyl((-.79, .52, 1.03), (-.79, 1.08, 1.03), .016, seg=8)]; blade = [box((-.79, .38, 1.03), (.018, .26, .18), bevel=.008, seg=1)]
    parts = [lite(body, .85), lite(join(fr + iron + pods, "Black_Trim"), .75), lite(join([top, back] + [flap(s) for s in (1, -1)], "Stealth_Canvas"), .9), join(straps, "Leather_Straps"), join([glass] + panes, "Glass_Screen"), lite(join(seat, "Leather_Seats"), .6), st, join(can, "Olive_Cans"),
             join(lamps, "Light_Head"), join(both(box((.68, 1.905, .72), (.10, .03, .16), bevel=.01)), "Red_Tail"), join(both(box((.80, -1.86, .955), (.10, .06, .05), bevel=.01)), "Orange_Blink"), join(spade, "Wood_Spade"), join(blade + slats, "Metal_Blade"), join([cyl((.38 + s * .08, -.508, 1.075), (.38 + s * .08, -.502, 1.077), .045, seg=14) for s in (1, -1)], "White_Dials")]
    sp = _mag("Spare", (0, 0, 0), .40, .24, 6, 14, "Metal", 0, .2)
    for o in sp: o.data.transform(Matrix.Translation(V((0, 2.10, 1.00))) @ Matrix.Rotation(math.radians(90), 4, "Z")); o.matrix_basis = Matrix()
    parts += sp + doors
    for n, s, y in (("FL", 1, -1.28), ("FR", -1, -1.28), ("BL", 1, 1.28), ("BR", -1, 1.28)): parts += _mag(n, (s * .82, y, .42), .42, .27, 6, 16, "Metal", s * .02, .24, fat=2, out=s * .07)
    done("Jeep", parts, ao=.5, dist=.4)

def GoKart():
    """A racing kart: bare frame, fairings with a number, a hugging seat, an engine with fins next to it."""
    reset()
    F = [tube([(s * .16, -.80, .10), (s * .27, -.62, .09), (s * .30, -.20, .085), (s * .33, .30, .085), (s * .30, .78, .11)], [.017] * 5, 8) for s in (1, -1)]
    F += [cyl((-.30, y, z), (.30, y, z), .015, seg=8) for y, z in ((-.58, .09), (.10, .085), (.44, .09))] + [tube([(-.30, .78, .11), (0, .80, .12), (.30, .78, .11)], [.017] * 3, 8), tube([(-.46, .86, .13), (-.40, .90, .13), (0, .91, .13), (.40, .90, .13), (.46, .86, .13)], [.022] * 5, 8), tube([(-.46, .86, .22), (-.40, .90, .22), (0, .91, .22), (.40, .90, .22), (.46, .86, .22)], [.014] * 5, 8)]
    F += [x for s in (1, -1) for x in (cyl((s * .40, .905, .13), (s * .40, .905, .22), .012, seg=6), cyl((s * .28, .79, .11), (s * .28, .90, .13), .012, seg=6), cyl((s * .29, -.10, .085), (s * .58, -.06, .10), .013, seg=6), cyl((s * .31, .28, .085), (s * .58, .24, .10), .013, seg=6))]
    chrome = [cyl((-.52, .56, .145), (.52, .56, .145), .017, seg=12)] + [cyl((s * .28, -.55, .10), (s * .43, -.50, .14), .017, seg=8) for s in (1, -1)] + [cyl((0, -.47, .16), (s * .40, -.43, .14), .008, seg=6) for s in (1, -1)] + [cyl((0, -.50, .10), (0, -.265, .425), .012, seg=10), cyl((-.10, .56, .145), (-.105, .56, .145), .085, seg=22)]
    pedals = [x for s, m in ((1, 0), (-1, 0)) for x in (cyl((s * .13, -.70, .09), (s * .13, -.74, .23), .008, seg=6), box((s * .13, -.745, .235), (.055, .012, .045), (-15, 0, 0), .003))]
    nose = loft([oval(y, w, h, z, 24, q) for y, w, h, z, q in ((-1.02, .20, .015, .11, 3), (-1.00, .36, .045, .125, 3.4), (-.94, .47, .065, .14, 3.6), (-.84, .50, .070, .155, 3.4), (-.76, .46, .060, .165, 3), (-.70, .40, .035, .17, 3))])
    nass = loft([[(x * w, y, z) for x, z in ((-1, z0), (-.55, z0 + .02), (0, z0 + .028), (.55, z0 + .02), (1, z0), (.6, z0 - .012), (0, z0 - .004), (-.6, z0 - .012))] for y, w, z0 in ((-.80, .10, .20), (-.70, .135, .27), (-.56, .145, .36), (-.42, .13, .435), (-.38, .10, .445))])
    pods = [loft([oval(y, w, h, z, 18, 3.6, s * .555) for y, w, h, z in ((-.36, .03, .03, .12), (-.32, .085, .065, .135), (-.10, .10, .085, .15), (.20, .105, .095, .155), (.36, .085, .075, .15), (.40, .04, .04, .14))]) for s in (1, -1)]
    white = [part(nose, "White_NoseStripe", lambda c, n: abs(c.x) < .12 and n.z > .2), part(nass, "White_Number", lambda c, n: n.z > .3 and -.68 < c.y < -.44)] + [part(p, "White_Pod%d" % k, lambda c, n: c.y > .02 and c.y < .30) for k, p in enumerate(pods)]
    shell = loft([oval_seat for oval_seat in [[(w * math.sin(a), y0 + d * math.cos(a) * .5, z + lift * (1 - math.cos(a)) * .5) for a in [(-1 + 2 * k / 14) * math.radians(sp) for k in range(15)]] + [((w - .012) * math.sin(a), y0 - .012 + (d - .02) * math.cos(a) * .5, z + .006 + lift * (1 - math.cos(a)) * .5) for a in [(1 - 2 * k / 14) * math.radians(sp) for k in range(15)]] for y0, z, w, d, sp, lift in ((.02, .115, .12, .40, 80, .10), (.02, .125, .165, .46, 96, .14), (.05, .17, .19, .48, 104, .13), (.10, .26, .20, .46, 100, .10), (.16, .38, .195, .42, 92, .05), (.22, .52, .18, .38, 84, .02), (.26, .63, .155, .33, 76, 0), (.28, .68, .10, .30, 60, 0))]])
    pad = [box((0, .335, .47), (.17, .03, .26), (-12, 0, 0), .012), box((0, .12, .135), (.22, .22, .02), bevel=.008)]
    tank = join([loft([oval(y, .085, .055, .165, 14, 3) for y in (-.40, -.385, -.23, -.215)]), cyl((0, -.31, .215), (0, -.31, .245), .025, seg=12)], "Yellow_Tank")
    E = V((.36, .33, .20)); eng = [box(E + V((0, .02, -.04)), (.15, .20, .11), bevel=.02), cyl(E + V((.08, .02, -.03)), E + V((.115, .02, -.03)), .070, seg=18, bevel=.008), cyl(E + V((0, .02, .15)), E + V((0, .02, .175)), .035, .025, 10)] + [box(E + V((0, .02, .025 + k * .020)), (.14, .15, .009), bevel=.003, seg=1) for k in range(6)]
    pipe = [tube([E + V((0, .10, .06)), E + V((-.02, .20, .04)), E + V((-.02, .32, .04)), E + V((-.10, .42, .05))], [.022, .026, .045, .040], 10), cyl(E + V((-.12, .44, .05)), E + V((-.17, .50, .055)), .020, seg=8)]
    filt = [cyl(E + V((-.02, -.10, .06)), E + V((-.03, -.20, .07)), .045, seg=14, bevel=.008)]
    floor = [box((0, -.42, .072), (.52, .56, .008), bevel=0), box((0, -.985, .155), (.02, .02, .02), bevel=0)]
    wheel = join([tube([(.125 * math.cos(a) * (1.0 if abs(math.sin(a)) < .8 else .95), .105 * math.sin(a) - .005, 0) for a in [k * 2 * math.pi / 14 for k in range(15)]], [.0135] * 15, 8), box((0, 0, 0), (.22, .032, .010), bevel=.004), box((0, 0, .012), (.075, .055, .022), bevel=.006), cyl((0, 0, -.03), (0, 0, 0), .025, seg=10)], "Black_Steer")
    wheel.data.transform(Matrix.Translation(V((0, -.25, .45))) @ Matrix.Rotation(math.radians(-52), 4, "X") @ Matrix.Rotation(math.pi, 4, "Z")); pivot(wheel, (0, -.25, .45))
    parts = [join([nose, nass] + pods, "Paint_Body"), join(F, "Gunmetal_Frame"), join(chrome + pedals, "Metal_Bits"), join([shell], "Black_Seat"), join(pad, "Red_Pads"), tank, join(eng + pipe, "Metal_Engine"), join(filt + floor, "Black_Floor"), wheel] + white
    for n, sx, y in (("FL", 1, -.50), ("FR", -1, -.50), ("BL", 1, .56), ("BR", -1, .56)): parts += _mag(n, (sx * (.50 if y < 0 else .52), y, .14), .14, .13 if y < 0 else .19, spokes=4, metal="Gold", hub=.26, seg=24)
    done("GoKart", parts, ao=.5, dist=.16)

def Skateboard():
    reset(); ys = [-.5 + .13 * (1 - math.cos(k * math.pi / 14)) for k in range(8)]; ys = ys + [-.28 + k * .56 / 6 for k in range(1, 6)] + [-y for y in ys[::-1]]
    def board(low, high, shrink, name):
        bm = bmesh.new(); rows = []
        for y in ys:
            e = max(0, abs(y) - .34) / .16; w = max(.012, .13 * math.sqrt(max(0, 1 - max(0, (abs(y) - .37) / .131) ** 2))) * shrink; z = .125 + .075 * e ** 1.5
            rows.append([[bm.verts.new((x * w, y * shrink, z + .008 * x * x + dz)) for x in (-1, -.5, 0, .5, 1)] for dz in (high, low)])
        for a, b in zip(rows, rows[1:]):
            for k in range(4): bm.faces.new((a[0][k], a[0][k + 1], b[0][k + 1], b[0][k])); bm.faces.new((a[1][k + 1], a[1][k], b[1][k], b[1][k + 1]))
            bm.faces.new((a[0][0], b[0][0], b[1][0], a[1][0])); bm.faces.new((b[0][4], a[0][4], a[1][4], b[1][4]))
        for r in (rows[0], rows[-1]): bm.faces.new(r[0] + r[1][::-1])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces); me = bpy.data.meshes.new("d"); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new("d", me); bpy.context.collection.objects.link(o); return join([o], name)
    deck, grip = board(-.014, 0, 1, "Paint_Deck"), board(-.002, .002, .975, "Black_Grip")
    truck = [x for y in (-.29, .29) for x in (box((0, y, .098), (.06, .09, .03), bevel=.005), cyl((-.115, y, .055), (.115, y, .055), .010, seg=8), cone((0, y, .10), (0, y, .055), .032, .018, 8))]
    parts = [deck, grip, join(truck, "Metal_Trucks")]
    for m, sx, y in (("FL", 1, -.29), ("FR", -1, -.29), ("BL", 1, .29), ("BR", -1, .29)):
        w = join([cyl((sx * .085, y, .034), (sx * .125, y, .034), .034, seg=14, bevel=.006)], "Yellow_" + m); pivot(w, (sx * .105, y, .034)); parts.append(w)
    done("Skateboard", parts, {"Black_Grip": speck(.5, 160)}, ao=.5, dist=.1)

def Ebike():
    """An electric dirt bike: a forged frame round a big battery, a long flat seat, long forks, a spring in the back, knobbly tyres."""
    reset(); R = .335; hub = V((0, -.70, R)); head = V((0, -.37, .86)); back = V((0, .56, R)); piv = V((0, .10, .42)); P = (0, -.45, .98)
    side = lambda s, pts, x0, x1: loft([[(s * x, y, z) for y, z in pts] for x in (x0, x1)])
    # the two big frame beams from the steering head to where the swingarm turns, with a window each
    beam = [y for s in (1, -1) for y in (loft([[V((s * (cx - .016), y - n[0] * h, z - n[1] * h)), V((s * (cx + .016), y - n[0] * h * .8, z - n[1] * h * .8)), V((s * (cx + .016), y + n[0] * h * .8, z + n[1] * h * .8)), V((s * (cx - .016), y + n[0] * h, z + n[1] * h))] for cx, y, z, h, n in ((.030, -.39, .84, .060, (.55, .83)), (.066, -.27, .775, .055, (.50, .86)), (.086, -.10, .665, .048, (.55, .83)), (.088, .05, .555, .048, (.80, .60)), (.084, .11, .43, .062, (.97, .2)), (.080, .10, .33, .050, (.97, -.1)))]),
        tube([V((s * .035, -.36, .79)), V((s * .075, -.26, .58)), V((s * .078, -.17, .36)), V((s * .070, -.05, .275)), V((s * .078, .10, .33))], [.017] * 5, 8))]
    beam += [cyl(head + V((0, -.050, -.115)), head + V((0, .026, .062)), .038, seg=16, bevel=.004), cyl(piv + V((-.105, 0, 0)), piv + V((.105, 0, 0)), .028, seg=14, bevel=.004)]
    sub = [tube([V((s * .055, .02, .66)), V((s * .060, .30, .76)), V((s * .045, .66, .845))], [.014, .014, .012], 8) for s in (1, -1)] + [tube([V((s * .078, .11, .50)), V((s * .060, .28, .64)), V((s * .052, .42, .78))], [.012] * 3, 8) for s in (1, -1)]
    # battery box, its lid, charge lights, controller with cooling fins, bash plate
    batt = [side(1, ((-.255, .715), (-.02, .735), (.035, .60), (.020, .475), (-.130, .465), (-.205, .56)), -.066, .066)]
    ctrl = [box((0, -.045, .405), (.125, .19, .10), (0, 0, 0), .012)] + [box((s * .066, -.115 + k * .024, .405), (.010, .008, .085), bevel=0) for s in (1, -1) for k in range(7)]
    led = [box((s * .0672, -.165 + k * .030, .690), (.003, .020, .012), (4, 0, 0), 0) for s in (1, -1) for k in range(5)]
    bash = [loft([[(x, y, z - d) for x, d in ((-w, 0), (w, 0), (w * .9, .008), (-w * .9, .008))] for y, z, w in ((-.215, .40, .070), (-.175, .30, .078), (-.08, .255, .080), (.07, .270, .078))])]
    motor = [cyl(piv + V((-.082, -.005, -.10)), piv + V((.082, -.005, -.10)), .074, seg=24, bevel=.008), cyl(piv + V((.080, -.005, -.10)), piv + V((.094, -.005, -.10)), .050, seg=20, bevel=.004)] + [cyl(piv + V((.094, -.005 + .036 * math.cos(a), -.10 + .036 * math.sin(a))), piv + V((.099, -.005 + .036 * math.cos(a), -.10 + .036 * math.sin(a))), .006, seg=6) for a in [k * math.pi / 3 for k in range(6)]]
    # swingarm and the shock on top of it
    arm = [x for s in (1, -1) for x in (loft([[(s * (cx - .013), y, z - h), (s * (cx + .013), y, z - h * .7), (s * (cx + .013), y, z + h * .7), (s * (cx - .013), y, z + h)] for cx, y, z, h in ((.076, .10, .42, .034), (.088, .24, .405, .042), (.094, .42, .365, .030), (.098, .60, .333, .026))]), box((s * .098, .59, .335), (.034, .07, .048), bevel=.006))] + [box((0, .205, .425), (.18, .045, .055), bevel=.010)]
    a, b = V((0, .255, .455)), V((0, .115, .690)); d = (b - a).normalized()
    shock = [cyl(a, b, .011, seg=8), cyl(a + (b - a) * .62, b, .026, seg=14, bevel=.004), cyl(a, a + d * .025, .034, seg=14, bevel=.003)]
    q = d.to_track_quat("Z", "Y").to_matrix(); spring = [tube([a + d * (.025 + .165 * k / 40) + q @ V((.030 * math.cos(k * .95), .030 * math.sin(k * .95), 0)) for k in range(0, 41, 2)], [.0055] * 21, 5)]
    # seat and bodywork: narrow, flat, kicked up at the tail
    seat = loft([oval(y, w, h, z, 16, 3.2) for y, w, h, z in ((-.205, .020, .010, .800), (-.18, .045, .024, .803), (-.02, .060, .034, .818), (.20, .080, .038, .838), (.42, .088, .036, .862), (.58, .076, .030, .888), (.66, .050, .018, .905), (.675, .02, .008, .908))])
    body = [side(s, ((-.345, .845), (-.18, .795), (.06, .795), (.045, .735), (-.10, .685), (-.24, .665), (-.335, .755)), .070, .082) for s in (1, -1)] + [side(s, ((.20, .800), (.44, .835), (.68, .895), (.64, .835), (.42, .770), (.24, .735)), .064, .074) for s in (1, -1)]
    tailf = [loft([[(x * w, y, z + e) for x, e in ((-1, -.020), (-.75, .004), (0, .010), (.75, .004), (1, -.020), (.72, -.008), (0, -.002), (-.72, -.008))] for y, z, w in ((.48, .815, .060), (.66, .872, .070), (.80, .900, .062), (.92, .905, .045), (.96, .900, .025))])]
    # drive: a small cog, a big one, the chain, pegs, a stand
    pegs = [x for s in (1, -1) for x in (box((s * .165, .055, .335), (.095, .045, .016), bevel=0), cyl((s * .085, .07, .335), (s * .13, .058, .335), .011, seg=6))] + [box((s * (.125 + k * .026), .055, .346), (.006, .045, .010), bevel=0) for s in (1, -1) for k in range(4)]
    cog = [ring((-.112, back.y, back.z), .100, .006, (0, 90, 0), 30, 5)] + [box((-.112, back.y, back.z), (.004, .19, .016), (x, 0, 0), 0) for x in (0, 60, 120)] + [cyl((-.115, piv.y - .005, piv.z - .10), (-.106, piv.y - .005, piv.z - .10), .030, seg=12)]
    chain = [tube([V((-.112, piv.y - .005, piv.z - .10 + u * .030)), V((-.112, .33, .328 + u * .066)), V((-.112, back.y, back.z + u * .104))], [.006] * 3, 5) for u in (1, -1)]
    stand = [tube([V((.095, .20, .36)), V((.135, .27, .19)), V((.165, .31, .015))], [.010, .010, .013], 6)]
    # everything that turns with the handlebars: the fork's thick tubes on top, thin shiny ones below
    ax = (head + V((0, .02, .06)) - (head + V((0, -.05, -.115)))).normalized(); F = lambda s, u: V((s * .088, hub.y + .035, R)) + ax * u
    up = [cyl(F(s, .30), F(s, .69), .026, seg=14, bevel=.003) for s in (1, -1)]
    low = [cyl(F(s, -.01), F(s, .34), .017, seg=10) for s in (1, -1)] + [box(F(s, 0) + V((0, -.018, 0)), (.034, .070, .060), bevel=.008) for s in (1, -1)]
    clamp = [box((F(1, u) + F(-1, u)) / 2 + V((0, .018, 0)), (.235, .075, .032), (22, 0, 0), .009) for u in (.47, .655)]
    top = (F(1, .69) + F(-1, .69)) / 2
    bars = [tube([top + V(p) for p in ((-.375, .095, .125), (-.26, .060, .122), (-.17, .020, .100), (-.07, .000, .028), (0, 0, .026), (.07, .000, .028), (.17, .020, .100), (.26, .060, .122), (.375, .095, .125))], [.0125] * 9, 8), cyl(top + V((-.165, .018, .096)), top + V((.165, .018, .096)), .009, seg=8), cyl(top + V((-.060, .016, .098)), top + V((.060, .016, .098)), .024, seg=10, bevel=.004)] + [box(top + V((s * .035, 0, .018)), (.030, .040, .040), bevel=.005) for s in (1, -1)]
    bars += [cyl(top + V((s * .262, .061, .122)), top + V((s * .372, .094, .125)), .019, seg=12, bevel=.003) for s in (1, -1)] + [tube([top + V((s * .235, .030, .116)), top + V((s * .275, .010, .112)), top + V((s * .365, .045, .110))], [.007, .006, .005], 6) for s in (1, -1)]
    bars += [tube([top + V((s * .23, .03, .11)), top + V((s * .15, -.10, .03)), F(s, .42) + V((0, -.045, 0)), F(s, .12) + V((0, -.030, 0))], [.0045] * 4, 5) for s in (1, -1)]
    steer = join(up + clamp + bars, "Black_Steer"); shiny = join(low, "Metal_Fork"); plate = join([loft([[(x * w, top.y - .085 + abs(x) * .035 + dy + (top.z - z) * .25, z) for x, dy in ((-1, 0), (-.5, -.012), (.5, -.012), (1, 0), (.5, .004), (-.5, .004))] for z, w in ((top.z - .175, .060), (top.z - .15, .080), (top.z - .06, .092), (top.z + .055, .080), (top.z + .075, .055))])], "White_Plate")
    lamp = join([box((0, top.y - .082, top.z - .085), (.105, .020, .045), (14, 0, 0), .008)], "Light_Head"); rimb = join([box((0, top.y - .075, top.z - .085), (.125, .020, .062), (14, 0, 0), .010)], "Black_LampRim")
    ff = join([loft([[(x * w, y, z + e) for x, e in ((-1, -.022), (-.75, .002), (0, .012), (.75, .002), (1, -.022), (.72, -.010), (0, .002), (-.72, -.010))] for y, z, w in ((-1.09, .700, .022), (-1.05, .720, .046), (-.92, .752, .060), (-.74, .760, .066), (-.58, .735, .062), (-.44, .690, .046))])], "Paint_Fender")
    screen = join([box(top + V((0, .030, .135)), (.070, .052, .012), (30, 0, 0), .003)], "NeonBlue_Screen")
    for o in (steer, shiny, plate, lamp, rimb, ff, screen): pivot(o, P)
    parts = [join(body + tailf, "Paint_Body"), join(beam + arm, "Metal_Frame"), join(sub + ctrl + bash + chain + pegs, "Black_Bits"), join(batt, "Gunmetal_Battery"), join(motor + cog + stand + shock, "Metal_Motor"), join(spring, "Red_Spring"), join(led, "NeonGreen_Charge"), join([seat], "Black_Seat"), steer, shiny, plate, lamp, rimb, screen, ff, join([box((0, .955, .895), (.050, .012, .020), bevel=0)], "Red_Tail")]
    parts += _mag("F", tuple(hub), R, .085, spokes=14, knobs=24, disc=.055, seg=28, hub=.13, wire=True) + _mag("B", tuple(back), R, .100, spokes=14, knobs=24, disc=.062, hub=.15, seg=28, wire=True)
    done("Ebike", parts, ao=.45, dist=.12)

def Escooter():
    reset(); r = .105; f = V((0, -.46, r)); b = V((0, .42, r)); neck = V((0, -.36, .27)); top = V((0, -.24, .78))
    deck = [box((0, .06, .115), (.17, .66, .055), bevel=.018), tube([V((0, -.26, .13)), V((0, -.33, .20)), neck], [.040, .036, .032], 8)] + [box((s * .055, .42, .11), (.016, .16, .04), bevel=.005) for s in (1, -1)]
    guard = [tube([b + V((0, .125 * math.cos(a), .125 * math.sin(a))) for a in (.1, .8, 1.6, 2.3)], [.022, .026, .026, .022], 6)]
    steer = [cyl(neck + V((0, -.025, -.05)), top, .024, .020, 12), tube([(-.26, -.21, .80), (0, -.235, .785), (.26, -.21, .80)], [.013] * 3, 8), box((0, -.25, .815), (.07, .05, .022), (-14, 0, 0), .006)] + [tube([f + V((s * .05, 0, 0)), neck + V((s * .03, -.035, -.04))], [.014, .016], 6) for s in (1, -1)] + [cyl((s * .17, -.219, .795), (s * .27, -.208, .801), .019, seg=10) for s in (1, -1)]
    st = join(steer, "Black_Steer"); pivot(st, (0, -.34, .42)); lamp = join([ball((0, -.315, .66), (.022, .02, .026), sub=2)], "Light_Head"); pivot(lamp, (0, -.34, .42))
    parts = [join(deck, "Paint_Body"), join([box((0, .06, .1445), (.145, .60, .004), bevel=0)] + guard, "Black_Mat"), st, lamp, join([box((0, .555, .19), (.05, .015, .03), bevel=.004)], "Red_Tail")]
    parts += _wheel("F", tuple(f), r, .045, spokes=6, seg=20) + _wheel("B", tuple(b), r, .045, spokes=6, seg=20)
    done("Escooter", parts, ao=.5, dist=.12)

def Plane():
    """A stunt biplane with two open seats, one behind the other. Every big piece is a part of its own: they fly apart in a crash."""
    reset(); C = 1.10
    H = ((-1.40, .43, .43, C, 2), (-1.30, .45, .45, C, 2), (-.95, .45, .47, C - .01, 2.2), (-.50, .43, .47, C - .01, 2.6), (.10, .41, .45, C, 2.7), (.70, .38, .42, C + .01, 2.6), (1.30, .30, .35, C + .05, 2.4), (1.95, .20, .26, C + .10, 2.2), (2.50, .11, .18, C + .14, 2), (2.86, .04, .12, C + .16, 2))
    hull = loft([oval(y, w, h, z, 28, q) for y, w, h, z, q in H], None, (True, True))
    m = hull.modifiers.new("s", "SUBSURF"); m.levels = 1; m.subdivision_type = "SIMPLE"; _only(hull); bpy.ops.object.modifier_apply(modifier="s")
    turtle = loft([oval(y, w, h, z, 16, 2) for y, w, h, z in ((1.12, .30, .30, C + .20), (1.40, .24, .26, C + .19), (1.90, .15, .17, C + .19), (2.45, .06, .08, C + .20))]); hump = loft([oval(y, w, h, z, 16, 2) for y, w, h, z in ((.30, .30, .16, C + .36), (.40, .30, .15, C + .36), (.52, .28, .10, C + .36))])
    for y in (.02, .86): _cut(hull, box((0, y, C + .52), (.56, .56, .98), bevel=.10, seg=3))
    rims = [tube([(.30 * math.copysign(abs(math.cos(a)) ** .6, math.cos(a)), y + .30 * math.copysign(abs(math.sin(a)) ** .6, math.sin(a)), C + .435 - .03 * (y > .5)) for a in [k * 2 * math.pi / 20 for k in range(21)]], [.026] * 21, 6) for y in (.02, .86)]
    seats = [x for y in (.13, .97) for x in (box((0, y - .08, C - .20), (.44, .40, .08), bevel=.03), box((0, y + .12, C + .08), (.44, .08, .52), (-8, 0, 0), .035))]
    stripe = [part(hull, "White_HullStripe", lambda c, n: abs(n.x) > .5 and -1.2 < c.y < 2.4 and abs(c.z - (C + .02 + max(0, c.y) * .055)) < .10 - max(0, c.y) * .02)]
    def wing(half, y0, y1, z, up, th, name, sweep=0, root=.0, stripes=True):
        out = []
        prof = ((0, 0), (.04, .55), (.15, .95), (.32, 1), (.55, .75), (.80, .34), (1, .02), (.80, -.12), (.50, -.28), (.22, -.42), (.06, -.34))
        for s in (1, -1):
            rings = []; ts = [0, .12, .24, .36, .48, .60, .72, .82, .90, .955, .985, 1]
            for t in ts:
                r = math.sqrt(max(.02, 1 - max(0, (t - .82) / .18) ** 2)); mid = (y0 + y1) / 2 + sweep * t; h = (y1 - y0) / 2 * (.35 + .65 * r)
                rings.append([(s * (root + (half - root) * t), mid - h + 2 * h * u, z + up * t + th * v * (.4 + .6 * r)) for u, v in prof])
            w = loft(rings, None); L = "L" if s > 0 else "R"
            if stripes: out.append(part(w, "White_%s%sStripe" % (name, L), lambda c, n: (.60 < (abs(c.x) - root) / (half - root) < .82) or c.y < y0 + sweep * (abs(c.x) - root) / (half - root) + (y1 - y0) * .05))
            out.append(join([w, box((s * (root + (half - root) * .62), y1 + sweep * .62 - .16, z + up * .62 + th * .38), ((half - root) * .50, .012, .006), (0, -math.degrees(math.atan2(up, half - root)) * s, 0), 0)], "Paint_" + name + L))
        return out
    top = wing(3.05, -1.02, .02, C + 1.12, .05, .075, "WingTop", .10); low = wing(2.75, -.74, .24, C - .36, .16, .070, "Wing", .06, .30)
    tail = wing(1.05, 2.26, 2.84, C + .20, .02, .030, "Tail", .08, .04, False)
    fin = loft([[(x * w, y, z) for y, x in ((a, 0), (a + (b - a) * .2, 1), (a + (b - a) * .6, .8), (b, 0), (a + (b - a) * .6, -.8), (a + (b - a) * .2, -1))] for a, b, w, z in ((2.02, 2.92, .034, C + .20), (2.18, 3.02, .032, C + .42), (2.34, 3.06, .028, C + .64), (2.50, 3.02, .022, C + .82), (2.64, 2.92, .012, C + .92))]); finw = part(fin, "White_FinTip", lambda c, n: c.z > C + .62)
    cowl = loft([oval(y, r, r, C, 28, 2) for y, r in ((-1.62, .30), (-1.70, .33), (-1.74, .38), (-1.72, .43), (-1.60, .465), (-1.36, .475), (-1.30, .46), (-1.36, .44), (-1.60, .40), (-1.62, .30))], "White_Cowl", (False, False))
    eng = [cyl((0, -1.72, C), (0, -1.40, C), .15, .19, 16, .01), cyl((0, -1.44, C), (0, -1.40, C), .42, seg=24)] + [cyl(V((0, -1.58, C)) + d * (.13 + k * .036), V((0, -1.58, C)) + d * (.146 + k * .036), .062 - .002 * k, seg=10) for d in [V((math.cos(a), 0, math.sin(a))) for a in [k * 2 * math.pi / 7 + math.pi / 2 for k in range(7)]] for k in range(6)]
    blade = lambda s: loft([[V((dx * c * math.cos(tw) , -1.86 + dx * c * math.sin(tw) + dy, C + s * z)) for dx, dy in ((-1, 0), (-.3, -.012), (1, 0), (-.3, .010))] for z, c, tw in ((.06, .045, s * 1.0), (.22, .075, s * .75), (.45, .088, s * .50), (.68, .078, s * .36), (.82, .055, s * .30), (.88, .02, s * .28))])
    prop = join([blade(1), blade(-1)], "Wood_Prop"); tips = part(prop, "Yellow_PropTips", lambda c, n: abs(c.z - C) > .70); pivot(prop, (0, -1.86, C)); pivot(tips, (0, -1.86, C))
    spin = loft([oval(y, r, r, C, 18, 2) for y, r in ((-2.03, .008), (-2.01, .04), (-1.95, .080), (-1.87, .105), (-1.80, .11))], "Metal_Spinner")
    glass = [part(ball((0, y + .13, C + .44), (.30, .20, .24), (-12, 0, 0), sub=3), "g", lambda c, n, y=y: c.y < y + .04 and c.z > C + .42) for y in (-.40, .45)]
    for g in [o for o in list(bpy.data.objects) if o.type == "MESH" and o.name.startswith("Icosphere")]: bpy.data.objects.remove(g)
    def strut(a, b, w=.045): 
        d = (V(b) - V(a)).normalized(); q = d.to_track_quat("Z", "Y").to_matrix(); return loft([[V(p) + q @ V((x * .012, y * w, 0)) for x, y in ((0, -1), (1, -.4), (.9, .3), (0, 1), (-.9, .3), (-1, -.4))] for p in (a, b)])
    st = [x for s in (1, -1) for x in (strut((s * 1.95, -.48, C - .22), (s * 2.05, -.72, C + 1.13)), strut((s * 1.95, .06, C - .24), (s * 2.05, -.18, C + 1.13)), strut((s * .36, -.62, C + .38), (s * .50, -.76, C + 1.11)), strut((s * .36, -.28, C + .40), (s * .50, -.18, C + 1.11)))]
    wire = [cyl(a, b, .005, seg=4) for s in (1, -1) for a, b in (((s * .40, -.45, C - .30), (s * 2.02, -.45, C + 1.13)), ((s * .50, -.45, C + 1.11), (s * 1.95, -.22, C - .20)), ((s * .05, 2.80, C + .75), (s * .85, 2.62, C + .23)))]
    legs = [x for s in (1, -1) for x in (strut((s * .30, -.98, C - .38), (s * .66, -.98, .30), .050), strut((s * .30, -.48, C - .42), (s * .66, -.92, .32), .030))] + [cyl((-.70, -.98, .29), (.70, -.98, .29), .018, seg=8), tube([(0, 2.52, C - .02), (0, 2.70, C - .22), (0, 2.80, .60)], [.022, .020, .018], 8)]
    spats = [loft([oval(y, w, h, z, 14, 2.4, s * .74) for y, w, h, z in ((-1.34, .02, .03, .34), (-1.28, .06, .10, .36), (-1.08, .095, .17, .38), (-.88, .090, .16, .39), (-.62, .045, .08, .38), (-.50, .01, .02, .37))]) for s in (1, -1)]
    pipe = [tube([(s * .30, -1.42, C - .33), (s * .44, -1.28, C - .40), (s * .46, -.98, C - .42)], [.030, .034, .032], 10) for s in (1, -1)]
    stick = join([cyl((0, -.14, C - .24), (0, -.11, C + .05), .012, seg=8), cyl((0, -.112, C + .04), (0, -.10, C + .155), .021, .018, 12, .004), ball((0, -.099, C + .158), .012, sub=1)], "Black_Stick"); pivot(stick, (0, -.14, C - .24))
    dash = [box((0, -.272, C + .30), (.60, .025, .22), (-8, 0, 0), .01)]; dials = [cyl((x, -.258, z), (x, -.250, z + .001), r, seg=18) for x, z, r in ((-.19, C + .30, .055), (-.065, C + .32, .055), (.065, C + .32, .055), (.19, C + .30, .055), (0, C + .235, .030))]
    need = [box((x, -.2485, z + .012), (.006, .002, .040), (0, a, 0), 0) for x, z, a in ((-.19, C + .30, 40), (-.065, C + .32, -30), (.065, C + .32, 100), (.19, C + .30, 10))]
    parts = [join([hull, turtle, hump], "Paint_Hull"), join([fin], "Paint_Fin"), finw, cowl, join(eng + pipe, "Gunmetal_Engine"), prop, tips, spin, join(glass, "Glass_Screens"), join(seats + rims, "Leather_Seats"), join(st + legs, "Metal_Legs"), join(wire, "Metal_Wires"), join(spats, "Paint_Spats"), stick, join(dash, "Black_Dash"), join(dials, "White_Dials"), join(need, "Red_Needles")] + stripe + top + low + tail
    for n, c, r, w in (("FL", (.74, -.98, .28), .28, .11), ("FR", (-.74, -.98, .28), .28, .11), ("B", (0, 2.82, .58), .09, .05)): parts += _wheel(n, c, r, w, spokes=6, seg=20)
    done("Plane", parts, ao=.45, dist=.35)

def Bomber():
    """A flat black flying wing: no tail, a zigzag back edge, two humps that breathe in at the front. You sit under the glass in the middle."""
    reset(); Y0, SW, B = -2.70, .72, .70            # nose, how far the front edge sweeps back, how high the flat belly is
    back = ((0, 1.18), (.80, .60), (1.62, 1.19), (2.68, .43), (4.45, 1.70), (4.85, 1.12))
    def tail(x):
        for (a, p), (b, q) in zip(back, back[1:]):
            if x <= b: return p + (q - p) * (x - a) / (b - a)
        return back[-1][1]
    bump = lambda x, c, w: math.exp(-((x - c) / w) ** 4)
    def top(x, y, u):
        a = abs(x); th = .30 * max(0, 1 - a / 5.0) ** .8 + .07; f = (1 - (1 - min(1, u / .30)) ** 2) ** .5 if u < .30 else max(0, 1 - ((u - .30) / .70) ** 1.6)
        z = th * f
        k = max(0, 1 - ((y + .75) / 1.72) ** 2); z += bump(a, 0, .62) * .40 * k ** .9 * min(1, u * 9)
        k = max(0, 1 - ((y + .10) / .98) ** 2) if y > -.55 else max(0, min(1, (y + .98) / .30)); z += bump(a, 1.18, .40) * .24 * k ** .8
        return z
    xs = [0, .12, .24, .36, .46, .56, .68, .80, .92, 1.04, 1.18, 1.32, 1.44, 1.53, 1.62, 1.80, 2.05, 2.35, 2.68, 3.0, 3.4, 3.8, 4.15, 4.45, 4.62, 4.76, 4.85]; xs = [-x for x in xs[:0:-1]] + xs
    us = [0, .006, .02, .045, .08, .13, .19, .25, .31, .37, .43, .50, .57, .64, .72, .80, .88, .95, 1]; low = [.95, .85, .7, .5, .3, .15, .06, .02]
    rings = []
    for x in xs:
        a = abs(x); y0 = Y0 + SW * a; c = tail(a) - y0; th = .30 * max(0, 1 - a / 5.0) ** .8 + .07; rise = .035 * a
        rings.append([(x, y0 + c * u, B + rise + top(x, y0 + c * u, u)) for u in us] + [(x, y0 + c * u, B + rise - .22 * th * math.sin(math.pi * min(1, u * 1.0)) ** .6) for u in low])
    hull = loft(rings, None, (True, True)); _cut(hull, box((0, -.72, B + .62), (.60, .62, .98), bevel=.10, seg=3))
    rim = tube([(.32 * math.copysign(abs(math.cos(a)) ** .6, math.cos(a)), -.72 + .33 * math.copysign(abs(math.sin(a)) ** .6, math.sin(a)), B + .700 + .03 * math.sin(a)) for a in [k * 2 * math.pi / 20 for k in range(21)]], [.028] * 21, 6)
    # The windscreen: four flat panes round the front with dark frames, open above your head.
    pts = [(-.40, -.62), (-.31, -1.06), (0, -1.24), (.31, -1.06), (.40, -.62)]; up = [(x * .90, y * .84 - .06) for x, y in pts]; z0, z1 = B + .60, B + .86; bm = bmesh.new()
    for (a, b), (c, d) in zip(zip(pts, pts[1:]), zip(up, up[1:])): 
        for f in ((0, 1), (1, 0)): q = [(*a, z0), (*b, z0), (*d, z1), (*c, z1)]; bm.faces.new([bm.verts.new(v) for v in (q if f[0] else q[::-1])])
    me = bpy.data.meshes.new("g"); bm.to_mesh(me); bm.free(); glass = bpy.data.objects.new("g", me); bpy.context.collection.objects.link(glass)
    frame = [tube([(*a, z0), (*b, z1)], [.016, .014], 6) for a, b in zip(pts, up)] + [tube([(*b, z1) for b in up], [.015] * 5, 6)]
    seat = [box((0, -.58, B + .10), (.46, .40, .08), bevel=.03), box((0, -.42, B + .36), (.44, .08, .52), (-8, 0, 0), .035)]
    scoop = [];
    for s in (1, -1):
        c = [(s * (1.18 + dx), -.985 + abs(math.sin(dx * 9)) * .05, B + .345 + dz) for dx, dz in ((-.36, -.02), (-.24, .15), (0, .20), (.24, .15), (.36, -.03), (.24, -.09), (0, -.10), (-.24, -.09))]
        scoop.append(loft([[(x, y + .012, z) for x, y, z in c], [(x, y + .10, z) for x, y, z in c]], None))
        scoop.append(box((s * 1.18, .50, B + .245), (.50, .34, .05), (14, 0, 0), .02))
    stick = join([cyl((0, -.86, B + .10), (0, -.83, B + .38), .012, seg=8), cyl((0, -.832, B + .37), (0, -.82, B + .485), .021, .018, 12, .004), ball((0, -.819, B + .488), .012, sub=1)], "Black_Stick"); pivot(stick, (0, -.86, B + .10))
    dash = box((0, -1.02, B + .60), (.58, .05, .20), (-14, 0, 0), .01); scr = [box((x, -.990, B + .605), (.15, .006, .12), (-14, 0, 0), .004) for x in (-.18, 0, .18)]
    legs = [cyl((s * 1.18, -.05, B + .02), (s * 1.18, -.05, .22), .035, seg=10) for s in (1, -1)] + [cyl((0, -1.80, B + .04), (0, -1.80, .20), .030, seg=10)] + [cyl((s * 1.18 - .09, -.05, .22), (s * 1.18 + .09, -.05, .22), .02, seg=8) for s in (1, -1)]
    flaps = [box((s * 1.40, -.05, B - .16), (.015, .50, .30), (0, s * -8, 0), .004) for s in (1, -1)] + [box((s * .16, -1.80, B - .13), (.012, .34, .24), (0, s * -8, 0), .004) for s in (1, -1)]
    bay = [box((s * .24, .02, B - .105), (.40, 1.10, .02), bevel=.004) for s in (1, -1)]; lamp = [ball((s * 4.72, .78, B + .20), (.03, .05, .02), sub=1) for s in (1, -1)]
    parts = [join([hull], "Stealth_Hull"), join([rim], "Leather_Rim"), join([glass], "Glass_Screen"), join(frame + flaps, "Black_Frame"), join(seat, "Leather_Seat"), join(scoop, "Black_Scoops"), stick, join([dash], "Black_Dash"), join(scr, "NeonGreen_Dials"), join(legs, "Metal_Legs"), join(bay, "Gunmetal_Bay"), join(lamp, "NeonRed_Lamps")]
    for n, c, r, w in (("FL", (1.18, -.05, .22), .22, .13), ("FR", (-1.18, -.05, .22), .22, .13), ("B", (0, -1.80, .17), .17, .09)): parts += _wheel(n, c, r, w, spokes=6, seg=20)
    done("Bomber", parts, ao=.45, dist=.35)

def AirBomb():
    """A fat bomb with four fins, nose towards -Y. Round its own middle."""
    reset(); body = loft([oval(y, r, r, 0, 18, 2) for y, r in ((-.46, .01), (-.43, .06), (-.36, .105), (-.29, .125), (-.24, .135), (-.05, .14), (.12, .125), (.28, .085), (.40, .05), (.46, .045))])
    ring = part(body, "Yellow_Ring", lambda c, n: -.28 < c.y < -.25)
    fins = [box((math.cos(a) * .085, .38, math.sin(a) * .085), (.14, .17, .010), (0, -math.degrees(a), 0), .002) for a in [math.pi / 4 + k * math.pi / 2 for k in range(4)]]
    band = [loft([oval(y, r, r, 0, 16, 2) for y, r in ((.34, .150), (.46, .150), (.46, .142), (.34, .142), (.34, .150))], None, (False, False))]
    done("AirBomb", [join([body], "Olive_Body"), ring, join(fins + band, "Gunmetal_Fins")], ao=.4, dist=.15)

def Parachute():
    """Hangs from its middle: the origin is where your hands and shoulders are."""
    reset(); n = 24; bm = [bmesh.new(), bmesh.new()]; lines = []
    def p(a, t):
        lobe = 1 + .035 * abs(math.cos(a * n / 4)); return V((1.75 * math.sin(t * 1.35) / math.sin(1.35) * math.cos(a) * lobe, 1.75 * math.sin(t * 1.35) / math.sin(1.35) * math.sin(a) * lobe, 2.35 + 1.0 * math.cos(t * 1.35) - (.06 * t * (1 - abs(math.cos(a * n / 4))))))
    for k in range(n):
        for j in range(6):
            a, b = k * 2 * math.pi / n, (k + 1) * 2 * math.pi / n; t0, t1 = .06 + j * .94 / 6, .06 + (j + 1) * .94 / 6; m = bm[(k // 3) % 2]
            q = [m.verts.new(x) for x in (p(a, t0), p(b, t0), p(b, t1), p(a, t1))]; m.faces.new(q); m.faces.new([m.verts.new(v.co - V((0, 0, .012))) for v in q][::-1])
    out = []
    for m, name in zip(bm, ("Paint_CanopyA", "White_CanopyB")):
        bmesh.ops.remove_doubles(m, verts=m.verts, dist=.002); me = bpy.data.meshes.new("c"); m.to_mesh(me); m.free(); o = bpy.data.objects.new("c", me); bpy.context.collection.objects.link(o); out.append(join([o], name))
    for k in range(8):
        a = k * math.pi / 4; e = p(a, 1); s = 1 if e.x > 0 else -1; lines.append(cyl(e, (s * .17, 0, .22), .006, seg=5))
    done("Parachute", out + [join(lines, "White_Lines"), join([box((s * .17, 0, .12), (.03, .03, .22), bevel=.006) for s in (1, -1)], "Black_Straps")], ao=.4, dist=.8, sharp=False)

def Table():
    reset(); done("Table", [join([cyl((0, 0, .70), (0, 0, .76), .95, .97, 32, .012), lathe([(0, 0), (.4, 0), (.4, .05), (.14, .12), (.09, .3), (.12, .6), (.3, .7), (0, .7)], 20)], "Wood_Table"), join([cyl((0, 0, .758), (0, 0, .766), .86, seg=32)], "Green_Felt")], {"Wood_Table": speck(.25, 8)}, dist=.3)

def Mast():
    reset(); done("Mast", [join([tube([(0, 0, 0), (0, 0, 6), (0, 0, 13)], [.32, .27, .18], 14), tube([(-4, 0, 9), (0, 0, 9.05), (4, 0, 9)], [.09, .14, .09], 10), tube([(-3, 0, 4.2), (0, 0, 4.25), (3, 0, 4.2)], [.09, .14, .09], 10)], "Wood_Mast")], {"Wood_Mast": speck(.3, 4)}, dist=.6)


# ------------------------------------------------------------------ the school (fronts look towards -Y, standing on z = 0)
def lite(o, ratio):
    """There are a hundred of these in the school: fewer triangles where nobody looks."""
    _only(o); m = o.modifiers.new("d", "DECIMATE"); m.ratio = ratio; bpy.ops.object.modifier_apply(modifier="d"); return o

def SchoolDesk():
    """A desk with its chair behind it (you sit at +Y and look at -Y)."""
    reset()
    legs = [tube([(s * .54, -.26, .02), (s * .54, -.26, .66), (s * .50, -.2, .70), (s * .50, .16, .70)], [.018] * 4, 8) for s in (1, -1)] + [tube([(s * .54, .22, .02), (s * .54, .22, .66), (s * .5, .16, .70)], [.018] * 3, 8) for s in (1, -1)]
    legs += [tube([(-.54, .22, .16), (.54, .22, .16)], [.014] * 2, 6), box((0, 0, .60), (.98, .44, .02), bevel=.004), box((0, -.215, .635), (.98, .012, .08), bevel=.003)]
    ch = [tube([(s * .2, .56, .02), (s * .2, .58, .42), (s * .2, .92, .43), (s * .19, 1.0, .86)], [.013] * 4, 8) for s in (1, -1)] + [tube([(s * .2, .96, .02), (s * .2, .9, .42)], [.013] * 2, 8) for s in (1, -1)]
    seat = [box((0, .74, .455), (.42, .40, .025), (3, 0, 0), .012), box((0, .985, .77), (.42, .025, .24), (8, 0, 0), .012)]
    done("SchoolDesk", [join([box((0, 0, .735), (1.2, .62, .035), bevel=.012, seg=1)], "Desk_Top"), lite(join(legs + ch, "Metal_Legs"), .27), lite(join(seat, "Trim_Seat"), .4), join([box((.2, .02, .63), (.22, .3, .035), (0, 0, 9), 0)], "Red_Book")], {"Desk_Top": speck(.22, 9)}, ao=.55, dist=.25)

def _lockers(n, open_door=None):
    w = .4; W = n * w; body = [box((0, .235, 1.0), (W, .02, 1.96), bevel=0), box((0, 0, .06), (W, .47, .12), bevel=0), box((0, 0, 1.98), (W, .49, .05), bevel=.006, seg=1)]
    doors, dark, bits = [], [], []
    for k in range(n + 1): body.append(box((-W / 2 + k * w, .01, 1.0), (.022, .46, 1.88), bevel=0))
    for k in range(n):
        x = -W / 2 + (k + .5) * w; mine = k == open_door
        d = [box((x, -.232, 1.03), (w - .03, .02, 1.82), bevel=0), box((x, -.243, 1.03), (w - .11, .008, 1.70), bevel=.003, seg=1)]
        v = [box((x, -.249, z), (.2, .008, .016), bevel=0) for z in (1.72, 1.68, 1.64, 1.60, .42, .38, .34)]
        h = [box((x + .13, -.258, 1.08), (.028, .03, .15), bevel=.005, seg=1), cyl((x + .13, -.245, .93), (x + .13, -.262, .93), .018, seg=8), box((x, -.250, 1.48), (.09, .006, .045), bevel=0)]
        if mine:
            hinge = V((x - w / 2 + .02, -.232, 0))
            for o in d + v + h: o.data.transform(Matrix.Translation(hinge) @ Matrix.Rotation(math.radians(-104), 4, "Z") @ Matrix.Translation(-hinge))
        doors += d; dark += v; bits += h
        dark.append(box((x, .215, 1.0), (w - .03, .01, 1.84), bevel=0))
        body.append(box((x, .0, 1.62), (w - .02, .44, .016), bevel=0))
    return [join(body, "Locker_Case"), join(doors, "Locker_Doors"), join(dark, "Black_Vents"), join(bits, "Metal_Handles")]

def Lockers():
    reset(); done("Lockers", _lockers(4), {"Locker_Doors": speck(.12, 6), "Locker_Case": speck(.12, 6)}, ao=.55, dist=.2, sharp=False)

def LockersOpen():
    reset()
    parts = _lockers(4, 1) + [join([box((-.24, 0, .16), (.2, .3, .08), (0, 0, 12), .01), box((-.2, .02, .24), (.24, .3, .05), (0, 0, -8), .008)], "Leather_Bag"), join([box((-.2, .05, 1.70), (.05, .22, .15), bevel=.003), box((-.26, .05, 1.71), (.04, .22, .17), bevel=.003)], "Red_Books")]
    done("LockersOpen", parts, {"Locker_Doors": speck(.12, 6), "Locker_Case": speck(.12, 6)}, ao=.6, dist=.2, sharp=False)

def Toilet():
    reset()
    bowl = fuse([ball((0, -.12, .31), (.19, .25, .12)), ball((0, -.02, .16), (.12, .17, .17)), ball((0, .0, .05), (.14, .2, .06))], "b", .012, 3, 1600)
    _cut(bowl, ball((0, -.13, .42), (.135, .185, .13), sub=4)); _cut(bowl, box((0, 0, -.1), (1, 1, .2), bevel=0))
    tank = [box((0, .24, .60), (.42, .19, .36), bevel=.03), box((0, .24, .795), (.45, .215, .035), bevel=.012), ]
    seat = ring((0, -.13, .418), .158, .022, a=28, b=8); seat.scale = (1, 1.3, .55); _only(seat); bpy.ops.object.transform_apply(scale=True)
    seat.data.transform(Matrix.Translation(V((0, .035, .19))))
    done("Toilet", [lite(join([bowl] + tank, "PaintWhite_Toilet"), .6), join([seat, box((0, .10, .62), (.34, .03, .40), (-9, 0, 0), .014)], "White_Seat"), join([cyl((0, -.13, .30), (0, -.13, .305), .11, seg=20)], "Glass_Water"), join([cyl((.14, .13, .68), (.14, .155, .68), .02, seg=10), box((.105, .125, .675), (.09, .012, .014), bevel=.003)], "Metal_Flush")], ao=.6, dist=.15, sharp=False)

def Sink():
    """Hangs on a wall at +Y; basin at monkey-friendly height."""
    reset(); b = box((0, 0, .66), (.54, .44, .18), bevel=.05); _cut(b, ball((0, -.03, .77), (.21, .16, .15), sub=4))
    done("Sink", [join([b, cyl((0, .1, .0), (0, .1, .6), .055, .075, 14)], "PaintWhite_Sink"), join([tube([(0, .17, .75), (0, .17, .92), (0, .11, .955), (0, .03, .93), (0, .03, .90)], [.014] * 5, 10)] + both(ball((.09, .17, .775), (.026, .026, .022), sub=2)), "Metal_Tap"), join([cyl((0, -.03, .628), (0, -.03, .634), .024, seg=12)], "Black_Drain")], ao=.6, dist=.15, sharp=False)

def Bookcase():
    reset(); rng = random.Random(5)
    case = [box((s * 1.0, 0, 1.05), (.05, .38, 2.1), bevel=.006) for s in (1, -1)] + [box((0, .175, 1.05), (2.0, .02, 2.1), bevel=0), box((0, 0, 2.09), (2.12, .42, .05), bevel=.01), box((0, 0, .06), (2.0, .38, .12), bevel=.004)] + [box((0, 0, .12 + k * .49), (1.96, .36, .035), bevel=.003) for k in range(1, 4)]
    books = {m: [] for m in ("Red", "Blue", "Green", "Leather", "Belly")}
    for sh in range(4):
        x = -.93; z0 = .14 + sh * .49
        while x < .9:
            if rng.random() < .10: x += rng.uniform(.06, .3); continue
            w, h = rng.uniform(.03, .07), rng.uniform(.26, .40); d = rng.uniform(.2, .26)
            books[rng.choice(list(books))].append(box((x + w / 2, -.17 + d / 2 + rng.uniform(0, .05), z0 + h / 2), (w - .004, d, h), (0, rng.uniform(-2, 2) if rng.random() < .8 else 9, 0), 0)); x += w + .002
    done("Bookcase", [join(case, "Door_Case")] + [join(v, m + "_Books") for m, v in books.items()], {"Door_Case": speck(.25, 7), "Leather_Books": speck(.3, 30)}, ao=.6, dist=.18, sharp=False)

def LunchTable():
    reset(); L = 2.6
    legs = [tube([(x, -.36, .02), (x, -.33, .3), (x, -.3, .55), (x, -.2, .66), (x, .2, .66), (x, .3, .55), (x, .33, .3), (x, .36, .02)], [.016] * 8, 8) for x in (-.9, .9)] + [tube([(x, s * .3, .30), (x, s * .72, .30), (x, s * .72, .42)], [.02] * 3, 8) for x in (-.9, .9) for s in (1, -1)] + [tube([(-.9, 0, .4), (.9, 0, .4)], [.018] * 2, 8)]
    done("LunchTable", [join([box((0, 0, .715), (L, .76, .045), bevel=.018)], "PaintWhite_Top"), join([box((0, s * .72, .435), (L, .3, .04), bevel=.016) for s in (1, -1)], "Trim_Bench"), lite(join(legs, "Metal_Legs"), .35)], {"PaintWhite_Top": speck(.12, 7)}, ao=.5, dist=.3)

def StoryCage():
    """Somebody's in there. 1.2 m square, 1.75 high; the door (front, -Y) hangs on the left and swings out."""
    reset(); H = 1.62; g = [-.55 + k * .1375 for k in range(9)]
    fr = [box((0, 0, .05), (1.24, 1.24, .10), bevel=.012), box((0, 0, H + .05), (1.24, 1.24, .08), bevel=.012)] + [box((x * .58, y * .58, H / 2 + .05), (.07, .07, H), bevel=.008) for x in (1, -1) for y in (1, -1)]
    fr += [box((0, .58, z), (1.12, .035, .05), bevel=.005) for z in (.62, 1.16)] + [box((s * .58, 0, z), (.035, 1.12, .05), bevel=.005) for s in (1, -1) for z in (.62, 1.16)]
    bars = [cyl((x, .58, .1), (x, .58, H + .02), .014, seg=8) for x in g] + [cyl((s * .58, y, .1), (s * .58, y, H + .02), .014, seg=8) for s in (1, -1) for y in g]
    bolts = [ball((x * .60, y * .615, z), .013, sub=1) for x in (1, -1) for y in (1, -1) for z in (.16, .24, H - .06, H - .14)]
    top = [tube([(-.12, 0, H + .08), (-.1, 0, H + .2), (.1, 0, H + .2), (.12, 0, H + .08)], [.016] * 4, 8), ring((0, 0, H + .27), .07, .012, (90, 0, 0), 18, 6)]
    straw = []; rng = random.Random(4)
    for k in range(70):
        a = rng.uniform(0, 6.28); x, y = rng.uniform(-.48, .48), rng.uniform(-.48, .48); straw.append(box((x, y, .108 + rng.uniform(0, .02)), (rng.uniform(.14, .3), .007, .005), (rng.uniform(-7, 7), rng.uniform(-6, 6), math.degrees(a)), 0))
    bowl = [lathe([(.05, .0), (.075, .005), (.10, .05), (.094, .05), (.07, .014), (0, .012)], 18)]; bowl[0].data.transform(Matrix.Translation(V((.36, -.30, .11))))
    dx = [-.50 + k * .125 for k in range(9)]
    door = [box((x, -.58, H / 2 + .06), (.05, .045, H - .10), bevel=.006) for x in (-.515, .515)] + [box((0, -.58, z), (1.03, .045, .06), bevel=.006) for z in (.14, .84, H - .02)] + [cyl((x, -.58, .14), (x, -.58, H - .02), .013, seg=8) for x in dx[1:-1]]
    door += [cyl((.548, -.60, z - .05), (.548, -.60, z + .05), .02, seg=10) for z in (.3, .84, 1.4)]
    lock = [box((-.44, -.632, .84), (.17, .05, .15), bevel=.012), box((-.44, -.625, .97), (.22, .03, .05), bevel=.006)]
    key = [cyl((-.44, -.655, .85), (-.44, -.664, .85), .024, seg=16)]
    sign = [box((.22, -.61, 1.16), (.34, .012, .22), bevel=.004)]; words = [box((.22 + a, -.618, 1.16 + z), (w, .004, .02), bevel=0) for a, z, w in ((0, .06, .26), (-.03, .01, .2), (-.01, -.04, .24))]
    parts = [join(fr + top, "Rust_Frame"), join(bars, "Gunmetal_Bars"), join(bolts, "Metal_Bolts"), join(straw, "Yellow_Straw"), join(bowl, "Metal_Bowl")]
    swing = [join(door, "Gunmetal_Door"), join(lock, "Red_Lock"), join(key, "Gold_Key"), join(sign, "White_Sign"), join(words, "Black_Words")]
    for o in swing: pivot(o, (.548, -.60, .8))
    done("StoryCage", parts + swing, {"Rust_Frame": speck(.5, 5)}, ao=.55, dist=.2, sharp=False)

def StoryMachine():
    """What it was all about: the Director's serum machine. 3.6 m wide, 2.7 tall, front at -Y. A lever on the left (+X), a dose on the right."""
    reset()
    base = [box((0, .25, .12), (3.5, 1.2, .24), bevel=.03), box((0, .15, .30), (2.9, .9, .14), bevel=.03)]
    col = [lathe([(0, .30), (.62, .30), (.62, .46), (.52, .52), (.52, .58), (0, .58)], 36), lathe([(0, 2.05), (.52, 2.05), (.52, 2.12), (.62, 2.18), (.62, 2.34), (.40, 2.48), (.22, 2.56), (0, 2.56)], 36)]
    for o in col: o.data.transform(Matrix.Translation(V((0, .25, 0))))
    ribs = [box((.50 * math.cos(a), .25 + .50 * math.sin(a), 1.31), (.05, .05, 1.5), (0, 0, math.degrees(a)), .008) for a in [math.pi / 6 + k * math.pi / 3 for k in range(6)]]
    glass = lathe([(.44, .56), (.44, 2.07), (.425, 2.07), (.425, .56)], 36); goo = lathe([(0, .57), (.40, .57), (.40, 1.80), (.39, 1.83), (0, 1.84)], 32)
    for o in (glass, goo): o.data.transform(Matrix.Translation(V((0, .25, 0))))
    rng = random.Random(9); bub = [ball((.33 * math.sin(k * 2.4), .25 - .22 * abs(math.cos(k * 1.7)), .66 + k * .055), rng.uniform(.014, .042), sub=2) for k in range(20)]
    tanks = []; bands = []
    for s in (1, -1):
        t = lathe([(0, .36), (.26, .36), (.32, .44), (.32, 1.46), (.26, 1.60), (.10, 1.68), (0, 1.69)], 28); t.data.transform(Matrix.Translation(V((s * 1.18, .42, 0)))); tanks.append(t); bands += [ring((s * 1.18, .42, z), .323, .016, a=32, b=6) for z in (.62, 1.3)]
    pipes = []
    for s in (1, -1):
        pipes += [tube([(s * 1.18, .42, 1.66), (s * 1.18, .42, 2.0), (s * 1.05, .40, 2.16), (s * .6, .32, 2.24)], [.055] * 4, 12), tube([(s * .86, .42, .62), (s * .7, .36, .62), (s * .55, .32, .54)], [.045] * 3, 12), tube([(s * 1.42, .5, 1.2), (s * 1.62, .5, 1.2), (s * 1.66, .5, 1.05), (s * 1.66, .5, .2)], [.035] * 4, 10)]
    pipes += [tube([(.25, .35, 2.5), (.25, .4, 2.7), (.6, .6, 2.74), (.9, .7, 2.6), (.95, .72, .3)], [.05] * 5, 12)]
    # Desks either side, leaning towards you.
    desk = []
    for s in (1, -1):
        d = _slab([(-.62, .24), (-.62, .86), (-.18, 1.04), (.05, 1.04), (.05, .24)], .40, s * 1.18); _bev(d, .02, 2); desk.append(d)
    tr = math.degrees(math.atan2(.18, .44))
    def on(x, t, up=.0): return (x, -.62 + .44 * t, .86 + .18 * t + up)
    face = [box(on(s * 1.18, .5, .012), (.68, .40, .014), (tr, 0, 0), .004) for s in (1, -1)]
    lights = {"NeonRed": [], "NeonGreen": [], "NeonOrange": []}
    for k in range(12):
        s = 1 if k < 6 else -1; lights[("NeonRed", "NeonGreen", "NeonOrange")[(k * 5) % 3]].append(cyl(on(s * (1.42 - .0), .1 + .15 * (k % 6), .015), on(s * 1.42, .1 + .15 * (k % 6), .034), .017, seg=10))
    quad = [box(on(1.18, .5, .03), (.10, .30, .05), (tr, 0, 0), .012)]
    lever = [cyl(on(1.18, .5, .03), on(1.18, .15, .36), .019, seg=10)]; knob = [ball(on(1.18, .13, .385), .052, sub=3)]
    stand = [ring(on(-1.18, .5, .10), .055, .010, a=22, b=6), ring(on(-1.18, .5, .03), .075, .014, a=22, b=6)] + [cyl(on(-1.18 + .065 * math.cos(a), .5 + .14 * math.sin(a), .02), on(-1.18 + .065 * math.cos(a), .5 + .14 * math.sin(a), .10), .006, seg=6) for a in (0, 2.09, 4.19)]
    c = on(-1.18, .5, 0); vial = lathe([(.038, .03), (.042, .035), (.042, .24), (.030, .26), (.030, .275), (.038, .28)], 20); dose = lathe([(0, .036), (.036, .036), (.036, .20), (0, .20)], 18); cap = lathe([(0, .27), (.034, .27), (.034, .31), (0, .31)], 16)
    for o in (vial, dose, cap): o.data.transform(Matrix.Translation(V(c)))
    screen = [box((0, -.36, 1.02), (.78, .08, .5), (12, 0, 0), .02)]; pane = [box((0, -.405, 1.012), (.68, .006, .40), (12, 0, 0), 0)]
    neck = [box((0, -.22, .68), (.16, .10, .5), bevel=.015), box((0, -.22, .42), (.4, .24, .05), bevel=.012)]
    haz = [box((k * .25 - 1.625, -.355, .12), (.10, .008, .20), (0, 28, 0), 0) for k in range(14)]
    done("StoryMachine", [join(base + desk, "Gunmetal_Base"), join(col + ribs, "Metal_Column"), join([glass], "Glass_Tube"), join([goo], "NeonGreen_Goo"), join(bub, "White_Bubbles"), join(tanks, "Copper_Tanks"), join(bands + stand + quad, "Metal_Bands"), join(pipes, "Rust_Pipes"), join(face + screen + neck, "Black_Panels"), join(pane, "NeonGreen_Screen"),
         pivot(join(lever, "Metal_Lever"), on(1.18, .5, .03)), pivot(join(knob, "Red_Lever"), on(1.18, .5, .03)), join([vial], "Glass_Dose"), join([dose], "NeonGreen_Dose"), join([cap], "Red_DoseCap"), join(haz, "Yellow_Stripes")] + [join(v, m + "_Lamps") for m, v in lights.items()],
         {"Gunmetal_Base": speck(.3, 5), "Rust_Pipes": speck(.35, 5), "Copper_Tanks": speck(.3, 4)}, ao=.6, dist=.35, sharp=False)

def PowerCell():
    reset(); caps = [cyl((0, 0, z - .035), (0, 0, z + .035), .085, seg=28, bevel=.010) for z in (-.15, .15)] + [cyl((0, 0, s * .185), (0, 0, s * .215), .045, seg=20, bevel=.006) for s in (1, -1)]
    rods = [cyl((.072 * math.cos(a), .072 * math.sin(a), -.13), (.072 * math.cos(a), .072 * math.sin(a), .13), .009, seg=8) for a in [k * math.pi / 2 + .4 for k in range(4)]]
    done("PowerCell", [join(caps + rods, "Gunmetal_Caps"), join([cyl((0, 0, -.12), (0, 0, .12), .055, seg=24)], "NeonBlue_Core"), join([ring((0, 0, z), .087, .006, a=28, b=6) for z in (-.15, .15)] + [tube([(.09, 0, .15), (.15, 0, .12), (.15, 0, -.12), (.09, 0, -.15)], [.012] * 4, 8)], "Yellow_Rings")], ao=.4, dist=.08)

def Boiler():
    """2 m wide, 3 m tall, front at -Y, with a fire in it."""
    reset()
    drum = lathe([(0, .35), (.86, .35), (.93, .42), (.93, 2.2), (.86, 2.42), (.5, 2.58), (.22, 2.62), (0, 2.62)], 32)
    bands = [ring((0, 0, z), .935, .028, a=40, b=6) for z in (.55, 1.3, 2.05)]
    rivets = [ball((.955 * math.cos(a), .955 * math.sin(a), z), .017, sub=1) for z in (.55, 1.3, 2.05) for a in [k * math.pi / 14 for k in range(28)]]
    feet = [box((s * .6, t * .55, .18), (.16, .16, .38), bevel=.02) for s in (1, -1) for t in (1, -1)]
    pipes = [tube([(0, 0, 2.5), (0, 0, 3.6)], [.2, .2], 16), tube([(.5, .2, 2.4), (.62, .3, 2.9), (1.3, .35, 2.95), (1.4, .35, 2.6), (1.4, .35, 0)], [.075] * 5, 12), tube([(-.9, .2, 1.7), (-1.25, .2, 1.72), (-1.35, .2, 1.95), (-1.35, .2, 3.6)], [.06] * 4, 12), tube([(-.88, .3, .7), (-1.3, .3, .7), (-1.36, .3, .5), (-1.36, .3, 0)], [.06] * 4, 12)]
    door = [cyl((0, -.90, .95), (0, -.985, .95), .34, seg=28, bevel=.012), ring((0, -.985, .95), .30, .026, (90, 0, 0), 28, 8), box((.36, -.97, .95), (.12, .06, .12), bevel=.012), box((-.30, -1.02, .95), (.05, .07, .2), bevel=.012)] + [box((x, -1.0, .95), (.032, .05, .40), bevel=.004) for x in (-.12, -.04, .04, .12)]
    glow = [cyl((0, -.985, .95), (0, -.992, .95), .22, seg=24)]
    g = [cyl((x, -.88, z), (x, -.985, z), .12, seg=20, bevel=.006) for x, z in ((-.32, 1.68), (.32, 1.68))]
    face = [cyl((x, -.985, z), (x, -.99, z), .098, seg=20) for x, z in ((-.32, 1.68), (.32, 1.68))]
    hand = [box((x + .02, -.993, z + .02), (.012, .004, .13), (0, t, 0), 0) for x, z, t in ((-.32, 1.68, 48), (.32, 1.68, -35))]
    wheel = [ring((1.4, .22, 1.3), .15, .018, (90, 0, 0), 20, 6), box((1.4, .22, 1.3), (.3, .02, .024), bevel=.003), box((1.4, .22, 1.3), (.024, .02, .3), bevel=.003), cyl((1.4, .22, 1.3), (1.4, .35, 1.3), .022, seg=8)]
    done("Boiler", [join([drum] + feet, "Rust_Drum"), join(bands + rivets + door + g, "Gunmetal_Iron"), join(pipes, "Copper_Pipes"), join(glow, "NeonOrange_Fire"), join(face, "White_Dial"), join(hand, "Black_Hands"), join(wheel, "Red_Wheel")], {"Rust_Drum": speck(.45, 3), "Copper_Pipes": speck(.35, 5)}, ao=.6, dist=.4, sharp=False)

def Skeleton():
    """The one from biology, on its stand. 1.75 m."""
    reset(); B = []
    skull = fuse([ball((0, 0, 1.60), (.075, .095, .085)), ball((0, -.045, 1.545), (.05, .055, .05)), ball((0, -.05, 1.50), (.042, .045, .022))], "s", .008, 3, 1200)
    for s in (1, -1): _cut(skull, ball((s * .032, -.095, 1.588), (.021, .035, .021), sub=3))
    _cut(skull, ball((0, -.105, 1.55), (.011, .025, .016), sub=2)); _cut(skull, box((0, -.1, 1.517), (.06, .03, .005), bevel=0))
    B += [ball((0, .02 + .012 * math.sin(k * .6), .96 + k * .033), (.022, .02, .014), sub=1) for k in range(16)]
    for k in range(8):
        z = 1.36 - k * .034; w = .085 + .05 * math.sin((k + 1.5) / 9 * math.pi)
        for s in (1, -1): B.append(tube([(0, .03, z), (s * w * .8, .035, z - .008), (s * w, -.03, z - .03), (s * w * .6, -.085, z - .045), (0.012 * s, -.095, z - .04)], [.008] * 5, 6))
    B += [box((0, -.095, 1.24), (.028, .01, .19), bevel=.004), tube([(-.16, 0, 1.40), (0, -.04, 1.395), (.16, 0, 1.40)], [.009] * 3, 6)]
    B += [fuse([ball((s * .07, .01, .93), (.062, .035, .065)) for s in (1, -1)] + [ball((0, .03, .9), (.04, .02, .05))], "p", .008, 2, 500)]
    for s in (1, -1):
        for a, b, r in (((.165, 0, 1.39), (.20, .02, 1.12), .012), ((.20, .02, 1.11), (.215, -.02, .87), .008), ((.215, .02, 1.11), (.235, -.01, .87), .007), ((.08, 0, .89), (.09, -.01, .50), .016), ((.09, -.01, .48), (.09, .02, .08), .012), ((.107, 0, .47), (.108, .03, .08), .007)):
            a = (a[0] * s, a[1], a[2]); b = (b[0] * s, b[1], b[2]); B += [tube([a, b], [r, r], 7), ball(a, r * 1.7, sub=1), ball(b, r * 1.6, sub=1)]
        B += [ball((s * .165, .03, 1.33), (.045, .008, .06), sub=2), ball((s * .09, -.05, .045), (.03, .09, .02), sub=2)]
        for f in range(4): B.append(tube([(s * (.21 + f * .012), -.02, .85), (s * (.205 + f * .014), -.03, .73 + abs(f - 1.5) * .012)], [.005, .004], 5))
    stand = [tube([(0, .10, .03), (0, .10, 1.72), (0, .03, 1.74), (0, 0, 1.69)], [.012] * 4, 8), cyl((0, .1, 0), (0, .1, .03), .24, seg=20, bevel=.006)]
    done("Skeleton", [lite(join([skull] + B, "Bone_Skeleton"), .45), join(stand, "Metal_Stand")], {"Bone_Skeleton": speck(.2, 14, (1, .96, .86))}, ao=.7, dist=.12, sharp=False)

def LabBench():
    reset(); t = box((0, 0, .80), (2.6, 1.0, .06), bevel=.008); _cut(t, box((.95, 0, .84), (.44, .36, .2), bevel=.02))
    tap = [tube([(.95, .25, .82), (.95, .25, 1.08), (.95, .19, 1.13), (.95, .08, 1.10), (.95, .08, 1.05)], [.013] * 5, 8)] + [tube([(x, 0, .82), (x, 0, .90)], [.016, .012], 8) for x in (-.5, -.35)]
    stand = [tube([(-.95, .1, .83), (-.95, .1, 1.3)], [.009] * 2, 8), box((-.95, 0, .84), (.2, .3, .014), bevel=.003), tube([(-.95, .1, 1.18), (-.95, -.06, 1.18)], [.007] * 2, 6), ring((-.95, -.1, 1.18), .05, .005)]
    flask = [lathe([(.055, 0), (.06, .01), (.018, .10), (.018, .15), (.022, .155)], 16), lathe([(.03, 0), (.032, .11), (.035, .115)], 14)]
    flask[0].data.transform(Matrix.Translation(V((-.1, -.2, .83)))); flask[1].data.transform(Matrix.Translation(V((.15, .2, .83))))
    goo = [lathe([(.05, 0), (.053, .01), (.036, .055)], 14), lathe([(.026, 0), (.028, .06)], 12)]
    goo[0].data.transform(Matrix.Translation(V((-.1, -.2, .834)))); goo[1].data.transform(Matrix.Translation(V((.15, .2, .834))))
    done("LabBench", [join([box((0, 0, .39), (2.4, .84, .74), bevel=.01)] , "Desk_Body"), join([t], "Black_Top"), join([box((-.8 + k * .8, s * .43, .42), (.7, .02, .58), bevel=.008) for k in range(3) for s in (1, -1)], "Trim_Doors"), join(tap + stand + [box((-.55 + k * .8, s * .447, .6), (.12, .014, .018), bevel=.003) for k in range(3) for s in (1, -1)], "Metal_Bits"), join(flask, "Glass_Flasks"), join(goo, "NeonGreen_Goo")], {"Desk_Body": speck(.2, 7)}, ao=.55, dist=.25)

def Vending():
    reset(); rng = random.Random(3); c = box((0, 0, .97), (1.0, .76, 1.94), bevel=.03); _cut(c, box((-.13, -.36, 1.17), (.62, .3, 1.22), bevel=.01))
    cans = {m: [] for m in ("Red", "Blue", "Green", "Yellow")}
    for r in range(5):
        for k in range(5): cans[rng.choice(list(cans))].append(cyl((-.37 + k * .12, -.29, .64 + r * .24), (-.37 + k * .12, -.29, .76 + r * .24), .036, seg=10))
    done("Vending", [join([c], "Red_Case"), join([box((-.13, -.215, 1.17), (.62, .01, 1.2), bevel=0)], "Light_Back"), join([box((-.13, -.27, .62 + k * .24), (.62, .16, .014), bevel=0) for k in range(5)] + [box((.33, -.386, 1.25), (.2, .012, .5), bevel=.004), box((-.13, -.384, .34), (.6, .012, .16), bevel=.004)], "Gunmetal_Shelves"),
                     join([box((-.13, -.372, 1.17), (.64, .008, 1.24), bevel=0)], "Glass_Front"), join([box((.30 + (k % 3) * .035, -.396, 1.36 - (k // 3) * .05), (.024, .008, .034), bevel=0) for k in range(9)] + [box((.33, -.394, 1.45), (.14, .006, .04), bevel=0)], "NeonGreen_Keys")] + [join(v, m + "_Cans") for m, v in cans.items() if v], {"Red_Case": speck(.15, 6)}, ao=.5, dist=.3)

def Hoop():
    """Backboard and rim; the middle of the rim is at the origin, the board is behind it (+Y)."""
    reset(); board = box((0, .42, .32), (1.8, .04, 1.05), bevel=.01)
    lines = [box((x, .397, .32 + z), (w, .006, h), bevel=0) for x, z, w, h in ((0, .50, 1.76, .05), (0, -.50, 1.76, .05), (.86, 0, .05, 1.0), (-.86, 0, .05, 1.0), (0, .13, .6, .04), (0, -.26, .6, .04), (.29, -.07, .04, .42), (-.29, -.07, .04, .42))]
    net = [tube([(.215 * math.cos(a), .215 * math.sin(a), 0), (.16 * math.cos(a + s * .5), .16 * math.sin(a + s * .5), -.2), (.12 * math.cos(a + s * .9), .12 * math.sin(a + s * .9), -.42)], [.006] * 3, 4) for a in [k * math.pi / 5 for k in range(10)] for s in (1, -1)]
    done("Hoop", [join([board], "PaintWhite_Board"), join(lines + [ring((0, 0, 0), .225, .013, a=28, b=8), box((0, .32, 0), (.12, .2, .03), bevel=.004)], "Orange_Rim"), lite(join(net, "White_Net"), .5), join([tube([(s * .5, .44, .5), (s * .5, 1.2, .8)], [.03] * 2, 8) for s in (1, -1)] + [tube([(s * .5, .44, .1), (s * .5, 1.2, .8)], [.025] * 2, 8) for s in (1, -1)], "Metal_Arms")], ao=.3, sharp=False)

def Gurney():
    reset()
    fr = [tube([(s * .33, -.92, .58), (s * .33, .92, .58)], [.018] * 2, 8) for s in (1, -1)] + [tube([(-.33, y, .58), (.33, y, .58)], [.018] * 2, 8) for y in (-.92, .92)] + [tube([(s * .33, -.75, .58), (s * .30, .55, .14)], [.014] * 2, 6) for s in (1, -1)] + [tube([(s * .33, .75, .58), (s * .30, -.55, .14)], [.014] * 2, 6) for s in (1, -1)] + [tube([(-.33, .9, .6), (-.33, .95, .92), (.33, .95, .92), (.33, .9, .6)], [.015] * 4, 8)]
    wh = [cyl((s * .30 - .02, y, .07), (s * .30 + .02, y, .07), .07, seg=16) for s in (1, -1) for y in (-.6, .6)]
    bed = box((0, 0, .65), (.64, 1.8, .11), bevel=.04)
    done("Gurney", [join(fr, "Metal_Frame"), join(wh, "Rubber_Wheels"), join([bed, box((0, .68, .735), (.46, .32, .08), bevel=.035)], "White_Bed"), join([box((0, y, .68), (.67, .06, .085), bevel=.004) for y in (-.45, .1)], "Leather_Straps"), join([ball((.05, .3, .706), (.2, .28, .008), sub=2), ball((-.12, .02, .706), (.1, .12, .008), sub=2)], "Blood_Stain")], {"White_Bed": speck(.2, 6, (.9, .88, .8))}, ao=.6, dist=.25, sharp=False)

def Piano():
    reset()
    case = [box((0, .18, .62), (1.5, .34, 1.24), bevel=.012), box((0, -.12, .62), (1.5, .34, .10), bevel=.01), box((0, .18, 1.26), (1.56, .40, .04), bevel=.01)] + [box((s * .72, -.12, .33), (.07, .30, .66), bevel=.01) for s in (1, -1)] + [box((0, .0, .96), (.7, .02, .22), (-14, 0, 0), .004), box((0, -.62, .42), (.75, .32, .05), bevel=.015)] + [box((s * .33, -.62, .2), (.05, .26, .4), bevel=.006) for s in (1, -1)]
    white = [box((-.66 + k * .0367, -.16, .682), (.034, .2, .022), bevel=0) for k in range(37)]; black = [box((-.6417 + k * .0367, -.115, .698), (.018, .12, .022), bevel=0) for k in range(36) if k % 7 not in (2, 6)]
    done("Piano", [join(case, "Door_Piano"), join(white, "White_Keys"), join(black, "Black_Keys"), join([box((x, -.04, .05), (.05, .1, .015), bevel=.004) for x in (-.1, 0, .1)], "Gold_Pedals")], {"Door_Piano": speck(.2, 6, (.62, .5, .45))}, ao=.6, dist=.25)

# ------------------------------------------------------------------ the computer in the lab: an off-white box from around 2000, two sizes too big (Hub/Computer.cs)
def _loft(rows, r=.05, seg=5):
    """A rounded box whose cross-section changes along y. rows: (y, width, height, middle height)."""
    bm = bmesh.new(); loops = []
    for y, w, h, cz in rows:
        l = []
        for cx, cy, a0 in ((1, 1, 0), (-1, 1, 90), (-1, -1, 180), (1, -1, 270)):
            for k in range(seg + 1):
                a = math.radians(a0 + k * 90 / seg); q = min(r, w * .3, h * .3)
                l.append(bm.verts.new((cx * (w / 2 - q) + math.cos(a) * q, y, cz + cy * (h / 2 - q) + math.sin(a) * q)))
        loops.append(l)
    n = len(loops[0])
    for a, b in zip(loops, loops[1:]):
        for k in range(n): bm.faces.new((a[k], a[(k + 1) % n], b[(k + 1) % n], b[k]))
    bm.faces.new(loops[0][::-1]); bm.faces.new(loops[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new("l"); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new("l", me); bpy.context.collection.objects.link(o)
    return o

_AGED = lambda p, n: tuple(c * (1 + noise.fractal(p * 5, 1, 2, 3) * .05) for c in (1, .985, .95 + .04 * max(0, n[2])))

def OldMonitor():
    reset(); m = .60; w, h = .90, .68 # the hole for the tube; Computer.cs puts its picture in it
    case = _loft([(-.050, 1.03, .87, .565), (-.040, 1.06, .90, .565), (.14, 1.06, .90, .565), (.155, 1.02, .86, .565), (.22, .98, .82, .56), (.58, .72, .60, .55), (.80, .60, .50, .53), (.815, .56, .46, .53)], .05)
    _cut(case, _loft([(-.09, w + .10, h + .10, m), (-.050, w + .06, h + .06, m), (.012, w, h, m)], .05))
    vents = [box((-.24 + k * .06, .40, .855 - 0), (.026, .22, .06), (-15, 0, 0), .006) for k in range(9)]
    seams = [box((0, .148, .565), (1.045, .006, .885), bevel=0)]
    base = [lathe([(.30, 0), (.31, .012), (.30, .035), (.20, .055), (.17, .075), (.16, .13)], 36)]
    knobs = [box((.20 + k * .055, -.052, .155), (.036, .014, .018), bevel=.003) for k in range(4)] + [cyl((.455, -.048, .155), (.455, -.062, .155), .020, seg=24, bevel=.003)]
    done("OldMonitor", [join([case] + base, "Beige_Case"), join([box((0, .016, m), (w + .01, .02, h + .01), bevel=.004)], "Black_Tube"), join(knobs, "BeigeDark_Buttons"), join(vents + seams, "Black_Gaps"),
                        join([box((.405, -.052, .155), (.012, .008, .008), bevel=.002)], "NeonGreen_Led"), join([box((-.40, -.052, .155), (.13, .006, .034), bevel=.002)], "Metal_Badge")], {"Beige_Case": _AGED, "BeigeDark_Buttons": _AGED}, ao=.55, dist=.12)

def OldTower():
    reset(); H = 1.02
    case = [box((0, .06, H / 2 + .02), (.42, .84, H), bevel=.008)]
    front = _loft([(-.36, .425, H + .01, H / 2 + .02), (-.40, .425, H + .01, H / 2 + .02), (-.425, .39, H - .03, H / 2 + .02)], .03)
    bays = [box((0, -.428, .93 - k * .115), (.34, .014, .098), bevel=.004) for k in range(2)] + [box((0, -.428, .69), (.25, .014, .07), bevel=.004)]
    trays = [box((0, -.437, .945 - k * .115), (.31, .008, .040), bevel=.003) for k in range(2)]
    dark = [box((0, -.4352, .925 - k * .115), (.315, .004, .003), bevel=0) for k in range(2)] + [box((0, -.4352, .703), (.20, .004, .007), bevel=0)] + [box((-.10 + k * .025, -.426, .20), (.010, .012, .20), bevel=.003) for k in range(9)] + [box((0, -.4262, .58), (.38, .004, .004), bevel=0), box((.2115, .06, .54), (.003, .80, .004), bevel=0), box((-.2115, .06, .54), (.003, .80, .004), bevel=0)] + [box((.2115, .30 + k * .03, .80), (.004, .012, .16), bevel=0) for k in range(6)]
    knobs = [box((.13, -.440, .902 - k * .115), (.034, .010, .012), bevel=.002) for k in range(2)] + [box((.085, -.438, .675), (.026, .012, .012), bevel=.002)] + [cyl((0, -.420, .475), (0, -.440, .475), .038, seg=28, bevel=.004), cyl((.0, -.420, .385), (.0, -.436, .385), .013, seg=16, bevel=.002)]
    feet = [box((x, y, .012), (.06, .10, .024), bevel=.004) for x in (-.16, .16) for y in (-.28, .40)]
    done("OldTower", [join(case + [front], "Beige_Case"), join(bays + knobs, "BeigeDark_Bays"), join(trays, "Beige_Trays"), join(dark + feet, "Black_Gaps"), join([ring((0, -.428, .475), .044, .004, (90, 0, 0), 30, 8)], "Metal_Ring"),
                      join([box((-.055, -.430, .385), (.012, .008, .012), bevel=.002), box((-.115, -.434, .902), (.010, .006, .006), bevel=.001)], "NeonGreen_Power"), join([box((-.080, -.430, .385), (.012, .008, .012), bevel=.002)], "NeonOrange_Disk"),
                      join([box((.135, -.4275, .30), (.052, .003, .052), bevel=.001)], "Blue_Sticker"), join([box((.135, -.4295, .30), (.034, .002, .010), bevel=0), ball((.135, -.4295, .313), (.012, .002, .008), sub=2)], "Banana_Sticker")], {"Beige_Case": _AGED, "BeigeDark_Bays": _AGED, "Beige_Trays": _AGED}, ao=.5, dist=.10)

def OldSpeaker():
    reset()
    c = _loft([(-.09, .15, .33, .185), (-.10, .165, .35, .185), (.08, .165, .35, .185), (.09, .15, .33, .185)], .025)
    done("OldSpeaker", [join([c, cyl((0, 0, 0), (0, 0, .02), .075, .06, 24)], "Beige_Case"), join([cyl((0, -.096, .215), (0, -.104, .215), .060, seg=28), cyl((0, -.096, .31), (0, -.104, .31), .024, seg=20)], "Black_Cloth"),
                        join([ring((0, -.102, .215), .062, .005, (90, 0, 0), 30, 8), ring((0, -.102, .31), .026, .0035, (90, 0, 0), 22, 6)] + [cyl((0, -.098, .085), (0, -.116, .085), .017, seg=20, bevel=.002)], "BeigeDark_Rings"), join([ball((.045, -.102, .085), .004, sub=1)], "NeonGreen_Led")], {"Beige_Case": _AGED}, ao=.5, dist=.08)

def OldKeyboard():
    """The case only. Origin: the middle of the keys, at the height of their feet; the keys themselves are in Computer.cs (22.5 x 6.5 units of 5 cm)."""
    reset(); w, d = 22.5 * .05, 6.5 * .05
    c = box((0, .0, -.012), (w + .075, d + .085, .052), bevel=.012, seg=3); _cut(c, box((0, 0, .02), (w + .012, d + .012, .044), bevel=.004))
    done("OldKeyboard", [join([c], "Beige_Case"), join([box((0, 0, -.004), (w + .010, d + .010, .006), bevel=0)], "BeigeDark_Floor"), join([tube([(0, d / 2 + .04, -.01), (.0, d / 2 + .10, -.015), (.10, d / 2 + .2, -.03)], [.008] * 3, 8)], "BeigeDark_Cable")], {"Beige_Case": _AGED}, ao=.6, dist=.05)

def OldDesk():
    """3.5 wide, 1.5 deep, 0.56 high; the drawers are under the tower."""
    reset(); H = .56
    top = box((0, 0, H - .025), (3.5, 1.5, .05), bevel=.02, seg=3)
    rim = box((0, 0, H - .027), (3.512, 1.512, .030), bevel=.012, seg=2)
    sides = [box((s * 1.66, .02, (H - .05) / 2), (.045, 1.36, H - .05), bevel=.006) for s in (1, -1)] + [box((0, .60, .33), (3.28, .03, .36), bevel=.006), box((1.02, .02, (H - .05) / 2), (.04, 1.30, H - .05), bevel=.006)]
    fronts = [box((1.34, -.66, .40 - k * .235), (.57, .03, .215), bevel=.008) for k in range(2)] + [box((1.34, -.02, .27), (.58, 1.25, .46), bevel=.004)]
    pulls = [tube([(1.24, -.675, z), (1.24, -.705, z), (1.44, -.705, z), (1.44, -.675, z)], [.009] * 4, 8) for z in (.42, .185)]
    feet = [box((s * 1.66, y, .012), (.075, .16, .024), bevel=.006) for s in (1, -1) for y in (-.52, .56)] + [ring((-.62, .62, H + .001), .045, .010, (0, 0, 0), 24, 6)]
    done("OldDesk", [join([top] + fronts, "Desk_Top"), join([rim] + sides, "BeigeDark_Frame"), join(pulls, "Metal_Pulls"), join(feet, "Black_Feet")], {"Desk_Top": speck(.1, 4)}, ao=.6, dist=.3)

# ------------------------------------------------------------------ toys in the lab (World/Toys.cs), and a rat
def PlayTree():
    """A climbing tree that fits indoors: 5.5 m, branches all the way up, creepers to hang from."""
    reset(); C, SI = math.cos, math.sin
    trunk = [tube([(0, 0, -.2), (.05, 0, .7), (.18, .08, 1.7), (.02, .2, 2.8), (-.12, .08, 3.8), (0, 0, 4.7)], [.52, .36, .30, .26, .22, .15])]
    roots = [tube([(.12 * C(a), .12 * SI(a), .75), (.5 * C(a), .5 * SI(a), .22), (1.0 * C(a + .25), 1.0 * SI(a + .25), -.12)], [.17, .15, .08]) for a in [k * 2 * math.pi / 6 + .3 * math.sin(k * 2) for k in range(6)]]
    br = [((.12, .05, 1.25), .2, 1.9, .35, .15), ((.15, .1, 1.75), 2.5, 1.7, .5, .15), ((.05, .18, 2.45), 4.2, 2.2, .55, .16), ((.0, .2, 2.85), 1.2, 2.1, .6, .15), ((-.1, .1, 3.5), 5.6, 1.9, .55, .14), ((-.1, .08, 3.9), 3.2, 1.7, .6, .13), ((-.03, .03, 4.4), 1.9, 1.4, .5, .11)]
    limbs = []; tips = []
    for (x, y, z), a, l, up, r in br:
        e = (x + l * C(a), y + l * SI(a), z + up); mid = (x + l * .55 * C(a + .18), y + l * .55 * SI(a + .18), z + up * .35)
        limbs.append(tube([(x, y, z), mid, e, (e[0] + .35 * C(a - .4), e[1] + .35 * SI(a - .4), e[2] + .3)], [r * 1.15, r, r * .7, r * .35])); tips.append((e, l))
    tr = fuse(trunk + roots + limbs, "Bark_Giant", .055, 2, 2600, .035, 4)
    lv = [_leafball((e[0] + .15 * C(i), e[1], e[2] + .32), .52 + .08 * (i % 3), i + 5) for i, (e, l) in enumerate(tips) if i > 1] + [_leafball((0, 0, 5.05), .78, 3), _leafball((.6, .5, 4.85), .5, 9), _leafball((-.6, -.3, 4.9), .52, 11)]
    creep = [tube([(e[0], e[1], e[2]), (e[0] + .06, e[1] - .04, e[2] - .7), (e[0] - .05, e[1] + .03, e[2] - 1.35)], [.022, .018, .010], 6) for e, l in (tips[3], tips[4], tips[5], tips[2])]
    nubs = [_leafball((e[0] - .05, e[1] + .03, e[2] - 1.4), .09, 20) for e, l in (tips[3], tips[4], tips[5])]
    leaf = join(lv + nubs, "Jungle_Crown"); vines = join(creep, "Vine_Creepers")
    shade([tr, leaf, vines], {"Bark_Giant": speck(.45, 5), "Jungle_Crown": _leafpaint(2.4, 5.6)}, ao=.55, dist=.8); export("PlayTree", [tr, leaf, vines])

def TyreSwing():
    """Hangs from its origin: 1.75 m of rope and a tyre."""
    reset(); z = -2.05
    t = ring((0, 0, z), .30, .105, (90, 0, 0), 36, 12); tread = [box((.405 * math.cos(a), 0, z + .405 * math.sin(a)), (.022, .19, .030), (0, -math.degrees(a), 0), .003) for a in [k * 2 * math.pi / 26 for k in range(26)]]
    done("TyreSwing", [join([t] + tread, "Rubber_Tyre"), join([tube([(0, 0, 0), (.012, 0, -.8), (0, 0, z + .40)], [.020] * 3, 8), ring((0, 0, z + .30), .125, .021, (0, 90, 0), 18, 8), ball((0, 0, z + .44), .045, sub=2), ball((0, 0, -.02), .05, sub=2)], "Rope_Hang")], ao=.4, sharp=False)

def Bongos():
    reset(); dr = []; skins = []; rims = []; bolts = []
    for x, r in ((-.185, .150), (.165, .122)):
        dr.append(lathe([(.0, .36), (r * .80, .36), (r * .90, .44), (r * 1.0, .56), (r * 1.0, .612), (0, .612)], 28)); dr[-1].location.x = x
        skins.append(cyl((x, 0, .605), (x, 0, .622), r * .96, seg=28)); rims.append(ring((x, 0, .612), r, .010, a=30, b=8)); rims.append(ring((x, 0, .40), r * .87, .008, a=28, b=6))
        bolts += [cyl((x + r * 1.02 * math.cos(a), r * 1.02 * math.sin(a), .43), (x + r * 1.02 * math.cos(a), r * 1.02 * math.sin(a), .615), .006, seg=6) for a in [k * math.pi / 3 for k in range(6)]]
    legs = [tube([(0, 0, .40), (.24 * math.cos(a), .24 * math.sin(a), .0)], [.014, .014], 8) for a in (.5, 2.6, 4.7)] + [box((-.01, 0, .47), (.14, .05, .07), bevel=.01)]
    for o in dr: _apply_loc(o)
    done("Bongos", [join(dr, "Door_Shells"), join(skins, "Beige_Skins"), join(rims + bolts + legs, "Metal_Rims")], {"Door_Shells": speck(.25, 9)}, ao=.5, dist=.12)

def _apply_loc(o):
    _only(o); bpy.ops.object.transform_apply(location=True, rotation=False, scale=False)

BARS = 8
def Marimba():
    """Eight bars, low on the left. Bar k: x = (k - 3.5) * .115, top at .64."""
    reset(); bars = []; tubes = []
    for k in range(BARS):
        x = (k - 3.5) * .115; l = .46 - k * .026
        bars.append(box((x, 0, .626), (.096, l, .026), bevel=.007)); tubes.append(cyl((x, 0, .585), (x, 0, .585 - (.36 - k * .032)), .036, seg=14))
    fr = [tube([(-.52, s * .15, .605), (.50, s * .11, .605)], [.013] * 2, 8) for s in (1, -1)] + [tube([(sx * .50, s * .14, .605), (sx * .55, s * .22, .0)], [.016] * 2, 8) for s in (1, -1) for sx in (1, -1)] + [tube([(sx * .53, -.19, .22), (sx * .53, .19, .22)], [.012] * 2, 8) for sx in (1, -1)]
    done("Marimba", [join(bars, "Plank_Bars"), join(tubes, "Copper_Tubes"), join(fr, "HullDark_Frame")], {"Plank_Bars": lambda p, n: tuple(c * (1 + .3 * math.sin(p.x * 40)) for c in (1.05, .85, .72))}, ao=.45, dist=.12)

def PunchStand():
    """Post behind (+Y), arm over the top; the hook is at (0, 0, 2.05)."""
    reset(); base = [box((0, .30, .035), (.95, 1.05, .07), bevel=.03)]
    post = [tube([(0, .72, .05), (0, .72, 1.95), (0, .60, 2.12), (0, .42, 2.18), (0, -.03, 2.18)], [.045] * 5, 12), tube([(0, .72, 1.5), (0, .38, 2.16)], [.026] * 2, 8)]
    done("PunchStand", [join(base, "Black_Base"), join(post + [ring((0, 0, 2.10), .032, .009, (90, 0, 0), 16, 6)], "HullDark_Post"), join([box((0, -.13, .072), (.5, .1, .006), bevel=0)], "Yellow_Line")], ao=.5, dist=.2)

def PunchBag():
    """Hangs from its origin: chain, then a bag from -.35 to -1.45."""
    reset(); b = lathe([(.0, -1.47), (.13, -1.46), (.175, -1.41), (.185, -1.30), (.180, -.9), (.185, -.46), (.175, -.40), (.0, -.385)], 30)
    seams = [ring((0, 0, z), .186, .006, a=36, b=6) for z in (-1.30, -.46)] + [ring((0, 0, -.88), .1835, .010, a=36, b=6)]
    chain = [ring((0, 0, -.03 - k * .036), .016, .005, (90, 0, 90 * (k % 2)), 12, 6) for k in range(6)] + [tube([(0, 0, -.22), (.12 * math.cos(a), .12 * math.sin(a), -.40)], [.006] * 2, 6) for a in (.5, 2.1, 3.7, 5.2)]
    face = [ball((s * .055, -.176, -.72), (.024, .010, .034), sub=2) for s in (1, -1)] + [tube([(-.07, -.176, -.93), (-.03, -.184, -.90), (.03, -.184, -.90), (.07, -.176, -.93)], [.008] * 4, 6)] + [tube([(s * .10, -.158, -.635), (s * .025, -.186, -.67)], [.008] * 2, 6) for s in (1, -1)]
    done("PunchBag", [join([b], "RoyalRed_Bag"), join(seams, "Black_Seams"), join(chain, "Metal_Chain"), join(face, "White_Face")], {"RoyalRed_Bag": speck(.2, 8)}, ao=.4, dist=.12, sharp=False)

def Radio():
    reset(); c = box((0, 0, .17), (.64, .17, .30), bevel=.03, seg=4)
    cones = [cyl((s * .20, -.080, .15), (s * .20, -.094, .15), .098, seg=30) for s in (1, -1)]; rings = [ring((s * .20, -.090, .15), .102, .009, (90, 0, 0), 32, 8) for s in (1, -1)] + [ball((s * .20, -.092, .15), (.034, .016, .034), sub=2) for s in (1, -1)]
    handle = [tube([(-.24, 0, .30), (-.24, 0, .40), (-.20, 0, .425), (.20, 0, .425), (.24, 0, .40), (.24, 0, .30)], [.013] * 6, 10), tube([(.27, .05, .30), (.40, .05, .72)], [.004, .003], 6), ball((.40, .05, .72), .009, sub=1)]
    keys = [box((-.055 + k * .022, -.088, .235), (.018, .012, .022), bevel=.003) for k in range(6)]
    done("Radio", [join([c], "Yellow_Case"), join(cones + [box((0, -.086, .15), (.13, .008, .09), bevel=.004), box((-.13, -.086, .275), (.24, .006, .028), bevel=.003)], "Black_Cones"), join(rings + handle + keys, "Metal_Trim"), join([box((-.10, -.0895, .275), (.012, .003, .022), bevel=0)], "NeonPink_Needle")], ao=.45, dist=.1)

def Robo():
    """The lab's vacuum cleaner. Drives towards -Y."""
    reset(); b = lathe([(.0, .03), (.215, .03), (.235, .05), (.235, .10), (.215, .135), (.12, .15), (.0, .152)], 40)
    eyes = [ball((s * .062, -.165, .175), .046, sub=3) for s in (1, -1)]; pup = [ball((s * .058, -.206, .178), .019, sub=2) for s in (1, -1)]
    done("Robo", [join([b], "PaintWhite_Body"), join([lathe([(.236, .062), (.243, .066), (.243, .084), (.236, .088)], 40), cyl((0, .03, .150), (0, .03, .160), .085, seg=28)] + [cyl((s * .15, .0, .04), (s * .19, .0, .04), .042, seg=18) for s in (1, -1)] + [ball((0, -.17, .025), .024, sub=2)], "Black_Bumper"), join(eyes, "EyeWhite_Eyes"), join(pup, "Eye_Pupils"),
                  join([cyl((0, .10, .14), (0, .13, .30), .004, seg=6)], "Metal_Mast"), join([ball((0, .131, .31), .017, sub=2)], "NeonPink_Tip"), join([ring((0, .03, .161), .060, .004, a=26, b=6)], "NeonGreen_Ring")], ao=.4, dist=.1)

def Rat():
    """Runs towards -Y; 30 cm with its tail."""
    reset(); b = fuse([ball((0, .02, .045), (.040, .075, .040)), ball((0, -.045, .043), (.030, .045, .029)), ball((0, -.092, .036), (.016, .028, .016))] + [ball((s * .024, y, .016), (.012, .022, .016)) for s in (1, -1) for y in (-.05, .05)], "Rat_Body", .008, 4, 260)
    ears = [ball((s * .022, -.052, .074), (.014, .006, .016), sub=1) for s in (1, -1)]; tail = [tube([(0, .085, .035), (.01, .14, .018), (-.012, .20, .010), (.008, .26, .008)], [.008, .006, .004, .002], 4)]
    done("Rat", [b, join(ears + tail + [ball((0, -.121, .037), .006, sub=1)], "Nose_Bits"), join([ball((s * .015, -.088, .048), .0055, sub=1) for s in (1, -1)], "Eye_Eyes")], {"Rat_Body": speck(.25, 40)}, ao=.4, dist=.05, sharp=False)

def Bird():
    """Flies towards -Y; 30 cm long. World/Critters.cs flaps the wings (hinge at x = .035) and gives it its colours."""
    reset(); b = fuse([ball((0, .0, 0), (.048, .092, .046)), ball((0, -.072, .040), (.031, .034, .032)), ball((0, -.045, .022), (.033, .040, .036)), ball((0, .085, .004), (.026, .045, .018))], "White_Body", .008, 4, 210)
    tail = [box((s * .016, .150, .006), (.030, .085, .006), (0, 0, s * -9), 0) for s in (-1, 0, 1)]
    def wing(s):
        pts = [(s * .035, -.045), (s * .125, -.062), (s * .215, -.030), (s * .285, .030), (s * .225, .032), (s * .185, .046), (s * .120, .058), (s * .035, .052)]
        me = bpy.data.meshes.new("w"); n = len(pts); zs = [.018, .020, .014, .006, .008, .009, .012, .016]
        v = [(x, y, z + .004) for (x, y), z in zip(pts, zs)] + [(x, y, z - .003) for (x, y), z in zip(pts, zs)]; me.from_pydata(v, [], [tuple(range(n)) if s < 0 else tuple(range(n))[::-1], tuple(range(n, 2 * n))[::-1] if s < 0 else tuple(range(n, 2 * n))] + [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)])
        me.validate(); o = bpy.data.objects.new("w", me); bpy.context.collection.objects.link(o); _only(o); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.mesh.quads_convert_to_tris(); bpy.ops.object.mode_set(mode='OBJECT'); return o
    wl, wr = join([wing(1)], "White_WingA"), join([wing(-1)], "White_WingB")
    done("Bird", [join([b] + tail, "White_Body"), wl, wr, join([cone((0, -.100, .036), (0, -.128, .030), .010, .001, 5)] + [tube([(s * .016, .01, -.035), (s * .018, .012, -.075), (s * .018, -.010, -.077)], [.004, .003, .003], 3) for s in (1, -1)], "Orange_Beak"), join([ball((s * .0255, -.084, .049), .0065, sub=1) for s in (1, -1)], "Black_Eyes")], ao=.3, dist=.05, sharp=False)

def Fish():
    """Swims towards -Y; 16 cm. The tail (hinge at y = .055) is waved by World/Critters.cs."""
    reset(); b = fuse([ball((0, -.012, 0), (.019, .062, .038)), ball((0, .04, 0), (.009, .03, .017))], "White_Body", .006, 4, 130)
    fin = [box((0, .0, .041), (.004, .05, .020), (18, 0, 0), 0), box((0, .015, -.036), (.004, .026, .014), (-20, 0, 0), 0)] + [box((s * .022, -.012, -.010), (.022, .018, .003), (0, s * 35, 0), 0) for s in (1, -1)]
    done("Fish", [join([b] + fin, "White_Body"), join([box((0, .078, .011), (.003, .050, .020), (28, 0, 0), 0), box((0, .078, -.011), (.0022, .050, .020), (-28, 0, 0), 0)], "White_Tail"), join([ball((s * .0155, -.048, .008), .0062, sub=1) for s in (1, -1)], "Black_Eyes")], ao=.3, dist=.03, sharp=False)

ALL = [v for k, v in list(globals().items()) if callable(v) and k[0].isupper() and getattr(v, "__module__", "") == "__main__" and k not in ("BananaShape",)]
if __name__ == "__main__":
    want = sys.argv[1:]
    names = {k: v for k, v in globals().items() if v in ALL}
    for k, f in names.items():
        if not want or k in want: f()

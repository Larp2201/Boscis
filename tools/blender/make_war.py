"""The war maps (Runtime/World/WarMaps.cs, Modes/WarMode.cs): armour, helmets, bow, spear, sword, rifle, a horse, and what stands around on a battlefield.
Run: python3 tools/blender/make_war.py [Name ...]   (pip install bpy)

Front = -Y (Unity's +Z). Jackets have the monkey's own origin (its eyes), hats that of the hats. Weapons: origin = the grip; what you hold like a
stick goes up along +Z, what you aim points along -Y. "Paint" is dyed in the colour of the team."""
import os, sys, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_gear import *
from make_gear import _torso
from make_props import _cut
from make_deep import facet, slim
from make_guns import slab, grip


_done = done
MOST = {"SamuraiArmour": 2600, "Kabuto": 2300, "FieldHelmet": 1700, "FieldVest": 2100, "LegionArmour": 2200, "LegionHelmet": 1400, "Shield": 1300, "Bow": 1100, "BoltRifle": 1900, "NinjaHood": 1500, "TankWreck": 4200, "Torii": 1500, "WarDrum": 1300, "BarbedWire": 1300}
def done(name, objs, *a, **k):
    """Fifteen monkeys a side wear this: no more triangles than you can see."""
    objs = flat(objs)
    if name in MOST: slim(objs, MOST[name])
    _done(name, objs, *a, **k)


def _plates(rows, tilt=.010, seg=30, gap=0):
    """Bands of armour that hang over each other: (top, bottom, how far out)."""
    out = []
    for a, b, o in rows: out.append(_torso([(a, o - .006), (a, o), (b + .004, o + tilt), (b, o + tilt + .002), (b, o + tilt - .006)], seg))
    return out


def _skirt(z0, z1, r0, r1, n, name_w=.9, y=.0, front=.155):
    """Flaps that hang round the hips."""
    out = []
    for k in range(n):
        a = (k + .5) * math.tau / n; w = math.tau * r0 / n * name_w * .5
        c, s = math.cos(a), math.sin(a); t = V((-s, c, 0)); u = V((c, s, 0))
        p0, p1 = u * r0 + V((0, y, z0)), u * r1 + V((0, y, z1)); th = u * .006
        out.append(loft([[p0 - t * w, p0 + t * w, p0 + t * w + th, p0 - t * w + th], [p1 - t * w * 1.12, p1 + t * w * 1.12, p1 + t * w * 1.12 + th, p1 - t * w * 1.12 + th]]))
    return out


def _shoulder(rows, name=None):
    """Stacked plates over a shoulder, for both arms: (x, z, half length, half width, tilt)."""
    return [box((s * x, .02, z), (.012, w * 2, h * 2), (0, s * r, 0), .004) for s in (1, -1) for x, z, w, h, r in rows]


def SamuraiArmour():
    """Lacquered bands laced with cord, big square shoulder plates, a skirt of flaps."""
    reset()
    bands = _plates([(-.150 - k * .046, -.200 - k * .046, .012 + .0015 * k) for k in range(6)])
    cords = []
    for k in range(6):
        for j in range(14):
            a = j * math.tau / 14; z = -.176 - k * .046
            hit = None
            for o in bands[k:k + 1]:
                d = V((math.cos(a), math.sin(a), 0)); ok, at, n, i = o.ray_cast(d * .5 + V((0, .03, z)), -d)
                if ok: hit = at + d * .001
            if hit: cords.append(box(tuple(hit), (.007, .007, .030), (0, 0, math.degrees(a)), 0))
    sleeves = [box((s * (.205 + k * .012), .015, -.165 - k * .040), (.012, .135, .046), (0, s * 14, 0), .004) for s in (1, -1) for k in range(4)]
    laces = [box((s * (.2125 + k * .012), .015 + y, -.165 - k * .040), (.006, .010, .030), (0, s * 14, 0), 0) for s in (1, -1) for k in range(4) for y in (-.045, 0, .045)]
    flaps = _skirt(-.420, -.545, .150, .205, 8, .92)
    rims = [ring((0, 0, 0), .001, .0005, (0, 0, 0), 3, 3)]
    neck = lathe([(.112, -.150), (.128, -.146), (.124, -.128), (.110, -.126)], 26)
    for v in neck.data.vertices: v.co.y += .035
    sash = _torso([(-.352, .022), (-.355, .034), (-.385, .036), (-.388, .024)], 28)
    knot = [ball((.03, -.205, -.372), (.022, .018, .020)), ball((-.01, -.208, -.372), (.026, .016, .017)), box((.045, -.200, -.41), (.022, .010, .07), (0, 14, 0), .003), box((.018, -.203, -.415), (.022, .010, .075), (0, -8, 0), .003)]
    done("SamuraiArmour", [join(bands + sleeves, "Black_Bands"), join(cords + laces, "Paint_Cords"), join(flaps, "Paint_Flaps"), join([neck], "Gold_Collar"), join([sash] + knot, "White_Sash")], dist=.08)


def Kabuto():
    """A samurai helmet: a ribbed bowl, a neck guard in steps, golden horns and a face guard."""
    reset()
    bowl = lathe([(.128, -.030), (.134, -.012), (.131, .012), (.118, .042), (.094, .068), (.060, .086), (.022, .094), (0, .095)], 32)
    for v in bowl.data.vertices:
        a = math.atan2(v.co.y, v.co.x); v.co.y *= 1.06; k = 1 + .022 * (abs(math.cos(a * 8)) ** 6); v.co.x *= k; v.co.y *= k
    knob = [lathe([(.020, .090), (.024, .096), (.014, .104), (.017, .110), (0, .114)], 14)]
    guard = []
    for i in range(3):
        bm = bmesh.new(); R = []
        for j in range(25):
            a = math.radians(-22 + 224 * j / 24); c, s = math.cos(a), math.sin(a)
            r0, r1, z0, z1 = .130 + i * .018, .158 + i * .020, -.018 - i * .026, -.050 - i * .026
            R.append([bm.verts.new((r0 * c, r0 * s * 1.05, z0)), bm.verts.new((r1 * c, r1 * s * 1.05, z1)), bm.verts.new((r1 * c * .97, r1 * s * 1.02, z1 - .004)), bm.verts.new((r0 * c * .97, r0 * s * 1.02, z0 - .004))])
        for A, B in zip(R, R[1:]):
            for q in range(4): bm.faces.new((A[q], A[(q + 1) % 4], B[(q + 1) % 4], B[q]))
        bm.faces.new(R[0]); bm.faces.new(R[-1]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        me = bpy.data.meshes.new("g"); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new("g", me); bpy.context.collection.objects.link(o); guard.append(o)
    trim = [tube([((.158 + i * .020) * math.cos(a), (.158 + i * .020) * 1.05 * math.sin(a), -.052 - i * .026) for a in [math.radians(-22 + 224 * j / 14) for j in range(15)]], [.0036] * 15, 5) for i in range(3)]
    peak = loft([[(x, -.118 - .034 * (1 - (x / .10) ** 2), -.014 - .012 * (1 - (x / .10) ** 2) + d) for x in [-.10 + .2 * j / 10 for j in range(11)]] + [(x, -.10 - .034 * (1 - (x / .10) ** 2), .004 + d) for x in [.10 - .2 * j / 10 for j in range(11)]] for d in (0, .006)])
    horns = both(tube([(.012, -.142, .020), (.050, -.150, .050), (.094, -.140, .110), (.104, -.118, .185)], [.012, .013, .010, .002], 8))
    for o in flat(horns): o.data.transform(Matrix.Translation((0, 0, 0)))
    disc = cyl((0, -.137, .024), (0, -.147, .026), .024, seg=20, bevel=.002)
    chin = tube([(-.105, -.02, -.055), (-.095, -.10, -.118), (-.045, -.142, -.150), (0, -.152, -.156), (.045, -.142, -.150), (.095, -.10, -.118), (.105, -.02, -.055)], [.010, .016, .020, .022, .020, .016, .010], 8)
    done("Kabuto", [join([bowl, peak], "Black_Bowl"), join(guard, "Paint_Guard"), join(trim + knob + flat(horns) + [disc], "Gold_Horns"), join([chin], "Black_Chin")], ao=.45, dist=.05)


def Jingasa():
    """The soldier's flat cone of a hat, with a crest on the front."""
    reset()
    hat = lathe([(.030, .010), (.196, -.036), (.200, -.032), (.196, -.026), (.110, .022), (.050, .052), (.014, .064), (0, .066)], 28)
    rim = ring((0, 0, -.031), .198, .0052, (0, 0, 0), 32, 6)
    crest = cyl((0, -.112, .025), (0, -.121, .031), .023, seg=6); ties = both(tube([(.108, -.01, -.020), (.100, -.045, -.085), (.052, -.10, -.135)], [.0045] * 3, 5))
    done("Jingasa", [join([hat], "Black_Hat"), join([rim, crest], "Gold_Rim"), join(flat(ties), "Paint_Ties")], ao=.4, dist=.05)


def NinjaHood():
    """Black cloth round everything but the eyes, and a headband with two loose ends."""
    reset()
    hood = ball((0, .012, -.022), (.130, .142, .142), sub=4)
    slot = box((0, -.15, -.088), (.170, .17, .058), bevel=.018)
    hood = _cut(hood, slot); hood = _cut(hood, ball((0, .012, -.022), (.121, .133, .133), sub=3))
    hood = _cut(hood, box((0, 0, -.30), (.5, .5, .26), bevel=0))
    mask = ball((0, -.050, -.140), (.098, .112, .058), sub=3)
    band = lathe([(.131, -.052), (.138, -.050), (.139, -.030), (.132, -.026)], 28)
    for v in band.data.vertices: v.co.y = v.co.y * 1.09 + .012
    ends = [tube([(.02 * s, .155, -.040), (.05 * s, .205, -.062), (.035 * s, .255, -.12 - .02 * s), (.06 * s, .275, -.19)], [.010, .014, .013, .004], 6) for s in (1, -1)]
    plate = box((0, -.139, -.038), (.075, .007, .026), bevel=.003)
    thin(hood, 1100)
    done("NinjaHood", [join([hood, mask], "Black_Hood"), join([band] + ends, "Paint_Band"), join([plate], "Metal_Plate")], ao=.4, dist=.05, sharp=False)


def FieldHelmet():
    """A dented green soldier's helmet with a net and a strap."""
    reset()
    bowl = lathe([(.150, -.040), (.153, -.034), (.140, -.018), (.136, .010), (.122, .046), (.094, .074), (.054, .090), (0, .096)], 30)
    for v in bowl.data.vertices: v.co.y = v.co.y * 1.10 + .006; v.co += V((noise.noise(v.co * 14), noise.noise(v.co * 14 + V((5, 1, 2))), noise.noise(v.co * 14 + V((1, 7, 3))))) * .0028
    net = [tube([(.137 * math.cos(a) * k, (.137 * math.sin(a) * 1.10 + .006 / max(k, .1)) * k, z) for k, z in ((1.02, -.012), (.985, .022), (.82, .060), (.45, .088), (.08, .0985))], [.0022] * 5, 4) for a in [j * math.tau / 14 for j in range(14)]]
    band = lathe([(.138, .002), (.1425, .003), (.1425, .016), (.137, .017)], 30)
    for v in band.data.vertices: v.co.y = v.co.y * 1.10 + .006
    strap = both(tube([(.126, -.01, -.030), (.106, -.045, -.10), (.050, -.10, -.150), (0, -.112, -.158)], [.0055] * 4, 5))
    done("FieldHelmet", [join([bowl], "Olive_Helmet"), join(net, "Black_Net"), join([band], "Paint_Band"), join(flat(strap), "Leather_Strap")], ao=.45, dist=.05)


def FieldVest():
    """Webbing over a coat: pouches, straps, a water bottle, and an armband of the team."""
    reset()
    coat = _torso([(-.128, .000), (-.135, .008), (-.20, .012), (-.30, .013), (-.40, .013), (-.47, .013), (-.545, .022), (-.548, .012)], 30)
    belt = _torso([(-.372, .014), (-.374, .022), (-.402, .022), (-.404, .014)], 30)
    pouch = [box((x, -.200 + abs(x) * .55, -.385), (.052, .040, .062), (0, 0, x * -230), .007) for x in (-.115, -.055, .055, .115)]
    flaps = [box((x, -.206 + abs(x) * .55, -.362), (.055, .042, .020), (0, 0, x * -230), .005) for x in (-.115, -.055, .055, .115)]
    straps = both(tube([(.075, -.190, -.385), (.080, -.135, -.24), (.088, -.060, -.150), (.090, .03, -.138), (.082, .125, -.170), (.060, .180, -.30), (.05, .186, -.385)], [.011] * 7, 6))
    for o in flat(straps): pass
    bottle = lathe([(.030, -.47), (.036, -.462), (.036, -.405), (.026, -.392), (.012, -.386), (.012, -.374)], 16)
    for v in bottle.data.vertices: v.co.x += .175; v.co.y += .075
    collar = lathe([(.112, -.156), (.128, -.150), (.126, -.118), (.108, -.114)], 24)
    for v in collar.data.vertices: v.co.y += .036
    arm = [cyl((s * .150, .035, -.182), (s * .222, .035, -.222), .064, .066, 18, .004) for s in (1, -1)]
    done("FieldVest", [join([coat, collar], "Olive_Coat"), join([belt] + pouch + flaps + flat(straps), "Leather_Webbing"), join([bottle], "Metal_Bottle"), join(arm, "Paint_Armband")], ao=.5, dist=.07)


def LegionHelmet():
    """Bronze with cheek plates, and a brush of a crest from the front to the back."""
    reset()
    bowl = lathe([(.126, -.040), (.135, -.036), (.133, -.010), (.126, .022), (.104, .056), (.070, .078), (.030, .088), (0, .089)], 30)
    for v in bowl.data.vertices: v.co.y = v.co.y * 1.07 + .004
    neck = loft([[(x, .118 + .030 * (1 - (x / .13) ** 2) + o, z - o * .55) for x in [-.13 + .26 * j / 12 for j in range(13)]] + [(x, .110 + .030 * (1 - (x / .13) ** 2) + o, z - .006 - o * .55) for x in [.13 - .26 * j / 12 for j in range(13)]] for o, z in ((0, -.034), (.055, -.046))])
    brow = tube([(-.130, -.030, -.022), (-.095, -.112, -.012), (0, -.152, -.006), (.095, -.112, -.012), (.130, -.030, -.022)], [.007] * 5, 7)
    cheeks = [slab([(-.010, -.030), (.052, -.034), (.070, -.085), (.058, -.135), (.030, -.150), (.006, -.110)], .006, s * .118, .002) for s in (1, -1)]
    holder = slab([(.118, .045), (.112, .060), (.040, .096), (-.040, .100), (-.112, .070), (-.122, .040), (-.112, .046), (-.03, .086), (.036, .082), (.106, .044)], .014, bevel=.002)
    n = 22; pts = [(math.cos(math.radians(24 + 140 * i / n)), math.sin(math.radians(24 + 140 * i / n))) for i in range(n + 1)]
    hair = [slab([(c * .120, .012 + s * .080), (c * .125 - .012, .010 + s * .086), (c * .185 - .014, .012 + s * .158 + (i % 2) * .006), (c * .185 + .004, .012 + s * .158)], .030 + (i % 3) * .004, bevel=0) for i, (c, s) in enumerate(pts)]
    done("LegionHelmet", [join([bowl, neck] + cheeks, "Gold_Bowl"), join([brow, holder], "Copper_Brow"), join(hair, "Paint_Crest")], ao=.45, dist=.05)


def LegionArmour():
    """Steel hoops round the chest, plates over the shoulders, leather strips below."""
    reset()
    hoops = _plates([(-.196 - k * .043, -.243 - k * .043, .012 + .001 * k) for k in range(5)], .006)
    chest = _torso([(-.138, .004), (-.142, .012), (-.205, .016), (-.209, .008)], 30)
    pads = [box((s * (.120 + k * .032), .02, -.128 - k * k * .0085 - k * .006), (.040, .165 - k * .012, .010), (0, s * (18 + k * 17), 0), .003) for s in (1, -1) for k in range(4)]
    studs = [ball((s * x, y - (.02 if abs(x) < .05 else 0), z), .0062, sub=1) for s in (1, -1) for x, y, z in [(.045, -.128 - k * .012 - (.018 if k > 2 else 0), -.222 - k * .043) for k in range(5)]]
    under = _torso([(-.126, .000), (-.130, .006), (-.30, .006), (-.47, .008), (-.548, .030), (-.550, .020)], 28)
    strips = _skirt(-.415, -.535, .152, .196, 14, .72)
    done("LegionArmour", [join(hoops + [chest] + pads, "Metal_Hoops"), join(studs, "Gold_Studs"), join([under], "Paint_Tunic"), join(strips, "Leather_Strips")], ao=.5, dist=.07)


def BackBanner():
    """A flag on a pole on your back: the bearer's. Origin = the monkey's eyes."""
    reset()
    pole = [cyl((0, .165, -.45), (0, .185, .78), .011, seg=10), cyl((-.01, .184, .765), (.27, .184, .765), .008, seg=8), ball((0, .185, .795), .020, sub=2)]
    bm = bmesh.new(); R = []
    for i in range(12):
        z = .755 - i * .062; w = math.sin(i * .9) * .014
        R.append([bm.verts.new((.012 + .245 * j / 5, .184 + w * (.3 + j / 5) + math.sin(j * 1.4 + i * .5) * .008 + d, z)) for d in (0, .004) for j in (range(6) if d == 0 else range(5, -1, -1))])
    for a, b in zip(R, R[1:]):
        for k in range(12): bm.faces.new((a[k], a[(k + 1) % 12], b[(k + 1) % 12], b[k]))
    bm.faces.new(R[0]); bm.faces.new(R[-1]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new("f"); bm.to_mesh(me); bm.free(); flag = bpy.data.objects.new("f", me); bpy.context.collection.objects.link(flag)
    # A proboscis nose in a ring: nobody's coat of arms.
    mark = [ring((.135, .178, .50), .075, .008, (90, 0, 0), 26, 6), ball((.135, .178, .515), (.024, .008, .030)), ball((.135, .178, .475), (.032, .008, .032))]
    harness = [box((0, .160, -.30), (.05, .02, .22), bevel=.004)]
    done("BackBanner", [join(pole + harness, "Wood_Pole"), join([flag], "Paint_Flag"), join(mark, "White_Mark")], ao=.25, dist=.06)


def Shield():
    """A tall curved legion shield. Origin = the handle behind it; it faces -Y."""
    reset(); W, H = .24, .40
    def sheet(off, w=W, h=H): return [[(w * (2 * i / 12 - 1), -.055 - off + .085 * (2 * i / 12 - 1) ** 2, h * (2 * j - 1)) for i in range(13)] for j in (0, 1)]
    a, b = sheet(0), sheet(.012)
    board = loft([a[k] + b[k][::-1] for k in (0, 1)])
    rim = [tube([(x, y - .006, s * H) for x, y, _ in a[0]], [.009] * 13, 6) for s in (1, -1)] + [cyl((s * W, .024, -H), (s * W, .024, H), .009, seg=8) for s in (1, -1)]
    boss = [ball((0, -.066, 0), (.062, .046, .062), sub=3), box((0, -.0705, 0), (.150, .008, .090), bevel=.003)]
    wings = [tube([(s * .03, -.070, t * .10), (s * .07, -.068 + .004, t * .19), (s * .15, -.045, t * .25), (s * .19, -.028, t * .32)], [.012, .016, .012, .003], 6) for s in (1, -1) for t in (1, -1)]
    hold = [cyl((-.05, 0, 0), (.05, 0, 0), .013, seg=10)] + [box((s * .055, -.028, 0), (.012, .062, .028), bevel=.002) for s in (1, -1)]
    done("Shield", [join([board], "Paint_Board"), join(rim + boss, "Metal_Rim"), join(wings, "Gold_Wings"), join(hold, "Leather_Hold")], ao=.4, dist=.08)


# ------------------------------------------------------------------ weapons

def Spear():
    """Two metres of it, held in the middle."""
    reset(); T = 1.42
    shaft = [cyl((0, 0, -.62), (0, 0, T - .33), .0135, seg=12), cyl((0, 0, -.68), (0, 0, -.60), .006, .017, 12)]
    wraps = [cyl((0, 0, z), (0, 0, z + .012), .0158, seg=12) for z in [-.07 + i * .014 for i in range(11)]]
    blade = loft([[(w, 0, z), (0, -t, z), (-w, 0, z), (0, t, z)] for z, w, t in ((T - .30, .012, .010), (T - .25, .034, .011), (T - .18, .036, .009), (T - .06, .020, .006), (T, .0012, .001))])
    sock = [cyl((0, 0, T - .40), (0, 0, T - .28), .018, .013, 12), ring((0, 0, T - .39), .018, .004, (0, 0, 0), 14, 6)]
    tassel = [cone((.016 * math.cos(a), .016 * math.sin(a), T - .40), (.036 * math.cos(a), .036 * math.sin(a), T - .52 - .02 * (k % 2)), .010, .003, 5) for k, a in enumerate([j * math.tau / 9 for j in range(9)])]
    done("Spear", [join(shaft, "Wood_Shaft"), join(wraps, "Leather_Wrap"), join([blade] + sock, "Metal_Blade"), join(tassel, "Paint_Tassel")], ao=.3, dist=.04)


def Sword():
    """A short legion sword."""
    reset(); L = .68
    pts = [(.095, .023), (.20, .0215), (.34, .0205), (.46, .0225), (.56, .0220), (.63, .013), (L, .0008)]
    blade = loft([[(.0004, -w, z), (.0036, -w * .35, z), (.0036, w * .35, z), (.0004, w, z), (-.0004, w, z), (-.0036, w * .35, z), (-.0036, -w * .35, z), (-.0004, -w, z)] for z, w in pts])
    guard = [box((0, 0, .083), (.034, .078, .022), bevel=.008)]; pommel = [ball((0, 0, -.085), .026, sub=3), ball((0, 0, -.114), .008, sub=2)]
    hold = lathe([(.0145, -.064), (.0185, -.050), (.0145, -.036), (.0185, -.018), (.0145, -.002), (.0185, .016), (.0145, .032), (.0185, .050), (.0150, .072)], 14)
    done("Sword", [join([blade], "Metal_Blade"), join(guard + pommel, "Gold_Guard"), join([hold], "Bone_Hold")], dist=.04)


def Bow():
    """A tall bow: the hand's in the middle, the arrow goes along -Y over it. String_ and Arrow_ move in the game (Player/Archery.cs)."""
    reset()
    P = [(.028, -.62), (-.020, -.60), (-.066, -.52), (-.058, -.36), (-.020, -.20), (.004, -.08), (.008, 0), (.004, .08), (-.020, .20), (-.058, .36), (-.066, .52), (-.020, .60), (.028, .62)]
    # (backwards from the grip = +y; the tips curl forward)
    wood = tube([(0, -a, b) for a, b in P], [.006, .008, .0105, .0135, .0155, .0165, .017, .0165, .0155, .0135, .0105, .008, .006], 10)
    for v in wood.data.vertices: v.co.x *= 1.25
    hold = [cyl((0, -.008, -.062), (0, -.008, .056), .0195, seg=14, bevel=.004)]
    bands = [cyl((0, -a, b - .008), (0, -a, b + .008), .0165, seg=10) for a, b in P[2:5] + P[8:11]]
    rest = [box((.016, -.012, .064), (.016, .020, .008), bevel=.002)]
    done("Bow", [join([wood], "Wood_Limbs"), join(hold, "Leather_Grip"), join(bands, "Paint_Bands"), join(rest, "Gold_Rest")], ao=.3, dist=.04)


def Arrow():
    """Origin = the nock on the string, along -Y."""
    reset(); L = .74
    shaft = cyl((0, 0, 0), (0, -L, 0), .0045, seg=8); tip = loft([[(w, y, 0), (0, y, w * .35), (-w, y, 0), (0, y, -w * .35)] for y, w in ((-L + .012, .0045), (-L - .008, .014), (-L - .055, .0005))])
    vanes = [slab([(.030, .004), (.045, .022), (.120, .018), (.150, .004)], .0014, bevel=0) for k in range(3)]
    for k, o in enumerate(vanes): o.data.transform(Matrix.Rotation(k * math.tau / 3, 4, "Y"))
    done("Arrow", [join([shaft], "Wood_Shaft"), join([tip], "Metal_Tip"), join(vanes, "White_Vanes")], ao=0)


def BoltRifle():
    """An old soldier's rifle: wood all the way, a bolt, and a bayonet at the end."""
    reset(); z = .056
    stock = slab([(-.052, .010), (-.030, .044), (-.020, .058), (.52, .052), (.52, .032), (.20, .022), (.085, .020), (.020, .012), (-.008, -.018), (-.052, -.040)], .034, bevel=.009, seg=3)
    butt = slab([(-.030, .040), (-.300, .010), (-.318, -.070), (-.300, -.078), (-.050, -.030)], .036, bevel=.010, seg=3)
    plate = slab([(-.300, .012), (-.322, .010), (-.334, -.072), (-.312, -.080)], .038, bevel=.004)
    barrel = [cyl((0, -.05, z + .006), (0, -.70, z + .004), .0105, .0088, 16), cyl((0, .02, z + .006), (0, -.14, z + .006), .0165, seg=16, bevel=.003), cyl((0, -.690, z + .004), (0, -.705, z + .004), .0105, seg=14)]
    bolt = [cyl((0, .055, z + .008), (0, .0, z + .008), .0115, seg=14, bevel=.003), cyl((.008, -.005, z + .008), (.052, .008, z - .012), .0050, seg=10), ball((.056, .009, z - .015), .0105, sub=2)]
    bands = [slab([(f, .028), (f, .070), (f + .016, .070), (f + .016, .028)], .038, bevel=.004) for f in (.30, .495)]
    sights = [box((0, -.16, z + .024), (.014, .034, .008), bevel=.001), box((0, -.685, z + .018), (.004, .012, .014), bevel=0)]
    guard = band_ = tube([(0, -.030, .018), (0, -.034, -.012), (0, -.058, -.022), (0, -.080, -.010), (0, -.084, .020)], [.0034] * 5, 6); trig = slab([(.050, .020), (.056, .004), (.052, -.010), (.058, -.006), (.062, .006), (.060, .020)], .006, bevel=.001)
    bay = [loft([[(.0045, -f, zz + .013), (.0005, -f, zz - .011), (-.0045, -f, zz + .013)] for f, zz in ((.70, z - .022), (.90, z - .020), (.985, z - .016))]), cyl((0, -.660, z - .018), (0, -.715, z - .018), .010, seg=12), box((0, -.700, z - .004), (.010, .010, .034), bevel=.002)]
    sling = [tube([(0, -.50, .028), (.010, -.30, -.035), (.012, -.05, -.075), (0, .20, -.066)], [.006] * 4, 5)]
    done("BoltRifle", [join([stock, butt], "Wood_Stock"), join([plate] + barrel + bands + sights + [guard, trig], "Gunmetal_Barrel"), join(bolt + bay, "Metal_Bolt"), join(sling, "Leather_Sling")],
         {"Wood_Stock": speck(.32, 30)}, dist=.05)


def Shuriken():
    """A fan of three throwing stars, held between the fingers."""
    reset(); out = []
    for i in range(3):
        n = 4; pts = []
        for k in range(n * 2): a = k * math.pi / n; r = .062 if k % 2 == 0 else .018; pts.append((r * math.sin(a), r * math.cos(a)))
        o = slab(pts, .0035, bevel=.0008); o = _cut(o, cyl((-.02, 0, 0), (.02, 0, 0), .008, seg=12))
        o.data.transform(Matrix.Translation((.0, -.055, .030)) @ Matrix.Rotation(math.radians(-26 + 26 * i), 4, "Z") @ Matrix.Rotation(math.radians(i * 17), 4, "X") @ Matrix.Translation((.0, -.03, 0))); out.append(o)
    done("Shuriken", [join(out, "Gunmetal_Stars")], ao=.2, dist=.03)


# ------------------------------------------------------------------ the horse

def Horse():
    """1.45 m at the shoulder. Legs in three parts each with their joints (Things/Steed.cs): Upper turns at the hip, Lower at the knee, Hoof at the ankle.
    The neck turns at its foot; the reins are in your hands."""
    reset(); random.seed(4)
    body = fuse([tube([(0, .72, 1.12), (0, .50, 1.16), (0, .10, 1.10), (0, -.30, 1.12), (0, -.58, 1.16)], [.17, .285, .275, .285, .19], 18),
                 both(ball((.115, .52, 1.10), (.155, .25, .27))), both(ball((.11, -.46, 1.04), (.135, .19, .25))), ball((0, -.62, 1.10), (.15, .13, .22)), ball((0, .05, .96), (.215, .42, .19))], "Fur_Barrel", .026, 5, 2300, .008, 9)
    neck = fuse([tube([(0, -.50, 1.16), (0, -.72, 1.38), (0, -.90, 1.62), (0, -1.00, 1.76)], [.20, .155, .115, .095], 14)], "n", .02, 4, 900, .006, 10)
    head = fuse([tube([(0, -.98, 1.79), (0, -1.12, 1.74), (0, -1.28, 1.60), (0, -1.40, 1.49)], [.098, .102, .075, .062], 14), both(ball((.040, -1.06, 1.72), (.055, .10, .085))), ball((0, -1.40, 1.485), (.066, .055, .058)), both(ball((.030, -1.425, 1.505), (.026, .028, .026)))], "h", .015, 4, 1100, .003, 14)
    ears = both(cone((.050, -.965, 1.855), (.070, -.965, 1.985), .034, .004, 8))
    neck = join([neck, head] + flat(ears), "Fur_Neck"); NP = (0, -.52, 1.18); pivot(neck, NP)
    eyes = join(both(ball((.088, -1.115, 1.775), (.016, .022, .022), sub=2)), "Eye_Neck"); pivot(eyes, NP)
    nost = join(both(ball((.040, -1.445, 1.512), (.010, .010, .014), sub=1)), "Black_Nostrils"); pivot(nost, NP)
    mane = [cone((.012 * (i % 3 - 1), -.56 - .47 * t + .085, 1.31 + .60 * t - .02), (.05 + .02 * (i % 2), -.52 - .44 * t + .14, 1.13 + .62 * t), .050, .006, 6) for i, t in enumerate([j / 13 for j in range(14)])]
    fore = [cone((.0, -1.00, 1.89), (.012, -1.155, 1.80), .036, .006, 6)]
    mane = join(mane + fore, "Brow_Mane"); pivot(mane, NP)
    tail = fuse([tube([(0, .80, 1.24), (0, .94, 1.18), (0, 1.02, .92), (0, 1.00, .58)], [.040, .062, .075, .012], 10)], "Brow_Tail", .016, 2, 420, .010, 22); pivot(tail, (0, .78, 1.24))
    parts = [body, neck, eyes, nost, mane, tail]
    for nm, x, y, front in (("FL", 1, -.46, 1), ("FR", -1, -.46, 1), ("BL", 1, .56, 0), ("BR", -1, .56, 0)):
        x *= .165
        if front: J = [(x, y, .98), (x, y - .01, .56), (x, y, .17)]; r = [(.105, .072), (.062, .042)]
        else: J = [(x, y, 1.02), (x, y + .07, .60), (x, y + .02, .18)]; r = [(.135, .078), (.062, .043)]
        up = fuse([tube([J[0], V(J[0]).lerp(V(J[1]), .5), J[1]], [r[0][0], r[0][0] * .84, r[0][1]], 12)], "Fur_%sUpper" % nm, .016, 3, 420); pivot(up, J[0])
        lo = fuse([ball(J[1], r[0][1] * 1.02), tube([J[1], V(J[1]).lerp(V(J[2]), .5), J[2]], [r[1][0], r[1][1], r[1][1] * 1.06], 12)], "Fur_%sLower" % nm, .012, 3, 360); pivot(lo, J[1])
        hoof = join([ball(J[2], .049, sub=2), tube([J[2], (J[2][0], J[2][1] - .035, .085)], [.044, .050], 10)], "Fur_%sHoof" % nm); pivot(hoof, J[2])
        shoe = lathe([(.072, 0), (.070, .012), (.054, .088), (0, .090)], 14); shoe.data.transform(Matrix.Translation((J[2][0], J[2][1] - .042, 0))); shoe = join([shoe], "Black_%sHoof" % nm); pivot(shoe, J[2])
        parts += [up, lo, hoof, shoe]
    grid = []   # a cloth laid over its back
    for i in range(9):
        y = -.30 + .74 * i / 8; row = []
        for d in (.020, .008):
            line = []
            for j in range(15):
                a = math.radians(-14 + 208 * j / 14); w = V((math.cos(a), 0, math.sin(a))); ok, at, n, k = body.ray_cast(V((0, y, 1.08)) + w * .9, -w); at = at if ok else V((0, y, 1.08)) + w * .3; line.append(at + w * d)
            row += line if d > .01 else line[::-1]
        grid.append(row)
    cloth = loft(grid, "Paint_Cloth")
    seat = loft([oval(-.20, .13, .035, 1.43, 14), oval(-.14, .15, .030, 1.42, 14), oval(.02, .17, .026, 1.405, 14), oval(.18, .18, .030, 1.42, 14), oval(.25, .16, .050, 1.45, 14)])
    pommel = [tube([(-.07, -.21, 1.43), (0, -.235, 1.50), (.07, -.21, 1.43)], [.020, .026, .020], 8), tube([(-.12, .25, 1.45), (0, .285, 1.52), (.12, .25, 1.45)], [.022, .030, .022], 8)]
    girth = [ring((0, -.12, 1.10), .300, .012, (90, 0, 0), 24, 6)]
    saddle = join([seat] + pommel + girth, "Leather_Saddle")
    bridle = [ring((0, -1.30, 1.585), .083, .0075, (-48, 0, 0), 18, 5), ring((0, -1.03, 1.765), .112, .0075, (-20, 0, 0), 18, 5)] + both(tube([(.082, -1.30, 1.59), (.108, -1.15, 1.70), (.108, -1.04, 1.79)], [.007] * 3, 5)); bridle = join(flat(bridle), "Leather_Bridle"); pivot(bridle, NP)
    bit = join(both(ring((.080, -1.345, 1.52), .020, .004, (0, 90, 0), 14, 5)), "Metal_Bit"); pivot(bit, NP)
    reins = join([tube([(.082, -1.345, 1.51), (.125, -1.10, 1.42), (.135, -.70, 1.44), (.15, -.38, 1.56), (.10, -.30, 1.585), (0, -.285, 1.59), (-.10, -.30, 1.585), (-.15, -.38, 1.56), (-.135, -.70, 1.44), (-.125, -1.10, 1.42), (-.082, -1.345, 1.51)], [.0075] * 11, 6)], "Leather_Reins"); pivot(reins, (0, -.45, 1.50))
    coat = fur(50, 5, .20)
    def fp(p, n):
        c = coat(p, n); k = 1 - .45 * step(.34, .14, p.z); sock = step(.30, .22, p.z) * (1 if p.x > 0 and p.y < 0 else 0)
        blaze = step(.030, .016, abs(p.x)) * step(-1.02, -1.08, p.y)
        return tuple(min(1.6, a * k + 1.0 * max(sock, blaze)) for a in c)
    paints = {o.name: fp for o in parts if o.name.startswith("Fur")}
    slim([body, neck], 2000); slim([mane, tail], 700); slim([saddle, bridle, bit, reins], 1100); slim(eyes and [eyes, nost], 90)
    slim([o for o in parts if o.name[-5:] in ("Upper", "Lower") or o.name[-4:] == "Hoof"], 1700)
    out = parts + [cloth, saddle, bridle, bit, reins]
    shade(out, paints, ao=.42, dist=.22); export("Horse", out)


# ------------------------------------------------------------------ what stands around

def Torii():
    """A red gate, 5 m wide."""
    reset()
    posts = both(cyl((2.0, 0, -.2), (1.86, 0, 3.98), .21, .175, 18))
    beam = [box((0, 0, 3.05), (5.0, .20, .30), bevel=.02)]
    top = loft([[(x, y, 3.86 + .20 * (x / 2.9) ** 2 + z) for y, z in ((-.22, 0), (.22, 0), (.26, .24), (-.26, .24))] for x in [-2.9 + 5.8 * i / 14 for i in range(15)]])
    roof = loft([[(x, y, 4.10 + .23 * (x / 3.1) ** 2 + z) for y, z in ((-.36, 0), (.36, 0), (.30, .16), (-.30, .16))] for x in [-3.1 + 6.2 * i / 14 for i in range(15)]])
    feet = both(cyl((2.0, 0, -.25), (1.99, 0, .38), .27, seg=18, bevel=.03)); mid = box((0, 0, 3.47), (.30, .16, .62), bevel=.02)
    plate = box((0, -.11, 3.50), (.52, .06, .56), bevel=.02)
    snow = loft([[(x, y, 4.262 + .23 * (x / 3.1) ** 2 + z + .03 * math.sin(x * 3)) for y, z in ((-.29, 0), (.29, 0), (.20, .10), (-.20, .10))] for x in [-3.0 + 6.0 * i / 20 for i in range(21)]])
    rope = tube([(-1.8, -.20, 2.88), (-.9, -.24, 2.62), (0, -.25, 2.54), (.9, -.24, 2.62), (1.8, -.20, 2.88)], [.05, .075, .09, .075, .05], 10)
    paper = [box((x, -.25, 2.34 + abs(x) * .16), (.12, .012, .34), (0, 0, x * 12), 0) for x in (-1.1, -.4, .4, 1.1)]
    done("Torii", [join(flat(posts) + beam + [top, mid], "RoyalRed_Gate"), join([roof] + flat(feet), "Black_Roof"), join([plate], "Gold_Plate"), join([rope], "Rope_Rope"), join(paper + [snow], "White_Paper")], ao=.45, dist=.5)


def StoneLantern():
    reset()
    o = [lathe([(.30, 0), (.30, .10), (.22, .16), (.13, .20), (.12, .72), (.15, .78), (.27, .86), (.27, .93), (.20, .95)], 6), lathe([(.34, 1.30), (.36, 1.34), (.10, 1.56), (.05, 1.60), (.09, 1.66), (.07, 1.73), (0, 1.78)], 6)] + [box((.15 * math.cos(a), .15 * math.sin(a), 1.12), (.06, .06, .36), (0, 0, math.degrees(a)), .01) for a in [j * math.tau / 6 for j in range(6)]]
    fire = cyl((0, 0, .97), (0, 0, 1.28), .115, seg=6); snow = lathe([(.35, 1.345), (.33, 1.385), (.12, 1.58), (0, 1.59)], 12)
    done("StoneLantern", [join(o, "Rock_Lantern"), join([fire], "Light_Fire"), join([snow], "White_Snow")], ao=.5, dist=.25)


def WarDrum():
    reset(); n = 24
    barrel = lathe([(.40, -.40), (.46, -.22), (.48, 0), (.46, .22), (.40, .40)], n); skins = [cyl((0, 0, s * .395), (0, 0, s * .425), .415, seg=n, bevel=.01) for s in (1, -1)]
    nails = [ball((.425 * math.cos(a), .425 * math.sin(a), s * .37), .018, sub=1) for s in (1, -1) for a in [j * math.tau / 18 for j in range(18)]]
    whole = [barrel] + skins + nails
    for o in whole: o.data.transform(Matrix.Translation((0, 0, .82)) @ Matrix.Rotation(math.radians(90), 4, "X"))
    legs = [box((s * .30, y, .30), (.07, .07, .72), (0, s * 14, 0), .01) for s in (1, -1) for y in (-.26, .26)] + [box((0, y, .16), (.72, .06, .06), bevel=.01) for y in (-.26, .26)]
    done("WarDrum", [join([barrel], "RoyalRed_Barrel"), join(skins, "Bone_Skins"), join(nails, "Gold_Nails"), join(legs, "Wood_Legs")], ao=.45, dist=.2)


def Sandbags():
    """Two metres of wall, up to your chin."""
    reset(); random.seed(2); bags = []
    for row in range(4):
        for i in range(4 if row % 2 == 0 else 3):
            x = -.75 + i * .5 + (0 if row % 2 == 0 else .25); o = ball((x, random.uniform(-.02, .02), .10 + row * .165), (.275, .175, .105), (random.uniform(-4, 4), random.uniform(-4, 4), random.uniform(-7, 7)), sub=3)
            for v in o.data.vertices: v.co += V((noise.noise(v.co * 5), noise.noise(v.co * 5 + V((3, 3, 3))), 0)) * .022
            bags.append(o)
    done("Sandbags", [slim([join(bags, "Sand_Bags")], 1500)[0]], {"Sand_Bags": speck(.3, 40, (.62, .54, .42))}, ao=.6, dist=.15, sharp=False)


def BarbedWire():
    """Three metres of coil on crossed posts."""
    reset()
    posts = [box((x, 0, .42), (.07, .07, 1.15), (r, 0, 0), .01) for x in (-1.4, 0, 1.4) for r in (35, -35)]
    coil = tube([(-1.5 + 3 * i / 90, .33 * math.cos(i * .72), .45 + .33 * math.sin(i * .72)) for i in range(91)], [.007] * 91, 4); thin(coil, 1000)
    barbs = [cone((-1.5 + 3 * i / 90, .33 * math.cos(i * .72), .45 + .33 * math.sin(i * .72)), (-1.5 + 3 * i / 90 + .02, .40 * math.cos(i * .72 + .1), .45 + .40 * math.sin(i * .72 + .1)), .010, .001, 3) for i in range(0, 90, 2)]
    line = [cyl((-1.5, 0, .72), (1.5, 0, .72), .006, seg=5)]
    done("BarbedWire", [join(posts, "Wood_Posts"), join([coil] + barbs + line, "RustMetal_Wire")], ao=.2, dist=.1)


def DeadTree():
    """What's left of a tree after a month of shells."""
    reset(); random.seed(9)
    trunk = [tube([(0, 0, -.3), (.05, .02, .9), (-.04, .06, 1.9), (.10, .02, 2.9), (.06, .05, 3.7)], [.26, .20, .16, .11, .03], 10)]
    limbs = [tube([(0, .03, z), (.35 * c, .35 * s, z + .35), (.75 * c, .72 * s, z + l)], [.075, .05, .012], 7) for z, c, s, l in ((1.7, .9, .4, .85), (2.2, -.8, -.5, .9), (2.6, -.3, .9, .6), (1.2, -.9, .3, .45))]
    splints = [cone((.06 + .05 * math.cos(a), .05 + .05 * math.sin(a), 3.5), (.06 + .09 * math.cos(a), .05 + .09 * math.sin(a), 3.9 + .1 * math.sin(a * 3)), .03, .002, 4) for a in (0, 2, 4)]
    done("DeadTree", [slim([fuse(trunk + limbs, "Bark_Tree", .035, 1, 900, .015, 7)], 900)[0], join(splints, "Wood_Splints")], ao=.5, dist=.5)


def TankWreck():
    """A burnt-out tank, one track off, the gun pointing at nobody."""
    reset(); random.seed(6)
    hull = [slab([(2.5, .75), (2.1, 1.25), (-2.2, 1.30), (-2.6, .95), (-2.4, .55), (2.0, .45)], 1.9, bevel=.05)]
    guards = [slab([(2.7, 1.02), (2.6, 1.12), (-2.7, 1.16), (-2.75, 1.05)], .62, s * 1.24, .02) for s in (1, -1)]
    turret = fuse([ball((0, .25, 1.62), (.88, 1.05, .40)), box((0, .25, 1.48), (1.5, 1.8, .32), bevel=.1)], "t", .06, 2, 500); hatch = cyl((.25, .45, 1.95), (.42, .75, 2.32), .30, seg=16, bevel=.02)
    gun = [cyl((0, -.70, 1.60), (.15, -2.75, 1.42), .11, .085, 14), cyl((.15, -2.70, 1.425), (.17, -2.98, 1.40), .13, seg=14, bevel=.02), ball((0, -.70, 1.60), .26)]
    for o in [turret, hatch] + gun: o.data.transform(Matrix.Translation((0, .2, 0)) @ Matrix.Rotation(math.radians(24), 4, "Z") @ Matrix.Translation((0, -.2, 0)))
    wheels = [cyl((s * 1.02, y, .42), (s * 1.42, y, .42), .36, seg=18, bevel=.03) for s in (1, -1) for y in (-1.75, -.9, 0, .9, 1.75)]
    def links(s, pts): return [box((s * 1.24, y, z), (.50, .26, .06), (a, 0, 0), .01) for y, z, a in pts]
    loop = [(-2.0 + i * .29, .05, 0) for i in range(15)] + [(2.2, .22, 40), (2.34, .46, 80), (2.2, .70, 130)] + [(-2.15, .20, -40), (-2.30, .46, -80), (-2.18, .70, -130)] + [(-1.9 + i * .29, .82, 0) for i in range(14)]
    fallen = [(-2.6 - i * .28, .06 + .02 * (i % 2), (i % 3 - 1) * 6) for i in range(9)] + [(-1.9 + i * .29, .05, 0) for i in range(8)]
    tracks = links(1, loop) + links(-1, fallen)
    done("TankWreck", [slim([join(hull + guards + [turret, hatch] + gun, "RustPaint_Hull")], 2300)[0], slim([join(wheels, "Rust_Wheels")], 900)[0], join(tracks, "Black_Tracks")], {"RustPaint_Hull": speck(.5, 3, (.55, .52, .42))}, ao=.6, dist=.6)


def Tent():
    """A soldier's tent, 3 m wide, open at the front."""
    reset(); n = 9
    def sheet(d): return [[(x, y, max(0.0, z)) for x, z in [(-1.5 - d * .4, 0), (-1.35 - d * .3, .75), (-.7, 1.55 + d * .4), (0, 2.15 + d), (.7, 1.55 + d * .4), (1.35 + d * .3, .75), (1.5 + d * .4, 0)]] for y in [-1.8 + 3.6 * i / (n - 1) for i in range(n)]]
    a, b = sheet(0), sheet(.03); sag = lambda i: .10 * math.sin(math.pi * i / (n - 1)) * (1 if i % 2 else .5)
    rings = [[(x, y, z - sag(i) * (z / 2.2)) for x, y, z in b[i]] + [(x, y, z - sag(i) * (z / 2.2)) for x, y, z in a[i][::-1]] for i in range(n)]
    cloth = loft(rings); back = loft([[(x * .99, y, z * .99) for x, y, z in a[-1]], [(x * .99, y + .02, z * .99) for x, _, z in a[-1] for y in (1.8,)]])
    poles = [cyl((0, y, 0), (0, y, 2.32), .035, seg=8) for y in (-1.75, 1.75)]; ropes = [cyl((s * 1.2, y, 1.0), (s * 2.1, y * 1.15, .02), .010, seg=5) for s in (1, -1) for y in (-1.7, 0, 1.7)]
    trim = [tube([(x, -1.81, z + .02) for x, _, z in b[0]], [.03] * 7, 6)]
    done("Tent", [join([cloth, back], "Sail_Tent"), join(trim, "Paint_Trim"), join(poles, "Wood_Poles"), join(ropes, "Rope_Ropes")], {"Sail_Tent": speck(.2, 6, (.92, .88, .78))}, ao=.5, dist=.5)


def Ballista():
    reset()
    base = [box((s * .42, 0, .45), (.12, 1.9, .14), bevel=.02) for s in (1, -1)] + [box((0, y, .45), (.95, .12, .12), bevel=.02) for y in (-.8, .8)] + [box((0, -.1, 1.02), (.20, 2.5, .16), (8, 0, 0), .02)] + [box((s * .30, -.55, .75), (.10, .12, .80), (0, s * -18, 0), .02) for s in (1, -1)]
    frame = [box((s * .42, -1.02, 1.18), (.16, .22, .70), bevel=.02) for s in (1, -1)] + [box((0, -1.02, 1.18 + s * .36), (1.12, .24, .10), bevel=.02) for s in (1, -1)]
    arms = both(tube([(.42, -1.02, 1.18), (.95, -.82, 1.18), (1.40, -.48, 1.18)], [.055, .045, .030], 8)); string = tube([(1.40, -.48, 1.18), (0, .85, 1.05), (-1.40, -.48, 1.18)], [.010] * 3, 5)
    ropes = [cyl((s * .42, -1.02, .86), (s * .42, -1.02, 1.50), .10, seg=12) for s in (1, -1)]; bolt = [cyl((0, .82, 1.06), (0, -1.45, 1.27), .024, seg=8), cone((0, -1.42, 1.267), (0, -1.72, 1.295), .055, .002, 6)]
    wheels = [ring((s * .62, .55, .42), .36, .05, (0, 90, 0), 20, 8) for s in (1, -1)] + [box((s * .62, .55, .42), (.05, .70, .06), (a, 0, 0), .005) for s in (1, -1) for a in (0, 60, 120)] + [cyl((-.68, .55, .42), (.68, .55, .42), .05, seg=10)]
    done("Ballista", [slim([join(base + frame + flat(arms) + wheels, "Wood_Frame")], 1500)[0], join([string] + ropes, "Rope_Strings"), join(bolt, "Metal_Bolt")], ao=.45, dist=.3)


ALL = [SamuraiArmour, Kabuto, Jingasa, NinjaHood, FieldHelmet, FieldVest, LegionHelmet, LegionArmour, BackBanner, Shield, Spear, Sword, Bow, Arrow, BoltRifle, Shuriken, Horse,
       Torii, StoneLantern, WarDrum, Sandbags, BarbedWire, DeadTree, TankWreck, Tent, Ballista]
if __name__ == "__main__":
    for g in ALL:
        if len(sys.argv) < 2 or g.__name__ in sys.argv[1:]: g()

"""Furniture: what stands in homes, offices and gyms (World/RoomKit.cs puts it there).
Run: python3 tools/blender/make_home.py [Name ...]   (pip install bpy)
Front = -Y (Unity's +Z), the back is against the wall at y = 0; Blender's (x, y, z) is Unity's (-x, z, -y)."""
import os, sys, random, colorsys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
from make_props import cyl, lathe, done as _done

TAU = math.tau
FEW = {"MountainBike": .42, "BunkBed": .55, "Radiator": .5, "KitchenUnits": .7, "GlowKeyboard": .6, "SmallPlant": .5}


def fb(at, size, bevel=.012, rot=(0, 0, 0)): return box(at, size, rot, bevel, 1)
def soft(at, size, bevel=.05, rot=(0, 0, 0)): return box(at, size, rot, bevel, 3)
def at(o, p): o.data.transform(Matrix.Translation(V(p))); return o
def turn(o, deg, axis): o.data.transform(Matrix.Rotation(math.radians(deg), 4, axis)); return o
def pipe(ps, r, seg=7): return tube(ps, [r] * len(ps), seg)
def legs(x, y, h, r=.022, yc=0): return [cyl((s * x, yc + t * y, 0), (s * x, yc + t * y, h), r, seg=8) for s in (1, -1) for t in (1, -1)]
def slab(o, seed=0, amp=.02):
    """Bumps in cloth."""
    for v in o.data.vertices:
        if v.normal.z > .3: v.co.z += amp * noise.noise(v.co * 3.1 + V((seed, 0, 0)))
    return o


def cloth(at, size, cut=14, amp=.03, bevel=.05):
    """A duvet: a soft box with folds."""
    o = box(at, size, bevel=bevel, seg=2); _only(o)
    m = o.modifiers.new("s", "SUBSURF"); m.subdivision_type = "SIMPLE"; m.levels = 3; bpy.ops.object.modifier_apply(modifier="s")
    for v in o.data.vertices:
        p = v.co; q = noise.noise(V((p.x * 2.3, p.y * 1.7, .3))) + .5 * noise.noise(V((p.x * 6, p.y * 4, 1.3)))
        v.co = p + v.normal * amp * q
    thin(o, 900); return o


from kit import _only


def done(name, parts, paint=None, ao=.45, dist=.25, sharp=True):
    """parts: material -> list of pieces."""
    out = [join(flat(o), m + "_" + name) for m, o in parts.items() if o]
    if name in FEW:
        for o in out:
            if len(o.data.polygons) > 60: thin(o, int(sum(len(p.vertices) - 2 for p in o.data.polygons) * FEW[name]))
    paint = dict(paint or {}); paint.setdefault("FanGlow_" + name, lambda p, n: colorsys.hsv_to_rgb((p.x * 2.1 + p.y * 1.3 + p.z * 1.7) % 1, .75, 1))
    _done(name, out, paint, ao=ao, dist=dist, sharp=sharp)


# ------------------------------------------------------------------ bedrooms
def Bed(name="Bed", wide=1.5):
    reset(); L = 2.05
    done(name, {"Wood": [fb((0, -.03, .48), (wide + .1, .06, .96), .02)] + [fb((s * (wide / 2 + .03), -L / 2, .22), (.05, L, .20)) for s in (1, -1)] + [fb((0, -L, .24), (wide + .1, .05, .34), .02)] + legs(wide / 2, L / 2 - .05, .14, .03, -L / 2),
                "White": [soft((0, -L / 2, .38), (wide, L - .08, .22), .06)] + [soft((x, -.30, .56), (.62, .40, .15), .065, (-8, 0, x * 5)) for x in ((-.36, .36) if wide > 1.2 else (0,))],
                "Bedding": [cloth((0, -1.27, .47), (wide + .14, 1.46, .16)), soft((0, -.62, .545), (wide + .10, .26, .07), .03)]}, sharp=False)


def BedSingle(): Bed("BedSingle", .95)


def BunkBed():
    reset(); L, w = 2.0, .95; W = []; M = []; B = []
    for z in (.36, 1.42):
        W += [fb((s * w / 2, -L / 2, z - .06), (.05, L, .16)) for s in (1, -1)] + [fb((0, y, z - .02 + .1), (w, .05, .34)) for y in (-.03, -L + .03)]
        M += [soft((0, -L / 2, z + .06), (w - .08, L - .12, .15), .05), soft((0, -.28, z + .18), (.55, .34, .12), .05)]; B += [cloth((0, -1.25, z + .13), (w, 1.35, .12), amp=.02)]
    W += [fb((s * w / 2, y, .98), (.07, .07, 1.96)) for s in (1, -1) for y in (-.03, -L + .03)] + [fb((s * w / 2, -L * .62, 1.74), (.03, L * .7, .09)) for s in (1, -1)]
    W += [pipe([(w / 2 + .03, y, .2), (w / 2 + .03, y, 1.75)], .022) for y in (-1.42, -1.78)] + [pipe([(w / 2 + .03, -1.42, z), (w / 2 + .03, -1.78, z)], .018) for z in (.35, .65, .95, 1.25)]
    done("BunkBed", {"Wood": W, "White": M, "Bedding": B}, sharp=False)


def Wardrobe():
    reset(); w, h, d = 1.0, 2.0, .58
    done("Wardrobe", {"Desk": [fb((0, -d / 2, h / 2), (w, d, h), .01)] + [fb((s * w / 4, -d - .012, h / 2 + .03), (w / 2 - .014, .024, h - .12), .006) for s in (1, -1)] + [fb((0, -d / 2 - .01, h + .012), (w + .04, d + .05, .03), .008)],
                     "Metal": [pipe([(s * .05, -d - .045, .85), (s * .05, -d - .045, 1.15)], .009) for s in (1, -1)]})


def Nightstand():
    reset()
    done("Nightstand", {"Wood": [fb((0, -.2, .27), (.44, .38, .42)), fb((0, -.2, .49), (.48, .42, .03))] + legs(.18, .15, .08, .018, -.2), "Desk": [fb((0, -.395, z), (.39, .02, .17), .008) for z in (.17, .36)],
                       "Metal": [cyl((0, -.40, z), (0, -.43, z), .014, seg=8) for z in (.17, .36)]})


def Dresser():
    reset()
    done("Dresser", {"Desk": [fb((0, -.23, .42), (1.1, .44, .72)), fb((0, -.23, .795), (1.16, .48, .035))] + legs(.48, .17, .08, .022, -.23), "Wood": [fb((s * .27, -.455, .18 + i * .23), (.50, .02, .205), .008) for s in (1, -1) for i in range(3)],
                    "Metal": [pipe([(s * .27 - .06, -.485, .18 + i * .23), (s * .27 + .06, -.485, .18 + i * .23)], .008, 6) for s in (1, -1) for i in range(3)]})


# ------------------------------------------------------------------ living
def HomeSofa():
    reset()
    c = [soft((x, -.47, .36), (.80, .74, .20), .06) for x in (-.41, .41)] + [soft((x, -.15, .66), (.80, .22, .50), .08, (-10, 0, 0)) for x in (-.41, .41)] + [soft((s * .94, -.44, .38), (.20, .86, .50), .08) for s in (1, -1)] + [soft((0, -.06, .48), (1.9, .10, .72), .04)]
    done("HomeSofa", {"Couch": [slab(o, i, .015) for i, o in enumerate(c)] + [fb((0, -.44, .19), (1.8, .80, .16), .02)], "Wood": legs(.85, .33, .12, .025, -.44), "Orange": [soft((-.55, -.28, .60), (.38, .13, .36), .055, (-24, 8, 14))]}, sharp=False)


def Armchair():
    reset()
    done("Armchair", {"Couch": [soft((0, -.45, .36), (.60, .66, .20), .06), soft((0, -.13, .68), (.60, .20, .60), .08, (-10, 0, 0)), soft((0, -.42, .20), (.84, .76, .18), .03)] + [soft((s * .39, -.42, .40), (.18, .80, .46), .075) for s in (1, -1)], "Wood": legs(.34, .30, .12, .022, -.42)}, sharp=False)


def CoffeeTable():
    reset()
    done("CoffeeTable", {"Desk": [soft((0, 0, .385), (1.05, .56, .035), .015)], "Wood": legs(.45, .21, .37, .02) + [fb((0, 0, .14), (.92, .44, .02))], "White": [lathe([(.0, .403), (.028, .403), (.036, .47), (.033, .47), (.026, .41), (0, .41)], 12)], "Red": [fb((.26, .06, .415), (.16, .23, .022), .003, (0, 0, 12))], "Trim": [fb((.27, .05, .435), (.15, .22, .018), .003, (0, 0, -6))]})


def TvStand():
    """With the telly on it. The picture is its own part (TvScreen)."""
    reset()
    done("TvStand", {"Wood": [fb((0, -.2, .42), (1.5, .40, .035)), fb((0, -.2, .10), (1.5, .40, .03)), fb((0, -.02, .26), (1.46, .02, .30))] + [fb((x, -.2, .26), (.03, .38, .30)) for x in (-.735, -.25, .25, .735)] + legs(.68, .15, .09, .02, -.2),
                    "Black": [fb((0, -.17, .87), (1.24, .045, .72), .012), fb((0, -.18, .47), (.12, .05, .12)), fb((0, -.2, .444), (.46, .22, .014), .004), fb((.0, -.22, .16), (.34, .26, .07), .01), fb((-.49, -.22, .15), (.30, .22, .05), .01)],
                    "TvScreen": [fb((0, -.195, .872), (1.20, .004, .672), .0)], "NeonBlue": [fb((.12, -.353, .16), (.02, .004, .008), 0)]})


def FloorLamp():
    reset()
    done("FloorLamp", {"Metal": [cyl((0, 0, 0), (0, 0, .025), .14, seg=18), pipe([(0, 0, .02), (0, 0, 1.38)], .012)], "Light": [lathe([(.17, 1.28), (.12, 1.56)], 18), at(lathe([(0, 0), (.119, 0)], 18), (0, 0, 1.555))]})


def TableLamp():
    """A cylinder with a warm light in it."""
    reset()
    done("TableLamp", {"Light": [cyl((0, 0, .03), (0, 0, .27), .062, seg=18, bevel=.008)], "Black": [cyl((0, 0, 0), (0, 0, .032), .066, seg=18), cyl((0, 0, .27), (0, 0, .285), .064, seg=18)]}, ao=0)


def HousePlant():
    reset(); rng = random.Random(4); L = []
    for i in range(13):
        a = i * 2.4; r = .12 + rng.random() * .22; h = .55 + rng.random() * .35
        L += [tube([(0, 0, .28), (r * .4 * math.cos(a), r * .4 * math.sin(a), h * .8), (r * math.cos(a), r * math.sin(a), h)], [.006, .006, .004], 4)]
        o = box((0, .13, 0), (.13, .28, .006), bevel=.0, seg=1); o.data.transform(Matrix.Diagonal((1, 1, 1, 1)))
        for v in o.data.vertices: v.co.x *= .35 if v.co.y > .2 else 1; v.co.z -= max(0, v.co.y) * .25
        turn(o, math.degrees(a) - 90, "Z"); at(o, (r * math.cos(a) * .9, r * math.sin(a) * .9, h)); L.append(o)
    done("HousePlant", {"White": [lathe([(0, 0), (.12, 0), (.155, .28), (.135, .28), (.13, .25), (0, .25)], 18)], "Leaf": L})


def SmallPlant():
    reset(); L = []
    for i in range(11):
        a = i * 2.4; o = tube([(0, 0, .07), (.03 * math.cos(a), .03 * math.sin(a), .13), (.065 * math.cos(a), .065 * math.sin(a), .15 + i % 3 * .02)], [.007, .012, .002], 4); L.append(o)
    done("SmallPlant", {"PaintWhite": [lathe([(0, 0), (.036, 0), (.045, .075), (.038, .075), (0, .06)], 14)], "Leaf": L})


def WallPicture():
    """Hangs with its back on y = 0; the picture itself (Canvas) can be recoloured. .5 x .7, origin in the middle."""
    reset()
    done("WallPicture", {"Black": [fb((s * .235, -.015, 0), (.03, .03, .70), .003) for s in (1, -1)] + [fb((0, -.015, s * .335), (.50, .03, .03), .003) for s in (1, -1)], "White": [fb((0, -.008, 0), (.45, .012, .65), 0)], "Canvas": [fb((0, -.016, 0), (.36, .006, .54), 0)]}, ao=.2)


def Radiator():
    reset()
    done("Radiator", {"PaintWhite": [soft((-.50 + i * .072, -.07, .36), (.058, .075, .52), .02) for i in range(15)] + [fb((0, -.07, .63), (1.1, .09, .015), .004)] + [pipe([(-.56, -.07, 0), (-.56, -.07, .15), (-.5, -.07, .15)], .012)], "Metal": [cyl((-.56, -.07, .10), (-.56, -.07, .17), .024, seg=10)]})


def Curtain():
    """One side of a window, 1 m wide and 2.3 m long, on a rail; hangs from its top."""
    reset(); bm = bmesh.new(); n = 44; H = 2.3; rows = [0, -.08, -.5, -1.2, -1.9, -H]
    g = [[bm.verts.new((-.5 + i / n, -.07 + (.028 + .012 * r) * math.sin(i / n * TAU * 7), z)) for i in range(n + 1)] for r, z in enumerate(rows)]
    for a, b in zip(g, g[1:]):
        for i in range(n): bm.faces.new((a[i], a[i + 1], b[i + 1], b[i]))
    geom = bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=.006); me = bpy.data.meshes.new("c"); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new("c", me); bpy.context.collection.objects.link(o)
    done("Curtain", {"Drape": [o], "Metal": [pipe([(-.55, -.07, -.03), (.55, -.07, -.03)], .013, 8)] + [turn(ring((0, 0, 0), .026, .005, a=10, b=4), 90, "Y") for _ in range(0)]}, ao=.6, sharp=False)


# ------------------------------------------------------------------ kitchen and bathroom
def KitchenUnits():
    """2.4 m: sink on the right hand, oven in the middle, a cupboard; and what hangs over it."""
    reset(); B = [fb((0, -.29, .45), (2.4, .56, .74)), fb((0, -.32, .05), (2.36, .46, .10))]; F = []; M = []
    for x, w in ((-.98, .42), (-.55, .42), (.98, .42), (.55, .42)): F += [fb((x, -.58, .45), (w - .01, .024, .70), .006)]; M += [pipe([(x - .1, -.605, .74), (x + .1, -.605, .74)], .007, 6)]
    for x in (-.90, -.45, .45, .90): F += [fb((x, -.175, 1.72), (.44, .35, .62), .006)]; M += [pipe([(x - .08, -.362, 1.46), (x + .08, -.362, 1.46)], .007, 6)]
    oven = [fb((0, -.58, .42), (.58, .03, .50), .008), fb((0, -.55, .845), (.56, .50, .012), .004), fb((0, -.2, 1.50), (.58, .38, .08), .01), fb((0, -.12, 1.80), (.24, .22, .55), .01)]
    M += [pipe([(-.22, -.625, .62), (.22, -.625, .62)], .011)] + [ring((x, y, .853), .07 + .02 * (y < -.3), .004, a=20, b=4) for x in (-.14, .14) for y in (-.42, -.18)] + [cyl((-.2 + i * .1, -.59, .74), (-.2 + i * .1, -.62, .74), .018, seg=10) for i in range(5)]
    M += [pipe([(-.80, -.08, .86), (-.80, -.08, 1.12), (-.80, -.14, 1.16), (-.80, -.24, 1.12), (-.80, -.24, 1.09)], .013, 8), fb((-.80, -.31, .853), (.52, .38, .012), .004)]
    done("KitchenUnits", {"PaintWhite": B, "KitchenDoor": F, "Metal": M, "Black": oven + [fb((-.80, -.31, .861), (.44, .30, .006), 0)], "Counter": [soft((0, -.30, .84), (2.42, .62, .035), .008)], "Red": [lathe([(0, 0), (.07, 0), (.075, .10), (.05, .13), (0, .135)], 14)] and [at(lathe([(0, 0), (.07, 0), (.075, .10), (.05, .13), (0, .135)], 14), (.14, -.18, .858))]}, dist=.2)


def Fridge():
    reset()
    done("Fridge", {"PaintWhite": [soft((0, -.31, .86), (.62, .58, 1.70), .02), soft((0, -.625, .58), (.60, .045, 1.05), .018), soft((0, -.625, 1.41), (.60, .045, .56), .018)], "Metal": [pipe([(.25, -.665, z0), (.25, -.665, z1)], .012) for z0, z1 in ((.75, 1.05), (1.18, 1.42))], "Red": [fb((-.1, -.65, 1.5), (.07, .006, .05), .002, (0, 10, 0))], "Yellow": [fb((-.02, -.65, 1.32), (.09, .004, .11), 0, (0, -7, 0))], "NeonBlue": [fb((-.17, -.65, 1.36), (.04, .008, .04), .002, (0, 30, 0))]})


def KitchenTable():
    reset()
    done("KitchenTable", {"Desk": [soft((0, 0, .72), (1.25, .78, .035), .012)], "PaintWhite": [fb((s * .55, t * .32, .35), (.06, .06, .70), .01) for s in (1, -1) for t in (1, -1)] + [fb((0, t * .32, .65), (1.06, .025, .09), .004) for t in (1, -1)],
                         "Banana": [tube([(-.08 + .02 * i, -.05, .78), (0 + .02 * i, -.09, .765), (.08 + .02 * i, -.05, .79)], [.008, .018, .006], 6) for i in (-1, 0, 1)], "White": [lathe([(0, .738), (.10, .738), (.16, .79), (.15, .79), (.09, .75), (0, .75)], 20)]})


def KitchenChair():
    reset()
    done("KitchenChair", {"PaintWhite": [soft((0, 0, .44), (.40, .40, .035), .014)] + legs(.16, .16, .43, .017) + [pipe([(s * .16, .16, .44), (s * .15, .21, .86)], .015) for s in (1, -1)] + [soft((0, .20, .80), (.36, .025, .13), .01, (-6, 0, 0)), soft((0, .185, .62), (.33, .02, .06), .008, (-6, 0, 0))]})


def Bathtub():
    reset(); bm = bmesh.new(); n = 32
    def loop(rx, ry, z, k=4):
        r = []
        for i in range(n):
            a = TAU * i / n; c, s = math.cos(a), math.sin(a); q = (abs(c) ** k + abs(s) ** k) ** (-1 / k); r.append(bm.verts.new((rx * c * q, -.38 + ry * s * q, z)))
        return r
    L = [loop(.80, .34, 0, 8), loop(.84, .375, .52, 8), loop(.84, .375, .56, 8), loop(.74, .28, .56), loop(.70, .25, .38), loop(.60, .20, .14), loop(.4, .1, .12)]
    for a, b in zip(L, L[1:]):
        for i in range(n): bm.faces.new((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]))
    bm.faces.new(L[-1]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); me = bpy.data.meshes.new("t"); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new("t", me); bpy.context.collection.objects.link(o)
    done("Bathtub", {"PaintWhite": [o], "Metal": [pipe([(.76, -.38, .56), (.76, -.38, .70), (.62, -.38, .70), (.60, -.38, .66)], .016, 8)] + [cyl((.77, -.38 + s * .09, .56), (.77, -.38 + s * .09, .62), .02, seg=10) for s in (1, -1)] + [pipe([(.80, -.10, .5), (.80, -.06, 1.7), (.60, -.10, 1.78)], .012), cyl((.60, -.10, 1.78), (.585, -.105, 1.74), .02, .06, 14)], "WaterStill": [fb((0, -.38, .40), (1.38, .48, .006), 0)], "Yellow": [at(ball((0, 0, 0), .045) if "ball" in globals() else lathe([(0, 0), (.045, .04), (0, .08)], 10), (-.3, -.42, .43)), at(ball((0, 0, 0), .026) if "ball" in globals() else lathe([(0, 0), (.026, .025), (0, .05)], 10), (-.27, -.44, .48))]}, sharp=False)


def Basin():
    reset()
    done("Basin", {"PaintWhite": [lathe([(.12, 0), (.10, .10), (.08, .60), (.12, .68)], 16), lathe([(.10, .66), (.24, .72), (.28, .80), (.26, .81), (.20, .74), (0, .71)], 24)], "Metal": [pipe([(0, .20, .80), (0, .20, .92), (0, .08, .93), (0, .07, .90)], .014, 8), cyl((0, .22, .92), (0, .22, .96), .012, seg=8)], "BathMirror": [fb((0, .245, 1.42), (.52, .012, .72), .004)], "Light": [soft((0, .235, 1.86), (.40, .05, .05), .015)]})
    # (its back is at y = .25)


def Washer():
    reset()
    done("Washer", {"PaintWhite": [soft((0, -.29, .425), (.60, .56, .85), .015), fb((-.13, -.575, .77), (.24, .012, .10), .004)], "Black": [turn(cyl((0, 0, -.005), (0, 0, .012), .165, seg=24), 90, "X")] and [at(turn(cyl((0, 0, -.005), (0, 0, .012), .165, seg=24), 90, "X"), (0, -.578, .42))], "Metal": [at(turn(ring((0, 0, 0), .185, .024, a=24, b=6), 90, "X"), (0, -.58, .42)), at(turn(cyl((0, 0, 0), (0, 0, .03), .035, seg=14), 90, "X"), (.18, -.57, .77))], "NeonGreen": [fb((.06, -.577, .77), (.05, .004, .02), 0)]})


# ------------------------------------------------------------------ desks, screens
def GamerDesk():
    """A wooden top with a wavy front edge. 1.5 x .7, .72 high."""
    reset(); bm = bmesh.new(); n = 30; up, dn = [], []
    for z, l in ((.74, up), (.70, dn)):
        l += [bm.verts.new((-.75 + 1.5 * i / n, -.66 - .035 * math.sin(i * .62) - .02 * math.sin(i * 1.31 + 1), z)) for i in range(n + 1)] + [bm.verts.new((.75, 0, z)), bm.verts.new((-.75, 0, z))]
    bm.faces.new(up); bm.faces.new(dn[::-1])
    for i in range(len(up)): j = (i + 1) % len(up); bm.faces.new((up[i], dn[i], dn[j], up[j]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); me = bpy.data.meshes.new("d"); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new("d", me); bpy.context.collection.objects.link(o)
    done("GamerDesk", {"Desk": [o], "Black": [fb((s * .66, y, .35), (.05, .05, .70), .006) for s in (1, -1) for y in (-.08, -.58)] + [fb((s * .66, -.33, .67), (.05, .50, .04), .006) for s in (1, -1)] + [fb((0, -.05, .55), (1.3, .03, .08), .006)] + [fb((.05, -.46, .7435), (.80, .32, .004), .001)]})


def CurvedMonitor():
    """Stands on a desk: foot on its origin."""
    reset(); bm = bmesh.new(); n = 14; R = 1.1; W = .92
    def arc(y, z): return [bm.verts.new((R * math.sin(a), y + R - R * math.cos(a) - R * (1 - math.cos(W / 2 / R)), z)) for a in [(-.5 + i / n) * W / R for i in range(n + 1)]]
    a, b = arc(-.05, .14), arc(-.05, .52)
    for i in range(n): bm.faces.new((a[i], a[i + 1], b[i + 1], b[i]))
    me = bpy.data.meshes.new("s"); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new("s", me); bpy.context.collection.objects.link(o)
    for v in o.data.vertices: v.co.y = -.05 - (v.co.y + .05)
    back = []
    for i in range(n):
        x0, x1 = -W / 2 + W * i / n, -W / 2 + W * (i + 1) / n; a0 = (x0 + x1) / 2 / R; y = -.05 + R * (1 - math.cos(W / 2 / R)) - R * (1 - math.cos(a0)) + .016
        back.append(box((R * math.sin(a0), y, .33), (W / n * 1.04, .024, .41), (0, 0, -math.degrees(a0)), 0, 1))
    done("CurvedMonitor", {"PcScreen": [o], "Black": back + [fb((0, .102, .20), (.09, .05, .38), .01), fb((0, .04, .012), (.34, .22, .018), .006)]}, ao=.2)


def PcTower():
    """A glass side with fans in all colours."""
    reset()
    fans = [at(turn(ring((0, 0, 0), .058, .006, a=18, b=5), 90, "Y"), (-.112, y, z)) for y, z in ((-.12, .36), (-.27, .36), (-.12, .20), (-.27, .20))] + [at(turn(ring((0, 0, 0), .058, .006, a=18, b=5), 90, "X"), (0, -.424, z)) for z in (.12, .26, .40)]
    blades = [box((-.110, y, z), (.004, .10, .014), (a, 0, 0), 0) for y, z in ((-.12, .36), (-.27, .36), (-.12, .20), (-.27, .20)) for a in (0, 60, 120)]
    done("PcTower", {"Black": [fb((.0, -.20, .015), (.22, .44, .03), .004), fb((0, -.20, .475), (.22, .44, .02), .004), fb((.105, -.20, .245), (.01, .44, .45), .003), fb((0, .012, .245), (.22, .012, .45), .003), fb((0, -.415, .245), (.21, .01, .45), .003), fb((.02, -.20, .28), (.10, .26, .03), .004)] + blades, "FanGlow": fans, "Glass": [fb((-.112, -.20, .245), (.006, .43, .44), 0)]}, ao=.2)


def GlowKeyboard():
    """Light keys, light of all colours under them; with a mouse beside it."""
    reset(); K = [fb((-.165 + c * .0236 + (r % 2) * .004, -.045 + r * .024, .024), (.020, .020, .010), .003) for r in range(5) for c in range(15)]
    done("GlowKeyboard", {"PaintWhite": K + [soft((.30, -.01, .016), (.058, .10, .032), .014)], "FanGlow": [fb((0, .003, .017), (.372, .128, .006), 0)], "White": [fb((0, .003, .009), (.385, .140, .014), .005)]}, ao=.25)


def OfficeChair():
    """Light grey mesh."""
    reset(); bars = [cyl((0, 0, .06), (.30 * math.cos(a), .30 * math.sin(a), .045), .022, .014, 8) for a in [TAU * i / 5 + .3 for i in range(5)]]; w = [cyl((.30 * math.cos(a) - .015 * math.sin(a), .30 * math.sin(a) + .015 * math.cos(a), .028), (.30 * math.cos(a) + .015 * math.sin(a), .30 * math.sin(a) - .015 * math.cos(a), .028), .028, seg=10) for a in [TAU * i / 5 + .3 for i in range(5)]]
    frame = [pipe([(s * .21, .20, .60), (s * .23, .25, .84), (s * .17, .27, 1.10)], .014) for s in (1, -1)] + [pipe([(-.17, .27, 1.10), (.17, .27, 1.10)], .014), pipe([(-.21, .20, .60), (.21, .20, .60)], .014), pipe([(0, .05, .43), (0, .24, .47), (0, .27, .72)], .02)] + [pipe([(s * .24, .05, .46), (s * .29, .04, .62), (s * .29, -.16, .63)], .014) for s in (1, -1)]
    done("OfficeChair", {"Limb": [soft((0, -.02, .47), (.48, .46, .07), .03)], "Mesh": [fb((0, .245, .84), (.40, .012, .50), .004, (-7, 0, 0))], "White": frame, "Metal": [cyl((0, 0, .06), (0, 0, .44), .025, seg=10)] + bars, "Black": w + [soft((s * .29, -.07, .645), (.05, .22, .025), .01) for s in (1, -1)]}, sharp=False)


def CubeShelf():
    """Low, three cubes, with cables and small things in it."""
    reset(); rng = random.Random(3)
    done("CubeShelf", {"White": [fb((0, -.17, z), (1.08, .34, .025), .004) for z in (.02, .38)] + [fb((x, -.17, .20), (.025, .33, .36), .004) for x in (-.527, -.18, .18, .527)] + [fb((0, -.01, .20), (1.06, .012, .36), 0)], "Black": [pipe([(-.45 + .012 * i + .1 * math.sin(i * 1.9), -.2 + .06 * math.cos(i * 2.3), .05 + .008 * i) for i in range(18)], .006, 5), fb((.35, -.16, .11), (.22, .18, .15), .01)], "Red": [fb((0, -.17, .10), (.24, .22, .13), .004)], "Blue": [fb((0, -.17, .20), (.22, .20, .06), .004)]})


def Tumbler():
    reset(); done("Tumbler", {"Black": [lathe([(0, 0), (.032, 0), (.042, .17), (.044, .18), (0, .185)], 16)], "Metal": [pipe([(.012, 0, .18), (.02, 0, .25)], .004, 6)]}, ao=.1)


def ShoeBox():
    reset(); done("ShoeBox", {"Red": [fb((0, 0, .055), (.33, .20, .11), .002), fb((0, 0, .112), (.34, .21, .03), .002)], "White": [fb((.10, -.1055, .112), (.08, .003, .02), 0)]}, ao=.2)


# ------------------------------------------------------------------ sport
def DumbbellRack():
    reset(); D = []; H = []
    for r, z in ((0, .22), (1, .52)):
        for i in range(5):
            x = -.42 + i * .21; s = .045 + .006 * (4 - i) + .01 * (1 - r); D += [cyl((x, -.25 + k, z + .05), (x, -.25 + k + (.05 if k > 0 else -.05), z + .05), s, seg=6) for k in (.055, -.055)]; H += [cyl((x, -.31, z + .05), (x, -.19, z + .05), .013, seg=8)]
    done("DumbbellRack", {"Black": D, "Metal": H + [fb((0, y, z), (1.1, .03, .025), .004) for y, z in ((-.31, .19), (-.19, .19), (-.31, .49), (-.19, .49))] + [pipe([(s * .54, -.38, 0), (s * .54, -.16, .62)], .018) for s in (1, -1)] + [pipe([(s * .54, -.12, 0), (s * .54, -.25, .35)], .016) for s in (1, -1)]})


def WeightBench():
    """With a bar on it. 1.6 m long, head at +Y."""
    reset(); disc = lambda x, r: [cyl((x, .42, 1.0), (x + .035 * (1 if x > 0 else -1), .42, 1.0), r, seg=22, bevel=.006)]
    done("WeightBench", {"Black": [soft((0, -.10, .42), (.28, 1.15, .07), .025)] + disc(.62, .19) + disc(-.62, .19) + disc(.67, .14) + disc(-.67, .14), "Red": [pipe([(s * .42, .46, 0), (s * .42, .46, 1.0)], .024) for s in (1, -1)] + [pipe([(-.42, .46, .25), (.42, .46, .25)], .02), pipe([(0, -.55, 0), (0, -.55, .38)], .024), pipe([(0, -.55, .20), (0, .46, .25)], .024), pipe([(-.22, -.55, .02), (.22, -.55, .02)], .024)], "Metal": [cyl((-.85, .42, 1.0), (.85, .42, 1.0), .013, seg=10)]})


def Treadmill():
    reset()
    done("Treadmill", {"Black": [fb((0, 0, .14), (.46, 1.35, .03), .004), soft((0, -.62, .17), (.66, .30, .16), .04), soft((0, -.68, 1.12), (.62, .10, .28), .03, (28, 0, 0))], "Metal": [fb((s * .29, .05, .12), (.09, 1.42, .07), .01) for s in (1, -1)] + [pipe([(s * .30, -.60, .15), (s * .30, -.70, 1.05), (s * .30, -.35, 1.0)], .024) for s in (1, -1)], "NeonGreen": [box((0, -.625, 1.15), (.34, .004, .12), (28, 0, 0), 0)]})


def MountainBike():
    """Stands on its origin, nose = -Y. 1.7 m long."""
    reset(); W = []; S = []; F = []
    for y in (-.54, .52):
        W += [at(turn(ring((0, 0, 0), .325, .026, a=30, b=7), 90, "Y"), (0, y, .35))]; S += [at(turn(ring((0, 0, 0), .295, .010, a=30, b=4), 90, "Y"), (0, y, .35)), cyl((-.045, y, .35), (.045, y, .35), .024, seg=10), cyl((-.028, y, .35), (-.024, y, .35), .08, seg=18)]
        S += [pipe([(.02 * (-1) ** i, y, .35), (0, y + .29 * math.cos(a), .35 + .29 * math.sin(a))], .0025, 4) for i, a in enumerate([TAU * k / 14 for k in range(14)])]
    bb, seat, head, rear = (0, .10, .32), (0, .24, .72), (0, -.34, .78), (0, .52, .35)
    F += [pipe([bb, seat], .019), pipe([seat, head], .019), pipe([(0, -.36, .70), bb], .025), pipe([(0, -.325, .84), (0, -.38, .66)], .026)] + [pipe([(s * .015, *a[1:]), (s * .05, *rear[1:])], .010) for s in (1, -1) for a in (bb, seat)]
    fork = [pipe([(s * .055, -.385, .62), (s * .055, -.54, .35)], .016) for s in (1, -1)] + [fb((0, -.385, .63), (.15, .04, .03), .008), pipe([(0, -.325, .84), (0, -.31, .90)], .018), pipe([(0, -.31, .90), (0, -.37, .92)], .02), pipe([(-.36, -.33, .94), (-.12, -.37, .92), (.12, -.37, .92), (.36, -.33, .94)], .013)]
    done("MountainBike", {"Rubber": W + [pipe([(s * .24, -.35, .932), (s * .37, -.33, .94)], .019) for s in (1, -1)], "Metal": S + fork[:2] + [cyl((-.05, .10, .32), (-.056, .10, .32), .09, seg=20), pipe([(-.07, .10, .32), (-.075, .02, .18)], .011), pipe([(.06, .10, .32), (.07, .18, .46)], .011), pipe([seat, (0, .275, .84)], .013)], "Black": F + fork[2:] + [soft((0, .29, .865), (.13, .26, .05), .022), fb((-.115, .02, .18), (.09, .07, .02), .005), fb((.11, .18, .46), (.09, .07, .02), .005)]}, ao=.2)


# ------------------------------------------------------------------ fun, work
def PoolTable():
    reset(); rng = random.Random(9); cols = ["Yellow", "Blue", "Red", "Purple", "Orange", "Green", "White", "Black"]; P = {}
    for i, c in enumerate(cols): P[c] = [at(lathe([(0, 0), (.02, .006), (.028, .028), (.02, .05), (0, .056)], 10), ((-.35 + rng.random() * .7), (-.7 + rng.random() * 1.4), .795))]
    P["Wood"] = [fb((s * .60, 0, .77), (.14, 2.24, .13), .02) for s in (1, -1)] + [fb((0, s * 1.06, .77), (1.1, .14, .13), .02) for s in (1, -1)] + [fb((s * .48, t * .88, .33), (.15, .15, .66), .02) for s in (1, -1) for t in (1, -1)] + [fb((0, 0, .66), (1.15, 2.08, .16), .02)]
    P["Felt"] = [fb((0, 0, .775), (1.08, 2.0, .03), 0)] + [fb((s * .52, t * .5, .80), (.03, .86, .04), .006) for s in (1, -1) for t in (1, -1)] + [fb((0, s * .98, .80), (.90, .03, .04), .006) for s in (1, -1)]
    P["Black"] += [cyl((s * .53, y, .838), (s * .53, y, .841), .055, seg=14) for s in (1, -1) for y in (-.98, 0, .98)]
    done("PoolTable", P)


def FilingCabinet():
    reset()
    done("FilingCabinet", {"Gunmetal": [fb((0, -.27, .66), (.46, .52, 1.32), .008)] + [fb((0, -.54, .18 + i * .32), (.43, .02, .30), .006) for i in range(4)], "Metal": [pipe([(-.06, -.565, .23 + i * .32), (.06, -.565, .23 + i * .32)], .008, 6) for i in range(4)], "White": [fb((0, -.552, .29 + i * .32), (.10, .003, .035), 0) for i in range(4)]})


def OfficeDesk():
    reset()
    done("OfficeDesk", {"Desk": [soft((0, -.35, .72), (1.45, .70, .03), .008)], "Metal": [fb((s * .68, -.35, .35), (.04, .60, .70), .006) for s in (1, -1)] + [fb((0, -.05, .48), (1.32, .02, .34), .004)], "White": [fb((.42, -.40, .74), (.21, .30, .012), 0, (0, 0, 8)), fb((.45, -.35, .752), (.21, .30, .010), 0, (0, 0, -5))], "PaintWhite": [fb((.44, -.35, .54), (.40, .58, .32), .01)], "Black": [fb((-.12, -.20, 1.00), (.56, .03, .34), .006), fb((-.12, -.19, .80), (.06, .03, .14)), fb((-.12, -.19, .742), (.24, .16, .012), .003), fb((-.12, -.48, .745), (.40, .13, .016), .004)], "PcScreen": [fb((-.12, -.2165, 1.00), (.53, .003, .31), 0)]})


def WaterCooler():
    reset()
    done("WaterCooler", {"PaintWhite": [soft((0, -.17, .46), (.32, .32, .92), .02)], "Glass": [at(lathe([(.05, 0), (.13, .06), (.135, .32), (.10, .36), (0, .365)], 18), (0, -.17, .92))], "Blue": [fb((-.05, -.34, .70), (.03, .03, .05), .004)], "Red": [fb((.05, -.34, .70), (.03, .03, .05), .004)], "Black": [fb((0, -.335, .56), (.20, .03, .02), .003)]})


ALL = [Bed, BedSingle, BunkBed, Wardrobe, Nightstand, Dresser, HomeSofa, Armchair, CoffeeTable, TvStand, FloorLamp, TableLamp, HousePlant, SmallPlant, WallPicture, Radiator, Curtain, KitchenUnits, Fridge, KitchenTable, KitchenChair,
       Bathtub, Basin, Washer, GamerDesk, CurvedMonitor, PcTower, GlowKeyboard, OfficeChair, CubeShelf, Tumbler, ShoeBox, DumbbellRack, WeightBench, Treadmill, MountainBike, PoolTable, FilingCabinet, OfficeDesk, WaterCooler]
if __name__ == "__main__":
    want = sys.argv[1:]
    for f in ALL:
        if not want or f.__name__ in want: f()

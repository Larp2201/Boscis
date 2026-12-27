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
    f = lambda i: -.66 - .035 * math.sin(i * .62) - .02 * math.sin(i * 1.31 + 1)
    for z, l in ((.74, up), (.70, dn)): l += [(bm.verts.new((-.75 + 1.5 * i / n, 0, z)), bm.verts.new((-.75 + 1.5 * i / n, f(i), z))) for i in range(n + 1)]
    for i in range(n):
        for (a, b), (c, e) in ((up[i], up[i + 1]), (dn[i], dn[i + 1]), ((up[i][0], dn[i][0]), (up[i + 1][0], dn[i + 1][0])), ((up[i][1], dn[i][1]), (up[i + 1][1], dn[i + 1][1]))): bm.faces.new((a, b, e, c))
    for i in (0, n): bm.faces.new((up[i][0], up[i][1], dn[i][1], dn[i][0]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); me = bpy.data.meshes.new("d"); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new("d", me); bpy.context.collection.objects.link(o)
    done("GamerDesk", {"Desk": [o], "Black": [fb((s * .66, -.30, .36), (.055, .085, .68), .006) for s in (1, -1)] + [fb((s * .66, -.33, .02), (.07, .60, .035), .01) for s in (1, -1)] + [fb((s * .66, -.33, .685), (.06, .54, .03), .006) for s in (1, -1)] + [fb((0, -.05, .55), (1.3, .03, .08), .006)] + [fb((.05, -.46, .7435), (.80, .32, .004), .001)]})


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


def rounded(c, w, r, thick, axis="Y", n=5):
    """The light round a fan: a square with round corners."""
    ps = []
    for k, (sx, sy) in enumerate(((1, 1), (-1, 1), (-1, -1), (1, -1))):
        for i in range(n):
            a = (k + i / (n - 1)) * math.pi / 2; ps.append((sx * (w / 2 - r) + r * math.cos(a), sy * (w / 2 - r) + r * math.sin(a)))
    ps.append(ps[0]); ps.append(ps[1])
    return pipe([(c[0] + u, c[1], c[2] + v) if axis == "Y" else (c[0], c[1] + u, c[2] + v) for u, v in ps], thick, 5)


def WHITE(p, n): return (1, 1, 1)


def PcTower():
    """A glass box lying in the room with its long side: fans with lights that change colour (RgbGlow), and everything in it to be seen."""
    reset(); W, D, H = .46, .29, .44
    def fan(x, z, y): return [box((x, y, z), (.105, .006, .018), (0, a, 0), 0) for a in range(0, 180, 30)] + [cyl((x, y + .004, z), (x, y - .010, z), .019, seg=14)]
    side = [turn(o, 90, "Z") for o in fan(0, 0, 0)]
    for o in side: at(o, (-.196, -.15, .285))
    black = [fb((0, -D / 2, .022), (W, D, .044), .005), fb((0, -D / 2, H - .018), (W, D, .036), .005), fb((-W / 2 + .006, -D / 2, H / 2), (.012, D, H - .06), .002), fb((0, -.006, H / 2), (W, .012, H - .06), .002)]
    black += [fb((s * .17, -d, -.004), (.07, .05, .012), .003) for s in (1, -1) for d in (.05, .24)] + [fb((x, -D / 2, H + .001), (.004, D - .06, .003), 0) for x in [-.20 + .0125 * k for k in range(33)]]
    black += fan(.128, .315, -.055) + fan(.128, .180, -.055) + side + [fb((-.055, -.115, .275), (.075, .11, .14), .006), fb((-.055, -.115, .352), (.085, .12, .014), .004), fb((-.075, -.15, .125), (.27, .12, .036), .005)]
    black += [pipe([(.05 + k * .006, -.05, .345 - k * .004), (.045 + k * .006, -.10, .30), (.055 + k * .004, -.11, .22), (.0 + k * .005, -.13, .145)], .0028, 5) for k in range(6)]
    metal = [fb((-.075, -.028, .245), (.27, .008, .29), .002), fb((-.12, -.034, .335), (.05, .014, .07), .003), fb((-.10, -.036, .175), (.18, .008, .022), .002), fb((.13, -.16, .052), (.17, .20, .008), .002)] + [fb((.055 + .022 * k, -.16, .0575), (.006, .17, .002), 0) for k in range(8)]
    rings = [rounded((.128, -.062, .180), .124, .030, .0032), rounded((.128, -.062, .315), .124, .030, .0032), rounded((-.188, -.15, .285), .124, .030, .0032, "X")]
    done("PcTower", {"Black": black, "Metal": metal, "Rgb0": [rings[0]], "Rgb1": [rings[1]], "Rgb2": [rings[2]],
                     "Rgb3": [fb((.012 + .011 * k, -.045, .285), (.004, .034, .13), 0) for k in range(3)], "RgbDim": [fb((0, -.0135, .235), (W - .03, .003, .37), 0), fb((-.075, -.0325, .245), (.262, .001, .28), 0), fb((.0, -.15, .0455), (W - .04, .24, .002), 0)],
                     "NeonBlue": [fb((-.02, -.2105, .128), (.034, .002, .007), 0), fb((.018, -.2105, .132), (.008, .002, .012), 0)],
                     "Glass": [fb((0, -D + .002, H / 2 + .004), (W - .012, .004, H - .078), 0), fb((W / 2 - .002, -D / 2, H / 2 + .004), (.004, D - .012, H - .078), 0)]},
         {m + "_PcTower": WHITE for m in ("Rgb0", "Rgb1", "Rgb2", "Rgb3", "RgbDim")}, ao=.2)


def GlowKeyboard():
    """Light keys, light of all colours under them (six strips that change colour one after the other); with a mouse beside it."""
    reset(); K = [fb((-.165 + c * .0236 + (r % 2) * .004, -.045 + r * .024, .024), (.020, .020, .010), .003) for r in range(5) for c in range(15)]
    parts = {"PaintWhite": K + [soft((.30, -.01, .016), (.058, .10, .032), .014)], "White": [fb((0, .003, .009), (.385, .140, .014), .005)]}
    for i in range(6): parts["Rgb%d" % i] = [fb((-.155 + .062 * i, .003, .017), (.062, .128, .006), 0)]
    done("GlowKeyboard", parts, {"Rgb%d_GlowKeyboard" % i: WHITE for i in range(6)}, ao=.25)


def OfficeChair():
    """Light grey mesh."""
    reset(); bars = [cyl((0, 0, .06), (.30 * math.cos(a), .30 * math.sin(a), .045), .022, .014, 8) for a in [TAU * i / 5 + .3 for i in range(5)]]; w = [cyl((.30 * math.cos(a) - .015 * math.sin(a), .30 * math.sin(a) + .015 * math.cos(a), .028), (.30 * math.cos(a) + .015 * math.sin(a), .30 * math.sin(a) - .015 * math.cos(a), .028), .028, seg=10) for a in [TAU * i / 5 + .3 for i in range(5)]]
    frame = [pipe([(s * .21, .20, .60), (s * .23, .25, .84), (s * .17, .27, 1.10)], .014) for s in (1, -1)] + [pipe([(-.17, .27, 1.10), (.17, .27, 1.10)], .014), pipe([(-.21, .20, .60), (.21, .20, .60)], .014), pipe([(0, .05, .43), (0, .24, .47), (0, .27, .72)], .02)] + [pipe([(s * .24, .05, .46), (s * .29, .04, .62), (s * .29, -.16, .63)], .014) for s in (1, -1)]
    done("OfficeChair", {"SeatGrey": [soft((0, -.02, .47), (.48, .46, .07), .03)], "Mesh": [fb((0, .245, .84), (.40, .012, .50), .004, (-7, 0, 0))], "White": frame, "Metal": [cyl((0, 0, .06), (0, 0, .44), .025, seg=10)] + bars, "Black": w + [soft((s * .29, -.07, .645), (.05, .22, .025), .01) for s in (1, -1)]}, sharp=False)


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


# ------------------------------------------------------------------ one room, as it is
def loft(rows, cut=22, fold=.10, seed=0):
    """Cloth that hangs: rows of (height, half width, half depth, middle x), folds along it. Its back is flat, at y = 0."""
    bm = bmesh.new(); g = []
    for r, (z, w, d, x) in enumerate(rows):
        g.append([])
        for i in range(cut):
            a = TAU * i / cut; f = 1 + fold * math.sin(a * 5 + seed) + fold * .7 * noise.noise(V((math.cos(a) * 2, math.sin(a) * 2, z * 3 + seed)))
            g[-1].append(bm.verts.new((x + math.cos(a) * w * (1 + (f - 1) * .4), min(0, -d + math.sin(a) * d * f), z)))
    for a, b in zip(g, g[1:]):
        for i in range(cut): j = (i + 1) % cut; bm.faces.new((a[i], a[j], b[j], b[i]))
    bm.faces.new(g[0]); bm.faces.new(g[-1][::-1]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new("l"); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new("l", me); bpy.context.collection.objects.link(o); return o


def BedBlack():
    """A double bed, black all over: a padded headboard, and a duvet that hangs nearly to the floor."""
    reset(); w, L = 1.40, 2.02
    done("BedBlack", {"Black": [soft((0, -.045, .50), (w + .08, .09, .98), .025), fb((0, -L / 2, .16), (w, L - .06, .22), .01)] + [fb((s * w * .27, -.092, .74), (.004, .006, .46), 0) for s in (1, -1)] + legs(w / 2 - .06, L / 2 - .1, .06, .022, -L / 2),
                      "Bedding": [soft((0, -L / 2, .38), (w, L - .05, .24), .05), cloth((0, -1.22, .37), (w + .13, 1.66, .40), amp=.035)] + [soft((x, -.33, .58), (.66, .42, .17), .07, (-14, 3, 3 * x)) for x in (-.35, .35)] + [soft((.36, -.23, .68), (.60, .32, .15), .07, (-42, 0, -5))]}, sharp=False)


def Closet():
    """Brown wood: two doors, two drawers under them, long black handles."""
    reset(); w, h, d = 1.04, 1.86, .55; f = -d - .011
    done("Closet", {"Wood": [fb((0, -d / 2, h / 2), (w, d, h), .008), fb((0, -d / 2 - .012, h + .014), (w + .03, d + .045, .032), .006)] + [fb((s * w / 4, f, 1.21), (w / 2 - .008, .022, 1.22), .004) for s in (1, -1)] + [fb((0, f, z), (w - .008, .022, .255), .004) for z in (.195, .462)],
                    "Black": [fb((0, -d + .001, h / 2), (w - .02, .004, h - .04), 0)] + [fb((s * .055, f - .024, 1.12), (.018, .026, .17), .004) for s in (1, -1)] + [fb((0, f - .024, z), (.17, .026, .018), .004) for z in (.255, .522)]})


def BoxPile():
    """What piles up between a bed and a wardrobe: boxes of boxes, against the wall, .8 wide."""
    reset(); P = {k: [] for k in ("Cardboard", "Red", "White", "Black", "BoxBlue", "BoxLilac", "BoxGreen", "Sock")}
    def b(m, x, y, z, w, d, h, r=0, tip=0): P[m].append(fb((x, y, z + h / 2), (w, d, h), .003, (tip, 0, r)))
    # a big flat white box leaning on the wall, with headphones printed on it (front -Y; the bed is on the right)
    lean = [fb((0, 0, .15), (.30, .055, .30), .004)]; pic = [pipe([(.075 * math.cos(a), -.029, .165 + .085 * math.sin(a)) for a in [math.pi * k / 12 for k in range(13)]], .006, 6)] + [fb((s * .075, -.030, .135), (.034, .006, .07), .003) for s in (1, -1)]
    for o in lean + pic: turn(o, -13, "X"); at(o, (.22, -.09, .20))
    P["White"] += lean; P["Black"] += pic
    b("Black", .20, -.24, 0, .40, .27, .06, 3); b("White", .19, -.25, .06, .37, .26, .065, -2); b("Cardboard", .17, -.23, .125, .33, .23, .05, 4); b("Red", .22, -.25, .175, .28, .19, .085, -6); b("Black", .27, -.23, .26, .23, .17, .075, 9)
    P["Gold"] = [fb((.24, -.318, .30), (.06, .003, .035), 0, (0, 0, 9)), fb((.31, -.307, .295), (.04, .003, .03), 0, (0, 0, 9))]
    P["Sock"] += [slab(soft((.06, -.10, .24), (.22, .16, .14), .05, (0, 10, 12)), 3, .05), slab(soft((-.02, -.12, .15), (.20, .17, .12), .05, (0, 0, -15)), 5, .05)]
    b("Black", .36, -.42, 0, .11, .11, .13, 14); b("Red", .02, -.17, 0, .20, .16, .12, 8)
    b("Cardboard", -.02, -.34, .0, .17, .13, .09, -8); b("White", -.09, -.36, .0, .06, .13, .15, -4)
    for i, (m, h) in enumerate((("White", .19), ("BoxBlue", .21), ("BoxLilac", .17), ("BoxGreen", .19), ("White", .23), ("BoxBlue", .16))): b(m, -.115 - i * .032, -.15 - .01 * (i % 2), 0, .027, .19, h, 0, -4)
    # and one box somebody opened
    b("Cardboard", -.35, -.17, 0, .13, .22, .16, 6); b("Cardboard", -.36, -.32, 0, .10, .08, .10, -12)
    P["Cardboard"] += [fb((-.35, -.295, .165), (.13, .07, .004), 0, (24, 0, 6)), fb((-.35, -.045, .18), (.13, .06, .004), 0, (-60, 0, 6))]
    done("BoxPile", P, ao=.5)


def SprayTray():
    """A cardboard tray of black spray cans, a band of another colour on each."""
    reset(); W, D = .36, .20; card = [fb((0, 0, .004), (W, D, .006), 0)] + [fb((0, s * D / 2, .045), (W, .005, .09), 0) for s in (1, -1)] + [fb((s * W / 2, 0, .045), (.005, D, .09), 0) for s in (1, -1)]
    cans = []; rng = random.Random(4)
    names = ("Red", "BoxBlue", "BoxGreen", "Gold"); P = {n: [] for n in names}
    for k in range(12):
        x, y = -.145 + (k % 6) * .058, -.045 + (k // 6) * .072
        cans += [at(lathe([(.024, 0), (.025, .004), (.025, .125), (.018, .135), (.019, .138), (.019, .165), (.016, .170), (0, .170)], 14), (x, y, .008))]; P[names[rng.randrange(4)]].append(at(lathe([(.0253, .06), (.0256, .062), (.0256, .098), (.0253, .10)], 14), (x, y, .008)))
    P["Cardboard"] = card; P["Black"] = cans; done("SprayTray", P, ao=.4)


def SweetTub():
    """A round red tub of chocolates, nearly empty."""
    reset(); star = []
    bm = bmesh.new(); n = 24; ps = [bm.verts.new((math.cos(TAU * i / n) * (.085 if i % 2 else .068), math.sin(TAU * i / n) * (.052 if i % 2 else .036), 0)) for i in range(n)]; bm.faces.new(ps)
    g = bmesh.ops.extrude_face_region(bm, geom=bm.faces[:]); bmesh.ops.translate(bm, vec=(0, 0, .002), verts=[v for v in g["geom"] if isinstance(v, bmesh.types.BMVert)]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new("s"); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new("s", me); bpy.context.collection.objects.link(o); at(o, (0, 0, .1205)); star = [o]
    P = {"Red": [lathe([(0, 0), (.105, 0), (.118, .09), (.126, .092), (.127, .112), (.121, .118), (.112, .1185), (.110, .1205), (0, .1205)], 40)], "White": star, "Black": [], "BoxBlue": [], "Gold": []}
    for i in range(12): a = TAU * (i + .5) / 12; P[("Gold", "BoxBlue", "Black")[i % 3]].append(fb((.088 * math.cos(a), .084 * math.sin(a), .1215), (.026, .011, .003), .001, (0, 0, math.degrees(a) + 90)))
    for i in range(5): P["BoxBlue" if i % 2 else "Red"].append(fb((-.044 + i * .022, 0, .1228), (.013, .024, .002), 0, (0, 0, (-1) ** i * 9)))
    done("SweetTub", P, ao=.3)


def GymMat():
    """A black mat, rolled up, on its end."""
    reset(); n = 64; R = lambda t: .020 + .060 * t; bm = bmesh.new(); rows = []
    for z in (0, .55): rows.append([bm.verts.new((R(i / n) * math.cos(i / n * TAU * 4), R(i / n) * math.sin(i / n * TAU * 4), z)) for i in range(n + 1)])
    for i in range(n): bm.faces.new((rows[0][i], rows[0][i + 1], rows[1][i + 1], rows[1][i]))
    bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=.008); me = bpy.data.meshes.new("m"); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new("m", me); bpy.context.collection.objects.link(o)
    done("GymMat", {"Black": [o], "White": [fb((x, -.0815, z), (.016, .004, .004), 0) for x in (-.012, .012) for z in [.12 + .012 * k for k in range(14)]], "NeonOrange": [fb((0, -.0815, .46), (.012, .004, .10), 0)]}, ao=.4, sharp=False)


def PixelCarton():
    """A black box with coloured squares all over, its lid torn open."""
    reset(); w, d, h = .30, .20, .36; rng = random.Random(9); t = .005
    P = {"Black": [fb((0, s * d / 2, h / 2), (w, t, h), 0) for s in (1, -1)] + [fb((s * w / 2, 0, h / 2), (t, d, h), 0) for s in (1, -1)] + [fb((0, 0, .004), (w, d, t), 0)], "Cardboard": [fb((0, s * (d / 2 - .004), h / 2), (w - .01, .002, h), 0) for s in (1, -1)] + [fb((s * (w / 2 - .004), 0, h / 2), (.002, d - .01, h), 0) for s in (1, -1)]}
    P["Cardboard"] += [fb((0, -d / 2 - .055, h + .035), (w, .13, .004), 0, (-32, 0, 0)), fb((0, d / 2 + .045, h + .055), (w, .13, .004), 0, (48, 0, 0)), fb((-w / 2 - .05, 0, h - .03), (.12, d, .004), 0, (0, -34, 0)), fb((w / 2 + .03, 0, h + .05), (.12, d, .004), 0, (0, -58, 0))]
    q = .03
    for k in range(34):
        m = ("Red", "BoxBlue", "BoxGreen", "BoxLilac", "NeonPurple")[rng.randrange(5)]; e = rng.randrange(3); u = rng.randrange(-4, 5) * q; v = .03 + min(rng.randrange(12), rng.randrange(12)) * q
        P.setdefault(m, []).append(fb((u, -d / 2 - .003, v), (q, .002, q), 0) if e == 0 else fb(((1 if e == 1 else -1) * (w / 2 + .003), u * .7, v), (.002, q, q), 0))
    done("PixelCarton", P, ao=.4)


def StandBase():
    """The foot of a stand without its stand."""
    reset(); done("StandBase", {"Black": [lathe([(0, 0), (.125, 0), (.127, .004), (.12, .009), (.02, .014), (0, .014)], 40)], "Metal": [cyl((0, 0, .012), (0, 0, .045), .006, seg=10)]}, ao=.2)


def VrHeadset():
    """A white headset, put down on the floor."""
    reset(); strap = [pipe([(s * .088, .04, .055), (s * .098, .10, .07), (s * .07, .17, .085), (0, .195, .09)], .008, 6) for s in (1, -1)]
    done("VrHeadset", {"White": [soft((0, -.02, .053), (.19, .085, .10), .035)] , "SeatGrey": strap + [pipe([(0, .02, .10), (0, .10, .135), (0, .19, .095)], .007, 6)], "Black": [soft((0, .03, .053), (.165, .05, .082), .02)] + [cyl((s * .07, -.0625, z), (s * .07, -.066, z), .005, seg=8) for s in (1, -1) for z in (.026, .08)]}, ao=.35, sharp=False)


def RoomDoor():
    """A white door with a coat on it, and a scarf on the handle. Origin: the hinge, on the floor. The room is on its front."""
    reset(); w, h = .87, 2.02; x = w * .56
    leaf = [fb((w / 2, .02, h / 2 + .005), (w, .04, h), .004)]; hook = [fb((x, -.003, h - .025), (.018, .006, .10), .001), pipe([(x, -.006, h - .07), (x, -.035, h - .075), (x, -.045, h - .05)], .004, 6)]
    handle = [cyl((w - .07, 0, .98), (w - .07, -.012, .98), .024, seg=16), cyl((w - .07, 0, .98), (w - .07, -.05, .98), .009, seg=8), pipe([(w - .07, -.05, .98), (w - .13, -.052, .98), (w - .185, -.048, .978)], .009, 8), cyl((w - .07, .04, .98), (w - .07, .09, .98), .009, seg=8), pipe([(w - .07, .09, .98), (w - .185, .088, .978)], .009, 8)]
    coat = [loft([(1.95, .012, .02, x), (1.90, .034, .035, x), (1.78, .062, .055, x), (1.62, .085, .06, x), (1.50, .098, .055, x), (1.44, .108, .055, x + .002), (1.20, .145, .06, x), (.98, .168, .062, x - .004), (.82, .175, .06, x - .006)], seed=1), loft([(1.0, .10, .055, x + .005), (.80, .112, .055, x + .01), (.60, .108, .052, x + .012), (.47, .105, .05, x + .012)], seed=4),
            loft([(1.42, .035, .035, x - .10), (1.1, .045, .04, x - .135), (.86, .05, .042, x - .15), (.80, .05, .04, x - .15)], 12, seed=2), loft([(1.42, .035, .035, x + .10), (1.1, .045, .04, x + .13), (.82, .05, .042, x + .14), (.76, .048, .04, x + .14)], 12, seed=3)]
    # the scarf: over the handle, a short end and two long ones; bands of blue, white and red, and a fringe
    P = {"PaintWhite": leaf, "Metal": hook, "Black": handle, "Coat": coat, "ScarfBlue": [], "White": [], "Red": []}; sx = w - .085
    def end(cx, wide, y, top, low, lean, start):
        z, k = top, start; plan = (("ScarfBlue", .10), ("White", .012), ("Red", .016), ("White", .012), ("ScarfBlue", .035), ("White", .012), ("Red", .016), ("White", .012))
        while z > low + 1e-4:
            m, t = plan[k % 8]; t = min(t, z - low); f = (top - z) / (top - low); P[m].append(fb((cx + lean * f, y - .006 * math.sin(f * 7), z - t / 2), (wide * (.62 + .38 * min(1, f * 3)), .016, t + .001), 0)); z -= t; k += 1
        for i in range(8): P["White"].append(fb((cx + lean + (i - 3.5) * wide / 8.2, y, low - .022), (wide / 13, .008, .05), 0, (0, (i % 3 - 1) * 5, 0)))
    end(sx - .01, .115, -.078, 1.0, .13, .035, 0); end(sx + .012, .11, -.060, 1.0, .10, .06, 3); end(sx - .045, .10, -.096, 1.0, .56, -.03, 5)
    P["ScarfBlue"].append(soft((sx - .015, -.055, 1.005), (.10, .075, .045), .018))
    done("RoomDoor", P, ao=.35, sharp=False)


ALL = [Bed, BedSingle, BunkBed, Wardrobe, Nightstand, Dresser, HomeSofa, Armchair, CoffeeTable, TvStand, FloorLamp, TableLamp, HousePlant, SmallPlant, WallPicture, Radiator, Curtain, KitchenUnits, Fridge, KitchenTable, KitchenChair,
       Bathtub, Basin, Washer, GamerDesk, CurvedMonitor, PcTower, GlowKeyboard, OfficeChair, CubeShelf, Tumbler, ShoeBox, DumbbellRack, WeightBench, Treadmill, MountainBike, PoolTable, FilingCabinet, OfficeDesk, WaterCooler]
ALL += [BedBlack, Closet, BoxPile, SprayTray, SweetTub, GymMat, PixelCarton, StandBase, VrHeadset, RoomDoor]
if __name__ == "__main__":
    want = sys.argv[1:]
    for f in ALL:
        if not want or f.__name__ in want: f()

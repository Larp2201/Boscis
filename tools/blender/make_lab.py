"""The lab you start in, and its west wing (Runtime/World/HubMap.cs, HubWing.cs): walls, furniture, the band's instruments, arcade machines, the sea.
Run: python3 tools/blender/make_lab.py [Name ...]   (pip install bpy)
Front = -Y (Unity's +Z); Blender's (x, y, z) is Unity's (-x, z, -y)."""
import os, sys, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
from kit import _only
from make_props import cyl, lathe, done, loft, speck, _cut

TAU = math.tau
_done = done
FEW = {"DrumKit": .42, "Glassware": .55, "LabTruss": .3, "HoopCage": .6, "WhackBox": .7, "SubWreck": .7, "GuitarStand": .5, "LabIsland": .7, "Microscope": .7}


def done(name, objs, *a, **k):
    for o in flat(objs):
        if name in FEW and len(o.data.polygons) > 40: thin(o, int(sum(len(p.vertices) - 2 for p in o.data.polygons) * FEW[name]))
    _done(name, objs, *a, **k)


def flatbox(at, size, bevel=.015): return box(at, size, bevel=bevel, seg=1)
def at(o, p): o.data.transform(Matrix.Translation(V(p))); return o
def turn(o, deg, axis): o.data.transform(Matrix.Rotation(math.radians(deg), 4, axis)); return o


# ------------------------------------------------------------------ the building
def LabWall():
    """A piece of wall, 4 m wide and 6.4 m high; its back is the plane y = 0."""
    reset(); W = 3.98
    slabs = [flatbox((s * W / 4, -.045, z), (W / 2 - .05, .09, h - .05), .03) for s in (1, -1) for z, h in ((.92, 1.02), (2.05, 1.22), (5.55, 1.5))]
    wide = [flatbox((0, -.06, 3.98), (W - .05, .12, 1.5), .04)]
    base = [flatbox((0, -.07, .19), (W, .14, .38), .03), flatbox((0, -.035, 2.95), (W, .07, .5), .0), flatbox((0, -.09, 3.17), (W, .10, .07), .02), flatbox((0, -.09, 2.71), (W, .10, .07), .02)]
    vents = [flatbox((-1.05, -.13, 3.72 + i * .10), (1.1, .05, .035), .008) for i in range(6)] + [flatbox((-1.05, -.10, 3.97), (1.24, .06, .74), .02)]
    bolts = [cyl((s * x, -.085, z), (s * x, -.105, z), .028, seg=6) for s in (1, -1) for x in (.14, 1.86) for z in (.55, 1.30, 1.58, 2.52)]
    strip = [flatbox((0, -.055, 2.94), (W, .05, .12), .0)]
    done("LabWall", [join(slabs + wide, "LabPanel_Slabs"), join(base + vents, "HullDark_Base"), join(bolts, "Metal_Bolts"), join(strip, "LabGlow_Strip")], ao=.45, dist=.35)


def LabPost():
    """Stands where two pieces of wall meet, 6.4 m high."""
    reset()
    body = [flatbox((0, -.16, 3.2), (.34, .32, 6.4), .05), flatbox((0, -.21, .3), (.52, .42, .6), .05), flatbox((0, -.21, 6.1), (.52, .42, .6), .05)] + [flatbox((0, -.18, z), (.42, .36, .16), .03) for z in (1.75, 4.6)]
    pipes = [tube([(s * .235, -.09, .5), (s * .235, -.09, 5.9)], [.035] * 2, 8) for s in (1, -1)]
    lamp = [flatbox((0, -.33, z), (.09, .03, 1.5), .01) for z in (3.1,)]
    done("LabPost", [join(body, "HullDark_Post"), join(pipes, "Copper_Pipes"), join(lamp, "LabGlow_Lamp")], ao=.5, dist=.4)


def LabArch():
    """Round an opening 3.4 m wide and 3.2 m high, both sides: 0.7 m deep, the middle of the wall is y = 0."""
    reset(); w, h, d = 1.7, 3.2, .7
    out = [(-w - .42, 0), (-w - .42, h - .35), (-w + .05, h + .42), (w - .05, h + .42), (w + .42, h - .35), (w + .42, 0)]
    inn = [(-w, 0), (-w, h - .5), (-w + .45, h), (w - .45, h), (w, h - .5), (w, 0)]

    bm = bmesh.new()

    def ringof(ps, y): return [bm.verts.new((x, y, z)) for x, z in ps]
    a, b, c, e = ringof(out, -d / 2), ringof(inn, -d / 2), ringof(out, d / 2), ringof(inn, d / 2)
    for i in range(5):
        bm.faces.new((a[i], a[i + 1], b[i + 1], b[i])); bm.faces.new((c[i + 1], c[i], e[i], e[i + 1]))
        bm.faces.new((a[i + 1], a[i], c[i], c[i + 1])); bm.faces.new((b[i], b[i + 1], e[i + 1], e[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new("arch"); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new("arch", me); bpy.context.collection.objects.link(o)
    _only(o); m = o.modifiers.new("b", "BEVEL"); m.width = .035; m.segments = 1; m.limit_method = "ANGLE"; bpy.ops.object.modifier_apply(modifier="b")
    glow = []
    for s in (1, -1):
        y = s * (d / 2 + .012); k = [(-w - .2, .3), (-w - .2, h - .42), (-w + .2, h + .2), (w - .2, h + .2), (w + .2, h - .42), (w + .2, .3)]
        glow += [tube([(p[0], y, p[1]), (q[0], y, q[1])], [.03, .03], 5) for p, q in zip(k, k[1:])]
    feet = [flatbox((s * (w + .21), 0, .12), (.52, d + .12, .24), .03) for s in (1, -1)]
    done("LabArch", [join([o] + feet, "HullDark_Arch"), join(glow, "LabGlow_Arch")], ao=.45, dist=.5)


def LabTruss():
    """Under the roof, 8 m long along X; hangs from its origin."""
    reset(); L = 4.0
    rails = [tube([(-L, y, z), (L, y, z)], [.05, .05], 6) for y, z in ((-.28, -.08), (.28, -.08), (0, -.52))]
    web = [tube([(-L + i * .8, y, -.08), (-L + i * .8 + .4, 0, -.52)], [.025] * 2, 5) for i in range(10) for y in (-.28, .28)] + [tube([(-L + i * .8 + .4, 0, -.52), (-L + i * .8 + .8, y, -.08)], [.025] * 2, 5) for i in range(10) for y in (-.28, .28)]
    done("LabTruss", [join(rails + web, "HullDark_Truss")], ao=.2)


def LabLamp():
    """A lamp for the ceiling, 3 m long; hangs from its origin."""
    reset()
    case = [flatbox((0, 0, -.06), (3.0, .62, .12), .03)] + [flatbox((s * 1.42, 0, -.13), (.16, .66, .16), .03) for s in (1, -1)]
    done("LabLamp", [join(case, "HullDark_Case"), join([flatbox((0, 0, -.14), (2.68, .42, .05), .015)], "Light_Tube")], ao=.3)


def LabSofa():
    """For three, made of soft blocks. The seat is .39 high."""
    reset()
    seats = [box((x, -.06, .30), (.98, .86, .20), bevel=.07, seg=3) for x in (-1.0, 0, 1.0)]
    backs = [box((x, .36, .66), (.98, .24, .56), (-9, 0, 0), .09, 3) for x in (-1.0, 0, 1.0)]
    arms = [box((s * 1.63, .02, .38), (.26, 1.0, .52), bevel=.09, seg=3) for s in (1, -1)]
    pillow = [box((1.18, .16, .58), (.40, .14, .38), (-22, 8, 10), .06, 3), box((-1.2, .15, .57), (.38, .13, .36), (-24, -6, -12), .06, 3)]
    base = [flatbox((0, .03, .16), (3.36, .92, .10), .03)] + [cyl((sx * 1.5, sy * .36, 0), (sx * 1.5, sy * .36, .12), .03, seg=8) for sx in (1, -1) for sy in (1, -1)]
    cloth = lambda p, n: mix((1, 1, 1), (.82, .82, .85), step(-.1, .4, noise.noise(p * 26)))
    done("LabSofa", [join(seats + backs + arms, "SofaCloth_Soft"), join(pillow, "Orange_Pillow"), join(base, "Metal_Base")], {"SofaCloth_Soft": cloth}, ao=.7, dist=.3, sharp=False)


def LabIsland():
    """A work bench to stand round: 3.2 x 1.2, .82 high, with a shelf over it. What stands on it is separate."""
    reset()
    top = [box((0, 0, .79), (3.2, 1.2, .06), bevel=.02)]
    body = [flatbox((x, 0, .41), (.94, 1.0, .66), .02) for x in (-1.05, 1.05)]
    doors = [flatbox((x + d * .235, s * .505, .41), (.44, .03, .58), .012) for x in (-1.05, 1.05) for d in (1, -1) for s in (1, -1)]
    grips = [tube([(x + d * .06, s * .535, .52), (x + d * .06, s * .535, .64)], [.012] * 2, 6) for x in (-1.05, 1.05) for d in (1, -1) for s in (1, -1)]
    posts = [tube([(x, 0, .8), (x, 0, 1.62)], [.022] * 2, 8) for x in (-1.45, 0, 1.45)]
    shelf = [box((0, 0, 1.32), (3.0, .34, .03), bevel=.01, seg=1), box((0, 0, 1.62), (3.0, .22, .05), bevel=.015, seg=1)]
    feet = [flatbox((x, 0, .04), (.9, .92, .08), .0) for x in (-1.05, 1.05)]
    done("LabIsland", [join(top + shelf, "LabPanel_Top"), join(body, "LabPanel_Body"), join(doors, "PaintBlue_Doors"), join(grips + posts + feet, "Metal_Grips"), join([flatbox((0, 0, 1.585), (2.8, .10, .02), .0)], "Light_Shelf")], ao=.5, dist=.35)


def Microscope():
    reset()
    foot = [box((0, 0, .02), (.18, .24, .04), bevel=.015), box((0, .085, .16), (.055, .06, .26), bevel=.02), tube([(0, .085, .28), (0, .03, .325)], [.032, .034], 10), box((0, -.01, .125), (.15, .15, .016), bevel=.004, seg=1)]
    lens = [cyl((0, -.012, .235), (0, .02, .315), .026, seg=12), tube([(0, .02, .33), (0, .085, .43)], [.022, .025], 10), cyl((0, -.012, .235), (0, -.018, .190), .014, .010, 10), cyl((.022, .002, .24), (.034, -.002, .20), .011, .008, 8), cyl((-.022, .002, .24), (-.034, -.002, .20), .011, .008, 8)]
    knob = [cyl((s * .028, .085, .13), (s * .055, .085, .13), .026, seg=12) for s in (1, -1)]
    done("Microscope", [join(foot, "PaintWhite_Foot"), join(lens + knob, "Black_Lens"), join([box((0, -.01, .137), (.06, .025, .004), bevel=0)], "NeonGreen_Slide")], ao=.4)


def Glassware():
    """What stands about on a lab bench: a rack of tubes, flasks and a coil between two of them. 1.2 m long."""
    reset(); G, L = [], {"NeonGreen": [], "NeonPink": [], "NeonBlue": []}
    def flask(x, y, r, mat):
        G.append(at(lathe([(r * .9, 0), (r, .012), (r * .32, r * 1.75), (r * .30, r * 2.5), (r * .40, r * 2.6)], 14), (x, y, 0))); L[mat].append(at(lathe([(r * .84, .006), (r * .9, .016), (r * .56, r * 1.05)], 12), (x, y, 0)))
    def round_(x, y, r, z, mat):
        G.append(at(lathe([(0, 0), (r * .7, r * .3), (r, r), (r * .7, r * 1.7), (r * .28, r * 1.98), (r * .26, r * 3.0), (r * .34, r * 3.1)], 14), (x, y, z))); L[mat].append(at(lathe([(0, .01), (r * .64, r * .34), (r * .92, r)], 12), (x, y, z)))
    flask(-.50, .05, .085, "NeonGreen"); flask(-.30, -.10, .06, "NeonPink"); round_(.02, 0, .09, .16, "NeonBlue"); round_(.40, .02, .075, .13, "NeonGreen")
    coil = [tube([(.02 + .38 * t / 40 , .035 * math.sin(t * .9), .42 + .035 * math.cos(t * .9) - .06 * t / 40) for t in range(41)], [.007] * 41, 5)]
    stand = [ring((.02, 0, .17), .06, .006, a=14, b=5), tube([(.10, .06, 0), (.10, .06, .46)], [.007] * 2, 6), tube([(.10, .06, .17), (.02, 0, .17)], [.005] * 2, 5), ring((.40, .02, .14), .05, .006, a=14, b=5), tube([(.48, .08, 0), (.48, .08, .40)], [.007] * 2, 6), tube([(.48, .08, .14), (.40, .02, .14)], [.005] * 2, 5),
             box((.10, .06, .006), (.14, .10, .012), bevel=0), box((.48, .08, .006), (.14, .10, .012), bevel=0), cyl((.02, 0, 0), (.02, 0, .08), .03, .018, 10)]
    fire = [cone((.02, 0, .08), (.02, 0, .15), .016, 0, 8)]
    done("Glassware", [join(G + coil, "Glass_Flasks"), join(stand, "Metal_Stand"), join(fire, "Flame_Burner")] + [join(o, m + "_Goo") for m, o in L.items()], ao=.1)


def RobotArm():
    """On a bench: base, two arms and a gripper, each with its pivot at the joint. Reach about .9."""
    reset()
    base = join([lathe([(.17, 0), (.17, .04), (.12, .07), (.10, .17), (.08, .20)], 18)], "HullDark_Base")
    up = [box((0, 0, .40), (.10, .12, .42), bevel=.035), cyl((-.085, 0, .22), (.085, 0, .22), .07, seg=16), cyl((-.075, 0, .60), (.075, 0, .60), .058, seg=16)]
    stripes = [box((0, -.062, .36 + i * .07), (.08, .006, .025), (0, 24, 0), 0) for i in range(3)]
    upper, st = join(up, "Orange_Upper"), join(stripes, "Black_Upper"); pivot(upper, (0, 0, .22)); pivot(st, (0, 0, .22))
    fore = join([box((0, -.19, .60), (.075, .34, .085), bevel=.03), cyl((0, -.36, .60), (0, -.42, .60), .04, seg=12)], "Orange_Fore"); wire = join([tube([(.05, .02, .66), (.06, -.14, .70), (.03, -.34, .655)], [.012] * 3, 6)], "Black_Fore")
    pivot(fore, (0, 0, .60)); pivot(wire, (0, 0, .60))
    grip = join([cyl((0, -.42, .60), (0, -.45, .60), .045, seg=12)] + [tube([(s * .03, -.45, .60), (s * .055, -.50, .60), (s * .035, -.56, .60)], [.014, .013, .009], 6) for s in (1, -1)], "Metal_Grip"); pivot(grip, (0, -.42, .60))
    done("RobotArm", [base, upper, st, fore, wire, grip], ao=.35, dist=.15)


# ------------------------------------------------------------------ the band
def _drum(p, r, h, lean=0, seg=22, axis="X"):
    """(shell, skins, hoops) of a drum whose top's middle is p."""
    parts = [lathe([(r, -h), (r, 0)], seg)], [lathe([(0, .0), (r * .98, .0), (r * .98, .006), (0, .006)], seg)], [ring((0, 0, .004), r + .006, .011, a=seg, b=5), ring((0, 0, -h), r + .006, .011, a=seg, b=5)] + [tube([((r + .012) * math.cos(a), (r + .012) * math.sin(a), -.01), ((r + .012) * math.cos(a), (r + .012) * math.sin(a), -h + .01)], [.006] * 2, 5) for a in [TAU * k / 6 for k in range(6)]]
    for l in parts:
        for o in l: turn(o, lean, axis); at(o, p)
    return parts


def DrumKit():
    """The drummer sits at (0, .80) and looks to -Y. Tops: snare .52, floor tom .50, toms .72, hi-hat .74, crash .98, ride .92."""
    reset(); shell, skin, hoop, brass = [], [], [], []
    for p, r, h, lean in (((.30, .22, .52), .165, .13, -4), ((-.36, .24, .50), .20, .32, -3), ((.16, -.16, .72), .135, .17, -22), ((-.16, -.16, .72), .145, .19, -22)):
        a, b, c = _drum(p, r, h, lean); shell += a; skin += b; hoop += c
    # The big one lies on its side.
    a, b, c = _drum((0, 0, 0), .29, .42, 90)
    for o in a + b + c: at(o, (0, -.46, .30))
    shell += a; hoop += c; front = b
    legs = []
    for (x, y, z, r, lean) in ((.52, .02, .74, .165, 4), (.46, -.36, .98, .20, -14), (-.50, -.22, .92, .235, -12)):
        for k in ((0, .035) if z == .74 else (0,)):
            c = lathe([(0, .022), (r * .16, .020), (r * .22, .006), (r, -.012), (r, -.008), (r * .22, .010), (0, .026)], 24)
            if k: turn(c, 180, "X")
            turn(c, lean, "X"); at(c, (x, y, z + k)); brass.append(c)
        legs += [tube([(x, y, .16), (x, y, z + .06)], [.012] * 2, 6)] + [tube([(x, y, .22), (x + .17 * math.cos(q), y + .17 * math.sin(q), .012)], [.009] * 2, 5) for q in (.4, 2.5, 4.6)]
    legs += [tube([(s * .16, -.18, .57), (s * .05, -.30, .57)], [.012] * 2, 6) for s in (1, -1)] + [tube([(0, -.30, .55), (0, -.30, .66)], [.016] * 2, 8)]
    legs += [tube([(-.36 + .19 * math.cos(q), .24 + .19 * math.sin(q), .36), (-.36 + .21 * math.cos(q), .24 + .21 * math.sin(q), .0)], [.009] * 2, 5) for q in (.5, 2.6, 4.7)] + [tube([(.30, .22, .40), (.30 + .17 * math.cos(q), .22 + .17 * math.sin(q), .01)], [.009] * 2, 5) for q in (0, 2.1, 4.2)]
    stool = [cyl((0, .80, .36), (0, .80, .43), .16, seg=18, bevel=.02)]; legs += [tube([(0, .80, .18), (0, .80, .37)], [.02] * 2, 8)] + [tube([(0, .80, .20), (.17 * math.cos(q), .80 + .17 * math.sin(q), .01)], [.011] * 2, 5) for q in (.5, 2.6, 4.7)]
    done("DrumKit", [join(shell, "RoyalRed_Shells"), join(skin, "White_Skins"), join(front, "White_Front"), join(hoop + legs, "Metal_Hoops"), join(brass, "Gold_Brass"), join(stool, "Black_Stool")], ao=.4, dist=.2)


def Guitar():
    """Electric, a shape of its own: like a banana. Lies along Z (neck up), strings to the front (-Y); origin = where the strings cross the body. 1.0 m."""
    reset()
    out = [(.00, -.27), (.10, -.26), (.175, -.17), (.16, -.06), (.115, .02), (.135, .09), (.20, .17), (.19, .22), (.12, .19), (.045, .13), (-.045, .12), (-.10, .13), (-.15, .09), (-.12, .01), (-.155, -.09), (-.17, -.18), (-.10, -.26)]
    body = loft([[(x * k, y, z * k) for x, z in out] for y, k in ((-.018, .97), (-.010, 1), (.018, 1), (.026, .97))])
    guard = loft([[(x * .62 + .02, y, z * .62 - .03) for x, z in out] for y in (-.0185, -.0225)])
    neck = [box((0, -.018, .36), (.046, .022, .50), bevel=.006, seg=1)]
    head = [box((.008, -.012, .67), (.075, .018, .15), (0, 6, 0), .008, 1)]; board = [box((0, -.031, .35), (.044, .006, .50), bevel=.001, seg=1)]
    frets = [box((0, -.0345, .59 - .44 * (1 - .5 ** (i / 9))), (.043, .003, .004), bevel=0) for i in range(12)]
    metal = frets + [box((0, -.026, -.13), (.07, .012, .022), bevel=.003, seg=1), box((0, -.026, -.02), (.066, .010, .022), bevel=.003, seg=1), box((0, -.026, .05), (.066, .010, .022), bevel=.003, seg=1)] + [cyl((s * .046 + .008, -.012, .63 + i * .045), (s * .064 + .008, -.012, .63 + i * .045), .008, seg=6) for s in (1, -1) for i in range(3)] + [cyl((.10, -.022, -.15 - i * .035), (.10, -.034, -.15 - i * .035), .011, seg=8) for i in range(2)]
    strings = [tube([(-.018 + i * .0072, -.036, -.13), (-.018 + i * .0072, -.038, .62)], [.0013] * 2, 3) for i in range(6)]
    done("Guitar", [join([body], "Banana_Body"), join([guard], "Black_Guard"), join(neck + head, "Wood_Neck"), join(board, "PieceDark_Board"), join(metal + strings, "Metal_Bits")], ao=.35, dist=.08)


def GuitarStand():
    reset(); s = [tube([(0, .03, .42), (0, .06, .20), (0, .20, .01)], [.012] * 3, 7)] + [tube([(0, .05, .24), (x * .20, -.12, .01)], [.012] * 2, 7) for x in (1, -1)] + [tube([(x * .02, .05, .20), (x * .09, .0, .19), (x * .09, -.07, .20)], [.011] * 3, 7) for x in (1, -1)] + [tube([(0, .03, .42), (0, .04, .66)], [.010] * 2, 7)] + [tube([(0, .04, .66), (x * .05, .0, .68), (x * .05, -.05, .69)], [.009] * 3, 6) for x in (1, -1)]
    done("GuitarStand", [join(s, "Black_Stand")], ao=.2)


def Amp():
    reset(); c = box((0, 0, .36), (.66, .30, .68), bevel=.03, seg=2)
    face = [flatbox((0, -.152, .29), (.58, .02, .46), .008)]; bits = [flatbox((0, -.155, .60), (.58, .016, .10), .004)]
    knobs = [cyl((-.22 + i * .075, -.160, .60), (-.22 + i * .075, -.185, .60), .016, seg=10) for i in range(6)] + [tube([(-.10, 0, .70), (-.10, 0, .735), (.10, 0, .735), (.10, 0, .70)], [.012] * 4, 6)] + [box((sx * .32, -.13, sz), (.05, .05, .05), bevel=.012, seg=1) for sx in (1, -1) for sz in (.045, .675)]
    done("Amp", [join([c], "Black_Case"), join(face, "HullDark_Cloth"), join(bits, "Gold_Panel"), join(knobs, "Metal_Knobs"), join([ball((.25, -.166, .60), .012, sub=2)], "NeonRed_On")], ao=.4)


def MicStand():
    """The microphone's head is at .86, .10 in front."""
    reset(); s = [lathe([(.14, 0), (.14, .012), (.02, .03), (0, .03)], 18), tube([(0, 0, .02), (0, 0, .80)], [.011] * 2, 8), tube([(0, 0, .80), (0, -.07, .845)], [.012] * 2, 8)]
    done("MicStand", [join(s, "Metal_Stand"), join([tube([(0, -.04, .825), (0, -.10, .865)], [.013, .018], 10)], "Black_Mic"), join([ball((0, -.115, .873), .030, sub=2)], "Silver_Grille")], ao=.2)


def SpeakerStack():
    """1.9 m of speakers."""
    reset(); C, F, R = [], [], []
    for z, h in ((.48, .94), (1.42, .90)):
        C.append(box((0, 0, z), (.92, .60, h), bevel=.03, seg=1)); F.append(flatbox((0, -.302, z), (.82, .02, h - .12), .005))
        for dz in ((-.2, .2) if z > 1 else (0,)):
            r = .17 if z > 1 else .33; R += [ring((0, -.315, z + dz), r, .018, (90, 0, 0), 22, 6)]; F.append(turn(lathe([(0, .02), (r * .3, .03), (r * .35, .0), (r, -.05)], 20), 90, "X")); at(F[-1], (0, -.325, z + dz))
    done("SpeakerStack", [join(C, "Black_Cases"), join(F, "HullDark_Fronts"), join(R, "Metal_Rings")], ao=.5, dist=.25)


def StageLight():
    """Hangs from its origin and shines down and forward."""
    reset(); y = [tube([(0, 0, 0), (0, 0, -.10)], [.02] * 2, 8), tube([(-.15, 0, -.24), (-.15, 0, -.10), (.15, 0, -.10), (.15, 0, -.24)], [.013] * 4, 6)]
    can = turn(lathe([(0, -.16), (.09, -.15), (.115, -.08), (.12, .14), (.135, .16), (.115, .16), (.11, .12)], 18), 125, "X"); at(can, (0, 0, -.25)); lens = turn(lathe([(0, .125), (.112, .125), (.112, .135), (0, .135)], 18), 125, "X"); at(lens, (0, 0, -.25))
    done("StageLight", [join(y + [can], "Black_Can"), join([lens], "LabGlow_Lens")], ao=.3)


# ------------------------------------------------------------------ the arcade
def WhackBox():
    """Six holes to hit things in: top at .62, holes .17 wide at x = -.42, 0, .42 and y = -.17, .21. 1.5 x 1.0."""
    reset(); top = box((0, 0, .59), (1.5, 1.0, .08), bevel=.03, seg=2); hs = [(x, y) for x in (-.42, 0, .42) for y in (-.17, .21)]
    for x, y in hs: _cut(top, cyl((x, y, .4), (x, y, .8), .17, seg=22))
    case = [flatbox((0, s * .47, .30), (1.44, .05, .56), .015) for s in (1, -1)] + [flatbox((s * .70, 0, .30), (.05, .92, .56), .015) for s in (1, -1)]
    pits = [lathe([(.165, .60), (.165, .30), (0, .30)], 18) for _ in hs]
    for o, (x, y) in zip(pits, hs): at(o, (x, y, 0))
    rims = [ring((x, y, .632), .172, .016, a=22, b=6) for x, y in hs]
    board = [box((0, .50, 1.20), (1.5, .10, .52), bevel=.03, seg=2)] + [flatbox((s * .66, .50, .78), (.10, .08, .60), .02) for s in (1, -1)]
    lamps = [ball((-.68 + i * .17, .44, z), .022, sub=1) for i in range(9) for z in (1.42, .985)]
    done("WhackBox", [join([top], "Green_Top"), join(case, "Purple_Case"), join(pits, "Shadow_Pits"), join(rims, "Yellow_Rims"), join(board, "Purple_Board"), join(lamps, "Light_Bulbs")], ao=.5, dist=.3)


def Mallet():
    """Grip = origin; the head is .38 up."""
    reset(); done("Mallet", [join([tube([(0, 0, -.07), (0, 0, .36)], [.017, .015], 9)], "Wood_Handle"), join([cyl((-.115, 0, .38), (.115, 0, .38), .072, seg=16, bevel=.012)], "RoyalRed_Head"), join([cyl((s * .115, 0, .38), (s * .128, 0, .38), .060, seg=16) for s in (1, -1)], "White_Ends")], ao=.3)


def HoopCage():
    """An arcade hoop: 1.3 wide, 2.6 deep, the ring (.21 inside) at (0, .72, 1.75); balls roll back to the front."""
    reset()
    rails = [tube([(s * .65, -1.25, .02), (s * .65, -1.25, .95), (s * .65, .95, 2.45), (s * .65, 1.05, .02)], [.028] * 4, 7) for s in (1, -1)] + [tube([(-.65, y, z), (.65, y, z)], [.025] * 2, 7) for y, z in ((.95, 2.45), (-1.25, .02), (1.05, .02), (-1.25, .62))]
    ramp = [box((0, -.12, .52), (1.26, 2.36, .04), (7, 0, 0), .01, 1), flatbox((0, -1.27, .60), (1.3, .05, .16), .02)]
    side = [box((s * .64, -.10, .36), (.05, 2.3, .66), bevel=.02, seg=1) for s in (1, -1)] + [flatbox((0, -1.27, .27), (1.28, .05, .52), .02)]
    board = [flatbox((0, .98, 1.98), (1.16, .05, .78), .02)]; mark = [flatbox((0, .948, 1.95), (.46, .012, .035), 0), flatbox((0, .948, 2.23), (.46, .012, .035), 0)] + [flatbox((s * .22, .948, 2.09), (.035, .012, .28), 0) for s in (1, -1)]
    rim = [ring((0, .72, 1.75), .225, .014, a=24, b=6), box((0, .945, 1.75), (.10, .06, .08), bevel=.01, seg=1)]
    net = [tube([(.222 * math.cos(q + k * .13), .72 + .222 * math.sin(q + k * .13), 1.745)] + [((.222 - .03 * j) * math.cos(q + (k * .13) * (1 - j)), .72 + (.222 - .03 * j) * math.sin(q + (k * .13) * (1 - j)), 1.745 - .13 * j) for j in (1, 2)], [.004] * 3, 3) for q in [TAU * i / 12 for i in range(12)] for k in (1, -1)]
    done("HoopCage", [join(rails, "Metal_Rails"), join(ramp, "PaintBlue_Ramp"), join(side, "RoyalRed_Sides"), join(board, "White_Board"), join(mark, "Red_Mark"), join(rim, "Orange_Rim"), join(net, "White_Net")], ao=.4, dist=.4)


def ClawBox():
    """A machine full of prizes: 1.1 x 1.1, 2.1 high. The claw itself is ClawHand. The prizes lie at .78; the chute is at the front left (x = .33, y = -.33)."""
    reset()
    low = [box((0, 0, .36), (1.1, 1.1, .70), bevel=.03, seg=1), box((0, 0, 1.98), (1.1, 1.1, .24), bevel=.03, seg=1)]; posts = [box((sx * .52, sy * .52, 1.3), (.05, .05, 1.2), bevel=.01, seg=1) for sx in (1, -1) for sy in (1, -1)]
    panel = [box((0, -.62, .74), (1.0, .26, .10), (14, 0, 0), .02, 1)]; hole = [flatbox((.33, -.556, .32), (.30, .02, .26), .008), flatbox((.33, -.33, .716), (.26, .26, .012), 0)]
    fence = [flatbox((.19, -.36, .84), (.02, .30, .26), 0), flatbox((.35, -.20, .84), (.32, .02, .26), 0)]
    panes = [box((s * .535, 0, 1.3), (.012, 1.0, 1.12), bevel=0) for s in (1, -1)] + [box((0, s * .535, 1.3), (1.0, .012, 1.12), bevel=0) for s in (1, -1)]
    lamps = [ball((-.45 + i * .15, -.56, 1.98), .025, sub=1) for i in range(7)]; rail = [tube([(-.5, 0, 1.83), (.5, 0, 1.83)], [.018] * 2, 6)]
    done("ClawBox", [join(low + panel, "NeonPink_Case"), join(posts + rail, "Metal_Posts"), join(hole, "Shadow_Chute"), join(panes + fence, "Glass_Panes"), join(lamps, "Light_Bulbs")], ao=.3, dist=.3)


def ClawHand():
    """Hangs from its origin; three fingers, each with its pivot. .30 long."""
    reset(); hub = join([cyl((0, 0, 0), (0, 0, -.10), .022, seg=8), lathe([(0, -.15), (.045, -.14), (.05, -.10), (.02, -.085)], 12)], "Metal_Hub"); out = [hub]
    for i in range(3):
        q = TAU * i / 3; c, s = math.cos(q), math.sin(q); f = join([tube([(.04 * c, .04 * s, -.12), (.10 * c, .10 * s, -.17), (.095 * c, .095 * s, -.25), (.045 * c, .045 * s, -.29)], [.011, .011, .010, .006], 6)], "Metal_Finger%d" % i); pivot(f, (.04 * c, .04 * s, -.12)); out.append(f)
    done("ClawHand", out, ao=.2)



# ------------------------------------------------------------------ the trophies
def TrophyCup():
    """.42 high, on a little black foot."""
    reset(); cup = lathe([(.05, .10), (.02, .12), (.018, .17), (.05, .20), (.10, .27), (.115, .36), (.118, .40), (.108, .40), (.09, .29), (0, .22)], 24)
    ears = [tube([(s * .105, 0, .37), (s * .17, 0, .37), (s * .175, 0, .29), (s * .085, 0, .245)], [.010, .011, .011, .009], 7) for s in (1, -1)]
    done("TrophyCup", [join([cup] + ears, "Gold_Cup"), join([box((0, 0, .05), (.15, .15, .10), bevel=.012, seg=1)], "Black_Foot"), join([box((0, -.077, .05), (.09, .006, .045), bevel=0)], "Silver_Plate")], ao=.35)


def Plinth():
    """1 m high, .6 wide."""
    reset(); done("Plinth", [join([box((0, 0, .05), (.66, .66, .10), bevel=.02, seg=1), box((0, 0, .50), (.52, .52, .84), bevel=.02, seg=1), box((0, 0, .96), (.62, .62, .08), bevel=.02, seg=1)], "Limestone_Plinth"), join([box((0, -.264, .62), (.34, .012, .16), bevel=.004, seg=1)], "Gold_Plate")], ao=.4, dist=.3)


def TrophyCase():
    """Glass doors, lit shelves at .55, 1.05, 1.55; 2.4 wide, .5 deep, 2.3 high; the back is at y = .25."""
    reset(); F = [flatbox((0, 0, .16), (2.4, .5, .32), .02), flatbox((0, 0, 2.2), (2.4, .5, .2), .02), flatbox((0, .235, 1.2), (2.36, .03, 1.9), 0)] + [flatbox((x, 0, 1.2), (.06, .48, 1.9), .01) for x in (-1.17, 0, 1.17)]
    S = [flatbox((0, .0, z - .015), (2.3, .42, .03), 0) for z in (.55, 1.05, 1.55)]; L = [flatbox((0, .19, z + .47), (2.2, .03, .02), 0) for z in (.55, 1.05, 1.55)]
    done("TrophyCase", [join(F, "PieceDark_Frame"), join(S, "Glass_Shelves"), join(L, "Light_Strips")], ao=.4, dist=.3)


# ------------------------------------------------------------------ the sea
def CoralFan():
    reset(); rng = random.Random(4); T = []
    def grow(p, d, r, n):
        q = p + d * (.16 + rng.random() * .10); T.append(tube([p, (p + q) / 2 + V((rng.uniform(-.02, .02), rng.uniform(-.03, .03), 0)), q], [r, r * .9, r * .78], 6))
        if n: [grow(q, (d + V((s * rng.uniform(.4, .8), rng.uniform(-.3, .3), .1))).normalized(), r * .74, n - 1) for s in (1, -1)]
    for a in (-.5, .1, .6): grow(V((a * .3, 0, 0)), V((a, rng.uniform(-.2, .2), 1)).normalized(), .055, 3)
    o = join(T, "Coral_Fan"); thin(o, 700); done("CoralFan", [o], {"Coral_Fan": lambda p, n: mix((.62, .5, .6), (1, 1, 1), step(0, .7, p.z))}, ao=.4, sharp=False)


def CoralTubes():
    reset(); rng = random.Random(9); T = []
    for i in range(11):
        a = i * 2.4; d = .04 + .035 * i ** .5 * 2; h = rng.uniform(.22, .62) * (1.2 - d); r = rng.uniform(.045, .08)
        T.append(at(turn(lathe([(r * .7, 0), (r * .85, h * .5), (r, h), (r * .72, h), (r * .6, h * .8), (0, h * .75)], 9), rng.uniform(-12, 12), "X"), (d * math.cos(a), d * math.sin(a), 0)))
    done("CoralTubes", [join(T, "Coral_Tubes")], {"Coral_Tubes": lambda p, n: mix((.55, .45, .6), (1, 1, 1), step(.1, .5, p.z))}, ao=.6, sharp=False)


def CoralBrain():
    reset(); o = fuse([ball((0, 0, .12), (.34, .30, .26)), ball((.24, .10, .06), (.18, .17, .14))], "Coral_Brain", .02, 3, 900, .012, 14)
    done("CoralBrain", [o], {"Coral_Brain": lambda p, n: mix((1, 1, 1), (.5, .4, .5), step(-.05, .25, math.sin(p.x * 60 + 6 * noise.noise(p * 7)) * math.sin(p.y * 40 + 6 * noise.noise(p * 5))))}, ao=.5, sharp=False)


def Kelp():
    """2.4 m of it, three stems."""
    reset(); rng = random.Random(2); S, L = [], []
    for k in range(3):
        a = k * 2.1; pts = [V((.10 * math.cos(a) + .10 * math.sin(z * 2.1 + k), .10 * math.sin(a) + .08 * math.cos(z * 1.7 + k * 2), z)) for z in [i * (.30 + .02 * k) for i in range(8 - k)]]
        S.append(tube(pts, [.016] * len(pts), 4))
        for i, p in enumerate(pts[1:]):
            q = i * 2.2 + k; d = V((math.cos(q), math.sin(q), .5)); w = V((-math.sin(q), math.cos(q), 0)) * .045
            bm = bmesh.new(); v = [bm.verts.new(x) for x in (p, p + d * .14 + w, p + d * .32, p + d * .14 - w)]; bm.faces.new(v); bm.faces.new([bm.verts.new(x.co) for x in v[::-1]]); me = bpy.data.meshes.new("k"); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new("k", me); bpy.context.collection.objects.link(o); L.append(o)
    done("Kelp", [join(S + L, "Kelp_Stems")], ao=.2, sharp=False)


def Turtle():
    """Swims to -Y, .9 long. Fins with pivots."""
    reset(); sh = lathe([(0, .16), (.12, .145), (.24, .09), (.30, .02), (.28, -.01), (0, -.05)], 14); sh.data.transform(Matrix.Diagonal((1, 1.18, 1, 1)))
    skin = join([ball((0, -.44, .03), (.075, .105, .07), sub=2), tube([(0, -.30, .02), (0, -.40, .03)], [.06, .055], 8), cone((0, .33, 0), (0, .43, -.01), .035)], "Turtle_Skin"); eyes = join([ball((s * .06, -.48, .05), .014, sub=1) for s in (1, -1)], "Eye_Eyes"); out = [join([sh], "TurtleShell_Shell"), skin, eyes]
    for s, n in ((1, "L"), (-1, "R")):
        f = fuse([tube([(s * .22, -.22, .01), (s * .42, -.24, 0), (s * .60, -.06, -.02)], [.05, .06, .015])], "Turtle_Fin" + n, .012, 2, 200); f.data.transform(Matrix.Diagonal((1, 1, .5, 1))); pivot(f, (s * .22, -.22, 0)); out.append(f)
        b = fuse([tube([(s * .17, .26, 0), (s * .27, .38, -.01)], [.045, .02])], "Turtle_Back" + n, .012, 2, 90); pivot(b, (s * .17, .26, 0)); out.append(b)
    done("Turtle", out, {"TurtleShell_Shell": lambda p, n: mix((1, 1, 1), (.35, .3, .2), step(.05, .22, abs(math.sin(p.x * 13) * math.sin(p.y * 11 + .8)) < .25))}, ao=.3, sharp=False)


def Jelly():
    """Hangs under its origin; .3 wide."""
    reset(); hat = lathe([(0, .13), (.08, .115), (.14, .06), (.155, 0), (.13, .012), (0, .05)], 14); arms = [tube([(.10 * math.cos(a), .10 * math.sin(a), 0), (.12 * math.cos(a + .4), .12 * math.sin(a + .4), -.18), (.08 * math.cos(a + .9), .08 * math.sin(a + .9), -.42), (.10 * math.cos(a + 1.2), .10 * math.sin(a + 1.2), -.62)], [.008, .007, .006, .002], 4) for a in [TAU * i / 7 for i in range(7)]]
    done("Jelly", [join([hat], "Jelly_Hat"), join(arms, "Jelly_Arms")], ao=0, sharp=False)


def SubWreck():
    """A small yellow submarine that didn't make it. 4 m, nose = -Y."""
    reset(); hull = turn(lathe([(0, 1.95), (.35, 1.85), (.72, 1.45), (.85, .8), (.85, -.7), (.6, -1.45), (.25, -1.95), (0, -2.0)], 18), 90, "X"); at(hull, (0, 0, .85))
    tower = [cyl((0, .1, 1.5), (0, .1, 2.15), .36, .32, 14, .04), tube([(.1, .2, 2.1), (.1, .2, 2.6), (.1, .0, 2.65)], [.04] * 3, 8)]
    ports = [ring((s * .845, y, .95), .17, .035, (90, 0, 90), 16, 6) for s in (1, -1) for y in (-.7, 0, .7)] + [turn(ring((0, 0, 0), .42, .05, a=20, b=6), 90, "X")]; at(ports[-1], (0, -1.55, .92))
    panes = [turn(cyl((0, 0, -.01), (0, 0, .01), .16, seg=14), 90, "Y") for _ in range(6)]
    for o, (s, y) in zip(panes, [(s, y) for s in (1, -1) for y in (-.7, 0, .7)]): at(o, (s * .845, y, .95))
    prop = [box((0, 2.05, .85), (.9, .04, .16), (0, 35, 0), .02, 1), box((0, 2.05, .85), (.9, .04, .16), (0, 125, 0), .02, 1)] + [flatbox((0, 1.6, .85), (1.5, .5, .06), .02), flatbox((0, 1.6, .85), (.06, .5, 1.5), .02)]
    rust = lambda p, n: mix((1, 1, 1), (.42, .27, .18), step(-.02, .28, noise.fractal(p * 1.7, 1, 2, 4) + .25 * step(.7, .1, p.z)))
    done("SubWreck", [join([hull] + tower, "Banana_Hull"), join(ports + prop, "Rust_Ports"), join(panes, "Shadow_Panes")], {"Banana_Hull": rust}, ao=.5, dist=.6)


ALL = [LabWall, LabPost, LabArch, LabTruss, LabLamp, LabSofa, LabIsland, Microscope, Glassware, RobotArm, DrumKit, Guitar, GuitarStand, Amp, MicStand, SpeakerStack, StageLight,
       WhackBox, Mallet, HoopCage, ClawBox, ClawHand, TrophyCup, Plinth, TrophyCase, CoralFan, CoralTubes, CoralBrain, Kelp, Turtle, Jelly, SubWreck]
if __name__ == "__main__":
    want = sys.argv[1:]
    for f in ALL:
        if not want or f.__name__ in want: f()

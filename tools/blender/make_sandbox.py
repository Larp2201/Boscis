"""Builds the sandbox's gadgets: trampoline, fan, booster and so on. Run: python3 tools/blender/make_sandbox.py [Name ...]   (pip install bpy)

Everything stands on the ground at the origin, front towards -Y (forward in the game).
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_dressup import *
from make_dressup import _cut

def Trampoline():
    reset(); n = 12; R = .95
    legs = [tube([(s * .62, -.55, .36), (s * .70, -.55, .02), (s * .70, .55, .02), (s * .62, .55, .36)], [.024] * 4, 8) for s in (1, -1)]
    springs = [tube([P(a, .74, .37), P(a, .92, .38)], [.011, .011], 6) for a in [k * math.tau / 28 for k in range(28)]]
    pad = lathe([(0, .352), (.40, .355), (.76, .368), (.76, .374), (0, .360)], 34); rim = [ring((0, 0, .38), R, .032, a=36, b=8)]; pads = squash(ring((0, 0, 0), .895, .09, a=36, b=8), lambda v: (v.x, v.y, v.z * .16 + .402))
    done("Trampoline", [join([pad], "Black_Mat"), join(rim + legs, "Metal_Frame"), join(springs, "Silver_Springs"), join([pads], "PaintBlue_Rim")], 2600, ao=.4)

def SpeedPad():
    reset(); arrows = [disc3([(-.42, y), (0, y - .28), (.42, y), (.42, y + .16), (0, y - .12), (-.42, y + .16)], .062, .012) for y in (-.28, .08, .44)]
    done("SpeedPad", [join([box((0, 0, .03), (1.2, 1.6, .06), bevel=.02)], "Gunmetal_Base"), join(flat(both(box((.56, 0, .045), (.05, 1.45, .05), bevel=.012))), "NeonOrange_Rails"), join(arrows, "Yellow_Arrows")], ao=.25)

def disc3(pts, z, t): return loft([[(x, y, z) for x, y in pts], [(x, y, z + t) for x, y in pts]])

def BigFan():
    """The blades are their own part: they turn round the middle of the ring."""
    reset(); c = .82; rings = [ring((0, y, c), .70, .026, (90, 0, 0), 32, 8) for y in (-.14, .14)] + [tube([(math.cos(a) * .70, -.14, c + math.sin(a) * .70), (math.cos(a) * .70, .14, c + math.sin(a) * .70)], [.012] * 2, 6) for a in [k * math.tau / 10 for k in range(10)]]
    guard = [ring((0, y, c), r, .006, (90, 0, 0), 28, 5) for y in (-.15, .15) for r in (.18, .36, .54)] + [tube([(math.cos(a) * .06, y, c + math.sin(a) * .06), (math.cos(a) * .70, y, c + math.sin(a) * .70)], [.005] * 2, 4) for y in (-.15, .15) for a in [k * math.tau / 12 for k in range(12)]]
    base = [box((s * .5, 0, .05), (.12, .72, .10), bevel=.03) for s in (1, -1)] + [tube([(s * .5, 0, .08), (s * .62, 0, .42), (s * .73, 0, c)], [.032] * 3, 8) for s in (1, -1)] + [box((0, 0, .06), (.95, .09, .07), bevel=.02), cyl((0, .15, c), (0, .30, c), .13, seg=18, bevel=.02)]
    blades = [cyl((0, -.05, c), (0, .06, c), .095, seg=16, bevel=.015)]
    for k in range(5):
        a = k * math.tau / 5; d = V((math.cos(a), 0, math.sin(a))); s = V((-d.z, 0, d.x)); R = []
        for r, w, tw in ((.08, .05, .06), (.30, .14, .065), (.52, .17, .05), (.62, .12, .035)):
            m = V((0, 0, c)) + d * r; R.append([m - s * w + V((0, tw, 0)), m + s * w - V((0, tw, 0)), m + s * w - V((0, tw - .010, 0)), m - s * w + V((0, tw + .010, 0))])
        blades.append(loft(R))
    done("BigFan", [join(rings + base, "Olive_Frame"), join(guard, "Metal_Guard"), pivot(join(blades, "Yellow_Blades"), (0, 0, c))], 2800, ao=.35)

def MagnetBall():
    reset(); r = .30; z = .32; top = lathe([(0, z + r)] + [(r * math.sin(a), z + r * math.cos(a)) for a in [math.radians(x) for x in range(12, 82, 10)]] + [(r * .99, z + .045)], 28); low = lathe([(r * .99, z - .045)] + [(r * math.sin(a), z + r * math.cos(a)) for a in [math.radians(x) for x in range(100, 172, 10)]] + [(0, z - r)], 28)
    band = [ring((0, 0, z), r * .985, .035, a=32, b=8)]; bolts = [ball(P(a, r + .028, z), .017, sub=1) for a in [k * math.tau / 12 for k in range(12)]]; poles = [cyl((0, 0, z + r - .012), (0, 0, z + r + .03), .07, seg=16, bevel=.01), cyl((0, 0, z - r + .012), (0, 0, z - r - .015), .07, seg=16, bevel=.004)]
    done("MagnetBall", [join([top], "Red_North"), join([low], "PaintBlue_South"), join(band + bolts + poles, "Metal_Band")], ao=.3)

def Booster():
    """A rocket to stick on things. It pushes towards its nose (up)."""
    reset(); body = lathe([(.0, .95), (.05, .90), (.11, .78), (.135, .64), (.14, .30), (.12, .22), (0, .22)], 24); noz = lathe([(.07, .235), (.075, .17), (.125, .04), (.115, .04), (.065, .16), (0, .16)], 22)
    fins = []
    for k in range(3):
        a = k * math.tau / 3 + .5; d = V((math.cos(a), math.sin(a), 0)); s = V((-d.y, d.x, 0)) * .010; prof = [(.12, .44), (.25, .24), (.25, .06), (.12, .22)]; fins.append(loft([[d * r + s + V((0, 0, z)) for r, z in prof], [d * r - s + V((0, 0, z)) for r, z in prof]]))
    bands = [lathe([(.1385, z), (.143, z + .003), (.143, z + .032), (.1385, z + .035)], 24) for z in (.36, .58)]; win = [ball((0, -.132, .47), (.045, .018, .045), sub=2)]
    done("Booster", [join([body], "White_Hull"), join(fins + bands, "Red_Fins"), join([noz], "Gunmetal_Nozzle"), join(win, "Glass_Port")], ao=.4)

def Doorway():
    """The frame of a portal; the game draws what's inside."""
    reset(); c = 1.0; fr = [squash(ring((0, 0, 0), .80, .075, (90, 0, 0), 40, 10), lambda v: (v.x * .84, v.y, v.z * 1.15 + c))]; inner = [squash(ring((0, -.0, 0), .725, .018, (90, 0, 0), 40, 6), lambda v: (v.x * .84, v.y, v.z * 1.15 + c))]
    cl = [box((math.cos(a) * .80 * .84, 0, math.sin(a) * .80 * 1.15 + c), (.16, .22, .13), (0, -math.degrees(a), 0), bevel=.02) for a in [k * math.tau / 8 + .39 for k in range(8)]]; base = [box((0, 0, .045), (1.15, .75, .09), bevel=.025), box((0, 0, .10), (.72, .42, .06), bevel=.02)]
    done("Doorway", [join(fr + base, "Gunmetal_Frame"), join(cl, "Hull_Clamps"), join(inner, "NeonBlue_Glow")], 2300, ao=.35)

def BeachBall():
    reset(); out = {}
    for k in range(6):
        bm = bmesh.new(); n, m = 5, 12; a0 = k * math.tau / 6; g = [[bm.verts.new((.36 * math.sin(math.pi * j / m) * math.cos(a0 + math.tau / 6 * i / n), .36 * math.sin(math.pi * j / m) * math.sin(a0 + math.tau / 6 * i / n), .36 - .36 * math.cos(math.pi * j / m))) for i in range(n + 1)] for j in range(m + 1)]
        for j in range(m):
            for i in range(n): bm.faces.new((g[j][i], g[j][i + 1], g[j + 1][i + 1], g[j + 1][i]))
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.0005); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); me = bpy.data.meshes.new("s"); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new("s", me); bpy.context.collection.objects.link(o)
        for p in me.polygons:
            if p.normal.dot(p.center - V((0, 0, .36))) < 0: p.flip()
        out.setdefault(("White", "Red", "White", "Yellow", "White", "PaintBlue")[k], []).append(o)
    done("BeachBall", [join(o, c + "_Panels") for c, o in out.items()] + [join([cyl((0, 0, .712), (0, 0, .726), .035, seg=14, bevel=.004)], "Silver_Cap")], ao=0)

def BowlingBall():
    reset(); b = ball((0, 0, .16), .16, sub=4)
    for p in ((-.028, -.03), (.028, -.03), (0, .035)): b = _cut(b, cyl((p[0], p[1], .25), (p[0], p[1], .40), .017, seg=12))
    done("BowlingBall", [join([b], "Purple_Ball")], ao=.5, dist=.03)

def Pin():
    reset(); done("Pin", [join([lathe([(0, 0), (.055, 0), (.062, .03), (.095, .18), (.098, .24), (.080, .34), (.046, .43), (.042, .47), (.056, .54), (.054, .58), (.030, .615), (0, .622)], 22)], "White_Pin"), join([lathe([(r, z), (r + .003, z + .002), (r1 + .003, z1 - .002), (r1, z1)], 22) for r, z, r1, z1 in ((.0590, .400, .0490, .425), (.0435, .448, .0425, .468))], "Red_Stripes")], ao=.3)

def DiscoBall():
    reset(); r = .34; tiles, dark = [], []
    for j in range(1, 13):
        t = math.pi * j / 13; n = max(4, round(26 * math.sin(t)))
        for i in range(n):
            a = i * math.tau / n + j * .2; d = V((math.sin(t) * math.cos(a), math.sin(t) * math.sin(a), math.cos(t))); s = V((-math.sin(a), math.cos(a), 0)); u = d.cross(s); w = min(.036, math.pi * r * math.sin(t) / n * .92); q = d * (r + .004)
            bm = bmesh.new(); f = bm.faces.new([bm.verts.new(q + s * x * w + u * y * .036 + V((0, 0, r))) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]); f.normal_update()
            if f.normal.dot(d) < 0: f.normal_flip()
            me = bpy.data.meshes.new("t"); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new("t", me); bpy.context.collection.objects.link(o); (tiles if (i * 7 + j * 3) % 4 else dark).append(o)
    done("DiscoBall", [join([ball((0, 0, r), r, sub=3)], "Black_Core"), join(tiles, "Silver_Tiles"), join(dark, "Hull_Tiles"), join([cyl((0, 0, 2 * r), (0, 0, 2 * r + .06), .035, seg=12, bevel=.005), ring((0, 0, 2 * r + .085), .03, .008, (90, 0, 0), 14, 6)], "Gold_Hook")], 3000, ao=0)

def FireworkBox():
    reset(); tubes = [lathe([(.052, .0), (.055, .0), (.055, .30), (.046, .30), (.046, .20), (0, .20)], 14) for _ in range(9)]
    for k, o in enumerate(tubes): squash(o, lambda c, k=k: (c.x + (k % 3 - 1) * .13, c.y + (k // 3 - 1) * .13, c.z + .08))
    cols = [join([o for k, o in enumerate(tubes) if k % 3 == m], c) for m, c in enumerate(("Red_Tubes", "Yellow_Tubes", "PaintBlue_Tubes"))]
    crate = [box((0, 0, .02), (.52, .52, .04), bevel=.006)] + [box((x * .25, y * .25, z), (.02 + .50 * abs(y), .02 + .50 * abs(x), .09), bevel=.006) for x, y in ((1, 0), (-1, 0), (0, 1), (0, -1)) for z in (.09, .22)] + [box((sx * .235, sy * .235, .15), (.04, .04, .29), bevel=.005) for sx in (1, -1) for sy in (1, -1)]
    fuse = [tube([(.0, -.26, .30), (.03, -.31, .26), (.0, -.36, .16), (.04, -.40, .06)], [.007] * 4, 6)]
    done("FireworkBox", cols + [join(crate, "Plank_Crate"), join(fuse, "Rope_Fuse")], ao=.45)

def SmokeMachine():
    reset(); done("SmokeMachine", [join([box((0, .05, .22), (.46, .62, .32), bevel=.03)] + flat(both(box((.17, .05, .03), (.06, .5, .06), bevel=.012))), "Black_Case"), join([lathe_y([(.05, 0), (.06, .0), (.085, .14), (.075, .14)], (0, -.26, .24))] + [tube([(-.2, .05, .38), (-.2, .05, .47), (.2, .05, .47), (.2, .05, .38)], [.014] * 4, 8)], "Metal_Nozzle"), join([cyl((.12, -.262, .13), (.12, -.272, .13), .02, seg=12)], "NeonGreen_Lamp"), join([box((0, .05 + y, .383), (.3, .02, .006), bevel=0) for y in (-.18, -.12, -.06, .0)], "Gunmetal_Vents")], ao=.35)

def lathe_y(prof, at): return squash(lathe(prof, 18), lambda c: (c.x + at[0], -c.z + at[1], c.y + at[2]))

def Ramp():
    reset(); deck = loft([[(x, -1.3, 0), (x, -1.3, .02), (x, 1.0, .80), (x, 1.0, .72)] for x in (-.8, .8)]); legs = [box((s * .7, .9, .37), (.08, .08, .74), bevel=.01) for s in (1, -1)] + [box((s * .7, .1, .24), (.08, .08, .46), bevel=.01) for s in (1, -1)] + [box((0, .9, .2), (1.4, .05, .1), bevel=.008)]
    stripes = [loft([[(x0, y, .02 + (y + 1.3) * .339 + .004) for y in (y0, y0 + .22)] + [(x1, y, .02 + (y + 1.3) * .339 + .004) for y in (y0 + .22, y0)], [(x0, y, .02 + (y + 1.3) * .339 - .006) for y in (y0, y0 + .22)] + [(x1, y, .02 + (y + 1.3) * .339 - .006) for y in (y0 + .22, y0)]]) for x0, x1 in ((-.79, -.68), (.68, .79)) for y0 in (-1.2, -.76, -.32, .12, .56)]
    done("Ramp", [join([deck], "Plank_Deck"), join(legs, "Bark_Legs"), join(stripes, "Yellow_Stripes")], ao=.4)

def Snowman():
    reset(); done("Snowman", [fuse([ball((0, 0, .30), (.36, .36, .32), sub=3), ball((0, 0, .75), (.26, .26, .25), sub=3), ball((0, 0, 1.10), (.185, .185, .18), sub=3)], "White_Snow", .012, 4, 1100), join([ball((x, y, z), r, sub=2) for x, y, z, r in ((-.065, -.168, 1.15, .020), (.065, -.168, 1.15, .020), (0, -.262, .84, .022), (0, -.270, .74, .022), (0, -.262, .64, .022))] + [ball((x, -.178 + abs(x) * .3, 1.035 + 2.6 * x * x), .011, sub=1) for x in (-.07, -.035, 0, .035, .07)], "Black_Coal"), join([cone((0, -.17, 1.10), (.01, -.36, 1.085), .028, .003, 10)], "Orange_Carrot"), join([tube([(s * .22, 0, .80), (s * .42, -.02, .92), (s * .58, -.04, 1.04)], [.016, .013, .008], 6) for s in (1, -1)] + [tube([(s * .45, -.02, .94), (s * .50, -.05, 1.06)], [.009, .005], 5) for s in (1, -1)], "Bark_Arms"), join([ring((0, 0, .945), .165, .040, a=26, b=8), tube([(.10, -.14, .94), (.13, -.21, .80), (.12, -.235, .66)], [.038, .036, .034], 8)], "Red_Scarf")], 2600, ao=.4, sharp=False)

def Dynamite():
    reset(); st = [cyl((x, y, 0), (x, y, .42), .055, seg=16, bevel=.006) for x, y in [(0, 0)] + [P(a, .112, 0)[:2] for a in [k * math.tau / 6 for k in range(6)]]]; tape = [lathe([(.166, z), (.172, z + .003), (.172, z + .045), (.166, z + .048)], 12) for z in (.09, .28)]
    clock = [box((0, -.185, .21), (.17, .05, .12), bevel=.01)]; dig = [box((x, -.212, .215), (.028, .004, .05), bevel=0) for x in (-.05, -.015, .025, .06)]; wire = [tube([(x, -.20, .26), (x * 1.6, -.17, .40), (x * .6, -.08, .46), (0, 0, .43)], [.006] * 4, 5) for x in (.05, -.05)]
    done("Dynamite", [join(st, "Red_Sticks"), join(tape + clock, "Black_Tape"), join(dig, "NeonRed_Digits"), join(wire, "Yellow_Wires")], ao=.4)

ALL = [Trampoline, SpeedPad, BigFan, MagnetBall, Booster, Doorway, BeachBall, BowlingBall, Pin, DiscoBall, FireworkBox, SmokeMachine, Ramp, Snowman, Dynamite]
if __name__ == "__main__":
    for f in ALL:
        if len(sys.argv) < 2 or f.__name__ in sys.argv[1:]: f()

"""The water towers: two round concrete tanks on pillars, a bridge between them and what stands round them.
Run: python3 tools/blender/make_towers.py [Name ...]   Front = -Y (Unity's +Z), origin on the ground."""
import os, sys, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
from make_props import cyl, lathe, crisp, speck
from make_town import mesh
from make_island import b, at, beam, bar, out, T

def rain(top, low, dark=.5):
    """Old concrete: dirt runs down from the edge, and it's darker near the bottom."""
    def f(p, n):
        q = math.atan2(p.y, p.x) * 9; run = noise.fractal(V((math.cos(q / 9) * 7, math.sin(q / 9) * 7, p.z * .09)), 1, 2, 4); k = max(0, min(1, (p.z - low) / max(.1, top - low)))
        if abs(n.z) > .7: s = 1 + noise.fractal(V(p) * .35, 1, 2, 4) * .28; return (s, s * .99, s * .95)
        s = 1 - dark * max(0, run) * (.45 + .55 * k) - .12 * (1 - k); g = 1 - .06 * max(0, run); return (s, s * g, s * g * .96)
    return f
def ang(q, r, z=0): return V((r * math.cos(q), r * math.sin(q), z))
def bow(q0, q1, r0, r1, z0, z1, n):
    """A piece of a ring, four sides and two ends. z0 and z1: how high it lies at both ends (z: its top; it's .16 thick)."""
    v = []; f = []
    for i in range(n + 1):
        t = i / n; q = q0 + (q1 - q0) * t; z = z0 + (z1 - z0) * t; v += [ang(q, r0, z - .16), ang(q, r1, z - .16), ang(q, r1, z), ang(q, r0, z)]
    for i in range(n):
        for k in range(4): f.append((i * 4 + k, i * 4 + (k + 1) % 4, i * 4 + 4 + (k + 1) % 4, i * 4 + 4 + k))
    return mesh("bow", v, f + [(3, 2, 1, 0), (n * 4, n * 4 + 1, n * 4 + 2, n * 4 + 3)])
def pipe(pts, r, seg=6):
    """Straight bits from point to point: a handrail that costs little."""
    v = []; f = []; pts = [V(p) for p in pts]
    for i, p in enumerate(pts):
        d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized(); s = d.cross(V((0, 0, 1))).normalized() if abs(d.z) < .99 else V((1, 0, 0)); u = s.cross(d)
        v += [p + (s * math.cos(k / seg * T) + u * math.sin(k / seg * T)) * r for k in range(seg)]
    for i in range(len(pts) - 1):
        for k in range(seg): f.append((i * seg + k, i * seg + (k + 1) % seg, (i + 1) * seg + (k + 1) % seg, (i + 1) * seg + k))
    return mesh("pipe", v, f + [tuple(range(seg))[::-1], tuple(range(len(pts) * seg - seg, len(pts) * seg))])
def fence(q0, q1, r, z0, z1, n, high=1.05):
    """Posts and two rails along a piece of a ring."""
    P = [ang(q0 + (q1 - q0) * i / n, r, z0 + (z1 - z0) * i / n) for i in range(n + 1)]; up = V((0, 0, 1))
    return [cyl(p, p + up * high, .03, seg=6) for p in P] + [pipe([p + up * high for p in P], .035), pipe([p + up * high * .52 for p in P], .022)]
def tank(R, H, B, ribs, posts, seg=96):
    """R: how wide. H: the top. B: where the tank starts. Back come the concrete and the shaft."""
    # (the rim stands 45 cm above the roof: enough to stop at, low enough to fall over)
    shell = lathe([(3.2, B - .7), (R * .55, B - .75), (R - 1.4, B - .35), (R - .1, B + .5), (R - .1, H - .55), (R + .28, H - .4), (R + .28, H + .45), (R - .1, H + .45), (R - .14, H + .02), (R * .86, H + .06), (R * .7, H + .1), (R * .55, H + .14), (R * .4, H + .18), (R * .25, H + .21), (R * .1, H + .23), (0, H + .24)], seg)
    con = [shell]
    for i in range(ribs):
        q = (i + .5) / ribs * T; o = b((R + .06, 0, (B + H) / 2 + .02), (.36, .34, H - B - 1.0)); o.data.transform(Matrix.Rotation(q, 4, "Z")); con.append(o)
    con.append(lathe([(R - 3.0, B - 2.0), (R - 1.0, B - 2.0), (R - .8, B - 1.8), (R - .8, B - .4), (R - 3.2, B - .4), (R - 3.2, B - 1.8), (R - 3.0, B - 2.0)], 64)) # the beam they stand under
    for i in range(posts):
        q = i / posts * T; v = []; f = []; rows = [(0, 1.05, .75), (1.2, .8, .62), (B * .62, .7, .55), (B - 3.6, .85, .6), (B - 1.9, 1.9, .95)]
        for z, a, c in rows: v += [(R - 1.9 + x * a, y * c, z) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
        for k in range(len(rows) - 1): f += [(k * 4 + j, k * 4 + (j + 1) % 4, k * 4 + 4 + (j + 1) % 4, k * 4 + 4 + j) for j in range(4)]
        o = mesh("post", v, f); o.data.transform(Matrix.Rotation(q, 4, "Z")); con.append(o)
    for z in ((B * .5,) if B > 14 else ()): con.append(lathe([(R - 2.3, z - .35), (R - 1.5, z - .35), (R - 1.5, z + .35), (R - 2.3, z + .35), (R - 2.3, z - .35)], posts * 2))
    con += [lathe([(3.0, 0), (3.0, B - .6)], 32), lathe([(R + 1.0, 0), (R + 1.0, .12), (0, .14)], 48)]
    return con
def shaft_door(q=-T / 4):
    d = [b((0, -3.02, 1.2), (1.3, .16, 2.2), bevel=.02), b((0, -3.12, 1.75), (.8, .03, .5))]; fr = [b((s * .72, -3.05, 1.2), (.14, .24, 2.4)) for s in (-1, 1)] + [b((0, -3.05, 2.37), (1.58, .24, .14))]
    return d, fr

BIG = (15.2, 36.0, 20.0); LOW = (15.0, 20.0, 10.0)
def WaterTowerBig():
    """36 m to the roof. A stair winds round the tank, from a gap in the rim down to the gallery it stands on (20 m); the bridge starts there, on the +X side."""
    reset(); R, H, B = BIG; con = tank(R, H, B, 56, 16); door, frame = shaft_door()
    green = []; steel = []; q0, q1 = math.radians(205), math.radians(5); n = 72 # (the top of the stair, its foot)
    r0, r1 = R + .3, R + 2.0; top, foot = H + .45, B + .2
    # the gallery, all the way round, on brackets
    steel.append(bow(0, T, r0 - .4, r1 + .3, foot, foot, 72)); green += fence(math.radians(7), T - math.radians(7), r1 + .24, foot, foot, 58)
    for i in range(32): q = (i + .5) / 32 * T; steel.append(bar(ang(q, r1 + .1, foot - .2), ang(q, R - .1, foot - 1.5), .12, .16))
    # the stair: treads, two strings, a rail
    for i in range(n):
        t = i / n; q = q0 + (q1 - q0) * t; z = top + (foot - top) * t; o = b(((r0 + r1) / 2 + .02, 0, 0), (r1 - r0, .72, .07)); o.data.transform(Matrix.Translation((0, 0, z - .03)) @ Matrix.Rotation(q + (q1 - q0) / n / 2, 4, "Z")); steel.append(o)
    for r in (r0 + .03, r1): v = [ang(q0 + (q1 - q0) * i / n, r, top + (foot - top) * i / n - .12) for i in range(n + 1)]; green.append(pipe(v, .1, 4))
    green += fence(q0, q1, r1, top, foot, 48)
    for i in range(1, 18): t = i / 18; q = q0 + (q1 - q0) * t; z = top + (foot - top) * t; steel.append(bar(ang(q, r1, z - .2), ang(q, R - .1, z - 1.3), .09, .12))
    # the landing at the top
    steel.append(bow(q0, q0 + .16, r0 - .5, r1, top, top, 3)); green += fence(q0, q0 + .16, r1, top, top, 2) + [bar(ang(q0 + .16, r0, top + 1.05), ang(q0 + .16, r1, top + 1.05), .06)]
    out("WaterTowerBig", {"Concrete_Tank": con, "Gunmetal_Steps": steel, "FenceGreen_Rails": green, "Rust_Door": door, "Gunmetal_Frame": frame}, paints={"Concrete_Tank": rain(H, B), "Rust_Door": speck(.3, 3)}, ao=.55, dist=2.5)
def WaterTowerLow():
    """20 m to the roof, as high as the other one's gallery. The bridge arrives on the -X side, where the rim has a step."""
    reset(); R, H, B = LOW; con = tank(R, H, B, 52, 14); door, frame = shaft_door(); green = []; steel = [b((-R - .1, 0, H + .34), (1.5, 2.0, .16)), b((-R + .95, 0, H + .2), (.7, 2.0, .18))]
    q = T / 2 - .5; bars = [ang(q, R + .55, z) for z in (1.6, H + 1.4)]; side = V((-math.sin(q), math.cos(q), 0)) * .28 # a ladder with hoops, up the outside
    green += [cyl(bars[0] + side * s, bars[1] + side * s, .035, seg=6) for s in (-1, 1)] + [cyl(ang(q, R + .55, 1.8 + i * .34) - side, ang(q, R + .55, 1.8 + i * .34) + side, .02, seg=5) for i in range(int((H - .6) / .34))]
    for i in range(12): z = 3.5 + i * 1.5; green.append(pipe([ang(q, R + .55, z) + side * 1.25 * math.cos(a) + ang(q, .75 * math.sin(a)) for a in [k / 7 * T / 2 for k in range(8)]], .025, 4))
    for i in range(6): z = 10.6 + i * 1.8; steel.append(bar(ang(q, R, z), ang(q, R + .55, z), .06))
    out("WaterTowerLow", {"Concrete_Tank": con, "Gunmetal_Steps": steel, "FenceGreen_Rails": green, "Rust_Door": door, "Gunmetal_Frame": frame}, paints={"Concrete_Tank": rain(H, B), "Rust_Door": speck(.3, 3)}, ao=.55, dist=2.5)
def TowerBridge():
    """One bay of the bridge, 6 m along X, 2 wide: you walk on its floor at 0, the truss is under it and beside it."""
    reset(); L = 6.0; W = 1.0; steel = [b((0, 0, -.05), (L, 2 * W, .08))] + [b((x * L / 6 - L / 2 + L / 12, 0, -.13), (.08, 2 * W, .1)) for x in range(6)]; green = []
    for s in (-1, 1):
        green += [b((0, s * W, 1.1), (L, .08, .08)), b((0, s * W, -.1), (L, .1, .16)), b((0, s * W * .8, -1.1), (L, .1, .1)), b((0, s * W, .55), (L, .04, .05))]
        for i in range(4): x = -L / 2 + i * L / 3; green.append(bar((x, s * W, -.1), (x, s * W, 1.1), .06))
        for i in range(3): x = -L / 2 + i * L / 3; green += [bar((x, s * W * .8, -1.1), (x + L / 6, s * W, -.12), .06), bar((x + L / 6, s * W, -.12), (x + L / 3, s * W * .8, -1.1), .06)]
    for i in range(4): x = -L / 2 + i * L / 3; steel.append(bar((x, -W * .8, -1.1), (x, W * .8, -1.1), .07))
    out("TowerBridge", {"Gunmetal_Floor": steel, "FenceGreen_Truss": green}, ao=.4, dist=.8)
def RoofHut():
    """Where the stair inside the tower comes out: 3.4 x 2.8, a steel door, a slanted roof, a lamp and a cable box."""
    reset(); con = [mesh("h", [(x * 1.7, y * 1.4, z) for x in (-1, 1) for y, z in ((-1, 0), (1, 0), (1, 2.35), (-1, 2.8))], [(0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (3, 2, 6, 7), (4, 0, 3, 7)])]
    m = con[0].modifiers.new("b", "BEVEL"); m.width = .04; m.segments = 2; bpy.context.view_layer.objects.active = con[0]; bpy.ops.object.modifier_apply(modifier="b")
    roof = [bar((0, -1.75, 2.93), (0, 1.75, 2.34), 3.9, .12)]; door = [b((-.3, -1.43, 1.07), (1.05, .08, 2.1), bevel=.015), b((-.3, -1.48, 1.6), (.6, .02, .5), bevel=.01)]; fr = [b((-.3 + s * .6, -1.44, 1.1), (.12, .16, 2.2)) for s in (-1, 1)] + [b((-.3, -1.44, 2.2), (1.32, .16, .12)), cyl((.08, -1.52, 1.05), (.08, -1.52, 1.25), .02, seg=8)]
    boxx = [b((1.05, -1.52, 1.35), (.5, .24, .75), bevel=.02), cyl((1.05, -1.5, 0), (1.05, -1.5, 1.0), .03, seg=8), cyl((1.05, -1.5, 1.7), (1.05, -1.5, 2.7), .03, seg=8)]; vents = [b((1.72, .1, 1.75), (.06, .8, .5))] + [b((1.76, .1, 1.55 + i * .09), (.05, .72, .03), (0, 35, 0)) for i in range(5)]
    lamp = [b((-.3, -1.6, 2.5), (.34, .26, .1), bevel=.02)]; glow = [b((-.3, -1.6, 2.43), (.26, .18, .05))]
    out("RoofHut", {"Concrete_Hut": con, "Zinc_Roof": roof, "FenceGreen_Door": door, "Gunmetal_Bits": fr + boxx + vents + lamp, "Light_Lamp": glow}, paints={"Concrete_Hut": rain(2.8, 0, .4)}, ao=.5, dist=.8)
def TankVent():
    """A mushroom of steel on a neck: air for the tank. 1.5 wide."""
    reset(); neck = [cyl((0, 0, 0), (0, 0, .12), .62, seg=24), cyl((0, 0, .1), (0, 0, .85), .4, seg=24)] + [bar(ang(i / 6 * T, .42, .5), ang(i / 6 * T, .66, .92), .05) for i in range(6)] + [cyl(ang(i / 8 * T, .53, .1), ang(i / 8 * T, .53, .17), .03, seg=6) for i in range(8)]
    cap = [lathe([(.42, .84), (.74, .82), (.78, .88), (.72, 1.0), (.45, 1.16), (0, 1.22)], 24)]
    out("TankVent", {"Gunmetal_Neck": neck, "Zinc_Cap": cap}, dist=.4)
def TankHatch():
    """The way into the water: a round lid on a collar, with a wheel, half open over the dark."""
    reset(); collar = [lathe([(.72, 0), (.72, .42), (.8, .42), (.8, .5), (.6, .5), (.6, .1)], 28)]; dark = [cyl((0, 0, .1), (0, 0, .14), .6, seg=24)]
    lid = lathe([(0, 0), (.82, 0), (.82, .06), (.3, .12), (0, .13)], 28); wheel = [ring((0, 0, .34), .24, .022, a=20, b=6), cyl((0, 0, .1), (0, 0, .36), .03, seg=8)] + [cyl(ang(i / 3 * T, .02, .34), ang(i / 3 * T, .24, .34), .016, seg=6) for i in range(3)]
    m = Matrix.Translation((0, .8, .5)) @ Matrix.Rotation(math.radians(-62), 4, "X") @ Matrix.Translation((0, -.8, 0))
    for o in [lid] + wheel: o.data.transform(m)
    out("TankHatch", {"Gunmetal_Collar": collar + [lid, b((0, .84, .46), (.5, .16, .16), bevel=.02)], "Black_Hole": dark, "Red_Wheel": wheel}, dist=.4)
def RadioMast():
    """A lattice mast, 13 m, with sector aerials, two dishes, a red light and wires to the roof."""
    reset(); H = 13.0; st = []; w = lambda z: .75 - .5 * z / H
    P = lambda i, z: ang(i / 3 * T + T / 12, w(z), z); n = 13
    st += [cyl(P(i, 0), P(i, H), .055, seg=6) for i in range(3)]
    for k in range(n):
        for i in range(3): st += [cyl(P(i, k), P((i + 1) % 3, k + 1), .022, seg=5), cyl(P((i + 1) % 3, k), P(i, k), .022, seg=5)]
    st += [cyl((0, 0, H - .2), (0, 0, H + 1.8), .035, seg=6), lathe([(.95, 0), (.95, .12), (0, .13)], 20)]; white = []; red = [ball((0, 0, H + 1.86), .11, sub=2)]
    for i in range(3): q = i / 3 * T; o = b((.95, 0, H - 1.6), (.16, .34, 2.0), bevel=.03); o.data.transform(Matrix.Rotation(q, 4, "Z")); white.append(o); st += [cyl(ang(q, .25, H - 1.6 + s), ang(q, .9, H - 1.6 + s), .025, seg=5) for s in (-.7, .7)]
    for z, q in ((7.4, .6), (9.2, 3.4)): d = lathe([(0, .0), (.3, .03), (.55, .13), (.62, .22), (.6, .23), (.3, .07), (0, .04)], 20); d.data.transform(Matrix.Rotation(q, 4, "Z") @ Matrix.Translation((w(z) + .12, 0, z)) @ Matrix.Rotation(math.radians(90), 4, "Y")); white.append(d); st += [cyl(ang(q, w(z) - .3, z), ang(q, w(z) + .15, z), .04, seg=6), cyl(ang(q, w(z) + .1, z), ang(q, w(z) + .6, z), .015, seg=5)]
    st += [cyl(ang(i / 3 * T + T / 12, 6.0, .0), P(i, 9.8), .014, seg=4) for i in range(3)] + [b(ang(i / 3 * T + T / 12, 6.0, .1), (.35, .35, .2), bevel=.02) for i in range(3)]
    out("RadioMast", {"Metal_Mast": st, "White_Aerials": white, "NeonRed_Light": red}, dist=.5)
def RoofPipes():
    """Two fat pipes on feet with a bend and a valve: 5.2 m long, up to your belly."""
    reset(); p = []; feet = []
    for y, r in ((-.32, .22), (.32, .16)): p += [cyl((-2.6, y, .42), (2.2, y, .42), r, seg=14), cyl((2.2, y, .42), (2.2, y, -.02), r, seg=14), ball((2.2, y, .42), r * 1.02, sub=2)] + [cyl((x - .04, y, .42), (x + .04, y, .42), r + .07, seg=14) for x in (-2.56, -.9, .8)] + [cyl((2.2, y, 0), (2.2, y, .06), r + .08, seg=14)]
    for x in (-2.0, 0, 1.6): feet += [b((x, 0, .1), (.16, 1.15, .2), bevel=.02), b((x, 0, .2), (.1, 1.05, .06))]
    red = [ring((.4, -.32, .98), .2, .025, a=18, b=6)] + [cyl((.4, -.32, .6), (.4, -.32, .99), .03, seg=8), cyl((.2, -.32, .98), (.6, -.32, .98), .018, seg=6), cyl((.4, -.52, .98), (.4, -.12, .98), .018, seg=6)]
    out("RoofPipes", {"Zinc_Pipes": p, "Concrete_Feet": feet, "Red_Valve": red}, dist=.4)
def Palisade():
    """Four metres of green steel fence: pointed pales, 2.4 high."""
    reset(); g = [b((0, .04, z), (4.0, .05, .06)) for z in (.4, 1.9)] + [b((-1.97, .06, 1.2), (.1, .1, 2.4))]
    for i in range(26):
        x = -1.95 + i * .156; v = [(x + dx, y, z) for dx, z in ((-.034, .08), (.034, .08), (.034, 2.2), (.017, 2.4), (0, 2.28), (-.017, 2.4), (-.034, 2.2)) for y in (-.012, .012)]; n = 7
        g.append(mesh("p", v, [tuple(range(0, 14, 2)), tuple(range(1, 14, 2))[::-1]] + [(k * 2, k * 2 + 1, (k * 2 + 3) % 14, (k * 2 + 2) % 14) for k in range(n)]))
    out("Palisade", {"FenceGreen_Fence": g}, dist=.4, ao=.35)
def LongFlats():
    """A long low block of flats: 48 x 11, four floors, balconies, three stairways with their own doors. Seen from up high."""
    reset(); w, d, h = 48.0, 11.0, 11.6; fl = 2.8; base = .5; walls = [b((0, 0, h / 2), (w, d, h))]; trim = [b((0, 0, h + .12), (w + .7, d + .7, .24)), b((0, 0, h + .4), (w - .6, d - .6, .4))]; gl = []; fr = []; bal = []; rai = []; band = [b((0, 0, .3), (w + .1, d + .1, .6))]
    lit = []; rng = random.Random(4)
    for s in (-1, 1):
        for k in range(4):
            z = base + .95 + k * fl + .55; band.append(b((0, s * d / 2, base + k * fl), (w + .06, .1, .18))) if k else None
            for i in range(16):
                x = -w / 2 + 1.5 + i * 3.0; stairs = s < 0 and i % 5 == 2
                if stairs: gl.append(b((x, s * (d / 2 + .03), z - 1.0), (1.3, .08, 1.0))); fr.append(b((x, s * (d / 2 + .01), z - 1.0), (1.46, .08, 1.16))); continue
                (lit if rng.random() < .22 else gl).append(b((x, s * (d / 2 + .02), z), (1.5, .08, 1.35))); fr += [b((x, s * (d / 2 + .0), z), (1.68, .1, 1.53)), b((x, s * (d / 2 + .06), z), (.06, .06, 1.35)), b((x, s * (d / 2 + .1), z - .8), (1.8, .22, .07))]
                if s > 0 and i % 2 == 1 and k: bal.append(b((x, s * (d / 2 + .6), z - 1.35), (2.6, 1.2, .14))); rai += [b((x, s * (d / 2 + 1.17), z - .85), (2.6, .05, .9))] + [b((x + e * 1.28, s * (d / 2 + .6), z - .85), (.05, 1.2, .9)) for e in (-1, 1)]
    for i in (2, 7, 12): x = -w / 2 + 1.5 + i * 3.0; trim += [b((x, -d / 2 - .8, 2.75), (2.6, 1.7, .16)), b((x - 1.1, -d / 2 - 1.5, 1.35), (.12, .12, 2.7)), b((x + 1.1, -d / 2 - 1.5, 1.35), (.12, .12, 2.7)), b((x, -d / 2 - .7, .1), (2.4, 1.4, .2))]; rai.append(b((x, -d / 2 - .03, 1.25), (1.2, .1, 2.2)))
    for x in (-18, -9, 0, 9, 18): trim.append(b((x, 1.5, h + 1.0), (1.4, .8, 1.3), bevel=.02))
    out("LongFlats", {"Harling_Walls": walls, "Concrete_Trim": trim + band + bal, "PaintWhite_Frames": fr, "MirrorGlass_Panes": gl, "NightGlow_Lit": lit, "FenceGreen_Doors": rai}, paints={"Harling_Walls": rain(h, 0, .3)}, dist=1.2)

if __name__ == "__main__":
    todo = sys.argv[1:] or ["WaterTowerBig", "WaterTowerLow", "TowerBridge", "RoofHut", "TankVent", "TankHatch", "RadioMast", "RoofPipes", "Palisade", "LongFlats"]
    for t in todo: globals()[t]()

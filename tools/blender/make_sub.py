"""The submarine you live in, what hunts round it, the packages, and the gear out of the locker.
Run: python3 tools/blender/make_sub.py [Name ...]   Front = -Y (Unity's +Z). The submarine: its deck is z = 0, bow towards -Y (from y = -14 to y = 16)."""
import os, sys, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
from make_props import cyl, lathe, crisp, loft, _cut, speck
from make_town import mesh
from make_island import b, at, beam, bar, out, dome
from make_levels import text
T = math.tau; R = 3.8; M = 1.3
S, C = math.sin, math.cos

def arc(r0, r1, a0, a1, y0, y1, n, m=1, mid=M):
    """A bent plate: from angle a0 to a1 (0 = +x, 90 = up), y0 to y1, between the two radii."""
    v, f = [], []
    for j in range(m + 1):
        y = y0 + (y1 - y0) * j / m
        for i in range(n + 1):
            a = math.radians(a0 + (a1 - a0) * i / n)
            v += [(r0 * C(a), y, mid + r0 * S(a)), (r1 * C(a), y, mid + r1 * S(a))]
    k = lambda j, i, s: (j * (n + 1) + i) * 2 + s
    for j in range(m):
        for i in range(n): f += [(k(j, i, 0), k(j, i + 1, 0), k(j + 1, i + 1, 0), k(j + 1, i, 0)), (k(j, i, 1), k(j + 1, i, 1), k(j + 1, i + 1, 1), k(j, i + 1, 1))]
        for i in (0, n): f.append((k(j, i, 0), k(j + 1, i, 0), k(j + 1, i, 1), k(j, i, 1)))
    for j in (0, m):
        for i in range(n): f.append((k(j, i, 0), k(j, i, 1), k(j, i + 1, 1), k(j, i + 1, 0)))
    return mesh("a", v, f)
def on(r, a): a = math.radians(a); return r * C(a), M + r * S(a)
def wheel(p, r, face=(0, 90, 0), t=.012):
    """A valve wheel: looks along +x by default."""
    o = [ring((0, 0, 0), r, t, (0, 0, 0), 20, 6), cyl((0, 0, -.03), (0, 0, .02), t * 1.9, seg=10)] + [beam((0, 0, 0), (r * C(i * T / 5), r * S(i * T / 5), 0), t * .7) for i in range(5)]
    m = Matrix.Translation(V(p)) @ Matrix.Rotation(math.radians(face[2]), 4, "Z") @ Matrix.Rotation(math.radians(face[1]), 4, "Y") @ Matrix.Rotation(math.radians(face[0]), 4, "X")
    for q in o: q.data.transform(m)
    return o
def gauge(p, r, to):
    """A round dial on a wall that looks towards 'to'."""
    p, d = V(p), V(to).normalized()
    u = d.cross(V((0, 0, 1))).normalized(); w = u.cross(d); a = 2.2 + p.y * 3.1
    return [cyl(p - d * .02, p + d * .035, r, seg=18)], [cyl(p + d * .035, p + d * .039, r * .86, seg=18)], [bar(p + d * .042, p + d * .042 + (u * C(a) + w * S(a)) * r * .7, .006, .003)]

def SubHull():
    """The pressure hull with its ribs and pipes inside, and the sail, the fins and the propeller outside. Open at the bow (the glass) and under the pool."""
    reset(); r = random.Random(3); h = .5; walls = [arc(R, 4.02, -19.5, 199.5, -14, 16, 26, 10)]
    lo = math.degrees(math.acos(1.65 / 4.02))                                                   # the hole under the pool
    bottom = [arc(3.86, 4.02, 199.5, 340.5, y0, y1, 14, k) for y0, y1, k in ((-14, 9.5, 8), (13.5, 16, 1))] + [arc(3.86, 4.02, 199.5, 360 - lo - .0, 9.5, 13.5, 8, 2) if 0 else arc(3.86, 4.02, 199.5, 180 + lo, 9.5, 13.5, 5, 2), arc(3.86, 4.02, 360 - lo, 340.5, 9.5, 13.5, 5, 2)]
    zb = M - math.sqrt(4.02 ** 2 - 1.65 ** 2)
    shaft = [b((s * 1.72, 11.5, zb / 2 - .05), (.14, 4.28, -zb - .05)) for s in (1, -1)] + [b((0, 11.5 + s * 2.07, zb / 2 - .05), (3.3, .14, -zb - .05)) for s in (1, -1)]
    rib = []
    for i in range(14):
        y = -13 + i * 2.2
        if min(abs(y + 2), abs(y - 6)) < .5: continue
        rib += [arc(3.62, 3.8, -19, 199, y - .03, y + .03, 24), arc(3.58, 3.63, -18.5, 198.5, y - .09, y + .09, 24)]
    strong = [arc(3.72, 3.8, a - .9, a + .9, -14, 16, 1, 1) for a in (18, 48, 132, 162)]
    pipes, red, flange, clamp = [], [], [], []
    for k, (a, q, rr) in enumerate(((64, 3.42, .075), (70, 3.44, .05), (75, 3.45, .035), (108, 3.43, .06), (114, 3.40, .09), (34, 3.5, .04), (150, 3.5, .045), (155.5, 3.5, .03))):
        x, z = on(q, a); dst = red if k in (1, 6) else pipes
        y = -13.9
        while y < 15.8:
            e = min(15.9, y + r.uniform(4.2, 6.4)); dst.append(cyl((x, y, z), (x, e, z), rr, seg=10)); flange += [cyl((x, e - .05, z), (x, e + .05, z), rr * 1.55, seg=12)]; y = e
        for y in range(-13, 16, 3): clamp.append(b((x * 1.045, y + .6, M + (z - M) * 1.045), (.03, .06, .03)))
    # Boxes, dials and cables on the walls, low enough to look at.
    boxes, dial, face, needle, cable = [], [], [], [], []
    for a, ys in ((8, (-12.4, -10.6, 3.2, 7.4, 14.2)), (172, (-12.8, -6.9, 2.9, 8.0, 14.6))):
        for y in ys:
            x, z = on(3.66, a); s = 1 if x > 0 else -1; boxes += [b((x - s * .02, y, z), (.16, .46, .58), (0, s * -a if s > 0 else 8, 0), bevel=.02), b((x - s * .115, y, z + .02), (.02, .36, .44), (0, s * -a if s > 0 else 8, 0), bevel=.008)]
            x2, z2 = on(3.64, a + s * 15); d1, d2, d3 = gauge((x2, y + .05, z2), .11, (-s, 0, -.25)); dial += d1; face += d2; needle += d3
            cable += [tube([(x, y - .1, z + .28), (x2, y - .16, z2 - .02), on(3.6, a + s * 30)[0:1] + (y - .2,) + on(3.6, a + s * 30)[1:]], [.014] * 3, 6)]
    rivet = []
    for i in range(7):
        y = -13 + i * 4.4
        for a in (24, 30, 36, 42, 138, 144, 150, 156):
            x, z = on(3.795, a); rivet.append(ball((x, y + .2, z), .022, sub=1))
    cap = [loft([[(q * C(i / 28 * T), y, M + q * S(i / 28 * T)) for i in range(28)] for q, y in ((4.02, 15.9), (4.02, 16.1), (3.75, 18.0), (2.9, 20.4), (1.8, 22.4), (.75, 23.9), (.3, 24.2))])]
    bulk = [cyl((0, 15.86, M), (0, 15.92, M), 3.8, seg=40)] + [bar((x, 15.8, M - 2.2), (x, 15.8, M + math.sqrt(3.7 ** 2 - x * x)), .09, .12) for x in (-2.4, -1.2, 0, 1.2, 2.4)]
    sail = [loft([[(w * k * C(i / 20 * T), y0 + l * .5 * S(i / 20 * T), z) for i in range(20)] for w, l, y0, z, k in ((.95, 6.4, -1.5, 5.0, 1), (.9, 6.2, -1.45, 7.2, 1), (.8, 5.8, -1.35, 8.3, 1), (.6, 5.2, -1.3, 8.55, 1))]), b((0, -1.5, 5.15), (2.3, 7.6, .25), bevel=.1)]
    wing = [loft([[(s * x, y0 + c * yy, z0 + zz * t) for yy, zz in ((-.5, 0), (-.25, .5), (.2, .45), (.5, 0), (.2, -.45), (-.25, -.5))] for x, c, y0, t in ((a0, 2.0, yy0, .28), (a1, 1.3, yy0 + .35, .14))]) for s in (1, -1) for a0, a1, yy0, z0 in ((.7, 3.9, -2.4, 7.0), (2.6, 5.0, 20.0, M))]
    tail = [loft([[(xx * t, y0 + c * yy, z) for yy, xx in ((-.5, 0), (-.25, .5), (.2, .45), (.5, 0), (.2, -.45), (-.25, -.5))] for z, c, y0, t in ((M + e * 1.5, 2.3, 20.2, .3), (M + e * 4.3, 1.3, 20.8, .14))]) for e in (1, -1)]
    mast = [cyl((0, -2.8, 8.4), (0, -2.8, 11.2), .09, seg=10), b((0, -2.86, 11.3), (.24, .34, .26), bevel=.05), cyl((.2, -1.2, 8.4), (.2, -1.2, 10.2), .05, seg=8), cyl((-.2, -.4, 8.4), (-.2, -.4, 9.6), .035, seg=8)]
    rail = [cyl((s * 1.15, -11, 5.7), (s * 1.15, 11, 5.7), .025, seg=6) for s in (1, -1)] + [cyl((s * 1.15, y, 5.0), (s * 1.15, y, 5.7), .025, seg=6) for s in (1, -1) for y in range(-11, 12, 2)]
    blades = []
    for i in range(7):
        a = i / 7 * T; u = V((C(a), 0, S(a))); w = V((-S(a), 0, C(a)))
        blades.append(loft([[tuple(V((0, 24.35, M)) + u * d + w * (c * e) * C(tw) + V((0, 1, 0)) * (c * e * S(tw) + th * g)) for e, g in ((-.5, 0), (0, .5), (.5, 0), (0, -.5))] for d, c, tw, th in ((.25, .35, 1.0, .09), (.9, .75, .7, .07), (1.6, .7, .45, .05), (2.0, .25, .3, .02))]))
    flood = [(x, y, z) for x in (3.0, -3.0) for y in (-9, 1) for z in (-1.9,)]; lamps = [cyl((x, y, z), (x * 1.16, y, z - .45), .2, .3, seg=14) for x, y, z in flood]; glow = [cyl((x * 1.16, y, z - .45), (x * 1.17, y, z - .47), .27, seg=14) for x, y, z in flood]
    weed = [ball((4.0 * C(a) * 1.0, y, M + 4.0 * S(a)), (r.uniform(.2, .6), r.uniform(.3, 1.1), r.uniform(.2, .5)), sub=2) for a, y in ((math.radians(r.uniform(200, 340)), r.uniform(-12, 8)) for _ in range(16))]
    out("SubHull", {"Zinc_Walls": walls, "HullDark_Outside": bottom + shaft + cap + sail + wing + tail, "Iron_Ribs": rib + strong + bulk + mast + rail + rivet, "PipeRust_Pipes": pipes + clamp, "PipeRed_Pipes": red, "Steel_Flanges": flange + boxes, "Brass_Dials": dial + blades, "EyeWhite_Faces": face, "Red_Needles": needle, "Rubber_Cables": cable, "Gunmetal_Floods": lamps, "Light_Floods": glow, "Moss_Growth": weed}, ao=.5, dist=.5, sharp=30)

def SubDeck():
    """The floor: steel plates with a grating down the middle, a hole for the pool (1.65 x 2 m from the middle, at y = 11.5)."""
    reset(); w = 3.55; pl, gr, edge = [], [], []
    def plate(x0, x1, y0, y1): pl.append(b(((x0 + x1) / 2, (y0 + y1) / 2, -.04), (x1 - x0 - .01, y1 - y0 - .01, .08), bevel=.006))
    for y0, y1 in [(-14 + i * 2, -12 + i * 2) for i in range(11)] + [(8, 9.5), (13.5, 16)]:
        for s in (1, -1): plate(*sorted((s * .55, s * w)), y0, y1)
        if y0 >= 13.5 or y0 == 8: plate(-.55, .55, y0, y1)
        else:
            gr += [b((x, (y0 + y1) / 2, -.03), (.014, y1 - y0, .05)) for x in [-.52 + i * .104 for i in range(11)]] + [b((0, y0 + .1 + i * .2, -.035), (1.08, .012, .04)) for i in range(10)]
    for s in (1, -1): plate(*sorted((s * 1.65, s * w)), 9.5, 13.5)
    under = [b((0, -3, -.5), (1.3, 22, .03)), b((0, -3, -.28), (.16, 22, .16))]
    nose = [mesh("n", [(x, y, z) for z in (0, -.08) for x, y in [(3.5 * C(i / 20 * math.pi), -14 - 3.5 * S(i / 20 * math.pi)) for i in range(21)]], [tuple(range(21)), tuple(range(21, 42))[::-1]] + [(i, i + 21, i + 22, i + 1) for i in range(20)] + [(0, 20, 41, 21)])]
    stud = [b((s * (.95 + k * .42), -13.7 + i * .5, .003), (.10, .025, .008), (0, 0, 45 * (1 if (i + k) % 2 else -1))) for s in (1, -1) for k in range(3) for i in range(43)]
    yel = [b((0, y, .004), (3.5, .10, .006)) for y in (9.36, 13.64)] + [b((s * 1.79, 11.5, .004), (.10, 4.2, .006)) for s in (1, -1)]
    out("SubDeck", {"Steel_Plates": pl + nose + stud, "Gunmetal_Grating": gr, "HullDark_Under": under, "LineYellow_Edge": yel}, ao=.35, dist=.3)

def SubBow():
    """The glass nose: a half ball of thick panes in an iron frame. Origin = the middle of the ball."""
    reset(); q = 3.84; n, m = 12, 5
    P = lambda i, j, r: (r * C(j / m * T / 4) * C(i / n * T) , -r * S(j / m * T / 4), r * C(j / m * T / 4) * S(i / n * T))
    pts = lambda i0, j0, i1, j1, r, k=6: [P(i0 + (i1 - i0) * t / k, j0 + (j1 - j0) * t / k, r) for t in range(k + 1)]
    frame, bolt = [], []
    for i in range(n): frame.append(tube([P(i, j, q) for j in range(m)], [.075, .07, .065, .06, .055], 8))
    for j in range(1, m): frame.append(tube([P(i, j, q) for i in range(n + 1)], [.06] * (n + 1), 8))
    frame += [ring((0, 0, 0), q, .17, (90, 0, 0), 48, 10), ring((0, .12, 0), q + .06, .12, (90, 0, 0), 48, 8)]
    for i in range(36): a = i / 36 * T; bolt.append(cyl((q * 1.0 * C(a), -.14, q * S(a)), (q * C(a), -.20, q * S(a)), .035, seg=6))
    hub = [cyl((0, -q - .05, 0), (0, -q + .06, 0), 1.24, seg=12)]; hubrim = [ring((0, -q + .0, 0), 1.2, .09, (90, 0, 0), 24, 8)]
    v, f = [], []; N, K = 36, 10
    for j in range(K + 1):
        for i in range(N): a = j / K * T / 4 * .985; v.append((q * C(a) * C(i / N * T), -q * S(a), q * C(a) * S(i / N * T)))
    for j in range(K):
        for i in range(N): f.append((j * N + i, j * N + (i + 1) % N, j * N + N + (i + 1) % N, j * N + N + i))
    glass = mesh("g", v, f)
    out("SubBow", {"Glass_Panes": [glass], "HullDark_Frame": frame[:], "Brass_Bolts": bolt + hubrim}, ao=.3, dist=.3)

def SubBulkhead():
    """A wall across the hull with an oval way through, 1.5 wide and 2.3 high. Middle of its foot at the origin."""
    reset(); r = 3.79; n = 40; z0 = .0
    inner = [(.78 * abs(C(a)) ** .6 * (1 if C(a) > 0 else -1), 1.22 + 1.2 * abs(S(a)) ** .75 * (1 if S(a) > 0 else -1)) for a in [(i + .5) / n * T for i in range(n)]]
    def rim(x, z):  # from the hole straight out to the hull or the deck
        dx, dz = x, z - 1.22; l = math.hypot(dx, dz); dx /= l; dz /= l; t = 0
        while True:
            t += .02; X, Z = dx * t, 1.22 + dz * t
            if Z <= -.02 or X * X + (Z - M) ** 2 >= r * r: return X, max(-.02, Z)
    outer = [rim(x, z) for x, z in inner]; v = [(x, y, z) for y in (-.05, .05) for L in (inner, outer) for x, z in L]; f = []
    for i in range(n):
        j = (i + 1) % n; a = lambda k, q: k * n + q
        f += [(a(0, i), a(0, j), a(1, j), a(1, i)), (a(2, i), a(3, i), a(3, j), a(2, j)), (a(0, i), a(2, i), a(2, j), a(0, j)), (a(1, i), a(1, j), a(3, j), a(3, i))]
    lip = [tube([(x * 1.02, 0, 1.22 + (z - 1.22) * 1.02) for x, z in inner + inner[:2]], [.075] * (n + 2), 8)]
    stiff = [bar((x, e * .07, z), (x, e * .07, M + math.sqrt(3.7 ** 2 - x * x)), .06, .09) for e in (1, -1) for x, z in ((-2.6, 0), (-1.5, 0), (1.5, 0), (2.6, 0), (0, 2.6))]
    bolts = [ball((x * 1.18, e * .055, 1.22 + (z - 1.22) * 1.13), .025, sub=1) for e in (1, -1) for x, z in inner[::2] if z > .3]
    sign = [b((-1.15, e * .07, 1.9), (.34, .02, .2), bevel=.006) for e in (1, -1)]
    out("SubBulkhead", {"Zinc_Wall": [mesh("w", v, f)], "RustPaint_Lip": lip, "Iron_Stiff": stiff + bolts, "PaintYellow_Plate": sign}, ao=.5, dist=.4)

def SubHatch():
    """The round-cornered steel door of a bulkhead, hinged at its left edge (the origin), closed along -x."""
    reset(); n = 32; P = [(-.74 + .72 * abs(C(a)) ** .6 * (1 if C(a) > 0 else -1), .9 + 1.14 * abs(S(a)) ** .75 * (1 if S(a) > 0 else -1)) for a in [i / n * T for i in range(n)]]
    d = [loft([[(x, y, z) for x, z in P] for y in (-.04, .04)])]; rim = [tube([(x, 0, z) for x, z in P + P[:2]], [.055] * (n + 2), 6)]
    dogs = [bar((-.74 + .30 * C(a), -.07, .9 + .30 * S(a) * 1.5), (-.74 + .60 * C(a), -.07, .9 + .92 * S(a)), .05, .03) for a in (.5, 1.57, 2.64, 3.64, 4.71, 5.78)]
    out("SubHatch", {"RustPaint_Door": d, "Iron_Rim": rim + dogs + [cyl((.02, 0, z - .12), (.02, 0, z + .12), .04, seg=10) for z in (.3, 1.5)], "Brass_Wheel": wheel((-.74, -.13, .9), .24, (90, 0, 0), .018)}, ao=.4, dist=.3)

def SubConsole():
    """The helm: a bent desk full of dials and levers in front of the glass, two wheels to steer with, a seat bolted to the floor. Look at it from +y."""
    reset(); r = random.Random(8); desk, pan, dial, face, needle, knob, lamp, glow = [], [], [], [], [], [], [], []
    for i in range(5):
        a = math.radians(-50 + i * 25); q = 2.1; x, y = q * S(a), 1.25 - q * C(a); rz = -math.degrees(a)
        g = [b((0, 0, .38), (.90, .42, .76), bevel=.02), b((0, .02, .80), (.92, .50, .05), (-14, 0, 0), bevel=.01), b((0, -.20, 1.02), (.90, .10, .40), (-10, 0, 0), bevel=.015)]
        at(g, (x, y, 0), -rz * -1); desk += g[:1]; pan += g[1:]
        for k in range(3):
            d1, d2, d3 = gauge(((k - 1) * .27, -.14, 1.06), .10, (0, 1, .18)); at([d1, d2, d3], (x, y, 0), rz); dial += d1; face += d2; needle += d3
        for k in range(8):
            o = cyl(((k - 3.5) * .10, .08, .83), ((k - 3.5) * .10, .08, .865), .018, seg=8); at([o], (x, y, 0), rz); (glow if r.random() < .35 else knob).append(o)
        for k in range(2):
            o = [cyl(((k - .5) * .5, .17, .80), ((k - .5) * .5, .17 + r.uniform(-.06, .06), .98), .011, seg=6)]; e = ball(((k - .5) * .5, .17, .99), .026, sub=2); at(o + [e], (x, y, 0), rz); dial += o; knob.append(e)
    post = [cyl((0, -.42, .5), (0, -.10, .98), .05, seg=12)]; st = wheel((0, -.08, 1.02), .24, (62, 0, 0), .017)
    seat = [cyl((0, 1.0, 0), (0, 1.0, .46), .06, seg=12), cyl((0, 1.0, 0), (0, 1.0, .03), .22, seg=18)]; cush = [b((0, 1.0, .50), (.46, .44, .09), bevel=.035), b((0, 1.24, .84), (.44, .08, .5), (-8, 0, 0), bevel=.035)]
    out("SubConsole", {"HullDark_Desk": desk, "Steel_Panels": pan + post + seat, "Brass_Dials": dial + st, "EyeWhite_Faces": face, "Red_Needles": needle, "Rubber_Knobs": knob, "NeonRed_Lamps": glow, "Leather_Seat": cush}, ao=.5, dist=.4)

def SubPeriscope():
    reset(); col = [cyl((0, 0, 1.15), (0, 0, 4.8), .11, seg=18), cyl((0, 0, 4.0), (0, 0, 4.9), .20, seg=18)]; head = [cyl((0, 0, 1.05), (0, 0, 1.62), .17, seg=18, bevel=.02), b((0, .16, 1.42), (.24, .16, .18), bevel=.03)]
    eye = [cyl((s * .045, .22, 1.42), (s * .045, .29, 1.42), .03, seg=12) for s in (1, -1)]; grips = [cyl((s * .15, 0, 1.15), (s * .46, 0, 1.15), .022, seg=10) for s in (1, -1)]; rub = [cyl((s * .30, 0, 1.15), (s * .47, 0, 1.15), .030, seg=10) for s in (1, -1)]
    out("SubPeriscope", {"Steel_Column": col, "Brass_Head": head + grips, "Rubber_Grips": rub + eye, "RustPaint_Collar": [ring((0, 0, 4.0), .2, .03, (0, 0, 0), 20, 6)]}, ao=.4, dist=.3)

def SubValves():
    """A nest of pipes with three wheels and two dials, 1.4 wide. Its back is y = 0, it looks towards -y; origin in the middle."""
    reset(); p = []; w = []; fl = []
    for i, x in enumerate((-.5, -.12, .26, .55)): p += [cyl((x, -.10, -.75), (x, -.10, .85), (.055, .07, .045, .035)[i], seg=12)]; fl += [cyl((x, -.10, z), (x, -.10, z + .06), (.09, .11, .075, .06)[i], seg=12) for z in (-.45, .5)]
    p += [cyl((-.5, -.10, .1), (.55, -.10, .1), .04, seg=10), cyl((-.12, -.10, -.2), (.55, -.10, -.2), .05, seg=10)]
    for x, z, r in ((-.5, .0, .13), (-.12, .28, .17), (.26, -.32, .12)): w += wheel((x, -.28, z), r, (90, 0, 0), .013) + [cyl((x, -.10, z), (x, -.28, z), .018, seg=8)]
    d1, d2, d3 = gauge((.42, -.16, .45), .10, (0, -1, 0)); e1, e2, e3 = gauge((-.32, -.14, -.38), .08, (0, -1, 0))
    out("SubValves", {"PipeRust_Pipes": p, "Steel_Flanges": fl, "Red_Wheels": w, "Brass_Dials": d1 + e1, "EyeWhite_Faces": d2 + e2, "Black_Needles": d3 + e3}, ao=.5, dist=.25)

def SubRadio():
    """The sonar: a round green screen in a tall steel rack with a headset on a hook. Back at y = 0, looks towards -y."""
    reset(); rack = [b((0, -.28, .95), (.86, .54, 1.9), bevel=.02)]; pan = [b((0, -.56, z), (.78, .03, h), bevel=.006) for z, h in ((1.45, .62), (.88, .40), (.40, .42))] + [b((0, -.66, .70), (.80, .26, .04), bevel=.01)]
    rim = [ring((0, -.58, 1.47), .22, .022, (90, 0, 0), 28, 8)]; scr = [cyl((0, -.575, 1.47), (0, -.583, 1.47), .21, seg=28)]; sweep = [bar((0, -.588, 1.47), (.13, -.588, 1.62), .008, .004)] + [ring((0, -.586, 1.47), q, .0025, (90, 0, 0), 24, 4) for q in (.07, .14)]
    kn = [cyl((x, -.57, z), (x, -.61, z), .025, seg=10) for x in (-.3, -.18, .18, .3) for z in (.80, .95)] + [cyl((x, -.57, .42), (x, -.60, .42), .05, seg=14) for x in (-.22, 0, .22)]
    set_ = [tube([(.50, -.40, 1.30), (.52, -.40, 1.46), (.52, -.30, 1.52), (.52, -.20, 1.46), (.50, -.20, 1.30)], [.012] * 5, 8), cyl((.47, -.40, 1.28), (.53, -.40, 1.28), .05, seg=14), cyl((.47, -.20, 1.28), (.53, -.20, 1.28), .05, seg=14)]
    out("SubRadio", {"HullDark_Rack": rack, "Steel_Panels": pan + rim, "Black_Screen": scr, "NeonGreen_Sweep": sweep, "Rubber_Knobs": kn + set_}, ao=.5, dist=.3)

def SubDesk():
    """A steel desk against the wall for the old computer: top at 0.76. Back at y = 0."""
    reset(); top = [b((0, -.38, .74), (1.5, .78, .04), bevel=.008)]; leg = [bar((s * .68, y, 0), (s * .68, y, .72), .045) for s in (1, -1) for y in (-.06, -.70)] + [b((.48, -.38, .50), (.40, .64, .42), bevel=.01)]
    h = [cyl((.40, -.71, z), (.56, -.71, z), .009, seg=6) for z in (.62, .46)]; paper = [b((-.48, -.5, .763), (.21, .30, .004), (0, 0, 14)), b((-.44, -.46, .767), (.21, .30, .004), (0, 0, -8))]; mug = [lathe([(.036, 0), (.04, .005), (.04, .09), (.034, .09), (.032, .01)], 16)]; at(mug, (.12, -.60, .76))
    out("SubDesk", {"Steel_Top": top, "HullDark_Legs": leg, "Brass_Handles": h, "PaintWhite_Papers": paper, "RustPaint_Mug": mug}, ao=.5, dist=.3)

def SubBunks():
    """Two bunks over each other with thin mattresses, a blanket and a curtain rail, 1.95 long. Back at y = 0."""
    reset(); fr = [bar((s * .97, y, 0), (s * .97, y, 1.95), .045) for s in (1, -1) for y in (-.03, -.78)]; mat = []; bl = []; pil = []
    for z in (.42, 1.28):
        fr += [bar((-.97, y, z), (.97, y, z), .05, .06) for y in (-.03, -.78)] + [bar((-.9 + i * .2, -.03, z), (-.9 + i * .2, -.78, z), .02) for i in range(10)]
        mat.append(b((0, -.40, z + .09), (1.88, .70, .11), bevel=.04)); pil.append(ball((-.72, -.40, z + .19), (.18, .27, .075), sub=3)); n = 16
        bl.append(mesh("b", [(-.25 + 1.16 * i / n, -.40 + s * q, z + .155 + .02 * S(i * 1.7 + s) + (-.13 if q > .36 else .0)) for i in range(n + 1) for s, q in ((-1, .385), (-1, .34), (1, .30), (1, .34))], [(i * 4 + k, i * 4 + k + 1, i * 4 + k + 5, i * 4 + k + 4) for i in range(n) for k in range(3)]))
    for o in bl: m = o.modifiers.new("s", "SOLIDIFY"); m.thickness = .02; bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier="s")
    lad = [cyl((x, -.84, .1), (x, -.84, 1.5), .018, seg=8) for x in (.55, .85)] + [cyl((.55, -.84, z), (.85, -.84, z), .014, seg=8) for z in (.35, .65, .95, 1.25)]
    out("SubBunks", {"Iron_Frame": fr + lad, "Canvas_Mattress": mat + pil, "Olive_Blanket": bl}, ao=.5, dist=.3)

def SubTable():
    """A table on one leg with two benches, bolted down. 1.5 long (along x)."""
    reset(); top = [b((0, 0, .74), (1.5, .68, .035), bevel=.012), b((0, 0, .70), (1.3, .1, .06))]; leg = [cyl((x, 0, 0), (x, 0, .7), .05, seg=12) for x in (-.45, .45)] + [cyl((x, 0, 0), (x, 0, .03), .16, seg=16) for x in (-.45, .45)]
    ben = [b((0, y, .44), (1.5, .30, .05), bevel=.015) for y in (-.62, .62)]; bl = [cyl((x, y, 0), (x, y, .42), .035, seg=10) for x in (-.5, .5) for y in (-.62, .62)]
    tin = [lathe([(.05, 0), (.05, .11), (.046, .11), (.046, .006)], 18)]; at(tin, (.42, .1, .757)); plate = [lathe([(.06, 0), (.11, .018), (.105, .02), (.055, .006)], 22)]; at(plate, (-.3, -.12, .757)); fork = [bar((-.14, -.24, .762), (-.12, -.06, .762), .012, .004)]
    out("SubTable", {"Zinc_Top": top + ben, "Iron_Legs": leg + bl, "Steel_Things": tin + plate + fork}, ao=.5, dist=.3)

def SubLockers():
    """Four narrow lockers, one of them a hand open. 1.4 wide, 1.9 high. Back at y = 0."""
    reset(); body, door, vent, hook = [], [], [], []
    for i in range(4):
        x = -.525 + i * .35; body += [b((x - .165, -.22, .95), (.02, .44, 1.9)), b((x + .165, -.22, .95), (.02, .44, 1.9)), b((x, -.01, .95), (.34, .02, 1.9)), b((x, -.22, 1.89), (.35, .44, .02)), b((x, -.22, .06), (.35, .44, .12))]
        d = [b((0, 0, .98), (.33, .018, 1.72), bevel=.005)]; v = [b((0, -.012, 1.6 + k * .035), (.18, .008, .012)) for k in range(5)]; h = [b((.12, -.02, .98), (.02, .03, .12), bevel=.004)]
        if i == 2: [at(at(q, (.165, 0, 0)), (x - .165, -.45, 0), -62) for q in (d, v, h)]
        else: [at(q, (x, -.45, 0)) for q in (d, v, h)]
        door += d; vent += v; hook += h
    suit = [tube([(.17, -.2, 1.65), (.17, -.22, 1.2), (.17, -.2, .5)], [.10, .12, .08], 10)]
    out("SubLockers", {"RustPaint_Doors": door, "HullDark_Body": body + vent, "Steel_Handles": hook, "Rubber_Suit": suit}, ao=.55, dist=.3)

def SubPool():
    """Round the hole in the floor: a raised lip, rails on three sides, a ladder that goes down into the water. Middle of the hole at the origin (3.3 x 4)."""
    reset(); lip = [b((s * 1.72, 0, .05), (.14, 4.28, .10), bevel=.02) for s in (1, -1)] + [b((0, s * 2.07, .05), (3.3, .14, .10), bevel=.02) for s in (1, -1)]
    post = [(s * 1.72, y) for s in (1, -1) for y in (-.4, .8, 2.07)] + [(0, 2.07)]; rail = [cyl((x, y, .1), (x, y, 1.0), .024, seg=8) for x, y in post]
    for z in (.55, 1.0): rail += [cyl((s * 1.72, -.4, z), (s * 1.72, 2.07, z), .022, seg=8) for s in (1, -1)] + [cyl((-1.72, 2.07, z), (1.72, 2.07, z), .022, seg=8)]
    lad = [tube([(x, -2.18, .1), (x, -2.14, .75), (x, -1.95, .78), (x, -1.90, .2), (x, -1.90, -2.2)], [.022] * 5, 8) for x in (-.28, .28)] + [cyl((-.28, -1.90, z), (.28, -1.90, z), .018, seg=8) for z in [-.1 - i * .3 for i in range(7)]]
    out("SubPool", {"RustPaint_Lip": lip, "PaintYellow_Rails": rail, "Steel_Ladder": lad}, ao=.4, dist=.3)

def SubWinch():
    """The crane over the pool: a post, an arm with a block, a drum of cable and a hook hanging over the water. Arm towards -y... and its foot at the origin."""
    reset(); post = [bar((0, .3, 0), (0, .3, 2.9), .18), bar((0, .3, 2.75), (0, -2.6, 2.95), .14, .18), bar((0, .3, 1.6), (0, -1.1, 2.8), .08), b((0, .3, .02), (.5, .5, .04), bevel=.01)]
    drum = [cyl((-.22, -.0, 1.1), (.22, -.0, 1.1), .13, seg=18)] + [ring((-.18 + i * .045, 0, 1.1), .14, .018, (0, 90, 0), 20, 6) for i in range(9)]; side = [cyl((s * .24, 0, 1.1), (s * .27, 0, 1.1), .24, seg=20) for s in (1, -1)]
    crank = [bar((.30, 0, 1.1), (.30, -.24, 1.24), .03), cyl((.30, -.24, 1.24), (.44, -.24, 1.24), .02, seg=8)]
    cab = [cyl((0, -.13, 1.15), (0, .15, 2.86), .011, seg=6), cyl((0, .15, 2.88), (0, -2.5, 3.06), .011, seg=6), cyl((0, -2.56, 3.0), (0, -2.56, 1.62), .011, seg=6)]; blk = [b((0, -2.56, 1.52), (.11, .08, .2), bevel=.02)]; hook = [tube([(0, -2.56, 1.42), (0, -2.56, 1.34), (0, -2.47, 1.24), (0, -2.56, 1.16), (0, -2.66, 1.24), (0, -2.655, 1.29)], [.022, .026, .03, .03, .022, .01], 8)]
    out("SubWinch", {"PaintYellow_Crane": post + blk, "Steel_Drum": drum + cab, "Iron_Sides": side + crank + hook}, ao=.45, dist=.3)

def SubRack():
    """Diving gear on hooks: two suits, helmets on the shelf, fins. 2.2 wide. Back at y = 0."""
    reset(); fr = [bar((s * 1.08, -.25, 0), (s * 1.08, -.25, 2.0), .05) for s in (1, -1)] + [cyl((-1.1, -.25, 1.72), (1.1, -.25, 1.72), .02, seg=8), b((0, -.22, 2.0), (2.25, .44, .03), bevel=.006)]
    suit, seam, hel, gl, fin = [], [], [], [], []
    for x in (-.62, .28):
        suit += [tube([(x, -.25, 1.58), (x, -.27, 1.30), (x, -.27, .95)], [.15, .20, .16], 12)] + [tube([(x + s * .16, -.25, 1.52), (x + s * .25, -.27, 1.2), (x + s * .24, -.28, .9)], [.07, .062, .05], 8) for s in (1, -1)] + [tube([(x + s * .08, -.27, 1.0), (x + s * .09, -.28, .6), (x + s * .09, -.27, .22)], [.095, .08, .06], 8) for s in (1, -1)]
        seam += [ring((x, -.27, 1.05), .175, .014, (0, 0, 0), 18, 6), cyl((x, -.47, 1.15), (x, -.47, 1.5), .012, seg=6)]
    for x in (-.7, 0, .7): hel += [ball((x, -.22, 2.18), (.155, .165, .17), sub=3), cyl((x, -.22, 2.02), (x, -.22, 2.07), .15, seg=18), ring((x, -.365, 2.19), .078, .014, (90, 0, 0), 18, 6)]; gl.append(cyl((x, -.36, 2.19), (x, -.376, 2.19), .074, seg=18))
    for x in (.80, .96): fin += [loft([[(x + sx * w, -.25 + t, z) for sx, t in ((-1, -.015), (1, -.015), (1, .015), (-1, .015))] for z, w in ((1.66, .05), (1.5, .055), (1.1, .11))])]
    out("SubRack", {"Iron_Frame": fr, "Rubber_Suits": suit + fin, "Brass_Helmets": hel + seam, "Pane_Windows": gl}, ao=.5, dist=.3)

def _net(r, z0, z1, n=14, m=7, t=.006, f=lambda u: 1):
    o = []
    for k in range(n):
        for s in (1, -1):
            o.append(tube([(r * f(i / 4) * C((k + s * i * .5) / n * T), r * f(i / 4) * S((k + s * i * .5) / n * T), z0 + (z1 - z0) * i / 4) for i in range(5)], [t] * 5, 4))
    return o

def SubBasket():
    """The steel basket the packages go into."""
    reset(); rim = [ring((0, 0, z), q, .018, (0, 0, 0), 24, 6) for z, q in ((.62, .50), (.32, .47), (.02, .42))]; w = [cyl((.42 * C(i / 20 * T), .42 * S(i / 20 * T), .02), (.50 * C(i / 20 * T), .50 * S(i / 20 * T), .62), .009, seg=5) for i in range(20)] + [cyl((-.40 + i * .1, -math.sqrt(max(.01, .17 - (-.40 + i * .1) ** 2)), .02), (-.40 + i * .1, math.sqrt(max(.01, .17 - (-.40 + i * .1) ** 2)), .02), .008, seg=5) for i in range(9)]
    out("SubBasket", {"Steel_Basket": rim + w}, ao=.3, dist=.2)

def SubLamp():
    """A lamp in a wire cage; hangs from its origin."""
    reset(); base = [cyl((0, 0, -.07), (0, 0, 0), .11, seg=18, bevel=.01)]; glow = [lathe([(.07, -.07), (.08, -.14), (.066, -.21), (.02, -.24)], 14)]
    cage = [tube([(.10 * C(a), .10 * S(a), -.06), (.11 * C(a), .11 * S(a), -.16), (.06 * C(a), .06 * S(a), -.26), (0, 0, -.275)], [.006] * 4, 5) for a in [i / 6 * T for i in range(6)]] + [ring((0, 0, -.16), .11, .006, (0, 0, 0), 18, 5)]
    out("SubLamp", {"Steel_Base": base + cage, "Light_Bulb": glow}, ao=.1, dist=.1)

def SubAnchor():
    """A huge old anchor, half sunk into the bottom, with a chain that goes up into the dark."""
    reset(); r = random.Random(2); a = [tube([(0, 0, -.3), (.1, 0, 1.4), (.3, 0, 3.0)], [.22, .17, .15], 10), tube([(-1.5, 0, 1.1), (-1.1, 0, .2), (0, 0, -.35), (1.2, 0, .1), (1.65, 0, .9)], [.06, .18, .25, .18, .06], 10), cyl((.1, -.9, 2.7), (.45, .9, 2.75), .09, seg=10), ring((.34, 0, 3.25), .26, .06, (0, 0, 20), 18, 8)]
    ch = [ring((.34 + .5 * S(i * .22), .4 * S(i * .17), 3.55 + i * .33), .17, .045, (90, 0, 90 * (i % 2)), 12, 6) for i in range(26)]
    for o in ch: o.data.transform(Matrix.Identity(4))
    out("SubAnchor", {"RustMetal_Anchor": a + ch}, ao=.5, dist=.4)

def SeaRib():
    """A pair of ribs of something very long dead, 5 m high, with the piece of spine between them."""
    reset(); k = lambda p: (1 + .15 * noise.noise(p * 2),) * 3
    ribs = [tube([(s * .2, 0, .5), (s * 1.9, .1, 1.3), (s * 2.9, .3, 3.0), (s * 2.5, .55, 4.6), (s * 1.5, .8, 5.4)], [.24, .22, .19, .14, .05], 9) for s in (1, -1)]; sp = [cyl((0, -.5, .45), (0, .5, .45), .38, seg=12, bevel=.06), loft([[(x, y, .7), (x * .4, y * .7, 1.5)][0:0] or (x, y, z) for x, y in ((-.1, -.35), (.1, -.35), (.1, .35), (-.1, .35))] for z in (.7, 1.5))]
    out("SeaRib", {"Bone_Ribs": ribs + sp}, ao=.6, dist=.8, paints={"Bone_Ribs": lambda p, n: tuple(v * (.55 + .1 * min(4, p.z)) for v in (.8, .86, .78))})

# ---------------------------------------------------------------- the packages

def _pack(name, w, d, h, mat, label):
    reset(); r = random.Random(len(name)); body = [b((0, 0, 0), (w, d, h), bevel=min(w, d, h) * .13)]; o = body[0]
    m = o.modifiers.new("s", "SUBSURF"); m.subdivision_type = "SIMPLE"; m.levels = 2; bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier="s")
    for v in o.data.vertices: q = noise.fractal(v.co * (5 / w * .4), 1, 2, 3); v.co += v.co.normalized() * q * w * .028
    e = .006; tape = [b((0, 0, 0), (w * 1.035, .05, h * 1.035), bevel=.004), b((0, 0, 0), (.05, d * 1.035, h * 1.035), bevel=.004)]
    rope = [b((0, d * k, 0), (w * 1.05, .016, h * 1.05), bevel=.005) for k in (.27, -.27)]; knot = [ball((.02, d * .27, h * .54), (.035, .028, .02), sub=2), ball((-.02, -d * .27, h * .54), (.035, .028, .02), sub=2)] + [tube([(0, d * .27, h * .54), (.05, d * .2, h * .56), (.04, d * .1, h * .53)], [.007] * 3, 5)]
    lab = [b((w * .25, -d * .02, h * .525), (w * .28, d * .30, .004), (0, 0, 6))]; lamp = [ball((-w * .30, d * .05, h * .55), .024, sub=2)]; cup = [cyl((-w * .30, d * .05, h * .48), (-w * .30, d * .05, h * .54), .036, seg=12)]
    out(name, {mat: body, "Gunmetal_Tape": tape, "Rope_Rope": rope + knot, "PaintWhite_Label": lab, "Rubber_Cup": cup, label: lamp}, ao=.45, dist=.1, paints={mat: lambda p, n: (1 - .35 * max(0, noise.noise(p * 14)),) * 3})
def PackageSmall(): _pack("PackageSmall", .34, .26, .20, "Yellow_Wrap", "NeonRed_Blink")
def PackageBig(): _pack("PackageBig", .54, .42, .34, "Yellow_Wrap", "NeonRed_Blink")
def PackageBlack(): _pack("PackageBlack", .50, .36, .26, "Rubber_Wrap", "NeonGreen_Blink")

# ---------------------------------------------------------------- what comes for you

def _teeth(pts, size, up, lean, r):
    o = []
    for i, p in enumerate(pts):
        p = V(p); s = size * r.uniform(.7, 1.15); tip = p + V((lean * -p.x * .25, r.uniform(-.02, .03) * size * 8, up * s)); d = (tip - p).normalized()
        o.append(cone(p - d * s * .25, tip, s * .30, 0, 4)); o[-1].data.transform(Matrix.Translation(p) @ Matrix.Rotation(r.uniform(-.25, .25), 4, "Y") @ Matrix.Translation(-p))
    return o

def KillerShark():
    """5.6 m of it, nose towards -y, origin in its middle. The jaw (hinged), the tail and the fluke move."""
    reset(); r = random.Random(13); n = 28
    # (y, half width, top, bottom): one skin from nose to where the tail starts.
    prof = [(-2.72, .06, .17, .05), (-2.60, .20, .30, -.03), (-2.35, .36, .46, -.08), (-2.0, .50, .60, -.10), (-1.62, .60, .70, -.14), (-1.25, .68, .78, -.50), (-.7, .74, .86, -.68), (0, .74, .88, -.72), (.7, .60, .74, -.58), (1.3, .42, .54, -.38)]
    def skin(pr, k=1):
        rows = []
        for y, w, t, bo in pr:
            row = []
            for i in range(n):
                a = i / n * T; x, z = C(a), S(a); z = (t if z > 0 else -bo) * abs(z) ** (.92 if z > 0 else 1.0) * (1 if z > 0 else -1); row.append((x * w * (1 - .12 * max(0, S(a))), y, z))
            rows.append(row)
        return loft(rows)
    def colour(p, nn):
        k = step(-.12, .10, p.z + .05 * noise.noise(p * 5)); m = .9 + .25 * noise.fractal(p * 3, 1, 2, 3); return tuple(v * m for v in mix((.80, .80, .74), (.165, .195, .215), k))
    body = [skin(prof)]; tail = [skin([(1.15, .44, .56, -.41), (1.6, .31, .41, -.27), (2.1, .17, .24, -.13)])]; fl = [skin([(2.02, .18, .25, -.14), (2.4, .10, .17, -.06), (2.62, .05, .12, -.01)])]
    def fin(P, th):
        q = len(P); c = sum((V(p) for p in P), V()) / q; N = (V(P[1]) - V(P[0])).cross(V(P[2]) - V(P[0])).normalized() * th
        o = mesh("f", [tuple(V(p)) for p in P] + [tuple(c + N), tuple(c - N)], [(i, (i + 1) % q, q) for i in range(q)] + [((i + 1) % q, i, q + 1) for i in range(q)]); m = o.modifiers.new("s", "SUBSURF"); m.levels = 2; bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier="s"); return o
    body += [fin([(0, -.45, .74), (0, -.10, 1.25), (0, .25, 1.72), (0, .36, 1.70), (0, .28, 1.30), (0, .42, .74)], .09)]
    for s in (1, -1): body += [fin([(s * .58, -1.0, -.28), (s * 1.15, -.55, -.62), (s * 1.78, .12, -.98), (s * 1.72, .22, -.98), (s * 1.1, .02, -.66), (s * .62, -.25, -.40)], .07)]; tail += [fin([(s * .20, 1.5, -.14), (s * .48, 1.75, -.30), (s * .46, 1.85, -.30), (s * .20, 1.75, -.16)], .03)]
    fl += [fin([(0, 2.25, .10), (0, 2.75, .75), (0, 3.15, 1.35), (0, 3.18, 1.28), (0, 2.88, .62), (0, 2.68, .10), (0, 2.92, -.45), (0, 2.90, -.55), (0, 2.55, -.25)], .05)]
    # The mouth: a dark hole under the snout, gums, and far too many teeth.
    U = lambda q, y, z, k=17, w=1: [(w * .43 * q * S(t), y - .78 * q * C(t), z) for t in [(-1.35 + 2.7 * i / (k - 1)) for i in range(k)]]
    throat = [loft([[(x * k, -1.42 - (0 if i else 0) + dy, z0 + z * k) for i, (x, z) in enumerate([(.44 * C(a), .22 * S(a)) for a in [j / 16 * T for j in range(16)]])] for k, dy, z0 in ((1, -.42, -.22), (.95, .0, -.26), (.55, .5, -.24))])]
    gum = [tube(U(1, -1.50, -.115), [.05] * 17, 8)]; teeth = _teeth(U(1.0, -1.50, -.15), .135, -1, .5, r) + _teeth(U(.84, -1.48, -.14, 13), .10, -1, .2, r)
    P = [(-2.14, .10, .05), (-2.02, .27, .09), (-1.78, .41, .13), (-1.45, .50, .20), (-1.10, .50, .26)]
    jaw = [loft([[(w * C(a), y, -.34 - .10 * (y + 2.14) * .5 + (h * .35 if S(a) > 0 else -h * abs(S(a)) * 1.5) ) for a in [j / 20 * T for j in range(20)]] for y, w, h in P])]
    jgum = [tube(U(.86, -1.42, -.30), [.045] * 17, 8)]; jteeth = _teeth(U(.86, -1.42, -.28), .125, 1, .4, r) + _teeth(U(.70, -1.40, -.28, 11), .09, 1, .2, r); tong = [ball((0, -1.55, -.31), (.24, .42, .05), sub=3)]
    eyes = [ball((s * .475, -2.02, .22), (.05, .07, .07), sub=3) for s in (1, -1)]; socket = [ring((s * .470, -2.02, .22), .075, .018, (0, 90, s * 14), 16, 6) for s in (1, -1)]
    gills = [tube([(s * (.655 + .02 * k), -1.16 + k * .13, .22), (s * (.70 + .02 * k), -1.13 + k * .13, -.05), (s * (.60 + .02 * k), -1.16 + k * .13, -.32)], [.006, .017, .006], 5) for s in (1, -1) for k in range(5)]
    scars = [tube([(.50, -1.75, .42), (.545, -1.55, .36), (.57, -1.35, .40)], [.008, .02, .008], 5), tube([(-.40, -.9, .74), (-.55, -.4, .68), (-.52, .1, .70)], [.008, .024, .006], 5), tube([(-.42, -.7, .76), (-.57, -.25, .66)], [.008, .016], 5), tube([(.62, .1, .5), (.60, .4, .46), (.48, .8, .48)], [.006, .02, .006], 5)]
    rope = [tube([(-.28, -.3, .82), (-.35, -.25, 1.02), (-.36, .1, 1.05), (-.30, .5, .95)], [.012] * 4, 5), cyl((-.24, -.34, .70), (-.34, -.24, 1.25), .016, seg=6)]
    hinge = (0, -1.12, -.28)
    out("KillerShark", {"Shark_Body": body, "Shark_Tail": tail, "Shark_Fluke": fl, "Shark_Jaw": jaw, "GnashMouth_Throat": throat + gills, "Flesh_Gum": gum + scars, "Tooth_Top": teeth, "Flesh_JawGum": jgum + tong, "Tooth_JawTeeth": jteeth, "Black_Eyes": eyes, "Rubber_Sockets": socket, "RustMetal_Harpoon": rope},
        {"Shark_Jaw": hinge, "Flesh_JawGum": hinge, "Tooth_JawTeeth": hinge, "Shark_Tail": (0, 1.25, 0), "Shark_Fluke": (0, 2.08, .03)}, ao=.55, dist=.5, paints={k: colour for k in ("Shark_Body", "Shark_Tail", "Shark_Fluke", "Shark_Jaw")})

def DeepWhale():
    """The big one: 27 m, blunt head towards -y, white with age and torn open in places; a long thin jaw full of pegs. Origin in its middle."""
    reset(); r = random.Random(6); n = 30
    prof = [(-13.0, 1.5, 2.3, -.9), (-12.7, 2.1, 2.9, -1.1), (-11.5, 2.5, 3.2, -1.2), (-9.0, 2.7, 3.3, -1.3), (-6.5, 2.8, 3.3, -1.5), (-4.5, 3.0, 3.2, -2.9), (-2.0, 3.1, 3.2, -3.1), (1.5, 2.9, 3.0, -2.8), (4.5, 2.2, 2.5, -2.0), (6.6, 1.55, 2.0, -1.2)]
    def skin(pr):
        return loft([[(w * C(i / n * T), y + .25 * noise.noise(V((i, y, 3))), (t if S(i / n * T) > 0 else -bo) * S(i / n * T)) for i in range(n)] for y, w, t, bo in pr])
    def colour(p, nn):
        q = noise.fractal(p * .55, 1, 2, 4); k = step(-.15, .35, q + .18 * (p.y + 6) / 8); m = .8 + .3 * noise.fractal(p * 2.5, 1, 2, 3); return tuple(v * m for v in mix((2.6, 2.5, 2.25), (.75, .78, .82), k))
    body = [skin(prof)]; tail = [skin([(6.3, 1.62, 2.06, -1.28), (8.5, 1.0, 1.5, -.6), (10.6, .5, .95, -.05)])]
    def fin(P, th):
        q = len(P); c = sum((V(p) for p in P), V()) / q; N = (V(P[1]) - V(P[0])).cross(V(P[2]) - V(P[0])).normalized() * th
        o = mesh("f", [tuple(V(p)) for p in P] + [tuple(c + N), tuple(c - N)], [(i, (i + 1) % q, q) for i in range(q)] + [((i + 1) % q, i, q + 1) for i in range(q)]); m = o.modifiers.new("s", "SUBSURF"); m.levels = 2; bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier="s"); return o
    fl = [skin([(10.4, .52, .98, -.08), (11.6, .3, .72, .15), (12.4, .15, .55, .3)])] + [fin([(0, 11.0, .45), (s * 1.6, 11.6, .45), (s * 3.9, 13.4, .5), (s * 3.6, 13.9, .5), (s * 1.6, 13.0, .45), (0, 12.6, .45)], .22) for s in (1, -1)]
    body += [fin([(s * 2.7, -4.2, -1.4), (s * 4.2, -3.2, -2.3), (s * 5.3, -1.4, -3.1), (s * 4.8, -1.0, -3.0), (s * 3.6, -2.0, -2.2), (s * 2.7, -2.4, -1.7)], .3) for s in (1, -1)] + [fin([(0, 3.4, 2.6), (0, 4.3, 3.4), (0, 4.9, 3.3), (0, 5.6, 2.2)], .25)]
    throat = [loft([[(1.55 * k * C(a), y, -1.25 + .55 * k * S(a)) for a in [j / 18 * T for j in range(18)]] for y, k in ((-11.3, .55), (-9, .8), (-6.5, 1), (-4.6, 1.15))])]
    jaw = [loft([[(w * C(a), y, z + h * S(a)) for a in [j / 16 * T for j in range(16)]] for y, w, h, z in ((-12.1, .22, .16, -1.72), (-11.4, .42, .28, -1.75), (-9, .55, .36, -1.85), (-7, .95, .45, -1.95), (-5.2, 1.9, .7, -2.0), (-4.2, 2.3, .9, -1.9))])]
    jt = []
    for s in (1, -1):
        for i in range(13): y = -11.7 + i * .40; w = .24 + i * .028; p = V((s * w, y, -1.52 - i * .012)); jt.append(cone(p - V((0, 0, .12)), p + V((s * .05, r.uniform(-.06, .06), r.uniform(.34, .55))), .115, .02, 7))
    gum = [loft([[(w * C(a), y, z + .06 * S(a)) for a in [j / 12 * T for j in range(12)]] for y, w, z in ((-11.9, .22, -1.55), (-9, .5, -1.52), (-6.5, .9, -1.52), (-4.9, 1.5, -1.5))])]
    pits = [cyl((s * (.24 + i * .03), -11.6 + i * .42, -1.02 - i * .01), (s * (.24 + i * .03), -11.6 + i * .42, -1.24 - i * .012), .10, seg=8) for s in (1, -1) for i in range(12)]
    eyes = [ball((s * 2.74, -6.9, -.75), (.14, .25, .22), sub=3) for s in (1, -1)]; lids = [ring((s * 2.72, -6.9, -.75), .27, .09, (0, 90, 0), 18, 8) for s in (1, -1)]
    wound = [tube([(2.35, -11, 1.4), (2.6, -9.5, 1.1), (2.65, -8, 1.5)], [.02, .13, .02], 6), tube([(2.3, -11, 1.9), (2.5, -9.4, 1.65), (2.55, -8, 2.0)], [.02, .10, .02], 6), tube([(-2.7, -6, 1.3), (-2.95, -4, .9), (-3.0, -2, 1.3)], [.02, .16, .02], 6), tube([(-2.5, -3, 1.9), (-2.7, 0, 1.6), (-2.3, 2.4, 1.7)], [.02, .12, .02], 6)]
    har = []
    for x, y, z, dx in ((.8, -3, 3.0, .4), (-1.2, .5, 2.7, -.6), (1.5, 2.5, 2.2, .7)): har += [cyl((x, y, z - .3), (x + dx, y + .7, z + 1.5), .045, seg=7), tube([(x + dx * .7, y + .5, z + 1.0), (x + dx * 1.5, y + 2, z + 1.2), (x + dx * 1.2, y + 4.5, z + .5), (x + dx * 2, y + 7, z + .9)], [.03] * 4, 5)]
    barn = [lathe([(.14, 0), (.10, .14), (.05, .15), (.04, .06)], 7) for _ in range(40)]
    for o in barn:
        y = r.uniform(-12.4, 4); a = r.uniform(.5, 2.6); i = max(k for k in range(len(prof)) if prof[k][0] <= y); q = (y - prof[i][0]) / (prof[min(i + 1, 9)][0] - prof[i][0] + 1e-6); w = prof[i][1] * (1 - q) + prof[min(i + 1, 9)][1] * q; t = prof[i][2] * (1 - q) + prof[min(i + 1, 9)][2] * q
        p = V((w * C(a), y, t * S(a))); N = V((C(a) / w, 0, S(a) / t)).normalized(); k = r.uniform(.8, 2.2); o.data.transform(Matrix.Translation(p) @ N.to_track_quat("Z", "Y").to_matrix().to_4x4() @ Matrix.Scale(k, 4))
    hinge = (0, -4.6, -1.6)
    out("DeepWhale", {"Whaleskin_Body": body, "Whaleskin_Tail": tail, "Whaleskin_Fluke": fl, "Whaleskin_Jaw": jaw, "GnashMouth_Throat": throat + pits, "Flesh_JawGum": gum, "Bone_JawTeeth": jt, "FogEye_Eyes": eyes, "Rubber_Lids": lids, "Flesh_Wounds": wound, "RustMetal_Harpoons": har, "Bone_Barnacles": barn},
        {"Whaleskin_Jaw": hinge, "Flesh_JawGum": hinge, "Bone_JawTeeth": hinge, "Whaleskin_Tail": (0, 6.4, .3), "Whaleskin_Fluke": (0, 10.5, .4)}, ao=.5, dist=2.0, paints={k: colour for k in ("Whaleskin_Body", "Whaleskin_Tail", "Whaleskin_Fluke", "Whaleskin_Jaw")})

# ---------------------------------------------------------------- the locker

def _tank(name, xs, mat, h):
    reset(); r = .09; t = [lathe([(.0, -h / 2), (r * .8, -h / 2 + .01), (r, -h / 2 + .05), (r, h / 2 - .09), (r * .75, h / 2 - .03), (.03, h / 2)], 22) for _ in xs]; [at([o], (x, 0, 0)) for o, x in zip(t, xs)]
    br = [cyl((x, 0, h / 2), (x, 0, h / 2 + .06), .022, seg=10) for x in xs] + flat([wheel((x, -.06, h / 2 + .045), .03, (90, 0, 0), .006) for x in xs]) + ([cyl((xs[0], 0, h / 2 + .045), (xs[-1], 0, h / 2 + .045), .013, seg=8)] if len(xs) > 1 else [])
    st = [b((0, .0, z), ((xs[-1] - xs[0]) + 2 * r + .02, 2 * r + .02, .035), bevel=.012) for z in (-h * .22, h * .18)]; hose = [tube([(xs[0], -.02, h / 2 + .05), (xs[0] - .14, -.08, h / 2 + .03), (xs[0] - .17, -.16, h * .2), (xs[0] - .10, -.20, .02)], [.013] * 4, 7), ball((xs[0] - .10, -.21, .0), (.035, .03, .03), sub=2)]
    out(name, {mat: t, "Brass_Valves": br, "Rubber_Straps": st + hose}, ao=.4, dist=.15, paints={mat: speck(.25, 9)})
def Tank1(): _tank("Tank1", (0,), "RustPaint_Tank", .50)
def Tank2(): _tank("Tank2", (0,), "Steel_Tank", .62)
def Tank3(): _tank("Tank3", (-.10, .10), "PaintYellow_Tank", .62)
def _bag(name, r, h, mat):
    reset(); f = lambda u: (.45 + .75 * S(min(1, u * 1.15) * 2.0)); net = _net(r, -h, 0, 13, t=.005, f=f); rim = [ring((0, 0, 0), r * f(1), .013, (0, 0, 0), 24, 6)]; hand = [tube([(r * f(1), 0, 0), (r * .5, 0, h * .35), (-r * .5, 0, h * .35), (-r * f(1), 0, 0)], [.012] * 4, 7)]
    out(name, {mat: net, "Steel_Rim": rim, "Rubber_Handle": hand}, ao=.2, dist=.1)
def Bag1(): _bag("Bag1", .13, .28, "Rope_Net")
def Bag2(): _bag("Bag2", .17, .36, "Rope_Net")
def Bag3(): _bag("Bag3", .22, .46, "Orange_Net")
def Fins2():
    """Webbed gloves."""
    reset(); g = []; w = []
    for s in (1, -1):
        x0 = s * .12; fing = [(x0 + s * (-.05 + i * .034), .0, .10 + (.05, .075, .07, .04)[i]) for i in range(4)]
        g += [ball((x0, 0, .03), (.055, .024, .06), sub=3), cyl((x0, 0, -.09), (x0, 0, -.01), .036, .042, seg=14)] + [tube([(x0 + s * (-.036 + i * .024), 0, .06), p], [.014, .011], 8) for i, p in enumerate(fing)] + [tube([(x0 - s * .04, 0, .02), (x0 - s * .085, -.01, .075)], [.016, .012], 8)]
        V_ = [(x0 - s * .05, 0, .05)] + fing + [(x0 + s * .05, 0, .03)]; w.append(mesh("w", [(x, y + e, z) for e in (.003, -.003) for x, y, z in V_], [tuple(range(6)), tuple(range(6, 12))] + [(i, (i + 1) % 6, (i + 1) % 6 + 6, i + 6) for i in range(6)]))
    out("Fins2", {"Rubber_Gloves": g, "Orange_Web": w}, ao=.3, dist=.08)
def _lamp(name, r, l, mat):
    reset(); o = [cyl((0, 0, 0), (0, -l, 0), r * .72, r, seg=20, bevel=.006), cyl((0, .0, 0), (0, .05, 0), r * .5, seg=14)]; gl = [cyl((0, -l, 0), (0, -l - .008, 0), r * .86, seg=20)]; rim = [ring((0, -l, 0), r * .95, .010, (90, 0, 0), 24, 8)] + [cyl((r * .9 * C(a), -l - .03, r * .9 * S(a)), (r * .5 * C(a), -l + .0, r * .5 * S(a)), .004, seg=5) for a in (0, 1.57, 3.14, 4.71)]; st = [tube([(r * .8, -l * .3, 0), (r * .9, .09, .02), (0, .14, .03), (-r * .9, .09, .02), (-r * .8, -l * .3, 0)], [.010] * 5, 7)]
    out(name, {mat: o, "Light_Glass": gl, "Brass_Rim": rim, "Rubber_Strap": st}, ao=.3, dist=.1)
def Lamp1(): _lamp("Lamp1", .05, .09, "HullDark_Lamp")
def Lamp2(): _lamp("Lamp2", .085, .13, "PaintYellow_Lamp")

# ---------------------------------------------------------------- the way out of the Backrooms

def _exit(name, turn):
    """An old lit EXIT sign, 0.72 x 0.26, hanging from its origin. Looks towards -y; turn: -1 left, 1 right, 0 straight on."""
    reset(); W, H_, z = .74, .27, -.28; box_ = [b((0, 0, z), (W, .09, H_), bevel=.012)]; rod = [cyl((s * .24, 0, z + H_ / 2), (s * .24, 0, 0), .009, seg=8) for s in (1, -1)] + [cyl((s * .24, 0, -.012), (s * .24, 0, 0), .035, seg=12) for s in (1, -1)]
    face = [b((0, s * .046, z), (W - .05, .006, H_ - .05), bevel=.002) for s in (1, -1)]
    t = text("EXIT", (-.13 if turn >= 0 else .13, -.052, z - .002), .21); c = text("EXIT", (.13 if turn >= 0 else -.13, .052, z - .002), .21, rot=(90, 0, 180))
    def arrow(x, a, y):
        P = [(-.075, .018), (.0, .018), (.0, .058), (.082, 0), (0, -.058), (0, -.018), (-.075, -.018)]; P = [(x + u * C(a) - w * S(a), z + u * S(a) + w * C(a)) for u, w in P]; k = len(P)
        return mesh("a", [(u, y + e, w) for e in (-.003, .003) for u, w in P], [(0, 1, 5, 6), (2, 3, 4), (k, k + 1, k + 5, k + 6), (k + 2, k + 3, k + 4)] + [(i, (i + 1) % k, (i + 1) % k + k, i + k) for i in range(k)])
    a = [arrow(.24 if turn >= 0 else -.24, {0: T / 4, 1: 0, -1: T / 2}[turn], -.052)]
    out(name, {"Gunmetal_Box": box_ + rod, "Emerald_Face": face, "Light_Letters": [t, c] + a}, ao=.2, dist=.1, sharp=50)
def ExitLeft(): _exit("ExitLeft", -1)
def ExitRight(): _exit("ExitRight", 1)
def ExitAhead(): _exit("ExitAhead", 0)
def ExitPost():
    """What they stand on where there's no ceiling: 2.15 m, its top at the origin."""
    reset(); out("ExitPost", {"Gunmetal_Post": [cyl((s * .33, .0, -2.2), (s * .33, .0, .03), .028, seg=10) for s in (1, -1)] + [cyl((-.33, 0, .0), (.33, 0, .0), .022, seg=8)], "Concrete_Foot": [b((0, 0, -2.10), (.9, .36, .14), bevel=.03)]}, ao=.3, dist=.2)

ALL = [SubHull, SubDeck, SubBow, SubBulkhead, SubHatch, SubConsole, SubPeriscope, SubValves, SubRadio, SubDesk, SubBunks, SubTable, SubLockers, SubPool, SubWinch, SubRack, SubBasket, SubLamp, SubAnchor, SeaRib,
       PackageSmall, PackageBig, PackageBlack, KillerShark, DeepWhale, Tank1, Tank2, Tank3, Bag1, Bag2, Bag3, Fins2, Lamp1, Lamp2, ExitLeft, ExitRight, ExitAhead, ExitPost]
if __name__ == "__main__":
    want = sys.argv[1:]; bad = []
    for f in ALL:
        if want and f.__name__ not in want: continue
        try: f()
        except Exception as e:
            import traceback; traceback.print_exc(); bad.append(f.__name__)
    print("BAD", bad)

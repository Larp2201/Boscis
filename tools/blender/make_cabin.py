"""The cabin in the snow, what you drag home to it, and what the police look into.
Run: python3 tools/blender/make_cabin.py [Name ...]   Front = -Y (Unity's +Z)."""
import os, sys, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
from make_props import cyl, lathe, crisp, speck
from make_town import mesh
from make_island import b, at, beam, bar, out, dome
T = math.tau

def _pivoted(name, parts, pivots, **k): out(name, parts, pivots, **k)

def LogCabin():
    """9.4 x 7.4 outside, floor at .16. Round logs crossed at the corners, a door in front (x 0), a window left of it, one in each side and one at the back,
    all 1.1 x 1.0 from .95 above the floor. A porch, a roof under half a metre of snow."""
    reset(); r = random.Random(3); R = .135; H = 11; st = .245; W, D = 4.5, 3.5; fl = .16
    logs = []; ends = []
    def course(axis, fixed, a, c, z, holes):
        segs = [(a, c)]
        for h0, h1, z0, z1 in holes:
            if z + R * .6 > z0 and z - R * .6 < z1: segs = [q for s in segs for q in ((s[0], min(s[1], h0)), (max(s[0], h1), s[1])) if q[1] - q[0] > .05]
        for s0, s1 in segs:
            p = lambda t: (t, fixed, z) if axis == 'x' else (fixed, t, z)
            o = cyl(p(s0), p(s1), R * r.uniform(.97, 1.04), R * r.uniform(.94, 1.02), seg=12); logs.append(o)
            for t, e in ((s0, -1), (s1, 1)): ends.append(cyl(p(t), p(t + e * .004), R * .90, seg=12))
    win = lambda m: (m - .55, m + .55, fl + .95, fl + 1.95); door = (-.74, .74, 0, fl + 2.14)
    for i in range(H):
        z = R + i * st; zz = z + st / 2
        for y, holes in ((-D, [door, win(-2.7)]), (D, [win(1.6)])): course('x', y, -W - .32, W + .32, z, holes)
        if i < H - 1:
            for x in (-W, W): course('y', x, -D - .32, D + .32, zz, [win(.3)])
    top = R + (H - 1) * st; n = 8
    for i in range(1, n + 1): # the gables
        z = top + i * st; w = (D + .3) * (1 - (z - top) / (n * st + .16))
        if w > .2:
            for x in (-W, W): logs.append(cyl((x, -w, z - st / 2), (x, w, z - st / 2), R, seg=12))
    ridge = top + n * st + .18
    for y in (-1.8, 0, 1.8): logs.append(cyl((-W - .7, y, top + (ridge - top) * (1 - abs(y) / (D + .55)) - .13), (W + .7, y, top + (ridge - top) * (1 - abs(y) / (D + .55)) - .13), .10, seg=10))
    boards = []; snow = []
    for s in (-1, 1):
        a, c = V((0, 0, ridge)), V((0, s * (D + .75), top - .28)); L = (c - a).length; m = (a + c) / 2; ang = math.degrees(math.atan2(-(c.z - a.z), abs(c.y))) * -s
        m2 = Matrix.Translation(m) @ Matrix.Rotation(math.radians(ang), 4, "X")
        for i in range(27):
            o = b((-W - .72 + (i + .5) * (2 * W + 1.44) / 27, 0, 0), ((2 * W + 1.44) / 27 - .012, L, .05), bevel=.006); o.data.transform(m2); boards.append(o)
        nx, ny = 26, 12; v = []; f = []
        for i in range(nx + 1):
            for j in range(ny + 1):
                x, q = i / nx * 2 - 1, j / ny * 2 - 1; ed = min(1, (1 - abs(x)) * 7) ** .5 * min(1, (1 - (q if s < 0 else -q) * 1.0) * 6 + .4 if (q if s < 0 else -q) > -.99 else 1) ** .5
                z = .035 + max(0, ed) * (.27 + .09 * noise.noise(V((x * 4, q * 3, s)))); v.append(m2 @ V((x * (W + .80), q * (L / 2 + .06), z)))
        k = len(v); v += [m2 @ V(((i / nx * 2 - 1) * (W + .80), (j / ny * 2 - 1) * (L / 2 + .06), .028)) for i in range(nx + 1) for j in range(ny + 1)]
        q = lambda i, j, o=0: o + i * (ny + 1) + j
        for i in range(nx):
            for j in range(ny): f += [(q(i, j), q(i + 1, j), q(i + 1, j + 1), q(i, j + 1)), (q(i, j, k), q(i, j + 1, k), q(i + 1, j + 1, k), q(i + 1, j, k))]
        for i in range(nx): f += [(q(i, 0), q(i, 0, k), q(i + 1, 0, k), q(i + 1, 0)), (q(i, ny), q(i + 1, ny), q(i + 1, ny, k), q(i, ny, k))]
        for j in range(ny): f += [(q(0, j), q(0, j + 1), q(0, j + 1, k), q(0, j, k)), (q(nx, j), q(nx, j, k), q(nx, j + 1, k), q(nx, j + 1))]
        snow.append(mesh("sn", v, f))
    snow.append(cyl((-W - .78, 0, ridge + .10), (W + .78, 0, ridge + .10), .24, seg=12))
    ice = []
    for s in (-1, 1):
        for i in range(34):
            if r.random() < .75: x = -W - .6 + i * .306 + r.uniform(-.08, .08); l = r.uniform(.12, .55); ice.append(cone((x, s * (D + .78), top - .24), (x, s * (D + .78), top - .26 - l), .024, .002, 6))
    floor = [b((-W + .12 + (i + .5) * (2 * W - .24) / 30, 0, fl - .05), ((2 * W - .24) / 30 - .008, 2 * D - .2, .10), bevel=.006) for i in range(30)]
    porch = [b((-1.9 + (i + .5) * .2, -D - .95, fl - .05), (.19, 1.6, .10), bevel=.006) for i in range(19)] + [b((0, -D - 1.95, .045), (1.7, .36, .09), bevel=.01)]
    posts = [cyl((x, -D - 1.62, 0), (x, -D - 1.62, 2.44), .085, seg=10) for x in (-1.8, 1.8)] + [cyl((-2.05, -D - 1.62, 2.48), (2.05, -D - 1.62, 2.48), .08, seg=10)]
    pr = [b((-2.0 + (i + .5) * .25, -D - .95, 2.70), (.24, 1.95, .045), (7, 0, 0), .006) for i in range(16)]; snow.append(fuse([box((0, -D - .95, 2.80), (3.95, 1.85, .16), (7, 0, 0), .07, 3)], "s", .05, 3, 260, .05, 3))
    fr = []
    for x0, x1, z0, z1 in (door, win(-2.7)): fr += [b((q, -D - .02, (z0 + z1) / 2), (.10, .34, z1 - z0), bevel=.01) for q in (x0 + .03, x1 - .03)] + [b(((x0 + x1) / 2, -D - .02, z1 + .03), (x1 - x0 + .26, .36, .13), bevel=.012)] + ([b(((x0 + x1) / 2, -D - .02, z0 - .03), (x1 - x0 + .26, .42, .09), bevel=.012)] if z0 > .3 else [])
    x0, x1, z0, z1 = win(1.6); fr += [b((q, D + .02, (z0 + z1) / 2), (.10, .34, z1 - z0), bevel=.01) for q in (x0 + .03, x1 - .03)] + [b(((x0 + x1) / 2, D + .02, z), (x1 - x0 + .26, .38, .10), bevel=.012) for z in (z0 - .03, z1 + .03)]
    x0, x1, z0, z1 = win(.3)
    for s in (-1, 1): fr += [b((s * W, q, (z0 + z1) / 2), (.34, .10, z1 - z0), bevel=.01) for q in (x0 + .03, x1 - .03)] + [b((s * W, (x0 + x1) / 2, z), (.38, x1 - x0 + .26, .10), bevel=.012) for z in (z0 - .03, z1 + .03)]
    chim = []
    for i in range(13):
        for j in range(3): chim.append(box((2.9 + (j - 1) * .3 + r.uniform(-.02, .02), 1.5, top + .35 + i * .19), (.31, .72, .195), (0, 0, r.uniform(-3, 3)), .045, 2))
    snow.append(ball((2.9, 1.5, top + .35 + 13 * .19), (.50, .42, .12)))
    out("LogCabin", {"Bark_Logs": logs, "Straw_Ends": ends, "Plank_Roof": boards + pr, "Snow_Roof": snow, "ClearIce_Icicles": ice, "Wood_Floor": floor + porch, "Teak_Frames": fr + posts, "Rock_Chimney": chim}, ao=.55, dist=1.6)

def SnowPine():
    """8.5 m, every branch bent under its snow."""
    reset(); r = random.Random(8); trunk = [tube([(0, 0, -.4), (.05, 0, 2), (0, .04, 5), (0, 0, 8.2)], [.30, .23, .13, .03], 9)]; leaf = []; snow = []; dead = [cone((0, 0, z), (.8 * math.cos(a), .8 * math.sin(a), z - .1), .03, .006, 5) for z, a in ((1.0, 1), (1.3, 3.4), (1.55, 5.2))]
    for k in range(9):
        z = 1.9 + k * .76; L = 2.35 * (1 - k / 9.6) + .22; n = 11 - k // 2
        for i in range(n):
            a = (i + (k % 2) * .5 + r.uniform(-.12, .12)) / n * T; l = L * r.uniform(.84, 1.1); dz = -.30 * l; w = .30 * l + .10; c, s = math.cos(a), math.sin(a)
            p = lambda q, e, h: (c * q - s * e, s * q + c * e, z + h)
            v = [p(.02, 0, .22), p(l * .45, -w, dz * .35 - .14), p(l * .45, 0, dz * .30 + .12), p(l * .45, w, dz * .35 - .14), p(l * .82, -w * .7, dz * .9 - .12), p(l * .82, 0, dz * .85 + .04), p(l * .82, w * .7, dz * .9 - .12), p(l * 1.06, 0, dz * 1.35)]
            f = [(0, 1, 2), (0, 2, 3), (1, 4, 5, 2), (2, 5, 6, 3), (4, 7, 5), (5, 7, 6)]
            leaf.append(mesh("l", v + [(x, y, q - .05) for x, y, q in v], f + [tuple(q + 8 for q in g[::-1]) for g in f]))
            u = [V(q) for q in v]; m = u[2]; e = [u[0] + V((0, 0, .05)), u[2] + (u[1] - u[2]) * .62 + V((0, 0, .045)), u[2] + V((0, 0, .10)), u[2] + (u[3] - u[2]) * .62 + V((0, 0, .045)), u[5] + (u[4] - u[5]) * .6 + V((0, 0, .045)), u[5] + V((0, 0, .09)), u[5] + (u[6] - u[5]) * .6 + V((0, 0, .045)), u[7] + V((0, 0, .05))]
            snow.append(mesh("s", e, f))
    snow.append(cone((0, 0, 7.9), (0, 0, 8.7), .16, .01, 8)); leaf.append(cone((0, 0, 7.4), (0, 0, 8.5), .30, .02, 9)); snow.append(lathe([(0, .16), (.35, .12), (.62, 0), (0, 0)], 14))
    out("SnowPine", {"Bark_Trunk": trunk + dead, "Pine_Needles": leaf, "Snow_Load": snow}, ao=.5, dist=1.0, sharp=60)

def Deer():
    """A stag, 1.5 m at the shoulder with his head up. Legs and head on pivots."""
    reset(); body = fuse([ball((0, .10, 1.02), (.235, .56, .26)), ball((0, -.34, 1.06), (.215, .27, .29)), ball((0, .52, 1.06), (.21, .24, .25)), ball((0, -.06, .90), (.18, .42, .20)), tube([(0, .72, 1.18), (0, .82, 1.12), (0, .85, 1.02)], [.05, .045, .02])], "HayFur_Body", .018, 3, 1300, .008, 14)
    P = (0, -.50, 1.18); head = fuse([tube([(0, -.42, 1.10), (0, -.60, 1.36), (0, -.70, 1.60)], [.175, .125, .095]), ball((0, -.76, 1.66), (.092, .13, .098)), tube([(0, -.80, 1.65), (0, -.98, 1.58), (0, -1.06, 1.555)], [.072, .052, .045]), both(tube([(.075, -.70, 1.73), (.19, -.66, 1.79), (.25, -.66, 1.79)], [.030, .045, .008]))], "HayFur_Head", .013, 3, 1200, .005, 16)
    dark = join([ball((0, -1.095, 1.575), (.034, .022, .026), sub=2)] + both(ball((.079, -.80, 1.695), (.014, .020, .018), sub=2)), "Black_HeadNose"); white = fuse([ball((0, .755, 1.03), (.115, .075, .15)), ball((0, -.63, 1.26), (.08, .10, .15))], "White_Rump", .015, 2, 260)
    ant = []
    for s in (1, -1):
        m = [(s * .045, -.73, 1.745), (s * .15, -.66, 1.95), (s * .30, -.60, 2.15), (s * .33, -.72, 2.38), (s * .26, -.88, 2.52)]; ant.append(tube(m, [.026, .023, .020, .015, .005], 8))
        ant += [tube([m[1], (s * .15, -.80, 2.03), (s * .13, -.90, 2.13)], [.017, .013, .004], 7), tube([m[2], (s * .42, -.62, 2.30), (s * .46, -.66, 2.44)], [.016, .012, .004], 7), tube([m[3], (s * .42, -.78, 2.50), (s * .43, -.84, 2.60)], [.013, .010, .003], 7)]
    ant = join(ant, "Bone_HeadAntlers"); parts = [body, head, dark, white, ant]
    for o in (head, dark, ant): pivot(o, P)
    for n, x, y, bk in (("FL", .11, -.40, 0), ("FR", -.11, -.40, 0), ("BL", .12, .48, 1), ("BR", -.12, .48, 1)):
        pts = [(x, y, .98), (x, y + .02, .56), (x, y - .01, .30), (x, y - .02, .06)] if not bk else [(x, y, 1.02), (x, y + .02, .68), (x, y + .15, .48), (x, y + .08, .06)]
        g = fuse([tube(pts, [.105 if not bk else .135, .052, .036, .036])], "HayFur_Leg" + n, .012, 2, 260); h = join([cyl((x, pts[3][1] - .02, 0), (x, pts[3][1], .085), .046, .036, seg=10)], "Black_Leg" + n)
        for o in (g, h): pivot(o, (x, y, .95)); parts.append(o)
    def coat(p, n): k = .82 + noise.fractal(p * 14, 1, 2, 3) * .25; c = (k, k, k); return mix(c, (1.7, 1.65, 1.5), step(.86, .74, p.z) * step(-.3, -.8, n.z) * .7)
    shade(parts, {o.name: coat for o in parts if o.name.startswith("HayFur")}, ao=.6, dist=.35); export("Deer", parts)

def MeatLeg():
    """A leg of venison on the bone. 0.6 long, lies on z = 0."""
    reset(); m = fuse([ball((-.10, 0, .13), (.20, .13, .125)), tube([(-.02, 0, .13), (.16, 0, .10), (.24, 0, .085)], [.115, .062, .036])], "Flesh_Joint", .010, 3, 600, .008, 20); fat = fuse([tube([(-.27, -.04, .18), (-.14, .02, .245), (.02, .01, .225), (.12, 0, .16)], [.02, .034, .03, .012])], "Fat_Rind", .008, 2, 220)
    bone = fuse([tube([(.20, 0, .09), (.33, 0, .075)], [.021, .020]), ball((.345, .018, .078), .027), ball((.345, -.018, .075), .027)], "Bone_End", .007, 2, 260); st = join([ring((-.10 + i * .075, 0, .125), .128 - i * .017, .005, (0, 90, 0), 18, 5) for i in range(3)], "Rope_String")
    parts = [m, fat, bone, st]; shade(parts, {}, ao=.5, dist=.1); export("MeatLeg", parts)

def LogPile():
    """Five split logs in a rope, 0.62 long: an armful. Origin in the middle of its underside."""
    reset(); r = random.Random(2); bark = []; cut = []
    for x, z in ((-.13, .08), (.02, .075), (.16, .085), (-.055, .205), (.10, .21)):
        a = r.uniform(0, 360); n = 9; q = [(math.cos(i / n * math.pi) * .085, math.sin(i / n * math.pi) * .085 - .03) for i in range(n + 1)]; c, s = math.cos(math.radians(a)), math.sin(math.radians(a)); q = [(u * c - w * s, u * s + w * c) for u, w in q]; j = r.uniform(-.03, .03)
        v = [(x + u, y + j, z + w) for y in (-.31, .31) for u, w in q]; m = len(q); bark.append(mesh("b", v, [(i, i + 1, m + i + 1, m + i) for i in range(n)])); cut.append(mesh("c", v, [(n, 0, m, m + n), tuple(range(m))[::-1], tuple(range(m, 2 * m))]))
    rope = [tube([(.265 * math.cos(i / 14 * T) + .015, y, .145 + .150 * math.sin(i / 14 * T)) for i in range(15)], [.010] * 15, 6) for y in (-.16, .16)]
    out("LogPile", {"Bark_Logs": bark, "Straw_Cut": cut, "Rope_Ties": rope}, ao=.45, dist=.12)

def FoodTin():
    """A cardboard tray with six tins of beans: 0.42 wide."""
    reset(); tray = [b((0, 0, .008), (.42, .30, .016))] + [b((0, s * .148, .045), (.42, .008, .09)) for s in (1, -1)] + [b((s * .208, 0, .045), (.008, .30, .09)) for s in (1, -1)]; tin = []; lab = []; lids = []
    for i in range(6):
        x, y = -.135 + i % 3 * .135, -.068 + i // 3 * .136; tin.append(lathe([(0, .016), (.056, .016), (.060, .022), (.056, .028), (.056, .15), (.060, .156), (.056, .162), (.050, .160), (.050, .154), (0, .154)], 20)); at(tin[-1], (x, y, 0)); lab.append(cyl((x, y, .036), (x, y, .142), .0575, seg=20)); lids.append(ring((x, y + .01, .157), .013, .003, (0, 0, 0), 12, 5))
    beans = [ball((x + math.cos(a) * .061 * 0, -.068 - .058, .088), (.022, .004, .028), sub=2) for x in (-.135, 0, .135) for a in (0,)]
    out("FoodTin", {"Cardboard_Tray": tray, "Tin_Cans": tin, "Orange_Labels": lab, "Metal_Rings": lids, "White_Beans": beans}, ao=.4, dist=.08)

def WaterCan():
    """A 20 litre jerrycan, 0.46 high, with water behind its little window."""
    reset(); body = fuse([box((0, 0, .19), (.34, .17, .36), (0, 0, 0), .035, 3)], "q", .012, 2, 420); rib = [bar((s * .12, y * .087, .06), (-s * .12, y * .087, .32), .022, .012) for s in (1, -1) for y in (1, -1)]
    hand = [tube([(-.12, y, .36), (-.11, y, .42), (.03, y, .43), (.06, y, .37)], [.014] * 4, 8) for y in (-.045, 0, .045)]; cap = [cyl((.115, 0, .355), (.145, 0, .43), .036, seg=16), cyl((.140, 0, .418), (.150, 0, .445), .044, seg=16)]
    out("WaterCan", {"PaintBlue_Can": [body] + rib + hand, "Black_Cap": cap, "Water_Level": [b((.172, 0, .17), (.006, .05, .22), bevel=.002)]}, ao=.4, dist=.12)

def RolledRug():
    """A rug, rolled up and tied. It's 1.75 m long and there's a pair of boots sticking out. Nothing to see here. Lies along X on z = 0."""
    reset(); n = 64; v = []; f = []; L = .74
    for x in (-L, L):
        for i in range(n + 1):
            a = i / n * T * 2.6; q = .10 + .125 * i / n; v.append((x + .012 * math.sin(i), q * math.cos(a) * 1.0, .215 + q * math.sin(a) * .92))
    k = n + 1; f = [(i, i + 1, k + i + 1, k + i) for i in range(n)]; rug = mesh("r", v, f); m = rug.modifiers.new("t", "SOLIDIFY"); m.thickness = .018; bpy.context.view_layer.objects.active = rug; bpy.ops.object.modifier_apply(modifier="t")
    fr = [cyl((s * L, .225 * math.cos(a) , .215 + .207 * math.sin(a)), (s * (L + .06), .23 * math.cos(a), .20 + .21 * math.sin(a) - .015), .006, seg=5) for s in (1, -1) for a in [i / 34 * T for i in range(34)]]
    band = [ring((x, 0, .215), .229, .012, (0, 90, 0), 28, 5) for x in (-.56, .56, -.50, .50)]; rope = [ring((x, 0, .215), .236, .013, (0, 90, 0), 26, 6) for x in (-.27, .05, .33)] + [ball((x, 0, .455), .024, sub=2) for x in (-.27, .05, .33)]
    lump = [ball((-.15, 0, .215), (.42, .165, .165)), ball((.45, 0, .21), (.25, .13, .13))]
    boot = [fuse([tube([(-.70, s * .075, .20), (-.86, s * .085, .20)], [.058, .056]), tube([(-.86, s * .085, .17), (-.875, s * .10, .30), (-.87, s * .105, .345)], [.058, .050, .036])], "b", .010, 2, 300) for s in (1, -1)]; sole = [box((-.925, s * .095, .235), (.022, .092, .25), (0, 0, 0), .010, 2) for s in (1, -1)]
    out("RolledRug", {"Red_Rug": [rug] + lump, "Gold_Fringe": fr, "RoyalRed_Bands": band, "Rope_Ties": rope, "Leather_Boots": boot, "Black_Soles": sole}, ao=.5, dist=.2)

def WoodStove():
    """Cast iron, 0.72 wide: a glass door with the fire behind it, a kettle on top and a pipe up to 2.9 m."""
    reset(); iron = [box((0, 0, .56), (.70, .52, .62), (0, 0, 0), .035, 2), box((0, 0, .89), (.80, .62, .05), (0, 0, 0), .016, 2), box((0, 0, .24), (.76, .58, .04), (0, 0, 0), .012, 2)] + [tube([(sx * .28, sy * .20, .24), (sx * .34, sy * .24, .12), (sx * .33, sy * .25, 0)], [.04, .03, .035], 8) for sx in (1, -1) for sy in (1, -1)]
    pipe = [cyl((0, .10, .90), (0, .10, 2.95), .078, seg=16)] + [cyl((0, .10, z), (0, .10, z + .05), .088, seg=16) for z in (.92, 1.6, 2.3)]; door = [b((0, -.275, .70), (.50, .03, .06), bevel=.008), b((0, -.275, .40), (.50, .03, .06), bevel=.008), b((.22, -.275, .55), (.06, .03, .30), bevel=.008), b((-.22, -.275, .55), (.06, .03, .30), bevel=.008), b((0, -.28, .55), (.012, .02, .28))]
    knob = [tube([(.215, -.29, .60), (.215, -.34, .60), (.215, -.345, .50)], [.010] * 3, 6)]; fire = [b((0, -.264, .55), (.40, .006, .26))]; glow = [cone((x, -.268, .43), (x + .01, -.270, .43 + h), .035, .003, 6) for x, h in ((-.12, .13), (-.05, .20), (.03, .16), (.10, .11))]
    ket = lathe([(0, .915), (.105, .915), (.115, .95), (.10, 1.02), (.055, 1.055), (0, 1.06)], 20); at(ket, (.20, -.10, 0)); k2 = [tube([(.12, -.12, .97), (.05, -.15, 1.01), (.03, -.16, 1.05)], [.020, .014, .011], 8), tube([(.14, -.10, 1.04), (.20, -.10, 1.15), (.26, -.10, 1.04)], [.008] * 3, 6), ball((.20, -.10, 1.068), .014, sub=2)]
    out("WoodStove", {"Gunmetal_Stove": iron, "Iron_Pipe": pipe, "Black_Door": door, "Brass_Knob": knob, "Ember_Fire": fire, "Flame_Fire": glow, "Tin_Kettle": [ket] + k2}, ao=.45, dist=.3)

def PantryShelf():
    """1.5 x 1.9: four shelves, half full: jars, tins, a sack, a cheese, bottles. Its back is at y = .2."""
    reset(); r = random.Random(5); wood = [b((s * .74, 0, .95), (.05, .38, 1.9), bevel=.006) for s in (1, -1)] + [b((0, 0, z), (1.46, .38, .04), bevel=.005) for z in (.10, .55, 1.0, 1.45, 1.88)] + [b((0, .185, .95), (1.46, .015, 1.86))]
    jar = []; jam = []; lid = []; tin = []; lab = []; bot = []
    for z in (.57, 1.02, 1.47):
        x = -.62
        while x < .62:
            k = r.random(); y = r.uniform(-.06, .04)
            if k < .4: jam.append(cyl((x, y, z + .004), (x, y, z + .13), .046, seg=12)); jar.append(cyl((x, y, z), (x, y, z + .165), .051, seg=12)); lid.append(cyl((x, y, z + .165), (x, y, z + .185), .047, seg=12))
            elif k < .75: tin.append(cyl((x, y, z), (x, y, z + .14), .050, seg=14)); lab.append(cyl((x, y, z + .02), (x, y, z + .12), .0515, seg=14))
            elif k < .9: bot.append(at(lathe([(0, 0), (.036, 0), (.036, .16), (.013, .22), (.013, .27), (0, .27)], 10), (x, y, z)))
            x += r.uniform(.12, .22)
    sack = [fuse([ball((-.42, 0, .29), (.20, .15, .19)), ball((-.42, 0, .47), (.07, .06, .06))], "s", .016, 2, 380, .014, 9)]; ch = [cyl((.18, 0, .12), (.18, 0, .24), .15, seg=26, bevel=.02)]; pot = [ball((.52 + x, y, .17 + z), (.055, .045, .045), sub=2) for x, y, z in ((0, 0, 0), (.09, .03, 0), (.05, -.08, 0), (-.06, .07, 0), (.03, .01, .075))]
    out("PantryShelf", {"Plank_Shelf": wood, "Glass_Jars": jar, "Oxblood_Jam": jam, "OldGold_Lids": lid, "Tin_Cans": tin, "Orange_Labels": lab, "Green_Bottles": bot, "Sack_Flour": sack, "Banana_Cheese": ch, "Leather_Potatoes": pot}, ao=.5, dist=.25)

def Well():
    """A stone well with a little snowy roof and a bucket. 1.7 across."""
    reset(); r = random.Random(4); st = []
    for k in range(4):
        for i in range(14): a = (i + k % 2 * .5) / 14 * T; o = box((0, 0, 0), (.36, .24, .215), (r.uniform(-3, 3), r.uniform(-3, 3), 0), .05, 2); o.data.transform(Matrix.Translation(V((.76 * math.cos(a), .76 * math.sin(a), .10 + k * .215))) @ Matrix.Rotation(a + math.pi / 2, 4, "Z")); st.append(o)
    post = [b((s * .82, 0, 1.1), (.13, .13, 2.2), bevel=.012) for s in (1, -1)] + [cyl((-.95, 0, 1.45), (.95, 0, 1.45), .075, seg=12)] + [tube([(.95, 0, 1.45), (1.05, 0, 1.45), (1.05, 0, 1.20), (1.20, 0, 1.20)], [.02] * 4, 7)]
    roof = [b((0, s * .42, 2.32), (2.2, 1.0, .05), (s * -35, 0, 0), .008) for s in (1, -1)]; snow = [fuse([box((0, s * .44, 2.41), (2.25, 1.0, .10), (s * -35, 0, 0), .05, 3) for s in (1, -1)], "s", .035, 3, 400, .03, 4), fuse([tube([(.80 * math.cos(i / 16 * T), .80 * math.sin(i / 16 * T), .87) for i in range(17)], [.09] * 17)], "t", .035, 2, 400, .03, 4)]
    rope = [cyl((.05, 0, 1.45), (.05, 0, 1.02), .012, seg=6)] + [ring((-.12 + i * .03, 0, 1.45), .083, .013, (0, 90, 0), 14, 5) for i in range(9)]; buck = [lathe([(0, .72), (.12, .72), (.155, 1.0), (.140, 1.0), (.11, .74), (0, .74)], 16)]; at(buck, (.05, 0, 0)); hoop = [tube([(.05 - .15, 0, .98), (.05, 0, 1.06), (.05 + .15, 0, .98)], [.007] * 3, 5)]
    out("Well", {"Rock_Ring": st, "Wood_Frame": post + roof, "Snow_Roof": snow, "Rope_Rope": rope, "Tin_Bucket": buck, "Iron_Handle": hoop, "Darkness_Deep": [cyl((0, 0, .06), (0, 0, .30), .64, seg=24)]}, ao=.5, dist=.5)

def WheelieBin():
    """A green bin on two wheels, 1.1 high. Lid on a pivot at the back."""
    reset(); v = []
    for z, w, d in ((.10, .215, .23), (.98, .29, .345)): v += [(-w, -d, z), (w, -d, z), (w, d, z), (-w, d, z)]
    tub = mesh("t", v, [(0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7), (3, 2, 1, 0)]); m = tub.modifiers.new("b", "BEVEL"); m.width = .035; m.segments = 2; bpy.context.view_layer.objects.active = tub; bpy.ops.object.modifier_apply(modifier="b"); s2 = tub.modifiers.new("s", "SOLIDIFY"); s2.thickness = .012; bpy.ops.object.modifier_apply(modifier="s")
    rim = [box((0, s * .345, .97), (.62, .045, .05), bevel=.012) for s in (1, -1)] + [box((s * .29, 0, .97), (.045, .70, .05), bevel=.012) for s in (1, -1)] + [box((x, -.29, .52), (.03, .06, .62), (6, 0, 0), .010) for x in (-.13, 0, .13)]
    hand = [cyl((-.24, .43, 1.0), (.24, .43, 1.0), .018, seg=10)] + [b((s * .24, .39, .99), (.03, .10, .04), bevel=.006) for s in (1, -1)]; wh = [cyl((s * .24, .26, .10), (s * .30, .26, .10), .10, seg=20) for s in (1, -1)] + [cyl((-.25, .26, .10), (.25, .26, .10), .014, seg=8)]
    lid = [fuse([box((0, -.01, 1.035), (.64, .78, .05), bevel=.02), box((0, -.02, 1.06), (.52, .62, .05), bevel=.024)], "l", .014, 3, 420)] + [box((0, -.405, 1.02), (.22, .05, .03), bevel=.01)]
    out("WheelieBin", {"PaintedGreen_Tub".replace("Painted", ""): [tub] + rim + hand, "Black_Wheels": wh, "Trim_Lid": lid, "White_Number": [ring((-.05, -.335, .78), .030, .007, (84, 0, 0), 16, 5), b((.05, -.338, .78), (.012, .006, .085), (6, 0, 0))]}, {"Trim_Lid": (0, .37, 1.02)}, ao=.5, dist=.3)

def ChestFreezer():
    """A white chest freezer, 1.35 long. Lid on a pivot at the back, frost and peas inside."""
    reset(); w, d, h = .675, .33, .84; shell = [box((0, s * (d - .03), h / 2 + .02), (2 * w, .06, h - .04), bevel=.014) for s in (1, -1)] + [box((s * (w - .03), 0, h / 2 + .02), (.06, 2 * d, h - .04), bevel=.014) for s in (1, -1)] + [b((0, 0, .08), (2 * w - .04, 2 * d - .04, .06))]
    lid = [box((0, 0, h + .035), (2 * w + .02, 2 * d + .02, .07), bevel=.022, seg=3)]; han = [box((0, -d - .022, h + .02), (.24, .03, .035), bevel=.010)]; grill = [b((w - .16, -d - .004, .10 + i * .018), (.20, .008, .008)) for i in range(5)]; led = [ball((-w + .10, -d - .004, .12), .010, sub=2)]
    r = random.Random(7); ice = [ball((r.uniform(-.55, .55), r.uniform(-.22, .22), .42), (.16, .11, .07), sub=2) for _ in range(16)] + [b((0, 0, .38), (2 * w - .14, 2 * d - .14, .06))]; peas = [box((x, y, .50), (.24, .16, .06), (6, 4, a), .025, 2) for x, y, a in ((-.3, .05, 20), (.05, -.08, -15), (.35, .06, 50))]
    out("ChestFreezer", {"White_Shell": shell, "White_Lid": lid + han, "Black_Grill": grill, "NeonGreen_Led": led, "Snow_Frost": ice, "Green_Peas": peas}, {"White_Lid": (0, d, h)}, ao=.45, dist=.3)

def PoliceCar():
    """A police car that isn't any car in particular: 4.5 m, a blue and yellow chequer, lights on the roof (PaneBlue_Lights, Red_Lights). Faces -Y."""
    reset(); W = .90; prof = [(-2.22, .32), (-2.26, .52), (-2.16, .70), (-1.25, .86), (-.98, .92), (-.32, 1.36), (.20, 1.44), (.95, 1.40), (1.62, 1.02), (2.12, .97), (2.22, .82), (2.20, .34)]
    def hull(pts, w, taper=0):
        v = []
        for s in (-1, 1): v += [(s * (w - max(0, z - .92) * taper), y, z) for y, z in pts]
        n = len(pts); return mesh("h", v, [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)] + [tuple(range(n)), tuple(range(n, 2 * n))])
    low = hull([p if p[1] <= .97 or True else p for p in prof], W, .42); m = low.modifiers.new("b", "BEVEL"); m.width = .055; m.segments = 3; m.limit_method = "ANGLE"; bpy.context.view_layer.objects.active = low; bpy.ops.object.modifier_apply(modifier="b")
    for y in (-1.42, 1.38):
        k = cyl((-1.2, y, .33), (1.2, y, .33), .385, seg=28); q = low.modifiers.new("w", "BOOLEAN"); q.object = k; q.operation = "DIFFERENCE"; q.solver = "EXACT"; bpy.context.view_layer.objects.active = low; bpy.ops.object.modifier_apply(modifier="w"); bpy.data.objects.remove(k)
    side = lambda s, y, z: s * (W - max(0, z - .92) * .42 + .004)
    glass = []
    for s in (1, -1):
        for a in ([(-.86, .97), (-.34, 1.31), (.17, 1.375), (.17, .97)], [(.25, .97), (.25, 1.375), (.92, 1.335), (1.46, 1.02), (1.42, .97)]): glass.append(mesh("g", [(side(s, y, z), y, z) for y, z in a] + [(side(s, y, z) - s * .02, y, z) for y, z in a], [tuple(range(len(a))), tuple(range(len(a), 2 * len(a)))[::-1]]))
    for (y0, z0), (y1, z1) in (((-.965, .945), (-.345, 1.355)), ((.98, 1.395), (1.60, 1.045))): glass.append(mesh("g", [(x * (W - .07 - max(0, z - .92) * .42), y + (-.012 if y < 0 else .012), z + .012) for x, y, z in ((-1, y0, z0), (1, y0, z0), (1, y1, z1), (-1, y1, z1))], [(0, 1, 2, 3)]))
    chk = ([], [])
    for s in (1, -1):
        for i in range(18):
            for j in range(2):
                y = -1.98 + i * .23
                if min(abs(y - -1.42), abs(y - 1.38)) < .46 and j == 0: continue
                chk[(i + j) % 2].append(b((s * (W + .003), y, .66 + j * .115), (.006, .226, .112)))
    tyre = []; rim = []
    for y in (-1.42, 1.38):
        for s in (1, -1): o = lathe([(.20, -.10), (.31, -.10), (.335, -.07), (.335, .07), (.31, .10), (.20, .10)], 28); o.data.transform(Matrix.Translation(V((s * .79, y, .335))) @ Matrix.Rotation(math.pi / 2, 4, "Y")); tyre.append(o); rim += [cyl((s * .80, y, .335), (s * .875, y, .335), .205, .19, seg=24)] + [bar((s * .885, y, .335), (s * .885, y + .19 * math.cos(q), .335 + .19 * math.sin(q)), .045, .02) for q in [i / 5 * T for i in range(5)]]
    lamp = [box((s * .62, -2.235, .62), (.36, .06, .12), (0, 0, s * 9), .02) for s in (1, -1)]; tail = [box((s * .68, 2.20, .80), (.30, .05, .13), (0, 0, s * -7), .02) for s in (1, -1)]; dark = [box((0, -2.25, .44), (1.0, .05, .16), bevel=.02), box((0, 2.215, .42), (1.2, .05, .14), bevel=.02), box((0, .28, 1.47), (1.10, .26, .035), bevel=.01)] + [box((s * .99, -.66, 1.0), (.16, .10, .11), (0, 0, 0), .03) for s in (1, -1)] + [b((s * (W + .008), y, .90), (.012, .13, .018)) for s in (1, -1) for y in (.06, .78)]
    blue = [box((-.31, .28, 1.535), (.46, .22, .10), bevel=.03)]; red = [box((.31, .28, 1.535), (.46, .22, .10), bevel=.03)]; under = [b((0, 0, .26), (1.5, 4.1, .12))]
    out("PoliceCar", {"PaintWhite_Body": low, "MirrorGlass_Windows": glass, "PaintBlue_Check": chk[0], "Yellow_Check": chk[1], "Rubber_Tyres": tyre, "Chrome_Rims": rim, "HeadLight_Front": lamp, "Red_Tail": tail, "Black_Trim": dark + under, "PaneBlue_Lights": blue, "Red_Lights": red}, ao=.5, dist=.6)

ALL = [LogCabin, SnowPine, Deer, MeatLeg, LogPile, FoodTin, WaterCan, RolledRug, WoodStove, PantryShelf, Well, WheelieBin, ChestFreezer, PoliceCar]
if __name__ == "__main__":
    want = sys.argv[1:]
    for f in ALL:
        if not want or f.__name__ in want: f()

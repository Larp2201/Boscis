"""Banana Island and Fort Coconut: what stands there that isn't in another town, and what you steal there.
Run: python3 tools/blender/make_island.py [Name ...]   Front = -Y (Unity's +Z), origin on the floor."""
import os, sys, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
from make_props import cyl, lathe, crisp, speck, BananaShape
from make_town import mesh, wall, slab, pitched, window, door, rail, chimney
from mathutils import Vector
T = math.tau
def b(at, size, rot=(0, 0, 0), bevel=0): return box(at, size, rot, bevel, 1)
def at(objs, p=(0, 0, 0), rz=0, k=1):
    m = Matrix.Translation(V(p)) @ Matrix.Rotation(math.radians(rz), 4, "Z") @ Matrix.Scale(k, 4)
    for o in flat([objs]): o.data.transform(m)
    return objs
def beam(a, c, r, seg=6): return cyl(a, c, r, seg=seg)
def bar(a, c, w, d=None):
    """A square bar from a to c."""
    a, c = V(a), V(c); o = box((0, 0, 0), (w, d or w, (c - a).length), bevel=0); o.data.transform(Matrix.Translation((a + c) / 2) @ (c - a).to_track_quat("Z", "Y").to_matrix().to_4x4()); return o
def out(name, parts, pivots=None, ao=.45, dist=1.2, paints=None, sharp=32):
    objs = []
    for k, v in parts.items():
        v = flat([v])
        if v: o = crisp(join(v, k), sharp); objs.append(o)
    for o in objs:
        if pivots and o.name in pivots: pivot(o, pivots[o.name])
    shade(objs, paints or {}, ao=ao, dist=dist, rays=24, ground=True); export(name, objs)
def dome(r, h, n=16, z=0, rows=5): return lathe([(r * math.cos(i / rows * T / 4), z + h * math.sin(i / rows * T / 4)) for i in range(rows)] + [(0, z + h)], n)
def stripes(profile, n, deep=0.0):
    """A round tent roof in n pieces: gives back the even and the odd ones."""
    two = ([], [])
    for k in range(n):
        v = []; f = []; m = 3
        for r, z in profile:
            for j in range(m):
                q = (k + j / (m - 1)) / n * T; s = 1 - deep * math.sin(j / (m - 1) * math.pi); v.append((r * s * math.cos(q), r * s * math.sin(q), z))
        for i in range(len(profile) - 1):
            for j in range(m - 1): f.append((i * m + j, i * m + j + 1, i * m + m + j + 1, i * m + m + j))
        o = mesh("s", v, f); x = o.modifiers.new("t", "SOLIDIFY"); x.thickness = .05; bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier="t"); two[k % 2].append(o)
    return two

# ------------------------------------------------------------------------------------------------ the bank
def IsleBank():
    """14 x 13: steps, columns, a gable with a golden banana, a counter with bars and behind it the strong room (its door is VaultDoor)."""
    reset(); w, d, h, z = 14.0, 11.0, 5.2, .36; F, B = -d / 2 + .15, d / 2 - .15; W = w / 2 - .15
    lime = [wall('x', F, -w / 2, w / 2, 0, h, [(-1.1, 1.1, z, 3.2 + z), (-5.6, -3.6, 1.4, 3.9), (3.6, 5.6, 1.4, 3.9)], .3), wall('x', B, -w / 2, w / 2, 0, h, (), .3)] + [wall('y', s * W, -d / 2 + .3, d / 2 - .3, 0, h, [(-3.2, -1.6, 1.4, 3.6)], .3) for s in (-1, 1)]
    lime += [b((0, -d / 2 - .05, h - .12), (w + .3, .5, .3)), b((0, -d / 2 - 1.3, 4.42), (10.6, 2.6, .62)), b((0, -d / 2 - 1.3, 4.82), (11.1, 3.0, .2))]
    lime += [slab(-W, W, F, B, h, h + .2)] + [b((0, s * (d / 2 - .1), h + .5), (w + .2, .3, .7)) for s in (-1, 1)] + [b((s * (w / 2 - .1), 0, h + .5), (.3, d, .7)) for s in (-1, 1)]
    gable = mesh("g", [(x, y, zz) for y in (-d / 2 - 2.7, -d / 2 + .1) for x, zz in ((-5.4, 4.92), (5.4, 4.92), (0, 7.0))], [(0, 1, 2), (3, 5, 4), (0, 3, 4, 1), (1, 4, 5, 2), (2, 5, 3, 0)]); lime.append(gable)
    lime += [bar((s * 5.7, -d / 2 - 1.3, 4.9), (0, -d / 2 - 1.3, 7.13), 3.1, .16) for s in (-1, 1)]
    steps = [b((0, -d / 2 - 1.45 - i * .2, z - .06 - i * .12), (11.0 + i * .5, 3.0 + i * .4, .12)) for i in range(3)] + [slab(-W, W, F, B, z - .3, z)]
    col = []
    for x in (-4.6, -1.75, 1.75, 4.6):
        pts = [(.46, z), (.46, z + .1), (.40, z + .16), (.36, z + .24), (.34, 2.2), (.29, 3.8), (.31, 3.84), (.42, 4.0), (.42, 4.12)]; c = lathe(pts, 18); at(c, (x, -d / 2 - 2.35, 0)); col += [c]
    gold = [b((0, -d / 2 - 2.72, 4.42), (7.4, .06, .4), bevel=.01)]; ban = BananaShape(9.0); at(ban, (0, 0, 0)); 
    vs = [v.co.copy() for o in flat([ban]) for v in o.data.vertices]; mid = sum(vs, Vector()) / len(vs)
    for o in flat([ban]): o.data.transform(Matrix.Translation((0, -d / 2 - 2.74, 5.62)) @ Matrix.Rotation(math.radians(90), 4, "Z") @ Matrix.Scale(1.5, 4) @ Matrix.Translation(-mid))
    fr = []; gl = []
    for x in (-4.6, 4.6): f, g, _ = window('x', F, x, 2.65, 2.0, 2.5, -1); fr += f; gl += g
    for s in (-1, 1): f, g, _ = window('y', s * W, -2.4, 2.5, 1.6, 2.2, s); fr += f; gl += g
    doors = []
    for s in (-1, 1): doors += [b((s * 1.12, F + .62, z + 1.6), (.09, 1.05, 3.15))] + [b((s * 1.12, F + .62, z + .75 + k * 1.35), (.13, .8, 1.0), bevel=.02) for k in (0, 1)]
    # the counter: from the right wall to a gap on the left
    y = .2; wood = [b((1.1, y, z + .55), (11.2, .6, 1.1), bevel=.02)] + [b((x, y - .32, z + .55), (1.5, .05, .8), bevel=.02) for x in (-3.4, -1.6, .2, 2.0, 3.8, 5.6)]; top = [b((1.1, y, z + 1.13), (11.4, .8, .07), bevel=.02)]
    brass = [beam((-4.4 + i * .22, y, z + 1.16), (-4.4 + i * .22, y, z + 2.2), .014, 5) for i in range(50) if not (i % 10 in (4, 5))] + [bar((-4.5, y, z + 2.2), (6.6, y, z + 2.2), .06)] + [beam((x, y, z + 1.1), (x, y, z + 2.35), .035, 8) for x in (-4.4, -2.2, 0, 2.2, 4.4, 6.55)]
    # the strong room
    con = [wall('x', 2.75, -W, W, z, h, [(-1.25, 1.25, z, z + 2.5)], .5)] + [wall('y', s * 3.6, 3.0, B - .15, z, h, (), .3) for s in (-1, 1)]
    boxes = []; knobs = []
    for s in (-1, 1):
        for i in range(4):
            for k in range(6): c = (s * 3.4, 3.35 + i * .5, z + .35 + k * .42); boxes.append(b(c, (.08, .46, .38), bevel=.012)); knobs.append(b((c[0] - s * .05, c[1], c[2]), (.03, .1, .04)))
    ringo = [ring((0, 2.49, z + 1.25), 1.29, .10, (90, 0, 0), 32, 8)]
    lamps = [cyl((x, -2.6, h - .7), (x, -2.6, h), .02, seg=6) for x in (-3.5, 3.5)]; glow = [ball((x, -2.6, h - .85), .22, sub=2) for x in (-3.5, 3.5)]
    out("IsleBank", {"Limestone_Walls": lime, "Marble_Floor": steps + col, "Gold_Sign": gold + flat([ban]), "PaintWhite_Trim": fr, "Glass_Panes": gl, "Wood_Counter": wood + doors, "Marble_Top": top, "Brass_Bars": brass + lamps + knobs, "Concrete_Vault": con, "Metal_Boxes": boxes, "Gunmetal_Ring": ringo, "BulbHot_Lamps": glow}, dist=2)
def VaultDoor():
    """Round and heavy. Its hinge is the origin: it swings towards -Y."""
    reset(); r = 1.2; c = (1.32, 0, 1.25); disc = lathe([(0, -.17), (r - .1, -.17), (r - .06, -.12), (r - .06, .0), (r, .02), (r, .15), (r - .05, .2), (.5, .22), (.46, .26), (0, .26)], 40)
    bolts = [cyl(((r - .16) * math.cos(q), (r - .16) * math.sin(q), .2), ((r - .16) * math.cos(q), (r - .16) * math.sin(q), .25), .05, seg=8) for q in [i / 16 * T for i in range(16)]]
    pins = [cyl(((r - .2) * math.cos(q), (r - .2) * math.sin(q), -.09), ((r + .06) * math.cos(q), (r + .06) * math.sin(q), -.09), .045, seg=8) for q in [i / 12 * T for i in range(12)]]
    wheel = [ring((0, 0, .46), .38, .03, (0, 0, 0), 28, 7), lathe([(0, .26), (.09, .26), (.09, .5), (.06, .53), (0, .53)], 14)] + [cyl((0, 0, .46), (.46 * math.cos(q), .46 * math.sin(q), .46), .022, seg=7) for q in [i / 5 * T for i in range(5)]] + [ball((.48 * math.cos(q), .48 * math.sin(q), .46), .035, sub=1) for q in [i / 5 * T for i in range(5)]]
    m = Matrix.Translation(c) @ Matrix.Rotation(math.radians(90), 4, "X")
    for o in [disc] + bolts + pins + wheel: o.data.transform(m)
    hinge = [cyl((0, -.05, .55), (0, -.05, 1.95), .07, seg=12)] + [b((.2, -.08, zz), (.5, .12, .16), bevel=.02) for zz in (.75, 1.75)]
    out("VaultDoor", {"Metal_Door": [disc] + hinge, "Chrome_Bolts": bolts + pins, "Brass_Wheel": wheel}, {"Brass_Wheel": c}, dist=.4)

# ------------------------------------------------------------------------------------------------ loot
def Duffel():
    """A long sports bag, zip on top, handles and a shoulder strap. 70 cm."""
    reset(); prof = []; n = 22; rows = 15; v = []; f = []
    for i in range(rows + 1):
        t = i / rows * 2 - 1; k = (1 - abs(t) ** 7) ** .4 if abs(t) < 1 else 0
        for j in range(n):
            q = j / n * T; c, s = math.cos(q), math.sin(q); e = .72; x = t * .36; fold = 1 + .035 * math.sin(j * 5 + i * 2.1) * (1 - abs(t))
            v.append((x, math.copysign(abs(c) ** e, c) * .155 * k * fold, .15 + math.copysign(abs(s) ** e, s) * (.15 if s < 0 else .165 + .02 * math.sin(i * 1.3)) * k * (fold if s > 0 else 1)))
    for i in range(rows):
        for j in range(n): f.append((i * n + j, i * n + (j + 1) % n, i * n + n + (j + 1) % n, i * n + n + j))
    bag = mesh("bag", v, f); zips = [tube([(x, 0, .322 + .015 * math.sin((x + .36) / .72 * 15 * 1.3)) for x in [-.27 + i * .054 for i in range(11)]], [.008] * 11, 6)]
    straps = []
    for x in (-.15, .15):
        straps += [tube([(x, y * .163, zz) for y, zz in ((1.0, .10), (1.03, .2), (.85, .3), (.5, .38), (0, .42), (-.5, .38), (-.85, .3), (-1.03, .2), (-1.0, .1))], [.013] * 9, 6)]
    long = [tube([(-.35, 0, .2), (-.40, .1, .26), (-.3, .2, .2), (0, .24, .06), (.3, .2, .2), (.40, .1, .26), (.35, 0, .2)], [.011] * 7, 6)]
    metal = [ring((s * .36, 0, .2), .022, .005, (0, 90, 0), 12, 5) for s in (-1, 1)] + [b((.27, 0, .335), (.03, .014, .008))]
    out("Duffel", {"Stealth_Bag": [bag], "Rubber_Straps": straps + long, "Metal_Bits": zips + metal}, dist=.12, ao=.5, sharp=60)
def _nana(p, q, k=1.0):
    o = flat([BananaShape(k)]); m = Matrix.Translation(V(p)) @ Matrix.Rotation(q[2], 4, "Z") @ Matrix.Rotation(q[0], 4, "X") @ Matrix.Rotation(q[1], 4, "Y"); [x.data.transform(m) for x in o]; return o
def BlueBananas():
    """An open box full of them, in straw. The bananas glow in the game."""
    reset(); rng = random.Random(3); wood = []
    for s in (-1, 1): wood += [b((0, s * .235, .06 + k * .115), (.68, .02, .1)) for k in range(3)] + [b((s * .33, 0, .06 + k * .115), (.02, .47, .1)) for k in range(3)]
    wood += [b((x * .31, y * .215, .17), (.035, .035, .35)) for x in (-1, 1) for y in (-1, 1)] + [b((0, 0, .012), (.66, .47, .02))] + [b((.02, .36, .19), (.7, .02, .44), (18, 0, 4))]
    straw = [cone((x, y, .22), (x + rng.uniform(-.09, .09), y + rng.uniform(-.09, .09), .30 + rng.random() * .07), .007, .001, 3) for x, y in [(rng.uniform(-.29, .29), rng.uniform(-.19, .19)) for _ in range(60)]] + [b((0, 0, .2), (.63, .43, .06))]
    na = []
    for i in range(9): na += _nana((-.24 + i % 5 * .12 + rng.uniform(-.02, .02), -.1 + i // 5 * .19, .27 + rng.random() * .03), (rng.uniform(-.3, .3), rng.uniform(-.4, .4), rng.uniform(-.5, .5)), 1.0)
    [thin(o, 90) for o in na]
    out("BlueBananas", {"Wood_Box": wood, "Straw_Straw": straw, "NeonBlue_Bananas": na}, dist=.12)
def MoneyBag():
    reset(); sack = lathe([(0, 0), (.13, .005), (.175, .05), (.185, .12), (.165, .2), (.105, .27), (.055, .305), (.05, .32), (.08, .36), (.095, .385), (.05, .375), (0, .36)], 20)
    for v in sack.data.vertices: v.co.x *= 1 + .07 * math.sin(v.co.z * 30 + math.atan2(v.co.y, v.co.x) * 3); v.co.y *= 1 + .05 * math.cos(math.atan2(v.co.y, v.co.x) * 5)
    rope = [ring((0, 0, .312), .058, .011, a=16, b=6), tube([(.05, -.03, .31), (.09, -.07, .27), (.1, -.075, .22)], [.007] * 3, 5)]
    S = [(-.045, .05), (0, .068), (.045, .05), (.02, .028)]; mark = [tube([(.048, -.181, .165), (.02, -.184, .185), (-.03, -.184, .18), (-.045, -.183, .155), (0, -.186, .13), (.045, -.183, .105), (.03, -.184, .08), (-.02, -.184, .075), (-.048, -.181, .095)], [.009] * 9, 6), cyl((0, -.186, .055), (0, -.182, .205), .007, seg=6)]
    out("MoneyBag", {"Sack_Bag": [sack], "Rope_Rope": rope, "Green_Mark": mark}, dist=.1, sharp=50)
def GoldBars():
    """A little stack: six bars, two layers and one on top."""
    reset(); g = []
    def one(x, y, z, rz):
        o = mesh("bar", [(sx * (.115 if t == 0 else .095), sy * (.045 if t == 0 else .03), t * .05) for t in (0, 1) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))], [(0, 3, 2, 1), (4, 5, 6, 7)] + [(i, (i + 1) % 4, 4 + (i + 1) % 4, 4 + i) for i in range(4)])
        m = o.modifiers.new("b", "BEVEL"); m.width = .006; m.segments = 2; bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier="b"); at(o, (x, y, z), rz); return o
    for i in range(3): g.append(one(0, (i - 1) * .1, 0, 0))
    for i in range(2): g.append(one((i - .5) * .1, 0, .051, 90))
    g.append(one(.01, .01, .102, 25))
    out("GoldBars", {"Gold_Bars": g}, dist=.06)
def Till():
    """An old till with a drawer that slides out."""
    reset(); body = [b((0, .02, .1), (.36, .34, .2), bevel=.02), mesh("k", [(x, y, z) for x in (-.17, .17) for y, z in ((-.14, .2), (.16, .2), (.16, .38), (.06, .38), (-.13, .235))], [(0, 1, 2, 3, 4), (9, 8, 7, 6, 5)] + [(i, 5 + i, 5 + (i + 1) % 5, (i + 1) % 5) for i in range(5)])]
    keys = [cyl((-.12 + i * .06, -.09 + j * .055, .255 + j * .042), (-.12 + i * .06, -.10 + j * .055, .272 + j * .042), .019, seg=10) for i in range(5) for j in range(3)]
    show = [b((0, .06, .44), (.24, .05, .1), bevel=.01)]; num = [b((0, .032, .44), (.2, .006, .06))]
    draw = [b((0, -.1, .055), (.32, .3, .075), bevel=.008), b((0, -.262, .055), (.34, .02, .09), bevel=.006), cyl((-.05, -.285, .055), (.05, -.285, .055), .01, seg=8)]
    cash = [b((-.11 + i * .073, -.13, .1), (.062, .14, .02)) for i in range(4)]
    out("Till", {"Black_Body": body + show, "PaintWhite_Keys": keys, "NeonGreen_Show": num, "Metal_Drawer": draw, "Green_Cash": cash}, dist=.12)
def Trolley():
    """The bank's money trolley, half full."""
    reset(); m = [b((0, 0, z), (.62, .92, .03), bevel=.01) for z in (.24, .80)] + [beam((x * .29, y * .44, .1), (x * .29, y * .44, .98), .016, 8) for x in (-1, 1) for y in (-1, 1)] + [beam((-.29, y * .44, .98), (.29, y * .44, .98), .016, 8) for y in (-1, 1)]
    wh = [cyl((x * .29 - .02, y * .44, .06), (x * .29 + .02, y * .44, .06), .06, seg=14) for x in (-1, 1) for y in (-1, 1)]; rng = random.Random(8); cash = []; band = []
    for z in (.255, .815):
        for i in range(4):
            for j in range(5):
                hgt = rng.choice((1, 2, 3, 3)); cash.append(b((-.21 + i * .14, -.34 + j * .17, z + hgt * .03), (.12, .15, hgt * .06), (0, 0, rng.uniform(-4, 4)))); band.append(b((-.21 + i * .14, -.34 + j * .17, z + hgt * .03 + .002), (.124, .035, hgt * .06 + .003)))
    out("Trolley", {"Metal_Frame": m, "Rubber_Wheels": wh, "Green_Cash": cash, "PaintWhite_Bands": band}, dist=.2)

# ------------------------------------------------------------------------------------------------ round the island
def Lighthouse():
    """17 m to the gallery. Pegs up the outside to climb, a door at the bottom, the lamp turns (its own part)."""
    reset(); parts = {"White_A": [], "Red_B": []}
    R = lambda z: 2.75 - z * .072
    for i in range(6):
        z0, z1 = .6 + i * 2.6, .6 + (i + 1) * 2.6; parts["White_A" if i % 2 == 0 else "Red_B"].append(lathe([(R(z0), z0), (R(z1), z1)], 28))
    rock = [lathe([(5.4, -1.2), (5.0, .0), (4.4, .42), (3.6, .6), (0, .6)], 18)]
    for v in rock[0].data.vertices: k = 1 + noise.noise(v.co * .7) * .22; v.co.x *= k; v.co.y *= k
    iron = [lathe([(1.6, 16.0), (2.7, 16.15), (2.7, 16.4), (0, 16.4)], 28)] + [beam((2.55 * math.cos(q), 2.55 * math.sin(q), 16.4), (2.55 * math.cos(q), 2.55 * math.sin(q), 17.3), .035, 6) for q in [i / 16 * T for i in range(16)]] + [ring((0, 0, zz), 2.55, .035, a=32, b=6) for zz in (16.85, 17.3)]
    iron += [beam((1.25 * math.cos(q), 1.25 * math.sin(q), 16.4), (1.25 * math.cos(q), 1.25 * math.sin(q), 18.4), .05, 6) for q in [i / 8 * T for i in range(8)]]
    cap = [lathe([(1.7, 18.35), (1.6, 18.5), (.9, 19.2), (.2, 19.6), (.12, 19.9), (0, 20.2)], 20)]; lamp = [lathe([(0, 16.6), (.5, 16.6), (.62, 17.2), (.62, 17.7), (.5, 18.2), (0, 18.2)], 12)]
    pegs = []
    for i in range(35): z = .95 + i * .45; q = math.radians(i * 21); r = R(z); pegs.append(cyl(((r - .1) * math.cos(q), (r - .1) * math.sin(q), z), ((r + .5) * math.cos(q), (r + .5) * math.sin(q), z), .1, seg=9))
    dr = [b((0, -2.72, 1.7), (1.1, .2, 2.1), bevel=.03)]; fr = [b((s * .64, -2.74, 1.75), (.16, .3, 2.3)) for s in (-1, 1)] + [b((0, -2.74, 2.95), (1.6, .34, .2))]
    win = []; wf = []
    for i, z in enumerate((5.2, 8.6, 12.2)): q = math.radians(-90 + i * 40); p = Vector((math.cos(q), math.sin(q), 0)) * (R(z) - .02); wf.append(b((*p.xy, z), (.8, .16, 1.15), (0, 0, math.degrees(q) + 90))); win.append(b((*(p * 1.02).xy, z), (.58, .16, .92), (0, 0, math.degrees(q) + 90)))
    parts.update({"Rock_Rock": rock, "Gunmetal_Gallery": iron, "Red_Cap": cap, "BulbHot_Lamp": lamp, "Orange_Pegs": pegs, "Door_Door": dr, "PaintWhite_Frames": fr + wf, "Window_Panes": win})
    out("Lighthouse", parts, dist=1.6)
def Windmill():
    """The farm's windmill. The sails are their own part (Wood_Sails) and turn round Y."""
    reset(); wall_ = [lathe([(2.5, 0), (2.42, .2), (1.7, 7.2), (1.75, 7.35)], 12)]; hat = [dome(1.95, 1.7, 14, 7.35)]; H = (0, -2.35, 8.0)
    wood = [ring((0, 0, 3.4), 2.45, .09, a=24, b=6)] + [b((math.cos(q) * 2.45, math.sin(q) * 2.45, 3.3), (.9, .3, .08), (0, 0, math.degrees(q))) for q in [i / 20 * T for i in range(20)]] + [beam((math.cos(q) * 2.8, math.sin(q) * 2.8, 3.3), (math.cos(q) * 2.8, math.sin(q) * 2.8, 4.0), .03, 5) for q in [i / 20 * T for i in range(20)]] + [ring((0, 0, 4.0), 2.8, .035, a=24, b=5)] + [cyl((0, 0, 8.0), H, .16, seg=10)]
    sails = [ball(H, .28, sub=2)]; cloth = []
    for k in range(4):
        m = Matrix.Translation(H) @ Matrix.Rotation(k * T / 4 + .4, 4, "Y"); part = [bar((0, -.1, 0), (0, -.1, 5.4), .12)] + [bar((0, -.1, .9 + i * .5), (.95, -.02, .9 + i * .5), .045) for i in range(10)] + [bar((.95, -.02, .9), (.95, -.02, 5.4), .045), bar((.5, -.06, .9), (.5, -.06, 5.4), .035)]; c = [b((.5, -.045, 3.4), (.88, .015, 3.9), (0, 0, 5))]
        for o in part + c: o.data.transform(m)
        sails += part; cloth += c
    dr = [b((0, -2.38, 1.1), (1.0, .16, 2.1), (4, 0, 0), .02)]; wf = [b((0, -2.0, 5.6), (.8, .2, .9), (6, 0, 0))]; wn = [b((0, -2.06, 5.6), (.6, .16, .7), (6, 0, 0))]
    out("Windmill", {"HouseA_Wall": wall_, "Slate_Hat": hat, "Wood_Deck": wood, "Bark_Sails": sails, "Sail_Cloth": cloth, "Door_Door": dr, "PaintWhite_Frame": wf, "Window_Pane": wn}, {"Bark_Sails": H, "Sail_Cloth": H}, dist=1.4)
def Barn():
    """12 x 9, a red barn with its doors open and a hay loft."""
    reset(); w, d, h, st = 12.0, 9.0, 3.8, .9; F, B = -d / 2 + .1, d / 2 - .1; W = w / 2 - .1
    walls = [wall('x', F, -w / 2, w / 2, 0, h, [(-1.7, 1.7, 0, 3.1)]), wall('x', B, -w / 2, w / 2, 0, h, [(-.7, .7, 0, 2.2)])] + [wall('y', s * W, -d / 2 + .2, d / 2 - .2, 0, h, [(-2.6, -1.4, 1.3, 2.4), (1.4, 2.6, 1.3, 2.4)]) for s in (-1, 1)] + [wall('y', s * W, -d / 2, d / 2, h, h + .01, gable=st) for s in (-1, 1)]
    battens = [b((x, s * (d / 2 + .02), h / 2), (.07, .04, h)) for s in (-1, 1) for x in [-5.8 + i * .58 for i in range(21)] if not (abs(x) < (1.75 if s < 0 else .75))] + [b((s * (w / 2 + .02), y, h / 2), (.04, .07, h)) for s in (-1, 1) for y in [-4.3 + i * .6 for i in range(15)] if not 1.3 < abs(y) < 2.7]
    white = []
    for s in (-1, 1):   # the open leaves, against the wall, with a cross of white boards
        x = s * 3.45; white += [b((x, -d / 2 - .12, z), (3.3 * .98, .05, .16)) for z in (.12, 3.0)] + [b((x + k * 1.6, -d / 2 - .12, 1.55), (.16, .05, 3.0)) for k in (-1, 1)] + [bar((x - 1.55, -d / 2 - .12, .2), (x + 1.55, -d / 2 - .12, 2.95), .15, .05), bar((x + 1.55, -d / 2 - .12, .2), (x - 1.55, -d / 2 - .12, 2.95), .15, .05)]
    leaves = [b((s * 3.45, -d / 2 - .07, 1.55), (3.3, .06, 3.05)) for s in (-1, 1)]; white += [b((s * 1.76, F, 1.55), (.14, .28, 3.1)) for s in (-1, 1)] + [b((0, F, 3.17), (3.7, .28, .16))]
    roof, trim = pitched(w, d, h, st); loft = [slab(-W + .1, W - .1, .6, B - .1, 2.6, 2.74)] + [b((x, .7, 1.3), (.18, .18, 2.6)) for x in (-3.8, 0, 3.8)] + [b((x, 0, h), (.16, d - .3, .2)) for x in (-3, 0, 3)] + [b((4.6 + k * .3, .5, 1.5), (.07, .07, 3.2), (-8, 0, 0)) for k in (-1, 1)] + [b((4.6, .27 + i * .05, .35 + i * .36), (.6, .05, .06)) for i in range(8)]
    out("Barn", {"RedDoor_Walls": walls + battens + leaves, "PaintWhite_Boards": white + trim, "Slate_Roof": roof, "Wood_Loft": loft}, dist=1.6)
def Silo():
    reset(); body = [lathe([(2.0, 0), (2.0, 8.0)], 24)]; hoops = [ring((0, 0, .5 + i * .95), 2.02, .04, a=28, b=5) for i in range(8)]; cap = [dome(2.08, 1.5, 24, 8.0)]; lad = [beam((s * .25, -2.18, .2), (s * .25, -2.18, 8.6), .03, 5) for s in (-1, 1)] + [beam((-.25, -2.18, .4 + i * .36), (.25, -2.18, .4 + i * .36), .022, 5) for i in range(23)]
    out("Silo", {"Zinc_Body": body, "Metal_Hoops": hoops + lad, "Red_Cap": cap}, dist=1.2)
def HayBale():
    reset(); rng = random.Random(4); o = lathe([(0, -.6), (.66, -.6), (.74, -.54), (.75, 0), (.74, .54), (.66, .6), (0, .6)], 26); o.data.transform(Matrix.Translation((0, 0, .73)) @ Matrix.Rotation(T / 4, 4, "Y"))
    for v in o.data.vertices: v.co += v.normal * rng.uniform(-.02, .025)
    curl = [tube([(s * .612, math.cos(q) * q * .024, .73 + math.sin(q) * q * .024) for q in [i * .55 + 1 for i in range(46)]], [.012] * 46, 3) for s in (-1, 1)]
    st = [cone(p, p + Vector((rng.uniform(-.1, .1), 0, 0)) + (p - Vector((p.x, 0, .73))).normalized() * .07, .008, .001, 3) for p in [Vector((rng.uniform(-.55, .55), .74 * math.cos(q), .73 + .74 * math.sin(q))) for q in [rng.uniform(0, T) for _ in range(40)]]]
    out("HayBale", {"Straw_Bale": [o] + curl + st}, dist=.3)
def BeachHut():
    """A bar on the beach: bamboo posts, a counter all round and a thatched roof."""
    reset(); rng = random.Random(6); posts = [beam((x * 1.7, y * 1.7, -.5), (x * 1.66, y * 1.66, 2.5), .075, 8) for x in (-1, 1) for y in (-1, 1)] + [beam((-1.8, y * 1.68, 2.45), (1.8, y * 1.68, 2.45), .06, 7) for y in (-1, 1)] + [beam((x * 1.68, -1.8, 2.5), (x * 1.68, 1.8, 2.5), .06, 7) for x in (-1, 1)]
    cane = [cyl((-1.55 + i * .115, -1.62, .12), (-1.55 + i * .115, -1.62, 1.02), .055, seg=6) for i in range(28)] + [cyl((s * 1.62, -1.55 + i * .115, .12), (s * 1.62, -1.55 + i * .115, 1.02), .055, seg=6) for s in (-1, 1) for i in range(20)]
    top = [b((0, -1.68, 1.06), (3.6, .55, .07), bevel=.02)] + [b((s * 1.68, -.4, 1.06), (.55, 2.4, .07), bevel=.02) for s in (-1, 1)] + [slab(-1.75, 1.75, -1.75, 1.75, .02, .12)] + [b((0, 1.62, z), (3.0, .3, .04)) for z in (1.0, 1.5)]
    roof = []
    for k, (r0, z0, r1, z1) in enumerate(((2.75, 2.05, 1.75, 2.75), (2.15, 2.5, 1.0, 3.3), (1.4, 3.0, .12, 3.9))):
        roof.append(lathe([(r0, z0), (r1, z1), (r1 * .9, z1), (r0 * .93, z0 + .02)], 20)); roof += [cone(((r0 - .08) * math.cos(q), (r0 - .08) * math.sin(q), z0 + .1), ((r0 + .07) * math.cos(q + .03), (r0 + .07) * math.sin(q + .03), z0 - .16 - rng.random() * .1), .09, .01, 4) for q in [i / 34 * T + rng.random() * .1 for i in range(34)]]
    bottles = [lathe([(0, 0), (.035, 0), (.035, .13), (.012, .19), (.012, .24), (0, .24)], 8) for _ in range(11)]; [at(o, (-1.3 + i * .26, 1.6, 1.02 if i % 2 else 1.52)) for i, o in enumerate(bottles)]
    out("BeachHut", {"Straw_Roof": roof, "Bark_Posts": posts, "Teak_Cane": cane, "Plank_Top": top, "Green_Bottles": bottles[::2], "Amber_Bottles": bottles[1::2]}, dist=.9)
def Parasol():
    """A parasol and a lounger with a towel."""
    reset(); a, c = stripes([(1.55, 1.98), (1.45, 2.06), (.9, 2.32), (.05, 2.52)], 12, .02); pole = [cyl((0, 0, -.4), (.0, 0, 2.62), .028, seg=8)] + [beam((0, 0, 2.05), (1.4 * math.cos(q), 1.4 * math.sin(q), 2.06), .009, 4) for q in [i / 12 * T for i in range(12)]]
    wood = [bar((.75 + s * .3, -.95, .3), (.75 + s * .3, .45, .3), .05) for s in (-1, 1)] + [b((.75, -.88 + i * .11, .33), (.64, .08, .025)) for i in range(13)] + [b((.75 + s * .3, y, .15), (.05, .05, .3)) for s in (-1, 1) for y in (-.8, .35)]; back = [b((.75, .50 + i * .085, .37 + i * .062), (.64, .08, .025), (36, 0, 0)) for i in range(8)]
    tow = [b((.75, -.15, .352), (.5, 1.3, .015)), b((.75, .78, .60), (.5, .6, .015), (36, 0, 0))]
    out("Parasol", {"White_A": a, "Red_B": c, "Metal_Pole": pole, "Teak_Bed": wood + back, "Blue_Towel": tow}, dist=.7)
def FishingBoat():
    """A little trawler, 7 m, floating at z = 0."""
    reset(); n = 15; secs = 11; v = []; f = []
    for i in range(n + 1):
        t = i / n; y = 3.4 - t * 7.0; w = 1.25 * (1 - max(0, (t - .45) / .55) ** 2.4) * (.88 + .12 * min(1, t * 4)); top = .75 + .7 * max(0, t - .4) ** 2 * 2.2
        for j in range(secs):
            s = j / (secs - 1) * 2 - 1; q = abs(s); v.append((math.copysign(w * min(1, (q * 1.45) ** .8 if q < .69 else 1.0 + (q - .69) * .1), s) if q > 0 else 0, y - (q * .25 * (t ** 6)), -.75 + (top + .75) * max(0, (q - .25) / .75) ** 1.15 * 1.0))
    for i in range(n):
        for j in range(secs - 1): f.append((i * secs + j, i * secs + j + 1, (i + 1) * secs + j + 1, (i + 1) * secs + j))
    f.append(tuple(range(secs))); hull = mesh("hull", v, f); m = hull.modifiers.new("t", "SOLIDIFY"); m.thickness = .06; bpy.context.view_layer.objects.active = hull; bpy.ops.object.modifier_apply(modifier="t")
    rim = [tube([v[i * secs + (0 if s < 0 else secs - 1)] for i in range(n + 1)], [.055] * (n + 1), 6) for s in (-1, 1)]; deck = [mesh("deck", [(x * (1.16 * (1 - max(0, (t - .45) / .55) ** 2.4)), 3.3 - t * 7.0, .3) for t in [i / 10 for i in range(11)] for x in (-1, 1)], [(i * 2, i * 2 + 1, i * 2 + 3, i * 2 + 2) for i in range(10)])]
    cab = [b((s * .72, .4, 1.05), (.07, 1.6, 1.5)) for s in (-1, 1)] + [b((0, -.38, .75), (1.5, .07, .9)), b((0, 1.17, 1.05), (1.5, .07, 1.5))] + [b((s * .7, -.38, 1.5), (.1, .07, .7)) for s in (-1, 1)] + [b((0, .4, 1.86), (1.8, 2.0, .09), bevel=.02)]; glass = [b((0, -.4, 1.5), (1.3, .02, .58))]
    mast = [beam((0, 1.6, .3), (0, 1.6, 4.3), .05, 8), beam((0, 1.6, 3.4), (0, 3.4, 2.4), .035, 6), beam((0, 1.6, 4.2), (0, -3.4, 1.4), .008, 4), beam((0, 1.6, 4.2), (0, 3.4, 2.4), .008, 4)]; bits = [lathe([(.18, .3), (.24, .36), (.24, .55), (.18, .6), (0, .6)], 12)]; at(bits, (0, -1.7, 0))
    tyres = [ring((s * 1.27, y, .35), .2, .075, (0, 90, 0), 14, 6) for s in (-1, 1) for y in (1.6, .2)]; net = [ball((.5, 2.6, .42), (.42, .4, .2), sub=2)]
    out("FishingBoat", {"PaintBlue_Hull": [hull], "PaintWhite_Cabin": cab + rim, "Plank_Deck": deck, "Window_Glass": glass, "Metal_Mast": mast + bits, "Rubber_Tyres": tyres, "Net_Net": net}, dist=.8)

# ------------------------------------------------------------------------------------------------ the carnival
def BigTop():
    """A circus tent, 16 m across: striped, two ways in, a ring inside."""
    reset(); n = 24; R = 8; A, C = stripes([(8.5, 3.0), (7.6, 3.6), (4.6, 5.4), (2.0, 7.4), (.45, 9.0)], n, .015); a, c = [], []
    for k in range(n):
        if k % 12 == 5: continue
        q0, q1 = k / n * T, (k + 1) / n * T; v = [(R * math.cos(q) * (1 + .012 * math.sin(j * 2.5)), R * math.sin(q) * (1 + .012 * math.sin(j * 2.5)), z) for z in (-.1, 3.2) for j, q in enumerate([q0 + (q1 - q0) * i / 3 for i in range(4)])]
        o = mesh("w", v, [(i, i + 1, i + 5, i + 4) for i in range(3)]); m = o.modifiers.new("t", "SOLIDIFY"); m.thickness = .05; bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier="t"); (a if k % 2 == 0 else c).append(o)
    val = [cone(((R + .47) * math.cos(q), (R + .47) * math.sin(q), 3.05), ((R + .5) * math.cos(q), (R + .5) * math.sin(q), 2.5), .52, .02, 3) for q in [(i + .5) / (n * 2) * T for i in range(n * 2)]]
    poles = [beam((2.6 * math.cos(q), 2.6 * math.sin(q), 0), (1.3 * math.cos(q), 1.3 * math.sin(q), 7.7), .11, 8) for q in [i / 4 * T + .4 for i in range(4)]] + [beam((0, 0, 8.6), (0, 0, 11), .06, 7)]; ropes = [beam((8.45 * math.cos(q), 8.45 * math.sin(q), 3.05), (10.4 * math.cos(q), 10.4 * math.sin(q), 0), .02, 4) for q in [(i + .5) / 12 * T + T / 48 for i in range(12)]]
    flag = [mesh("fl", [(0, 0, 11), (1.4, .15, 10.6), (0, 0, 10.2)], [(0, 1, 2), (2, 1, 0)])]; ringo = [ring((0, 0, .18), 3.4, .24, a=36, b=6)]; bulbs = [ball(((R + .55) * math.cos(q), (R + .55) * math.sin(q), 3.15), .09, sub=1) for q in [i / 36 * T for i in range(36)]]
    out("BigTop", {"Red_A": A + a + flag, "White_B": C + c, "Yellow_Fringe": val, "White_Poles": poles, "Rope_Ropes": ropes, "Blue_Ring": ringo, "BulbHot_Bulbs": bulbs}, dist=2.2)
def FerrisWheel():
    """The stand (origin on the ground) and the wheel, whose own origin is its axle 13.4 m up. Gondolas are FerrisGondola, 12 of them, 11 m out."""
    reset(); R, Y = 11, 13.4; legs = [bar((s * 5.5, z * 1.9, 0), (0, z * 1.5, Y), .42) for z in (-1, 1) for s in (-1, 1)]; cross = []
    for z in (-1, 1):
        for i in range(6): y0, y1 = 1 + i * 1.9, 2.9 + i * 1.9; w0, w1 = 5.5 * (1 - y0 / Y), 5.5 * (1 - y1 / Y); q = lambda y: z * (1.9 - .4 * y / Y); cross += [beam((-w0, q(y0), y0), (w1, q(y1), y1), .06, 5), beam((w0, q(y0), y0), (-w1, q(y1), y1), .06, 5), beam((-w0, q(y0), y0), (w0, q(y0), y0), .06, 5)]
    deck = [slab(-3, 3, -4.4, -2.3, .3, .45)] + [b((x, y, .16), (.16, .16, .32)) for x in (-2.8, 0, 2.8) for y in (-4.2, -2.5)] + rail((-3, -2.35, 0), (3, -2.35, 0), .45) + [b((0, -4.6 - i * .28, .3 - i * .13), (2.2, .3, .08)) for i in range(3)]
    axle = [cyl((0, -2.2, Y), (0, 2.2, Y), .42, seg=18), cyl((0, -2.35, Y), (0, -2.2, Y), .7, seg=18), cyl((0, 2.2, Y), (0, 2.35, Y), .7, seg=18)]
    white = []; pink = []; blue = []; bulbs = []
    for z in (-1, 1):
        white += [beam((0, z * 1.0, Y), (R * math.sin(q), z * 1.0, Y + R * math.cos(q)), .07, 5) for q in [i / 12 * T for i in range(12)]] + [ring((0, z * 1.0, Y), R * .55, .05, (90, 0, 0), 36, 5)]
        for i in range(36):
            q0, q1 = i / 36 * T, (i + 1) / 36 * T; (pink if i % 6 < 3 else blue).append(beam((R * math.sin(q0), z * 1.0, Y + R * math.cos(q0)), (R * math.sin(q1), z * 1.0, Y + R * math.cos(q1)), .11, 6)); bulbs.append(ball((R * math.sin(q0) * .985, z * 1.13, Y + R * math.cos(q0) * 1.0 - 0), .1, sub=1))
    white += [beam((R * math.sin(q), -1, Y + R * math.cos(q)), (R * math.sin(q), 1, Y + R * math.cos(q)), .06, 6) for q in [i / 12 * T for i in range(12)]]
    star = [cone((0, -1.1, Y), (2.2 * math.sin(q), -1.1, Y + 2.2 * math.cos(q)), .5, .02, 4) for q in [i / 5 * T for i in range(5)]]
    p = {k: (0, 0, Y) for k in ("White_Wheel", "NeonPink_Wheel", "NeonBlue_Wheel", "BulbHot_Wheel", "Gold_Wheel")}
    out("FerrisWheel", {"PaintWhite_Legs": legs, "Blue_Cross": cross, "Plank_Deck": deck, "Gunmetal_Axle": axle, "White_Wheel": white, "NeonPink_Wheel": pink, "NeonBlue_Wheel": blue, "BulbHot_Wheel": bulbs, "Gold_Wheel": star}, p, dist=1.5, ao=.3)
def FerrisGondola():
    """Hangs from its origin."""
    reset(); tub = [lathe([(0, -1.95), (.55, -1.93), (.80, -1.75), (.88, -1.35), (.90, -1.08), (.93, -1.05), (.82, -1.06), (.78, -1.4), (.7, -1.7), (0, -1.75)], 20)]; seat = [lathe([(.42, -1.5), (.76, -1.5), (.76, -1.42), (.42, -1.42)], 20)]
    lid = [lathe([(1.02, -.12), (1.0, -.05), (.6, .12), (.1, .2), (0, .2)], 20)]; post = [beam((.84 * math.cos(q), .84 * math.sin(q), -1.08), (.9 * math.cos(q), .9 * math.sin(q), -.08), .028, 6) for q in [i / 6 * T for i in range(6)]] + [cyl((0, -1.0, .16), (0, 1.0, .16), .05, seg=8), beam((0, 0, -1.75), (0, 0, -1.0), .05, 8), lathe([(0, -1.02), (.24, -1.02), (.24, -.98), (0, -.98)], 14)]
    out("FerrisGondola", {"Yellow_Tub": tub + lid, "White_Posts": post, "Couch_Seat": seat}, dist=.5)
def Carousel():
    """The floor and roof turn (all of it but the foot); the horses are the ones from the props, put on in the game at 3.4 m."""
    reset(); A, C = stripes([(4.9, 3.6), (4.7, 3.85), (2.4, 4.7), (.3, 5.4)], 16, .01); floor = [lathe([(4.6, .2), (4.6, .42), (0, .42)], 32)]; foot = [lathe([(4.2, 0), (4.2, .2), (0, .2)], 28)]
    drum = [lathe([(1.25, .42), (1.35, .55), (1.2, .7), (1.2, 3.3), (1.45, 3.5), (1.45, 3.8), (0, 3.8)], 16)]; mirror = [b((1.17 * math.cos(q), 1.17 * math.sin(q), 2.0), (.08, .32, 1.9), (0, 0, math.degrees(q))) for q in [(i + .5) / 16 * T for i in range(16) if i % 2 == 0]]
    gold = [cyl((3.4 * math.cos(q), 3.4 * math.sin(q), .42), (3.4 * math.cos(q), 3.4 * math.sin(q), 3.8), .035, seg=8) for q in [i / 8 * T for i in range(8)]] + [ring((0, 0, 3.72), 4.82, .1, a=32, b=6)] + [ball((0, 0, 5.55), .26, sub=2)]; board = [b((4.86 * math.cos(q), 4.86 * math.sin(q), 3.45), (.06, .92, .5), (0, 0, math.degrees(q)), .02) for q in [(i + .5) / 32 * T for i in range(32)]]; bulbs = [ball((4.95 * math.cos(q), 4.95 * math.sin(q), 3.7), .07, sub=1) for q in [i / 32 * T for i in range(32)]]
    out("Carousel", {"Red_RoofA": A, "White_RoofB": C, "Plank_Floor": floor, "Gunmetal_Foot": foot, "Pink_Drum": drum, "Chrome_Mirrors": mirror, "Gold_Poles": gold, "Yellow_Boards": board, "BulbHot_Bulbs": bulbs}, dist=1.4)
def Booth():
    """A stall at the fair: striped roof, a counter, shelves with prizes at the back. 3.4 x 2.6."""
    reset(); w, d = 3.4, 2.6; back = [b((0, d / 2, 1.25), (w, .06, 2.5))] + [b((s * w / 2, .25, 1.25), (.06, d - .5, 2.5)) for s in (-1, 1)]; post = [b((s * w / 2, -d / 2, 1.3), (.1, .1, 2.6), bevel=.01) for s in (-1, 1)]
    front = [b((0, -d / 2, .5), (w, .06, 1.0))]; top = [b((0, -d / 2 - .05, 1.03), (w + .16, .5, .06), bevel=.02)] + [b((0, d / 2 - .25, z), (w - .1, .4, .04)) for z in (.9, 1.5)]
    red, white = [], []; n = 12
    for i in range(n):
        x0, x1 = -w / 2 - .25 + (w + .5) * i / n, -w / 2 - .25 + (w + .5) * (i + 1) / n; v = [(x, y, z) for x in (x0, x1) for y, z in ((d / 2 + .15, 2.55), (.1, 3.1), (-d / 2 - .45, 2.55), (-d / 2 - .5, 2.25))]
        o = mesh("s", v, [(0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6)]); m = o.modifiers.new("t", "SOLIDIFY"); m.thickness = .04; bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier="t"); (red if i % 2 == 0 else white).append(o)
        white.append(b(((x0 + x1) / 2, -d / 2 - .035, .5), (.12, .02, .96))) if i % 2 == 0 and abs((x0 + x1) / 2) < w / 2 else None
    ends = [mesh("e", [(s * (w / 2), y, z) for y, z in ((d / 2, 2.5), (.1, 3.05), (-d / 2, 2.5))], [(0, 1, 2), (2, 1, 0)]) for s in (-1, 1)]; rng = random.Random(2); toys = {"Yellow_Toys": [], "Pink_Toys": [], "Blue_Toys": []}
    for i in range(12):
        x = -1.45 + i % 6 * .58; z = .92 if i < 6 else 1.52; k = list(toys)[i % 3]; toys[k] += [ball((x, d / 2 - .25, z + .13), (.12, .1, .13), sub=2), ball((x, d / 2 - .29, z + .31), .095, sub=2)] + [ball((x + s * .075, d / 2 - .27, z + .39), .036, sub=1) for s in (-1, 1)]
    bulbs = [ball((-w / 2 - .2 + i * .38, -d / 2 - .53, 2.24), .05, sub=1) for i in range(11)]
    out("Booth", {"Blue_Walls": back + front, "PaintWhite_Posts": post + white + ends, "Red_Roof": red, "Wood_Top": top, "BulbHot_Bulbs": bulbs, **toys}, dist=.8)

# ------------------------------------------------------------------------------------------------ gangs
def GangShed():
    """A tin warehouse, 14 x 11: a big door rolled half up, a small one at the side, a gallery along the back with stairs."""
    reset(); w, d, h = 14.0, 11.0, 5.0; F, B = -d / 2, d / 2; tin = []
    def sheet(a, c, z0, z1, along, k):
        n = max(2, int(abs(c - a) / .17)); v = []; f = []
        for z in (z0, z1):
            for i in range(n + 1): u = a + (c - a) * i / n; o = k + (.035 if i % 2 else -.035); v.append((u, o, z) if along == 'x' else (o, u, z))
        f = [(i, i + 1, n + 2 + i, n + 1 + i) for i in range(n)]; o = mesh("t", v, f); m = o.modifiers.new("t", "SOLIDIFY"); m.thickness = .03; bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier="t"); return o
    tin += [sheet(-w / 2, -2.2, 0, h, 'x', F), sheet(2.2, w / 2, 0, h, 'x', F), sheet(-2.2, 2.2, 3.4, h, 'x', F), sheet(-w / 2, w / 2, 0, h, 'x', B), sheet(F, B, 0, h, 'y', -w / 2), sheet(F, .4, 0, h, 'y', w / 2), sheet(1.8, B, 0, h, 'y', w / 2), sheet(.4, 1.8, 2.3, h, 'y', w / 2)]
    gable = [mesh("g", [(-w / 2, y, h), (w / 2, y, h), (0, y, h + 1.9)], [(0, 1, 2), (2, 1, 0)]) for y in (F, B)]
    roof = []
    for s in (-1, 1):
        n = 60; v = []
        for j in (0, 1):
            for i in range(n + 1): v.append((s * (w / 2 + .4) * (1 - j), F - .4 + (d + .8) * i / n, h - .1 + 2.05 * j + (.03 if i % 2 else -.03)))
        o = mesh("r", v, [(i, i + 1, n + 2 + i, n + 1 + i) for i in range(n)]); m = o.modifiers.new("t", "SOLIDIFY"); m.thickness = .03; bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier="t"); roof.append(o)
    steel = [bar((s * (w / 2 - .15), y, 0), (s * (w / 2 - .15), y, h), .2) for s in (-1, 1) for y in (F + .15, 0, B - .15)] + [bar((s * (w / 2 - .15), y, h - .1), (0, y, h + 1.75), .18) for s in (-1, 1) for y in (F + .15, 0, B - .15)] + [bar((-w / 2 + .1, y, h - .1), (w / 2 - .1, y, h - .1), .14) for y in (F + .15, 0, B - .15)] + [bar((s * 2.2, F, 0), (s * 2.2, F, 3.4), .16, .3) for s in (-1, 1)]
    rolled = [cyl((-2.2, F + .3, 3.35), (2.2, F + .3, 3.35), .3, seg=14)] + [b((0, F + .02, 3.2 - i * .12), (4.3, .05, .1), bevel=.01) for i in range(5)]; floor = [slab(-w / 2, w / 2, F, B, -.25, .04)]
    gal = [slab(-w / 2 + .1, w / 2 - .1, 2.9, B - .1, 2.5, 2.62)] + [bar((x, 3.0, 0), (x, 3.0, 2.5), .14) for x in (-4.5, 0, 4.4)] + [b((-w / 2 + .75, -.95 + i * .3, .1 + i * .19), (1.3, .34, .06)) for i in range(13)] + [bar((-w / 2 + .75 + s * .66, -1.1, 0), (-w / 2 + .75 + s * .66, 2.9, 2.5), .06, .2) for s in (-1, 1)]; rl = [r for r in rail((-w / 2 + 1.6, 2.95, 0), (w / 2 - .15, 2.95, 0), 2.62, .8, .5)]
    out("GangShed", {"RustMetal_Tin": tin + gable, "Zinc_Roof": roof, "Gunmetal_Steel": steel + rl, "Metal_Shutter": rolled, "Concrete_Floor": floor, "Plank_Gallery": gal}, dist=1.8)
def GunRack():
    """A table with a green cloth and a rack behind it: gold guns lie here in the game."""
    reset(); t = [b((0, 0, .78), (1.7, .7, .05), bevel=.01)] + [b((x * .78, y * .28, .38), (.07, .07, .76)) for x in (-1, 1) for y in (-1, 1)] + [b((0, .3, 1.55), (1.7, .05, 1.0), bevel=.01)] + [b((s * .8, .3, 1.0), (.08, .08, 2.0)) for s in (-1, 1)]; cl = [b((0, -.01, .809), (1.5, .6, .012), bevel=.004)]; peg = [cyl((-.6 + i * .4, .28, z), (-.6 + i * .4, .16, z + .02), .014, seg=6) for i in range(4) for z in (1.35, 1.75)]
    ammo = [b((.55 - i * .06, -.12 + i * .1, .86), (.18, .11, .1), (0, 0, 8 + i * 17), .008) for i in range(3)]
    out("GunRack", {"Wood_Table": t, "Felt_Cloth": cl, "Brass_Pegs": peg, "Olive_Ammo": ammo}, dist=.4)

# ------------------------------------------------------------------------------------------------ Fort Coconut
def WatchTower():
    """9 m, a ladder up the front, a searchlight (its own part)."""
    reset(); H = 6.5; legs = [bar((x * 1.8, y * 1.8, 0), (x * 1.35, y * 1.35, H), .2) for x in (-1, 1) for y in (-1, 1)]; cr = []
    for i in range(3):
        z0, z1 = .3 + i * 2.0, 2.3 + i * 2.0; r0, r1 = 1.8 - .45 * z0 / H, 1.8 - .45 * z1 / H
        for k in range(4):
            if k == 0 and i == 0: continue
            q = Matrix.Rotation(k * T / 4, 3, "Z"); cr += [bar(q @ V((-r0, -r0, z0)), q @ V((r1, -r1, z1)), .09), bar(q @ V((r0, -r0, z0)), q @ V((-r1, -r1, z1)), .09)]
    deck = [slab(-1.9, 1.9, -1.9, 1.9, H, H + .12, [(-.5, .5, -1.75, -.85)])]; side = [b((0, 1.85, H + .6), (3.8, .08, .95))] + [b((s * 1.85, 0, H + .6), (.08, 3.8, .95)) for s in (-1, 1)] + [b((s * 1.25, -1.85, H + .6), (1.3, .08, .95)) for s in (-1, 1)]
    post = [b((x * 1.8, y * 1.8, H + 1.25), (.12, .12, 2.4)) for x in (-1, 1) for y in (-1, 1)]; roof = [lathe([(3.0, H + 2.35), (3.0, H + 2.42), (.1, H + 3.4), (0, H + 3.4)], 4)]; at(roof, (0, 0, 0), 45)
    lad = [bar((s * .3, -2.02, 0), (s * .3, -1.3, H + .1), .07) for s in (-1, 1)] + [bar((-.3, -2.02 + .72 * (z / H), z), (.3, -2.02 + .72 * (z / H), z), .05) for z in [.35 + i * .36 for i in range(17)]]
    P = (1.2, -1.85, H + 1.35); lamp = [cyl((P[0], P[1] + .2, P[2]), (P[0], P[1] - .25, P[2]), .2, .28, seg=16)]; glass = [cyl((P[0], P[1] - .24, P[2]), (P[0], P[1] - .262, P[2]), .25, seg=16)]
    out("WatchTower", {"Bark_Legs": legs + cr + post, "Plank_Deck": deck + side + lad, "RustMetal_Roof": roof, "Olive_Lamp": lamp, "BulbHot_Lamp": glass}, {"Olive_Lamp": P, "BulbHot_Lamp": P}, dist=1.2)
def Barracks():
    """A round tin hut, 7 x 12, open at the front, with windows."""
    reset(); R, L = 3.4, 12.0; n = 18; v = []; tin = []; m = 60
    for j in range(m + 1):
        for i in range(n + 1): q = i / n * math.pi; r = R + (.04 if j % 2 else 0); v.append((r * math.cos(q), -L / 2 + L * j / m, r * math.sin(q) * .98))
    o = mesh("t", v, [(j * (n + 1) + i, j * (n + 1) + i + 1, (j + 1) * (n + 1) + i + 1, (j + 1) * (n + 1) + i) for j in range(m) for i in range(n)]); k = o.modifiers.new("t", "SOLIDIFY"); k.thickness = .06; bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier="t"); tin.append(o)
    def end(y, hole):
        f = []; vs = []; xs = sorted(set([-R + 2 * R * i / 16 for i in range(17)] + ([-hole, hole] if hole else [])))
        for a, c in zip(xs, xs[1:]):
            za, zc = math.sqrt(max(0, R * R - a * a)) * .98, math.sqrt(max(0, R * R - c * c)) * .98; lo = 2.35 if hole and abs((a + c) / 2) < hole else 0; k = len(vs); vs += [(a, y, min(lo, za)), (c, y, min(lo, zc)), (c, y, zc), (a, y, za)]; f.append((k, k + 1, k + 2, k + 3))
        o = mesh("e", vs, f); m = o.modifiers.new("t", "SOLIDIFY"); m.thickness = .1; bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier="t"); return o
    ends = [end(-L / 2 + .25, .9), end(L / 2 - .25, 0)]; fr = [b((s * .95, -L / 2 + .25, 1.18), (.12, .2, 2.36)) for s in (-1, 1)] + [b((0, -L / 2 + .25, 2.4), (2.1, .2, .12))]; wf = [b((s * 2.05, -L / 2 + .2, 1.5), (.9, .1, .8)) for s in (-1, 1)]; wn = [b((s * 2.05, -L / 2 + .17, 1.5), (.7, .1, .6)) for s in (-1, 1)]
    out("Barracks", {"Olive_Tin": tin, "Plank_Ends": ends, "PaintWhite_Frames": fr + wf, "Window_Panes": wn, "Concrete_Floor": [slab(-R, R, -L / 2, L / 2, -.25, .05)]}, dist=1.4)
def RadarDish():
    """The dish turns round Z (Metal_Dish and what hangs on it)."""
    reset(); foot = [b((0, 0, .5), (3.2, 3.2, 1.0), bevel=.05)] + [bar((x * 1.2, y * 1.2, 1), (x * .4, y * .4, 4.4), .16) for x in (-1, 1) for y in (-1, 1)] + [bar((-1.1 + i * .25, -1.2 + i * .25, 1.4 + i), (1.1 - i * .25, -1.2 + i * .25, 1.4 + i), .08) for i in range(3)] + [cyl((0, 0, 4.3), (0, 0, 4.7), .55, seg=16)]
    d = lathe([(0, 0), (.8, .1), (1.6, .42), (2.3, .9), (2.34, .92), (2.28, .98), (1.55, .52), (.75, .18), (0, .08)], 28); ribs = [tube([(r * math.cos(q), r * math.sin(q), z - .04) for r, z in ((.3, .01), (.8, .1), (1.6, .42), (2.3, .9))], [.04] * 4, 5) for q in [i / 10 * T for i in range(10)]]; horn = [beam((1.5 * math.cos(q), 1.5 * math.sin(q), .4), (0, 0, 2.0), .03, 5) for q in [i / 3 * T for i in range(3)]] + [cyl((0, 0, 1.8), (0, 0, 2.1), .14, .2, seg=10)]
    M = Matrix.Translation((0, -.5, 6.2)) @ Matrix.Rotation(math.radians(62), 4, "X")
    for o in [d] + ribs + horn: o.data.transform(M)
    arm = [bar((s * .5, 0, 4.7), (s * .4, -.1, 6.3), .16) for s in (-1, 1)] + [b((0, 0, 4.8), (1.4, .8, .24), bevel=.03)]
    out("RadarDish", {"Concrete_Foot": foot[:1], "Olive_Foot": foot[1:], "PaintWhite_Dish": [d], "Metal_Dish": ribs + horn + arm}, {"PaintWhite_Dish": (0, 0, 4.7), "Metal_Dish": (0, 0, 4.7)}, dist=1.4)
def WireFence():
    """4 m of fence with barbed wire on top. The mesh is one see-through sheet."""
    reset(); post = [cyl((x, 0, -.4), (x, 0, 2.5), .04, seg=6, bevel=0) for x in (-2, 0)] + [cyl((x, 0, 2.48), (x, -.35, 2.95), .03, seg=5, bevel=0) for x in (-2, 0)] + [cyl((-2, 0, z), (2, 0, z), .022, seg=4, bevel=0) for z in (.08, 2.45)]; 
    wire = [cyl((-2 + i, -.35 * k, 2.5 + .45 * k - .02 * (i % 2)), (-1 + i, -.35 * k, 2.5 + .45 * k - .02 * (1 - i % 2)), .008, seg=3, bevel=0) for k in (.15, .55, .98) for i in range(4)] + [cone((-1.9 + i * .22, -.35 * k - .05, 2.5 + .45 * k + .03), (-1.9 + i * .22 + .03, -.35 * k + .05, 2.5 + .45 * k - .03), .008, .001, 3) for k in (.15, .55, .98) for i in range(0, 18, 2)]
    lines = []
    for k in range(27):   # chain link: every line goes up at 45 degrees and stops at the edge
        a = -2 - 2.37 + k * .24
        for s in (-1, 1):
            x0, z0, x1, z1 = a, .08, a + 2.37, 2.45
            if x0 < -2: z0 += -2 - x0; x0 = -2
            if x1 > 2: z1 -= x1 - 2; x1 = 2
            if x1 - x0 > .05: lines.append(mesh('l', [(s * x0, s * .006, z0 - .009), (s * x1, s * .006, z1 - .009), (s * x1, s * .006, z1 + .009), (s * x0, s * .006, z0 + .009)] + [(s * x0, s * .009, z0 - .009), (s * x1, s * .009, z1 - .009), (s * x1, s * .009, z1 + .009), (s * x0, s * .009, z0 + .009)], [(0, 1, 2, 3), (7, 6, 5, 4)]))
    out("WireFence", {"Metal_Posts": post + wire, "Zinc_Net": lines}, dist=.3, ao=.2)
def FortGate():
    """A guard's box and a boom; the boom is its own part and goes up round Y."""
    reset(); box_ = [b((-3.6, 0, 1.25), (.08, 1.6, 2.5)), b((-2.0, .3, 1.25), (.08, 1.0, 2.5)), b((-2.8, .78, 1.25), (1.6, .06, 2.5)), b((-2.8, -.78, .5), (1.6, .06, 1.0)), b((-2.8, 0, .05), (1.7, 1.7, .12))]; roof = [lathe([(1.45, 2.5), (1.45, 2.58), (.1, 3.1), (0, 3.1)], 4)]; at(roof, (-2.8, 0, 0), 45)
    P = (-1.6, 0, 1.05); foot = [b((-1.6, 0, .55), (.34, .4, 1.1), bevel=.03), cyl((3.4, 0, 0), (3.4, 0, 1.0), .05, seg=8), b((3.4, 0, 1.02), (.2, .12, .06))]; w = [cyl((-2.0 + i * .9, 0, 1.05), (-2.0 + i * .9 + .45, 0, 1.05), .055, seg=10) for i in range(6)]; r = [cyl((-1.55 + i * .9, 0, 1.05), (-1.55 + i * .9 + .45, 0, 1.05), .055, seg=10) for i in range(6)]
    out("FortGate", {"Olive_Box": box_ + roof, "Gunmetal_Foot": foot, "White_Boom": w, "Red_Boom": r}, {"White_Boom": P, "Red_Boom": P}, dist=.7)
def MissileTruck():
    """Six wheels, two missiles on its back. It only stands there and looks angry."""
    reset(); wh = [cyl((s * 1.05, y, .55), (s * 1.38, y, .55), .55, seg=18) for s in (-1, 1) for y in (-2.4, 1.0, 2.4)]; hub = [cyl((s * 1.36, y, .55), (s * 1.41, y, .55), .24, seg=10) for s in (-1, 1) for y in (-2.4, 1.0, 2.4)]
    cab = [mesh("c", [(x * 1.2, y, z) for x in (-1, 1) for y, z in ((-3.5, .7), (-3.55, 1.4), (-3.2, 1.65), (-2.85, 2.55), (-1.5, 2.6), (-1.5, .7))], [(0, 1, 2, 3, 4, 5), (11, 10, 9, 8, 7, 6)] + [(i, 6 + i, 6 + (i + 1) % 6, (i + 1) % 6) for i in range(6)])] + [b((0, .8, .95), (2.0, 5.4, .3)), b((0, .9, 1.2), (2.4, 4.4, .16), bevel=.02), b((0, -3.62, .75), (2.5, .16, .34), bevel=.03)]
    glass = [b((0, -3.06, 2.1), (2.0, .05, .72), (21, 0, 0))] + [b((s * 1.205, -2.2, 2.05), (.03, .95, .6)) for s in (-1, 1)]; lamps = [cyl((s * .9, -3.6, 1.15), (s * .9, -3.66, 1.15), .15, seg=12) for s in (-1, 1)]
    rails = [bar((s * .6, 2.9, 1.5), (s * .6, -.9, 2.6), .14, .3) for s in (-1, 1)] + [bar((s * .6, -.6, 1.25), (s * .6, -.5, 2.45), .1) for s in (-1, 1)]; d = (V((0, -.9, 2.6)) - V((0, 2.9, 1.5))).normalized(); mis = []; tips = []
    for s in (-1, 1):
        o = V((s * .6, 2.9, 1.92)); mis += [cyl(o, o + d * 4.0, .24, seg=16)] + [b(o + d * .3 + V((math.cos(q) * .36, 0, math.sin(q) * .36)), (.3, .5, .04), (0, -math.degrees(q), 0)) for q in [i / 4 * T + .78 for i in range(4)]]; tips += [cyl(o + d * 4.0, o + d * 4.7, .24, .03, seg=16)]
    out("MissileTruck", {"Olive_Body": cab + rails, "Rubber_Wheels": wh, "Gunmetal_Hubs": hub, "Window_Glass": glass, "HeadLight_Lamps": lamps, "PaintWhite_Missiles": mis, "Red_Tips": tips}, dist=1)
def disc_(y, z, r, hole):
    """A round wall across the plane, with a way through (half as wide as hole)."""
    vs = []; f = []; xs = sorted({r * math.sin(i / 16 * math.pi - math.pi / 2) for i in range(17)} | ({-hole, hole} if hole else set()))
    for a, c in zip(xs, xs[1:]):
        za, zc = math.sqrt(max(0, r * r - a * a)), math.sqrt(max(0, r * r - c * c)); lo = .68 if hole and abs((a + c) / 2) < hole else None; k = len(vs)
        vs += [(a, y, max(.82, z - za) if lo is None else z + lo), (c, y, max(.82, z - zc) if lo is None else z + lo), (c, y, z + zc), (a, y, z + za)]; f.append((k, k + 1, k + 2, k + 3))
    o = mesh("d", vs, f); m = o.modifiers.new("t", "SOLIDIFY"); m.thickness = .05; bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier="t"); return o
def Airliner():
    """The island's plane: 15 m, seats for eight inside, a door on the left, propellers that turn (Black_PropL, Black_PropR)."""
    reset(); n = 24; rows = [(-7.6, .05, 1.35), (-7.45, .35, 1.36), (-7.0, .72, 1.42), (-6.3, 1.05, 1.52), (-5.4, 1.27, 1.6), (-4.4, 1.32, 1.62), (3.2, 1.32, 1.62), (5.0, 1.05, 1.82), (6.6, .55, 2.15), (7.5, .16, 2.4)]; v = []; f = []; ys = []
    fine = []
    for (y0, r0, z0), (y1, r1, z1) in zip(rows, rows[1:]):
        k = 8 if y1 - y0 > 5 else 1
        for i in range(k): t = i / k; fine.append((y0 + (y1 - y0) * t, r0 + (r1 - r0) * t, z0 + (z1 - z0) * t))
    fine.append(rows[-1])
    for y, r, z in fine:
        for j in range(n): q = j / n * T; v.append((r * math.sin(q), y, z + r * math.cos(q)))
    panes = []
    for i in range(len(fine) - 1):
        y = (fine[i][0] + fine[i + 1][0]) / 2
        for j in range(n):
            q = (j + .5) / n * T
            # the door: on the left (+X is the plane's left when it looks to -Y)
            if -4.4 < y < -3.5 and 1.05 < q < 2.35: continue
            # the pilot's windows: a windscreen in the nose, and one on each side
            up = min(q, T - q); face = (i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j)
            if -7.5 < y < -6.3 and up < 1.05 or -6.3 < y < -5.4 and .55 < up < 1.35: panes.append(face); continue
            f.append((i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j))
    skin = mesh("skin", v, f); m = skin.modifiers.new("t", "SOLIDIFY"); m.thickness = .07; m.offset = -1; bpy.context.view_layer.objects.active = skin; bpy.ops.object.modifier_apply(modifier="t")
    glass = [mesh("g", v, panes)]; bars = []
    for q in (0, .52, -.52, 1.05, -1.05): bars.append(tube([(r * math.sin(q) * .985, y, z + r * math.cos(q) * .985) for y, r, z in rows[1:4]], [.035] * 3, 6))
    for k in (1, 2, 3): y, r, z = rows[k]; bars.append(tube([(r * math.sin(q) * .985, y, z + r * math.cos(q) * .985) for q in [i * .15 - 1.05 for i in range(15)]], [.03] * 15, 6))
    floor = [slab(-.62, .62, -6.85, -5.5, .8, .88), slab(-1.12, 1.12, -5.6, 3.6, .8, .88), disc_(3.6, 1.72, 1.2, 0), disc_(-5.5, 1.58, 1.2, .36)]
    wins = [b((s * 1.30, -2.9 + i * .82, 1.95), (.09, .34, .44), (0, s * 14, 0), .03) for s in (-1, 1) for i in range(8)]
    wing = []; eng = []; props = {}
    for s in (-1, 1):
        w = mesh("w", [(s * x, y, z) for x, y0, y1, z0, t in ((.9, -1.9, 1.0, 2.86, .22), (7.6, -1.1, .3, 3.1, .09)) for y, z in ((y0, z0 + t * .3), (y0 + .35, z0 + t), (y1, z0 + t * .4), (y0 + .35, z0))], [(0, 1, 2, 3), (7, 6, 5, 4)] + [(i, 4 + i, 4 + (i + 1) % 4, (i + 1) % 4) for i in range(4)]); wing.append(w); wing.append(bar((s * 1.2, -.6, 1.2), (s * 3.4, -.6, 2.95), .08, .22))
        wing.append(mesh('w0', [(s * x, y, z) for x in (0, .95) for y, z in ((-1.9, 2.93), (-1.55, 3.08), (1.0, 2.95), (-1.55, 2.86))], [(0, 1, 2, 3), (7, 6, 5, 4)] + [(i, 4 + i, 4 + (i + 1) % 4, (i + 1) % 4) for i in range(4)])) if s > -2 else None
        c = (s * 2.9, -1.6, 2.86); e = lathe([(0, -.95), (.18, -.9), (.36, -.6), (.42, 0), (.36, .8), (.12, 1.5), (0, 1.5)], 16); e.data.transform(Matrix.Translation(c) @ Matrix.Rotation(-T / 4, 4, "X")); eng.append(e)
        p = [cyl((c[0], c[1] - 1.1, c[2]), (c[0], c[1] - .85, c[2]), .06, .16, seg=10)] + [b((c[0] + math.sin(q) * .55, c[1] - .97, c[2] + math.cos(q) * .55), (.16, .03, 1.1), (0, math.degrees(q), 14)) for q in [i / 3 * T for i in range(3)]]; props["Black_Prop" + ("L" if s > 0 else "R")] = (p, (c[0], c[1] - .97, c[2]))
    tail = [mesh("fin", [(x, y, z) for x in (-.06, .06) for y, z in ((4.9, 2.7), (7.2, 2.5), (7.9, 5.1), (6.9, 5.1))], [(0, 1, 2, 3), (7, 6, 5, 4)] + [(i, 4 + i, 4 + (i + 1) % 4, (i + 1) % 4) for i in range(4)])] + [mesh("st", [(s * x, y, z) for z in (2.55, 2.66) for x, y in ((.1, 5.9), (2.7, 6.7), (2.7, 7.4), (.1, 7.4))], [(3, 2, 1, 0), (4, 5, 6, 7)] + [(i, (i + 1) % 4, 4 + (i + 1) % 4, 4 + i) for i in range(4)]) for s in (-1, 1)]
    stripe = [tube([(s * 1.325, y, 1.45) for y in (-4.6, -1, 3.2)], [.05] * 3, 5) for s in (-1, 1)]; gear = [cyl((x - .1, y, .32), (x + .1, y, .32), .32, seg=14) for x, y in ((0, -5.4), (1.3, .6), (-1.3, .6))]; legs = [bar((x * .8, y, .8), (x, y, .32), .1) for x, y in ((0, -5.4), (1.3, .6), (-1.3, .6))]
    seats = []; heads = []
    for i in range(4):
        for s in (-1, 1): y = -1.9 + i * 1.35; seats += [b((s * .72, y, 1.17), (.62, .56, .16), bevel=.05), b((s * .72, y + .3, 1.6), (.6, .14, .85), (-9, 0, 0), .05)]; heads += [b((s * .72, y + .30, 1.98), (.42, .16, .16), (-9, 0, 0), .04), b((s * .72, y + .02, 1.0), (.3, .3, .22))]
    # six steps under the door
    st = [b((1.65 + i * .27, -3.95, .78 - i * .19), (.3, .85, .05)) for i in range(4)] + [bar((1.4, -3.95 + s * .42, .85), (2.6, -3.95 + s * .42, .05), .04, .16) for s in (-1, 1)]
    # where the pilot sits: a chair, a panel full of clocks, and a stick to pull (hands: Rides.cs, Jetliner)
    chair = [b((0, -5.78, 1.32), (.54, .5, .14), bevel=.05), b((0, -5.53, 1.72), (.52, .12, .72), (-8, 0, 0), .05)]
    dash = [b((0, -6.92, 1.55), (1.02, .34, .42), (-14, 0, 0), .05), b((0, -6.78, 1.79), (1.1, .42, .05), (-6, 0, 0), .02), b((0, -5.78, 1.06), (.3, .3, .4), bevel=.02)]
    dials = [cyl((x, -6.735 + (z - 1.55) * .25, z), (x, -6.715 + (z - 1.55) * .25, z + .005), .062, seg=16) for x in (-.36, -.21, .21, .36) for z in (1.47, 1.63)] + [b((0, -6.725, 1.56), (.2, .02, .2), (-14, 0, 0))]
    needles = [b((x, -6.708 + (z - 1.55) * .25, z + .02), (.008, .004, .06), (0, 40 * (x + z), 0)) for x in (-.36, -.21, .21, .36) for z in (1.47, 1.63)]
    stick = [cyl((0, -6.42, .9), (0, -6.38, 1.62), .028, .022, seg=10), tube([(-.17, -6.34, 1.86), (-.17, -6.34, 1.72), (-.10, -6.36, 1.66), (.10, -6.36, 1.66), (.17, -6.34, 1.72), (.17, -6.34, 1.86)], [.024] * 6, 8), b((0, -6.36, 1.665), (.12, .05, .08), bevel=.015)]
    parts = {"Glass_Cockpit": glass, "Gunmetal_Bars": bars, "Leather_Chair": chair, "Black_Dash": dash, "White_Dials": dials, "Red_Needles": needles, "PaintWhite_Skin": [skin] + eng, "Yellow_Wings": wing + tail, "Blue_Stripe": stripe, "Window_Panes": wins, "Carpet_Floor": floor, "Couch_Seats": seats, "PaintWhite_Heads": heads, "Rubber_Wheels": gear, "Metal_Legs": legs + st}; piv = {'Black_Stick': (0, -6.42, 1.2)}; parts['Black_Stick'] = stick
    for k, (p, c) in props.items(): parts[k] = p; piv[k] = c
    out("Airliner", parts, piv, dist=1.3)
def AirTerminal():
    """12 x 8: a glass front, a wave for a roof, a desk to check in. Open at the front and at the back."""
    reset(); w, d = 12.0, 8.0; F, B = -d / 2, d / 2; n = 24; v = []; H = lambda x: 4.0 + .55 * math.sin((x + 6) / 12 * T)
    for z in (0, .22):
        for i in range(n + 1): x = -w / 2 - .6 + (w + 1.2) * i / n; v += [(x, F - 1.2, H(x) + z), (x, B + .8, H(x) + z)]
    k = (n + 1) * 2; f = [(i * 2, i * 2 + 1, i * 2 + 3, i * 2 + 2) for i in range(n)] + [(k + i * 2, k + i * 2 + 2, k + i * 2 + 3, k + i * 2 + 1) for i in range(n)] + [(i * 2, i * 2 + 2, k + i * 2 + 2, k + i * 2) for i in range(n)] + [(i * 2 + 1, k + i * 2 + 1, k + i * 2 + 3, i * 2 + 3) for i in range(n)] + [(0, k, k + 1, 1), (n * 2, n * 2 + 1, k + n * 2 + 1, k + n * 2)]; roof = [mesh("roof", v, f)]
    walls = [wall('y', s * (w / 2 - .1), F, B, 0, 3.4 if s < 0 else 3.4) for s in (-1, 1)]; frame = []; glass = []
    for y in (F, B):
        xs = [-6, -4.5, -3, -1.3, 1.3, 3, 4.5, 6]; frame += [bar((x, y, 0), (x, y, H(x)), .1, .14) for x in xs] + [bar((a, y, 2.6), (c, y, 2.6), .08, .12) for a, c in zip(xs, xs[1:])]; glass += [b(((a + c) / 2, y, 1.75 if abs(a + c) > .1 else 3.15), (c - a, .03, 3.4 if abs(a + c) > .1 else 1.1)) for a, c in zip(xs, xs[1:])]
    desk = [b((-3.8, .9, .55), (2.6, .7, 1.1), bevel=.04)]; top = [b((-3.8, .9, 1.13), (2.8, .85, .06), bevel=.02)]; board = [b((3.3, 2.6, 2.6), (3.4, .12, 1.3), bevel=.02)] + [bar((3.3 + s * 1.2, 2.6, 3.2), (3.3 + s * 1.2, 2.6, 4.2), .05) for s in (-1, 1)]
    out("AirTerminal", {"PaintWhite_Roof": roof, "LabWall_Walls": walls, "Gunmetal_Frame": frame, "Glass_Panes": glass, "Yellow_Desk": desk, "Black_Top": top + board, "Marble_Floor": [slab(-w / 2, w / 2, F, B, -.3, .06)]}, dist=1.6)
def ControlTower():
    """14 m. The lift is broken: rungs up the back."""
    reset(); con = [lathe([(2.2, 0), (1.7, .6), (1.5, 9.2), (2.6, 10.4), (2.6, 10.6), (0, 10.6)], 20)]; gl = [lathe([(2.45, 11.1), (3.0, 12.7)], 10)]; fr = [lathe([(2.6, 10.6), (2.5, 11.1), (2.2, 11.1)], 10)] + [bar((2.45 * math.cos(q), 2.45 * math.sin(q), 11.1), (3.0 * math.cos(q), 3.0 * math.sin(q), 12.7), .1) for q in [i / 10 * T for i in range(10)]]; roof = [lathe([(3.2, 12.7), (3.3, 12.85), (3.1, 13.05), (.5, 13.3), (0, 13.3)], 20)]; an = [beam((0, 0, 13.3), (0, 0, 15.6), .05, 6), beam((.6, .4, 13.2), (.6, .4, 14.4), .03, 5)]; red = [ball((0, 0, 15.65), .13, sub=1)]
    rung = [tube([(-.3, 2.0 - z * .055 + .1, z), (-.3, 2.35 - z * .055, z), (.3, 2.35 - z * .055, z), (.3, 2.0 - z * .055 + .1, z)], [.03] * 4, 5) for z in [.5 + i * .4 for i in range(22)]]
    out("ControlTower", {"Concrete_Stem": con, "Window_Glass": gl, "PaintWhite_Frame": fr + roof, "Metal_Rungs": rung + an, "NeonRed_Light": red}, dist=1.6)

ALL = [IsleBank, VaultDoor, Duffel, BlueBananas, MoneyBag, GoldBars, Till, Trolley, Lighthouse, Windmill, Barn, Silo, HayBale, BeachHut, Parasol, FishingBoat, BigTop, FerrisWheel, FerrisGondola, Carousel, Booth, GangShed, GunRack, WatchTower, Barracks, RadarDish, WireFence, FortGate, MissileTruck, Airliner, AirTerminal, ControlTower]
if __name__ == "__main__":
    want = [a for a in sys.argv[1:] if not a.startswith("-")]
    for f in ALL:
        if not want or f.__name__ in want: f()

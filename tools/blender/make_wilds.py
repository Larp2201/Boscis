"""What falls out of the plane in Battle Royale, and what the wild and the Aether are made of.
Run: python3 tools/blender/make_wilds.py [Name ...]   Front = -Y (Unity's +Z)."""
import os, sys, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
from make_props import cyl, lathe, crisp, speck
from make_town import mesh
from make_island import b, at, beam, bar, out, dome
T = math.tau

def Medkit():
    """A red bag with a white cross, 0.42 wide."""
    reset(); bag = [box((0, 0, .15), (.42, .20, .28), bevel=.06, seg=4)]; zip_ = [ring((0, 0, .15), .155, .006, (90, 0, 0), 4, 5)] if 0 else [b((0, y * .101, .235), (.34, .006, .008)) for y in (1, -1)]
    pocket = [box((0, -.108, .11), (.28, .035, .15), bevel=.02, seg=3)]; cross = [box((0, -.129, .125), (.105, .008, .034), bevel=.004), box((0, -.1295, .125), (.034, .009, .105), bevel=.004)]
    hand = [tube([(-.09, 0, .27), (-.075, 0, .34), (0, 0, .36), (.075, 0, .34), (.09, 0, .27)], [.013] * 5, 8)]; strap = [bar((s * .15, -.103, .02), (s * .15, -.103, .27), .03, .006) for s in (1, -1)] + [bar((s * .15, .103, .02), (s * .15, .103, .27), .03, .006) for s in (1, -1)]; buck = [box((s * .15, -.110, .20), (.042, .012, .03), bevel=.004) for s in (1, -1)]
    out("Medkit", {"Red_Bag": bag + pocket, "White_Cross": cross, "Black_Straps": hand + strap + zip_, "Metal_Buckles": buck}, ao=.4, dist=.08)

def PlateVest():
    """An armour vest standing up by itself, 0.5 high."""
    reset(); n = 28; parts = []
    for z0, z1, r0, r1 in ((.03, .30, .185, .205), (.30, .40, .205, .185)):
        v = []; f = []
        for z, r in ((z0, r0), (z1, r1)):
            for i in range(n): a = i / n * T; v.append((math.cos(a) * r * 1.05, math.sin(a) * r * .72, z))
        f = [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)]; o = mesh("v", v, f); m = o.modifiers.new("s", "SOLIDIFY"); m.thickness = .022; bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier="s"); parts.append(o)
    sh = [tube([(s * .115, -.10, .39), (s * .125, -.06, .49), (s * .125, .04, .505), (s * .115, .115, .39)], [.034] * 4, 10) for s in (1, -1)]
    plate = [box((0, -.158, .25), (.24, .045, .25), (0, 0, 0), .025, 3), box((0, .158, .25), (.24, .045, .27), (0, 0, 0), .025, 3)]; web = [b((0, -.186, z), (.23, .008, .018)) for z in (.17, .205, .24, .275, .31)]
    mag = [box((x, -.197, .11), (.066, .045, .11), bevel=.012) for x in (-.075, 0, .075)]; patch = [box((0, -.188, .345), (.10, .008, .036), bevel=.003)]
    out("PlateVest", {"Olive_Cloth": parts + sh, "Green_Plates": plate + mag, "Black_Webbing": web, "Yellow_Patch": patch}, ao=.5, dist=.1)

def SupplyCrate():
    """What hangs on the parachute: 1.2 m, metal corners, a lid that opens (Metal_Lid, hinge at the back)."""
    reset(); W, H = 1.2, .72; side = [b((0, s * (W * .36), H / 2 + .06), (W, .05, H), bevel=.008) for s in (1, -1)] + [b((s * (W / 2 - .025), 0, H / 2 + .06), (.05, W * .72, H), bevel=.008) for s in (1, -1)] + [b((0, 0, .09), (W, W * .72, .06))]
    rib = [box((x, s * (W * .36 + .03), H / 2 + .06), (.07, .035, H), bevel=.01) for s in (1, -1) for x in ((-.36, .36) if s < 0 else (-.36, 0, .36))] + [box((s * (W / 2 + .01), y, H / 2 + .06), (.035, .07, H), bevel=.01) for s in (1, -1) for y in (-.22, .22)]
    cor = [box((sx * W / 2, sy * W * .36, z), (.13, .13, .13), bevel=.02) for sx in (1, -1) for sy in (1, -1) for z in (.10, H + .03)]; skid = [box((0, y, .03), (W + .06, .10, .06), bevel=.012) for y in (-.28, .28)]
    lid = [box((0, 0, H + .115), (W + .05, W * .72 + .07, .10), bevel=.03, seg=3)] + [box((x, 0, H + .17), (.08, W * .72 + .02, .03), bevel=.008) for x in (-.36, .36)]; latch = [box((x, -.47, H + .04), (.09, .03, .15), bevel=.01) for x in (-.24, .24)]
    ring_ = [ring((sx * .5, sy * .34, H + .19), .045, .011, (90, 0, 0), 16, 6) for sx in (1, -1) for sy in (1, -1)]; star = []
    v = [(0, -.4665, .43)] + [(math.sin(i / 10 * T) * (.17 if i % 2 == 0 else .072), -.4665, .43 + math.cos(i / 10 * T) * (.17 if i % 2 == 0 else .072)) for i in range(10)]; star = [mesh("s", v, [(0, 1 + (i + 1) % 10, 1 + i) for i in range(10)])]
    gun = [b((0, 0, H - .06), (W - .12, W * .72 - .12, .02))]
    out("SupplyCrate", {"Olive_Sides": side, "Green_Ribs": rib, "Iron_Corners": cor + skid, "Yellow_Star": star, "HayFur_Straw": gun, "Metal_Lid": lid + ring_ + latch}, {"Metal_Lid": (0, W * .36, H + .07)}, ao=.5, dist=.25)

def WorkBench():
    """A bench out of a split log, with a vice, a saw and an axe on it: 1.5 wide, .9 high."""
    reset(); r = random.Random(4); top = []
    for y in (-.21, .21):
        o = cyl((-.75, y, .80), (.75, y, .80), .20, .19, seg=18); o.data.transform(Matrix.Diagonal((1, 1, 1, 1)))
        for v in o.data.vertices: v.co.z = min(v.co.z, .86) if v.co.z > .80 else v.co.z
        top.append(o)
    leg = [cyl((x * .58, y * .20, .75), (x * .68, y * .34, 0), .065, .08, seg=10) for x in (1, -1) for y in (1, -1)]; brace = [cyl((-.62, y, .28), (.62, y, .28), .035, seg=8) for y in (.27, -.27)]
    vice = [box((-.55, -.30, .93), (.18, .10, .14), bevel=.02), box((-.55, -.43, .93), (.18, .06, .14), bevel=.02), cyl((-.55, -.25, .90), (-.55, -.56, .90), .018, seg=10), cyl((-.65, -.55, .90), (-.45, -.55, .90), .011, seg=8)]
    blade = [mesh("bl", [(.05, .06, .872), (.60, -.10, .872), (.62, -.04, .872), (.10, .19, .872), (.05, .06, .876), (.60, -.10, .876), (.62, -.04, .876), (.10, .19, .876)], [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)])]; grip = [tube([(.06, .09, .885), (-.04, .10, .89), (-.09, .19, .89), (-.02, .25, .89), (.09, .18, .885)], [.02] * 5, 8)]
    axe = [cyl((-.10, -.27, .885), (.44, -.33, .89), .016, .019, seg=8)]; head = [box((.44, -.33, .89), (.05, .19, .035), (0, 0, -6), .008)]; ends = [cyl((s * .751, y, .775), (s * .754, y, .775), .165, seg=18) for s in (1, -1) for y in (-.21, .21)]
    shav = [ring((r.uniform(-.6, .6), r.uniform(-.5, .5), .012), .03, .005, (r.uniform(0, 90), 0, 0), 9, 4) for _ in range(16)]
    out("WorkBench", {"Bark_Log": top + leg + brace, "Plank_Ends": ends + shav, "Gunmetal_Vice": vice, "Metal_Blade": blade + head, "Wood_Grips": grip + axe}, ao=.5, dist=.3)

def CampFire():
    """Stones in a ring, logs leaning together, and a pot on a tripod."""
    reset(); r = random.Random(6); st = []
    for i in range(12):
        a = i / 12 * T; k = r.uniform(.09, .13); st.append(ball((math.cos(a) * .47, math.sin(a) * .47, k * .55), (k * 1.2, k, k * .8), (r.uniform(0, 40), 0, r.uniform(0, 180)), 2))
    lg = [cyl((math.cos(a) * .32, math.sin(a) * .32, .05), (math.cos(a + .3) * .04, math.sin(a + .3) * .04, .36), .045, .035, seg=8) for a in [i / 6 * T for i in range(6)]]; em = [ball((r.uniform(-.2, .2), r.uniform(-.2, .2), .03), (.05, .04, .03), sub=2) for _ in range(12)]
    leg = [cyl((math.cos(a) * .62, math.sin(a) * .62, 0), (-math.cos(a) * .04, -math.sin(a) * .04, 1.22), .022, .018, seg=8) for a in [i / 3 * T + .3 for i in range(3)]]; ch = [cyl((0, 0, 1.12), (0, 0, .82), .007, seg=6)]
    pot = [lathe([(0, .50), (.13, .51), (.165, .58), (.165, .72), (.175, .735), (.16, .735), (.15, .72), (.15, .60), (0, .58)], 22), tube([(-.165, 0, .71), (-.11, 0, .81), (0, 0, .84), (.11, 0, .81), (.165, 0, .71)], [.008] * 5, 6)]
    out("CampFire", {"Rock_Stones": st, "Bark_Logs": lg, "Flame_Embers": em, "Wood_Tripod": leg, "Iron_Pot": pot + ch}, ao=.5, dist=.3)

def _rock(r, n=2, k=.22, seed=0):
    o = ball((0, 0, 0), r, sub=n + 1)
    for v in o.data.vertices: q = v.co.normalized(); v.co *= 1 + k * noise.noise(q * 1.7 + V((seed, 0, 0))) + k * .5 * noise.noise(q * 4.1 + V((0, seed, 0)))
    return o

def AetherGate():
    """A ring of standing stones grown together, 3.4 m high, open in the middle (radius 1.25 round z 1.75), with veins of light in it."""
    reset(); r = random.Random(9); st = []; vein = []; n = 15
    for i in range(n):
        a = i / n * T - math.pi / 2; k = r.uniform(.92, 1.12); o = box((0, 0, 0), (.60 * k, .66 * k, .50), bevel=.07, seg=2)
        bpy.context.view_layer.objects.active = o; m = o.modifiers.new("u", "SUBSURF"); m.subdivision_type = "SIMPLE"; m.levels = 1; bpy.ops.object.modifier_apply(modifier="u")
        for v in o.data.vertices: v.co += V((noise.noise(v.co * 5 + V((i, 0, 0))), noise.noise(v.co * 5 + V((0, i, 0))), noise.noise(v.co * 5 + V((0, 0, i))))) * .055
        o.data.transform(Matrix.Translation(V((math.cos(a) * 1.52, 0, 1.75 + math.sin(a) * 1.52))) @ Matrix.Rotation(-a - math.pi / 2, 4, "Y") @ Matrix.Rotation(math.radians(r.uniform(-7, 7)), 4, "Z")); st.append(o)
        q = a + T / n / 2; vein.append(tube([(math.cos(q + d * .03) * (1.27 + .55 * t), s * .29, 1.75 + math.sin(q + d * .03) * (1.27 + .55 * t)) for t, d in ((0, 1), (.35, -1), (.7, 1), (1, 0))], [.022, .03, .026, .012], 6) if 0 else None) if 0 else None
        for s in (1, -1): vein.append(tube([(math.cos(a + d * .05) * (1.30 + .46 * t), s * .335 * k, 1.75 + math.sin(a + d * .05) * (1.30 + .46 * t)) for t, d in ((0, 1), (.35, -1), (.7, 1), (1, 0))], [.014, .022, .018, .008], 5))
    foot = []
    for i in range(9): o = _rock(r.uniform(.24, .46), 2, .3, i); o.data.transform(Matrix.Translation(V((r.choice((1, -1)) * r.uniform(.5, 1.75), r.uniform(-.55, .55), .08)))); foot.append(o)
    step_ = [box((0, 0, .06), (2.2, 1.5, .12), bevel=.05, seg=2)]
    cr = []
    for x, y, h, t in ((-1.5, -.45, .6, 14), (1.35, -.5, .75, -12), (1.62, .42, .5, -20), (-1.3, .5, .55, 16), (-1.72, -.1, .42, 28)):
        c = cone((0, 0, 0), (0, 0, h), .10, .0, 6); c.data.transform(Matrix.Translation(V((x, y, .1))) @ Matrix.Rotation(math.radians(t), 4, "Y")); cr.append(c)
    out("AetherGate", {"WardenStone_Ring": st + foot + step_, "AetherGlow_Veins": vein + cr}, ao=.6, dist=.5)

def _puff(s, seed):
    """A round clump of leaves: a soft ball with hundreds of small leaves standing out of it."""
    r = random.Random(seed * 7 + 1); core = ball((0, 0, 0), s * .84, sub=2); v = []; f = []
    for i in range(int(150 * s * s) + 40):
        z = r.uniform(-.75, 1); a = r.uniform(0, T); d = V((math.cos(a) * math.sqrt(1 - z * z), math.sin(a) * math.sqrt(1 - z * z), z)); u = d.orthogonal().normalized(); w = d.cross(u); q = r.uniform(0, T); u, w = u * math.cos(q) + w * math.sin(q), w * math.cos(q) - u * math.sin(q)
        L = r.uniform(.17, .27); c = d * s * r.uniform(.78, .90); k = len(v); v += [c - w * L * .32, c + u * L * .6 + d * L * .30, c + w * L * .32, c - u * L * .5 + d * L * .12]; f += [(k, k + 1, k + 2, k + 3), (k + 3, k + 2, k + 1, k)]
    return join([core, mesh("lf", v, f)], "puff")

def AetherTree():
    """6 m: a twisting pale trunk and round clouds of glowing leaves."""
    reset(); r = random.Random(12); pts = [V((.0, 0, -.1)), V((.18, .05, .9)), V((-.10, .16, 2.0)), V((.12, -.06, 3.1)), V((0, .02, 4.2))]; wood = [tube(pts, [.36, .24, .19, .15, .08], 14)]; tops = [(V((0, 0, 4.6)), 1.15)]
    for i in range(7):
        a = i / 7 * T + r.uniform(-.3, .3); z = r.uniform(2.1, 3.7); q = V((0, 0, z)); e = q + V((math.cos(a) * r.uniform(1.2, 1.9), math.sin(a) * r.uniform(1.2, 1.9), r.uniform(.5, 1.1))); wood.append(tube([q, (q + e) / 2 + V((0, 0, .28)), e], [.10, .07, .03], 8)); tops.append((e + V((0, 0, .15)), r.uniform(.62, .95)))
    root = [tube([(0, 0, .35), (math.cos(a) * .42, math.sin(a) * .42, .12), (math.cos(a + .2) * .95, math.sin(a + .2) * .95, -.05)], [.16, .10, .03], 8) for a in [i / 6 * T for i in range(6)]]
    leaf = []
    for k, (p, s) in enumerate(tops): leaf += [_puff(s, k), ]; leaf[-1].data.transform(Matrix.Translation(p) @ Matrix.Diagonal((1, 1, .66, 1)))
    drip = []
    for p, s in tops:
        for i in range(5): a = r.uniform(0, T); q = p + V((math.cos(a) * s * .7, math.sin(a) * s * .7, -s * .42)); L = r.uniform(.3, .8); drip += [cyl(q, q - V((0, 0, L)), .008, seg=4), ball(q - V((0, 0, L)), .045, sub=2)]
    out("AetherTree", {"AetherBark_Trunk": wood + root, "AetherLeaf_Tops": leaf, "AetherGlow_Drops": drip}, ao=.5, dist=1.0)

def SkyRock():
    """A piece of land that floats: 6 m across, flat grass on top (z 0), hanging rock below."""
    reset(); n = 30; rows = [(0, 1.0), (-.22, 1.05), (-.55, .99), (-.95, .84), (-1.35, .74), (-1.8, .56), (-2.3, .45), (-2.9, .27), (-3.5, .12)]; v = []; f = []
    for j, (z, k) in enumerate(rows):
        for i in range(n): a = i / n * T; q = 3.0 * k * (1 + .20 * noise.noise(V((math.cos(a) * 1.4, math.sin(a) * 1.4, z * .4)))) + (0 if j < 1 else .85 * noise.noise(V((math.cos(a) * 2.6, math.sin(a) * 2.6, z * .9))) + .35 * noise.noise(V((math.cos(a) * 7, math.sin(a) * 7, z * 2)))); v.append((math.cos(a) * q + .25 * z * noise.noise(V((z, 2, 5))), math.sin(a) * q, z + (0 if j == 0 else .9 * noise.noise(V((math.cos(a) * 2, math.sin(a) * 2, z))))))
    for j in range(len(rows) - 1): f += [(j * n + i, (j + 1) * n + i, (j + 1) * n + (i + 1) % n, j * n + (i + 1) % n) for i in range(n)]
    v.append((0, 0, -4.2)); f += [((len(rows) - 1) * n + i, len(v) - 1, (len(rows) - 1) * n + (i + 1) % n) for i in range(n)]
    rock = mesh("r", v, f); tv = [(x * 1.02, y * 1.02, .02) for x, y, z in v[:n]] + [(x * 1.03, y * 1.03, -.16 - .12 * noise.noise(V((x, y, 3)))) for x, y, z in v[:n]] + [(0, 0, .06)]; tf = [(i, (i + 1) % n, 2 * n) for i in range(n)]; tuft = []
    for i in range(90): a = i * 2.4; q = 2.75 * math.sqrt((i + .5) / 90); x, y = math.cos(a) * q, math.sin(a) * q; tuft += [cone((x + d * .05, y + e * .05, .02), (x + d * .11, y + e * .11, .20 + .1 * ((i * 7) % 5) / 5), .022, 0, 3) for d, e in ((1, 0), (-.5, .8), (-.5, -.8))]
    tf = tf + [(n + i, n + (i + 1) % n, (i + 1) % n, i) for i in range(n)]
    cr = []; r = random.Random(3)
    for i in range(7): a = r.uniform(0, T); q = V((math.cos(a) * 1.5, math.sin(a) * 1.5, -1.7)); cr.append(cone(q, q + V((math.cos(a) * .35, math.sin(a) * .35, -.8)), .13, 0, 6))
    out("SkyRock", {"WardenStone_Rock": [rock], "AetherGrass_Top": [mesh("t", tv, tf)] + tuft, "AetherGlow_Crystals": cr}, ao=.5, dist=1.0)

def _ore(name, mat, seed, kind):
    reset(); r = random.Random(seed); o = _rock(.62, 3, .34, seed); o.data.transform(Matrix.Translation(V((0, 0, .34))) @ Matrix.Diagonal((1.15, 1, .85, 1))); g = []
    for i in range(16):
        a = r.uniform(0, T); u = r.uniform(.15, .95); d = V((math.cos(a) * math.sqrt(1 - u * u), math.sin(a) * math.sqrt(1 - u * u), u)); h = .62 * (1 + .34 * noise.noise(d * 1.7 + V((seed, 0, 0))) + .17 * noise.noise(d * 4.1 + V((0, seed, 0)))); p = V((0, 0, .29)) + V((d.x * h * 1.15, d.y * h, d.z * h * .85))
        if kind == "spike": g.append(cone(p - d * .06, p + d * r.uniform(.14, .34), r.uniform(.045, .085), 0, 6))
        else: g.append(ball(p, (r.uniform(.09, .15),) * 3, (r.uniform(0, 90), r.uniform(0, 90), 0), 1))
    out(name, {"WardenStone_Rock": [o], mat + "_Ore": g}, ao=.55, dist=.3)
def OreAether(): _ore("OreAether", "AetherGlow", 5, "spike")
def OreStar(): _ore("OreStar", "StarOre", 8, "nugget")

def OreCoal(): _ore("OreCoal", "Coal", 13, "nugget")
def OreIron(): _ore("OreIron", "Copper", 17, "nugget")
def OreGold(): _ore("OreGold", "Gold", 23, "nugget")

def _log(p, q, r, seg=12): return cyl(p, q, r, seg=seg)
def _caps(logs, r): return [cyl((s * (x + .001), y, z), (s * (x + .008), y, z), r * .86, seg=14) for x, y, z in logs for s in (1, -1)]

def BuildWall():
    """What you build with: 2 m of stacked logs, 2.2 high, two posts."""
    reset(); r = random.Random(3); lg = [_log((-1.0, r.uniform(-.008, .008), .115 + i * .205), (1.0, r.uniform(-.008, .008), .115 + i * .205), .112 + r.uniform(-.006, .006)) for i in range(11)]
    post = [cyl((s * .90, y, 0), (s * .90, y, 2.28), .055, .05, seg=10) for s in (1, -1) for y in (.145, -.145)]; rope = [ring((s * .90, 0, z), .205, .016, (0, 0, 0), 18, 6) for s in (1, -1) for z in (.55, 1.72)]
    out("BuildWall", {"Bark_Logs": lg, "Plank_Ends": _caps([(1.0, 0, .115 + i * .205) for i in range(11)], .112), "Wood_Posts": post, "Rope_Ties": rope}, ao=.55, dist=.3)

def BuildDoor():
    """The same with a way through, 1.16 wide and 1.8 high."""
    reset(); lg = [_log((s * .58, 0, .115 + i * .205), (s * 1.0, 0, .115 + i * .205), .112) for i in range(9) for s in (1, -1)] + [_log((-1.0, 0, .115 + i * .205), (1.0, 0, .115 + i * .205), .112) for i in (9, 10)]
    fr = [box((s * .60, 0, .93), (.07, .30, 1.86), bevel=.012) for s in (1, -1)] + [box((0, 0, 1.87), (1.30, .30, .08), bevel=.012)]; post = [cyl((s * .93, y, 0), (s * .93, y, 2.28), .05, seg=10) for s in (1, -1) for y in (.145, -.145)]
    lan = [tube([(.45, -.15, 1.99), (.45, -.30, 2.02), (.45, -.33, 1.95)], [.011] * 3, 6)]; glow = [ball((.45, -.33, 1.86), (.045, .045, .062), sub=2)]
    out("BuildDoor", {"Bark_Logs": lg, "Plank_Ends": _caps([(1.0, 0, .115 + i * .205) for i in range(11)], .112), "Wood_Frame": fr + post, "Iron_Hook": lan, "LampLight_Lantern": glow}, ao=.55, dist=.3)

def BuildFloor():
    """2 by 2 m of planks on three beams, .16 high."""
    reset(); r = random.Random(5); pl = [box((-.89 + i * .222, 0, .125), (.212, 2.0, .05 + r.uniform(-.004, .004)), (0, 0, r.uniform(-.3, .3)), .009) for i in range(9)]
    be = [_log((-1.0, y, .055), (1.0, y, .055), .055, 10) for y in (-.8, 0, .8)]; nail = [ball((-.89 + i * .222 + s * .06, y, .152), (.009, .009, .004), sub=1) for i in range(9) for s in (1, -1) for y in (-.8, .8)]
    out("BuildFloor", {"Plank_Boards": pl, "Bark_Beams": be, "Iron_Nails": nail}, ao=.4, dist=.2)

def BuildRoof():
    """2 by 2 m of straw on poles, from 0 at the front to 1.15 at the back."""
    reset(); r = random.Random(8); pol = [cyl((x, -1.08, .02), (x, 1.02, 1.17), .045, seg=9) for x in (-.9, -.3, .3, .9)] + [cyl((-1.02, y, .10 + (y + 1) * .575), (1.02, y, .10 + (y + 1) * .575), .032, seg=8) for y in (-.85, -.2, .45, 1.0)]
    st = []
    for k in range(6):
        y0 = -1.12 + k * .36; z0 = .10 + (y0 + 1.08) * .575
        for i in range(17):
            x = -1.02 + i * .1275 + r.uniform(-.02, .02); l = r.uniform(.46, .58); st.append(cone((x, y0 + l, z0 + l * .55 + .045), (x + r.uniform(-.03, .03), y0 - .06, z0 + .02), .040, .062, 6))
    out("BuildRoof", {"Wood_Poles": pol, "Straw_Thatch": st}, ao=.5, dist=.25)

def BuildSteps():
    """Eleven steps up to 2.2 m, 2 wide, 2.2 long."""
    reset(); tr = [box((0, -1.1 + (i + .5) * .2, .17 + i * .2), (1.9, .25, .06), bevel=.012) for i in range(11)]
    side = [bar((s * .88, -1.16, .02), (s * .88, 1.08, 2.13), .07, .16) for s in (1, -1)]; leg = [cyl((s * .88, 1.0, 0), (s * .88, 1.0, 2.05), .055, seg=10) for s in (1, -1)] + [cyl((s * .88, .1, 0), (s * .88, .1, 1.15), .05, seg=10) for s in (1, -1)]
    out("BuildSteps", {"Plank_Treads": tr, "Wood_Sides": side, "Bark_Legs": leg}, ao=.5, dist=.3)

def BuildTorch():
    """A torch on a pole, 1.5 high."""
    reset(); pole = [cyl((0, 0, 0), (.02, 0, 1.25), .034, .028, seg=9)]; wrap = [cyl((.02, 0, 1.16), (.02, 0, 1.36), .058, .066, seg=12)]; tie = [ring((.02, 0, z), .062, .009, (0, 0, 0), 14, 5) for z in (1.19, 1.33)]
    fl = [lathe([(0, 1.33), (.06, 1.37), (.075, 1.44), (.05, 1.55), (.02, 1.64), (0, 1.70)], 12)]; st = [ball((math.cos(a) * .09, math.sin(a) * .09, .03), (.055, .05, .045), sub=1) for a in [i / 6 * T for i in range(6)]]
    out("BuildTorch", {"Wood_Pole": pole, "Rope_Wrap": wrap + tie, "Flame_Fire": fl, "Rock_Foot": st}, ao=.4, dist=.15)

def BerryBush():
    """A round bush full of red berries, 1.1 wide."""
    reset(); r = random.Random(12); lf = []; be = []
    for i in range(9):
        a = i / 8 * T; k = .0 if i == 8 else .30; o = ball((math.cos(a) * k, math.sin(a) * k, .36 + (.18 if i == 8 else r.uniform(-.05, .08))), (.30, .30, .28), sub=3)
        for v in o.data.vertices: q = (v.co - V((math.cos(a) * k, math.sin(a) * k, .4))).normalized(); v.co += q * noise.noise(v.co * 11) * .075
        lf.append(o)
    for i in range(34):
        a = r.uniform(0, T); e = r.uniform(.1, 1.2); be.append(ball((math.cos(a) * math.cos(e) * .57, math.sin(a) * math.cos(e) * .57, .34 + math.sin(e) * .42), .034, sub=1))
    out("BerryBush", {"Leaf_Bush": lf, "Red_Berries": be, "Bark_Stem": [cyl((0, 0, 0), (0, 0, .3), .06, .05, seg=8)]}, ao=.6, dist=.25)

def ALLS(): return [OreCoal, OreIron, OreGold, BuildWall, BuildDoor, BuildFloor, BuildRoof, BuildSteps, BuildTorch, BerryBush, Medkit, PlateVest, SupplyCrate, WorkBench, CampFire, AetherGate, AetherTree, SkyRock, OreAether, OreStar]
if __name__ == "__main__":
    want = sys.argv[1:]
    for f in ALLS():
        if not want or f.__name__ in want: f()

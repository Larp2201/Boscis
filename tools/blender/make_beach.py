"""The seaside and the snow: an ice cream (you hold it, you throw it, it sticks), the van that sells them, beach huts, a pier, a sea wall, a swan you pedal,
and for the snowball fight: snow walls, an igloo, heaps of snowballs, a sledge. Run: python make_beach.py [names]   Front = -Y (Unity's +Z), origin on the floor."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_island import *
from make_glasgow import side, cut, wheels
from make_props import loft

# ------------------------------------------------------------------------------------------------ ice cream
def _wafer(z0, z1, r):
    """The cone, point down, with the little squares pressed into it."""
    n = 28; rows = []
    for i in range(15):
        t = i / 14; q = r * (.10 + .90 * t); z = z0 + (z1 - z0) * t
        rows.append([(q * (1 + .055 * (abs(math.sin(k / n * math.pi * 7 + t * 9)) ** 3 + abs(math.sin(k / n * math.pi * 7 - t * 9)) ** 3)) * math.cos(k / n * T), q * (1 + .055 * (abs(math.sin(k / n * math.pi * 7 + t * 9)) ** 3 + abs(math.sin(k / n * math.pi * 7 - t * 9)) ** 3)) * math.sin(k / n * T), z) for k in range(n)])
    rim = [[(r * k * math.cos(a), r * k * math.sin(a), z1 + h) for a in [i / n * T for i in range(n)]] for k, h in ((1.0, 0), (1.10, .001), (1.12, .007), (1.08, .013), (.92, .013), (.88, .004))]
    return [loft(rows), loft(rim)]
def _scoop(p, r, seed, skirt=1.0, sub=4):
    """A ball out of the scoop: rough where it tore off, with a frilly edge at the bottom."""
    o = ball(p, r, sub=sub); c = V(p)
    for v in o.data.vertices:
        d = v.co - c; u = d.normalized(); k = 1 + .045 * noise.noise(u * 5 + V((seed, 0, 0))) + .03 * noise.noise(u * 13 + V((0, seed, 0)))
        if u.z < -.25: k += skirt * (.16 + .10 * math.sin(math.atan2(u.y, u.x) * 9 + seed) + .05 * math.sin(math.atan2(u.y, u.x) * 17)) * step(-.25, -.5, u.z) * (1 - step(-.62, -.9, u.z))
        v.co = c + d * k
    return o
def _sprinkles(p, r, n, seed, low=.15, facing=None):
    rng = random.Random(seed); bits = [[], [], []]
    for i in range(n):
        for _ in range(60):
            u = V((rng.gauss(0, 1), rng.gauss(0, 1), rng.gauss(0, 1))).normalized()
            if (u.z if facing is None else u.dot(facing)) > low: break
        a = u.orthogonal().normalized(); a = (Matrix.Rotation(rng.random() * T, 3, u) @ a) * r * .13; q = V(p) + u * r * 1.03; bits[i % 3].append(cyl(q - a, q + a, r * .034, seg=5))
    return bits
def IceCream():
    """Your fingers go round the cone: the origin is there. 19 cm."""
    reset(); wafer = _wafer(-.075, .045, .034); lo = _scoop((0, 0, .066), .040, 3, sub=3); hi = _scoop((.002, -.001, .116), .036, 8, sub=3)
    s = _sprinkles((.002, -.001, .116), .036, 18, 4); flake = [cyl((.012, .010, .118), (.042, .030, .196), .0085, seg=9)]
    fl = flake[0]
    for v in fl.data.vertices: v.co += V((noise.noise(v.co * 300), noise.noise(v.co * 300 + V((9, 0, 0))), 0)) * .0016
    drip = [tube([(.036 * math.cos(a), .036 * math.sin(a), .058), (.0385 * math.cos(a), .0385 * math.sin(a), .040), (.036 * math.cos(a), .036 * math.sin(a), .022 - .01 * (i % 2))], [.0055, .005, .0065], 8) for i, a in enumerate((.4, 2.3, 4.4))]
    out("IceCream", {"Wafer_Cone": wafer, "Vanilla_Low": [lo] + drip, "Strawberry_High": hi, "Red_A": s[0], "Yellow_B": s[1], "Blue_C": s[2], "Bark_Flake": flake}, dist=.03, sharp=50)
def IceSplat():
    """What's left when it hits somebody: the scoops squashed flat against them, the cone sticking out, runs down. The surface is at y = 0, it sticks out to -y; down is -z."""
    reset()
    def blob(p, r, seed, drips):
        o = ball(p, r, sub=4); c = V(p)
        for v in o.data.vertices:
            d = v.co - c; q = math.atan2(d.z, d.x); k = 1 + .10 * math.sin(q * 5 + seed) + .07 * math.sin(q * 11 + seed * 2) + .05 * noise.noise(d * 60 + V((seed, 0, 0)))
            v.co = V((c.x + d.x * k, min(.004, c.y + d.y * (1 + .08 * noise.noise(d * 50))), c.z + d.z * k))
        return [o] + [tube([(x, -.010, c.z - .02), (x + .002, -.013, c.z - r[2] - l * .5), (x - .001, -.010, c.z - r[2] - l)], [.011 * w, .008 * w, .0115 * w], 9) for x, l, w in drips]
    van = blob((0, -.004, 0), (.078, .030, .070), 2, [(-.048, .035, .9), (-.012, .062, 1.1), (.036, .028, .8), (.058, .012, .7)]); pink = blob((.012, -.022, .010), (.052, .030, .050), 6, [(.030, .020, .8), (-.004, .030, .9)])
    cone_ = _wafer(-.115, .0, .036); m = Matrix.Translation((.014, -.030, .016)) @ Matrix.Rotation(math.radians(-62), 4, "X") @ Matrix.Rotation(math.radians(14), 4, "Y")
    for o in cone_: o.data.transform(m)
    s = _sprinkles((.012, -.020, .010), .050, 22, 9, .2, V((0, -1, .2)).normalized())
    for l in s:
        for o in l: o.data.transform(Matrix.Diagonal((1.0, .62, 1.0, 1.0)))
    out("IceSplat", {"Vanilla_Low": van, "Strawberry_High": pink, "Wafer_Cone": cone_, "Red_A": s[0], "Yellow_B": s[1], "Blue_C": s[2]}, dist=.04, sharp=55)
def IceTray():
    """Six empty holes in the counter's rack: the cones go in there. 66 x 24 cm; the holes at x -.25 ... .25 (step .10)."""
    reset(); r = [b((0, 0, .11), (.66, .22, .012), bevel=.004), b((0, 0, .008), (.66, .24, .016), bevel=.005)] + [b((s * .32, 0, .06), (.012, .20, .10)) for s in (-1, 1)]; h = [ring((-.25 + i * .10, 0, .116), .034, .006, (0, 0, 0), 20, 6) for i in range(6)]
    out("IceTray", {"Chrome_Rack": r + h}, dist=.05)

def IceCreamVan():
    """5.3 m long, the nose at -Y, a window to serve from on both sides, an awning over it, and a cone as big as you on the roof."""
    reset(); W = 1.02
    body = side([(-2.62, .42), (-2.66, .80), (-2.52, 1.08), (-1.86, 1.28), (-1.44, 2.06), (-1.16, 2.22), (-1.0, 2.62), (-.80, 2.74), (2.40, 2.74), (2.60, 2.60), (2.66, 2.30), (2.66, .42)], W, .93, .42, 2.74, .09, 3)
    cut(body, *[cyl((s * .5, y, .37), (s * 1.4, y, .37), .45, seg=24) for s in (1, -1) for y in (-1.70, 1.55)]); cut(body, b((0, .55, 1.86), (3, 2.10, .98)))
    skirt = side([(-2.68, .40), (-2.70, .86), (-1.20, .98), (2.68, .98), (2.68, .40)], W + .012, W + .004, .40, .98, .03); cut(skirt, *[cyl((s * .5, y, .37), (s * 1.4, y, .37), .46, seg=24) for s in (1, -1) for y in (-1.70, 1.55)])
    wave = [ball((s * (W + .010 - (z - .98) * .02), -1.02 + i * .335, .985), (.022, .17, .10), sub=3) for s in (-1, 1) for i in range(12) for z in (.985,)]
    glass = [side([(-1.87, 1.30), (-1.47, 2.02), (-1.40, 1.98), (-1.76, 1.28)], .87, .82, 1.3, 2.0, 0), side([(-1.62, 1.32), (-1.32, 1.92), (-.80, 1.92), (-.80, 1.32)], W - .005, W - .030, 1.32, 1.92, 0)]
    # inside: a wall behind, the counters, freezer tubs under glass
    ins = [b((0, .55, 1.33), (1.86, 2.12, .05)), b((0, 1.64, 1.9), (1.8, .05, 1.1)), b((0, -.54, 1.9), (1.8, .05, 1.1))]; top = [b((s * 1.06, .55, 1.385), (.40, 2.14, .045), bevel=.016) for s in (-1, 1)]; frame = [b((s * .985, y, 1.86), (.05, .06, 1.0), bevel=.012) for s in (-1, 1) for y in (-.50, 1.60)] + [b((s * .965, .55, 2.36), (.05, 2.14, .06), bevel=.012) for s in (-1, 1)]
    tubs = [[], [], []]
    for i in range(6): tubs[i % 3].append(ball((0, -.30 + i * .34, 1.40), (.21, .135, .09), sub=3))
    # awnings: stripes with a frilled edge
    a1, a2 = [], []
    for s in (-1, 1):
        for i in range(10):
            y0 = -.52 + i * .214; v = []; m = 6
            for y in (y0, y0 + .107, y0 + .214):
                sag = .02 * math.sin((y - y0) / .214 * math.pi)
                v += [(s * (.96 + .66 * t), y, 2.52 - .36 * t - .05 * math.sin(t * math.pi) - sag * t) for t in [k / (m - 1) for k in range(m)]] + [(s * 1.63, y, 2.155 - .11 - .05 * math.sin((y - y0) / .214 * math.pi))]
            m += 1; o = mesh("aw", v, [(c * m + k, c * m + k + 1, (c + 1) * m + k + 1, (c + 1) * m + k) for c in range(2) for k in range(m - 1)]); q = o.modifiers.new("t", "SOLIDIFY"); q.thickness = .018; bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier="t"); (a1 if i % 2 else a2).append(o)
    arms = [cyl((s * 1.0, y, 1.98), (s * 1.60, y, 2.15), .012, seg=6) for s in (-1, 1) for y in (-.50, 1.60)]
    # the big cone, leaning back a bit, and a string of lamps round the roof
    big = _wafer(0, 1.10, .36); two = [_scoop((0, 0, 1.28), .43, 3), _scoop((0, 0, 1.76), .37, 8)]; spr = _sprinkles((0, 0, 1.76), .37, 46, 5); cherry = [ball((0, 0, 2.19), .105, sub=3)]; stem = [tube([(0, 0, 2.27), (.03, .02, 2.38), (.10, .03, 2.45)], [.012, .010, .014], 7)]
    for o in flat([big, two, spr, cherry, stem]): o.data.transform(Matrix.Translation((0, .75, 2.70)) @ Matrix.Rotation(math.radians(-5), 4, "X"))
    foot = [lathe([(.0, 2.70), (.34, 2.70), (.30, 2.80), (.18, 2.86), (.17, 3.06), (.0, 3.06)], 18)]; at(foot, (0, .73, 0))
    lamps = [ball((s * .84, -.70 + i * .30, 2.775), .035, sub=2) for s in (-1, 1) for i in range(11)]; bell = [lathe([(.05, 2.74), (.11, 2.78), (.24, 2.98), (.23, 2.98), (.08, 2.80), (.0, 2.80)], 16)]; at(bell, (0, -.80, 0))
    t, h = wheels((-1.70, 1.55), 1.0, .36, .24)
    trim = [side([(-2.72, .30), (-2.74, .58), (-2.5, .64), (-2.4, .30)], 1.0, 1.0, .3, .62, .035), b((0, 2.68, .46), (1.96, .15, .24), bevel=.04), b((0, 0, .34), (1.66, 4.8, .16))]
    grille = [b((0, -2.655 + (z - .7) * .18, z), (1.05, .03, .022), bevel=.006) for z in (.70, .76, .82, .88)] + [ring((s * .74, -2.60, .90), .125, .018, (78, 0, 0), 22, 6) for s in (-1, 1)] + [tube([(s * (W - .02), -1.62, 1.45), (s * (W + .17), -1.72, 1.50), (s * (W + .20), -1.70, 1.62)], [.012] * 3, 6) for s in (-1, 1)]
    mirror = [ball((s * (W + .21), -1.70, 1.70), (.06, .03, .12), sub=2) for s in (-1, 1)]
    out("IceCreamVan", {"PaintWhite_Body": [body] + frame + ins, "Strawberry_Skirt": [skirt] + wave, "Pane_Glass": glass, "Red_AwningA": a1, "White_AwningB": a2, "Chrome_Trim": grille + top + arms + mirror, "Black_Under": trim, "Rubber_Tyres": t, "Metal_Hubs": h,
        "Wafer_Big": big, "Vanilla_Big": [two[0]] + tubs[0], "Mint_Big": [two[1]] + tubs[1], "Strawberry_Tub": tubs[2] + foot, "Red_Cherry": cherry + spr[0], "Yellow_Spr": spr[1] + bell, "Blue_Spr": spr[2], "Leaf_Stem": stem,
        "Light_Head": [ball((s * .74, -2.585, .90), (.11, .05, .11), (-14, 0, 0), sub=3) for s in (-1, 1)] + lamps, "Red_Tail": both(b((.86, 2.665, 1.0), (.12, .04, .40), bevel=.015))}, dist=.6, sharp=40)

# ------------------------------------------------------------------------------------------------ the beach
def DeckChair():
    reset(); w = .30; legs = [bar((s * w, -.52, .0), (s * w, .50, .98), .045, .03) for s in (-1, 1)] + [bar((s * (w - .05), .48, .0), (s * (w - .05), -.46, .52), .045, .03) for s in (-1, 1)] + [bar((-w, .50, .98), (w, .50, .98), .035), bar((-w, -.46, .50), (w, -.46, .50), .035), bar((-w, -.38, .13), (w, -.38, .13), .03), bar((-w, .38, .06), (w, .38, .06), .03)] + [bar((s * w, .16, .65), (s * (w - .05), .40, .10), .03, .02) for s in (-1, 1)]
    st = ([], []); n = 7
    for i in range(n):
        x0, x1 = -.27 + i * .54 / n, -.27 + (i + 1) * .54 / n; v = []; m = 13
        for x in (x0, x1): v += [(x, -.46 + .96 * (t ** .92), .50 + .48 * t - .36 * math.sin(math.pi * min(1, t * 1.12) ** .72) * (1 - .25 * t)) for t in [k / (m - 1) for k in range(m)]]
        o = mesh("c", v, [(k, k + 1, m + k + 1, m + k) for k in range(m - 1)]); q = o.modifiers.new("t", "SOLIDIFY"); q.thickness = .008; bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier="t"); st[i % 2].append(o)
    out("DeckChair", {"Teak_Frame": legs, "Blue_A": st[0], "White_B": st[1]}, dist=.3, sharp=50)
def SandCastle():
    """1.5 m across: a wall with four towers, a keep, a moat, shells and a little flag."""
    reset(); rng = random.Random(3); parts = []
    def tower(x, y, r, h):
        o = lathe([(r * 1.12, 0), (r * 1.02, h * .15), (r, h * .7), (r * .98, h * .80), (r * 1.12, h * .84), (r * 1.12, h), (0, h)], 18); at(o, (x, y, .05)); parts.append(o)
        for k in range(7): a = k / 7 * T; parts.append(b((x + r * .98 * math.cos(a), y + r * .98 * math.sin(a), .05 + h + r * .14), (r * .32, r * .40, r * .34), (0, 0, math.degrees(a)), r * .05))
    for x, y in ((-.42, -.40), (.42, -.40), (-.42, .40), (.42, .40)): tower(x, y, .135, .40)
    tower(.02, .08, .19, .66); tower(-.17, .20, .09, .50)
    for x0, y0, x1, y1 in ((-.42, .4, .42, .4), (-.42, -.4, -.42, .4), (.42, -.4, .42, .4), (-.42, -.4, -.13, -.4), (.13, -.4, .42, -.4)):
        d = V((x1 - x0, y1 - y0, 0)); rz = math.degrees(math.atan2(d.y, d.x)); parts.append(b(((x0 + x1) / 2, (y0 + y1) / 2, .16), (d.length, .11, .26), (0, 0, rz), .012)); m = max(2, int(d.length / .12))
        parts += [b((x0 + d.x * (i + .5) / m, y0 + d.y * (i + .5) / m, .31), (.055, .11, .06), (0, 0, rz), .008) for i in range(m)]
    mound = lathe([(1.02, -.05), (.98, .015), (.90, .03), (.82, -.02), (.74, .0), (.66, .06), (0, .07)], 40); parts.append(mound)
    for o in parts:
        for v in o.data.vertices: v.co += V((noise.noise(v.co * 14), noise.noise(v.co * 14 + V((5, 0, 0))), noise.noise(v.co * 14 + V((0, 5, 0))))) * .011
    gate = [b((0, -.43, .10), (.17, .05, .17), bevel=.02), b((0, -.56, .045), (.15, .24, .015))]; shells = [ball((.70 * math.cos(a) , .70 * math.sin(a), .065), (.030, .024, .013), (rng.random() * 40, 0, rng.random() * 360), sub=2) for a in [i / 13 * T for i in range(13)]]
    flag = [cyl((.02, .08, .7), (.02, .08, 1.02), .006, seg=6)]; cloth = [mesh("f", [(.02, .08, 1.01), (.02, .08, .87), (.10, .10, .885), (.10, .10, .99), (.19, .075, .94)], [(0, 1, 2, 3), (3, 2, 4)])]; q = cloth[0].modifiers.new("t", "SOLIDIFY"); q.thickness = .004; bpy.context.view_layer.objects.active = cloth[0]; bpy.ops.object.modifier_apply(modifier="t")
    pail = [lathe([(.07, 0), (.10, .20), (.107, .205), (.107, .19), (.10, .19), (.068, .01), (0, .01)], 20)]; at(pail, (.98, -.42, .0)); pail += [tube([(.875, -.42, .19), (.88, -.52, .12), (.98, -.56, .06), (1.08, -.52, .12), (1.085, -.42, .19)], [.006] * 5, 6)]
    spade = [cyl((-.82, -.62, .28), (-.74, -.60, .05), .012, seg=8), cyl((-.86, -.64, .29), (-.79, -.61, .29), .013, seg=8), ball((-.72, -.595, -.02), (.055, .014, .085), (0, -18, 15), sub=2)]
    out("SandCastle", {"Sand_Castle": parts, "Plank_Gate": gate, "White_Shells": shells, "Wood_Pole": flag, "Red_Flag": cloth, "Yellow_Pail": pail, "Blue_Spade": spade}, dist=.22)
def Surfboards():
    """Three of them in a rack in the sand."""
    reset(); out_ = {}
    for i, (paint, h, x) in enumerate((("Orange", 2.05, -.62), ("PaintBlue", 2.35, 0), ("Yellow", 1.85, .62))):
        rows = []; st = []
        for k in range(17):
            t = k / 16; w = .27 * (math.sin(math.pi * (.04 + .93 * t)) ** .62) * (1 - .12 * t); rows.append([(x + w * math.cos(a), .035 * math.sin(a) + .16 * (t - .45) ** 2 * (1 if t > .45 else .3), .04 + t * h) for a in [j / 16 * T for j in range(16)]])
        o = loft(rows); s = [b((x, -.034 + .02, .05 + h * .5), (.05, .03, h * .82), bevel=.004)]; fin = [mesh("f", [(x + d, .03 + y, .04 + z) for d in (-.006, .006) for y, z in ((0, .12), (.15, .10), (.13, .16), (0, .34))], [(0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)])]
        for q in [o] + s + fin: q.data.transform(Matrix.Rotation(math.radians(-10), 4, "X"))
        out_[paint + "_Board%d" % i] = o; out_.setdefault("White_Stripe", []).extend(s); out_.setdefault("Black_Fins", []).extend(fin)
    out_["Teak_Rack"] = [bar((-1.0, .30, z), (1.0, .30, z), .07) for z in (.55, 1.15)] + [bar((x, .34, -.3), (x, .34, 1.35), .09) for x in (-.95, -.31, .31, .95)] + [bar((x, .30, .55), (x, .0, .52), .05) for x in (-.95, -.31, .31, .95)]
    out("Surfboards", out_, dist=.4, sharp=45)
def LifeTower():
    """Where the lifeguard sits: 2.4 m up, a ladder in front (-Y), a red cross-free flag, a ring and a roof."""
    reset(); H = 2.1; legs = [bar((x * 1.35, y * 1.2, -.3), (x * .95, y * .85, H), .13) for x in (-1, 1) for y in (-1, 1)] + [bar((x * 1.2, -1.05, .65), (x * 1.05, .92, 1.55), .06) for x in (-1, 1)] + [bar((-1.2, .98, .7), (1.05, .90, 1.55), .06)]
    floor = [b((-1.0 + i * .182, 0, H + .03), (.17, 2.2, .05), bevel=.006) for i in range(12)]; hut = [b((0, .98, H + .75), (1.9, .06, 1.4))] + [b((s * .95, .35, H + .75), (.06, 1.3, 1.4)) for s in (-1, 1)] + [bar((s * .93, -.95, H), (s * .93, -.95, H + 1.95), .08) for s in (-1, 1)] + [bar((s * .93, .95, H), (s * .93, .95, H + 1.75), .08) for s in (-1, 1)]
    roof = [b((0, 0, H + 1.93), (2.5, 2.7, .07), (5.5, 0, 0), .01)] + [b((0, -1.32, H + 2.03), (2.5, .05, .14), (5.5, 0, 0))]; rails = [bar((s * .95, -.95, H + .62), (s * .95, -.3, H + .62), .06) for s in (-1, 1)] + [bar((s * .95, -.95, H + .62), (s * .42, -.95, H + .62), .06) for s in (-1, 1)] + [bar((s * .42, -.95, H), (s * .42, -.95, H + .64), .06) for s in (-1, 1)]
    lad = [bar((s * .36, -1.95, -.2), (s * .36, -.98, H + .02), .07) for s in (-1, 1)] + [bar((-.36, -1.95 + .97 * t, -.2 + (H + .22) * t), (.36, -1.95 + .97 * t, -.2 + (H + .22) * t), .05) for t in [(i + 1.4) / 8 for i in range(7)]]
    seat = [b((0, .45, H + .42), (.9, .45, .06), bevel=.01), b((0, .68, H + .72), (.9, .05, .5), (-8, 0, 0), .01)] + [b((s * .4, .45, H + .2), (.06, .4, .4)) for s in (-1, 1)]
    ring_ = [ring((1.02, .35, H + .85), .27, .075, (0, 90, 0), 26, 10)]; band = [ring((1.02, .35 + .27 * math.cos(a), H + .85 + .27 * math.sin(a)), .075, .012, (90 + math.degrees(a), 0, 0) if False else (math.degrees(a), 0, 0), 14, 6) for a in (.785, 2.356, 3.927, 5.498)]
    pole = [cyl((-.93, -.95, H + 1.95), (-.93, -.95, H + 3.3), .022, seg=8)]; cl = [mesh("f", [(-.93 + .09 * i, -.95 + .045 * math.sin(i * 1.1), H + 3.26 - .5 * j - .01 * i) for j in (0, 1) for i in range(10)], [(i, i + 1, 11 + i, 10 + i) for i in range(9)])]; q = cl[0].modifiers.new("t", "SOLIDIFY"); q.thickness = .01; bpy.context.view_layer.objects.active = cl[0]; bpy.ops.object.modifier_apply(modifier="t")
    out("LifeTower", {"PaintWhite_Frame": legs + rails + lad, "Plank_Floor": floor + seat, "PaintBlue_Hut": hut, "Red_Roof": roof + cl + band, "White_Ring": ring_, "Metal_Pole": pole}, dist=.7)
def VolleyNet():
    """8 m wide along X, top at 1.7 m: a monkey's height."""
    reset(); post = [cyl((s * 4.1, 0, -.4), (s * 4.1, 0, 1.85), .055, seg=10) for s in (-1, 1)]; pad = [cyl((s * 4.1, 0, .0), (s * 4.1, 0, 1.0), .12, seg=14, bevel=.03) for s in (-1, 1)]; guy = [cyl((s * 4.1, 0, 1.75), (s * 5.1, y, .0), .008, seg=5) for s in (-1, 1) for y in (-.7, .7)]
    z = lambda x, k: k - .05 * math.cos(x / 4.1 * math.pi / 2); net = [tube([(x, 0, z(x, k)) for x in (-4.1, -2, 0, 2, 4.1)], [.007] * 5, 4) for k in (1.08, 1.18, 1.28, 1.38, 1.48, 1.58)] + [cyl((x, 0, z(x, .98)), (x, 0, z(x, 1.68)), .006, seg=4) for x in [-4.0 + i * .16 for i in range(51)]]
    tape = [loft([[(x, y, z(x, k) + d) for y, d in ((-.012, -.035), (.012, -.035), (.012, .035), (-.012, .035))] for x in [-4.1 + i * .82 for i in range(11)]]) for k in (.98, 1.70)]
    out("VolleyNet", {"Metal_Posts": post + guy, "Red_Pads": pad, "Black_Net": net, "White_Tape": tape}, dist=.3)
def BathingHut():
    """A little wooden hut in stripes, 2 x 2.2 m, on short legs, its door (-Y) shut."""
    reset(); W, D, H = 1.0, 1.1, 2.05; two = ([], []); n = 12
    for i in range(n):
        x0 = -W + i * 2 * W / n; xm = x0 + W / n; top = H + .62 * (1 - abs(xm) / W)
        for y in (-D, D): two[i % 2].append(b((xm, y, (.32 + top) / 2), (2 * W / n - .008, .045, top - .32), bevel=.006))
    for s in (-1, 1):
        for i in range(13): two[i % 2].append(b((s * W, -D + (i + .5) * 2 * D / 13, (.32 + H) / 2), (.045, 2 * D / 13 - .008, H - .32), bevel=.006))
    roof = [b((s * .56, 0, H + .345), (1.30, 2.62, .05), (0, s * 32, 0), .01) for s in (-1, 1)] + [b((s * (.07 + i * .20), 0, H + .655 - i * .125), (.20, 2.66, .022), (0, s * 32, 0), .004) for s in (-1, 1) for i in range(6)]
    trim = [b((s * .565, y, H + .30), (1.34, .05, .12), (0, s * 32, 0), .008) for s in (-1, 1) for y in (-1.33, 1.33)] + [b((s * .47, -1.13, 1.17), (.07, .05, 1.72), bevel=.006) for s in (-1, 1)] + [b((0, -1.13, 2.05), (1.0, .05, .08), bevel=.006)] + [b((s * W, y, 1.2), (.09, .09, 1.76), bevel=.008) for s in (-1, 1) for y in (-D, D)]
    door_ = [b((-.33 + i * .165, -1.128, 1.16), (.158, .03, 1.66), bevel=.006) for i in range(5)] + [b((0, -1.15, z), (.80, .025, .09), bevel=.006) for z in (.62, 1.72)]; knob = [ball((.33, -1.175, 1.12), .032, sub=2)] + [ring((0, -1.16, 1.45), .10, .018, (90, 0, 0), 18, 6)]; pane = [cyl((0, -1.15, 1.45), (0, -1.165, 1.45), .10, seg=18)]
    legs = [bar((x * .85, y * .95, -.4), (x * .85, y * .95, .30), .12) for x in (-1, 1) for y in (-1, 1)] + [b((0, 0, .28), (2 * W, 2 * D, .08))] + [b((0, -1.42 - i * .24, .22 - i * .13), (1.0, .26, .05), bevel=.008) for i in range(2)]
    out("BathingHut", {"PaintBlue_A": two[0], "White_B": two[1] + trim, "Slate_Roof": roof, "PaintWhite_Door": door_, "Brass_Knob": knob, "Pane_Porthole": pane, "Plank_Legs": legs}, dist=.5)
def PierBit():
    """6 m of pier (along Y), 7 m wide: the boards are at z 0, legs down to -5, iron railings with lamps' feet left free."""
    reset(); boards = [b((0, -2.9 + i * .2, -.04), (7.0, .185, .08)) for i in range(30)]; for_ = [b((x, 0, -.20), (.18, 6.0, .24)) for x in (-3.2, -1.1, 1.1, 3.2)] + [b((0, y, -.42), (6.9, .22, .22)) for y in (-1.9, 1.9)]
    legs = [cyl((x, y, -5.2), (x * .96, y, -.4), .16, seg=10) for x in (-3.0, 3.0) for y in (-1.9, 1.9)] + [cyl((x, y, -5.2), (x, y, -.4), .13, seg=10) for x in (0,) for y in (-1.9, 1.9)]; iron = [cyl((-2.95, y, -3.4), (2.95, y, -.9), .035, seg=6) for y in (-1.9, 1.9)] + [cyl((2.95, y, -3.4), (-2.95, y, -.9), .035, seg=6) for y in (-1.9, 1.9)] + [ring((x, y, -.62), .17, .04, (0, 0, 0), 14, 6) for x in (-2.9, 2.9) for y in (-1.9, 1.9)]
    r = []
    for s in (-1, 1):
        x = s * 3.38; r += [tube([(x, -3.0, 1.0), (x, 0, 1.0), (x, 3.0, 1.0)], [.032] * 3, 8), tube([(x, -3.0, .14), (x, 0, .14), (x, 3.0, .14)], [.02] * 3, 6)] + [cyl((x, y, 0), (x, y, 1.0), .035, seg=8) for y in (-3.0, -1.0, 1.0)] + [ball((x, y, 1.07), .06, sub=2) for y in (-3.0, -1.0, 1.0)]
        for y in (-2.0, 0, 2.0): r += [ring((x, y, .57), .36, .015, (0, 90, 0), 16, 4), ring((x, y, .57), .16, .012, (0, 90, 0), 10, 4)] + [cyl((x, y + math.cos(a) * .16, .57 + math.sin(a) * .16), (x, y + math.cos(a) * .43, .57 + math.sin(a) * .43), .011, seg=4) for a in [math.pi / 4 + k * math.pi / 2 for k in range(4)]] + [cyl((x, y - .5 + k, .14), (x, y - .5 + k, 1.0), .012, seg=4) for k in (0, 1)]
    out("PierBit", {"Plank_Boards": boards, "DarkWood_Beams": for_, "Rust_Legs": legs + iron, "PaintWhite_Rail": r}, dist=.7)
def PierHead():
    """The end of the pier: 22 x 22 m of boards at z 0, open at +Y where the pier comes in (7 m), a railing round the rest."""
    reset(); R = 11.0; boards = [b((0, -R + .22 + i * .44, -.05), (2 * R, .425, .10)) for i in range(50)]; beams = [b((x, 0, -.24), (.24, 2 * R, .28)) for x in (-10.6, -5.3, 0, 5.3, 10.6)] + [b((0, y, -.50), (2 * R - .1, .26, .26)) for y in (-10.4, -5.2, 0, 5.2, 10.4)]
    pts = [(x, y) for x in (-10.4, -5.2, 0, 5.2, 10.4) for y in (-10.4, -5.2, 0, 5.2, 10.4)]; legs = [cyl((x, y, -5.2), (x, y, -.5), .17, seg=9) for x, y in pts]
    for y in (-10.4, 0, 10.4): legs += [cyl((x, y, -3.4), (x + 5.2, y, -.9), .035, seg=5) for x in (-10.4, 5.2)] + [cyl((x + 5.2, y, -3.4), (x, y, -.9), .035, seg=5) for x in (-10.4, 5.2)]
    r = []; e = R - .12
    for a, c in (((-e, e), (-e, -e)), ((-e, -e), (e, -e)), ((e, -e), (e, e)), ((e, e), (3.5, e)), ((-3.5, e), (-e, e))):
        a, c = V((*a, 0)), V((*c, 0)); d = c - a; L = d.length; u = d / L; yaw = math.degrees(math.atan2(u.y, u.x)); n = max(1, round(L / 2)); st = L / n
        r += [cyl(a + V((0, 0, 1.0)), c + V((0, 0, 1.0)), .032, seg=7), cyl(a + V((0, 0, .14)), c + V((0, 0, .14)), .02, seg=5)]
        for k in range(n + 1): p = a + u * st * k; r += [cyl(p, p + V((0, 0, 1.0)), .035, seg=6), ball(p + V((0, 0, 1.07)), .06, sub=1)]
        for k in range(n):
            m = a + u * st * (k + .5) + V((0, 0, .57)); r.append(ring(m, .36, .015, (90, 0, yaw), 14, 4)); r.append(ring(m, .16, .012, (90, 0, yaw), 9, 4))
            for q in range(4): w = math.pi / 4 + q * math.pi / 2; g = u * math.cos(w) + V((0, 0, math.sin(w))); r.append(cyl(m + g * .16, m + g * .43, .011, seg=4))
            for t in (-.5, .5): z = m + u * t; r.append(cyl((z.x, z.y, .14), (z.x, z.y, 1.0), .012, seg=4))
    out("PierHead", {"Plank_Boards": boards, "DarkWood_Beams": beams, "Rust_Legs": legs, "PaintWhite_Rail": r}, dist=.8)
def SeaWall():
    """4 m of sea front: 1.8 m of curved concrete looking at -Y, its top at z 0 (the promenade), with a railing. The sand is at -1.8."""
    reset(); prof = [(.5, .0), (-.42, .0), (-.55, -.05), (-.55, -.20), (-.44, -.28), (-.36, -.55), (-.36, -.95), (-.46, -1.35), (-.70, -1.75), (-.98, -2.3), (.5, -2.3)]
    w = loft([[(x, y, z) for y, z in prof] for x in (-2.0, -1.985, -1.0, 0, 1.0, 1.985, 2.0)]); r = [tube([(-2.0, -.35, z), (0, -.35, z), (2.0, -.35, z)], [k] * 3, 7) for z, k in ((.92, .034), (.62, .02), (.34, .02))] + [cyl((x, -.35, -.05), (x, -.35, .92), .036, seg=8) for x in (-1.98, 0)] + [ball((x, -.35, .99), .06, sub=2) for x in (-1.98, 0)] + [cyl((x, -.35, 0), (x, -.35, .03), .09, seg=12) for x in (-1.98, 0)]
    out("SeaWall", {"Concrete_Wall": w, "Turquoise_Rail": r}, dist=.6)
def SeaSteps():
    """The same 4 m, but with nine steps down to the sand (out to -Y 3.2 m) between two cheeks."""
    reset(); n = 9; st = [b((0, .5 - .5 - .37 * i / 1 - .185 + .0, -1.8 * (i + 1) / (n + 1) - .9), (3.3, .375, 1.8), bevel=.012) for i in range(n)] + [b((0, .25, -1.15), (4.0, .5, 2.3))]
    ch = [loft([[(s * 1.82 + d, y, z) for y, z in ((.5, .16), (.0, .16), (-3.35, -1.62), (-3.55, -1.68), (-3.55, -2.4), (.5, -2.4))] for d in (-.17, .17)]) for s in (-1, 1)]; r = [tube([(s * 1.82, .25, 1.0), (s * 1.82, -.05, 1.0), (s * 1.82, -3.3, -.78), (s * 1.82, -3.5, -.86)], [.034] * 4, 8) for s in (-1, 1)] + [cyl((s * 1.82, y, z), (s * 1.82, y, z + .9), .03, seg=8) for s in (-1, 1) for y, z in ((.0, .1), (-1.1, -.45), (-2.2, -1.02), (-3.3, -1.64))]
    out("SeaSteps", {"Concrete_Steps": st + ch, "Turquoise_Rail": r}, dist=.6)
def SwanBoat():
    """A pedal boat that thinks it's a swan. Floats at z 0, the beak at -Y, 2.7 m long."""
    reset(); hull = []; n = 13
    for k in range(n):
        t = k / (n - 1); y = -1.25 + t * 2.7; w = .82 * math.sin(math.pi * (.08 + .84 * t)) ** .5; hull.append([(w * math.copysign(abs(math.cos(a)) ** .7, math.cos(a)), y + (.10 if math.sin(a) > 0 else 0) * (t - .5), .12 + (.40 if math.sin(a) > 0 else .34) * math.copysign(abs(math.sin(a)) ** .75, math.sin(a)) * (1 + .3 * t * t)) for a in [j / 22 * T for j in range(22)]])
    body = loft(hull); cut(body, ball((0, .22, .72), (.60, .74, .52), sub=3)); chest = ball((0, -1.10, .16), (.46, .36, .40), sub=3); neck = tube([(0, -.98, .30), (.02, -1.25, .62), (.05, -1.30, .92), (.05, -1.12, 1.20), (.02, -.96, 1.46), (-.02, -.98, 1.70), (-.10, -1.10, 1.80)], [.26, .15, .10, .085, .078, .078, .085], 16)
    wing = both(ball((.72, .45, .52), (.13, .72, .30), (10, 0, 8), sub=3)); wing += both(*[ball((.76, .92 + i * .10, .60 - i * .09), (.07, .30, .08), (14, 0, 6), sub=2) for i in range(4)]); tail = [ball((0, 1.42, .62), (.24, .34, .13), (32, 0, 0), sub=3)]
    # It looks to the side: whoever sits in it sees the eye and the beak, not the back of a neck.
    q = V((-.80, -.60, 0)); r = V((.60, -.80, 0)); up = V((0, 0, 1)); h = V((-.16, -1.16, 1.82)); yaw = math.degrees(math.atan2(q.y, q.x))
    head = ball(h, (.165, .115, .115), (0, 0, yaw), sub=3); beak = [cone(h + q * .12 - up * .01, h + q * .40 - up * .075, .062, .022, 14), ball(h + q * .40 - up * .075, (.030, .030, .018), (0, 0, yaw), sub=2)]
    mask = [ball(h + q * .135 + up * .008, (.045, .075, .072), (0, 0, yaw), sub=2)]; eye = [ball(h + q * .055 + r * (s * .100) + up * .035, .024, sub=2) for s in (-1, 1)]
    top = h + up * .10 - q * .03; crown = [ring(top + up * .02, .070, .013, (0, 0, 0), 20, 6)] + [o for k in range(6) for o in (cone(top + V((math.cos(k * T / 6), math.sin(k * T / 6), 0)) * .070 + up * .02, top + V((math.cos(k * T / 6), math.sin(k * T / 6), 0)) * .088 + up * .11, .022, .004, 8), ball(top + V((math.cos(k * T / 6), math.sin(k * T / 6), 0)) * .089 + up * .115, .012, sub=1))]
    tie = V((.05, -1.12, 1.20)); bow = [ring(tie, .092, .024, (52, 0, 0), 18, 8)] + [ball(tie + V((s * .125, .085, .03)), (.095, .030, .060), (0, s * -14, 0), sub=3) for s in (-1, 1)] + [ball(tie + V((0, .10, .02)), (.034, .030, .036), sub=2)] + [b(tie + V((s * .045, .11, -.12)), (.055, .014, .22), (0, s * -12, 0), .006) for s in (-1, 1)]
    seat = [b((s * .27, .52, .36), (.46, .40, .10), bevel=.04) for s in (-1, 1)] + [b((s * .27, .74, .58), (.46, .10, .42), (-12, 0, 0), .04) for s in (-1, 1)]
    ped = [cyl((-.45, -.15, .34), (.45, -.15, .34), .022, seg=8)] + [b((x, -.15 + d, .34 + d), (.14, .09, .025), bevel=.008) for x, d in ((-.36, .08), (-.16, -.08), (.16, .08), (.36, -.08))] + [cyl((.27, -.22, .30), (.27, -.02, .68), .016, seg=8)]
    wheel = [ring((.27, 0, .70), .12, .014, (40, 0, 0), 20, 6), b((.27, 0, .70), (.22, .02, .012), (40, 0, 0), .004)]
    out("SwanBoat", {"White_Swan": [body, neck, chest, head] + wing + tail, "Gold_Crown": crown, "Red_Bow": bow, "Orange_Beak": beak, "Black_Mask": mask + eye + ped, "Red_Seats": seat, "Black_Steer": wheel}, {"Black_Steer": (.27, 0, .70)}, dist=.5, sharp=50)
def SwimBuoys():
    """Ten metres of rope along X with floats on it."""
    reset(); z = lambda x: .03 * math.sin(x * 1.9); rope = [tube([(x, 0, z(x)) for x in [-5 + i for i in range(11)]], [.018] * 11, 5)]; fl = [[], []]
    for i in range(10): x = -4.5 + i; fl[i % 2].append(cyl((x - .14, 0, z(x)), (x + .14, 0, z(x)), .10, seg=12, bevel=.035))
    out("SwimBuoys", {"Rope_Line": rope, "Red_A": fl[0], "White_B": fl[1]}, dist=.2)

# ------------------------------------------------------------------------------------------------ the snow
def _snowy(o, k=.03, f=3.0):
    for v in o.data.vertices: v.co += V((noise.noise(v.co * f), noise.noise(v.co * f + V((7, 0, 0))), noise.noise(v.co * f + V((0, 7, 0))))) * k
    return o
def Snowball():
    reset(); o = ball((0, 0, 0), .058, sub=4)
    for v in o.data.vertices: d = v.co.normalized(); v.co *= 1 + .07 * noise.noise(d * 3.1) + .045 * noise.noise(d * 8)
    out("Snowball", {"Snow_Ball": o}, dist=.02, sharp=80, ao=.3)
def SnowSplat():
    """Where one burst: flat against y 0, sticking out to -y."""
    reset(); rng = random.Random(4); o = ball((0, 0, 0), (.12, .035, .12), sub=4)
    for v in o.data.vertices:
        q = math.atan2(v.co.z, v.co.x); k = 1 + .22 * math.sin(q * 7 + 1) * .5 + .30 * noise.noise(V((math.cos(q) * 2.2, math.sin(q) * 2.2, 0))); v.co = V((v.co.x * k, min(.004, v.co.y * (1 + .5 * noise.noise(v.co * 30))), v.co.z * k))
    bits = [_snowy(ball((math.cos(a) * r, -.004, math.sin(a) * r), .008 + rng.random() * .013, sub=2), .004, 60) for a, r in [(rng.random() * T, .13 + rng.random() * .07) for _ in range(17)]]
    out("SnowSplat", {"Snow_Splat": [o] + bits}, dist=.03, sharp=80, ao=.3)
def SnowPile():
    """A heap of snowballs, ready to throw: 1.1 m across, .55 high."""
    reset(); rng = random.Random(8); balls = []; r = .088
    for lay, n in enumerate((5, 4, 3, 2, 1)):
        for i in range(n):
            for j in range(n):
                if lay == 0 and rng.random() < .04: continue
                balls.append(_snowy(ball(((i - (n - 1) / 2) * r * 2 + rng.uniform(-.006, .006), (j - (n - 1) / 2) * r * 2 + rng.uniform(-.006, .006), .10 + lay * r * 1.42), r * rng.uniform(.95, 1.04), sub=2), .012, 14))
    base = lathe([(.72, -.05), (.60, .03), (.46, .06), (0, .07)], 26); _snowy(base, .05, 5); out("SnowPile", {"Snow_Heap": balls + [base]}, dist=.12, sharp=80)
def SnowWall():
    """A wall of a snow fort, 3 m wide, 1.25 high with gaps to throw through. Rounded blocks somebody cut and piled up."""
    reset(); rng = random.Random(5); bl = []; h = .30
    for row in range(5):
        n = 6; off = .25 if row % 2 else 0
        for i in range(n + (1 if off else 0)):
            x0 = max(-1.5, -1.5 + i * .5 - off); x1 = min(1.5, -1.5 + (i + 1) * .5 - off)
            if row == 4 and (i % 2 == 0): continue
            o = box(((x0 + x1) / 2, rng.uniform(-.02, .02), h * (row + .5) - .05), (x1 - x0 + .012, .62 - row * .045, h + .01), (0, 0, rng.uniform(-2, 2)), .065, 2); bl.append(_snowy(o, .035, 6))
    foot = [loft([[(x, y * (1 + .22 * noise.noise(V((x * 1.4, 3, 0)))), z) for y, z in ((-.72, -.12), (-.55, .04), (-.38, .14), (.38, .14), (.55, .04), (.72, -.12))] for x in [-1.6 + i * .2 for i in range(17)]])]
    out("SnowWall", {"Snow_Blocks": bl + foot}, dist=.25, sharp=60)
def Igloo():
    """3.2 m across with a tunnel (-Y) you crawl in through: hollow."""
    reset(); R = 1.72; bl = []; rows = 7
    for k in range(rows):
        a0, a1 = k / rows * T / 4 * .97, (k + 1) / rows * T / 4 * .97; n = max(5, round(18 * math.cos((a0 + a1) / 2)))
        for i in range(n):
            q0 = (i + (.5 if k % 2 else 0)) / n * T; q1 = q0 + T / n; qm = (q0 + q1) / 2; d = abs((qm - 1.5 * math.pi + math.pi) % T - math.pi)
            if d < .44 and k < 3: continue
            g = .012; v = []
            for r in (R, R - .27):
                for a in (a0 + g, a1 - g * .2):
                    for q in (q0 + g, qm, q1 - g): v.append((r * math.cos(a) * math.cos(q), r * math.cos(a) * math.sin(q), r * math.sin(a) * 1.02 - .02))
            o = mesh("i", v, [(0, 1, 4, 3), (1, 2, 5, 4), (7, 6, 9, 10), (8, 7, 10, 11), (0, 3, 9, 6), (2, 8, 11, 5), (0, 6, 7, 1), (1, 7, 8, 2), (3, 4, 10, 9), (4, 5, 11, 10)]); m = o.modifiers.new("b", "BEVEL"); m.width = .035; m.segments = 2; bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier="b"); bl.append(o)
    cap = ball((0, 0, R * 1.0 - .13), (.42, .42, .13), sub=3); arch = []
    for y0 in (-2.55, -2.12, -1.70):
        for i in range(7):
            a0, a1 = i / 7 * math.pi, (i + 1) / 7 * math.pi; v = [(r * math.cos(a), y, max(-.03, 1.02 * r / .86 * math.sin(a))) for y in (y0 + .012, y0 + .42) for r in (.86, .64) for a in (a0 + .02, a1 - .02)]
            o = mesh("a", v, [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]); m = o.modifiers.new("b", "BEVEL"); m.width = .03; m.segments = 2; bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier="b"); arch.append(o)
    drift = [_snowy(ball((R * 1.02 * math.cos(q), R * 1.02 * math.sin(q), -.02), (.42, .42, .17), sub=2), .06, 3) for q in [math.radians(300) + i / 11 * math.radians(300) for i in range(12)]]
    out("Igloo", {"Snow_Blocks": bl + [cap] + arch + drift}, dist=.3, sharp=50)
def Sledge():
    """Wooden, 1.2 m, its runners curled up at -Y."""
    reset(); run = [tube([(s * .24, .60, .03), (s * .24, 0, .02), (s * .24, -.52, .03), (s * .24, -.72, .16), (s * .24, -.62, .32)], [.020] * 5, 8) for s in (-1, 1)]; legs = [bar((s * .24, y, .03), (s * .22, y, .24), .035) for s in (-1, 1) for y in (-.35, .05, .45)] + [bar((-.26, y, .235), (.26, y, .235), .035) for y in (-.35, .05, .45)]
    sl = [b((-.20 + i * .10, .03, .265), (.085, 1.16, .022), bevel=.006) for i in range(5)]; rope = [tube([(-.24, -.64, .30), (-.10, -.95, .10), (.0, -1.05, .03), (.10, -.95, .10), (.24, -.64, .30)], [.010] * 5, 6)]
    out("Sledge", {"Red_Runners": run, "Teak_Wood": legs + sl, "Rope_Line": rope}, dist=.2)
def TeamFlag():
    """3.4 m, for on top of a fort. The cloth: Banner."""
    reset(); p = [cyl((0, 0, -.3), (0, 0, 3.4), .035, seg=10), ball((0, 0, 3.45), .06, sub=2)]; n = 13; c = mesh("f", [(.03 + 1.45 * i / (n - 1), .10 * math.sin(i * .85) * (i / n) ** .6, 3.32 - .92 * j / 5 - .05 * (i / n) ** 2 + .015 * math.sin(i + j)) for j in range(6) for i in range(n)], [(j * n + i, j * n + i + 1, (j + 1) * n + i + 1, (j + 1) * n + i) for j in range(5) for i in range(n - 1)])
    q = c.modifiers.new("t", "SOLIDIFY"); q.thickness = .012; bpy.context.view_layer.objects.active = c; bpy.ops.object.modifier_apply(modifier="t"); base = lathe([(.42, -.1), (.36, .08), (.20, .20), (0, .22)], 18); _snowy(base, .04, 5)
    out("TeamFlag", {"Wood_Pole": p, "Banner_Cloth": c, "Snow_Foot": base}, dist=.3, sharp=60)
def SnowBridge():
    """An arched wooden bridge over the ice: 6 m along X, 1.8 m wide, up to 1.1 m, snow on its rails."""
    reset(); n = 24; z = lambda x: 1.0 * math.cos(x / 3.2 * math.pi / 2) ** 1.0 - .02; bd = [b((x, 0, z(x)), (.235, 1.8, .06), (0, math.degrees(math.atan(1.0 * math.pi / 2 / 3.2 * math.sin(x / 3.2 * math.pi / 2))), 0), .008) for x in [-3.0 + i * 6.0 / (n - 1) for i in range(n)]]
    xs = [-3.0 + i * .5 for i in range(13)]; arch = [loft([[(x, s * .82 + d, z(x) - .05 - e) for d, e in ((-.06, 0), (.06, 0), (.06, .22), (-.06, .22))] for x in xs]) for s in (-1, 1)]; r = [tube([(x, s * .86, z(x) + .75) for x in xs], [.045] * 13, 8) for s in (-1, 1)] + [bar((x, s * .86, z(x) - .1), (x, s * .86, z(x) + .74), .07) for s in (-1, 1) for x in (-2.9, -1.45, 0, 1.45, 2.9)]
    sn = [tube([(x, s * .86, z(x) + .80 + .012 * math.sin(x * 5)) for x in xs], [.04 + .012 * math.sin(i * 2.1) for i in range(13)], 8) for s in (-1, 1)]; out("SnowBridge", {"Teak_Bridge": bd + arch + r, "Snow_Top": sn}, dist=.5, sharp=45)


ALL = ["IceCream", "IceSplat", "IceTray", "IceCreamVan", "DeckChair", "SandCastle", "Surfboards", "LifeTower", "VolleyNet", "BathingHut", "PierBit", "PierHead", "SeaWall", "SeaSteps", "SwanBoat", "SwimBuoys",
       "Snowball", "SnowSplat", "SnowPile", "SnowWall", "Igloo", "Sledge", "TeamFlag", "SnowBridge"]
if __name__ == "__main__":
    for f in sys.argv[1:] or ALL: globals()[f]()

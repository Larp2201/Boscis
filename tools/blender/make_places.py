"""What the older maps are furnished with: the mall's columns, shopfronts, escalators, machines...
Run: python3 tools/blender/make_places.py [Name ...]   (pip install bpy)
Front = -Y (Unity's +Z), standing on z = 0."""
import os, sys, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
from kit import _only
from make_props import cyl, lathe, crisp, speck, done, _slab, _cut, _bev
from make_glasgow import Kit


def put(o, x=0, y=0, z=0, turn=0):
    o.data.transform(Matrix.Translation(V((x, y, z))) @ Matrix.Rotation(math.radians(turn), 4, "Z")); return o

# ------------------------------------------------------------------ the mall
def MallColumn():
    """Holds up the floor above: 4.2 m, a dark foot, brass bands and a crown of light."""
    reset()
    shaft = lathe([(.30, .36), (.30, 3.35), (.33, 3.45)], 28); foot = lathe([(0, 0), (.46, 0), (.46, .24), (.42, .30), (.34, .36), (0, .36)], 28)
    crown = lathe([(.33, 3.45), (.62, 3.86), (.70, 3.92), (.70, 4.2), (0, 4.2)], 28)
    done("MallColumn", [join([shaft], "MallWall_Shaft"), join([foot], "Stealth_Foot"), join([crown], "White_Crown"), join([ring((0, 0, z), r, .018, a=28, b=6) for z, r in ((.40, .305), (3.34, .305), (3.50, .345))], "OldGold_Bands"), join([lathe([(.704, 3.98), (.715, 4.0), (.715, 4.08), (.704, 4.10)], 28)], "Light_Ring")], ao=.45, dist=.6, sharp=False)

def _front(name, side):
    """A shop's front in a bay of 10 m: marble piers, a light box, a glazed half (side = -1 or 1 along Unity's x; 0 = all shut) and a way in."""
    reset(); k = Kit()
    for s in (1, -1):
        o = lambda a: sorted((s * a, s * 5.0)); a, b = o(4.71); k.box("MallWall", a, b, -.30, .12, .30, 4.2)
        a, b = o(4.67); k.box("Stealth", a, b, -.34, .12, 0, .30); a, b = o(4.70); k.box("OldGold", a, b, -.315, .12, 2.96, 3.02)
    k.box("Stealth", -4.72, 4.72, -.26, .10, 3.0, 3.10); k.box("Stealth", -4.72, 4.72, -.26, .10, 4.06, 4.2); k.box("Stealth", -4.72, 4.72, -.16, .10, 3.10, 4.06)
    for s in (1, -1): k.box("Stealth", s * 4.68 - .05, s * 4.68 + .05, -.26, .10, 3.1, 4.06)
    k.box("Stealth", -4.72, 4.72, -.08, .08, 2.86, 3.0)
    if side:
        x0, x1 = sorted((-side * 1.2, -side * 4.72)); w = (x1 - x0) / 3
        for i in range(4): k.box("Stealth", x0 + i * w - .035, x0 + i * w + .035, -.07, .07, 0, 2.9, skip="u")
        k.box("Stealth", x0, x1, -.10, .10, 0, .24); k.box("Stealth", x0, x1, -.06, .06, 2.30, 2.37)
        # The way in: a floor plate, slim posts, and the shutter rolled up above it.
        a = side * 4.66; k.box("Stealth", a - .05, a + .05, -.07, .07, 0, 2.9); k.box("Metal", min(-side * 1.1, a), max(-side * 1.1, a), -.02, .30, 0, .012, skip="u")
        for i in range(5): k.box("Metal", min(-side * 1.1, a), max(-side * 1.1, a), .02 + .010 * (i % 2), .10, 2.60 + i * .052, 2.648 + i * .052)
        # What was on the glass: opening hours, a card on a string.
        k.box("White", x0 + w * .3, x0 + w * .62, -.012, -.006, 1.18, 1.52, skip="b"); [k.box("Black", x0 + w * .34, x0 + w * (.44 + .1 * (i % 3) / 2), -.016, -.012, 1.23 + i * .045, 1.243 + i * .045) for i in range(6)]
    else:
        for i in range(26): z = 1.70 + i * .05; k.face("Metal", (-4.7, -.03, z), (4.7, -.03, z), (4.7, -.055, z + .025), (-4.7, -.055, z + .025)); k.face("Metal", (-4.7, -.055, z + .025), (4.7, -.055, z + .025), (4.7, -.03, z + .05), (-4.7, -.03, z + .05)); 
        for i in range(26): z = 1.70 + i * .05; k.face("Metal", (4.7, .03, z), (-4.7, .03, z), (-4.7, .03, z + .05), (4.7, .03, z + .05))
        k.box("Stealth", -4.7, 4.7, -.07, .05, 1.62, 1.71, skip=""); k.box("Yellow", -.5, .5, -.075, -.07, 1.635, 1.695)
    k.done(name, dist=.5, ao=.45)
def MallFrontA(): _front("MallFrontA", 1)
def MallFrontB(): _front("MallFrontB", -1)
def MallShutter(): _front("MallShutter", 0)

def Escalator():
    """13.6 m along, 4.5 up: it climbs towards +Y. Stands at the foot of it; 2.4 m of steps between two glass sides."""
    reset(); k = Kit(); R, H = 13.6, 4.5; n = 22; sl = H / R
    for i in range(n):
        y0 = i * R / n; z = (i + 1) * H / n; k.box("Metal", -1.16, 1.16, y0, y0 + R / n, max(0, z - .42), z, skip="u"); k.box("Yellow", -1.16, 1.16, y0 - .004, y0 + .035, z - .001, z + .004)
        for g in range(9): x = -1.05 + g * .2625; k.box("Stealth", x - .035, x + .035, y0 + .05, y0 + R / n - .02, z, z + .003, skip="u")
    for s in (1, -1):
        x = s * 1.30
        def strip(mat, w, a, b, over=.5):
            p = [(-over, a), (0, a), (R, H + a), (R + over, H + a)]; q = [(y, z + b - a) for y, z in p]
            for (y0, z0), (y1, z1), (Y0, Z0), (Y1, Z1) in zip(p, p[1:], q, q[1:]):
                for t in (1, -1):
                    f = [(x + t * w, y0, z0), (x + t * w, y1, z1), (x + t * w, Y1, Z1), (x + t * w, Y0, Z0)]; k.face(mat, *(f if t > 0 else f[::-1]))
                k.face(mat, (x - w, Y0, Z0), (x + w, Y0, Z0), (x + w, Y1, Z1), (x - w, Y1, Z1)); k.face(mat, (x - w, y1, z1), (x + w, y1, z1), (x + w, y0, z0), (x - w, y0, z0))
            for (y, z), (Y, Z), t in ((p[0], q[0], 1), (p[-1], q[-1], -1)):
                f = [(x - w, y, z), (x + w, y, z), (x + w, Y, Z), (x - w, Y, Z)]; k.face(mat, *(f if t > 0 else f[::-1]))
        strip("White", .15, -.30, .26); strip("Metal", .165, .26, .30); strip("Glass", .012, .30, .98, .3); strip("Metal", .035, .98, 1.02, .55); strip("Rubber", .055, 1.02, 1.09, .62)
        k.box("Light", x - .152, x + .152, .4, .46, .0, .001)
    k.face("White", (-1.16, 0, -.34), (-1.16, R, H - .34), (1.16, R, H - .34), (1.16, 0, -.34))
    k.done("Escalator", dist=.6, ao=.4)

def ArcadeCab():
    """A machine from when this place was open. 0.78 wide, 1.85 high; the screen still glows."""
    reset(); side = [(.38, 0), (.38, 1.85), (-.18, 1.85), (-.32, 1.74), (-.30, 1.60), (-.10, 1.52), (-.02, 1.06), (-.40, .96), (-.42, .84), (-.30, .74), (-.30, 0)]
    walls = [_slab(side, .02, s * .375) for s in (1, -1)]
    inner = _slab([(.37, .04), (.37, 1.83), (-.16, 1.83), (-.29, 1.74), (-.27, 1.62), (-.07, 1.53), (.01, 1.08), (-.37, .95), (-.39, .85), (-.27, .73), (-.27, .04)], .355)
    path = [(y0 + (y1 - y0) * t, z0 + (z1 - z0) * t) for (y0, z0), (y1, z1) in zip(side[1:], side[2:]) for t in (.04, .5, .96)]; trim = [tube([(s * .375, y, z) for y, z in path], [.013] * len(path), 6) for s in (1, -1)]
    a = math.degrees(math.atan2(.08, .46)); scr = [box((0, -.047, 1.30), (.60, .012, .42), (-a, 0, 0), .004)]
    mar = [box((0, -.318, 1.675), (.68, .012, .12), (6, 0, 0), 0)]
    top = [cyl((-.18, -.22, .995), (-.18, -.225, 1.07), .008, seg=8), box((0, -.205, 1.005), (.70, .34, .008), (15, 0, 0), 0)]; ball_ = [ball((-.18, -.226, 1.085), .026, sub=2)]
    btn = {"Yellow": [], "NeonGreen": [], "Blue": []}
    for i in range(6): btn[list(btn)[i % 3]].append(cyl((.02 + .085 * (i % 3), -.24 + .08 * (i // 3), .995 + .021 * (i // 3)), (.02 + .085 * (i % 3), -.243 + .08 * (i // 3), 1.016 + .021 * (i // 3)), .024, seg=12))
    coin = [box((x, -.278, .50), (.16, .02, .24), bevel=.006) for x in (-.1, .1)]; slot = [box((x, -.291, .54), (.05, .006, .07), bevel=0) for x in (-.1, .1)]
    # What's on the screen: a maze, a monkey and what's after it.
    px = lambda x, z, w, h, m: box((x, -.0545 - (z - 1.30) * math.tan(math.radians(-a)), z), (w, .004, h), (-a, 0, 0), 0)
    maze = [px(-.2 + .1 * i, 1.16 + .07 * ((i * 3) % 5), .07, .012, 0) for i in range(5)] + [px(-.24 + .12 * i, 1.22 + .05 * (i % 3), .012, .08, 0) for i in range(5)]
    done("ArcadeCab", [join(walls + [inner], "Black_Case"), join(trim, "NeonPink_Trim"), join(scr, "TankBack_Screen"), join(mar, "Light_Marquee"), join(top + coin, "Gunmetal_Top"), join(ball_ + [px(.12, 1.33, .05, .05, 0)], "NeonRed_Ball"), join(maze, "NeonBlue_Maze"), join([px(-.08, 1.27, .045, .05, 0)] + slot, "NeonOrange_Hero")] + [join(v, m + "_Buttons") for m, v in btn.items()], ao=.45, dist=.25)

def Mannequin():
    """Nobody bought the clothes. 1.75 m, no face, one arm missing."""
    reset()
    body = fuse([ball((0, 0, 1.30), (.17, .10, .17)), ball((0, 0, 1.12), (.125, .085, .15)), ball((0, .005, .95), (.165, .105, .11)), ball((0, 0, 1.44), (.10, .07, .07)), tube([(0, 0, 1.42), (0, -.005, 1.56)], [.05, .045], 12), ball((0, -.012, 1.66), (.078, .096, .115))]
        + [tube([(s * .085, 0, .94), (s * .095, -.01, .52), (s * .10, .01, .10)], [.082, .055, .036], 12) for s in (1, -1)] + [ball((s * .10, -.05, .055), (.042, .10, .035)) for s in (1, -1)]
        + [ball((s * .175, 0, 1.39), .055) for s in (1, -1)] + [tube([(.18, 0, 1.39), (.245, .01, 1.13), (.235, -.12, .93)], [.046, .036, .026], 10), ball((.232, -.155, .885), (.026, .04, .055))], "Belly_Skin", .016, 5, 1700)
    shirt = fuse([ball((0, 0, 1.30), (.187, .118, .175)), ball((0, 0, 1.12), (.145, .105, .17)), ball((0, 0, 1.0), (.18, .125, .12)), ball((.175, 0, 1.38), .072), ball((-.175, 0, 1.38), .072), tube([(.18, 0, 1.38), (.225, .005, 1.22)], [.066, .062], 10)], "Paint_Shirt", .016, 4, 900)
    done("Mannequin", [body, shirt, join([cyl((0, 0, 0), (0, 0, .02), .24, seg=28, bevel=.006), cyl((0, .10, .02), (0, .10, .9), .010, seg=8)], "Metal_Stand"), join([ring((-.215, 0, 1.38), .045, .006, (0, 90, 0), 16, 6)], "Metal_Joint")], ao=.5, dist=.2, sharp=False)

def ClothesRack():
    reset(); pipe = [tube([(-.75, 0, .1), (-.75, 0, 1.48), (.75, 0, 1.48), (.75, 0, .1)], [.016] * 4, 8)] + [tube([(s * .75, -.25, .08), (s * .75, .25, .08)], [.016] * 2, 8) for s in (1, -1)]
    wh = [ball((s * .75, y, .035), .035, sub=1) for s in (1, -1) for y in (-.25, .25)]; rng = random.Random(5); col = {}
    for i in range(15):
        x = -.62 + i * .088; m = rng.choice(["Red", "Blue", "White", "Stealth", "Purple", "Yellow"]); h = rng.uniform(.62, .92); t = rng.uniform(-9, 9)
        g = _slab([(-.07, 1.40), (-.23, 1.33), (-.25, 1.12), (-.19, 1.12), (-.20, 1.40 - h), (.20, 1.40 - h), (.19, 1.12), (.25, 1.12), (.23, 1.33), (.07, 1.40)], .016, 0); g.data.transform(Matrix.Translation(V((x, 0, 0))) @ Matrix.Rotation(math.radians(t), 4, "Z")); col.setdefault(m, []).append(g)
    done("ClothesRack", [join(pipe, "Metal_Pipe"), join(wh, "Rubber_Wheels")] + [join(v, m + "_Clothes") for m, v in col.items()], ao=.6, dist=.15)

def MallKiosk():
    """BANANA something. A round bar with a striped roof, 3.6 m across."""
    reset(); n = 12; k = Kit(); R = 1.75
    counter = lathe([(1.45, 0), (R, 0), (R, .10), (R - .06, .12), (R - .06, .98), (R + .06, 1.0), (R + .08, 1.03), (R + .06, 1.07), (1.38, 1.07), (1.38, 1.0), (1.45, .98)], 36)
    panels = [box(((R - .055) * math.cos(a), (R - .055) * math.sin(a), .55), (.03, .62, .62), (0, 0, math.degrees(a)), .01) for a in [i * math.tau / n for i in range(n)]]
    posts = [cyl((1.5 * math.cos(a), 1.5 * math.sin(a), 1.05), (1.5 * math.cos(a), 1.5 * math.sin(a), 2.55), .035, seg=10) for a in [math.pi / 4 + i * math.pi / 2 for i in range(4)]]
    w = 24; strips = [[], []]
    for i in range(w):
        a, b = i * math.tau / w, (i + 1) * math.tau / w; me = bpy.data.meshes.new("s"); q = lambda t, r, z: (r * math.cos(t), r * math.sin(t), z)
        me.from_pydata([q(a, 2.15, 2.52), q(b, 2.15, 2.52), q(b, .25, 3.15), q(a, .25, 3.15), q(a, 2.17, 2.32), q((a + b) / 2, 2.17, 2.26), q(b, 2.17, 2.32), q(a, 2.13, 2.50), q(b, 2.13, 2.50), q(b, .25, 3.12), q(a, .25, 3.12)], [], [(0, 1, 2, 3), (4, 5, 6, 1, 0), (0, 1, 6, 5, 4), (10, 9, 8, 7)]); o = bpy.data.objects.new("s", me); bpy.context.collection.objects.link(o); strips[i % 2].append(o)
    top = [lathe([(0, 3.10), (.28, 3.12), (.28, 3.18), (.10, 3.24), (0, 3.25)], 18)]
    ban = [tube([(x, .0, z) for x, z in ((-.34, 3.62), (-.22, 3.40), (0, 3.32), (.22, 3.40), (.36, 3.66))], [.03, .10, .125, .10, .025], 12)]; tip = [ball((-.345, 0, 3.63), .036, sub=2), ball((.365, 0, 3.67), .03, sub=2)]
    stuff = [box((1.1 * math.cos(a), 1.1 * math.sin(a), .5), (.5, .9, 1.0), (0, 0, math.degrees(a)), .02) for a in (.6, 2.5, 4.2)]; till = [box((1.55, .3, 1.18), (.26, .30, .18), (0, 0, 10), .02), box((1.46, .3, 1.34), (.03, .28, .2), (0, -14, 10), .008)]
    cups = [lathe([(.03, 0), (.042, .11), (.040, .112)], 12) for _ in range(5)]; [put(c, 1.58 * math.cos(2.2 + i * .1), 1.58 * math.sin(2.2 + i * .1), 1.07) for i, c in enumerate(cups)]
    done("MallKiosk", [join([counter], "White_Counter"), join(panels, "Banana_Panels"), join(posts + stuff + till, "Metal_Bits"), join(strips[0], "Banana_Stripes"), join(strips[1] + cups, "White_Stripes"), join(top, "Metal_Cap"), join(ban, "Banana_Fruit"), join(tip, "Leather_Tips")], ao=.45, dist=.4)

def MallFountain():
    """Dry for years. Two bowls and what grew in them. 4.8 m across."""
    reset()
    rim = lathe([(2.0, .10), (2.0, .52), (2.02, .60), (2.12, .62), (2.38, .62), (2.44, .58), (2.44, .50), (2.36, .46), (2.30, .20), (2.42, .12), (2.46, 0), (0, 0), (0, .10)], 48)
    stem = lathe([(.55, .10), (.50, .22), (.26, .34), (.22, .70), (.30, .92), (.60, 1.06), (1.10, 1.22), (1.16, 1.30), (1.12, 1.34), (1.02, 1.30), (.55, 1.18), (.20, 1.16), (.15, 1.30), (.14, 1.66), (.22, 1.80), (.50, 1.92), (.54, 1.98), (.50, 2.0), (.30, 1.95), (0, 1.94)], 36)
    tiles = [box((2.235 * math.cos(a), 2.235 * math.sin(a), .33), (.02, .34, .2), (0, 0, math.degrees(a)), .004) for a in [i * math.tau / 32 for i in range(32)]]; tiles = [t for t in tiles]
    dirt = lathe([(0, .40), (1.99, .34)], 32); dirt2 = lathe([(0, 1.27), (.98, 1.28)], 24); rng = random.Random(3)
    bits = [ball((r * math.cos(a), r * math.sin(a), .37), (rng.uniform(.05, .13), rng.uniform(.05, .11), .05), sub=1) for a, r in [(rng.uniform(0, 6.28), rng.uniform(.7, 1.9)) for _ in range(26)]]; coins = [cyl((r * math.cos(a), r * math.sin(a), .385), (r * math.cos(a), r * math.sin(a), .392), .022, seg=10) for a, r in [(rng.uniform(0, 6.28), rng.uniform(.9, 1.9)) for _ in range(30)]]
    done("MallFountain", [join([rim, stem], "MallWall_Stone"), join(tiles, "ShopTile_Tiles"), join([dirt, dirt2], "Dirt_Soil"), join(bits, "Rock_Bits"), join(coins, "Gold_Coins")], {"MallWall_Stone": speck(.18, 2.2)}, ao=.6, dist=.6, sharp=False)

def PlanterBench():
    """A round planter with a bench round it, 2.9 m across."""
    reset(); pot = lathe([(.72, 0), (.72, .72), (.78, .78), (.88, .78), (.92, .74), (.92, 0)], 36); soil = lathe([(0, .70), (.74, .66)], 24)
    seat = []
    for r in (1.02, 1.14, 1.26, 1.38):
        seat.append(lathe([(r - .05, .43), (r + .05, .43), (r + .05, .465), (r - .05, .465), (r - .05, .43)], 40))
    legs = [box((1.18 * math.cos(a), 1.18 * math.sin(a), .215), (.46, .05, .43), (0, 0, math.degrees(a)), .008) for a in [i * math.tau / 8 for i in range(8)]]
    done("PlanterBench", [join([pot], "White_Pot"), join([soil], "Dirt_Soil"), join(seat, "Plank_Seat"), join(legs, "Stealth_Legs")], ao=.55, dist=.3)

def SkyFrame():
    """What holds the glass in the roof: 5.8 x 7.4 m of steel with a lattice, hanging down from z = 0."""
    reset(); k = Kit(); X, Y = 2.9, 3.7
    for s in (1, -1): k.box("White", s * X - .14, s * X + .14, -Y - .14, Y + .14, -.55, 0, skip="t"); k.box("White", -X, X, s * Y - .14, s * Y + .14, -.55, 0, skip="t")
    for i in range(1, 4): x = -X + i * X / 2; k.box("Stealth", x - .035, x + .035, -Y, Y, -.16, 0, skip="t")
    for i in range(1, 5): y = -Y + i * 2 * Y / 5; k.box("Stealth", -X, X, y - .03, y + .03, -.13, 0, skip="t")
    k.done("SkyFrame", dist=.4, ao=.35)

def Couch():
    """2.4 m, buttoned, seen better days."""
    reset(); seat = [box((s * .56, -.10, .36), (1.08, .80, .20), bevel=.055) for s in (1, -1)]; back = [box((s * .56, .33, .70), (1.10, .24, .62), (-10, 0, 0), .07) for s in (1, -1)]
    arm = [box((s * 1.18, -.04, .42), (.20, .92, .52), bevel=.07) for s in (1, -1)] + [cyl((s * 1.18, -.50, .66), (s * 1.18, .40, .66), .115, seg=16, bevel=.03) for s in (1, -1)]; base = [box((0, 0, .19), (2.3, .86, .16), bevel=.02)]
    btn = [ball((s * .56 + x, .205 - .035 * (z > .7), z), (.018, .012, .018), sub=1) for s in (1, -1) for x in (-.3, 0, .3) for z in (.62, .84)]
    cush = [box((-.72, .12, .60), (.42, .14, .40), (-24, 8, 14), .06)]
    done("Couch", [join(seat + back + arm + base, "Paint_Cloth"), join(btn, "Stealth_Buttons"), join([cyl((x, y, 0), (x, y, .12), .022, .03, 10) for x in (-1.0, 1.0) for y in (-.34, .34)], "Wood_Feet"), join(cush, "Belly_Cushion")], {"Paint_Cloth": speck(.18, 4)}, ao=.6, dist=.25, sharp=False)

def CinemaSeat():
    """Folding seat, red, with a cup holder. Its feet at z = 0."""
    reset(); cloth = [box((0, -.06, .42), (.52, .50, .13), (6, 0, 0), .05), box((0, .24, .78), (.54, .12, .70), (-12, 0, 0), .055)]
    arm = [box((s * .32, -.02, .40), (.055, .40, .80), bevel=.012) for s in (1, -1)]; top = [box((s * .32, -.06, .815), (.085, .46, .04), bevel=.014) for s in (1, -1)]
    done("CinemaSeat", [join(cloth, "Red_Cloth"), join(arm, "Stealth_Sides"), join(top + [ring((.32, -.24, .84), .040, .009, a=14, b=5)], "Wood_Arms"), join([box((0, .315, .78), (.50, .02, .66), (-12, 0, 0), .006)], "Black_Back")], ao=.55, dist=.2)

def ShopDesk():
    """A till, a counter with a glass front, bags underneath. 3 m."""
    reset(); body = [box((0, .06, .48), (3.0, .56, .90), bevel=.015)]; _cut(body[0], box((0, -.24, .60), (2.7, .3, .5), bevel=0)); top = [box((0, 0, .965), (3.1, .74, .05), bevel=.014)]
    glass = [box((0, -.215, .60), (2.7, .012, .5), bevel=0)]; shelf = [box((0, -.08, .60), (2.7, .24, .014), bevel=0)]; rng = random.Random(8); bits = {}
    for i in range(16): m = rng.choice(["Gold", "Red", "Blue", "White", "Metal"]); bits.setdefault(m, []).append(box((-1.25 + (i % 8) * .355, -.10, (.37 if i < 8 else .625) + .04), (rng.uniform(.08, .2), .12, rng.uniform(.05, .12)), (0, 0, rng.uniform(-20, 20)), .01))
    till = [box((.95, .02, 1.05), (.40, .40, .12), bevel=.015), box((.95, .10, 1.20), (.36, .18, .2), (18, 0, 0), .015), box((.95, .16, 1.42), (.22, .03, .13), bevel=.006), cyl((.95, .16, 1.25), (.95, .16, 1.38), .015, seg=8)]
    keys = [box((.83 + (i % 5) * .06, -.012 + (i // 5) * -.013, 1.165 + (i // 5) * .042), (.045, .03, .012), (18 + 90, 0, 0), 0) for i in range(15)]; drawer = [box((.95, -.30, 1.03), (.34, .24, .03), bevel=.004)]
    done("ShopDesk", [join(body, "Desk_Body"), join(top, "Stealth_Top"), join(glass, "Glass_Front"), join(shelf + drawer, "Metal_Shelf"), join(till, "Black_Till"), join(keys, "White_Keys")] + [join(v, m + "_Goods") for m, v in bits.items()], ao=.5, dist=.25)


if __name__ == "__main__":
    names = sys.argv[1:] or [n for n, f in list(globals().items()) if callable(f) and n[0].isupper() and getattr(f, "__module__", "") == "__main__"]
    for n in names:
        if n != "V": globals()[n]()

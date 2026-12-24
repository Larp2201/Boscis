"""What the older maps are furnished with: the mall's columns, shopfronts, escalators, machines...
Run: python3 tools/blender/make_places.py [Name ...]   (pip install bpy)
Front = -Y (Unity's +Z), standing on z = 0."""
import os, sys, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
from kit import _only
from make_props import cyl, lathe, crisp, speck, done, _slab, _cut, _bev
from make_glasgow import Kit
from make_town import mesh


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


# ---------------------------------------------------------------- the castle
def _merlon(k, x, y, z, w=1.3, d=1.2, h=.95):
    k.box("Limestone", x - w / 2, x + w / 2, y - d / 2, y + d / 2, z, z + h, skip="tu"); k.box("Limestone", x - w / 2 - .06, x + w / 2 + .06, y - d / 2 - .06, y + d / 2 + .06, z + h, z + h + .08, skip="t")
    a = [(x - w / 2 - .06, y - d / 2 - .06), (x + w / 2 + .06, y - d / 2 - .06), (x + w / 2 + .06, y + d / 2 + .06), (x - w / 2 - .06, y + d / 2 + .06)]; t = z + h + .08
    k.face("Limestone", (*a[0], t), (*a[1], t), (x + w / 2, y, t + .16), (x - w / 2, y, t + .16)); k.face("Limestone", (*a[2], t), (*a[3], t), (x - w / 2, y, t + .16), (x + w / 2, y, t + .16)); k.face("Limestone", (*a[1], t), (*a[2], t), (x + w / 2, y, t + .16)); k.face("Limestone", (*a[3], t), (*a[0], t), (x - w / 2, y, t + .16))

def CastleWall():
    """11 m of curtain wall, 4.7 m to the walk and merlons on top. Its middle runs over y = 0."""
    reset(); k = Kit(); X = 5.5
    prof = [(1.05, 0), (.62, .95), (.60, 3.55), (.70, 3.60), (.70, 3.74), (.60, 3.80)]
    for t in (0, 180):
        k.at(turn=t); k.run("Limestone", prof, -X, X, ends=False)
        for i in range(11): x = -5 + i; k.box("Limestone", x - .16, x + .16, -.82, -.60, 4.02, 4.36, skip="bt"); k.face("Limestone", (x - .16, -.60, 3.80), (x + .16, -.60, 3.80), (x + .16, -.82, 4.02), (x - .16, -.82, 4.02))
        k.wall("Limestone", -X, X, 3.80, 4.36, -.60); k.box("Limestone", -X, X, -.84, -.5, 4.36, 4.86, skip="blr"); k.box("Limestone", -X, X, -.88, -.5, 4.80, 4.90, skip="blr")
        for x in (-2.75, 2.75): k.box("Black", x - .06, x + .06, -.625, -.60, 1.75, 2.95); k.box("Black", x - .26, x + .26, -.623, -.60, 2.32, 2.44); [k.box("Limestone", x + a, x + b, -.68, -.60, 1.55, 3.1) for a, b in ((-.40, -.27), (.27, .40))]; k.box("Limestone", x - .44, x + .44, -.70, -.60, 3.1, 3.24)
    k.at(); k.face("Limestone", (-X, -.5, 4.7), (X, -.5, 4.7), (X, .5, 4.7), (-X, .5, 4.7)); [k.wall("Limestone", -X, X, 4.7, 4.86, y) for y in ()]
    for x in (-4.4, -2.2, 0, 2.2, 4.4): _merlon(k, x, -.67, 4.88, 1.25, .36); _merlon(k, x, .67, 4.88, 1.25, .36)
    k.done("CastleWall", dist=.8, ao=.5)

def CastleTower():
    """A round tower: 2.4 m at the shaft, a parapet on corbels, a slate roof and a gold ball. 14 m."""
    reset(); n = 28
    shaft = lathe([(2.9, 0), (2.5, 1.0), (2.4, 1.1), (2.4, 4.2), (2.48, 4.25), (2.48, 4.42), (2.4, 4.48), (2.38, 6.5), (2.85, 7.0), (2.85, 7.6), (2.92, 7.63), (2.92, 7.75), (2.5, 7.75), (2.5, 7.2), (0, 7.2)], n)
    P = lambda a, r, z: (r * math.cos(a), r * math.sin(a), z)
    corb = [box(P(a, 2.62, 6.78), (.42, .24, .34), (0, 0, math.degrees(a)), 0) for a in [i * math.tau / 18 for i in range(18)]]
    mer = [box(P(a, 2.70, 8.12), (.36, .78, .76), (0, 0, math.degrees(a)), 0) for a in [i * math.tau / 11 for i in range(11)]] + [box(P(a, 2.70, 8.54), (.46, .88, .10), (0, 0, math.degrees(a)), 0) for a in [i * math.tau / 11 for i in range(11)]]
    drum = lathe([(1.9, 7.2), (1.9, 9.2), (2.05, 9.3)], n); roof = lathe([(2.45, 9.1), (2.35, 9.35), (1.55, 10.9), (.72, 12.7), (.10, 14.0), (0, 14.0)], n); under = lathe([(1.8, 9.25), (2.42, 9.12)], n)
    slits = []; trim = []
    for a in [math.radians(d) for d in (45, 135, 225, 315)]:
        for z, r in ((2.6, 2.40), (5.5, 2.38)): slits += [box(P(a, r, z), (.05, .13, 1.1), (0, 0, math.degrees(a)), 0)]; trim += [box(P(a, r, z + s * .66), (.14, .55, .16), (0, 0, math.degrees(a)), 0) for s in (1, -1)] + [box(P(a + s * .10, r, z), (.12, .14, 1.2), (0, 0, math.degrees(a)), 0) for s in (1, -1)]
        slits.append(box(P(a, 1.9, 8.4), (.05, .5, .9), (0, 0, math.degrees(a)), 0))
    done("CastleTower", [crisp(join([shaft, drum, under] + corb + mer + trim, "Limestone_Stone"), 34), join([roof], "Slate_Roof"), join(slits, "NightGlow_Slits"), join([ball((0, 0, 14.12), .20, sub=2), cyl((0, 0, 14.1), (0, 0, 15.6), .03, seg=8)], "Gold_Ball"), join([_slab([(0, 15.5), (1.25, 15.2), (0, 14.85)], .02)], "Red_Pennant")], {"Limestone_Stone": speck(.16, 1.2)}, ao=.5, dist=1.0, sharp=False)

def CastleGate():
    """The way out, and it's shut: two half-round towers, an arch, a portcullis. 8.4 m wide, stands against the wall (its back at y = 0.4)."""
    reset(); k = Kit(); n = 9; W, SP, r = 1.7, 2.3, 1.7; F = -1.3; arc = [(-W, 0), (-W, SP)] + [(-r * math.cos(t), SP + 1.35 * r * math.sin(t)) for t in [i * math.pi / 14 for i in range(1, 14)]] + [(W, SP), (W, 0)]
    # The face round the arch: strips from the arch out to the edge.
    top, side = 6.4, 2.3; out = lambda x, z: (max(-side, min(side, x * 3)), top) if z > SP else (math.copysign(side, x), z)
    for (a, b), (c, d) in zip(arc, arc[1:]):
        (A, B), (C, D) = out(a, b), out(c, d)
        if (b <= SP) != (d <= SP): 
            m = (math.copysign(side, a + c), SP); k.face("Limestone", (a, F, b), (c, F, d), (C, F, D), (math.copysign(side, a + c), F, top), (m[0], F, m[1])) if a < 0 else k.face("Limestone", (a, F, b), (c, F, d), (m[0], F, m[1]), (math.copysign(side, a + c), F, top), (A, F, B))
        else: k.face("Limestone", (a, F, b), (c, F, d), (C, F, D), (A, F, B))
        k.face("Limestone", (a, F, b), (a, F + .9, b), (c, F + .9, d), (c, F, d))
        for r0, r1, y in ((1.0, 1.16, F - .09),):
            p = lambda x, z, q: (x * q, z if z <= SP else SP + (z - SP) * (q * .98)); (x0, z0), (x1, z1), (x2, z2), (x3, z3) = p(a, b, r0), p(c, d, r0), p(c, d, r1), p(a, b, r1); k.face("RedSandstone", (x0, y, z0), (x1, y, z1), (x2, y, z2), (x3, y, z3)); k.face("RedSandstone", (x3, y, z3), (x2, y, z2), (x2, F, z2), (x3, F, z3)); k.face("RedSandstone", (x1, y, z1), (x0, y, z0), (x0, F, z0), (x1, F, z1))
    k.box("Wood", -W, W, F + .82, F + .9, 0, 4.7); [k.box("Black", -W + i * .34, -W + i * .34 + .012, F + .812, F + .82, 0, 4.7) for i in range(1, 10)]
    for z in (.7, 2.0, 3.2): k.box("Gunmetal", -W, W, F + .78, F + .82, z, z + .14)
    for i in range(8): x = -1.5 + i * .43; k.box("Gunmetal", x - .035, x + .035, F + .42, F + .49, 1.5, 4.6, skip=""); k.face("Gunmetal", (x - .035, F + .42, 1.5), (x, F + .455, 1.28), (x + .035, F + .42, 1.5)); k.face("Gunmetal", (x + .035, F + .49, 1.5), (x, F + .455, 1.28), (x - .035, F + .49, 1.5))
    for z in (1.8, 2.5, 3.2, 3.9): k.box("Gunmetal", -W, W, F + .40, F + .44, z, z + .07, skip="")
    k.box("Limestone", -side, side, F - .16, .4, top, top + .7, skip=""); k.run("RedSandstone", [(0, 0), (.1, .05), (.1, .16), (0, .2)], -side, side) if False else None
    for x in (-1.5, 0, 1.5): _merlon(k, x, F + .1, top + .7, 1.0, .5)
    k.box("White", -.72, .72, F - .06, F, 4.95, 6.2); k.box("Gold", -.8, .8, F - .05, F, 4.87, 6.28)
    tow = [];
    for s in (1, -1):
        t = lathe([(1.55, 0), (1.30, .9), (1.25, 1.0), (1.25, 4.3), (1.33, 4.35), (1.33, 4.5), (1.25, 4.56), (1.25, 6.6), (1.6, 7.0), (1.6, 7.7), (1.35, 7.7), (1.35, 7.3), (0, 7.3)], 20); tow.append(put(t, s * 3.05, -.75, 0))
        tow += [put(box((1.48 * math.cos(a), 1.48 * math.sin(a), 8.0), (.3, .52, .62), (0, 0, math.degrees(a)), .015), s * 3.05, -.75) for a in [i * math.tau / 8 for i in range(8)]]
    slit = [box((s * 3.05, -2.0, z), (.12, .05, 1.0), bevel=0) for s in (1, -1) for z in (2.7, 5.6)]
    knight = fuse([ball((0, F - .10, 5.42), (.20, .05, .26)), ball((-.12, F - .10, 5.70), (.24, .05, .13), rot=(0, 20, 0)), ball((.06, F - .1, 5.66), (.17, .05, .20)), box((0, F - .10, 5.14), (.62, .09, .10), bevel=.02), ball((.10, F - .1, 5.88), (.05, .04, .08))], "Red_Knight", .012, 3, 700)
    k.done("CastleGate", dist=.8, ao=.5, extra={"Limestone_Towers": tow, "NightGlow_Slits": slit, "Red_Crest": [knight]})

def CastleBanner():
    """1.7 m wide, 3.6 long, hangs from its pole at z = 0; the back at y = 0."""
    reset(); k = Kit(); n = 10; w = .85
    y = lambda x, z: -.10 - .035 * math.sin(x * 5.5 + z * .8) - .012 * math.sin(x * 11)
    def strip(m, x0, x1, z0, z1, off=0, tail=False):
        for i in range(n):
            a, b = x0 + (x1 - x0) * i / n, x0 + (x1 - x0) * (i + 1) / n; lo = lambda x: z0 - (.55 * (1 - abs(x) / w) if tail else 0)
            for j in range(6): u, v = (lambda x, t: lo(x) + (z1 - lo(x)) * t), (j / 6, (j + 1) / 6); k.face(m, (a, y(a, u(a, v[0])) - off, u(a, v[0])), (b, y(b, u(b, v[0])) - off, u(b, v[0])), (b, y(b, u(b, v[1])) - off, u(b, v[1])), (a, y(a, u(a, v[1])) - off, u(a, v[1])))
    strip("Paint", -w, w, -3.0, 0, 0, True); strip("Gold", -w, -w + .09, -3.0, 0, .006); strip("Gold", w - .09, w, -3.0, 0, .006)
    for i in range(12): x = -w + .07 + i * (2 * w - .14) / 11; z = -3.0 - .55 * (1 - abs(x) / w); k.box("Gold", x - .022, x + .022, y(x, z) - .015, y(x, z) + .015, z - .14, z)
    crown = [box((0, -.165, -1.62), (.86, .03, .16), bevel=.008)] + [_slab([(-.165, -1.56), (-.165, -1.56), (-.15, -1.56)], .01) for _ in ()] + [box((x, -.165, -1.36 + .1 * (x == 0)), (.12, .028, .44), bevel=.01) for x in (-.36, 0, .36)] + [ball((x, -.165, -1.08 + .11 * (x == 0)), .075, sub=2) for x in (-.36, 0, .36)] + [box((x, -.165, -1.50), (.24, .028, .16), bevel=.01) for x in (-.18, .18)]
    k.done("CastleBanner", dist=.3, ao=.35, extra={"Gold_Crown": crown + [ball((s * 1.02, -.08, .03), .055, sub=2) for s in (1, -1)], "Wood_Pole": [cyl((-1.0, -.08, .03), (1.0, -.08, .03), .035, seg=10)], "Gunmetal_Hooks": [box((s * .7, -.04, .03), (.05, .09, .05), bevel=.005) for s in (1, -1)]})

def Brazier():
    """Iron basket on three legs, coals and a flame. 1.6 m to the rim."""
    reset(); legs = [tube([(.42 * math.cos(a), .42 * math.sin(a), 0), (.10 * math.cos(a), .10 * math.sin(a), .75), (.34 * math.cos(a), .34 * math.sin(a), 1.35)], [.028, .024, .026], 8) for a in (.5, .5 + math.tau / 3, .5 + 2 * math.tau / 3)]
    rings = [ring((0, 0, .75), .115, .022, a=16, b=6), ring((0, 0, 1.18), .30, .02, a=24, b=6), ring((0, 0, 1.60), .42, .028, a=28, b=6)]; ribs = [tube([(.10 * math.cos(a), .10 * math.sin(a), 1.02), (.30 * math.cos(a), .30 * math.sin(a), 1.18), (.42 * math.cos(a), .42 * math.sin(a), 1.60), (.47 * math.cos(a), .47 * math.sin(a), 1.72)], [.016, .016, .016, .006], 6) for a in [i * math.tau / 10 for i in range(10)]]
    pan = lathe([(0, 1.0), (.14, 1.02), (.30, 1.18), (.34, 1.30)], 20); rng = random.Random(4); coal = [ball((r * math.cos(a), r * math.sin(a), 1.36 + rng.uniform(0, .1)), (rng.uniform(.06, .11),) * 3, sub=1) for a, r in [(rng.uniform(0, 6.28), rng.uniform(0, .28)) for _ in range(18)]]
    fl = lambda x, y, h, r: tube([(x, y, 1.42), (x * 1.1, y * 1.1, 1.42 + h * .35), (x * .7 + .03, y * .7, 1.42 + h * .7), (x * .5 - .02, y * .5 + .02, 1.42 + h)], [r, r * 1.15, r * .6, .004], 8)
    done("Brazier", [join(legs + rings + ribs + [pan], "Gunmetal_Iron"), join(coal, "Ember_Coals"), join([fl(.10, .05, .62, .11), fl(-.12, .06, .5, .10), fl(.0, -.12, .55, .10)], "Flame_Fire"), join([fl(0, 0, .5, .10)], "FlameCore_Fire")], ao=.4, dist=.3, sharp=False)

# ---------------------------------------------------------------- the saloon
def _turned(r, h, n=12):
    """A turned post: feet, vase, neck."""
    return lathe([(0, 0), (r, 0), (r, h * .14), (r * .62, h * .17), (r * .95, h * .26), (r * 1.02, h * .34), (r * .55, h * .50), (r * .40, h * .66), (r * .62, h * .74), (r * .40, h * .79), (r, h * .84), (r, h), (0, h)], n)

def Baluster():
    reset(); done("Baluster", [join([_turned(.045, .86, 7)], "Leather_Post")], ao=.3, dist=.2)

def SaloonPost():
    """What holds up the balcony, 4.2 m."""
    reset(); done("SaloonPost", [join([box((0, 0, .32), (.36, .36, .64), bevel=.02), box((0, 0, .67), (.42, .42, .06), bevel=.012), lathe([(.15, .7), (.16, .76), (.12, .84), (.15, 1.1), (.14, 2.6), (.11, 3.1), (.15, 3.2), (.11, 3.28), (.11, 3.4)], 18), box((0, 0, 3.72), (.24, .24, .7), bevel=.015), box((0, 0, 4.12), (.40, .40, .16), bevel=.015)]
        + [put(_slab([(-.12, 4.04), (-.72, 4.04), (-.72, 3.95), (-.46, 3.86), (-.30, 3.68), (-.20, 3.42), (-.12, 3.38)], .06), turn=a) for a in (0, 90, 180, 270)], "Leather_Post")], ao=.5, dist=.4)

def SaloonDoors():
    """Two louvred wings on springs: 2.1 m wide, from 0.45 to 1.95 m."""
    reset(); wood = []
    for s in (1, -1):
        c = s * .54; top = _slab([(0, 0)] * 0 or [(-.5, 1.62), (-.5, 1.80), (-.25, 1.92), (0, 1.86), (.25, 1.92), (.5, 1.80), (.5, 1.62)], .05); top.data.transform(Matrix.Translation(V((c, 0, 0))) @ Matrix.Rotation(math.radians(90), 4, "Z"))
        wood += [top] + [box((c + e * .455, 0, 1.12), (.09, .05, 1.02), bevel=.008) for e in (1, -1)] + [box((c, 0, z), (.84, .05, h), bevel=.008) for z, h in ((.54, .16), (1.14, .09))] + [box((c, 0, z), (.82, .012, .07), (38, 0, 0), 0) for z in [.66 + i * .062 for i in range(7)] + [1.22 + i * .062 for i in range(7)]]
    iron = [box((s * 1.06, 0, z), (.05, .07, .14), bevel=.006) for s in (1, -1) for z in (.62, 1.68)] + [cyl((s * 1.06, -.03, z - .1), (s * 1.06, -.03, z + .1), .018, seg=8) for s in (1, -1) for z in (.62, 1.68)]
    done("SaloonDoors", [join(wood, "Red_Wings"), join(iron, "OldGold_Hinges")], ao=.5, dist=.12)

def BackBar():
    """What's behind the bar: 9.6 m of carved wood, three mirrors, shelves at 1.30, 2.05 and 2.80. The back at y = 0."""
    reset(); k = Kit(); W = "Leather"
    k.box(W, -4.8, 4.8, -.52, 0, 0, 1.0); k.box("Wood", -4.88, 4.88, -.58, 0, 1.0, 1.06)
    for i in range(8): x = -4.2 + i * 1.2; k.box("Wood", x - .48, x + .48, -.54, -.52, .14, .88); k.box(W, x - .38, x + .38, -.553, -.54, .24, .78); k.box("OldGold", x - .03, x + .03, -.575, -.553, .56, .62)
    k.box(W, -4.8, 4.8, -.06, 0, 1.06, 3.5)
    for x in (-3.1, 0, 3.1): k.wall("ShopTile", x - 1.35, x + 1.35, 1.12, 3.35, -.065); [k.box("OldGold", x + a, x + b, -.09, -.06, 1.08, 3.4) for a, b in ((-1.41, -1.35), (1.35, 1.41))]; k.box("OldGold", x - 1.41, x + 1.41, -.09, -.06, 3.34, 3.4)
    for z in (1.27, 2.02, 2.77): k.box("Wood", -4.6, 4.6, -.40, 0, z, z + .035, skip="b")
    k.run(W, [(.0, 3.44), (.42, 3.5), (.42, 3.62), (.50, 3.68), (.56, 3.80), (.56, 3.88), (0, 3.90)], -4.7, 4.7)
    post = [put(_turned(.09, 2.42, 14), x, -.36, 1.06) for x in (-4.62, -1.55, 1.55, 4.62)]
    crest = [_slab([(-.10, 3.88)] * 0 or [(-1.6, 3.88), (-1.5, 4.0), (-1.1, 4.04), (-.8, 4.3), (-.35, 4.36), (0, 4.62), (.35, 4.36), (.8, 4.3), (1.1, 4.04), (1.5, 4.0), (1.6, 3.88)], .10)]; crest[0].data.transform(Matrix.Translation(V((0, -.3, 0))) @ Matrix.Rotation(math.radians(90), 4, "Z"))
    horn = [tube([(s * .10, -.42, 4.16), (s * .42, -.46, 4.14), (s * .72, -.50, 4.30), (s * .80, -.52, 4.52)], [.05, .045, .03, .006], 10) for s in (1, -1)]; skull = [ball((0, -.44, 4.10), (.13, .09, .15)), ball((0, -.47, 3.94), (.075, .07, .11))]
    k.done("BackBar", dist=.4, ao=.5, extra={"Leather_Turned": post + crest, "Bone_Horns": horn + skull, "Black_Eyes": [ball((s * .06, -.52, 4.12), .028, sub=1) for s in (1, -1)]})

def BarFront():
    """The bar: 12 m, 1.05 high, panels, a brass rail for your feet. Its front at y = -0.4."""
    reset(); k = Kit(); W = "Leather"
    k.box("Wood", -6, 6, -.34, .4, 0, 1.02, skip=""); k.box(W, -6.02, 6.02, -.37, -.34, 0, .16); k.box(W, -6.02, 6.02, -.37, -.34, .84, .98)
    for i in range(11): x = -6 + i * 1.2; k.box(W, max(-6.02, x - .07), min(6.02, x + .07), -.385, -.34, .0, .98)
    for i in range(10): x = -5.4 + i * 1.2; k.box(W, x - .36, x + .36, -.365, -.34, .27, .73); k.box("Wood", x - .28, x + .28, -.375, -.365, .34, .66)
    k.run(W, [(.36, .98), (.44, 1.02), (.47, 1.05), (.47, 1.09), (.44, 1.11)], -6.1, 6.1, ends=False); k.box(W, -6.1, 6.1, -.44, .5, 1.03, 1.11, skip="f")
    rail = [cyl((-6, -.58, .20), (6, -.58, .20), .028, seg=10)] + [tube([(x, -.36, .20), (x, -.58, .20)], [.022, .022], 8) for x in [-5.7 + i * 1.9 for i in range(7)]] + [ball((s * 6.0, -.58, .20), .045, sub=2) for s in (1, -1)]
    taps = [lathe([(0, 1.11), (.10, 1.11), (.10, 1.14), (.045, 1.17), (.045, 1.52), (.07, 1.56), (.05, 1.62), (0, 1.64)], 14)]; [put(t, 2.2, .1) for t in taps]; taps += [cyl((2.2 + s * .10, .0, 1.44), (2.2 + s * .10, -.14, 1.42), .014, seg=8) for s in (1, -1)] + [box((2.2, 0.05, 1.44), (.26, .05, .05), bevel=.01)]
    k.done("BarFront", dist=.3, ao=.5, extra={"OldGold_Rail": rail + taps, "White_Towel": [box((-3.6, -.475, .90), (.34, .02, .42), bevel=.006), box((-3.6, -.28, 1.12), (.34, .40, .016), bevel=.004)]})

def WheelLamp():
    """A wagon wheel with eight oil lamps, 3.4 m; hangs from z = 0, the wheel is at -4.2 m."""
    reset(); Z = -4.2; wood = [ring((0, 0, Z), 1.55, .075, a=48, b=8), lathe([(.0, Z - .16), (.17, Z - .14), (.21, Z), (.17, Z + .14), (0, Z + .16)], 18)]; wood += [tube([(.18 * math.cos(a), .18 * math.sin(a), Z), (.8 * math.cos(a), .8 * math.sin(a), Z), (1.5 * math.cos(a), 1.5 * math.sin(a), Z)], [.045, .032, .042], 8) for a in [i * math.tau / 12 for i in range(12)]]
    iron = [ring((0, 0, Z), 1.64, .022, a=48, b=6)] + [tube([(1.5 * math.cos(a), 1.5 * math.sin(a), Z + .05), (0, 0, Z + 1.7)], [.014, .014], 6) for a in [i * math.tau / 4 + .4 for i in range(4)]] + [cyl((0, 0, Z + 1.65), (0, 0, 0), .02, seg=8), ring((0, 0, Z + 1.7), .07, .018, (90, 0, 0), 14, 6)]
    base, glass, fl = [], [], []
    for a in [i * math.tau / 8 + .2 for i in range(8)]:
        x, y = 1.55 * math.cos(a), 1.55 * math.sin(a); base.append(put(lathe([(0, .06), (.05, .06), (.085, .10), (.08, .16), (.035, .19), (.045, .22), (0, .22)], 12), x, y, Z)); glass.append(put(lathe([(.036, .22), (.062, .30), (.045, .40), (.03, .50)], 12), x, y, Z)); fl.append(put(ball((0, 0, .31), (.022, .022, .055), sub=2), x, y, Z))
    done("WheelLamp", [join(wood, "Leather_Wheel"), join(iron, "Gunmetal_Iron"), join(base, "OldGold_Lamps"), join(glass, "Glass_Chimneys"), join(fl, "FlameCore_Flames")], ao=.3, dist=.2, sharp=False)

def WallLamp():
    """An oil lamp on the wall (the wall is at y = 0), with a tin reflector. It hangs at z = 0."""
    reset(); done("WallLamp", [join([cyl((0, -.01, .12), (0, -.03, .12), .15, seg=22, bevel=.004)], "Metal_Tin"), join([box((0, -.03, -.06), (.05, .05, .22), bevel=.01), tube([(0, -.03, -.12), (0, -.14, -.10), (0, -.17, -.04)], [.014] * 3, 8), put(lathe([(0, -.05), (.05, -.04), (.075, .0), (.06, .05), (.03, .06), (.038, .085), (0, .085)], 14), 0, -.17)], "OldGold_Arm"), join([put(lathe([(.03, .085), (.055, .15), (.036, .24), (.027, .32)], 14), 0, -.17)], "Glass_Chimney"), join([ball((0, -.17, .15), (.02, .02, .05), sub=2)], "FlameCore_Flame")], ao=.3, dist=.15, sharp=False)

def Wainscot():
    """3 m of panelling, 1.15 high. The wall's at y = 0."""
    reset(); k = Kit(); W = "Leather"; k.box(W, -1.5, 1.5, -.03, 0, 0, 1.08, skip="blr"); k.box("Wood", -1.5, 1.5, -.055, 0, 0, .14, skip="blr"); k.run("Wood", [(.03, 1.04), (.06, 1.07), (.075, 1.12), (.0, 1.15)], -1.5, 1.5, ends=False)
    for i in range(5):
        x = -1.2 + i * .6; [k.face("Wood", *q) for q in [((x - .24, -.031, .2), (x + .24, -.031, .2), (x + .19, -.05, .25), (x - .19, -.05, .25)), ((x + .24, -.031, .2), (x + .24, -.031, .98), (x + .19, -.05, .93), (x + .19, -.05, .25)), ((x + .24, -.031, .98), (x - .24, -.031, .98), (x - .19, -.05, .93), (x + .19, -.05, .93)), ((x - .24, -.031, .98), (x - .24, -.031, .2), (x - .19, -.05, .25), (x - .19, -.05, .93)), ((x - .19, -.05, .25), (x + .19, -.05, .25), (x + .19, -.05, .93), (x - .19, -.05, .93))]]
    k.done("Wainscot", dist=.12, ao=.4)

def WestWindow():
    """Round a hole of 2.0 x 1.4 (from 1.0 to 2.4 m): a frame, a sill, a little roof, shutters. The wall's face at y = 0."""
    reset(); k = Kit(); P = "White"
    for s in (1, -1): a, b = sorted((s * .98, s * 1.13)); k.box(P, a, b, -.07, .02, 1.0, 2.42)
    k.box(P, -1.2, 1.2, -.16, .02, .88, 1.0, skip="b"); k.run(P, [(.07, 2.42), (.07, 2.60), (.12, 2.64), (.20, 2.70), (.20, 2.76), (0, 2.80)], -1.13, 1.13); k.box(P, -.03, .03, -.03, .02, 1.0, 2.42); k.box(P, -.98, .98, -.03, .02, 1.70, 1.76)
    for s in (1, -1):
        a, b = sorted((s * 1.16, s * 1.80)); k.box("Paint", a, b, -.05, .0, .98, 2.44); c = (a + b) / 2
        for i in range(18): z = 1.08 + i * .072; k.face("Paint", (c - .24, -.052, z), (c + .24, -.052, z), (c + .24, -.075, z + .05), (c - .24, -.075, z + .05)); k.face("Paint", (c - .24, -.075, z + .05), (c + .24, -.075, z + .05), (c + .24, -.052, z + .055), (c - .24, -.052, z + .055))
    k.done("WestWindow", dist=.2, ao=.4)

def WestTop():
    """The top of a front that's bigger than the house: 9.4 m wide, stands on z = 0 and is 2.4 high. The wall's face at y = 0."""
    reset(); k = Kit(); P = "White"
    k.run(P, [(0, -.06), (.08, -.02), (.08, .10), (0, .14)], -4.65, 4.65); k.run(P, [(0, 1.66), (.06, 1.70), (.06, 1.82), (.20, 1.94), (.30, 2.02), (.30, 2.12), (0, 2.18)], -4.65, 4.65)
    for i in range(9): x = -4.4 + i * 1.1; k.box(P, x - .07, x + .07, -.22, 0, 1.62, 1.96); k.box(P, x - .07, x + .07, -.13, 0, 1.44, 1.62)
    for s in (1, -1): a, b = sorted((s * 4.45, s * 4.68)); k.box(P, a, b, -.07, .3, -3.2, 1.70)
    n = 12; R = 1.5; pts = [(R * math.cos(math.pi - math.pi * i / n), 2.12 + .62 * math.sin(math.pi * i / n)) for i in range(n + 1)]
    k.face(P, *[(x, -.16, z) for x, z in reversed(pts)][::1]); k.face(P, *[(x, .12, z) for x, z in pts])
    for (a, b), (c, d) in zip(pts, pts[1:]): k.face("Paint", (a, -.24, b), (c, -.24, d), (c, .14, d), (a, .14, b)); k.face("Paint", (a, -.24, b - .08), (c, -.24, d - .08), (c, -.24, d), (a, -.24, b)); k.face("Paint", (c, -.24, d - .08), (a, -.24, b - .08), (a, -.16, b - .08), (c, -.16, d - .08))
    k.done("WestTop", dist=.4, ao=.4)

def Wagon():
    """A covered wagon with nobody on it. 4.2 m, the horses are gone too."""
    reset(); wood = [box((0, 0, .98), (1.5, 3.2, .10), bevel=.01)] + [box((s * .76, 0, 1.24), (.06, 3.2, .44), (0, s * 8, 0), .01) for s in (1, -1)] + [box((0, s * 1.6, 1.22), (1.5, .06, .42), bevel=.01) for s in (1, -1)] + [box((0, -1.75, 1.45), (1.2, .34, .05), bevel=.01), box((0, 1.1, .72), (.14, .14, .4), bevel=.01), box((0, -1.1, .66), (.14, .14, .5), bevel=.01), cyl((-.95, 1.1, .60), (.95, 1.1, .60), .05, seg=10), cyl((-.95, -1.1, .48), (.95, -1.1, .48), .05, seg=10), tube([(0, -1.1, .5), (0, -2.4, .38), (0, -3.5, .12)], [.05, .045, .035], 8)]
    iron = []
    for s in (1, -1):
        for y, r in ((1.1, .60), (-1.1, .48)):
            wood += [ring((s * .92, y, r), r - .05, .045, (0, 90, 0), 28, 6), cyl((s * .84, y, r), (s * 1.02, y, r), .09, seg=12)] + [cyl((s * .92, y + .08 * math.cos(a), r + .08 * math.sin(a)), (s * .92, y + (r - .06) * math.cos(a), r + (r - .06) * math.sin(a)), .022, seg=6) for a in [i * math.tau / 10 for i in range(10)]]; iron.append(ring((s * .92, y, r), r - .005, .016, (0, 90, 0), 28, 5))
    k = Kit(); prof = [(.80, 1.42), (.84, 1.80), (.74, 2.18), (.48, 2.46), (0, 2.56), (-.48, 2.46), (-.74, 2.18), (-.84, 1.80), (-.80, 1.42)]; ys = [-1.75, -1.2, -.6, 0, .6, 1.2, 1.7]
    for i, (a, b) in enumerate(zip(ys, ys[1:])):
        f = lambda j: 1.0 if j % 1 == 0 else .97
        m = (a + b) / 2
        for y0, y1, s0, s1 in ((a, m, 1.03, .96), (m, b, .96, 1.03)):
            sc = lambda p, q: (p[0] * q, 1.42 + (p[1] - 1.42) * q)
            for p, q in zip(prof, prof[1:]): A, B, C, D = sc(p, s0), sc(q, s0), sc(q, s1), sc(p, s1); k.face("Sail", (A[0], y0, A[1]), (D[0], y1, D[1]), (C[0], y1, C[1]), (B[0], y0, B[1])); k.face("Sail", (B[0] * .98, y0, B[1] - .02), (C[0] * .98, y1, C[1] - .02), (D[0] * .98, y1, D[1] - .02), (A[0] * .98, y0, A[1] - .02))
    k.done("Wagon", dist=.4, ao=.5, extra={"Plank_Wood": wood, "Gunmetal_Iron": iron})

def Cactus():
    """2.6 m, ribbed, two arms."""
    reset(); n = 11
    def rib(path, rad, seg=44):
        vs, fs = [], []; P = [V(p) for p in path]
        for i, p in enumerate(P):
            d = (P[min(i + 1, len(P) - 1)] - P[max(i - 1, 0)]).normalized(); a = d.cross(V((0, 1, 0))).normalized() if abs(d.y) < .9 else V((1, 0, 0)); b = d.cross(a)
            for j in range(seg): t = math.tau * j / seg; r = rad[i] * (1 + .11 * math.cos(n * t)); vs.append(tuple(p + a * r * math.cos(t) + b * r * math.sin(t)))
        for i in range(len(P) - 1):
            for j in range(seg): fs.append((i * seg + j, i * seg + (j + 1) % seg, (i + 1) * seg + (j + 1) % seg, (i + 1) * seg + j))
        fs.append(tuple(range((len(P) - 1) * seg, len(P) * seg))); return mesh("c", vs, fs)
    seg = 33
    body = [rib([(0, 0, 0), (0, 0, .3), (.01, 0, 1.2), (.02, 0, 2.1), (.02, 0, 2.42), (.02, 0, 2.55), (.02, 0, 2.60)], [.20, .235, .25, .23, .18, .10, .02], seg), rib([(-.18, 0, 1.15), (-.46, 0, 1.17), (-.62, 0, 1.30), (-.66, 0, 1.6), (-.66, 0, 1.95), (-.66, 0, 2.06), (-.66, 0, 2.10)], [.13, .14, .145, .145, .13, .07, .01], seg), rib([(.18, 0, .92), (.42, 0, .93), (.57, 0, 1.05), (.60, 0, 1.3), (.60, 0, 1.52), (.60, 0, 1.62), (.60, 0, 1.65)], [.12, .13, .135, .13, .12, .065, .01], seg)]
    fl = [ball((x, 0, z), (.05, .05, .04), sub=1) for x, z in ((.02, 2.62), (-.66, 2.12), (.60, 1.68))]; rng = random.Random(1)
    done("Cactus", [join(body, "Leaf_Body"), join(fl, "Pink_Flowers")], ao=.4, dist=.3, sharp=False)


if __name__ == "__main__":
    names = sys.argv[1:] or [n for n, f in list(globals().items()) if callable(f) and n[0].isupper() and getattr(f, "__module__", "") == "__main__"]
    for n in names:
        if n != "V": globals()[n]()

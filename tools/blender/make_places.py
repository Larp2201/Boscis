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

# ------------------------------------------------- the parking lot, the motel, the diner
def GasPump():
    """An old pump, 2 m: its islands's long side along Y, a hose on each side."""
    reset(); bod = [box((0, 0, .80), (.62, .96, 1.24), bevel=.05), box((0, 0, 1.70), (.66, 1.0, .56), bevel=.09)]; base = [box((0, 0, .10), (.70, 1.04, .20), bevel=.02), box((0, 0, 1.42), (.68, 1.02, .05), bevel=.012)]
    face = [box((s * .335, 0, 1.70), (.02, .76, .38), bevel=.01) for s in (1, -1)]; num = [box((s * .348, y, z), (.008, w, .06), bevel=0) for s in (1, -1) for z, ws in ((1.78, (.10, .10, .10, .10)), (1.63, (.10, .10, .10))) for y, w in [(-.2 + i * .13, w) for i, w in enumerate(ws)]]
    pan = [box((s * .315, 0, .86), (.02, .74, .80), bevel=.01) for s in (1, -1)]; globe = [ball((0, 0, 2.14), (.10, .26, .19)), cyl((0, 0, 1.96), (0, 0, 2.03), .11, seg=16)]
    hose = [tube([(s * .30, .46, 1.36), (s * .40, .60, 1.20), (s * .44, .62, .60), (s * .42, .50, .32), (s * .40, .30, .40), (s * .37, .22, .95)], [.022] * 6, 8) for s in (1, -1)]; noz = [box((s * .37, .20, 1.02), (.06, .08, .22), (18, 0, 0), .012) for s in (1, -1)] + [tube([(s * .37, .18, 1.12), (s * .38, .10, 1.20), (s * .38, .02, 1.18)], [.016, .015, .012], 8) for s in (1, -1)] + [box((s * .335, .20, 1.0), (.05, .16, .30), bevel=.02) for s in (1, -1)]
    done("GasPump", [join(bod, "Paint_Body"), join(base, "Metal_Trim"), join(face, "TankBack_Face"), join(num, "Light_Numbers"), join(pan, "White_Panel"), join(globe[:1], "NightGlow_Globe"), join(globe[1:], "Metal_Neck"), join(hose, "Rubber_Hose"), join(noz, "Gunmetal_Nozzle")], ao=.45, dist=.3)

def Dumpster():
    """3.4 m along Y, 1.5 high, 1.9 deep; one lid up."""
    reset(); side = [(-.95, .16), (-.95, 1.06), (-.70, 1.40), (.95, 1.50), (.95, .16)]; body = _slab([(0, 0)] * 0 or side, 1.66); body.data.transform(Matrix.Rotation(math.radians(90), 4, "Z")); _cut(body, box((.05, 0, 1.0), (1.66, 3.16, 1.4), bevel=0))
    rib = [box((x, y, .72), (.06, .10, .98), bevel=.01) for x in (-.97, .97) for y in (-1.4, -.5, .5, 1.4)] + [box((s * .96, 0, z), (.06, 3.4, .08), bevel=.01) for s in (1, -1) for z in (.24, 1.04)] + [box((0, s * 1.70, .90), (.9, .10, .22), bevel=.02) for s in (1, -1)]
    lid = [box((-.02, .84, 1.50), (1.96, 1.60, .05), (0, -3.5, 0), .015), box((1.12, -.84, 2.02), (.05, 1.60, 1.5), (0, 14, 0), .015)]; bag = [ball((-.2, -.7, 1.06), (.42, .46, .34)), ball((.36, -1.1, 1.10), (.36, .38, .32)), ball((.3, -.2, 1.02), (.34, .36, .3))]
    wh = [cyl((x, y - .04, .08), (x, y + .04, .08), .08, seg=12) for x in (-.8, .8) for y in (-1.4, 1.4)]
    done("Dumpster", [join([body] + rib, "Paint_Body"), join(lid, "Stealth_Lids"), join(bag, "Black_Bags"), join(wh, "Rubber_Wheels")], {"Paint_Body": speck(.3, 3)}, ao=.55, dist=.4)

def Jukebox():
    """1.55 m, still plugged in."""
    reset(); n = 14; arch = lambda w, h, r: [(-w, 0), (-w, h)] + [(-w * math.cos(math.pi * i / n), h + r * math.sin(math.pi * i / n)) for i in range(1, n)] + [(w, h), (w, 0)]
    def plate(w, h, r, y0, y1, z=0): o = _slab([(x, z + q) for x, q in arch(w, h, r)], (y1 - y0) / 2, -(y0 + y1) / 2); o.data.transform(Matrix.Rotation(math.radians(-90), 4, "Z")); return o
    body = plate(.46, 1.05, .48, -.26, .28); arcs = {}
    for w, m in ((.40, "NeonOrange"), (.345, "NeonPink"), (.29, "NeonPurple")): arcs[m] = [tube([(-w, -.275, .18), (-w, -.275, .6), (-w, -.275, 1.05)] + [(-w * math.cos(math.pi * i / 8), -.275, 1.05 + w * 1.02 * math.sin(math.pi * i / 8)) for i in range(1, 8)] + [(w, -.275, 1.05), (w, -.275, .6), (w, -.275, .18)], [.022] * 13, 8)]
    win = plate(.24, .30, .24, -.275, -.26, .78); grill = [box((0, -.27, .46), (.46, .02, .50), bevel=.01)]; bars = [box((x, -.285, .46), (.014, .02, .50), bevel=0) for x in [-.2 + i * .05 for i in range(9)]]
    keys = [box((-.19 + i * .054, -.30, .755), (.036, .04, .03), bevel=.004) for i in range(8)]; rec = [cyl((-.1 + i * .06, -.279, .98 + .03 * (i % 2)), (-.1 + i * .06, -.284, .98 + .03 * (i % 2)), .085, seg=20) for i in range(4)]
    done("Jukebox", [join([body], "Leather_Body"), join([win], "Light_Window"), join(grill, "RoyalRed_Cloth"), join(bars + [box((0, -.285, .74), (.50, .05, .035), bevel=.008), box((0, 0, .04), (.98, .60, .08), bevel=.015)], "Metal_Chrome"), join(keys, "White_Keys"), join(rec, "Black_Records")] + [join(v, m + "_Arc") for m, v in arcs.items()], ao=.4, dist=.3)

def DinerSeat():
    """A booth's bench: 2.8 m along X, sits facing -Y; buttons in the back, chrome round the edge."""
    reset(); red = [box((s * .69, -.02, .40), (1.36, .66, .18), bevel=.06) for s in (1, -1)] + [box((-1.2 + i * .30 + .15, .34, .84), (.295, .20, .78), (-6, 0, 0), .06) for i in range(8)]
    done("DinerSeat", [join(red, "Red_Vinyl"), join([box((0, .02, .16), (2.7, .60, .30), bevel=.01), box((0, .46, .62), (2.76, .05, 1.2), (-6, 0, 0), .01)], "White_Base"), join([box((0, .36, 1.24), (2.8, .24, .035), (-6, 0, 0), .012), box((0, -.36, .33), (2.76, .02, .035), bevel=.004), box((0, -.29, .06), (2.72, .02, .10), bevel=0)], "Metal_Chrome"), join([ball((-1.05 + i * .30, .215, .92), .016, sub=1) for i in range(8)], "Metal_Buttons")], ao=.5, dist=.3)

def SignArrow():
    """A big roadside arrow with bulbs, 5 m wide and 2.8 high, its middle at the origin; seen from -Y. The letters go in the box on the left."""
    reset(); arrow = [(-2.5, .95), (-2.5, -.95), (.9, -.95), (.9, -1.4), (2.5, .0), (.9, 1.4), (.9, .95)]
    def flat(p, w, y): o = _slab(p, w, y); o.data.transform(Matrix.Rotation(math.radians(-90), 4, "Z")); return o
    case = flat(arrow, .16, 0); inner = [flat([(-2.28, .73), (-2.28, -.73), (.75, -.73), (.75, .73)], .01, s * .165) for s in (1, -1)]
    bulbs = []; P = [V((x, 0, z)) for x, z in arrow]
    for a, b in zip(P, P[1:] + P[:1]):
        n = max(2, round((b - a).length / .30))
        for i in range(n): q = a.lerp(b, i / n) * .955; bulbs += [ball((q.x, s * .175, q.z), .04, sub=1) for s in (1, -1)]
    done("SignArrow", [join([case], "Paint_Case"), join(inner, "Stealth_Face"), join(bulbs, "Light_Bulbs")], ao=.3, dist=.3)

def MotelBed():
    """1.9 x 3.1 m, head at +Y. Made, once."""
    reset(); wood = [box((0, 1.50, .62), (1.96, .10, 1.24), bevel=.03), box((0, 1.44, .74), (1.6, .04, .66), bevel=.02), box((0, -.02, .20), (1.84, 3.0, .22), bevel=.02)] + [box((x, y, .06), (.10, .10, .12), bevel=.01) for x in (-.85, .85) for y in (-1.4, 1.3)]
    mat = [box((0, 0, .46), (1.86, 2.9, .30), bevel=.08)]; pil = [box((s * .45, 1.06, .70), (.70, .44, .18), (10, 0, s * 4), .08) for s in (1, -1)]
    k = Kit(); n = 14; hz = lambda x, y: .655 + .022 * math.sin(x * 6 + y * 3) * math.cos(y * 5) + .012 * math.sin(x * 14)
    for i in range(n):
        for j in range(n): x0, x1, y0, y1 = [a + b * t / n for a, b, t in ((-.97, 1.94, i), (-.97, 1.94, i + 1), (-1.52, 2.2, j), (-1.52, 2.2, j + 1))]; k.face("Paint", (x0, y0, hz(x0, y0)), (x1, y0, hz(x1, y0)), (x1, y1, hz(x1, y1)), (x0, y1, hz(x0, y1)))
    for s in (1, -1):
        for j in range(n): y0, y1 = -1.52 + 2.2 * j / n, -1.52 + 2.2 * (j + 1) / n; w = lambda y: .97 + .02 * math.sin(y * 9); q = [(s * .97, y0, hz(s * .97, y0)), (s * .97, y1, hz(s * .97, y1)), (s * w(y1), y1, .22), (s * w(y0), y0, .22)]; k.face("Paint", *(q[::-1] if s > 0 else q))
    for i in range(n): x0, x1 = -.97 + 1.94 * i / n, -.97 + 1.94 * (i + 1) / n; w = lambda x: -1.52 - .02 * math.sin(x * 9); k.face("Paint", (x0, w(x0), .22), (x1, w(x1), .22), (x1, -1.52, hz(x1, -1.52)), (x0, -1.52, hz(x0, -1.52)))
    k.done("MotelBed", dist=.3, ao=.45, extra={"Desk_Wood": wood, "White_Sheet": mat + pil})

def OldTv():
    """A telly with an aerial, 0.62 wide. The picture's only snow."""
    reset(); done("OldTv", [join([box((0, .04, .25), (.62, .46, .46), bevel=.03), box((0, .30, .25), (.44, .16, .34), bevel=.05)], "Desk_Case"), join([box((-.06, -.195, .26), (.44, .03, .36), bevel=.012)], "Black_Mask"), join([ball((-.06, -.185, .26), (.195, .045, .155))], "Window_Glass"), join([cyl((.235, -.19, z), (.235, -.225, z), .026, seg=14) for z in (.36, .27)] + [tube([(0, .1, .48), (s * .22, .12, .92)], [.007, .005], 6) for s in (1, -1)] + [ball((0, .1, .48), (.05, .04, .03))] + [box((.235, -.193, .12 + i * .018), (.07, .01, .007), bevel=0) for i in range(5)], "Metal_Knobs")], ao=.4, dist=.2)

def TinFence():
    """4 m of ribbed tin on posts, 2.6 high."""
    reset(); k = Kit(); n = 40; X = 2.0; y = lambda i: .035 * (1 if i % 4 in (1, 2) else -1)
    for t in (0, 180):
        k.at(turn=t)
        for i in range(n): a, b = -X + 2 * X * i / n, -X + 2 * X * (i + 1) / n; top = 2.5; k.face("Rust" if False else "Metal", (a, y(i) - .01, .04), (b, y(i + 1) - .01, .04), (b, y(i + 1) - .01, top), (a, y(i) - .01, top))
    k.at(); [k.box("Rust", -X, X, .05, .10, z, z + .08, skip="lr") for z in (.5, 2.0)]; k.box("Rust", -X - .05, -X + .05, .03, .15, 0, 2.66, skip="u"); k.box("Metal", -X, X, -.05, .05, 2.5, 2.54, skip="lr")
    k.done("TinFence", dist=.2, ao=.3)

# ------------------------------------------------------------------ the rooftops
def RoofUnit():
    """An air conditioner, 1.7 x 1.7 x 1.2, grilles all round and a fan on top."""
    reset(); k = Kit()
    for t in range(4):
        k.at(turn=t * 90); k.wall("Metal", -.82, .82, .16, 1.08, -.80); [k.face("Stealth", (-.68, -.805, z), (.68, -.805, z), (.68, -.805, z + .04), (-.68, -.805, z + .04)) for z in [.28 + i * .075 for i in range(9)]]; [k.face("Metal", (-.68, -.806, z + .04), (.68, -.806, z + .04), (.68, -.835, z + .062), (-.68, -.835, z + .062)) for z in [.28 + i * .075 for i in range(9)]]; k.box("Metal", -.86, -.76, -.86, -.76, 0, 1.1, skip="tu")
    k.at(); k.box("Metal", -.87, .87, -.87, .87, 1.08, 1.16, skip=""); k.box("Rubber", -.9, .9, -.8, -.6, 0, .08); k.box("Rubber", -.9, .9, .6, .8, 0, .08)
    fan = [box((.28 * math.cos(a), .28 * math.sin(a), 1.20), (.46, .20, .015), (24, 0, math.degrees(a)), 0) for a in [i * math.tau / 5 for i in range(5)]] + [cyl((0, 0, 1.15), (0, 0, 1.24), .08, seg=14)]
    wire = [ring((0, 0, 1.30), r, .008, a=28, b=5) for r in (.12, .24, .36, .48)] + [cyl((math.cos(a) * .6, math.sin(a) * .6, 1.29), (-math.cos(a) * .6, -math.sin(a) * .6, 1.29), .008, seg=5) for a in [i * math.pi / 4 for i in range(4)]]
    pipe = [tube([(.86, .4, .5), (1.05, .4, .5), (1.12, .4, .3), (1.12, .4, .04)], [.05] * 4, 10)]
    k.done("RoofUnit", dist=.3, ao=.45, extra={"Metal_Rim": [lathe([(.62, 1.16), (.62, 1.31), (.58, 1.31), (.58, 1.16)], 28)] + wire, "Stealth_Fan": fan + [cyl((0, 0, 1.162), (0, 0, 1.166), .57, seg=28)], "Copper_Pipe": pipe})

def RoofDoor():
    """The little house the stairs come up in: 3 x 3 x 2.6. The door's at -Y, its lamp above it."""
    reset(); k = Kit(); k.box("Brick", -1.5, 1.5, -1.5, 1.5, 0, 2.5, skip="tu"); k.box("Concrete", -1.62, 1.62, -1.62, 1.62, 2.5, 2.68, skip="")
    k.box("Metal", -.70, .70, -1.56, -1.5, 0, 2.2, skip="bu"); k.box("Door", -.58, .58, -1.58, -1.56, .04, 2.1); k.box("Metal", -.50, .50, -1.59, -1.58, .12, .5); [k.box("Stealth", -.4, .4, -1.592, -1.58, 1.5 + i * .06, 1.535 + i * .06) for i in range(6)]; k.box("Concrete", -.9, .9, -2.0, -1.5, 0, .10)
    k.box("Metal", 1.5, 1.72, -.8, .3, .9, 1.7, skip="l"); [k.box("Black", 1.72, 1.725, -.7, .2, 1.0 + i * .1, 1.05 + i * .1) for i in range(6)]
    k.done("RoofDoor", dist=.6, ao=.4, extra={"Metal_Lamp": [cyl((0, -1.5, 2.36), (0, -1.72, 2.36), .02, seg=8), lathe([(.03, 2.40), (.05, 2.38), (.16, 2.28), (.17, 2.27), (.15, 2.27), (.04, 2.36)], 16)][:1] + [put(lathe([(0, .10), (.05, .09), (.17, -.02), (.18, -.03), (.16, -.03), (.0, .07)], 16), 0, -1.74, 2.30)], "NightGlow_Bulb": [ball((0, -1.74, 2.30), .055, sub=2)], "Metal_Knob": [ball((.44, -1.62, 1.05), .04, sub=2)], "Gunmetal_Pipes": [cyl((-1.0, .6, 2.6), (-1.0, .6, 3.3), .09, seg=12), cyl((-.7, .9, 2.6), (-.7, .9, 3.0), .06, seg=10)]})

def RoofTank():
    """A water tower as they have on old roofs: legs of 2 m, a wooden drum of 2.7 with hoops. You can stand on it."""
    reset(); n = 26; wood = []
    for i in range(n): a = i * math.tau / n; wood.append(box((2.52 * math.cos(a), 2.52 * math.sin(a), 3.35), (.14, .60, 2.7), (0, 0, math.degrees(a)), 0))
    top = lathe([(0, 4.69), (2.5, 4.69)], n); bot = lathe([(2.5, 2.02), (0, 2.02)], n); hoops = [ring((0, 0, z), 2.61, .03, a=40, b=5) for z in (2.25, 2.75, 3.35, 4.05, 4.5)];
    legs = [box((x, y, 1.0), (.20, .20, 2.0), bevel=0) for x in (-1.6, 1.6) for y in (-1.6, 1.6)] + [box((0, s * 1.6, 1.92), (4.2, .18, .18), bevel=0) for s in (1, -1)] + [box((s * 1.6, 0, 1.92), (.18, 4.2, .18), bevel=0) for s in (1, -1)]
    br = [cyl((s * 1.6, -1.6, .1), (s * 1.6, 1.6, 1.9), .025, seg=6) for s in (1, -1)] + [cyl((s * 1.6, 1.6, .1), (s * 1.6, -1.6, 1.9), .025, seg=6) for s in (1, -1)] + [cyl((-1.6, s * 1.6, .1), (1.6, s * 1.6, 1.9), .025, seg=6) for s in (1, -1)] + [cyl((0, 0, 0), (0, 0, 2.1), .10, seg=12)]
    lad = [cyl((x, -2.72, .1), (x, -2.72, 4.9), .025, seg=6) for x in (-.24, .24)] + [cyl((-.24, -2.72, .4 + i * .32), (.24, -2.72, .4 + i * .32), .018, seg=6) for i in range(14)]
    done("RoofTank", [join(wood + [bot], "Plank_Drum"), join([top], "Slate_Top"), join(legs, "Rust_Legs"), join(hoops + br + lad, "Gunmetal_Iron")], ao=.45, dist=.6)

def TankHat():
    """The pointed hat of a water tower, 2.9 m at the rim."""
    reset(); done("TankHat", [join([lathe([(0, .02), (2.88, 0), (2.9, .0), (2.92, .06), (0, 1.7)], 20)], "Slate_Hat"), join([ball((0, 0, 1.72), .10, sub=2)], "Metal_Knob")], ao=.3, dist=.4)

def Hoarding():
    """A billboard's frame: 11.4 x 3.6, stands on legs of 1.9 m, a gangway and four lamps in front (-Y)."""
    reset(); k = Kit(); k.box("Stealth", -5.6, 5.6, -.06, .10, 1.9, 5.3, skip=""); [k.box("Metal", *q) for q in ((-5.75, 5.75, -.12, .14, 5.3, 5.45), (-5.75, 5.75, -.12, .14, 1.78, 1.9), (-5.75, -5.6, -.12, .14, 1.9, 5.3), (5.6, 5.75, -.12, .14, 1.9, 5.3))]
    k.box("Metal", -5.7, 5.7, -.95, -.15, 1.50, 1.54, skip=""); [k.box("Rust", x - .07, x + .07, -.02, .12, 0, 1.8) for x in (-4.4, -1.5, 1.5, 4.4)]
    ir = [cyl((x, .1, 5.0), (x, 1.7, 0), .045, seg=8) for x in (-4.4, -1.5, 1.5, 4.4)] + [cyl((x, .1, 1.8), (x, 1.2, 1.55), .03, seg=6) for x in (-4.4, 4.4)] + [cyl((-5.7, -.95, 2.4), (5.7, -.95, 2.4), .022, seg=6)] + [cyl((x, -.95, 1.5), (x, -.95, 2.4), .02, seg=6) for x in [-5.7 + i * 1.9 for i in range(7)]] + [tube([(x, -.5, 1.55), (x, -1.0, 1.7), (x, -1.35, 2.0)], [.025] * 3, 6) for x in (-4.2, -1.4, 1.4, 4.2)]
    lam = [box((x, -1.38, 2.05), (.5, .20, .14), (-38, 0, 0), .02) for x in (-4.2, -1.4, 1.4, 4.2)]; gl = [box((x, -1.33, 2.12), (.42, .13, .02), (-38, 0, 0), 0) for x in (-4.2, -1.4, 1.4, 4.2)]
    k.done("Hoarding", dist=.4, ao=.35, extra={"Gunmetal_Iron": ir + lam, "Light_Lamps": gl})

def RoofBits():
    """An aerial, a dish and a spinning vent on one plate of 1.6 m."""
    reset(); pole = [cyl((-.5, .3, 0), (-.5, .3, 3.4), .028, seg=8), cyl((.45, .3, 0), (.45, .3, 1.1), .04, seg=8)] + [cyl((-.5 - w, .3, z), (-.5 + w, .3, z), .010, seg=5) for w, z in ((.5, 3.3), (.45, 3.1), (.40, 2.9), (.34, 2.7), (.28, 2.5))] + [cyl((-.5, .3, 2.6), (-.5, .3, 2.6), .01, seg=5)][:0]
    d = lathe([(0, 0), (.25, .03), (.48, .12), (.58, .20), (.575, .215), (.47, .135), (.25, .045), (0, .015)], 24); d.data.transform(Matrix.Translation(V((.45, .22, 1.15))) @ Matrix.Rotation(math.radians(58), 4, "X")); arm = [tube([(.45, .16, .86), (.45, -.22, 1.10), (.45, -.24, 1.36)], [.014] * 3, 6), ball((.45, -.24, 1.40), .045, sub=1)]
    v = [lathe([(.17, 0), (.17, .42), (.20, .44)], 16)] + [tube([(.18 * math.cos(a), -.45 + .18 * math.sin(a), .44), (.30 * math.cos(a + .4), -.45 + .30 * math.sin(a + .4), .62), (.10 * math.cos(a + .8), -.45 + .10 * math.sin(a + .8), .82)], [.03, .035, .02], 5) for a in [i * math.tau / 12 for i in range(12)]] + [ball((0, -.45, .82), (.12, .12, .04), sub=2)]; put(v[0], 0, -.45)
    done("RoofBits", [join(pole + arm, "Gunmetal_Poles"), join([d], "White_Dish"), join(v, "Metal_Vent"), join([box((0, 0, .02), (1.6, 1.4, .04), bevel=.01)], "Concrete_Plate")], ao=.35, dist=.3, sharp=False)

# ------------------------------------------------------- the pirate ship, the islands, the trees
def _noise(x, y, z, k=1.0): return (math.sin(x * 1.7 * k + 1.3) * math.cos(y * 2.1 * k) + math.sin(z * 2.3 * k + y * 1.1 * k) * .7 + math.sin((x + z) * 4.1 * k + 2) * .35 + math.cos((y - z) * 5.3 * k) * .25) / 2.3

def _beam(s):
    """Half the ship's width at the rail, s metres ahead of the middle (the bow's at 19.7)."""
    P = [(-14.2, 4.9), (-8, 5.02), (12.0, 5.02), (13.2, 4.86), (15.4, 3.92), (17.4, 2.46), (18.9, 1.06), (19.7, .06)]
    for (a, x), (b, y) in zip(P, P[1:]):
        if s <= b: return x + (y - x) * max(0, s - a) / (b - a)
    return .06

def ShipBody():
    """The hull with its deck at z = 3 (the bow at -Y): curved, with wales, gunports, a carved stern. 34 m."""
    reset(); k = Kit(); S = [-14.2, -11, -8, -7, -4, -1.5, 1.7, 5, 8, 10.5, 12, 13.2, 14.3, 15.4, 16.4, 17.4, 18.2, 18.9, 19.7]
    L = [(-2.5, .42), (-1.6, .70), (-.35, .93), (.7, .985), (1.9, 1.0), (3.0, 1.0)]
    f = lambda z: next((a[1] + (b[1] - a[1]) * (z - a[0]) / (b[0] - a[0]) for a, b in zip(L, L[1:]) if z <= b[0]), 1.0)
    def P(s, e, z, out=0.0): r = max(0, (s - 6) / 13.7); q = s - (3 - z) * .42 * r * r if z < 3 else s + (z - 3) * .25 * r; return (e * (_beam(s) * f(min(z, 3)) + out), -q, z)
    def strip(m, s0, s1, z0, z1, e, o0=0.0, o1=None, flip=False):
        o1 = o0 if o1 is None else o1; q = [P(s0, e, z0, o0), P(s1, e, z0, o0), P(s1, e, z1, o1), P(s0, e, z1, o1)]; k.face(m, *(q[::-1] if (e > 0) != flip else q))
    for e in (1, -1):
        for a, b in zip(S, S[1:]):
            for (z0, _), (z1, _) in zip(L, L[1:]): strip("Rust" if z1 <= -.3 else "ShipHull", a, b, z0, z1, e)
            for z, h, m, o in ((1.95, .20, "Gold", .07), (.72, .22, "Black", .07), (2.86, .16, "Leather", .09)): strip(m, a, b, z, z + h, e, o); strip(m, a, b, z + h, z + h + .001, e, o, 0); strip(m, a, b, z - .001, z, e, 0, o)
            if a >= -7 and not (a == -1.5):  # the bulwark, with a gap for the gangplank
                strip("ShipHull", a, b, 3.0, 3.86, e); strip("ShipHull", a, b, 3.0, 3.86, e, -.22, flip=True); i0, i1, o0, o1 = P(a, e, 3.86, -.30), P(b, e, 3.86, -.30), P(a, e, 3.86, .08), P(b, e, 3.86, .08); up = lambda p: (p[0], p[1], 3.96)
                q = [up(i0), up(o0), up(o1), up(i1)]; k.face("Wood", *(q[::-1] if e > 0 else q)); q = [o0, o1, up(o1), up(o0)]; k.face("Wood", *(q[::-1] if e > 0 else q)); q = [i1, i0, up(i0), up(i1)]; k.face("Wood", *(q[::-1] if e > 0 else q))
        for s in (-7, -1.5, 1.7): x = _beam(s) - .11; k.box("Wood", min(e * x - .17, e * x + .17), max(e * x - .17, e * x + .17), -s - .14, -s + .14, 3.0, 4.12, skip="u")
        for s in (-11.6, -9.0, -4.6, 3.6, 6.4, 9.2):  # gunports
            x = _beam(s) * .995; a, b = sorted((e * (x - .05), e * (x + .03))); k.box("Black", a, b, -s - .34, -s + .34, 1.12, 1.72, skip=""); a, b = sorted((e * (x + .02), e * (x + .60))); k.box("Leather", a, b, -s - .38, -s + .38, 1.76, 1.82, skip="")
        for a, b in ((-13.4, -11.2), (-9.9, -7.7)):  # the cabin's windows
            m = -(a + b) / 2; x0, x1 = sorted((e * 5.14, e * 5.24)); y0, y1 = sorted((-a, -b)); k.box("Gold", x0, x1, y0, y1, 4.06, 5.34, skip=""); x0, x1 = sorted((e * 5.2, e * 5.26)); k.box("NightGlow", x0, x1, y0 + .14, y1 - .14, 4.2, 5.2, skip=""); x0, x1 = sorted((e * 5.22, e * 5.29)); k.box("Gold", x0, x1, m - .04, m + .04, 4.2, 5.2, skip=""); k.box("Gold", x0, x1, y0 + .14, y1 - .14, 4.66, 4.73, skip="")
        x0, x1 = sorted((e * 5.1, e * 5.34)); k.box("Leather", x0, x1, 7.0, 14.3, 3.0, 3.22, skip=""); k.box("Gold", x0, x1, 7.0, 14.3, 5.84, 5.98, skip=""); k.box("Leather", x0, x1, 6.82, 7.12, 3.0, 6.0, skip="")
    # Deck and flat ends
    for a, b in zip(S, S[1:]): k.face("Deck", (-_beam(a) + .02, -a, 3.012), (-_beam(b) + .02, -b, 3.012), (_beam(b) - .02, -b, 3.012), (_beam(a) - .02, -a, 3.012))
    A = [P(-14.2, 1, z) for z, _ in L]; B = [P(-14.2, -1, z) for z, _ in L]
    for i in range(len(L) - 1): k.face("Rust" if L[i + 1][0] <= -.3 else "ShipHull", B[i], B[i + 1], A[i + 1], A[i]) if False else k.face("Rust" if L[i + 1][0] <= -.3 else "ShipHull", A[i], B[i], B[i + 1], A[i + 1])
    # The stern: windows in gold frames, a gallery, a crest, the rudder
    for i in range(-2, 3):
        x = i * 1.8; k.box("Gold", x - .68, x + .68, 14.2, 14.34, 3.86, 5.36, skip=""); k.box("NightGlow", x - .54, x + .54, 14.3, 14.37, 4.0, 5.2, skip=""); k.box("Gold", x - .035, x + .035, 14.3, 14.40, 4.0, 5.2, skip=""); k.box("Gold", x - .54, x + .54, 14.3, 14.40, 4.58, 4.65, skip="")
    k.box("Leather", -5.3, 5.3, 14.2, 14.9, 3.42, 3.60, skip=""); k.box("Gold", -5.34, 5.34, 14.86, 14.94, 3.36, 3.66, skip=""); k.box("Leather", -5.36, 5.36, 14.2, 14.6, 5.7, 5.98, skip=""); k.box("Gold", -5.4, 5.4, 14.56, 14.64, 5.66, 6.02, skip=""); k.box("Leather", -.14, .14, 14.2, 15.0, -2.5, 3.3, skip=""); k.box("ShipHull", -.10, .10, 14.3, 15.5, -2.5, .6, skip="")
    crest = [_slab([(-5.1, 6.2), (-5.1, 7.0), (-3.4, 7.1), (-2.2, 7.7), (0, 8.1), (2.2, 7.7), (3.4, 7.1), (5.1, 7.0), (5.1, 6.2)], .07)]; crest[0].data.transform(Matrix.Translation(V((0, 14.36, 0))) @ Matrix.Rotation(math.radians(90), 4, "Z"))
    gold = [ring((0, 14.46, 7.05), .52, .07, (90, 0, 0), 24, 8)] + [tube([(e * .7, 14.46, 6.7), (e * 1.7, 14.46, 7.05), (e * 2.4, 14.46, 6.75), (e * 3.4, 14.46, 6.8), (e * 4.6, 14.46, 6.55)], [.07, .09, .07, .06, .03], 8) for e in (1, -1)] + [ball((0, -20.35, 3.7), (.16, .32, .20)), tube([(0, -19.7, 3.0), (0, -20.2, 3.35), (0, -20.35, 3.7)], [.16, .13, .10], 10)]
    face = [ball((0, 14.48, 7.10), (.30, .10, .30), sub=2), ball((0, 14.54, 6.90), (.10, .16, .16), sub=2)]
    k.done("ShipBody", dist=1.0, ao=.45, extra={"ShipHull_Crest": crest, "Gold_Carving": gold, "Leather_Monkey": face})

# What makes it a pirate ship: sails with a skull on them, flags, a golden monkey at the bow, rum, cutlasses... and something in the water
def _on(k, surf):
    """Flat shapes laid on a cloth: surf(x, z) = the point there. Every shape shows on both sides."""
    def put2(m, a, off):
        for e in (1, -1): q = [V(surf(x, z)) + V((0, -e * off, 0)) for x, z in a]; k.face(m, *[tuple(p) for p in (q if e > 0 else q[::-1])])
    def disc(m, x, z, rx, rz, off, turn=0.0, n=22, rings=4):
        c, s = math.cos(math.radians(turn)), math.sin(math.radians(turn)); at = lambda r, i: (lambda u, v: (x + u * c - v * s, z + u * s + v * c))(rx * r * math.cos(i * math.tau / n), rz * r * math.sin(i * math.tau / n))
        for j in range(rings):
            for i in range(n): a, b = j / rings, (j + 1) / rings; put2(m, [at(a, i), at(b, i), at(b, i + 1), at(a, i + 1)] if j else [(x, z), at(b, i), at(b, i + 1)], off)
    def strip(m, a, b, w, off, n=8, w2=None):
        w2 = w if w2 is None else w2; d = V((b[0] - a[0], b[1] - a[1])).normalized() if False else None; dx, dz = b[0] - a[0], b[1] - a[1]; l = math.hypot(dx, dz); nx, nz = -dz / l, dx / l
        at = lambda t, e: (a[0] + dx * t + nx * e * (w + (w2 - w) * t) / 2, a[1] + dz * t + nz * e * (w + (w2 - w) * t) / 2)
        for i in range(n): put2(m, [at(i / n, -1), at((i + 1) / n, -1), at((i + 1) / n, 1), at(i / n, 1)][::-1] if False else [at(i / n, 1), at(i / n, -1), at((i + 1) / n, -1), at((i + 1) / n, 1)], off)
    return disc, strip

def _roger(k, surf, x, z, q):
    """A proboscis skull with that long nose, on two crossed bones; q = half its height."""
    disc, strip = _on(k, surf); B, D = "Bone", "Black"; o = .03 * max(.35, q)
    for e in (1, -1):
        a, b = (x - e * q * 1.25, z - q * .95), (x + e * q * 1.25, z + q * .62); strip(B, a, b, q * .17, o)
        for (cx, cz), (ox, oz) in ((a, b), (b, a)):
            l = math.hypot(ox - cx, oz - cz); ux, uz = (cx - ox) / l, (cz - oz) / l; [disc(B, cx + ux * q * .02 - uz * w * q * .10, cz + uz * q * .02 + ux * w * q * .10, q * .125, q * .125, o, n=14, rings=2) for w in (1, -1)]
    o *= 1.8; disc(B, x, z + q * .36, q * .66, q * .60, o); disc(B, x, z - q * .16, q * .42, q * .40, o, rings=3); [disc(B, x + e * q * .40, z + q * .08, q * .22, q * .18, o, n=14, rings=2) for e in (1, -1)]
    o *= 1.5; [disc(D, x + e * q * .29, z + q * .30, q * .205, q * .185, o, turn=e * -16, n=18, rings=3) for e in (1, -1)]; [strip(D, (x + i * q * .13, z - q * .30), (x + i * q * .125, z - q * .52), q * .028, o, 2) for i in (-2, -1, 0, 1, 2)]
    # the nose hangs down over the teeth
    disc(D, x, z - q * .10, q * .185, q * .335, o, n=18, rings=3); o *= 1.4; disc(B, x, z - q * .08, q * .145, q * .30, o, n=18, rings=3); disc(B, x, z - q * .22, q * .165, q * .165, o, n=16, rings=3)

def _sails(name, cloth, torn):
    """The topmast of either mast (its foot on the deck at the origin) with two big square sails, full of wind, high above everybody's head."""
    reset(); k = Kit(); rng = random.Random(4 if torn else 9); rope = []; wood = [tube([(0, -.02, 11.6), (0, -.02, 16), (0, -.02, 21.2)], [.17, .15, .08], 12), ball((0, -.02, 21.25), .14, sub=2), box((0, 0, 12.6), (.55, .55, .34), bevel=.05)]
    for top, foot, w0, w1, belly in ((15.7, 10.9, 3.5, 4.2, 1.35), (19.6, 16.3, 2.3, 3.1, .85)):
        def surf(x, z, top=top, foot=foot, w0=w0, w1=w1, belly=belly):
            t = max(0, min(1, (top - z) / (top - foot))); w = w0 + (w1 - w0) * t; u = max(-1, min(1, x / w)); return (x, -.24 - belly * math.sin(math.pi * min(1, t * .80 + .06)) * (1 - u * u * .72) - .035 * math.cos(u * 26) * (1 - t), z)
        nx, nz = (28, 20) if torn else (16, 11); long = [rng.uniform(.70, 1.04) for i in range(nx // 2 + 1)]; rips = [(rng.uniform(3, nx - 3), rng.uniform(4, nz - 5), rng.uniform(.8, 2.6), rng.uniform(1.2, 3.4)) for q in range(5)]
        gone = {(i, j) for i in range(nx) for j in range(nz) if torn and (j / nz > long[i // 2] or any(((i - a) / b) ** 2 + ((j - c) / d) ** 2 < 1 for a, c, b, d in rips))}; jit = {(i, j): (rng.uniform(-.09, .09), rng.uniform(-.09, .09)) if torn and 0 < j else (0, 0) for i in range(nx + 1) for j in range(nz + 1)}
        def at(i, j, d):
            t = j / nz; z = top + (foot - top) * t + (.55 * (1 - (2 * i / nx - 1) ** 2) * t ** 3); w = w0 + (w1 - w0) * t; p = surf((2 * i / nx - 1) * w, z); return (p[0] + jit[i, j][0], p[1] + d, p[2] + jit[i, j][1])
        for i in range(nx):
            for j in range(nz):
                if (i, j) in gone: continue
                m = "RoyalRed" if (i // 4 % 2 if torn else foot > 16 and i // 2 % 2) else cloth
                k.face(m, at(i, j + 1, 0), at(i + 1, j + 1, 0), at(i + 1, j, 0), at(i, j, 0)); k.face(m, *[at(*q, .012) for q in ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))])
        if foot < 12 and not torn: _roger(k, surf, 0, 13.45, 1.75)
        wood.append(tube([(-w0 - .5, -.16, top + .1), (0, -.18, top + .14), (w0 + .5, -.16, top + .1)], [.06, .13, .06], 10)); rope += [ring((x, -.17, top + .08), .15, .018, (0, 90, 0), 10, 4) for x in [w0 * (i / 4 - 1) for i in range(9)]]
        rope += [cyl((e * w1, -.3, foot + .02), (e * (3.6 if foot < 12 else w0 + 1.2), .05, 9.1 if foot < 12 else 15.8), .02, seg=5) for e in (1, -1)] + [cyl((e * (w0 + .4), -.16, top + .1), (0, 0, top + 1.5), .016, seg=5) for e in (1, -1)]
    rope += [cyl((e * 1.8, y, 9.9), (0, 0, 15.2), .02, seg=5) for e in (1, -1) for y in (-1.8, 1.8)]
    k.done(name, dist=.8, ao=.3, extra={"Wood_Topmast": wood, "Rope_Lines": rope})
def PirateSails(): _sails("PirateSails", "Stealth", False)
def TornSails(): _sails("TornSails", "Sail", True)

def JollyRoger():
    """The flag: 3 x 1.9 m, flying towards +X from a pole at the origin (its top edge at z = 1.9)."""
    reset(); k = Kit(); surf = lambda x, z: (x, .20 * math.sin(x * 2.5) * min(1, x * .9) + .05 * math.sin(z * 3 + x * 4) * min(1, x), z - .10 * x * x / 3); nx, nz = 20, 6
    edge = lambda i: 3.0 * i / nx
    for i in range(nx):
        for j in range(nz):
            p = lambda a, b, d: (lambda q: (q[0], q[1] + d, q[2]))(surf(edge(a) - (.14 if a == nx and b % 2 else 0), 1.9 * b / nz)); k.face("Black", p(i, j, 0), p(i + 1, j, 0), p(i + 1, j + 1, 0), p(i, j + 1, 0)); k.face("Black", p(i, j + 1, .01), p(i + 1, j + 1, .01), p(i + 1, j, .01), p(i, j, .01))
    _roger(k, surf, 1.45, .98, .70); k.done("JollyRoger", dist=.3, ao=.1)

def MonkeyFigure():
    """The figurehead: a golden proboscis monkey leaning out over the waves, looking at -Y. Its back is at the origin, 2.6 m high."""
    reset(); B = [ball((0, -.45, .95), (.50, .46, .62), rot=(24, 0, 0)), ball((0, -.72, .75), (.42, .38, .42)), ball((0, -.62, 1.62), (.52, .38, .34)), ball((0, -.95, 2.12), (.34, .36, .38)), ball((0, -1.18, 1.98), (.25, .22, .20)), ball((0, -.86, 2.42), (.20, .26, .14))]
    B += [ball((s * .13, -1.22, 2.26), (.15, .08, .06), rot=(0, s * -14, 0)) for s in (1, -1)] + [ball((s * .35, -.90, 2.10), (.07, .11, .14)) for s in (1, -1)]
    B += [tube([(0, -1.22, 2.16), (0, -1.44, 2.08), (0, -1.50, 1.84), (0, -1.42, 1.68)], [.09, .13, .16, .11], 12)]
    for s in (1, -1): B += [tube([(s * .42, -.62, 1.68), (s * .74, -.36, 1.40), (s * .70, .10, 1.10)], [.17, .14, .11], 10), ball((s * .68, .14, 1.06), (.13, .18, .12))]
    body = fuse(B, "OldGold_Monkey", .035, 3, 5200); eyes = [ball((s * .14, -1.235, 2.19), .055, sub=2) for s in (1, -1)]
    scroll = [tube([(0, .1, -1.5), (0, -.25, -.9), (0, -.42, -.2), (0, -.36, .5)], [.10, .26, .40, .44], 12)] + [ring((s * .30, -.45, -.1), .20, .06, (0, 90, 0), 18, 7) for s in (1, -1)]
    done("MonkeyFigure", [body, join(eyes, "NeonRed_Eyes"), join(scroll, "OldGold_Scroll"), join([ring((0, -.60, 1.86), .33, .05, (14, 0, 0), 24, 7)], "RoyalRed_Collar")], ao=.6, dist=.4, sharp=False)

def RumBarrel():
    """A wooden one with iron hoops, 1.05 m."""
    reset(); n = 16; prof = [(.31, 0), (.375, .22), (.40, .52), (.375, .83), (.31, 1.05)]; st = []
    for i in range(n):
        a0, a1 = (i + .02) * math.tau / n, (i + .98) * math.tau / n; v = [(r * math.cos(a), r * math.sin(a), z) for r, z in prof for a in (a0, a1)]; st.append(mesh("s", v, [(j * 2, j * 2 + 1, j * 2 + 3, j * 2 + 2) for j in range(4)]))
    lid = [cyl((0, 0, .02), (0, 0, 1.01), .305, seg=20), ring((0, 0, 1.03), .30, .022, a=24, b=5)]; hoops = [lathe([(r + .004, z - .035), (r + .018, z - .035), (r + .018, z + .035), (r + .004, z + .035)], 24) for r, z in ((.335, .09), (.386, .33), (.386, .72), (.335, .96))]
    done("RumBarrel", [join(st + lid, "Wood_Staves"), join(hoops, "Gunmetal_Hoops"), join([cyl((0, -.40, .52), (0, -.46, .52), .045, seg=10)], "Rope_Bung")], ao=.4, dist=.25)

def CannonBalls():
    """Stacked in a frame, 0.8 m wide."""
    reset(); r = .13; B = [ball((x * 2 * r - (n - 1) * r, y * 2 * r - (n - 1) * r, .06 + r + l * r * 1.414), r, sub=2) for l, n in enumerate((3, 2, 1)) for x in range(n) for y in range(n)]
    done("CannonBalls", [join(B, "Gunmetal_Balls"), join([box((0, s * .43, .05), (.94, .07, .10), bevel=.01) for s in (1, -1)] + [box((s * .43, 0, .05), (.07, .94, .10), bevel=.01) for s in (1, -1)], "Wood_Frame")], ao=.5, dist=.2, sharp=False)

def PirateAnchor():
    """2.2 m, hanging from its ring at the origin; its back is at +Y."""
    reset(); arm = [tube([(0, 0, -2.1), (s * .4, 0, -2.0), (s * .78, 0, -1.62), (s * .90, 0, -1.30)], [.09, .085, .07, .05], 10) for s in (1, -1)] + [cyl((0, 0, -.2), (0, 0, -2.12), .075, seg=12), ring((0, 0, -.1), .16, .035, (90, 0, 0), 18, 7)] + [cone((s * .80, 0, -1.48), (s * 1.0, 0, -1.05), .17, .0, 4) for s in (1, -1)]
    done("PirateAnchor", [join(arm, "Rust_Iron"), join([tube([(-.72, 0, -.42), (0, 0, -.40), (.72, 0, -.42)], [.05, .085, .05], 10)], "Wood_Stock"), join([tube([(0, 0, .02), (.05, .1, .5), (0, .35, 1.0)], [.04] * 3, 8)], "Rope_Line")], ao=.4, dist=.25, sharp=False)

def CutlassRack():
    """Four cutlasses and two old pistols on a board, 1.7 x 1.2 m; the wall is at +Y (y = 0)."""
    reset(); board = [box((0, -.03, .6), (1.7, .06, 1.2), bevel=.01), box((0, -.09, .86), (1.6, .07, .06), bevel=.01), box((0, -.09, .30), (1.6, .07, .06), bevel=.01)]; bl, gd, gr = [], [], []
    for i in range(4):
        x = -.62 + i * .30; o = _slab([(-.035, 0), (.03, 0), (.045, .38), (.02, .62), (-.055, .80), (-.03, .55), (-.03, .3)], .006); o.data.transform(Matrix.Translation(V((x, -.135, .30))) @ Matrix.Rotation(math.radians(-90), 4, "Z")); bl.append(o)
        gd += [ring((x, -.135, .20), .075, .012, (90, 0, 0), 14, 5), cyl((x - .07, -.135, .30), (x + .07, -.135, .30), .018, seg=8)]; gr.append(cyl((x, -.135, .11), (x, -.135, .30), .021, seg=8))
    for z in (.72, .42): gr.append(tube([(.50, -.13, z - .12), (.54, -.13, z - .02), (.62, -.13, z + .02), (.78, -.13, z + .03)], [.032, .028, .026, .02], 8)); bl.append(cyl((.58, -.13, z + .045), (.86, -.13, z + .06), .017, seg=10)); gd.append(ball((.50, -.13, z - .13), .035, sub=2))
    done("CutlassRack", [join(board, "Leather_Board"), join(bl, "Metal_Blades"), join(gd, "OldGold_Guards"), join(gr, "Wood_Grips")], ao=.45, dist=.15, sharp=False)

def ShipBell():
    """On its little gallows, 1.7 m."""
    reset(); post = [box((s * .34, 0, .80), (.10, .12, 1.6), bevel=.015) for s in (1, -1)] + [box((0, 0, 1.62), (.96, .16, .12), bevel=.02), box((0, 0, .03), (.9, .5, .06), bevel=.01)]
    bell = lathe([(.0, 1.46), (.08, 1.45), (.12, 1.36), (.14, 1.18), (.19, 1.05), (.23, 1.00), (.21, 1.00), (.12, 1.16), (0, 1.40)], 22); done("ShipBell", [join(post, "Wood_Gallows"), join([bell, cyl((0, 0, 1.44), (0, 0, 1.56), .02, seg=8), ball((0, 0, 1.0), .045, sub=2)], "OldGold_Bell"), join([tube([(0, 0, .98), (.01, 0, .8), (0, 0, .62)], [.014, .014, .03], 7)], "Rope_Pull")], ao=.4, dist=.2, sharp=False)

def WalkPlank():
    """Over the side towards -Y: 5 m, lashed down at the back, with a block to step up on. Its top's at 1.05."""
    reset(); done("WalkPlank", [join([box((0, -1.7, 1.01), (.62, 5.4, .08), bevel=.012)], "Plank_Board"), join([box((0, .82, .30), (.9, .5, .60), bevel=.02), box((0, .30, .485), (.9, .55, .97), bevel=.02)], "Wood_Blocks"), join([ring((0, y, 1.0), .36, .03, (90, 0, 0), 20, 6) for y in (.2, .4)], "Rope_Lashing")], ao=.45, dist=.3)

def RopeCoil():
    reset(); done("RopeCoil", [join([ring((.01 * (i % 2), 0, .05 + i * .075), .30 - .012 * (i % 3), .045, a=24, b=7) for i in range(4)] + [ring((0, 0, .05), .20, .045, a=20, b=7), tube([(.30, 0, .05), (.52, -.1, .04), (.62, -.4, .035), (.5, -.62, .035)], [.04] * 4, 7)], "Rope_Coil")], ao=.5, dist=.15, sharp=False)

def GibbetCage():
    """Somebody who asked for his share. Hangs from the origin, 2.2 m."""
    reset(); R = [(-.55, .10), (-.62, .26), (-.95, .36), (-1.6, .36), (-2.0, .24)]; ir = [ring((0, 0, z), r, .02, a=20, b=5) for z, r in R[1:]] + [tube([(r * math.cos(a), r * math.sin(a), z) for z, r in R], [.014] * 5, 5) for a in [i * math.tau / 8 for i in range(8)]] + [cyl((0, 0, -2.0), (0, 0, -1.97), .24, seg=16)] + [ring((0, 0, -.06 - i * .1), .055, .014, (90, 0, 90 * (i % 2)), 10, 5) for i in range(5)]
    sk = fuse([ball((0, -.02, -1.02), (.105, .13, .12)), ball((0, -.09, -1.11), (.07, .07, .06)), tube([(0, -.14, -1.05), (0, -.22, -1.12), (0, -.21, -1.20)], [.03, .038, .03], 8)], "s", .012, 3, 900); [_cut(sk, ball((s * .045, -.135, -1.02), (.03, .05, .03), sub=2)) for s in (1, -1)]
    B = [sk, tube([(0, .02, -1.15), (0, .05, -1.45), (0, 0, -1.78)], [.02] * 3, 6)] + [ring((0, 0, -1.26 - i * .07), .13 - i * .008, .010, a=14, b=5) for i in range(5)] + [tube([(s * .15, 0, -1.22), (s * .22, -.05, -1.5), (s * .27, -.24, -1.55)], [.016, .014, .012], 6) for s in (1, -1)] + [tube([(s * .07, 0, -1.8), (s * .14, -.2, -1.72), (s * .15, -.2, -1.95)], [.018, .016, .014], 6) for s in (1, -1)]
    done("GibbetCage", [join(ir, "Rust_Cage"), join(B, "Bone_Bones")], ao=.4, dist=.15, sharp=False)

def _tentacle(name, P, R):
    """An arm of whatever lives down there. Suckers all along the inside of the curl."""
    reset(); C = []; n = 34; m = len(P) - 1  # smooth path through P
    def cr(t):
        i = min(int(t), m - 1); f = t - i; p = [V(P[max(0, min(m, i + d))]) for d in (-1, 0, 1, 2)]; return (p[1] * 2 + (p[2] - p[0]) * f + (p[0] * 2 - p[1] * 5 + p[2] * 4 - p[3]) * f * f + (p[1] * 3 - p[0] - p[2] * 3 + p[3]) * f ** 3) * .5
    rr = lambda t: R[min(int(t), m - 1)] + (R[min(int(t), m - 1) + 1] - R[min(int(t), m - 1)]) * (t - min(int(t), m - 1)); T = [m * i / n for i in range(n + 1)]
    body = tube([tuple(cr(t)) for t in T], [rr(t) * (1 + .03 * (i % 2)) for i, t in enumerate(T)], 14); suck = []
    for i in range(46):
        t = m * (.10 + .88 * i / 46); p, a = cr(t), (cr(min(m, t + .05)) - cr(max(0, t - .05))).normalized(); side = V((1, 0, 0)); inn = side.cross(a).normalized(); r = rr(t)
        for e in (1, -1):
            d = (inn * .86 + side * e * .50).normalized(); q = p + d * r * .97; s = r * .30; o = lathe([(0, .02), (s * .45, .02), (s * .62, s * .34), (s * .9, s * .30), (s, 0)], 9); o.data.transform(Matrix.Translation(q) @ d.to_track_quat("Z", "Y").to_matrix().to_4x4()); suck.append(o)
    done(name, [join([body], "Kraken_Arm"), join(suck, "Pink_Suckers")], {"Kraken_Arm": speck(.45, 2.2, (.75, .5, .8))}, ao=.5, dist=1.0, sharp=False)
def KrakenA(): _tentacle("KrakenA", [(0, 0, -2), (0, .5, 2), (0, .9, 6), (0, .1, 9.6), (0, -2.0, 11.6), (0, -4.0, 10.9), (0, -4.2, 9.0), (0, -2.9, 8.5), (0, -2.5, 9.5)], [1.25, 1.05, .82, .62, .48, .36, .25, .16, .05])
def KrakenB(): _tentacle("KrakenB", [(0, 0, -2), (0, .3, 1), (0, -.3, 4.2), (0, -2.0, 6.4), (0, -4.0, 6.5), (0, -5.4, 5.2), (0, -5.9, 3.7), (0, -7.0, 3.55), (0, -7.6, 4.3)], [1.1, .95, .78, .62, .5, .38, .28, .18, .05])

def ShipLamp():
    """The big lantern on the stern, 1.5 m."""
    reset(); done("ShipLamp", [join([cyl((0, 0, 0), (0, 0, .5), .05, seg=10), lathe([(.05, .5), (.26, .60), (.28, .66), (0, .66)], 8), lathe([(.30, 1.16), (.33, 1.20), (.16, 1.38), (.06, 1.42), (.05, 1.54), (0, 1.56)], 8)] + [cyl((.25 * math.cos(a), .25 * math.sin(a), .66), (.29 * math.cos(a), .29 * math.sin(a), 1.18), .016, seg=6) for a in [i * math.tau / 8 for i in range(8)]], "OldGold_Case"), join([lathe([(.0, .67), (.235, .67), (.27, 1.17), (0, 1.17)], 8)], "NightGlow_Light")], ao=.3, dist=.2)

def ShipCannon():
    """On its little cart, pointing at -Y. 2 m."""
    reset(); barrel = lathe([(0, -.95), (.05, -.95), (.07, -.90), (.04, -.86), (.17, -.80), (.21, -.74), (.21, -.62), (.19, -.60), (.18, -.2), (.20, -.18), (.20, -.12), (.17, -.10), (.14, .70), (.17, .74), (.18, .82), (.16, .86), (.10, .86), (.09, .5), (0, .5)], 20)
    barrel.data.transform(Matrix.Translation(V((0, -.25, .66))) @ Matrix.Rotation(math.radians(86), 4, "X"))
    side = [_slab([(-.62, .12), (-.62, .46), (-.34, .56), (-.05, .56), (.12, .44), (.36, .40), (.62, .26), (.62, .12)], .045, s * .24) for s in (1, -1)]; bed = [box((0, y, .20), (.44, .10, .10), bevel=.01) for y in (-.42, .42)]; wh = [cyl((s * .29, y, .13), (s * .38, y, .13), .13, seg=16) for s in (1, -1) for y in (-.42, .42)]
    done("ShipCannon", [join([barrel, cyl((-.27, -.18, .66), (.27, -.18, .66), .045, seg=10)], "Gunmetal_Barrel"), join(side + bed, "Leather_Cart"), join(wh, "Wood_Wheels"), join([tube([(s * .30, .5, .3), (s * .5, .7, .06), (s * .3, .95, .03)], [.02] * 3, 6) for s in (1, -1)], "Rope_Ropes")], ao=.45, dist=.25, sharp=False)

def Rigging():
    """What hangs in the fore mast (its foot at the origin, on the deck): furled sails, shrouds with ratlines to both rails, a jib. No use climbing it."""
    reset(); roll = []; rope = []
    for z, w in ((9.0, 3.7), (4.22, 2.7)):
        n = 9; P = [(-w + 2 * w * i / n, .0, z - .20 - .06 * (i % 2)) for i in range(n + 1)]; roll.append(tube(P, [.05] + [.20 + .05 * (i % 2) for i in range(1, n)] + [.05], 9)); rope += [ring((-w + 2 * w * (i + .5) / n, 0, z - .10), .27, .022, (0, 90, 0), 12, 5) for i in range(n)]
    for e in (1, -1):
        feet = [(e * 4.95, y, .92) for y in (-1.5, -.8, -.1, .6, 1.3)]; top = (e * .22, 0, 8.7); rope += [cyl(p, top, .022, seg=5) for p in feet]
        for i in range(1, 15): t = i / 16; a, b = [tuple(p[j] + (top[j] - p[j]) * t for j in range(3)) for p in (feet[0], feet[-1])]; rope.append(cyl(a, b, .014, seg=4))
    k = Kit(); n = 8; A, B, C = V((0, -15.6, 2.6)), V((0, -.35, 8.75)), V((0, -5.2, 2.2)); belly = lambda u, v: 1.5 * math.sin(math.pi * min(1, u + v) * .9) * math.sin(math.pi * u) ** .5 * (1 - v) if u > 0 else 0
    pt = lambda i, j: (lambda u, v: tuple(C + (A - C) * u + (B - C) * v + V((1.1 * 27 * u * v * max(0, 1 - u - v) * .55, 0, 0))))(i / n, j / n)
    for i in range(n):
        for j in range(n - i):
            for tri in [(pt(i, j), pt(i + 1, j), pt(i, j + 1))] + ([(pt(i + 1, j), pt(i + 1, j + 1), pt(i, j + 1))] if i + j < n - 1 else []): k.face("Sail", *tri); k.face("Sail", *[(x - .012, y, z) for x, y, z in tri[::-1]])
    rope.append(cyl(tuple(A), tuple(B), .03, seg=6))
    k.done("Rigging", dist=.5, ao=.25, extra={"Sail_Rolls": roll, "Rope_Lines": rope})

def ShipWheel():
    """The helm, 1.5 m high; you stand at +Y."""
    reset(); w = [ring((0, 0, .98), .40, .035, (90, 0, 0), 28, 8), cyl((0, -.09, .98), (0, .09, .98), .09, seg=16)] + [tube([(math.cos(a) * .06, 0, .98 + math.sin(a) * .06), (math.cos(a) * .3, 0, .98 + math.sin(a) * .3), (math.cos(a) * .46, 0, .98 + math.sin(a) * .46), (math.cos(a) * .60, 0, .98 + math.sin(a) * .60)], [.022, .026, .02, .026], 7) for a in [i * math.tau / 8 for i in range(8)]]
    done("ShipWheel", [join(w, "Leather_Wheel"), join([box((0, -.16, .50), (.24, .20, 1.0), bevel=.03), box((0, -.16, .05), (.44, .40, .10), bevel=.02), box((0, -.16, 1.0), (.30, .26, .12), bevel=.03)], "Wood_Post"), join([ring((0, 0, .98), .40, .012, (90, 0, 0), 28, 5), cyl((0, .09, .98), (0, .11, .98), .045, seg=14)], "OldGold_Hub")], ao=.4, dist=.2, sharp=False)

def Treasure():
    """An open chest running over, 1.6 x 1 m."""
    reset(); chest = [box((0, 0, .30), (1.6, .96, .60), bevel=.02)]; _cut(chest[0], box((0, 0, .45), (1.46, .82, .6), bevel=0)); n = 8; prof = [(.48 * math.cos(math.pi * i / n), .48 * math.sin(math.pi * i / n) * .8) for i in range(n + 1)]
    lid = _slab(prof, .80); _cut(lid, _slab([(y * .86, z * .86 - .02) for y, z in prof], .73)); lid.data.transform(Matrix.Translation(V((0, .48, .60))) @ Matrix.Rotation(math.radians(-105), 4, "X") @ Matrix.Translation(V((0, -.48, 0))))
    band = [box((x, -.485, .30), (.12, .02, .60), bevel=.004) for x in (-.6, 0, .6)] + [box((s * .805, 0, .30), (.02, .12, .60), bevel=.004) for s in (1, -1)] + [box((0, -.49, .54), (1.62, .02, .08), bevel=.004), box((0, -.51, .46), (.20, .04, .22), bevel=.02)]
    rng = random.Random(6); hill = lambda x, y: .60 + .30 * max(0, 1 - (x / .85) ** 2 - (y / .55) ** 2); coins = [box((0, 0, .50), (1.44, .80, .24), bevel=.02)] + [ball((0, 0, .58), (.70, .38, .26), sub=2)]
    for i in range(46): x, y = rng.uniform(-.66, .66), rng.uniform(-.36, .36); c = cyl((0, 0, 0), (0, 0, .014), .055, seg=10); c.data.transform(Matrix.Translation(V((x, y, hill(x, y) - .02))) @ Matrix.Rotation(rng.uniform(-.9, .9), 4, "X") @ Matrix.Rotation(rng.uniform(-.9, .9), 4, "Y")); coins.append(c)
    for i in range(14): x, y = rng.uniform(-1.1, 1.1), rng.uniform(-1.0, -.6); coins.append(cyl((x, y, 0), (x, y, .014), .055, seg=10))
    gem = lambda x, y, z, r: ball((x, y, z), r, sub=1); cup = put(lathe([(0, 0), (.09, 0), (.03, .04), (.025, .12), (.09, .17), (.10, .30), (.085, .30), (.07, .18), (0, .17)], 14), .34, -.08, .78)
    done("Treasure", [join(chest + [lid], "Leather_Chest"), join(band, "OldGold_Bands"), join(coins + [cup], "Gold_Coins"), join([gem(-.3, -.15, .84, .06), gem(.1, -.28, .74, .05), gem(-.8, -.8, .05, .05)], "NeonRed_Rubies"), join([gem(-.05, .05, .90, .055), gem(.5, .12, .74, .05)], "NeonGreen_Emeralds")], ao=.45, dist=.25)

def SkullRock():
    """A skull as big as a house: 8.4 wide, its middle at the origin, looking at -Y. A few cracks, one tooth gone."""
    reset(); o = fuse([ball((0, .5, .3), (4.2, 3.8, 3.7)), ball((0, -1.6, -.4), (3.2, 2.3, 2.5)), ball((0, -2.4, -2.2), (2.4, 1.7, 1.3))] + [ball((s * 2.6, -1.9, -.9), (1.0, 1.2, .8)) for s in (1, -1)] + [ball((s * 1.7, -3.0, 1.55), (1.35, .7, .42), rot=(0, s * -16, 0)) for s in (1, -1)] + [box((0, -1.6, -3.3), (4.4, 3.0, .9), bevel=.3)], "Bone_Skull", .16, 5, 6500)
    for c, r, rot in [((s * 1.62, -3.4, .35), (1.10, 1.6, 1.15), (0, s * -14, 0)) for s in (1, -1)]: _cut(o, ball(c, r, rot=rot, sub=3))
    _cut(o, tube([(0, -4.6, -1.0), (0, -3.6, -.9)], [.42, .30], 6))
    for x in (-.24, .24): _cut(o, ball((x, -3.9, -1.25), (.26, .8, .42), rot=(0, x * 60, 0), sub=2))
    _only(o); m = o.modifiers.new("d", "DISPLACE"); t = bpy.data.textures.new("n", "CLOUDS"); t.noise_scale = 1.6; m.texture = t; m.strength = .16; bpy.ops.object.modifier_apply(modifier="d")
    teeth = [box((x, -3.98 + abs(x) * .34, -2.95 + .05 * (i % 2)), (.54, .42, .95), (0, 0, x * -14), .10) for i, x in enumerate([-1.75, -1.17, -.59, 0, .59, 1.17, 1.75]) if i != 4]; crack = [tube(p, [.05, .04, .015], 5) for p in ([(1.2, -2.86, 2.75), (1.7, -2.5, 3.0), (1.6, -1.9, 3.42)], [(-2.2, -2.55, 2.1), (-2.7, -1.9, 2.5), (-2.6, -1.1, 3.0)])]
    glow = [ball((s * 1.55, -2.45, .35), .26, sub=2) for s in (1, -1)]
    done("SkullRock", [o, join(teeth, "Teeth_Row"), join(crack, "Black_Cracks"), join(glow, "NeonRed_Eyes")], ao=.75, dist=2.2, sharp=False)

def CaveTunnel():
    """The rough inside of a tunnel, 17 m along Y and 4.2 wide, with a mouth of rock at both ends. Stands on z = 0."""
    reset(); k = Kit(); T, N = 16, 14; W, H = 2.08, 2.78
    def arch(t, r=0.0, y=0.0):
        a = math.pi * t / T; c, d = math.cos(a), math.sin(a); x, z = W * math.copysign(abs(c) ** .62, c), H * d ** .62; n = _noise(x * .9, y * .55, z * .9); return x, z, c, d, n
    def inside(t, y): x, z, c, d, n = arch(t, y=y); q = -.10 - .16 * max(0, n + .35); return (x + c * q, y, max(0, z + d * q) if 0 < t < T else 0)
    ys = [-8.5 + 17 * i / N for i in range(N + 1)]
    for i in range(N):
        for t in range(T): k.face("Rock", inside(t, ys[i]), inside(t, ys[i + 1]), inside(t + 1, ys[i + 1]), inside(t + 1, ys[i]))
    R = 6
    for e in (1, -1):
        def mouth(t, r):
            y0 = e * 8.5; x, z, c, d, _ = arch(t, y=y0); q = r / R; X, Z = x * (1 + 1.35 * q) + c * .3 * q, z * (1 + .60 * q); n = _noise(X * .8 + e, 3.1, Z * .8, 1.2)
            if r == 0: return inside(t, y0)
            return (X, y0 + e * (1.25 * math.sin(math.pi * min(1, q * 1.08)) ** .7 + .42 * n * math.sin(math.pi * q) - .3 * (q > .99)), max(0, Z + .22 * n) if 0 < t < T else 0)
        for r in range(R):
            for t in range(T): f = [mouth(t, r), mouth(t + 1, r), mouth(t + 1, r + 1), mouth(t, r + 1)]; k.face("Rock", *(f if e > 0 else f[::-1]))
    k.done("CaveTunnel", dist=1.4, ao=.6)

def MineLamp():
    """A miner's lantern: 0.36 high, its middle at the origin."""
    reset(); done("MineLamp", [join([lathe([(0, -.17), (.10, -.17), (.11, -.15), (.11, -.10), (.08, -.085), (0, -.085)], 10), lathe([(.10, .08), (.115, .09), (.07, .15), (.03, .165), (.03, .19), (0, .19)], 10), ring((0, 0, .22), .045, .008, (90, 0, 0), 10, 4)] + [cyl((.09 * math.cos(a), .09 * math.sin(a), -.09), (.09 * math.cos(a), .09 * math.sin(a), .09), .007, seg=4) for a in [i * math.tau / 5 for i in range(5)]], "Rust_Case"), join([lathe([(0, -.085), (.06, -.085), (.075, -.02), (.055, .07), (0, .08)], 10)], "NightGlow_Glass")], ao=.3, dist=.1)

def LeafRoof():
    """A thatched roof over 7.8 x 8 m: the ridge along Y at z = 1.05, the eaves at x = 4 and z = -0.85."""
    reset(); k = Kit(); rng = random.Random(7); C, N = 6, 26; Y = 4.0
    for e in (1, -1):
        for c in range(C):
            a, b = c / C, (c + 1.35) / C; top = lambda y: (e * (.02 + 4.0 * a), y, 1.10 - 1.9 * a + .02); r = [rng.uniform(-.10, .12) for _ in range(N + 1)]; low = lambda i: (e * (4.0 * b + r[i]), -Y + 2 * Y * i / N, 1.10 - 1.9 * b + .10 - r[i] * .5)
            for i in range(N):
                y0, y1 = -Y + 2 * Y * i / N, -Y + 2 * Y * (i + 1) / N; m = "Jungle" if (i * 7 + c * 5) % 3 else "Leaf"; q = [top(y0), low(i), low(i + 1), top(y1)]; k.face(m, *(q if e > 0 else q[::-1])); u = [(x, y, z - .10) for x, y, z in q]; k.face("Jungle", *(u[::-1] if e > 0 else u)); w = [low(i), u[1], u[2], low(i + 1)]; k.face(m, *(w if e > 0 else w[::-1]))
    wood = [cyl((0, -4.2, 1.0), (0, 4.2, 1.0), .09, seg=8)] + [cyl((0, y, .98), (e * 3.9, y, -.86), .06, seg=6) for e in (1, -1) for y in (-3.6, -1.2, 1.2, 3.6)] + [cyl((e * 3.2, -4.1, -.55), (e * 3.2, 4.1, -.55), .07, seg=8) for e in (1, -1)]
    k.done("LeafRoof", dist=.5, ao=.45, extra={"Bark_Poles": wood, "Belly_Ridge": [tube([(0, -4.1, 1.20), (0, 0, 1.22), (0, 4.1, 1.20)], [.18, .2, .18], 8)]})


if __name__ == "__main__":
    names = sys.argv[1:] or [n for n, f in list(globals().items()) if callable(f) and n[0].isupper() and getattr(f, "__module__", "") == "__main__"]
    for n in names:
        if n != "V": globals()[n]()

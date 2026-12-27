"""Builds the silly half of the wardrobe: hats, things for your face, clothes, and a pair of wings. Run: python3 tools/blender/make_dressup.py [Name ...]   (pip install bpy)

Hats sit on the hat slot (top of the head, 11 cm over the middle), faces on the face slot (between the eyes, towards -Y), clothes are in the body's own space.
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_gear import *
from make_gear import _torso, _lay
from make_props import _cut
from make_deep import slim
from make_guns import slab

_done = done
def done(name, objs, most=1500, **k): objs = flat(objs); slim(objs, most); _done(name, objs, **k)
def P(a, r, z, sy=1.0): return (r * math.cos(a), r * math.sin(a) * sy, z)
def squash(o, f):
    for v in o.data.vertices: v.co = V(f(v.co))
    return o
def disc(pts, y, t=.004): return loft([[(x, y, z) for x, z in pts], [(x, y - t, z) for x, z in pts]])


def Wing():
    """The right one. Rows of feathers, the long ones at the end."""
    reset(); f = []
    arm = tube([(0, 0, 0), (.14, .015, .10), (.34, .02, .13), (.50, .015, .07)], [.024, .026, .020, .008], 8)
    for row, (n, l0, l1, w, dy, m) in enumerate(((13, .20, .46, .034, .012, "a"), (11, .13, .28, .032, 0, "b"), (9, .07, .14, .030, -.012, "c"))):
        for i in range(n):
            t = i / (n - 1); root = V((.03 + .46 * t, .012 + dy, .02 + .115 * math.sin(math.pi * min(1, t * 1.15)) ** .8)); a = math.radians(-95 + 78 * t ** 1.4)
            d = V((math.cos(a), 0, math.sin(a))); s = V((-d.z, 0, d.x)); L = l0 + (l1 - l0) * math.sin(math.pi * (.25 + .6 * t))
            rings = [[root + d * L * u + s * w * k * q + V((0, .006 * (1 - q * q) + .02 * u * u, 0)) for q in (-1, 0, 1)] + [root + d * L * u + s * w * k * q + V((0, .02 * u * u - .003, 0)) for q in (1, 0, -1)] for u, k in ((0, .5), (.3, .95), (.75, 1), (.94, .7), (1, .15))]
            f.append((m, loft(rings)))
    done("Wing", [join([arm] + [o for m, o in f if m == "c"], "White_Arm"), join([o for m, o in f if m == "b"], "PaintWhite_Mid"), join([o for m, o in f if m == "a"], "Hull_Long")], 2200, ao=.5, dist=.06)

# ---------------------------------------------------------------- hats

def HatChef():
    reset(); band = lathe([(.118, -.03), (.124, -.028), (.122, .055), (.112, .06)], 28); puff = [ball((0, 0, .12), (.13, .13, .075), sub=3)] + [ball(P(k * math.tau / 7, .085, .115), (.072, .072, .07), sub=2) for k in range(7)]
    done("HatChef", [join([band], "White_Band"), fuse(puff, "White_Puff", .008, 5, 900)], ao=.4, sharp=False)

def HatCap():
    reset(); dome = lathe([(.128, -.035), (.131, -.03), (.126, .015), (.105, .055), (.065, .082), (0, .092)], 28); peak = squash(lathe([(.0, 0), (.13, 0), (.132, .004), (.13, .008), (0, .008)], 26), lambda c: (c.x * .86, -.115 + min(c.y, .3) * .95, c.z - .034 - 1.6 * c.x * c.x))
    seams = [tube([P(a, .1285, -.03), P(a, .1275, .016), P(a, .1065, .056), P(a, .066, .0835), (0, 0, .094)], [.0022] * 5, 5) for a in [k * math.pi / 3 + .52 for k in range(6)]]
    done("HatCap", [join([dome, peak], "Paint_Cap"), join(seams + [ball((0, 0, .094), .011, sub=2)], "White_Seams")], ao=.35)

def HatBucket():
    reset(); done("HatBucket", [join([lathe([(.118, -.03), (.19, -.068), (.193, -.062), (.128, -.012), (.112, .068), (.104, .076), (0, .080)], 28)], "Paint_Hat"), join([lathe([(.1235, -.004), (.126, -.003), (.1235, .014), (.121, .013)], 28)], "White_Band")], ao=.4)

def HatSombrero():
    reset(); brim = squash(lathe([(.10, -.03), (.30, -.022), (.315, .02), (.305, .024), (.28, -.006), (.12, -.012), (.095, .06), (.06, .14), (.03, .155), (0, .157)], 34), lambda c: c)
    z = [tube([P(math.tau * k / 40, .272 if k % 2 else .294, -.004 if k % 2 else .008) for k in range(41)], [.0045] * 41, 5)]
    balls = [ball(P(math.tau * k / 16, .312, -.002), .012, sub=1) for k in range(16)]
    done("HatSombrero", [join([brim], "Wool_Straw"), join(z + [ring((0, 0, .004), .110, .008, a=26, b=6)], "Red_Zigzag"), join(balls, "Yellow_Pompoms")], ao=.4)

def HatPirate():
    reset(); dome = lathe([(.120, -.03), (.118, .02), (.095, .06), (.05, .08), (0, .086)], 26)
    def up(k): # three sides folded up
        a0 = k * math.tau / 3 - math.pi / 2; R = []
        for j in range(13):
            t = j / 12 * 2 - 1; a = a0 + t * 1.03; r = .135 + .05 * abs(t) ** 2; h = .10 * (1 - .55 * t * t); R.append([P(a, r - .004, -.036), P(a, r + .012, -.034), P(a, r + .024, h), P(a, r + .018, h + .003)])
        return loft(R)
    sides = [up(k) for k in range(3)]; trim = []
    for k in range(3):
        a0 = k * math.tau / 3 - math.pi / 2; trim.append(tube([P(a0 + t * 1.03, .156 + .05 * t * t, .10 * (1 - .55 * t * t) + .002) for t in [j / 9 - 1 for j in range(19)]], [.0055] * 19, 6))
    y = -.158; skull = [ball((0, y, .038), (.020, .008, .019), sub=2), box((0, y - .001, .018), (.018, .010, .012), bevel=.002)]; bones = [tube([(-.036 * s, y + .003, .006), (.036 * s, y - .006, .056)], [.004] * 2, 6) for s in (1, -1)]
    holes = [ball((s * .0075, y - .0065, .039), (.005, .003, .006), sub=1) for s in (1, -1)]
    done("HatPirate", [join([dome] + sides, "Black_Felt"), join(trim, "Gold_Trim"), join(skull + bones, "White_Skull"), join(holes, "Black_Holes")], 2000, ao=.45)

def HatFez():
    reset(); done("HatFez", [join([lathe([(.108, -.03), (.112, -.028), (.090, .10), (.084, .104), (0, .105)], 28)], "RoyalRed_Fez"), join([tube([(0, 0, .108), (.05, -.01, .112), (.095, -.016, .098), (.108, -.018, .04)], [.003, .003, .003, .003], 5), cone((.108, -.018, .046), (.110, -.018, -.01), .006, .013, 9), ball((0, 0, .106), .007, sub=1)], "Gold_Tassel")], ao=.35)

def HatHalo():
    reset(); done("HatHalo", [join([ring((0, .01, .13), .105, .013, (6, 0, 0), 32, 10)], "Yellow_Ring"), join([tube([(0, .115, .125), (0, .135, .06), (0, .125, -.02)], [.0025] * 3, 5)], "Metal_Wire")], ao=.1)

def HatHorns():
    reset(); done("HatHorns", [join(flat(both(tube([(.066, -.045, .02), (.088, -.055, .06), (.090, -.062, .10), (.068, -.066, .135)], [.024, .020, .013, .002], 10))), "Red_Horns"), join([tube([P(a, .118, -.02 + .062 * math.sin(a)) for a in [math.pi * j / 12 for j in range(13)]], [.006] * 13, 6)], "Black_Band")], ao=.3)

def HatBunnyEars():
    reset(); ear = both(squash(ball((.052, 0, .135), (.036, .018, .115), sub=3), lambda c: (c.x + .25 * max(0, c.z - .1) ** 1.3, c.y + .10 * max(0, c.z - .14), c.z))); inn = both(squash(ball((.052, -.011, .135), (.022, .012, .090), sub=3), lambda c: (c.x + .25 * max(0, c.z - .1) ** 1.3, c.y + .10 * max(0, c.z - .14), c.z)))
    done("HatBunnyEars", [join(flat(ear) + [tube([P(a, .12, -.02 + .07 * math.sin(a), .3) for a in [math.pi * j / 12 for j in range(13)]], [.008] * 13, 6)], "White_Ears"), join(flat(inn), "Pink_Inside")], ao=.35, sharp=False)

def HatCone():
    reset(); r = lambda z: .108 - .32 * (z + .03); done("HatCone", [join([box((0, 0, -.036), (.27, .27, .014), bevel=.006), lathe([(r(-.03), -.03), (r(.05), .05), (r(.05) - .0005, .0505), (r(.24), .24), (r(.24) - .006, .243), (0, .243)], 26)], "Orange_Cone"), join([lathe([(r(a) + .001, a), (r(a) + .003, a + .001), (r(b) + .003, b), (r(b) + .001, b + .001)], 26) for a, b in ((.03, .075), (.125, .160))], "White_Stripes")], ao=.35)

def HatDuck():
    """A rubber duck. It lives there now."""
    reset(); body = [squash(ball((0, .01, .035), (.085, .105, .065), sub=3), lambda c: (c.x, c.y, c.z + 1.8 * max(0, c.y - .04) ** 1.4)), ball((0, -.05, .125), (.056, .056, .054), sub=3), ball((0, -.03, .08), (.045, .045, .045), sub=2)]
    wings = both(ball((.078, .025, .045), (.018, .055, .034), (12, 0, 8), sub=2)); beak = [squash(ball((0, -.112, .118), (.030, .028, .012), sub=2), lambda c: (c.x, c.y, c.z + 6 * c.x * c.x))]
    eyes = both(ball((.030, -.094, .138), (.009, .006, .011), sub=2))
    done("HatDuck", [fuse(body + flat(wings), "Yellow_Duck", .007, 5, 1100), join(beak, "Orange_Beak"), join(flat(eyes), "Black_Eyes")], ao=.35, sharp=False)

def HatBanana():
    """A peel, thrown up and landed well."""
    reset(); leg = []
    for k in range(4):
        a = k * math.tau / 4 + .4; path = [(.012, .165), (.045, .13), (.085, .07), (.125, .02), (.165, -.035), (.19, -.10)]; w = [.35, .5, .42, .36, .26, .06]; R = []
        for (r, z), q in zip(path, w): R.append([P(a + t * q, r + d, z + d * .7) for t, d in ((-1, 0), (-.5, .006), (0, .008), (.5, .006), (1, 0), (.5, -.002), (0, .001), (-.5, -.002))])
        leg.append(loft(R))
    done("HatBanana", [join(leg, "Yellow_Peel"), join([cyl((0, 0, .155), (.008, 0, .20), .013, .010, 8, .002)], "OldGold_Stalk")], ao=.4, sharp=False)

def HatPlant():
    reset(); pot = lathe([(.10, -.03), (.115, .055), (.128, .057), (.130, .085), (.118, .086), (.112, .070), (0, .070)], 24); leaves = []
    for k in range(9):
        a = k * 2.4; h = .10 + .013 * k; L = .10 + .01 * (k % 3); R = []
        for u, w in ((0, .006), (.3, .022), (.65, .024), (1, .002)):
            c = V((math.cos(a) * L * u, math.sin(a) * L * u, .07 + h * u ** .7)); s = V((-math.sin(a), math.cos(a), 0)) * w; R.append([c - s, c + V((0, 0, .006 * (1 - u))), c + s, c - V((0, 0, .002))])
        leaves.append(loft(R))
    done("HatPlant", [join([pot], "Brick_Pot"), join([cyl((0, 0, .066), (0, 0, .074), .112, seg=20)], "Dirt_Soil"), join(leaves, "Leaf_Leaves")], ao=.4)

def SpaceHelmet():
    """A fish bowl with a gold visor pushed up."""
    reset(); o = ball((0, .002, -.075), (.205, .215, .205), sub=4); o = _cut(o, box((0, -.20, -.095), (.29, .23, .235), bevel=.05)); o = _cut(o, box((0, 0, -.40), (.6, .6, .34), bevel=0)); o = _cut(o, ball((0, .002, -.075), (.192, .202, .192), sub=4))
    visor = _cut(_cut(ball((0, -.004, -.050), (.210, .224, .206), sub=4), ball((0, .000, -.055), (.202, .214, .200), sub=4)), box((0, -.17, .085), (.30, .24, .13), bevel=.01), "INTERSECT")
    collar = [ring((0, 0, -.232), .150, .016, (0, 0, 0), 30, 8)]; ears = both(cyl((.200, .0, -.07), (.222, 0, -.07), .042, seg=20, bevel=.006)); lamp = both(cyl((.165, -.105, .015), (.170, -.150, .010), .020, seg=14, bevel=.003)); lens = both(cyl((.170, -.150, .010), (.1705, -.153, .010), .016, seg=14))
    done("SpaceHelmet", [join([o], "White_Shell"), join([visor], "Gold_Visor"), join(collar + flat(ears) + flat(lamp), "Hull_Rings"), join(flat(lens), "Light_Lamps")], 2300, ao=.4)

def HatFedora():
    reset(); f = lambda c: (c.x * .92, c.y * 1.06, c.z + (.22 * abs(c.x) ** 1.6 if abs(c.z + .03) < .03 else 0) - (1.6 * max(0, .055 - abs(c.x)) * max(0, (c.z - .06) / .06) ** 1.0 * .35 if c.z > .05 else 0) - .10 * max(0, -c.y - .1))
    hat = squash(lathe([(.10, -.036), (.198, -.034), (.202, -.029), (.196, -.025), (.122, -.026), (.116, .03), (.100, .088), (.080, .104), (.045, .108), (.02, .108), (0, .108)], 34), f)
    band = squash(lathe([(.1205, -.022), (.124, -.021), (.119, .010), (.115, .009)], 34), lambda c: (c.x * .92, c.y * 1.06, c.z))
    done("HatFedora", [join([hat], "Paint_Felt"), join([band], "White_Band")], ao=.45)

def HatPolice(): HatCaptain("HatPolice", "Uniform_Top", "Zinc_Badge")
def HatCaptain(name="HatCaptain", top_="White_Top", badge_="Gold_Badge"):
    reset(); top = squash(lathe([(.125, -.03), (.126, .012), (.165, .045), (.163, .055), (.12, .064), (0, .068)], 30), lambda c: (c.x, c.y, c.z - .16 * c.y)); peak = squash(lathe([(0, 0), (.13, 0), (.13, .006), (0, .006)], 26), lambda c: (c.x * .92, -.075 + c.y * .75, -.030 + .35 * min(0, c.y + .02)))
    band = lathe([(.1262, -.03), (.129, -.028), (.129, .008), (.1262, .010)], 30); y = -.145
    badge = [cyl((0, -.133, .020), (0, -.142, .022), .020, seg=16, bevel=.002)] + [tube([(0, y, .034), (0, y, .006)], [.0028] * 2, 5), tube([(-.014, y, .014), (0, y - .001, .006), (.014, y, .014)], [.0028] * 3, 5)]; rope = tube([P(-math.pi / 2 + t, .131, -.012) for t in [j / 8 * 1.1 - .55 for j in range(9)]], [.004] * 9, 6)
    done(name, [join([top], top_), join([peak, band], "Black_Band"), join(badge[:1] + [rope], badge_), join(badge[1:], "Black_Anchor")], ao=.4)

def HatJester():
    reset(); L = []
    for k, c in enumerate("abcabc"[:5]):
        a = k * math.tau / 5 - math.pi / 2; o = tube([P(a, .05, .0), P(a, .085, .055), P(a, .145, .085), P(a, .195, .045), P(a, .205, -.02)], [.088, .062, .042, .026, .010], 12); L.append((k % 2, o, ball(P(a, .206, -.034), .017, sub=2)))
    band = lathe([(.118, -.045), (.128, -.042), (.128, -.015), (.116, -.01)], 28)
    done("HatJester", [join([o for c, o, b in L if c == 0] + [band], "Purple_Hat"), join([o for c, o, b in L if c == 1], "Green_Hat"), join([b for c, o, b in L], "Gold_Bells")], ao=.45, sharp=False)

def HatGrad():
    reset(); done("HatGrad", [join([lathe([(.122, -.04), (.127, -.036), (.120, .03), (.10, .05), (0, .055)], 26), box((0, 0, .064), (.27, .27, .012), (0, 0, 45), bevel=.003)], "Black_Cap"), join([ball((0, 0, .072), .009, sub=1), tube([(0, 0, .073), (.07, -.05, .074), (.125, -.085, .066), (.130, -.088, .0)], [.0028] * 4, 5), cone((.130, -.088, .006), (.131, -.088, -.055), .006, .014, 9)], "Gold_Tassel")], ao=.35)

def HatCheese():
    reset(); c = loft([[(-.135, -.13, z0), (.135, -.13, z0), (0, .16, z0)] for z0 in (-.035, .065)]); holes = [ball(p, r, sub=2) for p, r in (((-.06, -.13, .02), .026), ((.03, -.135, .038), .018), ((.085, -.12, -.005), .022), ((-.02, .02, .068), .030), ((.045, -.06, .070), .022), ((-.06, -.05, .066), .018), ((.075, .01, .01), .020), ((-.05, .055, .02), .018))]
    for h in holes: c = _cut(c, h)
    done("HatCheese", [join([c], "Yellow_Cheese")], ao=.6, dist=.05)

def HatLamp():
    reset(); shade_ = lathe([(.165, -.05), (.170, -.05), (.105, .115), (.100, .115)], 24); done("HatLamp", [join([shade_], "Bone_Shade"), join([ring((0, 0, -.05), .168, .0045, a=28, b=6), ring((0, 0, .115), .103, .004, a=24, b=6)], "Gold_Rim"), join([ball((0, 0, .07), .032, sub=2)], "Light_Bulb")], ao=.3)

def HatFin():
    reset(); fin = loft([[(w * q, y + d * q * q, z) for q, d in ((-1, 0), (0, 0), (1, 0))] + [(0, y1, z)] for z, w, y, d, y1 in ((-.02, .028, .11, 0, -.12), (.05, .020, .10, 0, -.055), (.11, .012, .105, 0, .015), (.165, .003, .125, 0, .090))])
    base = lathe([(.122, -.03), (.126, -.024), (.110, .03), (.075, .055), (0, .068)], 26); done("HatFin", [join([base, fin], "Slate_Fin")], ao=.35, sharp=False)

def HatCactus():
    reset(); f = lambda o: squash(o, lambda c: c)
    def bar(p, r): return tube(p, r, 12)
    c = [bar([(0, 0, -.02), (0, 0, .08), (0, 0, .17), (0, 0, .20)], [.050, .052, .046, .012]), bar([(.03, 0, .06), (.09, 0, .065), (.10, 0, .12), (.10, 0, .14)], [.022, .024, .022, .006]), bar([(-.03, 0, .09), (-.085, 0, .095), (-.092, 0, .14), (-.092, 0, .155)], [.020, .021, .019, .006])]
    spikes = []
    for k in range(34):
        a = k * 2.4; z = .0 + .175 * k / 34; r = .050 if z < .15 else .040; p = V(P(a, r, z)); d = V(P(a, .022, .006)); spikes.append(cone(tuple(p), tuple(p + d), .0022, 0, 4))
    fl = [ball((math.cos(a) * .016, math.sin(a) * .016, .205), (.013, .013, .008), sub=1) for a in [k * math.tau / 5 for k in range(5)]]
    done("HatCactus", [join(c, "Leaf_Cactus"), join(spikes, "White_Spikes"), join(fl, "Pink_Flower")], ao=.4)

def HatAntenna():
    reset(); done("HatAntenna", [join([tube([P(a, .118, -.02 + .066 * math.sin(a), .3) for a in [math.pi * j / 12 for j in range(13)]], [.007] * 13, 6)] + flat(both(tube([(.045 + .008 * math.sin(k * 1.6), .008 * math.cos(k * 1.6), .035 + .0065 * k) for k in range(25)], [.0028] * 25, 5))), "Metal_Springs"), join(flat(both(ball((.045, 0, .205), .026, sub=2))), "NeonGreen_Balls")], ao=.2)

def HatMushroom():
    reset(); cap = lathe([(.05, -.03), (.15, -.045), (.185, -.028), (.178, .02), (.135, .075), (.07, .105), (0, .113)], 30); dots = []
    for k in range(11):
        a = k * 2.4; t = .15 + .75 * k / 11; r, z = .178 * math.sin(t * 1.5), -.02 + .135 * math.cos(t * 1.5); dots.append(ball(P(a, r, z), (.026 - .008 * (k % 3), .026 - .008 * (k % 3), .012), (0, math.degrees(t * 1.35), math.degrees(a)), sub=2))
    done("HatMushroom", [join([cap], "Red_Cap"), join(dots, "White_Dots")], ao=.4, sharp=False)

def HatToast():
    """Praise it."""
    reset(); out = [(-.10, 0), (.10, 0), (.10, .10), (.118, .125), (.112, .16), (.07, .178), (-.07, .178), (-.112, .16), (-.118, .125), (-.10, .10)]
    sl = [disc([(x, z - .02) for x, z in out], .02, .035)]; inn = [disc([(x * .86, (z - .09) * .86 + .072) for x, z in out], .0215, .038)]; butter = [box((.01, -.022, .075), (.055, .012, .05), (0, 12, 0), bevel=.005)]
    done("HatToast", [join(sl, "Plank_Crust"), join(inn, "Bone_Bread"), join(butter, "Yellow_Butter")], ao=.3)

# ---------------------------------------------------------------- faces

def FaceMonocle():
    reset(); done("FaceMonocle", [join([ring((.0385, -.012, 0), .032, .0042, (90, 0, 0), 24, 8), tube([(.070, -.012, -.004), (.088, -.004, -.06), (.095, .004, -.13), (.085, .0, -.20)], [.0018] * 4, 5)], "Gold_Rim"), join([ball((.0385, -.012, 0), (.030, .003, .030), sub=2)], "Glass_Lens")], ao=.1)

def FaceMoustache():
    reset(); done("FaceMoustache", [join(flat(both(tube([(.034, -.030, -.052), (.060, -.026, -.066), (.092, -.008, -.060), (.112, .006, -.036), (.104, .004, -.020)], [.010, .016, .013, .007, .002], 10))), "Black_Hair")], ao=.3, sharp=False)

def FaceBeard():
    reset(); L = []
    for k in range(17):
        a = math.radians(-82 + 164 * k / 16); x, y = .112 * math.sin(a), .118 - .142 * math.cos(a); drop = .15 * math.cos(a * .8); L.append(tube([(x, y, -.050 - .03 * math.cos(a)), (x * 1.04, y - .014, -.10 - drop * .3), (x * .8, y - .010, -.11 - drop)], [.018, .024, .004], 7))
    done("FaceBeard", [join(L, "White_Beard")], 1700, ao=.55, dist=.04, sharp=False)

def FaceHearts():
    reset(); h = lambda s: [((s * .040 + .0021 * 16 * math.sin(t) ** 3), .0021 * (13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t))) for t in [k * math.tau / 26 for k in range(26)]]
    fr = [disc([(s * .040 + (x - s * .040) * 1.18, z * 1.18) for x, z in h(s)], -.004, .006) for s in (1, -1)]; ln = [disc(h(s), -.007, .006) for s in (1, -1)]; arms = flat(both(tube([(.076, -.004, .008), (.110, .012, .010), (.118, .09, .010)], [.004] * 3, 6)))
    done("FaceHearts", [join(fr + arms + [cyl((-.010, -.006, .008), (.010, -.006, .008), .004, seg=8)], "Paint_Frame"), join(ln, "Black_Lens")], ao=.1)

def FaceStars():
    reset(); h = lambda s, k: [(s * .042 + (.040 if i % 2 == 0 else .019) * k * math.sin(i * math.pi / 5), (.040 if i % 2 == 0 else .019) * k * math.cos(i * math.pi / 5)) for i in range(10)]
    fr = [disc(h(s, 1.18), -.004, .006) for s in (1, -1)]; ln = [disc(h(s, .86), -.007, .006) for s in (1, -1)]; arms = flat(both(tube([(.080, -.004, .012), (.112, .012, .012), (.118, .09, .010)], [.004] * 3, 6)))
    done("FaceStars", [join(fr + arms, "Paint_Frame"), join(ln, "Black_Lens")], ao=.1)

def FaceClown():
    """The nose is right there. It had to happen."""
    reset(); done("FaceClown", [join([ball((0, -.066, -.150), .040, sub=3)], "Red_Nose"), join(flat(both(ball((.078, -.004, -.034), (.022, .012, .020), sub=2))), "Pink_Cheeks")], ao=.15, sharp=False)

def FaceSnorkel():
    reset(); fr = _cut(ball((0, .010, .002), (.100, .046, .052), sub=4), box((0, .07, 0), (.4, .08, .3), bevel=0)); fr = _cut(fr, box((0, -.03, .002), (.150, .06, .066), bevel=.014)); lens = [disc([(.074 * math.cos(a) , .002 + .032 * math.sin(a)) for a in [k * math.tau / 20 for k in range(20)]], -.018, .003)]
    pipe = tube([(.045, -.035, -.10), (.085, -.030, -.10), (.125, -.004, -.06), (.135, .010, .05), (.128, .014, .19), (.110, .012, .215)], [.011] * 6, 10); strap = tube([(.128 * math.cos(a), .128 + .150 * math.sin(a), .004) for a in [math.radians(-70 + 320 * j / 16) for j in range(17)]], [.007] * 17, 6)
    done("FaceSnorkel", [join([fr, strap], "Black_Mask"), join(lens, "Glass_Lens"), join([pipe], "NeonOrange_Pipe")], ao=.25)

def FacePatch():
    reset(); done("FacePatch", [join([squash(ball((.0385, -.006, -.002), (.034, .010, .036), sub=2), lambda c: c), tube([(-.118, .06, .062), (-.07, .004, .046), (0, -.012, .030), (.0385, -.010, .020), (.085, .004, -.006), (.128, .07, -.03)], [.004] * 6, 6)], "Black_Patch")], ao=.15)

def FaceGas():
    reset(); m = _cut(ball((0, .100, -.040), (.142, .150, .150), sub=4), box((0, .24, -.04), (.5, .32, .5), bevel=0)); m = _cut(m, ball((0, .108, -.040), (.131, .142, .140), sub=4))
    for s in (1, -1): m = _cut(m, cyl((s * .042, -.09, .002), (s * .042, .05, .002), .030, seg=20))
    eyes = [ring((s * .042, -.024 + .012, .002), .033, .007, (90, 0, 0), 22, 8) for s in (1, -1)]; lens = [cyl((s * .042, -.010, .002), (s * .042, -.013, .002), .031, seg=20) for s in (1, -1)]
    can = [cyl((0, -.045, -.10), (0, -.135, -.135), .046, seg=22, bevel=.005)] + flat(both(cyl((.075, -.018, -.100), (.112, -.060, -.120), .032, seg=18, bevel=.004)))
    done("FaceGas", [join([m], "Rubber_Mask"), join(eyes, "Gunmetal_Rings"), join(lens, "Glass_Lens"), join(can, "Olive_Cans")], 2100, ao=.35)

def Face3D():
    reset(); fr = disc([(-.085, -.030), (-.02, -.030), (-.008, -.010), (.008, -.010), (.02, -.030), (.085, -.030), (.088, .032), (-.088, .032)], -.004, .004); arms = flat(both(loft([[(.086, -.006, z), (.088, -.006, z), (.120, .09, z), (.118, .09, z)] for z in (.0, .026)])))
    done("Face3D", [join([fr] + arms, "White_Card"), join([box((.046, -.0085, .002), (.056, .002, .040), bevel=0)], "Red_Lens"), join([box((-.046, -.0085, .002), (.056, .002, .040), bevel=0)], "PaintBlue_Lens")], ao=.05)

def FacePixel():
    reset(); u = .0115; rows = ["11111111111111111", ".111111.1.111111.", ".11w111...11w111.", "..1111.....1111.."]; b, w = [], []
    for j, r in enumerate(rows):
        for i, c in enumerate(r):
            if c != ".": (w if c == "w" else b).append(box(((i - 8) * u, -.010, .020 - j * u), (u, .010, u), bevel=0))
    done("FacePixel", [join(b, "Black_Pixels"), join(w, "White_Pixels")], ao=0)

def FaceGoggles():
    reset(); s = []
    for k in (1, -1): s += [lathe([(.036, 0), (.040, .004), (.040, .030), (.034, .034), (.028, .034), (.028, .002)], 22)]; squash(s[-1], lambda c, k=k: (c.x + k * .042, -c.z + .004, c.y))
    bolts = [ball((k * .042 + .034 * math.cos(a), -.030, .034 * math.sin(a)), .0035, sub=1) for k in (1, -1) for a in [i * math.tau / 8 for i in range(8)]]; strap = tube([(.130 * math.cos(a), .128 + .150 * math.sin(a), .004) for a in [math.radians(-62 + 304 * j / 16) for j in range(17)]], [.009] * 17, 6)
    done("FaceGoggles", [join(s + bolts, "Copper_Rims"), join([cyl((k * .042, -.018, 0), (k * .042, -.022, 0), .030, seg=20) for k in (1, -1)], "NeonGreen_Lens"), join([strap, box((0, -.010, 0), (.02, .01, .012), bevel=.002)], "Leather_Strap")], ao=.3)

def FaceCucumber():
    reset(); done("FaceCucumber", [join([cyl((s * .040, .0, .002), (s * .043, -.013, .004), .036, seg=22, bevel=.003) for s in (1, -1)], "Green_Peel"), join([cyl((s * .0428, -.012, .004), (s * .0431, -.0148, .004), .031, seg=22) for s in (1, -1)], "Bone_Inside")], ao=.15)

def FaceLolly():
    reset(); done("FaceLolly", [join([tube([(.040, -.012, -.088), (.115, -.105, -.112)], [.0042, .0042], 8)], "White_Stick"), join([ball((.130, -.123, -.117), .033, sub=3)], "NeonPink_Lolly"), join([ring((.130, -.123, -.117), .0325, .0035, (90 * k, 45, 0), 20, 6) for k in (0, 1)], "White_Swirl")], ao=.15, sharp=False)

# ---------------------------------------------------------------- clothes

def Suit():
    """A sharp suit: lapels, a white shirt, a tie and a flower."""
    reset(); body = _torso([(-.140, .004), (-.150, .013), (-.20, .017), (-.27, .022), (-.31, .034), (-.345, .036), (-.40, .020), (-.46, .018), (-.515, .022), (-.518, .010)], 30)
    front = lambda x, z, lift: _on(body, x, z, lift)
    shirt = _panel(body, [(-.048, -.150), (.048, -.150), (.0, -.335)], .0018); lap = []
    for s in (1, -1): lap.append(_panel(body, [(s * .050, -.146), (s * .092, -.185), (s * .070, -.205), (s * .082, -.215), (s * .003, -.345)], .0048))
    tie = _panel(body, [(-.012, -.158), (.012, -.158), (.008, -.178), (.017, -.300), (0, -.325), (-.017, -.300), (-.008, -.178)], .0065); btn = [ball(front(0, z, .005), .0065, sub=1) for z in (-.37, -.42)]
    fl = [ball(front(.098 + .010 * math.cos(a), -.232 + .010 * math.sin(a), .012), .008, sub=1) for a in [k * math.tau / 5 for k in range(5)]]; hk = _panel(body, [(-.115, -.225), (-.072, -.225), (-.078, -.206), (-.090, -.216), (-.102, -.204)], .005)
    done("Suit", [join([body] + lap, "Paint_Suit"), join([shirt, hk], "White_Shirt"), join([tie] + fl, "RoyalRed_Tie"), join(btn, "Black_Buttons")], 1900, ao=.4)

def _on(body, x, z, lift):
    hit, at, no, i = body.ray_cast(V((x, -.6, z)), V((0, 1, 0))); return (x, (at.y if hit else -.1) - lift, z)
def _panel(body, pts, lift, t=.003, fine=4):
    """A flat piece of cloth that follows the chest."""
    out = []
    for a, b in zip(pts, pts[1:] + pts[:1]):
        for k in range(fine): out.append((a[0] + (b[0] - a[0]) * k / fine, a[1] + (b[1] - a[1]) * k / fine))
    c = (sum(p[0] for p in out) / len(out), sum(p[1] for p in out) / len(out)); bm = bmesh.new(); rows = []
    for q in (0, .5, 1): rows.append([bm.verts.new(_on(body, c[0] + (x - c[0]) * max(q, .001), c[1] + (z - c[1]) * max(q, .001), lift)) for x, z in out])
    rim = [bm.verts.new((v.co.x, v.co.y + lift + t, v.co.z)) for v in rows[-1]]; rows.append(rim); n = len(out)
    for a, b in zip(rows, rows[1:]):
        for i in range(n): bm.faces.new((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]))
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.0004); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); me = bpy.data.meshes.new("p"); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new("p", me); bpy.context.collection.objects.link(o); return o

def Poncho():
    reset(); f = lambda c: c
    def wave(z, r, amp): return [P(a, (r + amp * math.sin(a * 7)) * (1 if True else 1), z, .98) for a in [k * math.tau / 42 for k in range(42)]]
    rows = [(-.135, .100, 0), (-.150, .125, 0), (-.20, .205, .003), (-.28, .232, .008), (-.36, .245, .014)]; o = loft([[(x, y + .02, z) for x, y, z in wave(*r)] for r in rows] + [[(x * .97, y * .97 + .02, z + .004) for x, y, z in wave(*r)] for r in rows[::-1]], None, (False, False))
    st = [loft([[(x * 1.012, y * 1.012 + .02, z) for x, y, z in wave(z0, r0, a0)], [(x * 1.012, y * 1.012 + .02, z) for x, y, z in wave(z1, r1, a1)]], None, (False, False)) for (z0, r0, a0), (z1, r1, a1) in (((-.245, .2215, .006), (-.262, .2265, .007)), ((-.315, .2372, .011), (-.337, .2408, .013)))]
    fr = []
    for k in range(42): a = k * math.tau / 42; r = .243 + .014 * math.sin(a * 7); p = V(P(a, r, -.358, .98)) + V((0, .02, 0)); fr.append(cone(tuple(p), tuple(p + V((0, 0, -.026))), .0045, .003, 4))
    done("Poncho", [join([o], "Paint_Poncho"), join(st + fr, "Wool_Stripes")], 2300, ao=.45)

def Hawaii():
    reset(); body = _torso([(-.142, .008), (-.150, .015), (-.20, .018), (-.27, .023), (-.31, .034), (-.345, .036), (-.40, .021), (-.46, .020), (-.505, .024), (-.508, .012)], 30); petals, hearts = [], []
    for k, (x, z) in enumerate(((-.10, -.20), (.085, -.255), (-.055, -.30), (.105, -.37), (-.11, -.40), (.03, -.445), (-.02, -.20))):
        for side in (1, -1):
            for i in range(5):
                a = i * math.tau / 5 + k; p = V((x + .019 * math.cos(a), 0, z + .019 * math.sin(a))); hit, at, no, j = body.ray_cast(V((p.x, -.6 * side, p.z)), V((0, side, 0)))
                if hit: petals.append(ball(tuple(at + no * .001), (.014, .003, .012), (0, -math.degrees(a), 0), sub=1))
            hit, at, no, j = body.ray_cast(V((x, -.6 * side, z)), V((0, side, 0)))
            if hit: hearts.append(ball(tuple(at + no * .003), (.007, .003, .007), sub=1))
    col = both(_panel(body, [(.012, -.150), (.075, -.140), (.080, -.185), (.035, -.200)], .006)); btn = [ball(_on(body, 0, z, .003), .005, sub=1) for z in (-.24, -.30, -.36, -.42)]
    done("Hawaii", [join([body] + flat(col), "Paint_Shirt"), join(petals + btn, "White_Flowers"), join(hearts, "Yellow_Hearts")], 2300, ao=.35)

def SpaceSuit():
    reset(); body = _torso([(-.130, .010), (-.140, .030), (-.18, .038), (-.25, .040), (-.255, .034), (-.262, .040), (-.33, .038), (-.335, .031), (-.343, .038), (-.42, .038), (-.50, .036), (-.545, .030), (-.550, .012)], 34); y = _on(body, 0, -.26, 0)[1]
    pack = [box((0, .235, -.265), (.24, .10, .26), bevel=.028)]; box_ = [box((0, y - .012, -.27), (.115, .036, .075), bevel=.008)]; bt = [cyl((x, y - .028, z), (x, y - .035, z), .008, seg=10, bevel=.001) for x, z in ((-.035, -.255), (-.012, -.255))]; bt2 = [cyl((.018 + .02 * k, y - .028, -.255), (.018 + .02 * k, y - .035, -.255), .007, seg=10) for k in range(2)] + [box((0, y - .030, -.288), (.085, .004, .018), bevel=.001)]
    hose = flat(both(tube([(.055, y - .010, -.275), (.13, y - .03, -.31), (.19, -.05, -.30), (.205, .10, -.25), (.125, .215, -.20)], [.011] * 5, 8))); col = [ring((0, .02, -.130), .118, .015, a=28, b=8), _torso([(-.440, .040), (-.442, .046), (-.462, .046), (-.464, .040)], 34)]
    done("SpaceSuit", [join([body] + pack, "White_Suit"), join(box_ + col, "Hull_Rings"), join(hose, "NeonOrange_Hose"), join(bt, "Red_Buttons"), join(bt2, "NeonBlue_Buttons")], 2700, ao=.4)

def PirateCoat():
    reset(); body = _torso([(-.140, .006), (-.150, .016), (-.20, .021), (-.27, .022), (-.33, .020), (-.40, .024), (-.46, .034), (-.53, .052), (-.585, .066), (-.588, .050)], 34)
    vest = _panel(body, [(-.055, -.148), (.055, -.148), (.045, -.40), (0, -.44), (-.045, -.40)], .0015); tr, bt = [], []
    for s in (1, -1):
        tr.append(tube([_on(body, s * x, z, .004) for x, z in ((.058, -.150), (.056, -.23), (.052, -.32), (.047, -.41), (.056, -.50), (.070, -.575))], [.006] * 6, 6)); bt += [ball(_on(body, s * .080, -.19 - .055 * k, .003), (.009, .005, .009), sub=1) for k in range(5)]
    belt = _torso([(-.405, .027), (-.407, .034), (-.435, .037), (-.438, .029)], 34); y = _on(body, 0, -.42, 0)[1]; buckle = [box((0, y - .012, -.421), (.052, .010, .046), bevel=.003)]
    ruff = [ball((x, _on(body, x, z, 0)[1] - .006, z), (.022, .012, .016), sub=2) for x, z in ((-.018, -.160), (.018, -.160), (-.013, -.182), (.013, -.182), (0, -.204))]
    done("PirateCoat", [join([body], "Paint_Coat"), join([vest, belt], "Black_Vest"), join(tr + bt + buckle, "Gold_Trim"), join(ruff, "White_Ruff")], 2700, ao=.45)

def Cape():
    reset(); R = []
    for z, w, y, amp in ((-.135, .115, .105, 0), (-.20, .175, .165, .004), (-.30, .20, .20, .010), (-.42, .225, .235, .016), (-.56, .25, .275, .022), (-.60, .255, .285, .024)):
        R.append([(w * t, y - .10 * abs(t) ** 2.4 + amp * math.cos(t * 13), z) for t in [k / 12 - 1 for k in range(25)]] + [(w * t, y - .10 * abs(t) ** 2.4 + amp * math.cos(t * 13) + .006, z) for t in [1 - k / 12 for k in range(25)]])
    clasp = [ball((s * .062, -.085, -.150), .014, sub=2) for s in (1, -1)] + [tube([(-.062, -.088, -.150), (0, -.102, -.168), (.062, -.088, -.150)], [.0035] * 3, 6)]; cord = flat(both(tube([(.062, -.085, -.148), (.10, -.03, -.135), (.112, .05, -.130), (.10, .105, -.135)], [.010] * 4, 7)))
    done("Cape", [join([loft(R)] + cord, "Paint_Cape"), join(clasp, "Gold_Clasp")], ao=.45)

def Dungarees():
    reset(); low = _torso([(-.318, .020), (-.322, .034), (-.36, .034), (-.42, .021), (-.50, .019), (-.555, .016), (-.560, .004)], 30); up = _torso([(-.20, .010), (-.21, .013), (-.27, .018), (-.31, .036), (-.36, .036), (-.365, .010)], 30); bib = _panel(up, [(-.072, -.205), (.072, -.205), (.095, -.37), (-.095, -.37)], .003); pocket = _panel(up, [(-.040, -.25), (.040, -.25), (.036, -.305), (0, -.318), (-.036, -.305)], .008)
    st = []
    for s in (1, -1):
        pts = [(s * .055, -.225), (s * .070, -.17)]; front = [_on(up, x, z, .004) for x, z in pts]; st.append(tube(front + [(s * .092, -.03, -.130), (s * .088, .07, -.133), (s * .070, .150, -.20), (s * .04, .175, -.30), (s * .03, .178, -.36)], [.012] * 7, 6))
    bt = [ball(_on(up, s * .055, -.225, .012), (.012, .006, .012), sub=2) for s in (1, -1)]; bpy.data.objects.remove(up)
    done("Dungarees", [join([low, bib, pocket] + st, "PaintBlue_Denim"), join(bt, "Gold_Buttons")], 1900, ao=.45)

def HiVis():
    reset(); body = _torso([(-.150, .006), (-.156, .014), (-.20, .018), (-.27, .022), (-.31, .034), (-.345, .036), (-.40, .020), (-.46, .019), (-.500, .021), (-.503, .010)], 30); bands = [_torso([(z, o), (z - .002, o + .004), (z - .028, o + .004), (z - .030, o)], 30) for z, o in ((-.305, .0335), (-.43, .0195))]
    st = [tube([_on(body, s * x, z, .003) for x, z in ((.075, -.165), (.078, -.22), (.075, -.30))], [.010] * 3, 6) for s in (1, -1)]; zip_ = tube([_on(body, 0, z, .002) for z in (-.17, -.25, -.33, -.41, -.49)], [.004] * 5, 5)
    done("HiVis", [join([body], "NeonGreen_Vest"), join(bands + st, "Silver_Bands"), join([zip_], "Black_Zip")], ao=.35)

ALL = [Wing, HatChef, HatCap, HatBucket, HatSombrero, HatPirate, HatFez, HatHalo, HatHorns, HatBunnyEars, HatCone, HatDuck, HatBanana, HatPlant, SpaceHelmet, HatFedora, HatCaptain, HatPolice, HatJester, HatGrad, HatCheese, HatLamp, HatFin, HatCactus, HatAntenna, HatMushroom, HatToast,
       FaceMonocle, FaceMoustache, FaceBeard, FaceHearts, FaceStars, FaceClown, FaceSnorkel, FacePatch, FaceGas, Face3D, FacePixel, FaceGoggles, FaceCucumber, FaceLolly, Suit, Poncho, Hawaii, SpaceSuit, PirateCoat, Cape, Dungarees, HiVis]
if __name__ == "__main__":
    for f in ALL:
        if len(sys.argv) < 2 or f.__name__ in sys.argv[1:]: f()

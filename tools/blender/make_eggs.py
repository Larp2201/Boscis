"""What's hidden all over the place: a duck, a gnome, a toaster, the banana in the sky, a fish on a plank and a button.
Run: python3 tools/blender/make_eggs.py [Name ...]   Front = -Y (Unity's +Z)."""
import os, sys, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
from make_props import cyl, lathe
from make_town import mesh
from make_island import b, bar, out
T = math.tau

def Duck():
    """A rubber duck, .30 long."""
    reset(); o = ball((0, .01, .085), (.115, .150, .088), sub=4)
    for v in o.data.vertices:
        if v.co.y > .06: v.co.z += (v.co.y - .06) ** 1.5 * 2.2; v.co.x *= 1 - (v.co.y - .06) * 2.2
    head = ball((0, -.075, .205), (.076, .078, .074), sub=4); wing = [ball((s * .108, .025, .105), (.022, .078, .046), (12, 0, s * 8), 3) for s in (1, -1)]
    body = fuse([o, head, tube([(0, -.05, .12), (0, -.07, .19)], [.075, .06])] + wing, "Yellow_Body", .006, 3, 3200)
    bill = [ball((0, -.158, .196), (.036, .038, .010), (8, 0, 0), 3), ball((0, -.150, .184), (.030, .030, .008), (14, 0, 0), 3)]
    eye = [ball((s * .040, -.135, .226), (.013, .009, .015), sub=2) for s in (1, -1)]; dot = [ball((s * .043, -.1445, .231), .0035, sub=1) for s in (1, -1)]
    out("Duck", {"Yellow_Rubber": [body], "Orange_Bill": bill, "Black_Eyes": eye, "White_Dots": dot}, ao=.4, dist=.05)

def Gnome():
    """A garden gnome who knows something, .62 high."""
    reset(); coat = [lathe([(0, .06), (.135, .06), (.150, .10), (.140, .20), (.105, .30), (.07, .335), (0, .34)], 26)]; belt = [lathe([(.147, .155), (.152, .16), (.150, .185), (.142, .19)], 26)]
    boot = [ball((s * .06, -.045, .035), (.045, .075, .036), sub=3) for s in (1, -1)]; hat = [tube([(0, 0, .43), (0, .005, .50), (.01, .02, .57), (.035, .045, .625)], [.098, .066, .032, .008], 20), lathe([(.09, .425), (.108, .430), (.108, .448), (.09, .452)], 26)]
    face = [ball((0, -.01, .395), (.078, .075, .070), sub=3), ball((0, -.092, .392), (.021, .024, .019), sub=3)] + [ball((s * .079, 0, .39), (.013, .017, .022), sub=2) for s in (1, -1)]
    beard = fuse([ball((0, -.055, .33), (.072, .046, .060), sub=3), ball((0, -.075, .26), (.050, .040, .070), sub=3), ball((0, -.085, .20), (.024, .024, .045), sub=3)] + [ball((s * .030, -.088, .368), (.030, .016, .013), (0, s * 18, 0), 2) for s in (1, -1)], "White_Beard", .006, 2, 1400)
    arm = [tube([(s * .10, 0, .295), (s * .152, -.02, .235), (s * .125, -.105, .20)], [.036, .034, .030], 12) for s in (1, -1)]; hand = [ball((s * .115, -.125, .197), .027, sub=2) for s in (1, -1)]
    eye = [ball((s * .030, -.074, .418), (.0145, .010, .0165), sub=2) for s in (1, -1)]; pup = [ball((s * .029, -.0835, .418), (.007, .004, .009), sub=2) for s in (1, -1)]; brow = [bar((s * .014, -.080, .436), (s * .048, -.068, .444), .009, .008) for s in (1, -1)]
    rod = [cyl((.118, -.13, .0), (.118, -.13, .47), .008, seg=8)]; lam = [ball((.118, -.13, .50), (.026, .026, .032), sub=2)]
    out("Gnome", {"Blue_Coat": coat + arm, "Black_Belt": belt + boot + pup, "Gold_Buckle": [box((0, -.150, .172), (.045, .012, .036), bevel=.004)], "Red_Hat": hat, "Skin_Face": face + hand, "White_Beard": [beard] + eye + brow, "Wood_Staff": rod, "LampLight_Lamp": lam}, ao=.6, dist=.08)

def Toaster():
    """It is full of bread and purpose. .32 wide; Bread_Toast moves up and down."""
    reset(); sh = [box((0, 0, .125), (.32, .19, .20), bevel=.055, seg=5)]; foot = [box((0, 0, .022), (.30, .17, .024), bevel=.008)] + [cyl((sx * .12, sy * .06, 0), (sx * .12, sy * .06, .02), .014, seg=10) for sx in (1, -1) for sy in (1, -1)]
    slot = [b((0, y, .2255), (.22, .032, .004)) for y in (-.035, .035)]; lev = [b((.1615, 0, .13), (.004, .012, .11)), box((.176, 0, .165), (.030, .045, .018), bevel=.006)]; knob = [cyl((.160, .045, .07), (.174, .045, .07), .018, seg=16)]
    toast = [fuse([box((0, y, .165), (.17, .022, .15), bevel=.008), ball((s * .045, y, .235), (.052, .011, .035), sub=2), ball((-s * .045, y, .235), (.052, .011, .035), sub=2)], "Bread_T", .006, 1, 500) for y in (-.035, .035) for s in (1,)]
    eye = [ball((s * .055, -.094, .145), (.020, .008, .024), sub=2) for s in (1, -1)]
    out("Toaster", {"Chrome_Shell": sh, "Black_Foot": foot + slot + lev + knob, "Bread_Toast": toast, "HeadLight_Eyes": eye}, {"Bread_Toast": (0, 0, .16)}, ao=.4, dist=.08)

def BananaMoon():
    """The moon, if you look long enough. A crescent 2 across, with a face."""
    reset(); n = 22; p = []; r = []
    for i in range(n): a = -1.35 + i / (n - 1) * 2.7; p.append((math.cos(a) * -.78 + .30, 0, math.sin(a) * 1.0)); k = i / (n - 1); r.append(.03 + .245 * math.sin(k * math.pi) ** .75)
    body = tube(p, r, 9); tip = [cyl(p[0], (p[0][0] + .05, 0, p[0][2] - .10), .045, .030, seg=9), cyl(p[-1], (p[-1][0] + .07, 0, p[-1][2] + .09), .045, .038, seg=9)]
    eye = [ball((-.36 + s * .10, -.215, .16), (.045, .02, .062), sub=2) for s in (1, -1)]; lid = [tube([(-.36 + s * .10 - .055, -.232, .22), (-.36 + s * .10, -.24, .243), (-.36 + s * .10 + .055, -.232, .22)], [.012] * 3, 6) for s in (1, -1)]
    mouth = [tube([(-.49 + .27 * i / 8, -.225 - .02 * math.sin(i / 8 * math.pi), -.05 - .075 * math.sin(i / 8 * math.pi)) for i in range(9)], [.014] * 9, 6)]
    out("BananaMoon", {"MoonLight_Banana": [body], "Bark_Tips": tip, "Black_Face": eye + lid + mouth}, ao=.3, dist=.2)

def SingingFish():
    """A fish on a plank. It has one song. TrophyHead bits move: Fish_Head, Fish_Tail."""
    reset(); pl = [box((0, 0, .17), (.62, .03, .30), bevel=.05, seg=4)]; pla = [box((0, -.018, .055), (.16, .006, .035), bevel=.003)]
    def seg(ps, rs): 
        o = tube(ps, rs, 18)
        for v in o.data.vertices: v.co.y = -.055 + (v.co.y + .055) * .55
        return o
    mid = seg([(.10, -.055, .18), (0, -.055, .185), (-.12, -.055, .18)], [.078, .085, .062]); head = seg([(.095, -.055, .18), (.17, -.055, .183), (.235, -.055, .188), (.265, -.055, .19)], [.078, .070, .045, .022]); tail = seg([(-.115, -.055, .18), (-.19, -.055, .182), (-.225, -.055, .183)], [.063, .030, .022])
    fin = mesh("f", [(-.215, -.055, .183), (-.30, -.058, .265), (-.275, -.055, .185), (-.30, -.058, .10)], [(0, 1, 2), (0, 2, 3), (2, 1, 0), (3, 2, 0)]); top = mesh("f2", [(.07, -.055, .25), (-.06, -.055, .245), (-.05, -.055, .295), (.02, -.055, .31)], [(0, 1, 2, 3), (3, 2, 1, 0)])
    eye = [ball((.185, -.095, .205), (.015, .009, .015), sub=2)]; pup = [ball((.187, -.103, .205), (.008, .004, .008), sub=2)]
    out("SingingFish", {"Wood_Plank": pl, "Gold_Plate": pla, "Turtle_Body": [mid, top], "Turtle_Head": [head], "Turtle_Tail": [tail, fin], "White_HeadEye": eye, "Black_HeadPupil": pup}, {"Turtle_Head": (.10, -.055, .18), "White_HeadEye": (.10, -.055, .18), "Black_HeadPupil": (.10, -.055, .18), "Turtle_Tail": (-.115, -.055, .18)}, ao=.4, dist=.08)

def BigButton():
    """Red. Round. Under no circumstances. 1 m high; Red_Knob goes down."""
    reset(); base = [box((0, 0, .42), (.34, .34, .84), bevel=.03, seg=3), box((0, 0, .02), (.46, .46, .04), bevel=.012)]; str_ = []
    for i in range(6): x = -.15 + i * .06; str_.append(mesh("s", [(x, -.172, .70), (x + .03, -.172, .70), (x + .06, -.172, .80), (x + .03, -.172, .80)], [(0, 1, 2, 3)]))
    col = [lathe([(0, .84), (.135, .84), (.140, .85), (.140, .885), (.125, .895), (0, .895)], 30)]; knob = [lathe([(0, .885), (.108, .885), (.112, .90), (.108, .935), (.080, .965), (0, .975)], 30)]
    out("BigButton", {"Steel_Post": base, "Yellow_Stripes": str_, "Black_Collar": col, "Red_Knob": knob}, {"Red_Knob": (0, 0, .90)}, ao=.5, dist=.15)

def shelfful(xs, y, z, seed):
    """What stands on one shelf: milk, juice, tins and cheese. Gives back {material: [parts]}."""
    R = random.Random(seed); g = {}; x = xs[0]
    def add(m, o): g.setdefault(m, []).append(o)
    while x < xs[1] - .12:
        k = R.choice("mmjtttcb"); n = R.randint(2, 4)
        for i in range(n):
            if x > xs[1] - .06: break
            if k == "m": add("White_Milk", cyl((x + .045, y, z), (x + .045, y, z + .17), .040, seg=8)); add("White_Milk", cyl((x + .045, y, z + .17), (x + .045, y, z + .215), .040, .016, seg=8)); add(("Blue", "Red", "Green")[seed % 3] + "_Caps", cyl((x + .045, y, z + .213), (x + .045, y, z + .232), .019, seg=6)); x += .092
            elif k == "j": c = ("Orange", "Yellow", "Red")[n - 2]; add(c + "_Juice", box((x + .038, y, z + .095), (.070, .070, .19), bevel=.004)); add("White_Tops", bar((x + .004, y, z + .205), (x + .072, y, z + .205), .010, .03)); x += .078
            elif k == "t": add("Tin_Cans", cyl((x + .038, y, z), (x + .038, y, z + .11), .034, seg=8)); add(("Red", "Green", "Blue")[n - 2] + "_Labels", cyl((x + .038, y, z + .012), (x + .038, y, z + .098), .0362, seg=8)); x += .074
            elif k == "c": add("Yellow_Cheese", box((x + .06, y, z + .035), (.11, .09, .07), bevel=.008)); x += .118
            else: add("Banana_Bunch", tube([(x + .03, y - .05, z + .05), (x + .035, y, z + .022), (x + .04, y + .05, z + .05)], [.010, .020, .008], 5)); x += .046
        x += .035
    return g

def CoolerWall():
    """An open fridge from a supermarket, 2.4 wide, 2.05 high, .75 deep. Full."""
    reset(); W = 1.2
    g = {"White_Case": [box((0, .33, 1.02), (2.4, .06, 2.04), bevel=.01), box((0, 0, .17), (2.4, .74, .34), bevel=.02), box((0, .06, 1.96), (2.4, .60, .17), bevel=.03)] + [box((s * (W - .02), .02, 1.03), (.045, .70, 2.02), bevel=.015) for s in (1, -1)],
         "Black_Vent": [b((0, -.375, .10), (2.2, .012, .10))] + [b((0, -.10 + i * .05, .343), (2.2, .018, .006)) for i in range(3)], "LampLight_Tube": [cyl((-W + .1, -.18, 1.866), (W - .1, -.18, 1.866), .014, seg=8)], "Blue_Band": [b((0, -.243, 1.965), (2.32, .008, .10))]}
    for i, z in enumerate((.40, .76, 1.10, 1.44)):
        d = .52 - i * .05
        g.setdefault("Metal_Shelves", []).append(box((0, .30 - d / 2, z - .012), (2.3, d, .018), bevel=.003)); g.setdefault("White_Prices", []).append(b((0, .30 - d - .003, z - .012), (2.3, .006, .034)))
        for k, v in shelfful((-1.12, 1.12), .30 - d + .075, z, i * 5 + 1).items(): g.setdefault(k, []).extend(v)
    out("CoolerWall", g, ao=.6, dist=.15)

def ShopShelf():
    """A shelf you can walk round: 2 long, 1.5 high, full on both sides."""
    reset(); g = {"Metal_Shelves": [box((0, 0, .78), (2.0, .03, 1.5), bevel=.004)] + [box((s * .985, 0, .78), (.04, .10, 1.54), bevel=.005) for s in (1, -1)], "Grey_Foot": [box((0, 0, .06), (2.0, .78, .12), bevel=.01)]}
    for i, z in enumerate((.13, .50, .86, 1.20)):
        for s in (1, -1):
            d = .37 - i * .03; g["Metal_Shelves"].append(box((0, s * d / 2, z - .012), (1.94, d, .016), bevel=.003)); g.setdefault("Yellow_Prices", []).append(b((0, s * (d + .003), z - .010), (1.94, .006, .030)))
            for k, v in shelfful((-.94, .94), s * (d - .07), z, i * 2 + (s > 0) + 11).items(): g.setdefault(k, []).extend(v)
    out("ShopShelf", g, ao=.6, dist=.15)

def Checkout():
    """Where you pay: a belt, a steel top, 2.2 long, .92 high. The till goes on the end at x=-.75."""
    reset(); out("Checkout", {"White_Case": [box((0, 0, .44), (2.2, .62, .80), bevel=.02)], "Grey_Foot": [box((0, 0, .04), (2.1, .52, .08))], "Blue_Band": [b((0, -.313, .62), (2.16, .006, .14))],
        "Metal_Top": [box((0, 0, .86), (2.24, .68, .04), bevel=.01), bar((-1.06, -.31, .95), (1.06, -.31, .95), .012, .16)], "Black_Belt": [box((.42, -.02, .885), (1.25, .46, .016), bevel=.007)], "White_Milk": [cyl((.25, .02, .893), (.25, .02, 1.06), .04, seg=10), cyl((.25, .02, 1.06), (.25, .02, 1.11), .04, .016, seg=10)],
        "Yellow_Cheese": [box((.52, -.06, .928), (.12, .10, .07), (0, 0, 20), bevel=.008)], "Banana_Bunch": [tube([(.72 + i * .035, -.12, .93), (.725 + i * .035, 0, .905), (.73 + i * .035, .1, .94)], [.012, .022, .009], 8) for i in range(4)], "Orange_Juice": [box((.02, .03, .99), (.07, .07, .19), bevel=.004)]}, ao=.6, dist=.15)

def panels(x0, x1, y, z0, z1, n):
    w = (x1 - x0) / n; r = []
    for i in range(n): x = x0 + w * (i + .5); r += [bar((x - w * .36, y, z0), (x - w * .36, y, z1), .035, .02), bar((x + w * .36, y, z0), (x + w * .36, y, z1), .035, .02), bar((x - w * .38, y, z0), (x + w * .38, y, z0), .02, .035), bar((x - w * .38, y, z1), (x + w * .38, y, z1), .02, .035)]
    return r

def JudgeBench():
    """Where the judge sits: 3 wide, 1.9 high. You look up at it."""
    reset(); g = {"DarkWood_Body": [box((0, 0, .85), (2.9, .9, 1.7), bevel=.03), box((0, .02, .07), (3.06, 1.06, .14), bevel=.02)] + [cyl((s * 1.42, -.42, .14), (s * 1.42, -.42, 1.70), .07, .06, seg=16) for s in (1, -1)],
        "Wood_Top": [box((0, -.03, 1.74), (3.14, 1.10, .08), bevel=.025)] + panels(-1.3, 1.3, -.458, .32, 1.48, 4),
        "Gold_Banana": [tube([(.23 * math.cos(a), -.475, 1.02 + .26 * math.sin(a)) for a in [math.pi * (.98 + i / 10 * 1.04) for i in range(11)]], [.012, .03, .043, .052, .057, .058, .056, .050, .04, .026, .012], 12), lathe([(.33, 0), (.355, .008), (.33, .016)], 36)]}
    o = g["Gold_Banana"][1]
    for v in o.data.vertices: x, y, z = v.co; v.co = (x, -.462 - z, .93 + y)
    g["Wood_Gavel"] = [cyl((.62, -.22, 1.83), (.80, -.22, 1.83), .045, seg=16), cyl((.71, -.22, 1.83), (.82, .10, 1.80), .013, .017, seg=10), cyl((.48, -.20, 1.78), (.48, -.20, 1.805), .085, seg=20)]; g["White_Papers"] = [box((-.55, -.12, 1.785), (.24, .32, .012), (0, 0, 9)), box((-.50, -.10, 1.798), (.24, .32, .010), (0, 0, -5))]
    out("JudgeBench", g, ao=.6, dist=.3)

def JuryBox():
    """Two rows for a jury, 3.4 wide."""
    reset(); g = {"DarkWood_Body": [box((0, -.95, .50), (3.4, .08, 1.0), bevel=.015), box((0, .55, .16), (3.3, .95, .32), bevel=.01)] + [box((s * 1.70, 0, .50), (.08, 1.98, 1.0), bevel=.015) for s in (1, -1)] + [box((s * 1.0, y, z + .22), (.06, .40, .44)) for s in (-1.4, 0, 1.4) for y, z in ((-.35, 0), (.62, .32))],
        "Wood_Top": [box((0, -.95, 1.02), (3.52, .16, .05), bevel=.015)] + [box((s * 1.70, .04, 1.02), (.15, 2.02, .05), bevel=.015) for s in (1, -1)] + [box((0, -.35, .46), (3.2, .44, .05), bevel=.015), box((0, .62, .78), (3.2, .44, .05), bevel=.015)] + panels(-1.6, 1.6, -.995, .20, .86, 5)}
    out("JuryBox", g, ao=.6, dist=.25)

def VaultBox():
    """What VaultDoor closes: a steel block 3.1 wide, its round hole to the front (r 1.2 at 1.25 m), money inside. Origin: the front, on the floor."""
    reset(); m = Matrix.Translation((0, 0, 1.25)) @ Matrix.Rotation(math.radians(90), 4, "X")
    frame = [lathe([(1.22, -1.0), (1.22, .02), (1.27, .06), (1.44, .06), (1.50, .0), (1.50, -.05), (1.23, -1.0)], 44)]; hole = [lathe([(1.22, -1.0), (0, -1.0)], 44)]
    for o in frame + hole: o.data.transform(m)
    sq = []; n = 44  # the front plate: from the ring out to the edge of a square
    vs, fs = [], []
    for i in range(n):
        a = i / n * T; c, s = math.cos(a), math.sin(a); k = 1 / max(abs(c), abs(s)); vs += [(1.46 * c, -.02, 1.25 + 1.46 * s), (1.55 * k * c, -.02, max(.0, 1.25 + 1.55 * k * s))]
    for i in range(n): j = (i + 1) % n; fs += [(2 * i, 2 * i + 1, 2 * j + 1, 2 * j), (2 * j, 2 * j + 1, 2 * i + 1, 2 * i)]
    sq.append(mesh("plate", vs, fs)); sq += [box((s * 1.52, .52, 1.4), (.10, 1.08, 2.8), bevel=.02) for s in (1, -1)] + [box((0, .52, 2.76), (3.1, 1.08, .10), bevel=.02), box((0, 1.05, 1.4), (3.0, .06, 2.7))]
    bolt = [ball((sx * 1.42, -.03, z), (.045, .025, .045), sub=2) for sx in (1, -1) for z in (.14, 2.4)]
    shelf = [box((0, .55, .62), (2.0, .6, .04)), box((0, .55, 1.25), (2.25, .6, .04))]
    gold = [box((x + (k % 2) * .06, .5, z + k * .075), (.20, .30, .07), bevel=.012) for x, z, h in ((-.7, .68, 4), (-.42, .68, 3), (.3, .68, 5), (.6, .68, 2), (-.1, 1.31, 3), (.75, 1.31, 4)) for k in range(h)]
    cash = [box((x, .5, z + k * .05), (.26, .16, .045), (0, 0, (k * 37) % 11 - 5), bevel=.006) for x, z, h in ((-.05, .67, 5), (-.65, 1.30, 6), (.35, 1.30, 4)) for k in range(h)]
    out("VaultBox", {"Metal_Frame": frame, "Gunmetal_Block": sq + shelf, "Black_Hole": hole, "Zinc_Bolts": bolt, "Gold_Bars": gold, "Green_Cash": cash}, ao=.6, dist=.2)

def HotPotato():
    """Hot. .26 long, with a fuse. LampLight_Spark sits at its end."""
    reset(); R = random.Random(4); o = ball((0, 0, 0), (.083, .078, .125), sub=4)
    for v in o.data.vertices: x, y, z = v.co; k = 1 + .07 * math.sin(x * 40 + z * 23) + .05 * math.cos(y * 47 - z * 31); v.co = (x * k + z * z * 1.1, y * k, z)
    eye = [ball((.082 * math.cos(a) * math.sqrt(1 - (z / .125) ** 2) + z * z * 1.1, .078 * math.sin(a) * math.sqrt(1 - (z / .125) ** 2), z), (.010, .010, .007), sub=1) for a, z in [(R.random() * T, R.uniform(-.09, .08)) for _ in range(11)]]
    glow = [tube([(.084 * math.cos(a) + z * z, .080 * math.sin(a), z), (.080 * math.cos(a + .25) + (z + .035) ** 2, .077 * math.sin(a + .25), z + .035), (.072 * math.cos(a + .1) + (z + .07) ** 2, .069 * math.sin(a + .1), z + .068)], [.002, .0045, .002], 5) for a, z in ((.4, -.04), (2.1, -.02), (3.6, -.05), (5.0, -.01))]
    out("HotPotato", {"Bark_Potato": [o], "Black_Eyes": eye, "Lava_Cracks": glow, "White_Fuse": [tube([(.017, 0, .118), (.02, .01, .15), (.012, .02, .175), (.0, .012, .20)], [.008, .007, .007, .006], 7)], "LampLight_Spark": [ball((0, .012, .205), .019, sub=2)]}, {"LampLight_Spark": (0, .012, .205)}, ao=.4, dist=.05)

def Mesa():
    """A flat red mountain for behind a desert, 24 wide and 16 high, in layers."""
    reset(); R = random.Random(7); n = 26; hs = [0, 2.2, 4.4, 5.6, 6.4, 8.6, 9.6, 11.8, 13.0, 15.2, 16.0]; rs = [1.42, 1.18, 1.0, .97, .82, .80, .77, .70, .73, .68, .60]; shape = [1 + .16 * math.sin(i * 2 * T / n * 1.0 + 1) + .11 * math.sin(i * 5 * T / n) + R.uniform(-.06, .06) for i in range(n)]
    vs = []; fs = {"RedRock": [], "PaleRock": []}
    for k, h in enumerate(hs):
        for i in range(n): a = i / n * T; r = 12 * rs[k] * shape[i] * (1 + R.uniform(-.025, .025)); vs.append((r * math.cos(a), r * .78 * math.sin(a), h + R.uniform(-.15, .15)))
    top = len(vs); vs.append((0, 0, 16.3))
    for k in range(len(hs) - 1):
        for i in range(n): j = (i + 1) % n; fs["PaleRock" if k in (3, 7) else "RedRock"].append((k * n + i, k * n + j, (k + 1) * n + j, (k + 1) * n + i))
    k = len(hs) - 1
    for i in range(n): fs["RedRock"].append((k * n + i, k * n + (i + 1) % n, top))
    out("Mesa", {m + "_Rock": [mesh(m, vs, f)] for m, f in fs.items()}, ao=0)

def TelegraphPole():
    """6.4 m, two arms with glass on them."""
    reset()
    cups = []
    for x in (-.85, -.4, .4, .85):
        for z in (5.9, 5.3):
            o = lathe([(0, 0), (.05, .0), (.055, .06), (.03, .10), (.035, .13), (0, .15)], 10); o.data.transform(Matrix.Translation((x, -.10, z + .08))); cups.append(o)
    out("TelegraphPole", {"Bark_Pole": [cyl((0, 0, -.3), (0, 0, 6.4), .13, .09, seg=9)], "Wood_Arms": [box((0, -.10, z), (1.9, .10, .12), bevel=.01) for z in (5.9, 5.3)] + [bar((s * .55, -.10, 5.3), (0, -.10, 4.85), .05, .04) for s in (1, -1)], "Glass_Cups": cups}, ao=.4, dist=.3)

ALL = [Mesa, TelegraphPole, VaultBox, HotPotato, Duck, Gnome, Toaster, BananaMoon, SingingFish, BigButton, CoolerWall, ShopShelf, JudgeBench, JuryBox, Checkout]
if __name__ == "__main__":
    want = sys.argv[1:]
    for f in ALL:
        if not want or f.__name__ in want: f()

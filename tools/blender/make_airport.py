"""The airport's hall: check-in desks, security gates and scanners, the baggage belt, suitcases, rows of seats, luggage carts.
Run: python make_airport.py [names]   Front = -Y (Unity's +Z), origin on the floor."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_island import *
from make_props import loft, lathe

def rbox(at_, size, r=.03, rot=(0, 0, 0)): return box(at_, size, rot, r, 3)
def move(o, p, rz=0):
    o.data.transform(Matrix.Translation(p) @ Matrix.Rotation(math.radians(rz), 4, "Z")); return o
def CheckIn():
    """A desk (1.75 m) with a screen and a keyboard, and the belt with scales beside it (on -X): 3 m together."""
    reset(); X = .60
    body = [loft([[(X - .86, -.33, 0), (X - .86, -.39, .92), (X - .86, .28, .92), (X - .86, .28, 0)], [(X + .86, -.33, 0), (X + .86, -.39, .92), (X + .86, .28, .92), (X + .86, .28, 0)]])]
    top = [rbox((X, -.10, 1.02), (1.80, .62, .05), .02), rbox((X, .16, .74), (1.70, .5, .04), .01), b((X - .87, .02, .52), (.05, .78, 1.04), bevel=.012), b((X + .87, .02, .52), (.05, .78, 1.04), bevel=.012)]
    stripe = [loft([[(x, -.352 - .06 * z / .92 * 1.0 - (.012 if 0 else 0), z) for z in (.30, .44)] + [(x, -.340 - .06 * z / .92, z) for z in (.44, .30)] for x in (X - .86, X + .86)])]
    kick = [b((X, -.30, .05), (1.70, .10, .10))]
    mon = [rbox((X + .25, .06, 1.27), (.52, .035, .33), .012, (-8, 0, 0)), cyl((X + .25, .09, 1.04), (X + .25, .08, 1.16), .022, seg=10), cyl((X + .25, .09, 1.045), (X + .25, .09, 1.06), .11, seg=20), rbox((X + .20, .22, .775), (.42, .15, .025), .008), rbox((X - .48, .12, 1.12), (.26, .20, .15), .02)]
    scr = [b((X + .25, .081, 1.27), (.48, .004, .29), (-8, 0, 0))]; paper = [b((X - .48, -.005, 1.14), (.11, .10, .004), (18, 0, 0)), b((X - .12, -.18, 1.048), (.22, .30, .006), (0, 0, 9))]
    frame = [rbox((-.90, s * .0 + .10, .15), (1.12, 1.62, .26), .03) for s in (1,)] + [rbox((-.90 + s * .56, .10, .30), (.06, 1.66, .22), .02) for s in (-1, 1)]
    belt = [rbox((-.90, .10, .315), (1.04, 1.58, .06), .025)]; roll = [cyl((-1.40, y, .30), (-.40, y, .30), .042, seg=12) for y in (-.71, .91)]
    scale = [rbox((-.28, -.40, .98), (.05, .05, .74), .012), rbox((-.28, -.44, 1.36), (.24, .06, .14), .015)]; num = [b((-.28, -.472, 1.36), (.19, .004, .085))]
    out("CheckIn", {"Blue_Body": body, "White_Top": top, "Yellow_Stripe": stripe, "Black_Computer": mon + kick, "PaneBlue_Picture": scr, "PaintWhite_Paper": paper, "Steel_Frame": frame + scale + roll, "Rubber_Belt": belt, "NeonGreen_Weight": num}, dist=.5)
def SecurityGate():
    """The arch you walk through: 86 cm wide inside, 2.1 high, lamps up the sides."""
    reset(); w = .53; side = []; dark = []; lamp = []; red = []
    for s in (-1, 1):
        side += [rbox((s * w, 0, 1.08), (.13, .56, 2.12), .05)]; dark += [rbox((s * w, 0, .05), (.20, .66, .10), .02), rbox((s * w, -.285, 1.05), (.045, .02, 1.6), .008), rbox((s * w, .285, 1.05), (.045, .02, 1.6), .008)]
        lamp += [ball((s * w, y, .35 + i * .28), .016, sub=2) for i in range(6) for y in (-.296, .296)]
    side += [rbox((0, 0, 2.23), (1.22, .56, .24), .06)]; dark += [rbox((.10, -.285, 2.23), (.62, .02, .13), .008)]; num = [b((.10, -.297, 2.23), (.50, .004, .05))]; red = [ball((-.36, -.29, 2.23), .03, sub=2)]
    out("SecurityGate", {"White_Frame": side, "Black_Trim": dark, "NeonGreen_Lamps": lamp + num, "Red_Lamp": red}, dist=.6)
def BagScanner():
    """The X-ray: a belt 3.2 m long that goes through a tunnel with rubber flaps, trays on it, the screen on an arm."""
    reset(); L = 1.6
    legs = [rbox((s * .36, y, .28), (.07, .07, .56), .01) for s in (-1, 1) for y in (-1.45, -.65, .65, 1.45)] + [rbox((s * .43, 0, .60), (.06, 2 * L, .16), .02) for s in (-1, 1)] + [cyl((-.40, y, .60), (.40, y, .60), .055, seg=14) for y in (-L + .02, L - .02)]
    belt = [rbox((0, 0, .625), (.80, 2 * L - .02, .07), .03)]
    prof = [(-.56, .10), (-.56, 1.36), (-.44, 1.48), (.44, 1.48), (.56, 1.36), (.56, .10)]
    inn = [(-.38, .52), (-.38, 1.18), (-.38, 1.18), (.38, 1.18), (.38, 1.18), (.38, .52)]
    hull = []
    for y0, y1 in ((-.72, .72),):
        a = [[(x, y, z) for x, z in prof] for y in (y0, y1)]; c = [[(x, y, z) for x, z in inn] for y in (y0, y1)]; v = [p for r in a + c for p in r]; f = []
        for i in range(5):
            f += [(i, i + 1, 7 + i, 6 + i), (12 + i, 18 + i, 19 + i, 13 + i), (i, 12 + i, 13 + i, i + 1), (6 + i, 7 + i, 19 + i, 18 + i)]
        o = mesh("h", v, f); hull.append(o)
    hull += [rbox((s * .465, 0, .33), (.165, 1.41, .46), .02) for s in (-1, 1)]
    flap = [b((-.33 + i * .094, y, .92), (.086, .008, .54), (3 * ((i * 7) % 3 - 1), 0, 0)) for i in range(8) for y in (-.70, .70)]
    stripe = [b((s * .563, 0, 1.18), (.008, 1.40, .10)) for s in (-1, 1)]
    tray = []; stuff = []
    for y, rz in ((-1.22, 4), (1.15, -7)):
        t = [b((0, 0, .672), (.52, .38, .012)), *[rbox((s * .26, 0, .715), (.018, .40, .10), .006) for s in (-1, 1)], *[rbox((0, s * .19, .715), (.53, .018, .10), .006) for s in (-1, 1)]]; tray += [move(o, (0, y, 0), rz) for o in t]
    stuff += [rbox((-.08, -1.22, .70), (.16, .09, .03), .012, (0, 0, 20)), ring((.12, -1.25, .69), .045, .009, a=20, b=6), rbox((.02, 1.15, .705), (.30, .22, .035), .012, (0, 0, -12))]
    arm = [cyl((.50, .30, 1.44), (.50, .30, 1.78), .022, seg=10), rbox((.50, .22, 1.92), (.56, .05, .36), .015, (0, 0, 0))]; scr = [b((.50, .193, 1.92), (.51, .004, .31))]
    out("BagScanner", {"Steel_Frame": legs, "Rubber_Belt": belt + flap, "White_Hull": hull, "Blue_Stripe": stripe, "Grey_Trays": tray, "Black_Things": stuff + arm, "PaneBlue_Picture": scr}, dist=.5)
def BagPlates():
    """The ring of plates your suitcase stands on (2.25 to 3.62 m): it turns, so it's a model of its own."""
    reset(); n = 40; plates = []; rin, ro = 2.25, 3.62
    for i in range(n):
        a0, a1 = i / n * T, (i + 1.12) / n * T; h = lambda r: .40 + (3.62 - r) * .16; rows = []
        for t in range(4):
            a = a0 + (a1 - a0) * t / 3; up = .014 * (1 - t / 3); rows.append([(r * math.cos(a + (r - rin) * .10), r * math.sin(a + (r - rin) * .10), h(r) + up + dz) for r, dz in ((rin, 0), ((rin + ro) / 2, .0), (ro, 0), (ro, -.03), (rin, -.03))])
        plates.append(loft(rows))
    out("BagPlates", {"Rubber_Plates": plates}, dist=.3)
def BagBelt():
    """Where your suitcase comes round, if it comes: a steel kerb and the hump in the middle with the chute. The plates in between are BagPlates."""
    reset()
    kerb = [lathe([(3.60, 0), (3.80, 0), (3.80, .36), (3.76, .42), (3.62, .42), (3.60, .38), (3.60, 0)], 56)]; foot = [lathe([(3.79, 0), (3.83, 0), (3.83, .09), (3.79, .09), (3.79, 0)], 56)]
    hump = [lathe([(0, 1.30), (.9, 1.28), (1.45, 1.12), (1.95, .82), (2.30, .60), (2.30, .30), (0, .30)], 48)]
    ch = [loft([[(-.55, 0, 1.15), (.55, 0, 1.15), (.55, 0, 1.95), (-.55, 0, 1.95)], [(-.55, -.55, 1.12), (.55, -.55, 1.12), (.55, -.55, 1.80), (-.55, -.55, 1.80)]])]
    fl = [b((-.44 + i * .125, -.57, 1.44), (.115, .01, .62), (4 * ((i * 5) % 3 - 1), 0, 0)) for i in range(8)]; slide = [loft([[(-w_, -y, z), (w_, -y, z), (w_, -y, z + .05), (-w_, -y, z + .05)] for w_, y, z in ((.5, .50, 1.26), (.5, .95, 1.27), (.53, 1.48, 1.11), (.57, 1.98, .82), (.6, 2.36, .60))])]
    post = [cyl((0, .1, 1.2), (0, .1, 2.6), .06, seg=14)]; sign = [rbox((0, .1, 2.72), (1.7, .12, .62), .03)]; lamp = [lathe([(0, 2.02 + .16), (.05, 2.15), (.07, 2.08), (.07, 1.95), (0, 1.95)], 16)]
    out("BagBelt", {"Rubber_Flaps": fl, "Steel_Kerb": kerb + slide + post, "Zinc_Hump": hump + ch, "Black_Foot": foot + sign, "NeonOrange_Turn": [move(o, (.40, -.22, 0)) for o in lamp]}, dist=.6)
def _case(name, col, w, d, h, ribs):
    """A hard suitcase with wheels and its handle out; stands up."""
    reset(); z = .06 + h / 2; shell = [rbox((0, 0, z), (w, d, h), .055)]
    for i in range(ribs):
        x = -w / 2 + .07 + (w - .14) * i / (ribs - 1); shell += [rbox((x, s * d / 2, z), (.022, .014, h - .13), .006) for s in (-1, 1)]
    zipper = [rbox((0, 0, z), (w + .006, .016, h + .006), .055)]; wh = []
    for sx in (-1, 1):
        for sy in (-1, 1):
            p = (sx * (w / 2 - .05), sy * (d / 2 - .05)); wh += [cyl((p[0] - .012, p[1], .028), (p[0] + .012, p[1], .028), .028, seg=14), rbox((p[0], p[1], .058), (.05, .05, .03), .01)]
    wh += [tube([(-.05, -.02, .06 + h), (-.045, -.02, .09 + h), (.045, -.02, .09 + h), (.05, -.02, .06 + h)], [.011] * 4, 8), tube([(w / 2, -.02, z - .06), (w / 2 + .03, -.02, z - .05), (w / 2 + .03, -.02, z + .05), (w / 2, -.02, z + .06)], [.011] * 4, 8), rbox((0, d / 2 - .03, .06 + h + .36), (.20, .03, .03), .012)]
    rod = [cyl((s * .075, d / 2 - .03, .03 + h), (s * .075, d / 2 - .03, .06 + h + .35), .007, seg=8) for s in (-1, 1)]
    tag = [b((w / 2 + .034, -.045, z - .06), (.004, .045, .11), (12, 0, 0))]
    out(name, {col + "_Shell": shell, "Black_Bits": zipper + wh, "Chrome_Rods": rod, "PaintWhite_Label": tag}, dist=.2)
def SuitcaseRed(): _case("SuitcaseRed", "Red", .46, .27, .66, 7)
def SuitcaseBlue(): _case("SuitcaseBlue", "PaintBlue", .38, .23, .52, 5)
def SuitcaseGreen(): _case("SuitcaseGreen", "Green", .50, .30, .74, 8)
def SuitcaseOld():
    """Grandparents' suitcase: leather, two straps, brass corners. Lies flat."""
    reset(); w, d, h = .68, .46, .21; c = [rbox((0, 0, h / 2), (w, d, h), .025)]; st = [rbox((s * .20, 0, h / 2), (.045, d + .014, h + .014), .012) for s in (-1, 1)] + [tube([(-.075, -d / 2 - .005, .12), (-.06, -d / 2 - .05, .125), (.06, -d / 2 - .05, .125), (.075, -d / 2 - .005, .12)], [.013] * 4, 8)]
    br = [ball((sx * (w / 2 - .018), sy * (d / 2 - .018), z), 0.029, sub=2) for sx in (-1, 1) for sy in (-1, 1) for z in (.028, h - .028)] + [rbox((s * .20, -d / 2 - .012, .12), (.055, .012, .05), .006) for s in (-1, 1)] + [rbox((s * .11, -d / 2 - .004, .15), (.045, .014, .04), .005) for s in (-1, 1)]
    seam = [b((0, 0, .135), (w + .004, d + .004, .006))]; stick = [cyl((.05, .05, h), (.05, .05, h + .002), .062, seg=20)]; stick2 = [b((-.06, -.09, h + .001), (.12, .08, .002), (0, 0, 17))]
    out("SuitcaseOld", {"Leather_Case": c, "DarkWood_Straps": st + seam, "Gold_Brass": br, "Yellow_Sticker": stick, "PaintBlue_Sticker": stick2}, dist=.2)
def GateSeats():
    """Four seats on a beam, 2.4 m, the middle ones with a table between them. You look at -Y."""
    reset(); se = []; fr = [rbox((0, .06, .32), (2.30, .07, .07), .015)]
    for x in (-.93, -.36, .36, .93):
        g = []
        for t in range(13):
            u = t / 12
            if u < .5: k = u / .5; y = -.30 + .50 * k; z = .435 - .05 * math.sin(k * math.pi * .9) * .8 - .015 * k
            else: k = (u - .5) / .5; y = .20 + .10 * k + .03 * math.sin(k * math.pi); z = .42 + .47 * k
            g.append((y, z))
        for lo, hi, th in ((0, 6, 0), (6, 12, 0)):
            rows = [[(x - .245, y, z), (x, y + (.014 if hi == 12 else 0), z - (.014 if hi == 6 else 0)), (x + .245, y, z), (x + .245, y + (.028 if hi == 12 else 0), z - .03), (x, y + (.034 if hi == 12 else 0), z - .036), (x - .245, y + (.028 if hi == 12 else 0), z - .03)] for y, z in g[lo:hi + 1]]; se.append(loft(rows))
        fr += [rbox((x, -.02, .365), (.07, .34, .04), .01), rbox((x, .18, .38), (.07, .10, .10), .015)]
    for x in (-1.215, -.645, .645, 1.215): fr += [tube([(x, .20, .34), (x, .22, .62), (x, .16, .655), (x, -.20, .655), (x, -.235, .62)], [.016] * 5, 8), rbox((x, -.03, .672), (.045, .30, .022), .009)]
    for x in (-.80, .80): fr += [bar((x, .06, .30), (x, .06, .05), .06, .05), rbox((x, .02, .035), (.07, .62, .045), .015)]
    tab = [rbox((0, -.04, .43), (.19, .40, .025), .01)]
    out("GateSeats", {"Black_Seats": se, "Chrome_Frame": fr, "White_Table": tab}, dist=.4)
def RopePost():
    """A post with a belt to the next one (1.5 m along +X)."""
    reset(); p = [lathe([(0, .0), (.17, 0), (.17, .012), (.12, .03), (.035, .045), (.028, .07), (.028, .90), (.038, .905), (.038, .98), (.03, 1.0), (0, 1.0)], 24)]
    out("RopePost", {"Black_Post": p, "Red_Belt": [loft([[(t * 1.5, y, .945 - .02 * math.sin(math.pi * t) + z) for y, z in ((-.002, -.024), (.002, -.024), (.002, .024), (-.002, .024))] for t in [i / 6 for i in range(7)]])]}, dist=.3)
def BagCart():
    """A cart behind the luggage train: 2.6 m long along X, a roof, curtains rolled up, full of suitcases."""
    reset(); ch = [rbox((0, 0, .46), (2.5, 1.40, .12), .02), rbox((0, 0, 2.02), (2.56, 1.50, .07), .03)] + [rbox((sx * 1.18, sy * .64, 1.24), (.06, .06, 1.52), .012) for sx in (-1, 1) for sy in (-1, 1)]
    st = [rbox((s * 1.18, 0, 1.05), (.04, 1.25, 1.05), .01) for s in (-1, 1)] + [tube([(1.25, 0, .42), (1.55, 0, .36), (1.78, 0, .36)], [.03] * 3, 8), ring((1.84, 0, .36), .06, .016, a=18, b=7)]
    wh = []; hub = []
    for x in (-.85, .85):
        st.append(cyl((x, -.6, .24), (x, .6, .24), .03, seg=8))
        for s in (-1, 1): wh += [cyl((x, s * .60, .24), (x, s * .74, .24), .24, seg=24)]; hub += [cyl((x, s * .73, .24), (x, s * .75, .24), .12, seg=16)]
    roll = [cyl((-1.15, s * .70, 1.93), (1.15, s * .70, 1.93), .07, seg=12) for s in (-1, 1)]
    cs = {"Red": [], "PaintBlue": [], "Green": [], "Leather": [], "Black": []}; rnd = random.Random(4); ks = list(cs)
    for row in range(2):
        x = -1.08; z0 = .52
        for lay in range(2):
            x = -1.08
            while x < .85:
                w = rnd.uniform(.40, .62); h = rnd.uniform(.40, .56) if lay == 0 else rnd.uniform(.24, .40); y = -.32 + row * .64; cs[ks[rnd.randrange(5)]].append(rbox((x + w / 2, y, z0 + h / 2 + .02), (w - .02, .56, h), .04, (0, 0, rnd.uniform(-3, 3))))
                hub.append(tube([(x + w / 2 - .07, y + (.28 if row else -.28), z0 + h * .75), (x + w / 2 - .06, y + (.33 if row else -.33), z0 + h * .76), (x + w / 2 + .06, y + (.33 if row else -.33), z0 + h * .76), (x + w / 2 + .07, y + (.28 if row else -.28), z0 + h * .75)], [.012] * 4, 6)); x += w
            z0 += .60
    P = {"Yellow_Cart": ch, "Steel_Frame": st, "Rubber_Wheels": wh, "Grey_Bits": hub, "Orange_Curtains": roll}
    for k, v in cs.items(): P[k + "_Cases"] = v
    out("BagCart", P, dist=.5)

ALL = ["CheckIn", "SecurityGate", "BagScanner", "BagBelt", "BagPlates", "SuitcaseRed", "SuitcaseBlue", "SuitcaseGreen", "SuitcaseOld", "GateSeats", "RopePost", "BagCart"]
if __name__ == "__main__":
    for f in sys.argv[1:] or ALL: globals()[f]()

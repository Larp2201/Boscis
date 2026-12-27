"""The talent show: a theatre's arch and its curtains, the jury's desk, a magician's table with a hat, a rabbit, a score card.
Run: python make_stage.py [names]   Front = -Y (Unity's +Z), origin on the floor."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_island import *
from make_props import loft, lathe

def drape(x0, x1, z0, z1, y=0.0, folds=9, deep=.13, swag=None, rows=12, per=6, thick=.03):
    """A heavy curtain. swag(t, x) pulls it to a side: t = 0 at the top."""
    n = folds * per; g = []
    for j in range(rows + 1):
        t = j / rows; row = []
        for i in range(n + 1):
            u = i / n; x = x0 + (x1 - x0) * u; k = .55 + .45 * t; a = u * folds * T; yy = y + deep * k * (math.sin(a) + .25 * math.sin(2.3 * a + 1)); z = z1 + (z0 - z1) * t
            if swag: x = swag(t, x)
            row.append((x, yy, z))
        g.append(row)
    w = n + 1; v = [p for r in g for p in r] + [(p[0], p[1] + thick, p[2]) for r in g for p in r]; m = len(g) * w; f = []
    for j in range(rows):
        for i in range(n): a = j * w + i; f += [(a, a + w, a + w + 1, a + 1), (m + a, m + a + 1, m + a + w + 1, m + a + w)]
    return mesh("d", v, f)
def DrapeSide(flip=1):
    """One half of the front curtain, tied to the side: 3 m wide at the top, 6.6 high. The tie is at x 0 and it opens towards +X; its mirror is the other half."""
    reset(); tie = .66
    def swag(t, x):
        k = 1 - .62 * math.exp(-((t - tie) / .20) ** 2) - .10 * t; return x * k
    d = drape(0, 3.0, 0, 6.6, folds=11, deep=.12, swag=swag, rows=20)
    c = [tube([(-.02, -.10, 2.35), (.30, -.24, 2.24), (.75, -.26, 2.2), (1.14, -.16, 2.26), (1.18, .02, 2.32)], [.045] * 5, 8), tube([(.62, -.29, 2.2), (.64, -.33, 1.95), (.62, -.31, 1.82)], [.03, .035, .05], 8), lathe([(0, 1.45), (.10, 1.46), (.085, 1.62), (.05, 1.80), (.06, 1.86), (0, 1.88)], 12)]
    c[-1].data.transform(Matrix.Translation((.62, -.31, 0)))
    if flip < 0:
        for o in [d] + c:
            o.data.transform(Matrix.Diagonal((-1, 1, 1, 1))); o.data.flip_normals()
    out("DrapeSide" if flip > 0 else "DrapeOther", {"StageCurtain_Drape": d, "Gold_Tie": c}, dist=.5, sharp=70)
def DrapeOther(): DrapeSide(-1)
def DrapeBack():
    """The curtain at the back: 12 m wide, 6.6 high, closed."""
    reset(); out("DrapeBack", {"StageCurtain_Drape": drape(-6, 6, 0, 6.6, folds=34, deep=.10, rows=5, per=5), "Gold_Hem": [b((0, .0, .10), (12, .30, .07), bevel=.01)]}, dist=.4, sharp=70)
def Valance():
    """What hangs along the top: 12 m, scalloped, with a gold fringe. Its top is at 0."""
    reset(); d = []; f = []; n = 6
    for k in range(n):
        x0 = -6 + k * 2.0; pts = []
        for j in range(9):
            t = j / 8; sag = .55 + .85 * t; pts.append([(x0 + 2.0 * i / 16, -.10 - .13 * math.sin(math.pi * i / 16) * (.5 + .5 * math.sin(t * 17)), -.02 - t * (.45 + (1.35 - .45) * math.sin(math.pi * i / 16) ** .8)) for i in range(17)])
        w = 17; d.append(mesh("v", [p for r in pts for p in r], [(j * w + i, (j + 1) * w + i, (j + 1) * w + i + 1, j * w + i + 1) for j in range(8) for i in range(16)]))
        f.append(tube([(p[0], p[1] - .02, p[2]) for p in pts[-1][::2]], [.035] * 9, 6)); f.append(lathe([(0, -.86), (.07, -.85), (.055, -.62), (.03, -.5), (0, -.48)], 10)); f[-1].data.transform(Matrix.Translation((x0, -.12, 0)))
    out("Valance", {"StageCurtain_Valance": d + [b((0, -.02, -.12), (12, .05, .24))], "Gold_Fringe": f + [b((0, -.09, -.03), (12.1, .10, .07), bevel=.01)]}, dist=.4, sharp=70)
def StageArch():
    """Round the stage's opening: 12 m wide and 6.8 high inside, gold and cream, with bulbs. Origin at the stage's floor, 1 m above the hall's."""
    reset(); cr = []; go = []; bu = []
    for s in (-1, 1):
        x = s * 6.55; cr += [b((x, 0, 3.0), (.95, .60, 8.0), bevel=.03)]; go += [b((x, -.02, -.80), (1.15, .78, .42), bevel=.04), b((x, -.02, 6.65), (1.15, .78, .30), bevel=.04), b((x, -.02, 6.95), (1.28, .90, .16), bevel=.03)]
        for k in range(-2, 3): go.append(cyl((x + k * .165, -.31, -.5), (x + k * .165, -.31, 6.4), .055, seg=8))
        for i in range(17): bu.append(ball((s * 6.02, -.33, -.3 + i * .42), .065, sub=1))
        # A curl on top of each column
        a = [(x + s * .1 + .34 * (1 - t / 14) * math.cos(t * .72) * s, -.36, 6.02 + .34 * (1 - t / 14) * math.sin(t * .72)) for t in range(13)]; go.append(tube(a, [.06 - .003 * i for i in range(13)], 7))
    n = 26; top = [(-7.1 + 14.2 * i / n, 7.0 + 1.25 * max(0, math.sin(math.pi * i / n)) ** 1.5) for i in range(n + 1)]
    for y, z0, k in ((0, 0, cr),): k.append(loft([[(x, -.28, 6.8), (x, -.28, z), (x, .28, z), (x, .28, 6.8)] for x, z in top]))
    go += [tube([(x, -.28, z + .03) for x, z in top], [.11] * len(top), 8), cyl((-6.05, -.30, 6.82), (6.05, -.30, 6.82), .07, seg=8)]; bu += [ball((-5.7 + i * .456, -.36, 6.97), .065, sub=1) for i in range(26)]
    # The star in the middle
    p = [((.62 if i % 2 == 0 else .26) * math.sin(i * math.pi / 5), (.62 if i % 2 == 0 else .26) * math.cos(i * math.pi / 5)) for i in range(10)]; v = [(0, -.52, 7.62), (0, -.28, 7.62)] + [(x, -.32, 7.62 + z) for x, z in p]; go.append(mesh("s", v, [(0, 2 + i, 2 + (i + 1) % 10) for i in range(10)] + [(1, 2 + (i + 1) % 10, 2 + i) for i in range(10)]))
    out("StageArch", {"Limestone_Frame": cr, "Gold_Trim": go, "LampLight_Bulbs": bu}, dist=.6, sharp=40)
def JuryDesk():
    """The jury's desk: 5 m wide with three places, stars and lights on the front, a buzzer each."""
    reset(); n = 24; R_ = 9.0; pt = lambda t, r: (r * math.sin(t), -(r * math.cos(t) - R_ + .5)); A = .285; ts = [-A + 2 * A * i / n for i in range(n + 1)]
    prof = [(R_ - .10, .0), (R_ - .10, .90), (R_ - .55, .90), (R_ - .55, .84), (R_ - .18, .84), (R_ - .18, .0)]
    body = [loft([[(*pt(t, r), z) for r, z in prof] for t in ts])]; top = [loft([[(*pt(t, r), z) for r, z in ((R_ + .0, .90), (R_ + .0, .97), (R_ - .72, .97), (R_ - .72, .90))] for t in ts])]
    g = [tube([(*pt(t, R_ + .0), z) for t in ts], [.022] * (n + 1), 6) for z in (.90, .12)]; st = []; bz = []; lp = []
    for k in (-1, 0, 1):
        t = k * .185; x, y = pt(t, R_ - .075); m = Matrix.Translation((x, y, .50)) @ Matrix.Rotation(t, 4, "Z"); p = [((.27 if i % 2 == 0 else .11) * math.sin(i * math.pi / 5), (.27 if i % 2 == 0 else .11) * math.cos(i * math.pi / 5)) for i in range(10)]
        s = mesh("s", [(0, -.05, 0)] + [(a, 0, c) for a, c in p], [(0, 1 + i, 1 + (i + 1) % 10) for i in range(10)]); s.data.transform(m); st.append(s)
        x, y = pt(t + .055, R_ - .42); bz.append(lathe([(0, 1.05), (.05, 1.045), (.075, 1.01), (.075, 1.0), (0, 1.0)], 18)); bz[-1].data.transform(Matrix.Translation((x, y, 0))); g.append(cyl((x, y, .97), (x, y, 1.0), .095, seg=18)); x, y = pt(t - .05, R_ - .40); lp += [lathe([(0, .97), (.035, .97), (.032, 1.12), (.030, 1.12), (.028, .985), (0, .985)], 14)]; lp[-1].data.transform(Matrix.Translation((x, y, 0)))
    bu = [ball((*pt(t, R_ - .06), .80), .028, sub=1) for t in [-.27 + i * .54 / 26 for i in range(27)]]
    out("JuryDesk", {"BoardDark_Desk": body, "Black_Top": top, "Gold_Trim": g + st, "ButtonRed_Buzzers": bz, "LampLight_Bulbs": bu, "PaneBlue_Glasses": lp}, dist=.5)
def MagicTable():
    """A small round table under a purple cloth, a top hat upside down on it (its rim is at z 1.07, 13 cm inside), a wand beside it."""
    reset(); n = 72; rows = []
    for z, r, w in ((.86, .0, 0), (.86, .36, 0), (.855, .40, .004), (.80, .425, .012), (.60, .44, .026), (.34, .46, .038)):
        rows.append([((r + w * math.cos(k / n * T * 12)) * math.cos(k / n * T), (r + w * math.cos(k / n * T * 12)) * math.sin(k / n * T), z - (.03 * math.cos(k / n * T * 4) if z < .4 else 0)) for k in range(n)])
    cl = [loft(rows, caps=(False, False))]; hem = [tube([(p[0] * 1.01, p[1] * 1.01, p[2]) for p in rows[-1][::3]] + [(rows[-1][0][0] * 1.01, rows[-1][0][1] * 1.01, rows[-1][0][2])], [.012] * 25, 5)]
    leg = [cyl((0, 0, .05), (0, 0, .8), .04, seg=12)] + [tube([(0, 0, .14), (.2 * math.cos(a), .2 * math.sin(a), .08), (.33 * math.cos(a), .33 * math.sin(a), .02)], [.03, .028, .022], 8) for a in (.5, 2.6, 4.7)]
    h = [lathe([(0, .862), (.115, .862), (.118, .87), (.108, .96), (.114, 1.052), (.150, 1.060), (.205, 1.080), (.208, 1.074), (.150, 1.050), (.120, 1.044), (.112, 1.03), (.100, .95), (.108, .875), (0, .872)], 32)]; band = [cyl((0, 0, 1.015), (0, 0, 1.045), .1165, seg=32)]; h_in = [cyl((0, 0, .878), (0, 0, .882), .103, seg=24)]
    a, c = V((-.30, -.16, .875)), V((-.02, -.33, .875)); u = (c - a).normalized(); w_ = [cyl(a + u * .04, c - u * .04, .009, seg=10)]; tips = [cyl(a, a + u * .04, .0095, seg=10), cyl(c - u * .04, c, .0095, seg=10)]
    st = []
    for i in range(14):
        an = i / 14 * T + .2; z = .46 + .22 * ((i * 5) % 3) / 2; r = .455 if z > .6 else .485; s = mesh("s", [(0, -.004, 0)] + [((.035 if k % 2 == 0 else .014) * math.sin(k * math.pi / 5), 0, (.035 if k % 2 == 0 else .014) * math.cos(k * math.pi / 5)) for k in range(10)], [(0, 1 + k, 1 + (k + 1) % 10) for k in range(10)]); s.data.transform(Matrix.Rotation(an, 4, "Z") @ Matrix.Translation((0, -r + .012 * ((i * 3) % 2), z))); st.append(s)
    out("MagicTable", {"Purple_Cloth": cl, "Gold_Stars": hem + st, "DarkWood_Leg": leg, "Black_Hat": h + w_, "Red_Band": band, "Darkness_Inside": h_in, "White_Tips": tips}, dist=.3, sharp=50)
def Rabbit():
    """What comes out of the hat. You hold it by its ears: that's the origin, it hangs below. 34 cm."""
    reset(); f = lambda o, k, q: [setattr(v, "co", v.co + v.co.normalized() * k * noise.noise(v.co * q)) for v in o.data.vertices] and o
    body = [f(ball((0, .015, -.255), (.062, .070, .088), sub=4), .010, 45), f(ball((0, -.012, -.155), (.046, .055, .046), sub=3), .006, 60), ball((-.022, -.052, -.168), (.022, .020, .017), sub=2), ball((.022, -.052, -.168), (.022, .020, .017), sub=2), f(ball((0, .090, -.300), .026, sub=3), .012, 90)]
    body += [tube([(s * .014, .0, -.125), (s * .017, .006, -.06), (s * .010, .004, .012), (s * .012, .0, .05)], [.012, .019, .013, .008], 8) for s in (-1, 1)] + [tube([(s * .036, -.030, -.215), (s * .040, -.062, -.235), (s * .034, -.074, -.262)], [.018, .015, .014], 8) for s in (-1, 1)] + [tube([(s * .045, .010, -.315), (s * .050, -.030, -.345), (s * .046, -.066, -.350)], [.030, .022, .017], 8) for s in (-1, 1)]
    pink = [ball((0, -.070, -.158), (.008, .006, .006), sub=2)] + [tube([(s * .0155, -.012, -.105), (s * .017, -.013, -.06), (s * .011, -.009, .0)], [.004, .009, .004], 6) for s in (-1, 1)]; eye = [ball((s * .034, -.040, -.146), .0095, sub=2) for s in (-1, 1)]; te = [b((0, -.066, -.180), (.012, .006, .014), bevel=.002)]
    out("Rabbit", {"White_Fur": body, "Pink_Nose": pink, "Black_Eyes": eye, "Bone_Teeth": te}, dist=.06, sharp=80)
def ScoreCard():
    """A round card on a stick. Your fist goes round the stick at the origin; the card's middle is 26 cm up, its front looks at -Y."""
    reset(); st = [cyl((0, 0, -.09), (0, 0, .17), .012, seg=10)]; c = [cyl((0, -.006, .27), (0, .006, .27), .135, seg=36)]; r = [ring((0, 0, .27), .135, .011, (90, 0, 0), 40, 7)]
    out("ScoreCard", {"Wood_Stick": st, "PaintWhite_Card": c, "Red_Rim": r}, dist=.1)

ALL = ["DrapeSide", "DrapeOther", "DrapeBack", "Valance", "StageArch", "JuryDesk", "MagicTable", "Rabbit", "ScoreCard"]
if __name__ == "__main__":
    for f in sys.argv[1:] or ALL: globals()[f]()

"""The monsters of v0.6 that walk about upstairs: Stitches, Longneck, the Clown, the Diver, the Conductor, and the ones from the big Backrooms.
Run: python3 tools/blender/make_monsters.py [Name ...]   (pip install bpy)
Front = -Y (Unity's +Z). Every one of them is measured while it's made: the lines printed at the end go into Runtime/Avatar/Anatomy.cs and Joints.cs
(Blender's x, y, z is Unity's -x, z, -y)."""
import os, sys, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
from kit import _only
from make_props import lathe

U = lambda p: "V(%sf, %sf, %sf)" % tuple(("%.3f" % (v + 0.0)).rstrip("0").rstrip(".").replace("-0.000", "0") or "0" for v in (-p[0], p[2], -p[1]))


def cut(o, at, way):
    """The slice through a part at a spot: its middle, half its width, half its height."""
    way = V(way).normalized(); at = V(at); pts = []
    side = way.cross(V((0, 0, 1))) if abs(way.z) < .9 else way.cross(V((0, 1, 0)))
    side.normalize(); up = side.cross(way)
    for e in o.data.edges:
        a, b = (o.matrix_world @ o.data.vertices[i].co for i in e.vertices)
        da, db = (a - at).dot(way), (b - at).dot(way)
        if da * db < 0:
            p = a.lerp(b, da / (da - db))
            if (p - at).length < .5: pts.append(p)
    if not pts: return at, .1, .1
    xs, ys = [(p - at).dot(side) for p in pts], [(p - at).dot(up) for p in pts]
    c = at + side * (max(xs) + min(xs)) / 2 + up * (max(ys) + min(ys)) / 2
    return c, (max(xs) - min(xs)) / 2, (max(ys) - min(ys)) / 2


def measure(name, neck, body, head, sh, arm, arms, hip, leg, legs, soft=.06, through=()):
    """arms/legs: (elbow, wrist, tip) of the left one (x > 0 here)."""
    def pair(what, part, j, bend, o):
        d = V(bend[0]) - V(j); w = d.normalized(); at, a, b = cut(o, V(j) + w * min(.14, d.length * .33), w)
        print(f'            Pair(k, Limb.{what}L, "{part}", {U(j)}, {U(bend[2])}, {U(at)}, {U(w)}, {a:.3f}f, {b:.3f}f);')
        print(f'            //J Pair(MonsterKind.{name}, Limb.{what}L, {U(bend[0])}, {U(bend[1])}, {U(bend[2])}, {soft}f);')
    way = V(neck[1]).normalized(); at, a, b = cut(body, V(neck[0]), way); pa, pw, ph = cut(head, V(neck[0]) + way * neck[2], way)
    top = max((head.matrix_world @ v.co for v in head.data.vertices), key=lambda p: p.z)
    names = "".join(f', "{t}"' for t in (head.name,) + tuple(through))
    print(f'            k = MonsterKind.{name};')
    print(f'            Head(k, {U(neck[0])}, {U(top)}, {U(at)}, {U(way)}, {a:.3f}f, {b:.3f}f, {U(pa)}, {U(way)}, {pw:.3f}f, {ph:.3f}f, "{body.name}"{names});')
    pair("Arm", arm[0].name[:-1], sh, arms, arm[0]); pair("Leg", leg[0].name[:-1], hip, legs, leg[0])


def trim(out, small=300, **more):
    """The big skins stay as they are; buttons, teeth and thread don't need many triangles. more: tail of a name = its own limit."""
    for o in out:
        n = next((v for k, v in more.items() if o.name.endswith(k)), small)
        if sum(len(q.vertices) - 2 for q in o.data.polygons) > n and o.name not in SKINS: thin(o, n)

SKINS = set()
def S(s, p): return (p[0] * s, p[1], p[2])
def SS(s, *ps): return [S(s, p) for p in ps]
def skins(out, *names):
    SKINS.clear(); SKINS.update(o.name for o in out if any(o.name.startswith(n + "_") for n in names))
def nz(p, f, o=4): return noise.fractal(p * f, 1, 2, o)
def fingers(s, at, n, spread, long, r, tris=0, bend=.4, down=-1.0):
    out = []
    for i in range(n):
        x = (i - (n - 1) / 2) * spread; a = V(at) + V((x * s, -.01, 0)); m = a + V((x * .5 * s, -long * .35, down * long * .45)); e = m + V((0, long * bend * .3, down * long * .55))
        out.append(tube([a, m, e], [r, r * .86, r * .3], 7))
    return out


# ------------------------------------------------------------------ Stitches
def Stitches():
    """Somebody sewed it together from whatever was left over. A rag doll as big as a wardrobe, and it kept the needle. ~2.1 m."""
    reset()
    body = fuse([ball((0, .02, 1.16), (.31, .25, .36)), ball((0, -.03, .92), (.30, .27, .24)), ball((0, .05, 1.46), (.29, .20, .18)), both(ball((.27, .03, 1.50), (.14, .14, .13))), ball((.16, .16, 1.30), (.17, .13, .20)), tube([(0, .02, 1.5), (0, -.04, 1.66)], [.14, .11])],
                "Stitches_Body", .017, 3, 2600, .012, 6)
    P = (0, -.02, 1.63)
    head = fuse([ball((0, -.09, 1.86), (.235, .22, .225)), ball((0, -.15, 1.76), (.20, .19, .13)), both(ball((.20, -.02, 2.06), (.095, .05, .11))), ball((.0, -.05, 1.67), (.12, .12, .10)), tube([(0, -.29, 1.86), (.01, -.36, 1.82), (.015, -.385, 1.73)], [.045, .055, .05])], "Stitches_Head", .0135, 3, 1700, .008, 8)
    # A row of thread over every seam, and a mouth that's been sewn shut and torn open again.
    def seam(pts, n, w, r=.0075):
        out = []; P_ = [V(p) for p in pts]; L = [(b - a).length for a, b in zip(P_, P_[1:])]; T = sum(L)
        for i in range(n):
            d = T * (i + .5) / n; k = 0
            while d > L[k] and k < len(L) - 1: d -= L[k]; k += 1
            a, b = P_[k], P_[k + 1]; m = a.lerp(b, d / L[k]); side = (b - a).normalized().cross(m - V((0, .02, m.z))).normalized()
            u = (m - V((0, .02, m.z))).normalized() * .012; e = m + side * w + (b - a).normalized() * .012; out += [cone(m - side * w, m + u, r, r, 4), cone(m + u, e, r, r, 4)]
        return out
    mouth = fuse([tube([(-.155, -.255, 1.80), (-.08, -.325, 1.735), (0, -.335, 1.715), (.08, -.325, 1.735), (.155, -.255, 1.80)], [.012, .034, .038, .034, .012])], "GnashMouth_Head", .009, 1, 260)
    teeth = join([cone((x, -.335 + abs(x) * .4, 1.765 + abs(x) * .3), (x * .95, -.35 + abs(x) * .4, 1.715 + abs(x) * .3), .013, .002, 5) for x in (-.11, -.07, -.035, .035, .07, .11)] + [cone((x, -.33 + abs(x) * .4, 1.685 + abs(x) * .3), (x, -.345 + abs(x) * .4, 1.73 + abs(x) * .3), .012, .002, 5) for x in (-.09, -.05, .0, .05, .09)], "Teeth_Head")
    ht = join([tube([(x, -.335 + abs(x) * .45, 1.80 + abs(x) * .3), (x + .008, -.375 + abs(x) * .45, 1.74 + abs(x) * .3), (x, -.335 + abs(x) * .45, 1.67 + abs(x) * .3)], [.0055] * 3, 5) for x in (-.13, -.09, -.03, .06, .12)]
              + seam([(-.02, -.30, 1.95), (-.03, -.25, 2.03), (-.02, -.10, 2.085), (0, .06, 2.05), (0, .13, 1.9)], 11, .032), "Black_HeadThread")
    button = lathe([(0, .014), (.040, .014), (.046, .022), (.058, .020), (.060, .006), (.056, 0), (0, 0)], 18); button.data.transform(Matrix.Translation(V((.092, -.285, 1.905))) @ V((.34, -1, .16)).to_track_quat("Z", "Y").to_matrix().to_4x4())
    but = join([button], "Red_HeadButton")
    cross = join([tube([(.092 + a * .022, -.303, 1.907 + b * .022), (.092 - a * .022, -.303, 1.907 - b * .022)], [.005, .005], 5) for a, b in ((1, 1), (1, -1))], "Black_HeadCross")
    socket = join([ball((-.092, -.268, 1.905), (.050, .034, .050), sub=2)], "Black_HeadHole"); eye = join([ball((-.092, -.298, 1.905), .017, sub=2)], "MonsterEye_Head")
    btn = join([ball((-.01, -.285 - .012 * (i == 2), 1.20 - i * .15), (.028, .014, .028), sub=2) for i in range(3)], "Black_Buttons")
    seams = join(seam([(.02, -.17, 1.56), (.0, -.235, 1.40), (.0, -.27, 1.1), (.0, -.27, .8)], 15, .045) + seam([(-.30, -.02, 1.32), (-.18, -.20, 1.28), (0, -.255, 1.26), (.18, -.20, 1.30), (.31, -.02, 1.34)], 14, .04) + seam([(.27, .10, 1.0), (.12, .25, 1.12), (-.12, .24, 1.3), (-.25, .08, 1.45)], 12, .04), "Black_Thread")
    stuff = fuse([ball((.17, -.215, 1.02), (.07, .05, .05)), ball((.20, -.23, .97), (.045, .04, .05)), ball((.13, -.25, 1.0), (.04, .035, .035)), ball((-.24, .02, 1.60), (.05, .05, .04))], "White_Stuffing", .012, 1, 300, .012, 20)
    for o in (head, mouth, teeth, ht, but, cross, socket, eye): pivot(o, P)
    out = [body, head, mouth, teeth, ht, but, cross, socket, eye, btn, seams, stuff]
    sh, hip = (.29, .03, 1.50), (.15, .03, .86); A = ((.47, .10, 1.06), (.50, -.14, .66), (.50, -.30, .34)); L = ((.21, -.07, .47), (.20, .05, .13), (.20, -.20, .05)); arms, legs = [], []
    for s, side in ((1, "L"), (-1, "R")):
        k = 1.0 if s == 1 else 1.12
        a = fuse([tube(SS(s, sh, (.40, .09, 1.28), A[0]), [.115 * k, .10 * k, .088 * k]), tube(SS(s, A[0], (.50, .0, .84), A[1]), [.088 * k, .105 * k, .080 * k]), ball(S(s, (.50, -.19, .575)), (.10 * k, .085, .10)), fingers(s, S(s, (.50, -.21, .52)), 3, .075, .22, .040 * k, bend=.2)], "Stitches_Arm" + side, .015, 3, 1000, .007, 8)
        th = join([tube([V(S(s, A[0])) + V((math.cos(t) * .096 * k, math.sin(t) * .096 * k, -.022)), V(S(s, A[0])) + V((math.cos(t) * .108 * k, math.sin(t) * .108 * k, 0)), V(S(s, A[0])) + V((math.cos(t + .16) * .096 * k, math.sin(t + .16) * .096 * k, .026))], [.007] * 3, 4) for t in [i * .57 for i in range(11)]], "Black_ArmThread" + side)
        g = fuse([tube(SS(s, hip, L[0]), [.135, .098]), tube(SS(s, L[0], (.21, .0, .30), L[1]), [.098, .10, .078]), ball(S(s, (.20, -.07, .075)), (.095, .17, .075))], "Stitches_Leg" + side, .016, 3, 640, .007, 8)
        out += [a, th, g]; arms.append(a); legs.append(g); pivot(a, S(s, sh)); pivot(th, S(s, sh)); pivot(g, S(s, hip))
        if s == 1:
            n = join([tube([(.52, -.10, .44), (.50, -.75, .50)], [.017, .015], 8), cone((.50, -.75, .50), (.495, -1.12, .53), .015, .0015, 8), tube([(.52, -.10, .46), (.54, .03, .46), (.52, .10, .435), (.50, .03, .41), (.52, -.10, .42)], [.011] * 5, 6)], "Metal_ArmNeedleL")
            t = join([tube([(.52, .08, .435), (.60, .16, .30), (.66, .02, .12), (.55, .22, .03), (.70, .38, .012)], [.006] * 5, 5)], "Red_ArmThreadL"); pivot(n, sh); pivot(t, sh); out += [n, t]
    cols = [(1, 1, 1), (.62, .80, .92), (.95, .62, .55), (.66, .86, .62), (1, .86, .50), (.80, .66, .90), (.72, .58, .46)]
    seeds = [V((random.Random(i).uniform(-.6, .6), random.Random(i + 50).uniform(-.4, .4), random.Random(i + 99).uniform(0, 2.2))) for i in range(34)]
    def patch(p, n):
        q = p + V((nz(p, 5) * .03, 0, nz(p + V((4, 0, 0)), 5) * .03)); d = sorted((((q - s).length, i) for i, s in enumerate(seeds)))
        c = cols[d[0][1] % 7]; k = .80 + nz(p, 26, 2) * .22 - .5 * step(.05, .0, d[1][0] - d[0][0]); return mix((c[0] * k, c[1] * k, c[2] * k), (.40, .16, .12), step(.18, .42, nz(p + V((9, 9, 2)), 3)) * .75)
    skins(out, "Stitches"); trim(out, 260, Thread=620, HeadThread=420)
    shade(out, {o.name: patch for o in out if o.name.startswith("Stitches_")}, ao=.65, dist=.25); export("Stitches", out)
    measure("Stitches", (P, (0, -.25, 1), .05), body, head, sh, arms, A, hip, legs, L, .07)


# ------------------------------------------------------------------ Longneck
def Longneck():
    """It looks over walls. When it has seen you the neck comes first and the rest follows. ~3 m with its head up."""
    reset()
    body = fuse([tube([(0, .10, 1.02), (0, .22, 1.24), (0, .20, 1.50), (0, .04, 1.70), (0, -.10, 1.78)], [.13, .115, .165, .15, .095]), both(tube([(.04, .10, 1.62), (.17, .05, 1.66), (.26, .0, 1.60)], [.09, .09, .075])), both(ball((.08, .10, 1.0), (.10, .10, .10))), ball((0, .06, 1.42), (.13, .12, .15))]
                + [both(tube([(.03, .10, 1.56 - i * .075), (.135, .05, 1.53 - i * .075), (.10, -.06, 1.49 - i * .075), (.02, -.10, 1.47 - i * .075)], [.011, .016, .015, .009])) for i in range(5)] + [ball((0, .245 + .055 * math.sin(i * .8), 1.10 + i * .085), (.024, .034, .027)) for i in range(6)], "Longneck_Body", .012, 2, 2600, .005, 18)
    P = (0, -.08, 1.77); N = [(0, -.06, 1.74), (.0, -.20, 1.92), (.03, -.18, 2.16), (.02, -.02, 2.40), (-.01, .02, 2.64), (0, -.10, 2.82)]
    head = fuse([tube(N, [.082, .062, .053, .050, .052, .066])] + [ball(V(N[1]).lerp(V(N[4]), i / 9) + V((0, .045 + .03 * math.sin(i * .5), 0)), (.018, .026, .018)) for i in range(0)] + [ball((0, -.17, 2.90), (.105, .14, .10)), ball((0, -.27, 2.85), (.085, .09, .07)), tube([(0, -.33, 2.89), (0, -.42, 2.86), (0, -.45, 2.77)], [.026, .034, .030]),
                 both(tube([(.085, -.15, 2.85), (.085, -.25, 2.755), (.045, -.325, 2.725), (0, -.335, 2.72)], [.026, .024, .023, .024])), both(tube([(.09, -.10, 2.92), (.135, -.07, 2.95), (.15, -.05, 3.0)], [.024, .022, .006]))], "Longneck_Head", .0105, 2, 2300, .004, 20)
    maw = fuse([ball((0, -.21, 2.805), (.082, .115, .06))], "GnashMouth_Head", .009, 1, 260)
    teeth = join([cone((.078 * math.sin(a), -.215 - .105 * math.cos(a), 2.835 if k else 2.765), (.074 * math.sin(a), -.215 - .103 * math.cos(a), 2.80 if k else 2.80), .0085, .003, 5) for k in (0, 1) for a in [-1.25 + i * .25 for i in range(11)]], "Teeth_Head")
    eyes = join(both(ball((.052, -.268, 2.935), (.023, .018, .026), sub=2)), "White_HeadEyes"); pup = join(both(ball((.054, -.284, 2.935), (.009, .006, .011), sub=2)), "Black_HeadPupils")
    hair = join([tube([(x, -.10 + y, 2.985), (x * 1.8, -.02 + y, 2.97 - .02 * i), (x * 2.2, .02 + y, 2.78 - .05 * (i % 3))], [.006, .005, .002], 4) for i, (x, y) in enumerate(((.02, 0), (-.02, .02), (.045, -.03), (-.045, -.02), (.03, .04), (-.05, .03), (.055, .02), (0, .05)))], "Black_HeadHair")
    for o in (head, maw, teeth, eyes, pup, hair): pivot(o, P)
    out = [body, head, maw, teeth, eyes, pup, hair]
    sh, hip = (.25, .01, 1.60), (.10, .09, 1.0); A = ((.37, .16, 1.06), (.38, -.10, .56), (.38, -.24, .12)); L = ((.17, -.10, .60), (.16, .14, .28), (.16, -.12, .03)); arms, legs = [], []
    for s, side in ((1, "L"), (-1, "R")):
        a = fuse([tube(SS(s, sh, (.33, .12, 1.32), A[0]), [.072, .054, .045]), tube(SS(s, A[0], (.39, .06, .82), A[1]), [.048, .052, .036]), ball(S(s, (.38, -.13, .49)), (.052, .04, .065)), fingers(s, S(s, (.38, -.14, .45)), 3, .038, .38, .017, bend=.1)], "Longneck_Arm" + side, .0098, 2, 1000, .003, 18)
        g = fuse([tube(SS(s, hip, L[0]), [.098, .060]), tube(SS(s, L[0], (.17, .05, .44), L[1]), [.060, .056, .034]), tube(SS(s, L[1], (.16, .06, .10), (.16, -.02, .035)), [.034, .036, .036]), [tube([S(s, (.16 + x, -.02, .035)), S(s, (.16 + x * 1.7, -.13, .02))], [.024, .010], 6) for x in (-.03, 0, .03)]], "Longneck_Leg" + side, .0105, 2, 700, .003, 18)
        out += [a, g]; arms.append(a); legs.append(g); pivot(a, S(s, sh)); pivot(g, S(s, hip))
    def skin(p, n):
        k = .84 + nz(p, 8) * .30; c = mix((k, k * .97, k * .94), (.74, .42, .42), step(.12, .5, nz(p + V((3, 0, 1)), 4)) * .55); return mix(c, (.55, .40, .46), step(.55, .08, p.z) * .5)
    skins(out, "Longneck"); trim(out, 240)
    shade(out, {o.name: skin for o in out if o.name.startswith("Longneck_")}, ao=.7, dist=.22); export("Longneck", out)
    measure("Longneck", (P, (0, -.55, .85), .06), body, head, sh, arms, A, hip, legs, L, .045)


# ------------------------------------------------------------------ the Clown
def Clown():
    """Everybody's birthday. Fat, striped, and the smile isn't painted on. ~2.2 m."""
    reset()
    body = fuse([ball((0, -.05, 1.06), (.40, .38, .36)), ball((0, .0, 1.36), (.31, .27, .28)), both(ball((.27, .02, 1.50), (.14, .15, .13))), ball((0, .02, .84), (.30, .27, .16)), tube([(0, .02, 1.5), (0, -.02, 1.68)], [.15, .10])], "ClownSuit_Body", .017, 3, 4200)
    pom = join([ball((0, -.43 + .10 * abs(i - 1), 1.30 - i * .20), .055, sub=2) for i in range(3)], "ClownHair_Pompoms")
    ruff = []
    for j, (r, z) in enumerate(((.31, 1.625),)):
        n = 44; vs = [(math.cos(t) * rr, math.sin(t) * rr - .0, z + (.035 * math.sin(t * 11) if rr > .12 else 0) + (.0 if rr > .12 else .02)) for rr in (.10, r) for t in [i * 2 * math.pi / n for i in range(n)]]
        me = bpy.data.meshes.new("r"); me.from_pydata(vs + [(x, y, q - .012) for x, y, q in vs], [], [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)] + [(2 * n + i, 3 * n + i, 3 * n + (i + 1) % n, 2 * n + (i + 1) % n) for i in range(n)] + [(n + i, n + (i + 1) % n, 3 * n + (i + 1) % n, 3 * n + i) for i in range(n)])
        o = bpy.data.objects.new("r", me); bpy.context.collection.objects.link(o); ruff.append(o)
    ruff = join(ruff, "White_Ruff")
    P = (0, -.01, 1.66)
    head = fuse([ball((0, -.08, 1.92), (.205, .205, .225)), ball((0, -.13, 1.82), (.19, .18, .14)), both(ball((.13, -.20, 1.86), (.075, .065, .06))), both(ball((.205, -.05, 1.90), (.03, .045, .06))), tube([(0, 0, 1.64), (0, -.04, 1.78)], [.10, .12])], "ClownFace_Head", .013, 3, 1500)
    nose = join([tube([(0, -.275, 1.90), (.0, -.35, 1.90), (.0, -.40, 1.84), (0, -.405, 1.745)], [.045, .062, .072, .062], 14)], "Red_HeadNose")
    maw = fuse([tube([(-.155, -.215, 1.875), (-.10, -.265, 1.775), (0, -.285, 1.735), (.10, -.265, 1.775), (.155, -.215, 1.875)], [.012, .048, .060, .048, .012])], "GnashMouth_Head", .009, 1, 340)
    teeth = join([cone((x, -.300 + abs(x) * .42, 1.795 + x * x * 4.2), (x * .96, -.325 + abs(x) * .42, 1.735 + x * x * 4.2), .016, .002, 5) for x in [-.12 + i * .03 for i in range(9)]] + [cone((x, -.295 + abs(x) * .42, 1.690 + x * x * 4.2), (x, -.318 + abs(x) * .42, 1.75 + x * x * 4.2), .014, .002, 5) for x in [-.105 + i * .03 for i in range(8)]], "Teeth_Head")
    lips = join([tube([(-.18, -.205, 1.90), (-.115, -.265, 1.825 - .0), (0, -.29, 1.803), (.115, -.265, 1.825), (.18, -.205, 1.90)], [.010, .015, .013, .015, .010], 7), tube([(-.18, -.205, 1.90), (-.115, -.262, 1.735), (0, -.288, 1.682), (.115, -.262, 1.735), (.18, -.205, 1.90)], [.010, .017, .018, .017, .010], 7)], "Red_HeadLips")
    eyes = join(both(ball((.078, -.262, 1.985), (.040, .026, .048), sub=3)), "Black_HeadEyes"); pup = join(both(ball((.074, -.287, 1.985), .012, sub=2)), "MonsterEye_Head")
    brow = join(both(tube([(.035, -.262, 2.055), (.08, -.258, 2.10), (.13, -.215, 2.085)], [.008, .014, .005], 6)), "Blue_HeadBrows")
    hair = fuse([both(*[ball((.20 + .045 * math.cos(i * 1.9), .0 + .10 * math.sin(i * 1.3), 1.98 + .10 * math.sin(i * 2.1)), .085 + .02 * (i % 2)) for i in range(9)]), both(ball((.25, .02, 2.0), .10))], "ClownHair_Head", .016, 1, 900, .020, 12)
    hat = join([cone((.03, -.06, 2.115), (.10, .0, 2.42), .085, .004, 16)], "Yellow_HeadHat"); hp = join([ball((.10, .0, 2.43), .034, sub=2), ball((.045, -.13, 2.20), .018, sub=2), ball((.10, -.085, 2.27), .018, sub=2)], "Red_HeadHatPom")
    for o in (head, nose, maw, teeth, lips, eyes, pup, brow, hair, hat, hp): pivot(o, P)
    out = [body, pom, ruff, head, nose, maw, teeth, lips, eyes, pup, brow, hair, hat, hp]
    sh, hip = (.29, .02, 1.50), (.16, .02, .82); A = ((.50, .10, 1.12), (.53, -.12, .74), (.53, -.28, .42)); L = ((.21, -.06, .47), (.21, .04, .16), (.23, -.30, .06)); arms, legs = [], []
    for s, side in ((1, "L"), (-1, "R")):
        a = fuse([tube(SS(s, sh, (.42, .09, 1.32), A[0]), [.135, .13, .115]), tube(SS(s, A[0], (.53, .0, .94), A[1]), [.115, .125, .105])], "ClownSuit_Arm" + side, .016, 3, 1100)
        cuff = join([lathe([(.075, .03), (.125, .035), (.135, 0), (.125, -.035), (.07, -.03)], 16)], "White_ArmCuff" + side); cuff.data.transform(Matrix.Translation(V(S(s, (.53, -.135, .715)))) @ V((0, -.35, -1)).to_track_quat("Z", "Y").to_matrix().to_4x4())
        gl = fuse([ball(S(s, (.53, -.185, .625)), (.092, .072, .095)), fingers(s, S(s, (.53, -.20, .57)), 3, .066, .19, .037, bend=.3), tube(SS(s, (.46, -.20, .64), (.41, -.26, .60), (.40, -.30, .54)), [.034, .032, .022])], "White_ArmGlove" + side, .013, 3, 620)
        nail = join([cone(S(s, (.53 + x * 1.35, -.255, .39)), S(s, (.53 + x * 1.4, -.265, .29)), .015, .001, 5) for x in (-.07, 0, .07)], "Claw_Arm" + side)
        g = fuse([tube(SS(s, hip, L[0]), [.165, .145]), tube(SS(s, L[0], (.21, .0, .30), L[1]), [.145, .14, .11])], "ClownSuit_Leg" + side, .018, 3, 480)
        shoe = fuse([ball(S(s, (.22, -.04, .085)), (.10, .15, .085)), ball(S(s, (.24, -.26, .085)), (.125, .15, .085)), ball(S(s, (.21, .02, .14)), (.085, .085, .09))], "Red_Leg" + side + "Shoe", .013, 3, 480)
        out += [a, cuff, gl, nail, g, shoe]; arms.append(a); legs.append(g)
        for o in (a, cuff, gl, nail): pivot(o, S(s, sh))
        for o in (g, shoe): pivot(o, S(s, hip))
    def stripes(p, n):
        a = math.atan2(p.x, -p.y) if abs(p.x) < .36 else p.z * 7 + 1.0; on = step(-.10, .10, math.sin(a * 5)); c = mix((.92, .90, .84), (.80, .10, .12) if p.x > 0 else (.16, .30, .78), on)
        k = .92 + nz(p, 12) * .14; return mix((c[0] * k, c[1] * k, c[2] * k), (.30, .16, .10), step(.15, .5, nz(p + V((1, 5, 2)), 3)) * .6)
    def face(p, n): k = .94 + nz(p, 14) * .12; c = mix((k, k, k * .97), (.30, .42, .80), step(.075, .045, math.hypot(abs(p.x) - .078, (p.z - 1.995) * .72)) * .85); return mix(c, (.55, .34, .30), step(.2, .55, nz(p + V((7, 1, 1)), 6)) * .5)
    skins(out, "ClownSuit", "ClownFace"); trim(out, 240, Ruff=400, _Head=600, GloveL=420, GloveR=420, ShoeL=300, ShoeR=300, Maw=260)
    shade(out, {**{o.name: stripes for o in out if o.name.startswith("ClownSuit_")}, "ClownFace_Head": face}, ao=.6, dist=.25); export("Clown", out)
    measure("Clown", (P, (0, -.2, 1), .04), body, head, sh, arms, A, hip, legs, L, .09)


# ------------------------------------------------------------------ the Diver
def Diver():
    """Went down a hundred years ago. Somebody pulled the suit back up. ~2.2 m."""
    reset()
    body = fuse([ball((0, .0, 1.24), (.33, .26, .32)), ball((0, .0, .96), (.30, .25, .20)), both(ball((.29, .01, 1.46), (.15, .16, .14))), ball((0, .0, 1.48), (.26, .21, .13)), both(tube([(.05, -.24, 1.05), (.18, -.22, 1.12), (.28, -.10, 1.10)], [.02, .026, .02])), tube([(0, 0, 1.5), (0, 0, 1.64)], [.17, .15])], "DiverSuit_Body", .017, 2, 2500, .014, 7)
    plate = join([lathe([(.175, 1.63), (.20, 1.60), (.30, 1.535), (.335, 1.47), (.325, 1.455), (.18, 1.52)], 28)], "Brass_Plate")
    for v in plate.data.vertices: v.co.y *= .86
    bolts = join([ball((math.cos(t) * .305, math.sin(t) * .262, 1.505), .017, sub=1) for t in [i * math.pi / 6 for i in range(12)]], "Gold_Bolts")
    lead = join([box((0, -.285, 1.20), (.20, .06, .17), (6, 0, 0), .02), box((0, .285, 1.20), (.24, .07, .24), (0, 0, 0), .02)], "Metal_Weights"); rope = join([tube([(s * .10, -.30, 1.28), (s * .17, -.22, 1.45), (s * .15, .0, 1.56), (s * .12, .28, 1.32)], [.012] * 4, 6) for s in (1, -1)] + [tube([(math.cos(t) * .315, math.sin(t) * .265, .95 + .01 * math.sin(3 * t)) for t in [i * math.pi / 5 for i in range(11)]], [.02] * 11, 6)], "Rope_Belt")
    knife = join([box((-.20, -.255, .90), (.045, .03, .20), (0, 6, 0), .008), tube([(-.19, -.26, 1.00), (-.185, -.265, 1.07)], [.014, .016], 7)], "Leather_Knife")
    P = (0, .0, 1.62)
    head = join([lathe([(0, 2.115), (.08, 2.108), (.16, 2.065), (.215, 1.98), (.232, 1.88), (.215, 1.77), (.18, 1.69), (.178, 1.655), (.20, 1.65), (.20, 1.622), (.165, 1.62)], 30)], "Brass_Head")
    rims, glass, bars, dark = [], [], [], []
    for d, r in (((0, -1, 0), .098), ((1, -.12, .05), .068), ((-1, -.12, .05), .068), ((0, -.62, .85), .056)):
        d = V(d).normalized(); c = V((0, 0, 1.885)) + d * .222; q = Matrix.Translation(c) @ d.to_track_quat("Z", "Y").to_matrix().to_4x4()
        a = lathe([(r * .92, -.03), (r * 1.28, -.03), (r * 1.30, .018), (r * 1.08, .034), (r * .92, .024)], 22); a.data.transform(q); rims.append(a)
        g = lathe([(0, .012), (r * .6, .008), (r * .95, -.004)], 18); g.data.transform(q); glass.append(g)
        for k in range(-1, 2): b = tube([(k * r * .5, -r * .86, .036), (k * r * .5, r * .86, .036)], [.0065, .0065], 5); b.data.transform(q); bars.append(b)
    valve = [tube([(.12, .17, 1.96), (.17, .24, 2.0), (.18, .27, 1.94)], [.03, .034, .028], 8), tube([(-.12, .17, 1.96), (-.16, .25, 1.97), (-.17, .27, 1.86)], [.03, .034, .036], 8), tube([(0, .0, 2.10), (0, 0, 2.15)], [.03, .022], 8)]
    rims = join(rims + valve, "Gold_HeadRims"); bars = join(bars, "Brass_HeadBars"); glass = join(glass, "DiverGlass_Head")
    hose = join([tube([(-.17, .27, 1.87), (-.24, .38, 1.68), (-.20, .42, 1.40), (-.30, .46, 1.12), (-.26, .40, .92)], [.030, .032, .032, .032, .034], 9)], "Rubber_HeadHose"); weed = fuse([tube([(.05 + x, -.02 + y, 2.10), (.12 + x * 2, -.10 + y, 2.02), (.16 + x * 2.4, -.17 + y, 1.86 - .06 * i), (.15 + x * 2.3, -.20 + y, 1.70 - .05 * i)], [.016, .020, .016, .004], 6) for i, (x, y) in enumerate(((0, 0), (.03, .05), (-.16, .04)))], "Moss_HeadWeed", .010, 1, 340)
    for o in (head, rims, bars, glass, hose, weed): pivot(o, P)
    out = [body, plate, bolts, lead, rope, knife, head, rims, bars, glass, hose, weed]
    sh, hip = (.31, .01, 1.46), (.15, .02, .88); A = ((.51, .09, 1.07), (.54, -.14, .68), (.54, -.30, .38)); L = ((.21, -.07, .50), (.21, .04, .19), (.21, -.20, .06)); arms, legs = [], []
    for s, side in ((1, "L"), (-1, "R")):
        a = fuse([tube(SS(s, sh, (.43, .08, 1.27), A[0]), [.135, .125, .108]), tube(SS(s, A[0], (.54, .0, .88), A[1]), [.108, .115, .085])] + [tube([V(S(s, sh)).lerp(V(S(s, A[0])), t) + V((s * .10, -.10, .02)), V(S(s, sh)).lerp(V(S(s, A[0])), t) + V((s * .02, -.13, -.02)), V(S(s, sh)).lerp(V(S(s, A[0])), t) + V((-s * .08, -.09, -.03))], [.014, .022, .014], 6) for t in (.35, .6, .85)], "DiverSuit_Arm" + side, .016, 2, 900, .010, 8)
        cuff = join([lathe([(.085, .035), (.108, .03), (.112, 0), (.108, -.03), (.085, -.035)], 18)], "Brass_ArmCuff" + side); cuff.data.transform(Matrix.Translation(V(S(s, (.54, -.145, .665)))) @ V((0, -.35, -1)).to_track_quat("Z", "Y").to_matrix().to_4x4())
        gl = fuse([ball(S(s, (.54, -.195, .58)), (.088, .066, .09)), fingers(s, S(s, (.54, -.21, .53)), 3, .062, .22, .034, bend=.3), tube(SS(s, (.47, -.21, .60), (.42, -.27, .56), (.41, -.31, .49)), [.032, .030, .018])], "Rubber_ArmGlove" + side, .0125, 2, 620)
        g = fuse([tube(SS(s, hip, L[0]), [.155, .125]), tube(SS(s, L[0], (.21, .0, .34), L[1]), [.125, .125, .10])], "DiverSuit_Leg" + side, .017, 2, 560, .010, 8)
        boot = fuse([ball(S(s, (.21, .0, .11)), (.105, .125, .11)), ball(S(s, (.21, -.14, .085)), (.10, .13, .085)), tube(SS(s, (.21, .035, .12), (.21, .035, .24)), [.105, .115])], "Leather_Leg" + side + "Boot", .013, 2, 460); sole = join([box(S(s, (.21, -.07, .028)), (.22, .42, .056), (0, 0, 0), .02), box(S(s, (.21, -.245, .075)), (.19, .09, .10), (0, 0, 0), .03)], "Metal_Leg" + side + "Sole")
        out += [a, cuff, gl, g, boot, sole]; arms.append(a); legs.append(g)
        for o in (a, cuff, gl): pivot(o, S(s, sh))
        for o in (g, boot, sole): pivot(o, S(s, hip))
    links = []
    for i in range(9):
        t = i / 8; c = V((-.54, -.24, .44)).lerp(V((-.60, -.34, .06)), t) + V((.03 * math.sin(i * 2), 0, 0)); o = ring((0, 0, 0), .030, .009, a=10, b=5); o.data.transform(Matrix.Translation(c) @ Matrix.Rotation(i * math.pi / 2, 4, "Z") @ Matrix.Rotation(math.pi / 2, 4, "X") @ Matrix.Diagonal((1, 1.5, 1, 1))); links.append(o)
    ch = join(links, "Metal_ArmChainR"); an = join([tube([(-.60, -.36, .06), (-.60, -.86, .05)], [.022, .024], 8), tube([(-.42, -.70, .05), (-.47, -.84, .05), (-.60, -.90, .05), (-.73, -.84, .05), (-.78, -.70, .05)], [.006, .026, .032, .026, .006], 8), tube([(-.72, -.45, .05), (-.48, -.45, .05)], [.018, .018], 8), cone((-.42, -.72, .05), (-.39, -.64, .05), .04, .002, 6), cone((-.78, -.72, .05), (-.81, -.64, .05), .04, .002, 6)], "Metal_ArmAnchorR")
    for o in (ch, an): pivot(o, S(-1, sh))
    out += [ch, an]
    def canvas(p, n): k = .84 + nz(p, 9) * .32; c = (k, k * .98, k * .92); c = mix(c, (.36, .52, .40), step(.0, .45, nz(p + V((2, 4, 1)), 3.2)) * .7); return mix(c, (.42, .40, .34), step(.7, .1, p.z) * .5)
    def verd(p, n): return mix((1, 1, 1), (.38, .78, .62), step(.02, .38, nz(p + V((0, 3, 3)), 5)) * .75)
    skins(out, "DiverSuit"); trim(out, 240, HeadRims=700, Brass_Head=700, _Head=600, GloveL=420, GloveR=420, Plate=300)
    shade(out, {**{o.name: canvas for o in out if o.name.startswith("DiverSuit_")}, **{o.name: verd for o in out if o.name.startswith("Brass_")}}, ao=.6, dist=.25); export("Diver", out)
    measure("Diver", (P, (0, 0, 1), .06), body, head, sh, arms, A, hip, legs, L, .085)


# ------------------------------------------------------------------ the Conductor
def Conductor():
    """Tickets, please. He has a headlight where his face was, and the train comes when he whistles. ~2.5 m."""
    reset()
    body = fuse([tube([(0, .03, 1.10), (0, .05, 1.35), (0, .03, 1.65), (0, .0, 1.86)], [.17, .165, .205, .15]), both(ball((.23, .02, 1.80), (.105, .115, .085))), tube([(0, .0, 1.84), (0, -.02, 1.98)], [.11, .07])], "Uniform_Body", .0145, 3, 1700)
    skirt = lathe([(.175, 1.16), (.20, 1.0), (.25, .78), (.315, .52), (.335, .50), (.30, .52), (.23, .80), (.15, 1.12)], 30)
    for v in skirt.data.vertices:
        t = math.atan2(v.co.y, v.co.x); k = step(1.1, .5, v.co.z); v.co.x *= 1 + .07 * k * math.sin(t * 9); v.co.y *= (.88 + .07 * k * math.sin(t * 9)); v.co.z += -.03 * k * math.sin(t * 5 + 1)
    skirt = join([skirt], "Uniform_Skirt")
    gold = join([tube([(s * .075, -.185, 1.80), (s * .080, -.215, 1.55), (s * .075, -.18, 1.25), (s * .09, -.20, 1.0)], [.007] * 4, 5) for s in (1, -1)] + [ball((s * .045, -.205 - .012 * (1 <= i <= 2), 1.72 - i * .13), .020, sub=2) for s in (1, -1) for i in range(5)] + [box((s * .235, .0, 1.888), (.15, .17, .018), (0, s * 14, 0), .008) for s in (1, -1)] + [cone((s * (.30 + .012 * abs(i)), -.075 + .03 * i, 1.865), (s * (.32 + .012 * abs(i)), -.08 + .031 * i, 1.80), .008, .008, 4) for s in (1, -1) for i in range(6)], "Gold_Trim")
    belt = join([lathe([(.182, 1.18), (.190, 1.165), (.190, 1.115), (.182, 1.10)], 24)], "Leather_Belt")
    watch = join([tube([(.05, -.21, 1.30), (.10, -.24, 1.22), (.155, -.20, 1.27)], [.005] * 3, 5), ball((.155, -.205, 1.24), (.035, .014, .035), sub=2)], "Gold_Watch")
    P = (0, -.01, 1.95)
    head = fuse([ball((0, -.02, 2.14), (.125, .135, .155)), tube([(0, -.01, 1.93), (0, -.02, 2.06)], [.062, .085]), both(ball((.125, .0, 2.13), (.018, .032, .042))), both(tube([(.09, -.10, 2.03), (.05, -.135, 1.985), (0, -.145, 1.97)], [.022, .022, .022]))], "Longneck_Head", .011, 3, 1100)
    lamp = lathe([(.0, -.03), (.085, -.03), (.118, .02), (.124, .11), (.112, .115), (.105, .06)], 26); lamp.data.transform(Matrix.Translation(V((0, -.11, 2.135))) @ V((0, -1, 0)).to_track_quat("Z", "Y").to_matrix().to_4x4()); lamp = join([lamp], "Metal_HeadLamp")
    lens = lathe([(0, .10), (.05, .095), (.108, .07)], 22); lens.data.transform(Matrix.Translation(V((0, -.11, 2.135))) @ V((0, -1, 0)).to_track_quat("Z", "Y").to_matrix().to_4x4()); lens = join([lens], "HeadLight_Head")
    mou = join([tube([(-.075, -.135, 2.005), (-.03, -.165, 1.982), (.03, -.165, 1.982), (.075, -.135, 2.005)], [.006, .011, .011, .006], 6)], "GnashMouth_Head"); teeth = join([box((x, -.170 + abs(x) * .3, 1.985 + abs(x) * .25), (.013, .008, .020), (0, 0, 0), .002, 1) for x in (-.045, -.027, -.009, .009, .027, .045)], "Teeth_Head")
    cap = lathe([(.0, 2.335), (.12, 2.33), (.175, 2.315), (.178, 2.295), (.142, 2.255), (.140, 2.205), (.13, 2.20)], 28); cap = join([cap], "Uniform_HeadCap")
    for v in cap.data.vertices:
        if v.co.z > 2.28: v.co.z += -.16 * v.co.y; v.co.y -= .02
    peak = join([tube([(-.125, -.09, 2.215), (-.07, -.185, 2.205), (0, -.215, 2.20), (.07, -.185, 2.205), (.125, -.09, 2.215)], [.012, .020, .024, .020, .012], 8)], "Black_HeadPeak"); badge = join([ball((0, -.165, 2.285), (.036, .012, .030), sub=2), lathe([(.143, 2.222), (.147, 2.218), (.147, 2.208), (.143, 2.204)], 28)], "Gold_HeadBadge")
    for o in (head, lamp, lens, mou, teeth, cap, peak, badge): pivot(o, P)
    out = [body, skirt, gold, belt, watch, head, lamp, lens, mou, teeth, cap, peak, badge]
    sh, hip = (.24, .01, 1.79), (.105, .03, 1.06); A = ((.36, .13, 1.32), (.37, -.10, .86), (.37, -.24, .48)); L = ((.15, -.06, .60), (.15, .07, .17), (.15, -.18, .05)); arms, legs = [], []
    for s, side in ((1, "L"), (-1, "R")):
        a = fuse([tube(SS(s, sh, (.32, .10, 1.55), A[0]), [.095, .078, .068]), tube(SS(s, A[0], (.375, .04, 1.08), A[1]), [.068, .072, .070])], "Uniform_Arm" + side, .0125, 3, 700)
        cu = join([lathe([(.055, .03), (.083, .035), (.088, -.02), (.080, -.03), (.055, -.03)], 16)], "Gold_ArmCuff" + side); cu.data.transform(Matrix.Translation(V(S(s, (.37, -.09, .885)))) @ V((0, -.42, -1)).to_track_quat("Z", "Y").to_matrix().to_4x4())
        h = fuse([ball(S(s, (.37, -.135, .78)), (.058, .046, .075)), fingers(s, S(s, (.37, -.145, .73)), 3, .040, .32, .019, bend=.1), tube(SS(s, (.33, -.15, .79), (.30, -.19, .73), (.30, -.21, .64)), [.020, .018, .008])], "White_ArmGlove" + side, .0098, 2, 620)
        g = fuse([tube(SS(s, hip, L[0]), [.105, .080]), tube(SS(s, L[0], (.155, .02, .38), L[1]), [.080, .078, .058])], "Uniform_Leg" + side, .013, 3, 420); boot = fuse([ball(S(s, (.15, .02, .085)), (.062, .085, .085)), ball(S(s, (.15, -.09, .058)), (.060, .12, .056)), tube(SS(s, (.15, .05, .1), (.15, .06, .22)), [.062, .068])], "Black_Leg" + side + "Boot", .011, 3, 380)
        out += [a, cu, h, g, boot]; arms.append(a); legs.append(g)
        for o in (a, cu, h): pivot(o, S(s, sh))
        for o in (g, boot): pivot(o, S(s, hip))
    la = [lathe([(.0, .20), (.04, .19), (.055, .155), (.03, .15)], 14), lathe([(.0, 0), (.062, .0), (.062, .03), (.045, .035)], 14)] + [tube([(math.cos(t) * .05, math.sin(t) * .05, .03), (math.cos(t) * .05, math.sin(t) * .05, .155)], [.005, .005], 5) for t in (0, 1.57, 3.14, 4.71)] + [tube([(-.04, 0, .18), (-.05, 0, .25), (0, 0, .29), (.05, 0, .25), (.04, 0, .18)], [.005] * 5, 5)]
    for o in la: o.data.transform(Matrix.Translation(V((-.37, -.25, .16))))
    la = join(la, "Brass_ArmLanternR"); fl = join([ball((-.37, -.25, .25), (.036, .036, .052), sub=2)], "HeadLight_ArmFlameR")
    for o in (la, fl): pivot(o, S(-1, sh))
    out += [la, fl]
    def wool(p, n): k = .86 + nz(p, 16) * .22; return mix((k, k, k), (.52, .44, .40), step(.9, .5, p.z) * .55 + step(.2, .5, nz(p, 4)) * .25)
    def dead(p, n): k = .72 + nz(p, 10) * .3; return (k * .88, k * .95, k)
    skins(out, "Uniform", "Longneck"); trim(out, 220, GloveL=400, GloveR=400, HeadLamp=300, LanternR=300)
    shade(out, {**{o.name: wool for o in out if o.name.startswith("Uniform_")}, "Longneck_Head": dead}, ao=.65, dist=.25); export("Conductor", out)
    measure("Conductor", (P, (0, -.05, 1), .04), body, head, sh, arms, A, hip, legs, L, .05)


# ------------------------------------------------------------------ the big Backrooms: Bacteria
def Bacteria():
    """What grows behind the wallpaper: a tall, skinny scribble of black wire with a head that's far too big for it. ~2.9 m."""
    reset(); rng = random.Random(8)
    def crook(a, b, n, off, r, r2=None):
        """A wire from a to b that somebody bent by hand."""
        a, b = V(a), V(b); d = b - a; u = d.normalized(); x = u.cross(V((0, 1, 0))) if abs(u.y) < .9 else u.cross(V((1, 0, 0))); x.normalize(); y = u.cross(x); pts = [a]
        for i in range(1, n): pts.append(a + d * (i / n) + x * rng.uniform(-off, off) + y * rng.uniform(-off, off))
        return tube(pts + [b], [r + ((r2 or r) - r) * i / n for i in range(n + 1)], 6)
    def knot(c, R, n, r): # a wire wound round and round on itself
        c = V(c); return [tube([c + V((math.cos(t + i) * R * (1 - .1 * (i % 3)), math.sin(t + i) * R * .8 * math.cos(i * 1.1) + rng.uniform(-.2, .2) * R, math.sin(t + i) * R * math.sin(i * 1.1 + .5) + rng.uniform(-.2, .2) * R)) for t in [k * .75 for k in range(9)]], [r] * 9, 6) for i in range(n)]
    B = []
    # The bar its arms hang from sticks out past them; the ends are cut off anyhow.
    for i in range(4): B.append(crook((-.50 - .05 * (i % 2), .02 + .02 * i, 2.26 + .015 * i), (.50 + .07 * (i % 3 == 0), .02 - .02 * i, 2.27 - .02 * i), 5, .028, .021))
    B += [tube([(s * .50, .0, 2.27), (s * .30, -.05, 2.36), (0, -.02, 2.40), (-s * .12, .05, 2.30)], [.013, .018, .018, .016], 6) for s in (1, -1)]
    # Its back is one long wire that loops over itself on the way down.
    B += [tube([(0, .02, 2.42), (.02, .03, 2.20), (.105, .03, 2.03), (-.01, .05, 1.88), (-.125, .04, 1.74), (.02, .06, 1.58), (.065, .05, 1.46), (-.01, .05, 1.34)], [.020] * 8, 7), tube([(-.02, .03, 2.40), (-.09, .02, 2.10), (.0, .05, 1.90), (.105, .05, 1.76), (.0, .03, 1.58), (-.075, .05, 1.47), (.0, .04, 1.34)], [.016] * 7, 7)]
    B += knot((0, .04, 1.34), .085, 5, .017) + [tube([(0, .04, 1.36), (-.20, -.02, 1.40), (-.36, -.03, 1.37)], [.016, .013, .004], 6), tube([(.02, .04, 1.32), (.17, .10, 1.42), (.10, .16, 1.55)], [.014, .011, .003], 6), tube([(-.15, .03, 1.28), (0, .04, 1.30), (.15, .03, 1.28)], [.022] * 3, 6)]
    body = join(B, "Wire_Body")
    P = (0, .0, 2.40)
    # Its head: somebody bent one long wire into a box that came out wrong. Long, one short side longer than the other, and you can see right through it.
    def lap(grow, y, k, seed, r=.021):
        q = random.Random(seed); C = [(-.33, .43), (.31, .33), (.27, .06), (-.30, -.02)]; pts = []
        for e in range(5):
            a, c = C[(k + e) % 4], C[(k + e + 1) % 4]
            for t in (.07, .36, .66, .93): pts.append((( a[0] + (c[0] - a[0]) * t) * grow + q.uniform(-.016, .016), y + q.uniform(-.03, .03) + .03 * math.sin(e * 2 + seed), 2.53 + (.2 + (a[1] + (c[1] - a[1]) * t - .2) * grow) + q.uniform(-.016, .016)))
        return tube(pts, [r] * len(pts), 7)
    skull = join([lap(1.0, -.13, 0, 3, .024), lap(.96, .09, 2, 5, .022), lap(1.05, -.02, 1, 8, .019)] + [tube(q, [.018] * len(q), 7) for q in (
        [(-.32, -.13, 2.95), (-.33, .0, 2.97), (-.31, .09, 2.93)], [(.30, -.12, 2.85), (.32, -.02, 2.86), (.29, .09, 2.84)], [(-.29, -.12, 2.53), (-.31, -.02, 2.51), (-.28, .09, 2.54)], [(.26, -.13, 2.60), (.28, -.02, 2.58), (.25, .09, 2.61)],
        [(-.27, -.12, 2.56), (-.14, -.17, 2.70), (-.10, -.10, 2.84), (.02, -.14, 2.90)], [(.24, .08, 2.62), (.10, .12, 2.74), (.12, .05, 2.86)], [(-.05, .10, 2.90), (-.10, .02, 2.72), (.04, -.06, 2.60), (.10, -.13, 2.57)],
        [(-.31, -.10, 2.80), (-.12, -.15, 2.78), (.08, -.13, 2.68), (.28, -.11, 2.70)], [(-.29, .08, 2.66), (-.08, .10, 2.64), (.10, .11, 2.77), (.29, .08, 2.76)], [(-.24, -.05, 2.93), (-.20, -.13, 2.76), (-.03, -.15, 2.62), (.02, -.08, 2.56)], [(.12, -.12, 2.86), (.17, -.15, 2.74), (.22, -.10, 2.60)])], "Wire_Head")
    wraps = [tube([(.10, .0, 2.89), (.02, .05, 3.06), (-.13, .03, 3.08), (-.20, -.02, 2.94)], [.016] * 4, 7), tube([(-.31, .03, 2.90), (-.42, .05, 3.03), (-.40, .03, 3.12)], [.016, .013, .003], 7), tube([(.27, -.05, 2.62), (.42, -.10, 2.58), (.50, -.04, 2.65)], [.018, .015, .004], 7),
             tube([(-.26, -.05, 2.58), (-.50, -.03, 2.60), (-.58, -.06, 2.55), (-.50, -.09, 2.50), (-.22, -.06, 2.52)], [.017] * 5, 7), tube([(0, .0, 2.38), (.03, -.02, 2.46), (-.06, -.03, 2.53)], [.022, .021, .018], 7), tube([(.02, .02, 2.38), (-.03, .04, 2.46), (.12, .06, 2.58)], [.020, .019, .017], 7)] + knot((0, -.01, 2.44), .10, 3, .015)
    wraps = join(wraps, "Wire_HeadWraps")
    for o in (skull, wraps): pivot(o, P)
    out = [body, skull, wraps]
    sh, hip = (.47, .02, 2.27), (.13, .04, 1.29); A = ((.55, .14, 1.56), (.58, -.08, .88), (.60, -.26, .20)); L = ((.24, -.12, .78), (.22, .13, .30), (.22, -.14, .03)); arms, legs = [], []
    for s, side in ((1, "L"), (-1, "R")):
        w = [crook(S(s, sh), S(s, A[0]), 5, .012, .024, .018), crook(S(s, sh), S(s, A[0]), 3, .03, .012), crook(S(s, A[0]), S(s, A[1]), 5, .012, .019, .015), crook(S(s, A[0]), S(s, A[1]), 3, .028, .010)] + knot(S(s, A[1]), .034, 2, .010)
        if s < 0: w.append(tube([(-.55, .10, 1.46), (-.42, .02, 1.44), (-.30, .0, 1.45)], [.012, .010, .003], 6)) # a wire that got loose
        for i, x in enumerate((-.10, -.02, .06)): # three claws, as long as its shins
            h = V(S(s, A[1])); w.append(tube([h, h + V((x * s, -.05, -.18)), h + V((x * 1.9 * s, -.17, -.44)), h + V((x * 1.2 * s, -.23, -.72 - .03 * i))], [.017, .024, .019, .002], 6))
        a = join(w, "Wire_Arm" + side)
        g = join([crook(S(s, hip), S(s, L[0]), 4, .035, .022, .020), crook(S(s, hip), S(s, L[0]), 3, .055, .013), crook(S(s, L[0]), S(s, L[1]), 4, .035, .020, .016), crook(S(s, L[0]), S(s, L[1]), 3, .05, .012), tube(SS(s, L[1], (.22, .11, .06), (.22, -.02, .025), (.23, -.22, .01)), [.017, .018, .016, .004], 6), tube(SS(s, (.22, .02, .03), (.15, -.10, .022), (.13, -.17, .008)), [.014, .011, .003], 6)] + knot(S(s, L[0]), .040, 3, .011) + knot(S(s, L[1]), .028, 2, .010), "Wire_Leg" + side)
        out += [a, g]; arms.append(a); legs.append(g); pivot(a, S(s, sh)); pivot(g, S(s, hip))
    trim(out, 260, Wire_Body=3000, ArmL=1500, ArmR=1500, LegL=1100, LegR=1100, HeadWraps=1600, Wire_Head=3400)
    def rot(p, n): k = .7 + nz(p, 9) * .5; return (k, k, k)
    shade(out, {o.name: rot for o in out if o.name.startswith("Wire_")}, ao=.35, dist=.10); export("Bacteria", out)
    measure("Bacteria", (P, (0, 0, 1), .05), body, wraps, sh, arms, A, hip, legs, L, .035, ("Wire_Head",))


# ------------------------------------------------------------------ the party that never stops
def Partygoer():
    """It's so happy you came. Broad as a door, short in the body, long in the legs, and all of it in folds. It hasn't got hands: it's got mouths. ~2.15 m."""
    reset()
    def fold(z, rx, ry, cy, r, dip=0.0, a0=0.0, a1=6.2832, n=22): return tube([(math.sin(a0 + (a1 - a0) * i / n) * rx, cy - math.cos(a0 + (a1 - a0) * i / n) * ry, z - dip * max(0, math.cos(a0 + (a1 - a0) * i / n))) for i in range(n + 1)], [r] * (n + 1), 7)
    body = fuse([ball((0, .02, 1.45), (.31, .20, .17)), both(ball((.15, -.085, 1.475), (.165, .115, .105))), both(ball((.315, .02, 1.515), (.135, .135, .115))), both(tube([(.05, .04, 1.66), (.17, .04, 1.62), (.31, .03, 1.57)], [.09, .085, .085])), ball((0, .03, 1.27), (.225, .165, .15)), ball((0, .03, 1.15), (.225, .17, .105)), both(tube([(.24, .03, 1.42), (.22, .04, 1.28), (.21, .04, 1.16)], [.075, .055, .06])), tube([(0, .0, 1.55), (0, -.01, 1.70)], [.155, .135])]
                + [fold(1.365 - i * .050, .243 - .003 * i, .196 - .002 * i, .03, .0175, .020 + .006 * i, -1.5, 1.5, 14) for i in range(5)] + [fold(1.605 + i * .042, .200 - i * .014, .180 - i * .012, .0, .021, .03) for i in range(3)] + [both(tube([(.03, -.205, 1.50), (.03, -.200, 1.41), (.13, -.200, 1.375), (.26, -.13, 1.40)], [.012, .016, .018, .012]))], "Partygoer_Body", .0105, 1, 3600, .003, 24)
    F, UP, ARM = 1.29, .162, .116 # his back is longer than it was: everything over the hips goes up
    for v in body.data.vertices: v.co.z = max(v.co.z, min(v.co.z, 1.12) + (v.co.z - 1.12) * F)
    P = (0, -.01, 1.68 + UP)
    head = fuse([ball((0, -.03, 2.02), (.150, .140, .150)), tube([(0, -.02, 1.66), (0, -.03, 1.80), (0, -.03, 2.02)], [.142, .145, .148]), both(tube([(.045, -.155, 2.06), (.022, -.170, 1.97), (.030, -.165, 1.90)], [.016, .018, .012])), both(tube([(.075, -.140, 2.075), (.103, -.120, 1.98), (.095, -.125, 1.91)], [.014, .020, .012]))]
                + [fold(1.690 + i * .046, .170 - i * .004, .162 - i * .004, -.02, .0185, .014 * math.sin(i * 2)) for i in range(4)], "Partygoer_Head", .0095, 1, 2300, .003, 24)
    # Two long slits, and one line that runs from under one of them down and up to the other.
    eyes = join(both(ball((.063, -.158, 1.985), (.0165, .022, .072), (0, 4, 0), sub=3)), "Black_HeadEyes")
    grin = join([tube([(-.118, -.116, 1.975), (-.112, -.128, 1.915), (-.075, -.156, 1.868), (0, -.172, 1.850), (.075, -.156, 1.868), (.112, -.128, 1.915), (.118, -.116, 1.975)], [.004, .010, .0135, .015, .0135, .010, .004], 8)], "Black_HeadGrin")
    for o in (head, eyes, grin): o.data.transform(Matrix.Translation((0, 0, UP))); pivot(o, P)
    out = [body, head, eyes, grin]
    sh, hip = (.345, .02, 1.52), (.135, .03, 1.12); A = ((.50, .09, 1.18), (.60, -.03, .86), (.63, -.13, .50)); L = ((.185, -.05, .63), (.20, .035, .20), (.21, -.12, .05)); arms, legs = [], []
    for s, side in ((1, "L"), (-1, "R")):
        k = [S(s, p) for p in ((.40, .06, 1.40), (.45, .075, 1.29))]
        a = fuse([tube([S(s, sh), *k, S(s, A[0])], [.125, .108, .105, .080]), tube(SS(s, A[0], (.55, .04, 1.03), A[1]), [.080, .092, .062]), tube(SS(s, A[1], (.625, -.07, .76), (.635, -.11, .65), (.615, -.13, .52)), [.060, .076, .070, .030]), tube(SS(s, (.60, -.12, .72), (.585, -.15, .62), (.60, -.14, .53)), [.045, .046, .02])]
                 + [tube([V(S(s, A[1])) + V((s * math.cos(t) * .066, math.sin(t) * .066, .015 - .03 * i + .01 * math.sin(t))) for t in [q * .7 for q in range(10)]], [.012] * 10, 6) for i in range(3)], "Partygoer_Arm" + side, .0100, 1, 1500, .003, 24)
        # Where a palm would be: a long mouth with small teeth all the way round.
        c, u = V(S(s, (.572, -.135, .635))), V((s * -.86, -.50, 0)).normalized(); w = u.cross(V((0, 0, 1))); maw = ball((0, 0, 0), (.024, .088, .012), sub=3); maw.data.transform(Matrix.Translation(c + u * .005) @ Matrix((w, V((0, 0, 1)), u)).transposed().to_4x4()); maw = join([maw], "GnashMouth_ArmPalm" + side)
        tt = join([cone(c + u * .010 + w * math.cos(t) * .025 + V((0, 0, math.sin(t) * .088)), c + u * .020 + w * math.cos(t) * .008 + V((0, 0, math.sin(t) * .070)), .0085, .001, 4) for t in [q * math.pi / 8 for q in range(16)]], "Teeth_ArmPalm" + side)
        g = fuse([tube(SS(s, hip, (.17, -.02, .90), L[0]), [.138, .128, .098]), tube(SS(s, L[0], (.195, .02, .42), L[1]), [.098, .105, .092]), cone(S(s, (.195, .03, .40)), S(s, (.21, -.025, .012)), .088, .168, 26), cone(S(s, (.205, -.03, .16)), S(s, (.21, -.085, .010)), .10, .150, 26)]
                 + [tube([V(S(s, L[0])) + V((s * math.cos(t) * .102, math.sin(t) * .108, .07 - .050 * i + .014 * math.sin(t + i))) for t in [q * .7 for q in range(10)]], [.0165] * 10, 6) for i in range(4)] + [tube([V(S(s, (.20, .01, .30 - i * .075))) + V((s * math.cos(t) * (.108 + .019 * i), math.sin(t) * (.108 + .019 * i), .010 * math.sin(t * 2 + i))) for t in [q * .7 for q in range(10)]], [.011] * 10, 6) for i in range(3)], "Partygoer_Leg" + side, .0110, 1, 1500, .003, 24)
        out += [a, maw, tt, g]; arms.append(a); legs.append(g)
        for o in (a, maw, tt): o.data.transform(Matrix.Translation((0, 0, ARM))); pivot(o, V(S(s, sh)) + V((0, 0, ARM)))
        pivot(g, S(s, hip))
    st = join([tube([(-.62, -.13, .60), (-.74, -.16, .95), (-.70, -.12, 1.35), (-.80, -.14, 1.78)], [.004] * 4, 4)], "White_ArmStringR"); bl = join([ball((-.80, -.14, 1.985), (.155, .155, .195), sub=3), cone((-.80, -.14, 1.768), (-.80, -.14, 1.81), .026, .010, 8)], "Red_ArmBalloonR")
    sh = (sh[0], sh[1], sh[2] + ARM); A = tuple((x, y, z + ARM) for x, y, z in A)
    for o in (st, bl): o.data.transform(Matrix.Translation((0, 0, ARM))); pivot(o, S(-1, sh))
    out += [st, bl]
    skins(out, "Partygoer"); trim(out, 260, Balloon=320)
    def skin(p, n):
        k = .80 + nz(p, 10) * .34; c = mix((k, k, k), (.50, .36, .20), step(.10, .5, nz(p + V((1, 7, 1)), 3.4)) * .55)
        return mix(c, (.42, .28, .16), step(.5, .06, p.z) * .6 + step(.86, .55, p.z) * (.5 if abs(p.x) > .45 else 0))
    shade(out, {o.name: skin for o in out if o.name.startswith("Partygoer_")}, ao=.9, dist=.07); export("Partygoer", out)
    measure("Partygoer", (P, (0, -.03, 1), .05), body, head, sh, arms, A, hip, legs, L, .055)


# ------------------------------------------------------------------ the one that keeps running
def Lurch():
    """It doesn't get tired. Long, wet and dark, all shoulder and jaw; it runs like something that learned it from pictures. ~2.4 m."""
    reset()
    body = fuse([tube([(0, .16, 1.00), (0, .26, 1.26), (0, .22, 1.56), (0, .02, 1.80), (0, -.14, 1.88)], [.155, .13, .20, .20, .13]), both(tube([(.05, .10, 1.72), (.22, .04, 1.80), (.36, -.02, 1.74)], [.12, .125, .10])), both(ball((.10, .15, .99), (.12, .12, .12))), ball((0, .06, 1.50), (.17, .15, .20)), both(tube([(.05, .33, 1.62), (.15, .29, 1.50), (.10, .28, 1.30)], [.05, .06, .03]))]
                + [ball((0, .335 + .07 * math.sin(i * .55) - (.0 if i < 5 else (i - 4) * .06), 1.10 + i * .095), (.036, .05, .042)) for i in range(8)] + [both(tube([(.03, .02, 1.60 - i * .085), (.17, .02, 1.57 - i * .085), (.10, -.10, 1.52 - i * .085)], [.014, .020, .010])) for i in range(5)], "Lurch_Body", .0135, 2, 2800, .006, 16)
    P = (0, -.12, 1.87)
    head = fuse([ball((0, -.24, 1.98), (.135, .175, .125)), ball((0, -.12, 1.93), (.12, .12, .12)), tube([(0, -.36, 2.02), (0, -.47, 1.98), (0, -.50, 1.88)], [.040, .048, .040]), both(tube([(.125, -.17, 1.94), (.135, -.24, 1.74), (.09, -.36, 1.62), (0, -.41, 1.585)], [.036, .034, .034, .038])), both(tube([(.13, -.20, 1.96), (.11, -.34, 1.93), (.05, -.41, 1.915), (0, -.42, 1.91)], [.030, .028, .026, .026])), both(tube([(.03, -.33, 2.08), (.085, -.30, 2.085), (.13, -.22, 2.05)], [.024, .030, .024]))], "Lurch_Head", .0115, 2, 1900, .005, 18)
    maw = fuse([ball((0, -.23, 1.80), (.115, .155, .13)), ball((0, -.13, 1.82), (.10, .10, .11))], "GnashMouth_Head", .011, 1, 320)
    teeth = join([cone((.118 * math.sin(a), -.27 - .145 * math.cos(a), 1.905 if k else 1.635 + .05 * abs(math.sin(a))), (.110 * math.sin(a), -.27 - .14 * math.cos(a), 1.80 - .02 * (i % 3) if k else 1.72 + .05 * abs(math.sin(a))), .0125, .002, 5) for k in (0, 1) for i, a in enumerate([-1.3 + i * .29 + k * .14 for i in range(10 - k)])], "Teeth_Head")
    eyes = join(both(ball((.066, -.365, 2.035), (.020, .015, .012), sub=2)), "HeadLight_HeadEyes")
    hair = join([tube([(x, -.18 + y, 2.09), (x * 2.2, -.04 + y, 2.05), (x * 2.8, .02 + y * .5, 1.86 - .05 * (i % 4)), (x * 2.7, -.02 + y, 1.66 - .06 * (i % 3))], [.013, .012, .008, .002], 5) for i, (x, y) in enumerate(((.02, 0), (-.03, .03), (.055, .02), (-.06, -.02), (.045, .06), (-.05, .07), (.0, .08), (.07, -.03)))], "Black_HeadHair")
    for o in (head, maw, teeth, eyes, hair): pivot(o, P)
    out = [body, head, maw, teeth, eyes, hair]
    sh, hip = (.35, -.01, 1.74), (.13, .14, .98); A = ((.52, .16, 1.22), (.53, -.12, .68), (.53, -.30, .22)); L = ((.22, -.12, .60), (.21, .18, .26), (.21, -.14, .03)); arms, legs = [], []
    for s, side in ((1, "L"), (-1, "R")):
        a = fuse([tube(SS(s, sh, (.46, .12, 1.48), A[0]), [.115, .092, .066]), tube(SS(s, A[0], (.55, .04, .96), A[1]), [.068, .076, .046]), ball(S(s, (.53, -.155, .60)), (.070, .05, .085)), fingers(s, S(s, (.53, -.165, .55)), 4, .040, .36, .024, bend=.25)], "Lurch_Arm" + side, .0115, 2, 1100, .004, 18)
        g = fuse([tube(SS(s, hip, (.20, -.02, .80), L[0]), [.135, .115, .078]), tube(SS(s, L[0], (.22, .08, .44), L[1]), [.078, .076, .042]), tube(SS(s, L[1], (.21, .08, .09), (.21, -.03, .035)), [.042, .042, .042]), [tube([S(s, (.21 + x, -.03, .035)), S(s, (.21 + x * 1.6, -.16, .020))], [.028, .010], 6) for x in (-.04, 0, .04)]], "Lurch_Leg" + side, .0125, 2, 800, .004, 18)
        out += [a, g]; arms.append(a); legs.append(g); pivot(a, S(s, sh)); pivot(g, S(s, hip))
    skins(out, "Lurch"); trim(out, 260, HeadHair=420)
    def wet(p, n): k = .72 + nz(p, 8) * .45; return mix((k, k, k * 1.04), (1.2, .72, .66), step(.18, .5, nz(p + V((5, 2, 0)), 4)) * .5)
    shade(out, {o.name: wet for o in out if o.name.startswith("Lurch_")}, ao=.65, dist=.24); export("Lurch", out)
    measure("Lurch", (P, (0, -.7, .7), .06), body, head, sh, arms, A, hip, legs, L, .055, ())


# ------------------------------------------------------------------ the Whispering Wyrm: only its head, the game makes the body (Runtime/Avatar/WyrmBody.cs)
def Wyrm():
    """Ten metres of pale snake with somebody's face on the front. It can't see you. It can hear you. Its neck comes out at the back (+Y), at the height of 0."""
    reset(); P = (0, 0, 0)
    face = fuse([ball((0, -.16, .13), (.235, .22, .27)), ball((0, -.22, -.10), (.185, .17, .17)), both(ball((.135, -.31, -.03), (.075, .055, .085))), both(tube([(.03, -.385, .215), (.10, -.385, .235), (.185, -.31, .20)], [.030, .036, .026])), tube([(0, -.39, .20), (0, -.425, .10), (0, -.445, .02)], [.026, .030, .036]), both(ball((.032, -.420, .015), (.024, .024, .020))), ball((0, -.365, -.225), (.085, .065, .055)), tube([(0, .0, -.02), (0, .16, .0), (0, .34, .0)], [.17, .185, .205]),
                 [both(tube([(.050 + i * .020, -.402 + i * .016, -.01 + i * .016), (.110 + i * .024, -.372 + i * .022, -.055 + i * .012), (.150 + i * .016, -.315 + i * .026, -.135 + i * .012), (.120 + i * .02, -.285 + i * .02, -.215 + i * .02)], [.011, .015, .014, .006])) for i in range(3)], [tube([(-.10, -.306 + i * .030, .285 + i * .034), (0, -.336 + i * .030, .272 + i * .036), (.10, -.306 + i * .030, .285 + i * .034)], [.006, .010, .006]) for i in range(3)], both(tube([(.21, -.20, .02), (.205, -.24, -.10), (.13, -.28, -.21)], [.030, .032, .034]))]
                + [ring((s * .098, -.352, .125), .072, .013, (78, 0, s * 14), 18, 7) for s in (1, -1)], "Wyrm_Head", .0100, 2, 3400, .004, 16)
    eyes = join([ball((s * .098, -.345, .125), .064, sub=3) for s in (1, -1)], "White_HeadEyes"); iris = join([ball((s * .101, -.402, .125), (.026, .011, .026), sub=2) for s in (1, -1)], "Leather_HeadIris"); pup = join([ball((s * .102, -.410, .125), (.012, .007, .012), sub=2) for s in (1, -1)], "Black_HeadPupils")
    lips = join([tube([(-.150, -.300, -.060), (-.100, -.360, -.100), (0, -.402, -.115), (.100, -.360, -.100), (.150, -.300, -.060)], [.004, .010, .012, .010, .004], 8), tube([(-.150, -.300, -.060), (-.100, -.352, -.150), (0, -.392, -.178), (.100, -.352, -.150), (.150, -.300, -.060)], [.004, .011, .015, .011, .004], 8)], "Wyrm_HeadLips"); gap = fuse([tube([(-.142, -.298, -.066), (-.09, -.345, -.125), (0, -.378, -.146), (.09, -.345, -.125), (.142, -.298, -.066)], [.005, .021, .029, .021, .005])], "GnashMouth_Head", .007, 1, 240)
    teeth = join([box((x, -.392 + x * x * 3.4, -.127 + x * x * 1.7 if k else -.166 + x * x * 2.4), (.017, .010, .021), (0, 0, x * 240), .003, 1) for k in (0, 1) for x in [-.0875 + q * .0195 for q in range(10)]], "Teeth_Head")
    rng = random.Random(5); hair = []
    hair.append(fuse([ball((0, -.055, .19), (.262, .230, .262)), both(ball((.200, -.01, .03), (.075, .14, .21))), ball((0, .08, .08), (.24, .13, .25))], "h", .016, 1, 700, .030, 14))
    for i in range(46): # wet strands, down both sides and the back
        t = -2.35 + i * 4.7 / 45 + math.pi / 2; x, y = math.cos(t) * .265, -.02 + math.sin(t) * .19; L = .56 + rng.uniform(-.22, .24); w = rng.uniform(.9, 1.25); hair.append(tube([(x * .55, y * .5 - .06, .40), (x * .98, y - .03, .20), (x * 1.08 * w + rng.uniform(-.03, .03), y + rng.uniform(-.05, .05), .06 - L * .4), (x * 1.0 * w + rng.uniform(-.09, .09), y - .02 + rng.uniform(-.07, .07), .06 - L)], [.020, .026, .017, .002], 5))
    hair = join(hair, "Hair_Head")
    out = [face, eyes, iris, pup, lips, gap, teeth, hair]
    for o in out: pivot(o, P)
    skins(out, "Wyrm"); trim(out, 300, Hair_Head=2600)
    def skin(p, n):
        k = .84 + nz(p, 9) * .26; c = (k, k * .97, k * .95); d = math.hypot(abs(p.x) - .098, p.z - .125)
        c = mix(c, (.16, .10, .10), step(.150, .060, d) * (1 if p.y < -.2 else 0) * .96); return mix(c, (.42, .30, .28), step(.16, .5, nz(p + V((2, 8, 1)), 5)) * .55 + step(-.05, -.26, p.z) * .25)
    shade(out, {"Wyrm_Head": skin, "Wyrm_HeadLips": lambda p, n: (.62, .44, .42)}, ao=.8, dist=.12); export("WyrmHead", out)


# ------------------------------------------------------------------ the Aether's own
def Warden():
    """It shuts the door behind you. Black stone, gold plates and a storm where its chest should be. ~3.5 m."""
    from make_characters import _rock as R, _shard as X
    from make_deep import facet
    reset()
    core = fuse([ball((0, -.02, 1.98), (.26, .22, .34)), ball((0, .02, 1.48), (.20, .17, .22)), both(ball((.34, .02, 2.34), (.18, .17, .16))), tube([(0, .02, 1.3), (0, .04, 1.8), (0, .0, 2.5)], [.14, .13, .14])], "AetherGlow_Body", .026, 2, 700)
    plates = [R((s * .24, -.20, 2.28), (.22, .13, .17), 3 + s) for s in (1, -1)] + [R((s * .20, -.18, 1.58), (.15, .11, .13), 6 + s) for s in (1, -1)] + [R((s * .27, .20, 2.18), (.25, .15, .34), 9 + s) for s in (1, -1)] + [R((s * .17, .19, 1.66), (.17, .12, .26), 12 + s) for s in (1, -1)] + [R((0, .0, 1.30), (.27, .20, .13), 15)] + [R((s * .33, .0, 1.90), (.09, .19, .22), 17 + s) for s in (1, -1)]
    body = facet(plates, "WardenStone_Body", 12)
    gold = facet([R((s * .52, .02, 2.52), (.30, .26, .13), 20 + s, 3) for s in (1, -1)] + [X((s * .56, .06, 2.58), (s * .55, .35, 1), .62, .085, 22 + s) for s in (1, -1)] + [X((s * .72, .0, 2.54), (s * .9, .1, .6), .44, .07, 24 + s) for s in (1, -1)] + [R((0, -.24, 2.50), (.20, .07, .07), 26), R((0, -.17, 1.38), (.24, .07, .075), 27), X((0, .30, 2.50), (0, .5, 1), .66, .09, 28)], "Gold_Pauldrons", 12)
    P = (0, -.04, 2.56)
    head = facet([R((0, -.10, 2.78), (.19, .20, .19), 31, 3), R((0, -.22, 2.63), (.12, .10, .09), 32), R((0, -.02, 2.60), (.12, .12, .12), 33)], "WardenStone_Head", 12)
    helm = facet([R((0, -.10, 2.93), (.215, .22, .07), 34, 3)] + [X((s * .15, -.06, 2.94), (s * .9, .1, .9), .46, .065, 35 + s) for s in (1, -1)] + [X((s * .43, -.03, 3.18), (s * .05, -.35, 1), .40, .052, 37 + s) for s in (1, -1)] + [X((0, -.20, 2.94), (0, -.25, 1), .40, .055, 39), R((0, -.285, 2.76), (.035, .045, .13), 40)], "Gold_HeadHelm", 12)
    eyes = join(both(ball((.082, -.275, 2.80), (.048, .025, .017), (0, 16, 0), sub=2)), "AetherGlow_HeadEyes")
    for o in (head, helm, eyes): pivot(o, P)
    out = [core, body, gold, head, helm, eyes]
    sh, hip = (.50, .02, 2.38), (.19, .03, 1.28); A = ((.72, .14, 1.78), (.76, -.16, 1.18), (.76, -.38, .62)); L = ((.27, -.12, .74), (.27, .08, .22), (.27, -.24, .05)); arms, legs = [], []
    for s, side in ((1, "L"), (-1, "R")):
        inner = fuse([tube(SS(s, sh, (.62, .11, 2.08), A[0]), [.125, .11, .095]), tube(SS(s, A[0], (.76, .02, 1.48), A[1]), [.095, .11, .085]), ball(S(s, (.76, -.22, 1.02)), (.11, .10, .13))], "AetherGlow_Arm" + side, .024, 2, 360)
        a = facet([R(S(s, (.62, .09, 2.06)), (.14, .14, .19), 41 + s), R(S(s, (.76, .05, 1.52)), (.15, .16, .24), 43 + s), R(S(s, (.77, -.23, 1.02)), (.15, .13, .13), 45 + s)] + [R(S(s, (.76 + x, -.33, .84)), (.05, .06, .12), 47 + k + s) for k, x in enumerate((-.10, 0, .10))] + [X(S(s, (.76 + x, -.35, .78)), (x * s * .4, -.25, -1), .30, .042, 50 + k + s) for k, x in enumerate((-.10, 0, .10))], "WardenStone_Arm" + side, 12)
        gb = facet([R(S(s, (.80, .0, 1.38)), (.12, .19, .10), 54 + s), X(S(s, (.80, .12, 1.60)), (s * .3, .9, .5), .36, .06, 56 + s)], "Gold_ArmGuard" + side, 12)
        shin = fuse([tube(SS(s, hip, L[0], L[1]), [.13, .11, .09])], "AetherGlow_Leg" + side, .024, 2, 240)
        g = facet([R(S(s, (.23, -.05, 1.02)), (.16, .16, .22), 57 + s), R(S(s, (.28, -.02, .46)), (.14, .16, .22), 61 + s), R(S(s, (.27, -.09, .10)), (.16, .25, .10), 63 + s)], "WardenStone_Leg" + side, 12); gk = facet([R(S(s, (.27, -.20, .74)), (.11, .08, .12), 65 + s), X(S(s, (.27, -.24, .76)), (0, -.5, 1), .26, .05, 66 + s)], "Gold_Leg" + side + "Knee", 12)
        for o in (inner, a, gb): pivot(o, S(s, sh))
        for o in (shin, g, gk): pivot(o, S(s, hip))
        out += [inner, a, gb, shin, g, gk]; arms.append(a); legs.append(g)
    def stone(p, n): k = .78 + nz(p, 5) * .45; return mix((k, k, k * 1.05), (.9, .62, 1.5), step(.3, .6, nz(p + V((1, 2, 9)), 4)) * .6)
    shade(out, {o.name: stone for o in out if o.name.startswith("WardenStone_")}, ao=.5, dist=.3); export("Warden", out)
    measure("Warden", (P, (0, -.2, 1), .06), core, head, sh, arms, A, hip, legs, L, .04)


# ------------------------------------------------------------------ the two that come at night, out in the snow
def Krampus():
    """Half goat, half bad conscience: horns as long as an arm, a tongue as long as a scarf, a red coat that used to be somebody's, and a sack. ~2.7 m."""
    reset(); r = random.Random(12)
    body = fuse([ball((0, .06, 1.12), (.24, .21, .24)), ball((0, .05, 1.42), (.27, .22, .28)), ball((0, .04, 1.74), (.36, .25, .24)), both(ball((.30, .04, 1.86), (.17, .16, .15))), tube([(0, .02, 1.84), (0, -.10, 2.02)], [.17, .14]), both(ball((.12, .10, .98), (.15, .16, .15)))], "Krampus_Body", .0155, 2, 2300, .026, 11)
    coat = fuse([tube([(0, .05, 1.92), (0, .06, 1.66), (0, .06, 1.38), (0, .07, 1.12)], [.33, .40, .345, .40]), both(ball((.30, .05, 1.86), (.20, .19, .17)))] + [tube([(.36 * math.cos(a), .07 + .32 * math.sin(a), 1.20), (.42 * math.cos(a), .07 + .37 * math.sin(a), .94 - r.uniform(0, .10)), (.44 * math.cos(a), .07 + .39 * math.sin(a), .72 - r.uniform(-.12, .16))], [.085, .075, .012]) for a in [i / 13 * math.tau for i in range(13)] if not -2.0 < a - math.pi * 1.5 + math.pi < -9], "RoyalRed_Coat", .0165, 2, 1500, .012, 9)
    trimm = fuse([tube([(.41 * math.cos(a), .06 + .33 * math.sin(a), 1.93 + .02 * math.sin(a * 5)) for a in [i / 20 * math.tau for i in range(21)]], [.060] * 21), tube([(0, -.345, 1.86), (.01, -.365, 1.62), (0, -.345, 1.32), (.01, -.36, 1.12)], [.05, .055, .05, .045])], "White_Trim", .014, 1, 620, .020, 22)
    belt = join([tube([(.385 * math.cos(a), .06 + .335 * math.sin(a), 1.30) for a in [i / 22 * math.tau for i in range(23)]], [.036] * 23, 6)], "Leather_Belt"); buck = join([box((0, -.335, 1.30), (.14, .03, .12), bevel=.012)], "OldGold_Buckle")
    chain = join([ring((.30 * math.cos(a) * 1.18, .06 + .30 * math.sin(a) * 1.2, 1.22 - .05 * math.sin(a * 2)), .030, .008, (90 * (i % 2), 0, math.degrees(a)), 9, 4) for i, a in enumerate([k / 34 * math.tau for k in range(34)])], "Gunmetal_Chain")
    sack = fuse([ball((.02, .47, 1.62), (.27, .21, .33)), ball((-.05, .52, 1.42), (.24, .17, .20)), ball((.05, .36, 1.97), (.09, .08, .10)), ball((.14, .50, 1.98), (.07, .07, .10))], "Sack_Bag", .017, 2, 620, .016, 9)
    arm_out = fuse([tube([(-.05, .46, 1.92), (-.08, .43, 2.12), (-.05, .36, 2.22)], [.040, .032, .028]), ball((-.05, .34, 2.25), (.045, .04, .05))], "Fur_SackArm", .010, 1, 180)
    P = (0, -.08, 2.00)
    head = fuse([ball((0, -.12, 2.20), (.165, .185, .175)), tube([(0, -.20, 2.20), (0, -.34, 2.13), (0, -.42, 2.10)], [.13, .105, .080]), both(ball((.10, -.24, 2.20), (.060, .055, .050))), both(tube([(.03, -.29, 2.285), (.10, -.27, 2.31), (.165, -.19, 2.27)], [.032, .038, .026])), both(tube([(.15, -.08, 2.24), (.30, -.05, 2.22), (.385, -.06, 2.14)], [.045, .052, .010])), both(ball((.035, -.44, 2.125), (.034, .03, .028)))], "Krampus_Head", .0115, 2, 2000, .010, 15)
    maw = fuse([tube([(0, -.24, 2.05), (0, -.37, 2.02)], [.085, .068])], "GnashMouth_Head", .010, 1, 240); jaw = fuse([tube([(-.09, -.18, 2.02), (-.075, -.33, 1.965), (0, -.40, 1.955), (.075, -.33, 1.965), (.09, -.18, 2.02)], [.042, .036, .036, .036, .042])], "Krampus_HeadJaw", .010, 2, 420, .006, 16)
    beard = join([tube([(x, y, 1.965), (x * 1.1, y - .02, 1.86), (x * .7, y + .02, 1.74 - z)], [.024, .020, .002], 5) for x, y, z in ((0, -.40, .06), (.035, -.38, .02), (-.035, -.38, .03), (.065, -.33, -.02), (-.065, -.33, -.01), (.02, -.35, .05), (-.02, -.35, .0))], "Black_HeadBeard")
    teeth = join([cone((x, y, 2.055), (x, y - .006, 1.995), .0125, .002, 5) for x, y in ((-.065, -.375), (-.035, -.405), (.0, -.415), (.035, -.405), (.065, -.375))] + [cone((s * .062, -.375, 1.975), (s * .070, -.395, 2.085), .016, .002, 6) for s in (1, -1)], "Tooth_Head")
    tongue = join([tube([(0, -.32, 2.015), (.01, -.44, 1.995), (.03, -.475, 1.86), (-.03, -.46, 1.70), (.045, -.485, 1.53), (.02, -.515, 1.43)], [.026, .036, .036, .032, .024, .005], 9)], "Oxblood_HeadTongue")
    eyes = join(both(ball((.078, -.293, 2.235), (.026, .018, .022), sub=2)), "Amber_HeadEyes"); pup = join([box((s * .080, -.311, 2.235), (.026, .006, .008), bevel=.002) for s in (1, -1)], "Black_HeadPupils")
    horns = []
    for s in (1, -1):
        m = [V((s * x, y, z)) for x, y, z in ((.085, -.13, 2.33), (.15, -.08, 2.50), (.22, .06, 2.64), (.29, .24, 2.66), (.34, .38, 2.55), (.38, .43, 2.38), (.43, .38, 2.24))]; horns.append(tube(m, [.052, .048, .043, .036, .028, .018, .003], 12))
        for i in range(17): # the rings a horn grows
            q = i / 17 * 5.2; k = int(q); a = m[k].lerp(m[k + 1], q - k); d = (m[k + 1] - m[k]).normalized(); o = ring((0, 0, 0), .053 - .0066 * q, .0055, (0, 0, 0), 12, 4); o.data.transform(Matrix.Translation(a) @ d.to_track_quat("Z", "Y").to_matrix().to_4x4()); horns.append(o)
    horns = join(horns, "Leather_HeadHorns"); hood = join([tube([(x, -.10 + y, 2.36), (x * 1.6, .02 + y, 2.33), (x * 2.2, .10 + y * .5, 2.10), (x * 2.2, .10, 1.86 - .05 * (i % 3))], [.034, .036, .026, .003], 5) for i, (x, y) in enumerate(((0, .04), (.05, .02), (-.05, .02), (.09, 0), (-.09, 0), (.03, .08), (-.03, .08), (.075, .06), (-.075, .06)))], "Black_HeadMane")
    for o in (head, maw, jaw, beard, teeth, tongue, eyes, pup, horns, hood): pivot(o, P)
    out = [body, coat, trimm, belt, buck, chain, sack, arm_out, head, maw, jaw, beard, teeth, tongue, eyes, pup, horns, hood]
    sh, hip = (.40, .03, 1.84), (.17, .07, 1.02); A = ((.56, .12, 1.36), (.57, -.16, .92), (.57, -.36, .58)); L = ((.24, -.16, .64), (.23, .14, .30), (.23, -.04, .05)); arms, legs = [], []
    for s, side in ((1, "L"), (-1, "R")):
        a = fuse([tube(SS(s, sh, (.50, .10, 1.60), A[0]), [.135, .115, .088]), tube(SS(s, A[0], (.58, .0, 1.12), A[1]), [.090, .092, .062]), ball(S(s, (.57, -.19, .84)), (.080, .06, .095))], "Krampus_Arm" + side, .0125, 2, 800, .022, 12)
        f = fuse([fingers(s, S(s, (.57, -.20, .80)), 4, .046, .27, .024, bend=.35)], "BruteSkin_ArmHand" + side, .010, 2, 420, .004, 18); c = join([cone(S(s, (.57 + x * 1.5, -.27, .56)), S(s, (.57 + x * 1.7, -.33, .44)), .015, .002, 5) for x in (-.069, -.023, .023, .069)], "Claw_Arm" + side)
        cuff = fuse([tube([V(S(s, (.575, -.06, 1.05))) + V((math.cos(t) * .105, math.sin(t) * .10, math.sin(t) * .03)) for t in [i / 12 * math.tau for i in range(13)]], [.036] * 13), tube(SS(s, (.49, .10, 1.62), (.565, .12, 1.36), (.58, .0, 1.10)), [.140, .118, .112])], "RoyalRed_ArmSleeve" + side, .015, 2, 420, .010, 12)
        g = fuse([tube(SS(s, hip, (.23, -.06, .84), L[0]), [.165, .155, .100]), tube(SS(s, L[0], (.24, .04, .46), L[1]), [.100, .080, .056]), tube(SS(s, L[1], (.23, .06, .16), (.23, .0, .10)), [.058, .050, .060])], "Krampus_Leg" + side, .0135, 2, 800, .028, 11)
        h = join([o for x in (-.034, .034) for o in [cyl_(S(s, (.23 + x, -.045, 0)), S(s, (.23 + x * .8, -.01, .125)), .052, .038)]], "Black_LegHoof" + side)
        for o in (a, f, c, cuff): pivot(o, S(s, sh))
        for o in (g, h): pivot(o, S(s, hip))
        out += [a, f, c, cuff, g, h]; arms.append(a); legs.append(g)
        if s == -1: # a bundle of birch twigs
            t = join([tube([S(s, (.57, -.18, .70)), S(s, (.57 + x * .4, -.30 + y * .3, .82)), S(s, (.57 + x, -.62 + y, 1.16 + z))], [.010, .008, .002], 4) for x, y, z in [(r.uniform(-.13, .13), r.uniform(-.1, .1), r.uniform(-.1, .14)) for _ in range(20)]] + [ring(S(s, (.57, -.235, .765)), .045, .012, (40, 0, 0), 10, 4)], "Bark_ArmBirch"); pivot(t, S(s, sh)); out.append(t)
    skins(out, "Krampus"); trim(out, 300, HeadHorns=1300, Chain=900, HeadMane=420, Coat=1500, Trim=620, Bag=620, ArmBirch=420, ArmHandL=420, ArmHandR=420)
    def pelt(p, n): k = .72 + nz(V((p.x * 3, p.y * 3, p.z)), 13, 3) * .55; return mix((k, k * .96, k * .92), (1.5, 1.35, 1.15), step(.24, .55, nz(p + V((3, 1, 7)), 4)) * .35)
    def dirty(p, n): k = .62 + nz(p, 7) * .5 - .4 * step(1.05, .70, p.z); return (k, k, k)
    paints = {o.name: pelt for o in out if o.name.startswith("Krampus_")}; paints.update({o.name: dirty for o in out if o.name.startswith(("RoyalRed_", "White_", "Sack_"))})
    shade(out, paints, ao=.65, dist=.26); export("Krampus", out)
    measure("Krampus", (P, (0, -.25, 1), .06), body, head, sh, arms, A, hip, legs, L, .06, ())


def Wendigo():
    """It was a person once, and then a very long winter came. Skin over bones, a stag's skull for a face, and it's always hungry. ~2.8 m."""
    reset(); r = random.Random(31)
    body = fuse([tube([(0, .12, 1.18), (0, .20, 1.38), (0, .20, 1.62), (0, .10, 1.92), (0, -.02, 2.08)], [.125, .088, .10, .155, .10]), both(tube([(.03, .12, 1.98), (.20, .08, 2.05), (.35, .02, 2.00)], [.085, .080, .080])), both(ball((.11, .12, 1.15), (.10, .105, .12))), both(tube([(.05, .28, 1.95), (.17, .24, 1.84), (.12, .22, 1.66)], [.05, .055, .02]))]
                + [both(tube([(.02, .245 - i * .004, 1.95 - i * .075), (.165 - .010 * abs(i - 2), .15, 1.92 - i * .082), (.150 - .010 * i, -.02 + .01 * i, 1.86 - i * .085), (.035, -.09 + .02 * i, 1.83 - i * .085)], [.015, .021, .019, .012])) for i in range(6)] + [ball((0, .29 + .02 * math.sin(i * .5) - max(0, i - 8) * .035, 1.20 + i * .078), (.030, .042, .030)) for i in range(11)], "Wendigo_Body", .0125, 2, 3000, .006, 17)
    P = (0, -.03, 2.07)
    neck = fuse([tube([(0, .0, 2.04), (0, -.10, 2.18), (0, -.14, 2.30)], [.082, .066, .075])], "Wendigo_Head", .011, 2, 420, .006, 16)
    skull = fuse([ball((0, -.17, 2.37), (.118, .150, .115)), tube([(0, -.25, 2.36), (0, -.42, 2.27), (0, -.60, 2.19), (0, -.67, 2.165)], [.095, .070, .050, .042]), both(tube([(.085, -.24, 2.32), (.115, -.31, 2.30), (.072, -.42, 2.265)], [.030, .028, .020])), both(tube([(.03, -.27, 2.445), (.095, -.265, 2.435), (.125, -.19, 2.40)], [.022, .030, .022]))], "Bone_Head", .0095, 2, 1900, .003, 24)
    hollow = join(both(ball((.096, -.285, 2.365), (.040, .044, .040), sub=2)) + both(ball((.020, -.655, 2.195), (.013, .036, .018), sub=2)), "Black_HeadHoles"); eyes = join(both(ball((.110, -.300, 2.365), .013, sub=2)), "White_HeadEyes")
    jaw = fuse([both(tube([(.085, -.18, 2.28), (.080, -.30, 2.14), (.045, -.48, 2.075), (.018, -.60, 2.06)], [.024, .022, .018, .015]))], "Bone_HeadJaw", .0085, 1, 420)
    teeth = join([cone((s * (.058 - i * .0062), -.36 - i * .038, 2.232 - i * .013), (s * (.058 - i * .0062), -.365 - i * .038, 2.180 - i * .013), .0095, .002, 5) for i in range(7) for s in (1, -1)] + [cone((s * (.056 - i * .006), -.38 - i * .038, 2.105 - i * .008), (s * (.056 - i * .006), -.385 - i * .038, 2.150 - i * .008), .0085, .002, 5) for i in range(6) for s in (1, -1)], "Teeth_Head")
    ant = []
    for s in (1, -1):
        m = [(s * .07, -.13, 2.46), (s * .20, -.06, 2.60), (s * .38, .0, 2.68), (s * .52, -.04, 2.86), (s * .54, -.16, 3.06), (s * .46, -.26, 3.20)]; ant.append(tube(m, [.034, .030, .027, .022, .016, .003], 9))
        for k, e in ((1, ((s * .20, -.20, 2.70), (s * .17, -.30, 2.86))), (2, ((s * .36, .06, 2.86), (s * .30, .06, 3.05))), (3, ((s * .66, .0, 2.96), (s * .74, -.04, 3.12))), (4, ((s * .64, -.22, 3.14), (s * .68, -.28, 3.28))), (3, ((s * .48, .10, 2.96), (s * .46, .14, 3.12)))): ant.append(tube([m[k], *e], [.020, .015, .002], 7))
    ant = join(ant, "Antler_Head".replace("Antler", "Leather")); moss = join([tube([(x, y, z), (x + r.uniform(-.03, .03), y + r.uniform(-.02, .02), z - l * .5), (x + r.uniform(-.05, .05), y, z - l)], [.009, .008, .001], 4) for x, y, z, l in [(s * q, -.02, 2.60 + q * .32, r.uniform(.12, .34)) for q in (.24, .32, .40, .46) for s in (1, -1)]], "Moss_HeadStrands")
    mane = join([tube([(x, .02 + y, 2.34 - i * .012), (x * 1.8, .14 + y, 2.28 - i * .02), (x * 2.6, .24 + y * .4, 2.02 - .07 * (i % 4)), (x * 2.4, .26, 1.78 - .08 * (i % 3))], [.026, .026, .018, .002], 5) for i, (x, y) in enumerate(((0, .0), (.04, -.01), (-.04, -.01), (.07, -.05), (-.07, -.05), (.02, .02), (-.02, .02), (.055, .0), (-.055, .0), (.085, -.08), (-.085, -.08)))], "Black_HeadMane")
    for o in (neck, skull, hollow, eyes, jaw, teeth, ant, moss, mane): pivot(o, P)
    rag = fuse([tube([(.17 * math.cos(a), .11 + .165 * math.sin(a), 1.22) for a in [i / 14 * math.tau for i in range(15)]], [.045] * 15)] + [tube([(.18 * math.cos(a), .11 + .17 * math.sin(a), 1.20), (.21 * math.cos(a), .11 + .20 * math.sin(a), 1.02), (.21 * math.cos(a), .11 + .20 * math.sin(a), .86 - l)], [.046, .042, .006]) for a, l in [(i / 11 * math.tau, r.uniform(-.08, .16)) for i in range(11)]], "Leather_Rags", .014, 1, 640, .012, 14)
    out = [body, neck, skull, hollow, eyes, jaw, teeth, ant, moss, mane, rag]
    sh, hip = (.34, .03, 1.99), (.12, .12, 1.16); A = ((.50, .20, 1.46), (.52, -.12, .90), (.52, -.40, .42)); L = ((.20, -.16, .72), (.19, .20, .34), (.19, -.14, .03)); arms, legs = [], []
    for s, side in ((1, "L"), (-1, "R")):
        a = fuse([tube(SS(s, sh, (.44, .16, 1.72), A[0]), [.075, .055, .050]), ball(S(s, A[0]), (.052, .056, .056)), tube(SS(s, A[0], (.53, .06, 1.18), A[1]), [.050, .052, .034]), ball(S(s, (.52, -.155, .83)), (.060, .042, .080)), fingers(s, S(s, (.52, -.165, .79)), 4, .038, .40, .020, bend=.32)], "Wendigo_Arm" + side, .0100, 2, 1200, .004, 18)
        c = join([cone(S(s, (.52 + x * 1.5, -.29, .42)), S(s, (.52 + x * 1.8, -.36, .24)), .0125, .001, 6) for x in (-.057, -.019, .019, .057)], "Claw_Arm" + side)
        g = fuse([tube(SS(s, hip, (.18, -.04, .94), L[0]), [.092, .072, .052]), ball(S(s, L[0]), (.056, .06, .06)), tube(SS(s, L[0], (.20, .06, .52), L[1]), [.050, .046, .032]), tube(SS(s, L[1], (.19, .10, .10), (.19, -.02, .035)), [.034, .032, .036]), [tube([S(s, (.19 + x, -.02, .035)), S(s, (.19 + x * 1.8, -.18, .018))], [.026, .006], 6) for x in (-.04, 0, .04)]], "Wendigo_Leg" + side, .0110, 2, 820, .004, 18)
        for o in (a, c): pivot(o, S(s, sh))
        pivot(g, S(s, hip)); out += [a, c, g]; arms.append(a); legs.append(g)
    skins(out, "Wendigo", "Bone"); trim(out, 300, HeadMane=520, Leather_Head=1100, Rags=640, HeadStrands=300)
    def frost(p, n): k = .80 + nz(p, 9) * .38; c = mix((k, k, k * 1.02), (.50, .34, .36), step(.16, .5, nz(p + V((5, 2, 0)), 4)) * .55); return mix(c, (.20, .17, .18), step(1.0, .35, p.z) * step(.42, .5, abs(p.x)) * .7)
    def old(p, n): k = .86 + nz(p, 16) * .24; return mix((k, k * .95, k * .84), (.42, .30, .20), step(.12, .5, nz(p + V((1, 5, 0)), 7)) * .6)
    paints = {o.name: frost for o in out if o.name.startswith("Wendigo_")}; paints.update({"Bone_Head": old, "Bone_HeadJaw": old}); shade(out, paints, ao=.7, dist=.22); export("Wendigo", out)
    measure("Wendigo", (P, (0, -.45, 1), .06), body, neck, sh, arms, A, hip, legs, L, .045, ("Bone_Head",))


def cyl_(a, c, r1, r2): return cone(a, c, r1, r2, 12)


def GhostTrain():
    """What comes when the Conductor whistles."""
    reset()
    b = [box((0, .2, .62), (1.5, 5.6, .22), (0, 0, 0), .04), tube([(0, -2.3, 1.45), (0, .5, 1.45)], [.62, .62], 18), tube([(0, -2.36, 1.45), (0, -2.52, 1.45)], [.66, .5], 18), box((0, 1.6, 1.65), (1.5, 2.0, 1.9), (0, 0, 0), .08), box((0, 1.6, 2.66), (1.75, 2.3, .12), (0, 0, 0), .05), cone((0, -1.8, 2.0), (0, -1.8, 2.75), .13, .22, 14), ball((0, -.8, 2.06), (.24, .24, .22), sub=2), cone((0, -2.5, .55), (0, -3.15, .18), .75, .15, 4)]
    for s in (1, -1):
        for y, r in ((-1.9, .34), (-1.1, .48), (.0, .48), (1.1, .48), (2.2, .34)):
            b.append(cone((s * .66, y, r), (s * .80, y, r), r, r, 16))
        b.append(box((s * .84, -.0, .5), (.05, 2.3, .09), (0, 0, 0), .01))
    body = join(b, "Ghost_Engine"); lamp = join([ball((0, -2.55, 2.02), (.20, .12, .20), sub=2)] + [ball((s * .48, -2.6, .62), (.09, .06, .09), sub=2) for s in (1, -1)], "HeadLight_Lamp"); win = join([box((s * .765, 1.6, 2.0), (.03, 1.1, .6), (0, 0, 0), .01) for s in (1, -1)] + [box((s * .42, .585, 2.15), (.42, .03, .42), (0, 0, 0), .01) for s in (1, -1)], "NeonGreen_Windows")
    export("GhostTrain", [body, lamp, win])


ALL = [GhostTrain, Stitches, Longneck, Clown, Diver, Conductor, Bacteria, Partygoer, Lurch, Wyrm, Warden, Krampus, Wendigo]
if __name__ == "__main__":
    want = sys.argv[1:]
    for f in ALL:
        if not want or f.__name__ in want: f()

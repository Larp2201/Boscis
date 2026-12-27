"""Couches that look like couches: puffy cushions with piping and creases, deep buttons, arms that roll. Run: python make_sofas.py [names]"""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
from make_home import legs, turn, at, pipe
from make_lab import flatbox
import make_home


def raw(name, verts, faces, smooth=True):
    me = bpy.data.meshes.new(name); me.from_pydata([tuple(v) for v in verts], [], faces); me.update()
    o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o)
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth = smooth
    return o


def cushion(loc, size, rot=(0, 0, 0), puff=.05, seed=0, n=9, m=8, droop=0.0, crease=.010, pipes=True):
    """A filled cushion: thick in the middle, pinched at the corners, creases that run out of them. size = wide, deep, high (high is where the seam is)."""
    w, d, h = [s / 2 for s in size]; out = []; faces = []
    def side(u, v):
        # round corners, sides a little hollow
        k = .055 * (abs(u) ** 6) * (abs(v) ** 6)
        x = w * u * (1 - .035 * (1 - u * u) * 0 - k) * (1 - .025 * v ** 4); y = d * v * (1 - k) * (1 - .025 * u ** 4)
        return x, y
    def top(u, v, s):
        x, y = side(u, v)
        dome = (max(0, 1 - u ** 4) * max(0, 1 - v ** 4)) ** .55
        corner = max(0, abs(u) * abs(v) - .35)
        a = noise.noise(V((x * 9 + seed * 3.1, y * 9, s * 5 + seed))); b = noise.noise(V((x * 24, y * 24, seed * 7 + s)))
        z = s * (h * .80 + (h * .20 + puff) * dome) + s * crease * (a * 1.3 + b * .5) * (.35 + dome) - s * crease * 2.2 * corner * abs(math.sin((abs(u) - abs(v)) * 26 + seed)) - droop * (1 - u * u) * (1 - v * v) * (s > 0)
        return (x, y, z)
    us = [-1 + 2 * i / n for i in range(n + 1)]; vs = [-1 + 2 * j / m for j in range(m + 1)]
    us = [math.copysign(abs(u) ** .75, u) for u in us]; vs = [math.copysign(abs(v) ** .75, v) for v in vs]
    for s in (1, -1):
        base = len(out)
        for v in vs:
            for u in us: out.append(top(u, v, s))
        for j in range(m):
            for i in range(n):
                q = [base + j * (n + 1) + i, base + j * (n + 1) + i + 1, base + (j + 1) * (n + 1) + i + 1, base + (j + 1) * (n + 1) + i]
                faces.append(q if s > 0 else q[::-1])
    # the band round the side, a bit fat in the middle
    rim = [(i, 0) for i in range(n)] + [(n, j) for j in range(m)] + [(i, m) for i in range(n, 0, -1)] + [(0, j) for j in range(m, 0, -1)]
    rows = []
    for t in (1, .5, 0, -.5, -1):
        row = []
        for i, j in rim:
            a = top(us[i], vs[j], 1); b = top(us[i], vs[j], -1); z = (a[2] + b[2]) / 2 + t * (a[2] - b[2]) / 2; g = 1 + (.012 / max(w, d) * 2.2) * (1 - t * t)
            row.append(len(out)); out.append((a[0] * g, a[1] * g, z))
        rows.append(row)
    k = len(rim)
    for r in range(4):
        for i in range(k): faces.append([rows[r][i], rows[r + 1][i], rows[r + 1][(i + 1) % k], rows[r][(i + 1) % k]])
    parts = [raw("c", out, faces)]
    if pipes:
        for r in (0, 4):
            pts = [V(out[q]) for q in rows[r]]; pts = [p * 1.006 for p in pts][::1]
            parts.append(loop(pts, .0085))
    o = join(parts, "cushion")
    o.data.transform(Matrix.Translation(V(loc)) @ (Matrix.Rotation(math.radians(rot[2]), 4, "Z") @ Matrix.Rotation(math.radians(rot[1]), 4, "Y") @ Matrix.Rotation(math.radians(rot[0]), 4, "X")))
    return o


def loop(pts, r, seg=4):
    v, f, n = [], [], len(pts)
    for i, p in enumerate(pts):
        d = (pts[(i + 1) % n] - pts[i - 1]).normalized(); a = d.cross(V((0, 0, 1))).normalized(); b = V((0, 0, 1))
        for k in range(seg): w = math.tau * k / seg; v.append(p + (a * math.cos(w) + b * math.sin(w)) * r)
    for i in range(n):
        for k in range(seg): f.append([i * seg + k, i * seg + (k + 1) % seg, ((i + 1) % n) * seg + (k + 1) % seg, ((i + 1) % n) * seg + k])
    return raw("p", v, f)


def path(half, front, back, r, step=.075):
    """The way round a couch, seen from above: up the left arm, along the back, down the right arm. Points and which way is out."""
    line = []; run = lambda a, b: [(V(a).lerp(V(b), i / max(1, round((V(b) - V(a)).length / step)))) for i in range(max(1, round((V(b) - V(a)).length / step)))]
    P = [(p, V((-1, 0, 0))) for p in run((-half, front, 0), (-half, back - r, 0))]
    P += [(V((-half + r - r * math.cos(w), back - r + r * math.sin(w), 0)), V((-math.cos(w), math.sin(w), 0))) for w in [math.pi / 2 * i / 7 for i in range(8)]]
    P += [(p, V((0, 1, 0))) for p in run((-half + r, back, 0), (half - r, back, 0))[1:]]
    P += [(V((half - r + r * math.sin(w), back - r + r * math.cos(w), 0)), V((math.sin(w), math.cos(w), 0))) for w in [math.pi / 2 * i / 7 for i in range(8)]]
    P += [(p, V((1, 0, 0))) for p in run((half, back - r, 0), (half, front, 0))[1:]] + [(V((half, front, 0)), V((1, 0, 0)))]
    return P


def shell(P, low, high, roll, thick, tufts=None, foot=.17, deep=.03, seed=1):
    """The back and arms in one: comes up from the seat, rolls over at the top, goes down outside. high(k) for k = 0..1 along the way. Deep buttons in diamonds."""
    n = len(P); length = [0]
    for i in range(1, n): length.append(length[-1] + (P[i][0] - P[i - 1][0]).length)
    L = length[-1]; verts, faces, buttons = [], [], []
    spots = []
    if tufts:
        gap, rows = tufts; count = round(L / gap)
        for r in range(rows):
            for c in range(count + 1):
                s = (c + (.5 if r % 2 else 0)) * L / count
                if .10 < s < L - .10: spots.append((s, r))
    prof = 20
    for i, (p, o) in enumerate(P):
        k = length[i] / L; top = high(k); inner = top - roll * .6 - low
        verts.append(p + o * -.02 + V((0, 0, foot)))
        for j in range(prof - 1):
            if j <= 9:
                t = j / 9; z = low + inner * t; out = -.015 - .05 * math.sin(t * math.pi) * .4 + .07 * t * t
                dent = 0
                for s, r in spots:
                    zr = low + inner * (.22 + .66 * (r + .5) / tufts[1]); q = math.hypot((length[i] - s), (z - zr)); dent = max(dent, math.exp(-(q / .045) ** 2))
                    # the folds between the buttons
                    a, b = abs(length[i] - s), abs(z - zr); g = L / round(L / tufts[0]) / 2; hz = inner * .66 / tufts[1]
                    if a < g * 1.02 and b < hz * 1.05: dent = max(dent, .42 * math.exp(-((a / g - b / hz) / .22) ** 2))
                out += deep * dent - (.012 if spots else 0)
            elif j <= 14:
                w = math.pi * (1 - (j - 9) / 5) ; out = .07 + roll * .75 + math.cos(w) * roll; z = top - roll * .6 + math.sin(w) * roll * (.95) + 0
                if j == 14: z -= roll * .2
            else:
                t = (j - 14) / 4; out = thick - (.0 if j > 15 else -.0); z = (top - roll * .9) * (1 - t) + foot * t; out = (.07 + roll * 1.3) * (1 - min(1, t * 2.2)) + thick * min(1, t * 2.2)
            wob = .004 * noise.noise(V((length[i] * 11, z * 11, seed)))
            verts.append(p + o * (out + wob) + V((0, 0, z)))
    for i in range(n - 1):
        for j in range(prof - 1): faces.append([i * prof + j, (i + 1) * prof + j, (i + 1) * prof + j + 1, i * prof + j + 1])
    # the fronts of the arms
    for i, flip in ((0, 1), (n - 1, 0)):
        f = [i * prof + j for j in range(prof)]; faces.append(f if flip else f[::-1])
    for s, r in spots:
        i = min(range(n), key=lambda q: abs(length[q] - s)); k = length[i] / L; top = high(k); inner = top - roll * .6 - low; t = .22 + .66 * (r + .5) / tufts[1]
        p, o = P[i]; j = min(n - 1, i + 1) if i < n - 1 else i; along = (P[j][0] - P[j - 1][0]).normalized() if j else V((1, 0, 0))
        q = p + along * (s - length[i]) + o * (-.015 - .02 * math.sin(t * math.pi) + .07 * t * t + deep - .022) + V((0, 0, low + inner * t))
        buttons.append(ball(q, .014, sub=1))
    return raw("shell", verts, faces), buttons


def nails(p0, r, n, y):
    return [ball((p0[0] + math.cos(math.tau * i / n) * r, y, p0[2] + math.sin(math.tau * i / n) * r), .009, sub=1) for i in range(n)]


def turned(x, y, h): return tube([(x, y, 0), (x, y, h * .25), (x, y, h * .5), (x, y, h)], [.022, .038, .024, .040], 8)
WORN = lambda p, n: mix(mix((1, 1, 1), (.72, .70, .68), step(-.1, .5, noise.fractal(p * 3.1, 1, 2, 4))), (1.12, 1.1, 1.06), step(.75, 1, n.z) * .5)
WEAVE = lambda p, n: mix((1, 1, 1), (.80, .80, .84), step(-.2, .4, noise.noise(p * 40)))


def finish(name, parts, paint, tris, ao=.75, dist=.22):
    objs = []
    for key, items in parts.items():
        o = join(items, key); objs.append(o)
    total = sum(len(p.vertices) - 2 for o in objs for p in o.data.polygons)
    for o in objs:
        t = sum(len(p.vertices) - 2 for p in o.data.polygons)
        if total > tris and t > 300: thin(o, int(t * tris / total))
        for p in o.data.polygons: p.use_smooth = True
    make_home_done(name, objs, paint, ao, dist)


def make_home_done(name, objs, paint, ao, dist):
    shade(objs, paint, ao=ao, dist=dist)
    export(name, objs)
    print(name, sum(len(p.vertices) - 2 for o in objs for p in o.data.polygons), "tris")


def Couch():
    """2.4 m of buttoned leather that has seen a lot."""
    reset()
    P = path(1.0, -.46, .30, .16)
    body, btn = shell(P, .34, lambda k: .80, .095, .13, (.235, 3), .13)
    seats = [cushion((x, -.12, .42), (.655, .74, .17), puff=.032, seed=i, droop=.02) for i, x in enumerate((-.67, 0, .67))]
    base = [box((0, -.42, .235), (2.02, .12, .17), bevel=.045, seg=3), flatbox((0, -.05, .22), (2.0, .72, .12), .01)]
    stud = [n for s in (1, -1) for n in nails((s * 1.135, 0, .775), .07, 11, -.462)]
    extra = cushion((-.62, .06, .66), (.42, .40, .10), (68, 10, 8), .05, 7, 7, 7, crease=.014)
    finish("Couch", {"Paint_Cloth": [body] + seats + base, "Stealth_Buttons": btn + stud, "Wood_Feet": [turned(x, y, .14) for x in (-1.0, 1.0) for y in (-.40, .30)], "Belly_Cushion": [extra]}, {"Paint_Cloth": WORN}, 6200)


def LabSofa():
    """Three wide, one white shell bent round fat blue cushions, floating on its own light. The seat is .39 high."""
    reset()
    P = path(1.60, -.42, .36, .34, .10); n = len(P)
    body, _ = shell(P, .20, lambda k: .52 + .30 * step(.12, .34, k) * step(.12, .34, 1 - k), .045, .10, None, .10)
    base = [flatbox((0, -.03, .17), (3.12, .80, .10), .05)]
    seats = [cushion((x, -.08, .31), (1.0, .78, .17), puff=.035, seed=i, droop=.012) for i, x in enumerate((-1.01, 0, 1.01))]
    backs = [cushion((x, .235, .63), (.98, .50, .19), (76, 0, 0), .05, 5 + i) for i, x in enumerate((-1.01, 0, 1.01))]
    arms = [cushion((s * 1.38, .02, .56), (.40, .40, .12), (62, 0, s * -58), .05, 11 + s, 7, 7, crease=.014) for s in (1, -1)]
    glow = [loop([p - o * .02 + V((0, 0, .07)) for p, o in P[::2]] + [V((1.4, -.40, .07)), V((-1.4, -.40, .07))], .016)]
    foot = [flatbox((0, -.02, .05), (2.7, .56, .10), .02)]
    finish("LabSofa", {"SofaCloth_Soft": seats + backs, "White_Shell": [body] + base, "Orange_Pillow": arms, "NeonBlue_Strip": glow, "Metal_Base": foot}, {"SofaCloth_Soft": WEAVE}, 6200)


def HomeSofa():
    """The living room one: deep, soft, a blanket over the arm."""
    reset()
    y = -.44; seats = [cushion((x, y - .06, .41), (.80, .76, .20), puff=.05, seed=i, droop=.02) for i, x in enumerate((-.41, .41))]
    backs = [cushion((x, y + .27, .69), (.80, .52, .22), (72, 0, 0), .07, 4 + i, crease=.014) for i, x in enumerate((-.41, .41))]
    arms = [cushion((s * .94, y - .02, .42), (.24, .90, .46), puff=.03, seed=8 + s, n=6) for s in (1, -1)]
    back = [cushion((0, y + .38, .50), (1.92, .20, .66), puff=.02, seed=12, n=14, m=5)]; base = [flatbox((0, y, .22), (1.86, .80, .16), .03)]
    pillow = [cushion((-.56, y + .10, .66), (.42, .42, .11), (62, 6, 14), .055, 21, 7, 7, crease=.016)]
    # the blanket: over the arm, down on both sides, with a fringe
    B = []; n = 16
    prof = [(-.142, .22), (-.150, .40), (-.150, .58), (-.125, .672), (-.06, .700), (0, .708), (.06, .700), (.125, .672), (.150, .58), (.152, .44)]
    for i in range(n + 1):
        t = i / n; yy = y - .36 + .44 * t
        for j, (a, z) in enumerate(prof): B.append(V((.94 + a * 1.06 + .008 * math.sin(t * 19 + j), yy + .02 * math.sin(j * .9), z + .012 * math.sin(t * 23) * (j in (0, 1, 8, 9)))))
    k = len(prof); throw = raw("throw", B, [[i * k + j, (i + 1) * k + j, (i + 1) * k + j + 1, i * k + j + 1] for i in range(n) for j in range(k - 1)])
    fringe = [cone(B[i * k] + V((0, 0, .01)), B[i * k] - V((0, 0, .06)), .006, .002, 4) for i in range(0, n + 1)]
    finish("HomeSofa", {"Couch_Cloth": seats + backs + arms + back + base, "Wood_Feet": legs(.85, .33, .12, .025, y), "Orange_Cushion": pillow, "ScarfBlue_Throw": [throw] + fringe}, {"Couch_Cloth": WEAVE}, 6400)


def Armchair():
    """A wing chair with buttons in its back."""
    reset()
    P = path(.33, -.42, .14, .20, .07); P = [(p + V((0, -.34, 0)), o) for p, o in P]
    body, btn = shell(P, .30, lambda k: .62 + .44 * step(.24, .42, k) * step(.24, .42, 1 - k), .055, .09, (.17, 4), .16, .024)
    seat = [cushion((0, -.50, .42), (.60, .56, .17), puff=.05, seed=3, droop=.012)]; base = [box((0, -.50, .25), (.68, .54, .18), bevel=.05, seg=3)]
    finish("Armchair", {"Couch_Cloth": [body] + seat + base, "Wood_Feet": [turned(x, y, .17) for x in (-.29, .29) for y in (-.72, -.16)], "Stealth_Buttons": btn}, {"Couch_Cloth": WEAVE}, 4200)


ALL = [Couch, LabSofa, HomeSofa, Armchair]
if __name__ == "__main__":
    want = sys.argv[1:]
    for f in ALL:
        if not want or f.__name__ in want: f()

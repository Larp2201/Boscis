"""Haircuts from the barber down the lift. Grown on the monkey's own head: every root is found on the real model, so hair starts at a hairline
above the brow, goes round the ears and down to the neck. (Origin: the hat slot; face towards -Y.)
Run: python3 tools/blender/make_hair.py [Name ...]"""
import os, sys, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_dressup import *
from make_dressup import done as _d
from mathutils.bvhtree import BVHTree

MONKEY = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../Assets/Boscis/Resources/Models/ProboscisMonkey.fbx")
SLOT = V((0, .012, .112)); MID = V((0, 0, -.090)); D = math.radians
FUR = ALL = None
def head():
    """The real head, once: just the fur, and fur with the face (for hair that hangs over it)."""
    global FUR, ALL
    reset(); bpy.ops.import_scene.fbx(filepath=MONKEY); got = {}
    for n in ("Fur_Body", "Face_Body"):
        o = bpy.data.objects[n]; got[n] = ([o.matrix_world @ v.co - SLOT for v in o.data.vertices], [tuple(p.vertices) for p in o.data.polygons])
    f, g = got["Fur_Body"], got["Face_Body"]; FUR = BVHTree.FromPolygons(*f)
    # the face without the ears and the nose
    keep = [p for p in g[1] if all(abs(g[0][i].x) < .098 and g[0][i].y > -.150 for i in p)]
    ALL = BVHTree.FromPolygons(f[0] + g[0], f[1] + [tuple(i + len(f[0]) for i in p) for p in keep])
def on(a, h, out=0.0, face=False):
    """A spot on the head: a = round it (0 = the ear on +X, -90 deg = the face), h = 1 on top, 0 at the ears, below 0 down the neck."""
    if h >= 0: t = min(h, 1) * math.pi / 2; d = V((math.cos(t) * math.cos(a), math.cos(t) * math.sin(a), math.sin(t))); c = MID
    else: d = V((math.cos(a), math.sin(a), 0)); c = MID + V((0, .012 * min(1, -h), h * .20))
    p, n, i, q = (ALL if face else FUR).ray_cast(c + d * .4, -d, .5); r = (p - c).length if p else .10
    return c + d * (r + out)
def round_(a, h):
    """How far out a nice round head would be: hair doesn't show the corners of the skull."""
    t = max(0, h) * math.pi / 2; d = V((math.cos(t) * math.cos(a), math.cos(t) * math.sin(a), math.sin(t))); return 1 / math.sqrt((d.x / .119) ** 2 + (d.y / .127) ** 2 + (d.z / .141) ** 2)
def smooth(a, h, out=0.0, face=False, w=.10, full=None):
    """The same without the lumps of the skull, and never inside it. full: rounded off, for anything thicker than a fade."""
    if full is None: full = out > .0045
    c = MID if h >= 0 else MID + V((0, .012 * min(1, -h), h * .20)); R = [(on(a + x * w * 1.6, max(-1.4, h + y * w), 0, face) - (MID if h + y * w >= 0 else MID + V((0, .012 * min(1, -h - y * w), (h + y * w) * .20)))).length for x, y in ((0, 0), (1, 0), (-1, 0), (0, 1), (0, -1))]
    q = max(sum(R) / 5, R[0], (max(R) - .004) if full else 0)
    if full and h > .05: q = max(q, round_(a, h) * min(1, .9 + h * .4))
    d = V((math.cos(a), math.sin(a), 0)) if h < 0 else V((math.cos(min(h, 1) * math.pi / 2) * math.cos(a), math.cos(min(h, 1) * math.pi / 2) * math.sin(a), math.sin(min(h, 1) * math.pi / 2)))
    return c + d * (q + out)
def ears(a): return abs(math.degrees(turn(a)) - 6) < 17 or abs(math.degrees(turn(a)) - 174) < 17
def turn(a): return (a + math.pi / 2) % math.tau - math.pi / 2     # -90 .. 270 deg
def line(a, front=.40, temple=.30, burn=-.02, ear=.30, behind=-.10, nape=-.42):
    """The hairline."""
    d = abs(math.degrees(turn(a))); d = math.degrees(turn(a)); d = d if d <= 90 else 180 - d
    k = [(-90, front), (-52, temple), (-34, burn), (-22, burn), (-6, ear), (16, ear), (34, behind), (62, nape), (90, nape)]
    for (x0, y0), (x1, y1) in zip(k, k[1:]):
        if d <= x1: t = max(0, (d - x0) / (x1 - x0)); t = t * t * (3 - 2 * t); return y0 + (y1 - y0) * t
    return nape
def cap(thick, edge=line, ripple=.22, strands=26, twist=0., n=72, m=11, blunt=False, face=False, seed=1, full=True):
    """Hair all over, down to the hairline. thick: a number, or f(a, h). blunt: cut off straight, else it thins out into the fur."""
    rng = random.Random(seed); ph = rng.uniform(0, 6); th = thick if callable(thick) else (lambda a, h: thick); rows = []
    if blunt: rows.append([tuple(smooth(i * math.tau / n, edge(i * math.tau / n) + .03, -.004, face, .04)) for i in range(n)])
    for j in range(m + 1):
        u = j / (m + 1); row = []
        for i in range(n):
            a = i * math.tau / n; e = edge(a); h = e + (1 - e) * u ** 1.15; t = th(a, h); w = 1 if blunt else min(1, .0 + u * 5.) ** .6
            s = a * strands + twist * h * strands + ph; g = 1 + ripple * (abs(math.sin(s / 2)) - .6) * min(1, (1 - h) * 4) + ripple * .5 * math.sin(s * 1.7 + h * 5)* min(1, (1 - h) * 4)
            row.append(tuple(smooth(a, h, -.0035 * (1 - w) + t * w * g, face, .06, full)))
        rows.append(row)
    top = smooth(0, 1, th(0, 1), face, .06, full); rows.append([tuple(top + V((math.cos(i * math.tau / n), math.sin(i * math.tau / n), -.2)) * .006) for i in range(n)])
    return loft(rows)
def lock(pts, w, n=6, tip=.12):
    """One lock of hair: thick at the root, pointed at the end."""
    k = len(pts); return tube([tuple(p) for p in pts], [w * (1 - (i / (k - 1)) ** 2.2 * (1 - tip)) for i in range(k)], n)
def comb(a0, h0, a1, h1, w, out=.010, lift=.0, k=6, n=6, tip=.15, face=False, end=0.0):
    """A lock that lies on the head, from one spot to another. lift: how far its middle stands off; end: its tip."""
    return lock([smooth(a0 + (a1 - a0) * t, h0 + (h1 - h0) * t, out + lift * math.sin(t * math.pi) + end * t * t, face, .06, True) for t in [i / (k - 1) for i in range(k)]], w, n, tip)
def cut(name, objs, most=2600, **k): _d(name, [join(flat(objs), "Paint_Hair")], most=most, ao=.55, **k)
def new(seed): reset(); return random.Random(seed)

def HairMohawk():
    rng = new(3); L = []; path = [(-90, .44), (-90, .56), (-90, .68), (-90, .80), (-90, .92), (90, .96), (90, .84), (90, .72), (90, .60), (90, .47), (90, .33), (90, .18), (90, .02), (90, -.16), (90, -.34)]
    for i, (a, h) in enumerate(path):
        u = i / (len(path) - 1); tall = .120 * (.50 + .50 * math.sin(min(1, u * 1.25 + .16) * math.pi) ** .8) * rng.uniform(.93, 1.05)
        for s in (-1, 0, 1):
            b = on(D(a), h, -.006) + V((s * .012, 0, 0)); d = (on(D(a), h, .1) - on(D(a), h)).normalized(); d = (d + V((s * .05, .30, .10))).normalized(); k = tall * (1 if s == 0 else .90)
            L.append(lock([b, b + d * k * .45, b + d * k * .80 + V((0, .006, 0)), b + d * k + V((0, .018, 0))], .0195, 7, tip=.10))
        if i: p = on(D(path[i - 1][0]), path[i - 1][1], -.002); L.append(tube([tuple(p), tuple(on(D(a), h, -.002))], [.021, .021], 8))
    cut("HairMohawk", L, 2800)
def HairAfro():
    new(4); e = lambda a: line(a, .42, .30, .02, .26, -.06, -.34)
    def fat(a, h):
        u = max(0, min(1, (h - e(a)) / (1 - e(a)))); q = on(a, h); n = math.sin(q.x * 150) * math.sin(q.y * 140 + 1) * math.sin(q.z * 160 + 2) + .5 * math.sin(q.x * 330 + 2) * math.sin(q.y * 310) * math.sin(q.z * 300)
        return .072 * math.sin(min(1, .10 + u * 1.5) * math.pi / 2) ** .7 * (.92 + .08 * h) + .0045 * n
    cut("HairAfro", [cap(fat, e, ripple=0, n=80, m=20)], 4200, sharp=False)
def HairBowl():
    rng = new(5); e = lambda a: .335 - .27 * min(1, max(0, (math.sin(a) + .92) / .75)) - .16 * max(0, math.sin(a)); L = [cap(.019, e, ripple=.20, strands=40, n=80, m=9, blunt=True, face=True)]
    for i in range(44):
        a = i * math.tau / 44 + rng.uniform(-.04, .04); L.append(comb(a + .12, rng.uniform(.75, .95), a, e(a) - rng.uniform(.0, .035), .0095, .0165, tip=.55, face=True))
    cut("HairBowl", L, 4200, sharp=False)
def HairMullet():
    rng = new(6); L = [cap(.011, lambda a: line(a, .42, .30, -.10, .34, -.05, -.45), strands=34)]
    for i in range(20): a = D(-152 + 124 * i / 19); L.append(comb(a, .86, a + rng.uniform(-.05, .05), .33 + rng.uniform(-.02, .03), .0125, .011, .012, face=True))
    for row in range(4):
        for i in range(15):
            a = D(26 + 128 * (i + .5 * (row % 2)) / 15); b = .42 - row * .20; k = rng.uniform(.86, 1.12); p = [smooth(a, b - t * (.55 + row * .10) * k, .010 + .012 * t + .004 * (3 - row) * t, w=.12) for t in (0, .3, .6, .85)]
            o = V((math.cos(a), math.sin(a), 0)); p.append(p[-1] + V((0, 0, -.030 * k)) + o * .014); L.append(lock(p, .0135, 6, .1))
    cut("HairMullet", L, 5200)
def HairSpikes():
    rng = new(7); e = lambda a: line(a, .42, .32, .05, .32, -.04, -.32); L = [cap(.008, e)]
    for h, n in ((-.18, 16), (.06, 16), (.30, 15), (.50, 13), (.70, 10), (.88, 6), (1.0, 1)):
        for i in range(n):
            a = i * math.tau / n + h * 9
            if h < e(a) + .03: continue
            b = on(a, h, -.004); d = (on(a, h, .1) - on(a, h)).normalized() + V((rng.uniform(-.18, .18), rng.uniform(-.12, .18), .28 if h > .2 else -.25)); s = .5 + .5 * min(1, max(0, (h + .25) / .7)); L.append(lock([b, b + d * .032 * s, b + d * .072 * s * rng.uniform(.85, 1.1)], .0185 * (.75 + .25 * s), 7, tip=.03))
    cut("HairSpikes", L, 3000)
def HairDreads():
    rng = new(8); L = [cap(.008, lambda a: line(a, .42, .30, .0, .20, -.10, -.40))]
    for h, n in ((.93, 9), (.74, 15), (.50, 20), (.24, 20)):
        for i in range(n):
            a = i * math.tau / n + h * 5; s = math.sin(a)
            if s < -.62: a += math.pi * .40 * (1 if math.cos(a) > 0 else -1)
            if s < -.62 and h < .5: continue
            low = rng.uniform(-.62, -.95) * (1 if math.sin(a) > -.3 else .72); g = .0095 + .010 * h; w = rng.uniform(-.09, .09); p = [smooth(a + w * t, h + (low - h) * t, g + .004 * math.sin(t * 9 + i), w=.10) for t in (0, .16, .33, .50, .67, .84, 1)]
            p = [q if k == 0 or q.z < p[0].z else q for k, q in enumerate(p)]; L.append(tube([tuple(q) for q in p], [.0095, .0108, .0100, .0106, .0098, .0100, .0050], 6))
    cut("HairDreads", L, 5200)
def HairBun():
    rng = new(12); L = [cap(.0075, lambda a: line(a, .41, .30, -.04, .32, -.04, -.34), ripple=.30, strands=44)]; c = smooth(D(90), .66, .034, full=True); d = (c - MID).normalized()
    for i in range(40):   # everything is pulled back to it
        a = D(-168 + 156 * i / 39) if i < 26 else D(18 + 144 * (i - 26) / 13); e = line(a, .41, .30, -.04, .32, -.04, -.34); s = on(a, e + .03, .003); q = c - d * .026
        P = []
        for t in (0, .25, .5, .75, 1): m = s.lerp(q, t) - MID; m.normalize(); hit = FUR.ray_cast(MID + m * .4, -m, .5)[0]; r0 = (hit - MID).length; h = max(0, math.asin(m.z)) / (math.pi / 2); P.append(s.lerp(q, t) if t == 1 else MID + m * (max(r0, round_(math.atan2(m.y, m.x), h) if h > .3 else 0) + .008))
        L.append(lock(P, .0080, 5, .8))
    o = ball(tuple(c), (.046, .046, .042), sub=4)
    for v in o.data.vertices: q = v.co - c; b = math.atan2(q.y, q.x); v.co = c + q * (1 + .06 * math.sin(b * 6 + q.length * 60 + q.z * 110))
    u = d.cross(V((1, 0, 0))).normalized(); w = d.cross(u)
    L += [o, tube([tuple(c - d * .030 + (u * math.cos(k * math.tau / 16) + w * math.sin(k * math.tau / 16)) * .030) for k in range(17)], [.008] * 17, 6)]
    L += [comb(D(-60 - 60 * i), .40, D(-44 - 92 * i), -.02, .0055, .010, .012, face=True) for i in (0, 1)]
    cut("HairBun", L, 4200)
def HairQuiff():
    rng = new(9); L = [cap(lambda a, h: .0044 + .010 * max(0, min(1, (h - .30) * 3)), lambda a: line(a, .43, .34, .02, .34, -.02, -.36), strands=36, full=False)]
    for row in range(5):
        for i in range(12):
            x = (i - 5.5) / 5.5; a = D(-90 + x * (52 + row * 6)); b = on(a, .45 + row * .105 - .05 * abs(x), -.002); up = (.076 - row * .010) * (1 - .30 * x * x) * rng.uniform(.93, 1.07)
            L.append(lock([b, b + V((x * .006, -.020, up * .50)), b + V((x * .010, -.012, up * .92)), b + V((x * .012 + .004, .026, up * 1.06)), b + V((x * .010, .064, up * .80)), b + V((x * .006, .092, up * .42))], .0165, 7, .12))
    for i in range(18): a = D(20 + 140 * i / 17); L.append(comb(a + .15, .95, a, .40, .013, .012))
    cut("HairQuiff", L, 5200)
def HairFringe():
    """Over one eye. Nobody understands it."""
    rng = new(10); e = lambda a: line(a, .38, .24, -.12, .28, -.20, -.50); L = [cap(.013, e, ripple=.3, strands=38, face=True)]
    for i in range(26):   # from the parting on one side, right across the forehead
        u = i / 25; a0 = D(-30 - 22 * u); a1 = D(-62 - 100 * u); h1 = .30 - .42 * math.sin(min(1, u * 1.25) * math.pi * .62) + rng.uniform(-.03, .03); L.append(comb(a0, .82 - .10 * u, a1, h1, .0135, .015 + .006 * (i % 3) / 2, .012, 7, 6, .10, True, .004))
    for i in range(30): a = D(-20 + 220 * i / 29); L.append(comb(a + .1, .85, a, .30 if ears(a) else -.20 - .34 * max(0, math.sin(a)) - rng.uniform(0, .10), .0135, .013, 0, 7, tip=.10, end=.004))
    cut("HairFringe", L, 5400)
def HairCurtains():
    rng = new(11); e = lambda a: line(a, .46, .30, -.04, .22, -.08, -.36); L = [cap(.011, e, strands=38)]
    for s in (-1, 1):
        for i in range(17):   # parted in the middle, from the forehead to the crown: over the forehead and down past the temples
            u = i / 16; h0 = .56 + .42 * min(1, u / .75); a0 = D(-90 + s * (5 + 14 * u)); a1 = D(-90 + s * (30 + 62 * u)); h1 = .16 if u < .3 else .06 if u < .72 else .30
            L.append(comb(a0, h0, a1, h1 + rng.uniform(-.02, .02), .0140, .014, .016 * (1 - u), 7, 7, .16, True, .003))
    for i in range(16): a = D(28 + 124 * i / 15); L.append(comb(a + .1, .92, a, -.18 - rng.uniform(0, .08), .0135, .012, 0, 7))
    cut("HairCurtains", L, 5200)
def HairScouse():
    """Skin fade, and on top of it thick smooth hair, brushed forward from the crown into a heavy fringe that slants across the forehead."""
    rng = new(12); L = [cap(lambda a, h: .0040, lambda a: line(a, .46, .36, .02, .32, .0, -.26), ripple=.05, full=False)]
    e = lambda a: .47 - .185 * max(0, -math.sin(a)) ** .8 - .035 * math.cos(a) * max(0, -math.sin(a)) + .012 * math.sin(a * 13)
    L.append(cap(lambda a, h: .023 + .009 * math.sin(min(1, max(0, (h - .3) / .7)) * math.pi), e, ripple=.26, strands=34, twist=.5, n=84, m=11, blunt=True, face=True))
    for i in range(52):
        a = i * math.tau / 52 + rng.uniform(-.05, .05); f = max(0, -math.sin(a)); s = (.35 + .55 * f) * rng.uniform(.8, 1.2); L.append(comb(a + s, rng.uniform(.70, .96), a, e(a) - .02 - .05 * f * rng.uniform(.2, 1), rng.uniform(.0085, .0125), .0235, .004, 7, 5, .15, True))
    cut("HairScouse", L, 5600, sharp=False)

if __name__ == "__main__":
    head()
    for n in sys.argv[1:] or [k for k in list(globals()) if k.startswith("Hair")]: globals()[n]()

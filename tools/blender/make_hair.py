"""Haircuts from the barber down the lift. They sit where hats sit (origin: the hat slot, 11 cm over the middle of the head; face towards -Y).
Run: python3 tools/blender/make_hair.py [Name ...]"""
import os, sys, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_dressup import *
from make_dressup import done as _d

R = .1245
def on(a, h, out=0.0):
    """A spot on the skull: a = round it (0 = right, -90 deg = the face), h = 0 at the ears, 1 on top."""
    t = h * math.pi / 2; return V(((R + out) * math.cos(t) * math.cos(a), (R + out) * math.cos(t) * math.sin(a), -.030 + (.118 + out) * math.sin(t)))
def lock(pts, w, n=7, flat_=.55, tip=.12):
    """One lock of hair: thick at the root, pointed at the end."""
    k = len(pts); o = tube([tuple(p) for p in pts], [w * (1 - (i / (k - 1)) ** 2.2 * (1 - tip)) for i in range(k)], n); return o
def skull(lo=-.02, out=.004, front=.35, rough=.0016, seed=1):
    """Short hair all over, with a hairline that goes up over the face."""
    prof = [(math.cos(t) * (R + out), -.030 + math.sin(t) * (.118 + out)) for t in [i * math.pi / 2 / 9 for i in range(10)]]; prof[-1] = (0, prof[-1][1])
    o = lathe([(prof[0][0] - .004, lo)] + [(prof[0][0], lo)] + prof, 56); rng = random.Random(seed)
    for v in o.data.vertices:
        a = math.atan2(v.co.y, v.co.x); f = max(0, -math.sin(a)) ** 3
        if v.co.z < -.02 + front * .12 * f: v.co.z = -.02 + front * .12 * f; r = math.hypot(v.co.x, v.co.y); m = (R + out) * math.cos(math.asin(min(1, max(0, (v.co.z + .03) / .125)))); v.co.x *= m / max(r, .001); v.co.y *= m / max(r, .001)
        g = 1 + rough * 6 * math.cos(a * 28) ; v.co.x *= g; v.co.y *= g
    return o
def cut(name, objs, most=2600, **k): _d(name, [join(flat(objs), "Paint_Hair")], most=most, ao=.55, **k)

def HairMohawk():
    reset(); rng = random.Random(3); L = []
    for i in range(15):
        t = -.62 + i * 2.05 / 14
        for s in (-1, 0, 1):
            p = V((s * .011, -math.cos(t + math.pi / 2 - 1.57) * 0 - .118 * math.sin(math.pi / 2 - (t + 1.1) * .78), 0)); a = .50 + (t + .62) / 2.05 * 2.35
            b = V((s * .012, -(R - .006) * math.cos(a), -.034 + .122 * math.sin(a))); d = V((s * .10, -math.cos(a) * .62, math.sin(a) * .8 + .35)).normalized(); h = .115 * (.62 + .38 * math.sin(a)) * rng.uniform(.88, 1.08)
            L.append(lock([b, b + d * h * .45, b + d * h * .8 + V((0, .010, 0)), b + d * h + V((0, .024, 0))], .0175, 7))
    cut("HairMohawk", L + [skull(-.005, .0015, .5)])
def HairAfro():
    reset(); rng = random.Random(4); o = ball((0, .012, .062), (.185, .178, .150), sub=5)
    for v in o.data.vertices:
        n = v.co.normalized(); q = math.sin(n.x * 34) * math.sin(n.y * 31 + 1) * math.sin(n.z * 33 + 2); v.co *= 1 + .035 * q
        if v.co.y < -.085 and v.co.z < .035: v.co.y = -.085 + (v.co.y + .085) * .12
        if v.co.z < -.055: v.co.z = -.055 + (v.co.z + .055) * .2
    cut("HairAfro", [o], 3000, sharp=False)
def HairBowl():
    reset(); L = [skull(-.03, .014, .12, .0022)]
    for i in range(46):
        a = i * math.tau / 46; L.append(lock([on(a, .55, .012), on(a, .25, .020), on(a, .02, .021), on(a, 0, .018) + V((0, 0, -.022))], .0125, 6, tip=.75))
    cut("HairBowl", L)
def HairMullet():
    reset(); rng = random.Random(6); L = [skull(-.012, .006, .42)]
    for i in range(26):
        a = math.radians(-65 + 0 * i) + i * math.radians(130) / 25 - math.pi / 2 + math.radians(65) * 0; u = i / 25; a = math.radians(-160 + 140 * u); L.append(lock([on(a, .80, .006), on(a, .58, .016), on(a, .36, .012 + rng.uniform(0, .005))], .015, 6))
    for row in range(3):
        for i in range(17):
            a = math.radians(22 + 136 * i / 16); b = on(a, .30 - row * .12, .004); o = V((math.cos(a), math.sin(a), 0)); k = rng.uniform(.85, 1.15)
            L.append(lock([b, b + o * .020 + V((0, 0, -.040 * k)), b + o * .022 + V((0, .006, -.095 * k)), b + o * .040 + V((0, .010, -.135 * k))], .0145, 6))
    cut("HairMullet", L, 3000)
def HairSpikes():
    reset(); rng = random.Random(7); L = [skull(-.015, .004, .42)]
    for h, n in ((.28, 13), (.50, 12), (.70, 9), (.88, 5), (1.0, 1)):
        for i in range(n):
            a = i * math.tau / n + h * 9
            if math.sin(a) < -.6 and h < .5: continue
            b = on(a, h); d = (b - V((0, .01, -.03))).normalized() + V((rng.uniform(-.2, .2), rng.uniform(-.15, .15), .25)); L.append(lock([b, b + d * .035, b + d * .075], .020, 7, tip=.03))
    cut("HairSpikes", L)
def HairDreads():
    reset(); rng = random.Random(8); L = [skull(-.01, .006, .35)]
    for h, n in ((.95, 7), (.72, 13), (.45, 18), (.18, 18)):
        for i in range(n):
            a = i * math.tau / n + h * 5
            if math.sin(a) < -.72: a += math.pi * .5 * (1 if math.cos(a) > 0 else -1)
            b = on(a, h, .002); o = V((math.cos(a), math.sin(a), 0)); e = .115 * rng.uniform(.8, 1.2); side = V((-o.y, o.x, 0)) * rng.uniform(-.01, .01)
            p = [b, on(a, max(.05, h - .3), .022), on(a, 0, .026) + side, on(a, 0, .028) + V((0, 0, -e * .6)) + side * 2, on(a, 0, .024) + V((0, 0, -e)) + side]
            L.append(tube([tuple(q) for q in p], [.0095, .0105, .0100, .0098, .0055], 6))
    cut("HairDreads", L, 3400)
def HairBun():
    reset(); L = [skull(-.02, .006, .40, .003)]; c = V((0, .060, .118)); o = ball(tuple(c), (.044, .044, .040), sub=3)
    for v in o.data.vertices: q = v.co - c; a = math.atan2(q.y, q.x); v.co = c + q * (1 + .07 * math.cos(a * 5 + q.z * 90))
    L += [o, tube([tuple(c + V((.030 * math.cos(a), .030 * math.sin(a), -.030))) for a in [k * math.tau / 16 for k in range(17)]], [.007] * 17, 6)]
    L += [lock([on(math.radians(-60 - 60 * i), .28, .006), on(math.radians(-60 - 60 * i), .15, .016) + V((0, -.004, -.02)), on(math.radians(-55 - 70 * i), .05, .018) + V((0, -.002, -.045))], .006, 5) for i in range(2)]
    cut("HairBun", L)
def HairQuiff():
    reset(); rng = random.Random(9); L = [skull(-.012, .004, .45)]
    for row in range(4):
        for i in range(11):
            x = (i - 5) / 5 * (.074 - row * .006); y = -.088 + row * .038; z = -.030 + .122 * math.sqrt(max(.02, 1 - (x * x + y * y) / R ** 2)); b = V((x, y, z)); up = .072 - row * .013 + rng.uniform(-.005, .005)
            L.append(lock([b, b + V((x * .1, -.026, up * .55)), b + V((x * .2, -.012, up)), b + V((x * .25 + .004, .032, up * 1.08)), b + V((x * .2, .066, up * .80))], .0155, 7))
    cut("HairQuiff", L, 3000)
def HairFringe():
    """Over one eye. Nobody understands it."""
    reset(); rng = random.Random(10); L = [skull(-.028, .010, .1, .003)]
    for i in range(24):
        u = i / 23; a = math.radians(-168 + 150 * u); s = on(math.radians(-20), .86, .010); e = on(a, -.02, .022) + V((-.012, -.004, -.018 - .035 * math.sin(u * math.pi) * (1 - u * .5))); m = (s + e) * .5 + V((0, -.030, .038 * (1 - abs(u - .4))))
        L.append(lock([s, m, e + V((0, -.004, .022)), e], .0145, 6, tip=.1))
    for i in range(20): a = math.radians(-8 + 196 * i / 19); L.append(lock([on(a, .8, .010), on(a, .35, .022), on(a, .0, .022), on(a, 0, .020) + V((0, 0, -.045 * rng.uniform(.7, 1.1)))], .0150, 6))
    cut("HairFringe", L, 3000)
def HairCurtains():
    reset(); rng = random.Random(11); L = [skull(-.022, .006, .45, .003)]
    for s in (-1, 1):
        for i in range(13):
            u = i / 12; y = -.085 + .085 * u; b = V((s * .003, y, -.030 + .124 * math.sqrt(max(0, 1 - (y / R) ** 2)))); a = math.radians(-90 + s * (24 + 62 * u))
            L.append(lock([b, on(a, .66, .026), on(a, .32, .030), on(a, .06, .020) + V((s * .004, 0, -.006))], .0150, 7, tip=.15))
    cut("HairCurtains", L, 2800)

def HairScouse():
    """Skin fade, and on top of it thick smooth hair, brushed forward from the crown into a heavy fringe that slants across the forehead."""
    reset(); rng = random.Random(12); L = [skull(-.010, .0010, .60, .0004)]
    # the thick part: one sculpted piece that hangs over the fade like a lid, its strands combed from the crown to the front and across
    prof = [(.100, .020), (.122, .008), (.1390, .004), (.1465, .014), (.1490, .030), (.1455, .052), (.1350, .074), (.1180, .093), (.0950, .107), (.0660, .117), (.0340, .122), (.0100, .1235)]
    N = 48; rings = []
    saw = lambda t: abs((t / math.pi) % 1 * 2 - 1)   # sharp valleys between strands, round backs
    for k, (r, z) in enumerate(prof):
        ring = []; h = k / (len(prof) - 1); low = max(0, 1 - max(0, z - .004) / .085) if k > 1 else 1
        for i in range(N):
            a = i * math.tau / N; f = max(0, -math.sin(a)) ** .75; c = math.cos(a); flow = a * 1.0 + 1.9 * h * (1 if f > 0 else .4)
            g = (.030 * saw(flow * 11) ** .7 + .018 * saw(flow * 23 + 1.3)) * min(1, k / 3) * min(1, (1 - h) * 3.5)
            q = r * (1 - .028 + g) + .009 * f * low; edge = (.0045 * saw(a * 17) + .003 * saw(a * 29)) * (k in (1, 2, 3))
            zz = z - low * (.046 * f + .013 * f * c) - edge * (1 + f) + .010 * f * h * (1 - h) * 4
            ring.append((q * c * .97, q * math.sin(a) + .004, zz))
        rings.append(ring)
    L.append(loft(rings))
    def at(a, h, out):   # on the outside of it: h = 0 at the edge, 1 at the crown
        t = 2 + h * (len(prof) - 3); k = min(int(t), len(prof) - 2); w = t - k; r = prof[k][0] * (1 - w) + prof[k + 1][0] * w; z = prof[k][1] * (1 - w) + prof[k + 1][1] * w
        f = max(0, -math.sin(a)) ** .75; low = max(0, 1 - max(0, z - .004) / .085); q = r + .009 * f * low + out
        return (q * math.cos(a) * .97, q * math.sin(a) + .004, z - low * (.046 * f + .013 * f * math.cos(a)) + .010 * f * h * (1 - h) * 4 + out * h)
    for i in range(46):
        a = i * math.tau / 46 + rng.uniform(-.05, .05); f = max(0, -math.sin(a)); top = rng.uniform(.55, .97); end = rng.uniform(-.05, .10) if i % 3 else rng.uniform(.15, .4); sweep = (.55 + .75 * f) * rng.uniform(.8, 1.2); w = rng.uniform(.0085, .0125)
        pts = [at(a + sweep * (t - .7), top + (end - top) * t, -.0035 + .002 * (t > .9)) for t in (0, .22, .44, .66, .85, 1)]
        L.append(tube(pts, [w * .25, w * .8, w, w, w * .75, w * .12], 5))
    cut("HairScouse", L, 4600, sharp=False)

if __name__ == "__main__":
    for n in sys.argv[1:] or [k for k in list(globals()) if k.startswith("Hair")]: globals()[n]()

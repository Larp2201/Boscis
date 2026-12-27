"""Aeroplanes, properly: one skin with real windows, wings with a real section, engines you can look into.
Run: python make_planes.py [names]   Nose = -Y (Unity's +Z), origin on the ground under the middle."""
import sys, os, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_island import *
from make_props import loft, lathe, part
from kit import _only
from make_props import crisp
D = math.radians

def raw(v, f):
    """A mesh whose faces stay the way round I made them."""
    me = bpy.data.meshes.new("r"); me.from_pydata([tuple(p) for p in v], [], f); me.update(); o = bpy.data.objects.new("r", me); bpy.context.collection.objects.link(o); return o
def weld(o, d=.0008):
    bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=d); bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=d); bm.to_mesh(o.data); bm.free(); return o

class Skin:
    """A fuselage: rows of (y, top, bottom, widest height, half width), smooth in between. q = the angle from the top, 90 = the plane's left (+X)."""
    def __init__(s, rows): s.r = rows
    def at(s, y):
        r = s.r; i = 0
        while i < len(r) - 2 and y > r[i + 1][0]: i += 1
        a, c = r[i], r[i + 1]; w = c[0] - a[0]; t = max(0, min(1, (y - a[0]) / w)); o = []
        for k in range(1, 5):
            d = (c[k] - a[k]) / w
            def slope(j):
                if j <= 0 or j >= len(r) - 1: return d
                l = (r[j][k] - r[j - 1][k]) / (r[j][0] - r[j - 1][0]); n = (r[j + 1][k] - r[j][k]) / (r[j + 1][0] - r[j][0]); return 0 if l * n <= 0 else 2 * l * n / (l + n)
            m0, m1 = slope(i) * w, slope(i + 1) * w; t2, t3 = t * t, t * t * t
            o.append((2 * t3 - 3 * t2 + 1) * a[k] + (t3 - 2 * t2 + t) * m0 + (-2 * t3 + 3 * t2) * c[k] + (t3 - t2) * m1)
        return o
    def P(s, y, q, off=0):
        top, bot, mid, w = s.at(y); q = D(q); sn, cs = math.sin(q), math.cos(q); h = top - mid if cs > 0 else mid - bot
        n = V((sn * h, 0, cs * w)); n = n.normalized() if n.length > 1e-6 else V((0, 0, 1)); return V((w * sn, y, mid + h * cs)) + n * off
    def patch(s, c, off=.012, n=(4, 6), out=True):
        """Something painted on: a piece between four corners (y, q)."""
        a, e, g, d = c; v = []; f = []; N, M = n
        for i in range(N + 1):
            for j in range(M + 1):
                u, t = i / N, j / M; y = (a[0] * (1 - t) + e[0] * t) * (1 - u) + (d[0] * (1 - t) + g[0] * t) * u; q = (a[1] * (1 - t) + e[1] * t) * (1 - u) + (d[1] * (1 - t) + g[1] * t) * u; v.append(s.P(y, q, off))
        for i in range(N):
            for j in range(M): k = i * (M + 1) + j; f.append((k, k + 1, k + M + 2, k + M + 1))
        o = raw(v, f); m = sum(v, V()) / len(v); n_ = sum((p.normal * p.area for p in o.data.polygons), V()); mid = V((0, m.y, s.at(m.y)[2]))
        if (n_.dot(m - mid) > 0) != out: o.data.flip_normals()
        return o
    def band(s, ys, lo, hi, off=.012):
        """A stripe along the side between two curves q(y), on both sides."""
        o = []
        for sg in (1, -1):
            v = []; f = []; M = 5
            for y in ys:
                a, c = lo(y), hi(y)
                for j in range(M + 1): v.append(s.P(y, sg * (a + (c - a) * j / M), off))
            for i in range(len(ys) - 1):
                for j in range(M): k = i * (M + 1) + j; q = (k, k + 1, k + M + 2, k + M + 1); f.append(q if sg > 0 else q[::-1])
            o.append(raw(v, f))
        return o
    def outline(s, y0, y1, q0, q1, w=.035, off=.014):
        """The gap round a door."""
        dq = w / max(.3, s.at(y0)[3]) * 57.3; sg = 1 if q1 > q0 else -1; dq *= sg
        return [s.patch(((y0, q0), (y0, q1), (y0 + w, q1), (y0 + w, q0)), off, (1, 8)), s.patch(((y1 - w, q0), (y1 - w, q1), (y1, q1), (y1, q0)), off, (1, 8)), s.patch(((y0, q0), (y0, q0 + dq), (y1, q0 + dq), (y1, q0)), off, (4, 1)), s.patch(((y0, q1 - dq), (y0, q1), (y1, q1), (y1, q1 - dq)), off, (4, 1))]
    def window(s, y0, y1, q0, q1, size=(.17, .25), depth=.12, lining=True):
        """One piece of the wall with a window in it: wall outside, wall inside, the edge between and the pane."""
        n = 16; per = []; cy, cq = (y0 + y1) / 2, (q0 + q1) / 2; w = s.at(cy)[3]; hq = size[1] / w * 57.3 / abs(math.sin(D(cq))) * (1 if q1 > q0 else -1)
        for k in range(n):
            a = k / n * T; c, sn = math.cos(a), math.sin(a); g = 1 / max(abs(c), abs(sn)); per.append((c * g, sn * g))
        inn = [(math.copysign(abs(math.cos(k / n * T)) ** .62, math.cos(k / n * T)), math.copysign(abs(math.sin(k / n * T)) ** .62, math.sin(k / n * T))) for k in range(n)]
        O = lambda off: [s.P(cy + a * (y1 - y0) / 2, cq + c * (q1 - q0) / 2, off) for a, c in per]; I = lambda off, g=1: [s.P(cy + a * size[0] * g, cq + c * hq * g, off) for a, c in inn]
        flip = (q1 > q0); wall_ = lambda A, B, w_: raw(A + B, [((i, (i + 1) % n, n + (i + 1) % n, n + i) if w_ else (n + i, n + (i + 1) % n, (i + 1) % n, i)) for i in range(n)])
        skin = [wall_(O(0), I(0), not flip)]; line = [wall_(O(-depth), I(-depth, 1.12), flip)] if lining else []; rim = [wall_(I(.006, 1.13), I(.006), not flip), wall_(I(.006), I(-depth, 1.12), not flip)]
        p = I(-.045); glass = [raw(p, [tuple(range(n)) if flip else tuple(range(n))[::-1]])]
        return skin, line, rim, glass
    def text(s, words, y, q, high, side=1, off=.016, font=None):
        """Letters painted along the side, the right way round on both."""
        bpy.ops.object.text_add(); o = bpy.context.active_object; o.data.body = words; o.data.size = high * 1.4; o.data.align_x = "CENTER"; o.data.align_y = "CENTER"; o.data.resolution_u = 3; o.data.offset = high * .018
        bpy.ops.object.convert(target="MESH"); o = bpy.context.active_object
        bm = bmesh.new(); bm.from_mesh(o.data); xs = [v.co.x for v in bm.verts]
        for k in range(-2, 3): bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, k * high * .22, 0), plane_no=(0, 1, 0))
        bm.to_mesh(o.data); bm.free(); w = s.at(y)[3]; me = o.data; vs = [v.co.copy() for v in me.vertices]; fs = [tuple(p.vertices) for p in me.polygons]; bpy.data.objects.remove(o)
        # reading left to right: on the left side (+X) the nose is on the left, so along +Y; on the other side against it
        r = raw([s.P(y + side * p.x, side * (q - p.y / w * 57.3), off) for p in vs], fs)
        m = sum((p.normal * p.area for p in r.data.polygons), V())
        if m.x * side < 0: r.data.flip_normals()
        return r

def foil(n=9, t=.12, camber=.02):
    """A wing's section from the nose over the top to the tail and back underneath: (along 0-1, height)."""
    th = lambda x: 5 * t * (.2969 * math.sqrt(x) - .126 * x - .3516 * x * x + .2843 * x ** 3 - .1036 * x ** 4); cm = lambda x: camber * 4 * x * (1 - x)
    xs = [(1 - math.cos(math.pi * i / n)) / 2 for i in range(n + 1)]; return [(x, cm(x) + th(x)) for x in xs] + [(x, cm(x) - th(x)) for x in xs[-2:0:-1]]
def wing(stations, t=.12, camber=.02, n=9, up=False):
    """Stations (x, y of the nose of the section, chord, z, twist, thickness). up: a fin (x is the height, z the way out)."""
    rings = []
    for st in stations:
        x, y, c, z = st[:4]; tw = D(st[4]) if len(st) > 4 else 0; k = st[5] if len(st) > 5 else t; r = []
        for u, h in foil(n, k, camber):
            a, e = (u - .3) * c, h * c; p = (y + .3 * c + a * math.cos(tw) + e * math.sin(tw), e * math.cos(tw) - a * math.sin(tw)); r.append((p[1] + z, p[0], x) if up else (x, p[0], z + p[1]))
        rings.append(r)
    return loft(rings)
def turn(o, p, axis="X", deg=-90):
    o.data.transform(Matrix.Translation(p) @ Matrix.Rotation(D(deg), 4, axis)); return o
def wheel(x, y, r, w):
    """A tyre (a ring) and its rim, the axle along X."""
    n = 22; pr = [(r * .62, -w * .40), (r * .74, -w * .5), (r * .9, -w * .5), (r * .985, -w * .33), (r, 0), (r * .985, w * .33), (r * .9, w * .5), (r * .74, w * .5), (r * .62, w * .40)]; m = len(pr); v = []; f = []
    for k in range(n):
        a = k / n * T
        for q, d in pr: v.append((x + d, y + q * math.cos(a), r + q * math.sin(a)))
    for k in range(n):
        for i in range(m - 1): e = (k + 1) % n; f.append((k * m + i, k * m + i + 1, e * m + i + 1, e * m + i))
    hub = lathe([(0, -w * .34), (r * .16, -w * .36), (r * .20, -w * .24), (r * .46, -w * .18), (r * .56, -w * .40), (r * .64, -w * .44), (r * .64, w * .44), (r * .56, w * .40), (r * .46, w * .18), (r * .20, w * .24), (r * .16, w * .36), (0, w * .34)], 18)
    return mesh("tyre", v, f), turn(hub, (x, y, r), "Y", 90)
def banana(p, k, side):
    """The badge: a flat banana."""
    v = []; f = []; n = 12
    for i in range(n + 1):
        a = D(200 + 140 * i / n); w = .30 * math.sin(math.pi * (i + .35) / (n + .7)) ** .55
        for r in (1 - w * .35, 1 + w * .65): v.append((p[0], p[1] - side * k * r * math.cos(a + .35), p[2] + k * (r * math.sin(a + .35) + .72)))
    for i in range(n): f.append((i * 2, i * 2 + 1, i * 2 + 3, i * 2 + 2))
    o = raw(v, f); m = sum((q.normal * q.area for q in o.data.polygons), V())
    if m.x * side < 0: o.data.flip_normals()
    return o

QS = [0, 9, 18, 27, 36, 44, 52.4, 62, 84, 97, 111.5, 122, 133, 144, 156, 168, 180]
def Liner(name="JetLiner", old=False, wreck=False):
    """A real airliner, 44 m, you can walk through. Two doors on the -X side (y -11..-9 and 10..12), floor 2.85 up."""
    reset(); random.seed(7)
    s = Skin([(-20.95, 3.05, 2.9, 2.97, .06), (-20.85, 3.46, 2.45, 2.97, .52), (-20.45, 3.90, 2.12, 3.0, .97), (-19.7, 4.30, 1.86, 3.1, 1.40), (-18.75, 4.68, 1.69, 3.28, 1.72), (-17.5, 5.38, 1.6, 3.45, 1.94), (-16.5, 5.59, 1.56, 3.55, 2.03), (-15, 5.65, 1.55, 3.6, 2.05),
              (12, 5.65, 1.55, 3.6, 2.05), (14.5, 5.64, 1.78, 3.66, 1.99), (17, 5.60, 2.45, 3.95, 1.70), (19.5, 5.50, 3.28, 4.35, 1.18), (21.6, 5.34, 4.02, 4.66, .62), (23.0, 5.16, 4.5, 4.83, .27)])
    ys = [-20.95, -20.92, -20.85, -20.68, -20.45, -20.1, -19.7, -19.2, -18.75, -18.3, -17.9, -17.5, -17.0, -16.5, -15.7] + [-15 + i * .8 for i in range(5)] + [-11] + [-9 + i * 19 / 24 for i in range(24)] + [10, 12, 12.7, 13.4, 14.1, 14.8, 15.5, 16.2, 16.9, 17.6, 18.3, 19, 19.7, 20.4, 21.1, 21.7, 22.4, 23]
    last = 3.0 if wreck else 99; cabin = lambda a, c: a > -15.01 and c < 12.01; doors = lambda a, c: abs(a + 11) < .01 or abs(a - 10) < .01
    sk = []; li = []; rim = []; pane = []; wins = []; low = []; v = []; f = []; fl = []; vi = []; fi = []; qs = [q for q in QS] + [-q for q in QS[-2:0:-1]]; n = len(qs)
    qf = qs + [360]; Q = lambda j: qs[j] if j <= 16 else 360 + qs[j] if j < n else 360
    for y in ys:
        for j in range(n): v.append(s.P(y, Q(j))); vi.append(s.P(y, Q(j), -.12))
    for i in range(len(ys) - 1):
        a, c = ys[i], ys[i + 1]
        if a >= last: continue
        for j in range(n):
            q0, q1 = Q(j), Q(j + 1); left = q0 > 180
            if doors(a, c) and left and 248 < (q0 + q1) / 2 < 308: continue
            is_w = cabin(a, c) and not doors(a, c) and (abs(q0 - 62) < .1 or abs(q1 - 298) < .1)
            torn = wreck and (random.random() < .05 + max(0, (a + 4) / 7) * .75)
            if torn and not is_w: continue
            if is_w: r = s.window(a, c, q0, q1); sk += r[0]; li += r[1]; rim += r[2]; wins += [] if wreck and random.random() < .6 else r[3]; continue
            q = (i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j); under = 122 <= (q0 + q1) / 2 <= 238
            (fl if under else f).append(q)
            if cabin(a, c) and not under and not (wreck and random.random() < .3): fi.append(q[::-1])
    sk = [weld(raw(v, f))] + sk; sk = [weld(join(sk, 'sk'))]; low = [weld(raw(v, fl))]; li = [weld(raw(vi, fi))] + li
    dark = []; steel = []; paint = []; glass = []; lamps = []; white = []; letters = []; badge = []; floor = []; bins = []; glow = []; tyres = []; hubs = []; gear = []; grey = []; ribs = []; red = []; green = []
    # the pilots' windows: a dark frame with six panes in it
    pan = [((-18.72, 2.0), (-18.62, 33), (-17.58, 28.5), (-17.62, 1.8)), ((-18.58, 36), (-18.05, 67), (-17.2, 60), (-17.55, 31.5)), ((-17.98, 70), (-17.15, 80), (-16.55, 72), (-17.08, 62.5))]
    for sg in (1, -1):
        for a, e, g, d in pan: pane += [s.patch([(y, sg * q) for y, q in (a, e, g, d)], .022, (5, 6))]
        fr = [(-18.86, 0), (-18.72, 36), (-18.16, 70), (-17.05, 84), (-16.38, 73), (-17.0, 60), (-17.42, 29), (-17.46, 0)]
        dark += [s.patch([(y, sg * q) for y, q in c], .012, (5, 6)) for c in (((-18.86, 0), (-18.72, 35), (-17.42, 30), (-17.46, 0)), ((-18.72, 35), (-18.10, 69), (-17.05, 61), (-17.42, 30)), ((-18.10, 69), (-17.05, 83), (-16.38, 73), (-17.05, 61)))]
        dark += [s.patch([(y, sg * q) for y, q in c], .02, (2, 6)) for c in (((-20.30, 80), (-20.30, 82), (-19.6, 82), (-19.6, 80)),)]
    # doors: two open on -X (the leaf slides forward and stays out), two shut on +X
    for y0 in (-11, 10):
        if wreck and y0 > 0: continue
        dark += s.outline(y0, y0 + 2, 52.4, 111.5); steel += [s.patch(((y0 + 1.5, 78), (y0 + 1.5, 81), (y0 + 1.75, 81), (y0 + 1.75, 78)), .03, (1, 2))]
        glass_ = s.patch(((y0 + .86, 68), (y0 + .86, 76), (y0 + 1.14, 76), (y0 + 1.14, 68)), .02, (1, 3)); pane.append(glass_)
        # the frame of the hole
        for a, e, g, d in (((y0, -52.4), (y0, -111.5), None, None), ((y0 + 2, -52.4), (y0 + 2, -111.5), None, None)):
            v2 = []; N = 8
            for k in range(N + 1): q = a[1] + (e[1] - a[1]) * k / N; v2 += [s.P(a[0], q, .02), s.P(a[0], q, -.14)]
            m_ = raw(v2, [(k * 2, k * 2 + 1, k * 2 + 3, k * 2 + 2) for k in range(N)] + [(k * 2 + 2, k * 2 + 3, k * 2 + 1, k * 2) for k in range(N)]); steel.append(m_)
        steel += [tube([s.P(y0 + t, -52.4, -.05) for t in (0, 1, 2)], [.04] * 3, 6)]
        if not old and not wreck:
            for o_, fl_ in ((.26, True), (.12, False)): (white if fl_ else grey).append(s.patch(((y0 - 2.25, -52.4), (y0 - 2.25, -111.5), (y0 - .3, -111.5), (y0 - .3, -52.4)), o_, (4, 10), fl_))
            e = [s.P(y, q, o_) for y, q in [(y0 - 2.25, -52.4 - 59.1 * k / 8) for k in range(9)] + [(y0 - .3, -111.5 + 59.1 * k / 8) for k in range(9)] for o_ in (.12, .26)]; m = 18; ed = [(k * 2, k * 2 + 1, (k * 2 + 3) % 36, (k * 2 + 2) % 36) for k in range(m)]; grey.append(mesh("e", e, ed))
            pane.append(s.patch(((y0 - 1.42, -68), (y0 - 1.42, -76), (y0 - 1.14, -76), (y0 - 1.14, -68)), .275, (1, 3))); steel += [bar(s.P(y0 - .3, -80, .16), s.P(y0 + .02, -80, .0), .07), bar(s.P(y0 - .3, -95, .16), s.P(y0 + .02, -95, .0), .07)]
    # the paint: a wave that climbs up to the tail
    if not wreck:
        yy = [-19.6 + i * .35 for i in range(123)]; wave = lambda y: 104 - 90 / (1 + math.exp(-(y - 16.5) / 1.9)) + 2.5 * math.sin(y * .22)
        paint += s.band([y for y in yy if -16.3 < y < 22.8], lambda y: wave(y), lambda y: min(122, wave(y) + 5 + 26 / (1 + math.exp(-(y - 13) / 2.0)) + 40 / (1 + math.exp(-(y - 17.5) / 1.2))), .013) if old else s.band([y for y in yy if -16.3 < y < 22.8], lambda y: wave(y) + 7.5, lambda y: 122 + 50 / (1 + math.exp(-(y - 16) / 1.3)), .045)
        gold = s.band([y for y in yy if -16.3 < y < 22.8], lambda y: wave(y) + 4.2, lambda y: wave(y) + 6.4, .047); badge += gold
        for sg in (1, -1): letters.append(s.text("BANANA AIR", -3.4, 49, .95, sg, .03))
    # wings
    for sg in (1, -1):
        if wreck and sg > 0: continue
        st = [(sg * 1.2, -4.9, 7.6, 2.22, 2, .13), (sg * 2.1, -4.45, 7.1, 2.3, 2, .13), (sg * 4.2, -3.1, 5.5, 2.52, 1.5, .125), (sg * 6.4, -1.75, 4.25, 2.76, 1, .12), (sg * 11.5, 1.45, 3.0, 3.3, 0, .11), (sg * 16.2, 4.35, 1.85, 3.85, -1, .10), (sg * 16.8, 4.78, 1.65, 4.02, -1, .10), (sg * 17.15, 5.35, 1.35, 4.5, 0, .09), (sg * 17.45, 6.15, .85, 5.5, 0, .08), (sg * 17.62, 6.75, .5, 6.2, 0, .08)]
        w = wing(st[:7] if wreck else st, n=10); tips = part(w, "tips", lambda c, n: abs(c.x) > 17.05)
        le = lambda c: next((c.y - (a[1] + (e[1] - a[1]) * t)) / (a[2] + (e[2] - a[2]) * t) for a, e in zip(st, st[1:]) for t in [(abs(c.x) - abs(a[0])) / (abs(e[0]) - abs(a[0]))] if -.001 <= t <= 1.001)
        slat = part(w, "slat", lambda c, n: le(c) < .055 and abs(c.x) > 2.2); flap = part(w, "flap", lambda c, n: le(c) > .74 and abs(c.x) > 2.2)
        grey += [w]; steel += [slat, flap]; paint += [tips]
        for x, y, c, z in ((3.4, 2.0, 2.0, 2.42), (8.6, 2.2, 2.0, 2.93), (12.0, 3.4, 1.6, 3.28)): grey.append(loft([[(sg * x + r * .13 * math.cos(a), y + d_ * c, z - .16 + r * .2 * math.sin(a)) for a in [k / 10 * T for k in range(10)]] for d_, r in ((-.45, .05), (-.3, .7), (.1, 1), (.6, .7), (.95, .08))]))
        (red if sg > 0 else green).append(ball((sg * 16.75, 4.86, 4.03), (.09, .16, .06), sub=2))
        # the engine: a lip, a duct, a fan of 18 blades, and a hot end
        ex, ey, ez = sg * 5.9, -4.3, 1.62
        prof = lambda pts, seg=28: turn(lathe(pts, seg), (ex, ey, ez), "X", -90)  # (radius, along the plane)
        cow = loft([[(ex + r * math.cos(a), ey + y, ez + r * math.sin(a) * (1 if math.sin(a) > 0 else .97)) for a in [k / 28 * T for k in range(28)]] for r, y in ((1.02, .06), (1.12, .22), (1.2, .7), (1.22, 1.4), (1.16, 2.3), (1.02, 3.1), (.98, 3.1), (1.0, 2.6))], None, (False, False))
        lip = loft([[(ex + r * math.cos(a), ey + y, ez + r * math.sin(a)) for a in [k / 28 * T for k in range(28)]] for r, y in ((1.025, .065), (.975, 0), (.92, .03), (.88, .14), (.90, .3))], None, (False, False)); steel.append(lip)
        duct = loft([[(ex + r * math.cos(a), ey + y, ez + r * math.sin(a)) for a in [k / 28 * T for k in range(28)]] for r, y in ((.90, .3), (.95, .8), (.95, 1.1), (.3, 1.1))], None, (False, False)); core = loft([[(ex + r * math.cos(a), ey + y, ez + r * math.sin(a)) for a in [k / 24 * T for k in range(24)]] for r, y in ((.74, 2.2), (.7, 3.0), (.55, 3.75), (.5, 3.75), (.5, 3.4))], None, (False, True))
        cone = loft([[(ex + r * math.cos(a), ey + y, ez + r * math.sin(a)) for a in [k / 16 * T for k in range(16)]] for r, y in ((.36, 3.3), (.32, 3.8), (.03, 4.3))]); back = loft([[(ex + r * math.cos(a), ey + y, ez + r * math.sin(a)) for a in [k / 24 * T for k in range(24)]] for r, y in ((1.0, 2.6), (.7, 2.62))], None, (False, False))
        paint.append(cow) if not old else grey.append(cow); dark += [duct, back]; steel += [core, cone]
        spin = loft([[(ex + r * math.cos(a), ey + y, ez + r * math.sin(a)) for a in [k / 16 * T for k in range(16)]] for r, y in ((.02, .42), (.12, .47), (.22, .62), (.29, .85))]); dark.append(spin)
        letters.append(tube([(ex + r * math.cos(a), ey + y - .01, ez + r * math.sin(a)) for r, y, a in [(.05 + .2 * k / 10, .435 + .27 * (k / 10) ** 1.6, k * .5) for k in range(11)]], [.012 + .012 * k / 10 for k in range(11)], 5))
        bl = []
        for k in range(18):
            a = k / 18 * T; r0 = []
            for r, tw, ch in ((.27, 25, .11), (.6, 42, .15), (.92, 60, .19)):
                c0 = V((math.cos(a), 0, math.sin(a))); t0 = V((-math.sin(a), 0, math.cos(a))); d0 = t0 * math.sin(D(tw)) + V((0, 1, 0)) * math.cos(D(tw)); nn = c0.cross(d0) * .012; m0 = V((ex, ey + .72, ez)) + c0 * r; r0.append([m0 - d0 * ch, m0 + nn, m0 + d0 * ch, m0 - nn])
            bl.append(loft(r0))
        steel += bl
        grey += [loft([[(ex + x, y, z) for x, y, z in ((-w_, a, z0), (0, a - .25, z0), (w_, a, z0), (w_, c, z0), (0, c + .5, z0), (-w_, c, z0))] for w_, a, c, z0 in ((.09, -3.2, -.4, ez + 1.05), (.10, -2.0, .9, ez + 1.38))])]
        # the main wheels
        if not wreck:
            gx, gy = sg * 2.5, 1.9; gear += [cyl((gx, gy, .58), (gx, gy, 1.3), .10, seg=12), cyl((gx, gy, 1.25), (gx, gy, 2.5), .15, seg=12), cyl((gx - .5, gy, .58), (gx + .5, gy, .58), .07, seg=10), bar((gx, gy, 1.4), (gx - sg * 1.0, gy, 2.2), .09), bar((gx, gy + .15, .75), (gx, gy + .42, 1.05), .06), bar((gx, gy + .42, 1.05), (gx, gy + .15, 1.35), .06)]
            for d_ in (-.34, .34): a, c = wheel(gx + d_, gy, .58, .34); tyres.append(a); hubs.append(c)
            grey += [b((gx + sg * .42, gy, 1.75), (.05, 1.1, 1.2), (0, sg * 8, 0), .02)]
    # the belly between the wings
    grey.append(loft([[(w_ * math.copysign(abs(math.sin(a)) ** .7, math.sin(a)), y, zz + h * math.copysign(abs(math.cos(a)) ** .8, math.cos(a))) for a in [k / 24 * T for k in range(24)]] for y, w_, zz, h in ((-6.6, .5, 1.75, .1), (-5.4, 1.55, 1.95, .5), (-3.5, 2.12, 2.1, .72), (1.0, 2.2, 2.1, .76), (3.4, 1.9, 2.05, .62), (5.6, .7, 1.8, .16))][: 4 if wreck else 6]))
    if not wreck:
        ny = -15.2; gear += [cyl((0, ny, .4), (0, ny, 1.1), .08, seg=12), cyl((0, ny, 1.05), (0, ny - .1, 2.0), .12, seg=12), cyl((-.3, ny, .4), (.3, ny, .4), .05, seg=10), bar((0, ny, 1.2), (0, ny + .9, 1.9), .07)]
        for d_ in (-.22, .22): a, c = wheel(d_, ny, .4, .22); tyres.append(a); hubs.append(c)
        grey += [b((sg * .36, ny - .1, 1.45), (.04, 1.3, .6), (0, sg * 6, 0), .02) for sg in (-1, 1)]; lamps += [cyl((sg * .16, ny - .14, 1.25), (sg * .16, ny - .2, 1.25), .08, seg=14) for sg in (-1, 1)]
        # the tail
        fin = wing([(4.9, 12.6, 9.2, 0, 0, .05), (5.55, 13.9, 7.7, 0, 0, .07), (6.1, 15.5, 6.0, 0, 0, .09), (6.8, 16.2, 5.15, 0, 0, .10), (9.2, 18.3, 3.9, 0, 0, .10), (11.4, 20.2, 2.75, 0, 0, .10), (11.75, 20.7, 2.1, 0, 0, .06)], camber=0, up=True); paint += [fin]
        for sg in (1, -1):
            sb = wing([(sg * .5, 18.3, 3.3, 4.75, 0, .10), (sg * 3.4, 20.0, 2.35, 5.05, 0, .10), (sg * 6.3, 21.7, 1.45, 5.35, 0, .09), (sg * 6.5, 22.0, 1.0, 5.38, 0, .05)], camber=0); grey.append(sb)
            white.append(turn(cyl((0, 0, -.006), (0, 0, .006), .98, seg=36), (sg * .232, 20.0, 8.35), "Y", 90)); badge.append(banana((sg * .244, 20.0, 8.35), .62, sg))
        dark += [loft([[(r * math.cos(a), y, 4.83 + r * 1.05 * math.sin(a)) for a in [k / 14 * T for k in range(14)]] for r, y in ((.27, 23.0), (.21, 23.25), (.16, 23.25), (.15, 22.9))], None, (False, True))]
        red.append(ball((0, .5, 5.7), (.09, .09, .1), sub=2)); dark += [loft([[(x * .03, -8 + yo + y * .16, 5.62 + h) for x, y in ((0, -1), (1, 0), (0, 1), (-1, 0))] for h, yo in ((0, 0), (.32, .16))])]
    # inside: a floor, lockers over the seats, two walls
    y1 = 3.0 if wreck else 12.0; fw = 1.88
    floor += [slab(-fw, fw, -15.05, y1, 2.72, 2.85)]
    if wreck:
        for i in range(24):
            y = -15 + i * .8
            ribs.append(tube([s.P(y, 122 + 23.6 * k, -.09) for k in range(11)] + [s.P(y, 358, -.09)], [.045] * 12, 4)) if i % 2 == 0 else None
        for q in (30, 90, 270, 330): ribs.append(tube([s.P(y, q, -.09) for y in (-14, -8, -2, 3.6 + (q % 7) * .2)], [.035] * 4, 4))
    for sg in (1, -1):
        for a, c in ((-14.9, -11.2), (-8.8, 9.8)):
            if wreck: c = min(c, -2.6)
            if wreck and sg > 0 and a > -10: continue
            bins.append(loft([[(sg * x, y, z) for x, z in ((1.61, 4.63), (1.18, 4.66), (.98, 4.80), (.94, 5.02), (.98, 5.14), (1.06, 5.20))] for y in (a, c)]))
            k = int((c - a) / 1.55); dark += [b((sg * .955, a + (i + 1) * (c - a) / (k + 1), 4.93), (.012, .012, .36)) for i in range(k)]
        if not old and not wreck: glow += [b((sg * .82, -1.5, 5.36), (.10, 26.4, .03))]
    bulk = []
    def wall_at(y, r, t):  # a round wall across, with a door frame painted on it
        ring_ = [s.P(y, q, -r) for q in range(0, 360, 12)]; o = raw([(p.x, y - t, max(p.z, 2.8)) for p in ring_] + [(p.x, y + t, max(p.z, 2.8)) for p in ring_], [tuple(range(30))[::-1], tuple(range(30, 60))] + [(k, (k + 1) % 30, 30 + (k + 1) % 30, 30 + k) for k in range(30)]); return weld(o)
    bulk.append(wall_at(-14.95, .1, .05)); grey += [b((0, -14.86, 3.86), (.82, .06, 1.96), bevel=.02)]; steel += [ball((.3, -14.81, 3.8), .035, sub=1)]; dark += [cyl((0, -14.83, 4.45), (0, -14.82, 4.45), .03, seg=10)]
    if not wreck:
        bulk.append(wall_at(12.05, .1, .05)); grey += [b((sg * .95, 11.96, 3.8), (.7, .06, 1.86), bevel=.02) for sg in (-1, 1)]; steel += [b((sg * .72, 11.92, 3.8), (.05, .04, .16), bevel=.01) for sg in (-1, 1)]
        green += [b((sg * .95, 11.95, 4.88), (.34, .03, .12)) for sg in (-1, 1)]
    P = {"PaintWhite_Skin": sk + white, "Zinc_Belly": low + grey, "Paint_Livery": paint, "Pane_Windows": pane, "Glass_Windows": wins, "Black_Dark": dark, "Steel_Bright": steel + gear, "PaintBlue_Letters": letters, "Yellow_Badge": badge, "White_Lining": li + bins + bulk, "Grey_Rims": rim, "Carpet_Floor": floor, "Light_Strips": glow, "Rubber_Tyres": tyres, "Metal_Hubs": hubs, "HeadLight_Lamps": lamps, "NeonRed_Lamps": red, "NeonGreen_Lamps": green, "Rust_Ribs": ribs}
    if old or wreck:
        to = {"PaintWhite_Skin": "Zinc_Skin", "Zinc_Belly": "RustMetal_Belly", "Paint_Livery": "RustPaint_Livery", "PaintBlue_Letters": "Slate_Letters", "Yellow_Badge": "RustPaint_Badge", "White_Lining": "Tin_Lining", "Carpet_Floor": "Rust_Floor", "NeonRed_Lamps": "Oxblood_Lamps", "NeonGreen_Lamps": "Moss_Lamps", "HeadLight_Lamps": "Grey_Lamps"}
        P = {to.get(k, k): v for k, v in P.items()}
    finish(name, P, {k: s for k in P if k.endswith('_Skin') or k.endswith('_Belly')}, dist=1.6, ao=.45)
def JetLiner(): Liner()
def JetOld(): Liner("JetOld", old=True)
def JetWreck(): Liner("JetWreck", wreck=True)
def JetSeats():
    """Two seats side by side, 1.14 m, facing the nose."""
    reset(); cl = []; gr = []; st = []; wh = []; dk = []
    for x in (-.28, .28):
        cl += [box((x, .02, .43), (.50, .50, .15), (4, 0, 0), .05, 1), loft([[(x + sx * w, y0 + d, z) for sx, d in ((-1, -.03), (-.6, -.055), (.6, -.055), (1, -.03), (1, .05), (-1, .05))] for z, w, y0 in ((.46, .23, .24), (.62, .245, .262), (.95, .24, .315), (1.12, .22, .345), (1.18, .19, .355))])]
        wh += [box((x, .305, 1.10), (.34, .05, .19), (-9, 0, 0), .02, 1)]; gr += [box((x, .335, .80), (.40, .03, .27), (-9, 0, 0), .01, 1), box((x, .30, .55), (.40, .03, .2), (-9, 0, 0), .01, 1)]; dk += [b((x, .352, .925), (.05, .02, .03))]
        st += [b((x - .06, -.10, .515), (.05, .16, .012), (0, 0, 12)), b((x + .06, -.10, .515), (.05, .16, .012), (0, 0, -12)), b((x, -.17, .52), (.05, .04, .02), bevel=.005)]
    gr += [box((x, .06, .63), (.055, .40, .05), bevel=.015, seg=1) for x in (-.555, 0, .555)] + [b((x, .15, .50), (.04, .10, .24)) for x in (-.555, 0, .555)]
    st += [bar((x, -.12, .36), (x, -.18, 0), .04) for x in (-.38, .38)] + [bar((x, .18, .36), (x, .24, 0), .04) for x in (-.38, .38)] + [bar((x, -.2, .02), (x, .28, .02), .05, .03) for x in (-.38, .38)] + [bar((-.5, y, .355), (.5, y, .355), .045) for y in (-.12, .18)]
    out("JetSeats", {"Bedding_Cloth": cl, "Grey_Plastic": gr, "Steel_Frame": st, "White_Cloths": wh, "Black_Latches": dk}, dist=.3)

def finish(name, parts, skins, pivots=None, dist=1.2, ao=.45):
    """Like out(), but a fuselage is shaded as the round thing it is, whatever is cut out of it. skins: part -> Skin."""
    objs = []; light = {}
    for k, v in parts.items():
        v = flat([v])
        if v: objs.append(crisp(join(v, k), 32))
    for o in objs:
        if o.name not in skins: continue
        s = skins[o.name]; ns = []
        for v in o.data.vertices:
            y = v.co.y; top, bot, mid, w = s.at(y); h = top - mid if v.co.z > mid else mid - bot; e = math.hypot(v.co.x / w, (v.co.z - mid) / h) if min(w, h) > .2 else 0
            if abs(e - 1) * min(w, h) > .012: ns.append((0, 0, 0)); continue
            q = math.degrees(math.atan2(v.co.x / w, (v.co.z - mid) / h)); a, c = s.P(y - .04, q), s.P(y + .04, q); t = s.P(y, q + 2) - s.P(y, q - 2); n = t.cross(c - a); ns.append(tuple(n.normalized()))
        o.data.normals_split_custom_set_from_vertices(ns)
        if o.name.endswith('Skin'): light[o.name] = {i for i, x in enumerate(ns) if x != (0, 0, 0)}
    for o in objs:
        if pivots and o.name in pivots: pivot(o, pivots[o.name])
    shade(objs, {}, ao=ao, dist=dist, rays=24, ground=True)
    for o in objs:  # no dirty rings round the windows
        if o.name not in light: continue
        c = o.data.color_attributes[0]
        for l in o.data.loops:
            if l.vertex_index in light[o.name]: k = c.data[l.index].color_srgb; m = max(k[0], k[1], k[2], .01); c.data[l.index].color_srgb = tuple(x * max(m, .93) / m for x in k[:3]) + (1,)
    export(name, objs)

def Airliner():
    """Banana Air, the plane between the islands: 16 m, twin propellers (Black_PropL, Black_PropR turn), eight seats, a door on the left, and up front a place to fly it from.
    Measured in Rides.cs: wheels at (+-1.3, .6) and (0, -5.4), radius .32; the stick at (0, -6.36, 1.7)."""
    reset(); s = Skin([(-7.75, 1.46, 1.34, 1.40, .05), (-7.65, 1.62, 1.16, 1.40, .25), (-7.3, 1.84, .88, 1.41, .55), (-6.9, 2.08, .64, 1.45, .84), (-6.4, 2.52, .46, 1.52, 1.07), (-5.9, 2.84, .36, 1.57, 1.21), (-5.2, 2.93, .31, 1.61, 1.30), (-4.4, 2.94, .30, 1.62, 1.32),
              (3.2, 2.94, .30, 1.62, 1.32), (4.6, 2.93, .52, 1.74, 1.16), (6.2, 2.86, 1.25, 2.06, .70), (7.4, 2.76, 1.92, 2.34, .33), (8.1, 2.68, 2.3, 2.49, .10)])
    ys = [-7.75, -7.72, -7.65, -7.5, -7.3, -7.1, -6.9, -6.7, -6.4, -6.15, -5.9, -5.55, -5.35, -4.9, -4.4, -3.5] + [-3.5 + i * 6.7 / 8 for i in range(1, 9)] + [3.7, 4.2, 4.7, 5.2, 5.7, 6.2, 6.7, 7.2, 7.7, 8.1]
    qh = [0, 10, 20, 30, 40, 46, 58, 70, 82, 94, 104, 117, 130, 143, 156, 168, 180]; qs = qh + [360 - q for q in qh[-2:0:-1]]; n = len(qs); Q = lambda j: qs[j] if j < n else 360; mid = lambda q: q if q <= 180 else 360 - q
    v = []; vi = []; f = []; fb = []; fi = []; sk = []; li = []; rim = []; pane = []; wins = []
    for y in ys:
        for j in range(n): v.append(s.P(y, Q(j))); vi.append(s.P(y, Q(j), -.07))
    for i in range(len(ys) - 1):
        a, c = ys[i], ys[i + 1]
        for j in range(n):
            q0, q1 = Q(j), Q(j + 1); m = mid((q0 + q1) / 2)
            if a == -4.4 and 58 < q0 + .1 and q1 < 143.1 and q0 < 180: continue                                       # the door
            if -6.95 < a and c < -5.85 and m < 40 or -6.45 < a and c < -5.3 and 46 < m < 82: continue               # the pilot's windows
            if a >= -3.51 and c < 3.21 and (abs(q0 - 58) < .1 or abs(q0 - 70) < .1 or abs(q1 - 302) < .1 or abs(q1 - 290) < .1):
                if abs(q0 - 58) < .1 or abs(q1 - 302) < .1:
                    r = s.window(a, c, *((58, 82) if q0 < 180 else (278, 302)), size=(.20, .215), depth=.07); sk += r[0]; li += r[1]; rim += r[2]; wins += r[3]
                continue
            q = (i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j); (fb if m > 117 else f).append(q)
            if a > -7.35 and c < 3.75: fi.append(q[::-1])
    sk = [weld(join([raw(v, f)] + sk, "sk"))]; low = [weld(raw(v, fb))]; li = [weld(raw(vi, fi))] + li
    bars = []; dark = []; steel = []; letters = []; badge = []; paint = []; white = []; grey = []; lamps = []; red = []; green = []
    for sg in (1, -1):
        for y0, y1, q0, q1 in ((-6.9, -5.9, 0, 40), (-6.4, -5.35, 46, 82)):
            pane.append(s.patch(((y0, sg * q0), (y0, sg * q1), (y1, sg * q1), (y1, sg * q0)), -.02, (5, 6)))
            for a, c in (((y0, q0), (y0, q1)), ((y0, q1), (y1, q1)), ((y1, q1), (y1, q0)), ((y1, q0), (y0, q0))):
                if a[1] == c[1] == 0 and sg < 0: continue
                bars.append(tube([s.P(a[0] + (c[0] - a[0]) * t / 4, sg * (a[1] + (c[1] - a[1]) * t / 4), -.012) for t in range(5)], [.034] * 5, 6))
    # the door: a frame round the hole, the leaf folded down into steps
    for y in (-4.4, -3.5):
        w = []; N = 8
        for k in range(N + 1): q = 58 + 85 * k / N; w += [s.P(y, q, .012), s.P(y, q, -.085)]
        steel.append(raw(w, [(k * 2, k * 2 + 1, k * 2 + 3, k * 2 + 2) for k in range(N)] + [(k * 2 + 2, k * 2 + 3, k * 2 + 1, k * 2) for k in range(N)]))
    steel.append(tube([s.P(y, 58, -.03) for y in (-4.4, -3.95, -3.5)], [.03] * 3, 6))
    leaf = loft([[(1.18 + x, y, .80 + z) for x, z in ((0, .02), (1.42, -.72), (1.46, -.66), (.05, .10))] for y in (-4.36, -3.54)]); white.append(leaf)
    grey += [b((1.44 + i * .30, -3.95, .74 - i * .155), (.27, .74, .035), bevel=.01) for i in range(4)]
    for sg in (-1, 1): steel += [tube([(1.30, -3.95 + sg * .40, .82), (1.34, -3.95 + sg * .43, 1.42), (2.50, -3.95 + sg * .43, .80), (2.62, -3.95 + sg * .40, .08)], [.016] * 4, 6)]
    # the paint: yellow below, a blue line, letters over the windows
    yy = [-7.3 + i * .15 for i in range(103)]; wave = lambda y: 104 - 84 / (1 + math.exp(-(y - 5.6) / .62))
    paint += s.band([y for y in yy if -7.31 < y < -4.41], lambda y: 108, lambda y: 119, .012) + s.band([y for y in yy if -3.5 < y < 7.9], lambda y: wave(y) + 4, lambda y: 119 + 58 / (1 + math.exp(-(y - 5.5) / .5)), .02)
    badge += s.band([y for y in yy if -7.31 < y < -4.41], lambda y: 104, lambda y: 107, .013) + s.band([y for y in yy if -3.5 < y < 7.9], lambda y: wave(y), lambda y: wave(y) + 3, .021)
    for sg in (1, -1): letters.append(s.text("BANANA AIR", -.3, 41, .52, sg, .02))
    # wings on top, straight in the middle and thinner towards the ends
    props = {}
    for sg in (1, -1):
        st = [(sg * .0, -1.75, 2.5, 2.98, 2, .13), (sg * 3.0, -1.72, 2.42, 3.0, 2, .13), (sg * 6.6, -1.42, 1.72, 3.12, 1, .12), (sg * 8.0, -1.28, 1.36, 3.18, 0, .11), (sg * 8.32, -1.12, 1.0, 3.22, 0, .10), (sg * 8.44, -.85, .5, 3.26, 0, .08)]
        w = wing(st, n=9); X = lambda c: abs(c.x); le = lambda c: next(((c.y - (a[1] + (e[1] - a[1]) * t)) / (a[2] + (e[2] - a[2]) * t) for a, e in zip(st, st[1:]) for t in [(X(c) - abs(a[0])) / (abs(e[0]) - abs(a[0]))] if -.001 <= t <= 1.001), .5)
        tip = part(w, "tip", lambda c, n: X(c) > 6.7); boot = part(w, "boot", lambda c, n: le(c) < .06 and X(c) > 1.3); flap = part(w, "flap", lambda c, n: le(c) > .74 and X(c) > 1.3)
        paint += [w]; white += [tip]; dark += [boot]; grey += [flap]; (red if sg > 0 else green).append(ball((sg * 8.43, -.75, 3.25), (.05, .1, .04), sub=2))
        for x, y, c, z in ((1.9, .5, .8, 2.86), (4.6, .45, .7, 2.94), (6.4, .4, .6, 3.02)): grey.append(loft([[(sg * x + r * .05 * math.cos(a), y + d_ * c, z - .04 + r * .09 * math.sin(a)) for a in [k / 8 * T for k in range(8)]] for d_, r in ((-.6, .1), (-.2, 1), (.4, .8), (.9, .1))]))
        # an engine under each: a chin that breathes, a pipe, five blades and a spinner
        cx, cy, cz = sg * 2.9, -1.6, 2.72
        ov = lambda y, w_, h, dz=0, n_=22: [(cx + w_ * math.cos(a), y, cz + dz + h * math.sin(a)) for a in [k / n_ * T for k in range(n_)]]
        nac = loft([ov(cy - .93, .20, .22), ov(cy - .90, .27, .30), ov(cy - .55, .36, .44, -.03), ov(cy + .1, .40, .50, -.03), ov(cy + 1.0, .38, .44, .0), ov(cy + 1.9, .25, .28, .10), ov(cy + 2.7, .05, .07, .2)]); white.append(nac)
        chin = loft([[(cx + .20 * math.cos(a) * k, y, cz - .37 + .10 * math.sin(a) * k) for a in [i / 16 * T for i in range(16)]] for y, k in ((cy - .86, .82), (cy - .88, 1), (cy - .6, 1.12), (cy - .1, .9))], None, (False, True)); white.append(chin); dark.append(loft([[(cx + .165 * math.cos(a), y, cz - .37 + .082 * math.sin(a)) for a in [i / 16 * T for i in range(16)]] for y in (cy - .87, cy - .7)]))
        steel.append(tube([(cx + sg * .28, cy + .35, cz - .18), (cx + sg * .44, cy + .62, cz - .22), (cx + sg * .47, cy + 1.0, cz - .22)], [.09, .095, .09], 10)); dark.append(cyl((cx + sg * .47, cy + 1.0, cz - .22), (cx + sg * .47, cy + 1.10, cz - .22), .075, seg=12))
        badge.append(loft([ov(cy - .915, .262, .292, 0), ov(cy - .80, .312, .352, -.008)], None, (False, False)))
        bl = []; tips = []
        for k in range(5):
            a = k / 5 * T; rr = []
            for r, tw, ch in ((.10, 20, .05), (.22, 32, .085), (.5, 48, .115), (.85, 62, .105), (1.05, 68, .06)):
                c0 = V((math.cos(a), 0, math.sin(a))); t0 = V((-math.sin(a), 0, math.cos(a))); d0 = t0 * math.sin(D(tw)) + V((0, 1, 0)) * math.cos(D(tw)); nn = c0.cross(d0) * .014; m0 = V((cx, cy - 1.03, cz)) + c0 * r; rr.append([m0 - d0 * ch, m0 - d0 * ch * .3 + nn, m0 + d0 * ch, m0 - d0 * ch * .3 - nn])
            bl.append(loft(rr))
        spin = loft([[(cx + r * math.cos(a), cy + y, cz + r * math.sin(a)) for a in [k / 18 * T for k in range(18)]] for r, y in ((.015, -1.36), (.08, -1.32), (.15, -1.20), (.195, -1.04), (.20, -.945))])
        props["Black_Prop" + ("L" if sg > 0 else "R")] = (bl, (cx, cy - 1.03, cz)); steel.append(spin)
        steel += [bar((sg * 1.12, -.55, 1.05), (sg * 3.3, -.55, 2.86), .05, .20)]
        # the wheels under the belly in their fairings
        white.append(loft([[(sg * (1.0 + .30 * w_ * math.cos(a)), y, .78 + .30 * w_ * math.sin(a)) for a in [k / 14 * T for k in range(14)]] for y, w_ in ((-1.0, .1), (-.6, .8), (.3, 1.1), (1.3, .95), (2.2, .1))]))
        grey += [bar((sg * 1.12, .6, .72), (sg * 1.24, .6, .34), .10), cyl((sg * 1.18, .6, .32), (sg * 1.42, .6, .32), .045, seg=10)]
    tyres = []; hubs = []
    for x, y, r, w in ((1.3, .6, .32, .20), (-1.3, .6, .32, .20), (0, -5.4, .32, .16)): a, c = wheel(x, y, r, w); tyres.append(a); hubs.append(c)
    grey += [cyl((0, -5.4, .62), (0, -5.36, .42), .06, seg=10)] + [bar((sg * .115, -5.4, .62), (sg * .115, -5.4, .32), .04, .07) for sg in (-1, 1)] + [cyl((-.12, -5.4, .32), (.12, -5.4, .32), .03, seg=8), b((0, -5.4, .62), (.28, .1, .06), bevel=.01)]; lamps += [cyl((0, -5.48, .56), (0, -5.52, .56), .06, seg=14)]
    # the tail: a T
    fin = wing([(2.6, 3.9, 4.1, 0, 0, .04), (3.0, 4.8, 3.1, 0, 0, .06), (3.35, 5.4, 2.35, 0, 0, .10), (5.2, 6.65, 1.65, 0, 0, .10), (5.42, 6.8, 1.45, 0, 0, .09)], camber=0, up=True); paint.append(fin)
    for sg in (1, -1):
        sb = wing([(0, 6.7, 1.45, 5.45, 0, .10), (sg * 2.5, 7.05, 1.0, 5.5, 0, .10), (sg * 2.75, 7.25, .65, 5.51, 0, .08)], camber=0); el = part(sb, "el", lambda c, n: c.y > 7.72); white.append(sb); grey.append(el)
        white.append(turn(cyl((0, 0, -.004), (0, 0, .004), .48, seg=30), (sg * .112, 6.95, 4.15), "Y", 90)); badge.append(banana((sg * .12, 6.95, 4.15), .30, sg))
    red.append(ball((0, 1.6, 3.24), (.05, .05, .06), sub=2)); dark += [bar((0, -2.6, 2.9), (0, -2.52, 3.2), .02, .10)]
    # inside: what the hands and seats in Rides.cs are measured on
    disc_ = lambda y, z, r, hole: Bulkhead(y, z, r, hole)
    floor = [slab(-.60, .60, -6.85, -5.5, .8, .88), slab(-1.08, 1.08, -5.6, 3.6, .8, .88)]; bulk = [disc_(3.6, 1.70, 1.17, 0), disc_(-5.5, 1.60, 1.17, .36)]
    seats = []; heads = []; plast = []
    for i in range(4):
        for sg in (-1, 1):
            y = -1.9 + i * 1.35; seats += [box((sg * .72, y, 1.19), (.58, .56, .16), (3, 0, 0), .05, 3), loft([[(sg * .72 + sx * w_, y + d + e, z) for sx, d in ((-1, -.03), (-.6, -.06), (.6, -.06), (1, -.03), (1, .05), (-1, .05))] for z, w_, e in ((1.24, .26, .27), (1.45, .285, .30), (1.85, .27, .36), (2.02, .22, .385))])]
            heads += [box((sg * .72, y + .305, 1.93), (.38, .05, .17), (-9, 0, 0), .02, 2)]; plast += [box((sg * .72 + e, y + .02, 1.40), (.05, .42, .045), bevel=.015) for e in (-.31, .31)] + [b((sg * .72, y + .02, .99), (.12, .40, .24)), box((sg * .72, y + .385, 1.62), (.42, .03, .26), (-9, 0, 0), .01, 1)]
    bins = [loft([[(sg * x, y, z) for x, z in ((1.02, 2.27), (.74, 2.30), (.62, 2.40), (.62, 2.56), (.72, 2.62))] for y in (-3.3, 3.5)]) for sg in (1, -1)]; glow = [b((0, .1, 2.845), (.16, 6.4, .02))]
    chair = [box((0, -5.78, 1.32), (.54, .5, .14), bevel=.05), box((0, -5.53, 1.72), (.52, .12, .72), (-8, 0, 0), .05)]
    dash = [box((0, -6.90, 1.50), (.98, .34, .40), (-14, 0, 0), .05), box((0, -6.80, 1.72), (1.06, .40, .045), (-6, 0, 0), .02), box((0, -5.78, 1.06), (.3, .3, .4), bevel=.02)]
    dials = [cyl((x, -6.715 + (z - 1.5) * .25, z), (x, -6.695 + (z - 1.5) * .25, z + .005), .062, seg=16) for x in (-.36, -.21, .21, .36) for z in (1.42, 1.58)] + [b((0, -6.705, 1.51), (.2, .02, .2), (-14, 0, 0))]
    needles = [b((x, -6.688 + (z - 1.5) * .25, z + .02), (.008, .004, .06), (0, 40 * (x + z), 0)) for x in (-.36, -.21, .21, .36) for z in (1.42, 1.58)]
    stick = [cyl((0, -6.42, .9), (0, -6.38, 1.62), .028, .022, seg=10), tube([(-.17, -6.34, 1.86), (-.17, -6.34, 1.72), (-.10, -6.36, 1.66), (.10, -6.36, 1.66), (.17, -6.34, 1.72), (.17, -6.34, 1.86)], [.024] * 6, 8), box((0, -6.36, 1.665), (.12, .05, .08), bevel=.015)]
    P = {"Glass_Cockpit": pane, "Gunmetal_Bars": bars, "Leather_Chair": chair, "Black_Dash": dash + dark, "White_Dials": dials, "Red_Needles": needles, "PaintWhite_Skin": sk + white, "PaintYellow_Wings": low + paint, "PaintBlue_Letters": letters + badge, "Glass_Windows": wins, "White_Lining": li + bins + bulk, "Grey_Metal": rim + grey + plast, "Steel_Bright": steel, "Carpet_Floor": floor, "Couch_Seats": seats, "PaintWhite_Heads": heads, "Light_Strip": glow, "Rubber_Wheels": tyres, "Metal_Hubs": hubs, "HeadLight_Lamp": lamps, "NeonRed_Lamps": red, "NeonGreen_Lamp": green, "Black_Stick": stick}; piv = {"Black_Stick": (0, -6.42, 1.2)}
    for k, (p, c) in props.items(): P[k] = p; piv[k] = c
    finish("Airliner", P, {"PaintWhite_Skin": s, "PaintYellow_Wings": s}, piv, dist=1.2)
def Bulkhead(y, z, r, hole):
    """A round wall across, with a way through (hole = half as wide)."""
    vs = []; f = []; xs = sorted({r * math.sin(i / 16 * math.pi - math.pi / 2) for i in range(17)} | ({-hole, hole} if hole else set()))
    for a, c in zip(xs, xs[1:]):
        za, zc = math.sqrt(max(0, r * r - a * a)), math.sqrt(max(0, r * r - c * c)); lo = .68 if hole and abs((a + c) / 2) < hole else None; k = len(vs)
        vs += [(a, y, max(.82, z - za) if lo is None else z + lo), (c, y, max(.82, z - zc) if lo is None else z + lo), (c, y, z + zc), (a, y, z + za)]; f.append((k, k + 1, k + 2, k + 3))
    o = mesh("d", vs, f); m = o.modifiers.new("t", "SOLIDIFY"); m.thickness = .05; _only(o); bpy.ops.object.modifier_apply(modifier="t"); return o

ALL = [JetLiner, JetOld, JetWreck, JetSeats, Airliner]
if __name__ == "__main__":
    want = sys.argv[1:]
    for f in ALL:
        if not want or f.__name__ in want: f()

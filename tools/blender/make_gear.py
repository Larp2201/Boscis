"""Things you wear: football boots, skis, shirts, the roadman bundle. Run: python3 tools/blender/make_gear.py [Name ...]   (pip install bpy)

Boot and Ski take the place of a hand (RIGHT one, origin = palm, forward = -Y, the sole at z -.05): Avatar/Gear.cs mirrors them for the left.
Jackets have the monkey's own origin (its eyes); hats that of the hats, masks that of the masks (make_props.py).
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_props import *
from make_props import _cut, _shell, _mask
from kit import _only


def words(text, size, at, rot=(90, 0, 0), deep=.0012, wrap=None, bold=0):
    """Raised letters. wrap = (radius x, radius y, centre y): bent round a body."""
    bpy.ops.object.text_add(location=(0, 0, 0)); o = bpy.context.active_object
    o.data.body = text; o.data.size = size; o.data.align_x = "CENTER"; o.data.align_y = "CENTER"; o.data.extrude = deep; o.data.resolution_u = 1; o.data.offset = bold * size
    bpy.ops.object.convert(target="MESH"); o = bpy.context.active_object
    o.rotation_euler = [math.radians(a) for a in rot]; o.location = at; _only(o); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return o


def Boot():
    """A football boot: low, studs, laces, three stripes nobody owns."""
    reset(); S = -.046
    def ring_(y, w, lo, hi, x=0): # a slice: flat sole, round top
        out = []
        for k in range(20):
            a = k * 2 * math.pi / 20; c, s = math.cos(a), math.sin(a)
            z = (lo + hi) / 2 + (hi - lo) / 2 * (math.copysign(abs(s) ** (.55 if s < 0 else .95), s)); out.append((x + w * math.copysign(abs(c) ** .8, c), y, z))
        return out
    up = loft([ring_(.066, .012, S + .010, S + .050), ring_(.062, .026, S + .004, S + .068), ring_(.045, .034, S + .002, S + .084), ring_(.015, .035, S, S + .084), ring_(-.018, .036, S, S + .070, .001), ring_(-.055, .041, S, S + .058, .003),
               ring_(-.095, .045, S, S + .048, .004), ring_(-.130, .041, S + .001, S + .040, .002), ring_(-.155, .029, S + .003, S + .031, -.001), ring_(-.168, .012, S + .007, S + .022, -.003)])
    sole = loft([[(x * 1.06, y, S - .007 if z < S + .012 else S + .008) for x, y, z in ring_(y0, w, S, S + .05, x0)] for y0, w, x0 in ((.064, .022, 0), (.045, .033, 0), (.0, .034, 0), (-.05, .040, .003), (-.095, .045, .004), (-.135, .040, .002), (-.160, .024, -.001))])
    studs = [cone((x, y, S - .005), (x, y, S - .019), .0085) for x, y in ((.022, .045), (-.020, .045), (.030, -.05), (-.022, -.05), (.036, -.09), (-.030, -.09), (.022, -.135), (-.022, -.135))]
    sock = lathe([(.030, S + .070), (.034, S + .078), (.033, S + .110), (.031, S + .128), (.024, S + .128)], 20)
    for v in sock.data.vertices: v.co.y = v.co.y * 1.25 + .024
    laces = [tube([(-.017, y, z), (0, y - .002, z + .0055), (.019, y, z)], [.0026] * 3, 6) for y, z in ((-.022, S + .070), (-.034, S + .066), (-.046, S + .062), (-.058, S + .0585))]
    flash = [box((s * .0405, -.052 + k * .018, S + .026), (.004, .0075, .036), (24, 0, s * 4), .001) for s in (1, -1) for k in range(3)]
    done("Boot", [join([up], "Paint_Boot"), join([sole] + studs, "Black_Sole"), join([sock], "White_Sock"), join(laces, "White_Laces"), join(flash, "White_Flash")], ao=.4, dist=.05, sharp=False)


def Ski():
    """A short ski with a binding and a boot on it."""
    reset(); S = -.052; n = 26; L0, L1 = .50, -.92; prof = []
    for k in range(n + 1):
        t = k / n; y = L0 + (L1 - L0) * t
        w = .038 + .016 * (2 * t - 1) ** 2; w *= min(1, .35 + 9 * t) * min(1, max(.10, (1 - t) * 11)); lift = .17 * max(0, (t - .80) / .20) ** 2 + .025 * max(0, (.06 - t) / .06) ** 2
        prof.append((y, w, S + lift))
    def bar(a, b, shrink): return loft([[(-w * shrink, y, z + b), (w * shrink, y, z + b), (w * shrink, y, z + a), (-w * shrink, y, z + a)] for y, w, z in prof])
    base, top = bar(-.004, .008, 1), bar(.0075, .0098, .90)
    zig = [box((x, y, S + .0115), (.012, .10, .002), (0, 0, r), 0) for x, y, r in ((.014, -.30, 28), (-.014, -.38, -28), (.014, -.46, 28), (-.014, -.54, -28), (.012, .24, 28), (-.012, .32, -28))]
    boot = loft([oval(.075, .030, .040, S + .058, sq=3), oval(.055, .037, .052, S + .066, sq=3), oval(.0, .038, .055, S + .070, sq=3), oval(-.045, .040, .038, S + .052, sq=3), oval(-.085, .037, .030, S + .044, sq=3), oval(-.105, .026, .020, S + .036, sq=3)])
    shaft = lathe([(.030, S + .09), (.040, S + .10), (.041, S + .15), (.043, S + .158), (.034, S + .160)], 20)
    for v in shaft.data.vertices: v.co.y = v.co.y * 1.15 + .025 - (v.co.z - S - .09) * .25
    clips = [box((0, y, z), (.088, .012, .012), (r, 0, 0), .003) for y, z, r in ((-.030, S + .094, -20), (-.012, S + .118, -20), (-.018, S + .142, -10))]
    bind = [box((0, -.118, S + .026), (.056, .040, .030), bevel=.006), box((0, .096, S + .030), (.060, .044, .040), bevel=.006), box((0, -.01, S + .014), (.058, .26, .010), bevel=.003)]
    done("Ski", [join([base], "Black_Base"), join([top], "Paint_Ski"), join(zig, "Yellow_Zigzag"), join([boot, shaft], "White_Boot"), join(clips, "Black_Clips"), join(bind, "Metal_Binding")], ao=.4, dist=.06, sharp=True)


def Football():
    """White with twelve black patches, and the seams between them."""
    reset(); R = .22; g = (1 + 5 ** .5) / 2; I = [V(p).normalized() for s in (1, -1) for t in (1, -1) for p in ((0, s, t * g), (s, t * g, 0), (t * g, 0, s))]
    near = lambda a, b: a.dot(b) > .4 and a.dot(b) < .99
    five = [[(v * 2 + w) / 3 for w in I if near(v, w)] for v in I]
    six = [[(p * 2 + q) / 3 for p in t for q in t if p is not q] for t in [(I[i], I[j], I[k]) for i in range(12) for j in range(i) for k in range(j)] if near(t[0], t[1]) and near(t[1], t[2]) and near(t[0], t[2])]
    def panels(faces, name, rows=3):
        bm = bmesh.new()
        for f in faces:
            m = sum(f, V((0, 0, 0))) / len(f); n = m.normalized(); u = (f[0] - m).normalized(); w = n.cross(u); f = sorted(f, key=lambda p: math.atan2((p - m).dot(w), (p - m).dot(u)))
            rim = [f[i].lerp(f[(i + 1) % len(f)], k / 3) for i in range(len(f)) for k in range(3)]; N = len(rim)
            L = [[bm.verts.new((m + (p - m) * q).normalized() * R * (1 if q < .97 else .985)) for p in rim] for q in (.985, .93, .5)]; c = bm.verts.new(n * R)
            for A, B in zip(L, L[1:]):
                for k in range(N): bm.faces.new((A[k], A[(k + 1) % N], B[(k + 1) % N], B[k]))
            for k in range(N): bm.faces.new((L[-1][k], L[-1][(k + 1) % N], c))
        me = bpy.data.meshes.new("l"); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new("l", me); bpy.context.collection.objects.link(o)
        for q in o.data.polygons:
            if q.normal.dot(q.center) < 0: q.flip()
        return join([o], name)
    done("Football", [panels(six, "White_Ball"), panels(five, "Black_Patches"), join([ball((0, 0, 0), R * .982, sub=3)], "Rubber_Seams")], ao=0, sharp=False)


def _torso(rows, seg=32):
    """A body warmer: rows of (z, how far out from the monkey's own skin)."""
    def r(z): # the monkey's own body: half width, front, back
        pts = [(-.10, .100, .080, .115), (-.17, .165, .085, .135), (-.24, .172, .100, .156), (-.31, .140, .115, .155), (-.38, .150, .170, .155), (-.44, .150, .176, .165), (-.50, .135, .150, .140), (-.56, .10, .10, .11)]
        for a, b in zip(pts, pts[1:]):
            if b[0] <= z <= a[0]: t = (a[0] - z) / (a[0] - b[0]); return [p + (q - p) * t for p, q in zip(a[1:], b[1:])]
        return pts[0][1:] if z > pts[0][0] else pts[-1][1:]
    R = []
    for z, out in rows:
        w, f, b = r(z); ring = []
        for k in range(seg):
            a = k * 2 * math.pi / seg; c, s = math.cos(a), math.sin(a); ring.append(((w + out) * c, (f + out) * s if s < 0 else (b + out) * s, z))
        R.append(ring)
    return loft(R, None, (False, False))


def _lay(body, o, way, lift=.0012):
    """Lays something flat on a round thing: every point goes to the surface that way, plus how high it already was."""
    way = V(way); base = min(v.co.dot(-way) for v in o.data.vertices)
    for v in o.data.vertices:
        h = v.co.dot(-way) - base; hit, at, no, i = body.ray_cast(v.co - way * .5, way)
        if hit: v.co = at - way * (h + lift)
    return o


def Puffer():
    """A black puffer jacket: fat quilted rings of down that crinkle at the seams, a high collar, zip pockets, and a badge of a mountain made of bananas. MONKEREX."""
    reset(); N = 44; rows, kind = [], []; tops = [-.134, -.200, -.268, -.336, -.402, -.464, -.522]
    for i, (a, b) in enumerate(zip(tops, tops[1:])):
        for t in (0, .08, .25, .50, .75, .92):
            rows.append((a + (b - a) * t, ((.017 - .006 * step(-.30, -.52, a)) + .0245 * math.sin(math.pi * (t * .93 + .035)) ** .55) * (.70 if i == 0 and t < .15 else 1))); kind.append((i, t))
    rows = [(-.126, -.040), (-.1265, -.012)] + rows + [(-.522, .014), (-.526, .002)]; kind = [None] * 2 + kind + [None] * 2
    body = _torso(rows, N)
    for j, v in enumerate(body.data.vertices):
        k = kind[j // N] if j // N < len(kind) else None
        if not k: continue
        i, t = k; a = (j % N) * math.tau / N; edge = abs(t - .5) * 2; out = V((v.co.x, v.co.y, 0)).normalized()
        # gathered at the seams, plump and a little uneven in the middle
        pinch = abs(noise.noise(V((math.cos(a) * 6.5, math.sin(a) * 6.5, i * 7.3)))) * .016 * edge ** 1.5; soft = noise.noise(V((math.cos(a) * 2.2, math.sin(a) * 2.2, i * 3.1 + t))) * .0065 * (1 - edge * .6)
        v.co += out * (soft - pinch); v.co.z += noise.noise(V((math.cos(a) * 3, math.sin(a) * 3, i * 5.7))) * .0045 * edge
    collar = []
    for z, r in ((-.190, .118), (-.158, .120), (-.127, .117)):
        o = lathe([(.092, z), (r - .008, z + .001), (r + .003, z + .009), (r + .005, z + .017), (r + .001, z + .027), (r - .010, z + .034), (.090, z + .034)], 28)
        for v in o.data.vertices:
            a = math.atan2(v.co.y, v.co.x); e = abs(v.co.z - z - .017) / .017; q = 1 - abs(noise.noise(V((math.cos(a) * 5, math.sin(a) * 5, z * 90)))) * .07 * e; v.co.x *= q; v.co.y *= q
            v.co.y = v.co.y * 1.05 + .035
        collar.append(o)
    whole = join([body] + collar, "Rubber_Puffer")
    hem = _torso([(-.514, .004), (-.516, .018), (-.522, .0205), (-.532, .0205), (-.538, .018), (-.540, .004)], N)
    for j, v in enumerate(hem.data.vertices): q = 1 + .010 * (j % 2); v.co.x *= q; v.co.y *= q
    def line(x, z0, z1, r, n=26, lift=0): # down the front, over every ring
        P = []
        for i in range(n):
            t = i / (n - 1); hit, at, no, k = whole.ray_cast(V((x[0] + (x[1] - x[0]) * t, -.6, z0 + (z1 - z0) * t)), V((0, 1, 0)))
            if hit: P.append(at + V((0, -lift, 0)))
        o = tube(P, [r] * len(P), 6); thin(o, 14 * len(P)); return o # (a tube is made of far more rings than you'd see)
    zip_ = line((0, 0), -.106, -.520, .0036, 26, .0012); tapes = [line((x, x), -.106, -.520, .0062, 26, -.0022) for x in (-.0075, .0075)]
    teeth = [box((0, v.y - .0042, v.z), (.0085, .0022, .0026), bevel=0) for v in [V(q) for q in [(lambda h: (0, h[1].y, z) if h[0] else (0, 0, 9))(whole.ray_cast(V((0, -.6, z)), V((0, 1, 0)))) for z in [-.112 - k * .0135 for k in range(30)]]] if v.z < 8]
    pockets = [line((s * .098, s * .128), -.395, -.470, .0032, 8, .0010) for s in (1, -1)]; lips = [line((s * (.098 + d), s * (.128 + d)), -.393, -.472, .0052, 8, -.0018) for s in (1, -1) for d in (-.006, .006)]
    def pull(x, z, l=.024): hit, at, no, k = whole.ray_cast(V((x, -.6, z)), V((0, 1, 0))); return [box((x, at.y - .0065, z), (.0105, .0065, .010), bevel=.0018), box((x, at.y - .0080, z - l * .62), (.0052, .0028, l), (-6, 0, 0), .001)]
    pulls = pull(0, -.150) + pull(.098, -.397, .017) + pull(-.098, -.397, .017)
    def badge(s, x, z, back=False):
        w = 1 if back else -1; m = -w # the letters face out
        q = [tube([(x + m * -s * .66, 0, z - s * .30), (x + m * -s * .31, 0, z + s * .12), (x + m * -s * .02, 0, z + s * .46)], [s * .045, s * .125, s * .03], 8), tube([(x + m * s * .66, 0, z - s * .30), (x + m * s * .36, 0, z + s * .02), (x + m * s * .10, 0, z + s * .24)], [s * .045, s * .115, s * .03], 8)]
        q.append(words("MONKEREX", s * .50, (x, 0, z - s * .62), (90, 0, 180 if back else 0), s * .02, bold=.028))
        for o in q:
            for v in o.data.vertices: v.co.y *= .35
        return [_lay(whole, o, (0, -w, 0)) for o in q]
    logo = badge(.040, .078, -.222) + badge(.090, 0, -.2465, True)
    done("Puffer", [whole, join([hem] + tapes + lips, "Black_Hem"), join([zip_] + teeth + pockets + pulls, "Metal_Zip"), join(logo, "White_Badge")], ao=.6, dist=.03, sharp=False)


def Jersey():
    """A football shirt: the body in your team's colour, white collar and trim."""
    reset(); rows = [(-.142, .006), (-.150, .013), (-.20, .015), (-.27, .016), (-.33, .014), (-.40, .013), (-.46, .014), (-.500, .017), (-.503, .008)]
    body = _torso(rows, 28)
    for v in body.data.vertices: v.co += v.co.normalized() * .003 * math.sin(v.co.z * 90 + math.atan2(v.co.y, v.co.x) * 5)
    col = lathe([(.094, -.150), (.106, -.148), (.106, -.134), (.094, -.132)], 26)
    for v in col.data.vertices: v.co.y = v.co.y * 1.05 + .032
    done("Jersey", [join([body], "Paint_Shirt"), join([col, _torso([(-.494, .017), (-.4945, .0195), (-.506, .0195), (-.507, .010)], 28)], "White_Trim")], ao=.35, sharp=False)


def Balaclava():
    """Knitted, over the whole head: a slot for the eyes and a hole the nose hangs out of, both with a thick ribbed edge."""
    reset(); r = (.126, .166, .150); c = V((0, 0, -.012))
    o = ball(c, r, sub=5); _cut(o, ball(c, tuple(x - .009 for x in r), sub=5))
    slot = fuse([ball((s * .038, -.15, .026), (.036, .10, .024), sub=3) for s in (1, -1)] + [ball((0, -.15, .026), (.03, .10, .019), sub=3)], "slot", .005, 2, 900); _cut(o, slot)
    _cut(o, fuse([ball((0, -.17, -.030), (.050, .12, .042), sub=3), ball((0, -.17, -.075), (.056, .12, .060), sub=3)], "hole", .005, 2, 900))
    _cut(o, box((0, 0, -.30), (.6, .6, .36), bevel=0)); thin(o, 3400); ang = lambda p: math.atan2(p.x, -p.y)
    for v in o.data.vertices: # a few folds at the back and under the chin
        q = v.co - c; v.co += q.normalized() * noise.noise(V((ang(q) * 1.6, q.z * 34, 3))) * .007 * step(-.05, .08, q.y)
    crown = [tube([(0, .0, .1385), (.030 * math.sin(a), -.034 * math.cos(a), .1345), (.060 * math.sin(a), -.070 * math.cos(a), .1195)], [.0030, .0028, .0010], 5) for a in [k * math.tau / 6 for k in range(6)]]
    for q in crown: thin(q, 60)
    neck = []
    for z, R in ((-.172, .110), (-.146, .113), (-.121, .110)):
        q = lathe([(.094, z), (R - .004, z + .001), (R + .003, z + .010), (R + .002, z + .021), (R - .006, z + .028), (.094, z + .028)], 54)
        for v in q.data.vertices: a = math.atan2(v.co.y, v.co.x); k = 1 + .013 * (1 if round(a / math.tau * 54) % 2 else -1) + .012 * math.sin(a * 3 + z * 200); v.co.x *= k; v.co.y = v.co.y * k * 1.12 + .018
        neck.append(q)
    at = lambda x, z, lift=0: V((x, -(.166 + lift) * math.sqrt(max(.03, 1 - (x / .127) ** 2 - ((z + .012) / .151) ** 2)), z))
    def edge(P, r_, n=60): # a rolled edge, stitched all the way round
        L = [sum(((P[i] - P[i - 1]).length for i in range(1, k + 1)), 0) for k in range(len(P))]; Q = []
        for j in range(n + 1):
            d = L[-1] * j / n; i = max(k for k in range(len(P) - 1) if L[k] <= d + 1e-9); Q.append(P[i].lerp(P[i + 1], (d - L[i]) / max(1e-6, L[i + 1] - L[i])))
        o = tube(Q, [r_ * (1.0 + .20 * (k % 2)) for k in range(n + 1)], 5); thin(o, n * 22); return o
    E = [(-.076, .026), (-.066, .044), (-.046, .0515), (-.026, .050), (0, .0455), (.026, .050), (.046, .0515), (.066, .044), (.076, .026), (.066, .008), (.046, .0008), (.026, .003), (0, .0068), (-.026, .003), (-.046, .0008), (-.066, .008), (-.076, .026)]
    rim = edge([at(x, z, .001) for x, z in E], .0060, 60)
    H = [(.054, -.112), (.0565, -.085), (.053, -.050), (.046, -.012), (.030, .0025), (0, .0065), (-.030, .0025), (-.046, -.012), (-.053, -.050), (-.0565, -.085), (-.054, -.112)]
    mouth = edge([at(x, min(z, 0.0), .001) for x, z in H], .0054, 44)
    # knitted stitches you can see: ribs, painted in (a real rib each would cost the Quest too much)
    knit = lambda p, n: (lambda k: (k, k, k))(.62 + .38 * (.5 + .5 * math.cos(ang(p - c) * 14)))
    _mask("Balaclava", [join([o] + neck + crown, "Wool_Knit"), join([rim, mouth], "Black_Rims")], {"Wool_Knit": knit}, sharp=False)


def GoggleBeanie():
    """Thick ribbed wool whose ribs run together at the top, a high fold-up cuff, and two glossy egg-shaped lenses on it. PT COMPANY."""
    reset(); n = 26
    def rib(prof, k, amp):
        o = lathe(prof, n * 3)
        for v in o.data.vertices:
            a = math.atan2(v.co.y, v.co.x); q = 1 + amp * math.cos(a * n) * min(1, math.hypot(v.co.x, v.co.y) / .05); v.co.x *= q; v.co.y *= q * 1.04
        return o
    cap = rib([(.123, -.02), (.130, .02), (.128, .055), (.116, .090), (.094, .116), (.062, .134), (.028, .142), (0, .141)], n, .022)
    cuff = rib([(.124, -.058), (.136, -.060), (.143, -.052), (.145, -.010), (.143, .030), (.136, .038), (.126, .036)], n, .020)
    # The ribs meet in a small star of seams.
    star = [tube([(0, 0, .1425), (.040 * math.cos(a), .040 * math.sin(a), .1385), (.074 * math.cos(a), .074 * math.sin(a), .128)], [.0032, .0030, .0012], 6) for a in [k * math.pi / 3 for k in range(6)]]
    lens, rims, txt = [], [], []
    for s in (1, -1):
        ring_, m = [], 24
        for k in range(m):
            a = k * 2 * math.pi / m; c, d = math.cos(a), math.sin(a)
            # an egg: round outside, pointed towards the middle
            u = .038 * c * (1.0 if c > 0 else 1.28); w = .0315 * d * (1 - .34 * max(0, -c) ** 1.3); x = s * (.0515 + u); ang = math.asin(max(-.97, min(.97, x / .150)))
            ring_.append(V((x, -.151 * math.cos(ang) * 1.03, -.010 + w)))
        mid = sum(ring_, V((0, 0, 0))) / m; out = V((mid.x * .9, mid.y, 0)).normalized()
        bm = bmesh.new(); L = []
        for f, h in ((1, .006), (.86, .0125), (.62, .0165), (.32, .0185)): L.append([bm.verts.new(mid + (p - mid) * f + out * h) for p in ring_])
        top = bm.verts.new(mid + out * .019)
        for A, B in zip(L, L[1:]):
            for k in range(m): bm.faces.new((A[k], A[(k + 1) % m], B[(k + 1) % m], B[k]))
        for k in range(m): bm.faces.new((L[-1][k], L[-1][(k + 1) % m], top))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces); me = bpy.data.meshes.new("l"); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new("l", me); bpy.context.collection.objects.link(o)
        if sum(p.normal.dot(out) for p in o.data.polygons) < 0: o.data.flip_normals()
        lens.append(o); rims.append(tube(ring_ + ring_[:1], [.0062] * (m + 1), 6)); thin(rims[-1], 620)
        if s > 0:
            txt.append(words("PT COMPANY", .0092, mid + out * .03 + V((0, 0, .0135)), (90, 0, math.degrees(math.atan2(mid.x * .9, -mid.y))), .0010))
            for v in txt[-1].data.vertices: # laid on the glass
                hit, at, no, i = o.ray_cast(v.co, -out)
                if hit: v.co = at + out * (.0016 if (v.co - mid).dot(out) > .03 else .0004)
    knit = lambda p, q: (lambda k: (k, k, k))(.70 + .30 * (.5 + .5 * math.cos(math.atan2(p.y, p.x) * n)))
    done("GoggleBeanie", [join([cap] + star, "Paint_Beanie"), join([cuff], "Paint_Cuff"), join(lens, "Lens_Glass"), join(rims, "Gunmetal_Rims"), join(txt, "White_Print")], {"Paint_Beanie": knit, "Paint_Cuff": knit}, ao=.4, dist=.03, sharp=False)


GEAR = [Boot, Ski, Football, Puffer, Jersey, Balaclava, GoggleBeanie]
if __name__ == "__main__":
    want = sys.argv[1:]
    for f in GEAR:
        if not want or f.__name__ in want: f()

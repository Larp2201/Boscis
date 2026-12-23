"""Things you wear: football boots, skis, shirts, the roadman bundle. Run: python3 tools/blender/make_gear.py [Name ...]   (pip install bpy)

Boot and Ski take the place of a hand (RIGHT one, origin = palm, forward = -Y, the sole at z -.05): Avatar/Gear.cs mirrors them for the left.
Jackets have the monkey's own origin (its eyes); hats that of the hats, masks that of the masks (make_props.py).
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_props import *
from make_props import _cut, _shell, _mask
from kit import _only


def words(text, size, at, rot=(90, 0, 0), deep=.0012, wrap=None):
    """Raised letters. wrap = (radius x, radius y, centre y): bent round a body."""
    bpy.ops.object.text_add(location=(0, 0, 0)); o = bpy.context.active_object
    o.data.body = text; o.data.size = size; o.data.align_x = "CENTER"; o.data.align_y = "CENTER"; o.data.extrude = deep; o.data.resolution_u = 1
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


def Puffer():
    """A black puffer jacket, fat rings of down, with a badge of a mountain made of bananas. MONKEREX."""
    reset(); rows = []; tops = [-.132, -.196, -.262, -.328, -.394, -.458, -.516]
    for a, b in zip(tops, tops[1:]):
        for t, o in ((0, .021), (.10, .029), (.30, .0365), (.55, .0385), (.80, .034), (.93, .027)): rows.append((a + (b - a) * t, o * (.62 if a > -.16 and t < .2 else 1)))
    rows = [(-.126, -.040), (-.1265, -.012)] + rows + [(-.516, .012), (-.522, .002)]
    body = _torso(rows); bumps = lambda p: .0035 * noise.fractal(p * 42, 1, 2, 3)
    for v in body.data.vertices: v.co += v.co.normalized() * bumps(v.co)
    collar = [lathe([(.092, z), (.112, z + .004), (.121, z + .020), (.112, z + .036), (.092, z + .040)], 28) for z in (-.182, -.150)]
    for o in collar:
        for v in o.data.vertices: v.co.y = v.co.y * 1.05 + .035
    hem = _torso([(-.512, .004), (-.514, .016), (-.532, .016), (-.534, .004)])
    front = sorted([v.co for v in body.data.vertices if abs(v.co.x) < .008 and v.co.y < 0], key=lambda p: -p.z)
    zip_ = [tube([V((0, p.y + .0015, p.z)) for p in front], [.0048] * len(front), 6)]
    def badge(s, x, y, z, rot):
        q = [cone((0, 0, -.5), (0, 0, .5), .5)]
        a = [tube([(x - s * .62, y, z - s * .30), (x - s * .30, y, z + s * .10), (x - s * .02, y, z + s * .42)], [s * .05, s * .11, s * .03], 8), tube([(x + s * .62, y, z - s * .30), (x + s * .34, y, z + s * .02), (x + s * .10, y, z + s * .22)], [s * .05, s * .10, s * .03], 8)]
        bpy.data.objects.remove(q[0]); return a
    logo = badge(.030, .080, -.146, -.228, 0) + [words("MONKEREX", .0130, (.080, -.149, -.250), (90, 0, 14), .004)]
    back = badge(.070, 0, .192, -.262, 0) + [words("MONKEREX", .034, (0, .1935, -.302), (90, 0, 180), .005)]
    pull = [box((0, front[4].y - .008, front[4].z - .008), (.008, .006, .022), bevel=.002)]
    done("Puffer", [join([body] + collar, "Rubber_Puffer"), join([hem], "Black_Hem"), join(zip_ + pull, "Metal_Zip"), join(logo + back, "White_Badge")], ao=.55, dist=.035, sharp=False)


def Jersey():
    """A football shirt: the body in your team's colour, white collar and trim."""
    reset(); rows = [(-.142, .006), (-.150, .013), (-.20, .015), (-.27, .016), (-.33, .014), (-.40, .013), (-.46, .014), (-.500, .017), (-.503, .008)]
    body = _torso(rows, 28)
    for v in body.data.vertices: v.co += v.co.normalized() * .003 * math.sin(v.co.z * 90 + math.atan2(v.co.y, v.co.x) * 5)
    col = lathe([(.094, -.150), (.106, -.148), (.106, -.134), (.094, -.132)], 26)
    for v in col.data.vertices: v.co.y = v.co.y * 1.05 + .032
    done("Jersey", [join([body], "Paint_Shirt"), join([col, _torso([(-.494, .017), (-.4945, .0195), (-.506, .0195), (-.507, .010)], 28)], "White_Trim")], ao=.35, sharp=False)


def Balaclava():
    """Knitted, over the whole head: a slot for the eyes and a hole the nose hangs out of."""
    reset(); r = (.126, .166, .150)
    o = ball((0, 0, -.012), r, sub=5); _cut(o, ball((0, 0, -.012), tuple(x - .009 for x in r), sub=5))
    slot = fuse([ball((s * .038, -.15, .026), (.036, .10, .024), sub=3) for s in (1, -1)] + [ball((0, -.15, .026), (.03, .10, .019), sub=3)], "slot", .005, 2, 900); _cut(o, slot)
    _cut(o, fuse([ball((0, -.17, -.030), (.050, .12, .042), sub=3), ball((0, -.17, -.075), (.056, .12, .060), sub=3)], "hole", .005, 2, 900))
    _cut(o, box((0, 0, -.30), (.6, .6, .36), bevel=0)); thin(o, 3600)
    neck = lathe([(.098, -.150), (.110, -.146), (.112, -.118), (.106, -.100), (.094, -.100)], 30)
    for v in neck.data.vertices: v.co.y = v.co.y * 1.12 + .018
    # rims round the holes
    eye = [tube([V((x, -.166 * math.sqrt(max(.05, 1 - (x / .130) ** 2)) * .985, .026 + z)) for x, z in ((-.074, 0), (-.045, .026), (0, .020), (.045, .026), (.074, 0), (.045, -.026), (0, -.018), (-.045, -.026), (-.074, 0))], [.0052] * 9, 6)]
    knit = lambda p, n: (lambda k: (k, k, k))(.80 + .20 * abs(math.sin(math.atan2(p.x, -p.y) * 34)))
    _mask("Balaclava", [join([o, neck], "Felt_Knit"), join(eye, "Black_Rims")], {"Felt_Knit": knit}, sharp=False)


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
        lens.append(o); rims.append(tube(ring_ + ring_[:1], [.0062] * (m + 1), 6))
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

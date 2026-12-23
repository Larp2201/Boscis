"""What's inside: torn ends, guts, lumps of meat, broken rock. Run: python3 tools/blender/make_gore.py [Name ...]   (pip install bpy)

A torn end is made for a limb with a radius of 1, cut at y = 0; it looks out towards -y (Unity: forward). Gore.cs scales it to the limb.
"Skin_..." is painted with whatever the owner is covered in.
"""
import os, random, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *


def polar(a, r, y=0.0, flat=1.0):
    return V((math.cos(a) * r, y, math.sin(a) * r * flat))


def flaps(name, rng, count, inner, out, flat=1.0, radius=1.0):
    """The skin around a tear: a ragged collar, here and there a long strip that curls away. Drawn from both sides, so it's two shells."""
    around = count * 3 + 6
    rows = [(-0.05, 0.30), (0.02, 0.05), (0.06, -0.09), (0.17, -0.20), (0.33, -0.24)]        # how far out, how far along (y)
    seed = rng.random() * 50
    reach, lean = [], []
    strips = [(rng.random() * 6.283, 0.10 + rng.random() * 0.16, 0.5 + rng.random() * 0.8) for _ in range(count // 2)]
    for i in range(around):
        a = i * 2 * math.pi / around
        q = V((math.cos(a) * 2.2, math.sin(a) * 2.2, seed))
        l = 0.42 + noise.fractal(q * 1.6, 1, 2, 3) * 0.5
        for at, wide, much in strips:
            d = abs((a - at + math.pi) % (2 * math.pi) - math.pi)
            l += much * max(0.0, 1 - d / wide)
        reach.append(max(0.05, l)); lean.append(0.8 + noise.noise(q * 0.8) * 1.4)
    objs = []
    for part, off, flip in ((name, 0.0, False), (inner, -0.035, True)):
        bm = bmesh.new()
        grid = []
        for i in range(around):
            a = i * 2 * math.pi / around
            row = []
            for k, (dr, y) in enumerate(rows):
                f = reach[i] if k > 1 else 1.0
                twist = 0.10 * f * math.sin(i * 1.3 + k) if k > 2 else 0.0
                row.append(bm.verts.new(polar(a + twist, radius * (1 + dr * (f * lean[i] if k > 1 else 1)) + off, y * (f if k > 1 else 1), flat)))
            grid.append(row)
        for i in range(around):
            a, b = grid[i], grid[(i + 1) % around]
            for k in range(len(rows) - 1):
                q = (a[k], b[k], b[k + 1], a[k + 1])
                bm.faces.new(q[::-1] if flip else q)
        bm.normal_update()
        me = bpy.data.meshes.new(part); bm.to_mesh(me); bm.free()
        o = bpy.data.objects.new(part, me); bpy.context.collection.objects.link(o)
        objs.append(join([o], part))
    # The outside has to face out.
    c = objs[0].data.polygons[0]
    if c.normal.dot(V((c.center.x, 0, c.center.z))) < 0:
        for o in objs: o.data.flip_normals()
    return objs


def bone(at, d, r, length, rng, name="Bone_End", marrow="Marrow_End", seg=11):
    """A snapped bone: a hollow shaft with a splintered end and the marrow showing."""
    d = V(d).normalized(); at = V(at)
    side = d.orthogonal().normalized(); up = d.cross(side)
    jag = [rng.random() for _ in range(seg)]
    jag[rng.randrange(seg)] = 1.9
    bm = bmesh.new(); rings = []
    for f, rr, inside in ((0.0, 1.12, False), (0.55, 0.95, False), (0.86, 1.0, False), (1.0, 0.96, False), (1.0, 0.66, True), (0.74, 0.6, True)):
        ring_ = []
        for k in range(seg):
            a = k * 2 * math.pi / seg
            l = length * f + (r * 0.75 * (jag[k] - 0.4) if f == 1.0 else 0.0)
            ring_.append(bm.verts.new(at + d * l + (side * math.cos(a) + up * math.sin(a)) * r * rr * (1 + 0.05 * math.sin(3 * a))))
        rings.append(ring_)
    for a, b in zip(rings, rings[1:]):
        for k in range(seg):
            bm.faces.new((a[k], a[(k + 1) % seg], b[(k + 1) % seg], b[k]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o)
    c = o.data.polygons[0]
    if c.normal.dot(c.center - at) < 0: o.data.flip_normals()
    m = ball(at + d * length * 0.80, (r * 0.62, r * 0.62, r * 0.62), sub=2)
    return join([o], name), join([m], marrow)


def fibres(rng, rings, y0, flat=1.0, spread=0.12, thick=(0.13, 0.2), out=(0.05, 0.42)):
    """Bundles of torn muscle, every one a different length."""
    t = []
    for r, n in rings:
        for i in range(n):
            a = (i + rng.random() * 0.5) * 2 * math.pi / n
            w = thick[0] + rng.random() * (thick[1] - thick[0])
            l = out[0] + rng.random() * (out[1] - out[0])
            p0, p1 = polar(a, r * 0.96, y0, flat), polar(a, r, 0.02, flat)
            p2 = polar(a + (rng.random() - .5) * .3, r * (1 + spread * rng.random()), -l * 0.6, flat)
            p3 = polar(a + (rng.random() - .5) * .5, r * (1 + spread * 1.6 * rng.random()), -l, flat) + V((0, 0, -0.05 * rng.random()))
            t.append(tube([p0, p1, p2, p3], [w * 1.1, w, w * 0.8, w * 0.3], 9))
    return t


def meatpaint(rng_scale=3.0):
    def f(p, n):
        s = noise.fractal(V((p.x * 7, p.y * 1.6, p.z * 7)) * rng_scale / 3, 1, 2, 3)
        k = 0.82 + s * 0.35
        deep = step(-0.35, 0.05, p.y)
        c = mix((1.0, 0.86, 0.82), (0.62, 0.36, 0.38), deep * 0.75)
        return tuple(k * x for x in c)
    return f


def fatring(rng, radius, flat, n=26, name="Fat_Rim"):
    bits = []
    for i in range(n):
        a = i * 2 * math.pi / n
        bits.append(ball(polar(a, radius * (0.95 + rng.random() * 0.03), -0.02 - rng.random() * 0.05, flat), (0.09, 0.07 + rng.random() * 0.05, 0.09), sub=1))
    return fuse(bits + [ring((0, 0.06, 0), radius * 0.95, 0.07, (90, 0, 0), 30, 6)] if flat == 1.0 else bits, name, 0.045, 2, 420, 0.012, 9)


def wet(rng, spots, name="BloodFresh_Wet"):
    return join([ball(p, (r * (0.7 + rng.random() * .5), r * 0.5, r * (0.8 + rng.random() * .7)), sub=1) for p, r in spots], name)


def Stump():
    """Where an arm, a leg or a head was."""
    reset(); rng = random.Random(4)
    meat = fuse([ball((0, 0.22, 0), (0.93, 0.26, 0.93))] + fibres(rng, ((0.36, 9), (0.60, 15), (0.82, 21)), 0.3, thick=(0.085, 0.13), out=(0.04, 0.5)), "Flesh_Meat", 0.036, 1, 1500, 0.016, 9)
    fat = fatring(rng, 1.0, 1.0)
    b, m = bone((0.06, 0.2, 0.05), (0.08, -1, 0.05), 0.25, 0.85, rng)
    skin = flaps("Skin_Flaps", rng, 11, "Flesh_Under", 1)
    w = wet(rng, [(polar(rng.random() * 6.3, 0.35 + rng.random() * 0.5, -0.12 - rng.random() * 0.22), 0.05 + rng.random() * 0.05) for _ in range(12)])
    out = [meat, fat, b, m, w] + skin
    mp = meatpaint()
    shade(out, {"Flesh_Meat": mp, "Flesh_Under": lambda p, n: (0.8, 0.62, 0.6), "Bone_End": lambda p, n: mix((1, 0.97, 0.9), (0.72, 0.42, 0.36), step(-0.15, 0.1, p.y))}, ao=0.7, dist=0.5, rays=48)
    export("Stump", out)


def gut(points, r, name=None):
    return tube(points, [r * (1 + 0.16 * math.sin(i * 2.4)) for i in range(len(points))], 9)


def coil(rng, start, n, box_, r, step_=0.24):
    """A length of intestine: a wandering tube that turns back on itself inside a box."""
    p = V(start); d = V((rng.random() - .5, rng.random() - .5, rng.random() - .5)).normalized(); pts = [p.copy()]
    lo, hi = V(box_[0]), V(box_[1])
    for i in range(n):
        d = (d + V((rng.random() - .5, rng.random() - .5, rng.random() - .5)) * 1.5).normalized()
        q = p + d * step_
        for k in range(3):
            if q[k] < lo[k] or q[k] > hi[k]: d[k] = -d[k]; q[k] = max(lo[k], min(hi[k], q[k]))
        # not through what's already there
        for o in pts[:-2]:
            if (o - q).length < r * 1.7: q += (q - o).normalized() * r * 0.9
        pts.append(q); p = q
    return pts


def gutpaint(p, n):
    k = 0.9 + noise.fractal(p * 9, 1, 2, 3) * 0.22
    v = step(0.10, 0.0, abs(noise.noise(p * 4.3)))                       # thin dark veins
    return mix((k, k * 0.93, k * 0.9), (0.72, 0.36, 0.40), v * 0.55)


def Waist():
    """Somebody in two halves: a wide cut with the spine and the guts coming out."""
    reset(); rng = random.Random(9); F = 0.8
    meat = fuse([ball((0, 0.26, 0), (0.95, 0.26, 0.95 * F))] + fibres(rng, ((0.72, 20), (0.86, 27)), 0.3, F, thick=(0.07, 0.10), out=(0.04, 0.34)), "Flesh_Meat", 0.034, 1, 1500, 0.014, 9)
    fat = fatring(rng, 1.0, F, 34)
    spine = []
    for k in range(3):
        y = 0.02 - k * 0.24
        c = V((0.02 * k, y, 0.40 * F + 0.02 * k))
        spine += [ball(c, (0.17, 0.10, 0.14), sub=2), ball(c + V((0, 0.0, 0.17)), (0.05, 0.07, 0.13), (12, 0, 0), sub=1)] + both(ball(c + V((0.19, 0, 0.05)), (0.12, 0.045, 0.045), (0, 20, 0), sub=1))
    sp = fuse(spine + [tube([(0, 0.2, 0.33), (0.02, -0.55, 0.36)], [0.11, 0.09], 8)], "Bone_Spine", 0.032, 1, 760, 0.008, 12)
    cord = join([tube([(0.03, -0.45, 0.47), (0.05, -0.66, 0.47), (0.10, -0.85, 0.40), (0.09, -1.0, 0.28)], [0.05, 0.045, 0.035, 0.012], 7)], "Nerve_Cord")
    a = gut(coil(rng, (0.3, 0.0, -0.1), 24, ((-0.62, -0.62, -0.62 * F), (0.62, -0.05, 0.22 * F)), 0.135), 0.135)
    loop = gut([(-0.35, 0.0, -0.25), (-0.42, -0.45, -0.45), (-0.36, -0.85, -0.72), (-0.05, -1.05, -0.86), (0.26, -0.9, -0.74), (0.34, -0.5, -0.42), (0.26, -0.05, -0.2)], 0.125)
    guts = fuse([a, loop], "Guts_Coil", 0.042, 2, 1500, 0.008, 8)
    skin = flaps("Skin_Flaps", rng, 16, "Flesh_Under", 1, F)
    w = wet(rng, [(polar(rng.random() * 6.3, 0.75 + rng.random() * 0.2, -0.10 - rng.random() * 0.12, F), 0.05 + rng.random() * 0.04) for _ in range(14)])
    out = [meat, fat, sp, cord, guts, w] + skin
    shade(out, {"Flesh_Meat": meatpaint(), "Guts_Coil": gutpaint, "Flesh_Under": lambda p, n: (0.8, 0.62, 0.6)}, ao=0.75, dist=0.45, rays=48)
    export("Waist", out)


def Guts():
    """A handful of insides (made half a metre wide): what comes out of a belly. Origin = its middle, on the floor when z = -0.12."""
    reset(); rng = random.Random(21)
    big = []
    for k in range(2):
        big.append(gut([p * 0.36 for p in coil(rng, (0.2 - 0.4 * k, 0, 0), 26, ((-0.72, -0.5, -0.30), (0.72, 0.5, 0.26)), 0.13)], 0.040))
    big.append(gut([(0.2, -0.1, -0.05), (0.34, -0.16, -0.08), (0.44, -0.08, -0.10), (0.50, 0.05, -0.10)], 0.036))
    guts = fuse(big, "Guts_Coil", 0.0135, 2, 2100, 0.003, 22)
    liver = fuse([ball((-0.17, 0.05, 0.05), (0.115, 0.075, 0.045), (0, 18, 24)), ball((-0.25, 0.02, 0.02), (0.06, 0.06, 0.035))], "Organ_Liver", 0.012, 2, 420, 0.004, 16)
    stomach = fuse([tube([(0.05, 0.12, 0.10), (0.12, 0.13, 0.075), (0.17, 0.10, 0.02), (0.13, 0.07, -0.03)], [0.022, 0.055, 0.058, 0.02], 10)], "Flesh_Stomach", 0.012, 2, 380, 0.003, 18)
    out = [guts, liver, stomach]
    sc = lambda f, k: (lambda p, n: f(p * k, n))
    shade(out, {"Guts_Coil": sc(gutpaint, 2.7), "Flesh_Stomach": lambda p, n: mix((1, 0.9, 0.85), (0.75, 0.5, 0.5), step(-0.02, 0.1, p.z))}, ao=0.7, dist=0.12, rays=48)
    export("Guts", out)


def Heart():
    """Still warm. 14 cm high, origin = its middle."""
    reset()
    h = fuse([ball((0.0, 0, 0.0), (0.046, 0.040, 0.050)), ball((-0.026, -0.004, 0.026), (0.030, 0.028, 0.028)), ball((0.026, -0.002, 0.026), (0.028, 0.028, 0.028)),
              tube([(0, 0, -0.01), (0.010, -0.004, -0.045), (0.016, -0.004, -0.066)], [0.036, 0.024, 0.008])], "Flesh_Heart", 0.006, 2, 620, 0.0012, 40)
    pipes = fuse([tube([(0.0, 0, 0.03), (-0.004, 0, 0.062), (0.014, 0.004, 0.082), (0.036, 0.006, 0.078)], [0.015, 0.014, 0.0125, 0.012]),
                  tube([(-0.024, 0.004, 0.03), (-0.030, 0.004, 0.066)], [0.012, 0.010]), tube([(0.018, -0.010, 0.032), (0.0, -0.018, 0.058), (-0.018, -0.016, 0.072)], [0.012, 0.011, 0.010])], "Vein_Pipes", 0.0045, 1, 420)
    fat = fuse([tube([(-0.034, -0.030, 0.018), (0, -0.041, 0.008), (0.034, -0.030, 0.018)], [0.007, 0.009, 0.007]), tube([(0.004, -0.040, 0.006), (0.012, -0.036, -0.026), (0.016, -0.018, -0.05)], [0.006, 0.0045, 0.003])], "Fat_Lines", 0.004, 1, 260)
    shade([h, pipes, fat], {"Flesh_Heart": lambda p, n: mix((1, 0.8, 0.78), (0.66, 0.4, 0.42), noise.fractal(p * 60, 1, 2, 2) + 0.4)}, ao=0.6, dist=0.03)
    export("Heart", [h, pipes, fat])


def Chunk():
    """Three lumps of meat (10-14 cm): Chunk1 with a bit of bone, Chunk2 with a rib, Chunk3 plain."""
    for k in range(3):
        reset(); rng = random.Random(40 + k)
        r = 0.05
        blobs = [ball((rng.uniform(-.6, .6) * r, rng.uniform(-.5, .5) * r, rng.uniform(-.3, .3) * r), (r * rng.uniform(.55, .95), r * rng.uniform(.5, .8), r * rng.uniform(.4, .6)), (rng.uniform(0, 90), 0, rng.uniform(0, 180)), sub=2) for _ in range(5)]
        blobs += [tube([(math.cos(a) * r * .6, math.sin(a) * r * .5, 0), (math.cos(a) * r * 1.15, math.sin(a) * r, rng.uniform(-.3, .3) * r), (math.cos(a + .3) * r * 1.5, math.sin(a + .3) * r * 1.2, rng.uniform(-.5, .2) * r)], [r * .28, r * .2, r * .05], 7)
                  for a in [i * 1.05 + rng.random() for i in range(6)]]
        meat = fuse(blobs, "Flesh_Meat", 0.0065, 1, 520, 0.003, 30)
        fat = fuse([ball((rng.uniform(-.7, .7) * r, rng.uniform(-.7, .7) * r, r * .42), (r * .35, r * .25, r * .14), sub=1) for _ in range(4)], "Fat_Bits", 0.006, 1, 130)
        out = [meat, fat]
        if k == 0: out += list(bone((0.0, 0.01, 0.0), (1, -.2, .25), 0.014, 0.085, rng, seg=8))
        if k == 1: out.append(join([tube([(-.07, 0, .0), (-.03, .01, .03), (.03, .01, .035), (.075, 0, .01)], [.008, .01, .0095, .006], 7)], "Bone_Rib"))
        w = wet(rng, [(V((rng.uniform(-1, 1) * r, rng.uniform(-1, 1) * r * .8, r * .35)), .006) for _ in range(5)]); out.append(w)
        shade(out, {"Flesh_Meat": lambda p, n: tuple((0.84 + noise.fractal(V((p.x * 25, p.y * 90, p.z * 90)), 1, 2, 3) * .34) * x for x in (1, .84, .8))}, ao=0.6, dist=0.03)
        export("Chunk%d" % (k + 1), out)


def RockBreak():
    """Where a piece of stone snapped off: sharp faces, cracks, and something glowing in the middle. Radius 1 like Stump."""
    reset(); rng = random.Random(3)
    bm = bmesh.new(); rows = []
    n = 14
    for k, (r, y) in enumerate(((1.02, 0.25), (1.0, 0.0), (0.72, -0.02), (0.40, 0.08), (0.16, 0.16))):
        rows.append([bm.verts.new(polar(i * 2 * math.pi / n + (k % 2) * .2, r * (1 + (rng.random() - .5) * .16), y - (rng.random() * 0.34 if 0 < k < 4 else 0))) for i in range(n)])
    for a, b in zip(rows, rows[1:]):
        for i in range(n):
            bm.faces.new((a[i], b[i], b[(i + 1) % n])); bm.faces.new((a[i], b[(i + 1) % n], a[(i + 1) % n]))
    bm.faces.new(rows[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new("Rock_Break"); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new("Rock_Break", me); bpy.context.collection.objects.link(o)
    if o.data.polygons[-1].normal.y > 0: o.data.flip_normals()
    # sharp: every face its own corners
    m = o.modifiers.new("e", "EDGE_SPLIT"); m.split_angle = math.radians(12)
    from kit import _only
    _only(o); bpy.ops.object.modifier_apply(modifier="e")
    o.name = o.data.name = "Rock_Break"
    vein = join([cone(polar(a, r * .4, 0.2), polar(a, r, -l), w, 0.0, 5) for a, r, l, w in ((0.3, .22, .42, .12), (1.9, .34, .26, .10), (3.4, .20, .55, .13), (4.6, .42, .22, .09), (5.5, .30, .36, .10))], "Crystal_Vein")
    bpy.ops.object.shade_flat()
    shade([o, vein], {}, ao=0.7, dist=0.5)
    export("RockBreak", [o, vein])



def Split():
    """Half a monkey, top to bottom: everything you see when somebody's pulled in two from the skull down. In the monkey's own space
    (origin = its eyes); it looks out towards -x (Unity: +x), for the half on the other side turn it round in a mirror."""
    from mathutils.bvhtree import BVHTree
    reset(); rng = random.Random(33)
    bpy.ops.import_scene.fbx(filepath=os.path.join(OUT, "ProboscisMonkey.fbx"))
    solids = []
    for o in list(bpy.context.scene.objects):
        if o.type == "MESH" and o.name.split("_")[0] in ("Fur", "Face", "Belly") and "Lid" not in o.name:
            solids.append(BVHTree.FromPolygons([o.matrix_world @ v.co for v in o.data.vertices], [tuple(p.vertices) for p in o.data.polygons]))
    for o in list(bpy.context.scene.objects): bpy.data.objects.remove(o)
    def inside(p):
        for t in solids:
            hit, n, i, d = t.find_nearest(p)
            if hit is not None and (p - hit).dot(n) < 0: return True
        return False
    # The cut itself: flesh with a rim of fat, on a grid.
    g = 0.0105; cells = {}
    for i in range(-22, 22):
        for k in range(-60, 18):
            if inside(V((-0.0005, i * g, k * g))): cells[(i, k)] = True
    groups = []; todo = set(cells)
    while todo:
        q = [todo.pop()]; one = set(q)
        while q:
            i, k = q.pop()
            for n in ((i + 1, k), (i - 1, k), (i, k + 1), (i, k - 1)):
                if n in todo: todo.discard(n); one.add(n); q.append(n)
        groups.append(one)
    cells = {c: True for c in max(groups, key=len)}          # not the odd tuft of fur
    def edge(p):
        best = None
        for t in solids:
            hit, n, i, dist = t.find_nearest(p)
            if hit is not None and (best is None or dist < best[0]) and not any(o is not t and inside_of(o, hit) for o in solids): best = (dist, hit)
        return best[1] if best and best[0] < 0.02 else p
    def inside_of(t, p):
        hit, n, i, dist = t.find_nearest(p)
        return hit is not None and dist > 0.002 and (p - hit).dot(n) < 0
    def depth(c):
        for r in range(1, 5):
            for a in range(-r, r + 1):
                for q in ((c[0] + a, c[1] + r), (c[0] + a, c[1] - r), (c[0] + r, c[1] + a), (c[0] - r, c[1] + a)):
                    if q not in cells: return r
        return 5
    d = {c: depth(c) for c in cells}
    out = []
    for name, ok in (("Skin_Rim", lambda x: x == 1), ("Fat_Rim", lambda x: x == 2), ("Flesh_Cut", lambda x: x > 2)):
        bm = bmesh.new(); at = {}
        def vert(i, k):
            if (i, k) not in at:
                q = V((0, i * 0.31, k * 0.31))
                near = min(d.get((i - a, k - b), 0) for a in (0, 1) for b in (0, 1))
                x = -0.004 * min(near, 3) - noise.fractal(q * 2.2, 1, 2, 3) * 0.006 * (near > 1)
                at[(i, k)] = bm.verts.new((x + (0.004 if near == 0 else 0), (i - 0.5) * g + noise.noise(q * 3) * 0.004, (k - 0.5) * g + noise.noise(q * 3 + V((9, 0, 0))) * 0.004))
                if near == 0: e = edge(V((0, (i - 0.5) * g, (k - 0.5) * g))); at[(i, k)].co = V((-0.0005, e.y, e.z))
            return at[(i, k)]
        for (i, k), v in d.items():
            if ok(v): bm.faces.new((vert(i, k), vert(i, k + 1), vert(i + 1, k + 1), vert(i + 1, k)))
        bm.normal_update()
        me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
        o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o); o = join([o], name)
        if o.data.polygons and sum(p.normal.x for p in o.data.polygons) > 0: o.data.flip_normals()
        out.append(o)
    X = -0.012
    # head: skull, brain, the hole behind the nose, tongue
    ring_ = [(X * 0.6, 0.028 + 0.078 * math.cos(a), 0.040 + 0.058 * math.sin(a)) for a in [t * 2 * math.pi / 22 for t in range(23)]]
    skull = tube(ring_, [0.0075] * 23, 7)
    brain = []
    for i in range(9):
        a = i * 0.7
        brain.append(tube([(X * (1.1 + 0.5 * rng.random()), 0.028 + 0.058 * math.cos(a + j * 0.5) * (1 - j * 0.16), 0.042 + 0.040 * math.sin(a + j * 0.5) * (1 - j * 0.16)) for j in range(5)], [0.011] * 5, 7))
    brain = fuse(brain + [ball((0, 0.028, 0.042), (0.012, 0.062, 0.043)), ball((X * 0.7, 0.062, 0.002), (0.012, 0.022, 0.018))], "Guts_Brain", 0.0058, 1, 760, 0.0015, 50)
    tongue = fuse([tube([(X, -0.012, -0.062), (X * 1.3, -0.045, -0.054), (X * 1.2, -0.082, -0.068)], [0.012, 0.015, 0.009], 8)], "Organ_Tongue", 0.006, 1, 120)
    throat = join([tube([(X * 0.8, -0.005, -0.055), (X, 0.018, -0.10), (X, 0.020, -0.17), (X, 0.010, -0.23)], [0.011, 0.010, 0.010, 0.012], 8)], "Vein_Throat")
    # spine all the way down, with the cord in it
    spine = []
    for i in range(15):
        z = -0.055 - i * 0.030
        y = 0.066 + 0.020 * math.sin((z + 0.05) * 7) + (0.018 if z < -0.18 else 0)
        spine += [ball((X * 0.7, y, z), (0.013, 0.0175, 0.0112), sub=1), ball((X * 0.7, y + 0.027, z - 0.006), (0.009, 0.015, 0.006), (24, 0, 0), sub=1)]
    spine = join(spine, "Bone_Spine")
    # ribs, cut through
    ribs = join([ball((X * 0.8, -0.052 - 0.020 * math.sin(i * 0.6), -0.165 - i * 0.027), (0.010, 0.0085, 0.0070), sub=1) for i in range(6) if inside(V((0, -0.064 - 0.020 * math.sin(i * 0.6), -0.165 - i * 0.027)))] + [skull], "Bone_Ribs")
    lung = fuse([ball((X * 0.6, 0.034, -0.205), (0.020, 0.030, 0.052)), ball((X * 0.6, 0.012, -0.235), (0.020, 0.028, 0.036))], "Guts_Lung", 0.008, 2, 260, 0.003, 60)
    heart = fuse([ball((X * 1.4, 0.000, -0.216), (0.022, 0.024, 0.028)), tube([(X * 1.2, 0.004, -0.188), (X * 1.6, 0.014, -0.170)], [0.010, 0.007], 7)], "Organ_Heart", 0.006, 2, 240)
    liver = fuse([ball((X, -0.040, -0.292), (0.020, 0.052, 0.024)), ball((X, 0.010, -0.300), (0.018, 0.036, 0.020))], "Organ_Liver", 0.007, 2, 220)
    coils = gut(coil(rng, (X * 1.6, -0.02, -0.40), 40, ((-0.040, -0.120, -0.470), (-0.006, 0.050, -0.335)), 0.017, 0.030), 0.0165)
    loop = gut([(X, -0.09, -0.40), (X * 3.6, -0.11, -0.45), (X * 4.4, -0.08, -0.53), (X * 3.4, -0.02, -0.56), (X, 0.0, -0.46)], 0.0155)
    guts = fuse([coils, loop], "Guts_Coil", 0.0066, 2, 1300, 0.001, 60)
    nerves = join([tube([(X, 0.05 - 0.05 * rng.random(), z), (X * 3, 0.03, z - 0.02), (X * (3 + 3 * rng.random()), 0.02, z - 0.07 - 0.05 * rng.random())], [0.003, 0.0024, 0.0008], 5) for z in (-0.03, -0.12, -0.17, -0.26, -0.33, -0.44)], "Nerve_Strings")
    w = wet(rng, [((X * 1.3, -0.05 + 0.11 * rng.random(), -0.16 - 0.32 * rng.random()), 0.010 + 0.008 * rng.random()) for _ in range(16)])
    out += [brain, tongue, throat, spine, ribs, lung, heart, liver, guts, nerves, w]
    pink = lambda p, n: (1.0, 0.86, 0.86)
    shade(out, {"Guts_Coil": lambda p, n: gutpaint(p * 6, n), "Guts_Brain": pink, "Guts_Lung": lambda p, n: (0.92, 0.62, 0.62), "Flesh_Cut": lambda p, n: tuple(x * (0.85 + noise.fractal(p * 70, 1, 2, 2) * 0.35) for x in (0.95, 0.72, 0.70))}, ao=0.65, dist=0.05, rays=40)
    export("Split", out)


ALL = [Stump, Waist, Split, Guts, Heart, Chunk, RockBreak]
if __name__ == "__main__":
    want = sys.argv[1:]
    for f in ALL:
        if not want or f.__name__ in want:
            f()

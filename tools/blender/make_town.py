"""The town: houses you can walk into, climb over and look out of, and what stands around them.
Run: python3 tools/blender/make_town.py [Name ...]   (pip install bpy)
Front of a house = -Y (Unity's +Z). The ridge always runs along X, so the shingles lie the right way round (their texture comes from above)."""
import os, random, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
from kit import _only
from make_props import cyl, lathe, crisp, speck


def mesh(name, verts, faces):
    me = bpy.data.meshes.new(name); me.from_pydata(verts, [], faces); me.validate(); me.update()
    o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o)
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.0005); bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=.0005)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
    return o


def cuts(a, b, extra, step):
    """Where to cut from a to b: at the edges of the holes, and at least every step."""
    k = sorted({round(x, 4) for x in [a, b] + [e for e in extra if a < e < b]}); out = []
    for p, q in zip(k, k[1:]):
        n = max(1, math.ceil((q - p) / step - .001)); out += [p + (q - p) * i / n for i in range(n)]
    return out + [k[-1]]


def wall(along, at, a, b, z0, z1, holes=(), thick=.2, step=1.5, gable=None):
    """A wall along 'x' or 'y' from a to b. at: the middle of its thickness. holes: (from, to, bottom, top).
    gable: how steep the roof is; then the top goes up to a point in the middle."""
    us = cuts(a, b, [h for q in holes for h in q[:2]] + ([(a + b) / 2] if gable else []), step); zs = cuts(z0, z1, [h for q in holes for h in q[2:]], step)
    rows = [[z for _ in us] for z in zs]
    if gable:
        for k in (1, 2, 3):
            rows.append([z1 + ((b - a) / 2 - abs(u - (a + b) / 2)) * gable * k / 3 for u in us])
    n = len(us); v = []; f = []
    for s in (-.5, .5):
        for r in rows:
            v += [(u, at + s * thick, z) if along == 'x' else (at + s * thick, u, z) for u, z in zip(us, r)]
    side = n * len(rows)
    def solid(i, j):
        if i < 0 or j < 0 or i >= n - 1 or j >= len(rows) - 1: return False
        if j >= len(zs) - 1: return True
        cu, cz = (us[i] + us[i + 1]) / 2, (zs[j] + zs[j + 1]) / 2
        return not any(h[0] < cu < h[1] and h[2] < cz < h[3] for h in holes)
    for j in range(len(rows) - 1):
        for i in range(n - 1):
            if not solid(i, j): continue
            q = [j * n + i, j * n + i + 1, (j + 1) * n + i + 1, (j + 1) * n + i]
            f += [tuple(q), tuple(side + x for x in q[::-1])]
            for (di, dj), (p, r) in {(0, -1): (0, 1), (1, 0): (1, 2), (0, 1): (2, 3), (-1, 0): (3, 0)}.items():
                if not solid(i + di, j + dj): f.append((q[r], q[p], side + q[p], side + q[r]))
    return mesh("wall", v, f)


def slab(x0, x1, y0, y1, z0, z1, holes=(), step=1.6):
    """A floor, with holes to climb through: (x from, x to, y from, y to)."""
    xs = cuts(x0, x1, [h for q in holes for h in q[:2]], step); ys = cuts(y0, y1, [h for q in holes for h in q[2:]], step); n = len(xs); side = n * len(ys)
    v = [(x, y, z) for z in (z0, z1) for y in ys for x in xs]; f = []
    def solid(i, j):
        if i < 0 or j < 0 or i >= n - 1 or j >= len(ys) - 1: return False
        cx, cy = (xs[i] + xs[i + 1]) / 2, (ys[j] + ys[j + 1]) / 2
        return not any(h[0] < cx < h[1] and h[2] < cy < h[3] for h in holes)
    for j in range(len(ys) - 1):
        for i in range(n - 1):
            if not solid(i, j): continue
            q = [j * n + i, j * n + i + 1, (j + 1) * n + i + 1, (j + 1) * n + i]
            f += [tuple(q[::-1]), tuple(side + x for x in q)]
            for (di, dj), (p, r) in {(0, -1): (0, 1), (1, 0): (1, 2), (0, 1): (2, 3), (-1, 0): (3, 0)}.items():
                if not solid(i + di, j + dj): f.append((q[p], q[r], side + q[r], side + q[p]))
    return mesh("slab", v, f)


def pitched(w, d, h, steep, over=.45, end=.4, thick=.16):
    """Two slopes with the ridge along X. Returns the shingles and the white boards along their edges."""
    out = []; trim = []; top = h + d / 2 * steep
    for s in (-1, 1):
        nx, ny = 7, 4; v = []; f = []
        y1 = d / 2 + over; low = top - y1 * steep
        for z in (0, thick):
            for j in range(ny + 1):
                for i in range(nx + 1):
                    t = j / ny; v.append((-w / 2 - end + (w + 2 * end) * i / nx, s * y1 * (1 - t), low + (top - low) * t + z + .02))
        side = (nx + 1) * (ny + 1)
        for j in range(ny):
            for i in range(nx):
                q = [j * (nx + 1) + i, j * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i]; f += [tuple(q), tuple(side + x for x in q[::-1])]
        for i in range(nx): f.append((i, i + 1, side + i + 1, side + i))
        for j in range(ny):
            for i in (0, nx): f.append((j * (nx + 1) + i, (j + 1) * (nx + 1) + i, side + (j + 1) * (nx + 1) + i, side + j * (nx + 1) + i))
        out.append(mesh("slope", v, f))
        a = math.degrees(math.atan(steep)); l = y1 / math.cos(math.radians(a))
        for e in (-1, 1):
            trim.append(box((e * (w / 2 + end + .02), s * y1 / 2, (low + top) / 2 + .05), (.05, l, .26), (-s * a, 0, 0), 0))
        trim.append(box((0, s * (y1 + .02), low + .06), (w + 2 * end + .08, .06, .2), bevel=0))
    out.append(tube([(-w / 2 - end - .02, 0, top + thick + .02), (0, 0, top + thick + .02), (w / 2 + end + .02, 0, top + thick + .02)], [.075] * 3, 8))
    return out, trim


def window(along, at, u, z, w, h, out, open_=False, shutters=False):
    """Frame, sill and glass for a hole with its middle at u, z. out: which way is outside (-1, 1)."""
    p = lambda du, dz, off=0: (u + du, at + out * off, z + dz) if along == 'x' else (at + out * off, u + du, z + dz)
    s = lambda a, b, t: (a, t, b) if along == 'x' else (t, a, b)
    fr = [box(p(k * (w / 2 + .03), 0, .03), s(.10, h + .2, .27), bevel=0) for k in (-1, 1)] + [box(p(0, h / 2 + .05, .03), s(w + .26, .13, .30), bevel=0), box(p(0, -h / 2 - .04, .08), s(w + .34, .09, .42), bevel=0)]
    glass = []
    if not open_:
        fr += [box(p(0, 0), s(.045, h, .05), bevel=0), box(p(0, .02), s(w, .05, .06), bevel=0)]; glass = [box(p(0, 0), s(w, h, .014), bevel=0)]
    else:
        # the lower half pushed up: in you go
        fr += [box(p(0, h * .33, .02), s(w, .05, .05), bevel=0), box(p(0, h * .33 + .16, .02), s(.045, .3, .04), bevel=0)]
    sh = []
    if shutters:
        for k in (-1, 1):
            c = k * (w / 2 + .33)
            sh += [box(p(c, 0, .13), s(.46, h + .12, .035), bevel=0)] + [box(p(c, -h / 2 + (i + .5) * h / 6, .152), s(.36, h / 6 * .6, .03), (22 * out, 0, 0) if along == 'x' else (0, -22 * out, 0), 0) for i in range(6)]
    return fr, glass, sh


def door(x, y, out=-1, ajar=68, wide=1.2, high=2.2, along='x'):
    """The leaf stands open to the inside; the frame round the hole."""
    fr = [box((x + k * (wide / 2 + .04), y, high / 2), (.12, .30, high), bevel=0) for k in (-1, 1)] + [box((x, y, high + .06), (wide + .32, .32, .14), bevel=0)]
    a = math.radians(ajar) * out * -1; hx = x - wide / 2 + .02; c = Vector((hx + math.cos(a) * wide / 2, y - out * .06 + math.sin(a) * wide / 2, high / 2))
    leaf = [box(c, (wide - .04, .055, high - .03), (0, 0, math.degrees(a)), .006, 1)]; q = Matrix.Rotation(a, 3, 'Z')
    for dz in (-.52, .42):
        for dx in (-.26, .26):
            for s in (-1, 1): leaf.append(box(c + q @ Vector((dx, s * .03, dz)), (.36, .018, .78 if dz < 0 else .8), (0, 0, math.degrees(a)), 0))
    knob = [ball(c + q @ Vector((wide / 2 - .12, s * .06, -.08)), .032, sub=1) for s in (-1, 1)]
    return fr, leaf, knob


def finish(name, parts, ao=.46, dist=1.3, soft=()):
    objs = []
    for k, v in parts.items():
        v = flat(v)
        if v: o = join(v, k); objs.append(o if k in soft else crisp(o, 30))
    paints = {"Roof_Roof": speck(.16, 2.5), "Leaf_Bush": speck(.3, 5)}
    for w in ("HouseA_Walls", "Brick_Walls"):  # a little dirt where the walls meet the ground
        paints[w] = lambda p, n: (lambda k: (k, k * .985, k * .96))(1 - .26 * (1 - step(0, .7, p.z)) + noise.noise(p * .8) * .05)
    shade(objs, paints, ao=ao, dist=dist, rays=28, ground=True); export(name, objs)


def chimney(x, y, z0, z1):
    return [slab(x - .38, x + .38, y - .34, y + .34, z0, z1), slab(x - .46, x + .46, y - .42, y + .42, z1, z1 + .14), cyl((x, y, z1 + .1), (x, y, z1 + .5), .14, .12, 10)]


def rail(a, b, z, high=.62, gap=.16):
    a, b = Vector(a), Vector(b); d = b - a; n = max(1, int(d.length / gap)); yaw = math.degrees(math.atan2(d.y, d.x)); m = (a + b) / 2
    return [box((m.x, m.y, z + high), (d.length, .08, .06), (0, 0, yaw), 0), box((m.x, m.y, z + .1), (d.length, .05, .05), (0, 0, yaw), 0)] + [box((*(a + d * (i + .5) / n).xy, z + high / 2 + .04), (.035, .035, high - .06), (0, 0, yaw), 0) for i in range(n)]


def porch(w, y, deep, post_h, posts, roof=True):
    """A deck in front of the door, steps, posts and a little roof of its own."""
    y1 = y - deep; deck = [slab(-w / 2, w / 2, y1, y, 0, .22, step=1.2)] + [box((0, y1 - .16 - i * .28, .15 - i * .08), (1.5, .30, .07), bevel=0) for i in range(2)]
    white = [box((x, y1 + .14, .22 + post_h / 2), (.13, .13, post_h), bevel=.012, seg=1) for x in posts] + [box((x, y1 + .14, .22 + k), (.2, .2, .12), bevel=0) for x in posts for k in (.06, post_h - .05)]
    for a, b in zip(posts, posts[1:]):
        # never across the steps
        for p, q in [(a + .07, b - .07)] if not a < 0 < b else [(a + .07, -.82), (.82, b - .07)]:
            if q - p > .3: white += rail((p, y1 + .14, 0), (q, y1 + .14, 0), .22)
    white += [r for x in (-w / 2 + .1, w / 2 - .1) for r in rail((x, y1 + .2, 0), (x, y - .1, 0), .22)]
    tiles = []
    if roof:
        z0, z1 = .22 + post_h, .22 + post_h + .62; v = []; f = []
        for t in (0, .13):
            for j in range(3):
                for i in range(5): v.append((-w / 2 - .25 + (w + .5) * i / 4, y1 - .3 + (deep + .3) * j / 2, z0 + (z1 - z0) * j / 2 + t))
        for j in range(2):
            for i in range(4): q = [j * 5 + i, j * 5 + i + 1, j * 5 + i + 6, j * 5 + i + 5]; f += [tuple(q[::-1]), tuple(15 + x for x in q)]
        f += [(i, i + 1, 16 + i, 15 + i) for i in range(4)] + [(j * 5 + i, (j + 1) * 5 + i, 15 + (j + 1) * 5 + i, 15 + j * 5 + i) for j in range(2) for i in (0, 4)]
        tiles = [mesh("lean", v, f)]; white += [box((0, y1 + .14, z0 - .06), (w, .14, .16), bevel=0), box((0, y1 - .32, z0 + .05), (w + .54, .05, .2), bevel=0)]
    return deck, white, tiles


# ------------------------------------------------------------------------------------------------ houses

def Cottage():
    """One floor and a loft: 9.2 x 8, a porch as wide as the front, open windows at the sides."""
    reset(); w, d, h, st = 9.2, 8.0, 3.0, .78; F, B = -d / 2 + .1, d / 2 - .1; W = w / 2 - .1
    front = [(-3.65, -2.05, .95, 2.25), (2.05, 3.65, .95, 2.25), (-.6, .6, 0, 2.2)]; back = [(1.4, 2.9, .95, 2.15), (-2.6, -1.4, 0, 2.2)]; side = [(-.75, .75, .85, 2.15)]
    walls = [wall('x', F, -w / 2, w / 2, 0, h, front), wall('x', B, -w / 2, w / 2, 0, h, back)] + [wall('y', s * W, -d / 2 + .2, d / 2 - .2, 0, h, side) for s in (-1, 1)]
    walls += [wall('y', s * W, -d / 2, d / 2, h, h + .01, gable=st) for s in (-1, 1)]
    fr = []; gl = []; sh = []
    for a in ([('x', F, -2.85, 1.6, 1.6, 1.3, -1, False, True), ('x', F, 2.85, 1.6, 1.6, 1.3, -1, False, True), ('x', B, 2.15, 1.55, 1.5, 1.2, 1, False, False)] + [('y', s * W, 0, 1.5, 1.5, 1.3, s, True, True) for s in (-1, 1)]):
        f, g, s = window(*a); fr += f; gl += g; sh += s
    f, leaf, knob = door(0, F); fr += f; f, l2, k2 = door(-2, B, out=1); fr += f; leaf += l2; knob += k2
    roof, trim = pitched(w, d, h, st); fr += trim; deck, white, lean = porch(6.4, -d / 2, 1.9, 2.25, (-3.05, -1.05, 1.05, 3.05)); fr += white; roof += lean
    # the loft over the back half, beams to swing from over the front
    wood = [slab(-W + .1, W - .1, F + .1, B - .1, .0, .06), slab(-W + .1, W - .1, .4, B - .1, h - .16, h)] + deck + [box((x, 0, h - .1), (.16, d - .4, .2), bevel=0) for x in (-3, -1, 1, 3)]
    ch = chimney(2.9, 1.7, h + 1.0, h + 3.5); att = [cyl((s * (w / 2 - .02), 0, h + 1.75), (s * (w / 2 + .05), 0, h + 1.75), .34, seg=20) for s in (-1, 1)]
    finish("Cottage", {"HouseA_Walls": walls, "PaintWhite_Trim": fr + att, "Glass_Panes": gl, "Trim_Shutters": sh, "Door_Doors": leaf, "Gold_Knobs": knob, "Roof_Roof": roof, "Wood_Floor": wood, "Brick_Chimney": ch})


def Townhouse():
    """Two floors: 8.4 x 8.2. A ladder through the ceiling, a balcony over the door, a round window under the roof."""
    reset(); w, d, h, st = 8.4, 8.2, 5.6, .85; F, B = -d / 2 + .1, d / 2 - .1; W = w / 2 - .1; mid = 2.8
    front = [(-3.3, -1.7, .95, 2.25), (1.7, 3.3, .95, 2.25), (-.6, .6, 0, 2.2), (-3.2, -1.8, mid + .75, mid + 2.0), (1.8, 3.2, mid + .75, mid + 2.0), (-.65, .65, mid, mid + 2.15)]
    back = [(-.75, .75, .95, 2.15), (-3, -1.6, mid + .75, mid + 2.0), (1.6, 3, mid + .75, mid + 2.0)]; side = [(-2.4, -1.1, .85, 2.1), (1.1, 2.4, mid + .7, mid + 1.95)]
    walls = [wall('x', F, -w / 2, w / 2, 0, h, front), wall('x', B, -w / 2, w / 2, 0, h, back)] + [wall('y', s * W, -d / 2 + .2, d / 2 - .2, 0, h, side) for s in (-1, 1)] + [wall('y', s * W, -d / 2, d / 2, h, h + .01, gable=st) for s in (-1, 1)]
    fr = []; gl = []; sh = []; zw = mid + 1.375
    for a in ([('x', F, k * 2.5, 1.6, 1.6, 1.3, -1, False, True) for k in (-1, 1)] + [('x', F, k * 2.5, zw, 1.4, 1.25, -1, False, True) for k in (-1, 1)] + [('x', B, 0, 1.55, 1.5, 1.2, 1, False, False)] + [('x', B, k * 2.3, zw, 1.4, 1.25, 1, k > 0, False) for k in (-1, 1)]
              + [('y', s * W, -1.75, 1.475, 1.3, 1.25, s, True, False) for s in (-1, 1)] + [('y', s * W, 1.75, mid + 1.325, 1.3, 1.25, s, False, False) for s in (-1, 1)]):
        f, g, s = window(*a); fr += f; gl += g; sh += s
    f, leaf, knob = door(0, F); fr += f; fr += [box((k * .69, F, mid + 1.07), (.12, .3, 2.15), bevel=0) for k in (-1, 1)] + [box((0, F, mid + 2.2), (1.6, .32, .14), bevel=0)]
    fr += [box((0, s * (d / 2 + .01), mid - .05), (w + .06, .05, .18), bevel=0) for s in (-1, 1)] + [box((s * (w / 2 + .01), 0, mid - .05), (.05, d + .06, .18), bevel=0) for s in (-1, 1)] + [box((sx * (w / 2), sy * (d / 2), h / 2), (.2, .2, h), bevel=0) for sx in (-1, 1) for sy in (-1, 1)]
    roof, trim = pitched(w, d, h, st); fr += trim
    # the porch's roof is the balcony
    deck, white, _ = porch(3.6, -d / 2, 1.7, 2.36, (-1.65, 1.65), roof=False); fr += white; y1 = -d / 2 - 1.7; bal = [slab(-1.9, 1.9, y1 - .1, -d / 2, mid - .22, mid)]
    fr += rail((-1.82, y1 - .02, 0), (1.82, y1 - .02, 0), mid) + [r for x in (-1.82, 1.82) for r in rail((x, y1, 0), (x, -d / 2 - .05, 0), mid)]
    hole = (2.2, 3.7, 1.6, 3.3); wood = [slab(-W + .1, W - .1, F + .1, B - .1, 0, .06), slab(-W + .1, W - .1, F + .1, B - .1, mid - .16, mid, [hole])] + deck + bal
    wood += [box((x, 3.0, 1.75), (.07, .09, 3.6), (0, 0, 0), 0) for x in (2.6, 3.3)] + [box((2.95, 3.0, .35 + i * .36), (.7, .06, .06), bevel=0) for i in range(9)]
    ch = chimney(-2.6, 1.5, h + 1.4, h + 4.0); att = [cyl((s * (w / 2 - .02), 0, h + 1.9), (s * (w / 2 + .05), 0, h + 1.9), .38, seg=20) for s in (-1, 1)]
    finish("Townhouse", {"HouseA_Walls": walls, "PaintWhite_Trim": fr + att, "Glass_Panes": gl, "Trim_Shutters": sh, "Door_Doors": leaf, "Gold_Knobs": knob, "Roof_Roof": roof, "Wood_Floor": wood, "Brick_Chimney": ch})


def ware(at, s, kind, colour, goods, n):
    """What stands on a shop's shelf: tins, bottles, packets with a label, or jars. s: which way it faces (-1: the front)."""
    x, y, z = at; c = goods[colour]
    if kind == 0:  # tins, the back ones two high
        for dx, up in ((-.085, 0), (.085, 0), (0 if n % 2 else -.085, .125)):
            c.append(cyl((x + dx, y, z + up + .012), (x + dx, y, z + up + .108), .062, seg=8)); goods["Tin"].append(cyl((x + dx, y, z + up), (x + dx, y, z + up + .12), .058, seg=8))
    elif kind == 1:  # bottles
        for dx in (-.08, .07):
            c.append(lathe([(0, 0), (.042, 0), (.042, .16), (.016, .215), (.016, .25)], seg=7)); c[-1].location = (x + dx, y, z)
            goods["White"] += [cyl((x + dx, y, z + .245), (x + dx, y, z + .272), .02, seg=6), cyl((x + dx, y, z + .05), (x + dx, y, z + .125), .0435, seg=8)]
    elif kind == 2:  # packets, a bit crooked
        for dx, h, t in ((-.09, .3, 4), (.09, .27, -5)):
            c.append(box((x + dx, y, z + h / 2), (.16, .075, h), rot=(0, 0, t), bevel=0)); goods["White"].append(box((x + dx, y, z + h * .52), (.12, .079, h * .34), rot=(0, 0, t), bevel=0))
            goods["Tin"].append(box((x + dx, y, z + h * .85), (.09, .079, .025), rot=(0, 0, t), bevel=0))
    else:  # jars
        for dx in (-.095, .095):
            c.append(lathe([(0, 0), (.066, 0), (.07, .13), (.052, .155)], seg=8)); c[-1].location = (x + dx, y, z)
            goods["Tin"].append(cyl((x + dx, y, z + .15), (x + dx, y, z + .185), .058, seg=8)); goods["White"].append(cyl((x + dx, y, z + .045), (x + dx, y, z + .11), .0715, seg=8))


def Store():
    """A corner shop: brick, 10 x 9, two big windows, a striped awning, shelves inside, a flat roof to run over and a ladder up at the back."""
    reset(); w, d, h = 10.0, 9.0, 4.0; F, B = -d / 2 + .12, d / 2 - .12; W = w / 2 - .12
    front = [(-4.4, -1.1, .7, 2.75), (1.1, 4.4, .7, 2.75), (-.75, .75, 0, 2.5)]
    walls = [wall('x', F, -w / 2, w / 2, 0, h + .75, front, .24), wall('x', B, -w / 2, w / 2, 0, h + .55, [(2.2, 3.4, 0, 2.2)], .24)] + [wall('y', s * W, -d / 2 + .24, d / 2 - .24, 0, h + .55, [(-.8, .8, 1.5, 2.6)], .24) for s in (-1, 1)]
    fr = []; gl = []; dark = []
    for k in (-1, 1):
        c = k * 2.75; gl.append(box((c, F, 1.725), (3.3, .016, 2.05), bevel=0))
        dark += [box((c + x, F, 1.725), (.08, .3, 2.05), bevel=0) for x in (-1.65, 0, 1.65)] + [box((c, F, z), (3.4, .34, .1), bevel=0) for z in (.68, 2.78)]
        f, g, _ = window('y', k * W, 0, 2.05, 1.6, 1.1, k); fr += f; gl += g
    dark += [box((k * .79, F, 1.25), (.09, .32, 2.5), bevel=0) for k in (-1, 1)] + [box((0, F, 2.54), (1.68, .34, .1), bevel=0)]
    # the awning: eleven stripes, hanging out over the pavement
    red = []; white = []
    for i in range(11):
        x = -4.75 + 9.5 * (i + .5) / 11; z0, z1, y0, y1 = 2.62, 3.22, -d / 2 - 1.35, -d / 2 - .02; hw = 9.5 / 22
        v = [(x - hw, y0, z0), (x + hw, y0, z0), (x + hw, y1, z1), (x - hw, y1, z1), (x - hw, y0, z0 - .22), (x + hw, y0, z0 - .22)]; v += [(a, b + .02, c - .03) for a, b, c in v]
        (red if i % 2 == 0 else white).append(mesh("s", v, [(0, 1, 2, 3), (4, 5, 1, 0), (9, 8, 7, 6), (6, 7, 11, 10), (4, 0, 6, 10), (1, 5, 11, 7), (5, 4, 10, 11), (3, 2, 8, 9), (0, 3, 9, 6), (2, 1, 7, 8)]))
    metal = [cyl((x, -d / 2 - 1.3, 2.6), (x, -d / 2 - .02, 2.35), .02, seg=6) for x in (-4.6, 0, 4.6)]
    # up the back, and over the edge
    metal += [cyl((x, d / 2 + .12, 0), (x, d / 2 + .12, h + 1.2), .03, seg=6) for x in (-3.3, -2.7)] + [cyl((-3.3, d / 2 + .12, .3 + i * .36), (-2.7, d / 2 + .12, .3 + i * .36), .022, seg=6) for i in range(13)]
    metal += [box((2.4, 1.6, h + .55), (1.7, 1.3, .9), bevel=.03, seg=1), cyl((2.4, 1.6, h + 1.0), (2.4, 1.6, h + 1.08), .48, seg=16), box((-2.6, -1.2, h + .35), (1.0, .9, .5), bevel=.03, seg=1)]
    cap = [box((0, s * (d / 2 - .12), h + (.78 if s < 0 else .58)), (w + .16, .4, .09), bevel=0) for s in (-1, 1)] + [box((s * (w / 2 - .12), 0, h + .58), (.4, d - .4, .09), bevel=0) for s in (-1, 1)]
    sign = [box((0, -d / 2 - .06, 3.72), (6.2, .12, .82), bevel=.02, seg=1)]
    f, leaf, knob = door(2.8, B, out=1); fr += f
    floor = [slab(-W + .12, W - .12, F + .12, B - .12, 0, .05)]; roof = [slab(-W + .1, W - .1, F + .1, B - .1, h - .2, h)]
    wood = [slab(-3.9, -2.9, -1.6, 1.8, .05, .98, step=1.7), box((-3.4, .1, 1.01), (1.15, 3.55, .07), bevel=0)]; goods = {"Red": [], "Yellow": [], "NeonGreen": [], "White": [], "Tin": []}
    for r in range(2):
        y = .2 + r * 2.0
        wood += [box((1.4, y, .85), (3.6, .05, 1.6), bevel=0)] + [box((1.4, y, .12 + k * .48), (3.6, .6, .045), bevel=0) for k in range(4)] + [box((1.4 + s * 1.8, y, .85), (.05, .62, 1.62), bevel=0) for s in (-1, 1)]
        for k in range(3):
            for i in range(9):
                for s in (-1, 1): ware((-.15 + i * .385, y + s * .17, .1425 + k * .48), s, (i // 2 + k * 2 + r + (s > 0)) % 4, ("Red", "Yellow", "NeonGreen")[(i + k + r + (s > 0)) % 3], goods, i)
    finish("Store", {"Brick_Walls": walls, "PaintWhite_Trim": fr + white + cap + goods["White"], "HullDark_Frames": dark, "Glass_Panes": gl, "Red_Awning": red + goods["Red"], "Yellow_Sign": sign + goods["Yellow"], "Jungle_Goods": goods["NeonGreen"], "Metal_Bits": metal + goods["Tin"], "Door_Doors": leaf, "Gold_Knobs": knob, "Concrete_Roof": roof + floor, "Wood_Shelves": wood})


# ------------------------------------------------------------------------------------------------ gardens and streets

def PicketFence():
    """2.4 m of it, along X."""
    reset(); b = []
    for i in range(12):
        x = -1.2 + (i + .5) * .2; v = [(x + a * .055, y, z) for y in (-.012, .012) for a, z in ((-1, .06), (1, .06), (1, .74), (0, .84), (-1, .74))]
        b.append(mesh("p", v, [(4, 3, 2, 1, 0), (5, 6, 7, 8, 9)] + [(k, (k + 1) % 5, 5 + (k + 1) % 5, 5 + k) for k in range(5)]))
    b += [box((0, .03, z), (2.4, .03, .07), bevel=0) for z in (.24, .60)] + [box((x, .04, .44), (.09, .09, .88), bevel=0) for x in (-1.16, 1.16)]
    finish("PicketFence", {"PaintWhite_Fence": b}, dist=.4)


def Mailbox():
    reset(); b = lathe([(.0, -.24), (.10, -.24), (.10, .24), (0, .24)], 16); b.rotation_euler = (math.radians(90), 0, 0); b.location = (0, 0, .98)
    finish("Mailbox", {"Blue_Box": [b, box((0, 0, .93), (.2, .48, .12), bevel=0)], "Wood_Post": [box((0, 0, .45), (.09, .09, .9), bevel=0), box((0, 0, .85), (.16, .4, .04), bevel=0)], "Red_Flag": [box((.115, .02, 1.08), (.012, .03, .2), bevel=0), box((.115, .07, 1.15), (.012, .1, .07), bevel=0)]}, dist=.3)


def Bush():
    """A round one: 1.2 m wide, .9 high."""
    reset(); random.seed(5); r = random.random
    b = fuse([ball((0, 0, .42), (.45, .42, .42))] + [ball((.42 * math.cos(a) * (.7 + .4 * r()), .42 * math.sin(a) * (.7 + .4 * r()), .28 + .3 * r()), .24 + .1 * r()) for a in [k * .7 for k in range(9)]], "Leaf_Bush", .05, 2, 620, .05, 5)
    finish("Bush", {"Leaf_Bush": [b]}, dist=.5, soft=("Leaf_Bush",))


def Hydrant():
    reset(); b = lathe([(0, 0), (.17, 0), (.17, .05), (.115, .07), (.115, .46), (.14, .48), (.14, .52), (.11, .56), (.06, .64), (.035, .65), (.035, .70), (0, .70)], 14)
    caps = [cyl((s * .09, 0, .36), (s * .20, 0, .36), .055, seg=10) for s in (-1, 1)] + [cyl((0, -.09, .34), (0, -.21, .34), .07, seg=10)]
    finish("Hydrant", {"Red_Body": [b] + caps, "Metal_Caps": [cyl((s * .20, 0, .36), (s * .225, 0, .36), .04, seg=6) for s in (-1, 1)] + [cyl((0, -.21, .34), (0, -.235, .34), .05, seg=6)]}, dist=.3)


def Fountain():
    """Two bowls and a jet: 4 m across. The water is at .42 and 1.52."""
    reset(); stone = [lathe([(0, 0), (2.05, 0), (2.05, .12), (1.95, .16), (1.95, .46), (2.06, .50), (2.06, .58), (1.74, .58), (1.70, .50), (1.70, .16), (0, .16)], 36), lathe([(.42, .16), (.30, .34), (.17, .55), (.15, 1.05), (.24, 1.18), (.55, 1.30), (.88, 1.46), (.95, 1.58), (.88, 1.60), (.70, 1.48), (.3, 1.40), (0, 1.40)], 24), lathe([(.10, 1.4), (.07, 1.75), (.14, 1.84), (.07, 1.92), (0, 1.93)], 14)]
    water = [cyl((0, 0, .40), (0, 0, .42), 1.72, seg=32), cyl((0, 0, 1.50), (0, 0, 1.52), .78, seg=24)]
    finish("Fountain", {"Concrete_Bowls": stone, "Water_Pools": water}, dist=.8)


def QuarterPipe():
    """3.6 wide, 1.5 high, the top at the back (+Y): roll up it from -Y."""
    reset(); r = 2.0; n = 9; w = 1.8; pts = [(-r + r * math.sin(a) + .0, r - r * math.cos(a)) for a in [math.acos(1 - 1.5 / r) * i / n for i in range(n + 1)]]; top = pts[-1][0] + 1.1
    prof = pts + [(top, 1.5), (top, 0)]; m = len(prof); v = [(s * w, y, z) for s in (-1, 1) for y, z in prof]
    f = [(k, (k + 1) % m, m + (k + 1) % m, m + k) for k in range(m)]; body = mesh("q", v, f + [tuple(range(m))[::-1], tuple(range(m, 2 * m))])
    finish("QuarterPipe", {"Plank_Ramp": [body], "Metal_Coping": [cyl((-w, pts[-1][0], 1.5), (w, pts[-1][0], 1.5), .045, seg=10)]}, dist=.8)


def Slide():
    """A playground slide: a little tower with a roof, a ladder at the back (+Y), a chute that ends .25 over the ground at -Y."""
    reset(); wood = [box((sx * .6, sy * .6 + .9, 1.45), (.11, .11, 2.9), bevel=0) for sx in (-1, 1) for sy in (-1, 1)] + [slab(-.65, .65, .25, 1.55, 1.62, 1.72)] + [box((0, 1.62, .3 + i * .3), (1.1, .08, .07), bevel=0) for i in range(5)]
    red = [mesh("r", [(-.95, .05, 2.8), (.95, .05, 2.8), (.95, 1.75, 2.8), (-.95, 1.75, 2.8), (0, .9, 3.6)], [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4), (3, 2, 1, 0)])]
    path = [(.3, 1.72), (-.2, 1.66), (-1.4, .95), (-2.5, .36), (-3.1, .25), (-3.6, .25)]; prof = [(-.42, .22), (-.38, 0), (.38, 0), (.42, .22), (.46, .22), (.41, -.05), (-.41, -.05), (-.46, .22)]
    v = [(x, y, z + dz) for y, z in path for x, dz in prof]; f = [(j * 8 + k, j * 8 + (k + 1) % 8, (j + 1) * 8 + (k + 1) % 8, (j + 1) * 8 + k) for j in range(5) for k in range(8)] + [tuple(range(8)), tuple(range(40, 48))[::-1]]
    leg = [box((0, -3.0, .1), (.5, .08, .2), bevel=0), box((0, -1.6, .5), (.08, .08, 1.0), bevel=0)]
    finish("Slide", {"Wood_Tower": wood, "Red_Roof": red + [box((s * .62, .9, 2.0), (.04, 1.1, .5), bevel=0) for s in (-1, 1)], "Yellow_Chute": [mesh("c", v, f)], "Metal_Legs": leg}, dist=.8)


ALL = {k: v for k, v in list(globals().items()) if callable(v) and k[0].isupper() and getattr(v, "__module__", "") == "__main__"}
if __name__ == "__main__":
    want = sys.argv[1:]
    for k, f in ALL.items():
        if not want or k in want: f()

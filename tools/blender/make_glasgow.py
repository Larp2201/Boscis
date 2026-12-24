"""Duke Street: the pieces the tenements are put together from (columns of three windows, bays, corner turrets, cornices, chimneys, doorways),
the church tower, and what drives and stands there.
Run: python3 tools/blender/make_glasgow.py [Name ...]   (pip install bpy)
Front = -Y (Unity's +Z). A column starts (z = 0) where the shops stop and is three floors of 3.3 m high; the wall is at y = 0."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
from kit import _only
from make_props import cyl, lathe, crisp, speck
from make_town import mesh, finish

FLOOR, TOP = 3.3, 10.25


class Kit:
    """Faces per material, laid by hand: every quad is anticlockwise when you look at it."""
    def __init__(self): self.parts = {}; self.m = Matrix.Identity(4)
    def at(self, x=0, y=0, z=0, turn=0): self.m = Matrix.Translation(V((x, y, z))) @ Matrix.Rotation(math.radians(turn), 4, "Z"); return self
    def face(self, mat, *pts):
        v, f = self.parts.setdefault(mat, ([], [])); b = len(v); v += [tuple(self.m @ V(p)) for p in pts]; f.append(tuple(range(b, b + len(pts))))
    def wall(self, mat, x0, x1, z0, z1, y=0.0): self.face(mat, (x0, y, z0), (x1, y, z0), (x1, y, z1), (x0, y, z1))
    def box(self, mat, x0, x1, y0, y1, z0, z1, skip="b"):
        """y0 is the front. skip: f(ront) b(ack) l(eft) r(ight) t(op) u(nder)."""
        c = lambda x, y, z: (x, y, z)
        if "f" not in skip: self.face(mat, c(x0, y0, z0), c(x1, y0, z0), c(x1, y0, z1), c(x0, y0, z1))
        if "b" not in skip: self.face(mat, c(x1, y1, z0), c(x0, y1, z0), c(x0, y1, z1), c(x1, y1, z1))
        if "l" not in skip: self.face(mat, c(x0, y1, z0), c(x0, y0, z0), c(x0, y0, z1), c(x0, y1, z1))
        if "r" not in skip: self.face(mat, c(x1, y0, z0), c(x1, y1, z0), c(x1, y1, z1), c(x1, y0, z1))
        if "t" not in skip: self.face(mat, c(x0, y0, z1), c(x1, y0, z1), c(x1, y1, z1), c(x0, y1, z1))
        if "u" not in skip: self.face(mat, c(x0, y1, z0), c(x1, y1, z0), c(x1, y0, z0), c(x0, y0, z0))
    def run(self, mat, prof, x0, x1, ends=True, caps=True):
        """A moulding along X. prof: (how far it sticks out, height), from the bottom up; ends are bent back to the wall."""
        for (a, z), (b, w) in zip(prof, prof[1:]): self.face(mat, (x0 - a * ends, -a, z), (x1 + a * ends, -a, z), (x1 + b * ends, -b, w), (x0 - b * ends, -b, w))
        if not ends or not caps: return
        for (a, z), (b, w) in zip(prof, prof[1:]):
            self.face(mat, (x0 - a, 0, z), (x0 - a, -a, z), (x0 - b, -b, w), (x0 - b, 0, w)); self.face(mat, (x1 + a, -a, z), (x1 + a, 0, z), (x1 + b, 0, w), (x1 + b, -b, w))
    def done(self, name, dist=.7, ao=.4, soft=(), extra=None, paints=None):
        objs = []
        for mat, (v, f) in self.parts.items():
            me = bpy.data.meshes.new(mat); me.from_pydata(v, [], f); me.validate(); me.update(); o = bpy.data.objects.new(mat, me); bpy.context.collection.objects.link(o)
            bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.0008); bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=.0005); bm.to_mesh(me); bm.free(); o.name = mat; o.data.name = mat; crisp(o, 28); objs.append(o)
        for mat, o in (extra or {}).items(): objs.append(crisp(join(o, mat), 32))
        shade(objs, paints, ao=ao, dist=dist, rays=48); export(name, objs)


STONE = "BlondSandstone_Wall"
SILL = [(.0, -.17), (.05, -.15), (.13, -.09), (.13, 0), (0, .015)]
HEAD = [(.04, 0), (.05, .05), (.12, .09), (.17, .15), (.17, .20), (0, .25)]


def sash(k, x0, x1, z0, z1, deep=.17):
    """A white sash window at the back of its hole: the upper half in front of the lower one."""
    w = .07; mid = (z0 + z1) / 2 + .02; W = "White_Sash"; G = "Pane_Glass"
    for a, b, y in ((mid, z1, deep), (z0, mid, deep + .045)):
        k.wall(W, x0, x0 + w, a, b, y); k.wall(W, x1 - w, x1, a, b, y); k.wall(W, x0 + w, x1 - w, b - w * .8, b, y); k.wall(W, x0 + w, x1 - w, a, a + w, y)
        k.wall(G, x0 + w, x1 - w, a + w, b - w * .8, y + .03)
    k.face(W, (x0, deep + .045, mid), (x1, deep + .045, mid), (x1, deep, mid), (x0, deep, mid))


def pierced(k, x0, x1, z0, z1, holes, deep=.24, band=.0):
    """A wall with holes in it, and the insides of the holes."""
    xs = sorted({x0, x1} | {round(e, 4) for h in holes for e in (h[0], h[1])}); zs = sorted({z0, z1} | {round(e, 4) for h in holes for e in (h[2], h[3])})
    for a, b in zip(xs, xs[1:]):
        for c, d in zip(zs, zs[1:]):
            if any(h[0] - .001 <= a and b <= h[1] + .001 and h[2] - .001 <= c and d <= h[3] + .001 for h in holes): continue
            k.wall(STONE, a, b, c, d)
    for a, b, c, d in holes:
        k.face(STONE, (a, 0, c), (a, 0, d), (a, deep, d), (a, deep, c)); k.face(STONE, (b, deep, c), (b, deep, d), (b, 0, d), (b, 0, c))
        k.face(STONE, (a, 0, d), (b, 0, d), (b, deep, d), (a, deep, d)); k.face(STONE, (a, deep, c), (b, deep, c), (b, 0, c), (a, 0, c))


def around(k, x0, x1, z0, z1, style):
    """The dressed stones round a hole. style 2: a cornice on brackets and a pediment, 1: a cornice, 0: a plain edge."""
    w, o = .15, .05; S = STONE
    for a, b in ((x0 - w, x0), (x1, x1 + w)): k.box(S, a, b, -o, 0, z0, z1 + w, "btu")
    k.box(S, x0, x1, -o, 0, z1, z1 + w, "blrt")
    k.at_z = z0
    k.run(S, [(p, z + z0) for p, z in SILL], x0 - w, x1 + w)
    for x in (x0 - .07, x1 + .07): k.box(S, x - .06, x + .06, -.09, 0, z0 - .36, z0 - .15, "bt")
    if style:
        t = z1 + w; k.run(S, [(p, z + t + (.16 if style > 1 else 0)) for p, z in HEAD], x0 - w, x1 + w)
        if style > 1:
            k.box(S, x0 - w, x1 + w, -.05, 0, t, t + .16, "bt")
            for x in (x0 - .08, x1 + .08): k.face(S, (x - .06, -.06, t - .22), (x + .06, -.06, t - .22), (x + .06, -.16, t + .16), (x - .06, -.16, t + .16)); k.face(S, (x - .06, 0, t - .22), (x - .06, -.06, t - .22), (x - .06, -.16, t + .16), (x - .06, 0, t + .16)); k.face(S, (x + .06, -.06, t - .22), (x + .06, 0, t - .22), (x + .06, 0, t + .16), (x + .06, -.16, t + .16))
        if style > 2:
            a, b, m, h, u = x0 - w - .15, x1 + w + .15, (x0 + x1) / 2, .42, t + .41
            k.face(S, (a, -.17, u), (b, -.17, u), (m, -.17, u + h)); k.face(S, (b, -.17, u), (b, 0, u), (m, 0, u + h), (m, -.17, u + h)); k.face(S, (a, 0, u), (a, -.17, u), (m, -.17, u + h), (m, 0, u + h))


BAND = [(0, -.02), (.05, .02), (.05, .13), (0, .16)]


def column(name, w, wide, two=False, tops=(3, 1, 0), blind=False):
    reset(); k = Kit(); holes = []
    for f in range(3):
        z0, z1 = f * FLOOR + .82, f * FLOOR + 2.78
        gaps = [(-wide - .13, -.13), (.13, wide + .13)] if two else [(-wide / 2, wide / 2)]
        holes += [(a, b, z0, z1) for a, b in gaps]
        around(k, gaps[0][0], gaps[-1][1], z0, z1, tops[f])
        if two: k.box(STONE, -.09, .09, -.03, 0, z0, z1, "btu"); 
        if not blind:
            for a, b in gaps: sash(k, a, b, z0, z1)
        else: k.wall(STONE, gaps[0][0], gaps[0][1], z0, z1, .1)
        if f: k.run(STONE, [(p, z + f * FLOOR) for p, z in BAND], -w / 2, w / 2, False)
    pierced(k, -w / 2, w / 2, 0, TOP, holes, .11 if blind else .24)
    k.done(name)


def TenOne(): column("TenOne", 2.4, 1.05)
def TenOneB(): column("TenOneB", 2.4, 1.05, tops=(2, 1, 1))
def TenTwo(): column("TenTwo", 3.2, .86, True, (2, 1, 0))
def TenBlind(): column("TenBlind", 2.0, .9, tops=(1, 0, 0), blind=True)


def facets(k, pts, holes, top, wall_half, base):
    """Walls between the points of a bay (seen from above, from left to right), each with its window on every floor."""
    for i, (p, q) in enumerate(zip(pts, pts[1:])):
        dx, dy = q[0] - p[0], q[1] - p[1]; l = math.hypot(dx, dy); g = holes[i]; k.at((p[0] + q[0]) / 2, (p[1] + q[1]) / 2, 0, math.degrees(math.atan2(dy, dx)))
        hs = [(-g / 2, g / 2, f * FLOOR + .82, f * FLOOR + 2.78) for f in range(3)]
        pierced(k, -l / 2, l / 2, base, top, hs)
        for f in range(3):
            z0, z1 = hs[f][2:]; sash(k, -g / 2, g / 2, z0, z1, .13)
            if g > .8: k.box(STONE, -g / 2, g / 2, -.035, 0, z0 - .62, z0 - .22, "b")  # the panel under the window
        k.at()
    for f in range(3):
        ringed(k, pts, [(p, z + f * FLOOR + .82) for p, z in [(-.05, -.14), (.07, -.09), (.07, 0), (-.05, .01)]])
        ringed(k, pts, [(p, z + f * FLOOR + 2.86) for p, z in [(-.05, 0), (.05, .04), (.09, .12), (.09, .17), (-.05, .2)]])


def ringed(k, pts, prof):
    """A moulding round a bay: prof = (outwards, height). Outwards goes away from the middle of the bay."""
    def out(o):
        r = []
        for i, p in enumerate(pts):
            ns = []
            for a, b in zip(pts, pts[1:]):
                if p in (a, b): d = V((b[0] - a[0], b[1] - a[1])).normalized(); ns.append(V((d.y, -d.x)))
            n = sum(ns, V((0, 0))).normalized(); c = max(.3, n.dot(ns[0])); r.append((p[0] + n.x * o / c, p[1] + n.y * o / c))
        r[0] = (r[0][0], 0); r[-1] = (r[-1][0], 0)
        return r
    for (a, z), (b, w) in zip(prof, prof[1:]):
        A, B = out(a), out(b)
        for i in range(len(pts) - 1): k.face(STONE, (*A[i], z), (*A[i + 1], z), (*B[i + 1], w), (*B[i], w))
    return out


def bay(name, bi, bo, d, half, gaps, tall=0.0):
    reset(); k = Kit(); pts = [(-bo, 0), (-bi, -d), (bi, -d), (bo, 0)]; top = TOP + tall
    facets(k, pts, gaps, top, half, .12)
    for s in (-1, 1):  # the wall next to it
        if half > bo: a, b = sorted((s * bo, s * half)); k.wall(STONE, a, b, 0, TOP); [k.run(STONE, [(p, z + f * FLOOR) for p, z in BAND], a, b, False) for f in (1, 2)]
    out = ringed(k, pts, [(-.55, -.42), (-.3, -.34), (-.22, -.16), (-.02, .02), (.05, .06), (.05, .16), (0, .2)])  # what it rests on
    ringed(k, pts, [(0, top - .32), (.05, top - .28), (.05, top - .1), (.2, top + .02), (.24, top + .1), (.24, top + .18), (.05, top + .22), (.05, top + .5), (-.05, top + .5)])
    T = out(-.05); k.face(STONE, *[(*p, top + .5) for p in T])
    k.done(name, dist=.8)


def TenBay(): bay("TenBay", .92, 1.62, .78, 1.9, (.62, 1.22, .62))
def TenCorner(): bay("TenCorner", 1.02, 1.84, 1.0, 1.84, (.74, 1.34, .74))


def TenCornice():
    """Seven metres of the edge of the roof."""
    reset(); k = Kit(); L = 3.5
    k.run(STONE, [(0, -.34), (.05, -.3), (.05, -.16), (.1, -.12), (.1, 0), (.3, .03), (.36, .12), (.36, .2), (0, .26)], -L, L, False)
    for i in range(18): x = -L + (i + .5) * 7 / 18; k.box(STONE, x - .09, x + .09, -.22, -.1, -.11, .015, "bt")
    for s in (-1, 1): k.face(STONE, *[(s * L, -p, z) for p, z in [(0, -.34), (.05, -.3), (.05, -.16), (.1, -.12), (.1, 0), (.3, .03), (.36, .12), (.36, .2), (0, .26)]][::s])
    k.done("TenCornice", dist=.4)


def TenStack():
    """A chimney with five pots, across the ridge: 2 m high, 3.2 m long (Y), .8 wide."""
    reset(); k = Kit(); S = STONE
    k.box(S, -.4, .4, -1.6, 1.6, -.6, 1.75, "ut"); k.box(S, -.46, .46, -1.66, 1.66, .55, .68, ""); k.box(S, -.46, .46, -1.66, 1.66, 1.62, 1.75, "t"); k.box(S, -.54, .54, -1.74, 1.74, 1.75, 1.95, "")
    def pot(y, r, h): 
        o = lathe([(r * 1.1, 0), (r * .82, h * .2), (r * .74, h * .78), (r, h * .86), (r, h), (r * .6, h), (r * .6, h * .9)], 7); o.data.transform(Matrix.Translation(V((0, y, 1.94)))); return o
    pots = [pot(-1.3 + i * .65, .2 if i % 2 else .18, .72 if i != 3 else .5) for i in range(5)]
    k.done("TenStack", dist=.5, extra={"Planter_Pots": pots})


def TenClose():
    """Round the way into a close: 2 m wide, 2.9 high."""
    reset(); k = Kit(); S = STONE
    for s in (-1, 1):
        a, b = sorted((s * 1.0, s * 1.26)); k.box(S, a, b, -.16, 0, 0, 2.95, "btu"); k.box(S, a - .03, b + .03, -.21, 0, 0, .38, "bu"); k.box(S, a - .03, b + .03, -.21, 0, 2.62, 2.74, "b")
        k.box(S, a + .06, b - .06, -.185, -.16, .55, 2.45, "b")
        k.face(S, (a, -.17, 2.95), (b, -.17, 2.95), (b, -.34, 3.35), (a, -.34, 3.35)); k.face(S, (a, 0, 2.95), (a, -.17, 2.95), (a, -.34, 3.35), (a, 0, 3.35)); k.face(S, (b, -.17, 2.95), (b, 0, 2.95), (b, 0, 3.35), (b, -.34, 3.35))
    k.box(S, -1.0, 1.0, -.12, 0, 2.9, 3.35, "blr"); k.run(S, [(p + .1, z + 3.35) for p, z in [(0, 0), (.16, .04), (.28, .14), (.28, .24), (-.1, .32)]], -1.26, 1.26)
    k.face(S, (-.13, -.13, 2.84), (.13, -.13, 2.84), (.19, -.24, 3.35), (-.19, -.24, 3.35)); k.face(S, (-.13, 0, 2.84), (-.13, -.13, 2.84), (-.19, -.24, 3.35), (-.19, 0, 3.35)); k.face(S, (.13, -.13, 2.84), (.13, 0, 2.84), (.19, 0, 3.35), (.19, -.24, 3.35))
    k.done("TenClose", dist=.5)


def ShopCorbel():
    """The carved bracket between two shop signs. z = 0 is the bottom of the sign."""
    reset(); k = Kit(); S = STONE; w = .13
    side = [(.0, -.3), (.1, -.26), (.17, -.12), (.15, .1), (.2, .3), (.33, .5), (.42, .68), (.42, .8)]
    for (a, z), (b, y) in zip(side, side[1:]):
        k.face(S, (-w, -a, z), (w, -a, z), (w, -b, y), (-w, -b, y)); k.face(S, (-w, 0, z), (-w, -a, z), (-w, -b, y), (-w, 0, y)); k.face(S, (w, -a, z), (w, 0, z), (w, 0, y), (w, -b, y))
    k.box(S, -w - .05, w + .05, -.48, 0, .8, .92, "b")
    k.done("ShopCorbel", dist=.4)


def roof(name, prof, seg, drum, windows):
    reset(); k = Kit(); d = [lathe(prof, seg)]; h = drum
    for o in d: o.data.transform(Matrix.Rotation(math.pi / seg, 4, "Z"))
    s = [lathe([(0, 0), (1.95, 0), (1.95, h - .28), (2.05, h - .24), (2.25, h - .08), (2.25, h + .02), (1.8, h + .1)], seg)]
    for o in s: o.data.transform(Matrix.Rotation(math.pi / seg, 4, "Z"))
    z = prof[-1][1]; f = [lathe([(.16, z - .15), (.2, z), (.07, z + .12), (.05, z + .5), (.13, z + .6), (.05, z + .72), (.015, z + 1.35)], 8)]
    ex = {"Slate_Roof": d, STONE: s, "Zinc_Finial": f}
    if windows:
        fr, gl = [], []
        for a in (-45, 0, 45):
            q = Matrix.Rotation(math.radians(a), 4, "Z")
            for o, l in ((ring((0, -1.75, h + .95), .3, .09, (90, 0, 0), 14, 5), fr), (cyl((0, -1.2, h + .95), (0, -1.76, h + .95), .3, seg=14), gl), (cyl((0, -1.1, h + .95), (0, -1.70, h + .95), .42, seg=14), d)): o.data.transform(q); l.append(o)
        ex["White_Frames"] = fr; ex["Pane_Dormers"] = gl
    k.done(name, dist=.8, extra=ex)


def TenDome():
    """The bell on the white corner house."""
    roof("TenDome", [(1.85, .85), (1.78, 1.5), (1.62, 2.1), (1.3, 2.75), (.85, 3.2), (.5, 3.55), (.34, 4.0), (.3, 4.3), (0, 4.32)], 8, .85, True)
def TenSpire(): roof("TenSpire", [(2.0, .5), (1.6, 1.0), (1.05, 2.3), (.5, 3.7), (.08, 4.8), (0, 4.82)], 8, .5, False)


def arch(x0, x1, z0, spring, n=8):
    """The outline of a hole with a round top, anticlockwise from the bottom left."""
    r = (x1 - x0) / 2; m = (x0 + x1) / 2
    return [(x0, z0), (x1, z0)] + [(m + r * math.cos(a), spring + r * math.sin(a)) for a in [math.pi * i / n for i in range(n + 1)]]


def arched(k, x0, x1, z0, spring, zt, glass="Pane_Glass", deep=.35, w=.22, bars=2):
    """A round-topped window with its hole, in a piece of wall from x0 - w to x1 + w and up to zt."""
    r = (x1 - x0) / 2; m = (x0 + x1) / 2; n = 10; S = STONE; pts = [(m + r * math.cos(a), spring + r * math.sin(a)) for a in [math.pi * i / n for i in range(n + 1)]]
    o = [(m + (r + w) * math.cos(a), spring + (r + w) * math.sin(a)) for a in [math.pi * i / n for i in range(n + 1)]]
    for (a, b), (c, d) in zip(zip(pts, pts[1:]), zip(o, o[1:])):
        k.face(S, (a[0], -.07, a[1]), (c[0], -.07, c[1]), (d[0], -.07, d[1]), (b[0], -.07, b[1])); k.face(S, (c[0], -.07, c[1]), (c[0], 0, c[1]), (d[0], 0, d[1]), (d[0], -.07, d[1])); k.face(S, (a[0], deep, a[1]), (a[0], -.07, a[1]), (b[0], -.07, b[1]), (b[0], deep, b[1]))
        k.face(glass, (m, deep, spring), (a[0], deep, a[1]), (b[0], deep, b[1]))
    k.wall(glass, x0, x1, z0, spring, deep)
    for a, b, s in ((x0 - w, x0, 1), (x1, x1 + w, -1)): k.box(S, a, b, -.07, 0, z0, spring, "btu"); e = x0 if s > 0 else x1; k.face(S, *[(e, -.07, z0), (e, -.07, spring), (e, deep, spring), (e, deep, z0)][::s])
    k.face(S, (x0, deep, z0), (x1, deep, z0), (x1, -.07, z0), (x0, -.07, z0)); k.run(S, [(p, z + z0) for p, z in SILL], x0 - w, x1 + w)
    for i in range(1, bars + 1): x = x0 + (x1 - x0) * i / (bars + 1); k.wall("White_Sash", x - .03, x + .03, z0, spring + (r * r - (x - m) ** 2) ** .5, deep - .04)
    for z in (z0 + .04, (z0 + spring) / 2, spring): k.wall("White_Sash", x0, x1, z - .035, z + .035, deep - .045)
    # the wall round the arch
    for s in (-1, 1):
        c = (m + s * (r + w), zt); P = [q for q in o if (q[0] - m) * s >= -1e-6]
        P = P if s > 0 else P[::-1]  # from the side up to the top
        for a, b in zip(P, P[1:]): k.face(S, *[(a[0], 0, a[1]), (c[0], 0, c[1]), (b[0], 0, b[1])][::s])
        if s > 0: k.face(S, (m, 0, spring + r + w), (c[0], 0, zt), (m, 0, zt))
        else: k.face(S, (m, 0, zt), (c[0], 0, zt), (m, 0, spring + r + w))


def ArchWindow():
    """The big windows of the old hall: 2.4 wide, 4.6 high, stands on z = 0."""
    reset(); k = Kit(); arched(k, -.95, .95, .5, 2.9, 4.6); k.wall(STONE, -1.17, 1.17, 0, .5); k.done("ArchWindow", dist=.8)


def ChurchTower():
    """Square, brown and 19 m high: narrow windows, louvres at the top, a point on every corner."""
    reset(); k = Kit(); S = STONE; w = 2.4
    for t in range(4):
        def go(z=0): return k.at(0, 0, z, t * 90)
        go(); q = w
        def front(z0, z1, holes=()): 
            k.m = Matrix.Rotation(math.radians(t * 90), 4, "Z") @ Matrix.Translation(V((0, -q, 0))); pierced(k, -q, q, z0, z1, holes, .3)
            for h in holes: k.wall("Pane_Glass", h[0], h[1], h[2], h[3], .28)
        front(0, 12.2, [(-.4, .4, 5.2, 7.2), (-.4, .4, 9.0, 10.6)])
        k.run(S, [(.22, 0), (.22, .9), (0, 1.15)], -q, q, True, False)
        for z in (4.4, 8.3, 12.2): k.run(S, [(0, z - .2), (.12, z - .1), (.12, z + .06), (0, z + .2)], -q, q, True, False)
        for s in (-1, 1):
            a, b = sorted((s * (q - .62), s * (q + .1))); k.box(S, a, b, -.22, 0, 0, 11.6, "bu"); k.face(S, (a, -.22, 11.6), (b, -.22, 11.6), (b, 0, 12.1), (a, 0, 12.1))
        for x in (-1.05, 1.05):
            arched(k, x - .62, x + .62, 13.2, 15.2, 16.9, "Soot_Louvre", .4, .2, 0)
            for i in range(9): z = 13.3 + i * .25; k.face("Slate_Louvre", (x - .62, .12, z), (x + .62, .12, z), (x + .62, .36, z + .2), (x - .62, .36, z + .2))
            k.wall(S, x - .82, x + .82, 12.2, 13.2)
        for a, b in ((-q, -1.87), (-.23, .23), (1.87, q)): k.wall(S, a, b, 12.2, 16.9)
        k.run(S, [(0, 16.6), (.1, 16.7), (.1, 16.85), (.3, 17.05), (.32, 17.25), (.12, 17.3), (.12, 17.45)], -q, q, True, False)
        for i in range(5): x = -1.9 + i * .95; k.box(S, x - .28, x + .28, -.12, .15, 17.45, 18.05, "u")
    k.at(); k.face("Slate_Roof", (-w, -w, 17.45), (w, -w, 17.45), (w, w, 17.45), (-w, w, 17.45))
    for x in (-1, 1):
        for y in (-1, 1): k.at(x * w, y * w); k.box(S, -.32, .32, -.32, .32, 17.3, 18.6, "u"); [k.face(S, *p) for p in [((-.36, -.36, 18.6), (.36, -.36, 18.6), (0, 0, 20.2)), ((.36, -.36, 18.6), (.36, .36, 18.6), (0, 0, 20.2)), ((.36, .36, 18.6), (-.36, .36, 18.6), (0, 0, 20.2)), ((-.36, .36, 18.6), (-.36, -.36, 18.6), (0, 0, 20.2))]]
    k.done("ChurchTower", dist=.8)


# ------------------------------------------------------------------ what drives and stands in the street

def side(p, w0, w1, z0, z1, bevel=.05, seg=2, cut=None):
    """An outline seen from the side (y, z), as wide as w0 at the bottom and w1 at the top."""
    f = lambda z: w0 + (w1 - w0) * (z - z0) / (z1 - z0); n = len(p); v = [(s * f(z), y, z) for s in (1, -1) for y, z in p]
    o = mesh("s", v, [(k, (k + 1) % n, n + (k + 1) % n, n + k) for k in range(n)] + [tuple(range(n))[::-1], tuple(range(n, 2 * n))])
    if bevel: m = o.modifiers.new("b", "BEVEL"); m.width = bevel; m.segments = seg; m.limit_method = "ANGLE"; m.angle_limit = .35; _only(o); bpy.ops.object.modifier_apply(modifier="b")
    return o


def cut(o, *tools):
    for t in tools:
        m = o.modifiers.new("c", "BOOLEAN"); m.object = t; m.operation = "DIFFERENCE"; m.solver = "EXACT"; _only(o); bpy.ops.object.modifier_apply(modifier="c"); bpy.data.objects.remove(t)
    return o


def wheels(ys, x, r, w, seg=20):
    t = [cyl((s * (x - w), y, r), (s * x, y, r), r, seg=seg, bevel=r * .1) for s in (1, -1) for y in ys]; h = []
    for s in (1, -1):
        for y in ys:
            h += [cyl((s * (x - .01), y, r), (s * (x + .012), y, r), r * .62, r * .52, 14), cyl((s * x, y, r), (s * (x + .035), y, r), r * .2, r * .16, 8)]
    return t, h


def SnubVan():
    """A white van, 4.9 m long, the nose at -Y."""
    reset(); W = .97
    b = side([(-2.42, .42), (-2.46, .72), (-2.38, .98), (-1.72, 1.2), (-1.08, 2.02), (-.8, 2.16), (2.3, 2.2), (2.42, 2.08), (2.46, .42)], W, .84, .42, 2.2, .07, 3)
    cut(b, *[cyl((s * .5, y, .36), (s * 1.3, y, .36), .43, seg=22) for s in (1, -1) for y in (-1.58, 1.42)])
    scr = side([(-1.72, 1.22), (-1.12, 1.99), (-1.04, 1.95), (-1.6, 1.2)], .84, .74, 1.2, 2.0, 0); win = side([(-1.5, 1.24), (-1.06, 1.84), (-.42, 1.86), (-.42, 1.24)], .945, .885, 1.24, 1.86, 0)
    back = [box((s * .4, 2.42, 1.66), (.62, .05, .58), (3, 0, 0), .02) for s in (-1, 1)]
    t, h = wheels((-1.58, 1.42), .95, .345, .23)
    trim = [side([(-2.5, .3), (-2.52, .58), (-2.3, .62), (-2.2, .3)], .95, .95, .3, .6, .03), box((0, 2.44, .46), (1.86, .14, .24), bevel=.04), box((0, 0, .33), (1.6, 4.4, .16), bevel=0), box((0, -2.43, .82), (.95, .04, .16), bevel=.01)] + both(box((.975, -.02, .62), (.035, 2.15, .1), bevel=.015), box((1.06, -1.32, 1.3), (.16, .1, .26), bevel=.035), box((.955, 1.0, 1.32), (.03, 2.1, .03), bevel=0), box((.965, -.6, 1.08), (.03, .16, .035), bevel=.01), box((.955, .5, 1.08), (.03, .16, .035), bevel=.01))
    seams = both(box((.955, -.38, 1.2), (.012, .012, 1.5), (0, 0, 0), 0), box((.95, .72, 1.25), (.012, .012, 1.55), bevel=0), box((.95, -1.0, .9), (.02, .012, .6), bevel=0)) + [box((0, 2.455, 1.25), (.012, .02, 1.6), bevel=0)]
    finish("SnubVan", {"White_Body": [b], "Pane_Glass": [scr, win] + back, "Rubber_Tyres": t, "Metal_Hubs": h, "Black_Trim": trim + seams, "Light_Head": both(ball((.74, -2.36, .93), (.2, .09, .1), (-30, 0, 0), sub=2)), "Red_Tail": both(box((.86, 2.43, 1.0), (.12, .06, .5), bevel=.015)), "Yellow_Plate": [box((0, 2.52, .5), (.52, .012, .12), bevel=0)]}, dist=.4)


def DoubleDecker():
    """A bus with a white face, blue behind and purple at the bottom: 10.6 m long, 4.2 high, the front at -Y."""
    reset(); W = 1.25; L = 5.3
    b = side([(-L + .02, .32), (-L - .05, 1.0), (-L + .02, 2.3), (-L + .28, 3.95), (-L + .55, 4.18), (L - .25, 4.18), (L, 3.95), (L, .32)], W, W - .05, .32, 4.18, .1, 3)
    cut(b, *[cyl((s * .7, y, .48), (s * 1.6, y, .48), .58, seg=22) for s in (1, -1) for y in (-2.9, 2.7)])
    face = side([(-L + .0, .34), (-L - .075, 1.0), (-L - .005, 2.3), (-L + .255, 3.94), (-L + .5, 4.2), (-L + 1.0, 4.2), (-L + 1.9, .34)], W + .012, W - .036, .34, 4.2, .1, 3)
    cut(face, *[cyl((s * .7, -2.9, .48), (s * 1.6, -2.9, .48), .58, seg=22) for s in (1, -1)])
    gl = [side([(-L - .085, 1.05), (-L - .035, 2.12), (-L + .3, 2.12), (-L + .3, 1.05)], 1.12, 1.12, 1.05, 2.12, .03), side([(-L + .06, 2.75), (-L + .235, 3.84), (-L + .6, 3.84), (-L + .6, 2.75)], 1.12, 1.08, 2.75, 3.84, .03), box((0, L - .02, 3.3), (1.9, .07, .7), bevel=.03)]
    post = []
    for s in (1, -1):
        gl += [box((s * (W - .02), .15, 1.72), (.06, 9.0, .95), (0, s * -.7, 0), .02), box((s * (W - .035), .2, 3.28), (.06, 9.4, .92), (0, s * -.7, 0), .02)]
        post += [box((s * (W - .012), -4.35 + i * 1.5, z), (.065, .07, .97), bevel=0) for i in range(7) for z in (1.72, 3.28)]
    door = [box((W + .0, -4.3, 1.25), (.05, .06, 1.95), bevel=0), box((W + .0, -3.72, 1.25), (.05, .06, 1.95), bevel=0)]
    t, h = wheels((-2.9, 2.7), 1.2, .48, .3)
    trim = [box((0, -L - .02, .42), (2.46, .16, .2), bevel=.04), box((0, L, .42), (2.4, .12, .2), bevel=.04), box((0, 0, .36), (2.1, 10.2, .14), bevel=0), box((0, -L + .03, 2.44), (2.06, .16, .46), (-3, 0, 0), .02), box((0, L + .0, 1.6), (1.7, .05, .55), bevel=.01)] + both(tube([(1.18, -L + .06, 2.5), (1.42, -L - .16, 2.4), (1.44, -L - .18, 2.0)], [.025, .025, .025], 6), box((1.44, -L - .18, 1.9), (.2, .09, .36), bevel=.03))
    sash_ = both(side([(.6, .36), (.0, 1.16), (L - .03, 1.16), (L - .03, .36)], W + .008, W + .004, .36, 1.16, 0))[:1]; cut(sash_[0], *[cyl((s * .7, 2.7, .48), (s * 1.6, 2.7, .48), .58, seg=22) for s in (1, -1)])
    finish("DoubleDecker", {"Trim_Body": [b], "White_Face": [face], "Purple_Skirt": sash_, "Pane_Glass": gl, "Black_Trim": trim + post + door, "Rubber_Tyres": t, "Metal_Hubs": h,
        "Light_Head": both(ball((.92, -L - .04, .78), (.2, .07, .11), sub=2)), "Red_Tail": both(box((1.12, L + .01, 1.1), (.14, .05, .55), bevel=.02)), "Yellow_Plate": [box((0, L + .065, .5), (.55, .012, .13), bevel=0)]}, dist=.6)


def BusStop():
    """A glass shelter, 4 m wide, open at -Y, and its pole."""
    reset(); gun = [cyl((s * 1.95, .6, 0), (s * 1.95, .6, 2.3), .05, seg=8) for s in (-1, 1)] + [cyl((0, .6, 0), (0, .6, 2.3), .04, seg=8)] + [box((0, .6, z), (3.9, .05, .06), bevel=0) for z in (.28, 1.25, 2.2)] + [box((s * 1.95, .05, z), (.05, 1.1, .05), bevel=0) for s in (-1, 1) for z in (.28, 2.2)] + [cyl((s * 1.95, -.5, .0), (s * 1.95, -.5, 2.3), .035, seg=8) for s in (-1, 1)]
    n = 8; prof = [(-.95 + 1.8 * i / n, 2.32 + .24 * math.sin(math.pi * (i / n) ** .8)) for i in range(n + 1)]; v = [(s * 2.2, y, z + d) for d in (0, .05) for s in (-1, 1) for y, z in prof]; m = n + 1
    top = mesh("r", v, [(k, k + 1, m + k + 1, m + k) for k in range(n)] + [(2 * m + k, 3 * m + k, 3 * m + k + 1, 2 * m + k + 1) for k in range(n)] + [(0, m, 3 * m, 2 * m), (n, 2 * m + n, 3 * m + n, m + n)] + [(k + a, 2 * m + k + a, 2 * m + k + 1 + a, k + 1 + a) for k in range(n) for a in (0, m)])
    glass = [box((x, .6, .76 + d), (1.86, .012, .9), bevel=0) for x in (-.98, .98) for d in (0, .95)] + [box((s * 1.95, .05, 1.24), (.012, 1.02, 1.86), bevel=0) for s in (-1, 1)]
    seat = [box((0, .33, .52), (3.2, .3, .05), bevel=.015), box((0, .50, .78), (3.2, .04, .14), (8, 0, 0), .012)]; leg = [box((x, .42, .26), (.05, .1, .5), bevel=0) for x in (-1.4, 0, 1.4)]
    pole = [cyl((2.7, -.6, 0), (2.7, -.6, 2.9), .04, seg=8)]
    finish("BusStop", {"Gunmetal_Frame": gun + leg + pole, "Zinc_Roof": [top], "Glass_Walls": glass, "Red_Seat": seat, "Trim_Flag": [box((2.42, -.6, 2.62), (.5, .04, .5), bevel=.015)], "White_Paper": [box((2.42, -.6, 2.66), (.36, .05, .22), bevel=0), box((2.7, -.66, 1.45), (.3, .03, .45), bevel=0)]}, dist=.4)


def MiniDigger():
    """On tracks, the arm at -Y."""
    reset(); tr = [side([(-1.5, .32), (-1.32, .06), (1.32, .06), (1.5, .32), (1.32, .62), (-1.32, .62)], .24, .24, 0, 1, .1, 3) for _ in (0, 1)]
    for o, s in zip(tr, (-1, 1)): o.data.transform(Matrix.Translation(V((s * .95, 0, 0))))
    lug = [box((s * .95, -1.25 + i * .28, .05), (.5, .1, .06), bevel=0) for s in (-1, 1) for i in range(10)]
    roll = [cyl((s * 1.16, y, .33), (s * 1.21, y, .33), .19, seg=12) for s in (-1, 1) for y in (-1.15, 1.15)] + [cyl((s * 1.16, y, .22), (s * 1.2, y, .22), .1, seg=8) for s in (-1, 1) for y in (-.5, 0, .5)]
    base = [box((0, 0, .5), (1.5, 1.6, .3), bevel=.04), cyl((0, 0, .6), (0, 0, .82), .55, seg=18)]
    house = [side([(-1.1, .85), (-1.1, 1.3), (.35, 1.42), (.5, 1.75), (1.4, 1.7), (1.72, 1.45), (1.72, .85)], 1.1, 1.08, .85, 1.75, .09, 3)]
    cab = side([(-1.12, 1.3), (-1.18, 2.0), (-.9, 2.75), (.3, 2.78), (.38, 1.3)], .52, .48, 1.3, 2.78, .07, 3); cab.data.transform(Matrix.Translation(V((.52, 0, 0))))
    g = [side([(-1.0, 1.55), (-1.06, 2.0), (-.84, 2.6), (.18, 2.62), (.24, 1.55)], .53, .492, 1.3, 2.78, 0), box((0, -1.13, 1.9), (.78, .06, .85), (-6, 0, 0), .02)]
    for o in g: o.data.transform(Matrix.Translation(V((.52, 0, 0))))
    x = -.35; arm = [side([(-.7, 1.35), (-1.5, 2.6), (-2.7, 3.4), (-2.95, 3.3), (-2.85, 3.08), (-1.85, 2.35), (-1.1, 1.2)], .15, .15, 0, 1, .03), side([(-2.5, 3.55), (-2.75, 3.6), (-3.05, 3.2), (-3.95, 1.55), (-3.75, 1.45), (-2.75, 2.9)], .11, .11, 0, 1, .03)]
    for o in arm: o.data.transform(Matrix.Translation(V((x, 0, 0))))
    rams = [cyl((x, -1.0, 1.35), (x, -1.9, 2.35), .07, seg=8), cyl((x, -1.6, 2.75), (x, -2.45, 3.5), .065, seg=8), cyl((x, -3.0, 3.25), (x, -3.75, 1.95), .06, seg=8)]
    bk = [side([(-3.7, 1.5), (-4.1, 1.45), (-4.35, .95), (-4.05, .42), (-3.45, .4), (-3.4, .55), (-3.9, .75), (-3.95, 1.05)], .42, .42, 0, 1, .015)] + [box((x + .33 * (i - 1) , -3.4, .45), (.1, .3, .06), (-8, 0, 0), 0) for i in range(3)]
    bk[0].data.transform(Matrix.Translation(V((x, 0, 0))))
    finish("MiniDigger", {"Rubber_Tracks": tr + lug, "Gunmetal_Base": base + rams + roll, "Yellow_House": house + arm, "Black_Cab": [cab], "Pane_Glass": g, "Rust_Bucket": bk, "Orange_Lamp": [cyl((.5, .1, 2.78), (.5, .1, 2.95), .07, seg=8)]}, dist=.5)


def TrainCar():
    """Half of a blue and white electric train: 16 m, the driver at -Y. 2.7 wide; the wheels touch z = 0."""
    reset(); W = 1.35; L = 8.0
    ring_ = lambda y, s, u: [(x * s, y, z + u) for x, z in [(1.2, .75), (W, .95), (W, 2.55), (1.18, 3.05), (.65, 3.32), (0, 3.38), (-.65, 3.32), (-1.18, 3.05), (-W, 2.55), (-W, .95), (-1.2, .75)]]
    def hull(rings, name):
        n = len(rings[0]); v = [p for r in rings for p in r]; f = [(i * n + k, i * n + (k + 1) % n, (i + 1) * n + (k + 1) % n, (i + 1) * n + k) for i in range(len(rings) - 1) for k in range(n)] + [tuple(range(n)), tuple(range((len(rings) - 1) * n, len(rings) * n))]
        return mesh(name, v, f)
    b = hull([ring_(-L, .8, 0), ring_(-L + .35, .95, 0), ring_(-L + .8, 1, 0), ring_(L, 1, 0)], "b")
    blue = [box((s * (W - .01), .35, 1.32), (.05, 15.2, .72), bevel=0) for s in (-1, 1)]; gl, ye, dk = [], [], []
    for s in (-1, 1):
        for i in range(8):
            y = -6.0 + i * 1.78
            if i in (2, 5):
                ye.append(box((s * (W + .002), y, 1.86), (.05, 1.4, 2.02), bevel=.01)); dk.append(box((s * (W + .012), y, 1.86), (.05, .03, 2.0), bevel=0)); gl += [box((s * (W + .012), y + e * .34, 2.2), (.05, .42, .85), bevel=.02) for e in (-1, 1)]
            else: gl.append(box((s * (W - .005), y, 2.15), (.05, 1.45, .75), bevel=.02))
    nose = [box((0, -L - .01, 2.28), (1.75, .08, .95), (0, 0, 0), .04)]; ye.append(box((0, -L - .0, 1.35), (2.05, .07, .85), bevel=.04))
    low = [box((0, y, .42), (2.2, 2.6, .34), bevel=.03) for y in (-5.4, 5.4)] + [box((s * .8, .2, .5), (.8, 4.6, .5), bevel=.03) for s in (-1, 1)] + [box((0, -L - .15, .85), (.35, .4, .25), bevel=.03)]
    wh = [cyl((s * .66, y, .38), (s * .8, y, .38), .38, seg=16) for s in (-1, 1) for y in (-6.3, -4.5, 4.5, 6.3)]
    pan = [tube([(0, 3.6, 3.4), (0, 4.5, 4.1), (0, 3.7, 4.75)], [.04] * 3, 6), box((0, 3.7, 4.78), (1.4, .1, .05), bevel=0), box((0, 4.0, 3.42), (1.2, 1.6, .1), bevel=0)]
    finish("TrainCar", {"White_Hull": [b], "Trim_Stripe": blue, "Pane_Glass": gl + nose, "Yellow_Doors": ye, "Black_Seams": dk, "Gunmetal_Under": low + pan, "Metal_Wheels": wh, "Light_Head": both(box((.78, -L - .03, 1.0), (.26, .08, .14), bevel=.03))}, dist=.6)


ALL = {k: v for k, v in list(globals().items()) if callable(v) and k[0].isupper() and getattr(v, "__module__", "") == "__main__" and k != "Kit"}
if __name__ == "__main__":
    want = sys.argv[1:]
    for k, f in ALL.items():
        if not want or k in want: f()

"""Doors: tenement front doors, doors inside a flat, the doors of a close, school doors, hospital doors, train doors.
Run: python3 tools/blender/make_doors.py [Name ...]   Origin: the hinge, on the floor; the door goes to +X (Unity's -X), its front is -Y (Unity's +Z)."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_home import *


def panels(x0, x1, rows, y, mat, out, deep=.012, rim=.035):
    """Raised panels with a moulding round them, on both faces of a leaf that's `y` thick to each side of 0."""
    for (z0, z1) in rows:
        for s in (-1, 1):
            cx, cz, w, h = (x0 + x1) / 2, (z0 + z1) / 2, x1 - x0, z1 - z0
            for a, b in (((cx, s * y, z0 + rim / 2), (w, deep * 2, rim)), ((cx, s * y, z1 - rim / 2), (w, deep * 2, rim)), ((x0 + rim / 2, s * y, cz), (rim, deep * 2, h - rim * 2.02)), ((x1 - rim / 2, s * y, cz), (rim, deep * 2, h - rim * 2.02))): out[mat].append(fb(a, b, .006))
            out[mat].append(fb((cx, s * y, cz), (w - rim * 3.4, deep * 1.2, h - rim * 3.4), .006))


def lever(x, z, y, way=-1):
    """Handles on both sides: a rose and a lever."""
    o = []
    for s in (-1, 1): o += [cyl((x, s * y, z), (x, s * (y + .010), z), .026, seg=14), cyl((x, s * y, z), (x, s * (y + .05), z), .010, seg=8), pipe([(x, s * (y + .05), z), (x + way * .05, s * (y + .053), z), (x + way * .12, s * (y + .046), z)], .010, 8)]
    return o


def knob(x, z, y, r=.034):
    o = []
    for s in (-1, 1): o += [cyl((x, s * y, z), (x, s * (y + .008), z), r * .95, seg=16), cyl((x, s * y, z), (x, s * (y + .045), z), .012, seg=8), lathe((x, 0, z), [], 3) if False else at(ball(r), (x, s * (y + .062), z))]
    return o


def ball(r):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=14, ring_count=8, radius=r); return bpy.context.object


def FlatDoor():
    """The front door of a flat: heavy, painted, four panels, a letterbox, a spyhole, a name plate, two locks and a mat's worth of history."""
    reset(); w, h, t = .90, 2.04, .024; P = {"Paint": [fb((w / 2, 0, h / 2), (w, t * 2, h), .004)], "Gold": [], "Black": [], "PaintWhite": []}
    for x0, x1 in ((.09, .42), (.48, .81)): panels(x0, x1, [(.16, .86), (1.16, 1.90)], t, "Paint", P)
    for s in (-1, 1):
        P["Gold"] += [fb((w / 2, s * (t + .006), 1.01), (.29, .014, .085), .004), fb((w / 2, s * (t + .014), 1.022), (.22, .008, .036), .003)]
        P["Gold"].append(cyl((w - .07, s * t, 1.42), (w - .07, s * (t + .016), 1.42), .025, seg=14))
    P["Gold"] += knob(w - .07, 1.03, t) + [cyl((w / 2, -t - .012, 1.53), (w / 2, t + .012, 1.53), .013, seg=12), fb((w / 2, -t - .006, 1.72), (.17, .010, .055), .003), fb((w / 2, -t - .004, .07), (w - .06, .010, .10), .003)]
    P["Black"] += [fb((w - .07, -t - .017, 1.42), (.006, .004, .022), 0), cyl((w / 2, -t - .0125, 1.53), (w / 2, -t - .0135, 1.53), .008, seg=10)] + [fb((w / 2 + i * .022 - .044, -t - .0115, 1.72), (.014, .003, .022), 0) for i in range(5)]
    P["PaintWhite"].append(fb((w / 2 + .20, -t - .004, 1.16), (.11, .003, .05), 0)) # a sticker: no junk mail
    done("FlatDoor", P, ao=.4, dist=.12)


def InnerDoor(name="InnerDoor", w=.97, toilet=False):
    """A white door with panels, as in every flat; four hinges' worth of paint on it."""
    reset(); h, t = 2.02, .019; P = {"PaintWhite": [fb((w / 2, 0, h / 2 + .006), (w, t * 2, h), .004)], "Metal": lever(w - .065, .98, t), "Black": []}
    m = w / 2
    for x0, x1 in ((.10, m - .035), (m + .035, w - .10)): panels(x0, x1, [(.17, .84), (1.05, 1.88)], t, "PaintWhite", P, .009, .028)
    P["Metal"] += [cyl((.0, .012, z - .05), (.0, .012, z + .05), .009, seg=8) for z in (.25, 1.0, 1.78)]
    if toilet: P["Metal"] += [cyl((w - .065, s * t, .84), (w - .065, s * (t + .009), .84), .021, seg=12) for s in (-1, 1)] + [fb((w - .065, t + .018, .84), (.012, .020, .036), .003)]
    done(name, P, ao=.4, dist=.12)


def NarrowDoor(): InnerDoor("NarrowDoor", .72, True)


def CloseLeaf():
    """Half of the big street door of a close: panels below, old glass above, a brass plate where every hand has pushed it."""
    reset(); w, h, t = .97, 2.16, .028
    P = {"Paint": [fb((w / 2, 0, .50), (w, t * 2, 1.0), .005), fb((w / 2, 0, h - .07), (w, t * 2, .14), .005)] + [fb((x, 0, 1.51), (.11, t * 2, 1.018), .005) for x in (.055, w - .055)] + [fb((w / 2, 0, 1.53), (w - .2, t * 1.3, .035), .004), fb((w / 2, 0, 1.53), (.035, t * 1.3, 1.02), .004)], "Glass": [fb((w / 2, 0, 1.51), (w - .2, .010, 1.04), 0)], "Gold": []}
    panels(.11, w - .11, [(.14, .88)], t, "Paint", P, .014, .045)
    for s in (-1, 1): P["Gold"] += [fb((w - .055, s * (t + .004), 1.18), (.075, .008, .30), .003), fb((w / 2, s * (t + .004), .08), (w - .06, .008, .11), .003)] + [pipe([(w - .055, s * t, 1.09), (w - .055, s * (t + .055), 1.10), (w - .055, s * (t + .055), 1.26), (w - .055, s * t, 1.27)], .011, 8)]
    done("CloseLeaf", P, ao=.4, dist=.14)


def CloseTop():
    """What's round the doors of a close: posts, a beam, and a window like a fan above them. Origin: the middle of the floor. Two metres wide, 2.9 high."""
    reset(); P = {"Paint": [fb((s * .985, 0, 1.45), (.05, .16, 2.9), .008) for s in (1, -1)] + [fb((0, 0, 2.225), (1.94, .16, .09), .01), fb((0, 0, 2.875), (1.94, .14, .05), .006), fb((0, -.085, 2.225), (1.94, .03, .035), .008)], "Glass": [fb((0, 0, 2.56), (1.92, .010, .60), 0)], "Gold": []}
    P["Paint"].append(pipe([(math.cos(math.radians(a)) * .30, 0, 2.27 + math.sin(math.radians(a)) * .24) for a in range(0, 181, 15)], .015, 6))
    for a in (25, 52, 78, 102, 128, 155):
        c, s = math.cos(math.radians(a)), math.sin(math.radians(a)); r = min(.95 / max(abs(c), .01), .58 / max(s, .01)); P["Paint"].append(pipe([(c * .30, 0, 2.27 + s * .24), (c * r, 0, 2.27 + s * r)], .012, 5))
    done("CloseTop", P, ao=.4, dist=.14)


def SchoolDoor():
    """A school door: varnished wood, a tall window with wire in it, a steel plate where feet kick it open."""
    reset(); w, h, t = .95, 2.54, .025; wx, wz, ww, wh = w - .30, 1.78, .24, 1.02
    P = {"Door": [fb((w / 2, 0, .635), (w, t * 2, 1.27), .004), fb((w / 2, 0, h - .125), (w, t * 2, .25), .004), fb(((wx - ww / 2) / 2, 0, 1.78), (wx - ww / 2, t * 2, 1.02), 0), fb(((w + wx + ww / 2) / 2, 0, 1.78), (w - wx - ww / 2, t * 2, 1.02), 0)],
         "Glass": [fb((wx, 0, wz), (ww, .008, wh), 0)], "Metal": lever(w - .07, 1.05, t) , "Black": []}
    for s in (-1, 1):
        P["Metal"] += [fb((w / 2, s * (t + .002), .16), (w - .07, .005, .26), .001), fb((w - .07, s * (t + .002), 1.06), (.065, .005, .26), .002)]
        P["Door"] += [fb((wx, s * t, wz + k * wh / 2), (ww + .06, .02, .035), .004) for k in (1, -1)] + [fb((wx + k * ww / 2, s * t, wz), (.035, .02, wh - .037), .004) for k in (1, -1)]
    P["Black"] += [fb((wx - ww / 2 + ww * (i + .5) / 5, 0, wz), (.0025, .012, wh), 0) for i in range(5)] + [fb((wx, 0, wz - wh / 2 + wh * (i + .5) / 14), (ww, .012, .0025), 0) for i in range(14)]
    P["Metal"] += [fb((.24, t + .03, h - .06), (.26, .05, .05), .006), pipe([(.32, t + .05, h - .05), (.50, t + .10, h - .04), (.10, t + .14, h - .035)], .008, 6)] # what pulls it shut
    done("SchoolDoor", P, ao=.4, dist=.14)


def WardDoor():
    """A hospital door that swings both ways: a round window, steel along the bottom, a rubber bumper, blood where a hand slid down."""
    reset(); w, h, t = .89, 2.36, .024; n = 24; cx, cz, r = w * .56, 1.60, .17
    # a leaf with a round hole: a ring of blocks round it, built from the outline
    me = bpy.data.meshes.new("Leaf"); V3 = []; F = []
    rim = []
    for i in range(n):
        a = TAU * i / n; c, s = math.cos(a), math.sin(a)
        k = min((w - cx if c > 0 else cx) / max(abs(c), 1e-6), (h - cz if s > 0 else cz) / max(abs(s), 1e-6)); rim.append((cx + c * k, cz + s * k))
    # the four corners belong to it: move the nearest point there
    for c in ((0, 0), (w, 0), (w, h), (0, h)): j = min(range(n), key=lambda i: (rim[i][0] - c[0]) ** 2 + (rim[i][1] - c[1]) ** 2); rim[j] = c
    for y in (-t, t):
        for i in range(n): a = TAU * i / n; V3.append((cx + r * math.cos(a), y, cz + r * math.sin(a)))
        for q in rim: V3.append((q[0], y, q[1]))
    for i in range(n):
        j = (i + 1) % n
        F += [(i, n + i, n + j, j)[::-1] if False else (i, n + i, n + j, j), (2 * n + j, 3 * n + j, 3 * n + i, 2 * n + i), (j, 2 * n + j, 2 * n + i, i), (n + i, 3 * n + i, 3 * n + j, n + j)]
    me.from_pydata(V3, [], F); me.update(); o = bpy.data.objects.new("Leaf", me); bpy.context.collection.objects.link(o)
    import bmesh
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
    P = {"KitchenDoor": [o], "Glass": [cyl((cx, -.004, cz), (cx, .004, cz), r, seg=n)], "Metal": [], "Rubber": [], "Blood": []}
    for s in (-1, 1):
        ring = [(cx + math.cos(TAU * i / n) * (r + .012), s * (t + .004), cz + math.sin(TAU * i / n) * (r + .012)) for i in range(n + 1)]
        P["Metal"] += [pipe(ring, .016, 6), fb((w / 2, s * (t + .002), .22), (w - .02, .005, .42), .001), fb((w - .10, s * (t + .002), 1.14), (.10, .005, .34), .002)]; P["Rubber"].append(fb((w / 2, s * (t + .012), .92), (w - .04, .026, .12), .008))
    for i, l in enumerate((.32, .40, .37, .28)): P["Blood"].append(fb((.30 + i * .026, -t - .002, 1.35 - l / 2 + i % 2 * .02), (.017, .003, l), 0, (0, 4, 0)))
    P["Blood"].append(fb((.34, -t - .002, 1.36), (.10, .003, .09), .001))
    done("WardDoor", P, ao=.4, dist=.14)


def PushDoor():
    """An outside door of a school: glass in a steel frame, and a bar to push."""
    reset(); w, h, t = 1.62, 2.7, .03
    P = {"PaintBlue": [fb((x, 0, h / 2), (.12, t * 2, h), .006) for x in (.06, w - .06)] + [fb((w / 2, 0, z), (w - .242, t * 2, d), .006) for z, d in ((.17, .34), (h - .07, .14), (1.38, .09))], "Glass": [fb((w / 2, 0, h / 2), (w - .2, .010, h - .3), 0)], "Metal": [], "Black": []}
    for s in (-1, 1): P["Metal"] += [pipe([(.12, s * (t + .07), 1.02), (w - .12, s * (t + .07), 1.02)], .022, 8)] + [fb((x, s * (t + .04), 1.02), (.07, .08, .09), .01) for x in (.14, w - .14)] + [fb((w / 2, s * (t + .002), .17), (w - .1, .005, .28), .001)]
    P["Black"] += [fb((w / 2 - .7 + i * .2, 0, h / 2), (.003, .013, h - .3), 0) for i in range(8)]
    done("PushDoor", P, ao=.4, dist=.14)


def DoorFrame():
    """Round a front door on a landing: a moulded white frame and a step. Origin: the middle of the floor, back against the wall. For a door 0.9 wide."""
    reset(); W = []
    for s in (1, -1): W += [fb((s * .495, -.03, 1.03), (.085, .06, 2.06), .012), fb((s * .52, -.04, 1.03), (.035, .08, 2.06), .012)]
    W += [fb((0, -.03, 2.10), (1.075, .06, .085), .012), fb((0, -.04, 2.13), (1.13, .08, .035), .012)]
    done("DoorFrame", {"PaintWhite": W, "Concrete": [fb((0, -.06, .006), (.90, .12, .012), .003)]}, ao=.35, dist=.12)


DOORS = [DoorFrame, FlatDoor, InnerDoor, NarrowDoor, CloseLeaf, CloseTop, SchoolDoor, WardDoor, PushDoor]
if __name__ == "__main__":
    for f in DOORS:
        if not sys.argv[1:] or f.__name__ in sys.argv[1:]: f()

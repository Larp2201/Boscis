"""Boats you drive: a speedboat, a jet ski and a rubber dinghy (the swan is in make_beach.py). They float at z 0, the bow at -Y.
Run: python make_boats.py [names]   What turns with the wheel: Black_Steer. Behaviour: Things/Boat.cs."""
import math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_props import *
from make_props import _cut, _slab, _bev, _steer


def hull(rows, flare=.94):
    """Rows (y, half the width at deck, deck, chine, keel): a V below, a hard edge at the chine, sides that lean out."""
    out = []
    for y, w, d, c, k in rows:
        half = [(0, k), (w * .45, k + (c - k) * .52), (w * .84, c), (w * .90, c + .03), (w * flare, (c + d) / 2), (w, d - .05), (w * .985, d), (w * .90, d + .012), (w * .5, d + .03)]
        out.append([(x, y, z) for x, z in half] + [(0, y, d + .035)] + [(-x, y, z) for x, z in half[:0:-1]])
    return loft(out)


def band(rows, up, down, grow=1.012):
    """A stripe along the side of such a hull."""
    o = []
    for s in (1, -1):
        L = []
        for y, w, d, c, k in rows:
            z0, z1 = c + (d - c) * down, c + (d - c) * up; f = lambda z: w * (.90 + .10 * (z - c) / max(.01, d - c)) * grow
            L.append([(s * f(z0), y, z0), (s * f(z1), y, z1), (s * (f(z1) - .03), y, z1), (s * (f(z0) - .03), y, z0)])
        o.append(loft(L))
    return o


def outboard(y, z, k=1.0, x=0):
    cowl = loft([oval(y + dy * k, w * k, h * k, z + dz * k, 18, 3) for dy, w, h, dz in ((-.13, .08, .13, .24), (-.10, .13, .19, .25), (.10, .14, .20, .27), (.24, .12, .16, .27), (.29, .07, .10, .27))]); cowl.data.transform(Matrix.Translation((x, 0, 0)))
    leg = [loft([[(x + a * k, y + b * k, z + c * k) for a, b in ((.045, -.10), (.045, .12), (-.045, .12), (-.045, -.10))] for c in (.10, -.35, -.62)]), box((x, y + .05 * k, z - .36 * k), (.20 * k, .34 * k, .02 * k), bevel=.006, seg=1), ball((x, y + .02 * k, z - .60 * k), (.055 * k, .17 * k, .055 * k), sub=2), _slab([(y - .02 * k, z - .60 * k), (y + .10 * k, z - .60 * k), (y + .13 * k, z - .82 * k), (y + .05 * k, z - .80 * k)], .010 * k, x), box((x, y - .15 * k, z), (.16 * k, .10 * k, .30 * k), bevel=.02)]
    prop = [box((x + math.cos(a) * .07 * k, y + .20 * k, z - .60 * k + math.sin(a) * .07 * k), (.13 * k, .012 * k, .07 * k), (24, -math.degrees(a), 0), .004, 1) for a in (0, 2.094, 4.189)]
    return cowl, leg, prop


def Speedboat():
    """Five metres of show-off: two seats in front, a bench behind, a wrapped windscreen and one big engine."""
    reset()
    R = [(-2.95, .06, .80, .62, .50), (-2.80, .30, .80, .46, .24), (-2.40, .66, .78, .26, -.04), (-1.80, .90, .75, .12, -.20), (-1.00, 1.00, .71, .02, -.30), (0, 1.03, .68, -.04, -.33), (1.20, 1.02, .66, -.05, -.33), (2.20, .98, .66, -.05, -.32), (2.30, .95, .64, -.04, -.31)]
    body = hull(R)
    _cut(body, _bev(loft([[(s * w, y, z) for s, z in ((1, .10), (1, 1.2), (-1, 1.2), (-1, .10))] for y, w in ((-.66, .66), (-.40, .80), (.4, .84), (1.86, .82))]), .07, 3))
    dash = _bev(loft([[(s * w, y, z) for s, z in ((1, .14), (1, h), (-1, h), (-1, .14))] for y, w, h in ((-.72, .66, .74), (-.60, .74, .80), (-.47, .79, .74))]), .03, 2)
    deck = [box((0, .62, .115), (1.60, 2.40, .03), bevel=0)] + [box((x, -1.55 - abs(x) * .3, .795 - abs(x) * .02), (.17, 1.10 - abs(x) * .9, .012), bevel=.004, seg=1) for x in (-.38, -.19, 0, .19, .38)] + [box((0, 2.09, .70), (1.5, .30, .02), bevel=.006, seg=1)]
    seats = []
    for s in (1, -1):
        seats += [box((s * .39, .10, .36), (.54, .54, .16), bevel=.05), box((s * .39, .38, .66), (.52, .14, .52), (-12, 0, 0), .06), box((s * .39, .415, .93), (.30, .10, .14), (-12, 0, 0), .04)]
    seats += [box((0, 1.40, .34), (1.46, .50, .16), bevel=.05), box((0, 1.68, .60), (1.46, .13, .42), (-10, 0, 0), .05)]
    pipe = [join([box((s * .39, .10, .20), (.40, .40, .18), bevel=.03) for s in (1, -1)] + [box((0, 1.42, .20), (1.4, .44, .18), bevel=.03)], "x")]
    # The windscreen: five panes round the front of the cockpit, a rail on top
    W = [(-.86, .16), (-.80, -.36), (-.46, -.70), (0, -.82), (.46, -.70), (.80, -.36), (.86, .16)]; H = (.70, .96, 1.06, 1.08, 1.06, .96, .70)
    foot = [V((x, y, .70)) for x, y in W]; head = [V((x * .93, y + .16, h)) for (x, y), h in zip(W, H)]
    glass = [_pane(foot[i], foot[i + 1], head[i + 1], head[i]) for i in range(6)]
    rail = [tube([tuple(p) for p in head], [.013] * 7, 8)] + [tube([tuple(foot[i]), tuple(head[i])], [.010, .010], 6) for i in range(1, 6)] + [tube([tuple(p) for p in foot], [.012] * 7, 6)]
    rail += [tube([(s * .30, -2.64, .82), (s * .34, -2.60, .98), (s * .74, -1.80, .97), (s * .86, -1.20, .93), (s * .88, -1.05, .74)], [.014] * 5, 8) for s in (1, -1)] + [tube([(s * .70, -1.90, .76), (s * .70, -1.90, .97)], [.011] * 2, 6) for s in (1, -1)]
    rail += both(tube([(.90, .5, .69), (.90, .55, .76), (.90, 1.0, .76), (.90, 1.05, .69)], [.012] * 4, 6)) + both(box((.80, 2.05, .70), (.05, .18, .03), bevel=.01), box((.42, -2.42, .80), (.05, .16, .03), bevel=.01))
    trim = [box((s * .39 if s > 0 else -.39, -.50, .80), (.44, .10, .14), (28, 0, 0), .03) for s in (1,)] + band(R, 1.06, .86, 1.022) + [cyl((.36, -.52, .66), (.36, -.44, .72), .03, seg=10), box((-.05, -.10, .42), (.10, .20, .24), bevel=.03), tube([(-.05, -.10, .52), (-.05, -.16, .66)], [.014, .014], 8), ball((-.05, -.165, .68), .030, sub=2)]
    dials = [cyl((.30 + k * .12, -.452, .815), (.30 + k * .12, -.448, .813), .038, seg=16) for k in range(3)]
    for d in dials: d.data.transform(Matrix.Translation((-.03, 0, 0)))
    cowl, leg, prop = outboard(2.56, .52, 1.15)
    st = _steer("Black_Steer", (.39, -.36, .80), 62, .155)
    P = [join([body, dash], "White_Hull"), join(band(R, .80, .30), "Paint_Stripe"), join(deck, "Teak_Deck"), join(seats, "Leather_Seats"), join(pipe, "White_Base"), join(glass, "Glass_Screen"), join(rail, "Metal_Rails"), join(trim + leg, "Black_Trim"), join(dials, "White_Dials"), join([cowl], "Paint_Engine"), join(prop, "Metal_Screw"), st,
         join([cyl((.16, -2.74, .80), (.16, -2.79, .81), .035, seg=10)], "Green_LampR"), join([cyl((-.16, -2.74, .80), (-.16, -2.79, .81), .035, seg=10)], "Red_LampL")]
    done("Speedboat", P, ao=.5, dist=.4)


def _pane(a, b, c, d):
    me = bpy.data.meshes.new("g"); n = ((b - a).cross(d - a)).normalized() * .004
    me.from_pydata([a + n, b + n, c + n, d + n, a - n, b - n, c - n, d - n], [], [(0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)]); me.update(); o = bpy.data.objects.new("g", me); bpy.context.collection.objects.link(o); return o


def Jetski():
    """A motorbike for the sea: a saddle, handlebars and a jet at the back. Three metres."""
    reset()
    R = [(-1.52, .05, .46, .36, .26), (-1.40, .20, .47, .26, .08), (-1.05, .42, .46, .10, -.10), (-.50, .54, .42, .00, -.20), (.30, .58, .36, -.04, -.22), (1.10, .56, .32, -.04, -.22), (1.36, .50, .30, -.02, -.20)]
    body = hull(R)
    top = loft([oval(y, w, h, z, 22, q) for y, w, h, z, q in ((-1.34, .08, .05, .46, 2.3), (-1.15, .26, .14, .50, 2.5), (-.80, .34, .24, .56, 2.6), (-.50, .30, .30, .62, 2.6), (-.28, .22, .28, .66, 2.4), (.0, .19, .22, .52, 2.6), (.80, .20, .20, .48, 2.8), (1.12, .16, .14, .44, 2.8), (1.20, .08, .06, .42, 2.8))])
    wells = both(box((.37, .28, .40), (.20, 1.30, .10), bevel=.03))
    for w in wells: _cut(body, w)
    saddle = loft([oval(y, w, h, z, 20, 2.8) for y, w, h, z in ((-.16, .10, .05, .80), (-.04, .15, .08, .79), (.30, .17, .08, .75), (.50, .17, .08, .78), (.62, .18, .08, .83), (1.00, .17, .07, .83), (1.10, .10, .04, .81))])
    pads = both(box((.37, .28, .358), (.17, 1.26, .015), bevel=.004, seg=1)) + [box((0, 1.22, .335), (.80, .24, .015), bevel=.004, seg=1)] + band(R, 1.06, .82, 1.03)
    bars = [tube([(-.37, -.30, 1.04), (-.22, -.36, 1.03), (-.08, -.42, .98), (.08, -.42, .98), (.22, -.36, 1.03), (.37, -.30, 1.04)], [.014] * 6, 8), box((0, -.42, .99), (.22, .13, .07), (-24, 0, 0), .03)] + both(tube([(.22, -.36, 1.03), (.375, -.297, 1.04)], [.021, .021], 10))
    st = join(bars, "Black_Steer"); pivot(st, (0, -.44, .92))
    mirrors = both(tube([(.20, -.72, .74), (.36, -.70, .88)], [.014, .012], 6), ball((.40, -.70, .92), (.085, .035, .055), (0, 0, -10), sub=2))
    P = [join([body], "White_Hull"), join([top] + band(R, .80, .22), "Paint_Body"), join([saddle], "Black_Seat"), join(pads + mirrors + [cyl((0, -.36, .74), (0, -.44, .95), .05, .04, 12)], "Black_Trim"), st,
         join([cyl((0, 1.26, -.02), (0, 1.52, -.02), .10, .075, 16), tube([(-.12, 1.14, .52), (-.12, 1.26, .60), (.12, 1.26, .60), (.12, 1.14, .52)], [.014] * 4, 8)], "Metal_Jet"),
         join(both(ball((.17, -1.10, .60), (.07, .05, .03), (28, 0, 24), sub=2)), "Light_Head"), join([_onscreen((0, -.405, 1.03))], "NeonBlue_Screen")]
    done("Jetski", P, ao=.5, dist=.3)


def _onscreen(p):
    return box(p, (.14, .07, .006), (-24, 0, 0), .002, 1)


def Dinghy():
    """A rubber dinghy: one fat tube bent round, a wooden floor, two benches, a little console and an outboard."""
    reset(); k = 24
    path = [(.62, 1.52), (.62, .6), (.62, -.45)] + [(.62 * math.cos(a) , -.45 - 1.02 * math.sin(a)) for a in [i / 8 * math.pi for i in range(1, 8)]] + [(-.62, -.45), (-.62, .6), (-.62, 1.52)]
    pts = [(x, y, .20 + max(0, -y - .45) * .26) for x, y in path]
    tubes = [tube(pts, [.10] + [.235] * (len(pts) - 2) + [.10], 18)] + [lathe_y(s * .62, 1.52, .20) for s in (1, -1)]
    seams = [ring_at(pts, i, .239) for i in (1, 2, 5, len(pts) - 3, len(pts) - 2)]
    floor = [_bev(loft([[(s * w, y, z) for s, z in ((1, h), (1, h + .05), (-1, h + .05), (-1, h))] for y, w, h in ((-1.10, .20, .06), (-.7, .46, .01), (0, .50, -.02), (1.44, .50, -.02))]), .01, 1), box((0, 1.40, .20), (.86, .06, .50), bevel=.02), box((0, .62, .36), (1.02, .26, .045), bevel=.012), box((0, -.58, .38), (.92, .24, .045), bevel=.012)]
    keel = [loft([[(w, y, .02), (0, y, d), (-w, y, .02)] for y, w, d in ((-1.30, .05, .10), (-.8, .46, -.12), (0, .56, -.20), (1.44, .56, -.20))])]
    console = [_bev(_slab([(.02, .02), (.02, .62), (-.14, .70), (-.26, .62), (-.30, .02)], .20), .025, 2)]
    ropes = [tube([(s * .87, y, .20), (s * .90, y + .15, .13), (s * .87, y + .30, .20)], [.010] * 3, 5) for s in (1, -1) for y in (-.45, -.1, .25, .6, .95)] + [box((s * .86, y, .20), (.03, .06, .06), bevel=.008, seg=1) for s in (1, -1) for y in (-.45, -.15, .15, .45, .75, 1.05)]
    cowl, leg, prop = outboard(1.62, .46, .86)
    oars = both(cyl((.44, -.6, .44), (.44, 1.0, .46), .016, seg=8), box((.44, 1.16, .46), (.13, .38, .02), bevel=.008, seg=1))
    st = _steer("Black_Steer", (0, .04, .72), 58, .135)
    P = [join(tubes, "Paint_Tubes"), join(seams + keel + ropes, "Black_Rubber"), join(floor, "Plank_Floor"), join(console, "White_Console"), join([cowl] + leg, "Black_Engine"), join(prop, "Metal_Screw"), join(oars, "Orange_Oars"), st]
    done("Dinghy", P, ao=.5, dist=.3)


def lathe_y(x, y, z):
    o = lathe([(.0, .30), (.07, .27), (.15, .16), (.20, .06), (.235, 0), (.10, -.02)], 18); o.data.transform(Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(-90), 4, "X")); return o


def ring_at(pts, i, r):
    a, b_ = V(pts[max(0, i - 1)]), V(pts[min(len(pts) - 1, i + 1)]); o = ring((0, 0, 0), r, .008, a=20, b=6); o.data.transform(Matrix.Translation(V(pts[i])) @ (b_ - a).to_track_quat("Z", "Y").to_matrix().to_4x4()); return o


ALL = [Speedboat, Jetski, Dinghy]
if __name__ == "__main__":
    want = sys.argv[1:]
    for f in ALL:
        if not want or f.__name__ in want: f()

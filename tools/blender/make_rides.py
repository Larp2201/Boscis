"""More things to ride: the tank, the monster truck, the quad and the flying saucer. Run: python make_rides.py [names]
The front is -y. Wheels: Rubber_<n> and Metal_<n>, pivots in the hub. What ends in _Turret and _Barrel turns by itself (Runtime/Things/Turret.cs)."""
import math
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import make_props as mp
from make_props import *
from make_props import _cut, _slab, _bev, _mag, _steer, _onto, _skin


def Tank():
    """Heavy, round at the edges, ten wheels in two tracks. The driver stands in the hatch behind the gun."""
    reset()
    side = [(-2.42, .74), (-2.10, .46), (2.05, .46), (2.38, .72), (2.30, 1.10), (.95, 1.22), (-1.30, 1.22), (-2.30, .98)]
    hull = _bev(_slab(side, .80), .05)
    guards = []
    for s in (1, -1):  # mudguards over the tracks, with boxes on them
        g = _bev(_slab([(-2.62, .86), (-2.40, 1.02), (2.36, 1.02), (2.60, .84), (2.60, .80), (2.36, .96), (-2.40, .96), (-2.62, .82)], .27, s * 1.06), .012, 1)
        guards += [g, box((s * 1.08, .55, 1.12), (.40, 1.10, .20), bevel=.03), box((s * 1.08, -1.05, 1.10), (.38, .80, .16), bevel=.03), box((s * 1.10, 1.62, 1.11), (.34, .60, .18), bevel=.03)]
        guards += [box((s * 1.315, y, .86), (.025, .72, .30), bevel=.012, seg=1) for y in (-1.70, -.94, -.18, .58, 1.34)]  # skirts
    deck = [box((0, 1.62, 1.19), (1.25, .95, .08), bevel=.03)] + [box((x, 1.62, 1.245), (.05, .82, .05), bevel=.008, seg=1) for x in (-.5, -.375, -.25, -.125, 0, .125, .25, .375, .5)]
    body = join([hull] + guards + deck + [box((.42, -1.42, 1.23), (.52, .46, .09), bevel=.04)], "Paint_Body")
    # The tracks: a belt of links round the wheels
    link = []
    path = [(-1.92, .035), (1.92, .035), (2.34, .30), (2.42, .62), (2.20, .84), (-2.20, .84), (-2.44, .62), (-2.34, .30)]
    pts = []
    for i in range(len(path)):
        a, b = V((0, *path[i])), V((0, *path[(i + 1) % len(path)])); n = max(1, round((b - a).length / .155))
        for k in range(n): pts.append((a.lerp(b, (k + .5) / n), math.degrees(math.atan2((b - a).z, (b - a).y))))
    for s in (1, -1):
        for p, r in pts:
            link += [box((s * 1.06, p.y, p.z), (.46, .142, .045), (r, 0, 0), 0), box((s * 1.06, p.y - .030 * math.sin(math.radians(r)) * -1, p.z - .030 * math.cos(math.radians(r))), (.40, .045, .035), (r, 0, 0), 0)]
    belt = join(link, "Gunmetal_Tracks")
    P = [body, belt]
    for s, side_ in ((1, "L"), (-1, "R")):
        for i, y in enumerate((-1.62, -.81, 0, .81, 1.62)): P += _mag(side_ + str(i), (s * 1.06, y, .385), .33, .34, 6, 0, "Metal", 0, .22, 16, fat=2.2, out=s * .10)
    wheels = []
    for s in (1, -1):
        for y, r in ((-2.16, .24), (2.16, .24)): wheels += [cyl((s * .90, y, .60), (s * 1.22, y, .60), r, seg=16, bevel=.02)] + [box((s * 1.06, y + math.cos(a) * r, .60 + math.sin(a) * r), (.10, .07, .07), (math.degrees(a), 0, 0), 0) for a in [k * math.tau / 10 for k in range(10)]]
        wheels += [cyl((s * .95, y, .72), (s * 1.17, y, .72), .085, seg=12) for y in (-1.1, 0, 1.1)]
    P.append(join(wheels, "Metal_Sprockets"))
    # The turret: a rounded wedge on a ring, the gun in front, the hatch on top
    T = V((0, .25, 0))
    def slice_(z, w, f, b, q=3.0): return [(x, y, z) for x, y, _ in [(a, T.y + (f if c < 0 else b) * abs(c), 0) for a, c in [(w * math.copysign(abs(math.cos(t)) ** (2 / q), math.cos(t)), math.copysign(abs(math.sin(t)) ** (2 / q), math.sin(t))) for t in [k * math.tau / 28 for k in range(28)]]]]
    tur = _bev(loft([slice_(1.24, .86, -1.10, .95), slice_(1.34, 1.02, -1.32, 1.16), (slice_(1.52, 1.00, -1.26, 1.18)), slice_(1.74, .80, -.90, 1.0), slice_(1.80, .72, -.78, .90)]), .02, 1)
    tp = [tur, cyl((0, T.y, 1.18), (0, T.y, 1.28), .88, seg=28), box((0, 1.52, 1.50), (1.30, .34, .34), bevel=.05)]
    _cut(tur, cyl((0, .25, 1.55), (0, .25, 2.0), .30, seg=20))
    tp += [ring((0, .25, 1.80), .33, .045, (0, 0, 0), 24, 8)]
    lid = [cyl((0, .62, 1.80), (0, .66, 2.36), .02, seg=6)]
    hatch = _bev(cyl((0, .60, 2.10), (0, .655, 2.10), .31, seg=22), .012, 1)
    turret = join(tp + [hatch], "Paint_Turret")
    extra = [box((s * .52, -.42, 1.84), (.16, .10, .10), bevel=.02) for s in (1, -1)] + [tube([(-.62, 1.0, 1.75), (-.64, 1.02, 2.6), (-.62, 1.10, 3.3)], [.012, .008, .005], 5)]
    extra += [cyl((s * .88, -.55 + k * .15, 1.52), (s * 1.10, -.62 + k * .15, 1.60), .045, seg=10) for s in (1, -1) for k in range(3)]
    extra += [tube([(-.55, 1.72, 1.36), (-.55, 1.80, 1.36), (.55, 1.80, 1.36), (.55, 1.72, 1.36)], [.014] * 4, 6)]
    trim = join(extra, "Black_Turret")
    for o in (turret, trim): pivot(o, (0, T.y, 1.24))
    B = (0, -.98, 1.52)
    gun = join([cyl((0, -.90, 1.52), (0, -1.24, 1.52), .20, .17, 20, .02), cyl((0, -1.2, 1.52), (0, -3.05, 1.52), .092, .078, 20), cyl((0, -2.05, 1.52), (0, -2.38, 1.52), .118, .118, 20, .015),
                _cut(cyl((0, -3.00, 1.52), (0, -3.30, 1.52), .118, .118, 20, .012), box((0, -3.17, 1.52), (.4, .10, .12), bevel=0))], "Paint_Barrel")
    hole = join([cyl((0, -3.295, 1.52), (0, -3.304, 1.52), .060, seg=14)], "Black_Barrel")
    for o in (gun, hole): pivot(o, B)
    P += [turret, trim, gun, hole]
    # Lamps, tow hooks, a spare track, a shovel, exhausts and the driver's handles
    P.append(join(both(cyl((.55, -2.30, 1.06), (.55, -2.38, 1.06), .085, .075, 16, .004)), "Light_Head"))
    trims = both(ring((.45, -2.42, .66), .06, .018, (0, 90, 0), 12, 6)) + both(cyl((.55, -2.16, 1.06), (.55, -2.34, 1.06), .10, seg=16)) + [box((x, -2.245, .92), (.14, .05, .20), (22, 0, 0), .01, 1) for x in (-.24, -.08, .08, .24)]
    trims += both(cyl((.45, 2.28, 1.02), (.45, 2.52, 1.10), .065, seg=12)) + [cyl((-1.22, -.3, 1.06), (-1.22, .5, 1.06), .018, seg=6), box((-1.22, -.42, 1.06), (.16, .22, .02), bevel=.01, seg=1)]
    P.append(join(trims, "Gunmetal_Trim"))
    st = join([cyl((-.24, -.02, 2.02), (.24, -.02, 2.02), .018, seg=10)] + both(cyl((.24, -.02, 2.02), (.24, .10, 2.05), .022, seg=10)), "Black_Steer"); pivot(st, (0, -.02, 2.02))
    P.append(join([cyl((0, -.02, 1.62), (0, -.02, 2.02), .022, seg=8)], "Metal_Column")); P.append(st)
    # Whose side it's on: a patch on both skirts and on the nose, where a straight line from the front hits it.
    body = P[0]; ok, at, nor, _ = body.ray_cast(body.matrix_world.inverted() @ V((.12, -6, .98)), V((0, 1, 0)))
    nose = box((0, 0, 0), (.42, .30, .014), bevel=0); nose.data.transform(Matrix.Translation(body.matrix_world @ at + nor * .008) @ nor.to_track_quat('Z', 'X').to_matrix().to_4x4() @ Matrix.Rotation(math.radians(90), 4, 'Z')) if ok else None
    P.append(join([box((s * 1.332, -.18, .87), (.012, .46, .22), bevel=0) for s in (1, -1)] + [nose], "Yellow_Mark"))
    done("Tank", P, ao=.55, dist=.4)


def MonsterTruck():
    """A pickup two metres up in the air on tyres as tall as you."""
    reset(); U = .95
    P = [(-2.05, .62), (-2.10, .80), (-1.98, 1.02), (-.85, 1.10), (-.35, 1.52), (.55, 1.54), (.72, 1.10), (2.02, 1.10), (2.08, .72), (2.00, .56), (-1.9, .54)]
    cab = _bev(_slab([(y, z + U) for y, z in P], .80), .07, 3)
    _cut(cab, box((0, 1.40, 1.02 + U), (1.36, 1.16, .60), bevel=.03))
    for s in (1, -1):
        for y in (-1.32, 1.32): _cut(cab, cyl((s * .55, y, .52 + U), (s * 1.0, y, .52 + U), .50, seg=26))
        _cut(cab, _slab([(-.62, 1.14 + U), (-.30, 1.45 + U), (.46, 1.47 + U), (.56, 1.14 + U)], .06, s * .80))
    _cut(cab, _slab([(-.78, 1.13 + U), (-.36, 1.47 + U), (.50, 1.49 + U), (.62, 1.13 + U), (.60, .70 + U), (-.70, .70 + U)], .72))
    _cut(cab, box((0, -.55, 1.31 + U), (1.36, .8, .26), (0, 0, 0), 0))
    _cut(cab, box((0, .60, 1.31 + U), (1.30, .4, .24), (0, 0, 0), 0))
    flares = [_bev(_cut(cyl((s * .80, y, .52 + U), (s * .98, y, .52 + U), .60, seg=28), cyl((s * .7, y, .52 + U), (s * 1.1, y, .52 + U), .51, seg=28)), .012, 1) for s in (1, -1) for y in (-1.32, 1.32)]
    flares = [_cut(f, box((0, 0, U - .02), (4, 6, .7), bevel=0)) for f in flares]
    scoop = [box((0, -1.35, 1.13 + U), (.50, .62, .16), bevel=.06)]
    body = join([cab] + flares + scoop, "Paint_Body")
    skin = _skin(body)
    fire = []
    for s in (1, -1):  # flames along the sides
        for k, (y0, l, z) in enumerate(((-1.0, .75, .92), (-.9, 1.05, .80), (-1.0, .9, .68), (.0, .8, .86), (.1, .7, .74))):
            q = [(y0, z + U + .05), (y0 + l * .45, z + U + .045), (y0 + l, z + U + .10), (y0 + l * .5, z + U - .03), (y0, z + U - .06)]
            fire.append(_slab(q, .004, s * .803))
    P = [body, join(fire, "Orange_Flames")]
    P.append(join([_slab([(-.79, 1.13 + U), (-.37, 1.46 + U), (-.35, 1.455 + U), (-.77, 1.12 + U)], .70), box((0, .645, 1.30 + U), (1.34, .012, .33), bevel=0)], "Glass_Screen"))
    iron = [box((0, 0, .98), (1.0, 3.7, .13), bevel=.02, seg=1), box((0, -2.14, .72 + U), (1.62, .12, .22), bevel=.03), box((0, 2.10, .70 + U), (1.62, .12, .20), bevel=.03)]
    for y in (-1.32, 1.32):
        iron += [cyl((-1.0, y, .80), (1.0, y, .80), .085, seg=12), ball((0, y, .80), .20)]
        for s in (1, -1):
            iron += [cyl((s * .72, y + d, .82), (s * .48, y + d * 2.6, 1.40), .035, seg=8) for d in (.12, -.12)] + [tube([(s * .30, y, .84), (s * .30, 0, .96)], [.035, .035], 6)]
    shocks = [x for y in (-1.32, 1.32) for s in (1, -1) for x in [ring((s * .60, y + (.30 if y < 0 else -.30), .92 + k * .055), .062, .013, (0, 0, 0), 12, 5) for k in range(9)]]
    P.append(join(iron, "Gunmetal_Frame")); P.append(join(shocks, "Yellow_Springs"))
    bar = [tube([(s * .66, .74, 1.08 + U), (s * .66, .80, 1.72 + U), (0, .80, 1.78 + U)], [.032] * 3, 8) for s in (1, -1)] + [cyl((s * .60, .80, 1.70 + U), (s * .60, 1.75, 1.10 + U), .028, seg=8) for s in (1, -1)]
    pods = [cyl((x, .74, 1.86 + U), (x, .86, 1.86 + U), .085, seg=14) for x in (-.48, -.16, .16, .48)]
    ex = both(tube([(.62, .72, .9), (.66, .84, 1.0 + U), (.66, .90, 1.95 + U)], [.05, .05, .05], 10))
    P.append(join(bar + ex, "Metal_Bar"))
    P.append(join([cyl((x, .735, 1.86 + U), (x, .725, 1.86 + U), .078, seg=14) for x in (-.48, -.16, .16, .48)] + both(box((.58, -2.055, .90 + U), (.32, .05, .13), bevel=.02)), "Light_Head"))
    P.append(join(both(box((.62, 2.07, .92 + U), (.22, .03, .12), bevel=.01)), "Red_Tail"))
    grille = [box((x, -2.10, .88 + U), (.045, .03, .20), bevel=.008, seg=1) for x in (-.32, -.2, -.08, .08, .2, .32)]
    seats = [x for sx in (.36, -.36) for x in (box((sx, .10, .82 + U), (.48, .48, .14), bevel=.05), box((sx, .38, 1.08 + U), (.46, .12, .52), (-8, 0, 0), .05))]
    P.append(join(seats, "Leather_Seats"))
    P.append(join(pods + grille + [box((0, -.52, 1.02 + U), (1.40, .24, .16), bevel=.04), box((0, 0, .73 + U), (1.42, 1.3, .04), bevel=0), cyl((.36, -.50, 1.04 + U), (.36, -.34, 1.10 + U), .024, seg=8)], "Black_Trim"))
    P.append(_steer("Black_Steer", (.36, -.32, 1.12 + U), 62, .165))
    for n, s, y in (("FL", 1, -1.32), ("FR", -1, -1.32), ("BL", 1, 1.32), ("BR", -1, 1.32)): P += _mag(n, (s * 1.12, y, .78), .78, .62, 8, 16, "Metal", 0, .2, 28, fat=1.6, out=s * .12)
    done("MonsterTruck", P, ao=.5, dist=.45)


def Quad():
    """Four fat tyres, a saddle and handlebars."""
    reset()
    nose = loft([oval(y, w, h, z, 20, q) for y, w, h, z, q in ((-1.02, .10, .05, .62, 2.4), (-.96, .20, .09, .64, 2.6), (-.72, .24, .12, .70, 2.8), (-.44, .19, .12, .77, 2.6), (-.26, .15, .10, .80, 2.4))])
    tank = loft([oval(y, w, h, z, 20, q) for y, w, h, z, q in ((-.34, .13, .08, .80, 2.4), (-.20, .17, .11, .81, 2.6), (.02, .13, .09, .79, 2.6), (.10, .10, .07, .77, 2.4))])
    wings = []
    for s in (1, -1):
        for y0, h in ((-.62, .70), (.60, .72)):
            q = [(-.42, -.10), (-.30, .02), (-.05, .06), (.20, .02), (.38, -.12)]
            wings.append(_bev(loft([[(s * x, y0 + a, h + b + d) for a, b in q] + [(s * x, y0 + a * .96, h + b + d - .022) for a, b in q[::-1]] for x, d in ((.16, .03), (.40, .02), (.66, -.03))]), .008, 1))
    tail = loft([oval(y, w, h, z, 18, 2.8) for y, w, h, z in ((.34, .15, .05, .74), (.60, .17, .055, .77), (.88, .12, .035, .80), (.92, .06, .015, .80))])
    body = join([nose, tank, tail] + wings, "Paint_Body")
    seat = join([loft([oval(y, w, h, z, 18, 3) for y, w, h, z in ((.0, .10, .04, .84), (.10, .145, .055, .84), (.40, .165, .055, .83), (.70, .16, .055, .86), (.80, .11, .04, .88))])], "Black_Seat")
    F = [tube([(s * .15, -.86, .40), (s * .17, -.3, .36), (s * .17, .4, .36), (s * .14, .80, .48)], [.022] * 4, 8) for s in (1, -1)] + [tube([(s * .15, -.86, .40), (s * .13, -.5, .66), (s * .10, .1, .70), (s * .13, .74, .70)], [.020] * 4, 8) for s in (1, -1)]
    F += [tube([(s * .15, y, .38), (s * .52, y0, .30)], [.018, .018], 6) for s in (1, -1) for y0 in (-.62,) for y in (-.78, -.44)] + [cyl((-.52, .60, .30), (.52, .60, .30), .028, seg=10), tube([(0, .2, .40), (0, .60, .31)], [.05, .06], 8)]
    F += [tube([(s * .24, -1.02, .52), (s * .24, -1.10, .62), (s * .22, -1.02, .76), (0, -1.00, .80)], [.016] * 4, 8) for s in (1, -1)] + [box((s * .32, -.02, .33), (.20, .52, .03), bevel=.01, seg=1) for s in (1, -1)]
    F += [tube([(s * .30, .72, .86), (s * .30, 1.0, .88), (0, 1.02, .88)], [.014] * 3, 6) for s in (1, -1)]
    engine = [box((0, .02, .48), (.24, .40, .26), bevel=.04), cyl((-.17, .06, .44), (.17, .06, .44), .11, seg=16, bevel=.01)] + [box((0, -.02, .62 + k * .022), (.20, .20, .008), bevel=0) for k in range(4)] + [tube([(-.10, -.10, .58), (-.22, 0, .46), (-.22, .5, .50), (-.20, .92, .60)], [.022, .024, .03, .045], 10)]
    coils = [ring((s * .33, y, .42 + k * .026), .036, .008, (0, 0, 0), 10, 5) for s in (1, -1) for y in (-.62, .56) for k in range(9)]
    st = join([tube([(-.36, -.14, 1.06), (-.20, -.22, 1.05), (-.08, -.30, .98), (.08, -.30, .98), (.20, -.22, 1.05), (.36, -.14, 1.06)], [.013] * 6, 8), box((0, -.30, 1.00), (.10, .06, .05), bevel=.015)] + both(tube([(.24, -.20, 1.052), (.37, -.135, 1.06)], [.019, .019], 8)), "Black_Steer"); pivot(st, (0, -.30, .92))
    lamps = join(both(ball((.13, -.985, .665), .045, sub=2)), "Light_Head")
    P = [body, seat, join(F, "Gunmetal_Frame"), join(engine, "Metal_Engine"), join(coils, "Yellow_Springs"), st, lamps, join([box((0, .925, .80), (.14, .02, .04), bevel=.008)], "Red_Tail")]
    for n, s, y in (("FL", 1, -.62), ("FR", -1, -.62), ("BL", 1, .60), ("BR", -1, .60)): P += _mag(n, (s * .50, y, .30), .30, .25, 5, 14, "Metal", 0, .22, 22, fat=1.6, out=s * .04)
    done("Quad", P, ao=.5, dist=.3)


def Ufo():
    """A saucer for two with a glass dome, lights all round and a hole underneath for whatever it picks up."""
    reset(); N = 40
    skin = lathe([(.42, .42), (.95, .44), (1.62, .60), (1.86, .72), (1.86, .78), (1.62, .90), (1.05, 1.06), (.84, 1.10), (.80, 1.06), (.78, .74), (0, .70)], N)
    for f in skin.data.polygons: f.use_smooth = True
    rim = [ring((0, 0, .75), 1.86, .035, (0, 0, 0), N, 8), ring((0, 0, 1.10), .82, .035, (0, 0, 0), N, 8)]
    ribs = [box((math.cos(a) * 1.32, math.sin(a) * 1.32, .985), (.62, .030, .02), (0, 15.5, math.degrees(a)), .006, 1) for a in [k * math.tau / 12 for k in range(12)]]
    dome = lathe([(.80, 1.10), (.80, 1.30), (.70, 1.62), (.50, 1.86), (.25, 1.98), (.001, 2.01)], 28)
    under = [ring((0, 0, .42), .43, .05, (0, 0, 0), 28, 8)] + [x for k in range(3) for a in [k * math.tau / 3 + .5] for x in (tube([(math.cos(a) * .95, math.sin(a) * .95, .50), (math.cos(a) * 1.18, math.sin(a) * 1.18, .06)], [.045, .032], 8), cyl((math.cos(a) * 1.19, math.sin(a) * 1.19, 0), (math.cos(a) * 1.19, math.sin(a) * 1.19, .05), .15, seg=14, bevel=.012))]
    lights = {0: [], 1: []}
    for k in range(16): a = k * math.tau / 16; lights[k % 2].append(ball((math.cos(a) * 1.70, math.sin(a) * 1.70, .862), .068, sub=2))
    seats = [x for y in (.16,) for x in (box((0, y, .86), (.50, .46, .14), bevel=.06), box((0, y + .30, 1.12), (.48, .12, .56), (-10, 0, 0), .06))]
    desk = [box((0, -.52, .92), (.80, .26, .30), (24, 0, 0), .05)]
    stick = join([cyl((0, -.30, .72), (0, -.30, 1.06), .018, seg=8), ball((0, -.30, 1.10), .05, sub=2)], "Black_Stick"); pivot(stick, (0, -.30, .72))
    ant = [tube([(0, .02, 2.0), (0, .03, 2.22)], [.012, .008], 6)]
    done("Ufo", [join([skin], "Chrome_Body"), join(rim + ribs + under + ant + desk, "Gunmetal_Trim"), join([dome], "Glass_Dome"), join(lights[0], "NeonGreen_Lights"), join(lights[1], "NeonPink_Lights"), join(seats, "Leather_Seats"), stick,
                 join([cyl((0, 0, .425), (0, 0, .435), .40, seg=28)] + [ball((0, .03, 2.24), .035, sub=2)], "NeonGreen_Hole"), join([box((x, -.50 + y, 1.075 - y * .0), (.07, .03, .03), (24, 0, 0), .006, 1) for x in (-.28, -.16, -.04, .08, .2, .3) for y in (0,)], "Red_Dials")], ao=.5, dist=.4)


def Bus():
    """The double-decker you can drive: hollow, with two floors, seats, a stair and a cab. 10.6 m long, the front at -y. The driver sits on the right (-x), the door is on the left."""
    reset(); W = 1.25; L = 5.3; T = .07
    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
    from make_glasgow import side as hull_
    H = 4.18; X = W - .03
    def wall(s, y0, y1, z0, z1, t=.05): return box((s * X, (y0 + y1) / 2, (z0 + z1) / 2), (t, y1 - y0, z1 - z0), bevel=0)
    B = []
    arch = lambda o, ys: [_cut(o, cyl((s * .72, y, .48), (s * 1.6, y, .48), .58, seg=24)) for s in (1, -1) for y in ys] and o
    F = -L + .55  # behind this it's blue, in front it's the white nose
    low = []
    for s in (1, -1):
        w = arch(wall(s, -3.86 if s > 0 else F, L - .06, .32, 1.24), (-2.9, 2.7)); low.append(w)
        B += [wall(s, F, L - .06, 2.18, 2.80), wall(s, F, L - .06, 3.72, 3.98)]
        B += [wall(s, y - .05, y + .05, 1.20, 2.22, .055) for y in ((-3.81, -2.40, -.95, .5, 1.95, 3.4) if s > 0 else (-3.70, -2.40, -.95, .5, 1.95, 3.4))] + [wall(s, y - .05, y + .05, 2.76, 3.76, .055) for y in (-3.70, -2.40, -.95, .5, 1.95, 3.4)]
        B += [wall(s, 4.60, L - .06, 1.2, 2.22), wall(s, 4.60, L - .06, 2.76, 3.76)]
    # The back, the roof (round at the edges) and its lining
    B += [box((0, L - .05, z), (2 * X, .06, h), bevel=0) for z, h in ((.86, 1.10), (2.52, 1.02), (3.86, .28))] + [box((s * (X - .13), L - .05, 2.2), (.30, .06, 3.7), bevel=0) for s in (1, -1)]
    sec = lambda y, d, k: [(x * k, y, z + d) for x, z in ((-X - .02, 3.94), (-X + .02, 4.06), (-X + .12, 4.15), (-.5, 4.19), (.5, 4.19), (X - .12, 4.15), (X - .02, 4.06), (X + .02, 3.94))]
    ring_ = lambda y, d=0, k=1: sec(y, d, k) + [(x * .965, y, z - .05) for x, _, z in sec(y, d, k)[::-1]]
    B.append(loft([ring_(F), ring_(L - .25), ring_(L - .06, -.05), ring_(L - .02, -.12, .99)]))
    # The nose: two frames round the big windows, leaning back towards the top
    ny = lambda z: -L - .02 + max(0, z - 2.3) * .15
    def bar(x0, x1, z0, z1, d=.10): return hull_([(ny(z0) - .02, z0), (ny(z1) - .02, z1), (ny(z1) + d, z1), (ny(z0) + d, z0)], (x1 - x0) / 2, (x1 - x0) / 2, z0, z1, .02, 1)
    N = []
    for x0, x1, z0, z1 in ((-W, W, .34, 1.12), (-W, W, 2.12, 2.80), (-W, W, 3.76, 3.98), (-W, -W + .13, 1.1, 2.14), (W - .13, W, 1.1, 2.14), (-W, -W + .13, 2.78, 3.78), (W - .13, W, 2.78, 3.78)):
        o = bar(x0, x1, z0, z1); o.data.transform(Matrix.Translation(V(((x0 + x1) / 2, 0, 0)))); N.append(o)
    N.append(loft([ring_(-L + .27, -.10, .97), ring_(-L + .36, -.02), ring_(F + .005)]))
    for s in (1, -1): N += [wall(s, -L + .02, F, 2.18, 2.80), wall(s, -L + .2, F, 3.72, 3.98)] + ([wall(s, -L + .02, -4.94, .32, 2.22)] if s > 0 else [wall(s, -L, F, .32, 1.24)])
    b = join(B, "Trim_Body"); front = join(N, "White_Face"); skirt = join(low, "Purple_Skirt")
    glass = [box((s * X, .45, 3.24), (.02, 8.4, 1.0), bevel=0) for s in (1, -1)] + [box((X, .40, 1.71), (.02, 8.4, 1.0), bevel=0), box((-X, .05, 1.71), (.02, 9.6, 1.0), bevel=0)] + [box((s * X, -4.42, 3.24), (.02, 1.36, 1.0), bevel=0) for s in (1, -1)]
    pane = lambda z0, z1: hull_([(ny(z0) + .03, z0), (ny(z1) + .03, z1), (ny(z1) + .05, z1), (ny(z0) + .05, z0)], W - .10, W - .10, z0, z1, 0)
    glass += [pane(1.08, 2.16), pane(2.76, 3.80), box((0, L - .05, 1.72), (1.9, .02, .66), bevel=0), box((0, L - .05, 3.36), (1.9, .02, .74), bevel=0)]
    floor = [box((0, 0, .60), (2.3, 10.3, .05), bevel=0), box((0, .1, 2.405), (2.3, 10.2, .035), bevel=0)]
    seats, rails = [], []
    def seat(x, y, z, w=.86):
        seats.extend([box((x, y, z + .42), (w, .44, .11), bevel=.04, seg=1), box((x, y + .25, z + .78), (w, .09, .66), (-8, 0, 0), .04, 1)]); rails.extend([cyl((x, y, z), (x, y, z + .38), .025, seg=6), tube([(x - w / 2 + .05, y + .30, z + 1.0), (x - w / 2 + .05, y + .33, z + 1.17), (x + w / 2 - .05, y + .33, z + 1.17), (x + w / 2 - .05, y + .30, z + 1.0)], [.014] * 4, 5)])
    for y in (-1.3, -.2, .9): [seat(s * .66, y, .62) for s in (1, -1)]
    for y in (-4.0, -2.8, -1.6, -.4, .8, 2.0, 3.2): seat(.66, y, 2.42)
    for y in (-4.0, -1.6, -.4, .8, 2.0, 3.2): seat(-.66, y, 2.42)
    seat(0, 4.35, 2.42, 2.0)
    engine = [box((0, 4.2, 1.15), (2.2, 1.8, 1.1), bevel=0)]
    # The cab: a chair, a dash with dials, a half wall behind the driver
    seats += [box((-.66, -4.10, 1.08), (.52, .48, .13), bevel=.05), box((-.66, -3.82, 1.46), (.50, .11, .72), (-8, 0, 0), .05)]
    cab = [box((-.62, -4.95, 1.18), (1.05, .42, .34), (18, 0, 0), .05), box((-.66, -3.62, 1.32), (1.04, .04, 1.40), bevel=0), cyl((-.66, -4.10, .62), (-.66, -4.10, 1.04), .06, seg=10), cyl((-.66, -4.78, 1.18), (-.66, -4.63, 1.55), .035, seg=8), box((-.10, -4.3, 1.02), (.03, 1.3, .80), bevel=.01, seg=1)]
    dials = [cyl((x, -4.80, 1.375), (x, -4.795, 1.395), .05, seg=14) for x in (-.80, -.66, -.52)]
    # The stair (you don't climb it, it just belongs there), poles and yellow grips
    stair = [box((-.80, -3.2 + i * .27, .75 + i * .21), (.62, .27, .05), bevel=0) for i in range(8)]
    poles = [cyl((x, y, .62), (x, y, 2.3), .018, seg=6) for x, y in ((.15, -3.6), (.22, -.75), (-.22, -.75), (.22, 1.4), (-.22, 1.4))] + both(cyl((.24, -2.0, 2.05), (.24, 1.6, 2.05), .016, seg=6))
    trim = [box((0, -L - .02, .42), (2.46, .16, .2), bevel=.04), box((0, L, .42), (2.4, .12, .2), bevel=.04), box((0, -L + .03, 2.42), (2.06, .20, .36), (-3, 0, 0), .02)] + both(tube([(1.18, -L + .06, 2.5), (1.42, -L - .16, 2.4), (1.44, -L - .18, 2.0)], [.025] * 3, 6), box((1.44, -L - .18, 1.9), (.2, .09, .36), bevel=.03))
    trim += [box((W + .005, y, 1.42), (.05, .05, 1.76), bevel=0) for y in (-4.92, -3.88)]
    st = _steer("Black_Steer", (-.66, -4.62, 1.56), 40, .21)
    P = [b, front, skirt, join(glass, "Glass_Windows"), join(floor, "Gunmetal_Floor"), join(seats, "PaintBlue_Seats"), join(rails + poles + stair, "Yellow_Rails"), join(engine + cab + trim, "Black_Trim"), join(dials, "Light_Dials"), st,
         join(both(ball((.92, -L - .04, .78), (.2, .07, .11), sub=2)), "Light_Head"), join(both(box((1.12, L + .01, 1.1), (.14, .05, .55), bevel=.02)), "Red_Tail"), join([box((0, -L - .075, 2.42), (1.7, .02, .24), (-3, 0, 0), 0)], "Black_Board")]
    for n, s, y in (("FL", 1, -2.9), ("FR", -1, -2.9), ("BL", 1, 2.7), ("BR", -1, 2.7)): P += _mag(n, (s * 1.05, y, .48), .48, .30, 8, 0, "Metal", s * .10, .24, 22, fat=1.6, out=s * .06)
    done("Bus", P, ao=.5, dist=.5)


if __name__ == "__main__":
    for f in [globals()[n] for n in (sys.argv[1:] or ["Tank", "MonsterTruck", "Quad", "Bus", "Ufo"])]: f()

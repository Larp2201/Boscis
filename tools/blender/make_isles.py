"""The bigger islands (World/IslandSouth.cs): the motel, the villa, the bureau's offices and the army's facility. All of them can be walked through.
Run: python3 tools/blender/make_isles.py [Name ...]   Front = -Y, origin on the ground in the middle."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_props import *
from make_island import b, at, bar, beam, out, dome


def wall(x0, y0, x1, y1, z0, z1, t=.24, holes=()):
    """A straight wall along x or y with openings (middle along the wall, width, sill, top) in it."""
    along = abs(x1 - x0) > abs(y1 - y0); a, e = (x0, x1) if along else (y0, y1); a, e = min(a, e), max(a, e); parts = []
    def put(p, q, lo, hi):
        if q - p < .01 or hi - lo < .01: return
        m = (p + q) / 2; parts.append(b((m, y0, (lo + hi) / 2) if along else (x0, m, (lo + hi) / 2), (q - p, t, hi - lo) if along else (t, q - p, hi - lo)))
    at_ = a
    for c, w, sill, top in sorted(holes):
        put(at_, c - w / 2, z0, z1); put(c - w / 2, c + w / 2, z0, z0 + sill); put(c - w / 2, c + w / 2, z0 + top, z1); at_ = c + w / 2
    put(at_, e, z0, z1); return parts

def pane(x0, y0, x1, y1, z0, holes, t=.24, bars=1, glass=True):
    """Frames (and glass) for the windows of the same wall."""
    along = abs(x1 - x0) > abs(y1 - y0); fr, gl = [], []
    for c, w, sill, top in holes:
        def g(u, v, su, sv, d): return b((u, y0, v) if along else (x0, u, v), (su, d, sv) if along else (d, su, sv))
        mid = z0 + (sill + top) / 2; h = top - sill
        for s in (-1, 1): fr.append(g(c + s * (w / 2 - .04), mid, .08, h, t + .08)); fr.append(g(c, mid + s * (h / 2 - .04), w, .08, t + .08))
        for i in range(bars): fr.append(g(c - w / 2 + w * (i + 1) / (bars + 1), mid, .05, h - .1, .08))
        if glass and sill > .3: gl.append(g(c, mid, w - .1, h - .1, .03))
    return fr, gl

def Motel():
    reset(); W, D, H = 26., 6., 3.1; n = 5; walls, inner, fr, gl, doors = [], [], [], [], []; step = W / n
    front = [];
    for i in range(n): c = -W / 2 + step * (i + .5); front += [(c - 1.3, 1.15, 0, 2.2), (c + .95, 1.9, .85, 2.15)]
    walls += wall(-W / 2, -D / 2, W / 2, -D / 2, 0, H, holes=front); f, g = pane(-W / 2, -D / 2, W / 2, -D / 2, 0, [h for h in front if h[2] > 0]); fr += f; gl += g
    back = [(-W / 2 + step * (i + .5), 1., 1.5, 2.2) for i in range(n)]; walls += wall(-W / 2, D / 2, W / 2, D / 2, 0, H, holes=back); f, g = pane(-W / 2, D / 2, W / 2, D / 2, 0, back); fr += f; gl += g
    for s in (-1, 1): walls += wall(s * W / 2, -D / 2, s * W / 2, D / 2, 0, H)
    for i in range(1, n): inner += wall(-W / 2 + step * i, -D / 2, -W / 2 + step * i, D / 2, 0, H, .16, [(1.9, 1.1, 0, 2.2)])
    for c, w, s, t in front:
        if s == 0:
            for k in (-1, 1): doors.append(b((c + k * (w / 2 + .05), -D / 2, 1.13), (.1, .34, 2.26)))
            doors.append(b((c, -D / 2, 2.27), (w + .2, .34, .1)))
            leaf = b((c - w / 2 + .04, -D / 2 - w / 2, 1.08), (.05, w, 2.12)); doors.append(leaf)
    floor = b((0, -.9, .02), (W + .5, D + 2.4, .1)); roof = [b((0, -.8, H + .12), (W + .9, D + 2.8, .24)), b((0, D / 2 + .3, H + .42), (W + .9, .2, .5))]; trim = [b((0, -D / 2 - 1.95, H + .14), (W + 1., .12, .42)), b((0, -D / 2 - 1.98, H - .1), (W + 1., .06, .08))]
    posts = [bar((-W / 2 + step * i, -D / 2 - 1.75, .05), (-W / 2 + step * i, -D / 2 - 1.75, H), .06) for i in range(n + 1)]
    lamps = [ball((-W / 2 + step * (i + .5) - 1.3, -D / 2 - .3, 2.5), .1, sub=2) for i in range(n)]; units = [b((-W / 2 + step * (i + .5) + .95, -D / 2 - .22, .5), (.9, .42, .5), bevel=.03) for i in range(n)]
    out("Motel", {"HouseB_Walls": walls, "Wall_Inner": inner, "White_Frames": fr, "Pane_Glass": gl, "Paint_Doors": doors, "Concrete_Floor": [floor], "Roof_Roof": roof, "PaintYellow_Trim": trim, "PaintWhite_Posts": posts, "LampLight_Lamps": lamps, "Metal_Units": units}, ao=.5, dist=1.2)

def Villa():
    """Two white storeys, one pushed over the other, glass to the floor, stairs inside, a terrace on the roof of the ground floor and a pool in front."""
    reset(); H = 3.5; wh, wood, fr, gl, fl, gold, stone = [], [], [], [], [], [], []
    X, Y0, Y1 = 11., -6., 6.
    big = [(-8., 4.6, .0001, 2.9), (-2.2, 5.2, .4, 2.9), (7.4, 5., .4, 2.9)]; door = [(2.6, 2.2, 0, 2.7)]
    wh += wall(-X, Y0, X, Y0, 0, H, .3, big[1:] + [(-8., 3.4, 0, 2.9)] + door); f, g = pane(-X, Y0, X, Y0, 0, big[1:], .3, 2); fr += f; gl += g
    f, _ = pane(-X, Y0, X, Y0, 0, door + [(-8., 3.4, 0, 2.9)], .3, 0, False); fr += f
    side = [(-3., 4., .5, 2.8), (3., 3., .5, 2.8)]
    for s in (-1, 1): wh += wall(s * X, Y0, s * X, Y1, 0, H, .3, side); f, g = pane(s * X, Y0, s * X, Y1, 0, side, .3, 1); fr += f; gl += g
    wh += wall(-X, Y1, X, Y1, 0, H, .3)
    wh += wall(-4.6, 1.2, -4.6, Y1, 0, H, .2, [(2.4, 1.3, 0, 2.5)]) + wall(5.6, Y0, 5.6, Y1, 0, H, .2, [(-2.4, 2.2, 0, 2.7), (3.6, 1.3, 0, 2.5)])
    fl.append(b((0, 0, .03), (2 * X, 12., .12)))
    # the slab between the floors, with a hole for the stairs (x -3.8 .. 2.6, y 3.9 .. 5.8)
    slab = [b((0, -1.3, H + .15), (2 * X + .6, 10.4, .3)), b((-7.4, 4.9, H + .15), (7.2, 2.1, .3)), b((6.95, 4.9, H + .15), (8.7, 2.1, .3))]; wh += slab
    for i in range(20): wood.append(b((-3.6 + i * .32, 4.85, .06 + (i + 1) * .1825 - .06), (.36, 1.8, .12)))
    for s in (3.96,): gold.append(bar((-3.6, s, 1.05), (2.5, s, H + 1.2), .03)); gold += [bar((-3.6 + i * 1.22, s, i * .7), (-3.6 + i * 1.22, s, 1.05 + i * .73), .018) for i in range(6)]
    # upstairs: a smaller box, a terrace round its front
    Z = H + .3; x0, x1, y0, y1 = -6.4, 9.4, -2.2, 6.; up = [(-3.4, 1.9, 0, 2.6), (1.2, 4.6, .3, 2.6), (6.4, 3.6, .3, 2.6)]
    wh += wall(x0, y0, x1, y0, Z, Z + 3., .28, up) + wall(x0, y1, x1, y1, Z, Z + 3., .28) + wall(x0, y0, x0, y1, Z, Z + 3., .28, [(1.5, 3.4, .5, 2.4)]) + wall(x1, y0, x1, y1, Z, Z + 3., .28, [(1.5, 3.4, .5, 2.4)]); wh += wall(3.6, y0, 3.6, y1, Z, Z + 3., .18, [(0., 1.3, 0, 2.4)])
    f, g = pane(x0, y0, x1, y0, Z, up[1:], .28, 2); fr += f; gl += g; f, _ = pane(x0, y0, x1, y0, Z, up[:1], .28, 0, False); fr += f
    for x in (x0, x1): f, g = pane(x, y0, x, y1, Z, [(1.5, 3.4, .5, 2.4)], .28, 1); fr += f; gl += g
    wh.append(b(((x0 + x1) / 2, 1.5, Z + 3.13), (x1 - x0 + 1.8, 9.4, .26))); wood.append(b(((x0 + x1) / 2, -3.22, Z + 3.13), (x1 - x0 + 1.84, .06, .3)))
    rail = [b((0, -6.4, Z + .5), (22.2, .03, .95)), b((-11.1, -2.4, Z + .5), (.03, 8., .95)), b((11.1, -2.4, Z + .5), (.03, 8., .95))]; gl += rail
    gold += [b((0, -6.4, Z + 1.), (22.3, .06, .05), bevel=.01), b((-11.1, -2.4, Z + 1.), (.06, 8., .05), bevel=.01), b((11.1, -2.4, Z + 1.), (.06, 8., .05), bevel=.01)]
    wood += [b((-10.3 + i * .22, -6.19, 1.75), (.14, .08, 3.4)) for i in range(3)] + [b((4.2 + i * .22, -6.19, 1.75), (.14, .08, 3.4)) for i in range(4)]
    stone += [b((2.6, -7.2, .05), (3.4, 2.2, .14)), b((0, -9.6, .02), (24., 3.4, .1)), b((0, -15.7, .02), (24., 2.2, .1)), b((-10.2, -12.8, .02), (3.6, 3.8, .1)), b((9.6, -12.8, .02), (4.8, 3.8, .1))]
    pool = [b((-.6, -11.3, -.02), (15.9, .3, .3), bevel=.04), b((-.6, -14.6, -.02), (15.9, .3, .3), bevel=.04), b((-8.4, -12.95, -.02), (.3, 3.4, .3), bevel=.04), b((7.2, -12.95, -.02), (.3, 3.4, .3), bevel=.04)]; water = b((-.6, -12.95, .06), (15.4, 3.1, .02))
    lamps = [ball((x, -6.45, 3.05), .11, sub=2) for x in (1.2, 4.05)] + [beam((x, y, H - .06), (x, y, H), .16, 14) for x in (-8, -1, 2.6, 8.2) for y in (-3, 2)]
    out("Villa", {"PaintWhite_Walls": wh, "Teak_Wood": wood, "Gunmetal_Frames": fr, "Glass_Panes": gl, "Marble_Floor": fl, "Gold_Rails": gold, "Limestone_Terrace": stone, "PoolTile_Edge": pool, "WaterStill_Pool": [water], "LampLight_Lamps": lamps}, ao=.45, dist=1.4)

def Warehouse():
    """The gang's first place: 14 x 11, brick, a roller door that's stuck half open, high windows, steel under a tin roof, a loading step."""
    reset(); W, D, H = 14., 11., 4.6; X, Y = W / 2, D / 2; gate, door = (-3.2, 3.6, 0, 3.4), (3.6, 1.2, 0, 2.3); tops = [(x, 2.2, 2.9, 4.1) for x in (-4.4, 0, 4.4)]
    walls = wall(-X, -Y, X, -Y, 0, H, .3, [gate, door, (5.6, 1.4, 1.3, 2.7)]) + wall(-X, Y, X, Y, 0, H, .3, tops); fr, gl = pane(-X, Y, X, Y, 0, tops, .3, 3); f, g = pane(-X, -Y, X, -Y, 0, [(5.6, 1.4, 1.3, 2.7)], .3, 1); fr += f; gl += g
    for s in (-1, 1):
        side = [(y, 2., 2.9, 4.1) for y in (-3., 0, 3.)]; walls += wall(s * X, -Y, s * X, Y, 0, H, .3, side); f, g = pane(s * X, -Y, s * X, Y, 0, side, .3, 3); fr += f; gl += g
    # gable ends and piers
    from make_town import mesh
    for y in (-Y, Y): walls.append(mesh("g", [(-X - .15, y - .15, H), (X + .15, y - .15, H), (0, y - .15, H + 1.7), (-X - .15, y + .15, H), (X + .15, y + .15, H), (0, y + .15, H + 1.7)], [(0, 1, 2), (5, 4, 3), (0, 3, 4, 1), (1, 4, 5, 2), (2, 5, 3, 0)]))
    piers = [b((s * (X + .1), y, H / 2), (.24, .4, H)) for s in (1, -1) for y in (-Y + .1, -1.5, 1.5, Y - .1)] + [b((x, Y + .1, H / 2), (.4, .24, H)) for x in (-6.6, -2.2, 2.2, 6.6)]
    roof = []; n = 58
    for s in (-1, 1):
        v = []
        for j in (0, 1): v += [(s * (X + .45) * (1 - j), -Y - .4 + (D + .8) * i / n, H - .1 + 1.95 * j + (.03 if i % 2 else -.03)) for i in range(n + 1)]
        o = mesh("r", v, [(i, i + 1, n + 2 + i, n + 1 + i) if s < 0 else (i, n + 1 + i, n + 2 + i, i + 1) for i in range(n)]); m = o.modifiers.new("t", "SOLIDIFY"); m.thickness = .04; bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier="t"); roof.append(o)
    steel = []
    for y in (-2.8, 0, 2.8):
        steel += [bar((-X, y, H - .12), (X, y, H - .12), .12), bar((-X, y, H - .1), (0, y, H + 1.55), .1), bar((X, y, H - .1), (0, y, H + 1.55), .1), bar((0, y, H - .1), (0, y, H + 1.5), .08)]
        for s in (-1, 1): steel += [bar((s * X * .5, y, H - .1), (s * X * .5, y, H + .72), .07), bar((s * X * .5, y, H - .1), (0, y, H + 1.4), .06)]
    for s in (-1, 1): steel += [bar((-3.2 + s * 1.86, -Y - .16, 0), (-3.2 + s * 1.86, -Y - .16, 3.5), .12)]
    shut = [b((-3.2, -Y - .02 + (.014 if i % 2 else -.014), 3.36 - i * .085), (3.6, .03, .084)) for i in range(10)] + [b((-3.2, -Y - .02, 2.5), (3.64, .06, .06)), beam((-5., -Y + .28, 3.55), (-1.4, -Y + .28, 3.55), .21, 18)]
    dr = [b((door[0] + s * .65, -Y, 1.18), (.1, .38, 2.36)) for s in (1, -1)] + [b((door[0], -Y, 2.36), (1.4, .38, .1)), b((door[0] + .58, -Y - .58, 1.12), (.06, 1.14, 2.22))]
    paint = [b((-3.2 + s * 1.98, -Y - .165, .9 + k * .5), (.2, .02, .25), (0, 45, 0)) for s in (1, -1) for k in range(4)]
    slab = [b((0, 0, -.1), (W + .2, D + .2, .28)), b((-3.2, -Y - 1.3, -.12), (4.6, 2.6, .28)), b((3.6, -Y - .7, -.08), (1.8, 1.3, .24))]
    # a gutter with a pipe down, a lamp over the gate, a vent
    pipe = [beam((s * (X + .42), -Y - .4, H - .16), (s * (X + .42), Y + .4, H - .16), .07, 10) for s in (1, -1)] + [beam((s * (X + .34), -Y - .3, 0), (s * (X + .34), -Y - .3, H - .16), .05, 10) for s in (1, -1)] + [beam((-3.2, -Y - .1, 3.95), (-3.2, -Y - .7, 4.05), .03, 8)]
    lamp = [dome(.24, .2, 16)]; at(lamp, (-3.2, -Y - .72, 3.86)); bulb = [ball((-3.2, -Y - .72, 3.86), .1, sub=2)]
    out("Warehouse", {"Brick_Walls": walls + piers, "Gunmetal_Steel": steel + fr, "Pane_Glass": gl, "Zinc_Roof": roof, "Metal_Shutter": shut + pipe, "PaintBlue_Door": dr, "LineYellow_Marks": paint, "Concrete_Floor": slab, "Rust_Lamp": lamp, "LampLight_Bulb": bulb}, ao=.5, dist=1.6)

def _complex(name, W, D, H, rooms, skin, inside, floor, army):
    """A long building: a hall down the middle, rooms on both sides, one big room at the end."""
    reset(); C = 2.2; wa, inn, fr, gl, fl, roof, trim, lamps = [], [], [], [], [], [], [], []; y0, y1 = -D / 2, D / 2; big = D * .3; r1 = y1 - big; step = (r1 - y0) / rooms
    front = [(0, 3., 0, 2.8)] + [(s * (W / 4 + .8), W * .26, 1., 2.5) for s in (-1, 1)]; wa += wall(-W / 2, y0, W / 2, y0, 0, H, .4, front); f, g = pane(-W / 2, y0, W / 2, y0, 0, front[1:], .4, 3); fr += f; gl += g; f, _ = pane(-W / 2, y0, W / 2, y0, 0, front[:1], .4, 0, False); fr += f
    win = [(y0 + step * (i + .5), 1.8 if army else 2.6, 1.9 if army else 1., 2.6) for i in range(rooms)]
    for s in (-1, 1): wa += wall(s * W / 2, y0, s * W / 2, y1, 0, H, .4, win); f, g = pane(s * W / 2, y0, s * W / 2, y1, 0, win, .4, 2); fr += f; gl += g
    wa += wall(-W / 2, y1, W / 2, y1, 0, H, .4, [(W * .3, 1.5, 0, 2.5)])
    for s in (-1, 1):
        dw = [(y0 + step * (i + .5), 1.5, 0, 2.4) for i in range(rooms)]; lk = [] if army else [(y0 + step * (i + .5) + 1.9, 1.5, 1., 2.2) for i in range(rooms)]
        inn += wall(s * C, y0, s * C, r1, 0, H, .18, dw + lk); f, _ = pane(s * C, y0, s * C, r1, 0, dw + lk, .18, 0, False); fr += f
        for i in range(1, rooms): inn += wall(s * C, y0 + step * i, s * W / 2, y0 + step * i, 0, H, .16)
        inn += wall(s * C, r1, s * W / 2, r1, 0, H, .2)
    fl.append(b((0, 0, .02), (W, D, .12))); roof.append(b((0, 0, H + .14), (W + .7, D + .7, .28)))
    for s in (-1, 1): trim += [b((s * (W / 2 + .3), 0, H + .42), (.24, D + .8, .5)), b((0, s * (D / 2 + .3), H + .42), (W + .8, .24, .5))]
    trim += [b((0, y0 - 1.5, 3.05), (5.4, 3., .22), bevel=.03)]; fr += [beam((s * 2.4, y0 - 2.7, 0), (s * 2.4, y0 - 2.7, 3.), .1, 12) for s in (-1, 1)]
    for i in range(rooms):
        y = y0 + step * (i + .5); lamps += [b((0, y, H - .05), (.3, 1.5, .06))] + [b((s * (W / 4 + C / 2), y, H - .05), (1.5, .3, .06)) for s in (-1, 1)]
    lamps += [b((s * W * .22, r1 + big / 2, H - .05), (1.8, .4, .06)) for s in (-1, 1)]
    if army:
        # pipes along the hall, thick ribs outside
        fr += [bar((s * (C - .2), y0 + .3, H - .3 - k * .18), (s * (C - .2), y1 - .3, H - .3 - k * .18), .06) for s in (-1, 1) for k in (0, 1)]
        for s in (-1, 1): wa += [b((s * (W / 2 + .3), y0 + D * (i + .5) / 8, H * .45), (.5, .7, H * .9), bevel=.06) for i in range(8)]
    else:
        trim += [b((s * (W / 2 + .23), 0, .35), (.1, D, .7)) for s in (-1, 1)]
        trim.append(beam((0, y0 - .2, 3.75), (0, y0 - .3, 3.75), .62, 32))
    out(name, {skin + "_Walls": wa, inside + "_Inner": inn, "Gunmetal_Frames": fr, "Pane_Glass": gl, floor + "_Floor": fl, "Concrete_Roof": roof, ("Olive" if army else "Navy" if False else "PaintBlue") + "_Trim": trim, "LampLight_Lamps": lamps}, ao=.5, dist=1.3)

def Bureau(): _complex("Bureau", 24., 30., 4.4, 3, "Limestone", "Wall", "OfficeCarpet", False)
def Facility(): _complex("Facility", 28., 40., 4.8, 4, "Concrete", "LabPanel", "Concrete", True)

ALL = [Warehouse, Motel, Villa, Bureau, Facility]
if __name__ == "__main__":
    w = sys.argv[1:]
    for f in ALL:
        if not w or f.__name__ in w: f(); print(f.__name__, "done")

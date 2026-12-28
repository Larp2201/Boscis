"""What an airport is built of: the hall (roof, glass, doors, gates, ends), jet bridges, control towers, hangars, and what drives about on the apron.
Run: python make_airfield.py [names]   Front = -Y (Unity's +Z), origin on the floor."""
import sys, os, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_planes import *
from make_props import _cut
def rb(at_, size, r=.03, rot=(0, 0, 0)): return box(at_, size, rot, r, 2)
def pipe(pts, r, seg=8): return [cyl(a, c, r, seg=seg) for a, c in zip(pts, pts[1:])]
def arches(o, ys, r, z, half=3):
    """Cuts the wheels' arches out of a body."""
    for y in ys: _cut(o, cyl((-half, y, z), (half, y, z), r, seg=22))
    return o

# ------------------------------------------------------------------------------------------------ the hall: 18 m deep, bays of 4 m
UP = lambda y, k=1: 7.0 + 1.3 * ((y - 9) / 9) ** 2 * k                      # the underside of the roof (y 0 = the glass on the apron side, 18 = the street side)
def roof(x0, x1, y0, y1, under, thick=.55, slats=.5, seams=1.0):
    """A roof like a gull's wings: seams on top, a white edge, wood underneath, two lines of light."""
    N = 26; ys = [y0 + (y1 - y0) * i / N for i in range(N + 1)]; th = lambda y: thick * (.32 + .68 * math.sin(math.pi * min(1, max(0, (y - y0) / (y1 - y0)))) ** .5)
    def strip(xa, xc, lo, hi): return loft([[(x, y, lo(y)) for x in (xa, xc)] + [(x, y, hi(y)) for x in (xc, xa)] for y in ys])
    core = strip(x0, x1, lambda y: under(y) + .06, lambda y: under(y) + th(y)); n = max(1, round((x1 - x0) / seams)); seam = [strip(x0 + (i + .5) * (x1 - x0) / n - .025, x0 + (i + .5) * (x1 - x0) / n + .025, lambda y: under(y) + th(y) - .02, lambda y: under(y) + th(y) + .07) for i in range(n)]
    m = max(1, round((x1 - x0) / slats)); w = (x1 - x0) / m; wood = [strip(x0 + i * w + w * .08, x0 + (i + 1) * w - w * .08, lambda y: under(y), lambda y: under(y) + .07) for i in range(m)]
    edge = [box(((x0 + x1) / 2, y, under(y) + th(y) / 2 + .03), (x1 - x0, .12, th(y) + .16), bevel=0) for y in (y0, y1)]
    return core, seam, wood, edge
def HallRoof():
    """One bay of roof, 4 m wide, from 2.4 m over the apron to 4 m over the street."""
    reset(); c, s, w, e = roof(-2, 2, -2.4, 22, UP); glow = [loft([[(x, y, UP(y) + z) for x, z in ((-.09, -.035), (.09, -.035), (.09, .03), (-.09, .03))] for y in [3 + i * .8 for i in range(16)]])]
    beam_ = [loft([[(sx + a, y, UP(y) + z) for a, z in ((-.06, -.26), (.06, -.26), (.06, .02), (-.06, .02))] for y in [-.6 + i * .8 for i in range(25)]]) for sx in (-2, 2)]
    out("HallRoof", {"Zinc_Roof": c, "Tin_Seams": s, "Laminate_Slats": w, "PaintWhite_Edge": e, "White_Beams": beam_, "Light_Strip": glow}, dist=1.2)
def glassbay(top, door=0, wide=4.0, gate=False):
    """A piece of the glass wall. door: how wide the way through is."""
    W = wide / 2; fr = [b((s * (W - .001), 0, top / 2), (.13, .30, top)) for s in (-1, 1)] + [b((0, -.05, .09), (wide, .22, .18))] if not door else [b((s * (W - .001), 0, top / 2), (.13, .30, top)) for s in (-1, 1)]
    gl = []; wh = []; st = []; hs = [2.75, 5.4]
    for h in hs: fr.append(b((0, 0, h), (wide, .16, .10)))
    fr += [b((0, .02, (2.75 + top) / 2), (.07, .14, top - 2.75))]; gl += [b((s * W / 2, 0, (2.8 + top) / 2), (W - .1, .03, top - 2.8)) for s in (-1, 1)]
    if door:
        d = door / 2; fr += [b((s * (d + .05), 0, 1.38), (.10, .20, 2.76)) for s in (-1, 1)] + [b((s * (d + W) / 2, -.03, .09), (W - d, .16, .18)) for s in (-1, 1)]; gl += [b((s * (d + W) / 2, 0, 1.4), (W - d - .1, .03, 2.6)) for s in (-1, 1)]
    else: fr += [b((0, .02, 1.4), (.07, .12, 2.76))]; gl += [b((s * W / 2, 0, 1.45), (W - .1, .03, 2.55)) for s in (-1, 1)]; wh += [b((s * W / 2, -.017, 1.25), (W - .3, .004, .05)) for s in (-1, 1)]
    return fr, gl, wh
def HallGlass():
    reset(); f, g, w = glassbay(8.28); out("HallGlass", {"PaintWhite_Frame": f, "Glass_Panes": g, "White_Marks": w}, dist=.8)
def HallDoor():
    """The same with sliding doors that stand open, 2.6 m, and a canopy lamp over them."""
    reset(); f, g, w = glassbay(8.28, 2.6); st = [b((0, -.10, 2.70), (2.9, .26, .22), bevel=.02)]; g += [b((s * 1.62, .10, 1.3), (.60, .025, 2.4)) for s in (-1, 1)]; st += [b((s * x, .10, 1.3), (.05, .05, 2.45)) for s in (-1, 1) for x in (1.32, 1.92)]
    lamp = [b((0, -.235, 2.70), (.30, .012, .10))]; mat = [b((0, -.5, .025), (2.5, 1.3, .05))]
    out("HallDoor", {"PaintWhite_Frame": f, "Glass_Panes": g, "White_Marks": w, "Steel_Rail": st, "NeonGreen_Lamp": lamp, "Rubber_Mat": mat}, dist=.8)
def HallGate():
    """Where a jet bridge starts: a wall with a doorway, a yellow sign and a desk's worth of screens."""
    reset(); f, g, _ = glassbay(8.28, 2.6); wall_ = [b((s * 1.66, .02, 1.38), (.70, .22, 2.76)) for s in (-1, 1)]; g = g[:2]; sign = [b((0, .20, 3.2), (3.2, .10, .62), bevel=.02)]; blk = [b((0, .252, 3.2), (3.0, .006, .46))]; blue = [b((s * 1.66, .14, 1.75), (.46, .04, .32), bevel=.01) for s in (-1, 1)]
    out("HallGate", {"PaintWhite_Frame": f, "Glass_Panes": g, "LabPanel_Wall": wall_, "Yellow_Sign": sign, "Black_Panel": blk, "PcScreen_Screens": blue}, dist=.8)
def HallColumn():
    """A white tree: one foot, four branches up to the roof."""
    reset(); wh = [lathe([(.46, 0), (.46, .10), (.30, .22), (.24, .6), (.21, 3.6), (.25, 4.0), (.10, 4.2), (0, 4.2)], 20)]
    for sx in (-1, 1):
        for sy in (-1, 1): wh.append(tube([(sx * .05, sy * .05, 3.7), (sx * .45, sy * .55, 4.7), (sx * 1.9, sy * 2.6, UP(9 + sy * 2.6) - .02)], [.13, .11, .07], 10)); wh.append(cyl((sx * 1.9, sy * 2.6, UP(9 + sy * 2.6) - .12), (sx * 1.9, sy * 2.6, UP(9 + sy * 2.6) + .02), .13, seg=12))
    seat = [lathe([(.95, .40), (.98, .44), (.95, .48), (.5, .48), (.5, .40)], 24)]; st = [b((.72 * math.cos(q), .72 * math.sin(q), .2), (.05, .05, .4), (0, 0, math.degrees(q))) for q in [i / 6 * T for i in range(6)]]
    out("HallColumn", {"PaintWhite_Tree": wh, "Laminate_Seat": seat, "Steel_Legs": st}, dist=1.0)
def HallEnd():
    """The short side of the hall, 18 m: panels with gaps between them, a band of glass under the roof, a door for people who work here. Its outside is -Y (turn it), centred."""
    reset(); W = 9.0; pan = []; gap = []; fr = []; gl = []; n = 12; w = 2 * W / n
    for i in range(n):
        x = -W + (i + .5) * w; h0 = 0
        for z0, z1 in ((.0, 2.1), (2.1, 4.2), (4.2, 5.6)): pan += [b((x, -.10, (z0 + z1) / 2), (w - .03, .06, z1 - z0 - .03)), b((x, .10, (z0 + z1) / 2), (w - .012, .06, z1 - z0 - .012))]
        t0, t1 = UP(x + 9 - w / 2), UP(x + 9 + w / 2); gl.append(loft([[(x - w / 2, y, 5.65) for y in (-.015, .015)] + [(x - w / 2, y, t0) for y in (.015, -.015)], [(x + w / 2, y, 5.65) for y in (-.015, .015)] + [(x + w / 2, y, t1) for y in (.015, -.015)]])); fr.append(b((x - w / 2, 0, (5.6 + t0) / 2), (.08, .20, t0 - 5.6)))
    gap = [b((0, 0, 2.8), (2 * W, .16, 5.6))]; fr += [b((W, 0, (5.6 + UP(18)) / 2), (.08, .20, UP(18) - 5.6)), b((0, 0, 5.62), (2 * W, .24, .10))] + [b((s * (W + .06), 0, UP(18) / 2), (.14, .30, UP(18))) for s in (-1, 1)]
    door = [b((4.5, .145, 1.05), (1.0, .04, 2.1), bevel=.01)]; st = [b((4.12, .18, 1.05), (.04, .05, .18), bevel=.01)]; gr = [b((4.5, .15, 2.3), (.4, .03, .14))]
    out("HallEnd", {"LabPanel_Panels": pan, "Gunmetal_Behind": gap, "PaintWhite_Frame": fr, "Glass_Band": gl, "PaintBlue_Door": door, "Steel_Handle": st, "NeonGreen_Lamp": gr}, dist=.8)
def letters3(words, high, deep=.16):
    bpy.ops.object.text_add(); o = bpy.context.active_object; o.data.body = words; o.data.size = high * 1.4; o.data.align_x = "CENTER"; o.data.extrude = deep / 2; o.data.offset = high * .02; o.data.resolution_u = 3; bpy.ops.object.convert(target="MESH"); o = bpy.context.active_object
    o.data.transform(Matrix.Rotation(math.pi / 2, 4, "X")); return o
def standing(words, high):
    """Letters on two rails on a roof."""
    o = letters3(words, high); w = max(v.co.x for v in o.data.vertices); r = [b((0, .05, z), (2 * w, .06, .06)) for z in (-.06, high * .5)]; n = max(2, int(w / 1.2)); return [o], r + [bar((x, .05, high * .55), (x, .9, -.35), .05) for x in [-w + .3 + i * (2 * w - .6) / n for i in range(n + 1)]] + [bar((x, .05, high * .55), (x, .05, -.35), .05) for x in [-w + .3 + i * (2 * w - .6) / n for i in range(n + 1)]]
def HallName():
    reset(); l, r = standing("BANANA INTERNATIONAL", 1.5); out("HallName", {"Yellow_Letters": l, "Gunmetal_Rails": r}, dist=.6)
def DeskGantry():
    """Over a check-in desk (3 m): two posts behind it, a white beam, a screen."""
    reset(); wh = [rb((s * 1.42, .30, 1.7), (.10, .14, 3.4), .02) for s in (-1, 1)] + [rb((0, .18, 3.25), (3.0, .46, .34), .04)]; bl = [rb((0, -.06, 2.72), (1.7, .06, .62), .015)]; sc = [b((0, -.093, 2.72), (1.6, .004, .53))]; st = [cyl((s * .6, -.03, 2.9), (s * .6, .02, 3.12), .02, seg=8) for s in (-1, 1)]; ye = [b((0, -.053, 3.25), (2.96, .006, .10))]; gl = [b((0, .10, 3.075), (2.6, .16, .015))]
    out("DeskGantry", {"PaintWhite_Beam": wh, "Black_Case": bl, "PaneBlue_Screen": sc, "Steel_Arms": st, "Yellow_Line": ye, "Light_Under": gl}, dist=.5)
def FlightBoard():
    """The board that hangs from the roof, 10.4 by 3.2. The letters are the game's."""
    reset(); bk = [rb((0, 0, 0), (10.4, .28, 3.2), .05)]; st = [cyl((s * x, 0, 1.6), (s * x, 0, 3.6), .025, seg=8) for s in (-1, 1) for x in (4.6, 1.6)] + [b((0, s * .145, z), (10.2, .012, .03)) for s in (-1, 1) for z in (-1.5, 1.5)]; ln = [b((0, s * .143, .92 - i * .56), (9.9, .004, .02)) for i in range(5) for s in (-1, 1)]
    out("FlightBoard", {"Black_Board": bk, "Steel_Rods": st, "Gunmetal_Lines": ln}, dist=.5)

def JetBridge():
    """From the gate's floor up to an aeroplane's door: 18.9 m along -Y and 2.85 m up. Two tunnels, one inside the other, on a leg with wheels; a rubber hood at the end."""
    reset(); up = 2.85 / 18.95; shear = lambda os_: [o.data.transform(Matrix(((1, 0, 0, 0), (0, 1, 0, 0), (0, -up, 1, 0), (0, 0, 0, 1)))) or o for o in flat([os_])]
    wh = []; gl = []; fr = []; fl = []; gm = []; ye = []; lt = []; rb_ = []
    def tunnel(y0, y1, w, h, base):  # y0 > y1
        n = max(4, round((y0 - y1) / .32)); d = (y0 - y1) / n
        for s in (-1, 1):
            for z0, z1 in ((base, .95), (2.05, h)):  # the ribbed sides
                v = []; f = []
                for i in range(n):
                    for t, o_ in ((0, 0), (.2, .05), (.5, .05), (.7, 0)): v += [(s * (w + o_), y0 - (i + t) * d, z0), (s * (w + o_), y0 - (i + t) * d, z1)]
                v += [(s * w, y1, z0), (s * w, y1, z1)]; f = [(k * 2, k * 2 + 1, k * 2 + 3, k * 2 + 2) for k in range(len(v) // 2 - 1)]; o = raw(v, f)
                if sum((p.normal * p.area for p in o.data.polygons), V()).x * s < 0: o.data.flip_normals()
                wh.append(o); wh.append(b((s * (w - .045), (y0 + y1) / 2, (z0 + z1) / 2), (.05, y0 - y1, z1 - z0)))
            gl.append(b((s * (w - .02), (y0 + y1) / 2, 1.5), (.03, y0 - y1, 1.1))); m = max(2, round((y0 - y1) / 1.6))
            fr.extend([b((s * (w - .01), y0 - (y0 - y1) * i / m, 1.5), (.11, .08, 1.14)) for i in range(m + 1)] + [b((s * (w - .01), (y0 + y1) / 2, z), (.13, y0 - y1, .07)) for z in (.95, 2.05)])
        wh.append(b((0, (y0 + y1) / 2, h + .04), (2 * w + .16, y0 - y1, .12), bevel=.02)); gm.append(b((0, (y0 + y1) / 2, base - .06), (2 * w + .10, y0 - y1, .16))); fl.append(b((0, (y0 + y1) / 2, -.02), (2 * w - .10, y0 - y1, .05)))
        lt.append(b((0, (y0 + y1) / 2, h - .03), (.14, (y0 - y1) * .86, .02))); gm.extend(b((0, y, h - .06 + .10), (2 * w + .26, .12, .22)) for y in (y0 - .06, y1 + .06)); gm.extend(b((s * (w + .06), y, (base + h) / 2), (.12, .12, h - base)) for s in (-1, 1) for y in (y0 - .06, y1 + .06))
        ye.extend(b((s * (w - .10), (y0 + y1) / 2, 1.02), (.03, y0 - y1 - .3, .05)) for s in (-1, 1))
    tunnel(0, -9.9, 1.22, 2.46, -.12); tunnel(-9.4, -17.5, 1.36, 2.60, -.18)
    for o in (wh, gl, fr, fl, gm, ye, lt): shear(o)
    # the head: level, with glass to steer by, and the bellows
    z = 2.85 * 17.5 / 18.95 - .02
    fl += [b((0, -18.2, 2.78), (2.6, 1.5, .12))]; gm += [b((0, -18.1, 2.62), (2.9, 1.5, .22))]; wh += [b((0, -18.1, 5.42), (3.0, 1.45, .14), bevel=.03)] + [b((s * 1.40, -18.0, 3.35), (.10, 1.1, 1.3)) for s in (-1, 1)] + [b((s * 1.40, -18.0, 5.2), (.10, 1.1, .4)) for s in (-1, 1)]; gl += [b((s * 1.40, -18.0, 4.5), (.03, 1.1, 1.0)) for s in (-1, 1)]; fr += [b((s * 1.40, y, 4.05), (.14, .10, 2.7)) for s in (-1, 1) for y in (-17.5, -18.55)]
    for i in range(6):
        w = 1.42 + (.05 if i % 2 else 0); y = -18.62 - i * .075; h = 5.42 + (.05 if i % 2 else 0); rb_.append(loft([[(x * w_, yy, zz if zz < 3 else h_) for x, zz in ((-1, 2.76), (-1, 9), (1, 9), (1, 2.76))] for w_, h_, yy in ((w, h, y), (w, h, y - .06), (w - .16, h - .16, y - .06), (w - .16, h - .16, y))], None, (False, False)))
    # the leg: two posts, a cross beam, a motor and two wheels
    lz = 2.85 * 14.2 / 18.95 - .25; gm += [b((s * 1.55, -14.2, (lz + .7) / 2 + .1), (.22, .26, lz + .5), bevel=.02) for s in (-1, 1)] + [b((0, -14.2, lz - .02), (3.3, .30, .22), bevel=.02), b((0, -14.2, .72), (3.3, .34, .26), bevel=.02), b((0, -14.2, .62), (1.2, .5, .34), bevel=.04)]
    ty = []
    for s in (-1, 1): a, c = wheel(s * .72, -14.2, .46, .32); ty += [a]; gm += [c]
    gm += [bar((s * 1.55, -14.2, .9), (s * 1.2, -11.0, 2.85 * 11 / 18.95 - .25), .08) for s in (-1, 1)]; am = [cyl((1.2, -17.7, 5.5), (1.2, -17.7, 5.66), .08, seg=12)]
    # a little stair for the driver
    gm += [bar((1.62, -17.4 + i * .001, 0), (1.62, -17.4, 2.7), .05)] + [b((1.75, -17.3 + i * .20, 2.6 - i * .25), (.55, .22, .04)) for i in range(11)] + [bar((x, -17.35, 2.62), (x, -15.3, .1), .05, .14) for x in (1.48, 2.02)]; ye += pipe([(2.02, -17.35, 3.55), (2.02, -15.35, 1.0), (2.02, -15.3, .1)], .02) + pipe([(2.02, -17.35, 2.62), (2.02, -17.35, 3.55)], .02)
    out("JetBridge", {"PaintWhite_Walls": wh, "Glass_Windows": gl, "Grey_Frames": fr, "Rubber_Floor": fl + rb_ + ty, "Gunmetal_Steel": gm, "Yellow_Rails": ye, "Light_Strip": lt, "NeonOrange_Beacon": am}, dist=1.0, ao=.28)

# ------------------------------------------------------------------------------------------------ the towers
def tower(name, H, k=1.0, old=False):
    """H = the floor up top. A stair winds round the stem; a deck with a railing; a room of leaning glass with a gap to go in."""
    reset(); con = []; wh = []; gl = []; st = []; dk = []; ye = []; lt = []; rd = []; R0, R1 = 1.7 * k, 1.35 * k
    n = 48; prof = [(R0 + .5, 0), (R0 + .12, .5), (R0, 1.2), (R1, H - 3.0), (R1 + .15, H - 2.2), (R1 + .9, H - 1.0), (4.1 * k + .6, H - .30), (4.1 * k + .75, H - .22), (4.1 * k + .75, H), (0, H)]
    con = [lathe(prof, n)]
    for i in range(8): q = i / 8 * T; con.append(loft([[(math.cos(q) * r - math.sin(q) * w, math.sin(q) * r + math.cos(q) * w, z) for r, w in ((ra - .15, -.10), (ra + .10, -.07), (ra + .10, .07), (ra - .15, .10))] for z, ra in ((.6, R0 + .10), (H - 3.0, R1), (H - 2.2, R1 + .15), (H - 1.05, R1 + .85))]))
    for z in [2.5 + i * 3.0 for i in range(int((H - 4) / 3))]: gl += [b(((R0 + .02) * math.cos(q) * (1 - .1 * z / H), (R0 + .02) * math.sin(q) * (1 - .1 * z / H), z), (.10, .34, .9), (0, 0, math.degrees(q))) for q in (T / 16 * 3, T / 16 * 11)]
    # the stair: from the ground at the front, 12 degrees a step
    N = round(H / .235); rise = H / N; q0 = -T / 4 - N * D(12) + D(-60); ri, ro = R0 + .22, R0 + 1.42; path = lambda q, r, z: (r * math.cos(q), r * math.sin(q), z)
    for i in range(N):
        q = q0 + (i + .5) * D(12); z = (i + 1) * rise; f = z / H; r_in = R0 + (R1 - R0) * f + .08
        if z > H - 2.4: r_in = R1 + .2 + max(0, (z - (H - 2.2)) * .5)
        v = [path(q + s * D(6.6), r, zz) for zz in (z - .05, z) for s, r in ((-1, r_in), (1, r_in), (1, ro), (-1, ro))]; st.append(mesh("s", v, [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]))
        if i % 2 == 0: ye.append(cyl(path(q, ro - .03, z), path(q, ro - .03, z + .95), .018, seg=5))
    ye.append(tube([path(q0 + (i + .5) * D(12), ro - .03, (i + 1) * rise + .95) for i in range(0, N, 2)] + [path(q0 + (N - .5) * D(12), ro - .03, H + .95)], [.025] * (len(range(0, N, 2)) + 1), 5)); st.append(tube([path(q0 + i * D(12), ro - .02, i * rise - .07) for i in range(0, N + 1, 2)], [.07] * len(range(0, N + 1, 2)), 6))
    # the deck: a way in where the stair ends
    qe = q0 + N * D(12); RD = 4.1 * k + .75; deck = lathe([(ro + .05, H - .06), (RD, H - .06)], 40); bpy.data.objects.remove(deck)
    # the stair comes up through the edge: the deck starts after it
    m = 40; ang = [qe + D(8) + (T - D(16) - D(0)) * i / m for i in range(m + 1)]
    for r in (.5, 1.0): ye.append(tube([path(a, RD - .06, H + r) for a in ang], [.02 if r < 1 else .028] * (m + 1), 5))
    ye += [cyl(path(ang[i], RD - .06, H), path(ang[i], RD - .06, H + 1.0), .022, seg=6) for i in range(0, m + 1, 2)]
    # the room on top
    RG, RT, HG = 3.1 * k + .25, 3.75 * k + .25, 2.9; ns = 12; way = min(range(ns), key=lambda i: abs(((qe + D(35) - (i + .5) / ns * T + math.pi) % T) - math.pi))
    for i in range(ns):
        a, c = i / ns * T, (i + 1) / ns * T; p = lambda q, r, z: V((r * math.cos(q), r * math.sin(q), z)); fr = lambda z: RG + (RT - RG) * (z - .85) / (HG - .85) if z > .85 else RG
        wh.append(bar(p(a, RG, H), p(a, RG, H + .85), .12)); wh.append(bar(p(a, RG, H + .85), p(a, RT, H + HG), .10))
        if i == way: wh.append(bar(p(a, fr(2.3), H + 2.3), p(c, fr(2.3), H + 2.3), .10)); gl.append(raw([p(a, fr(2.35), H + 2.35), p(c, fr(2.35), H + 2.35), p(c, RT, H + HG), p(a, RT, H + HG)], [(0, 1, 2, 3), (3, 2, 1, 0)])); continue
        wh.append(raw([p(a, RG, H), p(c, RG, H), p(c, RG, H + .85), p(a, RG, H + .85)], [(0, 1, 2, 3)])); wh.append(raw([p(a, RG - .07, H), p(c, RG - .07, H), p(c, RG - .07, H + .85), p(a, RG - .07, H + .85)], [(3, 2, 1, 0)])); wh.append(bar(p(a, RG, H + .87), p(c, RG, H + .87), .12, .07))
        if not (old and i % 4 == 1): gl.append(raw([p(a, RG, H + .9), p(c, RG, H + .9), p(c, RT, H + HG), p(a, RT, H + HG)], [(0, 1, 2, 3), (3, 2, 1, 0)]))
        # the desks along the glass
        if (i - way) % ns not in (1, ns - 1):
            q = (a + c) / 2; mid = p(q, RG - .48, H + .78); dk.append(rb(mid, (.75, 1.55 * k, .06), .015, (0, 0, math.degrees(q)))); wh.append(rb(p(q, RG - .30, H + .38), (.40, 1.35 * k, .76), .02, (0, 0, math.degrees(q))))
            for s in (-1, 1): t = p(q, RG - .28, H + .98) + V((-math.sin(q), math.cos(q), 0)) * s * .36 * k; dk.append(rb(t, (.05, .56 * k, .34), .012, (0, 12, math.degrees(q)))); (dk if old else lt).append(rb(t - V((math.cos(q), math.sin(q), -.1)) * .032, (.006, .50 * k, .28), 0, (0, 12, math.degrees(q))))
    roof_ = [lathe([(0, H + HG - .02), (RT + .30, H + HG - .02), (RT + .50, H + HG + .12), (RT + .42, H + HG + .34), (RT - .6, H + HG + .52), (0, H + HG + .62)], 40)]; Z = H + HG + .55
    st += [cyl((0, 0, Z), (0, 0, Z + 1.0), .16, seg=12), cyl((1.4 * k, .7, Z - .1), (1.4 * k, .7, Z + 2.6), .03, seg=6), cyl((-1.3 * k, 1.0, Z - .1), (-1.3 * k, 1.0, Z + 1.9), .03, seg=6), cyl((-.9, -1.4 * k, Z - .1), (-.9, -1.4 * k, Z + 1.4), .025, seg=6)] + [cyl((1.4 * k - .3, .7, Z + z), (1.4 * k + .3, .7, Z + z), .015, seg=5) for z in (1.4, 1.8, 2.2)]
    radar = loft([[(x, -.18 + .22 * (x / 1.5) ** 2 + d_, Z + 1.22 + z) for z, d_ in ((-.22, 0), (.22, .06), (.22, .10), (-.22, .04))] for x in [-1.5 + i * .3 for i in range(11)]]); wh.append(radar); wh.append(ball((.9 * k, -1.2 * k, Z + .22), .42, sub=3)); rd = [ball((1.4 * k, .7, Z + 2.66), .08, sub=2), ball((-1.3 * k, 1.0, Z + 1.96), .06, sub=2)]
    names = {"Concrete_Stem": con, "PaintWhite_Room": wh + roof_, "Glass_Panes": gl, "Steel_Stair": st, "Yellow_Rail": ye, "Black_Desks": dk, "PcScreen_Screens": lt, "NeonRed_Lamps": rd}
    if old: names = {"Concrete_Stem": con, "Tin_Room": wh, "RustMetal_Roof": roof_, "Glass_Panes": gl, "Rust_Stair": st, "RustPaint_Rail": ye, "Black_Desks": dk, "NeonRed_Lamps": rd[:1]}
    out(name, names, dist=1.4)
def AirTower(): tower("AirTower", 14.4)
def OldAirTower(): tower("OldAirTower", 14.4, old=True)
def ControlTower(): tower("ControlTower", 9.4, .8)

# ------------------------------------------------------------------------------------------------ the hangars
def hangar(name, wide, deep, holes=False):
    """A round shed: ribs inside, wavy sheets outside, two big doors pushed aside, windows along the ridge. Open at -Y, its front on y = 0."""
    reset(); random.seed(int(wide)); r, h = wide / 2, wide * .42; pt = lambda a, k=1, y=0: V((r * k * math.cos(a), y, h * k * math.sin(a) ** .9)); N = 40; rows = max(4, round(deep / 2.6)); sh = []; rust = []; ribs = []; gl = []; wh = []; st = []; lt = []
    for j in range(rows):
        y0, y1 = deep * j / rows, deep * (j + 1) / rows
        for i in range(N):
            a, c = math.pi * i / N, math.pi * (i + 1) / N
            if holes and random.random() < .085: continue
            sky = j % 2 == 1 and i in (12, 13, 26, 27)
            v = []
            for y in (y0, y1 + .04):
                for t, k in ((0, 1.0), (.25, 1.008), (.5, 1.008), (.75, 1.0), (1, 1.0)): v.append(pt(a + (c - a) * t, k, y))
            o = raw(v + [p * 1 - V((0, 0, 0)) for p in v], [(k, k + 1, k + 6, k + 5) for k in range(4)] + [(10 + k + 5, 10 + k + 6, 10 + k + 1, 10 + k) for k in range(4)]); (gl if sky else rust if holes and random.random() < .3 else sh).append(o)
    for j in range(rows + 1):
        y = deep * j / rows; pts = [pt(math.pi * i / 24, .985, y) for i in range(25)]
        for i in range(24): ribs.append(bar(pts[i], pts[i + 1], .10, .22))
    for q in (.18, .34, .5, .66, .82): ribs.append(b((pt(math.pi * q, .97).x, deep / 2, pt(math.pi * q, .97).z), (.10, deep, .10)))
    # the back wall
    n = 14; w = wide / n
    for i in range(n):
        x0, x1 = -r + i * w, -r + (i + 1) * w; top = lambda x: h * max(0.0, 1 - (x / r) ** 2) ** .45
        if holes and i % 5 == 2: continue
        v = [(x, y, z) for y in (deep - .05, deep + .06) for x, z in ((x0, 0), (x1, 0), (x1, top(x1)), ((x0 + x1) / 2, top((x0 + x1) / 2)), (x0, top(x0)))]; (rust if holes and i % 3 == 0 else sh).append(mesh("w", v, [(0, 1, 2, 3, 4), (9, 8, 7, 6, 5)] + [(k, 5 + k, 5 + (k + 1) % 5, (k + 1) % 5) for k in range(5)])); ribs.append(b((x0, deep - .10, top(x0) / 2), (.08, .10, top(x0))))
    # the doors: three leaves each side, on a rail
    dh = h * .70
    for s in (-1, 1):
        for i in range(3):
            if holes and s > 0 and i == 1: continue
            x = s * (r * .66 + i * .10); y = -.18 - i * .16; ww = r * .40; zz = min(dh, h * (1 - ((abs(x) + ww / 2 - .3) / r) ** 2) ** .45 if abs(x) + ww / 2 - .3 < r else dh); zz = dh
            (rust if holes else wh).append(b((x, y, zz / 2 + .06), (ww, .08, zz))); ribs += [b((x + e * ww / 2, y - .05, zz / 2 + .06), (.10, .06, zz)) for e in (-1, 0, 1)] + [b((x, y - .05, z), (ww, .06, .10)) for z in (.12, zz * .5, zz)]; gl += [b((x + e * ww / 4, y, zz * .75), (ww * .36, .10, zz * .22)) for e in (-1, 1)]
    ribs += [b((0, -.36, dh + .16), (2 * r * .92, .62, .16)), b((0, -.36, .03), (2 * r * .92, .5, .06))]
    N2 = 24; v = []  # over the doors
    for i in range(N2 + 1): a = math.pi * i / N2; p = pt(a, 1.0); q = min(p.z, dh + .2); v += [(p.x, -.02, p.z), (p.x, -.02, q), (p.x, .10, p.z), (p.x, .10, q)]
    f = [];
    for i in range(N2): k = i * 4; f += [(k, k + 1, k + 5, k + 4), (k + 6, k + 7, k + 3, k + 2)]
    front = raw(v, f); (rust if holes else wh).append(front); ribs += [tube([pt(math.pi * i / 24, 1.01, -.03) for i in range(25)], [.10] * 25, 6)]
    if not holes: lt += [cyl((x, y, h * .80), (x, y, h * .84), .34, seg=16) for x in (-r * .42, r * .42) for y in (deep * .25, deep * .7)]; ribs += [cyl((x, y, h * .84), (x, y, h * .93), .02, seg=5) for x in (-r * .42, r * .42) for y in (deep * .25, deep * .7)]
    slab_ = [slab(-r, r, -.9, deep, -.30, .05)]; vents = [lathe([(.35, 0), (.35, .3), (.5, .34), (.5, .42), (0, .62)], 14) for _ in range(3)]
    for i, o in enumerate(vents): at(o, (0, deep * (.2 + .3 * i), h + .02))
    P = {("Tin_Sheets" if not holes else "Zinc_Sheets"): sh, "Rust_Sheets": rust, ("PaintBlue_Doors" if not holes else "RustPaint_Doors"): wh, ("Gunmetal_Ribs" if not holes else "RustMetal_Ribs"): ribs, "Glass_Panes": gl, "Light_Lamps": lt, "Concrete_Floor": slab_, "Steel_Vents": vents}
    out(name, P, dist=1.4)
def Hangar(): hangar("Hangar", 24, 22)
def OldHangar(): hangar("OldHangar", 26, 26, True)
def OldHangar2(): hangar("OldHangar2", 20, 20, True)

# ------------------------------------------------------------------------------------------------ the little airport on the islands
def AirTerminal():
    """13 x 8: the same wings for a roof, glass front and back with open doors, a desk, a belt with a suitcase, seats, a board."""
    reset(); U = lambda y: 3.7 + .75 * (y / 4) ** 2; c, s, w, e = roof(-7.2, 7.2, -6.0, 5.4, U, .45, .6, 1.2); fr = []; gl = []; mk = []
    for y in (-4, 4):
        top = U(4)
        for i in range(5):
            x = -5.2 + i * 2.6; d = i == 2; fr += [b((x + sx * 1.3, y, top / 2), (.11, .2, top)) for sx in ((-1, 1) if i == 4 else (-1,))] + [b((x, y, 2.6), (2.6, .13, .09))]; gl.append(b((x, y, (2.65 + top) / 2), (2.5, .03, top - 2.65)))
            if not d: gl.append(b((x, y, 1.35), (2.5, .03, 2.5))); fr.append(b((x, y, .08), (2.6, .15, .16))); mk.append(b((x, y - .02 * (1 if y < 0 else -1), 1.2), (2.3, .005, .05)))
            else: gl += [b((x + sx * 1.0, y + (.1 if y < 0 else -.1), 1.3), (.42, .025, 2.4)) for sx in (-1, 1)]; fr += [b((x + sx * 1.18, y, 1.3), (.09, .16, 2.6)) for sx in (-1, 1)]
    wall_ = []; gap = []
    for sx in (-1, 1):
        for i in range(5): y = -3.2 + i * 1.6; wall_ += [b((sx * 6.52, y, z), (.05, 1.56, 1.6)) for z in (.83, 2.47)] + [b((sx * 6.38, y, z), (.05, 1.585, 1.63)) for z in (.83, 2.47)]
        gap.append(b((sx * 6.45, 0, 1.65), (.10, 8.0, 3.3))); gl.append(loft([[(sx * 6.45 + d_, y, z) for d_, z in ((-.015, 3.35), (.015, 3.35), (.015, U(y)), (-.015, U(y)))] for y in [-4 + i for i in range(9)]])); fr += [b((sx * 6.45, y, (3.3 + U(y)) / 2), (.12, .07, U(y) - 3.3)) for y in (-2.4, -.8, .8, 2.4)] + [b((sx * 6.45, 0, 3.32), (.18, 8.1, .08))]
    tree = []
    for x in (-4.6, 4.6):
        tree.append(lathe([(.26, 0), (.26, .06), (.16, .14), (.12, 2.0), (0, 2.1)], 14)); at(tree[-1], (x, 0, 0)); tree += [tube([(x, 0, 1.9), (x + sx * .25, sy * .35, 2.6), (x + sx * 1.1, sy * 1.7, U(1.7))], [.07, .06, .04], 8) for sx in (-1, 1) for sy in (-1, 1)]
    desk = [rb((-3.9, 1.9, .53), (2.4, .62, 1.06), .03)]; dtop = [rb((-3.9, 1.88, 1.08), (2.55, .78, .06), .02)]; dk = [rb((-3.4, 1.95, 1.34), (.50, .035, .32), .012, (-8, 0, 0)), cyl((-3.4, 1.98, 1.1), (-3.4, 1.97, 1.24), .02, seg=8), rb((3.4, 3.2, 2.45), (3.0, .12, 1.2), .03)] + [cyl((3.4 + sx * 1.2, 3.2, 3.0), (3.4 + sx * 1.2, 3.2, U(3.2)), .02, seg=6) for sx in (-1, 1)]; ye = [b((-3.9, 1.585, .72), (2.36, .008, .12))]; scr = [b((-3.4, 1.93, 1.34), (.46, .006, .28), (-8, 0, 0)), b((3.4, 3.135, 2.45), (2.8, .006, 1.04))]
    lines = [b((3.4 - .2, 3.128, 2.80 - i * .17), (2.1 - (i * 37 % 5) * .12, .004, .07)) for i in range(5)]
    belt = [rb((-5.7, 1.4, .40), (.80, 3.4, .10), .04)]; bs = [rb((-5.7, 1.4, .18), (.70, 3.2, .34), .02)]; case = [rb((-5.7, .7, .74), (.52, .26, .56), .05), rb((-5.7, 1.9, .66), (.60, .30, .42), .05, (0, 0, 14))]; ch = [tube([(-5.80, .7, 1.02), (-5.78, .7, 1.10), (-5.62, .7, 1.10), (-5.60, .7, 1.02)], [.014] * 4, 6)]
    seats = []; legs = []
    for r_ in (0, 1):
        for i in range(4): x = 2.6 + i * .62; y = -.6 + r_ * .74; q = 1 if r_ else -1; seats += [box((x, y + q * .12, .44), (.52, .48, .06), (q * 4, 0, 0), .025, 2), box((x, y - q * .16, .74), (.50, .05, .52), (q * 10, 0, 0), .025, 2)]
        legs += [bar((2.3, -.6 + r_ * .74, .38), (4.8, -.6 + r_ * .74, .38), .06), bar((2.6, -.6 + r_ * .74, .38), (2.6, -.6 + r_ * .74, 0), .05), bar((4.5, -.6 + r_ * .74, .38), (4.5, -.6 + r_ * .74, 0), .05)]
    l, rr = standing("AIRPORT", 1.0); at([l, rr], (0, -4.6, U(-4.6) + .65)); glow = [b((x, 0, U(0) - .02), (.12, 5.0, .03)) for x in (-2.6, 2.6)]
    out("AirTerminal", {"Zinc_Roof": c, "Tin_Seams": s, "Laminate_Slats": w, "PaintWhite_Frame": e + fr + tree, "White_Marks": mk, "Glass_Panes": gl, "LabPanel_Walls": wall_, "Gunmetal_Rails": gap + rr + bs, "Yellow_Letters": l + ye, "PaintBlue_Desk": desk + seats, "White_Top": dtop, "Black_Case": dk, "PaneBlue_Screens": scr, "LineYellow_Flights": lines, "Rubber_Belt": belt, "Red_Suitcases": case, "Steel_Legs": legs + ch, "Tile_Floor": [slab(-6.5, 6.5, -4.6, 4.6, -.3, .06)], "Light_Strip": glow}, dist=1.2)

# ------------------------------------------------------------------------------------------------ on the apron
def wheels4(x, y0, y1, r, w):
    t = []; h = []
    for s in (-1, 1):
        for y in (y0, y1): a, c = wheel(s * x, y, r, w); t.append(a); h.append(c)
    return t, h
def PushTug():
    """The flat, heavy thing that pushes aeroplanes back, with its bar."""
    reset(); hull = loft([[(s_ * w * k, y, z) for s_, k, z in ((-1, .94, z0), (1, .94, z0), (1, 1, z0 + .10), (1, 1, z1 - .10), (1, .93, z1), (-1, .93, z1), (-1, 1, z1 - .10), (-1, 1, z0 + .10))] for y, w, z0, z1 in ((-2.72, 1.02, .52, .80), (-2.62, 1.16, .40, .92), (-2.2, 1.22, .32, 1.02), (-.2, 1.24, .30, 1.06), (.1, 1.24, .30, 1.16), (2.3, 1.22, .32, 1.10), (2.58, 1.14, .42, .98), (2.66, 1.02, .52, .86))])
    ye = [arches(hull, (-1.65, 1.65), .60, .52)]; t, h = wheels4(1.03, -1.65, 1.65, .50, .36); dk = [b((0, 0, .60), (1.66, 4.9, .5))] + [rb((0, sg * 2.66, .60), (2.05, .16, .24), .05) for sg in (-1, 1)]
    dk += [rb((-.45, -.98, 1.12), (.52, .48, .13), .045), rb((-.45, -.74, 1.42), (.50, .11, .54), .045, (-8, 0, 0)), rb((.45, -.98, 1.12), (.52, .48, .13), .045), rb((.45, -.74, 1.42), (.50, .11, .54), .045, (-8, 0, 0)), rb((-.45, -1.74, 1.16), (.62, .26, .30), .05)] + [b((0, .55 + i * .16, 1.165), (1.5, .07, .03)) for i in range(8)] + [b((0, -2.70, .74), (1.1, .03, .16), bevel=.01)]
    cab = [tube([(sg * 1.12, -2.02, 1.0), (sg * 1.02, -1.70, 2.0), (sg * 1.0, -1.50, 2.12), (sg * 1.0, -.45, 2.12), (sg * 1.04, -.24, 2.0), (sg * 1.12, -.16, 1.05)], [.045] * 6, 8) for sg in (-1, 1)]; top = [box((0, -.98, 2.16), (2.12, 1.50, .09), (0, 0, 0), .04, 3)]
    gl = [loft([[(x, -2.03, 1.06), (x, -2.00, 1.06), (x * .92, -1.70, 1.99), (x * .92, -1.73, 1.99)] for x in (-1.06, 1.06)])]; mir = [rb((sg * 1.24, -1.80, 1.60), (.05, .13, .28), .015) for sg in (-1, 1)] + [bar((sg * 1.07, -1.84, 1.55), (sg * 1.24, -1.80, 1.55), .025) for sg in (-1, 1)]
    st = [ring((-.45, -1.46, 1.50), .19, .018, (60, 0, 0), 22, 6), cyl((-.45, -1.70, 1.28), (-.45, -1.47, 1.49), .022, seg=8)] + [cyl((0, 2.66, .55), (0, 5.6, .42), .055, seg=10), b((0, 5.7, .42), (.8, .12, .12), bevel=.02), cyl((0, 3.0, .60), (0, 3.9, .56), .085, seg=10)]; a, c = wheel(.16, 4.6, .17, .10); t += [a]; h += [c]
    lamp = [cyl((sg * .84, -2.68, .74), (sg * .84, -2.74, .74), .085, seg=16) for sg in (-1, 1)]; red_ = [rb((sg * .9, 2.69, .86), (.18, .03, .08), .01) for sg in (-1, 1)]; am = [cyl((0, -.6, 2.20), (0, -.6, 2.36), .08, .06, seg=14)]; bk = [b((x, sg * 2.745, .60), (.12, .006, .235), (0, 24, 0)) for x in (-.8, -.4, 0, .4, .8) for sg in (-1, 1)]
    out("PushTug", {"PaintYellow_Body": ye + top, "Rubber_Tyres": t, "Metal_Hubs": h, "Black_Parts": dk + mir, "Yellow_Marks": bk, "Gunmetal_Cab": cab, "Glass_Screen": gl, "Steel_Bar": st, "HeadLight_Lamps": lamp, "Red_Lamps": red_, "NeonOrange_Beacon": am}, dist=.7)
def truckcab(y, axle, w=1.12, az=.48):
    """A lorry's cab with its back at y."""
    body = loft([[(s_ * w * k, yy, z) for s_, z in ((-1, z0), (1, z0), (1, z1), (.9, z1 + .10), (-.9, z1 + .10), (-1, z1))] for yy, z0, z1, k in ((y - 1.72, .62, 1.30, .94), (y - 1.66, .50, 1.42, 1), (y - 1.34, .50, 2.34, .97), (y - 1.20, .50, 2.46, .97), (y - .08, .50, 2.52, .97), (y, .55, 2.45, .95))])
    arches(body, [axle], .57, az); bk0 = [b((0, y - .85, .72), (2 * w - .62, 1.6, .5))]
    gl = [loft([[(s_ * w * .86, y - 1.655, 1.46), (s_ * w * .84, y - 1.36, 2.26), (s_ * w * .84, y - 1.40, 2.28), (s_ * w * .86, y - 1.69, 1.47)] for s_ in (-1, 1)])] + [b((s * w * .985, y - .72, 1.88), (.02, .78, .60), bevel=.0) for s in (-1, 1)]
    bk = [b((0, y - 1.70, .60), (2 * w, .20, .26), bevel=.03), b((0, y - 1.735, 1.06), (1.5, .02, .34), bevel=.01)] + [b((s * w * 1.10, y - 1.40, 1.85), (.05, .16, .42), bevel=.015) for s in (-1, 1)] + [b((s * w * .99, y - .72, 1.30), (.012, .9, .012)) for s in (-1, 1)] + [b((s * w * .99, y - .40, 1.40), (.03, .14, .035), bevel=.005) for s in (-1, 1)]
    lamp = [b((s * w * .78, y - 1.735, .86), (.28, .03, .14), bevel=.01) for s in (-1, 1)]; return body, gl, bk + bk0, lamp
def FuelTruck():
    """A tank on wheels, with a reel of hose at the back and words nobody should ignore."""
    reset(); body, gl, bk, lamp = truckcab(-1.75, -2.7); t, h = wheels4(.96, -2.7, 2.0, .48, .30)
    for s in (-1, 1): a, c = wheel(s * .98, 3.05, .48, .30); t.append(a); h.append(c)
    e = lambda y, k=1: [(1.08 * k * math.copysign(abs(math.cos(a)) ** .75, math.cos(a)), y, 1.75 + .82 * k * math.copysign(abs(math.sin(a)) ** .75, math.sin(a))) for a in [i / 28 * T for i in range(28)]]
    tank = [loft([e(-1.45, .5), e(-1.40, .85), e(-1.28, 1), e(3.6, 1), e(3.72, .85), e(3.78, .5)])]; st = [loft([e(y - .05, 1.012), e(y + .05, 1.012)], None, (False, False)) for y in (0, 1.2, 2.4)] + [cyl((0, y, 2.55), (0, y, 2.68), .28, seg=18) for y in (-.3, 1.2, 2.7)] + [b((0, 1.2, 2.585), (.7, 4.6, .03))]
    red_ = [b((s * 1.085, 1.2, 1.75), (.02, 4.7, .26)) for s in (-1, 1)]; gm = [b((0, .3, .72), (.9, 7.0, .20))] + [b((s * 1.0, .2, .80), (.30, 1.6, .50), bevel=.03) for s in (-1, 1)] + [b((0, 3.95, .95), (2.0, .5, .9), bevel=.03)] + [box((s * .98, y, 1.03), (.34, 1.15, .05), bevel=.02) for s in (-1, 1) for y in (2.0, 3.05)]
    hose = [ring((.45, 4.24, 1.02), r_, .035, (90, 0, 0), 24, 6) for r_ in (.16, .23, .30)] + [tube([(.45, 4.28, .72), (.2, 4.5, .25), (-.4, 4.6, .06), (-.9, 4.3, .06), (-.8, 3.9, .4)], [.03] * 5, 6)]
    w = [];
    for s in (1, -1): o = letters3("FUEL", .42, .02); o.data.transform(Matrix.Translation((s * 1.10, 1.2, 1.54 + .02)) @ Matrix.Rotation(s * T / 4, 4, "Z")); w.append(o)
    red_ = [b((s * 1.082, 1.2, 1.76), (.02, 4.7, .62)) for s in (-1, 1)]; am = [cyl((0, -2.6, 2.58), (0, -2.6, 2.74), .08, seg=12)]; tail = [b((s * .85, 4.215, .75), (.22, .02, .12)) for s in (-1, 1)]; ex = [cyl((-.62, 4.2, 1.1), (-.62, 4.42, 1.1), .09, seg=14)]
    out("FuelTruck", {"PaintWhite_Body": [body] + tank, "Pane_Glass": gl, "Black_Trim": bk + hose, "HeadLight_Lamps": lamp, "Rubber_Tyres": t, "Metal_Hubs": h, "Steel_Bands": st, "Red_Stripe": red_ + tail + ex, "White_Letters": w, "Gunmetal_Frame": gm, "NeonOrange_Beacon": am}, dist=.8)
def StairTruck():
    """Stairs on wheels, up to a door 2.85 m high (the top is at -Y 4.3): you can walk up them."""
    reset(); H = 2.85; body, gl, bk, lamp = truckcab(1.0, 0, .98, 1.12); t, h = wheels4(.86, .0, 3.4, .40, .24)
    for l in (body, *gl, *bk, *lamp): l.data.transform(Matrix.Translation((0, 0, -.42)) @ Matrix.Diagonal((1, 1, .74, 1)))
    # the stairs climb from the back (+Y 4.9) over the cab's roof? No: they start behind and end in front, so the cab sits under the top
    gm = [b((0, 1.3, .58), (1.4, 4.9, .18), bevel=.02)]; n = 12; y0, y1 = 5.2, -.9; st = [b((0, y0 + (y1 - y0) * (i + .5) / n, H * (i + 1) / n - .03), (1.5, abs(y1 - y0) / n + .04, .06)) for i in range(n)]
    side = [bar((s * .78, y0 + .1, .06), (s * .78, y1, H - .06), .07, .26) for s in (-1, 1)]; plat = [b((0, -2.6, H - .06), (1.75, 3.45, .10), bevel=.01)]; leg = [bar((s * .72, -.98, .6), (s * .72, -.98, H - .1), .10) for s in (-1, 1)] + [bar((s * .72, 3.6, .6), (s * .72, 3.6, 1.0), .10) for s in (-1, 1)] + [bar((s * .8, -1.0, 1.7), (s * .8, -3.6, H - .1), .08) for s in (-1, 1)]
    ye = []
    for s in (-1, 1):
        ye += pipe([(s * .80, y0, .95), (s * .80, y1, H + .95), (s * .84, -4.2, H + .95)], .028) + pipe([(s * .80, y0, .50), (s * .80, y1, H + .5), (s * .84, -4.2, H + .5)], .02) + [cyl((s * .80, y0 + (y1 - y0) * k / 5, H * k / 5), (s * .80, y0 + (y1 - y0) * k / 5, H * k / 5 + .95), .024, seg=6) for k in range(6)] + [cyl((s * .84, y, H), (s * .84, y, H + .95), .024, seg=6) for y in (-2.1, -3.2, -4.2)]
    rub = [b((0, -4.36, H - .06), (1.8, .14, .18), bevel=.04)]
    out("StairTruck", {"PaintWhite_Body": [body], "Pane_Glass": gl, "Black_Trim": bk, "HeadLight_Lamps": lamp, "Rubber_Tyres": t + rub, "Metal_Hubs": h, "PaintBlue_Frame": side + leg + gm, "Steel_Steps": st + plat, "Yellow_Rails": ye}, dist=.8)
def WindSock():
    reset(); st = [cyl((0, 0, 0), (0, 0, 6.2), .06, .04, seg=10), cyl((0, 0, 0), (0, 0, .12), .25, seg=16), ring((0, -.12, 6.0), .34, .02, (90, 0, 0), 20, 6)]; a = []; w = []
    for i in range(5): r0, r1 = .34 - i * .035, .34 - (i + 1) * .035; o = loft([[(r_ * math.cos(q), y, z + r_ * math.sin(q)) for q in [k / 18 * T for k in range(18)]] for r_, y, z in ((r0, -.12 - i * .48, 6.0 - i * i * .03), (r1, -.12 - (i + 1) * .48, 6.0 - (i + 1) ** 2 * .03), (r1 - .01, -.12 - (i + 1) * .48, 6.0 - (i + 1) ** 2 * .03), (r0 - .01, -.12 - i * .48, 6.0 - i * i * .03))], None, (False, False)); (a if i % 2 == 0 else w).append(o)
    out("WindSock", {"White_Pole": st + w, "Orange_Sock": a, "NeonRed_Lamp": [ball((0, 0, 6.28), .07, sub=2)]}, dist=.6)

ALL = [HallRoof, HallGlass, HallDoor, HallGate, HallColumn, HallEnd, HallName, DeskGantry, FlightBoard, JetBridge, AirTower, OldAirTower, ControlTower, Hangar, OldHangar, OldHangar2, AirTerminal, PushTug, FuelTruck, StairTruck, WindSock]
if __name__ == "__main__":
    want = sys.argv[1:]
    for f in ALL:
        if not want or f.__name__ in want: f()

"""The particle accelerator: the tunnel's pieces (15 degrees each, 34 m from the middle of the ring), the detector, magnets, cooling, the control room.
Run: python make_collider.py [names]   Front = -Y (Unity's +Z), origin on the floor. The tunnel's pieces have their origin in the middle of the ring."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_island import *
from make_glasgow import cut
from make_props import loft, lathe

R, C, Q = 34.0, 1.9, 2.7                # the ring, the height of the tunnel's middle, how wide it is
def at_(a, u, z): a = math.radians(a); return ((R + u) * math.sin(a), -(R + u) * math.cos(a), z)
def sec(a, r, phi): return at_(a, r * math.cos(phi), C + r * math.sin(phi))
def hoop(r0, r1, a0, a1, n=28, p0=0.0, p1=T, steps=1):
    """A piece of the tunnel's wall: between two radii, from a0 to a1 degrees round the ring, the part of it between two angles."""
    full = abs(p1 - p0 - T) < 1e-6; m = n if full else n + 1; v = []; f = []; rows = [a0 + (a1 - a0) * i / steps for i in range(steps + 1)]
    for a in rows:
        for r in (r1, r0): v += [sec(a, r, p0 + (p1 - p0) * k / n) for k in range(m)]
    w = 2 * m; seg = n if full else n
    for i in range(steps):
        for k in range(seg):
            j = (k + 1) % m; A, B = i * w, (i + 1) * w
            f += [(A + k, A + j, B + j, B + k), (A + m + j, A + m + k, B + m + k, B + m + j)]
    for e, flip in ((0, 0), (steps * w, 1)):
        for k in range(seg):
            j = (k + 1) % m; q = (e + k, e + m + k, e + m + j, e + j); f.append(q[::-1] if flip else q)
    if not full:
        for i in range(steps):
            A, B = i * w, (i + 1) * w; f += [(A, B, B + m, A + m), (A + n, A + m + n, B + m + n, B + n)]
    o = mesh("h", v, f); bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(o.data); bm.free(); return o
def along(u, z, r, seg=8, a0=-7.5, a1=7.5, n=6): return [cyl(at_(a0 + (a1 - a0) * i / n, u, z), at_(a0 + (a1 - a0) * (i + 1) / n, u, z), r, seg=seg) for i in range(n)]
def _bit(kind):
    reset(); h = 7.5; S = {}
    lo, hi = math.radians(-46), math.radians(226)
    core = kind == "Core"
    S["White_Liner" if not core else "Gold_Liner"] = [hoop(Q, Q + .10, -h, h, 26, lo, hi, 4)]
    S["Zinc_Under"] = [hoop(Q, Q + .10, -h, h, 8, hi - T, lo, 4)]
    S["Steel_Outside"] = [hoop(Q + .10, Q + .16, -h, h, 24, 0, T, 4)]
    # Ribs where the pieces meet and in between, coils round the outside
    S["Gunmetal_Ribs"] = [hoop(Q - .13, Q + .01, -h, -h + .28, 26, lo, hi), hoop(Q - .13, Q + .01, h - .28, h, 26, lo, hi)] + ([] if kind == "Door" else [hoop(Q - .09, Q + .01, -.16, .16, 26, lo, hi)])
    S["Blue_Coils"] = [hoop(Q + .15, Q + .55, a - .9, a + .9, 24) for a in (-5.2, 5.2)] + ([] if kind == "Door" else [hoop(Q + .15, Q + .55, -.9, .9, 24)])
    S["Copper_Bands"] = [hoop(Q + .15, Q + .62, a - .16, a + .16, 24) for a in (-5.2, 5.2)]
    # The floor: a grating with yellow edges
    w = 1.84; fl = mesh("f", [at_(-h + 2 * h * i / 6, s * w, z) for i in range(7) for z in (0, -.07) for s in (-1, 1)], [q for i in range(6) for q in ((i * 4, i * 4 + 1, i * 4 + 5, i * 4 + 4), (i * 4 + 2, i * 4 + 6, i * 4 + 7, i * 4 + 3))]); S["Mesh_Floor"] = [fl]
    slats = []
    for i in range(45): a = -h + 2 * h * (i + .5) / 45; p, q = V(at_(a, -w, .012)), V(at_(a, w, .012)); slats.append(cyl(p, q, .014, seg=4))
    S["Gunmetal_Ribs"] += slats
    S["LineYellow_Edge"] = [hoopflat(a0, a1, s * w - .07, s * w + .07) for s in (-1, 1) for a0, a1 in ((-h, 0), (0, h))]
    # The two beams' pipes, cables, light
    S["NeonBlue_Beam"] = along(-2.44, 1.55, .055); S["NeonOrange_Beam"] = along(2.44, 1.55, .055)
    S["Silver_Pipes"] = along(-2.50, 1.27, .075) + along(2.50, 1.27, .075) + along(1.62, 3.86, .09); S["Red_Cable"] = along(-1.60, 3.90, .035, 6); S["Black_Cable"] = along(-1.72, 3.80, .035, 6) + along(-1.48, 3.99, .035, 6); S["Yellow_Cable"] = along(-1.83, 3.68, .03, 6)
    S["Steel_Hold"] = [b(at_(a, s * 2.52, 1.42), (.10, .14, .46), (0, 0, a)) for a in (-5, -2.5, 2.5, 5) for s in (-1, 1)]
    S["LampLight_Strip"] = [hoop(Q - .06, Q - .02, a - 1.5, a + 1.5, 2, math.radians(84), math.radians(96), 2) for a in (-3.8, 3.8)]
    if kind == "Door":
        def gate(): return b((0, -(R - 2.6), 1.13), (2.7, 1.9, 2.26))
        for k in ("White_Liner", "Zinc_Under", "Steel_Outside", "NeonBlue_Beam", "Silver_Pipes", "Steel_Hold"): S[k] = [x for x in [cut(o, gate()) for o in S[k]] if len(x.data.polygons)]
        y = -(R - Q - .10); S["LineYellow_Edge"] += [b((s * 1.44, y + .10, 1.12), (.16, .62, 2.36), bevel=.02) for s in (-1, 1)] + [b((0, y + .10, 2.34), (3.04, .62, .16), bevel=.02)]
        S["Gunmetal_Ribs"] += [b((0, -31.42, -.035), (2.75, 1.7, .07))]; S["Black_Cable"] += [b((s * 1.44, y + .10, .28 + i * .42), (.165, .63, .15), (0, 0, 0)) for s in (-1, 1) for i in range(5)]
        S["RedGlow_Lamp"] = [ball((s * .9, y + .42, 2.42), (.09, .09, .09), sub=2) for s in (-1, 1)]
    if core:
        S["Reactor_Point"] = [hoop(Q - .05, Q - .01, -2.3 + i * 1.15 - .16, -2.3 + i * 1.15 + .16, 26, lo, hi) for i in (0, 1, 3, 4)]
        S["RedGlow_Ring"] = [hoop(Q - .16, Q - .07, -.10, .10, 26, lo, hi)]
        S["LineYellow_Edge"] += [hoopflat(-2.0 + i * .8, -1.6 + i * .8, -1.7, 1.7, .016) for i in range(6)]
    out("Tube" + (kind or "Bit"), S, dist=.6, ao=.35, sharp=40)
def hoopflat(a0, a1, u0, u1, z=.018):
    o = mesh("e", [at_(a, u, z) for a in (a0, (a0 + a1) / 2, a1) for u in (u0, u1)], [(0, 1, 3, 2), (2, 3, 5, 4)]); bm = bmesh.new(); bm.from_mesh(o.data)
    for f in bm.faces:
        f.normal_update()
        if f.normal.z < 0: f.normal_flip()
    bm.to_mesh(o.data); bm.free(); return o
def TubeBit(): _bit("")
def TubeDoor(): _bit("Door")
def TubeCore(): _bit("Core")

def arc(r0, r1, x0, x1, a0=0, a1=360, n=24):
    """Part of a drum lying along X."""
    full = a1 - a0 >= 360; m = n if full else n + 1; an = [math.radians(a0 + (a1 - a0) * k / n) for k in range(m)]
    v = [(x, r * math.cos(t), r * math.sin(t)) for x in (x0, x1) for r in (r1, r0) for t in an]; f = []
    for k in range(n):
        j = (k + 1) % m; f += [(k, j, 2 * m + j, 2 * m + k), (m + j, m + k, 3 * m + k, 3 * m + j), (k, m + k, m + j, j), (2 * m + j, 3 * m + j, 3 * m + k, 2 * m + k)]
    if not full: f += [(0, 2 * m, 3 * m, m), (n, m + n, 3 * m + n, 2 * m + n)]
    o = mesh("a", v, f); bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(o.data); bm.free(); return o
def rad(x, r, t): t = math.radians(t); return (x, r * math.cos(t), r * math.sin(t))
def Detector():
    """13 m of machine round the spot where the beams meet: the hole's middle is the origin, the tunnel goes through along X."""
    reset(); iron = []; cham = []; dark = []
    for i in range(5):
        x = -3.7 + i * 1.85
        for k in range(12):
            a = k * 30; iron += [arc(4.55, 5.15, x - .78, x + .78, a + 1.2, a + 28.8, 1)] * (i in (0, 4)) + [arc(5.55, 6.35, x - .78, x + .78, a + 1.2, a + 28.8, 1)]; cham += [arc(5.15, 5.52, x - .70, x + .70, a + 3, a + 27, 1)] * (i in (0, 4))
            if i in (0, 4): iron.append(arc(5.1, 5.6, x - .78, x + .78, a - 1.6, a + 1.6, 1))
    dark = [arc(4.3, 4.6, -4.5, 4.5, n=36)]; cop = [arc(3.55, 4.32, s * 4.25 - .32, s * 4.25 + .32, a, a + 16, 2) for s in (-1, 1) for a in range(0, 360, 20)]
    gold = [arc(3.02, 3.5, s * 4.35 - .4, s * 4.35 + .4, n=36) for s in (-1, 1)]; white = [arc(2.98, 3.6, -4.0, 4.0, n=36)]; glow = [arc(3.46, 3.56, s * 4.66 - .05, s * 4.66 + .05, n=48) for s in (-1, 1)]
    blue = []; green = []; cab = []; yel = []
    for s in (-1, 1):
        x = s * 4.52
        for k in range(24):
            a = k * 15 + 7.5; blue.append(tube([rad(x + s * .1, 3.62, a), rad(x + s * .22, 4.2, a + 1.5), rad(x + s * .12, 4.9, a), rad(x + s * .10, 6.1, a + .8)], [.07, .07, .06, .05], 5))
            if k % 2: green.append(at([b((0, 0, 0), (.26, .55, .34), bevel=.03)], (0, 0, 0))[0]); m = Matrix.Translation(V(rad(x + s * .14, 5.35, a + 7.5))) @ Matrix.Rotation(math.radians(a + 7.5 - 90), 4, "X"); green[-1].data.transform(m)
            else: cab.append(tube([rad(x + s * .08, 4.4, a + 6), rad(x + s * .2, 5.0, a + 9), rad(x + s * .06, 6.3, a + 7)], [.05, .05, .05], 4))
        yel += [cyl(rad(x, 6.0, a), rad(x + s * .16, 6.0, a), .09, seg=8) for a in range(0, 360, 30)]
    legs = [b((x, s * 3.1, -6.75), (1.5, 1.7, 2.3), bevel=.08) for x in (-3.7, 0, 3.7) for s in (-1, 1)] + [b((x, 0, -7.3), (1.3, 5.2, 1.2), bevel=.06) for x in (-3.7, 0, 3.7)]
    out("Detector", {"RedWall_Iron": iron, "Silver_Chambers": cham, "Gunmetal_Drum": dark, "Copper_Wedges": cop, "Gold_Collar": gold, "White_Core": white, "NeonBlue_Glow": glow, "Blue_Pipes": blue, "BoxGreen_Boxes": green, "Black_Cables": cab, "Yellow_Bolts": yel, "Concrete_Feet": legs}, dist=1.5, sharp=35)
def BigMagnet():
    """A spare magnet on its trestles: 5 m along X, 1.25 m high in the middle."""
    reset(); z = 1.15; body = [cyl((-2.2, 0, z), (2.2, 0, z), .50, seg=26, bevel=.05)]; caps = [cyl((s * 2.18, 0, z), (s * 2.36, 0, z), .54, seg=26, bevel=.03) for s in (-1, 1)]; bands = [cyl((x - .06, 0, z), (x + .06, 0, z), .53, seg=26) for x in (-1.5, -.5, .5, 1.5)]
    pipes = [cyl((s * 2.3, y, z + h), (s * 2.62, y, z + h), .075, seg=12) for s in (-1, 1) for y, h in ((-.16, 0), (.16, 0))]; cop = [ring((s * 2.40, y, z), .11, .03, (0, 90, 0), 16, 6) for s in (-1, 1) for y in (-.16, .16)] + [tube([(s * 2.35, .3, z + .25), (s * 2.55, .34, z + .3), (s * 2.55, .1, z + .42), (s * 2.36, -.1, z + .36)], [.03] * 4, 6) for s in (-1, 1)]
    st = []
    for x in (-1.5, 1.5): st += [b((x, 0, .56), (.22, .95, .14), bevel=.02), b((x, 0, .05), (.30, 1.1, .10), bevel=.02)] + [bar((x, s * .40, .08), (x, s * .30, .56), .10) for s in (-1, 1)] + [b((x, s * .34, .72), (.20, .16, .26), (s * 28, 0, 0), bevel=.02) for s in (-1, 1)]
    top = [b((x, 0, z + .54), (.5, .24, .12), bevel=.02) for x in (-1, 1)] + [ring((x, 0, z + .62), .08, .02, (90, 0, 0), 14, 6) for x in (-1, 1)]
    out("BigMagnet", {"Blue_Yoke": body, "Steel_Caps": caps + pipes, "White_Bands": bands, "Copper_Coils": cop, "LineYellow_Stand": st, "Gunmetal_Lugs": top}, dist=.5)
def ControlDesk():
    """Three metres of desk with a kink, screens and too many buttons. You stand at the back (+Y)."""
    reset(); rng = random.Random(4); d = []; sc = []; fr = []; bt = {"Red_B": [], "Yellow_B": [], "NeonGreen_B": [], "White_B": []}; leg = []; top = []
    for i, (x, rz) in enumerate(((-1.12, 16), (0, 0), (1.12, -16))):
        y = 0 if i == 1 else .16; prof = [(-.38, .0), (-.38, .98), (-.30, 1.04), (.06, .86), (.42, .74), (.42, .68), (.10, .60), (.10, .0)]
        g = [loft([[(s * .565, p, z) for p, z in prof] for s in (-1, 1)])]; d += at(g, (x, y, 0), rz)
        top += at([b((0, .25, .80), (1.05, .28, .012), (-18.5, 0, 0))], (x, y, 0), rz)
        for j in range(2):
            fr += at([b((-.27 + j * .54, -.20, 1.36), (.52, .05, .36), (-8, 0, 0), .015), cyl((-.27 + j * .54, -.24, 1.0), (-.27 + j * .54, -.22, 1.25), .022, seg=8)], (x, y, 0), rz); sc += at([b((-.27 + j * .54, -.172, 1.363), (.485, .006, .325), (-8, 0, 0))], (x, y, 0), rz)
        for r_ in range(3):
            for c in range(13):
                if rng.random() < .22: continue
                k = rng.choice(["Red_B", "Yellow_B", "NeonGreen_B", "White_B", "White_B"]); py = .15 + r_ * .085; bt[k] += at([b((-.46 + c * .077, py, 1.04 - (py + .30) * .5 - .012 + .035), (.036, .036, .022), (-18, 0, 0))], (x, y, 0), rz)
    big = [cyl((0, .10, .87), (0, .11, .90), .06, seg=16), ball((0, .115, .925), (.052, .052, .03), sub=2)]
    out("ControlDesk", {"PaintWhite_Desk": d, "Gunmetal_Frames": fr + top, "PcScreen_Screens": sc, "RedGlow_Big": big, **bt}, dist=.4)
def ServerRack():
    """0.8 x 0.9 m, 2.1 high; doors with little lights at the front."""
    reset(); rng = random.Random(9); c = [b((0, .02, 1.05), (.78, .86, 2.08), bevel=.012)]; u = []; g = []; bl = []; o = []; v = []
    for i in range(17):
        z = .20 + i * .108; u.append(b((0, -.425, z), (.66, .03, .092), bevel=.006)); v += [b((-.08 + k * .055, -.443, z), (.034, .008, .058)) for k in range(5)]
        for k in range(4): (g if rng.random() < .6 else bl if rng.random() < .6 else o).append(b((-.28 + k * .038, -.443, z + rng.choice((-.018, .018))), (.018, .010, .014)))
    fr = [b((s * .365, -.44, 1.05), (.045, .05, 2.02), bevel=.008) for s in (-1, 1)] + [b((0, -.44, z), (.76, .05, .06), bevel=.008) for z in (.08, 2.04)] + [cyl((.335, -.485, .95), (.335, -.485, 1.2), .012, seg=6)]
    cb = [tube([(-.2 + i * .1, .30, 2.08), (-.2 + i * .1, .32, 2.3), (-.24 + i * .11, .36, 2.62)], [.022] * 3, 6) for i in range(5)]
    out("ServerRack", {"Gunmetal_Case": c, "BoardDark_Units": u, "Black_Vents": v + cb, "Steel_Frame": fr, "NeonGreen_L": g, "NeonBlue_L": bl, "NeonOrange_L": o}, dist=.25)
def CryoTank():
    """A tank of something very cold: 1.9 m across, 4.6 high, with frost at the bottom of its pipes."""
    reset(); t = [lathe([(0, .62), (.5, .66), (.86, .84), (.95, 1.1), (.95, 3.7), (.86, 3.98), (.5, 4.18), (0, 4.24)], 28)]; bands = [ring((0, 0, z), .955, .03, a=32, b=6) for z in (1.25, 2.4, 3.55)]
    legs = [bar((.72 * math.cos(a), .72 * math.sin(a), 0), (.72 * math.cos(a), .72 * math.sin(a), 1.0), .11) for a in (.785, 2.356, 3.927, 5.498)] + [cyl((.72 * math.cos(a), .72 * math.sin(a), 0), (.72 * math.cos(a), .72 * math.sin(a), .04), .16, seg=10) for a in (.785, 2.356, 3.927, 5.498)]
    p = [tube([(0, 0, 4.2), (0, 0, 4.5), (0, -.5, 4.55), (0, -1.12, 4.4), (0, -1.14, 3.0), (0, -1.14, .5), (0, -1.14, .2)], [.07] * 7, 10), cyl((0, -1.14, 0), (0, -1.14, .06), .16, seg=12)]; frost = [cyl((0, -1.14, z), (0, -1.14, z + .34), .095, seg=10) for z in (.35, .95)]
    v = [ring((0, -1.27, 1.9), .14, .02, (90, 0, 0), 16, 6), cyl((0, -1.14, 1.9), (0, -1.27, 1.9), .025, seg=6)] + [bar((-.13, -1.27, 1.9), (.13, -1.27, 1.9), .02), bar((0, -1.27, 1.77), (0, -1.27, 2.03), .02)]; g = [cyl((.35, -.90, 2.9), (.35, -1.0, 2.9), .13, seg=16)]; f = [cyl((.35, -1.0, 2.9), (.35, -1.006, 2.9), .115, seg=16)]
    out("CryoTank", {"PaintWhite_Tank": t, "Steel_Bands": bands + legs + g, "Silver_Pipe": p, "Snow_Frost": frost, "Red_Wheel": v, "White_Dial": f, "Blue_Stripe": [cyl((0, 0, 2.75), (0, 0, 3.15), .957, seg=28)]}, dist=.6)
def PowerCabinet():
    """High voltage: a cabinet with insulators on top. 1.2 x 0.8, 2.6 high."""
    reset(); c = [b((0, 0, .95), (1.2, .8, 1.9), bevel=.02)]; dr = [b((s * .29, -.405, .95), (.54, .02, 1.72), bevel=.008) for s in (-1, 1)]; v = [b((s * .29, -.42, .34 + i * .05), (.38, .012, .022)) for s in (-1, 1) for i in range(6)]; h = [b((s * .06, -.43, 1.0), (.03, .03, .2), bevel=.006) for s in (-1, 1)]
    ins = []; top = []
    for x in (-.36, 0, .36): ins.append(lathe([(0, 1.9), (.07, 1.9)] + [(q, 1.94 + i * .036) for i in range(12) for q in [(.115 if i % 2 else .055)]] + [(.05, 2.38), (0, 2.38)], 14)); ins[-1].data.transform(Matrix.Translation((x, 0, 0))); top.append(ball((x, 0, 2.44), .075, sub=2))
    w = [tube([(-.36, 0, 2.44), (-.18, 0, 2.56), (0, 0, 2.44), (.18, 0, 2.56), (.36, 0, 2.44)], [.02] * 5, 6)]; sg = [mesh("t", [(-.45, -.42, 1.28), (-.13, -.42, 1.28), (-.29, -.42, 1.56)], [(0, 1, 2)])]; bolt = [mesh("z", [(-.27, -.424, 1.50), (-.33, -.424, 1.39), (-.29, -.424, 1.39), (-.31, -.424, 1.31), (-.24, -.424, 1.42), (-.28, -.424, 1.42)], [(0, 1, 2, 3, 4, 5)])]
    out("PowerCabinet", {"BoxGreen_Case": c, "Gunmetal_Vents": v + h, "Oxblood_Insulators": ins, "Copper_Top": top + w, "Zinc_Doors": dr, "Yellow_Sign": sg, "Black_Bolt": bolt}, dist=.4)
def WarnLight():
    """An orange lamp that turns when the thing is about to fire: base, dome and cage. Hangs on a ceiling: the origin is up there."""
    reset(); base = [cyl((0, 0, -.07), (0, 0, 0), .13, seg=18, bevel=.01), cyl((0, 0, -.10), (0, 0, -.07), .105, seg=18)]; dome = [lathe([(0, -.29), (.05, -.285), (.085, -.255), (.095, -.20), (.095, -.10)], 18)]; cage = [tube([(.12 * math.cos(a), .12 * math.sin(a), -.06), (.125 * math.cos(a), .125 * math.sin(a), -.22), (.05 * math.cos(a), .05 * math.sin(a), -.325), (0, 0, -.33)], [.007] * 4, 5) for a in (0, T / 4, T / 2, 3 * T / 4)] + [ring((0, 0, -.19), .124, .006, a=22, b=5)]
    out("WarnLight", {"Gunmetal_Base": base + cage, "NeonOrange_Dome": dome}, dist=.15)
def WarnBeam():
    """The light that goes round in that lamp: two thin fans of it, out to both sides."""
    reset(); f = [mesh("w", [(0, 0, -.19)] + [(s * 1.5, y, -.19 + z) for y, z in ((-.30, -.20), (.30, -.20), (.30, .16), (-.30, .16))], [(0, 1, 2), (0, 2, 3), (0, 3, 4), (0, 4, 1)]) for s in (-1, 1)]
    out("WarnBeam", {"WarnGlow_Fans": f}, dist=.1)
def Pulse():
    """A bunch of protons, a good bit bigger than the real thing."""
    reset(); out("Pulse", {"NeonBlue_Core": [ball((0, 0, 0), (.13, .42, .13), sub=3)] + [ring((0, y, 0), q, .02, (90, 0, 0), 20, 5) for y, q in ((-.34, .16), (0, .24), (.34, .16))]}, dist=.2)
def RingTable():
    """A round table with the whole accelerator on it, small and lit up. 2.4 m across, 0.95 high."""
    reset(); foot = [lathe([(0, 0), (.62, 0), (.62, .06), (.34, .14), (.28, .5), (.36, .74), (1.10, .84), (1.20, .90), (1.20, .95), (1.08, .95), (1.06, .90), (0, .90)], 40)]; gl = [ring((0, 0, .952), 1.14, .016, a=48, b=6)]
    r = [ring((0, 0, 1.02), .84, .045, a=60, b=10)]
    bits = [cyl((.84 * math.cos(a - .04), .84 * math.sin(a - .04), 1.02), (.84 * math.cos(a + .04), .84 * math.sin(a + .04), 1.02), .072, seg=12) for a in [i / 12 * T for i in range(12)] if abs(a - 1.5 * math.pi) > .1]
    det = [cyl((s, -.84, 1.05), (s + .05, -.84, 1.05), .17, seg=16) for s in (-.115, -.055, .005, .065)]; c = [ball((0, -.84, 1.05), .05, sub=2)]
    hub = [cyl((0, 0, .90), (0, 0, 1.08), .30, seg=28, bevel=.02)] + [b((.52 * math.cos(a), .52 * math.sin(a), .96), (.34 if i % 2 else .16, .16 if i % 2 else .34, .11), bevel=.01) for i, a in enumerate((math.pi / 2, 0, -math.pi / 2, math.pi)) if i != 2] + [b((0, -.55, .96), (.14, .34, .10), bevel=.01)]
    out("RingTable", {"Gunmetal_Foot": foot, "NeonBlue_Edge": gl, "PaneBlue_Ring": r, "Blue_Bits": bits, "Red_Detector": det, "Reactor_Point": c, "White_Lab": hub}, dist=.4)
def GantryRail():
    """A railing: 3 m along X, 1.05 high, with a yellow top and a kick board."""
    reset(); y = [cyl((-1.5, 0, 1.05), (1.5, 0, 1.05), .028, seg=10)]; g = [cyl((-1.5, 0, z), (1.5, 0, z), .017, seg=7) for z in (.42, .74)] + [cyl((x, 0, 0), (x, 0, 1.05), .025, seg=8) for x in (-1.48, 0, 1.48)] + [b((0, 0, .075), (3.0, .014, .15))] + [b((x, 0, .01), (.12, .12, .02)) for x in (-1.48, 0, 1.48)]
    out("GantryRail", {"LineYellow_Top": y, "Zinc_Rail": g}, dist=.2)
def ScreenWall():
    """Six big screens on a frame: 5 x 2.5 m, hangs with its middle at the origin, its back at y 0."""
    reset(); fr = [b((x, -.10, z), (1.62, .10, 1.18), bevel=.02) for x in (-1.66, 0, 1.66) for z in (-.61, .61)]; sc = [b((x, -.153, z), (1.54, .006, 1.10)) for x in (-1.66, 0, 1.66) for z in (-.61, .61)]; bk = [bar((-2.4, -.02, z), (2.4, -.02, z), .05) for z in (-.8, 0, .8)] + [bar((x, -.02, -1.1), (x, -.02, 1.1), .05) for x in (-1.6, 1.6)]
    # What's on them: the ring with its beams, a graph, a collision
    ln = [ring((-1.66, -.160, .61), .38, .012, (90, 0, 0), 40, 4), ring((-1.66, -.160, .61), .31, .006, (90, 0, 0), 40, 4)]; rng = random.Random(6); trk = {"NeonOrange_T": [], "NeonGreen_T": [], "NeonPink_T": []}
    for i in range(26):
        a = rng.random() * T; q = rng.uniform(.28, .5); k = rng.uniform(-.5, .5); pts = [(q * t * math.cos(a + k * t) * 1.4, -.160, .61 + q * t * math.sin(a + k * t)) for t in (0, .5, 1)]; trk[list(trk)[i % 3]].append(tube(pts, [.005] * 3, 4))
    gr = [(1.0 + i * .066, -.160, .30 + .5 * math.exp(-((i - 13) / 2.2) ** 2) + .14 * math.exp(-i / 9) + rng.uniform(-.012, .012)) for i in range(21)]; g = [cyl(gr[i], gr[i + 1], .007, seg=4) for i in range(20)]; bars_ = [b((-2.28 + i * .11, -.160, -1.05 + h / 2), (.07, .004, h)) for i in range(12) for h in [rng.uniform(.1, .8)]]
    wv = [cyl((-.68 + i * .056, -.160, -.61 + .3 * math.sin(i * .9) * math.sin(i * .2)), (-.68 + (i + 1) * .056, -.160, -.61 + .3 * math.sin((i + 1) * .9) * math.sin((i + 1) * .2)), .006, seg=4) for i in range(24)]
    out("ScreenWall", {"Gunmetal_Frames": fr, "TvScreen_Screens": sc, "Steel_Back": bk, "NeonBlue_Ring": ln + wv, "NeonRed_Graph": g, "NeonGreen_Bars": bars_, **trk}, dist=.4)

ALL = ["TubeBit", "TubeDoor", "TubeCore", "Detector", "BigMagnet", "ControlDesk", "ServerRack", "CryoTank", "PowerCabinet", "WarnLight", "WarnBeam", "Pulse", "RingTable", "GantryRail", "ScreenWall"]
if __name__ == "__main__":
    for f in sys.argv[1:] or ALL: globals()[f]()

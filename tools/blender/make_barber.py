"""The barber's shop and what the band plays, all modelled here (origin on the floor, front -Y, as the player sees it +Z in the game).
Run: python3 tools/blender/make_barber.py [Name ...]"""
import os, sys, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
from make_props import cyl, lathe, done as _done, loft
def flatbox(at, size, bevel=.012): return box(at, size, bevel=bevel, seg=2)
def turned(o, deg, axis="X", about=(0, 0, 0)):
    m = Matrix.Translation(V(about)) @ Matrix.Rotation(math.radians(deg), 4, axis) @ Matrix.Translation(-V(about)); o.data.transform(m); return o
MOST = {"BarberChair": 6500, "BarberStation": 5200, "BarberPole": 2200, "Synth": 2600, "Trumpet": 2400, "BandPads": 2600}
def done(name, objs, **k):
    """Fewer triangles where the model has more than a Quest 2 likes; pieces with few keep them all."""
    n = lambda o: sum(len(p.vertices) - 2 for p in o.data.polygons); total = sum(n(o) for o in objs); most = MOST.get(name, 9999); big = sum(n(o) for o in objs if n(o) > 400); small = total - big
    if total > most:
        for o in objs:
            if n(o) <= 400: continue
            m = o.modifiers.new("less", "DECIMATE"); m.ratio = max(.05, (most - small) / big); bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier=m.name)
    _done(name, objs, **k)

def pad(w, h, t, rolls=0, buttons=(), puff=.32, n=(30, 22), taper=0.0, both=False):
    """Upholstery, lying flat: a cushion with sewn rolls or pulled-in buttons. Middle = origin, the soft side is up."""
    bm = bmesh.new(); nx, ny = n; g = {}
    for side in (1, -1):
        for i in range(nx + 1):
            for j in range(ny + 1):
                edge = i in (0, nx) or j in (0, ny)
                if side < 0 and edge: g[side, i, j] = g[1, i, j]; continue
                u = math.sin((i / nx * 2 - 1) * math.pi / 2); v = math.sin((j / ny * 2 - 1) * math.pi / 2)
                r = 1 - .055 * (abs(u) ** 7) * (abs(v) ** 7) * 2; x = u * w / 2 * r * (1 - taper * (v + 1) / 2); y = v * h / 2 * r
                d = t / 2 * (max(0, 1 - abs(u) ** 6) * max(0, 1 - abs(v) ** 6)) ** puff
                if side > 0 or both:
                    if rolls: d *= 1 - .30 * math.exp(-((abs((u + 1) / 2 * rolls - round((u + 1) / 2 * rolls))) / .10) ** 2) * (abs(v) < .93)
                    for bx, by in buttons: d -= t * .30 * math.exp(-((x - bx) ** 2 + (y - by) ** 2) / (.030 ** 2))
                g[side, i, j] = bm.verts.new((x, y, side * d))
        for i in range(nx):
            for j in range(ny):
                q = [g[side, i, j], g[side, i + 1, j], g[side, i + 1, j + 1], g[side, i, j + 1]]
                try: bm.faces.new(q if side > 0 else q[::-1])
                except ValueError: pass
    m = bpy.data.meshes.new("pad"); bm.normal_update(); bm.to_mesh(m); bm.free(); o = bpy.data.objects.new("pad", m); bpy.context.collection.objects.link(o)
    for p in m.polygons: p.use_smooth = True
    return o
def piping(w, h, r=.006, z=0, taper=0.0):
    c = []
    for i in range(29):
        a = i * math.tau / 28; f = lambda q: math.copysign(abs(q) ** .28, q); x, y = f(math.cos(a)), f(math.sin(a)); c.append((x * w / 2 * (1 - taper * (y + 1) / 2) * .985, y * h / 2 * .985, z))
    return tube(c, [r] * 29, 6)
def place(objs, at, rx=0, rz=0):
    m = Matrix.Translation(V(at)) @ Matrix.Rotation(math.radians(rz), 4, "Z") @ Matrix.Rotation(math.radians(rx), 4, "X")
    for o in flat(objs): o.data.transform(m)
    return objs

def BarberChair():
    """The real thing: a heavy chrome foot, a pump, a deep padded seat, arms, a head rest and a plate for your feet."""
    reset()
    foot = [lathe([(0, 0), (.305, 0), (.312, .008), (.308, .020), (.285, .034), (.20, .050), (.115, .068), (.088, .085), (.086, .10), (0, .10)], 44)]
    ring = [lathe([(.300, .0), (.318, .004), (.320, .014), (.306, .022)], 44)]
    pump = [cyl((0, 0, .09), (0, 0, .30), .052, seg=28), lathe([(.060, .10), (.068, .108), (.068, .20), (.060, .208)], 28), lathe([(.052, .27), (.105, .285), (.135, .312), (.135, .33), (0, .33)], 30)]
    rod = [cyl((0, 0, -.02), (0, 0, .33), .038, seg=24)]   # goes up with the seat when he pumps
    lever = [tube([(.05, .02, .20), (.17, .05, .19), (.27, .06, .235), (.33, .06, .25)], [.011, .010, .010, .010], 8)]; knob = [ball((.345, .06, .254), (.028, .017, .017), sub=2)]
    frame = [flatbox((0, .01, .350), (.50, .50, .05), .018)]
    skirt = [turned(o, 0) for o in [flatbox((0, .01, .385), (.56, .56, .05), .022)]]
    seat = place([pad(.56, .56, .15, rolls=5)], (0, -.01, .455)); trim = place([piping(.565, .565)], (0, -.01, .455))
    # the back leans a little, a tall cushion with buttons
    B = [(x, y) for x, y in ((-.13, -.16), (0, -.16), (.13, -.16), (-.065, -.03), (.065, -.03), (-.13, .10), (0, .10), (.13, .10), (-.065, .21), (.065, .21))]
    back = place([pad(.54, .62, .15, buttons=B, taper=.10)], (0, .295, .80), 78); trim += place([piping(.545, .625, taper=.10)], (0, .295, .80), 78)
    studs = place([ball((x, y, .034), (.012, .012, .007), sub=1) for x, y in B], (0, .295, .80), 78)
    shell = [turned(flatbox((0, .355, .80), (.50, .035, .58), .016), -12, "X", (0, .355, .80))]
    bars = [tube([(x, .40, 1.03), (x, .43, 1.17), (x, .405, 1.24)], [.010] * 3, 8) for x in (-.06, .06)]
    head = place([pad(.29, .155, .11, rolls=3, n=(24, 16))], (0, .365, 1.255), 80); trim += place([piping(.294, .159, .005)], (0, .365, 1.255), 80)
    arms, soft = [], []
    for s in (-1, 1):
        x = s * .318
        arms += [tube([(x, .245, .40), (x, .265, .56), (x, .235, .655), (x, .12, .682), (x, -.16, .682), (x, -.245, .655), (x, -.265, .56), (x, -.225, .43), (x * .86, -.19, .375)], [.0165] * 9, 10), ball((x, -.225, .43), .022, sub=2)]
        soft += place([pad(.40, .088, .062, n=(26, 12))], (x, -.03, .712), 0, 90)
        arms += [cyl((x * .88, .235, .43), (x * 1.06, .235, .43), .030, seg=18)]
    # the plate for your feet, on two bent arms
    rest = [tube([(s * .155, -.20, .345), (s * .155, -.33, .30), (s * .15, -.42, .185), (s * .145, -.50, .150)], [.0135] * 4, 9) for s in (-1, 1)] + [tube([(-.19, -.505, .15), (.19, -.505, .15)], [.0135] * 2, 9)]
    plate = [turned(flatbox((0, -.525, .165), (.37, .165, .018), .008), 16, "X", (0, -.525, .165))]; grips = [turned(flatbox((0, -.525 + (i - 2) * .030, .1755), (.31, .010, .008), .003), 16, "X", (0, -.525, .165)) for i in range(5)]
    done("BarberChair", [join(foot + ring + pump + lever, "Chrome_Base"), join(rod + bars + arms + rest + plate, "Chrome_Frame"), join(seat + back + head, "Oxblood_Seat"), join(trim, "White_Piping"), join(soft + knob + grips, "Black_Soft"), join(frame + skirt + shell, "HullDark_Shell"), join(studs, "Chrome_Studs")], ao=.35, dist=.12)

def BarberStation():
    """A mirror with bulbs round it over a counter with drawers, full of what a barber needs. Its back is against the wall at y = 0; you sit on the -Y side."""
    reset(); rng = random.Random(4); W = 1.30
    body = [flatbox((0, -.20, .43), (W, .40, .62), .015)]; top = [flatbox((0, -.215, .765), (W + .06, .46, .045), .014)]; plinth = [flatbox((0, -.18, .06), (W - .08, .34, .12), .008)]
    fronts = [flatbox((x, -.405, z), (.40, .018, .175), .007) for x in (-.425, 0, .425) for z in (.235, .43, .625)]
    pulls = [tube([(x - .06, -.418, z + .02), (x - .05, -.440, z + .02), (x + .05, -.440, z + .02), (x + .06, -.418, z + .02)], [.0055] * 4, 6) for x in (-.425, 0, .425) for z in (.235, .43, .625)]
    basin = [lathe([(.150, .785), (.166, .790), (.168, .800), (.150, .806), (.120, .775), (.040, .750), (0, .748)], 30)]
    for o in basin: o.data.transform(Matrix.Translation(V((.40, -.20, 0))))
    tap = [tube([(.40, -.045, .78), (.40, -.045, .93), (.40, -.075, .985), (.40, -.135, .975), (.40, -.150, .93)], [.012, .011, .011, .011, .010], 9), cyl((.33, -.045, .785), (.33, -.045, .83), .016, seg=12), cyl((.47, -.045, .785), (.47, -.045, .83), .016, seg=12)]
    frame = [tube([(math.copysign(abs(math.cos(a)) ** .4, math.cos(a)) * .50, -.035, 1.47 + math.copysign(abs(math.sin(a)) ** .4, math.sin(a)) * .56) for a in [i * math.tau / 40 for i in range(41)]], [.030] * 41, 10)]
    ov = [(math.copysign(abs(math.cos(a)) ** .4, math.cos(a)) * .495, math.copysign(abs(math.sin(a)) ** .4, math.sin(a)) * .555) for a in [-i * math.tau / 40 for i in range(40)]]
    glass = [loft([[(x, y, 1.47 + z) for x, z in ov] for y in (-.030, -.012)])]
    bulbs = [ball((sx * .50, -.074, 1.47 + (i - 2) * .235), .030, sub=2) for sx in (-1, 1) for i in range(5)]; caps = [cyl((sx * .50, -.045, 1.47 + (i - 2) * .235), (sx * .50, -.062, 1.47 + (i - 2) * .235), .022, seg=12) for sx in (-1, 1) for i in range(5)]
    def bottle(x, y, r, h, neck): return lathe([(0, 0), (r, 0), (r, h * .68), (r * .85, h * .76), (neck, h * .84), (neck, h), (0, h)], 16)
    stuff = {"Amber": [], "Green": [], "White": [], "Black": [], "Glass": [], "PaintBlue": []}
    for i, (x, m, r, h) in enumerate(((-.58, "Amber", .028, .17), (-.515, "Green", .025, .20), (-.455, "White", .027, .15), (-.40, "PaintBlue", .022, .19), (-.60, "Black", .024, .13))):
        b = bottle(0, 0, r, h, r * .4); b.data.transform(Matrix.Translation(V((x, -.09 if i < 4 else -.17, .788)))); stuff[m].append(b)
    # the jar of blue stuff with combs in it
    jar = lathe([(0, 0), (.040, 0), (.042, .01), (.042, .135), (.046, .14), (.046, .15), (.038, .15), (.038, .012), (0, .012)], 22); jar.data.transform(Matrix.Translation(V((-.20, -.10, .788)))); wet = cyl((-.20, -.10, .80), (-.20, -.10, .905), .0365, seg=20); stuff["PaintBlue"].append(wet); stuff["Glass"].append(jar)
    for i in range(4): c = flatbox((-.20 + (i - 1.5) * .014, -.10, .90), (.006, .026, .19), .002); stuff["Black"].append(turned(c, (i - 1.5) * 7, "Y", (-.20, -.10, .80)))
    # clippers on their stand, and scissors lying open on a towel
    clip = [turned(o, -62, "X", (-.02, -.17, .80)) for o in [flatbox((-.02, -.17, .86), (.046, .038, .135), .015), flatbox((-.02, -.17, .935), (.050, .022, .024), .003)]]; stuff["Black"] += clip[:1]; blades = clip[1:]
    towel = place([pad(.24, .17, .026, n=(20, 14))], (.05, -.31, .797), 0, 8); cord = [tube([(-.02, -.10, .80), (.03, -.05, .795), (.12, -.07, .793), (.16, -.02, .80)], [.004] * 4, 6)]
    for s in (-1, 1):
        a = math.radians(98 + s * 11); d = V((math.cos(a), math.sin(a), 0)); c = V((.05, -.32, .816)); blades.append(tube([tuple(c - d * .055), tuple(c), tuple(c + d * .095)], [.004, .005, .0012], 6))
        e = c - d * .078; blades.append(tube([(e.x + .020 * math.cos(q * math.tau / 12), e.y + .020 * math.sin(q * math.tau / 12), e.z) for q in range(13)], [.0036] * 13, 6))
    brush = [cyl((.17, -.10, .79), (.17, -.10, .85), .017, .012, 14)]; hair = [lathe([(.010, .85), (.020, .885), (.024, .91), (0, .925)], 16)]
    for o in hair: o.data.transform(Matrix.Translation(V((.17, -.10, 0))))
    done("BarberStation", [join(body + fronts, "Teak_Cabinet"), join(top, "Marble_Top"), join(plinth, "Black_Plinth"), join(pulls + tap + frame + caps + blades, "Chrome_Bits"), join(glass, "MirrorGlass_Pane"), join(bulbs, "Light_Bulbs"), join(basin + towel + hair, "White_Basin"), join(brush + cord + stuff["Black"], "Black_Tools"), join(stuff["Amber"], "Amber_Tonic"), join(stuff["Green"], "Green_Tonic"), join(stuff["White"], "White_Cream"), join(stuff["PaintBlue"], "PaintBlue_Jar"), join(stuff["Glass"], "Glass_Jar")], ao=.35, dist=.15)

def BarberPole():
    """Hangs on a wall (at y = +.12): a glass tube with stripes that go round. The stripes turn (pivot in the middle)."""
    reset(); H = .84; N = 60; objs = {"Red": [], "White": [], "PaintBlue": []}
    for k, m in enumerate(("Red", "White", "PaintBlue", "White")):
        bm = bmesh.new(); rows = []
        for i in range(N + 1):
            z = -H / 2 + H * i / N; a0 = i / N * math.tau * 1.6 + k * math.tau / 4; rows.append([bm.verts.new((.066 * math.cos(a0 + q * math.tau / 24), .066 * math.sin(a0 + q * math.tau / 24), z)) for q in range(7)])
        for i in range(N):
            for q in range(6): bm.faces.new((rows[i][q], rows[i][q + 1], rows[i + 1][q + 1], rows[i + 1][q]))
        me = bpy.data.meshes.new("s"); bm.normal_update(); bm.to_mesh(me); bm.free(); o = bpy.data.objects.new("s", me); bpy.context.collection.objects.link(o); objs[m].append(o)
    cap = [(0, 0), (.088, 0), (.094, .010), (.094, .035), (.082, .048), (.074, .066), (.050, .095), (.022, .108), (.020, .118), (0, .118)]
    ends = [lathe([(r, H / 2 + z) for r, z in cap], 30), lathe([(r, -H / 2 - z) for r, z in cap][::-1], 30), ball((0, 0, H / 2 + .135), .026, sub=2), ball((0, 0, -H / 2 - .130), .020, sub=2)]
    arms = [tube([(0, .01, s * (H / 2 + .02)), (0, .09, s * (H / 2 + .02)), (0, .115, s * (H / 2 + .02))], [.016] * 3, 9) for s in (-1, 1)] + [cyl((0, .105, s * (H / 2 + .02)), (0, .12, s * (H / 2 + .02)), .045, seg=20) for s in (-1, 1)]
    done("BarberPole", [join(ends + arms, "Chrome_Ends"), join(objs["Red"], "Red_Spin"), join(objs["White"], "White_Spin"), join(objs["PaintBlue"], "PaintBlue_Spin")], ao=.1, dist=.03)

# ---------------------------------------------------------------- for the band

def Synth():
    """An old keyboard on crossed legs: 25 keys, a row of knobs and a lean to it. You stand on the +Y side."""
    reset(); W = .78; z = .60
    body = [flatbox((0, -.03, z), (W, .27, .065), .014), turned(flatbox((0, -.135, z + .045), (W, .075, .05), .012), 28, "X", (0, -.135, z + .045))]
    cheeks = [flatbox((s * (W / 2 + .010), -.035, z + .012), (.022, .29, .10), .010) for s in (-1, 1)]
    whites = [flatbox((-.33 + i * .0471, .035, z + .038), (.0445, .145, .020), .004) for i in range(15)]; blacks = [flatbox((-.33 + (i + .5) * .0471, .005, z + .053), (.024, .085, .020), .004) for i in range(14) if i % 7 not in (2, 6)]
    knobs = [turned(cyl((-.30 + i * .052, -.138, z + .066), (-.30 + i * .052, -.138, z + .092), .013, .011, 14), 28, "X", (-.30 + i * .052, -.135, z + .045)) for i in range(9)]; lit = [turned(flatbox((.27, -.135, z + .072), (.13, .040, .006), .002), 28, "X", (.27, -.135, z + .045))]
    legs = [tube([(s * .30, y * .20, .015), (-s * .26, y * .13, z - .035)], [.014] * 2, 9) for s in (-1, 1) for y in (-1, 1)] + [tube([(s * .30, -.21, .015), (s * .30, .21, .015)], [.014] * 2, 9) for s in (-1, 1)]
    done("Synth", [join(body, "Black_Body"), join(cheeks, "Teak_Cheeks"), join(whites, "White_Keys"), join(blacks, "PieceDark_Keys"), join(knobs, "Chrome_Knobs"), join(lit, "NeonOrange_Screen"), join(legs, "Metal_Legs")], ao=.3, dist=.08)

def Bass():
    """A long bass guitar with four fat strings; lies along Z (neck up), strings to the front (-Y)."""
    reset(); out = [(.00, -.25), (.09, -.245), (.16, -.18), (.165, -.09), (.125, .0), (.115, .07), (.165, .17), (.175, .235), (.13, .235), (.055, .145), (-.045, .145), (-.09, .19), (-.135, .20), (-.145, .15), (-.115, .05), (-.125, -.03), (-.165, -.10), (-.155, -.19), (-.085, -.245)]
    body = loft([[(x * k, y, z * k) for x, z in out] for y, k in ((-.020, .955), (-.012, 1), (.016, 1), (.026, .955))]); guard = loft([[(x * .56 - .03, y, z * .60 - .02) for x, z in out] for y in (-.0205, -.0245)])
    neck = [box((0, -.020, .46), (.044, .024, .72), bevel=.007, seg=2)]; head = [box((.010, -.014, .885), (.082, .020, .16), (0, 5, 0), .010, 2)]; board = [box((0, -.0335, .45), (.042, .006, .70), bevel=.001, seg=1)]
    metal = [box((0, -.0372, .80 - .62 * (1 - .5 ** (i / 9))), (.041, .003, .004), bevel=0) for i in range(14)] + [box((0, -.028, -.15), (.075, .014, .035), bevel=.004, seg=1)] + [cyl((s * .058 + .010, -.014, .84 + i * .055), (s * .078 + .010, -.014, .84 + i * .055), .011, seg=10) for s in (-1, 1) for i in range(2)] + [cyl((.10, -.022, -.10 - i * .042), (.10, -.040, -.10 - i * .042), .014, seg=14) for i in range(3)]
    pickups = [box((0, -.028, z), (.075, .012, .034), bevel=.004, seg=1) for z in (-.05, .035)]; strings = [tube([(-.0135 + i * .009, -.0415, -.15), (-.0135 + i * .009, -.0425, .82)], [.0021 - i * .0003] * 2, 4) for i in range(4)]
    done("Bass", [join([body], "RoyalRed_Body"), join([guard], "White_Guard"), join(neck + head, "Wood_Neck"), join(board, "PieceDark_Board"), join(metal + strings, "Metal_Bits"), join(pickups, "Black_Pickups")], ao=.3, dist=.06)

def Trumpet():
    """Brass, on a little stand: the bell to the front (-Y)."""
    reset(); z = .60; bell = lathe([(.0115, 0), (.012, .10), (.014, .17), (.020, .225), (.034, .265), (.058, .288), (.066, .292), (.064, .294), (.055, .289), (.030, .262), (.012, .20), (0, .19)], 36); bell.data.transform(Matrix.Translation(V((0, -.13, z))) @ Matrix.Rotation(math.radians(90), 4, "X"))
    pipes = [tube([(0, -.14, z), (0, .10, z), (0, .155, z - .028), (0, .155, z - .072), (0, .10, z - .095), (0, -.10, z - .095), (0, -.155, z - .072), (0, -.155, z - .028)], [.0095] * 8, 10), tube([(.024, -.14, z - .03), (.024, .29, z - .03)], [.0065, .006], 9), tube([(.024, -.14, z - .03), (.024, -.185, z - .05), (.020, -.14, z - .078), (.0, -.05, z - .08)], [.0065] * 4, 9)]
    mouth = [lathe([(.0045, 0), (.006, .03), (.012, .045), (.0135, .053), (.009, .054), (.004, .045)], 18)]; mouth[0].data.transform(Matrix.Translation(V((.024, .285, z - .03))) @ Matrix.Rotation(math.radians(-90), 4, "X"))
    valves = [cyl((0, -.03 + i * .034, z - .125), (0, -.03 + i * .034, z + .040), .0148, seg=18) for i in range(3)] + [lathe([(.016, z + .034), (.017, z + .040), (.012, z + .046), (0, z + .046)], 18) for i in range(0)]
    tops = [cyl((0, -.03 + i * .034, z + .04), (0, -.03 + i * .034, z + .062), .004, seg=8) for i in range(3)] + [cyl((0, -.03 + i * .034, z + .062), (0, -.03 + i * .034, z + .068), .0115, seg=14) for i in range(3)]
    stand = [cyl((0, .02, 0), (0, .02, .012), .13, .125, 28), tube([(0, .02, .01), (0, .02, z - .15)], [.010] * 2, 10), tube([(0, -.09, z - .112), (0, -.06, z - .15), (0, .02, z - .155), (0, .08, z - .15), (0, .11, z - .112)], [.007] * 5, 8)]
    done("Trumpet", [join([bell] + pipes + valves, "Gold_Brass"), join(mouth + tops, "Chrome_Tops"), join(stand, "Black_Stand")], ao=.25, dist=.05)

def BandPads():
    """Three pads on a stand, for the band. You stand on the +Y side; the game lights the rubber (they're drawn on top)."""
    reset(); z = .34; xs = (-.265, 0, .265)
    shells = [lathe([(0, z - .062), (.085, z - .060), (.108, z - .045), (.114, z - .015), (.114, z - .006), (0, z - .006)], 34) for _ in xs]; hoops = [lathe([(.105, z - .004), (.119, z - .012), (.122, z), (.117, z + .008), (.106, z + .006)], 34) for _ in xs]
    for x, a, b in zip(xs, shells, hoops): a.data.transform(Matrix.Translation(V((x, 0, 0)))); b.data.transform(Matrix.Translation(V((x, 0, 0))))
    bolts = [cyl((x + .118 * math.cos(q), .118 * math.sin(q), z - .040), (x + .118 * math.cos(q), .118 * math.sin(q), z + .006), .0055, seg=8) for x in xs for q in [i * math.tau / 6 + .5 for i in range(6)]]
    legs = [tube([(0, 0, .17), (.23 * math.cos(q), .23 * math.sin(q), .012)], [.0125] * 2, 9) for q in (math.pi / 2, math.pi * 7 / 6, math.pi * 11 / 6)] + [ball((.23 * math.cos(q), .23 * math.sin(q), .014), .019, sub=2) for q in (math.pi / 2, math.pi * 7 / 6, math.pi * 11 / 6)] + [tube([(0, 0, .13), (0, 0, z - .08)], [.017] * 2, 12), tube([(-.265, 0, z - .075), (.265, 0, z - .075)], [.0135] * 2, 10), cyl((0, 0, .15), (0, 0, .19), .030, seg=18)]
    done("BandPads", [join(shells, "Black_Shells"), join(hoops + bolts, "Chrome_Hoops"), join(legs, "Metal_Stand")], ao=.3, dist=.05)

ALL = [BarberChair, BarberStation, BarberPole, Synth, Bass, Trumpet, BandPads]
if __name__ == "__main__":
    want = [a for a in sys.argv[1:] if not a.startswith("-")]
    for f in ALL:
        if not want or f.__name__ in want: f()

"""The computers in the gang's hideouts (Hub/HomePc.cs): an office PC, a better black one and a dirty old one, with the mouse and its pad. And a chalkboard on legs.
A PC stands on its desk: origin = the middle of the desk's top, front = -Y. The glass is where HomePc.cs has it."""
import random
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_island import *
from kit import ball


def DeskMouse():
    """7 cm wide, 11 long, its nose to -Y, its origin underneath."""
    reset(); o = ball((0, 0, 0), 1, sub=3); o.scale = (.034, .056, .036); bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.transform_apply(scale=True)
    for v in o.data.vertices:
        if v.co.z < 0: v.co.z = 0
        v.co.z *= 1 - .25 * max(0, -v.co.y / .056)
    gap = [b((0, -.030, .0275), (.0016, .044, .012))]; wheel = [beam((-.0035, -.031, .0305), (.0035, -.031, .0305), .008, 12)]
    out("DeskMouse", {"PaintWhite_Shell": [o], "Black_Gap": gap, "Rubber_Wheel": wheel, "Glow_Light": [b((0, .050, .012), (.022, .008, .003))]}, ao=0, dist=.03)


def MousePad():
    reset(); out("MousePad", {"Black_Cloth": [b((0, 0, .002), (.36, .28, .004), bevel=.0015)], "Orange_Edge": [b((s * .1785, 0, .0024), (.003, .28, .0046)) for s in (1, -1)] + [b((0, s * .1385, .0024), (.36, .003, .0046)) for s in (1, -1)]}, ao=0, dist=.1)


def Chalkboard():
    """On wheels, 1.8 wide. Somebody started a sum and gave up."""
    reset(); wood = [b((s * .93, 0, 1.02), (.06, .06, 1.9), bevel=.006) for s in (1, -1)] + [b((0, 0, z), (1.86, .05, .06), bevel=.006) for z in (.78, 1.93, .3)] + [b((s * .93, 0, .08), (.07, .62, .06), bevel=.006) for s in (1, -1)]
    tray = [b((0, -.06, .80), (1.7, .09, .02))]; chalk = [beam((-.5, -.07, .82), (-.42, -.075, .82), .007, 8), beam((.1, -.07, .82), (.16, -.06, .82), .007, 8)]
    lines = []
    def stroke(x, z, w, h): lines.append(b((x, -.0215, z), (w, .002, h)))
    for x in (-.62, -.50): stroke(x, 1.66, .012, .15)                                 # 11
    stroke(-.34, 1.66, .10, .012); stroke(-.34, 1.66, .012, .10)                      # +
    for z in (1.73, 1.66, 1.59): stroke(-.12, z, .09, .012)
    stroke(-.075, 1.66, .012, .15); stroke(.08, 1.69, .1, .012); stroke(.08, 1.63, .1, .012)
    for i in range(3): stroke(.0, 1.38 - i * .12, 1.1 - i * .3, .010)
    wheels = [beam((s * .93 - .015, y, .035), (s * .93 + .015, y, .035), .035, 12) for s in (1, -1) for y in (-.27, .27)]
    out("Chalkboard", {"Wood_Frame": wood, "Chalkboard_Board": [b((0, 0, 1.35), (1.8, .035, 1.12))], "Metal_Tray": tray, "White_Chalk": chalk + lines, "Rubber_Wheels": wheels}, ao=.3)


def _keys(x, y, body, cap, seed=0, lost=0, numpad=True):
    """A keyboard with every key on it. x, y = its middle."""
    r = random.Random(seed); w = .43 if numpad else .30; plate = [b((x, y, .009), (w, .145, .018), (4, 0, 0), .004)]; caps = []; dark = []
    rows = [(.052, [1] * 13), (.026, [1] * 13 + [1.6]), (.004, [1.5] + [1] * 12 + [1.1]), (-.018, [1.8] + [1] * 11 + [1.8]), (-.040, [2.2] + [1] * 10 + [2.4]), (-.060, [1.2, 1.2, 1.2, 5.6, 1.2, 1.2, 1.2])]
    for dy, ks in rows:
        u = .276 / sum(ks); px = x - w / 2 + .010
        for k in ks:
            if r.random() >= lost: caps.append(b((px + u * k / 2, y + dy, .0215 + dy * .07), (u * k - .0028, .0185, .009), (4 + (r.uniform(-7, 7) if lost else 0), 0, 0), .0022))
            else: dark.append(b((px + u * k / 2, y + dy, .0185 + dy * .07), (.007, .007, .006)))
            px += u * k
    if numpad:
        for i in range(3):
            for j, dy in enumerate((.026, .004, -.018, -.040, -.060)): caps.append(b((x + w / 2 - .070 + i * .0215, y + dy, .0215 + dy * .07), (.0188, .0185, .009), (4, 0, 0), .0022))
        for i in range(3): caps.append(b((x + w / 2 - .070 + i * .0215 - .073, y - .060, .0175), (.0188, .0185, .009), (4, 0, 0), .0022)); caps.append(b((x + w / 2 - .070 + i * .0215 - .073, y + .026, .0235), (.0188, .0185, .009), (4, 0, 0), .0022))
    return {body: plate}, {cap: caps}, {"Shadow_Gaps": dark}

def _tube(pts, r=.0035, n=7):
    c = bpy.data.curves.new("c", "CURVE"); c.dimensions = "3D"; s = c.splines.new("BEZIER"); s.bezier_points.add(len(pts) - 1)
    for q, p in zip(s.bezier_points, pts): q.co = p; q.handle_left_type = q.handle_right_type = "AUTO"
    c.bevel_depth = r; c.bevel_resolution = 2; c.resolution_u = n; o = bpy.data.objects.new("c", c); bpy.context.collection.objects.link(o)
    bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.convert(target="MESH"); return bpy.context.view_layer.objects.active

def _mix(*ds):
    all_ = {}
    for d in ds:
        for k, v in d.items(): all_.setdefault(k, []).extend(v)
    return {k: v for k, v in all_.items() if v}

def _frame(w, h, z, y, rim, deep, bevel=.003):
    """A bezel round the glass: w x h is what you see of it, z its middle."""
    return [b((s * (w + rim) / 2, y, z), (rim, deep, h + rim * 2), bevel=bevel) for s in (1, -1)] + [b((0, y, z + s * (h + rim) / 2), (w + rim * 2, deep, rim), bevel=bevel) for s in (1, -1)]

def _mug(x, y, inside="Oxblood_Tea"):
    cup = lathe([(.030, 0), (.034, .004), (.036, .088), (.033, .088), (.031, .012), (0, .010)], 20); cup.data.transform(Matrix.Translation((x, y, 0)))
    ear = _tube([(x + .034, y, .072), (x + .060, y, .062), (x + .058, y, .030), (x + .033, y, .020)], .0045); tea = lathe([(.0325, .070), (0, .0702)], 20); tea.data.transform(Matrix.Translation((x, y, 0)))
    return [cup, ear], {inside: [tea]}


def OfficePc():
    """The warehouse's: a light grey flat screen with a thick edge, a small tower lying under it, and somebody's notes."""
    reset(); y = .13; z = .335
    shell = _frame(.38, .285, z, y - .012, .026, .036) + [b((0, y + .022, z), (.40, .036, .30), bevel=.012), b((0, y + .045, .22), (.055, .03, .14), bevel=.006), b((0, y + .01, .108), (.24, .19, .014), bevel=.006)]
    case = [b((0, y + .01, .05), (.44, .34, .10), bevel=.006)]; face = [b((-.10, y - .163, .068), (.16, .008, .036), bevel=.002), b((-.10, y - .163, .028), (.16, .008, .020), bevel=.002)] + [b((.05 + i * .012, y - .161, .05), (.004, .005, .06)) for i in range(10)]
    k1, k2, k3 = _keys(-.10, -.17, "Beige_Keys", "PaintWhite_Caps"); mug, tea = _mug(-.44, .06)
    note = [b((.265, y - .155, .42), (.076, .002, .076), (0, 6, 0)), b((-.36, -.02, .0012), (.076, .076, .002), (0, 0, 12))]; pen = [beam((-.42, -.12, .005), (-.30, -.09, .005), .0042, 8)]
    ink = [b((.265, y - .1566, .44 - i * .014), (.05 - i * .008, .001, .003), (0, 6, 0)) for i in range(4)]; paper = [b((-.38, .20, .012 + i * .004), (.21, .297, .004), (0, 0, (-8, 3, -2)[i])) for i in range(3)]
    out("OfficePc", _mix({"BeigeDark_Case": case + shell, "Black_Glass": [b((0, y - .012, z), (.384, .008, .289))], "Grey_Drives": face, "NeonGreen_Power": [b((.185, y - .162, .075), (.010, .006, .006)), b((.17, y - .031, z - .157), (.008, .004, .004))], "PaintYellow_Notes": note, "Blue_Pen": pen, "Black_Ink": ink, "White_Paper": paper, "Black_Cables": [_tube([(-.10, -.09, .012), (-.06, -.03, .006), (.05, .02, .006), (.10, .16, .006)]), _tube([(.36, -.08, .010), (.33, .02, .005), (.24, .10, .005)], .0025)]}, {"Red_Mug": mug}, tea, k1, k2, k3), ao=.4, dist=.1)


def BlackPc():
    """The good one: a thin black screen on a metal foot, a black tower next to it with a line of light, a lamp-black keyboard."""
    reset(); y = .14; z = .36
    shell = _frame(.44, .33, z, y - .008, .010, .020, .003) + [b((0, y + .010, z), (.452, .020, .342), bevel=.006)]
    foot = [b((0, y + .036, .20), (.05, .014, .38), bevel=.004), b((0, y + .01, .006), (.26, .19, .012), bevel=.004)]
    tower = [b((.44, .10, .195), (.17, .40, .38), bevel=.006)]; front = [b((.44, -.104, .195), (.15, .010, .36), bevel=.003)]; light = [b((.44, -.110, .20), (.004, .003, .30))]
    grid = [b((.385 + i * .009, -.1095, .055), (.0045, .003, .05)) for i in range(13)] + [b((.44, -.1095, .33), (.10, .003, .003)), b((.44, -.1095, .315), (.10, .003, .003))]
    k1, k2, k3 = _keys(-.10, -.17, "Black_Keys", "Gunmetal_Caps", 2)
    cans = [_tube([(-.50, .12, .15), (-.485, .12, .25), (-.42, .12, .285), (-.355, .12, .25), (-.34, .12, .15)], .009)] + [beam((-.42 + s * .062, .12, .14), (-.42 + s * .094, .12, .14), .038, 20) for s in (1, -1)]
    stand = [beam((-.42, .12, 0), (-.42, .12, .275), .007, 10), beam((-.42, .12, 0), (-.42, .12, .010), .055, 24)]
    out("BlackPc", _mix({"Black_Case": shell + tower + front + cans, "Obsidian_Glass": [b((0, y - .006, z), (.444, .006, .334))], "Gunmetal_Foot": foot + grid, "NeonBlue_Light": light + [b((0, y - .0185, z - .1695), (.012, .002, .003))], "Silver_Stand": stand, "Black_Cables": [_tube([(-.10, -.09, .012), (-.04, -.03, .005), (.12, .04, .005), (.30, .22, .005)]), _tube([(.36, -.08, .010), (.31, .02, .005), (.28, .20, .005)], .0025)]}, k1, k2, k3), ao=.35, dist=.1)


def DirtyPc():
    """Found in the woods: a yellowed tube with a cracked corner, tape, keys missing, mould, a tin and crumbs."""
    reset(); y = .02; z = .245; r = random.Random(5)
    body = _frame(.33, .25, z, y - .02, .034, .06, .010) + [b((0, y + .07, z), (.40, .15, .32), bevel=.018), b((0, y + .19, z - .01), (.31, .16, .25), bevel=.03), b((0, y + .06, .038), (.24, .22, .05), bevel=.012), b((0, y - .036, z - .148), (.39, .03, .014), bevel=.003)]
    tower = [b((.42, .10, .20), (.19, .40, .40), (0, 0, -7), .006)]
    def on(u, v, d): a = math.radians(-7); return (.42 + u * math.cos(a) - (-.20 + d) * math.sin(a), .10 + u * math.sin(a) + (-.20 + d) * math.cos(a), v)
    face = [b(on(0, .35, -.003), (.15, .008, .042), (0, 0, -7), .002), b(on(0, .24, -.003), (.10, .008, .020), (0, 0, -7), .002)]; hole = [b(on(0, .295, .0), (.15, .006, .042), (0, 0, -7))] + [b(on(-.05 + i * .012, .08, .0), (.005, .006, .07), (0, 0, -7)) for i in range(9)]
    tape = [b((-.19, y - .052, z + .10), (.075, .002, .030), (0, 38, 0)), b(on(.03, .245, -.008), (.12, .002, .026), (0, 14, -7))]
    spots = []
    for i in range(26):
        q = ball((0, 0, 0), 1, sub=1); s = r.uniform(.006, .021); side = i % 3
        if side == 0: q.scale = (s, .0016, s * r.uniform(.6, 1.3)); q.location = (r.choice((-1, 1)) * r.uniform(.168, .195), y - .0505, z + r.uniform(-.15, .15))
        elif side == 1: q.scale = (s, s, .0016); q.location = (r.uniform(-.19, .19), y + r.uniform(0, .13), z + .1605)
        else: q.scale = (s, .0016, s * 1.4); q.location = on(r.uniform(-.08, .08), r.uniform(.02, .38), -.001); q.rotation_euler = (0, 0, math.radians(-7))
        bpy.ops.object.select_all(action="DESELECT"); q.select_set(True); bpy.context.view_layer.objects.active = q; bpy.ops.object.transform_apply(location=True, rotation=True, scale=True); spots.append(q)
    crack = [bar((.165, y - .0445, z + .125), (.115, y - .0445, z + .085), .0012), bar((.115, y - .0445, z + .085), (.095, y - .0445, z + .030), .0010), bar((.115, y - .0445, z + .085), (.060, y - .0445, z + .080), .0010), bar((.140, y - .0445, z + .105), (.150, y - .0445, z + .050), .0010)]
    k1, k2, k3 = _keys(-.10, -.19, "SeatGrey_Keys", "Straw_Caps", 4, .16); mug, tea = _mug(-.36, .04, "Moss_Mould")
    tin = lathe([(.036, 0), (.036, .10), (.033, .10), (.033, .06), (0, .058)], 18); tin.data.transform(Matrix.Translation((-.45, .16, 0)))
    crumbs = [b((r.uniform(-.34, .10), r.uniform(-.29, -.05), .003), (.006, .005, .005), (r.uniform(0, 90), 0, r.uniform(0, 90))) for _ in range(22)]
    out("DirtyPc", _mix({"Sack_Case": body + tower, "Black_Glass": [b((0, y - .022, z), (.334, .006, .254))], "Straw_Drives": face, "Shadow_Holes": hole, "Zinc_Tape": tape, "Dirt_Stains": spots, "Foam_Crack": crack, "RustMetal_Tin": [tin], "Bread_Crumbs": crumbs, "Black_Cables": [_tube([(-.10, -.11, .012), (-.15, -.02, .005), (-.02, .10, .005), (.20, .20, .005)]), _tube([(.36, -.08, .010), (.30, -.01, .005), (.22, .16, .005)], .0025)]}, {"SeatGrey_Mug": mug}, tea, k1, k2, k3), ao=.6, dist=.12)


def Piano():
    """An upright in dark wood, five octaves. The keys are where Ivory (Player/Digits.cs) feels for them: white k at x = -.66 + k * .0367, tops at .693 and .709."""
    reset(); N, STEP = 37, .0367; case = [b((0, .19, .62), (1.50, .32, 1.24), bevel=.010), b((0, .18, 1.26), (1.58, .42, .045), bevel=.012), b((0, .19, .04), (1.54, .36, .08), bevel=.008), b((0, -.13, .625), (1.50, .32, .07), bevel=.010)]
    case += [b((s * .725, -.13, .70), (.055, .32, .11), bevel=.012) for s in (1, -1)] + [b((0, -.279, .678), (1.40, .022, .034), bevel=.006), b((0, .022, .775), (1.40, .016, .15), bevel=.005), b((0, -.012, .715), (1.40, .05, .03), bevel=.008)]
    case += [b((s * .70, -.235, .30), (.07, .07, .60), bevel=.014) for s in (1, -1)] + [b((s * .70, -.235, .035), (.10, .10, .07), bevel=.012) for s in (1, -1)] + [b((s * .70, -.12, .06), (.07, .24, .09), bevel=.01) for s in (1, -1)]
    # panels with a frame, and the desk for the music
    case += [b((s * .37, .026, 1.02), (.62, .010, .30), bevel=.006) for s in (1, -1)] + [b((0, .026, .34), (1.24, .010, .40), bevel=.006)]
    case += [b((0, -.035, .985), (.72, .014, .24), (-16, 0, 0), .004), b((0, -.075, .868), (.74, .045, .014), bevel=.004)]
    seat = [b((0, -.74, .475), (.70, .32, .035), bevel=.010)] + [b((x * .30, -.74 + y * .12, .23), (.045, .045, .46), bevel=.008) for x in (1, -1) for y in (1, -1)]; pad = [b((0, -.74, .505), (.66, .29, .035), bevel=.014)]
    white = [b((-.66 + k * STEP, -.158, .682), (.0349, .206, .022), bevel=.0022) for k in range(N)]; black = []
    for k in range(N - 1):
        if k % 7 in (2, 6): continue
        x = -.66 + (k + .5) * STEP; black.append(mesh_key(x))
    bed = [b((0, -.158, .664), (1.36, .208, .006))]; felt = [b((0, -.0505, .698), (1.36, .006, .008))]
    gold = [b((x, -.03, .055), (.046, .13, .012), (-5, 0, 0), .005) for x in (-.11, 0, .11)] + [beam((s * .56, .012, 1.10), (s * .56, -.075, 1.10), .010, 10) for s in (1, -1)] + [beam((s * .56, -.075, 1.085), (s * .56, -.075, 1.125), .022, 14) for s in (1, -1)]
    candle = [beam((s * .56, -.075, 1.125), (s * .56, -.075, 1.21), .012, 12) for s in (1, -1)]
    sheet = [b((s * .108, -.052, .985), (.205, .003, .285), (-16, 0, s * 3)) for s in (1, -1)]; note = []
    for s in (1, -1):
        for i in range(5):
            for l in range(3): note.append(b((s * .108, -.0545 + (.09 - i * .045 - l * .008) * .287, .985 + .09 - i * .045 - l * .008), (.16, .001, .0012), (-16, 0, s * 3)))
    out("Piano", {"DarkWood_Case": case + seat, "White_Keys": white, "Black_Keys": black, "Shadow_Bed": bed, "RoyalRed_Felt": felt + pad, "Gold_Pedals": gold, "Vanilla_Paper": candle + sheet, "Black_Notes": note}, ao=.45, dist=.25)

def mesh_key(x):
    """A black key: narrower at the top, its front slopes."""
    from make_town import mesh
    y0, y1, z0, z1 = -.176, -.055, .690, .709; w, t = .0100, .0078
    return mesh("k", [(x - w, y0, z0), (x + w, y0, z0), (x + w, y1, z0), (x - w, y1, z0), (x - t, y0 + .010, z1), (x + t, y0 + .010, z1), (x + t, y1, z1), (x - t, y1, z1)], [(0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7), (4, 5, 6, 7), (3, 2, 1, 0)])


ALL = [Piano, DeskMouse, MousePad, Chalkboard, OfficePc, BlackPc, DirtyPc]
if __name__ == "__main__":
    for f in ALL:
        if len(sys.argv) < 2 or f.__name__ in sys.argv[1:]: f()

"""Builds the weapons. Run: python3 tools/blender/make_guns.py [Name ...]   (pip install bpy)

Every gun: origin = where the palm wraps round the grip, barrel towards -Y. The trigger finger lies at z 0, the middle finger at z -.03, so the
trigger is at (0, -.036, .002), the grip leans back and nothing big hangs below z .024 near the hand. Where each barrel ends is also in
Player/Tools.cs (Muzzle), where the scope's glass is in Player/Scope.cs.
Blades and bats: origin = in the fist, they stick up along +Z, the edge towards -Y. How far: Core/Combat.cs (reach).
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_props import *
from make_props import _cut, _bore, _dots
from kit import _only


def slab(pts, w, x=0.0, bevel=.003, seg=2):
    """A side view cut out of a plate: pts = (forward, up) all the way round, w = how thick."""
    bm = bmesh.new()
    vs = [bm.verts.new((x - w / 2, -f, z)) for f, z in pts]
    f = bm.faces.new(vs)
    r = bmesh.ops.extrude_face_region(bm, geom=[f])
    for v in [g for g in r["geom"] if isinstance(g, bmesh.types.BMVert)]: v.co.x += w
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new("s"); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new("s", me); bpy.context.collection.objects.link(o); _only(o)
    if bevel:
        m = o.modifiers.new("b", "BEVEL"); m.width = bevel; m.segments = seg; m.limit_method = "ANGLE"; m.angle_limit = math.radians(40)
        bpy.ops.object.modifier_apply(modifier="b")
    return o


def band(outer, inner, w, x=0.0):
    """A flat ring between two outlines with as many points."""
    bm = bmesh.new(); n = len(outer)
    R = [[bm.verts.new((x + s * w / 2, -f, z)) for f, z in o] for s in (-1, 1) for o in (outer, inner)]
    for k in range(n):
        j = (k + 1) % n
        bm.faces.new((R[0][k], R[0][j], R[1][j], R[1][k])); bm.faces.new((R[2][j], R[2][k], R[3][k], R[3][j]))
        bm.faces.new((R[0][j], R[0][k], R[2][k], R[2][j])); bm.faces.new((R[1][k], R[1][j], R[3][j], R[3][k]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new("s"); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new("s", me); bpy.context.collection.objects.link(o); _only(o)
    m = o.modifiers.new("b", "BEVEL"); m.width = w * .16; m.segments = 1; m.limit_method = "ANGLE"; bpy.ops.object.modifier_apply(modifier="b")
    return o


def tubef(f0, f1, r, z, x=0.0, r2=None, seg=18, bevel=0.0): return cyl((x, -f0, z), (x, -f1, z), r, r2, seg, bevel)
def hoop(f, z, R, r, x=0.0, a=20, b=6): return ring((x, -f, z), R, r, (90, 0, 0), a, b)
def cut(o, *tools):
    for t in tools: o = _cut(o, t) or o
    return o


def grip(w=.027, panel="Rubber", base="Black", straight=False, l=1.0):
    """Handle with finger dents, a beaver tail, dotted panels, trigger guard and trigger."""
    front = [(.031, .024), (.027, .010), (.0215, .001), (.0225, -.010), (.0170, -.020), (.0165, -.031), (.0105, -.042), (.0095, -.053), (.004, -.064), (-.001, -.083 * l)]
    back = [(-.047, -.074 * l), (-.042, -.058), (-.037, -.040), (-.028, -.022), (-.0235, -.006), (-.0265, .008), (-.036, .017), (-.034, .024)]
    o = [slab(front + back, w, bevel=.0062, seg=3)]
    pan = [slab([(.0175, -.004), (.0125, -.024), (.0055, -.047), (-.001, -.066), (-.034, -.060), (-.029, -.040), (-.020, -.018), (-.016, -.002)], .0052, sx * w * .5, .0016) for sx in (1, -1)]
    dots = [box((sx * (w * .5 + .0026), -(.0075 - r * .0052 - c * .0062 + .0), -.012 - r * .0092 - (c % 2) * .0046), (.0012, .0034, .0034), (45, 0, 0), 0) for sx in (1, -1) for r in range(6) for c in range(4)]
    guard = band([(.030, .020), (.032, -.012), (.040, -.0265), (.066, -.0270), (.080, -.012), (.083, .024)], [(.0335, .020), (.036, -.0105), (.042, -.0222), (.0645, -.0225), (.0765, -.0098), (.0790, .024)], .0105)
    trig = slab([(.030, .022), (.0355, .012), (.0375, .002), (.0362, -.007), (.0325, -.0145), (.0370, -.0135), (.0420, -.005), (.0435, .004), (.0420, .014), (.040, .022)], .0068, bevel=.0014)
    plate = slab([(.002, -.081 * l), (-.0495, -.0715 * l), (-.0515, -.0775 * l), (-.0005, -.0895 * l)], w + .002, bevel=.002)
    return [join(o + [guard], base + "_Grip"), join(pan, panel + "_Panels"), join(dots, "Black_Dots"), join([trig], "Metal_Trigger"), join([plate], "Metal_Plate")]


def screws(*at, w=.02, r=.0032): return [both(cyl((w, -f, z), (w + .0016, -f, z), r, seg=8)) for f, z in at]
def ribs(f0, f1, n, z0, z1, x, t=.0014, wide=.0026, lean=0): return [both(box((x, -(f0 + (f1 - f0) * k / (n - 1)), (z0 + z1) / 2), (t, wide, z1 - z0), (lean, 0, 0), 0)) for k in range(n)]
def rail(f0, f1, z, w=.018, n=None):
    n = n or max(3, int((f1 - f0) / .0125))
    return [box((0, -(f0 + f1) / 2, z), (w * .72, f1 - f0, .005), bevel=.0008)] + [box((0, -(f0 + (f1 - f0) * (k + .5) / n), z + .0042), (w, (f1 - f0) / n * .56, .0052), bevel=.0009) for k in range(n)]


def Pistol():
    reset(); sl = .053
    s = slab([(-.031, .0375), (-.0335, .046), (-.029, .069), (-.024, .0715), (.196, .0715), (.2035, .066), (.2050, .0375)], .0300, bevel=.0042)
    s = cut(s, box((.012, -.088, .067), (.018, .050, .018), bevel=0), *[box((sx * .0163, -.176, .0535), (.006, .036, .010), bevel=0) for sx in (1, -1)])
    frame = [slab([(-.034, .024), (-.036, .036), (.196, .036), (.1985, .031), (.194, .0205), (.112, .0185), (.100, .0150), (.030, .0150), (.0, .020)], .0268, bevel=.003)]
    frame += [box((0, -.128 - k * .015, .0185), (.0222, .0085, .006), bevel=.0012) for k in range(4)]
    ser = ribs(-.022, .010, 7, .042, .066, .0152, lean=12) + ribs(.156, .160, 2, .043, .064, .0152, lean=12)
    metal = [cyl((.004, -.063, .0640), (.004, -.113, .0640), .0085, seg=14), tubef(.198, .2145, .0092, sl, seg=18), tubef(.19, .2085, .0050, .0375, seg=10), slab([(-.022, .030), (-.024, .0335), (.006, .0340), (.010, .0305)], .0315, bevel=.001),
             both(cyl((.0132, -.052, .0275), (.0152, -.052, .0275), .0038, seg=10)), slab([(-.030, .040), (-.041, .050), (-.043, .058), (-.037, .060), (-.031, .052)], .0075, bevel=.0016), slab([(.016, .0305), (.044, .0305), (.046, .0335), (.016, .0340)], .0305, bevel=.0008)]
    sights = [slab([(-.024, .0705), (-.024, .0785), (-.013, .0785), (-.007, .0705)], .0205, bevel=.0012), slab([(.180, .0705), (.186, .0775), (.192, .0775), (.192, .0705)], .0046, bevel=.0006)]
    done("Pistol", grip(.0265) + [join([s], "Gunmetal_Slide"), join(frame + sights, "Black_Frame"), join(ser + [_bore(-.2145, sl, .0060), box((0, .0240, .0765), (.0052, .004, .006), bevel=0)], "Black_Cuts"), join(metal, "Metal_Parts"),
         join([_dots(.0245, .0755, .0062), _dots(.0245, .0755, -.0062), _dots(-.1830, .0752)], "Glow_Sights")], {"Gunmetal_Slide": speck(.10, 60)}, dist=.04)


def Silencer():
    """The long can on the end of an agent's pistol. Origin = where it's screwed on."""
    reset(); body = [tubef(0, .150, .0165, 0, seg=24, bevel=.003)] + [hoop(f, 0, .0162, .0016, a=24) for f in (.012, .018, .024, .132)]
    done("Silencer", [join(body, "Black_Can"), join([_bore(-.1502, 0, .0062)], "Rubber_Bore"), join([tubef(-.006, .002, .0105, 0, seg=16)], "Metal_Thread")], dist=.03)


def Silenced():
    """The pistol with that can already on it, and no shiny bits: it lives under an agent's coat."""
    global done; keep = done; got = []
    done = lambda name, parts, *a, **k: got.append(parts)
    Pistol(); gun = got.pop(); done = keep
    z = .053; can = [tubef(.206, .352, .0162, z, seg=24, bevel=.003)] + [hoop(f, z, .0160, .0015, a=24) for f in (.216, .222, .228, .336)]
    for o in gun:
        if o.name.startswith("Glow"): o.name = "White_Sights"
        if o.name.startswith("Metal_Parts"): o.name = "Gunmetal_Parts"
    done("Silenced", gun + [join(can, "Black_Can"), join([_bore(-.3523, z, .0060)], "Rubber_Bore")], dist=.04)


def Taser():
    """Yellow and black, two prongs in front, a cartridge with wires, and a light that says it's charged."""
    reset(); z = .050
    top = slab([(-.034, .024), (-.040, .046), (-.028, .070), (.020, .0775), (.116, .0720), (.134, .058), (.134, .032), (.118, .020), (.100, .0150), (.030, .0150), (.0, .020)], .0330, bevel=.0055, seg=3)
    top = cut(top, *[box((sx * .0180, -.052, .0475), (.008, .062, .018), bevel=0) for sx in (1, -1)])
    cart = [slab([(.130, .030), (.130, .070), (.166, .066), (.170, .060), (.170, .038), (.164, .031)], .0350, bevel=.0040)]
    face = [box((0, -.1705, z + s * .0100), (.0262, .0016, .0080), bevel=.001) for s in (1, -1)]
    prongs = [cyl((sx * .0095, -.166, z + .0245 * 0), (sx * .0095, -.186, z), .0021, .0012, 8) for sx in (1, -1)] + [box((sx * .0178, -.151, .061), (.0016, .018, .006), bevel=0) for sx in (1, -1)]
    strip = [box((sx * .0148, -.052, .0475), (.0016, .058, .014), bevel=0) for sx in (1, -1)]
    lines = [box((sx * .0167, -(.094 + k * .0105), .048), (.0014, .0050, .024), (-24, 0, 0), 0) for sx in (1, -1) for k in range(3)]
    sight = [slab([(-.020, .0700), (-.020, .0830), (-.012, .0830), (-.004, .0730)], .0180, bevel=.0010), slab([(.100, .0720), (.104, .0815), (.110, .0815), (.112, .0720)], .0050, bevel=.0006)]
    done("Taser", grip(.0280) + [join([top], "Yellow_Body"), join(cart + sight, "Black_Cartridge"), join(face, "Yellow_Doors"), join(prongs, "Metal_Prongs"), join(strip, "NeonBlue_Charge"), join(lines, "Black_Lines")], dist=.04)


def Revolver():
    """Gold, long in the barrel and with a straight handle that bends back ever so slightly."""
    reset(); z = .062; b = z + .008
    frame = [slab([(-.026, .018), (-.030, .050), (-.020, .088), (.012, .0945), (.112, .0945), (.112, .028), (.100, .0165), (.028, .0165)], .0245, bevel=.0045)]
    frame[0] = cut(frame[0], box((0, -.054, z - .006), (.06, .074, .058), bevel=0))
    barrel = [tubef(.106, .276, .0126, b, seg=22), slab([(.108, .050), (.108, .064), (.262, .064), (.268, .058), (.258, .047), (.2, .044)], .0165, bevel=.004), slab([(.108, .082), (.108, .0925), (.272, .0915), (.276, .082)], .0098, bevel=.0016), hoop(.276, b, .0112, .0028)]
    barrel[2] = cut(barrel[2], *[box((0, -(.128 + k * .030), .0838), (.03, .016, .0052), bevel=.0) for k in range(5)])
    drum = cyl((0, -.019, z - .006), (0, -.089, z - .006), .0282, seg=30, bevel=.003)
    drum = cut(drum, *[cyl((.0315 * math.sin(a), -.040, z - .006 + .0315 * math.cos(a)), (.0315 * math.sin(a), -.10, z - .006 + .0315 * math.cos(a)), .0068, seg=12) for a in [(k + .5) * math.pi / 3 for k in range(6)]])
    ch = [cyl((.0175 * math.sin(a), -.0885, z - .006 + .0175 * math.cos(a)), (.0175 * math.sin(a), -.0897, z - .006 + .0175 * math.cos(a)), .0064, seg=12) for a in [k * math.pi / 3 for k in range(6)]] + [_bore(-.2788, b, .0075)]
    caps = [cyl((.0175 * math.sin(a), -.0195, z - .006 + .0175 * math.cos(a)), (.0175 * math.sin(a), -.0172, z - .006 + .0175 * math.cos(a)), .0070, seg=12) for a in [k * math.pi / 3 for k in range(6)]]
    # The handle: straight down, with only a hint of a curve in it, and brass ends.
    bend = lambda t: -.0065 * t * t                      # how far it has gone back, 0 = top, 1 = bottom
    hs = [k / 8 for k in range(9)]
    wood = slab([(.0195 + bend(t), .022 - .108 * t) for t in hs] + [(-.0210 + bend(t), .022 - .108 * t) for t in reversed(hs)], .0275, bevel=.0065, seg=3)
    ends = [slab([(.0215 + bend(.98), -.084), (.0215 + bend(1), -.094), (-.0230 + bend(1), -.094), (-.0230 + bend(.98), -.084)], .0295, bevel=.003), slab([(.0215, .026), (.0215, .016), (-.0230, .016), (-.0230, .026)], .0285, bevel=.002)] + screws((-.003, -.030), w=.0133, r=.0055)
    guard = band([(.022, .020), (.0255, -.014), (.036, -.0265), (.064, -.0270), (.079, -.012), (.083, .022)], [(.026, .020), (.0295, -.0120), (.038, -.0222), (.0625, -.0225), (.0750, -.0098), (.0785, .022)], .0095)
    trig = slab([(.030, .022), (.0355, .012), (.0375, .002), (.0362, -.007), (.0325, -.0145), (.0370, -.0135), (.0420, -.005), (.0435, .004), (.0420, .014), (.040, .022)], .0068, bevel=.0014)
    ham = [slab([(-.020, .066), (-.027, .080), (-.035, .094), (-.049, .101), (-.049, .105), (-.036, .1035), (-.026, .096), (-.012, .088), (-.012, .066)], .0085, bevel=.0014), tubef(.110, .172, .0044, z - .021, seg=10), box((0, .038, .1015), (.013, .012, .004), (-20, 0, 0), .001)]
    sight = [slab([(.246, .0905), (.252, .1035), (.264, .1035), (.266, .0905)], .0042, bevel=.0006), slab([(-.012, .0935), (-.012, .1005), (.004, .1005), (.010, .0935)], .015, bevel=.001)]
    done("Revolver", [join(frame + barrel + [guard], "Gold_Frame"), join([drum] + [trig] + ham, "Metal_Cylinder"), join(ch, "Black_Holes"), join([wood], "Wood_Grip"), join(caps + ends, "Gold_Caps"), join(sight + screws((.012, .050), (.018, .026), w=.0118), "Gunmetal_Sights")], {"Wood_Grip": speck(.35, 45)}, dist=.04)


def Shotgun():
    reset(); z = .060
    rec = slab([(-.036, .026), (-.044, .052), (-.030, .078), (.0, .0845), (.128, .0845), (.134, .076), (.134, .026), (.110, .017), (.030, .017)], .0370, bevel=.0062, seg=3)
    rec = cut(rec, box((.018, -.072, .062), (.012, .062, .020), bevel=0))
    barrel = [tubef(.13, .487, .0138, z + .008, seg=20), hoop(.480, z + .008, .0130, .0030), tubef(.13, .455, .0118, z - .021, seg=18), cyl((0, -.452, z - .021), (0, -.470, z - .021), .0135, .0115, 18, .002), slab([(.425, .036), (.425, .079), (.440, .079), (.440, .036)], .030, bevel=.004)]
    rib = [box((0, -.307, z + .0262), (.0075, .35, .0028), bevel=.0006)] + [box((0, -(.150 + k * .036), z + .0225), (.005, .010, .006), bevel=0) for k in range(10)]
    pump = slab([(.186, .012), (.184, .030), (.188, .052), (.340, .052), (.350, .044), (.350, .024), (.338, .010), (.262, .006)], .0440, bevel=.0100, seg=3)
    pump = cut(pump, *[box((sx * .0235, -(.200 + k * .0165), .030), (.0052, .0068, .030), bevel=0) for sx in (1, -1) for k in range(9)])
    metal = [box((.0165, -.072, .062), (.004, .060, .0185), bevel=.001), box((.0215, -.092, .0600), (.012, .010, .0075), bevel=.002)] + [slab([(.044, .0165), (.050, .0130), (.112, .0150), (.112, .0185)], .020, bevel=.0015)]
    shells, caps = [], []
    shells += [cyl((-.0265, -(.022 + k * .0215), .036), (-.0265, -(.022 + k * .0215), .070), .0088, seg=14) for k in range(5)]
    caps += [cyl((-.0265, -(.022 + k * .0215), .028), (-.0265, -(.022 + k * .0215), .040), .0093, seg=14, bevel=.0008) for k in range(5)]
    hold = [box((-.0205, -.065, .048), (.006, .112, .034), bevel=.002)]
    done("Shotgun", grip(.028, "Wood", "Black") + [join(barrel, "Gunmetal_Barrel"), join([rec] + rib + hold, "Black_Body"), join(metal + screws((.012, .032), (.105, .032), w=.018), "Metal_Parts"), join([pump], "Wood_Pump"), join([_bore(-.4872, z + .008, .0108)], "Rubber_Bore"),
         join(shells, "Red_Shells"), join(caps + [ball((0, -.474, z + .0275), .0038, sub=2)], "Gold_Caps")], {"Wood_Pump": speck(.35, 40), "Wood_Panels": speck(.35, 40)}, dist=.05)


def Sniper():
    reset(); z = .056; s = z + .064  # the middle of the scope: Player/Scope.cs puts its picture there
    # One long stock with a hole for the thumb, a cheek rest that's up, and a padded end.
    stock = slab([(-.030, .024), (-.040, .036), (-.075, .034), (-.112, .016), (-.122, -.008), (-.150, -.018), (-.262, -.050), (-.270, -.060), (-.285, -.060), (-.288, .046), (-.215, .056), (-.110, .062), (-.040, .068), (.150, .070), (.330, .066), (.372, .058), (.374, .036), (.330, .030), (.215, .022), (.110, .022)], .0360, bevel=.0070, seg=3)
    stock = cut(stock, slab([(-.150, .012), (-.140, .036), (-.232, .034), (-.246, -.026)], .08, bevel=0), *[slab([(.232 + k * .036, .040), (.238 + k * .036, .050), (.258 + k * .036, .050), (.252 + k * .036, .040)], .0045, sx * .0185, 0) for sx in (1, -1) for k in range(3)])
    cheek = [slab([(-.130, .058), (-.134, .074), (-.200, .074), (-.206, .056)], .030, bevel=.007, seg=3)]
    pad = [slab([(-.284, -.063), (-.300, -.060), (-.302, .046), (-.286, .049)], .037, bevel=.006)]
    act = [tubef(-.050, .150, .0165, z + .010, seg=20), slab([(.02, .062), (.02, .078), (.20, .078), (.215, .062)], .026, bevel=.004)]
    barrel = [tubef(.15, .42, .0128, z, seg=20), tubef(.42, .815, .0098, z, r2=.0088, seg=18)]
    flute = [cyl((.0112 * math.cos(a), -.195, z + .0112 * math.sin(a)), (.0112 * math.cos(a), -.375, z + .0112 * math.sin(a)), .0022, seg=6) for a in [k * math.pi / 3 + .5 for k in range(6)]]
    bolt = [tube([(-.014, -.010, z + .012), (-.040, .000, z + .006), (-.052, .006, z - .010)], [.0045, .0042, .0042], 8), ball((-.055, .008, z - .015), .0088, sub=2), box((-.0155, -.075, z + .014), (.004, .052, .013), bevel=.001)]
    brake = tubef(.800, .872, .0158, z, seg=20, bevel=.003); brake = cut(brake, *[box((0, -(.818 + k * .017), z), (.05, .0085, .0125), bevel=0) for k in range(3)])
    mag = [slab([(.098, .030), (.092, -.030), (.142, -.034), (.150, .030)], .0245, bevel=.004)]
    legs = [both(tube([(.013, -.352, z - .022), (.019, -.250, z - .036), (.021, -.190, z - .038)], [.0050, .0044, .0058], 8)), box((0, -.355, z - .022), (.034, .020, .012), bevel=.003)]
    # A fat eyepiece: you have to be able to find it with your eye.
    scope = [cyl((0, .000, s), (0, -.200, s), .0165, seg=22), cyl((0, -.165, s), (0, -.205, s), .0165, .0270, 22), cyl((0, -.204, s), (0, -.268, s), .0270, seg=26, bevel=.002), ring((0, -.268, s), .0252, .0028, (90, 0, 0), 26, 6),
             cyl((0, .012, s), (0, -.022, s), .0325, .0165, 24), cyl((0, .010, s), (0, .056, s), .0325, seg=28, bevel=.002), ring((0, .056, s), .0312, .0030, (90, 0, 0), 28, 8)] + [hoop(-f, s, .0326, .0018, a=28) for f in (.020, .028, .036, .044)]
    knobs = [cyl((0, -.085, s), (0, -.085, s + .030), .0112, seg=16, bevel=.001), cyl((0, -.085, s), (.031, -.085, s), .0112, seg=16, bevel=.001), cyl((0, -.085, s), (-.026, -.085, s), .0095, seg=16, bevel=.001)] + [ring((0, -.085, s + h), .0112, .0011, a=16, b=5) for h in (.022, .026)]
    mounts = [box((0, y, z + .036), (.018, .020, .030), bevel=.002) for y in (-.045, -.150)] + [ring((0, y, s), .0175, .0036, (90, 0, 0), 22, 6) for y in (-.045, -.150)]
    done("Sniper", grip(.0265, base="Camo") + [join([stock] + cheek, "Camo_Stock"), join(barrel + bolt, "Metal_Barrel"), join(act + mag + legs + rail(.02, .19, .0795), "Gunmetal_Action"), join([brake] + scope + knobs + pad, "Black_Scope"), join(flute + [_bore(-.8722, z, .0070)], "Rubber_Flutes"), join(mounts, "Metal_Mounts"),
         join([ball((0, -.2655, s), (.0245, .005, .0245), sub=3)], "Lens_Front")], dist=.06)


def Rifle():
    """A battered wood-and-steel rifle with a banana of a magazine."""
    reset(); z = .056
    rec = slab([(-.052, .026), (-.056, .050), (-.050, .064), (.150, .064), (.156, .050), (.156, .028), (.146, .018), (.030, .018), (.0, .022)], .0300, bevel=.0032)
    rec = cut(rec, box((-.0145, -.070, .056), (.006, .052, .011), bevel=0))
    cover = [slab([(-.052, .062), (-.044, .078), (-.030, .083), (.112, .083), (.118, .062)], .0270, bevel=.0080, seg=3)] + [box((0, -f, .0815), (.022, .0035, .006), bevel=.0012) for f in (-.018, .002, .022, .042)]
    lower = slab([(.160, .028), (.160, .054), (.314, .052), (.320, .044), (.318, .030), (.300, .025)], .0350, bevel=.0080, seg=3)
    upper = slab([(.168, .060), (.170, .080), (.296, .078), (.302, .060)], .0290, bevel=.0090, seg=3)
    lower = cut(lower, *[box((sx * .0190, -(.200 + k * .034), .0400), (.005, .022, .0052), bevel=0) for sx in (1, -1) for k in range(3)])
    butt = slab([(-.050, .030), (-.050, .060), (-.120, .054), (-.262, .046), (-.270, -.052), (-.250, -.054), (-.130, .006)], .0300, bevel=.0075, seg=3)
    steel = [tubef(.150, .560, .0082, z, seg=16), tubef(.300, .430, .0072, z + .020, seg=14), slab([(.300, .036), (.300, .086), (.314, .086), (.318, .036)], .030, bevel=.004), slab([(.418, .046), (.414, .070), (.420, .084), (.436, .084), (.440, .062), (.440, .046)], .018, bevel=.003),
             slab([(.510, .046), (.510, .070), (.514, .098), (.522, .098), (.530, .070), (.530, .046)], .0145, bevel=.002), hoop(.518, .098, .0085, .0020), tubef(.555, .612, .0112, z, seg=16, bevel=.002), cyl((0, -.345, z - .014), (0, -.548, z - .014), .0026, seg=8), slab([(-.270, -.056), (-.2755, -.054), (-.2675, .049), (-.262, .049)], .031, bevel=.002)]
    steel[6] = cut(steel[6], *[box((0, -(.572 + k * .014), z), (.04, .007, .009), bevel=0) for k in range(3)])
    # A curved magazine with ribs
    cx, cz, R0, R1 = .372, .062, .232, .292
    arc = lambda R, a: (cx - R * math.cos(math.radians(a)) + .0, cz - R * math.sin(math.radians(a)))
    mag = slab([arc(R0, a) for a in (8, 16, 24, 32, 40, 47)] + [arc(R1, a) for a in (46, 40, 32, 24, 16, 8)], .0230, bevel=.0030)
    mr = [slab([arc(R0 - .001, a), arc(R0 - .001, a + 1.4), arc(R1 + .001, a + 1.4), arc(R1 + .001, a)], .0250, bevel=.0008) for a in (18, 23, 28, 33, 38)]
    metal = [box((-.0150, -.070, .056), (.003, .050, .010), bevel=.0008), box((-.0235, -.088, .058), (.022, .0075, .0075), bevel=.0025), slab([(-.012, .036), (-.014, .044), (.092, .040), (.092, .034)], .0025, -.0165, .0006), slab([(-.030, .082), (-.026, .092), (-.014, .092), (.012, .084)], .0160, bevel=.0015)]
    done("Rifle", grip(.027, "Wood") + [join([rec] + cover + [mag] + mr, "Gunmetal_Body"), join([lower, upper, butt], "Wood_Stock"), join(steel, "Iron_Barrel"), join(metal + screws((-.030, .036), (.018, .030), (.130, .034), w=.0145), "Metal_Parts"), join([_bore(-.6122, z, .0060)], "Rubber_Bore")],
         {"Wood_Stock": speck(.35, 35), "Wood_Panels": speck(.35, 40)}, dist=.05)


def Smg():
    reset(); z = .052
    rec = slab([(-.040, .024), (-.046, .046), (-.036, .074), (.168, .074), (.186, .066), (.190, .040), (.176, .024), (.128, .018), (.030, .018)], .0330, bevel=.0058, seg=3)
    rec = cut(rec, box((.0165, -.082, .056), (.007, .050, .015), bevel=0))
    well = slab([(.090, .024), (.086, -.010), (.128, -.016), (.134, .024)], .0270, bevel=.0040)
    mag = [slab([(.092, -.006), (.087, -.060), (.092, -.128), (.128, -.132), (.122, -.066), (.127, -.010)], .0205, bevel=.0030)] + [box((sx * .0104, -.108, -.040 - k * .014), (.0012, .024, .004), (8, 0, 0), 0) for sx in (1, -1) for k in range(6)]
    fore = slab([(.158, .038), (.158, .000), (.164, -.030), (.160, -.052), (.186, -.054), (.192, -.030), (.188, .000), (.198, .038)], .0240, bevel=.0085, seg=3)
    shroud = tubef(.184, .300, .0205, z, seg=22, bevel=.003)
    shroud = cut(shroud, *[cyl((-.05 * c, -(.206 + k * .026), z - .05 * s2), (.05 * c, -(.206 + k * .026), z + .05 * s2), .0068, seg=12) for k in range(4) for c, s2 in ((1, 0), (0, 1))])
    metal = [tubef(.18, .336, .0088, z, seg=16), tubef(.318, .340, .0112, z, seg=16, bevel=.0015), box((.0150, -.082, .056), (.003, .049, .0145), bevel=.0008), box((-.0220, -.120, .064), (.016, .010, .008), bevel=.002)]
    wire = [both(tube([(.0165, .030, .050), (.0165, .080, .050), (.0165, .200, .036)], [.0042, .0042, .0042], 8)), slab([(-.196, .054), (-.208, .054), (-.216, -.050), (-.204, -.050)], .0380, bevel=.005)]
    dot = [box((0, -.052, .0885), (.026, .040, .014), bevel=.002), ring((0, -.072, .107), .0165, .0034, (90, 0, 0), 22, 6), ring((0, -.034, .107), .0165, .0034, (90, 0, 0), 22, 6), cyl((0, -.034, .1065), (0, -.072, .1065), .0185, seg=22)]
    dot[3] = cut(dot[3], cyl((0, 0, .1065), (0, -.11, .1065), .0160, seg=22))
    done("Smg", grip(.026) + [join([rec, well], "Gunmetal_Body"), join(mag + rail(-.02, .165, .0755), "Black_Mag"), join([fore] + [wire[1]], "Rubber_Fore"), join([shroud] + dot, "Black_Shroud"), join(metal + wire[0:1] + screws((-.020, .036), (.060, .032), w=.0160), "Metal_Parts"), join([_bore(-.3402, z, .0060)], "Rubber_Bore"),
         join([ball((0, -.070, .1065), (.0155, .0012, .0155), sub=2)], "Lens_Dot")], dist=.05)


def Crossbow():
    reset(); z = .062
    tiller = slab([(-.044, .024), (-.050, .050), (-.040, .060), (.330, .058), (.352, .052), (.350, .034), (.300, .026), (.150, .020), (.030, .018)], .0300, bevel=.0060, seg=3)
    butt = slab([(-.040, .030), (-.040, .058), (-.200, .054), (-.212, -.036), (-.196, -.040), (-.110, .012)], .0270, bevel=.0070, seg=3)
    limbs = [both(tube([(.010, -.334, .046), (.070, -.336, .046), (.140, -.308, .046), (.200, -.250, .046)], [.0100, .0095, .0072, .0050], 10)), slab([(.316, .028), (.316, .064), (.352, .064), (.362, .046), (.352, .028)], .050, bevel=.005)]
    wheels = [both(cyl((.202, -.246, .038), (.202, -.246, .054), .0150, seg=16, bevel=.002))]
    string = [both(tube([(.202, -.234, .0465), (.100, -.128, .060), (.004, -.050, .0635)], [.0016] * 3, 6))]
    bolt = [cyl((0, -.052, z + .004), (0, -.392, z + .004), .0042, seg=10)]; tip = [cyl((0, -.388, z + .004), (0, -.420, z + .004), .0078, .0006, 8)]
    fins = [slab([(.060, .066), (.066, .083), (.096, .083), (.112, .066)], .0016, bevel=0)] + [both(box((.010, -.086, z + .004), (.016, .040, .0014), (0, 0, 0), 0))]
    track = [both(slab([(.050, .057), (.050, .0625), (.330, .0600), (.330, .055)], .0060, .0092, .0008)), slab([(.028, .056), (.030, .074), (.046, .076), (.052, .056)], .0170, bevel=.003), band([(.352, .052), (.352, .030), (.362, .012), (.396, .012), (.402, .030), (.392, .050)], [(.358, .046), (.358, .032), (.366, .018), (.391, .018), (.396, .031), (.387, .045)], .020)]
    scope = [box((0, -.012, .078), (.014, .05, .012), bevel=.002), tubef(-.022, .060, .0118, .096, seg=18, bevel=.0015), hoop(.060, .096, .0125, .0030), hoop(-.022, .096, .0125, .0030)]
    done("Crossbow", grip(.027, "Wood") + [join([tiller, butt], "Wood_Stock"), join(limbs + wheels, "Black_Limbs"), join(string, "White_String"), join(bolt, "Wood_Bolt"), join(tip + track + screws((.0, .040), (.120, .040), (.250, .042), w=.0145), "Metal_Track"), join(fins, "Red_Fins"), join(scope, "Gunmetal_Sight"), join([cyl((0, -.0602, .096), (0, -.0612, .096), .0105, seg=16)], "Glow_Lens")],
         {"Wood_Stock": speck(.35, 35), "Wood_Panels": speck(.35, 40)}, dist=.05)


def Minigun():
    reset(); z = .062; n = 6; c = lambda r, o=0: [(r * math.cos((k + o) * 2 * math.pi / n), z + r * math.sin((k + o) * 2 * math.pi / n)) for k in range(n)]
    plate = lambda f, r, t: cut(cyl((0, -f, z), (0, -f - t, z), r, seg=26, bevel=.002), *[cyl((x, -f + .02, y), (x, -f - t - .02, y), .0066, seg=8) for x, y in c(.040 if r > .045 else .0385, .5)])
    spin = join([cyl((x, -.22, y), (x, -.650, y), .0094, .0086, seg=12) for x, y in c(.027)] + [cyl((x, -.628, y), (x, -.655, y), .0112, seg=12, bevel=.001) for x, y in c(.027)] + [plate(.290, .046, .014), plate(.430, .046, .012), plate(.590, .044, .016)] + [cyl((0, -.22, z), (0, -.60, z), .010, seg=10)], "Metal_Spin"); pivot(spin, (0, -.4, z))
    holes = [cyl((x, -.6555, y), (x, -.6562, y), .0062, seg=10) for x, y in c(.027)]
    body = [cyl((0, -.112, z), (0, -.242, z), .055, seg=28, bevel=.007), cyl((0, -.060, z), (0, -.114, z), .036, .052, 24, .004), slab([(-.040, .024), (-.044, .060), (-.020, .092), (.070, .092), (.070, .024), (.03, .018)], .046, bevel=.010, seg=3)]
    fins = [hoop(f, z, .0545, .0036, a=30) for f in (.126, .140, .154, .168, .182)] + [cyl((0, .010, z + .004), (0, .056, z + .004), .024, seg=20, bevel=.005), box((0, -.150, z + .056), (.030, .10, .010), bevel=.003)]
    top = [tube([(0, -.106, z + .058), (0, -.108, z + .098), (0, -.150, z + .108), (0, -.196, z + .098), (0, -.198, z + .058)], [.0092] * 5, 12)]
    drum = [cyl((-.056, -.165, z - .040), (-.150, -.165, z - .066), .062, seg=30, bevel=.008)] + [box((-.056, -.165, z - .006), (.050, .066, .046), (0, 18, 0), .008)]
    lid = [ring((-.1505, -.165, z - .0662), .042, .0050, (0, 90 - 17, 0), 26, 6), ring((-.104, -.165, z - .053), .0628, .0042, (0, 90 - 17, 0), 30, 6), cyl((-.150, -.165, z - .066), (-.158, -.165, z - .068), .014, seg=14, bevel=.002)]
    belt = [cyl((-.040 - k * .0088, -.140, z + .058 - k * k * .0019), (-.040 - k * .0088, -.186, z + .058 - k * k * .0019), .0042, seg=8) for k in range(9)]
    links = [box((-.040 - k * .0088, -.160, z + .055 - k * k * .0019), (.0080, .012, .006), (0, -k * 11, 0), .001) for k in range(9)]
    done("Minigun", grip(.028) + [spin, join(holes, "Black_SpinHoles"), join(body, "Gunmetal_Body"), join(top + fins, "Black_Top"), join(drum, "Olive_AmmoDrum"), join(lid, "Yellow_Rings"), join(belt, "Gold_Belt"), join(links + screws((-.02, .040), (.045, .040), (.045, .076), w=.0225, r=.0045), "Metal_Links")], dist=.07)


def Launcher():
    """Rocket launcher: the tube lies on your shoulder, above your wrist. The rocket peeks out."""
    reset(); z = .128
    tubes = [cyl((0, .20, z), (0, -.36, z), .0445, seg=30), cyl((0, -.35, z), (0, -.43, z), .0445, .066, 30), cyl((0, .19, z), (0, .275, z), .0445, .068, 30), hoop(.430, z, .0655, .0036, a=30), hoop(-.275, z, .0675, .0036, a=30)]
    heat = [cyl((0, .100, z), (0, -.090, z), .0500, seg=30, bevel=.005)]
    slats = [box((.0497 * math.cos(a), -.005, z + .0497 * math.sin(a)), (.0060, .165, .0075), (0, -math.degrees(a), 0), .0018) for a in [k * math.pi / 8 for k in range(16)]]
    black = [slab([(-.030, .024), (-.034, .082), (.110, .086), (.106, .040), (.070, .020), (.03, .018)], .030, bevel=.006), cyl((0, -.4295, z), (0, -.4310, z), .055, seg=26), cyl((0, .2745, z), (0, .2760, z), .057, seg=26), slab([(.186, .088), (.190, .066), (.236, .066), (.240, .088)], .028, bevel=.004)]
    fore = [slab([(.194, .070), (.196, .040), (.190, .012), (.192, -.030), (.224, -.034), (.226, .010), (.232, .040), (.232, .070)], .028, bevel=.010, seg=3)]
    pad = [slab([(-.090, .066), (-.094, .086), (-.186, .086), (-.190, .066), (-.150, .058), (-.120, .058)], .050, bevel=.007)]
    sight = [box((-.058, -.06, z + .040), (.026, .092, .040), bevel=.005), box((-.046, -.06, z + .020), (.022, .034, .022), bevel=.003), cyl((-.058, -.10, z + .040), (-.058, -.116, z + .040), .0165, seg=18, bevel=.001), slab([(.262, z + .044), (.266, z + .092), (.274, z + .092), (.282, z + .044)], .005, bevel=.0006), ring((0, -.270, z + .092), .012, .0024, (90, 0, 0), 18, 6)]
    rings = [hoop(f, z, .0458, .0042, a=30) for f in (.315, .130, -.145)]
    rocket = [lathe([(.0, .0), (.032, .0), (.037, .018), (.034, .040), (.024, .066), (.010, .092), (.0, .100)], 22)]
    for v in rocket[0].data.vertices: v.co = V((v.co.x, -.415 - v.co.z, z + v.co.y))
    bmr = bmesh.new(); bmr.from_mesh(rocket[0].data); bmesh.ops.recalc_face_normals(bmr, faces=bmr.faces); bmr.to_mesh(rocket[0].data); bmr.free()
    marks = [both(box((.0440, -.225, z + .002), (.003, .060, .026), bevel=.001)), hoop(.446, z, .0372, .0030, a=22)]
    wires = [tube([(.030, -.030, .080), (.050, -.070, .090), (.047, -.150, .100), (.040, -.200, .088)], [.0030] * 4, 6)]
    done("Launcher", grip(.028) + [join(tubes, "Olive_Tube"), join(heat + slats, "Wood_Shield"), join(black + sight, "Black_Parts"), join(fore + pad, "Rubber_Fore"), join(rings, "Yellow_Rings"), join(rocket, "Red_Rocket"), join(marks, "White_Marks"), join(wires + screws((-.015, .050), (.080, .056), w=.0145, r=.0042), "Metal_Wire"), join([ball((-.058, -.1160, z + .040), (.0135, .003, .0135), sub=2)], "Glow_Lens")], {"Wood_Shield": speck(.35, 35)}, dist=.07)


# ------------------------------------------------------------------ things you swing: up along +Z, edge towards -Y
def blade(pts, thick, edge):
    """A blade: pts = (forward, up) outline of the flat; edge = how much thinner it gets towards the front."""
    o = slab(pts, thick, bevel=0)
    lo = min(-v.co.y for v in o.data.vertices); hi = max(-v.co.y for v in o.data.vertices)
    for v in o.data.vertices:
        k = (-v.co.y - lo) / max(1e-5, hi - lo)
        v.co.x *= 1 - edge * step(.35, 1.0, k)
    return o


def Knife():
    """The knife of the roadman bundle: a long kitchen-drawer thing with a black handle and teeth on its back."""
    reset()
    flat_ = [(.017, .070), (.0205, .100), (.0215, .150), (.0195, .195), (.012, .238), (-.004, .272), (-.0085, .270), (-.0105, .236)]
    teeth = []
    for k in range(6): teeth += [(-.0105, .224 - k * .012), (-.0068, .218 - k * .012)]
    b = blade(flat_ + teeth + [(-.0115, .146), (-.0115, .070)], .0042, .75)
    hole = cyl((.02, .001, .128), (-.02, .001, .128), .0036, seg=12); b = cut(b, hole)
    groove = [both(box((.0021, -.002, .180), (.0006, .0045, .075), bevel=0))]
    guard = slab([(.030, .062), (.030, .070), (-.0225, .070), (-.0225, .062)], .0170, bevel=.0026)
    h = slab([(.0170, .064), (.0145, .044), (.0175, .026), (.0140, .008), (.0170, -.012), (.0135, -.030), (.0175, -.052), (.0120, -.066), (-.0150, -.066), (-.0185, -.040), (-.0165, .0), (-.0180, .036), (-.0165, .064)], .0215, bevel=.0070, seg=3)
    cap = [slab([(.0130, -.064), (.0090, -.078), (-.0120, -.078), (-.0165, -.064)], .0190, bevel=.003)]
    loop = [ring((0, -.002, -.086), .0085, .0018, (90, 0, 0), 14, 5)]
    done("Knife", [join([b], "Metal_Blade"), join(groove, "Gunmetal_Groove"), join([h], "Rubber_Handle"), join([guard] + cap + loop, "Black_Guard"), join( [both(cyl((.0098, .001, h_), (.0128, .001, h_), .0030, seg=10)) for h_ in (.040, -.002, -.044)], "Metal_Rivets")], {"Metal_Blade": speck(.10, 40)}, dist=.03)


def Bat():
    """A wooden bat with a few nails through it."""
    reset()
    o = lathe([(.0, -.125), (.020, -.125), (.0225, -.118), (.0215, -.108), (.0140, -.098), (.0128, -.06), (.0135, .06), (.0170, .20), (.0245, .36), (.0315, .50), (.0335, .60), (.0320, .68), (.0240, .712), (.0, .722)], 26)
    rng = random.Random(4); nails, heads = [], []
    for k in range(9):
        a = rng.uniform(0, 6.28); h = .46 + k * .026; d = V((math.cos(a), math.sin(a), rng.uniform(-.2, .2)))
        c = V((0, 0, h)); nails.append(cyl(c - d * .036, c + d * .062, .0026, .0012, 7)); heads.append(cyl(c - d * .040, c - d * .036, .0064, seg=9))
    wrap = [ring((0, 0, -.092 + k * .0088), .0140, .0040, (4, 0, 0), 14, 6) for k in range(17)]
    done("Bat", [join([o], "Wood_Bat"), join(nails + heads, "Iron_Nails"), join(wrap, "Rubber_Wrap"), join([ring((0, 0, .43), .0298, .0022, a=22, b=6), ring((0, 0, .40), .0278, .0022, a=22, b=6)], "Red_Rings")], {"Wood_Bat": speck(.4, 22)}, dist=.05)


def Katana():
    reset(); L = .95; n = 16
    bend = lambda t: -.055 * t * t
    front = [(.0135 + bend(k / n) * 1 - .0010 * k / n, .095 + (L - .095 - .030) * k / n) for k in range(n + 1)]
    back = [(-.0125 + bend(k / n) + .0025 * k / n, .095 + (L - .095) * k / n) for k in range(n, -1, -1)]
    b = blade(front + back, .0062, 0)
    # The edge: thin in front, whatever the curve does.
    for v in b.data.vertices:
        t = max(0, min(1, (v.co.z - .095) / (L - .125)))
        if -v.co.y - bend(t) > 0: v.co.x *= .12
    wave = [both(slab([(.0060 + bend(k / n) + .0022 * math.sin(k * 1.9), .11 + .80 * k / n) for k in range(n)] + [(.0040 + bend(k / n) + .0022 * math.sin(k * 1.9), .11 + .80 * k / n) for k in range(n - 1, -1, -1)], .0007, .0026, 0))]
    guard = cyl((0, 0, .078), (0, 0, .085), .036, seg=26, bevel=.002); guard = cut(guard, *[cyl((.022 * math.cos(a), .022 * math.sin(a), .06), (.022 * math.cos(a), .022 * math.sin(a), .10), .0062, seg=12) for a in [k * math.pi / 2 + .785 for k in range(4)]])
    h = slab([(.0165, .078), (.0150, -.02), (.0160, -.135), (-.0160, -.135), (-.0150, -.02), (-.0165, .078)], .0215, bevel=.0075, seg=3)
    wrap = [box((sx * .0105, 0, .062 - k * .0205), (.0030, .040, .0062), (s2 * 38, 0, 0), .0012) for sx in (1, -1) for s2 in (1, -1) for k in range(10)]
    cap = [slab([(.0175, -.128), (.0165, -.146), (-.0165, -.146), (-.0175, -.128)], .0235, bevel=.005), box((0, 0, .090), (.0095, .034, .014), bevel=.002)]
    done("Katana", [join([b], "Metal_Blade"), join(wave, "White_Edge"), join([guard], "Gunmetal_Guard"), join([h], "White_Handle"), join(wrap, "Black_Wrap"), join(cap, "Gold_Cap")], dist=.04)


GUNS = [Pistol, Silencer, Silenced, Taser, Revolver, Shotgun, Sniper, Rifle, Smg, Crossbow, Minigun, Launcher, Knife, Bat, Katana]
if __name__ == "__main__":
    for g in GUNS:
        if len(sys.argv) < 2 or g.__name__ in sys.argv[1:]: g()

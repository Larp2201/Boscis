"""Builds the stranger weapons. Run: python3 tools/blender/make_gadgets.py [Name ...]   (pip install bpy)

The same rules as make_guns.py: origin = in the palm, barrels towards -Y, things you swing stick up along +Z with the edge towards -Y.
How far they reach: Core/Combat.cs. Where the barrel ends: Player/Tools.cs (Muzzle).
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_guns import *


def at_f(f, z, r, x=0.0, t=.004, seg=16): return cyl((x, -f, z), (x, -f - t, z), r, seg=seg)
def foregrip(f, z, l=.085, w=.026): return slab([(f - .015, z), (f + .017, z), (f + .012, z - l), (f - .020, z - l)], w, bevel=.006)


def Vape():
    """A small box you put to your mouth. No name on it."""
    reset()
    body = slab([(.0125, -.055), (.0125, .046), (-.0125, .046), (-.0125, -.055)], .034, bevel=.0065, seg=3)
    band_ = box((0, 0, .0475), (.030, .021, .004), bevel=.001)
    neck = lathe([(0, .048), (.0085, .048), (.0085, .054), (.0060, .058), (.0056, .078), (.0072, .083), (.0068, .087), (.0030, .087), (.0030, .080), (0, .080)], 14)
    side = [both(box((.0172, 0, -.004), (.0012, .010, .074), bevel=.0004))]
    led = [box((0, -.0128, -.040 + k * .007), (.012, .0012, .0032), bevel=.0003) for k in range(4)]
    but = [cyl((0, -.0120, .022), (0, -.0145, .022), .0062, seg=14, bevel=.0008)]
    done("Vape", [join([body], "Paint_Body"), join([band_] + but, "Metal_Band"), join([neck], "Black_Mouth"), join(side, "NeonPurple_Side"), join(led, "NeonBlue_Light")], dist=.01)


def Chainsaw():
    """An orange saw: hold it like a gun, the blade goes forward."""
    reset(); z = .02
    body = [slab([(-.075, -.055), (-.080, .030), (-.060, .072), (.090, .080), (.135, .055), (.135, -.045), (.110, -.062)], .088, x=0, bevel=.012, seg=3)]
    body = [cut(body[0], box((0, .012, .005), (.12, .075, .075), bevel=.012))]
    vents = [both(box((.0445, -.095 + k * -.0085, .022), (.003, .0042, .045), bevel=.0008)) for k in range(4)]
    bar0 = [(.13, -.022), (.13, .046), (.50, .040), (.535, .028), (.548, .010), (.535, -.008), (.50, -.018)]
    bar = slab(bar0, .008, bevel=.002)
    teeth, links = [], []
    path = [(.14 + .36 * k / 17, .048 - .0055 * k / 17, 0) for k in range(18)] + [(.505 + .046 * math.sin(a), .011 + .036 * math.cos(a), -math.degrees(a)) for a in [math.pi * k / 7 for k in range(1, 7)]] + [(.50 - .36 * k / 17, -.026 - .003 * k / 17, 180) for k in range(18)]
    for i, (f, zz, a) in enumerate(path):
        links.append(box((0, -f, zz), (.010, .019, .010), (a, 0, 0), .0015, 1))
        if i % 2 == 0:
            r = math.radians(-a); d = V((0, -math.sin(r), math.cos(r)))
            teeth.append(box(V((0, -f, zz)) + d * .0085, (.0075, .008, .010), (a + 22, 0, 0), .001, 1))
    front = [tube([(-.055, -.062, .055), (-.062, -.070, .115), (-.030, -.075, .150), (.030, -.075, .150), (.062, -.070, .115), (.055, -.062, .055)], [.0095] * 6, 10)]
    guard = [slab([(.105, .085), (.118, .165), (.126, .165), (.120, .080)], .115, bevel=.003)]
    pull = [cyl((-.044, -.045, .025), (-.054, -.045, .025), .026, seg=20, bevel=.003), box((-.060, -.045, .050), (.010, .030, .012), bevel=.003)]
    cap = [cyl((.02, -.03, .076), (.02, -.03, .092), .016, seg=14, bevel=.002)]
    pipe = [cyl((.044, -.108, -.028), (.058, -.108, -.028), .010, seg=12)]
    done("Chainsaw", [join(body, "Orange_Body"), join(vents + front + pull, "Black_Bits"), join(guard, "Black_Guard"), join([bar], "Metal_Bar"), join(links, "Gunmetal_Chain"), join(teeth, "Metal_Teeth"), join(cap + pipe, "Gunmetal_Cap")] + grip(.028, "Rubber", "Black"), dist=.04)


def Flamer():
    """Two tanks, a hose and a nozzle that never quite goes out."""
    reset(); z = .062
    tube_ = [tubef(-.03, .36, .017, z, bevel=.002), tubef(.36, .43, .021, z, r2=.027, seg=20)]
    tube_[1] = cut(tube_[1], tubef(.40, .44, .017, z, r2=.022))
    shroud = [tubef(.16, .345, .0255, z, seg=20)]; shroud = [cut(shroud[0], *[cyl((.05 * math.cos(a), -.19 - k * .042, z + .05 * math.sin(a)), (-.05 * math.cos(a), -.19 - k * .042, z - .05 * math.sin(a)), .0075, seg=8) for k in range(4) for a in (0, 1.05, 2.1)])]
    out = []
    for sx in (1, -1):
        out.append(cyl((sx * .034, .10, z), (sx * .034, -.045, z), .031, seg=22, bevel=.010))
        out.append(cyl((sx * .034, -.045, z), (sx * .034, -.060, z), .009, seg=12))
    bands = [ring((sx * .034, y, z), .0315, .0022, (90, 0, 0), 22, 6) for sx in (1, -1) for y in (.07, -.015)]
    hose = [tube([(.034, -.058, z), (.045, -.095, z + .012), (.030, -.140, z - .012), (.012, -.175, z - .012)], [.0062] * 4, 10)]
    pilot = [tubef(.30, .445, .0055, z - .034), box((0, -.355, z - .022), (.007, .012, .022), bevel=.001)]
    glow = [ball((0, -.449, z - .032), (.0075, .013, .0085), sub=2)]
    dial = [cyl((0, -.06, z + .015), (0, -.06, z + .030), .015, seg=18, bevel=.002)]
    needle = [box((0, -.06, z + .0315), (.0020, .018, .0015), (0, 0, 35), 0)]
    done("Flamer", grip(.028) + [foregrip_join(.215, .040), join(tube_, "Gunmetal_Barrel"), join(shroud, "Metal_Shroud"), join(out, "RoyalRed_Tanks"), join(bands + pilot + dial, "OldGold_Bands"), join(hose, "Rubber_Hose"), join(glow, "FlameCore_Pilot"), join(needle, "White_Needle")], dist=.04)


def foregrip_join(f, z): return join([foregrip(f, z)], "Black_Fore")


def FreezeGun():
    """Cold, blue and full of something that shouldn't leak."""
    reset(); z = .060
    body = [slab([(-.055, .026), (-.062, .060), (-.040, .090), (.10, .094), (.150, .078), (.150, .040), (.110, .024)], .046, bevel=.010, seg=3)]
    body = [cut(body[0], box((0, -.055, .066), (.10, .088, .032), bevel=.012))]
    tank = [cyl((0, -.010, .066), (0, -.100, .066), .0165, seg=20, bevel=.007)]
    rings_ = [tubef(.150 + k * .036, .160 + k * .036, .028 - k * .0042, z, seg=22, bevel=.0025) for k in range(4)]
    bar = [tubef(.14, .275, .0105, z, seg=14)]
    tip = [ball((0, -.286, z), (.0135, .0135, .0135), sub=2)]
    ice = [cone((x, -f, zz), (x * 1.6, -f - .008, zz - l), .0052, 0, 6) for x, f, zz, l in ((.012, .165, .035, .030), (-.010, .176, .036, .022), (.004, .205, .038, .026), (-.013, .150, .035, .036), (.010, .238, .044, .016))]
    fins = [both(slab([(-.050, .070), (-.085, .108), (-.072, .110), (-.020, .088)], .003, x=.016, bevel=.001))]
    knob = [cyl((0, -.05, .094), (0, -.05, .104), .011, seg=16, bevel=.002)]
    done("FreezeGun", grip(.028, "PaintBlue", "White") + [join(body, "White_Body"), join(tank, "NeonBlue_Tank"), join(rings_, "Metal_Rings"), join(bar + knob, "Gunmetal_Barrel"), join(tip, "NeonBlue_Tip"), join(ice, "Ice_Icicles"), join(fins, "PaintBlue_Fins")], dist=.03)


def Railgun():
    """Two rails, a lot of coils, and a second of silence before it goes."""
    reset(); z = .060
    body = [slab([(-.17, .014), (-.18, .030), (-.17, .088), (-.03, .098), (.13, .094), (.17, .080), (.17, .040), (.13, .024), (-.06, .026), (-.12, .006)], .046, bevel=.007, seg=3)]
    rails = [slab([(.15, z + s * .017 - .0075), (.15, z + s * .017 + .0075), (.72, z + s * .017 + .0060), (.75, z + s * .017 + s * .002), (.72, z + s * .017 - .0060)], .030, bevel=.003) for s in (1, -1)]
    coils = [band([(.205 + k * .064 - .012, z - .036), (.205 + k * .064 - .012, z + .036), (.205 + k * .064 + .012, z + .036), (.205 + k * .064 + .012, z - .036)], [(.205 + k * .064 - .004, z - .028), (.205 + k * .064 - .004, z + .028), (.205 + k * .064 + .004, z + .028), (.205 + k * .064 + .004, z - .028)], .05) for k in range(0)]
    blocks = [both(box((.0195, -(.215 + k * .066), z), (.009, .034, .062), bevel=.003)) for k in range(8)]
    glow = [both(box((.0242, -(.215 + k * .066), z), (.0012, .016, .044), bevel=.0004)) for k in range(8)]
    core = [box((0, -.45, z), (.006, .56, .006), bevel=.001)]
    top = rail(-.03, .13, .100) + [slab([(-.01, .108), (-.01, .128), (.055, .130), (.075, .118), (.075, .108)], .024, bevel=.003)]
    lens = [at_f(.0755, .119, .0065), box((0, .0105, .118), (.014, .001, .011), bevel=0)]
    batt = [slab([(-.155, .000), (-.150, -.048), (-.085, -.044), (-.082, .012)], .036, bevel=.005)]
    lights = [both(box((.0235, .12 - k * .016, .056), (.0012, .008, .022), bevel=0)) for k in range(5)]
    done("Railgun", grip(.028) + [join([foregrip(.24, .035, .075)], "Black_Fore"), join(body, "HullDark_Body"), join(rails, "Metal_Rails"), join(blocks + top, "Gunmetal_Coils"), join(glow + lights + lens, "NeonBlue_Glow"), join(core, "NeonPurple_Core"), join(batt, "Orange_Battery")], dist=.04)


def BlackHole():
    """A cage of rings round something very dark."""
    reset(); z = .062
    body = [slab([(-.07, .024), (-.082, .062), (-.052, .098), (.070, .098), (.100, .080), (.100, .040), (.070, .024)], .052, bevel=.012, seg=3)]
    arms = [tube([(.05 * math.cos(a) * .5, -.095, z + .05 * math.sin(a) * .5), (.078 * math.cos(a), -.150, z + .078 * math.sin(a)), (.082 * math.cos(a), -.205, z + .082 * math.sin(a)), (.046 * math.cos(a), -.268, z + .046 * math.sin(a))], [.0075, .0085, .0075, .004], 10) for a in [k * 2 * math.pi / 5 + .3 for k in range(5)]]
    r1 = [ring((0, -.190, z), .068, .0045, (90, 0, 0), 30, 8)]
    r2 = [ring((0, -.190, z), .056, .0035, (60, 0, 25), 28, 8), ring((0, -.190, z), .049, .0030, (118, 0, -30), 26, 8)]
    hole = [ball((0, -.190, z), .034, sub=3)]
    coil = [hoop(-.045 + k * .020, z, .0335, .0030, a=22, b=6) for k in range(0)]
    lines = [both(box((.0268, -(-.03 + k * .024), .064), (.0014, .010, .038), (16, 0, 0), 0)) for k in range(4)]
    pipes = [both(tube([(.020, .060, .080), (.034, .030, .112), (.034, -.050, .116), (.018, -.090, .092)], [.0052] * 4, 9))]
    done("BlackHole", grip(.028) + [join(body, "Gunmetal_Body"), join(arms, "Metal_Arms"), join(r1, "NeonPurple_Ring"), join(r2, "NeonPink_Rings"), join(hole, "Darkness_Hole"), join(lines, "NeonPurple_Lines"), join(pipes, "Copper_Pipes")], dist=.03)


def Harpoon():
    """For pulling things towards you, or yourself towards things."""
    reset(); z = .058
    body = [slab([(-.075, .024), (-.085, .050), (-.060, .088), (.11, .086), (.15, .072), (.15, .036), (.10, .022)], .040, bevel=.007, seg=3)]
    stock = [slab([(-.07, .060), (-.20, .052), (-.215, -.035), (-.195, -.040), (-.165, .010), (-.07, .030)], .028, bevel=.007)]
    barrel_ = [tubef(.13, .44, .0190, z, seg=18, bevel=.002)]; barrel_ = [cut(barrel_[0], tubef(.42, .46, .013, z))]
    clamps = [tubef(f, f + .018, .0245, z, seg=18, bevel=.002) for f in (.16, .29, .415)]
    drum = [cyl((-.026, -.075, .020), (.026, -.075, .020), .030, seg=24, bevel=.002)] + [cyl((s * .024, -.075, .020), (s * .030, -.075, .020), .041, seg=26, bevel=.003) for s in (1, -1)]
    rope = [ring((x, -.075, .020), .0315, .0042, (0, 90, 0), 24, 6) for x in (-.019, -.0095, 0, .0095, .019)] + [tube([(.0, -.110, .030), (.012, -.20, .032), (.006, -.36, .036), (0, -.45, .052)], [.0034] * 4, 7)]
    bolt = [tubef(.40, .555, .0062, z), cone((0, -.545, z), (0, -.625, z), .0165, 0, 4)]
    barbs = [slab([(.575, z + s * .010), (.535, z + s * .036), (.545, z + s * .012)], .005, bevel=.0008) for s in (1, -1)]
    done("Harpoon", grip(.028) + [join(body, "Olive_Body"), join(stock, "Wood_Stock"), join(barrel_ + clamps, "Gunmetal_Barrel"), join(drum, "Metal_Drum"), join(rope, "Rope_Rope"), join(bolt + barbs, "Metal_Bolt")], dist=.04)


def Grenade():
    reset()
    body = lathe([(0, -.044), (.020, -.043), (.032, -.030), (.036, -.006), (.032, .018), (.020, .031), (.011, .034), (0, .034)], 24)
    grooves = [ring((0, 0, zz), r, .0022, (0, 0, 0), 24, 6) for zz, r in ((-.022, .0345), (-.004, .0362), (.013, .0338))]
    ribs_ = [box((.0345 * math.cos(a), .0345 * math.sin(a), -.005), (.005, .0032, .048), (0, 0, math.degrees(a)), .001) for a in [k * math.pi / 4 for k in range(8)]]
    head = [cyl((0, 0, .032), (0, 0, .054), .0115, seg=16, bevel=.002)]
    lever = [tube([(0, -.004, .056), (0, -.026, .054), (0, -.041, .030), (0, -.043, -.012)], [.0045] * 4, 8)]
    pin = [ring((.028, 0, .047), .0145, .0018, (90, 0, 0), 20, 6), cyl((-.014, 0, .047), (.016, 0, .047), .0018, seg=8)]
    done("Grenade", [join([body] + ribs_, "Olive_Body"), join(grooves, "Black_Grooves"), join(head + lever, "Gunmetal_Head"), join(pin, "Metal_Pin")], dist=.02)


def StickyBomb():
    """A lump of something with a clock in it."""
    reset(); rng = random.Random(5)
    goo = [ball((rng.uniform(-.012, .012), rng.uniform(-.012, .012), rng.uniform(-.014, .010)), rng.uniform(.024, .031), sub=3) for _ in range(7)] + [ball((.034 * math.cos(a), .034 * math.sin(a), rng.uniform(-.02, .012)), rng.uniform(.006, .012), sub=2) for a in [k * .9 for k in range(7)]]
    core = [cyl((0, -.026, 0), (0, -.046, 0), .0225, seg=22, bevel=.003)]
    face = [box((0, -.0468, .003), (.028, .0015, .013), bevel=.0005)]
    light = [ball((0, -.044, .0165), .0048, sub=2)]
    wires = [tube([(s * .018, -.036, -.008), (s * .034, -.030, -.020), (s * .030, .002, -.030), (s * .010, .016, -.030)], [.0022] * 4, 7) for s in (1, -1)]
    done("StickyBomb", [join(goo, "Jade_Goo"), join(core, "Black_Clock"), join(face, "NeonRed_Face"), join(light, "NeonRed_Light"), join(wires, "Red_Wires")], dist=.02, sharp=False)


def WarHammer():
    """Too heavy, really."""
    reset()
    shaft = [cyl((0, 0, -.16), (0, 0, .86), .0150, seg=14)]
    wrap = [ring((0, 0, -.13 + k * .0125), .0158, .0052, (6, 0, 0), 14, 6) for k in range(24)]
    ferr = [cyl((0, 0, zz), (0, 0, zz + .03), .0215, seg=16, bevel=.003) for zz in (.22, .60, .74)] + [lathe([(0, -.205), (.014, -.198), (.021, -.180), (.021, -.160), (0, -.160)], 14)]
    head = [slab([(-.135, .795), (-.145, .815), (-.145, .945), (-.135, .965), (.135, .965), (.145, .945), (.145, .815), (.135, .795)], .125, bevel=.012, seg=2)]
    face = [box((0, s * .150, .880), (.142, .026, .172), bevel=.010) for s in (1, -1)]
    plates = [both(slab([(-.070, .825), (0, .800), (.070, .825), (.070, .935), (0, .960), (-.070, .935)], .010, x=.0655, bevel=.003))]
    rune = [both(box((.0712, y, .880), (.0016, w, h), (a, 0, 0), 0)) for y, w, h, a in ((0, .007, .090, 0), (.018, .007, .055, 40), (-.018, .007, .055, -40), (.030, .007, .04, 0), (-.030, .007, .04, 0))]
    spike = [cone((0, 0, .965), (0, 0, 1.055), .020, 0, 4)]
    done("WarHammer", [join(shaft, "Wood_Shaft"), join(wrap, "Leather_Wrap"), join(ferr + spike, "Gold_Bands"), join(head, "Gunmetal_Head"), join(face, "Metal_Faces"), join(plates, "Gold_Plates"), join(rune, "NeonOrange_Rune")], dist=.05)


def Boomerang():
    """It's a banana. It comes back."""
    reset()
    pts = [(-.155, -.080), (-.105, -.020), (-.045, .018), (.0, .028), (.045, .018), (.105, -.020), (.155, -.080)]
    body = tube([(x, -y - .012, .015) for x, y in pts], [.010, .019, .0235, .0245, .0235, .019, .010], 7)
    tips = [tube([(s * .152, .066, .015), (s * .166, .086, .015)], [.0095, .0060], 7) for s in (1, -1)]
    band_ = [ring((s * .072, -.0105, .015), .0225, .0030, (0, 90, s * 34), 16, 6) for s in (1, -1)]
    done("Boomerang", [join([body], "Banana_Skin"), join(tips, "Leather_Tips"), join(band_, "NeonBlue_Bands")], {"Banana_Skin": speck(.12, 26, (1, .98, .9))}, ao=.25, dist=.03, sharp=False)


def DoubleBarrel():
    """Two barrels, and both go at once."""
    reset(); z = .058
    bar = [tubef(.075, .50, .0130, z, x=s * .0138, seg=18) for s in (1, -1)]
    bar = [cut(b, tubef(.46, .52, .0098, z, x=s * .0138)) for b, s in zip(bar, (1, -1))]
    rib = [slab([(.08, z + .0110), (.08, z + .0165), (.50, z + .0150), (.50, z + .0110)], .009, bevel=.0008), ball((0, -.492, z + .0178), .0035, sub=2)]
    rec = [slab([(-.045, .024), (-.052, .050), (-.030, .074), (.030, .077), (.085, .074), (.085, .036), (.060, .026)], .044, bevel=.007, seg=3)]
    fore = [slab([(.10, .030), (.10, .050), (.29, .052), (.30, .044), (.27, .028)], .044, bevel=.009, seg=3)]
    ham = [slab([(-.030, .068), (-.056, .092), (-.044, .096), (-.012, .074)], .008, x=s * .012, bevel=.002) for s in (1, -1)]
    eng = [both(ring((.0225, -.020, .050), r, .0011, (0, 90, 0), 18, 5)) for r in (.008, .014)]
    stock = [slab([(-.034, .060), (-.075, .052), (-.180, .046), (-.200, -.060), (-.180, -.066), (-.120, -.010), (-.050, .020)], .036, bevel=.011, seg=3)]
    butt = [slab([(-.180, .048), (-.192, .048), (-.213, -.060), (-.199, -.063)], .037, bevel=.003)]
    done("DoubleBarrel", grip(.028, "Leather", "Wood") + [join(bar, "Gunmetal_Barrels"), join(rib + ham, "Metal_Rib"), join(rec, "Metal_Receiver"), join(fore + stock, "Wood_Stock"), join(eng, "Gold_Engraving"), join(butt, "Rubber_Butt")], dist=.04)


def GoldCannon():
    """What you buy when you've bought everything else."""
    reset(); z = .098
    pipe = [lathe([(.0, -.10), (.046, -.10), (.060, -.085), (.062, -.03), (.050, -.01), (.050, .22), (.058, .25), (.058, .30), (.052, .32), (.066, .40), (.072, .43), (.066, .445), (.050, .445), (.044, .38), (.040, .10), (0, .10)], 30)]
    for o in pipe:
        o.rotation_euler = (math.radians(90), 0, 0); o.location = (0, 0, z)
        bpy.context.view_layer.objects.active = o; bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    bands_ = [hoop(f, z, r, .0055, a=30, b=8) for f, r in ((-.055, .0625), (.02, .052), (.12, .052), (.205, .052), (.275, .060))]
    gems = [ball((.062 * math.cos(a), -.275, z + .062 * math.sin(a)), .0075, sub=2) for a in [k * math.pi / 4 for k in range(8)]]
    crown = [cone((.062 * math.cos(a), -.435, z + .062 * math.sin(a)), (.074 * math.cos(a), -.475, z + .074 * math.sin(a)), .0085, 0, 5) for a in [k * math.pi / 4 for k in range(8)]]
    block = [slab([(-.055, .022), (-.055, .060), (.110, .060), (.110, .030), (.085, .022)], .040, bevel=.006)]
    skull = [ball((0, -.055, z + .058), (.017, .019, .016), sub=3), box((0, -.066, z + .047), (.018, .014, .010), bevel=.003)]
    fuse_ = [tube([(0, .050, z + .058), (.008, .066, z + .078), (-.004, .080, z + .090), (.006, .092, z + .104)], [.0032] * 4, 7)]
    spark = [ball((.006, .094, z + .107), .0065, sub=2)]
    done("GoldCannon", grip(.028, "RoyalRed", "Gold") + [join([foregrip(.205, .055, .075)], "RoyalRed_Fore"), join(pipe, "Gold_Barrel"), join(bands_ + block, "OldGold_Bands"), join(gems, "Ruby_Gems"), join(crown, "Gold_Crown"), join(skull, "White_Skull"), join(fuse_, "Rope_Fuse"), join(spark, "FlameCore_Spark")], dist=.04)


def FryingPan():
    reset()
    pan = lathe([(0, 0), (.120, 0), (.142, .034), (.146, .034), (.146, .030), (.126, -.006), (0, -.006)], 36)
    pan.rotation_euler = (math.radians(90), 0, 0); pan.location = (0, 0, .49)
    bpy.context.view_layer.objects.active = pan; bpy.ops.object.select_all(action="DESELECT"); pan.select_set(True); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    arm = slab([(-.004, .11), (-.004, .30), (-.010, .37), (.004, .37), (.006, .30), (.006, .11)], .022, bevel=.003)
    handle = slab([(-.0125, -.10), (-.0130, .12), (.0125, .12), (.0125, -.10)], .026, bevel=.009, seg=3)
    hole = [ring((0, 0, -.085), .0065, .0028, (90, 0, 0), 16, 6)]
    rivets = [ball((s * .007, -.012, .372), .0045, sub=2) for s in (1, -1)]
    egg = lathe([(0, .002), (.030, .002), (.044, .0045), (.040, .0065), (0, .0080)], 22); egg.rotation_euler = (math.radians(90), 0, 0); egg.location = (.02, 0, .50)
    yolk = ball((.024, -.008, .502), (.015, .008, .015), sub=3)
    bpy.context.view_layer.objects.active = egg; bpy.ops.object.select_all(action="DESELECT"); egg.select_set(True); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    done("FryingPan", [join([pan], "Gunmetal_Pan"), join([arm] + hole + rivets, "Metal_Arm"), join([handle], "Black_Handle"), join([egg], "White_Egg"), join([yolk], "Yellow_Yolk")], dist=.05)


def BigFish():
    """Hold it by the tail."""
    reset()
    prof = [(-.04, .012, .020), (.03, .012, .022), (.12, .022, .034), (.24, .040, .070), (.38, .050, .088), (.50, .046, .078), (.58, .036, .058), (.64, .020, .034), (.665, .010, .014)]
    bm = bmesh.new(); R = []
    for h, x, y in prof: R.append([bm.verts.new((x * math.cos(a), y * math.sin(a), h)) for a in [k * 2 * math.pi / 16 for k in range(16)]])
    for a, b in zip(R, R[1:]):
        for k in range(16): bm.faces.new((a[k], a[(k + 1) % 16], b[(k + 1) % 16], b[k]))
    bm.faces.new(R[0][::-1]); bm.faces.new(R[-1]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new("s"); bm.to_mesh(me); bm.free(); body = bpy.data.objects.new("s", me); bpy.context.collection.objects.link(body)
    tail = slab([(.010, -.03), (.095, -.135), (.045, -.125), (0, -.085), (-.045, -.125), (-.095, -.135), (-.010, -.03)], .008, bevel=.002)
    fins = [slab([(.075, .30), (.135, .26), (.120, .40), (.080, .46)], .006, bevel=.002), slab([(-.075, .28), (-.115, .24), (-.105, .34), (-.080, .38)], .006, bevel=.002)] + [both(box((.056, -.01, .46), (.006, .075, .045), (30, 24, 0), .002))]
    eyes = [both(ball((.034, -.020, .585), (.008, .013, .013), sub=2))]; pup = [both(ball((.040, -.022, .586), (.004, .0075, .0075), sub=2))]
    lips = [ring((0, 0, .662), .011, .0050, (0, 0, 0), 14, 6)]
    done("BigFish", [join([body], "Silver_Body"), join([tail] + fins, "PaintBlue_Fins"), join(eyes, "EyeWhite_Eyes"), join(pup, "Black_Pupils"), join(lips, "Pink_Lips")], {"Silver_Body": speck(.18, 60, (.8, .92, 1))}, ao=.3, dist=.04, sharp=False)


def RubberChicken():
    reset()
    legs = [tube([(s * .010, 0, -.10), (s * .012, 0, .02), (s * .020, 0, .16)], [.0085, .0085, .014], 9) for s in (1, -1)]
    feet = [tube([(s * .010, 0, -.10), (s * .010 + dx, -.030 * abs(dy), -.135 + .01 * abs(dx) * 10)], [.006, .003], 7) for s in (1, -1) for dx, dy in ((-.018, 1), (0, 1.3), (.018, 1))]
    body = tube([(0, 0, .14), (0, -.004, .22), (0, -.004, .31), (0, 0, .39)], [.030, .056, .050, .026], 16)
    neck = tube([(0, 0, .37), (0, .006, .46), (0, 0, .55)], [.024, .017, .020], 12)
    head = ball((0, -.004, .575), (.028, .032, .031), sub=3)
    wings = [both(tube([(.045, 0, .33), (.068, .012, .27), (.058, .016, .20)], [.016, .015, .007], 9))]
    comb = [ball((0, .010 - k * .013, .608 - abs(k - 1) * .005), (.0055, .010, .012), sub=2) for k in range(3)] + [ball((0, -.030, .545), (.007, .007, .013), sub=2)]
    beak = [cone((0, -.030, .578), (0, -.070, .572), .013, 0, 7), cone((0, -.030, .562), (0, -.060, .550), .010, 0, 7)]
    eyes = [both(ball((.018, -.024, .590), .0082, sub=2))]; pup = [both(ball((.0215, -.0305, .590), .0040, sub=2))]
    done("RubberChicken", [join([body, neck, head] + wings, "Yellow_Body"), join(legs + feet + beak, "Orange_Legs"), join(comb, "Red_Comb"), join(eyes, "EyeWhite_Eyes"), join(pup, "Black_Pupils")], ao=.3, dist=.04, sharp=False)


def _plunger(f=0.0):
    cup = lathe([(0, .0), (.012, .0), (.018, .010), (.036, .024), (.046, .044), (.048, .056), (.043, .056), (.036, .034), (0, .022)], 24)
    cup.rotation_euler = (math.radians(90), 0, 0); cup.location = (0, -f, 0)
    bpy.context.view_layer.objects.active = cup; bpy.ops.object.select_all(action="DESELECT"); cup.select_set(True); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return cup


def Plunger():
    """What the plunger gun shoots. The end of the rubber is at y -.056."""
    reset(); done("Plunger", [join([_plunger(0)], "Red_Cup"), join([tubef(-.24, .004, .0085, 0, seg=12, bevel=.002)], "Wood_Stick")], dist=.03)


def PlungerGun():
    reset(); z = .060
    body = [slab([(-.060, .024), (-.070, .050), (-.045, .086), (.10, .088), (.13, .074), (.13, .040), (.09, .024)], .044, bevel=.009, seg=3)]
    pipe = [tubef(.12, .30, .021, z, seg=20, bevel=.002)]; pipe = [cut(pipe[0], tubef(.27, .32, .0155, z))]
    bends = [tubef(f, f + .016, .0265, z, seg=20, bevel=.003) for f in (.135, .285)]
    cup = _plunger(.345); cup.location = (0, 0, z)
    bpy.context.view_layer.objects.active = cup; bpy.ops.object.select_all(action="DESELECT"); cup.select_set(True); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    stick = [tubef(.24, .35, .0085, z, seg=12)]
    tank = [lathe([(0, .075), (.030, .075), (.036, .085), (.036, .120), (.030, .132), (.012, .136), (0, .136)], 22)]
    gauge = [cyl((.022, -.075, .062), (.030, -.075, .062), .016, seg=18, bevel=.002)]
    done("PlungerGun", grip(.028) + [join(body, "White_Body"), join(pipe + tank, "Copper_Pipes"), join(bends + gauge, "OldGold_Bends"), join([cup], "Red_Cup"), join(stick, "Wood_Stick")], dist=.03)


def Firework():
    """The launcher: a box of tubes, and every one of them ends in a party."""
    reset(); z = .066
    tubes_ = []
    for x, zz in ((-.023, z - .010), (.023, z - .010), (0, z + .030)):
        t = tubef(-.03, .30, .0205, zz, x=x, seg=20, bevel=.0015); tubes_.append(cut(t, tubef(.26, .32, .0165, zz, x=x)))
    stripes = [hoop(.02 + k * .055, zz, .0212, .0028, x=x, a=20, b=6) for x, zz in ((-.023, z - .010), (.023, z - .010), (0, z + .030)) for k in range(5)]
    noses = [cone((x, -.270, zz), (x, -.325, zz), .0155, 0, 14) for x, zz in ((-.023, z - .010), (.023, z - .010), (0, z + .030))]
    frame = [slab([(-.05, .024), (-.055, .060), (-.02, .085), (.07, .085), (.09, .050), (.07, .024)], .056, bevel=.008)]
    stars = [box((s * .0288, -.02, .056), (.0016, .016, .016), (a, 0, 0), 0) for s in (1, -1) for a in (0, 45)]
    fuse_ = [tube([(x, .030, zz), (x * .6, .052, zz + .012), (x * .2, .070, z + .030)], [.0024] * 3, 6) for x, zz in ((-.023, z - .010), (.023, z - .010), (0, z + .030))]
    done("Firework", grip(.028, "Red", "Black") + [join(tubes_, "PaintBlue_Tubes"), join(stripes, "White_Stripes"), join(noses, "Red_Noses"), join(frame, "RoyalRed_Frame"), join(stars, "Yellow_Stars"), join(fuse_, "Rope_Fuses")], dist=.03)



def Beer():
    """A pint: a thick glass, what's in it and the foam on top. You hold it round the middle."""
    reset()
    glass = lathe([(0, -.075), (.030, -.075), (.0325, -.072), (.0330, -.040), (.0375, .020), (.0425, .055), (.0425, .072), (.0415, .095), (.0390, .095), (.0392, .072), (.0390, .055), (.0345, .020), (.0300, -.040), (.0290, -.062), (0, -.062)], 28)
    beer = lathe([(0, -.0615), (.0284, -.0615), (.0294, -.040), (.0338, .020), (.0382, .055), (.0384, .072), (.0384, .0835), (0, .0835)], 26)
    pivot(beer, (0, 0, -.0615))
    foam = lathe([(0, .0830), (.0386, .0830), (.0388, .092), (.030, .101), (.015, .105), (0, .106)], 24)
    pivot(foam, (0, 0, .0835))
    done("Beer", [join([glass], "Glass_Pint"), join([beer], "Amber_Beer"), join([foam], "Foam_Head")], ao=.1, dist=.01)


def Pyro():
    """A flare you hold up: a paper tube with a grip, a coloured band (the game paints it) and the end where it burns."""
    reset()
    tube_ = lathe([(0, -.085), (.0165, -.085), (.0175, -.080), (.0175, .170), (.0165, .174), (0, .174)], 22)
    band = [lathe([(.0180, .040), (.0186, .043), (.0186, .160), (.0180, .163)], 22)]
    grip_ = [lathe([(.0178, z), (.0200, z + .004), (.0200, z + .010), (.0178, z + .014)], 22) for z in (-.078, -.060, -.042, -.024, -.006, .012)]
    tip = [lathe([(.0125, .170), (.0125, .196), (.0095, .206), (0, .208)], 16)]
    done("Pyro", [join([tube_], "White_Tube"), join(band, "Red_Band"), join(grip_, "Black_Grip"), join(tip, "Soot_Tip")], ao=.15, dist=.02)


def FlagPole():
    """The pole of a big flag; the cloth is made in the game (Visual/Ultras.cs) and hangs from its top."""
    reset()
    pole = lathe([(0, -.42), (.011, -.42), (.0125, -.415), (.0125, 1.255), (0, 1.255)], 14)
    knob = ball((0, 0, 1.275), .024, sub=2); rings = [lathe([(.0127, z), (.0165, z + .003), (.0165, z + .013), (.0127, z + .016)], 14) for z in (.455, 1.225)]
    wrap = [lathe([(.0127, -.11), (.0155, -.105), (.0155, .105), (.0127, .11)], 14)]
    done("FlagPole", [join([pole], "White_Pole"), join([knob] + rings, "Gold_Knob"), join(wrap, "Black_Wrap")], ao=.1, dist=.02)


GADGETS = [Vape, Chainsaw, Flamer, FreezeGun, Railgun, BlackHole, Harpoon, Grenade, StickyBomb, WarHammer, Boomerang, DoubleBarrel, GoldCannon, FryingPan, BigFish, RubberChicken, Pyro, FlagPole, Plunger, PlungerGun, Firework, Beer]
if __name__ == "__main__":
    for g in GADGETS:
        if len(sys.argv) < 2 or g.__name__ in sys.argv[1:]: g()

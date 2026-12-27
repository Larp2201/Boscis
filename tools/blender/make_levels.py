"""The levels of the Backrooms mode (The Way Out): what you look for, the way out itself, and what stands around in the new levels.
Run: python3 tools/blender/make_levels.py [Name ...]   Front = -Y (Unity's +Z)."""
import os, sys, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
from make_props import cyl, lathe, crisp, loft, _cut
from make_town import mesh
from make_island import b, at, beam, bar, out, dome
T = math.tau
def text(s, loc, size, rot=(90, 0, 0), deep=.003):
    bpy.ops.object.text_add(location=loc, rotation=[math.radians(a) for a in rot]); o = bpy.context.active_object; o.data.body = s; o.data.size = size; o.data.align_x = "CENTER"; o.data.align_y = "CENTER"; o.data.extrude = deep; o.data.resolution_u = 2
    bpy.ops.object.convert(target="MESH"); return bpy.context.active_object

# ---------------------------------------------------------------- what you look for

def AlmondWater():
    """A plastic bottle, 24 cm: ribs, a paper label with an almond on it, a blue cap. Middle = origin."""
    reset(); r = .036
    body = [lathe([(0, -.12), (r * .8, -.12), (r, -.112), (r, -.085), (r * .93, -.08), (r, -.075), (r, -.062), (r * .93, -.057), (r, -.052), (r, .045), (r * .94, .05), (r, .055), (r * .97, .068), (r * .55, .098), (.014, .105), (.014, .112)], 20)]
    water = [lathe([(0, -.115), (r * .9, -.112), (r * .9, .05), (0, .05)], 16)]
    label = [lathe([(r + .0008, -.045), (r + .0014, -.045), (r + .0014, .038), (r + .0008, .038)], 24)]
    nut = [ball((0, -r - .002, -.012), (.011, .004, .017), (0, 14, 0), 2)]; words = [text("ALMOND", (0, -r - .0022, .022), .0125, deep=.0006), text("WATER", (0, -r - .0022, -.037), .0125, deep=.0006)]
    cap = [lathe([(0, .128), (.0155, .128), (.0165, .125), (.0165, .108), (.0150, .107)], 18)] + [b((math.cos(a) * .0165, math.sin(a) * .0165, .117), (.002, .002, .015), (0, 0, math.degrees(a))) for a in [i / 18 * T for i in range(18)]]
    out("AlmondWater", {"Glass_Bottle": body, "WaterStill_Water": water, "PaintWhite_Label": label, "Wood_Nut": nut, "PaintBlue_Words": words, "PaintBlue_Cap": cap}, ao=.3, dist=.08)

def KeyCard():
    reset(); card = [box((0, 0, 0), (.086, .0022, .054), bevel=.004)]; stripe = [b((0, -.0013, .014), (.086, .0006, .010))]; photo = [b((-.027, -.0013, -.008), (.020, .0006, .024))]; head = [ball((-.027, -.0017, -.005), (.0055, .0006, .0065), sub=2), ball((-.027, -.0017, -.017), (.0085, .0006, .006), sub=2)]; lines = [b((.012, -.0013, -.002 - i * .008), (.034 - i * .006, .0006, .0025)) for i in range(3)]; chip = [box((.030, -.0013, -.019), (.011, .0008, .009), bevel=.0015)]
    cord = [tube([(0, 0, .030), (.02, 0, .055), (.035, .004, .10), (0, .006, .135), (-.035, .004, .10), (-.02, 0, .055), (0, 0, .030)], [.0018] * 7, 6)]; clip = [b((0, 0, .029), (.012, .005, .010), bevel=.001)]
    out("KeyCard", {"White_Card": card, "Red_Stripe": stripe + cord, "PaneBlue_Photo": photo, "Face_Head": head, "Black_Lines": lines, "Gold_Chip": chip + clip}, ao=.2, dist=.05)

def RoomKey():
    """An old hotel key on a brass ring, with a fat red fob. 16 cm."""
    reset(); k = [ring((0, 0, .055), .019, .0045, (90, 0, 0), 20, 8), cyl((0, 0, .037), (0, 0, -.045), .0046, seg=12), ring((0, 0, .030), .0062, .0022, (0, 0, 0), 14, 6), ring((0, 0, .022), .0056, .0018, (0, 0, 0), 14, 6)] + [b((.0095 + i * .001, 0, -.040 + i * .011), (.017 - i * .003, .004, .007), bevel=.0008) for i in range(2)]
    hoop = [ring((0, 0, .083), .015, .0014, (90, 0, 90), 20, 6)]; fob = [mesh("f", [(x * w, y * .006, z) for y in (-1, 1) for x, z, w in ((0, .10, 1), (.024, .125, 1), (.024, .175, 1), (0, .20, 1), (-.024, .175, 1), (-.024, .125, 1))], [(5, 4, 3, 2, 1, 0), (6, 7, 8, 9, 10, 11)] + [(i, (i + 1) % 6, 6 + (i + 1) % 6, 6 + i) for i in range(6)])]
    num = [text(str(5), (0, -.0066, .150), .036, deep=.0008)]
    out("RoomKey", {"Brass_Key": k + hoop, "Oxblood_Fob": fob, "Gold_Number": num}, ao=.3, dist=.05)

def BigFuse():
    reset(); g = [cyl((0, 0, -.095), (0, 0, .095), .042, seg=24)]; caps = [lathe([(0, s * .145), (.030, s * .145), (.048, s * .135), (.050, s * .125), (.050, s * .090), (.046, s * .086), (0, s * .086)][::s], 24) for s in (1, -1)]; pins = [b((0, 0, s * .175), (.034, .009, .062), bevel=.002) for s in (1, -1)]
    wire = [tube([(0, 0, -.09), (.012, 0, -.05), (-.012, .006, -.01), (.012, -.006, .03), (0, 0, .09)], [.0045] * 5, 8)]; band = [cyl((0, 0, -.018), (0, 0, .018), .0428, seg=24)]; words = [text("400A", (0, -.0432, 0), .021, deep=.0006)]
    out("BigFuse", {"Glass_Tube": g, "Copper_Caps": caps + pins, "Glow_Wire": wire, "PaintWhite_Band": band, "Black_Words": words}, ao=.3, dist=.08)

def CarBattery():
    reset(); w, d = .30, .18; body = [box((0, 0, .08), (w, d, .16), bevel=.010), b((0, 0, .008), (w + .012, d + .012, .016), bevel=.004)] + [b((-.12 + i * .048, s * (d / 2 + .001), .075), (.016, .006, .11), bevel=.002) for i in range(6) for s in (1, -1)]
    lid = [box((0, 0, .168), (w + .008, d + .008, .022), bevel=.006), b((0, .015, .185), (.20, .05, .016), bevel=.004)]; caps = [cyl((-.08 + i * .032, .015, .192), (-.08 + i * .032, .015, .199), .010, seg=12) for i in range(6)]
    post = [cyl((s * .115, -.055, .178), (s * .115, -.055, .206), .012, .0105, seg=14) for s in (1, -1)]; plus = [cyl((.115, -.055, .178), (.115, -.055, .184), .022, seg=16)]; handle = [tube([(-.10, 0, .185), (-.09, 0, .225), (0, 0, .238), (.09, 0, .225), (.10, 0, .185)], [.006] * 5, 8)]
    label = [b((0, -d / 2 - .005, .09), (.19, .002, .075))]; words = [text("12V", (0, -d / 2 - .007, .102), .040, deep=.0008), text("NOSE POWER", (0, -d / 2 - .007, .070), .018, deep=.0008)]
    out("CarBattery", {"Black_Case": body, "Red_Lid": lid, "Yellow_Caps": caps + label, "Metal_Posts": post, "Red_Plus": plus, "Rubber_Handle": handle, "Black_Words": words}, ao=.45, dist=.15)

def GasCan():
    reset(); body = [box((0, 0, .15), (.26, .15, .27), bevel=.030, seg=3)]; ribs = [tube([(-.09, s * .077, .06), (.0, s * .078, .15), (.09, s * .077, .24)], [.008] * 3, 8) for s in (1, -1)] + [tube([(.09, s * .077, .06), (.0, s * .078, .15), (-.09, s * .077, .24)], [.008] * 3, 8) for s in (1, -1)]
    handle = [tube([(-.10, y, .275), (-.095, y, .325), (.0, y, .333), (.03, y, .275)], [.010] * 4, 8) for y in (-.035, 0, .035)]; neck = [cyl((.085, 0, .27), (.115, 0, .335), .024, seg=14), cyl((.108, 0, .320), (.118, 0, .342), .029, seg=14)]; spout = [tube([(.115, 0, .335), (.15, 0, .39), (.22, 0, .42)], [.013, .011, .010], 10)]
    label = [b((0, -.079, .155), (.10, .003, .07), (0, 45, 0))]
    out("GasCan", {"Red_Body": body + ribs + handle, "Yellow_Neck": neck + spout, "Yellow_Label": label}, ao=.45, dist=.15)

def Invitation():
    """A card with a balloon on it, in a pink envelope that's open."""
    reset(); env = [b((0, .003, -.02), (.17, .002, .11)), mesh("fl", [(-.085, .004, .035), (.085, .004, .035), (0, .018, .095)], [(0, 1, 2), (2, 1, 0)])]; card = [b((0, 0, .015), (.15, .0016, .12))]; bal = [ball((0, -.002, .045), (.016, .0016, .020), sub=2)]; string = [tube([(0, -.0015, .025), (.006, -.0015, .010), (-.004, -.0015, -.004)], [.0008] * 3, 5)]; words = [text("YOU'RE INVITED", (0, -.0016, -.018), .0165, deep=.0004)]; face = [b((s * .0055, -.0042, .049), (.0022, .0008, .006)) for s in (1, -1)]
    out("Invitation", {"PartyPink_Envelope": env, "PaintWhite_Card": card, "Red_Balloon": bal, "Black_String": string + words + face}, ao=.2, dist=.05)

def TornPage():
    """A page out of a notebook, a bit bent, with a corner gone. Somebody wrote on it in a hurry."""
    reset(); r = random.Random(4); nx, nz = 10, 14; P, F = [], []
    bend = lambda x, z: .018 * math.sin(x * 14 + z * 6) + .010 * math.sin(z * 17)
    for j in range(nz + 1):
        for i in range(nx + 1):
            x = (i / nx - .5) * .21; z = (j / nz - .5) * .30
            if i == nx: x -= abs(r.gauss(0, .003))
            if j == nz: z -= abs(r.gauss(0, .004)) + max(0, x - .02) * .55
            P.append((x, bend(x, z), z))
    for j in range(nz):
        for i in range(nx): a = j * (nx + 1) + i; F += [(a, a + 1, a + nx + 2, a + nx + 1)]
    front = mesh("front", P, F); back = mesh("back", [(x, y + .0012, z) for x, y, z in P], [tuple(reversed(f)) for f in F]); ink = []
    for k in range(9):
        z = .095 - k * .024; x = -.082 + r.uniform(0, .008); end = r.uniform(.03, .078) if k % 4 != 3 else -.02
        while x < end:
            w = r.uniform(.010, .026); pts = [(x + w * t / 5, bend(x + w * t / 5, z) - .0012, z + (.0035 if t % 2 else -.0025) * r.uniform(.6, 1.2)) for t in range(6)]; ink.append(tube(pts, [.0009] * 6, 4)); x += w + .008
    out("TornPage", {"PaintWhite_Page": [front, back], "Trim_Ink": ink}, ao=.15, dist=.05)

# ---------------------------------------------------------------- the way out

def WayDoor():
    """A door that doesn't belong here: a white frame with nothing behind it, the door a hand open, and light coming out of it. 1.1 x 2.25, leaf hinged at the left."""
    reset(); W, H = .50, 2.05
    frame = [b((s * (W + .06), 0, H / 2 + .03), (.12, .20, H + .06), bevel=.012) for s in (1, -1)] + [b((0, 0, H + .09), (2 * W + .24, .20, .14), bevel=.012), b((0, 0, H + .18), (2 * W + .32, .26, .045), bevel=.012), b((0, 0, .012), (2 * W + .24, .26, .024), bevel=.006)]
    light = [b((0, .06, H / 2 + .02), (2 * W, .02, H))]
    hinge = (-W, -.10, 0); leaf = [b((0, -.10, H / 2 + .02), (2 * W - .01, .042, H - .01), bevel=.004)] + [b((s * .20, -.124, z), (.30, .012, h), bevel=.008) for s in (1, -1) for z, h in ((.42, .56), (1.06, .52), (1.70, .52))]
    knob = [cyl((W - .09, -.12, 1.02), (W - .09, -.165, 1.02), .013, seg=12), ball((W - .09, -.18, 1.02), .030, sub=2), cyl((W - .09, -.121, 1.02), (W - .09, -.127, 1.02), .036, seg=16)]
    out("WayDoor", {"PaintWhite_Frame": frame, "Light_Beyond": light, "Door_Leaf": leaf, "Brass_LeafKnob": knob}, {"Door_Leaf": hinge, "Brass_LeafKnob": hinge}, ao=.4, dist=.5)

# ---------------------------------------------------------------- Level 1: the warehouse

def PalletRack():
    """2.7 m wide, 1.0 deep, 2.9 high: blue uprights, orange beams, three decks with cartons and a drum."""
    reset(); r = random.Random(4); W, D = 1.35, .48
    up = [b((sx * W, sy * D, 1.45), (.075, .06, 2.9), bevel=.004) for sx in (1, -1) for sy in (1, -1)] + [bar((sx * W, -D, .25 + i * .55), (sx * W, D, .25 + (i + 1) * .55) if i % 2 == 0 else (sx * W, D, .25 + i * .55), .025) if i % 2 == 0 else bar((sx * W, D, .25 + i * .55), (sx * W, -D, .25 + (i + 1) * .55), .025) for sx in (1, -1) for i in range(4)] + [b((sx * W, sy * D, .006), (.14, .12, .012)) for sx in (1, -1) for sy in (1, -1)]
    beams = [b((0, sy * D, z), (2 * W - .07, .045, .11), bevel=.004) for z in (.95, 1.95) for sy in (1, -1)]; deck = [b((-W + .12 + i * .222, 0, z + .066), (.17, 2 * D, .018)) for z in (.95, 1.95) for i in range(12)]
    boxes = []; tape = []; pal = []
    for z in (0, 1.026, 2.026):
        x = -W + .10
        if z == 0: pal += [b((s * .62, y, .10), (1.12, .10, .02)) for s in (1, -1) for y in (-.40, -.13, .13, .40)] + [b((s * .62 + k * .50, 0, .045), (.09, .92, .09)) for s in (1, -1) for k in (-1, 0, 1)]; z = .115
        while x < W - .35:
            w, d, h = r.uniform(.34, .62), r.uniform(.5, .8), r.uniform(.26, .62); w = min(w, W - .08 - x)
            if w < .2: break
            if r.random() < .82: c = (x + w / 2, r.uniform(-.06, .06), z + h / 2); a = r.uniform(-5, 5); boxes.append(box(c, (w - .03, d, h), (0, 0, a), .006, 1)); tape += [b((c[0], c[1], c[2]), (.06, d + .004, h + .004), (0, 0, a))]
            x += w
    out("PalletRack", {"PaintBlue_Uprights": up, "NeonOrange_Beams": beams, "Metal_Deck": deck, "Cardboard_Boxes": boxes, "BoardLight_Tape": tape, "Plank_Pallets": pal}, ao=.55, dist=.5)

# ---------------------------------------------------------------- Level 3: the electrical station

def Transformer():
    """A humming grey thing, 2.0 x 1.3 x 2.6: a tank with cooling fins, three big insulators on top, a gauge and warning plates."""
    reset(); tank = [box((0, 0, .95), (1.5, .9, 1.5), bevel=.03), b((0, 0, 1.73), (1.62, 1.02, .07), bevel=.01), b((0, 0, .12), (1.7, 1.1, .16), bevel=.02)]; bolts = [cyl((-.72 + i * .16, s * .47, 1.76), (-.72 + i * .16, s * .47, 1.785), .014, seg=8) for i in range(10) for s in (1, -1)]
    fins = [b((s * (.80 + .13), -.36 + i * .09, .95), (.26, .022, 1.15), bevel=.006) for i in range(9) for s in (1, -1)] + [cyl((s * .93, -.42, z), (s * .93, .42, z), .035, seg=10) for z in (.42, 1.48) for s in (1, -1)]
    ins = []; tops = []
    for x in (-.48, 0, .48): ins.append(lathe([(.075, 1.76), (.075, 1.80)] + [q for i in range(6) for q in ((.105 - i * .006, 1.83 + i * .09), (.055, 1.86 + i * .09))] + [(.045, 2.40), (0, 2.40)], 20)); tops += [cyl((x, 0, 2.40), (x, 0, 2.50), .024, seg=10), ball((x, 0, 2.53), .045, sub=2)]; at(ins[-1], (x, 0, 0))
    wire = [tube([(x, 0, 2.53), (x * .9, .25, 2.75), (x * .7, .48, 2.95)], [.018] * 3, 8) for x in (-.48, 0, .48)]; cons = [cyl((-.55, .40, 2.02), (.55, .40, 2.02), .15, seg=20), cyl((.3, .40, 1.76), (.3, .40, 1.92), .03, seg=8)]
    plate = [b((-.35, -.456, 1.15), (.34, .008, .30), bevel=.004)]; bolt = [mesh("z", [(-.35 + x * .09, -.4625, 1.15 + z * .12) for x, z in ((.2, 1), (-.7, -.15), (-.05, -.15), (-.25, -1), (.7, .2), (.05, .2))], [(0, 1, 2, 3, 4, 5)])]; gauge = [cyl((.35, -.45, 1.30), (.35, -.485, 1.30), .10, seg=20)]; dial = [cyl((.35, -.485, 1.30), (.35, -.489, 1.30), .088, seg=20)]; needle = [b((.33, -.491, 1.32), (.07, .003, .009), (0, 38, 0))]; tap = [cyl((.1, -.45, .32), (.1, -.56, .32), .03, seg=10), ring((.1, -.57, .32), .06, .010, (90, 0, 0), 16, 6)]
    out("Transformer", {"PipeGreen_Tank": tank + fins + cons, "Metal_Bolts": bolts + tops + gauge, "Oxblood_Insulators": ins, "Copper_Wires": wire, "Yellow_Plate": plate, "Black_Marks": bolt + needle, "White_Dial": dial, "Red_Tap": tap}, ao=.55, dist=.6)

def Breaker():
    """A big switch on the wall, 0.5 x 0.7 x 0.2. Its lever is a part of its own (Red_Lever, hinged in the middle). Back at y 0, middle at the origin."""
    reset(); bx = [box((0, -.07, 0), (.46, .14, .66), bevel=.012), b((0, -.146, -.26), (.38, .012, .08), bevel=.003)]; slot = [b((0, -.142, .04), (.07, .008, .40), bevel=.002)]; plate = [b((.14, -.142, .22), (.13, .006, .12), bevel=.002)]; z = [mesh("z", [(.14 + x * .035, -.147, .22 + q * .048) for x, q in ((.2, 1), (-.7, -.15), (-.05, -.15), (-.25, -1), (.7, .2), (.05, .2))], [(0, 1, 2, 3, 4, 5)])]
    pipe = [cyl((x, -.07, .33), (x, -.07, .62), .025, seg=12) for x in (-.11, .11)] + [cyl((x, -.07, .33), (x, -.07, .355), .036, seg=12) for x in (-.11, .11)]; lamp = [ball((-.14, -.145, .22), (.026, .018, .026), sub=2)]
    piv = (0, -.12, .04); lev = [bar(piv, (0, -.30, .22), .030), cyl((-.07, -.31, .23), (.07, -.31, .23), .022, seg=12), cyl((-.045, -.12, .04), (.045, -.12, .04), .034, seg=14)]
    out("Breaker", {"Zinc_Box": bx, "Black_Slot": slot + z, "Yellow_Plate": plate, "PipeSteel_Pipes": pipe, "NeonRed_Lamp": lamp, "Red_Lever": lev}, {"Red_Lever": piv}, ao=.45, dist=.2)

# ---------------------------------------------------------------- Level 4: the office

def Partition():
    """A wall of an office cubicle, 1.6 wide, 1.45 high: grey cloth in a metal frame, on two feet."""
    reset(); cloth = [box((0, 0, .77), (1.52, .045, 1.24), bevel=.008)]; fr = [b((s * .78, 0, .73), (.045, .06, 1.44), bevel=.006) for s in (1, -1)] + [b((0, 0, 1.43), (1.6, .06, .045), bevel=.006), b((0, 0, .13), (1.56, .055, .05), bevel=.004)] + [b((s * .78, 0, .014), (.05, .40, .028), bevel=.006) for s in (1, -1)]
    notes = [b((-.35, -.026, 1.05), (.10, .003, .10), (0, 4, 0)), b((-.20, -.026, 1.08), (.10, .003, .10), (0, -6, 0))]; paper = [b((.28, -.026, .98), (.21, .003, .30), (0, 2, 0))]
    out("Partition", {"SeatGrey_Cloth": cloth, "Zinc_Frame": fr, "Yellow_Notes": notes, "PaintWhite_Paper": paper}, ao=.4, dist=.3)

# ---------------------------------------------------------------- Level 9: the suburbs

def SuburbHouse():
    """One of a hundred that are all the same: 10 x 8, two floors, a porch, a garage on the right (seen from the street), lit windows, a chimney. Front = -Y at y -4."""
    reset(); W, D, H = 3.6, 4.0, 5.4; gx0, gx1 = 3.6, 7.0
    def boards(x0, x1, y, z0, z1, axis='x', holes=()):
        """Lap siding: thin boards one over the other."""
        o = []; n = int((z1 - z0) / .20)
        for i in range(n):
            z = z0 + (i + .5) * (z1 - z0) / n; seg = [(x0, x1)]
            for h0, h1, hz0, hz1 in holes:
                if hz0 - .05 < z < hz1 + .05: seg = [q for s in seg for q in ((s[0], min(s[1], h0)), (max(s[0], h1), s[1])) if q[1] - q[0] > .03]
            for s0, s1 in seg: o.append(b(((s0 + s1) / 2, y, z), (s1 - s0, .05, (z1 - z0) / n * .99), (7, 0, 0)) if axis == 'x' else b((y, (s0 + s1) / 2, z), (.05, s1 - s0, (z1 - z0) / n * .99), (0, 7 if y < 0 else -7, 0)))
        return o
    win = [(-2.75, -1.55, 3.3, 4.6), (-.55, .55, 3.3, 4.6), (1.55, 2.75, 3.3, 4.6), (1.2, 2.8, .95, 2.35)]; door = (-1.35, -.35, .30, 2.45)
    wall = boards(-W, W, -D, .3, H, 'x', win + [door]) + boards(-W, W, D, .3, H) + boards(-D, D, -W, .3, H, 'y') + boards(-D, D, W, .3, H, 'y') + boards(gx0, gx1, -D + .5, .1, 2.9, 'x', [(3.95, 6.65, 0, 2.4)]) + boards(gx0, gx1, D - 1, .1, 2.9) + boards(-D + .5, D - 1, gx1, .1, 2.9, 'y')
    core = [b((0, 0, H / 2 + .1), (2 * W - .08, 2 * D - .30, H - .1)), b(((gx0 + gx1) / 2, -.25, 1.45), (gx1 - gx0 - .06, 2 * D - 1.8, 2.8))]; foot = [b((0, 0, .15), (2 * W + .12, 2 * D + .12, .30)), b((-.6, -D - .85, .13), (3.6, 1.7, .26), bevel=.02), b((-.85, -D - 1.95, .065), (1.5, .5, .13), bevel=.02)]
    trim = [b((sx * (W + .02), sy * (D + .02), H / 2 + .15), (.16, .16, H - .3)) for sx in (1, -1) for sy in (1, -1)]; glass = []; dark = []
    for i, (x0, x1, z0, z1) in enumerate(win): trim += [b(((x0 + x1) / 2, -D - .03, z), (x1 - x0 + .28, .12, .11), bevel=.01) for z in (z0 - .03, z1 + .03)] + [b((x, -D - .03, (z0 + z1) / 2), (.11, .11, z1 - z0)) for x in (x0 - .03, x1 + .03)] + [b(((x0 + x1) / 2, -D - .02, (z0 + z1) / 2), (.045, .05, z1 - z0)), b(((x0 + x1) / 2, -D - .02, (z0 + z1) / 2), (x1 - x0, .05, .045))]; (glass if i in (0, 3) else dark).append(b(((x0 + x1) / 2, -D + .10, (z0 + z1) / 2), (x1 - x0, .02, z1 - z0)))
    shut = [b((x + s * .30, -D - .05, 3.95), (.40, .045, 1.36), bevel=.008) for x, s in ((-2.80, -1), (-1.50, 1), (1.50, -1), (2.80, 1))]
    dr = [b((-.85, -D + .05, 1.36), (.98, .06, 2.12), bevel=.006)] + [b((-.85 + s * .22, -D + .015, z), (.32, .02, h), bevel=.008) for s in (1, -1) for z, h in ((.80, .75), (1.62, .62))]; knob = [ball((-.47, -D - .02, 1.32), .035, sub=2)]
    trim += [b((-.85 + s * .56, -D - .03, 1.4), (.13, .12, 2.25)) for s in (1, -1)] + [b((-.85, -D - .03, 2.54), (1.36, .14, .16), bevel=.01)] + [b((x, -D - 1.55, 1.42), (.13, .13, 2.35), bevel=.01) for x in (-2.25, 1.05)] + [b((-.6, -D - 1.55, 2.60), (3.6, .16, .16), bevel=.01)] + [b((x, -D - 1.55, .62), (.045, .045, .70)) for x in (-2.0, -1.8, .4, .6, .8)] + [b((.62, -D - 1.55, .98), (.8, .06, .06)), b((-1.95, -D - 1.55, .98), (.55, .06, .06))]
    def roof(x0, x1, y0, y1, z, up, over, axis):
        """A gable roof: two slopes of shingles and the white boards along the edges."""
        o = []; t = []
        if axis == 'x':
            m = (y0 + y1) / 2; h = (y1 - y0) / 2
            for s in (-1, 1): L = math.hypot(h + over, up * (h + over) / h); a = math.degrees(math.atan2(up, h)); o.append(b(((x0 + x1) / 2, m + s * (h + over) / 2, z + up - up * (h + over) / h / 2 + .06), (x1 - x0 + 2 * over, L, .12), (-s * a, 0, 0))); t += [b((x, m + s * (h + over) / 2, z + up - up * (h + over) / h / 2 - .02), (.07, L, .20), (-s * a, 0, 0)) for x in (x0 - over, x1 + over)] + [b(((x0 + x1) / 2, m + s * (h + over), z - up * over / h - .01), (x1 - x0 + 2 * over, .07, .16))]
            g = [mesh("g", [(x, y0, z), (x, y1, z), (x, m, z + up)], [(0, 1, 2), (2, 1, 0)]) for x in (x0 + .02, x1 - .02)]
        return o, t, g
    r1, t1, g1 = roof(-W, W, -D, D, H, 2.6, .45, 'x'); r2, t2, g2 = roof(gx0, gx1, -D + .5, D - 1, 2.9, 1.25, .35, 'x'); pr = [b((-.6, -D - .80, 2.86), (4.0, 2.0, .10), (12, 0, 0))]
    gar = [b((5.3, -D + .56, 1.22), (2.7, .06, 2.36))] + [b((3.95 + .34 + i * .66, -D + .52, .36 + j * .58), (.56, .03, .46), bevel=.008) for i in range(4) for j in range(4)]; trim += t1 + t2 + [b((x, -D + .47, 1.25), (.14, .12, 2.5)) for x in (3.88, 6.72)] + [b((5.3, -D + .47, 2.50), (2.98, .12, .16))]
    ch = [b((2.4, 1.2, 7.2), (.75, .60, 2.6)), b((2.4, 1.2, 8.5), (.87, .72, .14))]; lamp = [box((-.10, -D - .10, 2.05), (.11, .12, .20), bevel=.015)]; mat = [b((-.85, -D - .55, .272), (.85, .50, .02))]
    out("SuburbHouse", {"HouseA_Siding": wall, "HouseA_Core": core + g1 + g2, "Concrete_Foot": foot, "PaintWhite_Trim": trim, "NightGlow_Windows": glass, "Pane_Windows": dark, "PipeGreen_Shutters": shut, "RedDoor_Door": dr, "Brass_Knob": knob, "Roof_Roof": r1 + r2 + pr, "White_Garage": gar, "Brick_Chimney": ch, "LampLight_Porch": lamp, "Rubber_Mat": mat}, ao=.55, dist=1.5)

# ---------------------------------------------------------------- Level 10: the field

def Scarecrow():
    reset(); r = random.Random(2); wood = [cyl((0, 0, 0), (0, 0, 2.05), .045, .038, 9), cyl((-.85, 0, 1.48), (.85, 0, 1.52), .035, .03, 9)]
    coat = [lathe([(.30, .80), (.27, 1.0), (.23, 1.25), (.25, 1.48), (.12, 1.60), (.06, 1.63)], 14)] + [tube([(s * .14, 0, 1.50), (s * .45, 0, 1.49), (s * .72, 0, 1.42)], [.12, .09, .115], 10) for s in (1, -1)]
    for o in coat:
        for v in o.data.vertices: v.co += V((noise.noise(v.co * 6), noise.noise(v.co * 6 + V((3, 1, 2))), 0)) * .035
    straw = [cone((s * .72, 0, 1.42), (s * (.90 + r.random() * .12), r.uniform(-.09, .09), 1.36 + r.uniform(-.12, .10)), .012, .002, 4) for s in (1, -1) for _ in range(14)] + [cone((math.cos(a) * .26, math.sin(a) * .26, .84), (math.cos(a) * .32, math.sin(a) * .32, .58 + r.random() * .12), .012, .002, 4) for a in [i / 26 * T for i in range(26)]] + [cone((math.cos(a) * .07, math.sin(a) * .07, 1.62), (math.cos(a) * .14, math.sin(a) * .14, 1.52), .008, .001, 4) for a in [i / 14 * T for i in range(14)]]
    head = [ball((0, 0, 1.78), (.155, .15, .175), sub=3)]
    for v in head[0].data.vertices: v.co += V((v.co.x, v.co.y, 0)) * .10 * noise.noise(v.co * 9)
    eyes = [cyl((s * .058, -.142, 1.81), (s * .058, -.158, 1.81), .024, seg=12) for s in (1, -1)]; mouth = [tube([(-.075, -.128, 1.715), (-.03, -.150, 1.695), (.03, -.150, 1.695), (.075, -.128, 1.715)], [.005] * 4, 6)] + [b((-.06 + i * .024, -.148 + abs(i - 2.5) * .004, 1.70), (.005, .008, .035)) for i in range(6)]
    hat = [lathe([(.33, 1.86), (.335, 1.875), (.17, 1.90), (.155, 2.02), (.09, 2.09), (0, 2.10)], 22), lathe([(0, 1.88), (.17, 1.88), (.33, 1.86)], 22)]; band = [cyl((0, 0, 1.905), (0, 0, 1.935), .171, seg=22)]; rope = [ring((0, 0, 1.63), .085, .012, a=18, b=6), ring((0, 0, .98), .275, .014, a=22, b=6)]; patch = [b((.10, -.235, 1.22), (.11, .02, .11), (0, 9, 0)), b((-.11, -.265, 1.0), (.09, .02, .12), (0, -8, 0))]
    out("Scarecrow", {"Bark_Post": wood, "Stitches_Coat": coat, "Straw_Straw": straw + hat, "Sack_Head": head, "Black_Eyes": eyes + mouth + band, "Rope_Rope": rope, "Oxblood_Patches": patch}, ao=.5, dist=.4)

def Wheat():
    """A patch of 1.4 m full of ripe wheat, a metre high (Meadow.cs lays them round you)."""
    for name, count, fine in (("Wheat", 150, True), ("WheatLow", 70, False)):
        reset(); r = random.Random(8); P = []; F = []; C = []
        for i in range(count):
            x, y = r.uniform(-.70, .70), r.uniform(-.70, .70); a = r.uniform(0, T); h = r.uniform(.78, 1.05); la = r.uniform(0, T); l = r.uniform(.03, .13); g = r.uniform(.80, 1.0); w = .0032 if fine else .0055
            dx, dy = math.cos(a) * w, math.sin(a) * w; tx, ty = x + math.cos(la) * l, y + math.sin(la) * l; n = len(P); P += [(x - dx, y - dy, 0), (x + dx, y + dy, 0), (tx - dx * .7, ty - dy * .7, h), (tx + dx * .7, ty + dy * .7, h)]; F.append((n, n + 1, n + 3, n + 2)); C += [(.38 * g, .36 * g, .22 * g)] * 2 + [(.85 * g, .78 * g, .50 * g)] * 2
            e = .105 * r.uniform(.8, 1.15); ew = .0095 if fine else .013; ex, ey = tx + math.cos(la) * l * .35, ty + math.sin(la) * l * .35
            for q in ((0, 1) if fine else (0,)):
                ca, sa = math.cos(a + q * 1.57) * ew, math.sin(a + q * 1.57) * ew; n = len(P); P += [(tx, ty, h - .01), ((tx + ex) / 2 - ca, (ty + ey) / 2 - sa, h + e * .42), (ex, ey, h + e), ((tx + ex) / 2 + ca, (ty + ey) / 2 + sa, h + e * .42)]; F.append((n, n + 1, n + 2, n + 3)); C += [(.95 * g, .80 * g, .46 * g), (1.0 * g, .90 * g, .58 * g), (1.0, .96, .72), (1.0 * g, .90 * g, .58 * g)]
            if r.random() < .6: z = h * r.uniform(.35, .6); ll = r.uniform(.14, .26); lx, ly = math.cos(la + 2) * ll, math.sin(la + 2) * ll; sx, sy = -ly / ll * .008, lx / ll * .008; n = len(P); P += [(x, y, z), (x + lx * .5 - sx, y + ly * .5 - sy, z + .07), (x + lx * .5 + sx, y + ly * .5 + sy, z + .07), (x + lx, y + ly, z - .02)]; F += [(n, n + 1, n + 2), (n + 1, n + 3, n + 2)]; C += [(.80 * g, .74 * g, .44 * g)] * 4
        m = bpy.data.meshes.new(name); m.from_pydata(P, [], F); m.update(); col = m.color_attributes.new("Col", "BYTE_COLOR", "CORNER")
        for i, q in enumerate(m.loops): col.data[i].color_srgb = (*[min(1, k) for k in C[q.vertex_index]], 1)
        m.normals_split_custom_set([(0, 0, 1)] * len(m.loops)); o = bpy.data.objects.new("Straw_" + name, m); bpy.context.collection.objects.link(o); export(name, [o])

# ---------------------------------------------------------------- Dream Core: little white houses on very green hills

def _dream(name, cellar):
    """A small white house you can walk into, 6.5 x 8, gable to the front, a hole for a door (1.1 x 2.15) at y -4, one room, floor at .25.
    With a cellar: stairs down along one wall (x 1.3..2.7), a brick room under all of it, its floor at -2.85."""
    reset(); W, D, H, F = 3.25, 4.0, 3.15, .25; up = 2.5; t = .14
    holes = {"f": [(-.55, .55, F, F + 2.15), (-2.35, -1.35, 1.25, 2.35), (1.35, 2.35, 1.25, 2.35)], "s": [(-.6, .6, 1.25, 2.35)]}
    def wall(axis, at, a0, a1, side):
        """Boards outside, plaster inside, with holes in it."""
        hs = holes[side]; o = []; pl = []; n = 15
        def put(lst, u0, u1, z0, z1, off, th, tilt=0):
            if u1 - u0 < .03 or z1 - z0 < .02: return
            c, sz = ((u0 + u1) / 2, at + off, (z0 + z1) / 2), (u1 - u0, th, z1 - z0)
            if axis == "y": c, sz = (at + off, (u0 + u1) / 2, (z0 + z1) / 2), (th, u1 - u0, z1 - z0)
            lst.append(b(c, sz, ((tilt, 0, 0) if axis == "x" else (0, -tilt, 0))))
        s = 1 if at > 0 else -1
        for i in range(n):
            z0, z1 = .12 + (H - .12) * i / n, .12 + (H - .12) * (i + 1) / n; m = (z0 + z1) / 2; seg = [(a0, a1)]
            for h0, h1, hz0, hz1 in hs:
                if hz0 - .02 < m < hz1 + .02: seg = [q for g in seg for q in ((g[0], min(g[1], h0)), (max(g[0], h1), g[1])) if q[1] - q[0] > .03]
            for g in seg: put(o, g[0], g[1], z0, z1, s * .01, .03, 7 * -s)
        cuts = sorted({a0, a1} | {h[i] for h in hs for i in (0, 1)})
        for u0, u1 in zip(cuts, cuts[1:]):
            zs = [(0, H)]
            for h0, h1, hz0, hz1 in hs:
                if h0 <= u0 and u1 <= h1: zs = [q for g in zs for q in ((g[0], min(g[1], hz0)), (max(g[0], hz1), g[1])) if q[1] - q[0] > .02]
            for z0, z1 in zs: put(pl, u0, u1, z0, z1, -s * .075, t - .01)
        return o, pl
    out_, in_ = [], []
    for a in (wall("x", -D, -W, W, "f"), wall("x", D, -W, W, "s"), wall("y", -W, -D, D, "s"), wall("y", W, -D, D, "s")): out_ += a[0]; in_ += a[1]
    # Gables: boards that get shorter, and something behind them.
    for s in (-1, 1):
        for i in range(12):
            z0, z1 = H + up * i / 12, H + up * (i + 1) / 12; w = W * (1 - (i + .75) / 12)
            if w > .05: out_.append(b((0, s * (D + .01), (z0 + z1) / 2), (2 * w, .03, z1 - z0), (7 * s, 0, 0)))
        out_.append(mesh("g", [(-W, s * (D - .06), H), (W, s * (D - .06), H), (0, s * (D - .06), H + up)], [(0, 1, 2), (2, 1, 0)]))
    corners = [b((x * (W + .02), y * (D + .02), H / 2 + .05), (.15, .15, H - .1)) for x in (1, -1) for y in (1, -1)]
    roof = []; L = math.hypot(W + .35, up * (W + .35) / W); a = math.degrees(math.atan2(up, W)); trim = corners
    for s in (-1, 1):
        roof.append(b((s * (W + .35) / 2, 0, H + up - up * (W + .35) / W / 2 + .06), (L, 2 * D + .8, .11), (0, s * a, 0)))
        trim += [b((s * (W + .35) / 2, y * (D + .41), H + up - up * (W + .35) / W / 2 + .01), (L, .05, .20), (0, s * a, 0)) for y in (1, -1)]
    roof.append(b((0, 0, H + up + .11), (.26, 2 * D + .82, .07), bevel=.02))
    glass = []
    def window(axis, at, u, w, z0, z1):
        s = 1 if at > 0 else -1; o = []
        def q(du, dz, su, sz, off=.02, th=.09):
            c = (u + du, at + s * off, (z0 + z1) / 2 + dz); d = (su, th, sz)
            if axis == "y": c = (at + s * off, u + du, (z0 + z1) / 2 + dz); d = (th, su, sz)
            return b(c, d)
        h = z1 - z0; o += [q(e * (w / 2 + .05), 0, .11, h + .2) for e in (1, -1)] + [q(0, e * (h / 2 + .05), w + .3, .11, .03, .12) for e in (1, -1)] + [q(0, 0, .04, h, 0, .05), q(0, .12, w, .04, 0, .05)]
        glass.append(q(0, 0, w, h, -.03, .015)); return o
    trim += window("x", -D, -1.85, 1, 1.25, 2.35) + window("x", -D, 1.85, 1, 1.25, 2.35) + window("x", D, 0, 1.2, 1.25, 2.35) + window("y", W, 0, 1.2, 1.25, 2.35) + window("y", -W, 0, 1.2, 1.25, 2.35)
    trim += [b((s * .62, -D - .03, 1.33), (.13, .11, 2.3)) for s in (1, -1)] + [b((0, -D - .03, 2.50), (1.44, .13, .15), bevel=.01)]
    trim += [ring((0, -D - .04, H + .95), .30, .05, (90, 0, 0), 20, 6)]; glass.append(cyl((0, -D - .015, H + .95), (0, -D - .05, H + .95), .29, seg=20))
    foot = [b((0, -D - .42, .06), (1.5, .75, .13), bevel=.015)]; e = .10
    # x of the stairwell, and y where it starts and ends
    x0, x1, y0, y1 = 1.55, 2.95, -1.6, 2.6
    fl = [(-W + .1, W - .1, -D + .1, D - .1)] if not cellar else [(-W + .1, x0, -D + .1, D - .1), (x0, W - .1, -D + .1, y0), (x0, W - .1, y1, D - .1), (x1, W - .1, y0, y1)]
    plank = []; under = []
    for a0, a1, b0, b1 in fl:
        n = max(1, round((a1 - a0) / .30)); w = (a1 - a0) / n
        plank += [b((a0 + (i + .5) * w, (b0 + b1) / 2, F - .02), (w - .012, b1 - b0, .04)) for i in range(n)]; under.append(b(((a0 + a1) / 2, (b0 + b1) / 2, F - .12), (a1 - a0, b1 - b0, .16)))
    if not cellar: foot.append(b((0, 0, -.45), (2 * W + .08, 2 * D + .08, 1.05)))
    plank.append(b((0, -D, F - .02), (1.1, .3, .04)))
    skirt = [b((0, y * (D - .15), F + .06), (2 * W - .3, .025, .12)) for y in (1,)] + [b((x * (W - .15), 0, F + .06), (.025, 2 * D - .3, .12)) for x in ((-1,) if cellar else (1, -1))]
    ceil = [b((0, 0, H - .02), (2 * W - .1, 2 * D - .1, .05))]; cord = [cyl((0, 0, H - .04), (0, 0, H - .55), .008, seg=6)]; shade = [lathe([(.05, H - .54), (.20, H - .72), (.19, H - .72), (.04, H - .55)], 16)]; bulb = [ball((0, 0, H - .70), (.05, .05, .06), sub=2)]
    parts = {"DreamWall_Boards": out_, "DreamPlaster_Inside": in_ + ceil, "DreamRoof_Shingles": roof, "PaintWhite_Trim": trim + skirt, "Glass_Panes": glass, "Plank_Floor": plank, "Wood_Under": under, "Concrete_Foot": foot, "Black_Cord": cord, "Red_Shade": shade, "LampLight_Bulb": bulb}
    if cellar:
        B = -2.85; k = 15; r = (F - B) / k; g = (y1 - y0) / k; X, Y = W - .3, D - .3
        steps = [b(((x0 + x1) / 2, y0 + (i + .5) * g, F - (i + 1) * r - .03), (x1 - x0, g + .03, .06)) for i in range(k - 1)]; risers = [b(((x0 + x1) / 2, y0 + (i + .02) * g, F - (i + .5) * r - .04), (x1 - x0 - .06, .03, r)) for i in range(k)]
        cheek = [bar((x0 + .04, y0, F - .18), (x0 + .04, y1, B + .02), .07, .30)]
        rail = [b((x0 - .02, y, F + .50), (.05, .05, 1.0)) for y in (y0 + .03, (y0 + y1) / 2, y1 - .03)] + [b((x0 - .02, (y0 + y1) / 2, F + 1.0), (.08, y1 - y0, .06), bevel=.012), b((x0 - .02, (y0 + y1) / 2, F + .55), (.03, y1 - y0, .05))] + [b(((x0 + x1) / 2, y1, z), (x1 - x0, .05, h)) for z, h in ((F + 1.0, .06), (F + .55, .05))]
        brick = [b((0, s * (Y + .15), (B + .06) / 2), (2 * X + .6, .3, -B + .06)) for s in (1, -1)] + [b((s * (X + .15), 0, (B + .06) / 2), (.3, 2 * Y, -B + .06)) for s in (1, -1)]
        floor = [b((0, 0, B - .1), (2 * X + .6, 2 * Y + .6, .2))]; joist = [b(((-X + x0) / 2, y, -.02), (x0 + X, .08, .16)) for y in (-3, -2, -1, 0, 1, 2, 3)]
        parts["Wood_Under"] = under + steps + risers + cheek + joist; parts["PaintWhite_Trim"] = trim + skirt + rail; parts["Brick_Cellar"] = brick; parts["Concrete_Foot"] = foot + floor
    out(name, parts, ao=.16, dist=.8)
def DreamHouse(): _dream("DreamHouse", False)
def DreamCellar(): _dream("DreamCellar", True)

def HornPole():
    """A brown wooden post, 6.6 m, with four grey loudspeakers looking everywhere, a box half way up and its cable."""
    reset(); post = [cyl((0, 0, -.4), (0, 0, 6.6), .15, .125, 12)]; horns = []; dark = []; arms = []
    for i in range(4):
        z = 6.15 if i % 2 else 5.65; h = [lathe([(.055, 0), (.075, .10), (.10, .24), (.16, .40), (.26, .54), (.40, .64), (.415, .65), (.40, .66), (.25, .55), (.15, .41), (.09, .25), (.05, .12)], 22)]; m = [cyl((0, 0, .10), (0, 0, .42), .045, .03, 10)]; n = [cyl((0, 0, -.24), (0, 0, .02), .12, .10, 16), cyl((0, 0, -.26), (0, 0, -.23), .10, seg=16)]
        for o in h + m + n: o.data.transform(Matrix.Rotation(math.radians(90 * i + 45), 4, "Z") @ Matrix.Translation((0, -.52, z)) @ Matrix.Rotation(math.radians(84), 4, "X"))
        horns += h; dark += m; arms += n; a = math.radians(90 * i + 45 - 90); d = V((math.cos(a), math.sin(a), 0)); arms += [bar(d * .10 + V((0, 0, z - .22)), d * .55 + V((0, 0, z - .22)), .045), bar(d * .50 + V((0, 0, z - .22)), d * .50 + V((0, 0, z)), .035)]
    bx = [box((0, -.20, 1.75), (.30, .14, .42), bevel=.012)]; cable = [tube([(.05, -.17, 1.95), (.07, -.16, 3.4), (.03, -.15, 4.8), (.05, -.14, 5.7)], [.013] * 4, 6)]; band = [cyl((0, 0, z), (0, 0, z + .05), .155, seg=12) for z in (5.40, 5.90, 1.60)]
    out("HornPole", {"Wood_Post": post, "PipeSteel_Horns": horns, "Black_Throats": dark + cable, "Zinc_Arms": arms + band + bx}, ao=.4, dist=.5)

def OldWaterTower():
    """A wooden tank with a pointed hat on four thin legs, 17 m: it stands on the horizon."""
    reset(); legs = []; br = []; P = lambda s, t, z: (s * (3.0 - z * .10), t * (3.0 - z * .10), z)
    for s in (1, -1):
        for t in (1, -1): legs.append(bar(P(s, t, -.6), P(s, t, 10), .24))
    for z0, z1 in ((.4, 3.6), (3.6, 6.8), (6.8, 9.8)):
        for a, c in (((1, 1), (1, -1)), ((1, -1), (-1, -1)), ((-1, -1), (-1, 1)), ((-1, 1), (1, 1))): br += [bar(P(*a, z0), P(*c, z1), .07), bar(P(*c, z0), P(*a, z1), .07), bar(P(*a, z1), P(*c, z1), .14)]
    deck = [cyl((0, 0, 10), (0, 0, 10.18), 3.1, seg=20)]; tank = [lathe([(0, 10.18), (2.55, 10.18), (2.62, 12), (2.52, 14.2), (0, 14.2)], 28)]; hoops = [ring((0, 0, z), r, .05, (0, 0, 0), 28, 6) for z, r in ((10.7, 2.60), (11.7, 2.64), (12.7, 2.62), (13.7, 2.57))]
    hat = [lathe([(2.85, 14.1), (2.9, 14.16), (1.5, 15.4), (.12, 16.6), (0, 16.7)], 28)]; pipe = [cyl((0, 0, -.5), (0, 0, 10.1), .22, seg=12)]; rail = [ring((0, 0, 11.0), 3.0, .03, (0, 0, 0), 24, 5)] + [cyl((3 * math.cos(i / 12 * T), 3 * math.sin(i / 12 * T), 10.1), (3 * math.cos(i / 12 * T), 3 * math.sin(i / 12 * T), 11.0), .03, seg=5) for i in range(12)]
    out("OldWaterTower", {"Wood_Legs": legs + deck, "Bark_Tank": tank, "RustMetal_Iron": br + hoops + pipe + rail, "DreamRoof_Hat": hat}, ao=.4, dist=1.5)

# ---------------------------------------------------------------- the car park

def ParkColumn():
    """A concrete column, .6 square, 3.1 high, corners knocked about, yellow and black at the bottom."""
    reset(); c = [box((0, 0, 1.55), (.60, .60, 3.1), bevel=.025)]; st = []; bl = []
    for i in range(5): (st if i % 2 == 0 else bl).append(box((0, 0, .15 + i * .22), (.612, .612, .22), bevel=.026))
    head = [box((0, 0, 3.02), (.95, .95, .16), bevel=.02)]; guard = [b((x * .30, y * .30, .60), (.07, .07, 1.1), bevel=.01) for x in (1, -1) for y in (1, -1)]
    out("ParkColumn", {"Concrete_Column": c + head, "LineYellow_Bands": st, "Black_Bands": bl + guard}, ao=.45, dist=.5)

def ParkBarrier():
    """The arm across the way out: a box on the left and 3.4 m of red and white, shut. The arm (PaintWhite_Arm) turns at x -1.7."""
    reset(); bx = [box((-1.9, 0, .52), (.36, .30, 1.04), bevel=.02)]; top = [box((-1.9, 0, 1.06), (.38, .32, .05), bevel=.015)]; base = [b((-1.9, 0, .03), (.5, .44, .06), bevel=.01), b((1.75, 0, .42), (.07, .07, .84)), b((1.75, 0, .86), (.10, .14, .06))]
    arm = [b((0, -.02, .93), (3.5, .045, .10), bevel=.008)]; red = [b((-1.35 + i * .7, -.02, .93), (.35, .049, .104), bevel=.008) for i in range(5)]; lamp = [cyl((-1.9, 0, 1.08), (-1.9, 0, 1.16), .05, seg=14)]; plate = [b((-1.9, -.155, .62), (.22, .01, .30))]
    out("ParkBarrier", {"Yellow_Box": bx, "Zinc_Top": top + base, "PaintWhite_Arm": arm, "Red_Stripes": red, "NeonRed_Lamp": lamp, "Black_Plate": plate}, ao=.4, dist=.4)

def PayMachine():
    """Where you pay before you drive out: a tall blue box with a screen, a slot, buttons and a canopy. Front -Y."""
    reset(); body = [box((0, 0, .88), (.66, .46, 1.60), bevel=.03)]; foot = [b((0, 0, .04), (.72, .50, .08), bevel=.01)]; hood = [b((0, -.10, 1.80), (.80, .74, .06), (-5, 0, 0), .012), b((0, .18, 1.72), (.66, .10, .16))]
    face = [b((0, -.235, 1.05), (.56, .02, 1.0), bevel=.01)]; scr = [b((-.06, -.25, 1.36), (.30, .012, .20), bevel=.004)]; dark = [b((.18, -.25, 1.36), (.09, .014, .03)), b((-.06, -.25, .72), (.24, .02, .12), bevel=.008), b((.18, -.25, 1.12), (.12, .014, .02))] + [text("PAY HERE", (0, -.247, 1.50), .07, deep=.002)]
    btn = [b((-.16 + i * .065, -.252, 1.14 - j * .06), (.045, .014, .04), bevel=.004) for i in range(4) for j in range(3)]; ok = [cyl((.18, -.245, .98), (.18, -.265, .98), .028, seg=14)]; lamp = [b((0, -.40, 1.765), (.5, .06, .015))]
    out("PayMachine", {"PaintBlue_Body": body, "Zinc_Hood": hood + foot + btn, "White_Face": face, "NightGlow_Screen": scr, "Black_Slots": dark, "NeonGreen_Ok": ok, "Light_Lamp": lamp}, ao=.4, dist=.35)

def ParkMirror():
    """A round mirror on the wall for the corner. Back at y 0."""
    reset(); m = [lathe([(0, .10), (.12, .094), (.22, .075), (.31, .035)], 28)]; r = [ring((0, 0, .03), .32, .028, (0, 0, 0), 28, 8)]
    for o in m + r: o.data.transform(Matrix.Translation((0, -.30, 0)) @ Matrix.Rotation(math.radians(90), 4, "X") @ Matrix.Rotation(math.radians(-14), 4, "X"))
    arm = [bar((0, 0, .02), (0, -.30, 0), .035), b((0, -.01, .02), (.14, .02, .20), bevel=.004)]
    out("ParkMirror", {"Chrome_Mirror": m, "NeonOrange_Rim": r, "Zinc_Arm": arm}, ao=.2, dist=.2)

def StripLight():
    """Two tubes under a white tray, 1.5 m along X; hangs from z 0. The tubes: Light_Tubes."""
    reset(); tray = [b((0, 0, -.05), (1.5, .20, .05), bevel=.008), b((0, 0, -.02), (1.3, .07, .04))]; ends = [b((s * .72, 0, -.09), (.04, .18, .06), bevel=.006) for s in (1, -1)]; tb = [cyl((-.70, y, -.095), (.70, y, -.095), .017, seg=10) for y in (.05, -.05)]
    out("StripLight", {"PaintWhite_Tray": tray + ends, "Light_Tubes": tb}, ao=.2, dist=.2)

def WheelStop():
    reset(); c = [loft([[(x, -.09, 0), (x, .09, 0), (x, .06, .11), (x, -.06, .11)] for x in (-.85, .85)])]; y = [b((x, 0, .056), (.16, .15, .116)) for x in (-.6, .6)]
    out("WheelStop", {"Concrete_Stop": c, "LineYellow_Marks": y}, ao=.3, dist=.2)

ALL = [AlmondWater, KeyCard, RoomKey, BigFuse, CarBattery, GasCan, Invitation, TornPage, WayDoor, PalletRack, Transformer, Breaker, Partition, SuburbHouse, Scarecrow, Wheat, DreamHouse, DreamCellar, HornPole, OldWaterTower, ParkColumn, ParkBarrier, PayMachine, ParkMirror, StripLight, WheelStop]
if __name__ == "__main__":
    want = sys.argv[1:]
    for f in ALL:
        if not want or f.__name__ in want: f()

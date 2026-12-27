"""Things for the lab and the mine next door: the frame of the big mirror, the rack with pickaxes and torches, the torch itself.
Run: python make_lab.py [names]   Front = -Y (Unity's +Z)."""
import sys, os, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_planes import *
def rb(at_, size, r=.03, rot=(0, 0, 0)): return box(at_, size, rot, r, 2)
def Flashlight():
    """A miner's torch with its head at a right angle: you hold it like a handle and it shines where your fist points. Origin: the grip."""
    reset(); body = [lathe([(0, -.082), (.019, -.082), (.0215, -.078), (.0215, -.070), (.0190, -.066), (.0190, .030), (.0225, .036), (.0225, .062), (.018, .070), (0, .070)], 20)]
    ribs = [ring((0, 0, -.058 + i * .0095), .0190, .0016, a=20, b=6) for i in range(9)]
    head = [cyl((0, .020, .050), (0, -.022, .050), .0215, .0225, seg=20), cyl((0, -.018, .050), (0, -.046, .050), .024, .031, seg=24)]
    rim = [ring((0, -.048, .050), .0300, .0036, rot=(90, 0, 0), a=28, b=8), ring((0, -.030, .050), .0275, .0018, rot=(90, 0, 0), a=24, b=6)]
    lens = [cyl((0, -.0455, .050), (0, -.0480, .050), .0275, seg=24)]; cup = [cyl((0, -.030, .050), (0, -.045, .050), .010, .026, seg=20)]
    knob = [cyl((0, .012, .068), (0, .012, .077), .0075, seg=14)]; clip = [bar((0, .0205, .055), (0, .0250, .048), .009, .003), bar((0, .0250, .048), (0, .0245, -.030), .009, .003)]
    loop = [ring((0, 0, -.090), .009, .0018, rot=(0, 90, 0), a=16, b=6)]
    out("Flashlight", {"PaintYellow_Body": body, "Rubber_Ribs": ribs + knob, "PaintYellow_Head": head, "HullDark_Rim": rim, "Light_Lens": lens, "Steel_Cup": cup + clip + loop}, dist=.05, sharp=30)
def MineRack():
    """What hangs at the entrance of the mine: place for a pickaxe on the right, a bag on the left and torches along the top. 1.9 m wide, its back at y = .1."""
    reset(); rng = random.Random(2); W = []; I = []; bolts = []
    for i in range(6): z = .30 + i * .215; W.append(rb((rng.uniform(-.012, .012), .055, z), (1.74 + rng.uniform(-.03, .03), .036, .200), .008, (rng.uniform(-.006, .006), 0, rng.uniform(-.007, .007))))
    posts = [rb((s * .88, .045, .82), (.115, .125, 1.64), .014) for s in (-1, 1)] + [rb((s * .88, -.01, .045), (.19, .52, .09), .016) for s in (-1, 1)] + [rb((0, .03, 1.60), (2.02, .19, .085), .014, (0, 0, .004))]
    braces = [beam((s * .88, -.22, .08), (s * .88, .0, .52), .026, 8) for s in (-1, 1)]
    for s in (-1, 1):
        for z in (.36, .84, 1.32): I.append(rb((s * .88, -.022, z), (.135, .012, .060), .003)); bolts += [cyl((s * .88 + q * .045, -.020, z), (s * .88 + q * .045, -.040, z), .011, seg=6) for q in (-1, 1)]
    pegs = []
    for x in (-.46, -.32): pegs += [cyl((x, .05, .98), (x, -.155, .995), .0145, seg=10), ball((x, -.160, .996), .021, sub=2)]   # the pickaxe
    pegs += [cyl((.40, .05, .93), (.40, -.10, .945), .014, seg=10), ball((.40, -.105, .946), .021, sub=2)]                         # the bag
    shelf = [rb((0, -.035, 1.235), (1.62, .20, .028), .006)]; holes = [ring((-.54 + i * .27, -.055, 1.252), .034, .0065, a=20, b=6) for i in range(5)]
    straps = [bar((s * .60, .04, 1.13), (s * .60, -.12, 1.222), .035, .008) for s in (-1, 1)]
    rope = [tube([(.62 + .085 * math.cos(a) * (1 - .1 * k), .02 - .012 * k, .62 + .115 * math.sin(a)) for a in [i * T / 18 for i in range(19)]], [.0085] * 19, 6) for k in range(3)] + [cyl((.62, .05, .735), (.62, -.06, .742), .012, seg=8)]
    lamp = [cyl((0, -.06, 1.70), (0, -.06, 1.80), .050, .058, seg=18)]; cage = [ring((0, -.06, z), .064, .005, a=20, b=6) for z in (1.68, 1.745, 1.81)] + [beam((.064 * math.cos(k * T / 6), -.06 + .064 * math.sin(k * T / 6), 1.67), (.064 * math.cos(k * T / 6), -.06 + .064 * math.sin(k * T / 6), 1.82), .0045) for k in range(6)] + [lathe([(0, 1.905), (.018, 1.885), (.060, 1.845), (.074, 1.815), (0, 1.815)], 20), cyl((0, -.06, 1.640), (0, -.06, 1.672), .072, seg=20)]
    cage[-2].location = (0, -.06, 0)
    out("MineRack", {"Plank_Back": W, "Wood_Posts": posts + braces, "Rust_Iron": I + straps, "Steel_Bolts": bolts, "Wood_Pegs": pegs, "Plank_Shelf": shelf, "Rubber_Holes": holes, "Rope_Coil": rope, "Light_Lamp": lamp, "HullDark_Cage": cage}, dist=.35)
def HallMirror():
    """The frame of the mirror in the lab: 4.6 by 3.1 m of glass, origin = the middle of the glass. It covers whatever the wall behind it does."""
    reset(); w, h, d = 2.3, 1.55, .36; f = .13
    def frame(o, i, y0, y1):   # a rounded frame
        def loop(k, y): return [(sx * (w + k) - sx * c * math.cos(t), y, sz * (h + k) - sz * c * math.sin(t)) for sx, sz, ts in ((1, 1, (0, 45, 90)), (-1, 1, (90, 45, 0)), (-1, -1, (0, 45, 90)), (1, -1, (90, 45, 0))) for t in [math.radians(x) for x in ts] for c in (0,)]
        return [b((0, (y0 + y1) / 2, s * (h + (o + i) / 2)), (2 * (w + o), y1 - y0, o - i), bevel=.022) for s in (-1, 1)] + [b((s * (w + (o + i) / 2), (y0 + y1) / 2, 0), (o - i, y1 - y0, 2 * (h + i)), bevel=.022) for s in (-1, 1)]
    outer = frame(f, 0, -.055, d); inner = frame(.028, 0, -.075, -.045); glow = frame(.062, .040, -.068, -.050)
    back = [b((0, d / 2 + .01, 0), (2 * w, d - .02, 2 * h))]
    corner = [rb((sx * (w + .065), -.05, sz * (h + .065)), (.20, .05, .20), .02) for sx in (-1, 1) for sz in (-1, 1)]; bolt = [cyl((sx * (w + .065 + a * .055), -.070, sz * (h + .065 + c * .055)), (sx * (w + .065 + a * .055), -.082, sz * (h + .065 + c * .055)), .012, seg=6) for sx in (-1, 1) for sz in (-1, 1) for a, c in ((1, 1), (-1, 1), (1, -1))]
    seams = [b((x, -.057, s * (h + .096)), (.006, .008, .05)) for x in (-1.5, -.5, .5, 1.5) for s in (-1, 1)]
    out("HallMirror", {"Hull_Frame": outer, "HullDark_Back": back + seams, "Steel_Inner": inner + bolt, "LabGlow_Line": glow, "HullDark_Corners": corner}, dist=.5)
if __name__ == "__main__":
    for n in sys.argv[1:] or ["Flashlight", "MineRack", "HallMirror"]: globals()[n]()

"""What the finishers need (Runtime/Visual/Film.cs): a shark, a woodchipper, a spine, a cherry with cream, a block of ice, a home plate.
Run: python3 tools/blender/make_films.py [Name ...]   (pip install bpy).  Front = -Y (Unity's +Z)."""
import os, sys, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
from kit import _only
from make_props import cyl, lathe, done
from make_deep import facet, slim


def Shark():
    """Four metres of it, coming up out of the floor: nose = +Z, belly = -Y. The jaw hangs on its own joint."""
    reset()
    back = fuse([tube([(0, .10, -1.9), (0, .12, -1.0), (0, .08, 0), (0, .02, .9), (0, -.02, 1.45), (0, -.05, 1.92)], [.16, .42, .60, .55, .40, .10], 18),
                 ball((0, .02, 1.0), (.55, .50, .62)), both(ball((.26, -.10, 1.28), (.20, .16, .26)))], "Shark_Body", .035, 3, 2600, .006, 6)
    fin = fuse([tube([(0, .55, .25), (0, .92, -.05), (0, 1.22, -.42)], [.22, .14, .02], 8)], "f", .03, 2, 260); fin.data.transform(Matrix.Diagonal((.38, 1, 1, 1)))
    side = both(tube([(.48, .02, .28), (.95, -.02, .0), (1.38, .02, -.42)], [.24, .16, .02], 8))
    for o in flat(side): o.data.transform(Matrix.Translation((0, .0, 0)) @ Matrix.Diagonal((1, .34, 1, 1)))
    fins = join([fin] + flat(side), "Shark_Fins")
    # The mouth: a black hole with a red edge, and rows of teeth all the way round.
    mz, my, rx, rz = 1.02, -.40, .37, .44
    gum = ring((0, my - .02, mz), .37, .085, (68, 0, 0), 26, 8); gum.data.transform(Matrix.Translation(V((0, 0, mz))) @ Matrix.Diagonal((1, 1, 1.12, 1)) @ Matrix.Translation(V((0, 0, -mz)))); gum.name = "GnashMouth_Gum"
    hole = ball((0, my + .02, mz - .02), (.345, .17, .41), sub=3); hole.name = "Darkness_Throat"
    teeth = []
    for row, (r, l) in enumerate(((.36, .15), (.30, .11))):
        for i in range(22):
            a = i / 22 * 2 * math.pi + row * .14
            p = V((r * math.sin(a), my - .06 + row * .05, mz + r * 1.12 * math.cos(a)))
            inward = V((-math.sin(a), 0, -math.cos(a)))
            teeth.append(cone(p, p + inward * l * .55 + V((0, -l, 0)), .036, .002, 5))
    teeth = join(teeth, "Teeth_Rows")
    eyes = join(both(ball((.43, -.10, 1.34), (.05, .06, .06), sub=2)), "Eye_Shark")
    gills = join([tube([(s * .56, -.14, .38 - i * .10), (s * .605, .04, .40 - i * .10), (s * .55, .22, .38 - i * .10)], [.008, .016, .006], 6) for s in (1, -1) for i in range(5)], "Darkness_Gills")
    def skin(p, n):
        white = step(-.02, -.22, p.y + noise.noise(p * 3) * .06 + n.y * .12)
        k = .82 + noise.fractal(p * 5, 1, 2, 3) * .25
        return mix((.46 * k, .55 * k, .64 * k), (1, 1, .97), white)
    slim([back], 2400)
    out = [back, fins, gum, hole, teeth, eyes, gills]
    shade(out, {"Shark_Body": skin, "Shark_Fins": skin}, ao=.45, dist=.35); export("Shark", out)


def Chipper():
    """A garden woodchipper the size of a van: the hopper is at +Y... you go in there. It comes out at the spout, front (-Y), up high."""
    reset()
    body = join([box((0, .1, 1.15), (1.15, 1.5, 1.0), bevel=.06), box((0, -.25, 1.75), (.9, .7, .35), bevel=.05)], "Orange_Body")
    # The hopper: four slanting plates that get wider outwards.
    plates = []
    for s in (1, -1):
        plates.append(box((s * .72, 1.35, 1.45), (.05, 1.25, 1.15), (0, 0, s * -17), .01))
    plates += [box((0, 1.35, .84), (1.4, 1.3, .05), (12, 0, 0), .01), box((0, 1.15, 2.0), (1.35, .75, .05), (-24, 0, 0), .01)]
    hop = join(plates, "Yellow_Hopper")
    roll = []
    for z in (1.22, 1.62):
        roll.append(cyl((-.5, .88, z), (.5, .88, z), .15, seg=18))
        for i in range(8):
            a = i / 8 * 2 * math.pi
            for x in (-.42, -.25, -.08, .08, .25, .42):
                d = V((0, math.sin(a + x * 3), math.cos(a + x * 3))); roll.append(cone(V((x, .88, z)) + d * .13, V((x, .88, z)) + d * .235, .035, .004, 5))
    top = join(roll[len(roll) // 2:], "Iron_RollTop"); pivot(top, (0, .88, 1.62)); low = join(roll[:len(roll) // 2], "Iron_RollLow"); pivot(low, (0, .88, 1.22))
    dark = box((0, .8, 1.42), (1.02, .35, .92), bevel=0); dark.name = "Darkness_Hole"
    spout = tube([(0, -.35, 1.85), (0, -.42, 2.5), (0, -.62, 2.85), (0, -1.05, 2.92), (0, -1.35, 2.75)], [.23, .22, .22, .20, .20], 14); spout.name = "Orange_Spout"
    lid = ring((0, -1.36, 2.745), .205, .03, (50, 0, 0), 18, 6); lid.name = "Black_Lip"
    wheels = []
    for s in (1, -1):
        wheels += [cyl((s * .62, .15, .42), (s * .86, .15, .42), .42, seg=22, bevel=.05)]
    wheels = join(wheels, "Rubber_Wheels"); hubs = join([cyl((s * .85, .15, .42), (s * .89, .15, .42), .20, seg=14) for s in (1, -1)], "Metal_Hubs")
    bar = join([tube([(0, -.6, .75), (0, -1.6, .60), (0, -1.9, .60)], [.06, .06, .06], 8), tube([(0, -1.75, .6), (0, -1.75, .05)], [.04, .04], 8), box((0, -1.75, .03), (.3, .3, .05), bevel=.01)] + [box((s * .4, .15, .55), (.1, 1.2, .14), bevel=.01) for s in (1, -1)], "Gunmetal_Frame")
    warn = join([box((s * .582, -.1, 1.32), (.012, .55, .40), bevel=0) for s in (1, -1)], "Yellow_Sign"); bang = join([box((s * .592, -.1, 1.37), (.012, .06, .20), bevel=0) for s in (1, -1)] + [box((s * .592, -.1, 1.20), (.012, .06, .06), bevel=0) for s in (1, -1)], "Black_Bang")
    engine = join([box((0, -.62, 1.05), (.8, .35, .7), bevel=.04)] + [box((0, -.81, .82 + i * .12), (.7, .04, .05), bevel=.005) for i in range(5)] + [tube([(.3, -.7, 1.4), (.3, -.72, 1.9), (.3, -.8, 2.05)], [.05, .05, .05], 8)], "Black_Engine")
    done("Chipper", [body, hop, top, low, dark, spout, lid, wheels, hubs, bar, warn, bang, engine], ao=.55, dist=.4)


def Spine():
    """Hangs from a torn-off head: origin = the neck, down = -Z. About 45 cm, with the shreds still on."""
    reset()
    bones, wet = [], []
    y = lambda t: .035 * math.sin(t * 5.2) - .02
    for i in range(13):
        t = i / 12; z = -.03 - t * .42; k = 1.12 - .35 * t; p = V((.012 * math.sin(i * 1.7), y(t), z))
        bones += [ball(p, (.024 * k, .020 * k, .0135 * k), sub=2), cone(p + V((0, .012, 0)), p + V((0, .052 * k, -.012)), .010, .003, 6)] + [cone(p, p + V((s * .044 * k, .014, -.004)), .009, .003, 6) for s in (1, -1)]
        if 1 < i < 7:
            for s in (1, -1): bones.append(tube([p, p + V((s * .055, .012, -.010)), p + V((s * .085, -.020, -.028)), p + V((s * .070, -.052, -.040))][:3 if (i + s) % 3 else 4], [.007, .007, .006, .003][:3 if (i + s) % 3 else 4], 6))
        wet.append(ball(p + V((0, 0, -.017 * k)), (.020 * k, .017 * k, .008 * k), sub=1))
    rng = random.Random(3)
    for i in range(9):
        a = i / 9 * 2 * math.pi; r = .045; l = .05 + rng.random() * .09
        wet.append(tube([(r * math.cos(a), r * math.sin(a), .01), (r * 1.1 * math.cos(a), r * 1.1 * math.sin(a), -l * .5), (r * .8 * math.cos(a), r * .8 * math.sin(a), -l)], [.012, .008, .002], 5))
    cord = tube([(.0, y(i / 8) + .004, -.02 - i / 8 * .50) for i in range(9)], [.006] * 9, 5); cord.name = "Nerve_Cord"
    out = [slim([join(bones, "Bone_Spine")], 1500)[0], join(wet, "Flesh_Spine"), cord]
    def red(p, n): return mix((1, 1, 1), (.62, .16, .14), step(-.12, .30, noise.fractal(p * 26, 1, 2, 3)))
    shade(out, {"Bone_Spine": red}, ao=.7, dist=.05); export("Spine", out)


def Cherry():
    """What goes on top: a swirl of cream with a cherry, sprinkles and a wafer. 1 m across: the game makes it the size it needs."""
    reset()
    pts, rad = [], []
    for i in range(64):
        t = i / 63; a = t * 3.6 * 2 * math.pi; r = .36 * (1 - t) ** .8
        pts.append((r * math.cos(a), r * math.sin(a), .10 + t * .52)); rad.append(.15 * (1 - t * .72))
    cream = fuse([tube(pts, rad, 10), ball((0, 0, .12), (.40, .40, .13))], "White_Cream", .022, 3, 2200)
    cherry = ball((0, 0, .82), (.17, .17, .155), sub=3); cherry.name = "Ruby_Cherry"
    stem = tube([(0, 0, .95), (.02, .02, 1.10), (.09, .05, 1.26)], [.014, .011, .016], 7); stem.name = "Green_Stem"
    rng = random.Random(8); bits = {"Blue": [], "Pink": [], "Yellow": []}
    for i in range(54):
        a, z = rng.random() * 6.28, rng.random(); r = .47 * (1 - z) ** .8 + .02; p = V((r * math.cos(a), r * math.sin(a), .16 + z * .5)); d = V((rng.random() - .5, rng.random() - .5, rng.random() - .5)).normalized() * .032
        bits[("Blue", "Pink", "Yellow")[i % 3]].append(cyl(p - d, p + d, .012, seg=5))
    waf = box((.26, .14, .62), (.05, .20, .62), (0, 24, 20), .01); waf.name = "Desk_Wafer"
    done("Cherry", [cream, cherry, stem, waf] + [join(v, k + "_Sprinkles") for k, v in bits.items()], ao=.35)


def IceBlock():
    """A monkey-sized block of clear ice with a frosty foot. Origin = the floor."""
    reset()
    rng = random.Random(4)
    b = box((0, 0, .47), (.72, .62, .94), bevel=.05, seg=2)
    for v in b.data.vertices: v.co += V((rng.random() - .5, rng.random() - .5, rng.random() - .5)) * .045
    b = facet([b], "ClearIce_Block", 8)
    foot = join([cone((.38 * math.cos(a), .33 * math.sin(a), -.02), ((.46 + rng.random() * .1) * math.cos(a), (.42 + rng.random() * .1) * math.sin(a), .10 + rng.random() * .22), .10, .01, 5) for a in [i / 15 * 6.28 for i in range(15)]], "Ice_Foot")
    drip = join([cone((x * .36, y * .31, .93), (x * .40, y * .35, .93 - l), .035, .003, 5) for x, y, l in ((1, .3, .3), (1, -.5, .2), (-1, .6, .25), (-1, -.2, .34), (.4, 1, .2), (-.5, 1, .3), (.1, -1, .24), (-.6, -1, .18))], "Ice_Drips")
    shade([b, foot, drip], ao=.3, dist=.2); export("IceBlock", [b, foot, drip])


ALL = [Shark, Chipper, Spine, Cherry, IceBlock]
if __name__ == "__main__":
    want = sys.argv[1:]
    for f in ALL:
        if not want or f.__name__ in want: f()

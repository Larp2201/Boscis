"""Pipe Dreams: the heavy doors you hide behind, and the hand that comes round the corner. Run: python make_pipes.py [names]"""
import sys, os, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
from make_lab import flatbox


def PipeDoor():
    """A steel door, 1.26 x 2.04 m. The hinge is at the origin, the leaf runs along -x, the inside of the room is at -y. The wheel goes right through it."""
    reset(); W, H = 1.26, 2.04
    plate = [flatbox((-W / 2, 0, H / 2 + .01), (W, .055, H - .02), .012)]
    for s in (1, -1): # a frame of thick strips, two crossbars, a row of rivets
        y = s * .036
        plate += [flatbox((-W / 2, y, z), (W - .02, .03, .11), .008) for z in (.09, .62, 1.48, H - .07)] + [flatbox((x, y, H / 2), (.10, .03, H - .04), .008) for x in (-.07, -W + .07)]
        plate += [ball((x, s * .053, z), .013, sub=1) for z in (.09, .62, 1.48, H - .07) for x in [-.12 - i * .17 for i in range(7)]]
    hinge = [cone((.015, -.03, z), (.015, -.03, z + .2), .032, .032, 10) for z in (.25, 1.62)]
    glass = [flatbox((-W / 2, 0, 1.76), (.34, .075, .13), .01)]
    bars = [cone((-W / 2 + .02, -.065, z), (-W - .05, -.065, z), .022, .022, 8) for z in (.80, 1.05, 1.30)] + [flatbox((-W + .12, -.062, z), (.06, .05, .08), .006) for z in (.80, 1.05, 1.30)]
    P = (-W / 2, 0, 1.05); wheel = []
    for s in (1, -1):
        y = s * .15
        wheel += [ring((P[0], y, P[2]), .165, .019, (90, 0, 0), 22, 8), cone((P[0], y, P[2]), (P[0], s * .02, P[2]), .026, .034, 10), ball((P[0], y + s * .01, P[2]), .036, sub=2)]
        for k in range(3):
            a = k * math.tau / 3 + .3; wheel.append(tube([(P[0], y, P[2]), (P[0] + math.cos(a) * .16, y, P[2] + math.sin(a) * .16)], [.014, .012], 6))
    a = join(plate + hinge, "PipeRust_Leaf"); b = join(bars, "PipeSteel_Bolts"); c = join(wheel, "Red_Wheel"); d = join(glass, "Black_Slit"); pivot(c, P)
    shade([a, b, c, d], ao=.5, dist=.15); export("PipeDoor", [a, b, c, d])


def WireHand():
    """Long fingers of black wire that come round a corner. The corner's edge is the z axis: the wall you see is y = 0 at x < 0, the arm is behind it at x > 0, y > 0."""
    reset(); rng = random.Random(4); out = []
    def bent(pts, r0, r1, off):
        p = [V(pts[0])]
        for i in range(1, len(pts)):
            a, b = V(pts[i - 1]), V(pts[i]); m = (a + b) / 2 + V([rng.uniform(-off, off) for _ in range(3)]); p += [m, b]
        n = len(p); return tube(p, [r0 + (r1 - r0) * i / (n - 1) for i in range(n)], 7)
    for i, (z, long, up) in enumerate(((.13, .30, .05), (.055, .40, .02), (-.02, .43, -.015), (-.09, .36, -.055))): # four fingers
        for k in range(2):
            o = .012 * k
            out.append(bent([(.045, .16, z * .55), (.03 + o, .02, z * .8), (-.035, -.055 - o, z), (-long * .42, -.105 + o, z + up * .5), (-long * .74, -.05, z + up * .9), (-long, -.004, z + up)], .016 - .004 * k, .004, .006))
    out.append(bent([(.05, .14, -.05), (.035, .03, -.15), (-.04, -.05, -.20), (-.13, -.045, -.235), (-.19, -.004, -.25)], .017, .004, .006)) # and a thumb
    for k in range(4): # the arm goes back into the dark
        o = k * math.tau / 4; dx, dz = math.cos(o) * .02, math.sin(o) * .03
        out.append(bent([(.05 + dx, .12, dz), (.075 + dx, .34, -.05 + dz), (.07 + dx * .6, .62, -.02 + dz), (.12 + dx, .95, -.18 + dz)], .015, .012, .02))
    for t in range(5): out.append(tube([(.05 + math.cos(a) * .045, .10 + .028 * t + .01 * math.sin(a * 2), math.sin(a) * (.085 - .008 * t)) for a in [math.tau * i / 12 for i in range(13)]], [.009] * 13, 6)) # wound round the palm
    o = join(out, "Wire_Hand"); thin(o, 3600); shade([o], ao=.4, dist=.08); export("WireHand", [o])


if __name__ == "__main__":
    want = sys.argv[1:]
    for f in (PipeDoor, WireHand):
        if not want or f.__name__ in want: f()

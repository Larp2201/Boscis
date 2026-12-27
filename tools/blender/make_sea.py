"""What the pirates meet at sea: chests, holes in the deck, rocks, a whale.
Run: python3 tools/blender/make_sea.py [Name ...]   Front = -Y (Unity's +Z)."""
import os, sys, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
from make_props import cyl, lathe, crisp, speck
from make_town import mesh
from make_island import b, at, beam, bar, out, dome
from make_places import _slab, _cut, done
from mathutils import Vector
T = math.tau

def LootChest():
    """A shut chest you can carry, 0.62 wide: round lid, iron bands, a lock, two rope handles. Origin in its middle."""
    reset(); w, d, h = .31, .21, .20
    body = [b((0, -d + .02 + i * (2 * d - .04) / 5, -h * .5 + .0), (2 * w, (2 * d - .04) / 5 - .006, h), bevel=.006) for i in range(6)]
    n = 7; lid = []
    for i in range(n):
        a0, a1 = math.pi * i / n + .02, math.pi * (i + 1) / n - .02; r0, r1 = d + .01, d - .025
        v = [(x, -r * math.cos(a), r * .72 * math.sin(a) + .004) for x in (-w - .006, w + .006) for r, a in ((r0, a0), (r0, a1), (r1, a1), (r1, a0))]
        lid.append(mesh("l", v, [(0, 1, 2, 3)[::-1], (4, 5, 6, 7), (0, 4, 5, 1)[::-1], (1, 5, 6, 2)[::-1], (2, 6, 7, 3)[::-1], (3, 7, 4, 0)[::-1]]))
    ends = [_slab([(d * .98 * math.cos(math.pi * i / 10), d * .70 * math.sin(math.pi * i / 10)) for i in range(11)], .02) for s in (0, 1)]
    for s, o in zip((-1, 1), ends): o.data.transform(Matrix.Translation(V((s * (w - .012), 0, .002))))
    band = []
    for x in (-w + .05, w - .05):
        for i in range(12):
            a0, a1 = math.pi * i / 12, math.pi * (i + 1) / 12; p = lambda a: (x, -(d + .018) * math.cos(a), (d + .018) * .72 * math.sin(a) + .004); band.append(bar(p(a0), p(a1), .05, .012))
        band += [b((x, s * (d + .012), -h * .5), (.05, .012, h + .012), bevel=.002) for s in (1, -1)] + [b((x, 0, -h - .006), (.05, 2 * d + .03, .012), bevel=.002)]
    band += [b((0, s * (d + .012), -.012), (2 * w + .02, .012, .034), bevel=.002) for s in (1, -1)] + [ball((x + e * .014, -d - .02, z), .007, sub=1) for x in (-w + .05, w - .05) for e in (1, -1) for z in (-.05, -.10, -.15)]
    lock = [b((0, -d - .022, -.03), (.09, .022, .10), bevel=.008), ring((0, -d - .03, -.03), .016, .005, (90, 0, 0), 12, 5)]
    rope = [tube([(s * (w + .005), -.07, -.05), (s * (w + .05), -.055, -.085), (s * (w + .062), 0, -.10), (s * (w + .05), .055, -.085), (s * (w + .005), .07, -.05)], [.011] * 5, 7) for s in (1, -1)]
    out("LootChest", {"Wood_Planks": body, "Leather_Lid": lid + ends, "Gunmetal_Bands": band, "OldGold_Lock": lock, "Rope_Handles": rope}, ao=.4, dist=.12)

def DeckHole():
    """Where a cannonball came through: a black hole of 0.75 m with broken planks round it. Lies on z = 0."""
    reset(); r = random.Random(4)
    hole = [mesh("h", [(0, 0, .008)] + [(q * math.cos(i / 18 * T), q * math.sin(i / 18 * T), .008) for i in range(18) for q in [.30 + .07 * math.sin(i * 2.7)]], [(0, i + 1, (i + 1) % 18 + 1) for i in range(18)])]
    spl = []
    for i in range(30):
        a = i / 30 * T + r.uniform(-.05, .05); l = r.uniform(.12, .30); w = r.uniform(.025, .055); up = r.uniform(.03, .24); c, s = math.cos(a), math.sin(a); k = .37 + r.uniform(-.02, .05)
        p = lambda q, e, z: (c * q - s * e, s * q + c * e, z); t = k - l * .55
        spl.append(mesh("s", [p(k + .12, -w, .004), p(k + .12, w, .004), p(k + .12, w, .03), p(k + .12, -w, .03), p(k - .05, -w * .8, up * .3), p(k - .05, w * .8, up * .3), p(k - .05, w * .8, up * .3 + .022), p(k - .05, -w * .8, up * .3 + .022), p(t, r.uniform(-w, w) * .5, up)],
                        [(0, 1, 5, 4)[::-1], (3, 2, 6, 7), (0, 3, 7, 4), (1, 2, 6, 5)[::-1], (4, 5, 8)[::-1], (7, 6, 8), (4, 7, 8), (5, 6, 8)[::-1], (0, 1, 2, 3)]))
    loose = [b((x, y, .025), (.30, .06, .022), (0, 0, z), bevel=.004) for x, y, z in ((.62, .2, 40), (-.58, -.3, -25), (.1, -.66, 80))]
    drips = [ball((.30 * math.cos(a) + .05, .30 * math.sin(a), .012), (.10, .07, .01), sub=2) for a in (.4, 2.0, 3.6, 5.2)]
    out("DeckHole", {"Black_Hole": hole, "Plank_Splinters": spl + loose, "Drop_Puddle": drips}, ao=.5, dist=.2)

def PatchBoards():
    """Four boards nailed across: Wood_Board0..3, each about 0.95 long. Lies on z = 0 (stand it up for a window)."""
    reset(); parts = {}; nails = []
    for i, (x, y, z, l) in enumerate(((0, .27, 6, .98), (0, -.24, -5, .96), (.03, .02, -14, 1.02), (0, 0, 62, .92))):
        h = .028 + i * .013; o = b((x, y, h), (l, .17, .026), (0, 0, z), bevel=.005); a = math.radians(z)
        n = [cyl((x + e * l * .43 * math.cos(a) - q * math.sin(a), y + e * l * .43 * math.sin(a) + q * math.cos(a), h), (x + e * l * .43 * math.cos(a) - q * math.sin(a), y + e * l * .43 * math.sin(a) + q * math.cos(a), h + .021), .010, seg=8) for e in (1, -1) for q in (-.045, .045)]
        parts["Wood_Board%d" % i] = [o]; parts["Gunmetal_Nails%d" % i] = n
    out("PatchBoards", parts, ao=.35, dist=.1)

def SeaRocks():
    """Black teeth sticking out of the sea, 9 m wide, with foam at their feet. The sea is z = 0."""
    reset(); r = random.Random(9); rocks = []
    for x, y, h, w in ((0, 0, 5.2, 1.7), (2.3, .8, 3.4, 1.3), (-2.1, -.5, 3.9, 1.4), (-3.6, 1.0, 1.8, 1.0), (3.9, -.7, 1.6, 1.1), (.8, -1.9, 1.5, 1.0)):
        rows = []; n = 9; lx, ly = r.uniform(-.18, .18), r.uniform(-.15, .15)
        for j in range(6):
            t = j / 5; q = w * (1 - t) ** .75 + .10; rows.append([(x + lx * h * t + q * r.uniform(.78, 1.2) * math.cos(i / n * T), y + ly * h * t + q * r.uniform(.78, 1.2) * math.sin(i / n * T), -1.2 + (h + 1.2) * t) for i in range(n)])
        v = [p for w_ in rows for p in w_] + [(x + lx * h, y + ly * h, h + .25)]
        f = [(j * n + i, j * n + (i + 1) % n, j * n + n + (i + 1) % n, j * n + n + i) for j in range(5) for i in range(n)] + [(5 * n + i, 5 * n + (i + 1) % n, 6 * n) for i in range(n)]
        rocks.append(mesh("r", v, f))
    foam = [ring((x, y, .02), w, .16, (0, 0, 0), 22, 5) for x, y, w in ((0, 0, 1.9), (2.3, .8, 1.5), (-2.1, -.5, 1.6), (-3.6, 1.0, 1.15), (3.9, -.7, 1.25), (.8, -1.9, 1.15))]
    for o in foam: o.data.transform(Matrix.Diagonal((1, 1, .35, 1)))
    out("SeaRocks", {"Basalt_Rocks": rocks, "Snow_Foam": foam}, ao=.6, dist=1.2, sharp=20)

def Whale():
    """A humpback, 13 m, head towards -Y; origin in its middle. Tail and fins have joints."""
    reset(); prof = [(-6.4, .05, .05, .0), (-6.1, .65, .55, .05), (-5.2, 1.25, 1.15, .05), (-3.6, 1.65, 1.6, .0), (-1.6, 1.8, 1.8, -.05), (.6, 1.6, 1.6, .0), (2.6, 1.05, 1.1, .15), (4.2, .55, .62, .3), (5.4, .28, .34, .36)]; n = 24
    v, f = [], []
    for y, rx, rz, z in prof: v += [(rx * math.cos(i / n * T), y, z + rz * math.sin(i / n * T)) for i in range(n)]
    for j in range(len(prof) - 1):
        for i in range(n): f.append((j * n + i, j * n + (i + 1) % n, j * n + n + (i + 1) % n, j * n + n + i))
    f += [tuple(range(n))[::-1], tuple(range((len(prof) - 1) * n, len(prof) * n))]
    body = mesh("w", v, f); m = body.modifiers.new("s", "SUBSURF"); m.levels = 1; bpy.context.view_layer.objects.active = body; bpy.ops.object.modifier_apply(modifier="s")
    belly = []  # pale grooves under the chin
    for i in range(9):
        a = -T / 4 + (i - 4) * .17; pts = []
        for y, rx, rz, z in prof[1:6]: pts.append(((rx * 1.0) * math.cos(a), y, z + rz * 1.0 * math.sin(a)))
        belly.append(tube(pts, [.05, .10, .12, .11, .03], 6))
    bump = [ball((s * .55 * (1 - k * .12), -5.6 + k * .55, .78 + k * .22), .09, sub=1) for s in (1, -1) for k in range(4)] + [ball((0, -5.4 + k * .6, 1.10 + k * .16), .10, sub=1) for k in range(4)]
    back = [mesh("d", [(-.09, 1.6, 1.42), (.09, 1.6, 1.42), (-.05, 2.9, 1.2), (.05, 2.9, 1.2), (0, 2.75, 1.95), (0, 2.35, 1.9)], [(0, 1, 5), (0, 5, 4, 2), (1, 3, 4, 5), (2, 4, 3), (0, 2, 3, 1)])]
    eyes = [ball((s * 1.34, -4.5, -.25), .10, sub=2) for s in (1, -1)]; white = [ball((s * 1.29, -4.5, -.25), .14, sub=2) for s in (1, -1)]
    def fin(P, th): 
        up = [(x, y, z + th * (0 if i in (0, len(P) - 1) else 1)) for i, (x, y, z) in enumerate(P)]; lo = [(x, y, z - th * (0 if i in (0, len(P) - 1) else 1)) for i, (x, y, z) in enumerate(P)]; q = len(P)
        return mesh("f", up + lo, [tuple(range(q)), tuple(range(q, 2 * q))[::-1]] + [(i, i + q, (i + 1) % q + q, (i + 1) % q) for i in range(q)])
    L = [(1.3, -2.9, -.7), (2.3, -2.9, -1.0), (3.6, -2.2, -1.35), (4.5, -1.1, -1.55), (4.3, -.9, -1.55), (3.2, -1.5, -1.3), (2.1, -1.8, -1.0), (1.3, -1.8, -.75)]
    fl = fin(L, .10); fr = fin([(-x, y, z) for x, y, z in L][::-1], .10)
    F = [(0, 5.2, .36), (.5, 5.2, .36), (1.5, 5.7, .40), (2.5, 6.7, .48), (2.2, 6.75, .48), (1.1, 6.45, .42), (0, 6.15, .36)]; tail = [fin(F, .09), fin([(-x, y, z) for x, y, z in F][::-1], .09)]
    out("Whale", {"Whaleskin_Whale": [body, back], "Bone_Belly": belly + white, "Black_Eyes": eyes, "Moss_Bumps": bump, "Whaleskin_FinL": [fl], "Whaleskin_FinR": [fr], "Whaleskin_Tail": tail}, pivots={"Whaleskin_FinL": (1.3, -2.4, -.7), "Whaleskin_FinR": (-1.3, -2.4, -.7), "Whaleskin_Tail": (0, 5.2, .36)}, ao=.5, dist=1.4, sharp=40)

ALL = [LootChest, DeckHole, PatchBoards, SeaRocks, Whale]
if __name__ == "__main__":
    want = sys.argv[1:]
    for f in ALL:
        if not want or f.__name__ in want: f()

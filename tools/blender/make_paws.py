"""Your own hands and arms when you play a monster: Paw<Monster> and Arm<Monster>. Only you see these; everybody else sees the whole monster.
Run: python make_paws.py [Monster ...]

They fit where the monkey's hand and ArmSeg fit (make_characters.py), so the game bends them the same way (HandRig in Avatar/Hand.cs):
- a paw is a RIGHT hand, palm down, fingers to -Y, the palm in the origin; Limb_ = its hand's skin, Eye_ = its nails, Fur_ = its arm's skin
- the fingers start in the monkey's directions, but may be as long, thick and pointed as they like
- an arm runs along +Z from 0 to 1; the game makes it as long as it must be, and as thick as MonsterBody says
"""
import os, sys, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *

WAYS = dict(Index=[(0.10, -1, -0.10), (0.05, -1, -0.30)], Middle=[(-0.10, -1, -0.10), (-0.05, -1, -0.30)], Thumb=[(0.95, -0.72, -0.20), (0.45, -1, -0.24)])


def nz(p, f, o=3): return noise.fractal(p * f, 1, 2, o)
def on(p, d, k): return V(p) + V(d) * k


def lumps(p, q, r, seed, n=4):
    """A finger bone made of stones."""
    rng = random.Random(seed); out = []
    for i in range(n):
        t = i / (n - 1); c = V(p).lerp(V(q), t)
        out.append(ball(c + V([rng.uniform(-.12, .12) * r for _ in range(3)]), (r * rng.uniform(.85, 1.1), r * rng.uniform(.9, 1.25), r * rng.uniform(.8, 1.05)), [rng.uniform(0, 90) for _ in range(3)], sub=1))
    return out


def bone(p, q, r0, r1, look, seed):
    """One part of a finger, from joint to joint."""
    d = V(q) - V(p); L = d.length; u = d.normalized(); side = u.cross(V((0, 0, 1))).normalized()
    if look == "rock": return lumps(p, q, r0, seed)
    if look == "wire":
        rng = random.Random(seed); out = []
        for i in range(3):
            a = i * 2.1 + seed; o = side * math.cos(a) * r0 * .55 + u.cross(side) * math.sin(a) * r0 * .55
            pts = [on(p, u, L * k) + o * (1 - k * .7) + V([rng.uniform(-1, 1) * r0 * .45 * (0 < k < 1) for _ in range(3)]) for k in (0, .22, .48, .75, 1)]
            out.append(tube(pts, [r0 * .52, r0 * .5, r0 * .46, r0 * .42, r1 * .6], 7))
        c = on(p, u, L * .5); out.append(tube([c + (side * math.cos(t) + u.cross(side) * math.sin(t)) * r0 * .95 + u * (t * r0 * .28) for t in [k * .8 for k in range(-6, 7)]], [r0 * .22] * 13, 5))
        return out
    if look == "bone": # thin in the middle, thick at the joints
        return [tube([p, on(p, u, L * .16), on(p, u, L * .5), on(p, u, L * .86), q], [r0 * 1.12, r0 * .92, r0 * .62, r0 * .74, r1 * 1.1], 10)]
    if look == "crystal":
        e = on(p, u, L * .55); return [cone(on(p, u, -r0 * .3), e, r0 * .75, r0 * 1.15, 6), cone(e, on(q, u, r0 * .2), r0 * 1.15, r1 * .8, 6)]
    if look == "vine":
        out = [tube([p, on(p, u, L * .35) + side * r0 * .25, on(p, u, L * .7) - side * r0 * .25, q], [r0, r0 * .9, r0 * .85, r1], 9)]
        for k, s in ((.3, 1), (.62, -1)): c = on(p, u, L * k) + side * s * r0 * .6; out.append(cone(c, c + side * s * r0 * 1.1 + u * r0 * .5 + V((0, 0, r0 * .5)), r0 * .32, .0004, 5))
        return out
    if look == "chitin":
        out = [tube([p, on(p, u, L * .3), on(p, u, L * .8), q], [r0 * .8, r0 * 1.15, r0 * .75, r1 * .8], 9)]
        for k in (.35, .6, .85): c = on(p, u, L * k) + V((0, 0, -r0 * .5)); out.append(cone(c, c + V((0, 0, -r0 * 1.0)) + u * r0 * .6, r0 * .26, .0004, 5))
        return out
    m = on(p, u, L * .5) + V((0, 0, r0 * .06)); return [tube([p, m, q], [r0, (r0 + r1) * (.54 if look == "fat" else .5), r1], 14)]


def nail(q, d, r, look, long):
    """What a finger ends in."""
    d = V(d).normalized(); up = (V((0, 0, 1)) - d * d.z).normalized()
    if look == "claw": return [tube([on(q, d, -r * .5) + up * r * .35, on(q, d, long * .35) + up * r * .5, on(q, d, long * .75) + up * r * .1, on(q, d, long) - up * long * .22], [r * .62, r * .58, r * .32, .0006], 8)]
    if look == "spike": return [cone(on(q, d, -r * .4), on(q, d, long), r * .8, .0005, 8)]
    if look == "crystal": return [cone(on(q, d, -r * .3), on(q, d, long), r * .9, .0008, 5), cone(on(q, d, 0) + up * r * .5, on(q, d, long * .55) + up * r * 1.3, r * .4, .0006, 5)]
    if look == "stone": return [ball(on(q, d, r * .5), (r * .85, r * 1.1, r * .8), (10, 0, 25), sub=1)]
    return [ball(on(q, d, -r * .05) + up * r * .70, (r * .60, r * .80, r * .26), [math.degrees(x) for x in d.to_track_quat("-Y", "Z").to_euler()], sub=2)]


def paint(dark=.55, low=.9, f=60, palm=0.0, tip=None):
    """Blotches; a paler palm; and fingers that go darker towards the end."""
    def c(p, n):
        k = low + nz(p, f) * (1 - dark) * .5
        k = mix((k, k, k), (min(1, k * 1.15), k * 1.02, k * .98), step(.3, .9, -n.z) * palm)
        return mix(k, tuple(x * .45 for x in k), step(tip, tip - .07, p.y)) if tip else k
    return c


def paw(name, look="skin", w=1.0, t=1.0, reach=(1.0, 1.0, 1.0), r=1.0, thin_=.94, end="nail", long=.02, extra=None, knuckles=0.0, cuff=None, col=None, tris=230, lumpy=0.0, body=700, wrist=1.0):
    """w, t: how wide and thick its palm is; reach: how much longer first finger, second and thumb are than a monkey's; r: how fat; thin_: how much thinner every part gets."""
    reset(); objs = []
    if look == "rock":
        rng = random.Random(7); palm = join([ball((rng.uniform(-.026, .026) * w, rng.uniform(-.022, .042), rng.uniform(-.004, .006)), (.027 * w * rng.uniform(.8, 1.1), .026, .019 * t), [rng.uniform(0, 90) for _ in range(3)], sub=1) for _ in range(11)] + lumps((0, .05, .001), (0, .09, .003), .026 * w, 4, 3), "Limb_Palm")
    elif look == "wire":
        rng = random.Random(3); P = []
        for i in range(11):
            a = i / 11 * math.tau; P.append(tube([(math.cos(a) * .020, .092, math.sin(a) * .016), (math.cos(a + .5) * .017 * w, .05, math.sin(a + .5) * .015), (math.cos(a + 1.1) * .034 * w, .012, math.sin(a + 1.1) * .013 * t), (math.cos(a + 1.4) * .022 * w, -.030, .003 + math.sin(a + 1.4) * .008)], [.0045, .0055, .005, .0045], 6))
        for y in (.066, .034, .008, -.016): P.append(tube([(math.cos(q) * (.030 - abs(y - .01) * .12) * w, y + .006 * math.sin(q * 2), math.sin(q) * .015 * t) for q in [k * .7 for k in range(10)]], [.0042] * 10, 6))
        palm = join(P, "Limb_Palm")
    elif look == "crystal":
        palm = join([cone((0, .10, .002), (0, .035, .002), .020, .031 * w, 6), cone((0, .036, .002), (0, -.036, .003), .031 * w, .024 * w, 6), cone((.020 * w, .035, -.003), (.034 * w, .008, -.004), .013, .015, 6)], "Limb_Palm")
    else:
        parts = [ball((0, .008, .002), (.040 * w, .044, .0185 * t)), ball((.004, -.020, .004), (.043 * w, .021, .0165 * t)), ball((.028 * w, .012, -.006), (.021 * w, .030, .016 * t)), ball((-.022 * w, .018, -.006), (.019 * w, .029, .014 * t)),
                 tube([(0, .035, .001), (0, .062, .002), (0, .085, .003)], [.029 * min(1.25, w) * (.4 + .6 * wrist), .0235 * min(1.3, w) * wrist, .024 * min(1.35, w) * wrist])]
        if knuckles: parts += [ball((x * w, -.026, .013 * t), (.013 * r, .014, .011) if knuckles < 1 else (.017 * r, .019, .015)) for x in (.0215, -.0175)] + [tube([(x * w, -.022, .014 * t), (x * .6 * w, .015, .017 * t), (x * .3 * w, .05, .018)], [.004, .0045, .004]) for x in (.0215, 0, -.0175)]
        palm = fuse(parts, "Limb_Palm", .0034, 4, body, lumpy, 90)
    objs.append(palm)

    def finger(k, base, lens, rad):
        p = V(base); mul = reach[("Index", "Middle", "Thumb").index(k)]; seed = len(k)
        for i, (d, l) in enumerate(zip(WAYS[k], lens)):
            d = V(d).normalized(); q = p + d * l * mul; r0, r1 = rad * r * thin_ ** i, rad * r * thin_ ** (i + 1)
            o = join(bone(p, q, r0, r1, look, seed + i) + ([ball(p, r0 * (1.16 if look == "bone" else 1.02), sub=2)] if look not in ("rock", "crystal", "wire") else [ball(p, r0 * .8, sub=1)]), "Limb_%s%d" % (k, i + 1)); thin(o, tris); pivot(o, p); objs.append(o)
            if i == 1: n = join(nail(q, d, r1, end, long * (.8 if k == "Thumb" else 1)), "Eye_%sNail" % k); thin(n, 90); pivot(n, p); objs.append(n)
            p = q
    finger("Index", (.0215 * w, -.030, .003), (.040, .036), .0152); finger("Middle", (-.0175 * w, -.030, .003), (.042, .038), .0156); finger("Thumb", (.034 * w, .016, -.005), (.032, .030), .0146)
    if cuff: objs += flat([cuff(w)])
    if extra: objs += flat([extra(w)])
    c = col or paint(); paints = {o.name: c for o in objs if o.name.startswith(("Limb_", "Fur_"))}
    for o in objs[1:]:
        if o.name.split("_")[1][:5] not in ("Index", "Middl", "Thumb"): thin(o, 1000)
    thin(palm, 1500)
    still = [o for o in objs if "Index" not in o.name and "Middle" not in o.name and "Thumb" not in o.name]
    shade(still, paints, ao=.4, dist=.03); shade([o for o in objs if o not in still], paints, ao=0.0)
    export("Paw" + name, objs)


# ------------------------------------------------------------------ what's round the wrist
def ruff(w, n=11, long=.045, name="Fur_Cuff"):
    """Shaggy fur over the back of the hand."""
    return fuse([tube([(0, .050, .002), (0, .075, .003), (0, .100, .003)], [.030 * w, .034 * w, .031 * w])] + [cone((.027 * w * math.cos(a), .062, .002 + .023 * w * math.sin(a)), (.035 * w * math.cos(a), .062 - long * (.75 + .5 * (i % 2)), .002 + .029 * w * math.sin(a)), .011 * w) for i, a in enumerate(k * math.tau / n for k in range(n))], name, .0042, 2, 700)
def band(w, y0=.052, y1=.100, k=1.0, name="Fur_Cuff"): return join([tube([(0, y0, .002), (0, (y0 + y1) / 2, .0025), (0, y1, .003)], [.029 * w * k, .031 * w * k, .030 * w * k], 16)], name)
def rings(w, ys, r, k=1.0): return [tube([(math.cos(a) * .030 * w * k, y + .002 * math.sin(a * 2), .002 + math.sin(a) * .027 * w * k) for a in [q * math.tau / 14 for q in range(15)]], [r] * 15, 7) for y in ys]


# ------------------------------------------------------------------ arms: along +Z from 0 to 1, about half a metre thick (the game makes them thin)
def arm(name, parts, col=None, ao=.25, mats=None):
    """parts: {"<Material>_Arm": [shapes]}. The ends must not stick out past the joints."""
    objs = []
    for k, shapes in parts.items():
        o = join(shapes, k)
        for v in o.data.vertices:
            if v.co.z > 1: v.co.z = 1 + (v.co.z - 1) * .15
            elif v.co.z < 0: v.co.z *= .15
        thin(o, 700); objs.append(o)
    first = objs[0].name; shade(objs, {first: col or (lambda p, n: (lambda k: (k, k, k))(.85 + nz(V((p.x, p.y, p.z * 4)), 3) * .35))}, ao=ao, dist=.35, rays=24); export("Arm" + name, objs)
def limb(*rs, seg=14, off=0.0): # radii from shoulder to wrist
    n = len(rs); return tube([(off * math.sin(i * 2.2), off * math.cos(i * 1.7), i / (n - 1)) for i in range(n)], rs, seg)
def hoop(z, r, thick, wob=0.0, n=16, a0=0.0): return tube([(math.cos(a) * r, math.sin(a) * r, z + wob * math.sin(a * 2 + a0)) for a in [q * math.tau / n for q in range(n + 1)]], [thick] * (n + 1), 6)
def spikes(zs, r, long, base, lean=.10, n=3, seg=6): return [cone((math.cos(a) * r * .8, math.sin(a) * r * .8, z), (math.cos(a) * (r + long), math.sin(a) * (r + long), z + lean), base, .002, seg) for i, z in enumerate(zs) for a in [i * 1.1 + k * math.tau / n for k in range(n)]]
def streaks(f=5.5): h = fur(f, .5, .32); return lambda p, n: tuple(.88 * x for x in h(p, n))


# ------------------------------------------------------------------ the monsters
def Bacteria(): # skewers
    reset(); rng = random.Random(5); W = []
    for i in range(6):
        a = i * math.tau / 6; W.append(tube([(math.cos(a + k * .55) * (.30 - .02 * k) * rng.uniform(.6, 1.35), math.sin(a + k * .55) * (.30 - .02 * k) * rng.uniform(.6, 1.35), k / 6) for k in range(7)], [.135 - .012 * k for k in range(7)], 6))
    W += [hoop(z, .36, .075, .05, 12, z * 9) for z in (.18, .46, .52, .80)] + [tube([(.2, .1, .35), (.62, .2, .42), (.80, .05, .50)], [.07, .05, .01], 6)]
    arm("Bacteria", {"Wire_Arm": W})
    paw("Bacteria", "wire", .92, 1.0, (4.3, 4.6, 3.4), .74, .62, "spike", .12, tris=620, col=paint(.5, .8, 40))


def Partygoer(): # chunky, in folds, and there's a mouth in the palm
    arm("Partygoer", {"Partygoer_Arm": [limb(.60, .64, .56, .60, .50, .46)] + [hoop(z, .56 - z * .10, .085, .012, 16, z * 7) for z in (.12, .22, .33, .56, .67, .78, .89)]}, lambda p, n: (lambda k: mix((k, k, k), (.50, .36, .20), step(.1, .5, nz(p, 2.4)) * .5))(.85 + nz(p, 3) * .3))
    def mouth(w):
        c = V((.002, .004, -.0245)); m = ball(c, (.032, .024, .006), sub=3); m = join([m], "GnashMouth_Palm")
        t = join([cone(c + V((math.cos(a) * .031, math.sin(a) * .023, -.003)), c + V((math.cos(a) * .017, math.sin(a) * .012, -.009)), .0045, .0004, 5) for a in [q * math.tau / 15 for q in range(15)]], "Teeth_Palm"); return [m, t]
    def folds(w): return join([band(w, .05, .10, 1.06)] + rings(w, (.052, .066, .080, .094), .0065, 1.05), "Fur_Cuff")
    def c(p, n): k = .88 + nz(p, 45) * .22; return mix((k, k, k), (.50, .36, .20), step(.05, .5, nz(p + V((1, 7, 1)), 26)) * .5)
    paw("Partygoer", "fat", 1.32, 1.45, (.92, .90, .95), 1.62, .93, "none", .01, mouth, cuff=folds, col=c, lumpy=.0008)


def Brute():
    arm("Brute", {"Brute_Arm": [limb(.50, .60, .54, .42, .46, .40)] + spikes([.08, .2, .32, .44, .56, .68, .8, .9], .46, .10, .13, .14, 6)}, streaks())
    paw("Brute", "fat", 1.28, 1.35, (.95, .95, .95), 1.48, .92, "claw", .026, knuckles=1.0, cuff=lambda w: ruff(w, 13, .05), col=paint(.5, .9, 60, .3))


def Crawler():
    arm("Crawler", {"Crawler_Arm": [limb(.42, .30, .26, .30, .24, .30)] + spikes([.2, .45, .7], .24, .16, .07, .1, 2)})
    paw("Crawler", "bone", .92, .85, (1.75, 1.85, 1.55), .82, .84, "claw", .034, knuckles=.5, col=paint(.45, .85, 60, 0, -.13), wrist=.75)


def Statue():
    arm("Statue", {"Statue_Arm": [limb(.40, .50, .48, .40, .43, .34, seg=18), hoop(.92, .37, .06)]})
    def crack(p, n): k = .92 + nz(p, 40) * .12; return (k * .45,) * 3 if abs(nz(p, 22)) < .035 else (k, k, k)
    paw("Statue", "skin", .98, 1.05, (1.15, 1.18, 1.08), .92, .9, "nail", col=crack, cuff=lambda w: join([band(w, .068, .10, 1.0)] + rings(w, (.066,), .005, 1.05), "Fur_Cuff"), body=1100)


def Wilt():
    reset(); V_ = [tube([(math.cos(a + k * .9) * .24, math.sin(a + k * .9) * .24, k / 7) for k in range(8)], [.20, .19, .18, .17, .17, .16, .15, .14], 8) for a in (0, 2.09, 4.19)]
    leaf = [ball((math.cos(a) * .55, math.sin(a) * .55, z), (.24, .12, .045), (0, -25, math.degrees(a)), sub=2) for z, a in ((.22, .4), (.45, 2.6), (.68, 4.8), (.86, 1.4))]
    arm("Wilt", {"Vine_Arm": V_ + spikes([.15, .35, .55, .75], .36, .16, .06, .05, 2, 5), "Leaf_Arm": leaf})
    def petals(w): return join([ball((math.cos(a) * .046, .052, .002 + math.sin(a) * .042), (.017, .030, .004), (math.degrees(math.sin(a)) * .5, 90 - math.degrees(a), 0), sub=2) for a in [q * math.tau / 7 for q in range(7)]], "Petal_Ruff")
    paw("Wilt", "vine", .85, .9, (1.7, 1.85, 1.5), .78, .74, "claw", .03, petals, cuff=lambda w: band(w, .052, .10, .95), col=paint(.5, .85, 50))


def OreGolem():
    rng = random.Random(11); reset(); R = [ball((rng.uniform(-.14, .14), rng.uniform(-.14, .14), i / 9), (.42 * rng.uniform(.8, 1.2), .42 * rng.uniform(.8, 1.2), .10), [rng.uniform(-25, 25) for _ in range(3)], sub=1) for i in range(10)]
    ore = [ball((math.cos(a) * .42, math.sin(a) * .42, z), (.13, .13, .035), (0, 0, 40 * z), sub=1) for z, a in ((.16, 0.), (.38, 2.2), (.55, 4.4), (.74, 1.2), (.90, 3.4))]
    arm("OreGolem", {"Rock_Arm": R, "Gold_Arm": ore})
    def lump(w): return join([ball((x, y, .021), (.008, .009, .007), (20, 30, 10), sub=1) for x, y in ((.012, .02), (-.020, .034), (-.004, -.008), (.008, .062))], "Gold_Lumps")
    paw("OreGolem", "rock", 1.3, 1.45, (.98, .98, .95), 1.45, .95, "stone", extra=lump, col=paint(.4, .85, 40))


def Swarm():
    arm("Swarm", {"Crawler_Arm": [limb(.20, .46, .34, .22), limb(.05, .05)] + spikes([.25, .4, .55, .7, .85], .30, .22, .05, .12, 2, 5)})
    paw("Swarm", "chitin", .72, .8, (1.55, 1.55, 1.2), .72, .78, "claw", .034, col=paint(.5, .85, 60))


def BunBun():
    arm("BunBun", {"White_Arm": [limb(.52, .60, .56, .50, .52, .50)] + spikes([.1, .25, .4, .55, .7, .85], .44, .09, .16, .08, 6)}, streaks(4))
    def pads(w): return join([ball((0, .010, -.0205), (.019, .017, .005), sub=2)] + [ball((x, -.022, -.0165), (.009, .009, .005), sub=2) for x in (.024, .004, -.018)], "Pink_Pads")
    paw("BunBun", "fat", 1.12, 1.25, (.55, .55, .55), 1.45, .92, "none", extra=pads, cuff=lambda w: ruff(w, 13, .022), col=streaks(120))


def Hollow():
    arm("Hollow", {"Hollow_Arm": [limb(.30, .22, .19, .20, .24, .30, off=.05), limb(.14, .12, .12, .16, off=-.16)] + [hoop(z, .22, .035, .03, 12) for z in (.3, .5, .7)]})
    paw("Hollow", "bone", .92, .8, (2.35, 2.5, 2.0), .72, .82, "claw", .045, knuckles=.5, col=paint(.4, .88, 45, 0, -.19), wrist=.55)


def Gnash():
    arm("Gnash", {"Gnash_Arm": [limb(.44, .52, .40, .46, .34, .32)] + spikes([.15, .3, .45, .6, .75], .36, .14, .08, .16, 2)})
    paw("Gnash", "skin", 1.05, 1.0, (1.3, 1.35, 1.2), 1.0, .84, "claw", .052, knuckles=.7, col=paint(.45, .85, 60, .2), lumpy=.0007)


def Umbra():
    reset(); T = [tube([(math.cos(a + k) * (.28 + .10 * (k % 2)), math.sin(a + k) * (.28 + .10 * (k % 2)), k / 5) for k in range(6)], [.24, .22, .20, .19, .17, .15], 7) for a in (0, 1.57, 3.14, 4.71)]
    arm("Umbra", {"Shadow_Arm": T + [tube([(math.cos(a) * .3, math.sin(a) * .3, z), (math.cos(a + .4) * .65, math.sin(a + .4) * .65, z + .12), (math.cos(a + 1) * .8, math.sin(a + 1) * .8, z + .28)], [.10, .06, .004], 6) for z, a in ((.1, 0), (.3, 2), (.5, 4), (.62, 1))]})
    def eyes(w): return join([ball((x, y, .0185), (.0042, .0060, .0026), sub=2) for x, y in ((.012, .012), (-.010, .020), (.002, -.010), (-.020, -.002), (.004, .044))], "FogEye_Back")
    paw("Umbra", "skin", 1.0, .9, (1.9, 2.05, 1.6), .86, .62, "spike", .05, eyes, cuff=lambda w: ruff(w, 9, .07), col=paint(.4, .85, 40), lumpy=.001)


def shrooms(at, up): # [(position, size)]
    a, b = [], []
    for p, s in at: p = V(p); u = V(up(p)).normalized(); a.append(cone(p, p + u * s, s * .30, s * .22, 8)); b.append(cone(p + u * s * .8, p + u * s * 1.45, s * .85, s * .10, 12))
    return a, b


def Sporeback():
    reset(); st, cap = shrooms([((math.cos(a) * .42, math.sin(a) * .42, z), .17) for z, a in ((.15, .5), (.32, 2.4), (.44, 4.2), (.62, 1.4), (.78, 3.2))], lambda p: (p.x, p.y, 0))
    arm("Sporeback", {"Sporeback_Arm": [limb(.52, .58, .46, .50, .42, .40)] + st, "SporeCap_Arm": cap})
    def grow(w): s, c = shrooms([((.012, .030, .018), .010), ((-.016, .022, .017), .013), ((-.002, .052, .022), .012), ((.022, .060, .017), .009)], lambda p: (p.x * 8, .2, 1)); return [join(s, "Bone_Stalks"), join(c, "SporeCap_Hand"), join([ball((x, y, .021), .0028, sub=1) for x, y in ((.002, .012), (-.024, .044), (.018, .044))], "SporeGlow_Dots")]
    paw("Sporeback", "fat", 1.22, 1.25, (1.02, 1.02, 1.0), 1.32, .9, "claw", .030, grow, cuff=lambda w: ruff(w, 9, .03), col=paint(.45, .85, 45), lumpy=.0014)


def Shard():
    reset(); rng = random.Random(2); C = [cone((rng.uniform(-.1, .1), rng.uniform(-.1, .1), z), (rng.uniform(-.16, .16), rng.uniform(-.16, .16), min(1, z + .42)), .30, .10, 6) for z in (0, .16, .33, .5, .64, .78)]
    arm("Shard", {"Shard_Arm": C + spikes([.2, .45, .7], .24, .34, .09, .16, 2, 5), "ShardGlow_Arm": [limb(.10, .10, .10)]})
    def back(w): return join([cone((x, y, .010), (x * 1.6, y + .022, .010 + h), .007, .0005, 5) for x, y, h in ((.014, .020, .034), (-.012, .030, .044), (.0, .058, .036), (-.022, .006, .024))], "ShardGlow_Back")
    paw("Shard", "crystal", 1.0, 1.0, (1.6, 1.7, 1.4), .86, .74, "crystal", .058, back, col=paint(.7, .95, 30))


def Cinder():
    reset(); rng = random.Random(6); R = [ball((rng.uniform(-.1, .1), rng.uniform(-.1, .1), i / 8), (.44 * rng.uniform(.85, 1.15), .44 * rng.uniform(.85, 1.15), .095), [rng.uniform(-20, 20) for _ in range(3)], sub=1) for i in range(9)]
    arm("Cinder", {"Cinder_Arm": R, "Lava_Arm": [limb(.37, .39, .36, .37, .34)]})
    def glow(w): return join([tube(q, [.0026] * len(q), 6) for q in ([(.0, -.018, .0245), (.010, .006, .0270), (-.004, .026, .0265), (.006, .052, .0290)], [(.010, .006, .0270), (.028, .018, .0215)], [(-.004, .026, .0265), (-.028, .022, .0205)])] + rings(w, (.060, .082), .0042, 1.0), "Lava_Cracks")
    paw("Cinder", "fat", 1.25, 1.35, (1.0, 1.0, .95), 1.38, .9, "claw", .032, glow, col=paint(.3, .8, 60), knuckles=1.0, lumpy=.0024, cuff=lambda w: join(lumps((0, .058, .002), (0, .10, .003), .028 * w, 5, 4), "Fur_Cuff"))


def Stitches():
    seam = lambda pts, w: [cone(V(p) - V((w, 0, 0)), V(p) + V((w, .001, 0)), .0014, .0014, 5) for p in pts]
    reset(); T = [tube([(.44 - .05 * z, 0, z / 8 + .02) for z in range(8)], [.022] * 8, 5)] + [tube([(.40 - .05 * z, -.14, z / 8 + .04), (.455 - .05 * z, 0, z / 8 + .05), (.40 - .05 * z, .14, z / 8 + .04)], [.024] * 3, 5) for z in range(8)]
    arm("Stitches", {"Stitches_Arm": [limb(.42, .50, .42, .46, .38, .34)], "Red_Arm": T + [hoop(.96, .37, .035, .02)]})
    def thread(w):
        y = [(0, -.020 + i * .013, .0215 + .0012 * i) for i in range(7)]; needle = tube([(-.036, .080, .020), (-.044, .020, .030), (-.052, -.045, .034)], [.0008, .0019, .0016], 7)
        return [join([tube([(0, -.026, .020), (0, .01, .0235), (0, .066, .0285)], [.0011] * 3, 5)] + seam(y, .0085) + rings(w, (.050,), .0024, 1.04), "Red_Thread"), join([needle, ring((-.0525, -.050, .034), .0042, .0011, (0, 90, 0), 12, 5)], "Metal_Needle")]
    paw("Stitches", "fat", 1.15, 1.2, (1.0, 1.0, .95), 1.28, .95, "none", extra=thread, cuff=lambda w: band(w, .048, .10, 1.02), col=paint(.6, .92, 30))


def Longneck():
    arm("Longneck", {"Longneck_Arm": [limb(.34, .28, .24, .27, .22, .28, off=.03)] + [hoop(z, .25, .035, .02, 12) for z in (.2, .35, .65, .8)]})
    paw("Longneck", "bone", .92, .82, (1.95, 2.1, 1.7), .86, .88, "claw", .024, knuckles=.5, col=paint(.45, .9, 50, .2), wrist=.6)


def Clown(): # white gloves and a frill
    arm("Clown", {"ClownSuit_Arm": [limb(.50, .64, .62, .56, .62, .44)], "Red_Arm": [hoop(z, .60, .05) for z in (.3, .7)], "Yellow_Arm": [ball((math.cos(a) * .58, math.sin(a) * .58, z), (.13, .13, .035), sub=2) for z, a in ((.15, 1), (.5, 3), (.85, 5), (.5, 0))]})
    def frill(w):
        def f(y, r, c, n): return join([tube([(math.cos(a) * (r + .009 * (i % 2)), y + .004 * math.cos(a * 7), .002 + math.sin(a) * (r + .009 * (i % 2)) * .92) for i, a in enumerate(q * math.tau / 28 for q in range(29))], [.0048] * 29, 6)], n)
        return [f(.058, .040, 0, "Red_Frill"), f(.070, .044, 0, "Yellow_Frill"), f(.082, .040, 0, "Blue_Frill"), join([tube([(x, -.016, .0245), (x * .9, .016, .0275), (x * .8, .042, .027)], [.0016, .0021, .0014], 6) for x in (-.016, .002, .020)], "Black_Lines")]
    paw("Clown", "fat", 1.22, 1.3, (1.05, 1.05, 1.0), 1.5, .98, "none", extra=frill, cuff=lambda w: band(w, .052, .10, .95), col=paint(.85, .97, 30))


def Diver(): # a rubber glove, screwed on
    arm("Diver", {"DiverSuit_Arm": [limb(.50, .56, .50, .54, .48, .46)] + [hoop(z, .50, .05, .02, 16, z * 9) for z in (.15, .28, .42, .60, .74, .86)], "Leather_Arm": [hoop(.52, .55, .06)]})
    def lock(w): return [join(rings(w, (.062, .092), .0068, 1.10) + [band(w, .062, .092, 1.10)], "Brass_Ring"), join([ball((math.cos(a) * .0385 * w, .077, .002 + math.sin(a) * .0365 * w), .0042, sub=1) for a in [q * math.tau / 8 + .2 for q in range(8)]], "Gold_Bolts")]
    paw("Diver", "fat", 1.18, 1.25, (1.02, 1.02, .98), 1.42, .97, "none", extra=lock, cuff=lambda w: band(w, .04, .062, 1.02), col=paint(.6, .92, 40), knuckles=.5)


def Conductor(): # neat white gloves
    arm("Conductor", {"Uniform_Arm": [limb(.42, .48, .42, .44, .38, .42)] + [hoop(.5, .42, .03, .03)], "Gold_Arm": [hoop(z, .42, .030) for z in (.86, .93)] + [ball((.42, 0, z), (.075, .075, .02), sub=2) for z in (.72, .78)]})
    def braid(w): return [join(rings(w, (.074, .086), .0032, 1.08), "Gold_Braid"), join([tube([(x, -.016, .0215), (x * .85, .014, .0240), (x * .7, .036, .0235)], [.0010, .0014, .0010], 6) for x in (-.012, .003, .018)], "Black_Lines")]
    paw("Conductor", "skin", .98, 1.0, (1.4, 1.45, 1.25), .86, .93, "none", extra=braid, cuff=lambda w: band(w, .060, .10, 1.06), col=paint(.85, .97, 30))


def Wyrm(): # three hooks on a stump of rings
    arm("Wyrm", {"Wyrm_Arm": [limb(.40, .46, .42, .44, .38, .36)] + [hoop(z / 9, .42, .075) for z in range(1, 9)]})
    paw("Wyrm", "skin", .95, 1.15, (.95, .98, .95), 1.12, .72, "claw", .070, cuff=lambda w: join([band(w, .045, .10, 1.0)] + rings(w, (.048, .062, .076, .090), .0055, 1.03), "Fur_Cuff"), col=paint(.45, .85, 55), lumpy=.0008)


def Lurch():
    arm("Lurch", {"Lurch_Arm": [limb(.36, .42, .30, .36, .27, .30, off=.02)] + [tube([(math.cos(a) * .30, math.sin(a) * .30, z / 6) for z in range(7) for a in [k + z * .25]], [.03, .05, .06, .05, .06, .05, .03], 6) for k in (0, 2.1, 4.2)]})
    paw("Lurch", "bone", 1.02, .95, (1.55, 1.65, 1.4), 1.0, .88, "claw", .036, knuckles=.7, col=paint(.4, .88, 55, .2, -.12), wrist=.75)


def Krampus(): # fur, and the chain it broke
    arm("Krampus", {"Krampus_Arm": [limb(.46, .54, .46, .42, .44, .40)] + spikes([.06, .17, .28, .39, .5, .61, .72, .83, .92], .42, .16, .12, .16, 6)}, streaks(5))
    def chain(w):
        L = [ring((.036 * w, .080, -.012), .0085, .0024, (90, 0, 20), 14, 6), ring((.040 * w, .084, -.026), .0085, .0024, (90, 0, 110), 14, 6), ring((.042 * w, .082, -.040), .0085, .0024, (90, 0, 30), 14, 6)]
        return [join(rings(w, (.070, .092), .0040, 1.16) + [band(w, .070, .092, 1.16)] + L, "Gunmetal_Shackle")]
    paw("Krampus", "skin", 1.12, 1.15, (1.25, 1.3, 1.15), 1.16, .86, "claw", .056, chain, cuff=lambda w: ruff(w, 13, .05), knuckles=.8, col=paint(.45, .85, 60, .2), lumpy=.0008)


def Wendigo(): # hardly more than bones
    arm("Wendigo", {"Wendigo_Arm": [limb(.36, .30, .20, .24, .18, .26, off=.02)] + spikes([.05, .14, .24], .28, .26, .10, .22, 6), "Bone_Arm": [limb(.05, .05), ball((0, .16, .97), (.15, .15, .05), sub=2), tube([(.10, .17, .35), (.08, .22, .6), (.04, .2, .92)], [.03, .07, .08], 7)]})
    paw("Wendigo", "bone", .95, .8, (2.1, 2.25, 1.8), .78, .84, "claw", .066, knuckles=.7, cuff=lambda w: join([cone((.011 * math.cos(a), .095, .003 + .011 * math.sin(a)), (.030 * math.cos(a), .030 + .018 * (i % 3), .004 + .026 * math.sin(a)), .0065, .0004, 5) for i, a in enumerate(k * math.tau / 13 for k in range(13))], "Fur_Cuff"), col=paint(.4, .85, 50, 0, -.16), wrist=.55)


def Warden(): # carved, with gold in it
    reset(); R = [cone((0, 0, z), (0, 0, z + .19), .46 - .05 * (i % 2), .40 + .05 * (i % 2), 6) for i, z in enumerate((0, .2, .4, .6, .8))]
    arm("Warden", {"WardenStone_Arm": R, "Gold_Arm": [cone((0, 0, z), (0, 0, z + .035), .47, .47, 6) for z in (.18, .58, .95)], "AetherGlow_Arm": [limb(.24, .24)]})
    def rune(w): return [join([band(w, .070, .094, 1.18)] + rings(w, (.068, .096), .0036, 1.20) + [cone((x * w, -.026, .016), (x * w, -.020, .032), .0095, .003, 6) for x in (.0215, -.0175)], "Gold_Bands"), join([ring((0, .014, .0262), .0145, .0020, (8, 0, 0), 20, 6), ball((0, .014, .0262), (.0050, .0050, .0026), sub=2)] + [cone((math.cos(a) * .016, .014 + math.sin(a) * .016, .0255), (math.cos(a) * .023, .014 + math.sin(a) * .023, .0240), .0022, .0008, 5) for a in [q * math.tau / 6 for q in range(6)]], "AetherGlow_Rune")]
    paw("Warden", "fat", 1.22, 1.35, (1.1, 1.12, 1.05), 1.26, .86, "claw", .050, rune, knuckles=.8, cuff=lambda w: band(w, .05, .10, 1.08), col=paint(.45, .85, 45))


def PartyBalloon():
    """What the Partygoer lets go of. Its front smiles."""
    reset(); b = ball((0, 0, 0), (.21, .21, .25), sub=4)
    for v in b.data.vertices:
        if v.co.z < 0: k = 1 - .42 * (v.co.z / -.25) ** 2; v.co.x *= k; v.co.y *= k
    b = join([b, cone((0, 0, -.275), (0, 0, -.240), .026, .010, 10)], "Red_Balloon")
    def f(x, z): return -math.sqrt(max(0, 1 - (x / .21) ** 2 - (z / .25) ** 2)) * .21 * (1 - .42 * (min(0, z) / -.25) ** 2) - .001
    face = join([ball((x, f(x, .06), .06), (.016, .006, .034), sub=2) for x in (-.062, .062)] + [tube([(x, f(x, z), z) for x, z in ((-.105, .005), (-.075, -.040), (-.035, -.064), (0, -.070), (.035, -.064), (.075, -.040), (.105, .005))], [.004, .007, .008, .008, .008, .007, .004], 8)], "Black_Smile")
    s = join([tube([(0, 0, -.27), (.02, .01, -.42), (-.015, -.01, -.58), (.012, .01, -.74), (0, 0, -.88)], [.0028] * 5, 5)], "White_String")
    thin(b, 700); thin(face, 260); shade([b, face, s], {"Red_Balloon": lambda p, n: (lambda k: (k, k, k))(.82 + .18 * step(-.2, .15, p.z))}, ao=0.0, rays=1); export("PartyBalloon", [b, face, s])


ALL = [PartyBalloon, Bacteria, Partygoer, Brute, Crawler, Statue, Wilt, OreGolem, Swarm, BunBun, Hollow, Gnash, Umbra, Sporeback, Shard, Cinder, Stitches, Longneck, Clown, Diver, Conductor, Wyrm, Lurch, Krampus, Wendigo, Warden]
if __name__ == "__main__":
    want = sys.argv[1:]
    for f in ALL:
        if not want or f.__name__ in want: reset(); f()

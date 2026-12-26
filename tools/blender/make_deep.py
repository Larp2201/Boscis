"""What lives and grows in the four caves under the mine (Runtime/World/DeepCave.cs): Sporeback, Shard and Cinder, mushrooms, ice, basalt, machines.
Run: python3 tools/blender/make_deep.py [Name ...]   (pip install bpy)
Front = -Y (Unity's +Z). The monsters' joints have to match Runtime/Avatar/Anatomy.cs and Joints.cs: Blender's (x, y, z) is Unity's (-x, z, -y)."""
import os, sys, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
from kit import _only
from make_characters import _rock, _shard
from make_props import cyl, lathe, done


def facet(objs, name, angle=11):
    """Rocks and crystals keep their edges."""
    o = join(objs, name)
    m = o.modifiers.new("d", "DECIMATE"); m.decimate_type = "DISSOLVE"; m.angle_limit = math.radians(angle)
    _only(o); bpy.ops.object.modifier_apply(modifier="d"); bpy.ops.object.shade_flat()
    return o


def cap(at, r, high, up=(0, 0, 1), lip=.82, seg=14):
    """A mushroom's hat: (the hat, what's under it)."""
    q = Matrix.Translation(V(at)) @ V(up).to_track_quat("Z", "Y").to_matrix().to_4x4()
    top = lathe([(0, high), (r * .38, high * .93), (r * .72, high * .66), (r * .95, high * .25), (r, 0), (r * .95, -high * .12), (r * lip, -high * .05)], seg)
    under = lathe([(r * lip, -high * .05), (r * .5, high * .10), (r * .14, high * .16)], seg)
    for o in (top, under): o.data.transform(q)
    return top, under


# ------------------------------------------------------------------ Sporeback
def Sporeback():
    """The Glow Jungle's own: a mossy brute as wide as a door with a garden of lights on its back. ~1.9 m."""
    reset()
    body = fuse([ball((0, .16, 1.18), (.42, .40, .44)), ball((0, -.02, .92), (.36, .32, .30)), ball((0, .22, 1.46), (.36, .30, .24)), both(ball((.40, .04, 1.40), (.21, .22, .21))),
                 both(tube([(.10, -.22, 1.36), (.30, -.18, 1.40), (.46, -.06, 1.44)], [.10, .12, .10])), ball((0, -.16, 1.38), (.17, .20, .17)),
                 both(tube([(.16, -.30, .82), (.26, -.24, .96), (.30, -.10, 1.10)], [.05, .07, .05])),
                 [tube([(x, .34, .92), (x * 1.2, .44, .78), (x * 1.3, .42, .60)], [.05, .04, .008]) for x in (-.22, -.08, .07, .21)]], "Sporeback_Body", .020, 2, 3000, .016, 9)
    belly = fuse([ball((0, -.14, .98), (.27, .25, .30))] + [tube([(-.18, -.33, 1.12 - i * .1), (0, -.405, 1.10 - i * .1), (.18, -.33, 1.12 - i * .1)], [.02, .034, .02]) for i in range(4)], "Pulp_Body", .016, 2, 700, .006, 14)
    P = (0, -.22, 1.40)
    head = fuse([ball((0, -.40, 1.46), (.20, .20, .15)), ball((0, -.30, 1.42), (.18, .18, .15)), both(ball((.125, -.47, 1.545), (.062, .070, .056))), ball((0, -.56, 1.44), (.135, .08, .055)),
                 both(tube([(.17, -.34, 1.40), (.16, -.50, 1.33), (.08, -.60, 1.30), (0, -.62, 1.295)], [.05, .042, .040, .042]))], "Sporeback_Head", .0125, 2, 1800, .008, 14)
    maw = fuse([ball((0, -.45, 1.365), (.14, .16, .055))], "GnashMouth_Head", .011, 2, 260)
    teeth = join([cone((.135 * math.sin(a), -.455 - .155 * math.cos(a), 1.395 if k else 1.335), (.13 * math.sin(a), -.45 - .15 * math.cos(a), 1.350 if k else 1.380), .013, .002, 5) for k in (0, 1) for a in [(-1.2 + i * .3 + k * .15) for i in range(9)]], "Teeth_Head")
    eyes = join(both(ball((.135, -.525, 1.555), (.026, .018, .026), sub=2)), "MonsterEye_Head")
    gills = join([tube([(s * .19, -.26 - .03 * i, 1.44 - .02 * i), (s * (.27 + .02 * i), -.24 - .03 * i, 1.39 - .02 * i), (s * .25, -.24 - .03 * i, 1.29)], [.012, .016, .003], 6) for s in (1, -1) for i in range(4)], "SporeGlow_HeadGills")
    for o in (head, maw, teeth, eyes, gills): pivot(o, P)
    # The garden: hats of every size, all leaning the way its back goes.
    tops, unders, stems = [], [], []
    rng = random.Random(5)
    for x, y, z, r, h in ((.02, .40, 1.62, .24, .12), (.27, .32, 1.56, .17, .09), (-.25, .36, 1.52, .19, .10), (.12, .50, 1.34, .15, .08), (-.14, .54, 1.30, .13, .07), (.34, .38, 1.30, .11, .06), (-.38, .34, 1.28, .12, .07), (-.10, .24, 1.76, .10, .07), (.16, .20, 1.72, .08, .06), (.44, .12, 1.56, .10, .06), (-.46, .10, 1.55, .085, .05), (.0, .56, 1.08, .10, .05)):
        d = (V((x, y, z)) - V((0, .02, 1.02))).normalized(); up = (d + V((0, 0, .55))).normalized(); at = V((x, y, z)) + up * (.05 + rng.random() * .06)
        t, u = cap(at, r, h, up, seg=10 if r > .12 else 8); tops.append(t); unders.append(u); stems.append(tube([V((x, y, z)) - d * .16, (V((x, y, z)) + at) / 2, at], [.045 * (r / .15) ** .5, .032, .028], 7))
    tops = join(tops, "SporeCap_Body"); unders = join(unders, "SporeGlow_Body"); stems = join(stems, "Pulp_StemsBody")
    out = [body, belly, head, maw, teeth, eyes, gills, tops, unders, stems]
    for s, side in ((1, "L"), (-1, "R")):
        sh, hip = (.46 * s, .02, 1.40), (.24 * s, .06, .84)
        a = fuse([tube([sh, (.68 * s, .06, 1.20), (.78 * s, .06, .98)], [.17, .14, .115]), tube([(.78 * s, .06, .98), (.82 * s, -.10, .70), (.80 * s, -.26, .44)], [.115, .15, .10]), ball((.80 * s, -.31, .34), (.125, .10, .11)),
                  [tube([((.80 + x) * s, -.34, .30), ((.80 + x * 1.4) * s, -.45, .22), ((.80 + x * 1.5) * s, -.47, .13)], [.050, .042, .030]) for x in (-.075, .0, .075)],
                  [cone((.80 * s + x, .10 - .2 * i, .92 - .22 * i), (.80 * s + x * 1.5, .20 - .18 * i, .80 - .22 * i), .05, .006) for i in range(3) for x in (-.06, .05)]], "Sporeback_Arm" + side, .0175, 2, 1500, .012, 11)
        cl = join([tube([((.80 + x * 1.5) * s, -.46, .16), ((.80 + x * 1.6) * s, -.51, .09), ((.80 + x * 1.5) * s, -.47, .02)], [.026, .020, .003], 6) for x in (-.075, 0, .075)], "Claw_Arm" + side)
        pads = [cap((.70 * s + .06 * s * i, .16 - .05 * i, 1.22 - .17 * i), .075 - .012 * i, .045, (.5 * s, .8, .4), seg=8) for i in range(3)]
        pt, pu = join([p[0] for p in pads], "SporeCap_ArmPads" + side), join([p[1] for p in pads], "SporeGlow_ArmPads" + side)
        g = fuse([tube([hip, (.33 * s, -.12, .44), (.32 * s, .06, .16)], [.18, .125, .085]), ball((.32 * s, -.10, .07), (.105, .17, .065)), [ball(((.32 + x) * s, -.25, .05), (.042, .065, .042)) for x in (-.07, 0, .07)]], "Sporeback_Leg" + side, .018, 2, 900, .012, 11)
        toes = join([cone(((.32 + x) * s, -.29, .05), ((.32 + x * 1.2) * s, -.37, .012), .022) for x in (-.07, 0, .07)], "Claw_Leg" + side)
        for o in (a, cl, pt, pu): pivot(o, sh)
        for o in (g, toes): pivot(o, hip)
        out += [a, cl, pt, pu, g, toes]
    def moss(p, n):
        k = .82 + noise.fractal(p * 9, 1, 2, 4) * .34; c = (k, k, k * .96)
        c = mix(c, (.52, .92, .42), step(.05, .45, noise.fractal(p * 4 + V((3, 1, 0)), 1, 2, 3) + .4 * max(0, n.z)) * .7)
        return mix(c, (.50, .42, .36), step(.55, .05, p.z) * .6)
    def hat(p, n): return mix((1, 1, 1), (.35, .62, .70), step(.1, .35, noise.noise(p * 17)) * .8)
    for o, n in ((stems, 340), (gills, 400), (teeth, 200)): thin(o, n)
    few = {'Claw_Arm': 240, 'Sporeback_Body': 2300, 'Sporeback_Arm': 900, 'Sporeback_Leg': 640, 'Sporeback_Head': 1300, 'SporeCap_Body': 800, 'SporeCap_Arm': 200}
    for o in out: thin(o, next((n for k, n in few.items() if o.name.startswith(k)), 4000))
    shade(out, {**{o.name: moss for o in out if o.name.startswith("Sporeback_")}, **{o.name: hat for o in out if o.name.startswith("SporeCap_")}}, ao=.7, dist=.28)
    export("Sporeback", out)


# ------------------------------------------------------------------ Shard
def Shard():
    """The Frozen Deep's own: somebody the ice grew through. All splinters, thin as a ladder, ~2.5 m."""
    reset()
    S = lambda *a: _shard(*a)
    body = facet([S((0, .06, 1.02), (0, -.02, 1), .56, .13, 1), S((0, .10, 1.30), (0, -.18, 1), .66, .19, 2), S((.10, .06, 1.42), (.55, .10, .9), .46, .13, 3), S((-.10, .06, 1.42), (-.55, .10, .9), .46, .13, 4), S((0, .02, 1.12), (0, -.3, -1), .34, .11, 5),
                  S((.05, .16, 1.70), (.18, .75, 1), .62, .07, 6), S((-.07, .18, 1.62), (-.35, .85, .9), .52, .06, 7), S((.16, .14, 1.60), (.60, .7, .8), .44, .055, 8), S((-.02, .20, 1.44), (0, 1, .55), .40, .055, 9), S((.02, .18, 1.24), (.1, 1, .3), .30, .045, 10)]
                 + [S((s * .06, .12, 1.52 - i * .10), (s * .95, -.62 - .1 * i, -.16), .30 - .02 * i, .032, 20 + i * 2 + s) for i in range(4) for s in (1, -1)], "Shard_Body")
    core = fuse([ball((0, .0, 1.44), (.075, .06, .11)), tube([(0, .02, 1.06), (.02, .0, 1.24), (0, .0, 1.44), (.0, .0, 1.70)], [.02, .03, .03, .022])], "ShardGlow_Body", .012, 1, 260)
    P = (0, .0, 1.86)
    head = facet([S((0, .02, 1.84), (0, -.55, 1), .40, .115, 31), S((0, -.06, 1.98), (0, -1, -.18), .34, .085, 32), S((.07, .02, 2.08), (.55, .25, 1), .46, .042, 33), S((-.07, .02, 2.08), (-.40, .30, 1), .58, .046, 34), S((.03, .05, 2.10), (.1, .5, 1), .34, .038, 35), S((-.12, .0, 2.02), (-1, .1, .5), .26, .032, 36), S((.12, .0, 2.0), (1, .1, .45), .22, .030, 37),
                  S((.05, -.10, 1.86), (.05, -1, -.42), .26, .042, 38), S((-.05, -.10, 1.86), (-.05, -1, -.42), .26, .042, 39)], "Shard_Head")
    eyes = join(both(ball((.052, -.175, 2.015), (.026, .016, .013), (0, 24, 0), sub=2)), "MonsterEye_Head")
    teeth = join([cone((x, -.17 - .05 * (1 - abs(x) * 9), 1.925), (x * .9, -.18 - .05 * (1 - abs(x) * 9), 1.862), .012, .001, 4) for x in (-.07, -.045, -.02, .005, .03, .055)], "ShardGlow_HeadTeeth")
    for o in (head, eyes, teeth): pivot(o, P)
    out = [body, core, head, eyes, teeth]
    for s, side in ((1, "L"), (-1, "R")):
        sh, hip = (.38 * s, .02, 1.72), (.13 * s, .05, 1.06)
        el, wr = V((.56 * s, .14, 1.30)), V((.56 * s, -.24, .86))
        a = facet([S(V(sh) + V((0, 0, .06)), el - V(sh), .56, .085, 41 + s), S(el + V((0, .05, .05)), wr - el, .66, .070, 43 + s), S(el, (s * .3, 1, .35), .30, .045, 45 + s), S(V(sh), (s * .6, .3, 1), .34, .07, 46 + s), S(el + V((0, .02, 0)), (s * .5, .8, 1), .18, .03, 47 + s)]
                  + [S(wr + V((x * s, 0, .02)), (x * s * 1.6, -.50, -.86), .52 + .16 * (x == 0) - .1 * abs(x) * 5, .038, 48 + k * 3 + s) for k, x in enumerate((-.06, 0, .06))], "Shard_Arm" + side)
        kn, an = V((.20 * s, -.20, .66)), V((.20 * s, .16, .36))
        g = facet([S(V(hip) + V((0, 0, .06)), kn - V(hip), .56, .085, 61 + s), S(kn + V((0, -.03, .05)), an - kn, .56, .062, 63 + s), S(an + V((0, .02, .06)), (0, -.42, -1), .46, .046, 65 + s), S(kn, (0, -.9, .5), .18, .04, 66 + s), S(an, (0, 1, .6), .22, .034, 67 + s)]
                  + [S(V((.20 * s + x, .02, .05)), (x * 3, -1, -.10), .22, .034, 68 + k * 3 + s) for k, x in enumerate((-.045, .045))], "Shard_Leg" + side)
        pivot(a, sh); pivot(g, hip); out += [a, g]
    def ice(p, n):
        k = .80 + .30 * max(0, n.z) + noise.fractal(p * 5, 1, 2, 3) * .25
        return mix((k * .92, k * .98, k), (.42, .62, .86), step(.2, -.3, noise.noise(p * 7)) * .55)
    shade(out, {o.name: ice for o in out if o.name.startswith("Shard_")}, ao=.55, dist=.22)
    export("Shard", out)


# ------------------------------------------------------------------ Cinder
def Cinder():
    """The Ember Core's own: a walking furnace. Black plates on something that's still melting. ~2.6 m."""
    reset()
    R, S = _rock, _shard
    glow = fuse([ball((0, .06, 1.50), (.42, .32, .44)), ball((0, .02, 1.02), (.30, .25, .24)), both(ball((.44, .02, 1.76), (.24, .22, .22))), ball((0, -.10, 1.86), (.20, .20, .17))], "Lava_Body", .032, 2, 1100, .02, 7)
    plates = [R((s * .20, -.24, 1.62), (.20, .13, .19), 3 + s) for s in (1, -1)] + [R((s * .17, -.25, 1.30), (.155, .10, .12), 6 + s) for s in (1, -1)] + [R((s * .13, -.22, 1.06), (.125, .09, .10), 9 + s) for s in (1, -1)] \
           + [R((s * .30, .26, 1.70), (.24, .17, .24), 12 + s) for s in (1, -1)] + [R((s * .24, .32, 1.30), (.22, .13, .21), 15 + s) for s in (1, -1)] + [R((0, .28, .98), (.26, .12, .15), 18), R((0, .30, 1.94), (.24, .16, .14), 19)] \
           + [R((s * .50, .04, 1.92), (.27, .25, .15), 20 + s, 3) for s in (1, -1)] + [R((s * .38, -.02, 1.30), (.09, .20, .22), 23 + s) for s in (1, -1)] + [R((s * .20, 0, .86), (.15, .19, .11), 26 + s) for s in (1, -1)]
    plates += [S((x, y, z), w, l, r, 60 + k) for k, (x, y, z, w, l, r) in enumerate(((.46, .14, 1.96, (.4, .4, 1), .46, .085), (.62, .06, 1.92, (.8, .2, .8), .34, .07), (-.46, .14, 1.96, (-.35, .4, 1), .56, .09), (-.64, .05, 1.92, (-.8, .2, .7), .36, .07), (.0, .38, 1.96, (0, .8, .8), .42, .08), (.16, .42, 1.70, (.2, 1, .5), .34, .07), (-.16, .42, 1.62, (-.2, 1, .4), .36, .07), (.0, .42, 1.34, (0, 1, .3), .30, .06)))]
    body = facet(plates, "Cinder_Body", 12)
    P = (0, -.10, 1.94)
    head = facet([R((0, -.30, 2.06), (.21, .22, .15), 31, 3), R((0, -.46, 2.09), (.165, .09, .06), 32), R((s := .16, -.32, 1.93), (.055, .13, .10), 33), R((-.16, -.32, 1.93), (.055, .13, .10), 34), R((0, -.40, 1.795), (.18, .175, .06), 35),
                  S((.15, -.26, 2.12), (.8, .1, .5), .22, .075, 36), S((.31, -.24, 2.22), (.25, -.6, .9), .32, .055, 37), S((-.15, -.26, 2.12), (-.8, .1, .5), .22, .075, 38), S((-.31, -.24, 2.22), (-.25, -.6, .9), .32, .055, 39), S((0, -.16, 2.16), (0, .7, .8), .24, .06, 40)]
                 + [S((.15 * math.sin(a), -.36 - .15 * math.cos(a), 1.985), (0, .05, -1), .10 + .04 * (i % 2), .026, 70 + i) for i, a in enumerate((-1.2, -.8, -.4, 0, .4, .8, 1.2))] + [S((.14 * math.sin(a), -.37 - .15 * math.cos(a), 1.82), (0, .05, 1), .09 + .04 * (i % 2), .024, 80 + i) for i, a in enumerate((-1, -.6, -.2, .2, .6, 1))], "Cinder_Head", 12)
    throat = fuse([ball((0, -.34, 1.90), (.135, .15, .085)), ball((0, -.18, 1.90), (.13, .13, .10))], "Lava_HeadThroat", .02, 1, 260)
    eyes = join(both(ball((.083, -.512, 2.045), (.034, .02, .014), (0, -24, 0), sub=2)), "MonsterEye_HeadEyes")
    for o in (head, throat, eyes): pivot(o, P)
    out = [glow, body, head, throat, eyes]
    for s, side in ((1, "L"), (-1, "R")):
        sh, hip = (.56 * s, .02, 1.80), (.22 * s, .03, .92)
        inner = fuse([tube([sh, (.76 * s, .05, 1.50), (.86 * s, .04, 1.20)], [.15, .13, .115]), tube([(.86 * s, .04, 1.20), (.90 * s, -.12, .90), (.88 * s, -.26, .62)], [.115, .13, .10]), ball((.88 * s, -.32, .46), (.14, .13, .14))], "Lava_Arm" + side, .028, 2, 420, .014, 8)
        a = facet([R((.76 * s, .06, 1.50), (.165, .165, .17), 41 + s), R((.93 * s, .02, 1.02), (.11, .17, .20), 43 + s), R((.82 * s, -.16, .92), (.10, .14, .19), 45 + s), R((.94 * s, -.22, .76), (.10, .13, .15), 46 + s), R((.89 * s, -.30, .52), (.18, .16, .12), 47 + s, 3), S((.92 * s, .10, 1.22), (s * .5, 1, .4), .30, .07, 48 + s), S((.98 * s, .02, 1.02), (s, .6, .5), .26, .06, 49 + s)]
                  + [R(((.88 + x) * s, -.42, .36), (.055, .07, .10), 51 + k + s) for k, x in enumerate((-.10, 0, .10))] + [S(((.88 + x) * s, -.45, .32), (x * s * .5, -.25, -1), .24, .042, 54 + k + s) for k, x in enumerate((-.10, 0, .10))], "Cinder_Arm" + side, 12)
        shin = fuse([tube([hip, (.34 * s, -.12, .50), (.35 * s, .04, .14)], [.17, .13, .10])], "Lava_Leg" + side, .028, 2, 300, .014, 8)
        g = facet([R((.30 * s, -.08, .70), (.16, .16, .15), 57 + s), R((.35 * s, -.18, .50), (.10, .08, .10), 59 + s), R((.36 * s, -.06, .28), (.14, .15, .13), 61 + s), R((.35 * s, -.10, .08), (.16, .23, .085), 63 + s)] + [S(((.35 + x) * s, -.26, .07), (x, -1, -.1), .15, .05, 65 + k + s) for k, x in enumerate((-.08, .08))], "Cinder_Leg" + side, 12)
        for o in (inner, a): pivot(o, sh)
        for o in (shin, g): pivot(o, hip)
        out += [inner, a, shin, g]
    def basalt(p, n): k = .80 + noise.fractal(p * 6, 1, 2, 4) * .4; return mix((k, k * .96, k * .93), (1.0, .50, .26), step(.35, .75, noise.noise(p * 5 + V((2, 9, 4)))) * .4)
    def melt(p, n): return mix((1, .95, .9), (.62, .20, .08), step(-.05, .35, noise.fractal(p * 6, 1, 2, 3)))
    shade(out, {**{o.name: basalt for o in out if o.name.startswith("Cinder_")}, **{o.name: melt for o in out if o.name.startswith("Lava_")}}, ao=.5, dist=.2)
    export("Cinder", out)


# ------------------------------------------------------------------ the Glow Jungle
def slim(objs, most):
    """All of them together at most this many triangles."""
    count = lambda o: sum(len(p.vertices) - 2 for p in o.data.polygons)
    k = most / max(1, sum(count(o) for o in objs))
    if k < 1:
        for o in objs: thin(o, max(24, int(count(o) * k)))
    return objs

def _shroom(name, high, r, lean, seed, extra=0, most=1150):
    reset(); rng = random.Random(seed)
    t, u = cap((lean, 0, high), r, r * .52, (lean * .5, .06, 1), .86)
    stems = [tube([(0, 0, -.1), (lean * .25, .04, high * .35), (lean * .8, .02, high * .75), (lean, 0, high + r * .06)], [r * .20 + .05, r * .13 + .03, r * .11 + .02, r * .13 + .02], 12)]
    skirt = lathe([(r * .13, high * .74), (r * .32, high * .68), (r * .30, high * .665), (r * .11, high * .70)], 14); skirt.data.transform(Matrix.Translation(V((lean * .74, .02, 0)))); stems.append(skirt)
    tops, unders = [t], [u]
    for i in range(extra):
        a = rng.random() * 6.28; d = r * (.5 + rng.random() * .4); h = high * (.18 + rng.random() * .26); q = r * (.22 + rng.random() * .16); x, y = math.cos(a) * d, math.sin(a) * d
        t2, u2 = cap((x, y, h), q, q * .6, (math.cos(a) * .25, math.sin(a) * .25, 1), .86, 9); tops.append(t2); unders.append(u2); stems.append(tube([(x * .5, y * .5, -.05), (x * .85, y * .85, h * .5), (x, y, h + .02)], [q * .24, q * .16, q * .14], 8))
    dots = []
    for i in range(int(14 + extra * 3)):
        a, k = rng.random() * 6.28, rng.random() ** .5 * .8; x, y = math.cos(a) * r * k, math.sin(a) * r * k
        prof = ((0, 1), (.38, .93), (.72, .66), (.95, .25)); n = next(m for m in range(3) if k <= prof[m + 1][0]); t = (k - prof[n][0]) / (prof[n + 1][0] - prof[n][0]); h = prof[n][1] * (1 - t) + prof[n + 1][1] * t
        q = Matrix.Translation(V((lean, 0, high))) @ V((lean * .5, .06, 1)).to_track_quat("Z", "Y").to_matrix().to_4x4()
        w = r * (.05 + rng.random() * .06); o = ball((0, 0, 0), (w, w, w * .5), sub=1); o.data.transform(q @ Matrix.Translation(V((x, y, r * .52 * h)))); dots.append(o)
    out = [join(tops, "SporeCap_Hat"), join(unders, "SporeGlow_Gills"), join(stems, "Pulp_Stem"), join(dots, "SporeGlow_Dots")]
    def hat(p, n): return mix((1, 1, 1), (.30, .55, .62), step(.1, .7, V((p.x - lean, p.y, 0)).length / r) * .7)
    def st(p, n): return mix((.55, .75, .60), (1, 1, .92), step(0, high * .5, p.z))
    thin(out[2], 420 + 60 * extra); thin(out[3], 260); slim(out, most)
    shade(out, {"SporeCap_Hat": hat, "Pulp_Stem": st}, ao=.5, dist=.5); export(name, out)

def ShroomTall(): _shroom("ShroomTall", 3.0, 1.15, .35, 1, 3)
def ShroomWide(): _shroom("ShroomWide", 1.25, 1.35, .1, 2, 4)
def ShroomSmall(): _shroom("ShroomSmall", .55, .30, .05, 3, 5, 480)

def HangVine():
    """Hangs from a roof (origin at the top): a bunch of vines with lights in them, 3 m."""
    reset(); rng = random.Random(4); vines, leaves, lights = [], [], []
    for i in range(6):
        a = i * 1.05; x, y = math.cos(a) * .22, math.sin(a) * .22; l = 1.6 + rng.random() * 1.5; w = rng.random() * .25
        pts = [(x * .5, y * .5, .15), (x + w * .3, y, -l * .35), (x * 1.3 - w * .2, y * 1.2, -l * .7), (x * 1.2, y * 1.3, -l)]
        vines.append(tube(pts, [.022, .018, .014, .006], 5))
        for k in range(5):
            t = .2 + k * .17; z = -l * t; s = 1 if k % 2 else -1
            lf = ball((0, 0, 0), (.085, .045, .008), sub=1); lf.data.transform(Matrix.Translation(V((x * 1.1 + s * .06, y * 1.1, z))) @ Matrix.Rotation(rng.random() * 6, 4, "Z") @ Matrix.Rotation(.9, 4, "Y")); leaves.append(lf)
        lights.append(ball((x * 1.2, y * 1.3, -l - .03), (.04, .04, .055), sub=2))
    out = [thin(join(vines, "Vine_Rope"), 420), join(leaves, "Moss_Leaves"), thin(join(lights, "SporeGlow_Buds"), 200)]; slim(out, 430); shade(out, ao=.3, dist=.2); export("HangVine", out)


# ------------------------------------------------------------------ the Frozen Deep
def IceCluster():
    """A bush of ice as high as you."""
    reset(); rng = random.Random(7)
    big = [_shard((x, y, -.1), w, l, r, 90 + k) for k, (x, y, w, l, r) in enumerate(((0, 0, (.06, .04, 1), 2.1, .27), (.26, .06, (.55, .1, 1), 1.45, .19), (-.24, .10, (-.6, .25, 1), 1.3, .18), (.02, .26, (.05, .75, 1), 1.15, .17), (-.04, -.24, (-.1, -.7, 1), 1.05, .15), (.30, -.18, (.9, -.5, .9), .8, .12), (-.30, -.16, (-.9, -.5, .8), .75, .11), (.18, .30, (.6, .9, .7), .7, .1)))]
    o = facet(big, "Ice_Spikes", 8); base = facet([_rock((0, 0, .02), (.55, .5, .14), 5, 2)], "Snow_Foot", 6)
    def ice(p, n): return mix((.62, .78, .95), (1, 1, 1), step(.0, 1.6, p.z) + .3 * max(0, n.z))
    shade([o, base], {"Ice_Spikes": ice}, ao=.4, dist=.4); export("IceCluster", [o, base])

def Icicles():
    """Hang from a roof, a row of them (origin at the top)."""
    reset(); rng = random.Random(8)
    o = facet([_shard((rng.uniform(-.7, .7), rng.uniform(-.35, .35), .1), (rng.uniform(-.05, .05), rng.uniform(-.05, .05), -1), rng.uniform(.4, 1.5), rng.uniform(.05, .12), 120 + i) for i in range(11)], "Ice_Row", 8)
    shade([o], {"Ice_Row": lambda p, n: mix((1, 1, 1), (.66, .82, 1), step(-.1, -1.2, p.z))}, ao=.3, dist=.3); export("Icicles", [o])


# ------------------------------------------------------------------ the Ember Core
def Basalt():
    """A stack of six-sided columns, like at a certain causeway."""
    reset(); rng = random.Random(9); cols = []
    for i in range(-2, 3):
        for j in range(-2, 3):
            x, y = i * .52 + (j % 2) * .26, j * .45
            d = math.hypot(x, y)
            if d > 1.15: continue
            h = max(.25, 1.9 - d * 1.25 + rng.uniform(-.22, .22)); bpy.ops.mesh.primitive_cylinder_add(vertices=6, radius=.295, depth=h + .2, location=(x, y, h / 2 - .1), rotation=(0, 0, math.pi / 6)); cols.append(bpy.context.active_object)
    o = join(cols, "Basalt_Columns"); _only(o); bpy.ops.object.shade_flat()
    shade([o], {"Basalt_Columns": lambda p, n: (lambda k: mix((k, k, k), (1.0, .42, .2), step(.35, 0, p.z) * .7))(.78 + .3 * max(0, n.z) + noise.noise(p * 5) * .2)}, ao=.55, dist=.4); export("Basalt", [o])

def Geode():
    """An obsidian egg as big as a car, split open, star ore inside."""
    reset()
    shell = _rock((0, .1, .75), (1.05, .8, .95), 12, 4)
    m = shell.modifiers.new("c", "BOOLEAN"); m.operation = "DIFFERENCE"; m.solver = "EXACT"; k = ball((0, -.35, .85), (.78, .72, .70), sub=3); m.object = k; _only(shell); bpy.ops.object.modifier_apply(modifier="c"); bpy.data.objects.remove(k, do_unlink=True)
    shell = facet([shell], "Obsidian_Shell", 9); rng = random.Random(3); sp = []
    for i in range(34):
        a, b = rng.uniform(-1.25, 1.25), rng.uniform(-1.1, 1.1); d = V((math.sin(a) * math.cos(b), math.cos(a) * math.cos(b), math.sin(b))); at = V((0, -.35, .85)) + V((d.x * .78, d.y * .72, d.z * .70)); sp.append(_shard(at + d * .03, -d + V((rng.uniform(-.3, .3), 0, rng.uniform(-.3, .3))), rng.uniform(.14, .34), rng.uniform(.03, .06), 200 + i))
    c = facet(sp, "StarOre_Inside", 6); shade([shell, c], ao=.6, dist=.5); export("Geode", [shell, c])


# ------------------------------------------------------------------ the Rust Tunnels
def Drill():
    """A tunnel boring machine that never got any further: 3.4 m high, nose = -Y."""
    reset()
    turn = lambda o: (o.data.transform(Matrix.Translation(V((0, 0, 1.75))) @ Matrix.Rotation(math.radians(90), 4, "X")), o)[1]
    hull = turn(lathe([(0, -4.6), (1.35, -4.6), (1.5, -4.45), (1.5, -.5), (1.62, -.45), (1.62, .25), (1.45, .3), (0, .3)], 28)); bands = [turn(lathe([(1.5, z), (1.58, z + .02), (1.58, z + .16), (1.5, z + .18)], 28)) for z in (-4.0, -2.9, -1.8, -1.0)]
    face = turn(lathe([(1.42, .3), (1.42, .5), (1.0, .78), (.45, .98), (0, 1.02)], 28)); arms, teeth = [], []
    for i in range(6):
        a = i * math.pi / 3
        for k in range(5):
            r = .28 + k * .27; z = 1.0 - r * .36; p = V((math.cos(a + k * .09) * r, -z, 1.75 + math.sin(a + k * .09) * r)); arms.append(ball(p, (.13, .10, .13), sub=1)); teeth.append(cone(p, p + V((-.05, -.26, 0)), .085, .02, 6))
    treads = []
    for s in (1, -1):
        treads.append(box((s * 1.05, 2.3, .28), (.55, 4.0, .56), bevel=.22, seg=3)); treads += [box((s * 1.05, .55 + i * .29, .035), (.60, .16, .07), bevel=.01, seg=1) for i in range(13)] + [cyl((s * 1.34, .7 + i * .8, .3), .19, .06, axis="X") if False else ball((s * 1.33, .7 + i * .8, .3), (.05, .19, .19), sub=2) for i in range(5)]
    pipes = [tube([(s * 1.25, .4, 2.75), (s * 1.3, 2.0, 2.85), (s * 1.2, 4.3, 2.7)], [.09, .09, .09], 9) for s in (1, -1)] + [tube([(0, 4.5, 2.4), (.2, 5.0, 2.6), (.1, 5.6, 1.6), (.3, 6.4, .12)], [.17, .17, .17, .17], 10)]
    win = join([box((s * 1.36, 1.2, 2.35), (.10, .55, .30), (0, s * -28, 0), .03) for s in (1, -1)], "Pane_Windows"); lamp = join([ball((s * .95, -.42, 3.02), (.13, .08, .13), sub=2) for s in (1, -1)], "MineLight_Lamps")
    out = [join([hull] + bands, "RustPaint_Hull"), join([face] + arms + pipes, "RustMetal_Face"), join(teeth, "Iron_Teeth"), join(treads, "Gunmetal_Treads"), win, lamp]
    for o in out[:2]: _only(o); bpy.ops.object.shade_auto_smooth(angle=math.radians(35)) if hasattr(bpy.ops.object, "shade_auto_smooth") else None
    def rust(p, n): f = noise.fractal(p * 1.9, 1, 2, 4) + .3 * step(1.2, .3, p.z); return mix((1, 1, 1), (.50, .26, .16), step(-.02, .30, f) * .9)
    shade(out, {"RustPaint_Hull": rust, "RustMetal_Face": rust}, ao=.6, dist=.6); export("Drill", out)


ALL = [Sporeback, Shard, Cinder, ShroomTall, ShroomWide, ShroomSmall, HangVine, IceCluster, Icicles, Basalt, Geode, Drill]
if __name__ == "__main__":
    want = sys.argv[1:]
    for f in ALL:
        if not want or f.__name__ in want: f()

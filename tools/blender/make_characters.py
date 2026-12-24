"""Builds the monkey, hands, arms and monsters. Run: python3 tools/blender/make_characters.py [Name ...]   (pip install bpy)"""
import os, sys, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
from kit import _only


# ------------------------------------------------------------------ proboscis monkey (origin = eyes, no legs, no tail)
def ProboscisMonkey():
    reset()
    head = [ball((0, 0.02, 0.01), (0.105, 0.115, 0.108)), ball((0, 0.045, 0.06), (0.092, 0.095, 0.06)),
            both(ball((0.082, -0.015, -0.045), (0.042, 0.052, 0.062)))]                     # cheek ruff
    ruff = [ball((0, -0.04, -0.105), (0.085, 0.055, 0.05)), ball((0, 0.045, -0.13), (0.105, 0.085, 0.085))]
    torso = [ball((0, 0.045, -0.24), (0.135, 0.105, 0.12)), ball((0, 0.035, -0.36), (0.15, 0.125, 0.14)),
             ball((0, -0.035, -0.40), (0.135, 0.13, 0.12)),                                  # the pot belly
             both(ball((0.125, 0.04, -0.205), (0.062, 0.062, 0.062))),                       # shoulders
             ball((0, 0.04, -0.475), (0.12, 0.10, 0.075))]
    # tufts: a swept-back crown and shaggy bottom edge
    tufts = [tube([(x, 0.0, 0.10), (x * 1.1, 0.055, 0.135), (x * 1.2, 0.115, 0.13)], [0.028, 0.02, 0.004]) for x in (-0.045, -0.015, 0.015, 0.045)]
    skirt = []
    for i in range(14):
        a = i / 14 * 2 * math.pi
        x, y = 0.115 * math.cos(a), 0.04 + 0.095 * math.sin(a)
        skirt.append(cone((x, y, -0.485), (x * 1.12, 0.04 + (y - 0.04) * 1.12, -0.572), 0.03))
    beard = [cone((x, -0.075, -0.10), (x * 1.2, -0.10, -0.17), 0.022) for x in (-0.055, -0.028, 0.0, 0.028, 0.055)]
    furm = fuse([head, ruff, torso, tufts, skirt, beard], "Fur_Body", 0.0072, 5, 3000, 0.0035, 38)

    face = fuse([ball((0, -0.062, 0.012), (0.071, 0.052, 0.062)), ball((0, -0.082, -0.052), (0.055, 0.045, 0.036)),
                 both(ball((0.038, -0.094, 0.060), (0.036, 0.02, 0.013))),                  # brow
                 both(ball((0.05, -0.088, -0.012), (0.026, 0.022, 0.02))),                  # cheekbones
                 tube([(-0.050, -0.098, -0.064), (-0.034, -0.114, -0.060), (0, -0.126, -0.062), (0.034, -0.114, -0.060), (0.050, -0.098, -0.064)], [0.006, 0.0085, 0.0095, 0.0085, 0.006])],
                "Face_Body", 0.0046, 3, 1400)
    # What moves in a face is loose; the game melts it into one piece with a joint for each (FaceRig.cs).
    jaw = fuse([tube([(-0.050, -0.096, -0.068), (-0.036, -0.112, -0.076), (0, -0.126, -0.080), (0.036, -0.112, -0.076), (0.050, -0.096, -0.068)], [0.006, 0.0085, 0.010, 0.0085, 0.006]),
                ball((0, -0.082, -0.084), (0.044, 0.036, 0.017))], "Face_Jaw", 0.0046, 3, 260)
    pivot(jaw, (0, -0.045, -0.062))
    gum = ball((0, -0.082, -0.071), (0.044, 0.034, 0.010), sub=2); gum.name = "Mouth_In"; pivot(gum, (0, -0.082, -0.062))
    tooth = join([ball((x, -0.1135 + abs(x) * 0.45, -0.0705), (0.0052, 0.004, 0.0066 + (0.004 if abs(x) > 0.02 else 0)), sub=1) for x in (-0.027, -0.0165, -0.0055, 0.0055, 0.0165, 0.027)], "Tooth_Up")
    ears = join(both(fuse([ball((0.112, 0.02, 0.012), (0.009, 0.031, 0.037)), ring((0.121, 0.016, 0.012), 0.029, 0.0085, (0, 78, 0)), ball((0.104,0.03,0.012),(0.012,0.02,0.02))],
                          "e", 0.0045, 3, 300)), "Face_Ears")
    face = join([face, ears], "Face_Body")
    nose = fuse([ball((0, -0.108, 0.006), (0.017, 0.02, 0.028)), ball((0, -0.135, -0.018), (0.029, 0.03, 0.036)),
                 ball((0, -0.158, -0.058), (0.036, 0.033, 0.046)), ball((0, -0.168, -0.102), (0.043, 0.037, 0.044)),
                 ball((0, -0.166, -0.128), (0.039, 0.034, 0.028)), both(ball((0.024, -0.15, -0.125), (0.018, 0.02, 0.018)))],
                "Nose", 0.0046, 5, 1100)
    pivot(nose, (0, -0.112, 0.01))
    whites = join(both(ball((0.0385, -0.0995, 0.026), (0.0265, 0.021, 0.0255), sub=2)), "EyeWhite_Body")
    live = [jaw, gum, tooth, whites]
    for side, k in (("A", 1), ("B", -1)):
        eye = (0.0385 * k, -0.0995, 0.026)
        iris = ball((0.0378 * k, -0.1135, 0.0255), (0.0166, 0.0082, 0.0172), sub=2); iris.name = "Iris_" + side; pivot(iris, eye)
        pupil = ball((0.0378 * k, -0.1168, 0.0255), (0.0098, 0.0062, 0.0104), sub=2); pupil.name = "Eye_" + side; pivot(pupil, eye)
        glint = join([ball((0.0378 * k + 0.0052, -0.1222, 0.0325), 0.0036, sub=1), ball((0.0378 * k - 0.004, -0.1225, 0.0195), 0.0018, sub=1)], "EyeWhite_Glint" + side); pivot(glint, eye)
        # Half an eggshell over the eye: it turns down round the eye's middle.
        lid = ball(eye, (0.0290, 0.0250, 0.0282), (0, 0, 0), sub=3)
        bm = bmesh.new(); bm.from_mesh(lid.data)
        bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=V(eye) + V((0, 0, 0.0095)), plane_no=(0, 0.62, 1), clear_inner=True)
        edge = [e for e in bm.edges if e.is_boundary]
        got = bmesh.ops.extrude_edge_only(bm, edges=edge)
        for v in [x for x in got["geom"] if isinstance(x, bmesh.types.BMVert)]: v.co = V(eye) + (v.co - V(eye)) * 0.90
        bm.normal_update(); bm.to_mesh(lid.data); bm.free()
        lid.name = "Face_Lid" + side; pivot(lid, eye)
        brow = fuse([tube([(0.016 * k, -0.118, 0.0600), (0.036 * k, -0.1185, 0.0660), (0.060 * k, -0.103, 0.0600)], [0.0048, 0.0072, 0.0030], 8)], "Brow_" + side, 0.0042, 1, 110, 0.0016, 60)
        pivot(brow, (0.038 * k, -0.105, 0.062))
        live += [iris, pupil, glint, lid, brow]

    hair = fur(70, 6, 0.30)
    def fp(p, n):
        c = hair(p, n)
        belly = step(-0.055, -0.115, p.y) * step(-0.22, -0.30, p.z) * step(0.14, 0.07, abs(p.x))       # creamy front
        chest = step(-0.03, -0.07, p.y) * step(-0.085, -0.115, p.z) * step(0.10, 0.05, abs(p.x))
        back = step(0.06, 0.13, p.y)
        crown = step(0.055, 0.1, p.z)
        t = mix((0.80, 0.80, 0.80), (1.0, 1.0, 1.0), max(belly, chest * 0.8))
        t = mix(t, (0.56, 0.50, 0.48), back * 0.7)
        t = mix(t, (0.66, 0.52, 0.48), crown * 0.8)
        return tuple(a * b for a, b in zip(c, t))
    def facep(p, n):
        k = 1 - 0.30 * step(0.03, 0.0, abs(abs(p.x) - 0.034) + abs(p.z - 0.022)) * step(-0.06, -0.09, p.y)
        lips = step(0.018, 0.006, abs(p.z + 0.072)) * step(-0.090, -0.11, p.y)
        return mix((0.95 * k, 0.86 * k, 0.82 * k), (0.62, 0.40, 0.38), lips * 0.55)
    def nosep(p, n):
        t = step(-0.03, -0.13, p.z)
        k = 1 + noise.fractal(p * 90, 1, 2, 2) * 0.10
        nost = step(0.02, 0.009, (V((abs(p.x), p.y, p.z)) - V((0.02, -0.158, -0.142))).length)
        return mix(tuple(k * x for x in mix((1, 0.96, 0.94), (1.0, 0.78, 0.74), t)), (0.25, 0.12, 0.12), nost)
    belly = furm
    objs = [furm, face, nose] + live
    shade(objs, {"Fur_Body": fp, "Face_Body": facep, "Face_Jaw": facep, "Nose": nosep}, ao=0.62, dist=0.12)
    shade([o for o in live if "Lid" in o.name], {"Face_LidA": lambda p, n: (0.86, 0.76, 0.72), "Face_LidB": lambda p, n: (0.86, 0.76, 0.72)}, ao=0.15, dist=0.03)
    # The pale belly is its own part so it keeps its cream colour whatever fur colour you pick.
    pot = fuse([ball((0, -0.052, -0.395), (0.118, 0.122, 0.118)), ball((0, -0.03, -0.29), (0.082, 0.082, 0.07)),
                ball((0, -0.05, -0.12), (0.055, 0.05, 0.035))], "Belly_Body", 0.0085, 6, 700, 0.002, 40)
    navel = lambda p, n: tuple(x * (1 - 0.5 * step(0.016, 0.004, (p - V((0, -0.173, -0.42))).length)) for x in fur(60, 5, 0.14)(p, n))
    shade([pot, furm, nose], {"Belly_Body": navel, "Fur_Body": fp, "Nose": nosep}, ao=0.5, dist=0.10)
    export("ProboscisMonkey", [furm, face, pot, nose] + live)


# ------------------------------------------------------------------ hand (RIGHT hand, palm down, fingers forward, origin = palm)
def Hand():
    """A palm, a thumb and two fat fingers. Every finger is two parts, <Finger>1 and <Finger>2, that the game bends at their joints."""
    reset()
    palm = fuse([ball((0, 0.008, 0.002), (0.040, 0.044, 0.0185)), ball((0.004, -0.020, 0.004), (0.043, 0.021, 0.0165)),
                 ball((0.028, 0.012, -0.006), (0.021, 0.030, 0.016)), ball((-0.022, 0.018, -0.006), (0.019, 0.029, 0.014)),
                 tube([(0, 0.035, 0.001), (0, 0.062, 0.002), (0, 0.085, 0.003)], [0.029, 0.0235, 0.024])], "Limb_Palm", 0.0034, 4, 700)
    objs = [palm]
    def finger(name, base, dirs, lens, r):
        p = V(base)
        for k, (d, l) in enumerate(zip(dirs, lens)):
            d = V(d).normalized(); q = p + d * l; r0, r1 = r * (1.06 - .08 * k), r * (.98 - .1 * k)
            seg = tube([p, p + d * l * .5, q], [r0, (r0 + r1) * .5, r1], 12)
            # The tube's own round ends reach past the joint, so neighbours always overlap when they bend.
            o = join([seg, ball(p, r0 * 1.02, sub=2)], "Limb_%s%d" % (name, k + 1)); thin(o, 230); pivot(o, p); objs.append(o)
            if k == 1:
                up = V((0, 0, 1)) - d * d.z; up.normalize()
                n = join([ball(q - d * r * .05 + up * r1 * .70, (r * .60, r * .80, r * .26), [math.degrees(x) for x in d.to_track_quat("-Y", "Z").to_euler()], sub=2)], "Eye_%sNail" % name); thin(n, 60)
                pivot(n, p); objs.append(n)
            p = q
    finger("Index", (0.0215, -0.030, 0.003), [(0.10, -1, -0.10), (0.05, -1, -0.30)], (0.040, 0.036), 0.0152)
    finger("Middle", (-0.0175, -0.030, 0.003), [(-0.10, -1, -0.10), (-0.05, -1, -0.30)], (0.042, 0.038), 0.0156)
    finger("Thumb", (0.034, 0.016, -0.005), [(0.95, -0.72, -0.20), (0.45, -1, -0.24)], (0.032, 0.030), 0.0146)
    cuff = fuse([tube([(0, 0.052, 0.002), (0, 0.075, 0.003), (0, 0.098, 0.003)], [0.029, 0.0325, 0.029])]
                + [cone((0.026 * math.cos(a), 0.06, 0.002 + 0.022 * math.sin(a)), (0.033 * math.cos(a), 0.030, 0.002 + 0.028 * math.sin(a)), 0.011)
                   for a in [k * 2 * math.pi / 9 for k in range(9)]], "Fur_Cuff", 0.0042, 2, 700)
    objs.append(cuff)
    def skinp(p, n):
        k = 1 + noise.fractal(p * 130, 1, 2, 3) * 0.10
        crease = step(0.35, 0.9, -n.z)                          # palm is a bit pinker and paler
        return tuple(k * x for x in mix((0.86, 0.86, 0.88), (1.0, 0.90, 0.86), crease))
    paints = dict([(o.name, skinp) for o in objs if o.name.startswith("Limb")], Fur_Cuff=lambda p, n: tuple(0.86 * x for x in fur(120, 1, 0.3)(p, n)))
    shade([palm, cuff], paints, ao=0.35, dist=0.03)
    shade([o for o in objs if o not in (palm, cuff)], paints, ao=0.0)      # joints that get hidden shadows would show them when bent
    export("Hand", objs)


def ArmSeg():
    """One furry arm segment along +Z from 0 to 1 m; the game stretches it between the joints."""
    reset()
    o = tube([(0, 0, 0), (0, 0, 0.12), (0, 0, 0.35), (0, 0, 0.65), (0, 0, 0.9), (0, 0, 1)], [0.42, 0.5, 0.52, 0.45, 0.38, 0.36], 14)
    for v in o.data.vertices:  # the round ends must not stick out past the joints (the length gets stretched, the radius doesn't)
        if v.co.z > 1: v.co.z = 1 + (v.co.z - 1) * 0.2
        elif v.co.z < 0: v.co.z *= 0.2
    o = join([o], "Fur_Arm")
    h = fur(5.5, 0.5, 0.32)
    shade([o], {"Fur_Arm": lambda p, n: tuple(0.88 * x for x in h(p, n))}, ao=0.0, rays=1)
    export("ArmSeg", [o])


# ------------------------------------------------------------------ Brute (origin = feet)
def Brute():
    """The Brute: an ape-demon, 2.4 m, with a jaw that hangs open too far, one broken horn, bones showing through old wounds."""
    reset()
    spine = [cone((x * 0.5, 0.40 - abs(x) * .3, 1.55 + z), (x * 0.75, (0.78 if x == 0 else 0.66) - abs(x) * .3, 1.78 + z), 0.065 if x == 0 else 0.05)
             for x, z in ((0, .36), (0, .14), (0, -.08), (0, -.30), (0, -.5), (.35, .22), (-.35, .22), (.33, -.02), (-.33, -.02), (.28, -.24), (-.28, -.24))]
    lats = both(tube([(0.46, 0.10, 1.66), (0.42, 0.06, 1.38), (0.30, 0.0, 1.10)], [0.13, 0.12, 0.07]))
    traps = both(tube([(0.06, 0.02, 2.02), (0.26, 0.10, 1.95), (0.48, 0.05, 1.86)], [0.13, 0.16, 0.13]))
    body = fuse([ball((0, 0.05, 1.52), (0.50, 0.35, 0.38)), ball((0, 0.02, 1.12), (0.35, 0.28, 0.36)), ball((0, 0.26, 1.78), (0.42, 0.28, 0.24)),
                 both(ball((0.42, 0.06, 1.74), (0.24, 0.24, 0.22))), both(ball((0.2, -0.23, 1.55), (0.22, 0.12, 0.15))), lats, traps,
                 ball((0, 0.03, 0.86), (0.31, 0.26, 0.2)), tube([(0, 0.1, 1.85), (0, -0.12, 1.92), (0, -0.25, 1.95)], [0.22, 0.2, 0.17])]
                + spine, "Brute_Body", 0.026, 3, 3700, 0.020, 8)
    # Horns: one curls all the way round, one snapped off long ago.
    horn = tube([(0.12, -0.28, 2.12), (0.25, -0.24, 2.24), (0.40, -0.26, 2.27), (0.50, -0.38, 2.22), (0.50, -0.50, 2.12), (0.43, -0.58, 2.08)], [0.068, 0.062, 0.052, 0.040, 0.024, 0.005], 10)
    stub = tube([(-0.12, -0.28, 2.12), (-0.24, -0.24, 2.23), (-0.34, -0.25, 2.26)], [0.068, 0.062, 0.054], 9)
    snap = [cone((-0.33 + a, -0.25 + b, 2.26), (-0.40 + a * 1.4, -0.27 + b, 2.27 + c), 0.024, seg=5) for a, b, c in ((0, .02, .03), (0, -.02, -.01), (.01, 0, .05))]
    head = fuse([ball((0, -0.34, 2.03), (0.175, 0.2, 0.17)), tube([(0.15, -0.46, 2.12), (0.06, -0.535, 2.085), (0, -0.53, 2.07)], [0.04, 0.052, 0.04]), tube([(-0.15, -0.46, 2.12), (-0.06, -0.535, 2.085), (0, -0.53, 2.07)], [0.04, 0.052, 0.04]),
                 both(ball((0.135, -0.40, 1.99), (0.065, 0.10, 0.06))), both(cone((0.16, -0.26, 2.03), (0.29, -0.18, 2.10), 0.05)), tube([(0, -0.36, 2.20), (0, -0.24, 2.22), (0, -0.10, 2.14)], [0.03, 0.05, 0.05])],
                "Brute_Head", 0.0145, 2, 1900, 0.008, 16)
    # The face is bare: a squashed snout, lips pulled back over the gums.
    face = fuse([ball((0, -0.49, 2.00), (0.105, 0.09, 0.07)), tube([(0.12, -0.44, 1.955), (0.085, -0.545, 1.965), (0, -0.60, 1.985), (-0.085, -0.545, 1.965), (-0.12, -0.44, 1.955)], [0.03, 0.036, 0.040, 0.036, 0.03]),
                 both(ball((0.034, -0.585, 2.022), (0.026, 0.026, 0.024))), both(tube([(0.05, -0.55, 2.05), (0.10, -0.50, 2.02), (0.13, -0.43, 1.98)], [0.014, 0.018, 0.012]))], "BruteSkin_HeadFace", 0.0085, 1, 1000)
    jaw = fuse([tube([(0.145, -0.33, 1.90), (0.125, -0.47, 1.795), (0.07, -0.565, 1.75), (0, -0.59, 1.745), (-0.07, -0.565, 1.75), (-0.125, -0.47, 1.795), (-0.145, -0.33, 1.90)], [0.045, 0.05, 0.052, 0.054, 0.052, 0.05, 0.045]),
                ball((0, -0.44, 1.765), (0.10, 0.12, 0.035)), cone((0, -0.60, 1.735), (0, -0.66, 1.66), 0.035), both(tube([(0.14, -0.345, 1.88), (0.135, -0.36, 1.95), (0.125, -0.38, 2.0)], [0.016, 0.011, 0.016]))], "BruteSkin_Jaw", 0.0125, 1, 900)
    mouth = join([ball((0, -0.42, 1.865), (0.118, 0.125, 0.085), sub=2)] + both(ball((0.036, -0.606, 2.018), (0.012, 0.009, 0.012), sub=1)), "Black_Mouth")
    tongue = join([tube([(0, -0.38, 1.83), (0.01, -0.50, 1.85), (0.03, -0.61, 1.82), (0.05, -0.665, 1.74), (0.045, -0.67, 1.66)], [0.045, 0.05, 0.043, 0.032, 0.012], 9)], "Flesh_HeadTongue")
    up = [(0.105, -0.485, 1.945, .055), (0.082, -0.535, 1.945, .13), (0.050, -0.572, 1.95, .06), (0.018, -0.592, 1.955, .065)]
    low = [(0.118, -0.475, 1.825, .06), (0.092, -0.535, 1.795, .16), (0.056, -0.572, 1.785, .065), (0.019, -0.588, 1.785, .06)]
    teeth = join([cone((s * x, y, z), (s * x * 1.02, y - .02, z - l), .017 if l > .1 else .012, seg=6) for x, y, z, l in up for s in (1, -1)]
                 + [cone((s * x, y, z), (s * x * 1.05, y - .025, z + l * (1 if s > 0 or l < .1 else .5)), .020 if l > .1 else .013, seg=6) for x, y, z, l in low for s in (1, -1)] + [horn, stub] + snap, "Teeth_Head")
    eyes = join([ball((s * 0.070, -0.566, 2.050), (0.027, 0.018, 0.015), (0, s * 16, 0), sub=2) for s in (1, -1)], "MonsterEye_Head")
    for o in (head, face, jaw, mouth, tongue, teeth, eyes):
        pivot(o, (0, -0.2, 1.95))
    # Bare chest and belly, scars across it, and on its left the ribs come through.
    chest = fuse([both(ball((0.17, -0.285, 1.54), (0.19, 0.085, 0.13), (0, 0, 0))), [both(ball((0.075, -0.265 + .012 * i, 1.33 - i * .125), (0.075, 0.06, 0.062))) for i in range(4)], ball((0, -0.20, 1.14), (0.21, 0.09, 0.24))], "BruteSkin_Chest", 0.017, 2, 1300, 0.006, 14)
    wound = join([ball((0.27, -0.235, 1.30), (0.10, 0.055, 0.135), (0, -14, 24), sub=2)], "Flesh_Wound")
    ribs = join([tube([(0.19, -0.285, 1.395 - i * .065), (0.27, -0.295, 1.385 - i * .065), (0.355, -0.225, 1.40 - i * .065)], [0.010, 0.017, 0.012], 7) for i in range(4)], "Teeth_Ribs")
    scars = join([tube([(-0.30 + i * .055, -0.325 - i * .012, 1.62), (-0.20 + i * .055, -0.378 + i * .004, 1.52), (-0.13 + i * .055, -0.330 + i * .003, 1.41)], [.003, .009, .003], 5) for i in range(3)], "Flesh_Scars")
    for o, n in ((teeth, 1900), (tongue, 260), (ribs, 420), (scars, 200)): thin(o, n)
    out = [body, head, face, jaw, mouth, tongue, teeth, eyes, chest, wound, ribs, scars]
    for s, side in ((1, "L"), (-1, "R")):
        sh = (0.52 * s, 0.03, 1.74)
        a = fuse([tube([sh, (0.70 * s, 0.02, 1.4), (0.78 * s, -0.08, 1.08), (0.82 * s, -0.2, 0.75), (0.82 * s, -0.26, 0.52)], [0.2, 0.17, 0.125, 0.155, 0.105]),
                  ball((0.62 * s, 0.05, 1.56), (0.17, 0.18, 0.20)), ball((0.66 * s, -0.09, 1.30), (0.10, 0.095, 0.17)), ball((0.74 * s, 0.10, 1.26), (0.09, 0.085, 0.17)), ball((0.87 * s, -0.12, 0.84), (0.085, 0.10, 0.17)),
                  cone((0.80 * s, 0.02, 1.08), (0.86 * s, 0.24, 1.18), 0.06), [cone((0.86 * s, -0.06 - i * .05, 0.92 - i * .13), (0.93 * s, 0.09 - i * .05, 0.96 - i * .13), 0.045) for i in range(3)], ball((0.83 * s, -0.27, 0.42), (0.125, 0.11, 0.13))],
                 "Brute_Arm" + side, 0.020, 2, 1800, 0.015, 10)
        fingers = []; claws = []
        for x, l in ((-.105, .92), (-.037, 1.05), (.035, 1.02), (.10, .86)):
            k = 0.83 * s + x; fingers += [tube([(k, -0.31, 0.40), (k + x * .35, -0.42, 0.33), (k + x * .45, -0.44, 0.33 - .15 * l)], [0.050, 0.042, 0.032], 9), ball((k + x * .35, -0.425, 0.33), (.048, .044, .044), sub=2)]
            claws.append(tube([(k + x * .45, -0.44, 0.35 - .15 * l), (k + x * .5, -0.455, 0.25 - .15 * l), (k + x * .45, -0.40, 0.155 - .13 * l)], [0.031, 0.024, 0.003], 7))
        fingers.append(tube([(0.72 * s, -0.27, 0.42), (0.63 * s, -0.37, 0.36), (0.63 * s, -0.45, 0.28)], [0.05, 0.042, 0.032], 9)); claws.append(tube([(0.63 * s, -0.44, 0.30), (0.635 * s, -0.49, 0.21), (0.66 * s, -0.47, 0.13)], [0.031, 0.022, 0.003], 7))
        hand = fuse(fingers + [ball((0.83 * s, -0.30, 0.42), (0.125, 0.095, 0.105))], "BruteSkin_ArmHand" + side, 0.0135, 2, 1000, 0.004, 20)
        cl = join(claws, "Teeth_ArmClaws" + side)
        thin(cl, 520)
        for o in (a, hand, cl): pivot(o, sh)
        hip = (0.2 * s, 0.05, 0.88)
        g = fuse([tube([hip, (0.27 * s, -0.06, 0.52), (0.27 * s, 0.05, 0.12)], [0.19, 0.14, 0.085]), ball((0.27 * s, 0.09, 0.36), (0.085, 0.085, 0.13)), ball((0.27 * s, -0.08, 0.075), (0.115, 0.19, 0.07)),
                  [ball((0.27 * s + x, -0.25, 0.05), (0.042, 0.07, 0.045)) for x in (-.075, 0, .075)], cone((0.27 * s, -0.16, 0.54), (0.28 * s, -0.27, 0.60), 0.05)], "Brute_Leg" + side, 0.020, 2, 1050, 0.012, 9)
        toes = join([tube([(0.27 * s + x, -0.29, 0.065), (0.27 * s + x * 1.1, -0.36, 0.055), (0.27 * s + x * 1.1, -0.395, 0.012)], [0.026, 0.019, 0.003], 6) for x in (-.075, 0, .075)], "Teeth_Leg" + side + "Claws")
        thin(toes, 260); pivot(g, hip); pivot(toes, hip)
        out += [a, hand, cl, g, toes]
    h = fur(14, 5, 0.5)
    def bp(p, n): return tuple(x * mix((1, 1, 1), (0.55, 0.48, 0.55), step(0.1, 0.4, p.y))[i] for i, x in enumerate(h(p, n)))
    def ivory(p, n):   # old bone: dark and grooved at the root, pale at the tip
        r = (p - V((0, -.3, 2.1))).length if p.z > 2.05 else 1; k = .82 + .18 * math.sin(r * 95) if r < .5 else 1; return tuple(c * k for c in mix((.42, .33, .25), (1, .95, .82), step(.12, .42, r)))
    def skin(p, n): k = 1 + noise.fractal(p * 9, 1, 2, 3) * .35; return mix((k, k * .96, k * .94), (.5, .42, .46), step(0, .25, noise.fractal(p * 4.5, 1, 2, 2)) * .6)
    paints = {o.name: bp for o in out if o.name.startswith("Brute_")}; paints.update({o.name: skin for o in out if o.name.startswith("BruteSkin_")}); paints["Teeth_Head"] = ivory
    for o in out:   # claws: black at the root
        if "Claws" in o.name: top = max((o.matrix_world @ v.co).z for v in o.data.vertices); paints[o.name] = lambda p, n, top=top: mix((.96, .9, .78), (.16, .13, .12), step(.13, .03, top - p.z))
    shade(out, paints, ao=0.7, dist=0.35)
    export("Brute", out)


# ------------------------------------------------------------------ Crawler
def Crawler():
    reset()
    ribs = [tube([(0.2 * s, y, 0.66), (0.23 * s, y - .02, 0.52), (0.08 * s, y - .03, 0.43)], [0.022, 0.024, 0.012]) for y in (-0.22, -0.08, 0.06, 0.2) for s in (1, -1)]
    body = fuse([ball((0, 0.02, 0.62), (0.22, 0.38, 0.13)), ball((0, 0.5, 0.72), (0.24, 0.34, 0.21)), tube([(0, -0.3, 0.64), (0, -0.44, 0.70), (0, -0.52, 0.66)], [0.12, 0.09, 0.1]),
                 tube([(0, 0.8, 0.8), (0, 0.95, 1.0), (0, 0.85, 1.2)], [0.08, 0.05, 0.01])] + ribs
                + [cone((0, y, 0.74), (0, y + .06, 0.90), 0.04) for y in (-.2, -.05, .1, .25)] + [cone((0, y, .9), (0, y + .1, 1.06), 0.05) for y in (.4, .58)], "Crawler_Body", 0.018, 3, 2600, 0.01, 12)
    head = fuse([ball((0, -0.62, 0.66), (0.13, 0.17, 0.1)), both(ball((0.08, -0.72, 0.71), (0.055, 0.05, 0.035))), both(ball((0.09, -0.66, 0.60), (0.05, 0.1, 0.045)))],
                "Crawler_Head", 0.012, 2, 900, 0.005, 20)
    jaws = fuse(both(tube([(0.09, -0.68, 0.58), (0.15, -0.82, 0.54), (0.09, -0.95, 0.53), (0.02, -0.99, 0.54)], [0.035, 0.032, 0.022, 0.004])), "BruteSkin_Jaws", 0.009, 1, 600)
    teeth = join([cone((x, -0.77 + abs(x) * .3, 0.62), (x * 1.1, -0.80 + abs(x) * .3, 0.55), 0.011) for x in (-.08, -.05, -.02, .02, .05, .08)], "Teeth_Body")
    eyes = join(both(ball((0.05, -0.775, 0.70), (0.022, 0.014, 0.018), sub=2), ball((0.092, -0.745, 0.715), (0.015, 0.012, 0.013), sub=2), ball((0.03, -0.765, 0.735), (0.012, 0.01, 0.01), sub=1)), "MonsterEye_Body")
    out = [body, head, jaws, teeth, eyes]
    for i, y in enumerate((-0.24, 0.02, 0.28)):
        for s, side in ((1, "L"), (-1, "R")):
            hip = (0.17 * s, y, 0.64); f = (i - 1) * 0.32
            g = fuse([tube([hip, (0.42 * s, y + f * .4, 0.98), (0.60 * s, y + f * .7, 1.06)], [0.055, 0.042, 0.045]),
                      tube([(0.60 * s, y + f * .7, 1.06), (0.80 * s, y + f, 0.62), (0.94 * s, y + f * 1.2, 0.02)], [0.045, 0.034, 0.006]),
                      cone((0.62 * s, y + f * .7, 1.07), (0.70 * s, y + f * .7, 1.22), 0.03)], f"Crawler_Leg{side}{i}", 0.011, 1, 620)
            pivot(g, hip); out.append(g)
    def cp(p, n):
        k = 1 + noise.fractal(p * 16, 1, 2, 3) * 0.5
        return mix((k, k, k), (1.0, 0.55, 0.5), step(0.6, 0.48, p.z) * step(0.35, 0.1, abs(p.x)) * 0.6)
    shade(out, {o.name: cp for o in out if o.name.startswith("Crawler_")}, ao=0.6, dist=0.25)
    export("Crawler", out)


# ------------------------------------------------------------------ Statue
def _carve(o, *by):
    """Take these shapes out of it."""
    c = join(flat(by), "cut"); _only(o); m = o.modifiers.new("c", "BOOLEAN"); m.operation = "DIFFERENCE"; m.object = c; m.solver = "FLOAT"
    bpy.ops.object.modifier_apply(modifier="c"); bpy.data.objects.remove(c, do_unlink=True); return o

def Statue():
    """A weeping angel off somebody's grave: a veil, folded wings (one broken), a mouth that opens much too far."""
    reset()
    ang = lambda a, rx, ry, z: (rx * math.cos(a), ry * math.sin(a), z)
    robe = [tube([ang(a, .135, .092, 1.20), ang(a, .165, .115, 1.05), ang(a + .10, .205, .160, .70), ang(a + .22, .270 + .03 * (k % 2), .225 + .03 * (k % 3 == 0), .19)], [.030, .036, .042, .046], 9) for k, a in enumerate([i * math.tau / 17 for i in range(17)])]
    sash = [tube([ang(a, .150, .108, 1.215 + .02 * math.sin(a * 2)) for a in [i * math.tau / 12 for i in range(13)]], [.026] * 13, 8), tube([(.10, -.10, 1.21), (.13, -.17, 1.05), (.12, -.20, .78), (.15, -.23, .62)], [.024, .026, .030, .020], 8)]
    chest = [ball((0, 0, 1.56), (.185, .118, .20)), ball((0, 0, 1.32), (.135, .095, .18)), both(ball((.068, -.082, 1.565), (.066, .052, .062))), both(ball((.195, .005, 1.70), (.075, .072, .070)))] + [tube([(s * .17, -.05, 1.75), (s * .10, -.118, 1.62), (s * -.02, -.125, 1.42), (s * -.10, -.10, 1.26)], [.015, .017, .016, .014], 7) for s in (1, -1)]
    veil = [tube([(.10 * math.cos(a), .03 + .10 * abs(math.sin(a)), 2.13), (.135 * math.cos(a), .03 + .125 * abs(math.sin(a)), 1.98), (.150 * math.cos(a), .04 + .115 * abs(math.sin(a)), 1.80), (.20 * math.cos(a), .05 + .12 * abs(math.sin(a)), 1.60), (.17 * math.cos(a), .06 + .14 * abs(math.sin(a)), 1.38)], [.034, .036, .032, .030, .022], 8) for a in [math.pi * i / 9 for i in range(10)]] + [ball((0, .035, 2.085), (.118, .118, .118))]
    # The arms: one hand at its face, the other reaching for you.
    la = [tube([(.205, 0, 1.72), (.285, .0, 1.46), (.255, -.14, 1.30), (.155, -.235, 1.52), (.105, -.225, 1.74)], [.062, .050, .045, .036, .026]), ball((.098, -.222, 1.78), (.034, .020, .045))]
    la += [tube([(.098 + x, -.225, 1.81), (.090 + x * 1.5, -.222, 1.87), (.078 + x * 1.4, -.185, 1.935)], [.012, .010, .004], 6) for x in (-.026, -.008, .010, .028)]
    ra = [tube([(-.205, 0, 1.72), (-.275, -.03, 1.47), (-.265, -.22, 1.33), (-.225, -.44, 1.40)], [.062, .050, .042, .030]), ball((-.220, -.485, 1.405), (.040, .048, .022))]
    ra += [tube([(-.220 + x, -.52, 1.41), (-.220 + x * 1.7, -.60, 1.445), (-.220 + x * 1.9, -.68, 1.415)], [.0125, .0105, .003], 6) for x in (-.030, -.010, .011, .031)] + [tube([(-.185, -.46, 1.40), (-.150, -.52, 1.415), (-.140, -.57, 1.40)], [.013, .010, .004], 6)]
    drape = [tube([(s * .245, -.02 * k, 1.56 - .02 * k), (s * (.30 + .012 * k), .02 - .07 * k, 1.34 - .02 * k), (s * (.29 + .012 * k), .02 - .06 * k, 1.12 + .04 * k)], [.040, .034, .012], 7) for s in (1, -1) for k in range(3)]
    b = fuse([chest, robe, sash, veil, la, ra, drape, tube([(0, .015, 1.95), (0, .01, 1.72)], [.052, .066]), ball((0, 0, 1.08), (.165, .115, .13)), both(ball((.09, -.225, .175), (.045, .10, .035)))], "Statue_Body", .0092, 1, 9500, .0012, 40)
    # The face is carved on its own, finer.
    f = fuse([ball((0, -.018, 2.055), (.088, .108, .118)), ball((0, -.055, 1.945), (.056, .058, .060)), both(ball((.052, -.088, 2.012), (.030, .030, .024))), tube([(0, -.118, 2.085), (0, -.142, 2.032)], [.011, .016]),
              both(tube([(.014, -.118, 2.098), (.050, -.112, 2.104), (.080, -.080, 2.085)], [.012, .012, .008]))], "Statue_FaceBody", .0052, 2, 4200, .0008, 60)
    _carve(f, [ball((s * .042, -.128, 2.066), (.025, .042, .019), (0, s * 12, 0), sub=3) for s in (1, -1)], ball((0, -.128, 1.952), (.027, .060, .050), sub=3))
    # Wings: rows of long stone feathers.
    wings = []
    for s in (1, -1):
        wings.append(tube([(s * .06, .10, 1.62), (s * .20, .17, 1.80), (s * .33, .17, 1.77), (s * .40, .14, 1.62)], [.040, .040, .032, .020], 9))
        for row, (n, l, w) in enumerate(((9, .62, .034), (8, .38, .032), (7, .20, .028))):
            for i in range(n):
                t = i / (n - 1); a = (s * (.08 + .32 * t), .125 + .05 * math.sin(t * 3) - .012 * row + .004 * i, 1.70 + .10 * math.sin(t * 2.6) - .06 * t); L = l * (.62 + .42 * math.sin(.5 + t * 2.0))
                if s < 0 and i > 4 and row < 2: L *= .28 + .07 * ((i * 7) % 3)   # broken off
                q = ball((0, 0, -.5), (.5, .16, .55), sub=2); q.data.transform(Matrix.Translation(V(a)) @ Matrix.Rotation(s * -(.06 + .22 * t), 4, "Y") @ Matrix.Rotation(-.10, 4, "X") @ Matrix.Diagonal((w * 2.1, w * 1.1, L, 1))); wings.append(q)
    wings = join(wings, "Statue_WingsBody")
    base = join([box((0, 0, 0.055), (0.72, 0.64, 0.11), bevel=0.02), box((0, 0, 0.135), (0.62, 0.54, 0.06), bevel=0.02), box((0, -.322, .055), (.42, .012, .07), bevel=.004)], "Statue_Base")
    eyes = join(both(ball((.042, -.093, 2.066), (.027, .012, .021), sub=2)), "Black_EyeHoles"); mouth = join([ball((0, -.082, 1.952), (.029, .012, .052), sub=2)], "Black_StatueMouth")
    tears = join([tube(p, r, 5) for s in (1, -1) for p, r in (([(s * .046, -.118, 2.052), (s * .052, -.117, 2.015), (s * .050, -.106, 1.965), (s * .044, -.096, 1.915)], [.007, .005, .004, .002]), ([(s * .034, -.124, 2.052), (s * .033, -.121, 2.02), (s * .035, -.111, 1.99)], [.005, .0035, .002]))], "Black_Tears")
    crack = join([tube([(-.03, -.098, 2.150), (-.045, -.106, 2.115), (-.036, -.114, 2.095)], [.002, .0035, .002], 5)], "Black_Cracks")
    def sp(p, n):
        k = 0.92 + noise.fractal(p * 6, 1, 2, 4) * 0.22; vein = abs(noise.fractal(p * 3.2 + V((4, 2, 1)), 1, 2, 4)); c = mix((k, k, k * .98), (0.42, 0.44, 0.45), step(0.035, 0.0, vein) * 0.8)
        moss = step(.05, .3, noise.fractal(p * 5 + V((9, 0, 3)), 1, 2, 3) + .25 * max(0, n.z) + .30 * step(.5, .1, p.z) - .12); return mix(c, (.36, .42, .26), moss * .55)
    for o, n in ((wings, 3400), (tears, 200), (crack, 120)): thin(o, n)
    out = [b, f, wings, base, eyes, tears, mouth, crack]
    shade(out, {o.name: sp for o in out if o.name.startswith("Statue_")}, ao=0.85, dist=0.22)
    export("Statue", out)


# ------------------------------------------------------------------ Mimic's true face: goes over a normal monkey (origin = eyes)
def MimicMaw():
    reset()
    lipL = [tube([(0.02, -0.10, 0.10), (0.085, -0.13, 0.02), (0.09, -0.15, -0.14), (0.07, -0.16, -0.32), (0.01, -0.16, -0.45)], [0.022, 0.03, 0.032, 0.03, 0.018])]
    flesh = fuse(both(*lipL), "Flesh_Lips", 0.008, 2, 1300, 0.004, 30)
    inside = join([ball((0, -0.07, -0.17), (0.08, 0.085, 0.27), sub=3)], "Black_Throat")
    teeth = []
    for i in range(9):
        z = 0.05 - i * 0.055; w = 0.082 - abs(i - 4) * 0.008
        for s in (1, -1):
            teeth.append(cone((w * s, -0.155 - 0.005 * (4 - abs(i - 4)), z), (0.008 * s, -0.195, z - 0.012), 0.014))
    tongue = fuse([tube([(0, -0.12, -0.22), (0, -0.22, -0.25), (0.03, -0.30, -0.36), (0.06, -0.31, -0.5), (0.03, -0.36, -0.6)], [0.04, 0.04, 0.032, 0.025, 0.008])], "Flesh_Tongue", 0.009, 2, 500)
    eyes = join([ball(p, r, sub=2) for p, r in (((0.055, -0.12, 0.05), .016), ((-0.055, -0.12, 0.05), .016), ((0.10, -0.10, -0.02), .011), ((-0.10, -0.1, -0.02), .011), ((0.12, -0.10, -0.12), .012), ((-0.12, -0.1, -0.12), .012))], "MonsterEye_Mimic")
    out = [flesh, inside, join(teeth, "Teeth_Mimic"), tongue, eyes]
    shade(out, {}, ao=0.5, dist=0.12)
    export("MimicMaw", out)


# ------------------------------------------------------------------ Wilt: rotten flower monster
def Wilt():
    reset()
    stem = fuse([tube([(0, 0.05, 0.1), (0.08, 0.08, 0.6), (-0.05, 0.1, 1.1), (0.0, 0.02, 1.6), (0, -0.18, 1.95), (0, -0.30, 1.98)], [0.16, 0.10, 0.09, 0.08, 0.07, 0.08]),
                 ball((0, 0.05, 0.16), (0.24, 0.24, 0.17))]
                + [tube([(0, 0.05, 0.2), (0.32 * math.cos(a), 0.05 + 0.32 * math.sin(a), 0.16), (0.55 * math.cos(a + .3), 0.05 + 0.55 * math.sin(a + .3), 0.03)], [0.09, 0.06, 0.012]) for a in [k * 2 * math.pi / 7 for k in range(7)]]
                + [cone((0.0 + .07 * math.cos(k * 2.1), 0.07 + .07 * math.sin(k * 2.1), 0.45 + k * .13), (.2 * math.cos(k * 2.1), 0.07 + .2 * math.sin(k * 2.1), 0.5 + k * .13), 0.025) for k in range(9)],
                "Vine_Body", 0.017, 2, 2600, 0.01, 12)
    c = V((0, -0.40, 1.98)); fwd = V((0, -1, -0.25)).normalized(); q = fwd.to_track_quat("Z", "Y")
    petals = []
    for ringi, (n, l, w, tilt) in enumerate(((8, 0.50, 0.15, 0.30), (7, 0.38, 0.12, 0.75))):
        for k in range(n):
            a = (k + ringi * .5) / n * 2 * math.pi + 0.13 * math.sin(k * 5)
            d = q @ V((math.cos(a), math.sin(a), 0)); L = l * (1 + .15 * math.sin(k * 3.7))
            droop = V((0, 0, -0.16 * (1 + math.sin(k * 2.3) * .5)))
            p = [c + d * 0.08, c + d * (0.08 + L * .5) + fwd * L * tilt * .45, c + d * (0.08 + L) + fwd * L * tilt * .5 + droop]
            petals.append((p, w, d))
    bm = bmesh.new()
    for p, w, d in petals:
        side = d.cross(fwd).normalized(); rows = []
        for i in range(9):
            t = i / 8; pos = (1 - t) ** 2 * p[0] + 2 * t * (1 - t) * p[1] + t * t * p[2]
            ww = w * math.sin(min(1, t * 1.15 + .12) * math.pi) ** .7 * (1 + .12 * math.sin(i * 4.1)) + 0.004
            rows.append([bm.verts.new(pos + side * ww * u - fwd * (.05 * (1 - u * u)) * (1 - t)) for u in (-1, -.5, 0, .5, 1)])
        for a, b in zip(rows, rows[1:]):
            for k in range(4):
                bm.faces.new((a[k], a[k + 1], b[k + 1], b[k]))
    me = bpy.data.meshes.new("p"); bm.to_mesh(me); bm.free()
    po = bpy.data.objects.new("p", me); bpy.context.collection.objects.link(po)
    _m = po.modifiers.new("t", "SOLIDIFY"); _m.thickness = 0.016
    bpy.context.view_layer.objects.active = po; bpy.ops.object.modifier_apply(modifier="t")
    petal = join([po], "Petal_Head")
    maw = fuse([ring(c + fwd * .03, 0.13, 0.05, [math.degrees(x) for x in q.to_euler()]), ball(c - fwd * .08, 0.15)], "Flesh_Maw", 0.014, 2, 900, 0.008, 18)
    hole = join([ball(c + fwd * .01, 0.115, sub=2)], "Black_Maw")
    teeth = join([cone(c + q @ V((.125 * math.cos(a), .125 * math.sin(a), .06)), c + q @ V((.03 * math.cos(a), .03 * math.sin(a), .11)), 0.018) for a in [k * 2 * math.pi / 12 for k in range(12)]], "Teeth_Maw")
    for o in (petal, maw, hole, teeth):
        pivot(o, (0, -0.2, 1.95))
    out = [stem, petal, maw, hole, teeth]
    for s, side in ((1, "L"), (-1, "R")):
        sh = (0.05 * s, 0.05, 1.45)
        a = fuse([tube([sh, (0.35 * s, -0.02, 1.55), (0.6 * s, -0.2, 1.25), (0.55 * s, -0.45, 0.9), (0.45 * s, -0.62, 0.8)], [0.06, 0.055, 0.05, 0.04, 0.02]),
                  [tube([(0.45 * s, -0.6, 0.8), ((0.45 + x) * s, -0.72, 0.74 + z), ((0.45 + x * 1.3) * s, -0.82, 0.66 + z)], [0.025, 0.02, 0.004]) for x, z in ((-.1, 0), (0, .06), (.1, 0))],
                  [cone((0.35 * s, -0.02, 1.55), (0.38 * s, 0.02, 1.72), 0.03), cone((0.58 * s, -0.2, 1.25), (0.72 * s, -0.2, 1.33), 0.03)]], "Vine_Arm" + side, 0.012, 2, 900, 0.006, 16)
        leaf = ball((0.24 * s, 0.05, 1.3), (0.16, 0.10, 0.018), (20, 25 * s, 0), sub=2); leaf = join([leaf], "Vine_ArmLeaf" + side)
        pivot(a, sh); pivot(leaf, sh); out += [a, leaf]
    def vp(p, n):
        k = 0.9 + noise.fractal(p * 9, 1, 2, 3) * 0.5
        return mix((k, k, k), (0.55, 0.38, 0.30), step(.05, .45, noise.noise(p * 5)))
    def pp(p, n):
        r = (p - c).length; k = 0.9 + noise.fractal(p * 14, 1, 2, 3) * 0.35
        return mix(mix((k * .55, k * .4, k * .5), (k, k, k), step(.1, .3, r)), (0.28, 0.20, 0.13), step(.36, .56, r + noise.noise(p * 9) * .12))
    shade(out, {**{o.name: vp for o in out if o.name.startswith("Vine")}, "Petal_Head": pp}, ao=0.6, dist=0.25)
    export("Wilt", out)


# ------------------------------------------------------------------ Ore Golem
def _rock(loc, r, seed, sub=2):
    o = ball(loc, r, sub=sub)
    for v in o.data.vertices:
        d = noise.noise(V(v.co) * (1.6 / max(r if not hasattr(r, "__len__") else max(r), .01)) + V((seed, seed * 2, 0)))
        v.co += (v.co - V(loc)) * d * 0.45
    return o


def _shard(at, way, length, r, seed, lean=0.0):
    """A splinter of rock or crystal: six uneven sides that run to a point."""
    rng = random.Random(seed)
    d = V(way).normalized(); q = d.to_track_quat("Z", "Y"); a = V(at)
    bm = bmesh.new(); rows = []
    for h, w in ((0, 0.75), (0.28, 1.0), (0.66, 0.78)):
        rows.append([bm.verts.new(a + q @ V((math.cos(k * math.pi / 3 + seed) * r * w * (0.75 + rng.random() * 0.5), math.sin(k * math.pi / 3 + seed) * r * w * (0.75 + rng.random() * 0.5), length * h))) for k in range(6)])
    tip = bm.verts.new(a + q @ V((r * (rng.random() - .5) * .8, r * (rng.random() - .5) * .8, length)))
    for x, y in zip(rows, rows[1:]):
        for k in range(6): bm.faces.new((x[k], x[(k + 1) % 6], y[(k + 1) % 6], y[k]))
    for k in range(6): bm.faces.new((rows[-1][k], rows[-1][(k + 1) % 6], tip))
    bm.faces.new(list(reversed(rows[0])))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new("shard"); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new("shard", me); bpy.context.collection.objects.link(o)
    return o


def _skull(at, size, turn):
    """What's left of somebody who dug too deep: a monkey's skull. Bone, and the holes in it."""
    q = Matrix.Translation(V(at)) @ Matrix.Rotation(math.radians(turn[2]), 4, "Z") @ Matrix.Rotation(math.radians(turn[0]), 4, "X") @ Matrix.Rotation(math.radians(turn[1]), 4, "Y") @ Matrix.Scale(size, 4)
    bone = fuse([ball((0, 0.02, 0.03), (0.085, 0.095, 0.08)), ball((0, -0.06, -0.035), (0.052, 0.05, 0.045)), both(ball((0.045, -0.055, 0.03), (0.036, 0.03, 0.03))), both(ball((0.06, -0.02, -0.01), (0.02, 0.05, 0.016)))], "tmp", 0.011, 1, 420)
    hole = join(both(ball((0.036, -0.088, 0.018), (0.023, 0.016, 0.022), sub=1)) + [ball((0, -0.107, -0.012), (0.011, 0.01, 0.017), sub=1)], "tmp2")
    teeth = join([box((x, -0.098, -0.062), (0.009, 0.012, 0.022), bevel=0) for x in (-.03, -.015, 0, .015, .03)], "tmp3")
    for o in (bone, hole, teeth): o.data.transform(q)
    return [bone, teeth], hole


def OreGolem():
    """Whatever the miners woke up. A hunched heap of splintered rock with a furnace behind its teeth, and the last shift still stuck in it."""
    reset()
    def chunky(objs, name, tris):
        o = join(objs, name)
        m = o.modifiers.new("d", "DECIMATE"); m.decimate_type = "DISSOLVE"; m.angle_limit = math.radians(13)
        _only(o); bpy.ops.object.modifier_apply(modifier="d")
        bpy.ops.object.shade_flat()
        return o
    # The body leans forward; ribs of rock around a fire.
    ribs = []
    for i in range(4):
        for s in (1, -1):
            z = 1.50 - i * 0.155
            ribs.append(_shard((0.34 * s, 0.02, z + 0.05), (-0.62 * s, -0.86, -0.18), 0.52 - i * 0.045, 0.075, 40 + i * 3 + s))
    body = chunky([_rock((0, 0.20, 1.42), (0.46, 0.30, 0.44), 1, 3), _rock((0, 0.12, 0.90), (0.33, 0.27, 0.22), 2), _rock((0.40, 0.08, 1.70), (0.27, 0.27, 0.24), 3), _rock((-0.42, 0.10, 1.74), (0.34, 0.31, 0.28), 4), _rock((0, 0.34, 1.76), (0.34, 0.26, 0.24), 5), _rock((0, 0.02, 1.70), (0.22, 0.18, 0.14), 23)]
                  + ribs + [_shard((x, y, z), w, l, r, 60 + k) for k, (x, y, z, w, l, r) in enumerate(((-.52, .16, 1.88, (-.5, .3, 1), .46, .12), (-.30, .30, 1.94, (-.2, .4, 1), .55, .13), (.50, .16, 1.82, (.6, .3, .9), .34, .10), (.05, .48, 1.80, (.1, .9, .8), .42, .13), (-.62, .05, 1.70, (-1, 0, .5), .30, .10), (.18, .46, 1.40, (.3, 1, .2), .30, .11), (-.2, .46, 1.30, (-.3, 1, .1), .34, .11)))], "Rock_Body", 0)
    fire = fuse([ball((0, -0.02, 1.33), (0.27, 0.16, 0.30)), ball((0, -0.02, 1.02), (0.17, 0.12, 0.13))], "Ember_Body", 0.03, 1, 260)
    # A head that's mostly jaw, pushed out in front.
    head = chunky([_rock((0, -0.30, 1.96), (0.215, 0.23, 0.14), 6, 3), _rock((0, -0.44, 1.99), (0.17, 0.10, 0.065), 27), _shard((0.13, -0.24, 2.03), (0.5, 0.5, 0.9), 0.32, 0.07, 81), _shard((-0.12, -0.22, 2.04), (-0.55, 0.45, 0.9), 0.42, 0.08, 82), _shard((0.0, -0.18, 2.06), (0.05, 0.7, 0.9), 0.26, 0.07, 83),
                   _rock((0.175, -0.26, 1.80), (0.06, 0.12, 0.10), 28), _rock((-0.175, -0.26, 1.80), (0.06, 0.12, 0.10), 29),
                   _rock((0, -0.36, 1.655), (0.19, 0.185, 0.062), 7), _rock((0, -0.50, 1.66), (0.11, 0.06, 0.05), 30)]
                  + [_shard((0.165 * math.sin(a), -0.33 - 0.165 * math.cos(a), 1.90), (0.1 * math.sin(a), 0.05, -1), 0.13 + 0.05 * (i % 2), 0.032, 90 + i) for i, a in enumerate([-1.25, -.85, -.42, 0, .42, .85, 1.25])]
                  + [_shard((0.15 * math.sin(a), -0.35 - 0.16 * math.cos(a), 1.68), (0.1 * math.sin(a), 0.05, 1), 0.11 + 0.05 * ((i + 1) % 2), 0.03, 110 + i) for i, a in enumerate([-1.05, -.63, -.21, .21, .63, 1.05])], "Rock_Head", 0)
    throat = fuse([ball((0, -0.30, 1.79), (0.135, 0.15, 0.10))], "Ember_HeadThroat", 0.02, 1, 160)
    eyes = join(both(ball((0.088, -0.522, 1.952), (0.036, 0.022, 0.015), (0, -24, 0), sub=2)), "MonsterEye_HeadEyes")
    for o in (head, throat, eyes):
        pivot(o, (0, -0.1, 1.8))
    crystals = join([_shard((x, y, z), w, l, r, 130 + k) for k, (x, y, z, w, l, r) in enumerate(((-.40, .30, 1.86, (-.3, .5, 1), .62, .075), (-.22, .40, 1.84, (0, .7, 1), .48, .06), (-.54, .24, 1.80, (-.8, .5, .9), .42, .055), (.36, .30, 1.80, (.4, .6, 1), .38, .055), (.12, .52, 1.62, (.2, 1, .5), .36, .055), (-.30, .46, 1.50, (-.5, 1, .2), .28, .05), (.44, -.12, 1.62, (.5, -.8, .5), .20, .04)))], "Crystal_Body")
    _only(crystals); bpy.ops.object.shade_flat()
    bones, holes = [], []
    for at, size, turn in (((0.30, -0.23, 1.70), 1.15, (-12, 14, 22)), ((-0.30, -0.21, 1.06), 1.05, (10, -28, -30)), ((-0.50, -0.18, 1.80), 1.1, (-18, 10, -28))):
        b, h = _skull(at, size, turn); bones += b; holes.append(h)
    # An arm that's still trying to get out.
    bones += [tube([(0.20, -0.20, 1.02), (0.30, -0.36, 1.00), (0.34, -0.47, 1.10)], [0.020, 0.017, 0.016], 7)] + [tube([(0.34, -0.47, 1.10), (0.34 + x, -0.52, 1.16), (0.34 + x * 1.5, -0.50, 1.23)], [0.009, 0.008, 0.005], 5) for x in (-.03, 0, .03)]
    bones = join(bones, "Bone_Body"); holes = join(holes, "Black_BodyHoles")
    # and somebody's pickaxe
    axe = join([tube([(0.14, 0.44, 1.66), (0.26, 0.76, 2.06)], [0.019, 0.017], 7)], "Wood_BodyAxe")
    iron = join([tube([(0.09, 0.80, 2.03), (0.25, 0.745, 2.055), (0.41, 0.66, 2.01)], [0.008, 0.026, 0.007], 6)], "Metal_BodyAxe")
    out = [body, fire, head, throat, eyes, crystals, bones, holes, axe, iron]
    for s, side in ((1, "L"), (-1, "R")):
        big = 1.0 if s > 0 else 1.2                                      # one of them is a club
        sh = (0.55 * s, 0, 1.6)
        fist = (0.70 * s, -0.20, 0.50)
        a = chunky([_rock((0.66 * s, 0.02, 1.36), (0.17 * big, 0.17 * big, 0.26), 8 + s), _rock((0.74 * s, -0.05, 0.95), (0.19 * big, 0.19 * big, 0.27), 10 + s), _rock(fist, (0.24 * big, 0.22 * big, 0.19 * big), 12 + s, 3),
                    _shard((0.80 * s, 0.10, 1.02), (0.7 * s, 0.7, 0.5), 0.34 * big, 0.09, 150 + s), _shard((0.78 * s, 0.08, 1.38), (0.8 * s, 0.5, 0.7), 0.30 * big, 0.08, 152 + s)]
                   + [_shard((fist[0] + x * big, fist[1] - 0.13 * big, fist[2] - 0.06), (x * 0.9, -0.55, -0.9), 0.40 * big, 0.062 * big, 155 + k + s) for k, x in enumerate((-.13, 0, .13))], "Rock_Arm" + side, 0)
        gem = join([_shard((0.80 * s, 0.10, 0.80), (0.8 * s, 0.6, 0.6), 0.26 * big, 0.045, 170 + s), _shard((0.73 * s, 0.13, 0.92), (0.4 * s, 0.9, 0.6), 0.22 * big, 0.04, 172 + s)], "Crystal_Arm" + side)
        _only(gem); bpy.ops.object.shade_flat()
        hip = (0.22 * s, 0.03, 0.82)
        g = chunky([_rock((0.25 * s, -0.03, 0.58), (0.18, 0.19, 0.23), 14 + s), _rock((0.27 * s, -0.05, 0.19), (0.20, 0.24, 0.19), 16 + s)] + [_shard((0.27 * s + x, -0.22, 0.10), (x, -1, -0.12), 0.17, 0.055, 180 + s) for x in (-.09, .09)] + [_shard((0.27 * s, -0.20, 0.60), (0.2 * s, -0.8, 0.6), 0.24, 0.07, 184 + s)], "Rock_Leg" + side, 0)
        for o in (a, gem): pivot(o, sh)
        pivot(g, hip); out += [a, gem, g]
    def rp(p, n):
        k = 0.50 + noise.fractal(p * 7, 1, 2, 3) * 0.30 + 0.12 * max(0, n.z)
        c = mix((k, k * .96, k * .94), (0.95, 0.55, 0.28), step(.28, .42, noise.noise(p * 11)) * .5)
        hot = max(step(0.30, 0.06, (p - V((0, -0.10, 1.3))).length * 0.8), step(0.24, 0.08, (p - V((0, -0.36, 1.79))).length))
        return mix(c, (2.2, 0.75, 0.25), hot * .75)                      # the fire shines on the rock around it
    def fp(p, n):
        k = noise.fractal(p * 13, 1, 2, 3)
        return mix((1, .9, .8), (1.15, 2.6, 2.4), step(.05, .5, k))
    def bp(p, n): return mix((.86, .80, .66), (.38, .27, .18), step(-.1, .5, noise.fractal(p * 22, 1, 2, 3)))
    shade(out, {**{o.name: rp for o in out if o.name.startswith("Rock")}, "Ember_Body": fp, "Ember_HeadThroat": fp, "Bone_Body": bp}, ao=0.7, dist=0.3)
    export("OreGolem", out)


def SwarmBug():
    reset()
    b = fuse([ball((0, 0.05, 0), (0.05, 0.085, 0.042)), ball((0, -0.05, 0.005), (0.036, 0.04, 0.032))], "Crawler_Bug", 0.009, 1, 260)
    wings = join(both(ball((0.075, 0.03, 0.035), (0.07, 0.032, 0.003), (0, -18, 15), sub=1)), "Glass_Wings")
    eyes = join(both(ball((0.02, -0.08, 0.016), 0.011, sub=1)), "MonsterEye_Bug")
    legs = join([tube([(0.03 * s, y, -0.02), (0.075 * s, y, -0.015), (0.09 * s, y - .01, -0.06)], [.006, .005, .002], 4) for y in (-.03, .02, .07) for s in (1, -1)], "Crawler_BugLegs")
    st = join([cone((0, 0.12, -0.01), (0, 0.18, -0.03), 0.012)], "Teeth_Sting")
    out = [b, wings, eyes, legs, st]
    shade(out, {}, ao=0.4, dist=0.05, rays=16)
    export("SwarmBug", out)


# ------------------------------------------------------------------ Bun-Bun, and what's inside
def BunBun():
    reset()
    f = fuse([ball((0, 0.03, 0.13), (0.115, 0.13, 0.125)), ball((0, -0.075, 0.27), (0.092, 0.088, 0.085)), both(ball((0.05, -0.135, 0.245), (0.04, 0.03, 0.032))),
              both(ball((0.085, 0.045, 0.075), (0.05, 0.085, 0.075))), both(ball((0.075, -0.05, 0.022), (0.036, 0.07, 0.024))), both(ball((0.045, -0.10, 0.09), (0.027, 0.03, 0.055))),
              both(tube([(0.035, -0.05, 0.33), (0.055, -0.035, 0.43), (0.062, -0.03, 0.53)], [0.026, 0.034, 0.018]))], "White_Bunny", 0.0068, 4, 2400, 0.002, 50)
    tail = fuse([ball((0, 0.165, 0.11), 0.045)], "White_Tail", 0.008, 1, 260, 0.004, 50)
    pink = join(both(ball((0.0555, -0.0665, 0.44), (0.014, 0.006, 0.055), (6, 6, 0), sub=2)) + [ball((0, -0.168, 0.265), (0.013, 0.009, 0.009), sub=2)], "Pink_Bunny")
    eyes = join(both(ball((0.048, -0.142, 0.293), (0.0165, 0.0125, 0.02), sub=2)), "Eye_Bunny")
    gl = join(both(ball((0.052, -0.153, 0.301), 0.005, sub=1)), "White_Glint")
    seam = join([tube([(0, -0.103, 0.20), (0, -0.112, 0.13), (0, -0.09, 0.05)], [0.003, 0.0035, 0.003], 6)] + [tube([(-0.012, -0.108, z), (0, -0.118, z), (0.012, -0.108, z)], [0.002] * 3, 5) for z in (.08, .11, .14, .17)], "Red_Seam")
    out = [f, tail, pink, eyes, gl, seam]
    shade(out, {"White_Bunny": fur(60, 4, 0.10)}, ao=0.45, dist=0.1)
    export("BunBun", out)


def Hollow():
    """What was inside Bun-Bun: ~3.2 m of raw sinew that still wears its skin as a hood, and a chest that opens like a mouth."""
    reset()
    # --- the trunk: a big ribcage on a waist that's far too thin, spine poking through
    back = [tube([(0, 0.06, 1.28), (0, 0.15, 1.52), (0, 0.18, 1.85), (0, 0.13, 2.15), (0, 0.02, 2.42), (0, -0.10, 2.62)], [0.115, 0.075, 0.095, 0.115, 0.095, 0.072])]
    back += both(tube([(0.05, 0.10, 2.30), (0.18, 0.06, 2.37), (0.30, 0.03, 2.30)], [0.10, 0.105, 0.10]))                       # shoulders
    back += both(tube([(0.06, 0.17, 2.24), (0.15, 0.16, 2.05), (0.17, 0.12, 1.86), (0.09, 0.14, 1.62)], [0.07, 0.085, 0.07, 0.035]))   # the muscles down its back
    back += both(tube([(0.05, -0.06, 2.50), (0.13, 0.02, 2.40), (0.24, 0.03, 2.34)], [0.035, 0.04, 0.05]))                       # neck to shoulder
    back += both(ball((0.075, 0.05, 1.31), (0.10, 0.10, 0.10))) + [ball((0, 0.04, 1.25), (0.09, 0.09, 0.09))]
    back += both(tube([(0.04, 0.0, 1.36), (0.07, -0.02, 1.50), (0.10, 0.02, 1.66)], [0.045, 0.030, 0.030]))                      # what's left of its belly
    ribs = []
    for i in range(6):
        z = 2.20 - i * 0.092; w = 0.225 - 0.012 * abs(i - 2); gape = 0.055 + 0.028 * i
        for s in (1, -1):
            ribs.append(tube([(0.05 * s, 0.17, z + 0.03), (w * s, 0.09, z), (w * 0.98 * s, -0.06, z - 0.05), ((gape + 0.055) * s, -0.185, z - 0.085)], [0.026, 0.030, 0.027, 0.020]))
    chest = both(tube([(0.045, -0.10, 2.31), (0.14, -0.08, 2.31), (0.22, -0.02, 2.31)], [0.05, 0.055, 0.05]))                    # collar bones
    knobs = [cone((0, 0.20 + .035 * math.sin(i * .5), 1.50 + i * .105), (0, 0.33 + .035 * math.sin(i * .5), 1.56 + i * .105), 0.036) for i in range(8)]
    body = fuse(back + ribs + chest + knobs, "Hollow_Body", 0.0125, 2, 3300, 0.006, 17)
    # The ribs in front are teeth.
    fangs = []
    for i in range(6):
        z = 2.20 - i * 0.092; gape = 0.055 + 0.028 * i
        for s in (1, -1): fangs.append(tube([((gape + 0.055) * s, -0.180, z - 0.085), ((gape + 0.010) * s, -0.225, z - 0.095), ((gape - 0.045) * s, -0.205, z - 0.115)], [0.021, 0.015, 0.002], 4))
    fangs = join(fangs, "Teeth_Body")
    inside = fuse([ball((0, 0.03, 1.98), (0.175, 0.115, 0.27)), ball((0, 0.05, 1.70), (0.10, 0.09, 0.14))], "GnashMouth_Body", 0.016, 2, 420, 0.008, 14)
    heart = fuse([ball((0.02, -0.095, 2.03), (0.045, 0.04, 0.056)), tube([(0.02, -0.08, 2.07), (0.05, -0.05, 2.16)], [0.02, 0.014]), tube([(0.0, -0.08, 2.0), (-0.07, -0.05, 1.90)], [0.016, 0.012])], "Organ_Body", 0.008, 2, 380)
    # --- the head: a rabbit's skull, torn open at the corners of the mouth
    P = (0, -0.08, 2.6)
    head = fuse([ball((0, -0.15, 2.81), (0.135, 0.16, 0.135)), ball((0, -0.30, 2.765), (0.072, 0.115, 0.065)), both(tube([(0.115, -0.13, 2.75), (0.110, -0.24, 2.735), (0.065, -0.35, 2.745)], [0.040, 0.034, 0.026])),
                 both(tube([(0.045, -0.265, 2.905), (0.095, -0.235, 2.89), (0.135, -0.17, 2.84)], [0.028, 0.034, 0.03])),            # brows
                 both(tube([(0.118, -0.10, 2.72), (0.112, -0.17, 2.60), (0.070, -0.31, 2.515), (0, -0.365, 2.50)], [0.034, 0.028, 0.027, 0.030])),  # jaw, hanging wide open
                 both(tube([(0.06, -0.09, 2.92), (0.10, -0.03, 3.10), (0.13, 0.05, 3.27), (0.115, 0.03, 3.42)], [0.042, 0.052, 0.040, 0.010])),
                 ball((0, -0.06, 2.68), (0.085, 0.085, 0.11))], "Hollow_Head", 0.0098, 2, 2200, 0.005, 18)
    # one ear hangs down, broken
    for v in head.data.vertices:
        if v.co.x < -0.03 and v.co.z > 3.12:
            k = (v.co.z - 3.12); v.co.z = 3.12 + k * 0.25 - k * k * 2.2; v.co.x -= k * 0.75; v.co.y -= k * 0.25
    socket = join(both(ball((0.075, -0.262, 2.835), (0.043, 0.036, 0.045), sub=2)) + both(ball((0.020, -0.408, 2.775), (0.010, 0.010, 0.016), sub=1)), "Black_HeadHoles")
    maw = fuse([ball((0, -0.20, 2.63), (0.095, 0.135, 0.085)), ball((0, -0.10, 2.64), (0.08, 0.09, 0.09))], "GnashMouth_Head", 0.009, 2, 420)
    tongue = fuse([tube([(0, -0.18, 2.555), (0.01, -0.30, 2.55), (0.035, -0.40, 2.49), (0.05, -0.425, 2.36), (0.045, -0.40, 2.26)], [0.035, 0.032, 0.026, 0.020, 0.005])], "GnashMouth_HeadTongue", 0.0075, 2, 320)
    pup = join(both(ball((0.073, -0.290, 2.835), 0.0125, sub=2)), "MonsterEye_Head")
    teeth = []
    for i in range(11):
        a = (i / 10 - .5) * 2.3; x, y = 0.094 * math.sin(a), -0.20 - 0.175 * math.cos(a)
        teeth.append(cone((x, y, 2.728), (x * .92, y + .012, 2.728 - 0.048 - .034 * ((i * 7) % 3) / 2), 0.0105))
        teeth.append(cone((x * .92, y + .02, 2.520 + 0.05 * abs(math.sin(a))), (x * .9, y + .03, 2.585 + 0.05 * abs(math.sin(a)) + .02 * ((i * 5) % 3) / 2), 0.0095))
    teeth += both(tube([(0.013, -0.402, 2.735), (0.014, -0.412, 2.67), (0.012, -0.398, 2.615)], [0.0125, 0.012, 0.004], 6))        # two long ones, it was a rabbit once
    teeth = join(teeth, "Teeth_Head")
    # Bun-Bun's skin, worn like a hood: it hangs in strips over head and shoulders.
    hood = fuse([ball((0, -0.085, 2.86), (0.140, 0.145, 0.125)), both(tube([(0.075, -0.05, 2.93), (0.115, 0.0, 3.08), (0.142, 0.066, 3.20)], [0.052, 0.058, 0.044]))]
                + [cone((0.125 * math.sin(a), -0.06 - 0.12 * math.cos(a), 2.84), (0.155 * math.sin(a), -0.05 - 0.13 * math.cos(a), 2.62 - 0.07 * (i % 3)), 0.042, 0.004) for i, a in enumerate((1.5, 1.95, 2.4, 2.9, 3.4, 3.9, 4.35, 4.8))], "White_HeadHood", 0.0105, 1, 900, 0.006, 26)
    for v in hood.data.vertices:
        if v.co.x < -0.03 and v.co.z > 3.12:
            k = (v.co.z - 3.12); v.co.z = 3.12 + k * 0.25 - k * k * 2.2; v.co.x -= k * 0.75; v.co.y -= k * 0.25
    bm = bmesh.new(); bm.from_mesh(hood.data)                                       # open in front, so the skull looks out
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.y < -0.165 + 0.35 * max(0, v.co.z - 2.93) and v.co.z < 3.0], context="VERTS"); bm.to_mesh(hood.data); bm.free()
    for o in (head, socket, maw, tongue, pup, teeth, hood): pivot(o, P)
    rag = fuse(both(ball((0.18, 0.05, 2.395), (0.16, 0.115, 0.055))) + [ball((0, 0.10, 2.40), (0.13, 0.10, 0.065))]
               + [cone((x, y, 2.38), (x * 1.12, y * 1.15, 2.05 - l), 0.058, 0.004) for x, y, l in ((.30, -.03, .10), (.22, .15, .22), (.10, .19, .05), (-.02, .20, .28), (-.14, .19, .02), (-.25, .14, .24), (-.32, -.02, .02), (.16, -.08, -.10), (-.18, -.08, -.02))], "White_Rags", 0.0125, 1, 1000, 0.007, 24)
    out = [body, fangs, inside, heart, head, socket, maw, tongue, pup, teeth, hood, rag]
    for s, side in ((1, "L"), (-1, "R")):
        sh = (0.30 * s, 0.02, 2.28)
        w = (0.50 * s, -0.24, 0.80)
        a = fuse([tube([sh, (0.40 * s, 0.07, 2.02), (0.47 * s, 0.11, 1.62)], [0.088, 0.070, 0.050]), ball((0.375 * s, 0.10, 1.96), (0.048, 0.055, 0.15), (0, -14 * s, 0)), ball((0.39 * s, 0.005, 1.92), (0.045, 0.045, 0.14), (0, -12 * s, 0)),   # upper arm, two muscles
                  ball((0.475 * s, 0.13, 1.60), (0.055, 0.060, 0.065)), cone((0.48 * s, 0.15, 1.60), (0.50 * s, 0.27, 1.66), 0.032),                                                             # an elbow with a spur
                  tube([(0.475 * s, 0.11, 1.60), (0.50 * s, 0.0, 1.25), w], [0.052, 0.058, 0.036]), ball((0.50 * s, 0.045, 1.40), (0.055, 0.062, 0.16), (18, 0, 0)),
                  ball((w[0], -0.275, 0.72), (0.070, 0.050, 0.090))]
                 + [tube([(w[0] + x * s, -0.29, 0.68), (w[0] + x * 1.7 * s, -0.37, 0.52), (w[0] + x * 1.75 * s, -0.36, 0.38)], [0.025, 0.021, 0.016]) for x in (-.050, -.017, .017, .050)]
                 + [tube([(w[0] - 0.05 * s, -0.25, 0.76), (w[0] - 0.13 * s, -0.31, 0.66), (w[0] - 0.14 * s, -0.36, 0.55)], [0.024, 0.020, 0.014])], "Hollow_Arm" + side, 0.0115, 2, 1400, 0.005, 20)
        claws = join([tube([(w[0] + x * 1.75 * s, -0.362, 0.40), (w[0] + x * 1.9 * s, -0.40, 0.27), (w[0] + x * 1.7 * s, -0.36, 0.12)], [0.0175, 0.015, 0.002], 4) for x in (-.050, -.017, .017, .050)] + [tube([(w[0] - 0.14 * s, -0.355, 0.57), (w[0] - 0.155 * s, -0.40, 0.47), (w[0] - 0.14 * s, -0.385, 0.36)], [0.016, 0.013, 0.002], 4)], "Claw_Arm" + side)
        hip = (0.11 * s, 0.05, 1.3)
        g = fuse([tube([hip, (0.17 * s, -0.10, 1.03), (0.185 * s, -0.17, 0.80)], [0.105, 0.098, 0.066]), ball((0.165 * s, -0.01, 1.05), (0.075, 0.080, 0.19), (-20, 0, 0)), ball((0.185 * s, -0.185, 0.79), (0.058, 0.055, 0.065)),
                  tube([(0.185 * s, -0.17, 0.80), (0.18 * s, 0.05, 0.52), (0.175 * s, 0.17, 0.33)], [0.062, 0.062, 0.036]), ball((0.18 * s, 0.035, 0.60), (0.055, 0.065, 0.13), (35, 0, 0)),       # a hare's hind leg
                  tube([(0.175 * s, 0.17, 0.33), (0.175 * s, 0.10, 0.16), (0.175 * s, -0.02, 0.05)], [0.038, 0.036, 0.040]), ball((0.175 * s, -0.09, 0.040), (0.062, 0.135, 0.038))], "Hollow_Leg" + side, 0.0118, 2, 1000, 0.005, 20)
        toes = join([cone(((0.175 + x) * s, -0.19, 0.036), ((0.175 + x * 1.35) * s, -0.31, 0.012), 0.019) for x in (-.04, 0, .04)], "Claw_Leg" + side)
        for o in (a, claws): pivot(o, sh)
        for o in (g, toes): pivot(o, hip)
        out += [a, claws, g, toes]
    def hp(p, n):
        # raw muscle: grey-pink with fibres running down it, darker and wetter towards the hands and the open chest
        k = 0.84 + noise.fractal(p * 8, 1, 2, 3) * 0.32
        fibre = noise.noise(V((p.x * 62, p.y * 62, p.z * 7))) * 0.5 + 0.5
        c = mix((k * .96, k * .72, k * .68), (k * .62, k * .26, k * .25), fibre * .75)
        c = mix(c, (k * 1.1, k * 1.02, k * .92), step(.10, .02, abs(noise.noise(p * 9 + V((4, 4, 4))))) * .45)       # sinew
        c = mix(c, (.34, .05, .06), step(1.1, .4, p.z) * step(.30, .42, abs(p.x)) * .8)
        return mix(c, (.42, .06, .07), step(.24, .05, abs(p.x)) * step(-.02, -.15, p.y) * step(1.4, 1.6, p.z) * step(2.4, 2.2, p.z) * .7)
    def headp(p, n):
        k = 0.92 + noise.fractal(p * 14, 1, 2, 3) * 0.25
        c = (k, k * .93, k * .84)
        c = mix(c, (.40, .10, .10), step(2.68, 2.55, p.z) * .8)
        return mix(c, (.22, .05, .05), step(.085, .045, (V((abs(p.x), p.y, p.z)) - V((.075, -.265, 2.835))).length) * .9)
    def ragp(p, n): return mix(mix((.80, .77, .72), (.52, .47, .42), step(.0, .5, noise.fractal(p * 9, 1, 2, 3))), (.36, .04, .05), step(-0.05, .28, noise.noise(p * 11)) * .85)
    def wetp(p, n): return mix((1, .8, .8), (.45, .3, .35), step(0, .5, noise.fractal(p * 18, 1, 2, 3)))
    shade(out, {**{o.name: hp for o in out if o.name.startswith("Hollow_")}, "Hollow_Head": headp, "White_Rags": ragp, "White_HeadHood": ragp, "GnashMouth_Body": wetp}, ao=0.72, dist=0.25)
    export("Hollow", out)


def Gnash():
    """The thing in the cave: pale, blind, hunched, and mostly mouth. ~2 m."""
    reset()
    body = fuse([tube([(0, 0.18, 0.86), (0, 0.27, 1.1), (0, 0.24, 1.38), (0, 0.06, 1.58), (0, -0.12, 1.62)], [0.17, 0.15, 0.20, 0.21, 0.13]),
                 both(tube([(0.05, 0.12, 1.5), (0.2, 0.06, 1.56), (0.3, -0.02, 1.48)], [0.1, 0.1, 0.085])),
                 ball((0, 0.12, 0.84), (0.17, 0.13, 0.12)), ball((0, 0.02, 1.34), (0.17, 0.13, 0.17))]
                + [both(tube([(0.03, 0.10 - .0 * i, 1.42 - i * .085), (0.165, 0.05, 1.38 - i * .085), (0.12, -0.1, 1.33 - i * .085), (0.02, -0.135, 1.31 - i * .085)], [0.012, 0.018, 0.017, 0.01])) for i in range(5)]
                + [ball((0, 0.245 + .05 * math.sin(i * .7), 0.95 + i * .095), (0.028, 0.034, 0.03)) for i in range(7)], "Gnash_Body", 0.0125, 2, 3400, 0.005, 20)
    # The head is one big jaw that never quite closes. Where the eyes should be there's only skin.
    head = fuse([ball((0, -0.24, 1.72), (0.145, 0.185, 0.115)), ball((0, -0.10, 1.70), (0.12, 0.12, 0.11)),
                 both(ball((0.075, -0.33, 1.755), (0.045, 0.035, 0.028))),                    # skin grown over the sockets
                 both(tube([(0.125, -0.16, 1.66), (0.125, -0.24, 1.52), (0.075, -0.40, 1.445), (0, -0.44, 1.43)], [0.034, 0.03, 0.03, 0.032])),  # lower jaw
                 both(tube([(0.13, -0.20, 1.68), (0.115, -0.34, 1.68), (0.05, -0.42, 1.675), (0, -0.43, 1.672)], [0.03, 0.028, 0.026, 0.026])),
                 both(tube([(0.12, -0.08, 1.76), (0.2, -0.03, 1.84), (0.245, 0.03, 1.94)], [0.035, 0.026, 0.005]))], "Gnash_Head", 0.0095, 2, 2000, 0.004, 20)
    maw = fuse([ball((0, -0.24, 1.60), (0.115, 0.17, 0.10)), ball((0, -0.13, 1.60), (0.10, 0.10, 0.10))], "GnashMouth_Head", 0.0085, 2, 500)
    tongue = fuse([tube([(0, -0.2, 1.515), (0.01, -0.36, 1.505), (0.03, -0.50, 1.44), (0.035, -0.56, 1.33)], [0.045, 0.042, 0.034, 0.014])], "GnashMouth_HeadTongue", 0.0075, 2, 400)
    teeth = []
    for i in range(13):
        a = (i / 12 - .5) * 2.5
        x, y = 0.118 * math.sin(a), -0.20 - 0.215 * math.cos(a)
        l = 0.06 + .035 * ((i * 7) % 3) / 2
        teeth.append(cone((x, y, 1.665), (x * .95, y + .012, 1.665 - l), 0.0125))
        teeth.append(cone((x * .92, y + .008, 1.462), (x * .9, y + .02, 1.462 + l * .95), 0.012))
    teeth = join(teeth, "Teeth_Head")
    for o in (head, maw, tongue, teeth):
        pivot(o, (0, -0.06, 1.64))
    out = [body, head, maw, tongue, teeth]
    for s, side in ((1, "L"), (-1, "R")):
        sh = (0.3 * s, -0.02, 1.48)
        a = fuse([tube([sh, (0.42 * s, 0.10, 1.16), (0.44 * s, 0.10, 1.04)], [0.085, 0.056, 0.06]), tube([(0.44 * s, 0.10, 1.04), (0.45 * s, -0.10, 0.74), (0.43 * s, -0.22, 0.52)], [0.06, 0.055, 0.042]),
                  ball((0.43 * s, -0.25, 0.46), (0.07, 0.055, 0.075)), [tube([((0.43 + x) * s, -0.27, 0.43), ((0.43 + x * 1.5) * s, -0.34, 0.32)], [0.026, 0.021]) for x in (-.045, 0, .045)]], "Gnash_Arm" + side, 0.0105, 2, 1500, 0.004, 20)
        claws = join([tube([((0.43 + x * 1.5) * s, -0.335, 0.335), ((0.43 + x * 1.75) * s, -0.40, 0.23), ((0.43 + x * 1.6) * s, -0.375, 0.09)], [0.021, 0.018, 0.002]) for x in (-.045, 0, .045)], "Claw_Arm" + side)
        hip = (0.12 * s, 0.12, 0.84)
        g = fuse([tube([hip, (0.2 * s, -0.10, 0.52), (0.19 * s, 0.14, 0.24), (0.18 * s, 0.02, 0.05)], [0.11, 0.075, 0.048, 0.042]), ball((0.18 * s, -0.07, 0.035), (0.06, 0.13, 0.036))], "Gnash_Leg" + side, 0.0115, 2, 1000, 0.004, 20)
        toes = join([cone(((0.18 + x) * s, -0.16, 0.035), ((0.18 + x * 1.3) * s, -0.26, 0.012), 0.019) for x in (-.035, 0, .035)], "Claw_Leg" + side)
        for o in (a, claws): pivot(o, sh)
        for o in (g, toes): pivot(o, hip)
        out += [a, claws, g, toes]
    def gp(p, n):
        k = 0.92 + noise.fractal(p * 7, 1, 2, 4) * 0.28
        c = (k, k * .97, k * .95)
        veins = step(0.10, 0.02, abs(noise.noise(p * 11 + V((3, 1, 7)))))
        c = mix(c, (0.62, 0.42, 0.52), veins * .45)
        c = mix(c, (0.5, 0.36, 0.34), step(0.5, 0.05, p.z) * .55)
        return mix(c, (0.55, 0.14, 0.13), step(1.60, 1.42, p.z) * step(-0.22, -0.36, p.y) * step(.12, .02, abs(p.x)) * .7)
    shade(out, {o.name: gp for o in out if o.name.startswith("Gnash_")}, ao=0.7, dist=0.25)
    export("Gnash", out)


def IronSuit():
    """Iron Boscis: armour that goes over the monkey's head and body (same origin as ProboscisMonkey: its eyes)."""
    reset()
    helmet = fuse([ball((0, 0.022, 0.014), (0.129, 0.139, 0.131)), ball((0, 0.03, -0.09), (0.112, 0.112, 0.07)),
                   both(ball((0.124, 0.02, 0.0), (0.024, 0.046, 0.05))), tube([(0, -0.09, 0.11), (0, 0.02, 0.152), (0, 0.13, 0.10)], [0.012, 0.017, 0.012])], "SuitRed_Helmet", 0.0046, 7, 3600)
    face = fuse([ball((0, -0.062, 0.0), (0.094, 0.088, 0.098)), ball((0, -0.088, -0.07), (0.066, 0.056, 0.042)),
                 both(tube([(0.018, -0.128, 0.052), (0.06, -0.122, 0.064), (0.094, -0.078, 0.05)], [0.012, 0.013, 0.01])),
                 ball((0, -0.125, 0.0), (0.022, 0.026, 0.034)), ball((0, -0.155, -0.03), (0.036, 0.036, 0.044)),
                 ball((0, -0.178, -0.07), (0.044, 0.04, 0.053)), ball((0, -0.186, -0.118), (0.05, 0.043, 0.048))], "SuitGold_Face", 0.0042, 6, 3000)
    eyes = join(both(ball((0.041, -0.142, 0.026), (0.029, 0.013, 0.011), (0, 14, 12))), "Reactor_Eyes")
    chest = fuse([ball((0, 0.045, -0.245), (0.156, 0.124, 0.115)), ball((0, -0.012, -0.29), (0.13, 0.118, 0.095)),
                  both(ball((0.142, 0.04, -0.205), (0.078, 0.078, 0.072))), both(ball((0.068, -0.075, -0.265), (0.066, 0.05, 0.056))),
                  ball((0, 0.10, -0.27), (0.10, 0.075, 0.12))], "SuitRed_Chest", 0.0050, 8, 3600)
    belly = fuse([ball((0, -0.028, -0.405), (0.150, 0.148, 0.10)), ball((0, 0.035, -0.385), (0.158, 0.136, 0.115)), ball((0, 0.03, -0.49), (0.136, 0.12, 0.07))], "SuitGold_Belly", 0.0056, 8, 2400)
    belt = join([ring((0, 0.008, -0.335), 0.146, 0.013, (0, 0, 0)), ring((0, 0.022, -0.515), 0.118, 0.018, (0, 0, 0))], "SuitRed_Belt")
    core = join([ball((0, -0.13, -0.255), (0.033, 0.017, 0.033), sub=2)], "Reactor_Core")
    rim = join([ring((0, -0.137, -0.255), 0.037, 0.0085, (90, 0, 0))], "SuitGold_Rim")
    pack = fuse([both(tube([(0.06, 0.165, -0.17), (0.065, 0.185, -0.30), (0.07, 0.165, -0.43)], [0.036, 0.043, 0.03]))], "SuitGold_Pack", 0.0055, 4, 900)
    out = [helmet, face, eyes, chest, belly, belt, core, rim, pack]
    def panels(p, n):
        # A little darker low down and between the plates, like it has been worn.
        k = 0.94 + noise.fractal(p * 26, 1, 2, 2) * 0.09
        return (k, k, k)
    shade(out, {o.name: panels for o in out if o.name.startswith("Suit")}, ao=0.6, dist=0.10)
    export("IronSuit", out)


ALL = [ProboscisMonkey, Hand, ArmSeg, Brute, Crawler, Statue, MimicMaw, Wilt, OreGolem, SwarmBug, BunBun, Hollow, Gnash, IronSuit]
if __name__ == "__main__":
    want = sys.argv[1:]
    for f in ALL:
        if not want or f.__name__ in want:
            f()

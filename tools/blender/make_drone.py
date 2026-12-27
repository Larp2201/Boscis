"""The drone ability: a racing drone with guards round its propellers, and the remote with a screen you hold in both hands. Run: python make_drone.py [names]
Drone: front -y, stands on z 0, propellers Black_Prop1..4 (pivot in the motor). Remote: origin between your hands, the screen looks at you (+y), up is +z."""
import math
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_props import *


def Drone():
    reset(); R = .175; H = .115; arms = [(s * .185, t * .185) for t in (-1, 1) for s in (1, -1)]
    # the body: a rounded shell, thinner at the front
    skin = loft([[(w * math.copysign(abs(math.cos(a)) ** .6, math.cos(a)), y, z + h * math.copysign(abs(math.sin(a)) ** .7, math.sin(a))) for a in [k * math.tau / 20 for k in range(20)]]
                 for y, w, h, z in ((-.205, .020, .016, .118), (-.19, .045, .032, .120), (-.12, .066, .042, .124), (.0, .074, .046, .126), (.10, .066, .042, .124), (.165, .044, .030, .120), (.178, .018, .014, .118))])
    for f in skin.data.polygons: f.use_smooth = True
    frame = []; motors = []; parts = []; guards = []
    for i, (x, y) in enumerate(arms):
        d = math.hypot(x, y); ux, uy = x / d, y / d
        frame += [tube([(ux * .05, uy * .05, .112), (ux * .17, uy * .17, .100), (x, y, .100)], [.017, .012, .013], 8)]
        motors += [cyl((x, y, .092), (x, y, .128), .021, seg=16, bevel=.004)]
        guards += [ring((x, y, H + .02), R * .83, .0065, (0, 0, 0), 28, 6), ring((x, y, H - .018), R * .83, .0045, (0, 0, 0), 28, 6)]
        guards += [cyl((x + math.cos(a) * R * .83, y + math.sin(a) * R * .83, H - .018), (x + math.cos(a) * R * .83, y + math.sin(a) * R * .83, H + .02), .004, seg=6) for a in [k * math.tau / 8 for k in range(8)]]
        guards += [tube([(x, y, H - .02), (x + math.cos(a) * R * .83, y + math.sin(a) * R * .83, H - .018)], [.0045, .0035], 6) for a in [math.atan2(uy, ux) + k * math.tau / 3 for k in range(3)]]
        blades = [box((x + math.cos(a) * .068, y + math.sin(a) * .068, H + .020), (.118, .020, .003), (16, 0, math.degrees(a)), .0012, 1) for a in [k * math.tau / 3 + i for k in range(3)]] + [ball((x, y, H + .023), .012, sub=2)]
        p = join(blades, "Black_Prop%d" % (i + 1)); pivot(p, (x, y, H + .020)); parts.append(p)
        frame += [tube([(ux * .11, uy * .11, .10), (ux * .15, uy * .15, .03), (ux * .16, uy * .16, .004)], [.007, .006, .009], 7)]
    # the camera hangs in front, on a little fork
    eye = [ball((0, -.215, .098), .030, sub=3), cyl((0, -.236, .098), (0, -.250, .098), .019, seg=18, bevel=.003)]
    fork = both(tube([(.036, -.17, .118), (.040, -.21, .112), (.034, -.215, .098)], [.006] * 3, 7))
    pack = [box((0, .045, .176), (.074, .150, .036), bevel=.010, seg=3)]
    strap = [box((0, y, .177), (.080, .018, .041), bevel=.004) for y in (.0, .09)] + [tube([(.0, .115, .176), (.02, .135, .168), (.015, .145, .150)], [.006] * 3, 7)]
    ant = [tube([(s * .02, .165, .13), (s * .05, .20, .19), (s * .062, .212, .225)], [.003] * 3, 6) for s in (1, -1)] + [ball((s * .063, .213, .230), .009, sub=2) for s in (1, -1)]
    # what goes off when you press A: a small round one in a cradle, with a red button nose
    bomb = [ball((0, .02, .050), .040, (0, 0, 0), 3)]; cradle = [ring((0, .02, .050), .041, .004, (0, 0, 0), 24, 6), ring((0, .02, .058), .041, .004, (90, 0, 0), 24, 6)] + both(tube([(.03, .02, .085), (.041, .02, .055)], [.005] * 2, 6))
    band = [ring((0, 0, .126), .0, .0, (0, 0, 0), 3, 3)][:0] + [tube([(s * .070, -.13, .134), (s * .0785, .0, .137), (s * .070, .11, .134)], [.005] * 3, 6) for s in (1, -1)]
    done("Drone", [join([skin], "Yellow_Skin"), join(frame + fork + strap + ant, "Black_Frame"), join(guards, "Gunmetal_Guards"), join(motors + cradle, "Metal_Motors"), join(pack, "Rubber_Pack"), join(eye[:1], "Gunmetal_Eye"), join(eye[1:], "Glass_Lens"),
                   join(bomb, "Red_Bomb"), join(band, "White_Bands"), join([ball((s * .058, .158, .126), .010, sub=2) for s in (1, -1)], "NeonGreen_Lamps"), join([ball((s * .040, -.186, .134), .008, sub=2) for s in (1, -1)], "Light_Lamps")] + parts, ao=.5, dist=.15)


def DroneRemote():
    """24 cm wide; hands go on the two horns at x +-.095."""
    reset()
    # (seen from you: the plate faces +y and leans back a bit)
    body = loft([[(x, y + d * math.sin(a) * .5, z0 + h * math.cos(a)) for a in [k * math.tau / 16 for k in range(16)]] for x, z0, h, d, y in
                 ((-.125, -.034, .030, .026, 0), (-.112, -.030, .046, .036, 0), (-.085, -.018, .052, .042, 0), (-.045, -.004, .040, .038, 0), (0, 0, .036, .036, 0), (.045, -.004, .040, .038, 0), (.085, -.018, .052, .042, 0), (.112, -.030, .046, .036, 0), (.125, -.034, .030, .026, 0))])
    for f in body.data.polygons: f.use_smooth = True
    grips = [box((s * .100, .002, -.040), (.030, .046, .052), (0, s * 12, 0), .012, 3) for s in (1, -1)]
    hub = both(cyl((.075, .016, .006), (.075, .026, .006), .021, seg=22, bevel=.002)); knob = both(cyl((.075, .022, .006), (.075, .046, .006), .005, seg=10), ball((.075, .049, .006), .0115, sub=2))
    # the screen on its arm, with a hood against the sun
    W, T = .100, .150; zc = .046 + T / 2
    case = [box((0, -.004, zc), (W * 2 + .022, .016, T + .020), bevel=.007, seg=3), box((0, .006, zc + T / 2 + .012), (W * 2 + .026, .034, .004), (-10, 0, 0), .001, 1)] + [box((s * (W + .013), .006, zc), (.004, .034, T + .022), bevel=.001, seg=1) for s in (1, -1)]
    arm = [box((0, -.004, .036), (.050, .016, .030), bevel=.005)] + [tube([(s * .098, -.008, .024), (s * .118, -.010, .10), (s * .128, -.012, .19)], [.0055, .005, .004], 8) for s in (1, -1)]
    keys = [cyl((x, .014, -.016), (x, .021, -.016), .006, seg=12, bevel=.001) for x in (-.020, 0, .020)]
    done("DroneRemote", [join([body], "Rubber_Body"), join(grips + arm + hub, "Black_Grips"), join(knob, "Metal_Sticks"), join(case, "Gunmetal_Case"), join(keys, "White_Keys"), join([cyl((0, .015, .010), (0, .024, .010), .010, seg=16, bevel=.002)], "Red_Button"), join([ball((.036, .017, .012), .004, sub=2)], "NeonGreen_Lamp")], ao=.45, dist=.08)


if __name__ == "__main__":
    for f in [globals()[n] for n in (sys.argv[1:] or ["Drone", "DroneRemote"])]: f()

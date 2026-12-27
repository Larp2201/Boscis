"""The camera next to the lab's computer: a fat tablet in a rubber case, a real lens on its back (origin = the middle, the screen looks to -Y = +Z in the game).
Run: python3 tools/blender/make_peelcam.py [Name ...]"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
from make_props import cyl, lathe, done

def turn(o, deg, axis="X", at=(0, 0, 0)):
    o.data.transform(Matrix.Translation(V(at)) @ Matrix.Rotation(math.radians(deg), 4, axis)); return o

def PeelCam():
    reset(); w, h, d = .36, .27, .030
    body = [box((0, .001, 0), (w, d, h), bevel=.011, seg=4)]
    bezel = [box((0, -d / 2 - .0005, 0), (w - .028, .003, h - .028), bevel=.0012, seg=2)]
    # rubber corners, and a grip with finger bumps down both sides
    rub = []
    for sx in (-1, 1):
        for sz in (-1, 1): rub.append(box((sx * (w / 2 - .022), 0, sz * (h / 2 - .022)), (.056, d + .012, .056), bevel=.013, seg=4))
        rub.append(box((sx * (w / 2 + .004), .004, 0), (.022, d + .006, .15), bevel=.009, seg=3))
        rub += [cyl((sx * (w / 2 - .006), d / 2 + .004, z), (sx * (w / 2 + .012), d / 2 + .004, z), .0085, seg=14) for z in (-.054, -.027, 0, .027, .054)]
    # the back: a plate with the big lens on it, a flash and a little microphone
    plate = [box((.075, d / 2 + .005, .045), (.150, .012, .118), bevel=.010, seg=3)]
    ring = [turn(lathe([(.030, .000), (.047, .000), (.047, .016), (.044, .020), (.044, .028), (.041, .031), (.034, .031), (.032, .020), (.030, .016)], 40), -90, at=(.055, d / 2 + .009, .045))]
    knurl = [cyl((.055 + .0465 * math.cos(a), d / 2 + .012, .045 + .0465 * math.sin(a)), (.055 + .0465 * math.cos(a), d / 2 + .024, .045 + .0465 * math.sin(a)), .0016, seg=6) for a in [i * math.tau / 40 for i in range(40)]]
    glass = [turn(lathe([(0, .026), (.012, .0252), (.024, .0225), (.033, .017), (.033, .012), (0, .012)], 36), -90, at=(.055, d / 2 + .009, .045))]
    flash = [cyl((.122, d / 2 + .010, .078), (.122, d / 2 + .0145, .078), .0115, seg=20)]
    dark = [cyl((.122, d / 2 + .010, .045), (.122, d / 2 + .0125, .045), .005, seg=14)] + [cyl((.114 + i * .008, d / 2 + .010, .018), (.114 + i * .008, d / 2 + .0125, .018), .0021, seg=8) for i in range(3)]
    # a folded-out foot, like a photo frame's
    foot = [box((0, d / 2 + .004, -.060), (.12, .006, .012), bevel=.002, seg=2), box((0, d / 2 + .006, -.090), (.10, .005, .060), bevel=.002, seg=2)]
    front = [cyl((0, -d / 2 - .0035, h / 2 - .0195), (0, -d / 2 - .001, h / 2 - .0195), .0042, seg=16)]
    red = [cyl((-.105, .001, h / 2 - .002), (-.105, .001, h / 2 + .008), .013, seg=22)]
    lamp = [cyl((.030, -d / 2 - .0035, h / 2 - .0195), (.030, -d / 2 - .001, h / 2 - .0195), .0030, seg=12)]
    wheel = [cyl((-.055, .001, h / 2 - .002), (-.055, .001, h / 2 + .006), .011, seg=20)] + [cyl((-.055 + .011 * math.cos(a), .001 + .011 * math.sin(a), h / 2), (-.055 + .011 * math.cos(a), .001 + .011 * math.sin(a), h / 2 + .006), .0011, seg=5) for a in [i * math.tau / 18 for i in range(18)]]
    strap = [tube([(-w / 2 - .010, .002, .092), (-w / 2 - .034, .010, .070), (-w / 2 - .046, .014, .010), (-w / 2 - .040, .014, -.050), (-w / 2 - .010, .002, -.092)], [.0042] * 5, 8)]
    done("PeelCam", [join(body, "Beige_Body"), join(bezel + dark, "Black_Bezel"), join(rub, "Banana_Bumpers"), join(plate + foot, "HullDark_Back"), join(ring + knurl + wheel, "Metal_Lens"),
                     join(glass + front, "Glass_Lens"), join(flash, "Glow_Flash"), join(red, "ButtonRed_Shutter"), join(lamp, "NeonRed_Lamp"), join(strap, "Rubber_Strap")], ao=.25, dist=.02)

if __name__ == "__main__": PeelCam()

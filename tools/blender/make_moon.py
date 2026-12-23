"""The moon base (domes, arches, a rocket, a rover) and some furniture for the saloon and the rooftops.
Run: python3 tools/blender/make_moon.py [Name ...]   (pip install bpy).   Front = -Y (Unity's +Z)."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
from make_props import cyl, lathe, crisp
from make_town import mesh, finish


def dome(r, high, seg=24, rows=6, thick=.12):
    out = [(r * math.cos(t), high * math.sin(t)) for t in [math.pi / 2 * i / rows for i in range(rows + 1)]]
    return lathe(out, seg)


def arc(r, high, a, n=7, lift=.05):
    """A rib over the dome, from the edge up to near the top."""
    p = [math.pi / 2 * i / (n - 1) * .93 for i in range(n)]
    return [((r + lift) * math.cos(t) * math.cos(a), (r + lift) * math.cos(t) * math.sin(a), (high + lift) * math.sin(t)) for t in p]


def roof(name, r):
    """A dome for a room with walls of 2r: ribs, lit windows round the foot, a mast."""
    reset(); high = r * .52; ribs = []; lit = []
    for k in range(8):
        a = (k + .5) * math.pi / 4; ribs.append(thin(tube(arc(r, high, a), [.13] * 7, 6), 80))
        b = k * math.pi / 4; t = .42; c = Vector((r * math.cos(t) * math.cos(b), r * math.cos(t) * math.sin(b), high * math.sin(t))); n = Vector((math.cos(t) / r * math.cos(b), math.cos(t) / r * math.sin(b), math.sin(t) / high)).normalized()
        ribs.append(cyl(c - n * .12, c + n * .10, .52, .46, 14)); lit.append(cyl(c + n * .06, c + n * .12, .36, seg=14))
    foot = lathe([(r - .2, -.02), (r + .22, -.02), (r + .22, .22), (r + .05, .34), (r - .2, .34)], 24)
    top = [cyl((0, 0, high - .05), (0, 0, high + .3), .5, .36, 12), cyl((0, 0, high + .3), (0, 0, high + 2.0), .05, .03, 6), cyl((-.4, 0, high + 1.5), (.4, 0, high + 1.5), .025, seg=6)]
    finish(name, {"Hull_Dome": [dome(r, high)], "HullDark_Ribs": ribs + [foot] + top, "Light_Windows": lit, "Red_Beacon": [ball((0, 0, high + 2.05), .1, sub=1)]}, ao=.35, dist=1.0)


def MoonRoofBig(): roof("MoonRoofBig", 7.7)
def MoonRoof(): roof("MoonRoof", 5.75)


def MoonTube():
    """The round roof of a corridor: 8 m along X, 4.3 wide, starting on top of the walls."""
    reset(); r = 2.15; hi = 1.15; n = 8; v = []; f = []
    for x in (-4, 0, 4):
        for k in (1, .9):
            for i in range(n + 1): t = math.pi * i / n; v.append((x, -r * k * math.cos(t), hi * k * math.sin(t)))
    m = n + 1
    for s in range(2):
        for i in range(n):
            a = s * 2 * m + i; b = (s + 1) * 2 * m + i; f += [(a, a + 1, b + 1, b), (a + m, b + m, b + m + 1, a + m + 1)]
    ribs = [thin(tube([(x, -(r + .04) * math.cos(math.pi * i / 10), (hi + .04) * math.sin(math.pi * i / 10)) for i in range(11)], [.11] * 11, 6), 110) for x in (-3.9, -1.3, 1.3, 3.9)]
    ribs += [box((0, s * r, .02), (8, .24, .2), bevel=0) for s in (-1, 1)]
    finish("MoonTube", {"Hull_Tube": [mesh("t", v, f)], "HullDark_Ribs": ribs}, ao=.3, dist=.8)


def MoonDoor():
    """Goes round an opening of 3 x 3 m: cut corners, hazard stripes, a light over it."""
    reset(); d = .62; w = 1.5; h = 3.0; dark = []; yel = []
    for s in (-1, 1):
        dark += [box((s * (w + .14), 0, h / 2), (.34, d, h), bevel=.03, seg=1), box((s * (w + .2), 0, .2), (.6, d + .16, .4), bevel=.04, seg=1)]
        q = [(s * w, h), (s * (w - .62), h), (s * w, h - .62)]; v = [(x, y, z) for y in (-d / 2, d / 2) for x, z in q]
        dark.append(mesh("c", v, [(0, 1, 2), (5, 4, 3), (0, 3, 4, 1), (1, 4, 5, 2), (2, 5, 3, 0)]))
        for y in (-1, 1): yel += [box((s * (w + .14), y * (d / 2 + .006), .62 + i * .42), (.30, .02, .15), (0, s * y * -28, 0), 0) for i in range(5)]
    dark.append(box((0, 0, h + .17), (2 * w + .62, d, .36), bevel=.04, seg=1))
    lit = [box((0, s * (d / 2 + .03), h + .18), (1.3, .07, .12), bevel=0) for s in (-1, 1)]
    finish("MoonDoor", {"HullDark_Frame": dark, "Yellow_Stripes": yel, "Light_Bar": lit}, dist=.5)


def MoonWindow():
    """A porthole, 1.3 m across, for a wall .3 thick: you see it from both sides."""
    reset(); fr = []; lit = []
    for s in (-1, 1):
        y = s * .15; fr.append(cyl((0, y * .5, 0), (0, y + s * .12, 0), .66, .60, 20)); lit.append(cyl((0, y + s * .10, 0), (0, y + s * .135, 0), .47, seg=20))
        fr += [ball((.565 * math.cos(a), y + s * .115, .565 * math.sin(a)), .04, sub=1) for a in [k * math.pi / 4 + .39 for k in range(8)]]
        fr += [box((0, y + s * .14, 0), (.95, .02, .045), bevel=0), box((0, y + s * .14, 0), (.045, .02, .95), bevel=0)]
    finish("MoonWindow", {"HullDark_Ring": fr, "Window_Pane": lit}, dist=.3)


def MoonRocket():
    """Fifteen metres of it, on three fins."""
    reset(); prof = [(0, 1.5), (.9, 1.5), (1.25, 2.2), (1.62, 3.6), (1.8, 5.2), (1.78, 6.8), (1.635, 8.3), (1.6, 8.6), (1.25, 10.3), (.8, 11.8), (.35, 13.0), (0, 13.6)]
    r = lambda z: next(a[0] + (b[0] - a[0]) * (z - a[1]) / (b[1] - a[1]) for a, b in zip(prof[1:], prof[2:]) if a[1] <= z <= b[1])
    body = [lathe([p for p in prof if p[1] <= 8.6], 24)]; nose = [lathe([(1.0, 8.55)] + [(a + .012, b) for a, b in prof if b >= 8.6], 24), cyl((0, 0, 13.4), (0, 0, 15.0), .06, .02, 6)]
    band = [lathe([(r(z) - .1, z - .16), (r(z) + .05, z - .14), (r(z) + .05, z + .14), (r(z) - .1, z + .16)], 24) for z in (3.4, 6.9)]
    fins = []
    for k in range(3):
        a = k * 2 * math.pi / 3 + math.pi / 2; q = Matrix.Rotation(a, 3, 'Z'); out = [(1.45, 4.6), (2.3, 3.5), (3.05, 1.8), (3.3, 0), (2.8, 0), (2.4, 1.0), (1.6, 1.9), (1.15, 2.1)]
        v = [q @ Vector((x, y, z)) for y in (-.13, .13) for x, z in out]; n = len(out)
        fins += [mesh("f", v, [(0, 1, 6, 7), (1, 2, 5, 6), (2, 3, 4, 5), (n + 7, n + 6, n + 1, n), (n + 6, n + 5, n + 2, n + 1), (n + 5, n + 4, n + 3, n + 2)] + [(i, n + i, n + (i + 1) % n, (i + 1) % n) for i in range(n)]), cyl(q @ Vector((3.05, 0, 0)), q @ Vector((3.05, 0, .2)), .5, .4, 12)]
    bell = lathe([(.35, 1.7), (.45, 1.3), (.75, .7), (.95, .35), (.88, .35), (.65, .75), (.3, 1.3), (0, 1.35)], 18)
    port = []; lit = []
    for z in (5.0, 7.9):
        y = -r(z); port.append(cyl((0, y + .25, z), (0, y - .1, z + (.02 if z > 7 else 0)), .5, .46, 18)); lit.append(cyl((0, y + .1, z), (0, y - .13, z), .34, seg=18))
    steps = [cyl((-.25, -r(z) - .16, z), (.25, -r(z) - .16, z), .03, seg=6) for z in [2.2 + i * .36 for i in range(5)]] + [thin(tube([(s * .25, -r(2.0) - .16, 2.0), (s * .25, -r(3.0) - .16, 3.0), (s * .25, -r(3.9) - .16, 3.9)], [.03] * 3, 6), 60) for s in (-1, 1)]
    finish("MoonRocket", {"PaintWhite_Body": body, "Red_Paint": nose + band + fins, "HullDark_Bell": [bell] + port, "Glow_Windows": lit, "Metal_Steps": steps}, ao=.4, dist=1.2)


def SolarPanel():
    reset(); t = math.radians(28); q = Matrix.Rotation(-t, 3, 'X'); at = lambda x, y, z: q @ Vector((x, y, z)) + Vector((0, 0, 1.8)); deg = (-28, 0, 0)
    cells = [box(at(-1.65 + i * 1.1, -.85 + j * .85, .055), (1.02, .77, .03), deg, 0) for i in range(4) for j in range(3)]
    fr = [box(at(0, 0, 0), (4.5, 2.66, .07), deg, 0)] + [cyl((0, 0, 0), (0, 0, 1.75), .1, .08, 10), cyl((0, 0, 0), (0, 0, .08), .5, .44, 14), cyl(at(-1.8, 0, -.1), at(1.8, 0, -.1), .06, seg=8)] + [cyl((0, 0, .9), at(s * 1.5, 0, -.08), .035, seg=6) for s in (-1, 1)]
    lines = [box(at(-1.65 + i * 1.1 + k, 0, .074), (.012, 2.5, .006), deg, 0) for i in range(4) for k in (-.25, 0, .25)]
    finish("SolarPanel", {"PaintBlue_Cells": cells, "Metal_Frame": fr + lines}, dist=.6)


def MoonDish():
    """A dish of 5 m on a turntable, looking up at Earth (-Y and up)."""
    reset(); t = math.radians(48); q = Matrix.Rotation(t, 3, 'X'); at = lambda p: q @ Vector(p) + Vector((0, 0, 3.3))
    prof = [(0, 0), (.9, .07), (1.7, .27), (2.5, .62), (2.58, .64), (2.55, .56), (1.75, .16), (.9, -.06), (0, -.12)]
    b = lathe(prof, 28); b.data.transform(Matrix.Translation((0, 0, 3.3)) @ q.to_4x4())
    legs = [cyl((0, 0, 0), (0, 0, .3), 1.1, .95, 16), cyl((0, 0, .3), (0, 0, 2.6), .34, .26, 12), box((0, .1, 2.85), (.9, .8, .7), bevel=.05, seg=1)] + [cyl(at((s * 1.7 * math.cos(a), 1.7 * math.sin(a), .3)), at((0, 0, 1.7)), .035, seg=6) for s, a in ((1, .5), (-1, .5), (1, -1.57))]
    finish("MoonDish", {"PaintWhite_Dish": [b], "HullDark_Mount": legs, "Red_Horn": [cyl(at((0, 0, 1.55)), at((0, 0, 1.95)), .2, .12, 12)]}, ao=.35, dist=1.0)


def Rover():
    """Six wheels, two seats, a dish: 3.2 m long."""
    reset(); wheels = []; hub = []
    for s in (-1, 1):
        for y in (-1.2, 0, 1.2):
            c = Vector((s * .95, y, .38)); wheels += [ring(c, .29, .10, (0, 90, 0), 14, 5)] + [box(c + Vector((0, math.cos(a) * .385, math.sin(a) * .385)), (.24, .05, .05), (math.degrees(a), 0, 0), 0) for a in [k * math.pi / 5 for k in range(10)]]
            hub += [cyl(c - Vector((s * .12, 0, 0)), c + Vector((s * .10, 0, 0)), .13, .09, 10), cyl(c, (s * .45, y * .8, .62), .04, seg=6)]
    body = [box((0, 0, .66), (1.05, 2.9, .16), bevel=.04, seg=1), box((0, -1.25, .82), (.95, .45, .22), bevel=.05, seg=1), box((0, 1.15, .95), (1.0, .6, .45), bevel=.05, seg=1)]
    seat = [box((s * .27, .1, .82), (.42, .46, .12), bevel=.04, seg=1) for s in (-1, 1)] + [box((s * .27, .36, 1.12), (.42, .1, .6), (-10, 0, 0), .04, 1) for s in (-1, 1)]
    metal = [thin(tube([(s * .52, .5, .7), (s * .52, .5, 1.6), (s * .5, -.1, 1.75), (s * .5, -.95, 1.1), (s * .48, -1.1, .75)], [.03] * 5, 6), 110) for s in (-1, 1)] + [cyl((-.5, .5, 1.6), (.5, .5, 1.6), .03, seg=6), cyl((.35, 1.2, 1.15), (.35, 1.2, 2.2), .03, seg=6), box((0, -.62, 1.0), (.05, .05, .3), (20, 0, 0), 0)]
    dish = lathe([(0, 0), (.2, .04), (.36, .14), (.38, .13), (.2, .01), (0, -.04)], 16); dish.data.transform(Matrix.Translation((.35, 1.2, 2.2)) @ Matrix.Rotation(.7, 4, 'X'))
    finish("Rover", {"PaintWhite_Body": body, "Rubber_Wheels": wheels, "Metal_Frame": hub + metal, "Orange_Seats": seat, "HullDark_Dish": [dish], "Light_Lamps": [cyl((s * .33, -1.47, .84), (s * .33, -1.5, .84), .08, seg=12) for s in (-1, 1)]}, dist=.6)


def MoonFlag():
    """There's no wind on the moon: it stands out on a rod."""
    reset(); n = 8; v = [(.03 + 1.2 * i / n, .05 * math.sin(i * 1.3), 2.4 - .8 * j) for j in (0, 1) for i in range(n + 1)]; f = [(i, i + 1, n + 2 + i, n + 1 + i) for i in range(n)]
    v += [(x, y + .008, z) for x, y, z in v]; f += [tuple(2 * (n + 1) + k for k in q[::-1]) for q in f]
    ban = [thin(tube([(.35, s * .07, 2.12), (.45, s * .075, 1.93), (.65, s * .07, 1.85), (.86, s * .065, 1.95), (.93, s * .06, 2.05)], [.02, .07, .085, .06, .02], 8), 90) for s in (-1, 1)]
    finish("MoonFlag", {"Blue_Cloth": [mesh("c", v, f)], "Banana_Mark": ban, "Metal_Pole": [cyl((0, 0, 0), (0, 0, 2.5), .025, seg=8), cyl((0, 0, 2.42), (1.25, 0, 2.42), .012, seg=6), ball((0, 0, 2.52), .045, sub=1)]}, dist=.3)


# ------------------------------------------------------------------------------------------------ furniture

def Stool():
    """A low one: .36 round, .32 high."""
    reset(); s = lathe([(0, .19), (.33, .19), (.355, .215), (.36, .26), (.33, .305), (.22, .32), (0, .325)], 20)
    legs = [cyl((.24 * math.cos(a), .24 * math.sin(a), .2), (.31 * math.cos(a), .31 * math.sin(a), 0), .035, .026, 8) for a in [k * math.pi / 2 + .785 for k in range(4)]]
    finish("Stool", {"Leather_Seat": [s], "Wood_Legs": legs + [lathe([(0, .165), (.31, .165), (.33, .19), (0, .195)], 20)], "Gold_Studs": [ball((.352 * math.cos(a), .352 * math.sin(a), .205), .012, sub=1) for a in [k * math.pi / 8 for k in range(16)]]}, dist=.25)


def BarStool():
    """.26 round, .7 high, on one foot."""
    reset(); s = lathe([(0, .60), (.24, .60), (.262, .63), (.255, .67), (.18, .70), (0, .705)], 18)
    finish("BarStool", {"Leather_Seat": [s], "Metal_Foot": [lathe([(0, 0), (.22, 0), (.22, .025), (.08, .06), (.035, .1), (.035, .58), (.1, .6), (0, .6)], 16), ring((0, 0, .24), .17, .014, a=18, b=6)] + [cyl((0, 0, .24), (.17 * math.cos(a), .17 * math.sin(a), .24), .012, seg=5) for a in (0, 2.09, 4.19)]}, dist=.3)


def Bottle():
    """.34 high; what's in it takes the colour."""
    reset(); g = lathe([(0, 0), (.062, 0), (.07, .012), (.07, .17), (.055, .205), (.026, .235), (.024, .30), (0, .30)], 12)
    finish("Bottle", {"Green_Glass": [g], "Gold_Cap": [cyl((0, 0, .295), (0, 0, .33), .03, .027, 10)], "Trim_Label": [lathe([(.069, .05), (.0725, .05), (.0725, .135), (.069, .135)], 12)]}, ao=.2, dist=.1)


def MoonDesk():
    """The console in the hub: 4 m wide, screens on both sides, knobs and buttons."""
    reset(); dark = [box((0, 0, .4), (3.9, .9, .8), bevel=.05), box((0, 0, 1.12), (.5, .3, .7), bevel=.04)]; lit = []; col = {"Red": [], "Yellow": [], "NeonGreen": []}
    for s in (-1, 1):
        dark += [box((0, s * .62, .82), (3.9, .62, .08), (s * -16, 0, 0), .02, 1)] + [box((x, s * .16, 1.55), (1.22, .10, .82), (s * 8, 0, 0), .03, 1) for x in (-1.3, 0, 1.3)]
        lit += [box((x, s * .222, 1.55), (1.08, .02, .66), (s * 8, 0, 0), 0) for x in (-1.3, 0, 1.3)]
        for i in range(24):
            y = s * (.50 + .13 * (i % 3)); z = .872 - (abs(y) - .62) * .287
            list(col.values())[(i * 5 + i // 3) % 3].append(cyl((-1.75 + (i // 3) * .5, y, z - .01), (-1.75 + (i // 3) * .5, y, z + .025), .035, seg=8))
    finish("MoonDesk", {"HullDark_Desk": dark, "NeonBlue_Screens": lit, "Red_Buttons": col["Red"], "Yellow_Buttons": col["Yellow"], "NeonGreen_Buttons": col["NeonGreen"]}, dist=.4)


def MoonBunk():
    """Two beds on top of each other, 2.1 x 1.1, with a ladder. The blankets take the colour."""
    reset(); w = []; bl = []; pil = []
    for z in (.42, 1.62):
        w += [box((0, 0, z), (1.06, 2.1, .1), bevel=0)]; bl += [box((0, -.2, z + .15), (1.0, 1.6, .2), bevel=.06), box((0, .82, z + .1), (.98, .42, .12), bevel=0)]; pil.append(box((0, .8, z + .21), (.72, .36, .14), bevel=.06))
    w += [cyl((x, y, 0), (x, y, 2.15), .04, seg=8) for x in (-.54, .54) for y in (-1.04, 1.04)] + [cyl((.56, -.5 - .2 * (k - .5), .1), (.56, -.5 - .2 * (k - .5), 2.0), .02, seg=6) for k in (-.7, 1.7)] + [cyl((.56, -.26, .35 + i * .33), (.56, -.74, .35 + i * .33), .018, seg=6) for i in range(5)] + [cyl((.54, y, 1.95), (.54, y2, 1.95), .025, seg=6) for y, y2 in ((-.1, 1.04),)]
    finish("MoonBunk", {"Metal_Frame": w, "Green_Blanket": bl, "PaintWhite_Pillow": pil}, dist=.5)


def NightWindow():
    """Round a lit window of 1.4 x 1.6: a stone frame, a sill, bars, a curtain half shut. The wall is at y = 0."""
    reset(); fr = [box((s * .78, -.05, 0), (.18, .16, 1.9), bevel=0) for s in (-1, 1)] + [box((0, -.06, .9), (1.9, .2, .2), bevel=0), box((0, -.1, -.88), (1.95, .3, .12), bevel=0)]
    bars = [box((0, -.045, 0), (.05, .04, 1.6), bevel=0), box((0, -.045, .15), (1.4, .04, .05), bevel=0)]
    v = []; f = []
    for j, z in enumerate((.8, -.8)):
        for i in range(9): v.append((-.7 + (.42 + .06 * j) * i / 8, -.034 - .008 * (i % 2), z))
    f = [(i, i + 1, 10 + i, 9 + i) for i in range(8)]
    finish("NightWindow", {"Concrete_Frame": fr, "Black_Bars": bars, "Red_Curtain": [mesh("c", v, f)]}, dist=.3)


ALL = {k: v for k, v in list(globals().items()) if callable(v) and k[0].isupper() and getattr(v, "__module__", "") == "__main__"}
if __name__ == "__main__":
    want = sys.argv[1:]
    for k, f in ALL.items():
        if not want or k in want: f()

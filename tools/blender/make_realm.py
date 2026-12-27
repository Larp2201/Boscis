"""The general's war (Modes/GeneralMode.cs, World/WarMaps2.cs): two more armies' clothes, what stands on the three new battlefields, the table and its armies.
Run: python3 tools/blender/make_realm.py [Name ...]   Front = -Y. Hats and coats as in make_war.py."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_war import *
from make_war import _torso, _skirt
from make_island import b, at, bar, beam, out, dome

T = math.tau


def GreatHelm():
    reset()
    tub = lathe([(.128, -.155), (.134, -.150), (.140, -.02), (.134, .04), (.112, .078), (.05, .094), (0, .096)], 26)
    for v in tub.data.vertices: v.co.y = v.co.y * 1.12 - .012
    slit = [b((s * .058, -.166, -.018), (.088, .020, .016), (0, 0, s * 14)) for s in (1, -1)]; holes = [ball((s * x, -.163 + abs(x) * .22, z), .0055, sub=1) for s in (1, -1) for x in (.03, .055, .08) for z in (-.075, -.10, -.125)]
    cross = [b((0, -.171, -.055), (.018, .014, .20), bevel=.003), b((0, -.170, .010), (.19, .012, .016), bevel=.003)]; band = lathe([(.140, .028), (.145, .030), (.143, .046), (.134, .048)], 26)
    for v in band.data.vertices: v.co.y = v.co.y * 1.12 - .012
    done("GreatHelm", [join([tub], "Metal_Helm"), join(slit + holes, "Black_Slits"), join(cross, "Gold_Cross"), join([band], "Paint_Band")], ao=.4, dist=.05)

def KettleHat():
    reset()
    hat = lathe([(.128, -.018), (.215, -.040), (.218, -.034), (.140, .004), (.130, .040), (.094, .078), (.04, .094), (0, .096)], 28)
    for v in hat.data.vertices: v.co.y = v.co.y * 1.08
    band = lathe([(.142, .002), (.146, .004), (.142, .022), (.136, .022)], 28); hood = lathe([(.132, .0), (.137, -.06), (.146, -.13), (.170, -.175), (.164, -.178), (.12, -.10)], 24)
    for v in hood.data.vertices:
        if v.co.y < -.06: v.co.y = -.06 - (v.co.y + .06) * .1; v.co.z = min(v.co.z, -.115) if abs(v.co.x) < .1 else v.co.z
        v.co.y += .02
    done("KettleHat", [join([hat], "Metal_Hat"), join([band], "Paint_Band"), join([hood], "Gunmetal_Mail")], ao=.45, dist=.05)

def Tabard():
    reset()
    mail = _torso([(-.126, .000), (-.132, .008), (-.30, .010), (-.47, .012), (-.560, .034), (-.562, .022)], 30)
    cloth = _torso([(-.140, .010), (-.146, .017), (-.30, .019), (-.44, .020), (-.52, .040), (-.522, .030)], 30); belt = _torso([(-.395, .018), (-.397, .027), (-.425, .027), (-.427, .018)], 30)
    pads = [lathe([(.078, 0), (.082, .004), (.070, .036), (.036, .056), (0, .060)], 14) for _ in (0, 1)]
    for p, s in zip(pads, (1, -1)): at([p], (s * .150, .03, -.170))
    done("Tabard", [join([mail], "Gunmetal_Mail"), join([cloth], "Paint_Tabard"), join([belt], "Leather_Belt"), join(pads, "Metal_Pads")], ao=.5, dist=.07)

def DustHelmet():
    reset()
    bowl = lathe([(.140, -.040), (.146, -.034), (.143, .010), (.126, .050), (.092, .080), (.045, .095), (0, .098)], 26)
    for v in bowl.data.vertices: v.co.y = v.co.y * 1.12 + .006; v.co.z -= .045 * max(0, abs(v.co.x) / .14 - .5) if v.co.z < 0 else 0
    band = lathe([(.146, .004), (.151, .006), (.148, .024), (.140, .024)], 26)
    for v in band.data.vertices: v.co.y = v.co.y * 1.12 + .006
    glass = [b((0, -.150, .046), (.17, .030, .050), (-28, 0, 0), .012)]; mount = [b((0, -.140, .078), (.036, .030, .026), (-40, 0, 0), .004)]
    done("DustHelmet", [join([bowl], "Sand_Helmet"), join([band], "Paint_Band"), join(glass, "Black_Goggles"), join(mount, "Gunmetal_Mount")], ao=.45, dist=.05)

def DustScarf():
    reset()
    wrap = [ring((0, .010, z), r, .021, (x, y, 0), 24, 8) for z, r, x, y in ((-.010, .125, 6, 4), (.018, .118, -5, 7), (.045, .102, 8, -4), (.068, .074, 0, 5))] + [lathe([(.12, .0), (.10, .06), (.05, .088), (0, .092)], 20)]
    neck = [ring((0, .02, z), r, .024, (x, 0, 0), 22, 8) for z, r, x in ((-.155, .125, 10), (-.180, .138, 3))]; tail = [loft([[(-.03, .13, .0), (.03, .13, .0), (.03, .145, .0), (-.03, .145, .0)], [(-.05, .17, -.12), (.05, .17, -.12), (.05, .182, -.12), (-.05, .182, -.12)], [(-.055, .18, -.26), (.045, .18, -.25), (.045, .188, -.25), (-.055, .188, -.26)]])]
    done("DustScarf", [join(wrap, "Paint_Wrap"), join(neck + tail, "Sail_Scarf")], ao=.5, dist=.06)

def SiegeTower():
    """Rolls up to a wall: 7 m, ladders inside, a drawbridge on top at -Y."""
    reset(); fr = []; pl = []; hide = []
    for x in (-1.5, 1.5):
        for y in (-1.6, 1.6): fr.append(bar((x, y, .5), (x * .86, y * .9, 8.4), .22))
        for z in (.7, 3.2, 5.7): fr.append(bar((x * (1 - z * .017), -1.8, z), (x * (1 - z * .017), 1.8, z), .2))
        fr.append(bar((x, -1.5, .7), (x * .95, 1.5, 3.2), .13)); fr.append(bar((x * .95, 1.5, 3.2), (x * .9, -1.5, 5.7), .13))
    for z in (.8, 3.3, 5.8): pl += [b((x, .25 if x > 0 else 0, z), (.36, 2.6 if x > 0 else 3.3, .08)) for x in (-1.2, -.8, -.4, 0, .4, .8, 1.2)]
    for s in (1, -1): hide += [b((s * (1.64 - z * .03), y, z), (.07, .40, 1.15), (0, s * -1.6, (i % 2) * 2 - 1)) for i, z in enumerate((1.6, 2.7, 3.8, 4.9, 6.0, 7.0, 8.0)) for y in (-1.45, -1.0, -.55, -.1, .35, .8, 1.25)]
    hide += [b((x, -1.72 + z * .02, z), (.40, .07, 1.15)) for z in (1.6, 2.7, 3.8, 4.9) for x in (-1.2, -.8, -.4, 0, .4, .8, 1.2)]
    lad = [bar((s * .3, 1.75, .3), (s * .3, 1.15, 6.2), .09) for s in (1, -1)] + [beam((-.3, 1.75 - z * .10, .3 + z), (.3, 1.75 - z * .10, .3 + z), .035) for z in [.35 * k for k in range(1, 17)]]
    br = [b((x, -2.75, 5.86), (.36, 2.3, .09)) for x in (-1.0, -.6, -.2, .2, .6, 1.0)] + [b((0, y, 5.78), (2.4, .14, .10)) for y in (-3.6, -2.2)]; rope = [cyl((s * 1.1, -3.7, 5.9), (s * 1.28, -1.45, 8.0), .03, seg=6) for s in (1, -1)]
    wh = [cyl((s * 1.62, y, .55), (s * 1.86, y, .55), .55, seg=18) for s in (1, -1) for y in (-1.2, 1.2)]; hub = [cyl((-1.95, y, .55), (1.95, y, .55), .09, seg=8) for y in (-1.2, 1.2)]
    roof = [b((s * .75, 0, 8.7), (1.7, 3.6, .08), (0, s * 24, 0)) for s in (1, -1)]
    out("SiegeTower", {"Wood_Frame": fr + lad + wh, "Plank_Boards": pl + br, "Bark_Side": hide, "Rope_Ropes": rope, "Gunmetal_Hubs": hub, "Paint_Roof": roof}, ao=.45, dist=1)

def Trebuchet():
    reset()
    f = [bar((s * .9, y, .2), (s * .7, 0, 4.2), .2) for s in (1, -1) for y in (-1.9, 1.9)] + [bar((s * .9, -2.4, .25), (s * .9, 2.6, .25), .26) for s in (1, -1)] + [bar((-1, y, .3), (1, y, .3), .2) for y in (-2.2, 0, 2.4)] + [bar((s * .9, 0, .3), (s * .72, 0, 4.1), .14) for s in (1, -1)]
    arm = [bar((0, 1.5, 5.6), (0, -4.6, .9), .24)]; ax = [cyl((-.95, 0, 4.45), (.95, 0, 4.45), .10, seg=10)]; crate = [b((0, 1.55, 4.7), (1.3, 1.2, 1.3), bevel=.03), bar((0, 1.5, 5.3), (0, 1.5, 5.7), .16)]; rock = [ball((0, -4.3, .35), .30, sub=2)]
    sling = [cyl((0, -4.6, .95), (s * .16, -4.3, .4), .02, seg=5) for s in (1, -1)]; straps = [b((0, 1.55, z), (1.36, 1.26, .09)) for z in (4.3, 5.1)]
    out("Trebuchet", {"Wood_Frame": f + arm, "Plank_Crate": crate, "Gunmetal_Iron": ax + straps, "Limestone_Ball": rock, "Rope_Sling": sling}, ao=.45, dist=.8)

def LandingCraft():
    """A steel boat with a ramp in front (-Y), let down on the beach. 10 m."""
    reset()
    fl = [b((0, .6, .25), (3.0, 8.6, .20))]; sides = [b((s * 1.62, .6, 1.05), (.16, 8.8, 1.9), (0, s * 3, 0), .03) for s in (1, -1)] + [b((0, 5.0, 1.05), (3.3, .16, 1.9), bevel=.03)]
    hull = [loft([[(-1.6, y, z0), (1.6, y, z0), (1.75, y, .3), (-1.75, y, .3)] for y, z0 in ((-3.8, .10), (-2.4, -.45), (4.4, -.5), (5.1, -.1))])]
    ramp = [b((0, -5.1, .12), (2.9, 2.9, .13), (9, 0, 0), .02)]; ribs = [b((0, -6.2 + k * .5, .03 + k * .078), (2.6, .08, .06), (9, 0, 0)) for k in range(6)] + [b((s * 1.72, y, 1.05), (.09, .12, 1.8), (0, s * 3, 0)) for s in (1, -1) for y in (-3.2, -1.7, -.2, 1.3, 2.8, 4.3)]
    cab = [b((1.0, 4.1, 1.5), (1.1, 1.4, 1.4), bevel=.04)]; wheel = [ring((1.0, 3.35, 2.05), .24, .025, (70, 0, 0), 18, 6)]; tyres = [ring((s * 1.86, y, 1.0), .28, .10, (0, 90, 0), 18, 8) for s in (1, -1) for y in (-1, 2)]; ch = [cyl((s * 1.4, -6.2, .1), (s * 1.6, -3.8, 1.9), .03, seg=5) for s in (1, -1)]
    out("LandingCraft", {"SeatGrey_Hull": sides + hull + cab, "Gunmetal_Floor": fl + ribs + ch, "Metal_Ramp": ramp, "Rubber_Tyres": tyres, "Black_Wheel": wheel}, ao=.45, dist=.8)

def Bunker():
    """Concrete, one slot to look out of (-Y), a door at the back. 7 x 5."""
    reset()
    w = [b((s * 3.1, 0, 1.0), (.8, 5, 3.0), bevel=.05) for s in (1, -1)] + [b((0, -2.1, .3), (7, .8, 1.6), bevel=.05), b((0, -2.1, 2.2), (7, .8, .6), bevel=.05)] + [b((s * 2.05, 2.15, 1.0), (2.9, .7, 3.0), bevel=.05) for s in (1, -1)] + [b((0, 2.15, 2.35), (1.6, .7, .3))]
    roof = [b((0, -.1, 2.75), (7.8, 6.0, .55), bevel=.12), b((0, 0, 3.1), (4.6, 3.6, .3), bevel=.08)]; fl = [b((0, 0, -.2), (7, 5, .4))]; iron = [cyl((x, -2.45, 1.05), (x, -2.45, 1.95), .03, seg=6) for x in (-1.3, 1.3)] + [b((0, -2.52, 1.96), (5.4, .04, .06))]
    out("Bunker", {"Concrete_Walls": w + roof + fl, "RustMetal_Iron": iron}, ao=.45, dist=1)

def TankTrap():
    reset(); p = []
    for d in ((1, .25, .9), (-.7, .75, .9), (-.2, -1, .9)):
        d = V(d).normalized() * .95; p += [bar(V((0, 0, .62)) - d, V((0, 0, .62)) + d, .17, .03), bar(V((0, 0, .62)) - d, V((0, 0, .62)) + d, .03, .17)]
    out("TankTrap", {"RustMetal_Beams": p, "Gunmetal_Plate": [b((0, 0, .62), (.34, .34, .34), (30, 30, 0), .02)]}, ao=.4, dist=.4)

def DustHouse():
    """A flat clay house you can walk into and on to: 7 x 6, roof at 3.2, stairs outside on the right (+X). Door at -Y."""
    reset(); h = 3.0
    w = [b((s * 2.15, -2.85, h / 2), (2.7, .3, h), bevel=.03) for s in (1, -1)] + [b((0, -2.85, 2.65), (1.62, .3, .7), bevel=.02), b((0, 2.85, h / 2), (7, .3, h), bevel=.03)]
    w += [b((-3.35, 0, .5), (.3, 5.5, 1.0)), b((-3.35, 0, 2.6), (.3, 5.5, .8)), b((-3.35, -1.75, 1.6), (.3, 2.0, 1.3)), b((-3.35, 1.75, 1.6), (.3, 2.0, 1.3)), b((3.35, 0, h / 2), (.3, 5.5, h), bevel=.03)]
    roof = [b((0, 0, 3.1), (7.1, 6.1, .25), bevel=.03)] + [b((0, s * 2.95, 3.5), (7.2, .25, .62), bevel=.06) for s in (1, -1)] + [b((-3.48, 0, 3.5), (.25, 6.0, .62), bevel=.06), b((3.48, -1.0, 3.5), (.25, 4.0, .62), bevel=.06)]
    st = [b((4.05, -2.6 + k * .37, (k + 1) * .115), (1.1, .38, (k + 1) * .23)) for k in range(14)] + [b((4.05, 2.62, 1.6), (1.1, .55, 3.2))]
    logs = [cyl((x, -3.35, 2.85), (x, -2.9, 2.85), .075, seg=8) for x in (-3, -2.2, -1.4, -.6, .2, 1, 1.8, 2.6)]; fr = [b((s * .84, -2.98, 1.15), (.12, .12, 2.3)) for s in (1, -1)] + [b((0, -2.98, 2.36), (1.8, .14, .14))]; fl = [b((0, 0, .02), (6.6, 5.6, .06))]
    rug = [b((-.6, .4, .06), (2.6, 1.7, .025))]; awn = [loft([[(x, y, 2.75 - (y + 3) * -.28 - .05 * math.sin(x * 4)) for x in [-3.1 + k * .25 for k in range(9)]] + [(x, y, 2.78 - (y + 3) * -.28 - .05 * math.sin(x * 4)) for x in [-1.1 - k * .25 for k in range(9)]] for y in (-3.0, -3.8, -4.6)])]; pole = [cyl((x, -4.5, 0), (x, -4.5, 2.35), .04, seg=6) for x in (-3.0, -1.2)]
    out("DustHouse", {"HouseA_Walls": w + roof + st, "Bark_Logs": logs + pole, "Wood_Frame": fr, "Sand_Floor": fl, "RoyalRed_Rug": rug, "Paint_Awning": awn}, ao=.45, dist=1)

def RealmTable():
    """The general's table, 7.2 x 5 m and knee high: legs, rim, and the sea. The lands lie on top (z .55)."""
    reset()
    rim = [b((0, s * 2.45, .52), (7.3, .16, .20), bevel=.03) for s in (1, -1)] + [b((s * 3.57, 0, .52), (.16, 4.9, .20), bevel=.03) for s in (1, -1)]
    legs = [lathe([(.10, 0), (.13, .04), (.08, .10), (.12, .26), (.09, .40), (.14, .46)], 14) for _ in range(6)]
    for l, (x, y) in zip(legs, ((-3.3, -2.2), (0, -2.2), (3.3, -2.2), (-3.3, 2.2), (0, 2.2), (3.3, 2.2))): at([l], (x, y, 0))
    sea = [b((0, 0, .47), (7.05, 4.8, .10))]; gold = [ball((s * 3.57, t * 2.45, .64), .07, sub=2) for s in (1, -1) for t in (1, -1)]
    out("RealmTable", {"DarkWood_Rim": rim + legs, "PaintBlue_Sea": sea, "Gold_Knobs": gold}, ao=.45, dist=.4)

def _tin(name, more):
    """A painted tin monkey on a round foot, 22 cm."""
    reset(); foot = [cyl((0, 0, 0), (0, 0, .016), .062, seg=22)]
    body = [ball((0, 0, .078), (.036, .032, .050), sub=2), ball((0, -.002, .150), .030, sub=2), ball((0, -.032, .138), (.011, .016, .017), sub=2)] + [tube([(s * .030, 0, .105), (s * .052, -.012, .078), (s * .046, -.040, .060)], [.013, .011, .010], 7) for s in (1, -1)]
    parts = {"DarkWood_Foot": foot, "Paint_Body": body}
    for k, v in more().items(): parts[k] = parts.get(k, []) + v
    out(name, parts, ao=.4, dist=.05)
def TinFoot(): _tin("TinFoot", lambda: {"Metal_Arms": [cyl((.046, -.042, .016), (.046, -.042, .225), .0045, seg=6), cone((.046, -.042, .222), (.046, -.042, .255), .011, .001, 6), b((-.052, -.050, .072), (.050, .009, .066), (0, 0, 14), .003), dome(.034, .024, 14, .158)]})
def TinBows(): _tin("TinBows", lambda: {"Gold_Arms": [ring((-.050, -.055, .090), .060, .004, (0, 90, 0), 20, 5), cyl((-.05, .01, .09), (-.05, -.13, .09), .003, seg=5)], "Leather_Hood": [dome(.036, .040, 14, .150)]})
def TinHorse():
    def more():
        h = [ball((0, .012, .080), (.030, .068, .032), sub=2), tube([(0, -.045, .092), (0, -.075, .125), (0, -.085, .150)], [.022, .017, .014], 8), ball((0, -.105, .145), (.012, .030, .014), sub=2)] + [cyl((s * .018, y, .014), (s * .018, y, .070), .008, seg=6) for s in (1, -1) for y in (-.035, .058)]
        return {"Bark_Horse": h}
    reset(); p = more(); foot = [at([cyl((0, 0, 0), (0, 0, .016), .070, seg=22)], (0, 0, 0))]; man = [ball((0, .012, .140), (.027, .025, .038), sub=2), ball((0, .008, .192), .024, sub=2), ball((0, -.016, .183), (.009, .013, .013), sub=1)]
    out("TinHorse", {"DarkWood_Foot": flat(foot), "Bark_Horse": p["Bark_Horse"], "Paint_Man": man, "Metal_Arms": [cyl((.035, .06, .13), (.035, -.16, .165), .0045, seg=6), at([dome(.028, .020, 12, .196)], (0, .008, 0))]}, ao=.4, dist=.05)

ALL = [GreatHelm, KettleHat, Tabard, DustHelmet, DustScarf, SiegeTower, Trebuchet, LandingCraft, Bunker, TankTrap, DustHouse, RealmTable, TinFoot, TinBows, TinHorse]
if __name__ == "__main__":
    for g in ALL:
        if len(sys.argv) < 2 or g.__name__ in sys.argv[1:]: g()

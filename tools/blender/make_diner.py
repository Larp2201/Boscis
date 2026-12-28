"""What stands in the diner of the car park (World/ParkingLotMap.cs, Diner). Front = -Y.
Run: python3 tools/blender/make_diner.py [Name…]"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_island import *
from make_props import cyl, lathe as turned

def lathe(points, seg, at):
    o = turned(points, seg); o.location = at; bpy.context.view_layer.update(); o.data.transform(o.matrix_world); o.matrix_world.identity(); return o

def DinerTiles():
    """22 x 16 m of half metre tiles, black and white. Flat."""
    from make_town import mesh
    reset(); v = {0: [], 1: []}; f = {0: [], 1: []}; g = .004
    for i in range(44):
        for k in range(32):
            c = (i + k) % 2; n = len(v[c]); x, y = -11 + i * .5, -8 + k * .5
            v[c] += [(x + g, y + g, 0), (x + .5 - g, y + g, 0), (x + .5 - g, y + .5 - g, 0), (x + g, y + .5 - g, 0)]; f[c].append((n, n + 1, n + 2, n + 3))
    out("DinerTiles", {"Vanilla_Tiles": [mesh("w", v[0], f[0])], "Shadow_Black": [mesh("b", v[1], f[1])]}, ao=0, dist=.1)

def DinerCounter():
    """2.2 m of it: put five in a row. Padded red front, a steel band with ribs, a rail for your feet."""
    reset(); W = 2.2
    body = [b((0, .05, .56), (W, .86, .96))]; kick = [b((0, .03, .05), (W, .74, .10))]
    pads = []
    for i in range(4):
        x = -W / 2 + W / 8 + i * W / 4
        pads.append(b((x, -.395, .66), (W / 4 - .012, .07, .50), bevel=.028))
    studs = [ball((x * W / 4, -.425, .66 + s * .14), .012) for x in (-1, 0, 1) for s in (-1, 1)]
    ribs = [b((0, -.385, .16 + i * .045), (W, .02, .026), bevel=.008) for i in range(5)] + [b((0, -.40, .93), (W, .05, .03), bevel=.01), b((0, -.40, .395), (W, .05, .03), bevel=.01)]
    top = [b((0, 0, 1.075), (W, 1.06, .05))]; edge = [b((0, -.54, 1.075), (W, .03, .066), bevel=.012), b((0, .54, 1.075), (W, .03, .066), bevel=.012)] + [b((0, -.558, 1.06 + i * .016), (W, .008, .006)) for i in range(3)]
    rail = [beam((-W / 2, -.60, .22), (W / 2, -.60, .22), .022, 12)] + [beam((x, -.60, .22), (x, -.38, .22), .014, 8) for x in (-.8, .8)]
    out("DinerCounter", {"PaintWhite_Body": body, "Black_Kick": kick, "RoyalRed_Pads": pads, "Metal_Ribs": ribs + edge + rail + studs, "Vanilla_Top": top}, ao=.5, dist=.3)

def DinerTable():
    reset(); L = 2.5; w = .92
    top = [b((0, 0, .745), (w, L, .034), bevel=.012)]; edge = [b((s * (w / 2 + .006), 0, .745), (.016, L, .05), bevel=.006) for s in (-1, 1)] + [b((0, s * (L / 2 + .006), .745), (w + .026, .016, .05), bevel=.006) for s in (-1, 1)]
    leg = []
    for s in (-1, 1): leg += [lathe([(0, .02), (.24, .02), (.24, .035), (.06, .07), (.04, .10), (.04, .70), (.12, .725), (0, .728)], 20, (0, s * .75, 0))]
    out("DinerTable", {"Vanilla_Top": top, "Metal_Edge": edge + leg}, ao=.5, dist=.3)

def DinerSet():
    """What stands at the end of every table: napkins, ketchup, mustard, salt and pepper, two menus."""
    reset()
    steel = [b((0, 0, .055), (.10, .13, .11), bevel=.012)]; paper = [b((s * .046, 0, .055), (.012, .095, .075)) for s in (-1, 1)]
    ket = [lathe([(0, 0), (.028, 0), (.03, .01), (.03, .10), (.014, .135), (.006, .17), (0, .17)], 14, (-.11, .03, 0))]; mus = [lathe([(0, 0), (.028, 0), (.03, .01), (.03, .10), (.014, .135), (.006, .17), (0, .17)], 14, (-.11, -.045, 0))]
    salt = [lathe([(0, 0), (.02, 0), (.017, .06), (0, .06)], 12, (.09, y, 0)) for y in (-.03, .03)]; caps = [lathe([(.018, .06), (.019, .075), (.008, .085), (0, .085)], 12, (.09, y, 0)) for y in (-.03, .03)]
    menu = [b((.03 + i * .02, .10, .11), (.16, .004, .22), (-10 - i * 6, 0, i * 9), .001) for i in range(2)]
    out("DinerSet", {"Metal_Box": steel + caps, "White_Paper": paper + salt, "Red_Bottle": ket, "Yellow_Bottle": mus, "RoyalRed_Menu": menu}, ao=.4, dist=.06)

def PendantLamp():
    """Hangs 1 m down; origin = the ceiling."""
    reset()
    rod = [beam((0, 0, 0), (0, 0, -.80), .008, 8), lathe([(0, 0), (.06, 0), (.05, -.03), (0, -.03)], 16, (0, 0, 0)), lathe([(.02, -.78), (.05, -.80), (.055, -.85), (.03, -.86)], 16, (0, 0, 0))]
    shade = [lathe([(.05, -.84), (.10, -.86), (.17, -.92), (.205, -1.0), (.21, -1.02), (.20, -1.02), (.19, -1.0), (.16, -.93), (.09, -.87), (.045, -.855)], 28, (0, 0, 0))]
    out("PendantLamp", {"Metal_Rod": rod, "RoyalRed_Shade": shade, "Light_Bulb": [ball((0, 0, -.95), .055)]}, ao=.3, dist=.1)

def CoffeeMaker():
    reset()
    steel = [b((0, .02, .03), (.44, .44, .06), bevel=.012), b((0, .17, .24), (.44, .14, .42), bevel=.012), b((0, .0, .44), (.44, .46, .10), bevel=.018)] + [lathe([(0, .06), (.08, .06), (.08, .07), (0, .07)], 18, (x, -.06, 0)) for x in (-.11, .11)]
    black = [b((x, -.232, .44), (.05, .01, .02), bevel=.003) for x in (-.11, .11)]; pots, brew = [], []
    for x in (-.11, .11):
        pots += [lathe([(0, .072), (.06, .072), (.085, .10), (.085, .15), (.05, .22), (.052, .235), (.045, .235), (.043, .22), (.078, .15), (.078, .10), (0, .08)], 20, (x, -.06, 0))]
        brew += [lathe([(0, .078), (.056, .078), (.08, .10), (.08, .15), (.06, .19), (0, .19)], 20, (x, -.06, 0))]
        black += [b((x, -.165, .165), (.02, .02, .10), bevel=.006), b((x, -.14, .215), (.02, .05, .02), bevel=.006), b((x, -.14, .115), (.02, .04, .02), bevel=.006), lathe([(.055, .222), (.056, .24), (0, .245)], 16, (x, -.06, 0)), lathe([(.035, .39), (.05, .30), (.055, .29), (0, .29)], 16, (x, -.06, 0))]
    out("CoffeeMaker", {"Metal_Case": steel, "Black_Bits": black, "DarkWood_Coffee": brew, "Red_Lamp": [b((.18, -.232, .44), (.02, .01, .012))]}, ao=.45, dist=.15)

def PieStand():
    """A pie with a piece gone, under a glass bell."""
    reset(); import math as M
    plate = [lathe([(0, 0), (.09, 0), (.03, .02), (.025, .09), (.17, .105), (.175, .115), (0, .115)], 28, (0, 0, 0))]
    from make_town import mesh
    n = 22; a0, a1 = .55, 2 * M.pi - .2; v = [(0, 0, .118), (0, 0, .165)]; f = []
    for i in range(n + 1):
        a = a0 + (a1 - a0) * i / n; v += [(M.cos(a) * .115, M.sin(a) * .115, .118), (M.cos(a) * .135, M.sin(a) * .135, .165)]
    for i in range(n):
        p = 2 + i * 2; f += [(p, p + 2, p + 3, p + 1), (1, p + 1, p + 3), (0, p + 2, p)]
    f += [(0, 2, 3, 1), (0, 1, 3 + n * 2, 2 + n * 2)]
    crust = [mesh("p", v, f)] + [beam((M.cos(a0 + (a1 - a0) * i / n) * .13, M.sin(a0 + (a1 - a0) * i / n) * .13, .168), (M.cos(a0 + (a1 - a0) * (i + 1) / n) * .13, M.sin(a0 + (a1 - a0) * (i + 1) / n) * .13, .168), .011, 6) for i in range(n)]
    fill = [b((M.cos(a0 + .1) * .06, M.sin(a0 + .1) * .06, .14), (.10, .004, .03), (0, 0, M.degrees(a0)))]
    bell = [lathe([(.165, .118), (.165, .22), (.13, .28), (.06, .305), (0, .31)], 28, (0, 0, 0))]
    out("PieStand", {"Metal_Plate": plate + [ball((0, 0, .325), .018)], "Bread_Crust": crust, "Red_Cherry": fill, "Glass_Bell": bell}, ao=.4, dist=.1)

def DinerPanel():
    """2 m of what's on the bottom of the walls: boards with steel on top."""
    reset(); W = 2.0
    boards = [b((-W / 2 + .05 + i * .1, -.012, .50), (.094, .024, .80), bevel=.006) for i in range(20)]
    out("DinerPanel", {"Turquoise_Boards": boards, "Black_Skirting": [b((0, -.016, .05), (W, .032, .10), bevel=.004)], "Metal_Rail": [b((0, -.022, .92), (W, .044, .04), bevel=.01), b((0, -.018, .965), (W, .03, .02), bevel=.006)]}, ao=.35, dist=.1)

def DinerMenu():
    """The board over the hatch: three lit panels with pictures of food; the words are put on in the game."""
    reset()
    frame = [b((0, -.05, .35), (3.6, .10, .78), bevel=.012)]; lit = [b((x * 1.17, -.104, .35), (1.12, .008, .66)) for x in (-1, 0, 1)]; red = [b((x * 1.17, -.109, .61), (1.12, .006, .14)) for x in (-1, 0, 1)]
    # a burger, a cup, a slice of pie: flat pieces on the middle panel
    food = {"Bread_Bun": [b((-.33, -.112, .36), (.24, .006, .06), bevel=.0025), b((-.33, -.112, .24), (.24, .006, .035), bevel=.0025)], "DarkWood_Meat": [b((-.33, -.113, .285), (.25, .006, .035))], "Green_Leaf": [b((-.33, -.114, .318), (.27, .006, .016))],
            "White_Cup": [b((.02, -.112, .29), (.15, .006, .16), bevel=.0025), b((.11, -.112, .30), (.05, .006, .07), bevel=.0025)], "Yellow_Fries": [b((.30 + i * .028, -.112, .33 + (i * 7 % 3) * .012), (.02, .006, .16)) for i in range(6)], "RoyalRed_Box": [b((.37, -.115, .26), (.19, .006, .12))]}
    parts = {"Metal_Frame": frame, "Light_Panel": lit, "RoyalRed_Head": red}; parts.update(food); parts["RoyalRed_Head"] = red + parts.pop("RoyalRed_Box")
    out("DinerMenu", parts, ao=0, dist=.1)

def SteelFridge():
    reset(); body = [b((0, .0, 1.09), (1.6, .74, 1.98), bevel=.015)]; doors = [b((s * .398, -.385, 1.12), (.78, .05, 1.84), bevel=.014) for s in (-1, 1)]
    grip = [beam((s * .07, -.45, .95), (s * .07, -.45, 1.45), .014, 10) for s in (-1, 1)] + [beam((s * .07, -.45, z), (s * .07, -.41, z), .01, 8) for s in (-1, 1) for z in (.97, 1.43)]
    feet = [beam((x * .7, y * .28, 0), (x * .7, y * .28, .11), .025, 8) for x in (-1, 1) for y in (-1, 1)]
    out("SteelFridge", {"Metal_Body": body + doors, "Black_Bits": feet + [b((0, -.36, .15), (1.5, .02, .08))], "Steel_Grip": grip, "Green_Dial": [b((.62, -.413, 1.96), (.12, .006, .04))]}, ao=.5, dist=.3)

def PrepTable():
    """Steel, 2.4 m long, with a shelf full of pans."""
    reset(); top = [b((0, 0, .90), (2.4, .80, .04), bevel=.008), b((0, .40, .98), (2.4, .02, .14), bevel=.006), b((0, 0, .28), (2.3, .72, .025), bevel=.006)]; legs = [beam((x * 1.12, y * .34, 0), (x * 1.12, y * .34, .89), .02, 10) for x in (-1, 1) for y in (-1, 1)]
    pans = []
    for i, (x, r, h) in enumerate(((-.8, .17, .22), (-.3, .14, .16), (.25, .19, .13), (.8, .15, .26))): pans += [lathe([(0, .295), (r, .295), (r, .295 + h), (r - .008, .295 + h), (r - .008, .31), (0, .31)], 20, (x, 0, 0)), beam((x, -r, .295 + h * .8), (x + .02, -r - .15, .295 + h * .85), .01, 8)]
    board = [b((-.55, -.05, .93), (.50, .32, .03), (0, 0, 8), .006)]
    out("PrepTable", {"Metal_Table": top + legs, "Steel_Pans": pans, "Wood_Board": board, "Black_Knife": [b((-.42, -.16, .952), (.12, .02, .014), (0, 0, 20), .004)], "Steel_Blade": [b((-.56, -.205, .95), (.18, .032, .003), (0, 0, 20))]}, ao=.5, dist=.3)

ALL = [DinerTiles, DinerCounter, DinerTable, DinerSet, PendantLamp, CoffeeMaker, PieStand, DinerPanel, DinerMenu, SteelFridge, PrepTable]
if __name__ == "__main__":
    names = [a for a in sys.argv[1:] if not a.startswith("-")]
    for m in ALL:
        if not names or m.__name__ in names: m()

"""The little round icons on the map in your watch: python3 tools/textures/make_icons.py (needs Pillow). Drawn here, nothing borrowed."""
import math, os
from PIL import Image, ImageDraw
OUT = os.path.join(os.path.dirname(__file__), "../../Assets/Boscis/Resources/Icons")
N = 256
W = (255, 255, 255, 255)
def star(cx, cy, r, k=5, inner=.42):
    return [(cx + math.sin(i * math.pi / k) * (r if i % 2 == 0 else r * inner), cy - math.cos(i * math.pi / k) * (r if i % 2 == 0 else r * inner)) for i in range(k * 2)]
def bank(d, c):
    d.polygon([(56, 104), (128, 58), (200, 104)], W); d.rectangle((62, 108, 194, 118), W); d.rectangle((54, 182, 202, 198), W)
    for x in (72, 104, 136, 168): d.rectangle((x, 122, x + 16, 178), W)
def gun(d, c): d.polygon([(58, 88), (200, 88), (200, 118), (124, 118), (112, 142), (102, 142), (92, 186), (60, 186), (72, 118), (58, 112)], W); d.ellipse((112, 116, 144, 146), outline=W, width=8)
def car(d, c): d.rounded_rectangle((50, 116, 206, 168), 16, W); d.polygon([(78, 120), (98, 80), (160, 80), (184, 120)], W); d.polygon([(92, 114), (104, 92), (124, 92), (124, 114)], c); d.polygon([(134, 114), (134, 92), (154, 92), (168, 114)], c); [d.ellipse((x - 20, 150, x + 20, 190), W, c, 7) for x in (88, 170)]
def food(d, c):
    d.rounded_rectangle((90, 110, 102, 200), 5, W); d.rounded_rectangle((78, 104, 114, 122), 8, W); [d.rounded_rectangle((x, 56, x + 8, 112), 4, W) for x in (78, 92, 106)]
    d.rounded_rectangle((152, 110, 164, 200), 5, W); d.ellipse((140, 54, 176, 122), W)
def plane(d, c): d.rounded_rectangle((118, 46, 138, 206), 10, W); d.polygon([(128, 92), (212, 146), (212, 162), (128, 138), (44, 162), (44, 146)], W); d.polygon([(128, 176), (164, 200), (164, 210), (128, 200), (92, 210), (92, 200)], W)
def gang(d, c):
    d.ellipse((66, 52, 190, 160), W); d.rounded_rectangle((94, 140, 162, 196), 10, W); d.ellipse((84, 92, 118, 128), c); d.ellipse((138, 92, 172, 128), c); d.polygon([(128, 128), (118, 146), (138, 146)], c); [d.rectangle((x, 164, x + 6, 196), c) for x in (109, 125, 141)]
def fence(d, c): d.ellipse((68, 92, 188, 206), W); d.polygon([(100, 56), (156, 56), (144, 92), (112, 92)], W); d.line([(152, 124), (120, 120), (108, 134), (148, 158), (136, 178), (104, 172)], c, 12, "curve"); d.line([(128, 108), (128, 190)], c, 10)
def army(d, c): d.polygon(star(128, 130, 84), W)
def home(d, c): d.polygon([(48, 126), (128, 56), (208, 126)], W); d.rectangle((72, 122, 184, 194), W); d.rectangle((114, 146, 142, 194), c)
def farm(d, c): [d.ellipse((128 + x - 13, y - 18, 128 + x + 13, y + 18), W) for y in (92, 122, 152) for x in (-20, 20)]; d.ellipse((114, 48, 142, 88), W); d.rectangle((123, 80, 133, 208), W)
def light(d, c): d.polygon([(108, 104), (148, 104), (160, 200), (96, 200)], W); d.rectangle((104, 76, 152, 98), W); d.polygon([(100, 72), (128, 50), (156, 72)], W); d.polygon([(160, 80), (212, 60), (212, 112)], W); d.polygon([(96, 80), (44, 60), (44, 112)], W); d.polygon([(105, 130), (151, 130), (153, 148), (103, 148)], c)
def beach(d, c): d.pieslice((52, 60, 204, 212), 180, 360, W); d.line([(128, 130), (128, 206)], W, 10); [d.polygon([(128, 60), (128 + x - 7, 138), (128 + x + 7, 138)], c) for x in (-26, 26)]
def fire(d, c): d.polygon([(44, 196), (106, 96), (150, 96), (212, 196)], W); d.polygon([(106, 96), (118, 124), (128, 108), (138, 124), (150, 96)], c); [d.ellipse((x - r, y - r, x + r, y + r), W) for x, y, r in ((120, 72, 14), (142, 56, 18), (112, 46, 10))]
def camp(d, c): d.polygon([(44, 190), (128, 64), (212, 190)], W); d.polygon([(104, 190), (128, 126), (152, 190)], c)
def carnival(d, c):
    d.ellipse((56, 44, 200, 188), outline=W, width=9)
    for i in range(8): a = i * math.pi / 4; x, y = 128 + math.sin(a) * 68, 116 + math.cos(a) * 68; d.line([(128, 116), (x, y)], W, 5); d.ellipse((x - 13, y - 13, x + 13, y + 13), W)
    d.line([(128, 116), (90, 212)], W, 10); d.line([(128, 116), (166, 212)], W, 10)
def job(d, c): d.rounded_rectangle((114, 54, 142, 150), 12, W); d.ellipse((112, 166, 144, 198), W)
def music(d, c): d.ellipse((60, 156, 112, 200), W); d.ellipse((140, 140, 192, 184), W); d.rectangle((98, 72, 112, 178), W); d.rectangle((178, 56, 192, 162), W); d.polygon([(98, 72), (192, 52), (192, 84), (98, 104)], W)
def flag(d, c): d.rectangle((92, 50, 104, 206), W); d.polygon([(104, 56), (186, 84), (104, 116)], W)
def me(d, c): d.polygon([(128, 44), (190, 196), (128, 160), (66, 196)], W)
def goal(d, c): d.ellipse((60, 60, 196, 196), outline=W, width=14); d.ellipse((104, 104, 152, 152), W)
GREEN, RED, BLUE, YEL, PUR, OR, OLIVE, GREY = (38, 158, 72), (196, 40, 40), (36, 110, 210), (214, 160, 20), (150, 60, 190), (232, 112, 30), (92, 104, 46), (70, 78, 92)
ICONS = {"bank": (bank, GREEN), "gun": (gun, GREY), "car": (car, BLUE), "food": (food, OR), "plane": (plane, BLUE), "gang": (gang, RED), "fence": (fence, PUR), "army": (army, OLIVE), "home": (home, GREEN), "farm": (farm, YEL), "light": (light, GREY),
         "beach": (beach, YEL), "fire": (fire, RED), "camp": (camp, GREEN), "carnival": (carnival, PUR), "music": (music, PUR), "job": (job, YEL), "flag": (flag, RED), "me": (me, (20, 20, 26)), "goal": (goal, GREEN)}
os.makedirs(OUT, exist_ok=True)
for n, (f, c) in ICONS.items():
    im = Image.new("RGBA", (N, N), (*c, 0)); d = ImageDraw.Draw(im)
    if n != "me": d.ellipse((6, 6, 250, 250), W); d.ellipse((18, 18, 238, 238), (*c, 255))
    else: d.polygon([(128, 20), (212, 224), (128, 180), (44, 224)], (*c, 255))
    f(d, (*c, 255)); im.resize((128, 128), Image.LANCZOS).save(os.path.join(OUT, n + ".png"))

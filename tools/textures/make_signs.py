"""The names over the shops on Duke Street, each in its own kind of lettering, in one picture (white, with how solid it is) and a list of where each one is.
   python make_signs.py <folder with @fontsource packages unpacked>. The letters are only drawn with those fonts (all Open Font License); no font is in the game."""
import glob, io, os, re, sys
from fontTools.ttLib import TTFont
from PIL import Image, ImageDraw, ImageFont
here = os.path.dirname(os.path.abspath(__file__)); root = os.path.join(here, "../..")
KIND = {'F': ('archivo-black', 400), 'H': ('anton', 400), 'N': ('oswald', 700), 'S': ('playfair-display', 900), 'C': ('lobster', 400), 'R': ('fredoka', 700), 'T': ('raleway', 400), 'M': ('montserrat', 700)}
W, H, TALL = 2048, 2048, 48
def font(kind):
    name, weight = KIND[kind]
    f = TTFont(glob.glob(f"{sys.argv[1]}/*{name}*/package/files/{name}-latin-{weight}-normal.woff2")[0]); f.flavor = None
    b = io.BytesIO(); f.save(b); return b.getvalue()
code = open(os.path.join(root, "Assets/Boscis/Runtime/World/GlasgowMap.cs"), encoding="utf-8").read()
names = sorted({(q[5], q[0]) for text in re.findall(r'"([^"\n]*\|[^"\n]*)"', code) for q in [s.split('|') for s in text.split(';')] if len(q) > 5 and q[0] and q[5] and q[0] != "NAME"})
fonts = {k: font(k) for k in {k for k, _ in names}}
pic = Image.new("L", (W, H), 0); lines = []
items = []
for kind, name in names:
    f = ImageFont.truetype(io.BytesIO(fonts[kind]), 200); b = f.getbbox(name)
    f = ImageFont.truetype(io.BytesIO(fonts[kind]), int(200 * TALL / (b[3] - b[1]))); b = f.getbbox(name)
    im = Image.new("L", (b[2] - b[0] + 4, b[3] - b[1] + 4), 0); ImageDraw.Draw(im).text((2 - b[0], 2 - b[1]), name, 255, font=f)
    items.append((im, kind, name))
rows = []  # [y, how full]
for im, kind, name in sorted(items, key=lambda i: -i[0].width):
    row = next((r for r in rows if r[1] + im.width + 8 < W), None)
    if row is None: row = [4 + len(rows) * (TALL + 12), 4]; rows.append(row)
    pic.paste(im, (row[1], row[0])); lines.append(f"{kind}{name}\t{row[1] / W:.6f}\t{1 - (row[0] + im.height) / H:.6f}\t{im.width / W:.6f}\t{im.height / H:.6f}"); row[1] += im.width + 8
print(len(names), "signs,", len(rows), "rows,", rows[-1][0] + TALL, "of", H, "high"); assert rows[-1][0] + TALL + 4 < H
out = Image.new("RGBA", (W, H), (255, 255, 255, 0)); out.putalpha(pic)
out.save(os.path.join(root, "Assets/Boscis/Resources/Textures/Signs.png")); open(os.path.join(root, "Assets/Boscis/Resources/Textures/Signs.txt"), "w", encoding="utf-8").write("\n".join(lines) + "\n")

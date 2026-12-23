#!/usr/bin/env python3
"""Draws the picture on the computer's keyboard (Resources/Pictures/keys.png) from the layout in Runtime/Hub/Keyboard.cs. Needs pillow and any plain font.

    python3 tools/textures/make_keys.py [font.ttf]
"""
import os, re, sys
from PIL import Image, ImageDraw, ImageFont, ImageFilter
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.join(HERE, '../../Assets/Boscis')
FONT = sys.argv[1] if len(sys.argv) > 1 else '/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf'
W, D, U = 22.5, 6.5, 184  # units, and pixels for each while drawing
code = open(os.path.join(ROOT, 'Runtime/Hub/Keyboard.cs'), encoding='utf-8').read()
rows = ''.join(re.findall(r'"([^"]*)"', code[code.index('string Layout ='):code.index('public const float Wide')])).split('\\n')
LIGHT, GREY, INK, RIM = (240, 236, 226), (203, 196, 181), (44, 44, 48), .86
ONE = {'Tick': '~\n`', 'Minus': '_\n-', 'Plus': '+\n=', 'BraL': '{\n[', 'BraR': '}\n]', 'Slash': '|\n\\', 'Semi': ':\n;', 'Quote': '"\n\'', 'Comma': '<\n,', 'Dot': '>\n.', 'Quest': '?\n/',
       'NDiv': '/', 'NMul': '*', 'NSub': '-', 'NAdd': '+', 'NDot': '.\nDel', 'Space': ''}
SHIFT = dict(zip('1234567890', '!@#$%^&*()'))
WORD = {'Back': 'Backspace', 'ShiftL': 'Shift', 'ShiftR': 'Shift', 'CtrlL': 'Ctrl', 'CtrlR': 'Ctrl', 'AltL': 'Alt', 'AltR': 'Alt', 'NEnter': 'Enter', 'Ins': 'Insert', 'Del': 'Delete', 'PgUp': 'Page\nUp', 'PgDn': 'Page\nDown',
        'Num': 'Num\nLock', 'Print': 'Print\nScreen', 'Scroll': 'Scroll\nLock', 'Caps': 'Caps Lock', 'Esc': 'Esc'}
WHITE = lambda n: len(n) == 1 or n in ('Tick', 'Minus', 'Plus', 'BraL', 'BraR', 'Slash', 'Semi', 'Quote', 'Comma', 'Dot', 'Quest', 'Space', 'NDot') or re.fullmatch(r'N\d', n)
im = Image.new('RGB', (int(W * U), int(D * U)), (150, 144, 132)); d = ImageDraw.Draw(im)
font = lambda s: ImageFont.truetype(FONT, int(s * U))

def arrow(cx, cy, way, r, fill=INK):
    r *= U; f = {'Up': (0, -1), 'Down': (0, 1), 'Left': (-1, 0), 'Right': (1, 0)}[way]; s = (-f[1], f[0])
    p = lambda a, b: (cx + (f[0] * a + s[0] * b) * r, cy + (f[1] * a + s[1] * b) * r)
    d.polygon([p(1, 0), p(.05, .75), p(.05, .28), p(-.9, .28), p(-.9, -.28), p(.05, -.28), p(.05, -.75)], fill=fill)

y = 0
for row in rows:
    x = 0
    for part in row.split():
        n, w, h = (part.split('*') + ['1', '1'])[:3]; w = float(w); h = float(h if part.count('*') > 1 else 1)
        if n != '_':
            base = LIGHT if WHITE(n) else GREY; a, b, c, e = x * U, y * U, (x + w) * U, (y + h) * U
            if n in ('Enter', 'NEnter'): base = (178, 208, 176)
            if n in ('Up', 'Down', 'Left', 'Right'): base = (174, 196, 226)
            d.rectangle((a, b, c, e), fill=tuple(int(v * RIM) for v in base)); q = .12 * U
            d.rounded_rectangle((a + q, b + q, c - q, e - q), .10 * U, fill=base)
            left, top = a + .20 * U, b + .17 * U
            if n in ('Up', 'Down', 'Left', 'Right'): arrow((a + c) / 2, (b + e) / 2, n, .26)
            elif re.fullmatch(r'N\d', n):
                d.text((left, top - .04 * U), n[1], font=font(.36), fill=INK)
                way = {'8': 'Up', '2': 'Down', '4': 'Left', '6': 'Right'}.get(n[1])
                if way: arrow(a + .66 * U, b + .64 * U, way, .15, (38, 84, 160))
                else: d.text((left, b + .60 * U), {'7': 'Home', '9': 'PgUp', '1': 'End', '3': 'PgDn', '0': 'Ins', '5': ''}[n[1]], font=font(.17), fill=INK)
            elif n in SHIFT: d.text((left, top - .05 * U), SHIFT[n], font=font(.28), fill=INK); d.text((left, b + .46 * U), n, font=font(.34), fill=INK)
            elif len(n) == 1: d.text((left, top - .05 * U), n, font=font(.46), fill=INK)
            elif n in ONE: d.multiline_text((left, top - .05 * U), ONE[n], font=font(.30 if 'Del' not in ONE[n] else .2), fill=INK, spacing=1)
            elif n.startswith('Win'): # a banana where others have a window
                cx, cy = (a + c) / 2, (b + e) / 2; t = Image.new('L', (U, U), 0); m = ImageDraw.Draw(t)
                m.ellipse((.16 * U, -.02 * U, .84 * U, .74 * U), fill=255); m.ellipse((.12 * U, -.24 * U, .80 * U, .52 * U), fill=0)
                im.paste((238, 190, 40), (int(cx - U / 2), int(cy - U / 2)), t)
            else: d.multiline_text((left, top), WORD.get(n, n), font=font(.25 if n in ('Enter', 'Back', 'ShiftL', 'ShiftR', 'Tab', 'Esc') else .20), fill=INK, spacing=2)
        x += w
    y += .5 if not row else 1
out = os.path.join(ROOT, 'Resources/Pictures/keys.png'); os.makedirs(os.path.dirname(out), exist_ok=True)
im.resize((2048, 512), Image.LANCZOS).save(out, optimize=True); print(out, os.path.getsize(out))

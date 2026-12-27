#!/usr/bin/env python3
"""Makes the game's textures out of free ones (Poly Haven and ambientCG, both CC0: free for any use).

    python3 make_textures.py <folder to keep the downloads in> [name ...]

Every texture becomes two pictures in Assets/Boscis/Resources/Textures:
  <name>.jpg    the detail, evened out so its average is exactly half: Palette.cs decides the colour, the shader doubles it
  <name>_n.jpg  its bumps (a normal map)
Needs pillow, numpy and scipy.
"""
import io, os, sys, urllib.request, zipfile
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter, gaussian_filter1d

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/Boscis/Resources/Textures')
# name: (where from, size in pixels, how strong the colours differ, how strong the bumps, how much shade in the cracks)
WHAT = {
    'schooltile': ('acg:Tiles040', 1024, .55, 1, .6), 'whitetile': ('acg:Tiles107', 1024, .8, 1, .6), 'darktile': ('acg:Tiles052', 1024, .3, 1, .5),
    'marble': ('acg:Tiles078', 1024, .8, 1, .5), 'paving': ('acg:PavingStones136', 1024, .8, 1, .8), 'officeceiling': ('acg:OfficeCeiling001', 1024, 1, 1, .8),
    'paintedwall': ('ph:painted_plaster_wall', 1024, 1, .9, .5), 'plaster': ('ph:plastered_wall', 512, 1, 1, .6), 'concrete': ('ph:concrete_wall_008', 1024, 1, 1, .8),
    'dirtyconcrete': ('ph:dirty_concrete', 1024, .8, 1, .8), 'wallpaper': ('acg:Wallpaper001C', 1024, .7, 1, .6), 'carpet': ('acg:Carpet016', 512, 1.2, 1.2, 1),
    'brick': ('ph:red_brick', 1024, .8, 1, .9), 'nightbrick': ('ph:factory_brick', 1024, .8, 1, .9),
    'asphalt': ('ph:asphalt_02', 1024, 1, 1, .8), 'tarmac': ('ph:asphalt_04', 1024, 1, 1, .8),
    'grass': ('made', 1024, 1, 1, .8), 'dirt': ('ph:stony_dirt_path', 1024, .8, 1, .9), 'sand': ('acg:Ground080', 1024, 1, 1, .8), 'moondust': ('acg:Ground054', 1024, 1, 1.1, 1),
    'rock': ('ph:rock_face_03', 1024, .8, 1, 1), 'caverock': ('acg:Rock030', 1024, .9, 1, 1),
    'planks': ('ph:weathered_brown_planks', 1024, .8, 1, .9), 'deck': ('ph:wood_floor_deck', 1024, .6, 1, .9), 'woodfloor': ('acg:WoodFloor051', 1024, .9, 1, .8),
    'grain': ('ph:oak_veneer_01', 512, 1, 1, .5), 'darkwood': ('acg:Planks012', 1024, .8, 1, .9), 'bark': ('ph:bark_brown_02', 512, .7, 1, 1), 'shingles': ('ph:roof_slates_02', 1024, .8, 1, .9),
    'panels': ('acg:MetalPlates004', 1024, .9, 1, .8), 'paintedmetal': ('ph:green_metal_rust', 1024, .5, 1, .7), 'rust': ('acg:MetalPlates013', 1024, .8, 1, .8),
    'hide': ('acg:Leather026', 512, .8, 1.3, 1), 'stone': ('acg:Concrete036', 512, .8, 1, .8), 'fur': ('made', 512, 1, 1, 1), 'scratches': ('made', 512, 1, 1, 1),
    'cloth': ('acg:Fabric030', 512, 1.3, 1, .8), 'leaf': ('made', 512, 1, 1, 1), 'plastic': ('made', 512, 1, 1, 1),
}


def get(url):
    return urllib.request.urlopen(urllib.request.Request(url, headers={'User-Agent': 'game-asset-fetch/1.0'}), timeout=90).read()


def source(cache, what):
    kind, name = what.split(':')
    names = ['color', 'normal', 'ao']
    files = [os.path.join(cache, f'{name}_{n}.jpg') for n in names]
    if not os.path.exists(files[1]):
        if kind == 'ph':
            for f, n in zip(files, ['diff', 'nor_gl', 'ao']):
                try: data = get(f'https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/{name}/{name}_{n}_1k.jpg')
                except Exception as e:
                    if n != 'ao': raise
                    continue
                open(f, 'wb').write(data)
        else:
            z = zipfile.ZipFile(io.BytesIO(get(f'https://ambientcg.com/get?file={name}_1K-JPG.zip')))
            for f, n in zip(files, ['Color', 'NormalGL', 'AmbientOcclusion']):
                if f'{name}_1K-JPG_{n}.jpg' in z.namelist(): open(f, 'wb').write(z.read(f'{name}_1K-JPG_{n}.jpg'))
    return [np.asarray(Image.open(f).convert('RGB'), np.float32) / 255 if os.path.exists(f) else None for f in files]


def lin(c): return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)
def srgb(c): return np.where(c <= .0031308, c * 12.92, 1.055 * np.maximum(c, 0) ** (1 / 2.4) - .055)


def bumps(h, k):
    dx, dy = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * k, (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * k
    n = np.dstack([-dx, dy, np.ones_like(h)])
    return n / np.linalg.norm(n, axis=2, keepdims=True) * .5 + .5


def fur():
    """Strands that hang down and curl a little, in clumps."""
    r = np.random.default_rng(3); s = 512
    y, x = np.mgrid[0:s, 0:s].astype(np.float32)
    h = 0
    for blur, sway, amount in ((26, 9, 1.0), (15, 5, .7)):
        a = gaussian_filter1d(gaussian_filter1d(r.standard_normal((s, s)), blur, axis=0, mode='wrap'), .9, axis=1, mode='wrap')
        w = gaussian_filter(r.standard_normal((s, s)), 34, mode='wrap'); w = w / np.abs(w).max() * sway * 2.5
        xi = (x + w); x0 = np.floor(xi).astype(int); f = xi - x0
        a = a[y.astype(int), x0 % s] * (1 - f) + a[y.astype(int), (x0 + 1) % s] * f
        h = h + a / a.std() * amount
    clump = gaussian_filter(r.standard_normal((s, s)), (22, 9), mode='wrap')
    h = h / h.std() + clump / clump.std() * .5
    v = np.clip(.5 + h * .12, .12, 1)
    return np.dstack([v] * 3), bumps(h, .22)


def scratches():
    """Brushed metal with fine scratches and worn spots."""
    r = np.random.default_rng(5); s = 512
    h = gaussian_filter1d(r.standard_normal((s, s)), 30, axis=1, mode='wrap'); h /= h.std()
    worn = gaussian_filter(r.standard_normal((s, s)), 18, mode='wrap'); worn /= worn.std()
    line = np.zeros((s, s), np.float32)
    for _ in range(70):
        a, l, x, y = r.uniform(0, 6.28), r.integers(20, 130), r.uniform(0, s), r.uniform(0, s)
        t = np.arange(l); line[(y + np.sin(a) * t).astype(int) % s, (x + np.cos(a) * t).astype(int) % s] = r.uniform(.4, 1)
    line = gaussian_filter(line, .6, mode='wrap')
    v = np.clip(.5 + h * .025 + worn * .035 + line * .3, .1, 1)
    return np.dstack([v] * 3), bumps(h * .4 - line * 6, .12)


def leaf():
    """Veins that branch off, on a skin with light and dark places."""
    s = 512; y, x = np.mgrid[0:s, 0:s].astype(np.float32); w = patches(7, s, 40) * 9
    ribs = np.abs(((y + np.abs((x + w) % 256 - 128) * .8) % 64) - 32) / 32; mid = np.abs((x + w) % 256 - 128) / 128
    fine = np.abs(patches(3, s, 5)); vein = np.exp(-(ribs / .10) ** 2) * .8 + np.exp(-(mid / .035) ** 2) + np.exp(-(fine / .16) ** 2) * .28
    v = np.clip(.47 + patches(8, s, 30) * .045 + patches(5, s, 3) * .03 + vein * .10, .1, 1)
    return np.dstack([v * 1.02, v, v * .96]), bumps(gaussian_filter(vein, 1.2, mode='wrap'), 1.6)


def plastic():
    """Moulded and used: the fine skin of it, scuffs, and where hands have been."""
    r = np.random.default_rng(11); s = 512; skin = patches(12, s, 1.6); worn = patches(13, s, 34); line = np.zeros((s, s), np.float32)
    for _ in range(46):
        a, l, x, y = r.uniform(0, 6.28), r.integers(14, 90), r.uniform(0, s), r.uniform(0, s); t = np.arange(l)
        line[(y + np.sin(a + t * .004) * t).astype(int) % s, (x + np.cos(a + t * .004) * t).astype(int) % s] = r.uniform(.3, 1)
    line = gaussian_filter(line, .6, mode='wrap'); v = np.clip(.5 + skin * .012 + worn * .03 + line * .16 - np.clip(patches(14, s, 7) - 1.5, 0, 2) * .07, .1, 1)
    return np.dstack([v] * 3), bumps(skin * .22 - line * 2.5, .16)


def patches(seed, size, blur):
    a = gaussian_filter(np.random.default_rng(seed).standard_normal((size, size)), blur, mode='wrap'); return a / a.std()


def grass(cache):
    """A meadow: a lawn with clover in it, dry places and places where it grows darker. Four metres of it."""
    got = []
    for what in ('acg:Grass005', 'acg:Grass007', 'acg:Grass004'):
        c, n, ao = source(cache, what); c = lin(c)
        if ao is not None: c = c * (.35 + .65 * ao)
        got.append((c, n * 2 - 1))
    lawn, clover, dry = got
    dry = (dry[0] / dry[0].mean((0, 1)) * lawn[0].mean((0, 1)) * np.array([1.22, 1.0, .9]), dry[1]); clover = (clover[0] / clover[0].mean((0, 1)) * lawn[0].mean((0, 1)) * np.array([.72, .86, .8]), clover[1])
    # (Blades reach over the edges of the patches: the pictures' own brightness breaks the border up.)
    edge = lambda seed, blur, cut, pic: np.clip((patches(seed, 1024, blur) - cut) * 1.6 + (pic.mean(2) / pic.mean() - 1) * .9, 0, 1)[..., None]
    a, b = edge(4, 70, .55, clover[0]), edge(9, 85, .75, dry[0]) * .8
    c = lawn[0] * (1 - a) + clover[0] * a; n = lawn[1] * (1 - a) + clover[1] * a
    c = c * (1 - b) + dry[0] * b; n = n * (1 - b) + dry[1] * b
    c = c * (1 + .10 * np.clip(patches(15, 1024, 46), -2, 2))[..., None]
    c = np.clip(c / c.mean((0, 1)) * .5, .004, 1); n = n / np.linalg.norm(n, axis=2, keepdims=True) * .5 + .5
    return c, n


def make(name, cache):
    src, size, colour, bump, shade = WHAT[name]
    if name == 'grass': c, n = grass(cache)
    elif src == 'made': c, n = {'fur': fur, 'scratches': scratches, 'leaf': leaf, 'plastic': plastic}[name]()
    else:
        c, n, ao = source(cache, src)
        c = lin(c)
        if ao is not None: c = c * (1 - shade + shade * ao)
        c = 1 + (c / c.mean((0, 1)) - 1) * colour
        if name == 'wallpaper':     # the Backrooms: stripes with little arrows in them, half faded away
            y, x = np.mgrid[0:c.shape[0], 0:c.shape[1]]
            stripe, arrow = (x % 128) < 64, np.abs((x % 128) - 32) + 0
            mark = stripe & (np.abs((y % 96) - 30 - arrow) < 5) & (arrow < 24)
            fade = np.clip(gaussian_filter(np.random.default_rng(2).standard_normal(x.shape), 60, mode='wrap') * 60 + .7, .2, 1)
            c = c * (1 + (.05 * stripe - .3 * gaussian_filter(mark.astype(np.float32), 1) * fade))[..., None]
        c = np.clip(c / c.mean((0, 1)) * .5, .004, 1)
        n = n * 2 - 1; n[..., :2] *= bump; n = n / np.linalg.norm(n, axis=2, keepdims=True) * .5 + .5
    for end, a in (('', srgb(c)), ('_n', n)):
        im = Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)).resize((size, size) if end == '' else (512, 512), Image.LANCZOS)
        im.save(os.path.join(OUT, name + end + '.jpg'), quality=86, subsampling=0 if end else 2)


if __name__ == '__main__':
    cache = sys.argv[1]
    os.makedirs(cache, exist_ok=True); os.makedirs(OUT, exist_ok=True)
    for name in sys.argv[2:] or WHAT: make(name, cache)

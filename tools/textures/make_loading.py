"""The head you see while the game loads: Boscis himself in fat pixels, in a different style every 70 thousandths of a second.

  python make_loading.py render head.npy     (a Python with bpy: takes the picture)
  python make_loading.py styles head.npy     (a Python with numpy and Pillow: writes Resources/Loading/head.png and the web page's head.png)

Every style is made exactly as bright as the others, both the head and the picture as a whole. So it glitches, but it doesn't flash:
flashing at this speed can give people a seizure. Keep it that way when you add one.
"""
import os, sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.join(HERE, '..', '..')
SIZE = 56


def render(out):
    sys.path.insert(0, os.path.join(HERE, '..', 'blender'))
    import bpy, math, numpy as np
    from mathutils import Vector
    paint = {'Fur': 'B9652F', 'Belly': 'E6C79A', 'Face': 'E8A07C', 'Nose': 'DC7D68', 'Eye': '0E0E10', 'EyeWhite': 'F4F1EA', 'Iris': '7A3F14', 'Brow': '3B1C0E', 'Mouth': '4A1016', 'Tooth': 'F0E8D8'}
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=os.path.join(ROOT, 'Assets', 'Boscis', 'Resources', 'Models', 'ProboscisMonkey.fbx'))
    lin = lambda h: [(int(h[i:i + 2], 16) / 255) ** 2.2 for i in (0, 2, 4)]
    for o in bpy.context.scene.objects:
        if o.type != 'MESH': continue
        m = bpy.data.materials.new(o.name); m.use_nodes = True
        b = m.node_tree.nodes['Principled BSDF']; col = lin(paint.get(o.name.split('_')[0], 'B9652F')) + [1]
        if o.data.color_attributes:
            a = m.node_tree.nodes.new('ShaderNodeVertexColor'); a.layer_name = o.data.color_attributes[0].name
            x = m.node_tree.nodes.new('ShaderNodeMix'); x.data_type = 'RGBA'; x.blend_type = 'MULTIPLY'; x.inputs[0].default_value = 1; x.inputs[6].default_value = col
            m.node_tree.links.new(a.outputs[0], x.inputs[7]); m.node_tree.links.new(x.outputs[2], b.inputs['Base Color'])
        else: b.inputs['Base Color'].default_value = col
        o.data.materials.clear(); o.data.materials.append(m)
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'; sc.cycles.samples = 24; sc.cycles.use_denoising = False; sc.render.film_transparent = True
    sc.render.resolution_x = sc.render.resolution_y = SIZE * 4
    w = bpy.data.worlds.new('w'); w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.8, .85, 1, 1); w.node_tree.nodes['Background'].inputs[1].default_value = 0.8; sc.world = w
    l = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); l.data.energy = 3; l.rotation_euler = (.9, .2, -.6); sc.collection.objects.link(l)
    sc.view_settings.view_transform = 'Standard'
    c = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(c); sc.camera = c; c.data.lens = 90
    at = Vector((0.008, 0, -0.030)); a = math.radians(30)
    c.location = at + Vector((math.sin(a), -math.cos(a), 0.06)) * 1.04; c.rotation_mode = 'QUATERNION'; c.rotation_quaternion = (at - c.location).to_track_quat('-Z', 'Y')
    f = os.path.abspath(out) + '.png'; sc.render.filepath = f; bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(f); p = np.array(im.pixels[:], dtype='f').reshape(im.size[1], im.size[0], 4)[::-1]
    np.save(out, p); os.remove(f)


def styles(src):
    import numpy as np
    from PIL import Image
    p = np.load(src); n = SIZE
    p = p.reshape(n, 4, n, 4, 4).mean(axis=(1, 3))                    # fat pixels
    a = p[..., 3] > 0.45
    # cut off below the chin, in a ragged line like a bad download
    rng = np.random.default_rng(7)
    rgb = np.where(p[..., 3:] > 0.01, p[..., :3] / np.maximum(p[..., 3:], 0.01), 0).clip(0, 1)
    lum = lambda c: c @ np.array([.2126, .7152, .0722])
    grey = lum(rgb)
    back = np.zeros(3)
    yy, xx = np.mgrid[0:n, 0:n]
    bayer = np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]])[yy % 4, xx % 4] / 16.0
    def ramp(stops): 
        s = np.array(stops, dtype=float); t = grey * (len(s) - 1); i = np.minimum(t.astype(int), len(s) - 2); f = (t - i)[..., None]
        return s[i] * (1 - f) + s[i + 1] * f
    def quant(c, k): return np.round(c * k) / k
    def shift(c, m, d): return np.roll(c, d, 1), np.roll(m, d, 1)
    def slices(c, m, seed, big):
        r = np.random.default_rng(seed); c, m = c.copy(), m.copy(); y = 0
        while y < n:
            h = int(r.integers(2, 8)); d = int(r.integers(-big, big + 1)) if r.random() < .55 else 0
            c[y:y + h] = np.roll(c[y:y + h], d, 1); m[y:y + h] = np.roll(m[y:y + h], d, 1); y += h
        return c, m
    edge = a & ~(np.roll(a, 1, 0) & np.roll(a, -1, 0) & np.roll(a, 1, 1) & np.roll(a, -1, 1))
    gy, gx = np.gradient(grey); line = (np.hypot(gx, gy) > 0.075) & a | edge
    out = []
    out.append((quant(rgb, 9), a))                                                                        # 0 as he is
    out.append((np.round(ramp([(.03, .16, .09), (.10, .36, .16), (.42, .66, .18), (.80, .92, .45)]) * 6) / 6, a))   # 1 an old handheld
    out.append(slices(quant(rgb, 9), a, 3, 9))                                                            # 2 slipped
    r, ra = shift(rgb, a, 3); b, ba = shift(rgb, a, -3)
    out.append((np.dstack([r[..., 0] * ra, rgb[..., 1] * a, b[..., 2] * ba]), a | ra | ba))               # 3 colours apart
    out.append((np.where((grey > bayer * .8 + .08)[..., None], (.95, .9, .78), (.10, .09, .12)), a))      # 4 two colours only
    out.append((np.where(line[..., None], (.35, .95, 1.0), (.03, .10, .16)), a))                          # 5 lines
    big = lambda c: np.repeat(np.repeat(c[1::4, 1::4], 4, 0), 4, 1)
    out.append((quant(big(rgb), 5), big(a)))                                                              # 6 even fatter pixels
    out.append((ramp([(.05, .02, .14), (.40, .10, .52), (.95, .45, .55), (1, .85, .55)]), a))             # 7 sunset
    neg = 1 - rgb; out.append(slices(quant(neg[..., [2, 0, 1]], 6), a, 11, 5))                            # 8 inside out
    out.append((ramp([(.02, .05, .05), (.05, .35, .22), (.30, .95, .60)]) * np.where(yy % 2, 1, .45)[..., None], a))  # 9 a bad tube
    want = 0.19
    sheet = np.zeros((n, n * len(out), 4))
    for i, (c, m) in enumerate(out):
        c = np.clip(c, 0, 1) ** 2.2                                    # light, not pixel values
        room = m.sum() * 1.0; goal = want * a.sum() / room             # the whole picture gives as much light as the first one
        for _ in range(60):
            have = lum(c)[m].mean(); c = np.clip(c * (goal / max(have, 1e-4)), 0, 1)
            if have < goal: c = np.where(m[..., None], c + (goal - lum(c)[m].mean()) * .3, c).clip(0, 1)
        im = np.where(m[..., None], c, back ** 2.2)
        print(i, 'light %.4f' % lum(im).mean())
        sheet[:, i * n:(i + 1) * n] = np.dstack([im ** (1 / 2.2), m])     # see-through around the head
    im = Image.fromarray((sheet * 255 + .5).astype('u1'))
    for f in ('Assets/Boscis/Resources/Loading/head.png', 'Assets/WebGLTemplates/Boscis/head.png'):
        f = os.path.join(ROOT, f); os.makedirs(os.path.dirname(f), exist_ok=True); im.save(f)


if __name__ == '__main__':
    (render if sys.argv[1] == 'render' else styles)(sys.argv[2])

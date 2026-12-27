"""Grass that stands up: patches of 1.4 m that Meadow.cs lays round you. Every blade is three triangles; darker at the roots.
Run: python make_meadow.py"""
import sys, os, random, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
from kit import reset, export
def patch(name, seed, blades, tall, flowers=0):
    reset(); rng = random.Random(seed); V = []; F = []; C = []; N = []
    clumps = [(rng.uniform(-.7, .7), rng.uniform(-.7, .7), rng.uniform(.7, 1.25)) for _ in range(blades // 9)]
    for i in range(blades):
        cx, cy, k = clumps[i % len(clumps)] if rng.random() < .5 else (rng.uniform(-.72, .72), rng.uniform(-.72, .72), rng.uniform(.5, .9))
        x, y = cx + rng.gauss(0, .075), cy + rng.gauss(0, .075); a = rng.uniform(0, math.tau); h = tall * k * rng.uniform(.6, 1.15); w = rng.uniform(.0060, .0115); lean = rng.uniform(.25, .9) * h; la = a + math.pi / 2 + rng.uniform(-.5, .5)
        dx, dy = math.cos(a) * w, math.sin(a) * w; lx, ly = math.cos(la) * lean, math.sin(la) * lean; n = len(V)
        V += [(x - dx, y - dy, -.02), (x + dx, y + dy, -.02), (x - dx * .8 + lx * .34, y - dy * .8 + ly * .34, h * .58), (x + dx * .8 + lx * .34, y + dy * .8 + ly * .34, h * .58), (x + lx, y + ly, h)]
        F += [(n, n + 1, n + 3), (n, n + 3, n + 2), (n + 2, n + 3, n + 4)]; g = rng.uniform(.82, 1.0); dry = rng.random() < .10; t = (1.0, .92, .62) if dry else (rng.uniform(.80, 1.0), 1.0, rng.uniform(.62, .9))
        C += [tuple(.66 * g * q for q in t)] * 2 + [tuple(.86 * g * q for q in t)] * 2 + [tuple(g * q for q in t)]
    m = bpy.data.meshes.new(name); m.from_pydata(V, [], F); m.update()
    col = m.color_attributes.new("Col", "BYTE_COLOR", "CORNER"); col2 = [C[l.vertex_index] for l in m.loops]
    for i, c in enumerate(col2): col.data[i].color_srgb = (*[min(1, q) for q in c], 1)
    m.normals_split_custom_set([(0, 0, 1)] * len(m.loops))        # lit like the ground they stand on
    o = bpy.data.objects.new("GrassBlade_" + name, m); bpy.context.collection.objects.link(o)
    objs = [o]
    if flowers:
        V, F, C = [], [], []
        for _ in range(flowers):
            x, y, h = rng.uniform(-.65, .65), rng.uniform(-.65, .65), tall * rng.uniform(.9, 1.25); r = rng.uniform(.011, .017); n = len(V); hue = rng.choice([(1, 1, 1), (1, 1, 1), (1, .86, .2), (.86, .7, 1)])
            V.append((x, y, h - .004)); C.append((1, .8, .15))
            for k in range(5):
                a = k * math.tau / 5; V += [(x + math.cos(a - .5) * r * .7, y + math.sin(a - .5) * r * .7, h + .002), (x + math.cos(a) * r * 1.25, y + math.sin(a) * r * 1.25, h + .001), (x + math.cos(a + .5) * r * .7, y + math.sin(a + .5) * r * .7, h + .002)]; C += [hue] * 3
                F += [(n, n + 1 + k * 3, n + 2 + k * 3), (n, n + 2 + k * 3, n + 3 + k * 3)]
            s = len(V); V += [(x - .0015, y, 0), (x + .0015, y, 0), (x, y, h)]; F.append((s, s + 1, s + 2)); C += [(.35, .6, .2)] * 3
        m = bpy.data.meshes.new(name + "F"); m.from_pydata(V, [], F); m.update(); col = m.color_attributes.new("Col", "BYTE_COLOR", "CORNER")
        for i, l in enumerate(m.loops): col.data[i].color_srgb = (*C[l.vertex_index], 1)
        m.normals_split_custom_set([(0, 0, 1)] * len(m.loops)); f = bpy.data.objects.new("White_" + name + "F", m); bpy.context.collection.objects.link(f); objs.append(f)
    export(name, objs)
if __name__ == "__main__":
    patch("MeadowA", 1, 250, .12); patch("MeadowB", 2, 230, .15, 5); patch("MeadowLow", 3, 100, .115)

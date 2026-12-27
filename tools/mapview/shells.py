"""The shapes of all models for the walk check (Walk.cs), so furniture blocks the way there like it does in the game.
Run with a python that has bpy: python tools/mapview/shells.py [Model ...]   (no names: every model that's new or changed)
Writes tools/.out/shells/<Model>.txt: a line "v x y z" per corner and "t a b c" per triangle, in Unity's axes."""
import bpy, glob, os, sys
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); MODELS = HERE + '/../../Assets/Boscis/Resources/Models'; OUT = HERE + '/../.out/shells'
os.makedirs(OUT, exist_ok=True)
names = sys.argv[1:]
part = [int(x) for x in os.environ.get('PART', '0/1').split('/')]
if not names:
    names = [n for n in sorted(os.path.basename(f)[:-4] for f in glob.glob(MODELS + '/*.fbx'))
             if not os.path.exists(f'{OUT}/{n}.txt') or os.path.getmtime(f'{OUT}/{n}.txt') < os.path.getmtime(f'{MODELS}/{n}.fbx')][part[0]::part[1]]
for n in names:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=f'{MODELS}/{n}.fbx')
    lines, base = [], 0
    for o in bpy.data.objects:
        if o.type != 'MESH' or not o.data.vertices or (o.name + '|' + o.data.name).replace('|', ' ').split()[0].startswith(('Leaf', 'Jungle', 'Water')): continue
        me = o.data; me.calc_loop_triangles()
        v = np.array([tuple(o.matrix_world @ x.co) for x in me.vertices])
        lines += [f'v {-a:.3f} {c:.3f} {-b:.3f}' for a, b, c in v]
        lines += ['t %d %d %d' % tuple(base + i for i in reversed(x.vertices)) for x in me.loop_triangles]
        base += len(v)
    open(f'{OUT}/{n}.txt', 'w').write('\n'.join(lines))
print(len(names), 'models')

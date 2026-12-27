"""Shapes for the physics: what you can touch has to be where you see it.

Loose things (crates, tables, the buggy) and monsters move, and things that move can only be solid as a few convex pieces.
This cuts every such model into the pieces that fit it best and packs them for the game (Runtime/World/Shapes.cs reads them).
Things that never move don't need this: they use their own mesh.

  python make_hulls.py dump models.npz          (a Python with bpy: reads the FBX files)
  python make_hulls.py pack models.npz          (a Python with coacd, scipy, numpy: writes Resources/Models/Hulls.bytes, ten minutes)
  python make_hulls.py pack models.npz Gnash    (only this one: the others in the file stay as they are)
"""
import glob, os, struct, sys

HERE = os.path.dirname(os.path.abspath(__file__))
MODELS = os.path.join(HERE, '..', '..', 'Assets', 'Boscis', 'Resources', 'Models')
FILE = os.path.join(MODELS, 'Hulls.bytes')

# model: how many pieces at most, and how close they have to follow it (0.05 = close). Or that for parts of it.
THINGS = {
    'Crate': (1, 0.2), 'Barrel': (1, 0.2), 'Cone': (3, 0.08), 'Bench': (8, 0.05), 'Tree': (8, 0.05), 'LampPost': (5, 0.05),
    'Gnome': (4, 0.06), 'Duck': (3, 0.06), 'Toaster': (1, 0.3), 'HotPotato': (1, 0.3), 'MoneyBag': (2, 0.1), 'BananaMoon': (8, 0.05), 'BarberChair': (8, 0.05), 'DrumKit': (10, 0.05), 'Jukebox': (2, 0.15), 'LootChest': (3, 0.1), 'Booth': (9, 0.05), 'Tent': (6, 0.05), 'Mannequin': (7, 0.05),
    'KitTyre': (8, 0.08), 'KitPallet': (2, 0.3), 'KitWheelchair': (5, 0.15), 'KitTelly': (2, 0.1), 'KitTallClock': (4, 0.03), 'KitStove': (2, 0.15), 'KitBoombox': (2, 0.15), 'KitCake': (1, 0.3), 'KitPlunger': (2, 0.1),
    'KitMicrowave': (1, 0.3), 'KitDesk': (7, 0.05), 'KitBed': (8, 0.05), 'KitPicnic': (9, 0.05), 'KitGnome': (4, 0.06),
    'Boulder': (6, 0.04), 'Table': (6, 0.05), 'Banana': (4, 0.05), 'RouletteCannon': (7, 0.06), 'Fern': (1, 0.5), 'SwarmBug': (2, 0.2),
    # its wheels and steering wheel move by themselves
    'Buggy': {'Paint_Body': (9, 0.04), 'Gunmetal_Bars': (7, 0.05), 'Leather_Seats': (8, 0.05), 'Black_Trim': (5, 0.05)},
    'GoKart': {'Paint_Body': (5, 0.06), 'Black_Seat': (4, 0.05), 'Gunmetal_Frame': (3, 0.15), 'Metal_Engine': (2, 0.15), 'White_Pod0': (1, 0.5), 'White_Pod1': (1, 0.5)},
    'Supercar': {'Paint_Body': (10, 0.04), 'Leather_Seats': (4, 0.05), 'Black_Trim': (5, 0.05)},
    'Jeep': {'Paint_Body': (9, 0.04), 'Stealth_Canvas': (6, 0.05), 'Leather_Seats': (8, 0.05), 'Black_Trim': (5, 0.05)},
    'Speedboat': {'White_Hull': (12, 0.04), 'Leather_Seats': (6, 0.05), 'Paint_Engine': (1, 0.3)}, 'Jetski': {'White_Hull': (3, 0.08), 'Paint_Body': (3, 0.08), 'Black_Seat': (1, 0.3)}, 'Dinghy': {'Paint_Tubes': (9, 0.05), 'Plank_Floor': (4, 0.05), 'White_Console': (1, 0.3), 'Black_Engine': (2, 0.1)}, 'SwanBoat': {'White_Swan': (12, 0.05), 'Red_Seats': (4, 0.05)},
    'Bomber': {'Stealth_Hull': (9, 0.05)}, 'AirBomb': (1, 0.3),
    'Tank': {'Paint_Body': (7, 0.06), 'Paint_Turret': (4, 0.06), 'Gunmetal_Tracks': (2, 0.5)},
    'MonsterTruck': {'Paint_Body': (10, 0.04), 'Gunmetal_Frame': (3, 0.1), 'Metal_Bar': (3, 0.1), 'Leather_Seats': (3, 0.05)},
    'Quad': {'Paint_Body': (7, 0.05), 'Black_Seat': (1, 0.3), 'Metal_Engine': (1, 0.5), 'Gunmetal_Frame': (2, 0.2)},
    'Bus': {'Trim_Body': (1, 0.9), 'White_Face': (1, 0.9), 'Purple_Skirt': (1, 0.9)},
    'Ufo': {'Chrome_Body': (6, 0.05), 'Glass_Dome': (1, 0.3), 'Gunmetal_Trim': (4, 0.2)},
    'Drone': {'Yellow_Skin': (1, 0.5), 'Gunmetal_Guards': (4, 0.2)},
    'Skateboard': {'Paint_Deck': (3, 0.05)},
    'Ebike': {'Metal_Frame': (4, 0.1), 'Black_Seat': (2, 0.1), 'Paint_Body': (2, 0.2), 'Gunmetal_Battery': (1, 0.5)},
    'Escooter': {'Paint_Body': (2, 0.1), 'Black_Steer': (4, 0.1)},
    'Plane': {'Paint_Hull': (4, 0.08), 'White_Cowl': (1, 0.5), 'Paint_WingL': (1, 0.5), 'Paint_WingR': (1, 0.5), 'Paint_WingTopL': (1, 0.5), 'Paint_WingTopR': (1, 0.5), 'Paint_TailL': (1, 0.5), 'Paint_TailR': (1, 0.5), 'Paint_Fin': (1, 0.5)},
}
# Nothing solid lower than this (metres), or it rests on its belly with its wheels in the air: the pieces close the wheel arches.
CLEAR = {'Supercar': 0.14, 'Bus': 0.3}
# Monsters come apart, so every limb has its own pieces. The two that are one solid lump break across: limb, from, to (height).
MONSTERS = ('Brute', 'Crawler', 'Wilt', 'OreGolem', 'Hollow', 'Gnash', 'Sporeback', 'Shard', 'Cinder',
            'Stitches', 'Longneck', 'Clown', 'Diver', 'Conductor', 'Bacteria', 'Partygoer', 'Lurch', 'Warden')
LUMPS = {'Statue': (('Head', 1.87, 9), ('Body', 1.0, 1.87), ('LegL', -9, 1.0)), 'BunBun': (('Head', 0.235, 9), ('Body', -9, 0.235))}
SOFT = ('Leaf', 'Jungle')


def limb(model, part):
    """Which piece of the monster this part goes with. The same rule as Limbs.Of in Core/Limbs.cs."""
    if model == 'Crawler' and part in ('Crawler_Head', 'BruteSkin_Jaws', 'MonsterEye_Body', 'Teeth_Body'):
        return 'Head'
    tail = part.split('_', 1)[1]
    if tail.startswith('ArmLeaf'):
        return 'Body'
    if tail.startswith('Arm'):
        return 'Arm' + tail[-1]
    if tail.startswith('Leg'):
        return tail[:4] + ('' if tail[-1] in 'LR0' else tail[-1])
    return 'Head' if tail.startswith('Head') or tail in ('Jaw', 'Mouth', 'Maw') else 'Body'


def dump(path):
    import bpy
    import numpy as np
    out = {}
    for f in sorted(glob.glob(os.path.join(MODELS, '*.fbx'))):
        name = os.path.basename(f)[:-4]
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.fbx(filepath=f)
        for o in bpy.data.objects:
            if o.type != 'MESH':
                continue
            me = o.data
            if not me.vertices:
                continue
            me.calc_loop_triangles()
            v = np.array([tuple(o.matrix_world @ x.co) for x in me.vertices], dtype=np.float32)
            t = np.array([tuple(x.vertices) for x in me.loop_triangles], dtype=np.int32)
            # Blender's axes to Unity's
            out[name + '|' + o.name + '|v'] = np.stack([-v[:, 0], v[:, 2], -v[:, 1]], 1)
            out[name + '|' + o.name + '|t'] = t[:, ::-1]
    np.savez_compressed(path, **out)
    print(len(out) // 2, 'parts')


def pack(path, only=None):
    import coacd
    import numpy as np
    from scipy.spatial import ConvexHull, cKDTree
    coacd.set_log_level('error')
    z = np.load(path)
    parts = {}
    for k in z.files:
        m, p, w = k.split('|')
        parts.setdefault(m, {}).setdefault(p, {})[w] = z[k]

    def join(ps):
        v, t, n = [], [], 0
        for p in ps:
            v.append(p['v'])
            t.append(p['t'] + n)
            n += len(p['v'])
        return np.concatenate(v), np.concatenate(t)

    def hull(points):
        """At most 40 corners, outward triangles."""
        points = np.asarray(points, float)
        for eps in (0, 1e-4, 1e-3):
            try:
                h = ConvexHull(points + np.random.RandomState(1).randn(*points.shape) * eps)
                break
            except Exception:
                continue
        else:
            return None
        p = points[h.vertices]
        if len(p) > 40:
            i = np.arange(400) + 0.5
            phi, th = np.arccos(1 - 2 * i / 400), np.pi * (1 + 5 ** 0.5) * i
            d = np.stack([np.cos(th) * np.sin(phi), np.sin(th) * np.sin(phi), np.cos(phi)], 1)
            keep, err = [], None
            # greedily the corner that sticks out most of what we have
            keep = list({int(np.argmax(p @ a)) for a in np.vstack([np.eye(3), -np.eye(3)])})
            while len(keep) < 40:
                gap = (p @ d.T).max(0) - (p[keep] @ d.T).max(0)
                a = int(np.argmax(gap))
                if gap[a] < 0.002:
                    break
                keep.append(int(np.argmax(p @ d[a])))
            p = p[sorted(set(keep))]
        try:
            h = ConvexHull(p)
        except Exception:
            return None
        used = {int(a): i for i, a in enumerate(h.vertices)}
        p2 = p[h.vertices]
        tri = []
        mid = p2.mean(0)
        for a, b, c in h.simplices:
            a, b, c = used[int(a)], used[int(b)], used[int(c)]
            n = np.cross(p2[b] - p2[a], p2[c] - p2[a])
            tri.append((a, b, c) if n @ (p2[a] - mid) > 0 else (a, c, b))
        # Unity's front is the other way round
        return p2.astype(np.float32), [(a, c, b) for a, b, c in tri]

    def cut(v, t, most, close):
        r = coacd.run_coacd(coacd.Mesh(v.astype(np.float64), t), threshold=close, max_convex_hull=most, preprocess_mode='auto', resolution=2000, mcts_nodes=12, mcts_iterations=60, mcts_max_depth=2, seed=1)
        return [h for h in (hull(p[0]) for p in r) if h is not None]

    def surface(v, t, n=6000):
        a, b, c = v[t[:, 0]], v[t[:, 1]], v[t[:, 2]]
        area = np.linalg.norm(np.cross(b - a, c - a), axis=1)
        r = np.random.RandomState(2)
        i = r.choice(len(t), n, p=area / area.sum())
        u, w = r.rand(n, 1), r.rand(n, 1)
        f = u + w > 1
        u, w = np.where(f, 1 - u, u), np.where(f, 1 - w, w)
        return a[i] + (b[i] - a[i]) * u + (c[i] - a[i]) * w

    def fit(name, v, t, hs):
        # how far the solid shape sticks out of what you see (only what's really on the outside)
        s = np.concatenate([surface(h[0], np.array(h[1]), 3000) for h in hs])
        for h in hs:
            e = ConvexHull(h[0]).equations
            s = s[(s @ e[:, :3].T + e[:, 3]).max(1) > -1e-3] if len(s) else s
        far = cKDTree(surface(v, t, 40000)).query(s)[0]
        print('%-34s %2d pieces  %4d corners   sticks out: mean %.1f cm, worst 5%% %.1f cm' % (name, len(hs), sum(len(h[0]) for h in hs), far.mean() * 100, np.percentile(far, 95) * 100), flush=True)

    out = {}
    for m, how in THINGS.items():
        if only and m not in only:
            continue
        if isinstance(how, dict):
            out[m] = []
            for n, (most, close) in how.items():
                out[m] += cut(parts[m][n]['v'], parts[m][n]['t'], most, close)
            v, t = join([parts[m][n] for n in how])
        else:
            v, t = join([p for n, p in parts[m].items() if not n.startswith(SOFT)] or list(parts[m].values()))
            out[m] = [hull(v)] if how[0] == 1 else cut(v, t, *how)
        if m in CLEAR:
            out[m] = [h for h in (hull(np.maximum(h[0], (-99, CLEAR[m], -99))) for h in out[m] if h[0][:, 1].max() > CLEAR[m] + 0.02) if h is not None]
        fit(m, v, t, out[m])
    for m in MONSTERS:
        if only and m not in only:
            continue
        limbs = {}
        for n, p in parts[m].items():
            # eyes and teeth sit on something bigger, spikes and claws too thin to touch would only cost
            if n.split('_')[0] not in ('MonsterEye', 'Teeth', 'Black', 'White', 'Crystal') and np.ptp(p['v'], axis=0).max() > 0.12:
                limbs.setdefault(limb(m, n), []).append(p)
        for n, ps in limbs.items():
            v, t = join(ps)
            out[m + '|' + n] = cut(v, t, 6 if n == 'Body' else 3, 0.06)
            fit(m + ' ' + n, v, t, out[m + '|' + n])
    for m, cuts in LUMPS.items():
        if only and m not in only:
            continue
        v, t = join([p for n, p in parts[m].items() if n in ('Statue_Body', 'Statue_Base', 'White_Bunny')])
        for n, lo, hi in cuts:
            keep = (v[t][:, :, 1].mean(1) >= lo) & (v[t][:, :, 1].mean(1) <= hi)
            used = np.unique(t[keep])
            part = v[used]
            out[m + '|' + n] = [hull(part[(part[:, 1] >= part[:, 1].min() + k * (np.ptp(part[:, 1]) / 3) - 0.03) & (part[:, 1] <= part[:, 1].min() + (k + 1) * (np.ptp(part[:, 1]) / 3) + 0.03)]) for k in range(3)] if n != 'Head' else [hull(part)]
            fit(m + ' ' + n, v, t[keep], out[m + '|' + n])
    # Only some of them: keep the rest. Several can run at the same time, so read what's there now.
    import fcntl
    with open(os.path.join(HERE, '.hulls.lock'), 'w') as lock:
        fcntl.flock(lock, fcntl.LOCK_EX)
        old = read(FILE) if only and os.path.exists(FILE) else {}
        old = {k: h for k, h in old.items() if k.split('|')[0] not in (only or ())}
        old.update({k: [(np.asarray(v, '<f4').tobytes(), np.asarray(t, 'u1').tobytes()) for v, t in hs] for k, hs in out.items()})
        write(FILE, old)
    os.remove(os.path.join(HERE, '.hulls.lock'))


def read(path):
    b = open(path, 'rb').read()
    at, out = 2, {}
    for _ in range(struct.unpack_from('<H', b)[0]):
        n = b[at]
        key = b[at + 1:at + 1 + n].decode()
        at += 1 + n
        hs, at = [], at + 1
        for _ in range(b[at - 1]):
            nv, nt = b[at] * 12, b[at + 1] * 3
            hs.append((b[at + 2:at + 2 + nv], b[at + 2 + nv:at + 2 + nv + nt]))
            at += 2 + nv + nt
        out[key] = hs
    return out


def write(path, shapes):
    with open(path, 'wb') as f:
        f.write(struct.pack('<H', len(shapes)))
        for k, hs in sorted(shapes.items()):
            f.write(struct.pack('<B', len(k)) + k.encode() + struct.pack('<B', len(hs)))
            for v, t in hs:
                f.write(struct.pack('<BB', len(v) // 12, len(t) // 3) + v + t)
        print(len(shapes), 'shapes,', f.tell(), 'bytes')


if __name__ == '__main__':
    (dump if sys.argv[1] == 'dump' else pack)(sys.argv[2], *([sys.argv[3].split(',')] if len(sys.argv) > 3 else []))

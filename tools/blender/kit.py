"""Sculpting helpers shared by the model scripts: fuse shapes into one skin, paint and shade it, export it.

Rules the game relies on:
- Front of every model is Blender -Y, up is +Z, 1 unit = 1 m (Unity: front +Z, up +Y, Blender +X = Unity -X).
- Each object is named "<Material>_<Part>"; the game paints it with that material and multiplies by the vertex colours
  baked here (soft shadows in the creases, fur streaks, darker backs...).
- Parts that move are separate objects whose origin is the joint.
"""
import math, os
import bpy, bmesh
from mathutils import Vector, Matrix, noise
from mathutils.bvhtree import BVHTree

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "Boscis", "Resources", "Models")
V = Vector


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def _only(o):
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.context.view_layer.objects.active = o


def _apply(o):
    _only(o)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return o


def ball(loc, r, rot=(0, 0, 0), sub=3):
    """Ellipsoid. r = number or (x, y, z)."""
    if not hasattr(r, "__len__"):
        r = (r, r, r)
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=sub, radius=1, location=loc, rotation=[math.radians(a) for a in rot])
    o = bpy.context.active_object
    o.scale = r
    return _apply(o)


def tube(points, radii, seg=14):
    """Smooth tube through points with a radius at each point and round ends."""
    pts = [V(p) for p in points]
    # Catmull-Rom resample
    P, R = [], []
    n = len(pts)
    for i in range(n - 1):
        p0, p1, p2, p3 = pts[max(0, i - 1)], pts[i], pts[i + 1], pts[min(n - 1, i + 2)]
        for k in range(6):
            t = k / 6
            P.append(0.5 * ((2 * p1) + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (3 * p1 - p0 - 3 * p2 + p3) * t ** 3))
            R.append(radii[i] * (1 - t) + radii[i + 1] * t)
    P.append(pts[-1]); R.append(radii[-1])
    d0, d1 = (P[1] - P[0]).normalized(), (P[-1] - P[-2]).normalized()
    # round caps
    P = [P[0] - d0 * R[0] * c for c in (0.95, 0.7, 0.4)] + P + [P[-1] + d1 * R[-1] * c for c in (0.4, 0.7, 0.95)]
    R = [R[0] * s for s in (0.3, 0.71, 0.92)] + R + [R[-1] * s for s in (0.92, 0.71, 0.3)]
    bm = bmesh.new()
    rings, up = [], None
    for i, p in enumerate(P):
        d = (P[min(i + 1, len(P) - 1)] - P[max(i - 1, 0)]).normalized()
        if up is None:
            up = d.orthogonal().normalized()
        side = d.cross(up).normalized()
        up = side.cross(d).normalized()
        rings.append([bm.verts.new(p + (side * math.cos(a) + up * math.sin(a)) * R[i]) for a in [k * 2 * math.pi / seg for k in range(seg)]])
    for a, b in zip(rings, rings[1:]):
        for k in range(seg):
            bm.faces.new((a[k], a[(k + 1) % seg], b[(k + 1) % seg], b[k]))
    bm.faces.new(rings[0][::-1]); bm.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new("tube"); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new("tube", me)
    bpy.context.collection.objects.link(o)
    return o


def cone(a, b, r1, r2=0.0, seg=7):
    """Spike (claws, teeth, tufts): cheap on triangles."""
    a, b = V(a), V(b)
    d = b - a
    bpy.ops.mesh.primitive_cone_add(vertices=seg, radius1=r1, radius2=max(r2, r1 * 0.06), depth=d.length, location=(a + b) / 2,
                                    rotation=d.to_track_quat("Z", "Y").to_euler())
    return _apply(bpy.context.active_object)


def box(loc, size, rot=(0, 0, 0), bevel=0.02, seg=2):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc, rotation=[math.radians(x) for x in rot])
    o = bpy.context.active_object
    o.scale = size
    _apply(o)
    if bevel > 0:
        m = o.modifiers.new("b", "BEVEL"); m.width = bevel; m.segments = seg; m.limit_method = "NONE"
        bpy.ops.object.modifier_apply(modifier="b")
    return o


def ring(loc, major, minor, rot=(0, 0, 0), a=24, b=8):
    bpy.ops.mesh.primitive_torus_add(location=loc, major_radius=major, minor_radius=minor, major_segments=a, minor_segments=b,
                                     rotation=[math.radians(x) for x in rot])
    return _apply(bpy.context.active_object)


def mirrored(o):
    c = o.copy(); c.data = o.data.copy()
    bpy.context.collection.objects.link(c)
    for v in c.data.vertices:
        v.co.x = -v.co.x
    c.data.flip_normals()
    return c


def both(*objs):
    out = []
    for o in objs:
        out += [o, mirrored(o)]
    return out


def flat(items):
    out = []
    for i in items:
        out += flat(i) if isinstance(i, (list, tuple)) else [i]
    return out


def join(objs, name):
    objs = flat(objs)
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    if len(objs) > 1:
        bpy.ops.object.join()
    o = bpy.context.active_object
    o.name = name; o.data.name = name
    _only(o); bpy.ops.object.shade_smooth()
    return o


def fuse(objs, name, voxel=0.008, smooth=6, tris=2500, bump=0.0, bumpscale=20.0):
    """Melt shapes into one continuous skin."""
    o = join(objs, name)
    m = o.modifiers.new("r", "REMESH"); m.mode = "VOXEL"; m.voxel_size = voxel; m.use_smooth_shade = True
    bpy.ops.object.modifier_apply(modifier="r")
    if smooth:
        m = o.modifiers.new("s", "SMOOTH"); m.factor = 0.5; m.iterations = smooth
        bpy.ops.object.modifier_apply(modifier="s")
    if bump:
        me = o.data
        offs = [v.normal * (noise.fractal(v.co * bumpscale, 1.0, 2.0, 3) * bump) for v in me.vertices]
        for v, d in zip(me.vertices, offs):
            v.co += d
    n = sum(len(p.vertices) - 2 for p in o.data.polygons)
    if n > tris:
        m = o.modifiers.new("d", "DECIMATE"); m.ratio = tris / n
        bpy.ops.object.modifier_apply(modifier="d")
    _only(o); bpy.ops.object.shade_smooth()
    return o


def thin(o, tris):
    """Fewer triangles, same shape."""
    n = sum(len(p.vertices) - 2 for p in o.data.polygons)
    if n > tris:
        _only(o); m = o.modifiers.new("d", "DECIMATE"); m.ratio = tris / n
        bpy.ops.object.modifier_apply(modifier="d"); bpy.ops.object.shade_smooth()
    return o


def pivot(o, p):
    p = V(p)
    o.data.transform(Matrix.Translation(-(p - o.location)))
    o.location = p
    return o


def mix(a, b, t):
    t = max(0.0, min(1.0, t))
    return tuple(x * (1 - t) + y * t for x, y in zip(a, b))


def step(a, b, x):
    t = max(0.0, min(1.0, (x - a) / (b - a))) if a != b else float(x > a)
    return t * t * (3 - 2 * t)


def fur(scale=60.0, stretch=5.0, amount=0.22):
    """Streaky hair pattern running downwards."""
    def f(p, n):
        s = noise.fractal(V((p.x * scale, p.y * scale, p.z * scale / stretch)), 0.8, 2.0, 3)
        k = 1.0 + s * amount
        return (k, k, k)
    return f


def shade(objs, paints=None, ao=0.6, dist=0.35, rays=40, ground=False):
    """Bake vertex colours: paint(p, normal) -> rgb multiplier, times ambient shadow from everything in the model."""
    paints = paints or {}
    verts, polys = [], []
    for o in objs:
        base = len(verts); mw = o.matrix_world
        verts += [mw @ v.co for v in o.data.vertices]
        polys += [tuple(base + i for i in p.vertices) for p in o.data.polygons]
    tree = BVHTree.FromPolygons(verts, polys)
    dirs = []
    for i in range(rays):  # hemisphere, cosine-ish
        z = math.sqrt((i + 0.5) / rays); r = math.sqrt(1 - z * z); a = i * 2.39996
        dirs.append(V((r * math.cos(a), r * math.sin(a), z)))
    for o in objs:
        me = o.data; mw = o.matrix_world; cols = []
        paint = paints.get(o.name)
        for v in me.vertices:
            p, n = mw @ v.co, v.normal
            q = n.to_track_quat("Z", "Y")
            hit = 0.0
            for d in dirs:
                w = q @ d
                h = tree.ray_cast(p + n * 0.004, w, dist)
                if h[0] is not None:
                    hit += 1.0 - h[3] / dist * 0.6
                elif ground and w.z < 0 and -p.z / w.z < dist:
                    hit += 0.6
            k = 1.0 - ao * min(1.0, hit / rays * 1.35)
            # shadows go warm-dark rather than grey
            c = (k ** 0.85, k, k ** 1.08)
            if paint:
                c = tuple(a * b for a, b in zip(c, paint(p, n)))
            cols.append(tuple(max(0.0, min(1.0, x)) for x in c) + (1.0,))
        for a in list(me.color_attributes):
            me.color_attributes.remove(a)
        at = me.color_attributes.new("Col", "BYTE_COLOR", "CORNER")
        for l in me.loops:
            at.data[l.index].color_srgb = cols[l.vertex_index]
        me.color_attributes.active_color = at


def export(name, objs):
    objs = flat(objs)
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
        o.data.materials.clear()
    os.makedirs(OUT, exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, name + ".fbx"), use_selection=True, apply_scale_options="FBX_SCALE_ALL",
                             axis_forward="-Z", axis_up="Y", bake_space_transform=True, mesh_smooth_type="OFF",
                             add_leaf_bones=False, bake_anim=False, object_types={"MESH"}, colors_type="SRGB")
    print("exported", name, sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in objs), "tris")

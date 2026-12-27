"""Draws what Shell.cs wrote: python draw.py map.txt out.jpg "x,y,z,yaw[,pitch]" ... (game coordinates; Blender is z up, so x,y,z -> x,z,y)."""
import sys, re, os, math, tempfile
import bpy
from mathutils import Matrix, Vector
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
RES = ROOT + '/Assets/Boscis/Resources/'
src, out, views = sys.argv[1], sys.argv[2], sys.argv[3:]
W, H = [int(v) for v in os.environ.get('SIZE', '960x540').split('x')]
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene

entries = {}
for m in re.finditer(r'\{ "(\w+)", new Entry\("#(\w+)"([^)]*)\)', open(ROOT + '/Assets/Boscis/Runtime/Palette.cs').read()):
    t = re.search(r'texture: "(\w+)"', m[3]); k = re.search(r'tile: ([\d.]+)', m[3])
    w = re.search(r'glow: ([\d.]+)', m[3])
    entries[m[1]] = (m[2], t and t[1], float(k[1]) if k else 1.0, 'Unlit' in m[3] or 'Baked' in m[3], 'Clear' in m[3] or 'Water' in m[3], float(w[1]) if w else 0.0)
lin = lambda c: c / 12.92 if c <= .04045 else ((c + .055) / 1.055) ** 2.4
hexc = lambda h: tuple(lin(int(h[i:i + 2], 16) / 255) for i in (0, 2, 4))
mats, images = {}, {}

def material(name, tint=None):
    key = (name, tint)
    if key in mats: return mats[key]
    h, tex, tile, unlit, clear, glow = entries.get(name, ('FF00FF', None, 1, False, False, 0))
    c = tuple(lin(v) for v in tint) if tint else hexc(h)
    m = mats[key] = bpy.data.materials.new(name)
    m.use_nodes = True
    n, l = m.node_tree.nodes, m.node_tree.links
    n.clear()
    o = n.new('ShaderNodeOutputMaterial')
    col = n.new('ShaderNodeRGB'); col.outputs[0].default_value = (*c, 1)
    last = col.outputs[0]
    path = next((RES + 'Textures/' + tex + e for e in ('.jpg', '.png') if tex and os.path.exists(RES + 'Textures/' + tex + e)), None)
    if path:
        im = n.new('ShaderNodeTexImage'); im.image = images.get(path) or images.setdefault(path, bpy.data.images.load(path)); im.projection = 'BOX'; im.projection_blend = .1; own = tex.startswith('Kit')
        geo = n.new('ShaderNodeNewGeometry'); mp = n.new('ShaderNodeVectorMath'); mp.operation = 'SCALE'; mp.inputs[3].default_value = 1 / tile
        l.new(geo.outputs['Position'], mp.inputs[0]); l.new(mp.outputs[0], im.inputs[0])
        if own: im.projection = 'FLAT'; uv = n.new('ShaderNodeUVMap'); l.new(uv.outputs[0], im.inputs[0])
        # The game's textures are grey around the middle: twice the colour.
        x = n.new('ShaderNodeMix'); x.data_type = 'RGBA'; x.blend_type = 'MULTIPLY'; x.inputs[0].default_value = 1; l.new(last, x.inputs[6]); l.new(im.outputs[0], x.inputs[7])
        b = n.new('ShaderNodeVectorMath'); b.operation = 'SCALE'; b.inputs[3].default_value = 1.0 if own else float(os.environ.get('TEX', '1.5')); l.new(x.outputs[2], b.inputs[0]); last = b.outputs[0]
    at = n.new('ShaderNodeVertexColor'); at.layer_name = 'Tone'
    y = n.new('ShaderNodeMix'); y.data_type = 'RGBA'; y.blend_type = 'MULTIPLY'; y.inputs[0].default_value = 1; l.new(last, y.inputs[6]); l.new(at.outputs[0], y.inputs[7]); last = y.outputs[2]
    if unlit:
        s = n.new('ShaderNodeEmission'); l.new(last, s.inputs[0])
    elif clear:
        s = n.new('ShaderNodeMixShader'); s.inputs[0].default_value = .35; a = n.new('ShaderNodeBsdfTransparent'); d = n.new('ShaderNodeBsdfDiffuse'); l.new(last, d.inputs[0]); l.new(a.outputs[0], s.inputs[1]); l.new(d.outputs[0], s.inputs[2])
    else:
        s = n.new('ShaderNodeBsdfDiffuse'); l.new(last, s.inputs[0])
        if glow > 0: e = n.new('ShaderNodeEmission'); e.inputs[1].default_value = glow; l.new(last, e.inputs[0]); w = n.new('ShaderNodeAddShader'); l.new(s.outputs[0], w.inputs[0]); l.new(e.outputs[0], w.inputs[1]); s = w
    if mood[15]:  # fog
        cam = n.new('ShaderNodeCameraData'); r = n.new('ShaderNodeMapRange'); r.inputs[1].default_value, r.inputs[2].default_value = mood[19], mood[20]; l.new(cam.outputs['View Distance'], r.inputs[0])
        e = n.new('ShaderNodeEmission'); e.inputs[0].default_value = (*[lin(v) for v in mood[16:19]], 1); x = n.new('ShaderNodeMixShader'); l.new(r.outputs[0], x.inputs[0]); l.new(s.outputs[0], x.inputs[1]); l.new(e.outputs[0], x.inputs[2]); s = x
    l.new(s.outputs[0], o.inputs[0])
    return m

def add(name, verts, faces, tones, mat):
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], faces)
    ca = me.color_attributes.new('Tone', 'BYTE_COLOR', 'POINT')
    ca.data.foreach_set('color_srgb', [v for t in tones for v in (*t, 1)])
    me.materials.append(mat)
    ob = bpy.data.objects.new(name, me); scene.collection.objects.link(ob)
    return ob

f = open(src).read().split('\n'); i = 0
piles, lights, texts, models, mood = {}, [], [], [], None
while i < len(f):
    s = f[i]; i += 1
    if s.startswith('mesh '):
        head, nums = s[5:].split('|'); name, rest = head.split(' ', 1); nv, nt, col = map(int, nums.split())
        key = (name, None if rest == '-' else tuple(map(float, rest.split())))
        v, t, c = piles.setdefault(key, ([], [], [])); base = len(v)
        for k in range(nv):
            p = f[i + k].split(); v.append((float(p[0]), float(p[2]), float(p[1]))); c.append(tuple(int(q) / 255 for q in p[3:6]) if col else (1.0, 1.0, 1.0))
        i += nv
        for k in range(nt):
            a, b, d = f[i + k].split(); t.append((base + int(a), base + int(b), base + int(d)))
        i += nt
    elif s.startswith('light '): lights.append([float(v) for v in s[6:].split()])
    elif s.startswith('text '): p = s[5:].split(' ', 10); texts.append(([float(v) for v in p[:10]], p[10] if len(p) > 10 else ''))
    elif s.startswith('model '): models.append(s[6:].split())
    elif s.startswith('mood '): mood = [float(v) for v in s[5:].split()]
    elif s.startswith('spawn '): spawn = [float(v) for v in s[6:].split()]
for (name, tint), (v, t, c) in piles.items(): add(name, v, t, c, material(name, tint))

# Models: imported once, then placed as copies.
cache = {}
def model(name):
    if name in cache: return cache[name]
    before = set(bpy.data.objects); path = RES + 'Models/' + name + '.fbx'; parts = []
    if os.path.exists(path):
        bpy.ops.import_scene.fbx(filepath=path)
        for ob in [o for o in bpy.data.objects if o not in before]:
            if ob.type == 'MESH':
                me = ob.data.copy(); me.transform(ob.matrix_world); me.materials.clear()
                if 'Col' in me.color_attributes: me.color_attributes['Col'].name = 'Tone'
                if 'Tone' not in me.color_attributes:
                    ca = me.color_attributes.new('Tone', 'BYTE_COLOR', 'POINT'); ca.data.foreach_set('color_srgb', [1.0] * (4 * len(me.vertices)))
                parts.append((ob.name.split('_')[0].split('.')[0], me))
        for ob in [o for o in bpy.data.objects if o not in before]: bpy.data.objects.remove(ob)
    cache[name] = parts
    return parts
for m in models:
    p = [float(v) for v in m[1:13]]; tint = (m[13], tuple(map(float, m[14:17]))) if len(m) > 14 else (None, None); swap = m[13].split('>') if '>' in m[13] else (None, None)
    fw, up = Vector(p[3:6]), Vector(p[6:9]); r = up.cross(fw)
    # game axes -> blender axes; a model faces -Y in Blender which is +Z in the game, its x is mirrored
    b = lambda q: Vector((q[0], q[2], q[1]))
    M = Matrix.Identity(4)
    for k, axis in enumerate((-b(r) * p[9], -b(fw) * p[11], b(up) * p[10])):
        for q in range(3): M[q][k] = axis[q]
    M.translation = b(p[0:3])
    for part, me in model(m[0]):
        ob = bpy.data.objects.new(m[0], me); scene.collection.objects.link(ob); ob.matrix_world = M
        if not me.materials: me.materials.append(None)
        ob.material_slots[0].link = 'OBJECT'; ob.material_slots[0].material = material(swap[1] if part == swap[0] else part, tint[1] if part == tint[0] else None)

print('triangles in the models:', sum(len(p.vertices) - 2 for m in models for _, me in model(m[0]) for p in me.polygons))
for v, t in texts:
    if not t.strip(): continue
    cu = bpy.data.curves.new('t', 'FONT'); cu.body = t.replace('\\n', '\n'); cu.size = v[9] * 1.25; cu.align_x = 'CENTER'; cu.align_y = 'CENTER'
    ob = bpy.data.objects.new('t', cu); scene.collection.objects.link(ob)
    fw = Vector((v[3], v[5], v[4])); ob.matrix_world = Matrix.Translation((v[0], v[2], v[1])) @ (-fw).to_track_quat('Z', 'Y').to_matrix().to_4x4()
    m = bpy.data.materials.new('t'); m.use_nodes = True; n = m.node_tree.nodes; n.clear(); e = n.new('ShaderNodeEmission'); e.inputs[0].default_value = (*[lin(c) for c in v[6:9]], 1); o = n.new('ShaderNodeOutputMaterial'); m.node_tree.links.new(e.outputs[0], o.inputs[0]); cu.materials.append(m)

sky, hor, amb, sun, power, sx, sy, fog, fc, f0, f1 = mood[0:3], mood[3:6], mood[6:9], mood[9:12], mood[12], mood[13], mood[14], mood[15], mood[16:19], mood[19], mood[20]
w = scene.world = bpy.data.worlds.new('w'); w.use_nodes = True
n, l = w.node_tree.nodes, w.node_tree.links; n.clear()
o = n.new('ShaderNodeOutputWorld'); mix = n.new('ShaderNodeMixShader'); lp = n.new('ShaderNodeLightPath'); a = n.new('ShaderNodeBackground'); a.inputs[0].default_value = (*[lin(c) for c in amb], 1); a.inputs[1].default_value = 1.0
g = n.new('ShaderNodeBackground'); tc = n.new('ShaderNodeNewGeometry'); sp = n.new('ShaderNodeSeparateXYZ'); ramp = n.new('ShaderNodeValToRGB')
ramp.color_ramp.elements[0].color = (*[lin(c) for c in hor], 1); ramp.color_ramp.elements[1].color = (*[lin(c) for c in sky], 1); ramp.color_ramp.elements[1].position = .5
neg = n.new('ShaderNodeMath'); neg.operation = 'MULTIPLY'; neg.inputs[1].default_value = -1.0
l.new(tc.outputs['Incoming'], sp.inputs[0]); l.new(sp.outputs[2], neg.inputs[0]); l.new(neg.outputs[0], ramp.inputs[0]); l.new(ramp.outputs[0], g.inputs[0])
l.new(lp.outputs['Is Camera Ray'], mix.inputs[0]); l.new(a.outputs[0], mix.inputs[1]); l.new(g.outputs[0], mix.inputs[2]); l.new(mix.outputs[0], o.inputs[0])
if power > .01:
    s = bpy.data.lights.new('sun', 'SUN'); s.energy = power * 2.6; s.color = [lin(c) for c in sun]; s.angle = .02
    so = bpy.data.objects.new('sun', s); scene.collection.objects.link(so)
    ax, ay = math.radians(sx), math.radians(sy); d = Vector((math.cos(ax) * math.sin(ay), math.cos(ax) * math.cos(ay), -math.sin(ax))); so.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
for v in lights:
    q = bpy.data.lights.new('l', 'POINT'); q.energy = v[7] * v[6] * v[6] * .55; q.color = [lin(c) for c in v[3:6]]; q.shadow_soft_size = .15; q.use_custom_distance = True; q.cutoff_distance = v[6]
    ob = bpy.data.objects.new('l', q); ob.location = (v[0], v[2], v[1]); scene.collection.objects.link(ob)

scene.render.engine = 'CYCLES'; cy = scene.cycles; cy.samples = int(os.environ.get('SAMPLES', '20')); cy.use_denoising = True; cy.max_bounces = 2; cy.diffuse_bounces = 1; cy.transparent_max_bounces = 6
scene.render.threads_mode = 'FIXED'; scene.render.threads = 4; scene.render.use_persistent_data = True
scene.view_settings.view_transform = 'Standard'; scene.view_settings.exposure = float(os.environ.get('EXPOSURE', '0'))
scene.render.resolution_x, scene.render.resolution_y = W, H
cd = bpy.data.cameras.new('c'); cam = bpy.data.objects.new('c', cd); scene.collection.objects.link(cam); scene.camera = cam
cd.clip_end = 600; cd.clip_start = .05; cd.angle = math.radians(float(os.environ.get('FOV', '88')))
from PIL import Image
tmp = tempfile.mkdtemp(); shots = []
if not views: views = ['%f,%f,%f,%f,0' % (spawn[0], spawn[1] + .6, spawn[2], math.degrees(math.atan2(spawn[3], spawn[5])))]
for k, v in enumerate(views):
    p = [float(x) for x in v.split(',')] + [0]; yaw, pitch = math.radians(p[3]), math.radians(p[4])
    cam.location = (p[0], p[2], p[1]); d = Vector((math.sin(yaw) * math.cos(pitch), math.cos(yaw) * math.cos(pitch), -math.sin(pitch))); cam.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
    scene.render.image_settings.file_format = 'PNG'; scene.render.filepath = tmp + '/%d.png' % k
    bpy.ops.render.render(write_still=True)
    shots.append(Image.open(tmp + '/%d.png' % k).convert('RGB'))
cols = 1 if len(shots) == 1 else 2
sheet = Image.new('RGB', (W * cols, H * ((len(shots) + cols - 1) // cols)))
for k, s in enumerate(shots): sheet.paste(s, (k % cols * W, k // cols * H))
sheet.save(out, quality=88)
print('drawn', len(shots))

"""Ryzgar low-poly karakter üreticisi (Blender 5.x, arka planda çalışır).

Mevcut 52 kemikli iskeleti (yedek FBX) aynen kullanır, yalnızca mesh + atlas üretir;
böylece Humanoid Avatar ve animasyonlar değişmeden çalışır.

blender -b -P build_ryzgar.py -- <kaynak_iskelet.fbx> <cikti_klasoru>
"""
import bpy, bmesh, sys, math, os
from mathutils import Vector, Matrix, Quaternion

SRC, OUT = sys.argv[sys.argv.index('--') + 1:][:2]
os.makedirs(OUT, exist_ok=True)
HEIGHT = 1.594          # Berfyn ile aynı model yüksekliği

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=SRC)
scene = bpy.context.scene
rig = next(o for o in scene.objects if o.type == 'ARMATURE')
for o in [o for o in scene.objects if o.type == 'MESH']:
    bpy.data.objects.remove(o, do_unlink=True)
for m in list(bpy.data.meshes):
    bpy.data.meshes.remove(m)
for m in list(bpy.data.materials):
    bpy.data.materials.remove(m)
BONE = {b.name: (rig.matrix_world @ b.head_local, rig.matrix_world @ b.tail_local) for b in rig.data.bones}


def lin(c):
    return tuple(((v / 255) / 12.92 if v / 255 <= 0.04045 else (((v / 255) + 0.055) / 1.055) ** 2.4) for v in c) + (1.0,)


# ---------------------------------------------------------------- materyaller
MATS = {}


def mat(name, rgb, rgb2=None, kind='noise', scale=60.0):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    bsdf = nt.nodes['Principled BSDF']
    bsdf.inputs['Roughness'].default_value = 0.85
    if rgb2 is None:
        bsdf.inputs['Base Color'].default_value = lin(rgb)
    else:
        geo = nt.nodes.new('ShaderNodeNewGeometry')
        ramp = nt.nodes.new('ShaderNodeValToRGB')
        ramp.color_ramp.elements[0].color = lin(rgb)
        ramp.color_ramp.elements[1].color = lin(rgb2)
        if kind == 'weave':       # puşi / sarık dokuması
            mp = nt.nodes.new('ShaderNodeMapping')
            mp.inputs['Rotation'].default_value = (0.5, 0.35, 0.75)
            nt.links.new(geo.outputs['Position'], mp.inputs['Vector'])
            tex = nt.nodes.new('ShaderNodeTexChecker')
            tex.inputs['Scale'].default_value = scale
            tex.inputs['Color1'].default_value = (1, 1, 1, 1)
            tex.inputs['Color2'].default_value = (0, 0, 0, 1)
            nt.links.new(mp.outputs['Vector'], tex.inputs['Vector'])
            noise = nt.nodes.new('ShaderNodeTexNoise')
            noise.inputs['Scale'].default_value = 18.0
            nt.links.new(geo.outputs['Position'], noise.inputs['Vector'])
            mix = nt.nodes.new('ShaderNodeMath')
            mix.operation = 'MULTIPLY_ADD'
            mix.inputs[1].default_value = 0.42
            nt.links.new(tex.outputs['Fac'], mix.inputs[0])
            sub = nt.nodes.new('ShaderNodeMath')
            sub.operation = 'MULTIPLY_ADD'
            sub.inputs[1].default_value = 2.2
            sub.inputs[2].default_value = -0.82
            nt.links.new(noise.outputs['Fac'], sub.inputs[0])
            nt.links.new(sub.outputs[0], mix.inputs[2])
            nt.links.new(mix.outputs[0], ramp.inputs['Fac'])
        else:
            tex = nt.nodes.new('ShaderNodeTexNoise')
            tex.inputs['Scale'].default_value = scale
            tex.inputs['Detail'].default_value = 3.0
            nt.links.new(geo.outputs['Position'], tex.inputs['Vector'])
            ramp.color_ramp.elements[0].position = 0.38
            ramp.color_ramp.elements[1].position = 0.62
            nt.links.new(tex.outputs['Fac'], ramp.inputs['Fac'])
        nt.links.new(ramp.outputs['Color'], bsdf.inputs['Base Color'])
    MATS[name] = m
    return m


mat('skin', (232, 170, 128), (238, 178, 136), scale=14)
mat('lip', (168, 96, 82))
mat('hair', (30, 24, 22), (46, 36, 31), scale=90)
mat('white', (238, 232, 224))
mat('iris', (84, 46, 24))
mat('pupil', (12, 8, 8))
mat('shirt', (106, 80, 60), (118, 90, 68), scale=45)
mat('cuff', (152, 122, 94), (166, 136, 106), scale=60)
mat('pants', (100, 78, 62), (110, 87, 70), scale=25)
mat('turban', (36, 32, 34), (206, 200, 194), kind='weave', scale=54)
mat('turban_dark', (30, 26, 28), (112, 106, 104), kind='weave', scale=54)
mat('scarf', (96, 92, 92), (236, 232, 226), kind='weave', scale=78)
mat('sash', (86, 32, 30), (150, 58, 48), kind='weave', scale=48)
mat('strap', (50, 46, 32), (62, 57, 40), scale=80)
mat('pouch', (68, 58, 40), (78, 67, 47), scale=50)
mat('boot', (94, 66, 46), (112, 80, 56), scale=35)
mat('sole', (38, 30, 26))
mat('lace', (34, 27, 24))
mat('metal', (110, 100, 84))
mat('red', (208, 36, 36))
mat('green', (30, 140, 60))
mat('sun', (246, 196, 30))
mat('flagwhite', (244, 244, 240))

PARTS = []


# ---------------------------------------------------------------- yardımcılar
def obj_from(name, verts, faces, m, weight, smooth=False):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(v) for v in verts], [], faces)
    me.materials.append(MATS[m])
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    for p in me.polygons:
        p.use_smooth = smooth
    o = bpy.data.objects.new(name, me)
    scene.collection.objects.link(o)
    groups = {}
    for v in me.vertices:
        w = weight(v.co) if callable(weight) else {weight: 1.0}
        w = dict(sorted(((k, x) for k, x in w.items() if x > 0.001), key=lambda kv: -kv[1])[:4])
        total = sum(w.values())
        for k, x in w.items():
            if k not in groups:
                groups[k] = o.vertex_groups.new(name=k)
            groups[k].add([v.index], x / total, 'REPLACE')
    PARTS.append(o)
    return o


def loft(name, rings, m, weight, seg=12, smooth=False, cap0=True, cap1=True, jitter=0.0, power=1.0):
    """rings: [(merkez, u_ekseni, v_ekseni)] — eliptik kesitleri birbirine bağlar."""
    verts, faces = [], []
    for i, (c, u, v) in enumerate(rings):
        for k in range(seg):
            a = 2 * math.pi * (k + 0.5 * 0) / seg
            ca, sa = math.cos(a), math.sin(a)
            ca = math.copysign(abs(ca) ** power, ca)
            sa = math.copysign(abs(sa) ** power, sa)
            j = 1.0 + jitter * math.sin(i * 12.9898 + k * 78.233)
            verts.append(Vector(c) + Vector(u) * ca * j + Vector(v) * sa * j)
    for i in range(len(rings) - 1):
        for k in range(seg):
            a, b = i * seg + k, i * seg + (k + 1) % seg
            faces.append((a, b, b + seg, a + seg))
    if cap0:
        faces.append(tuple(range(seg))[::-1])
    if cap1:
        faces.append(tuple((len(rings) - 1) * seg + k for k in range(seg)))
    return obj_from(name, verts, faces, m, weight, smooth)


def zrings(prof):
    """prof: (z, cx, cy, rx, ry)"""
    return [((cx, cy, z), (rx, 0, 0), (0, ry, 0)) for z, cx, cy, rx, ry in prof]


def ellipsoid(name, c, r, m, weight, seg=12, rings=8, smooth=True, rot=None, keep=None):
    c = Vector(c)
    R = rot or Matrix.Identity(3)
    verts, faces = [c + R @ Vector((0, 0, -r[2]))], []
    for i in range(1, rings):
        t = -math.pi / 2 + math.pi * i / rings
        for k in range(seg):
            a = 2 * math.pi * k / seg
            verts.append(c + R @ Vector((r[0] * math.cos(t) * math.cos(a), r[1] * math.cos(t) * math.sin(a), r[2] * math.sin(t))))
    verts.append(c + R @ Vector((0, 0, r[2])))
    for k in range(seg):
        faces.append((0, 1 + (k + 1) % seg, 1 + k))
    for i in range(rings - 2):
        for k in range(seg):
            a, b = 1 + i * seg + k, 1 + i * seg + (k + 1) % seg
            faces.append((a, b, b + seg, a + seg))
    last = 1 + (rings - 2) * seg
    for k in range(seg):
        faces.append((last + k, last + (k + 1) % seg, len(verts) - 1))
    if keep:
        faces = [f for f in faces if keep(sum((verts[i] for i in f), Vector()) / len(f))]
        used = sorted({i for f in faces for i in f})
        idx = {o: n for n, o in enumerate(used)}
        verts = [verts[i] for i in used]
        faces = [tuple(idx[i] for i in f) for f in faces]
    return obj_from(name, verts, faces, m, weight, smooth)


def tube(name, path, radii, m, weight, seg=8, smooth=False, flat=1.0, caps=True, up=None):
    """path boyunca tüp; flat: ikinci eksendeki basıklık."""
    pts = [Vector(p) for p in path]
    rings = []
    prev_u = None
    for i, p in enumerate(pts):
        d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
        if up is not None:
            u = d.cross(Vector(up)).normalized()
        elif prev_u is None:
            u = d.orthogonal().normalized()
        else:
            u = (prev_u - d * prev_u.dot(d)).normalized()
        prev_u = u
        v = d.cross(u).normalized()
        r = radii[i] if isinstance(radii, (list, tuple)) else radii
        rings.append((p, u * r, v * r * flat))
    return loft(name, rings, m, weight, seg=seg, smooth=smooth, cap0=caps, cap1=caps)


def box(name, c, size, m, weight, rot=None, bevel=0.0, taper=1.0):
    c = Vector(c)
    R = rot or Matrix.Identity(3)
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co = Vector((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2]))
        if v.co.z < 0:
            v.co.x *= taper
    if bevel:
        bmesh.ops.bevel(bm, geom=bm.edges[:], offset=bevel, segments=1, affect='EDGES')
    bm.verts.index_update()
    verts = [c + R @ v.co for v in bm.verts]
    faces = [tuple(v.index for v in f.verts) for f in bm.faces]
    bm.free()
    return obj_from(name, verts, faces, m, weight)


def ramp(t, a, b):
    t = min(1.0, max(0.0, (t - a) / (b - a)))
    return t * t * (3 - 2 * t)


def chain(value, stops):
    """stops: [(kemik, geçiş_merkezi_başlangıcı, yarı_genişlik)] artan eksen boyunca."""
    w, rest = {}, 1.0
    for i in range(1, len(stops)):
        t = ramp(value, stops[i][1] - stops[i][2], stops[i][1] + stops[i][2])
        w[stops[i - 1][0]] = w.get(stops[i - 1][0], 0) + rest * (1 - t)
        rest *= t
    w[stops[-1][0]] = w.get(stops[-1][0], 0) + rest
    return w


def torso_w(co):
    w = chain(co.z, [('Hips', 0, 0), ('Spine', 0.76, 0.05), ('Chest', 0.87, 0.05), ('UpperChest', 0.96, 0.05)])
    side = ramp(abs(co.x), 0.13, 0.24) * ramp(co.z, 0.94, 1.02)
    if side:
        w = {k: v * (1 - 0.6 * side) for k, v in w.items()}
        w[('Left' if co.x > 0 else 'Right') + 'Shoulder'] = 0.6 * side
    return w


def pelvis_w(co):
    s = 'Left' if co.x > 0 else 'Right'
    leg = ramp(abs(co.x), 0.015, 0.13) * (1 - ramp(co.z, 0.52, 0.70)) * 0.85
    w = chain(co.z, [('Hips', 0, 0), ('Spine', 0.80, 0.05)])
    w = {k: v * (1 - leg) for k, v in w.items()}
    w[s + 'UpperLeg'] = leg
    return w


def arm_w(s):
    def f(co):
        x = abs(co.x)
        w = chain(x, [(s + 'Shoulder', 0, 0), (s + 'UpperArm', 0.215, 0.04), (s + 'LowerArm', 0.38, 0.035), (s + 'Hand', 0.565, 0.018)])
        chest = 1 - ramp(x, 0.14, 0.23)
        if chest:
            w = {k: v * (1 - chest) for k, v in w.items()}
            w['UpperChest'] = chest
        return w
    return f


def leg_w(s):
    def f(co):
        w = chain(co.z, [(s + 'LowerLeg', 0, 0), (s + 'UpperLeg', 0.363, 0.06)])
        hip = ramp(co.z, 0.54, 0.68)
        if hip:
            w = {k: v * (1 - hip) for k, v in w.items()}
            w['Hips'] = hip
        return w
    return f


# ---------------------------------------------------------------- gövde
loft('torso', zrings([
    (0.745, 0, -0.018, 0.155, 0.105), (0.83, 0, -0.020, 0.148, 0.100), (0.90, 0, -0.028, 0.163, 0.110),
    (0.98, 0, -0.028, 0.188, 0.112), (1.035, 0, -0.022, 0.180, 0.100), (1.075, 0, -0.018, 0.115, 0.080),
    (1.10, 0, -0.018, 0.060, 0.058)]), 'shirt', torso_w, seg=16, jitter=0.012, power=0.85)
tube('neck', [(0, -0.022, 1.06), (0, -0.028, 1.19)], 0.052, 'skin', lambda co: chain(co.z, [('UpperChest', 0, 0), ('Neck', 1.07, 0.03), ('Head', 1.15, 0.03)]), seg=10, smooth=True)
# gömlek V yakası
for sx in (-1, 1):
    tube('placket', [(sx * 0.055, -0.118, 1.05), (sx * 0.006, -0.140, 0.93)], 0.011, 'cuff', torso_w, seg=4, flat=0.5)
tube('placket_mid', [(0, -0.141, 0.93), (0, -0.124, 0.86)], 0.007, 'strap', torso_w, seg=4)

# ---------------------------------------------------------------- kollar ve eller
for s, sg in (('Left', 1), ('Right', -1)):
    A = arm_w(s)

    def xr(prof, sg=sg):
        return [((sg * x, cy, cz), (0, r, 0), (0, 0, r * 0.98)) for x, cy, cz, r in prof]

    loft(s + 'sleeve', xr([(0.13, -0.022, 0.975, 0.072), (0.21, -0.004, 0.972, 0.078), (0.29, 0.010, 0.974, 0.064),
                           (0.355, 0.012, 0.976, 0.058), (0.40, 0.012, 0.980, 0.057), (0.425, 0.012, 0.983, 0.055)]),
         'shirt', A, seg=12, jitter=0.02)
    loft(s + 'cuff', xr([(0.385, 0.012, 0.979, 0.058), (0.395, 0.012, 0.980, 0.068), (0.43, 0.012, 0.983, 0.067),
                         (0.445, 0.012, 0.985, 0.052)]), 'cuff', A, seg=12, jitter=0.025)
    loft(s + 'forearm', xr([(0.42, 0.012, 0.982, 0.046), (0.46, 0.012, 0.986, 0.047), (0.52, 0.013, 0.992, 0.037),
                            (0.57, 0.014, 0.998, 0.029)]), 'skin', A, seg=10, smooth=True)
    H = s + 'Hand'
    hand_w = lambda co, H=H, s=s: chain(abs(co.x), [(s + 'LowerArm', 0, 0), (H, 0.565, 0.015)])
    loft(s + 'palm', [((sg * x, cy, z), (0, ry, 0), (0, 0, rz)) for x, cy, z, ry, rz in [
        (0.555, 0.014, 0.998, 0.030, 0.026), (0.588, 0.030, 1.000, 0.058, 0.027), (0.628, 0.050, 1.003, 0.078, 0.024),
        (0.660, 0.060, 1.002, 0.076, 0.018)]], 'skin', hand_w, seg=12, smooth=True, power=0.8)
    for finger in ('Index', 'Middle', 'Ring', 'Pinky', 'Thumb'):
        names = [f'{s}Hand{finger}{i}' for i in (1, 2, 3)]
        p = [BONE[n][0] for n in names] + [BONE[names[2]][1]]
        d = (p[1] - p[0]).normalized()
        j1, j2 = (p[1] - p[0]).length, (p[1] - p[0]).length + (p[2] - p[1]).length
        r = {'Thumb': 0.023, 'Index': 0.0195, 'Middle': 0.020, 'Ring': 0.019, 'Pinky': 0.0165}[finger]

        def fw(co, names=names, p0=p[0], d=d, j1=j1, j2=j2, H=H):
            t = (co - p0).dot(d)
            return chain(t, [(H, 0, 0), (names[0], 0.0, 0.010), (names[1], j1, 0.008), (names[2], j2, 0.008)])

        path = [p[0] - d * 0.022, p[0], p[0].lerp(p[1], 0.75), p[1], p[1].lerp(p[2], 0.25), p[1].lerp(p[2], 0.75),
                p[2], p[2].lerp(p[3], 0.25), p[2].lerp(p[3], 0.75), p[3]]
        rad = [r * k for k in (1.05, 1.05, 0.93, 0.95, 0.93, 0.89, 0.92, 0.88, 0.82, 0.50)]
        tube(s + finger, path, rad, 'skin', fw, seg=8, smooth=True)

# Kürdistan bayrağı arması (karakterin sağ kolu)
fw_ = arm_w('Right')
fx = -0.292
flag_c = Vector((fx, 0.008, 1.043))
for i, m in enumerate(('red', 'flagwhite', 'green')):
    # T-pozda "yukarı" omuz yönüdür (+X), kol aşağı inince kırmızı şerit üstte kalır
    box('flag' + m, flag_c + Vector(((1 - i) * 0.031, 0, 0)), (0.031, 0.112, 0.012), m, fw_)
ellipsoid('flagsun', flag_c + Vector((0, 0, 0.0075)), (0.018, 0.018, 0.003), 'sun', fw_, seg=12, rings=4, smooth=False)

# ---------------------------------------------------------------- kuşak, keseler, askılar
for i, (z, rx, ry) in enumerate(((0.762, 0.178, 0.127), (0.797, 0.172, 0.122), (0.832, 0.166, 0.118))):
    loft(f'sash{i}', zrings([(z - 0.022, 0, -0.018, rx - 0.014, ry - 0.012), (z - 0.008, 0, -0.018, rx, ry),
                             (z + 0.010, 0, -0.018, rx - 0.002, ry - 0.002), (z + 0.022, 0, -0.018, rx - 0.016, ry - 0.014)]),
         'sash', torso_w, seg=20, jitter=0.02, power=0.85)
ellipsoid('knot', (0.105, -0.130, 0.785), (0.042, 0.026, 0.040), 'sash', 'Hips', seg=8, rings=5, smooth=False)
tube('sashtail', [(0.105, -0.136, 0.785), (0.130, -0.155, 0.71), (0.150, -0.156, 0.62)], [0.030, 0.036, 0.040], 'sash',
     pelvis_w, seg=8, flat=0.35, up=(0, 1, 0))
for k in range(4):
    x = 0.122 + k * 0.019
    tube('fringe', [(x, -0.156, 0.625), (x + 0.006, -0.156, 0.585)], [0.007, 0.004], 'sash', pelvis_w, seg=4)
for sg in (-1, 1):
    R = Matrix.Rotation(sg * 0.35, 3, 'Z')
    box('pouch', (sg * 0.188, -0.070, 0.755), (0.075, 0.060, 0.105), 'pouch', 'Hips', rot=R, bevel=0.012)
    box('flap', (sg * 0.190, -0.075, 0.800), (0.082, 0.068, 0.030), 'strap', 'Hips', rot=R, bevel=0.007)
    # ön askılar
    tube('harness', [(sg * 0.108, 0.035, 1.090), (sg * 0.112, -0.060, 1.085), (sg * 0.108, -0.128, 1.02),
                     (sg * 0.102, -0.146, 0.94), (sg * 0.098, -0.134, 0.855)], 0.019, 'strap', torso_w, seg=8, flat=0.35, up=(1, 0, 0))
    box('buckle', (sg * 0.104, -0.156, 0.955), (0.042, 0.012, 0.030), 'metal', torso_w, bevel=0.004)
    box('loop', (sg * 0.101, -0.149, 0.895), (0.050, 0.014, 0.016), 'lace', torso_w)
    # sırt çaprazı
    tube('backstrap', [(sg * 0.108, 0.035, 1.090), (sg * 0.090, 0.090, 1.045), (sg * 0.020, 0.100 + 0.004 * sg, 0.965),
                       (-sg * 0.065, 0.094 + 0.003 * sg, 0.895), (-sg * 0.105, 0.085, 0.850)], 0.015, 'strap', torso_w, seg=8, flat=0.35, up=(0, 1, 0))
box('backring', (0, 0.112, 0.954), (0.030, 0.012, 0.030), 'metal', torso_w, bevel=0.005)
tube('crossstrap', [(-0.115, -0.128, 1.03), (-0.045, -0.147, 0.95), (0.045, -0.142, 0.885), (0.115, -0.122, 0.85)], 0.011, 'lace',
     torso_w, seg=6, flat=0.4, up=(0, 1, 0))

# ---------------------------------------------------------------- şalvar
loft('pelvis', zrings([
    (0.500, 0, -0.024, 0.050, 0.045), (0.55, 0, -0.024, 0.140, 0.088), (0.62, 0, -0.022, 0.186, 0.110),
    (0.70, 0, -0.020, 0.180, 0.114), (0.755, 0, -0.018, 0.164, 0.110)]), 'pants', pelvis_w, seg=16, jitter=0.02, power=0.85)
for s, sg in (('Left', 1), ('Right', -1)):
    loft(s + 'leg', zrings([
        (0.215, sg * 0.165, -0.026, 0.060, 0.062), (0.245, sg * 0.165, -0.026, 0.082, 0.084),
        (0.300, sg * 0.162, -0.026, 0.103, 0.108), (0.365, sg * 0.152, -0.026, 0.105, 0.114),
        (0.440, sg * 0.138, -0.026, 0.106, 0.112), (0.520, sg * 0.118, -0.026, 0.108, 0.108),
        (0.600, sg * 0.098, -0.024, 0.096, 0.108), (0.680, sg * 0.080, -0.022, 0.082, 0.100)]),
        'pants', leg_w(s), seg=14, jitter=0.055, power=0.9)
    loft(s + 'cuffp', zrings([(0.200, sg * 0.165, -0.027, 0.056, 0.060), (0.215, sg * 0.165, -0.027, 0.067, 0.070),
                              (0.235, sg * 0.165, -0.027, 0.062, 0.065)]), 'pants', s + 'LowerLeg', seg=12)
    tube(s + 'ankle', [(sg * 0.165, -0.028, 0.140), (sg * 0.165, -0.028, 0.225)], 0.045, 'skin', s + 'LowerLeg', seg=10, smooth=True)

    # -------------------------------------------------------- botlar
    def boot_w(co, s=s):
        if co.z > 0.095:
            return chain(co.z, [(s + 'Foot', 0, 0), (s + 'LowerLeg', 0.115, 0.02)])
        return chain(-co.y, [(s + 'Foot', 0, 0), (s + 'Toes', 0.150, 0.025)])

    x = sg * 0.165
    loft(s + 'shaft', zrings([(0.060, x, -0.035, 0.064, 0.078), (0.110, x, -0.030, 0.057, 0.064),
                              (0.170, x, -0.028, 0.064, 0.069), (0.188, x, -0.028, 0.067, 0.072)]), 'boot', boot_w, seg=12)
    loft(s + 'collar', zrings([(0.175, x, -0.028, 0.069, 0.074), (0.192, x, -0.028, 0.068, 0.073)]), 'lace', s + 'LowerLeg', seg=12)
    # ayak: arkadan öne kesitler (z tabanı 0.022)
    loft(s + 'foot', [((x, y, 0.022 + h / 2), (rx, 0, 0), (0, 0, h / 2)) for y, rx, h in [
        (0.058, 0.046, 0.070), (0.030, 0.064, 0.098), (-0.050, 0.067, 0.104), (-0.115, 0.066, 0.078),
        (-0.175, 0.070, 0.070), (-0.225, 0.064, 0.058), (-0.245, 0.042, 0.036)]], 'boot', boot_w, seg=12, power=0.75)
    loft(s + 'sole', [((x, y, 0.015), (rx, 0, 0), (0, 0, 0.015)) for y, rx in [
        (0.064, 0.044), (0.040, 0.070), (-0.050, 0.069), (-0.110, 0.071), (-0.180, 0.076), (-0.230, 0.068), (-0.255, 0.040)]],
        'sole', boot_w, seg=12, power=0.55)
    for k, (y, z) in enumerate(((-0.096, 0.158), (-0.098, 0.130), (-0.112, 0.112), (-0.138, 0.098), (-0.165, 0.091))):
        for d in (-1, 1):
            tube(s + 'lace', [(x - 0.030 * d, y, z - 0.010), (x + 0.030 * d, y - 0.004, z + 0.010)], 0.0045, 'lace',
                 boot_w, seg=4)

# ---------------------------------------------------------------- baş
HC = Vector((0, -0.028, 1.265))
ellipsoid('head', HC, (0.116, 0.110, 0.128), 'skin', 'Head', seg=18, rings=12)
for sg in (-1, 1):
    ellipsoid('ear', (sg * 0.117, -0.015, 1.262), (0.020, 0.030, 0.042), 'skin', 'Head', seg=10, rings=6)
    ex = sg * 0.043
    ellipsoid('eyew', (ex, -0.128, 1.282), (0.028, 0.010, 0.022), 'white', 'Head', seg=12, rings=6)
    ellipsoid('iris', (ex - sg * 0.003, -0.137, 1.280), (0.0155, 0.004, 0.0165), 'iris', 'Head', seg=12, rings=6)
    ellipsoid('pupil', (ex - sg * 0.003, -0.1405, 1.280), (0.0085, 0.0025, 0.0095), 'pupil', 'Head', seg=10, rings=4)
    ellipsoid('glint', (ex + 0.003, -0.1432, 1.287), (0.0035, 0.0015, 0.0035), 'white', 'Head', seg=6, rings=4)
    tube('lid', [(ex - sg * 0.027, -0.131, 1.294), (ex, -0.140, 1.303), (ex + sg * 0.027, -0.129, 1.294)], 0.0026, 'hair', 'Head', seg=5)
    tube('brow', [(sg * 0.015, -0.141, 1.327), (sg * 0.047, -0.143, 1.335), (sg * 0.080, -0.122, 1.324)],
         [0.0085, 0.0105, 0.0060], 'hair', 'Head', seg=6, flat=0.7)
    tube('moustache', [(0, -0.147, 1.213), (sg * 0.028, -0.146, 1.211), (sg * 0.056, -0.128, 1.193)],
         [0.0120, 0.0125, 0.0040], 'hair', 'Head', seg=8, smooth=True)
    tube('sideburn', [(sg * 0.103, -0.052, 1.345), (sg * 0.108, -0.054, 1.265), (sg * 0.100, -0.060, 1.225)],
         [0.016, 0.020, 0.026], 'hair', 'Head', seg=8, flat=0.6)
tube('nose', [(0, -0.130, 1.295), (0, -0.150, 1.255), (0, -0.156, 1.237), (0, -0.135, 1.229)],
     [0.010, 0.015, 0.020, 0.010], 'skin', 'Head', seg=10, smooth=True)
tube('mouth', [(-0.030, -0.138, 1.198), (0, -0.145, 1.185), (0.030, -0.138, 1.198)], 0.0050, 'lip', 'Head', seg=6)


def beard_keep(c):
    if c.y > -0.008:
        return False
    x = abs(c.x)
    top = 1.182 + 0.082 * ramp(x, 0.032, 0.090)
    return c.z < top


ellipsoid('beard', HC + Vector((0, -0.006, -0.008)), (0.126, 0.121, 0.134), 'hair', 'Head', seg=32, rings=26, keep=beard_keep, smooth=False)
ellipsoid('chin', (0, -0.104, 1.160), (0.056, 0.036, 0.036), 'hair', 'Head', seg=10, rings=6, smooth=False)
# ense saçı
ellipsoid('hair_back', HC + Vector((0, 0.006, 0.006)), (0.124, 0.116, 0.132), 'hair', 'Head', seg=18, rings=12,
          keep=lambda c: (c.y > -0.005 and c.z > 1.19) or (c.y > -0.07 and abs(c.x) > 0.085 and c.z > 1.30))

# ---------------------------------------------------------------- sarık
TC = Vector((0, -0.020, 1.430))
ellipsoid('turban_core', TC + Vector((0, 0, 0.012)), (0.142, 0.148, 0.140), 'turban_dark', 'Head', seg=18, rings=10, smooth=False)


def wrap(z, rx, ry, tilt_y, tilt_x, thick, phase, m='turban'):
    R = Matrix.Rotation(tilt_y, 3, 'Y') @ Matrix.Rotation(tilt_x, 3, 'X')
    n = 24
    path = [Vector((TC.x, TC.y, z)) + R @ Vector((rx * math.cos(2 * math.pi * i / n + phase), ry * math.sin(2 * math.pi * i / n + phase), 0))
            for i in range(n + 1)]
    tube('wrap', path, [thick * (0.85 + 0.15 * math.sin(3 * 2 * math.pi * i / n)) for i in range(n + 1)], m, 'Head', seg=8, caps=False)


wrap(1.372, 0.122, 0.132, 0.05, 0.05, 0.037, 0.0)
wrap(1.412, 0.134, 0.140, 0.24, 0.05, 0.035, 1.3, 'turban_dark')
wrap(1.452, 0.130, 0.137, -0.22, -0.03, 0.035, 2.2)
wrap(1.495, 0.108, 0.116, 0.26, 0.05, 0.034, 3.7, 'turban_dark')
wrap(1.530, 0.075, 0.082, -0.16, 0.00, 0.030, 4.8)

# ---------------------------------------------------------------- puşi
def scarf_w(co):
    return chain(co.z, [('UpperChest', 0, 0), ('Neck', 1.13, 0.04)])


def scarf_roll(z, rx, ry, cy, dip, thick, phase):
    n = 22
    path = []
    for i in range(n + 1):
        a = 2 * math.pi * i / n + phase
        front = max(0.0, -math.sin(a)) ** 3
        path.append((rx * math.cos(a), cy + ry * math.sin(a), z - dip * front))
    tube('scarf', path, [thick * (0.9 + 0.1 * math.sin(5 * 2 * math.pi * i / n)) for i in range(n + 1)], 'scarf', scarf_w, seg=8, caps=False)


scarf_roll(1.112, 0.078, 0.085, -0.022, 0.020, 0.028, 0.0)
scarf_roll(1.076, 0.104, 0.100, -0.018, 0.038, 0.032, 1.7)
# ön üçgen
tri_top = [(-0.110, -0.100, 1.085), (-0.055, -0.140, 1.070), (0, -0.150, 1.065), (0.055, -0.140, 1.070), (0.110, -0.100, 1.085)]
tri_mid = [(-0.062, -0.138, 1.010), (-0.032, -0.166, 1.000), (0, -0.174, 0.995), (0.032, -0.166, 1.000), (0.062, -0.138, 1.010)]
tri_low = [(-0.012, -0.160, 0.945), (-0.006, -0.165, 0.940), (0.002, -0.168, 0.932), (0.008, -0.165, 0.940), (0.014, -0.160, 0.945)]
tv = [Vector(p) for p in tri_top + tri_mid + tri_low]
tf = [(r * 5 + k, r * 5 + k + 1, (r + 1) * 5 + k + 1, (r + 1) * 5 + k) for r in range(2) for k in range(4)]
obj_from('drape', tv + [v + Vector((0, 0.018, 0)) for v in tv],
         tf + [tuple(i + 15 for i in f)[::-1] for f in tf]
         + [(a, a + 15, b + 15, b) for a, b in ((0, 1), (1, 2), (2, 3), (3, 4), (4, 9), (9, 14), (14, 13), (13, 12), (12, 11), (11, 10), (10, 5), (5, 0))],
         'scarf', torso_w)
# arkada düşen kısım
bv = [Vector(p) for p in [(-0.105, 0.072, 1.105), (0, 0.098, 1.100), (0.105, 0.072, 1.105),
                          (-0.075, 0.108, 1.045), (0, 0.122, 1.030), (0.075, 0.108, 1.045),
                          (-0.010, 0.105, 0.990), (0, 0.110, 0.978), (0.010, 0.105, 0.990)]]
bf = [(r * 3 + k, r * 3 + k + 1, (r + 1) * 3 + k + 1, (r + 1) * 3 + k) for r in range(2) for k in range(2)]
obj_from('drape_back', bv + [v + Vector((0, -0.022, 0)) for v in bv],
         bf + [tuple(i + 9 for i in f)[::-1] for f in bf]
         + [(a, a + 9, b + 9, b) for a, b in ((0, 1), (1, 2), (2, 5), (5, 8), (8, 7), (7, 6), (6, 3), (3, 0))],
         'scarf', torso_w)

# ---------------------------------------------------------------- birleştir
for o in scene.objects:
    o.select_set(o in PARTS)
bpy.context.view_layer.objects.active = PARTS[0]
bpy.ops.object.join()
body = bpy.context.view_layer.objects.active
body.name, body.data.name = 'BazdeHero', 'BazdeHero_Mesh'   # Unity fileID'leri isimden gelir
body.data.transform(body.matrix_world)
body.matrix_world = Matrix.Identity(4)

# tam boy: en üst = HEIGHT, taban = 0
zs = [v.co.z for v in body.data.vertices]
top, low = max(zs), min(zs)
for v in body.data.vertices:
    if v.co.z > 1.34:
        v.co.z = 1.34 + (v.co.z - 1.34) * (HEIGHT - 1.34) / (top - 1.34)
    elif v.co.z < 0.001:
        v.co.z = 0.0
body.parent = rig
body.modifiers.new('Armature', 'ARMATURE').object = rig

# ---------------------------------------------------------------- UV + bake
me = body.data
while me.uv_layers:
    me.uv_layers.remove(me.uv_layers[0])
me.uv_layers.new(name='UVMap')
bpy.context.view_layer.objects.active = body
bpy.ops.object.mode_set(mode='EDIT')
bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.smart_project(angle_limit=math.radians(62), island_margin=0.003)
bpy.ops.object.mode_set(mode='OBJECT')

scene.render.engine = 'CYCLES'
scene.cycles.samples = 48
world = bpy.data.worlds.new('w')
scene.world = world
world.light_settings.distance = 0.12
SIZE = 1024


def bake(kind, name):
    img = bpy.data.images.new(name, SIZE, SIZE, alpha=False)
    for m in me.materials:
        nt = m.node_tree
        n = nt.nodes.get('BAKE') or nt.nodes.new('ShaderNodeTexImage')
        n.name = 'BAKE'
        n.image = img
        nt.nodes.active = n
    for o in scene.objects:
        o.select_set(o == body)
    if kind == 'DIFFUSE':
        bpy.ops.object.bake(type='DIFFUSE', pass_filter={'COLOR'}, margin=8)
    else:
        bpy.ops.object.bake(type='AO', margin=8)
    return img


albedo = bake('DIFFUSE', 'albedo')
ao = bake('AO', 'ao')

import numpy as np
a = np.array(albedo.pixels[:], dtype=np.float32).reshape(SIZE, SIZE, 4)
o_ = np.array(ao.pixels[:], dtype=np.float32).reshape(SIZE, SIZE, 4)


def save(arr, filename):
    img = bpy.data.images.new(filename, SIZE, SIZE, alpha=False)
    img.pixels = arr.ravel()
    img.filepath_raw = os.path.join(OUT, filename)
    img.file_format = 'PNG'
    img.save()
    return img


save(a, 'BazdeHero_Albedo.png')
mobile = a.copy()
mobile[..., :3] *= 0.55 + 0.45 * o_[..., :3]     # hafif gölge dokuya işlenir
final = save(mobile, 'BazdeHero_Albedo_Mobile.png')
save(o_, 'BazdeHero_AO.png')
flat = np.ones((SIZE, SIZE, 4), dtype=np.float32)
flat[..., 0] = flat[..., 1] = 0.5
save(flat, 'BazdeHero_Normal.png')

# tek materyal
single = bpy.data.materials.new('BazdeHero_Mat')
single.use_nodes = True
t = single.node_tree.nodes.new('ShaderNodeTexImage')
t.image = final
single.node_tree.links.new(t.outputs['Color'], single.node_tree.nodes['Principled BSDF'].inputs['Base Color'])
single.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = 0.78
me.materials.clear()
me.materials.append(single)
for p in me.polygons:
    p.material_index = 0

me.calc_loop_triangles()
co = [v.co for v in me.vertices]
print('STATS tris', len(me.loop_triangles), 'verts', len(me.vertices), 'bones', len(rig.data.bones),
      'height', round(max(c.z for c in co) - min(c.z for c in co), 4),
      'unweighted', sum(1 for v in me.vertices if not v.groups))
used = {body.vertex_groups[g.group].name for v in me.vertices for g in v.groups}
print('STATS bones_without_weights', sorted(set(BONE) - used))

bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, 'ryzgar.blend'))
for o in scene.objects:
    o.select_set(o in (body, rig))
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, 'BazdeHero_Mobile_Humanoid.fbx'), use_selection=True,
                         object_types={'ARMATURE', 'MESH'}, add_leaf_bones=False, bake_anim=False,
                         mesh_smooth_type='FACE', apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', path_mode='STRIP')
print('STATS done')

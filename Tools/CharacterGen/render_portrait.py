"""Karakter seçim portresi (şeffaf arka plan).

blender -b <ryzgar.blend> -P render_portrait.py -- <cikti.png> <genislik> <yukseklik>
"""
import bpy, sys, math
from mathutils import Vector, Matrix

OUT, W, H = sys.argv[sys.argv.index('--') + 1:][:3]
scene = bpy.context.scene
rig = next(o for o in scene.objects if o.type == 'ARMATURE')
for bone, deg in (('LeftUpperArm', 68), ('RightUpperArm', -68)):
    p = rig.pose.bones[bone]
    m = rig.matrix_world @ p.matrix
    head = m.translation.copy()
    R = Matrix.Translation(head) @ Matrix.Rotation(math.radians(deg), 4, 'Y') @ Matrix.Translation(-head)
    p.matrix = rig.matrix_world.inverted() @ R @ m
    bpy.context.view_layer.update()

scene.render.engine = 'CYCLES'
scene.cycles.samples = 64
scene.render.film_transparent = True
scene.view_settings.view_transform = 'Standard'
world = scene.world
world.use_nodes = True
bg = world.node_tree.nodes['Background']
bg.inputs['Color'].default_value = (0.8, 0.82, 0.9, 1)
bg.inputs['Strength'].default_value = 0.55
for d, power in (((-0.5, -1.0, 0.7), 2.6), ((1.0, 0.3, 0.4), 1.4)):
    light = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN'))
    light.data.energy = power
    light.rotation_euler = Vector(d).to_track_quat('Z', 'Y').to_euler()
    scene.collection.objects.link(light)
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
scene.collection.objects.link(cam)
scene.camera = cam
cam.data.lens = 85
d = Vector((-0.28, -1.0, 0.10)).normalized()
cam.location = Vector((0, 0, 0.80)) + d * 4.2
cam.rotation_euler = d.to_track_quat('Z', 'Y').to_euler()
scene.render.resolution_x, scene.render.resolution_y = int(W), int(H)
scene.render.filepath = OUT
bpy.ops.render.render(write_still=True)

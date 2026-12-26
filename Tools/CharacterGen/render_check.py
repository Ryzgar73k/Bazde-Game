"""ryzgar.blend için ön/arka/yan (kollar aşağıda), parmak ve çömelme render'ları.

blender -b <ryzgar.blend> -P render_check.py -- <cikti_klasoru>
"""
import bpy, sys, math, os
from mathutils import Vector, Matrix

OUT = sys.argv[sys.argv.index('--') + 1]
scene = bpy.context.scene
rig = next(o for o in scene.objects if o.type == 'ARMATURE')
scene.render.engine = 'BLENDER_WORKBENCH'
sh = scene.display.shading
sh.light, sh.color_type = 'STUDIO', 'TEXTURE'
scene.view_settings.view_transform = 'Standard'
scene.render.film_transparent = False
scene.world = scene.world or bpy.data.worlds.new('w')
scene.world.color = (1, 1, 1)
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
scene.collection.objects.link(cam)
scene.camera = cam
cam.data.type = 'ORTHO'


def shot(name, target, direction, size, res=(768, 768)):
    d = Vector(direction).normalized()
    cam.location = Vector(target) + d * 4
    cam.rotation_euler = d.to_track_quat('Z', 'Y').to_euler()
    cam.data.ortho_scale = size
    scene.render.resolution_x, scene.render.resolution_y = res
    scene.render.filepath = os.path.join(OUT, name)
    bpy.ops.render.render(write_still=True)


def reset():
    for p in rig.pose.bones:
        p.matrix_basis = Matrix.Identity(4)
    bpy.context.view_layer.update()


def turn(bone, axis, deg):
    """Kemiği dünya ekseni etrafında, kendi başlangıç noktasından döndürür."""
    p = rig.pose.bones[bone]
    W = rig.matrix_world
    m = W @ p.matrix
    head = m.translation.copy()
    R = Matrix.Translation(head) @ Matrix.Rotation(math.radians(deg), 4, Vector(axis)) @ Matrix.Translation(-head)
    p.matrix = W.inverted() @ R @ m
    bpy.context.view_layer.update()


def arms_down():
    reset()
    turn('LeftUpperArm', (0, 1, 0), 76)
    turn('RightUpperArm', (0, 1, 0), -76)


arms_down()
for name, d in (('front', (0, -1, 0)), ('back', (0, 1, 0)), ('side', (-1, 0, 0))):
    shot(name, (0, 0, 0.80), d, 1.78)
shot('face', (0, 0, 1.33), (-0.35, -1, 0.05), 0.62)

reset()
shot('tpose', (0, 0, 0.80), (0, -1, 0), 1.72)
for f in ('Index', 'Middle', 'Ring', 'Pinky'):
    for i in (1, 2, 3):
        turn(f'LeftHand{f}{i}', (0, 1, 0), 55)
for i, a in ((1, 25), (2, 30), (3, 30)):
    turn(f'LeftHandThumb{i}', (0, 1, 0), a)
shot('fist', (0.66, 0.04, 0.97), (0.15, -1, 0.55), 0.36)
reset()
shot('hand_open', (0.66, 0.04, 1.0), (0, 0, 1), 0.36)

# zıplama/çömelme pozu: ağırlıkların bozulup bozulmadığını görmek için
reset()
turn('LeftUpperLeg', (1, 0, 0), -80)
turn('LeftLowerLeg', (1, 0, 0), 95)
turn('RightUpperLeg', (1, 0, 0), 35)
turn('RightLowerLeg', (1, 0, 0), 60)
turn('Spine', (1, 0, 0), 12)
turn('LeftUpperArm', (0, 1, 0), -40)
turn('RightUpperArm', (0, 1, 0), -50)
turn('RightUpperArm', (1, 0, 0), -50)
turn('RightLowerArm', (0, 0, 1), 70)
shot('action', (0, 0, 0.80), (-0.7, -1, 0.15), 1.9)

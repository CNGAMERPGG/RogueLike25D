import bpy
import math
import os
import random
from mathutils import Vector

random.seed(8031)
ROOT = r"C:\Demo\RogueLike25D\Assets\Art\CraterArena001\Blender"
BLEND_PATH = os.path.join(ROOT, "CraterArena001_Concept_Map.blend")
FBX_PATH = os.path.join(ROOT, "CraterArena001_Concept_Map.fbx")
PREVIEW_PATH = os.path.join(ROOT, "CraterArena001_ConceptPreview.png")

for obj in list(bpy.data.objects):
    bpy.data.objects.remove(obj, do_unlink=True)

def material(name, color, roughness=0.9):
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1.0)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get('Principled BSDF')
    if bsdf:
        bsdf.inputs['Base Color'].default_value = (*color, 1.0)
        bsdf.inputs['Roughness'].default_value = roughness
    return mat

GROUND = material('Concept Ground', (0.52, 0.32, 0.20))
GROUND_LIGHT = material('Concept Ground Light', (0.76, 0.56, 0.36))
CLIFF_FACE = material('Concept Cliff Face', (0.32, 0.12, 0.065))
ROCK = material('Concept Rock', (0.24, 0.20, 0.18))
ROCK_LIGHT = material('Concept Rock Light', (0.48, 0.39, 0.31))
BARK = material('Concept Dead Bark', (0.14, 0.055, 0.025))
BARK_LIGHT = material('Concept Bark Light', (0.48, 0.21, 0.095))
GRASS = material('Concept Dry Grass', (0.72, 0.48, 0.18))
CRACK = material('Concept Crack', (0.06, 0.025, 0.018))
METEOR = material('Concept Meteor', (0.16, 0.14, 0.13))

def assign(obj, mat):
    if obj.data and hasattr(obj.data, 'materials'):
        obj.data.materials.append(mat)
    return obj

def cube(name, loc, dims, mat, bevel=0.0):
    bpy.ops.mesh.primitive_cube_add(location=loc)
    obj = bpy.context.object
    obj.name = name
    obj.dimensions = dims
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    assign(obj, mat)
    if bevel:
        mod = obj.modifiers.new('Soft chipped edges', 'BEVEL')
        mod.width = bevel
        mod.segments = 1
    return obj

def rock(name, loc, scale, mat=ROCK):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=1.0, location=loc)
    obj = bpy.context.object
    obj.name = name
    obj.scale = scale
    obj.rotation_euler = (random.uniform(-0.2, 0.2), random.uniform(0, 6.28), random.uniform(-0.2, 0.2))
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    assign(obj, mat)
    return obj

def cylinder_between(name, a, b, radius, mat, vertices=7):
    a, b = Vector(a), Vector(b)
    delta = b - a
    mid = (a + b) * 0.5
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=delta.length, location=mid)
    obj = bpy.context.object
    obj.name = name
    obj.rotation_mode = 'QUATERNION'
    obj.rotation_quaternion = Vector((0, 0, 1)).rotation_difference(delta.normalized())
    assign(obj, mat)
    return obj

def grass_cluster(name, x, z, count=7, scale=1.0):
    root = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(root)
    for i in range(count):
        ang = random.uniform(-0.8, 0.8)
        h = random.uniform(0.65, 1.45) * scale
        base = (x + random.uniform(-0.38, 0.38) * scale, 0.15, z + random.uniform(-0.32, 0.32) * scale)
        tip = (base[0] + math.sin(ang) * 0.30 * scale, base[1] + h, base[2] + math.cos(ang) * 0.15 * scale)
        blade = cylinder_between(name + ' blade', base, tip, 0.045 * scale, GRASS, 5)
        blade.parent = root
    return root

def stump(name, loc, scale=1.0):
    bpy.ops.mesh.primitive_cylinder_add(vertices=9, radius=0.52 * scale, depth=0.9 * scale, location=(loc[0], 0.45 * scale, loc[1]))
    obj = bpy.context.object
    obj.name = name
    obj.rotation_euler = (random.uniform(-0.10, 0.10), random.uniform(0, 6.28), random.uniform(-0.10, 0.10))
    assign(obj, BARK_LIGHT)
    bpy.ops.mesh.primitive_torus_add(major_radius=0.28 * scale, minor_radius=0.035 * scale, major_segments=9, minor_segments=5, location=(loc[0], 0.91 * scale, loc[1]))
    ring = bpy.context.object
    ring.name = name + ' growth ring'
    assign(ring, CRACK)
    return obj

def dead_tree(name, x, z, scale=1.0, lean=0.0):
    base = (x, 0.2, z)
    trunk_top = (x + lean, 4.0 * scale, z + 0.15 * scale)
    cylinder_between(name + ' trunk', base, trunk_top, 0.24 * scale, BARK_LIGHT, 7)
    for i, (side, height, length) in enumerate(((-1, 2.7, 2.2), (1, 3.2, 2.5), (-1, 3.7, 1.7))):
        start = (x + lean * (height / 4.0), height * scale, z + 0.1 * scale)
        end = (start[0] + side * length * scale, (height + 0.85) * scale, z + random.uniform(-0.3, 0.3))
        cylinder_between(name + ' branch ' + str(i), start, end, 0.11 * scale, BARK, 6)
        cylinder_between(name + ' twig ' + str(i), end, (end[0] + side * 0.7 * scale, end[1] + 0.55 * scale, end[2]), 0.05 * scale, BARK, 5)

def crack(name, start, end):
    curve = bpy.data.curves.new(name, 'CURVE')
    curve.dimensions = '3D'
    curve.bevel_depth = 0.035
    curve.bevel_resolution = 0
    spline = curve.splines.new('POLY')
    spline.points.add(3)
    a, b = Vector(start), Vector(end)
    for i, p in enumerate(spline.points):
        t = i / 3.0
        p.co = (a.x + (b.x-a.x)*t + random.uniform(-0.4,0.4), 0.18, a.z + (b.z-a.z)*t + random.uniform(-0.4,0.4), 1)
    obj = bpy.data.objects.new(name, curve)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(CRACK)

cube('Ground playable floor', (0, -0.35, 0), (18.5, 0.7, 14.0), GROUND_LIGHT, 0.18)
for i in range(13):
    tile = cube('Ground color patch %02d' % i, (random.uniform(-7.4, 7.4), 0.035, random.uniform(-5.3, 5.3)), (random.uniform(2.4, 4.4), 0.08, random.uniform(1.7, 2.8)), GROUND, 0.08)
    tile.rotation_euler[2] = random.uniform(-0.18, 0.18)

for z, prefix in ((8.5, 'North'), (-8.5, 'South')):
    for i, x in enumerate((-8.0, -3.0, 2.0, 7.0)):
        width = random.uniform(4.4, 5.6)
        cube(prefix + ' cliff top %02d' % i, (x, 0.15, z), (width, 0.8, 3.0), GROUND_LIGHT, 0.16)
        cube(prefix + ' cliff face %02d' % i, (x, -1.35, z + (0.95 if z > 0 else -0.95)), (width + 0.15, 2.8, 1.25), CLIFF_FACE, 0.12)
for x, prefix in ((-11.0, 'West'), (11.0, 'East')):
    for i, z in enumerate((-5.3, -1.0, 3.3, 6.7)):
        depth = random.uniform(3.4, 4.5)
        cube(prefix + ' cliff top %02d' % i, (x, 0.15, z), (2.8, 0.8, depth), GROUND_LIGHT, 0.16)
        cube(prefix + ' cliff face %02d' % i, (x + (0.95 if x > 0 else -0.95), -1.35, z), (1.25, 2.8, depth + 0.15), CLIFF_FACE, 0.12)

for i, p in enumerate(((-8.9, 7.2), (-5.7, 7.6), (5.2, 7.6), (8.3, 6.7), (-9.1, -5.8), (-7.4, -7.1), (7.0, -6.8), (9.1, -4.8), (-9.3, 1.8), (9.3, 2.5))):
    rock('Perimeter boulder %02d' % i, (p[0], random.uniform(0.5, 1.0), p[1]), (random.uniform(0.7, 1.35), random.uniform(0.55, 1.25), random.uniform(0.6, 1.2)), ROCK_LIGHT if i % 3 == 0 else ROCK)
dead_tree('Dead tree left', -8.0, 6.4, 1.3, -0.7)
dead_tree('Dead tree right', 8.4, 6.1, 1.0, 0.5)
dead_tree('Dead tree lower left', -7.3, -6.0, 0.9, 0.5)
for i, p in enumerate(((-6.8, -5.3), (-4.8, -6.1), (5.4, -6.2), (7.4, -5.5), (-9.1, -2.7), (9.1, -1.5))):
    stump('Broken stump %02d' % i, p, random.uniform(0.8, 1.2))
for i, p in enumerate(((-7.4, 5.3), (-3.9, 6.5), (4.1, 6.5), (7.0, 4.9), (-8.0, -4.2), (6.6, -4.4), (8.0, 1.0), (-8.6, 1.4))):
    grass_cluster('Dry grass cluster %02d' % i, p[0], p[1], random.randint(6, 10), random.uniform(0.8, 1.25))
for i in range(12):
    crack('Ground crack %02d' % i, (random.uniform(-7.8, 7.8), 0.0, random.uniform(-5.5, 5.5)), (random.uniform(-7.8, 7.8), 0.0, random.uniform(-5.5, 5.5)))

rock('Meteor boulder', (0, 1.75, 8.1), (2.2, 2.6, 1.25), METEOR)
bpy.ops.mesh.primitive_torus_add(major_radius=0.62, minor_radius=0.18, major_segments=12, minor_segments=6, location=(0, 3.05, 7.1), rotation=(math.radians(68), 0, 0))
hole = bpy.context.object
hole.name = 'Meteor impact hole'
assign(hole, CRACK)

bpy.ops.object.camera_add(location=(0, 25, -23))
camera = bpy.context.object
camera.name = 'Concept orthographic camera'
camera.data.type = 'ORTHO'
camera.data.ortho_scale = 27.5
camera.rotation_euler = (Vector((0, 0, 0)) - camera.location).to_track_quat('-Z', 'Y').to_euler()
bpy.context.scene.camera = camera
bpy.ops.object.light_add(type='AREA', location=(-8, 17, -10))
key = bpy.context.object
key.name = 'Concept soft key'
key.data.energy = 1300
key.data.shape = 'DISK'
key.data.size = 10
bpy.ops.object.light_add(type='AREA', location=(9, 12, 8))
fill = bpy.context.object
fill.name = 'Concept cool fill'
fill.data.energy = 650
fill.data.size = 12
fill.data.color = (0.45, 0.52, 0.65)
bpy.ops.object.light_add(type='SUN', location=(0, 18, 0))
sun = bpy.context.object
sun.name = 'Concept sun light'
sun.data.energy = 3.2
sun.data.angle = math.radians(18)
sun.rotation_euler = (math.radians(32), math.radians(-28), math.radians(-24))

scene = bpy.context.scene
scene.render.engine = 'BLENDER_EEVEE'
scene.render.resolution_x = 1690
scene.render.resolution_y = 945
scene.render.resolution_percentage = 60
scene.render.image_settings.file_format = 'PNG'
scene.render.filepath = PREVIEW_PATH
scene.world.color = (0.13, 0.11, 0.10)
scene.view_settings.exposure = 1.15
scene.render.film_transparent = False
bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
bpy.ops.export_scene.fbx(filepath=FBX_PATH, use_selection=False, object_types={'MESH'}, apply_unit_scale=True, bake_space_transform=False)
bpy.ops.render.render(write_still=True)
print('CONCEPT_MAP_READY', len(bpy.data.objects), BLEND_PATH, FBX_PATH, PREVIEW_PATH)

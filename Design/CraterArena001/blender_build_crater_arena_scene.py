"""Build the editable CRATER ARENA 001 Blender scene.

Run with Blender 5.x:
  blender.exe --background --python blender_build_crater_arena_scene.py

The resulting .blend contains an irregular 24m crater floor, real 3D edge
thickness, reusable asset prototypes, scene instances, a gameplay camera and
lighting. The file is authored in Blender Z-Up and exports Unity-friendly
OBJ/FBX source files through Blender's import/export settings.
"""

import bpy
import math
import os
import random
from mathutils import Vector

random.seed(42001)
SCRIPT_DIR = os.path.abspath(os.path.dirname(__file__))
PROJECT_ROOT = os.path.abspath(os.path.join(SCRIPT_DIR, "../.."))
SOURCE_ROOT = os.path.join(PROJECT_ROOT, "Assets/Art/CraterArena001/Source")
BLENDER_ROOT = os.path.join(PROJECT_ROOT, "Assets/Art/CraterArena001/Blender")
os.makedirs(BLENDER_ROOT, exist_ok=True)


def clear_scene():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    for collection in list(bpy.data.collections):
        if collection.name != "Collection":
            bpy.data.collections.remove(collection)


def collection(name):
    coll = bpy.data.collections.get(name)
    if not coll:
        coll = bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(coll)
    return coll


def material(name, color, texture_name=None, roughness=0.94):
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    links = mat.node_tree.links
    for node in list(nodes):
        if node.name not in {"Principled BSDF", "Material Output"}:
            nodes.remove(node)
    bsdf = nodes.get("Principled BSDF") or nodes.new("ShaderNodeBsdfPrincipled")
    if not nodes.get("Material Output"):
        output = nodes.new("ShaderNodeOutputMaterial")
        links.new(bsdf.outputs["BSDF"], output.inputs["Surface"])
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Roughness"].default_value = roughness
    if "Specular IOR Level" in bsdf.inputs:
        bsdf.inputs["Specular IOR Level"].default_value = 0.12
    if texture_name:
        path = os.path.join(SOURCE_ROOT, texture_name)
        if os.path.exists(path):
            image = bpy.data.images.load(path, check_existing=True)
            image.name = texture_name
            tex = nodes.new("ShaderNodeTexImage")
            tex.name = texture_name
            tex.image = image
            tex.interpolation = "Linear"
            texcoord = nodes.new("ShaderNodeTexCoord")
            texcoord.name = name + " Generated Coordinates"
            links.new(texcoord.outputs["Generated"], tex.inputs["Vector"])
            mix = nodes.new("ShaderNodeMixRGB")
            mix.name = name + " Hand Painted Color Mix"
            mix.blend_type = "MULTIPLY"
            mix.inputs[0].default_value = 0.22
            mix.inputs[1].default_value = (*color, 1.0)
            links.new(tex.outputs["Color"], mix.inputs[2])
            links.new(mix.outputs["Color"], bsdf.inputs["Base Color"])
    return mat


def mesh_object(name, vertices, faces, mat, coll):
    mesh = bpy.data.meshes.new(name + "_Mesh")
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    coll.objects.link(obj)
    if mat:
        obj.data.materials.append(mat)
    return obj


def irregular_prism(name, radius_x, radius_y, height, sides, mat, seed, coll):
    rnd = random.Random(seed)
    verts = []
    faces = []
    top = []
    bottom = []
    for i in range(sides):
        a = i / sides * math.tau
        jitter = 0.94 + rnd.random() * 0.06
        top.append(len(verts))
        verts.append((math.cos(a) * radius_x * jitter, math.sin(a) * radius_y * jitter, 0.0))
        bottom.append(len(verts))
        verts.append((math.cos(a) * radius_x * jitter, math.sin(a) * radius_y * jitter, -height))
    top_center = len(verts)
    verts.append((0.0, 0.0, 0.0))
    bottom_center = len(verts)
    verts.append((0.0, 0.0, -height))
    for i in range(sides):
        n = (i + 1) % sides
        faces.extend([(top_center, top[i], top[n]), (bottom_center, bottom[n], bottom[i])])
        faces.extend([(top[i], bottom[i], bottom[n]), (top[i], bottom[n], top[n])])
    return mesh_object(name, verts, faces, mat, coll)


def rock(name, width, height, depth, sides, seed, mat, coll):
    rnd = random.Random(seed)
    verts = []
    faces = []
    rings = []
    for ring in range(3):
        y = 0.0 if ring == 0 else height * (0.48 if ring == 1 else 1.0)
        ring_indices = []
        for i in range(sides):
            a = i / sides * math.tau
            jitter = 0.76 + rnd.random() * 0.36
            scale = 1.0 if ring == 0 else 0.87 if ring == 1 else 0.58 + rnd.random() * 0.20
            ring_indices.append(len(verts))
            verts.append((math.cos(a) * width * jitter * scale, math.sin(a) * depth * jitter * scale, y))
        rings.append(ring_indices)
    top_center = len(verts)
    verts.append((0.0, 0.0, height * 1.04))
    bottom_center = len(verts)
    verts.append((0.0, 0.0, -0.03))
    for i in range(sides):
        n = (i + 1) % sides
        faces.append((bottom_center, rings[0][n], rings[0][i]))
        for r in range(2):
            faces.extend([(rings[r][i], rings[r + 1][i], rings[r + 1][n]), (rings[r][i], rings[r + 1][n], rings[r][n])])
        faces.append((top_center, rings[2][i], rings[2][n]))
    return mesh_object(name, verts, faces, mat, coll)


def stump(name, radius, height, sides, seed, mat, coll):
    rnd = random.Random(seed)
    verts = []
    faces = []
    bottom = []
    top = []
    for i in range(sides):
        a = i / sides * math.tau
        r = radius * (0.86 + rnd.random() * 0.22)
        bottom.append(len(verts))
        verts.append((math.cos(a) * r, math.sin(a) * r, 0.0))
    for i in range(sides):
        a = i / sides * math.tau
        r = radius * (0.72 + rnd.random() * 0.25)
        top.append(len(verts))
        verts.append((math.cos(a) * r, math.sin(a) * r, height * (0.80 + rnd.random() * 0.24)))
    top_center = len(verts)
    verts.append((0.0, 0.0, height))
    bottom_center = len(verts)
    verts.append((0.0, 0.0, 0.0))
    for i in range(sides):
        n = (i + 1) % sides
        faces.extend([(bottom_center, bottom[n], bottom[i]), (bottom[i], top[i], top[n]), (bottom[i], top[n], bottom[n]), (top_center, top[i], top[n])])
    return mesh_object(name, verts, faces, mat, coll)


def root(name, mat, coll):
    points = [Vector((-1.5, 0.0, 0.12)), Vector((-0.6, 0.12, 0.22)), Vector((0.35, -0.05, 0.16)), Vector((1.25, 0.12, 0.08))]
    sides = 6
    verts = []
    faces = []
    rings = []
    for p, point in enumerate(points):
        tangent = (points[min(p + 1, len(points) - 1)] - points[max(0, p - 1)]).normalized()
        side = Vector((-tangent.y, tangent.x, 0.0)).normalized()
        radius = 0.28 - 0.20 * (p / (len(points) - 1))
        indices = []
        for i in range(sides):
            a = i / sides * math.tau
            indices.append(len(verts))
            verts.append(tuple(point + Vector((0, 0, math.cos(a))) * radius + side * math.sin(a) * radius))
        rings.append(indices)
    for p in range(len(rings) - 1):
        for i in range(sides):
            n = (i + 1) % sides
            faces.extend([(rings[p][i], rings[p + 1][i], rings[p + 1][n]), (rings[p][i], rings[p + 1][n], rings[p][n])])
    return mesh_object(name, verts, faces, mat, coll)


def grass(name, mat, coll, seed):
    rnd = random.Random(seed)
    verts = []
    faces = []
    for i in range(6):
        a = i / 6 * math.tau
        x = math.cos(a) * rnd.random() * 0.22
        y = math.sin(a) * rnd.random() * 0.22
        width = 0.08 + rnd.random() * 0.08
        height = 0.65 + rnd.random() * 0.60
        side = Vector((-math.sin(a), math.cos(a), 0.0)) * width
        base = Vector((x, y, 0.0))
        mid = base + Vector((math.cos(a) * 0.08, math.sin(a) * 0.08, height * 0.48))
        tip = base + Vector((math.cos(a) * 0.17, math.sin(a) * 0.17, height))
        start = len(verts)
        verts.extend([tuple(base - side), tuple(mid - side * 0.35), tuple(tip), tuple(mid + side * 0.35), tuple(base + side)])
        faces.extend([(start, start + 1, start + 2), (start + 2, start + 3, start + 4), (start + 4, start + 3, start + 2), (start + 2, start + 1, start)])
    return mesh_object(name, verts, faces, mat, coll)


def append_lobe(verts, faces, center, scale, sides, seed):
    rnd = random.Random(seed)
    start = len(verts)
    rings = 3
    for ring in range(rings):
        v = ring / (rings - 1)
        y = -1.0 + 2.0 * v
        radius = math.sqrt(max(0.0, 1.0 - y * y))
        for i in range(sides):
            a = i / sides * math.tau
            jitter = 0.87 + rnd.random() * 0.22
            verts.append((center[0] + math.cos(a) * radius * scale[0] * jitter, center[1] + math.sin(a) * radius * scale[1] * jitter, center[2] + y * scale[2] * 0.5))
    for ring in range(rings - 1):
        for i in range(sides):
            n = (i + 1) % sides
            a = start + ring * sides + i
            b = start + ring * sides + n
            c = start + (ring + 1) * sides + i
            d = start + (ring + 1) * sides + n
            faces.extend([(a, c, d), (a, d, b)])


def bush(name, mat, coll):
    verts = []
    faces = []
    append_lobe(verts, faces, (-0.42, 0.0, 0.45), (0.58, 0.55, 0.58), 8, 901)
    append_lobe(verts, faces, (0.25, 0.08, 0.52), (0.72, 0.62, 0.70), 8, 902)
    append_lobe(verts, faces, (0.72, -0.18, 0.33), (0.45, 0.42, 0.43), 8, 903)
    return mesh_object(name, verts, faces, mat, coll)


def patch(name, width, depth, mat, coll, seed):
    rnd = random.Random(seed)
    sides = 9
    verts = []
    faces = []
    for i in range(sides):
        a = i / sides * math.tau
        radius = 0.72 + rnd.random() * 0.40
        verts.append((math.cos(a) * width * radius, math.sin(a) * depth * radius, 0.0))
    verts.append((0.0, 0.0, 0.0))
    center = len(verts) - 1
    for i in range(sides):
        faces.append((center, i, (i + 1) % sides))
    return mesh_object(name, verts, faces, mat, coll)


def crack(name, mat, coll):
    points = [(-1.2, 0.0, 0.0), (-0.55, 0.13, 0.0), (-0.1, -0.1, 0.0), (0.52, 0.17, 0.0), (1.25, -0.02, 0.0)]
    verts = []
    faces = []
    for i in range(len(points) - 1):
        a = Vector(points[i])
        b = Vector(points[i + 1])
        direction = (b - a).normalized()
        side = Vector((-direction.y, direction.x, 0.0)) * 0.025
        start = len(verts)
        verts.extend([tuple(a - side), tuple(a + side), tuple(b + side), tuple(b - side)])
        faces.append((start, start + 1, start + 2))
        faces.append((start, start + 2, start + 3))
    return mesh_object(name, verts, faces, mat, coll)


def link_duplicate(source, name, location, rotation=(0.0, 0.0, 0.0), scale=(1.0, 1.0, 1.0), coll=None):
    obj = source.copy()
    obj.data = source.data
    obj.name = name
    obj.location = location
    obj.rotation_euler = rotation
    obj.scale = scale
    obj.hide_render = False
    obj.hide_viewport = False
    (coll or source.users_collection[0]).objects.link(obj)
    return obj


def look_at(obj, target):
    obj.rotation_euler = (Vector(target) - obj.location).to_track_quat("-Z", "Y").to_euler()


def main():
    clear_scene()
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0
    scene.render.engine = "BLENDER_EEVEE"
    scene.render.resolution_x = 1280
    scene.render.resolution_y = 720
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.film_transparent = False
    scene.render.filepath = os.path.join(BLENDER_ROOT, "CraterArena001_BlenderPreview.png")
    try:
        scene.render.use_freestyle = True
        freestyle = scene.view_layers[0].freestyle_settings
        linestyle = freestyle.linesets[0].linestyle
        linestyle.color = (0.075, 0.045, 0.03, 1.0)
        linestyle.thickness = 0.78
    except Exception:
        pass
    scene.world.color = (0.16, 0.14, 0.12)
    scene.view_settings.exposure = 0.0
    if hasattr(scene.view_settings, "look"):
        try:
            scene.view_settings.look = "AgX - Medium High Contrast"
        except Exception:
            pass
    if scene.world and scene.world.use_nodes:
        background = scene.world.node_tree.nodes.get("Background")
        if background:
            background.inputs["Color"].default_value = (0.13, 0.12, 0.10, 1.0)
            background.inputs["Strength"].default_value = 0.55

    render_coll = collection("GEO_RENDER")
    collision_coll = collection("GEO_COLLISION")
    asset_coll = collection("ASSET_LIBRARY")
    detail_coll = collection("GROUND_BLOCKS")
    root_coll = collection("ROOTS_AND_DEADWOOD")
    props_coll = collection("PROPS")

    mats = {
        "ground": material("Crater_Ground", (0.58, 0.55, 0.47), "CraterGround_HandPainted.png"),
        "light": material("Crater_Ground_Light", (0.66, 0.60, 0.50), None),
        "dark": material("Crater_Ground_Dark", (0.34, 0.27, 0.20), None),
        "stain": material("Crater_Mud_Stain", (0.20, 0.11, 0.06), None),
        "rock": material("Crater_Rock", (0.30, 0.31, 0.29), "CraterRock_HandPainted.png"),
        "rock_light": material("Crater_Rock_Light", (0.43, 0.42, 0.37), "CraterRock_HandPainted.png"),
        "bark": material("Crater_Bark", (0.25, 0.20, 0.15), "CraterBark_HandPainted.png"),
        "grass": material("Crater_Grass", (0.36, 0.39, 0.25), "CraterGrass_HandPainted.png"),
        "bush": material("Crater_Bush", (0.30, 0.34, 0.25), "CraterGrass_HandPainted.png"),
        "ink": material("Crater_Ink", (0.08, 0.055, 0.04), None, 1.0),
    }

    ground = irregular_prism("CraterGround_24m", 12.0, 12.0, 0.62, 16, mats["ground"], 4201, render_coll)
    ground.location.z = 0.0
    ground["asset_role"] = "terrain_floor"
    ground["dimensions_m"] = "24 x 24 x 0.62"

    prototypes = {}
    prototypes["rock_a"] = rock("CraterRock_A_PROTO", 1.35, 1.20, 1.10, 7, 4202, mats["rock"], asset_coll)
    prototypes["rock_b"] = rock("CraterRock_B_PROTO", 1.75, 1.45, 1.30, 8, 4203, mats["rock_light"], asset_coll)
    prototypes["rock_c"] = rock("CraterRock_C_PROTO", 2.20, 1.85, 1.60, 9, 4204, mats["rock"], asset_coll)
    prototypes["rock_d"] = rock("CraterRock_D_PROTO", 2.90, 2.15, 1.90, 10, 4205, mats["rock_light"], asset_coll)
    prototypes["stump"] = stump("CraterStump_PROTO", 1.0, 1.15, 9, 4206, mats["bark"], asset_coll)
    prototypes["root"] = root("CraterRoot_PROTO", mats["bark"], asset_coll)
    prototypes["grass"] = grass("CraterGrassTuft_PROTO", mats["grass"], asset_coll, 4208)
    prototypes["bush"] = bush("CraterBush_PROTO", mats["bush"], asset_coll)
    for proto in prototypes.values():
        proto.hide_render = True
        proto.hide_viewport = True
        proto["reusable_asset"] = True

    patch_positions = [(-5.6, 5.0, 2.2, 1.5, "light"), (-1.5, 6.1, 2.1, 1.2, "dark"), (3.2, 4.8, 1.8, 1.4, "light"), (-7.0, 1.2, 1.7, 1.2, "dark"), (5.9, 1.2, 1.7, 1.0, "light"), (-4.6, -4.0, 2.0, 1.5, "light"), (1.4, -5.7, 2.2, 1.2, "dark"), (6.1, -4.4, 1.8, 1.4, "light"), (0.2, 2.5, 2.4, 1.7, "dark")]
    patch_proto = patch("GroundBlock_PROTO", 1.0, 0.8, mats["light"], asset_coll, 4210)
    patch_proto.hide_render = True
    patch_proto.hide_viewport = True
    for i, (x, y, width, depth, mat_key) in enumerate(patch_positions):
        p = link_duplicate(patch_proto, f"Ground color block {i + 1:02d}", (x, y, 0.018), (0, 0, math.radians(i * 37)), (width, depth, 1), detail_coll)
        p.data.materials.clear()
        p.data.materials.append(mats[mat_key])
    stain_proto = patch("MudStain_PROTO", 1.0, 0.7, mats["stain"], asset_coll, 4212)
    stain_proto.hide_render = True
    stain_proto.hide_viewport = True
    for i in range(8):
        s = link_duplicate(stain_proto, f"Mud stain {i + 1:02d}", (-8.0 + (i * 2.15) % 15.0, -8.5 + (i * 3.17) % 15.0, 0.035), (0, 0, math.radians(i * 29)), (0.8 + (i % 3) * 0.3, 0.55 + (i % 2) * 0.3, 1), detail_coll)

    crack_proto = crack("CraterCrack_PROTO", mats["ink"], asset_coll)
    crack_proto.hide_render = True
    crack_proto.hide_viewport = True
    for i in range(7):
        c = link_duplicate(crack_proto, f"Hand painted crack {i + 1:02d}", (-7.2 + i * 2.35, -1.7 + math.sin(i * 1.7) * 4.2, 0.045), (0, 0, math.radians(-24 + i * 31)), (0.75 + (i % 3) * 0.22,) * 3, detail_coll)

    perimeter = [(-10.1, 9.4), (-5.5, 10.7), (0.7, 10.5), (7.0, 10.4), (10.3, 7.2), (10.2, 1.7), (10.6, -5.0), (6.2, -10.4), (0.5, -10.6), (-5.2, -10.3), (-10.6, -7.0), (-10.4, -1.1)]
    rock_sources = [prototypes["rock_a"], prototypes["rock_b"], prototypes["rock_c"], prototypes["rock_d"]]
    for i, (x, y) in enumerate(perimeter):
        link_duplicate(rock_sources[i % 4], f"Perimeter rock {i + 1:02d}", (x, y, 0.0), (0, 0, math.radians(21 * i)), (0.72 + (i % 4) * 0.15,) * 3, props_coll)
    middle_rocks = [(-6.2, 3.8), (5.0, 4.3), (-5.6, -3.0), (6.2, -2.4)]
    for i, (x, y) in enumerate(middle_rocks):
        link_duplicate(prototypes["rock_a" if i % 2 == 0 else "rock_b"], f"Middle rock {i + 1:02d}", (x, y, 0.0), (0, 0, math.radians(33 * i)), (0.72, 0.72, 0.72), props_coll)
    stump_positions = [(-9.0, 5.7), (8.4, 5.4), (-7.7, -8.4), (8.2, -8.4)]
    for i, (x, y) in enumerate(stump_positions):
        link_duplicate(prototypes["stump"], f"Broken stump {i + 1:02d}", (x, y, 0.0), (0, 0, math.radians(i * 77)), (0.82 + i * 0.08,) * 3, root_coll)
    root_positions = [(-8.1, 7.8), (8.0, 7.8), (-8.5, -5.2), (7.4, -6.2)]
    for i, (x, y) in enumerate(root_positions):
        link_duplicate(prototypes["root"], f"Exposed root {i + 1:02d}", (x, y, 0.0), (0, 0, math.radians(i * 91)), (0.95, 0.95, 0.95), root_coll)
    for i in range(24):
        angle = i * 2.399963
        radius = 7.4 + (i % 5) * 0.7
        link_duplicate(prototypes["grass"], f"Dry grass {i + 1:02d}", (math.cos(angle) * radius, math.sin(angle) * radius, 0.0), (0, 0, angle), (0.75 + (i % 4) * 0.13,) * 3, props_coll)
    bush_positions = [(-9.0, 1.6), (9.1, -1.6), (-3.3, 9.1), (3.2, -9.0), (8.7, 8.7)]
    for i, (x, y) in enumerate(bush_positions):
        link_duplicate(prototypes["bush"], f"Dry thorn bush {i + 1:02d}", (x, y, 0.0), (0, 0, math.radians(i * 48)), (0.8 + (i % 2) * 0.18,) * 3, props_coll)

    # A simple collision collection mirrors the floor and large blocker silhouettes.
    collision_ground = ground.copy()
    collision_ground.data = ground.data.copy()
    collision_ground.name = "COL_CraterGround_24m"
    collision_coll.objects.link(collision_ground)
    collision_ground.hide_render = True
    collision_ground.hide_viewport = True
    for source, label in [(prototypes["rock_c"], "COL_RockBlocker"), (prototypes["stump"], "COL_StumpBlocker")]:
        collider = source.copy()
        collider.data = source.data.copy()
        collider.name = label
        collision_coll.objects.link(collider)
        collider.hide_render = True
        collider.hide_viewport = True

    # Lighting and a fixed gameplay-style preview camera.
    sun_data = bpy.data.lights.new("Warm overcast key", type="SUN")
    sun_data.energy = 1.5
    sun_data.angle = math.radians(18.0)
    sun = bpy.data.objects.new("Warm overcast key", sun_data)
    render_coll.objects.link(sun)
    sun.location = (-6.0, -8.0, 16.0)
    look_at(sun, (0.0, 0.0, 0.0))

    fill_data = bpy.data.lights.new("Cool ambient fill", type="AREA")
    fill_data.energy = 600
    fill_data.size = 12.0
    fill = bpy.data.objects.new("Cool ambient fill", fill_data)
    render_coll.objects.link(fill)
    fill.location = (8.0, 6.0, 10.0)
    look_at(fill, (0.0, 0.0, 0.0))

    camera_data = bpy.data.cameras.new("Crater Arena Camera")
    camera = bpy.data.objects.new("Crater Arena Camera", camera_data)
    render_coll.objects.link(camera)
    camera.location = (0.0, -17.0, 16.0)
    camera_data.type = "ORTHO"
    camera_data.ortho_scale = 28.0
    look_at(camera, (0.0, 0.0, 0.0))
    scene.camera = camera

    scene["arena_id"] = "CRATER ARENA 001"
    scene["arena_size_m"] = "24 x 24"
    scene["art_standard"] = "Hand-painted comic, varied dark-brown outlines, irregular checkerboard ground blocks, real 3D props"
    scene["scope"] = "Environment, placeholder player, fixed camera, collision source meshes"

    # Export the visible render meshes for Unity or other DCC tools.
    bpy.ops.object.select_all(action="DESELECT")
    for obj in scene.objects:
        if obj.type == "MESH" and not obj.hide_render and obj.name not in {"CraterGround_24m"}:
            obj.select_set(True)
    ground.select_set(True)
    bpy.context.view_layer.objects.active = ground
    fbx_path = os.path.join(BLENDER_ROOT, "CraterArena001_Map.fbx")
    try:
        bpy.ops.export_scene.fbx(filepath=fbx_path, use_selection=True, apply_unit_scale=True, axis_forward="-Z", axis_up="Y", bake_space_transform=False)
    except Exception as exc:
        print("FBX export warning:", exc)

    # Save the editable Blender scene before rendering.
    blend_path = os.path.join(BLENDER_ROOT, "CraterArena001_Map.blend")
    bpy.ops.wm.save_as_mainfile(filepath=blend_path)
    bpy.ops.render.render(write_still=True)
    print("CRATER ARENA 001 Blender scene written to", blend_path)
    print("Preview written to", scene.render.filepath)


if __name__ == "__main__":
    main()

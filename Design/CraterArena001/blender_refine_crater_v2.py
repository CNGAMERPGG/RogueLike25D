"""Refine the first Blender pass into a readable meteor impact crater.

This file is executed inside Blender through the local MCP bridge. It keeps the
existing hand-painted assets and reshapes the terrain mesh, then saves and
exports the editable scene.
"""

import math
import os
import bpy


PROJECT_ROOT = r"C:\Demo\RogueLike25D"
BLENDER_ROOT = os.path.join(PROJECT_ROOT, "Assets", "Art", "CraterArena001", "Blender")
BLEND_PATH = os.path.join(BLENDER_ROOT, "CraterArena001_Map.blend")
FBX_PATH = os.path.join(BLENDER_ROOT, "CraterArena001_Map.fbx")
PREVIEW_PATH = os.path.join(BLENDER_ROOT, "CraterArena001_BlenderPreview.png")


def ring_point(angle, radius, outer_x, outer_y):
    scale = radius / max(math.sqrt(outer_x * outer_x + outer_y * outer_y), 0.001)
    return outer_x * scale, outer_y * scale


def build_crater_ground():
    ground = bpy.data.objects["CraterGround_24m"]
    old_mesh = ground.data
    n = 16
    outer = []
    for i in range(n):
        vertex = old_mesh.vertices[i * 2].co
        outer.append((vertex.x, vertex.y))

    rings = [
        (1.00, 0.00),
        (0.78, 0.03),
        (0.60, 0.24),
        (0.42, -0.10),
        (0.25, -0.40),
        (0.18, -0.47),
    ]
    vertices = []
    ring_indices = []
    for factor, height in rings:
        current = []
        for i, (x, y) in enumerate(outer):
            px, py = ring_point(i * math.tau / n, math.sqrt(x * x + y * y) * factor, x, y)
            current.append(len(vertices))
            vertices.append((px, py, height))
        ring_indices.append(current)
    center = len(vertices)
    vertices.append((0.0, 0.0, -0.47))

    bottom_ring = []
    for x, y in outer:
        bottom_ring.append(len(vertices))
        vertices.append((x, y, -0.62))
    bottom_center = len(vertices)
    vertices.append((0.0, 0.0, -0.62))

    faces = []
    top_material_indices = []
    for band in range(len(ring_indices) - 1):
        outer_ring = ring_indices[band]
        inner_ring = ring_indices[band + 1]
        for i in range(n):
            next_i = (i + 1) % n
            faces.extend([
                (outer_ring[i], outer_ring[next_i], inner_ring[next_i]),
                (outer_ring[i], inner_ring[next_i], inner_ring[i]),
            ])
            if band == 1:
                top_material_indices.extend([1, 1])
            elif band >= 3:
                top_material_indices.extend([2 if i % 5 == 0 else 0, 2 if i % 7 == 0 else 0])
            else:
                top_material_indices.extend([0, 0])
    for i in range(n):
        next_i = (i + 1) % n
        faces.append((center, ring_indices[-1][i], ring_indices[-1][next_i]))
        top_material_indices.append(2 if i in (2, 7, 12) else 0)

    for i in range(n):
        next_i = (i + 1) % n
        faces.extend([
            (ring_indices[0][i], bottom_ring[i], bottom_ring[next_i]),
            (ring_indices[0][i], bottom_ring[next_i], ring_indices[0][next_i]),
        ])
        top_material_indices.extend([0, 0])
        faces.append((bottom_center, bottom_ring[next_i], bottom_ring[i]))
        top_material_indices.append(0)

    new_mesh = bpy.data.meshes.new("CraterGround_24m_CraterSculpt_Mesh")
    new_mesh.from_pydata(vertices, [], faces)
    new_mesh.update()
    new_mesh.materials.clear()
    for name in ("Crater_Ground", "Crater_Ground_Dark", "Crater_Mud_Stain"):
        material = bpy.data.materials.get(name)
        if material:
            new_mesh.materials.append(material)
    for polygon, material_index in zip(new_mesh.polygons, top_material_indices):
        polygon.material_index = min(material_index, max(0, len(new_mesh.materials) - 1))
    ground.data = new_mesh
    ground["terrain_revision"] = "impact crater sculpt v2"

    collision = bpy.data.objects.get("COL_CraterGround_24m")
    if collision:
        collision.data = new_mesh.copy()
        collision.data.name = "CraterGround_24m_Collision_Mesh"


def crater_height(x, y):
    radius = math.sqrt(x * x + y * y)
    outer_radius = 11.7
    t = max(0.0, min(1.0, radius / outer_radius))
    if t >= 0.78:
        return 0.0
    if t >= 0.60:
        local = (t - 0.60) / 0.18
        return 0.24 * local + 0.03 * (1.0 - local)
    if t >= 0.42:
        local = (t - 0.42) / 0.18
        return -0.10 * (1.0 - local) + 0.24 * local
    if t >= 0.25:
        local = (t - 0.25) / 0.17
        return -0.40 * (1.0 - local) - 0.10 * local
    return -0.47


def conform_existing_props():
    for obj in bpy.data.objects:
        if obj.type != "MESH" or obj.name in {
            "CraterGround_24m",
            "COL_CraterGround_24m",
            "CraterGround_24m_CraterSculpt",
        }:
            continue
        if obj.name.endswith("_PROTO") or obj.name.startswith("COL_"):
            continue
        x, y = obj.location.x, obj.location.y
        offset = 0.0
        if obj.name.startswith("Ground color block"):
            offset = 0.018
        elif obj.name.startswith("Mud stain"):
            offset = 0.035
        elif obj.name.startswith("Hand painted crack"):
            offset = 0.045
        obj.location.z = crater_height(x, y) + offset


def add_impact_center():
    old = bpy.data.objects.get("Impact center marker")
    if old:
        bpy.data.objects.remove(old, do_unlink=True)
    segments = 12
    radius = 1.55
    vertices = [(0.0, 0.0, -0.462)]
    for i in range(segments):
        angle = i * math.tau / segments
        vertices.append((math.cos(angle) * radius, math.sin(angle) * radius, -0.462))
    faces = []
    for i in range(segments):
        faces.append((0, i + 1, (i + 1) % segments + 1))
    mesh = bpy.data.meshes.new("ImpactCenter_Mesh")
    mesh.from_pydata(vertices, [], faces)
    mesh.materials.append(bpy.data.materials.get("Crater_Mud_Stain"))
    obj = bpy.data.objects.new("Impact center marker", mesh)
    bpy.data.collections.get("GROUND_BLOCKS").objects.link(obj)
    obj["asset_role"] = "meteor_impact_center"


def add_rim_debris():
    collection = bpy.data.collections.get("PROPS")
    material = bpy.data.materials.get("Crater_Ground_Dark")
    for obj in list(bpy.data.objects):
        if obj.name.startswith("Crater rim debris"):
            bpy.data.objects.remove(obj, do_unlink=True)
    for i in range(12):
        angle = i * math.tau / 12.0 + 0.08 * (i % 3)
        radius = 7.0 + (i % 3) * 0.28
        x, y = math.cos(angle) * radius, math.sin(angle) * radius
        width = 0.62 + (i % 4) * 0.11
        depth = 0.24 + (i % 3) * 0.08
        height = 0.12 + (i % 2) * 0.08
        vertices = [
            (-width, -depth, 0), (width, -depth, 0), (width * 0.74, depth, 0), (-width * 0.74, depth, 0),
            (-width * 0.65, -depth * 0.58, height), (width * 0.62, -depth * 0.52, height * 1.1),
            (width * 0.47, depth * 0.52, height * 0.86), (-width * 0.54, depth * 0.55, height * 0.92),
        ]
        faces = [(0, 1, 2, 3), (4, 7, 6, 5), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)]
        mesh = bpy.data.meshes.new(f"CraterRimDebris_{i + 1:02d}_Mesh")
        mesh.from_pydata(vertices, [], faces)
        mesh.materials.append(material)
        obj = bpy.data.objects.new(f"Crater rim debris {i + 1:02d}", mesh)
        collection.objects.link(obj)
        obj.location = (x, y, crater_height(x, y) + 0.06)
        obj.rotation_euler[2] = angle + (i % 2) * 0.32
        obj["asset_role"] = "impact_rim_debris"


def export_and_save():
    scene = bpy.context.scene
    scene.render.filepath = PREVIEW_PATH
    bpy.ops.object.select_all(action="DESELECT")
    for obj in scene.objects:
        if obj.type == "MESH" and not obj.hide_render:
            obj.select_set(True)
    bpy.context.view_layer.objects.active = bpy.data.objects["CraterGround_24m"]
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    bpy.ops.export_scene.fbx(
        filepath=FBX_PATH,
        use_selection=True,
        apply_unit_scale=True,
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=False,
    )
    bpy.ops.render.render(write_still=True)


build_crater_ground()
conform_existing_props()
add_impact_center()
add_rim_debris()
export_and_save()
result = {
    "objects": len(bpy.data.objects),
    "meshes": len(bpy.data.meshes),
    "ground_vertices": len(bpy.data.objects["CraterGround_24m"].data.vertices),
    "blend": BLEND_PATH,
    "fbx": FBX_PATH,
    "preview": PREVIEW_PATH,
}

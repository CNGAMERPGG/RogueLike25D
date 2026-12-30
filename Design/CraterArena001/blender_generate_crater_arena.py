"""CRATER ARENA 001 asset generator.

Run in Blender 4.x with: blender --background --python blender_generate_crater_arena.py
The script creates editable low-poly meshes, UVs, flat hand-painted placeholder
materials, and exports OBJ files that match the Unity builder's asset names.
"""

import bpy
import math
import os
import random
from mathutils import Vector

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "../../Assets/Art/CraterArena001/Blender"))
random.seed(42001)


def clear_scene():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    for datablocks in (bpy.data.meshes, bpy.data.curves, bpy.data.materials, bpy.data.cameras, bpy.data.lights):
        for item in list(datablocks):
            if item.users == 0:
                datablocks.remove(item)


def paint_material(name, color):
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1.0)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = (*color, 1.0)
        bsdf.inputs["Roughness"].default_value = 0.94
        bsdf.inputs["Specular IOR Level"].default_value = 0.12
    return mat


def irregular_prism(name, radius_x, radius_z, height, sides, material):
    verts = []
    faces = []
    top = []
    bottom = []
    for i in range(sides):
        a = i / sides * math.tau
        jitter = random.uniform(0.78, 1.14)
        top.append(len(verts))
        verts.append((math.cos(a) * radius_x * jitter, math.sin(a) * radius_z * jitter, height))
        bottom.append(len(verts))
        verts.append((math.cos(a) * radius_x * jitter, math.sin(a) * radius_z * jitter, 0.0))
    verts.append((0.0, 0.0, height))
    top_center = len(verts) - 1
    verts.append((0.0, 0.0, 0.0))
    bottom_center = len(verts) - 1
    for i in range(sides):
        n = (i + 1) % sides
        faces += [(top_center, top[i], top[n]), (bottom_center, bottom[n], bottom[i])]
        faces += [(top[i], bottom[i], bottom[n]), (top[i], bottom[n], top[n])]
    mesh = bpy.data.meshes.new(name + "_Mesh")
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(material)
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.shade_flat()
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.uv.smart_project(angle_limit=1.15, island_margin=0.03)
    bpy.ops.object.mode_set(mode="OBJECT")
    obj.select_set(False)
    return obj


def create_assets():
    os.makedirs(ROOT, exist_ok=True)
    mats = {
        "Ground": paint_material("Crater_Ground", (0.58, 0.55, 0.47)),
        "Rock": paint_material("Crater_Rock", (0.28, 0.30, 0.28)),
        "Bark": paint_material("Crater_Bark", (0.25, 0.20, 0.15)),
        "Grass": paint_material("Crater_Grass", (0.35, 0.39, 0.25)),
    }
    assets = [
        ("CraterGround_24m", 12.0, 12.0, 0.62, 16, "Ground"),
        ("CraterRock_A", 1.35, 1.10, 1.20, 7, "Rock"),
        ("CraterRock_B", 1.75, 1.30, 1.45, 8, "Rock"),
        ("CraterRock_C", 2.20, 1.60, 1.85, 9, "Rock"),
        ("CraterRock_D", 2.90, 1.90, 2.15, 10, "Rock"),
        ("CraterStump", 1.00, 0.90, 1.15, 9, "Bark"),
    ]
    for name, rx, rz, h, sides, mat in assets:
        obj = irregular_prism(name, rx, rz, h, sides, mats[mat])
        obj.location.z = -h * 0.5
        bpy.ops.object.select_all(action="DESELECT")
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        bpy.ops.wm.obj_export(filepath=os.path.join(ROOT, name + ".obj"), export_materials=True, export_uv=True)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, "CraterArena001_Assets.blend"))


clear_scene()
create_assets()
print("CRATER ARENA 001 Blender asset pack generated in", ROOT)

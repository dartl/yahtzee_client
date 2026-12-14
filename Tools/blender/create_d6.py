# Кубик D6 для Yahtzee. Blender 5.3.
# blender --background --python Tools/blender/create_d6.py
#
# Центр в (0, 0, 0), габарит 1×1×1. Противоположные грани дают 7.
# Оси после экспорта совпадают с DiceRoller.LocalFaceNormals:
# +Y=1, +Z=2, +X=3, -X=4, -Z=5, -Y=6.
# Точки — круглые углубления, сдвинутые внутрь от скруглённого края.

import math
import os
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

SIZE = 1.0
PIP_RADIUS = 0.07
PIP_SPREAD = 0.195
PIP_DEPTH = 0.03
PIP_OVERLAP = 0.02
PIP_SEGMENTS = 28
BEVEL_WIDTH = 0.105
BEVEL_SEGMENTS = 8
BEVEL_PROFILE = 0.5
RIM_BEVEL = 0.012
RIM_SEGMENTS = 2
BODY_COLOR = (0.96, 0.96, 0.96, 1.0)
PIP_COLOR = (0.02, 0.02, 0.02, 1.0)
ACE_COLOR = (0.72, 0.08, 0.08, 1.0)

# Blender (x, y, z) → FBX (x, z, -y) при axis_forward=-Z, axis_up=Y.
# Обратное: вершина в осях Unity (x, y, z) кладётся в Blender как (x, -z, y),
# и экспорт возвращает её в те же Unity-оси.
UNITY_TO_BLENDER = Matrix((
    (1.0, 0.0, 0.0, 0.0),
    (0.0, 0.0, -1.0, 0.0),
    (0.0, 1.0, 0.0, 0.0),
    (0.0, 0.0, 0.0, 1.0),
))

EXPORT_FBX = os.path.join(
    os.path.dirname(os.path.abspath(__file__)),
    "..",
    "..",
    "Assets",
    "_Project",
    "Resources",
    "Dice",
    "Die_D6.fbx",
)

# +Y=1 напротив -Y=6, +Z=2 напротив -Z=5, +X=3 напротив -X=4.
FACE_NORMAL = {
    1: Vector((0.0, 1.0, 0.0)),
    2: Vector((0.0, 0.0, 1.0)),
    3: Vector((1.0, 0.0, 0.0)),
    4: Vector((-1.0, 0.0, 0.0)),
    5: Vector((0.0, 0.0, -1.0)),
    6: Vector((0.0, -1.0, 0.0)),
}

PIPS = {
    1: ((0.0, 0.0),),
    2: ((-PIP_SPREAD, PIP_SPREAD), (PIP_SPREAD, -PIP_SPREAD)),
    3: ((-PIP_SPREAD, PIP_SPREAD), (0.0, 0.0), (PIP_SPREAD, -PIP_SPREAD)),
    4: (
        (-PIP_SPREAD, -PIP_SPREAD),
        (PIP_SPREAD, -PIP_SPREAD),
        (-PIP_SPREAD, PIP_SPREAD),
        (PIP_SPREAD, PIP_SPREAD),
    ),
    5: (
        (-PIP_SPREAD, -PIP_SPREAD),
        (PIP_SPREAD, -PIP_SPREAD),
        (0.0, 0.0),
        (-PIP_SPREAD, PIP_SPREAD),
        (PIP_SPREAD, PIP_SPREAD),
    ),
    6: (
        (-PIP_SPREAD, -PIP_SPREAD),
        (-PIP_SPREAD, 0.0),
        (-PIP_SPREAD, PIP_SPREAD),
        (PIP_SPREAD, -PIP_SPREAD),
        (PIP_SPREAD, 0.0),
        (PIP_SPREAD, PIP_SPREAD),
    ),
}


def clear_scene():
    for obj in list(bpy.data.objects):
        bpy.data.objects.remove(obj, do_unlink=True)
    for collection in (bpy.data.meshes, bpy.data.materials):
        for block in list(collection):
            if block.users == 0:
                collection.remove(block)


def srgb_to_linear(color):
    def channel(value):
        if value <= 0.04045:
            return value / 12.92
        return ((value + 0.055) / 1.055) ** 2.4

    return tuple(channel(color[i]) if i < 3 else color[i] for i in range(4))


def make_material(name, color, roughness):
    material = bpy.data.materials.new(name)
    material.diffuse_color = color
    material.roughness = roughness
    material.metallic = 0.0
    principled = next(
        node for node in material.node_tree.nodes if node.bl_idname == "ShaderNodeBsdfPrincipled"
    )
    principled.inputs["Base Color"].default_value = color
    principled.inputs["Roughness"].default_value = roughness
    principled.inputs["Metallic"].default_value = 0.0
    if "Specular IOR Level" in principled.inputs:
        principled.inputs["Specular IOR Level"].default_value = 0.18
    return material


def tangents(normal):
    """Совпадает с ProceduralDiceVisual / Vector3.Cross: hint × normal, затем normal × right."""
    normal = normal.normalized()
    hint = Vector((0.0, 0.0, 1.0)) if abs(normal.y) > 0.9 else Vector((0.0, 1.0, 0.0))
    right = hint.cross(normal).normalized()
    up = normal.cross(right).normalized()
    return right, up


def link_object(name, mesh):
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    return obj


def build_body():
    mesh = bpy.data.meshes.new("Die_D6")
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=SIZE)
    bm.to_mesh(mesh)
    bm.free()
    return link_object("Die_D6", mesh)


def build_cutters():
    mesh = bpy.data.meshes.new("PipCutters")
    bm = bmesh.new()
    count = 0
    depth = PIP_DEPTH + PIP_OVERLAP
    inward = (PIP_DEPTH - PIP_OVERLAP) * 0.5
    for value, normal in FACE_NORMAL.items():
        right, up = tangents(normal)
        spin = Vector((0.0, 0.0, 1.0)).rotation_difference(normal).to_matrix().to_4x4()
        for u, v in PIPS[value]:
            center = normal * (SIZE * 0.5) + right * u + up * v - normal * inward
            matrix = Matrix.Translation(center) @ spin
            bmesh.ops.create_cone(
                bm,
                cap_ends=True,
                segments=PIP_SEGMENTS,
                radius1=PIP_RADIUS,
                radius2=PIP_RADIUS,
                depth=depth,
                matrix=matrix,
            )
            count += 1
    if count != 21:
        raise RuntimeError(f"Ожидалось 21 отверстие, построено {count}")
    bm.to_mesh(mesh)
    bm.free()
    return link_object("PipCutters", mesh)


def add_bevel(obj, width, segments, angle_degrees):
    bevel = obj.modifiers.new("Bevel", "BEVEL")
    bevel.width = width
    bevel.segments = segments
    bevel.limit_method = "ANGLE"
    bevel.angle_limit = math.radians(angle_degrees)
    bevel.affect = "EDGES"
    bevel.offset_type = "OFFSET"
    bevel.profile_type = "SUPERELLIPSE"
    bevel.profile = BEVEL_PROFILE
    bevel.miter_outer = "MITER_ARC"
    bevel.harden_normals = True
    bevel.use_clamp_overlap = True
    bevel.loop_slide = True
    return bevel


def apply_modifiers(obj):
    depsgraph = bpy.context.evaluated_depsgraph_get()
    evaluated = obj.evaluated_get(depsgraph)
    baked = bpy.data.meshes.new_from_object(evaluated, depsgraph=depsgraph)
    old = obj.data
    obj.modifiers.clear()
    obj.data = baked
    if old.users == 0:
        bpy.data.meshes.remove(old)
    obj.data.update()


def cut_pips(die, cutters):
    boolean = die.modifiers.new("Pips", "BOOLEAN")
    boolean.operation = "DIFFERENCE"
    boolean.solver = "EXACT"
    boolean.object = cutters
    apply_modifiers(die)
    bpy.data.objects.remove(cutters, do_unlink=True)


def assert_manifold(obj):
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    open_edges = [edge for edge in bm.edges if not edge.is_manifold]
    bm.free()
    if open_edges:
        raise RuntimeError(f"Сетка не замкнута: {len(open_edges)} рёбер без пары")


def material_slot(center):
    point = Vector(center)
    for value, normal in FACE_NORMAL.items():
        depth = (SIZE * 0.5) - point.dot(normal)
        if depth < 0.004 or depth > PIP_DEPTH + RIM_BEVEL + 0.01:
            continue
        right, up = tangents(normal)
        u = point.dot(right)
        v = point.dot(up)
        limit = PIP_RADIUS + RIM_BEVEL * 0.5
        for pu, pv in PIPS[value]:
            if (u - pu) ** 2 + (v - pv) ** 2 <= limit ** 2:
                return 2 if value == 1 else 1
    return 0


def assign_materials(obj):
    counts = [0, 0, 0]
    for poly in obj.data.polygons:
        slot = material_slot(poly.center)
        poly.material_index = slot
        counts[slot] += 1
    if counts[1] == 0 or counts[2] == 0:
        raise RuntimeError(f"Точки не попали в материал: body={counts[0]} pips={counts[1]} ace={counts[2]}")
    return counts


def shade_round(obj):
    mesh = obj.data
    for poly in mesh.polygons:
        poly.use_smooth = True
    mesh.update()
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    with bpy.context.temp_override(object=obj, active_object=obj, selected_objects=[obj]):
        bpy.ops.object.shade_auto_smooth(angle=math.radians(55.0))
    weighted = obj.modifiers.new("WeightedNormal", "WEIGHTED_NORMAL")
    weighted.keep_sharp = True
    weighted.weight = 50
    apply_modifiers(obj)


def to_blender_axes(obj):
    obj.data.transform(UNITY_TO_BLENDER)
    obj.data.update()


def export_fbx(path):
    folder = os.path.dirname(path)
    os.makedirs(folder, exist_ok=True)
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=True,
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        use_space_transform=True,
        bake_space_transform=True,
        apply_unit_scale=True,
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
        use_triangles=False,
        add_leaf_bones=False,
        bake_anim=False,
        path_mode="AUTO",
    )


def main():
    clear_scene()

    body_mat = make_material("Dice_Body", srgb_to_linear(BODY_COLOR), 0.32)
    pip_mat = make_material("Dice_Pips", srgb_to_linear(PIP_COLOR), 0.4)
    ace_mat = make_material("Dice_Ace", srgb_to_linear(ACE_COLOR), 0.4)

    die = build_body()
    die.data.materials.append(body_mat)
    die.data.materials.append(pip_mat)
    die.data.materials.append(ace_mat)
    add_bevel(die, BEVEL_WIDTH, BEVEL_SEGMENTS, 35.0)
    apply_modifiers(die)

    cutters = build_cutters()
    cut_pips(die, cutters)
    add_bevel(die, RIM_BEVEL, RIM_SEGMENTS, 40.0)
    apply_modifiers(die)
    assert_manifold(die)

    counts = assign_materials(die)
    shade_round(die)
    to_blender_axes(die)

    bpy.ops.object.select_all(action="DESELECT")
    die.select_set(True)
    bpy.context.view_layer.objects.active = die

    export_path = os.path.normpath(EXPORT_FBX)
    if "--" in sys.argv:
        extra = sys.argv[sys.argv.index("--") + 1 :]
        if extra:
            export_path = os.path.normpath(extra[0])
    export_fbx(export_path)

    bounds = [UNITY_TO_BLENDER.inverted() @ Vector(corner) for corner in die.bound_box]
    xs = [corner.x for corner in bounds]
    ys = [corner.y for corner in bounds]
    zs = [corner.z for corner in bounds]
    size = (max(xs) - min(xs), max(ys) - min(ys), max(zs) - min(zs))
    print(
        "Die_D6:",
        len(die.data.polygons),
        "полигонов, материалы",
        counts,
        "габарит",
        tuple(round(axis, 4) for axis in size),
        "экспорт",
        export_path,
    )
    for axis, span in zip("xyz", size):
        if abs(span - 1.0) > 0.02:
            raise RuntimeError(f"Габарит по {axis} = {span}, ожидалась 1")


if __name__ == "__main__":
    main()

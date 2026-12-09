"""
Стилизованный лоток для костей под Blender 5.3.

Открытый ящик без крышки. Нижний борт (-Y) заменён постаментом той же высоты
с пятью ячейками для костей, которые не перебрасывают. Ячейки режет Boolean
(solver Manifold). Все настоящие углы скругляет Bevel: внешние — дугой,
внутренние — устойчивым patch-miter. Плоские технологические рёбра не трогает.

Материалы — Principled BSDF, который Blender 5.3 создаёт вместе с материалом.
use_nodes не используется: с 5.0 оно устарело. Дерево с жилками и трещинами
собрано нодами и запекается в карты для .glb. Рядом сохраняется .blend
с теми же нодами, чтобы текстуру и сетку можно было править в Blender.

Запуск из корня проекта:
    blender --background --python Tools/blender/create_dice_tray.py
"""

from __future__ import annotations

import addon_utils
import math
import os

import bmesh
import bpy
from mathutils import Vector


# Габарит ящика, метры. Низ на Z = 0, центр подошвы в начале координат.
OUTER_WIDTH = 0.240
OUTER_DEPTH = 0.220
OUTER_HEIGHT = 0.046
# Было 14 мм. Бортики на 40% тоньше, наружный габарит тот же — яма для броска больше.
WALL_THICKNESS = 0.014 * 0.6
FLOOR_THICKNESS = 0.010

# Постамент занимает место нижнего борта и остаётся внутри того же контура.
PEDESTAL_DEPTH = 0.052
SLOT_COUNT = 5
SLOT_INSET_X = 0.008
SLOT_GAP = 0.008
SLOT_INSET_SOUTH = 0.008
SLOT_LIP = 0.010
SLOT_DEPTH = 0.008

BEVEL_WIDTH = 0.0018
BEVEL_SEGMENTS = 4
BEVEL_PROFILE = 0.5
BEVEL_ANGLE = math.radians(30.0)

ROUGHNESS = 0.8
WALL_COLOR = "#F5E6D3"
FLOOR_COLOR = "#E6CCB2"
CRACK_COLOR = "#2A1810"
FIBER_COLOR = "#8C6840"
TEXTURE_SIZE = 2048

EXPORT_PATH = None
EXPORT_NAME = "DiceTray.glb"
BLEND_NAME = "DiceTray.blend"


def hex_to_linear_rgba(hex_color: str, alpha: float = 1.0) -> tuple[float, float, float, float]:
    """sRGB hex → линейный RGBA для сокета Base Color."""
    cleaned = hex_color.lstrip("#")
    if len(cleaned) != 6:
        raise ValueError(f"Ожидался цвет #RRGGBB, получено: {hex_color}")

    channels = [int(cleaned[index : index + 2], 16) / 255.0 for index in (0, 2, 4)]

    def to_linear(channel: float) -> float:
        if channel <= 0.04045:
            return channel / 12.92
        return ((channel + 0.055) / 1.055) ** 2.4

    red, green, blue = (to_linear(channel) for channel in channels)
    return (red, green, blue, alpha)


def require_blender_53() -> None:
    if bpy.app.version < (5, 3, 0):
        raise RuntimeError(
            f"Скрипт написан под Blender 5.3 или новее, сейчас {bpy.app.version_string}."
        )


def clear_scene() -> None:
    """Убирает куб, камеру, свет и осиротевшие блоки данных."""
    for obj in list(bpy.data.objects):
        bpy.data.objects.remove(obj, do_unlink=True)

    for collection in (
        bpy.data.meshes,
        bpy.data.materials,
        bpy.data.images,
        bpy.data.cameras,
        bpy.data.lights,
        bpy.data.curves,
    ):
        for block in list(collection):
            if block.users == 0:
                collection.remove(block)


def set_enum(owner: bpy.types.bpy_struct, property_name: str, choices: tuple[str, ...]) -> str:
    """Ставит первое значение перечисления, которое есть в этой сборке Blender."""
    identifiers = {item.identifier for item in owner.bl_rna.properties[property_name].enum_items}
    for choice in choices:
        if choice in identifiers:
            setattr(owner, property_name, choice)
            return choice
    raise RuntimeError(
        f"{owner.bl_rna.identifier}.{property_name} не принимает {choices}. "
        f"Доступно: {sorted(identifiers)}"
    )


def layout() -> dict[str, float]:
    half_width = OUTER_WIDTH * 0.5
    half_depth = OUTER_DEPTH * 0.5
    return {
        "x_outer_min": -half_width,
        "x_outer_max": half_width,
        "x_inner_min": -half_width + WALL_THICKNESS,
        "x_inner_max": half_width - WALL_THICKNESS,
        "y_outer_min": -half_depth,
        "y_outer_max": half_depth,
        "y_pedestal": -half_depth + PEDESTAL_DEPTH,
        "y_inner_max": half_depth - WALL_THICKNESS,
        "y_slot_min": -half_depth + SLOT_INSET_SOUTH,
        "y_slot_max": -half_depth + PEDESTAL_DEPTH - SLOT_LIP,
        "floor_z": FLOOR_THICKNESS,
        "slot_z": OUTER_HEIGHT - SLOT_DEPTH,
    }


def slot_rectangles(box: dict[str, float]) -> list[tuple[float, float, float, float]]:
    span = box["x_inner_max"] - box["x_inner_min"]
    slot_width = (span - 2.0 * SLOT_INSET_X - (SLOT_COUNT - 1) * SLOT_GAP) / SLOT_COUNT
    rectangles = []
    cursor = box["x_inner_min"] + SLOT_INSET_X
    for _ in range(SLOT_COUNT):
        rectangles.append((cursor, cursor + slot_width, box["y_slot_min"], box["y_slot_max"]))
        cursor += slot_width + SLOT_GAP
    return rectangles


def validate_dimensions(box: dict[str, float], rectangles: list[tuple[float, float, float, float]]) -> None:
    slot_width = rectangles[0][1] - rectangles[0][0]
    slot_length = rectangles[0][3] - rectangles[0][2]
    limits = {
        "ширина ячейки": slot_width,
        "длина ячейки": slot_length,
        "зазор между ячейками": SLOT_GAP,
        "губа к яме": SLOT_LIP,
        "отступ ячеек от переднего края": SLOT_INSET_SOUTH,
        "глубина ячейки": SLOT_DEPTH,
        "толщина стенки": WALL_THICKNESS,
        "толщина дна": FLOOR_THICKNESS,
    }
    for label, size in limits.items():
        if size <= BEVEL_WIDTH * 2.0:
            raise ValueError(f"{label} ({size:.4f} м) слишком мала для фаски {BEVEL_WIDTH:.4f} м.")
    if PEDESTAL_DEPTH <= WALL_THICKNESS:
        raise ValueError("Постамент должен быть глубже обычного борта, который он заменяет.")
    if box["y_slot_max"] <= box["y_slot_min"]:
        raise ValueError("Ячейки не помещаются на постамент.")
    if box["y_inner_max"] - box["y_pedestal"] <= WALL_THICKNESS:
        raise ValueError("После постамента почти не остаётся ямы для броска.")


def build_open_tray(box: dict[str, float]) -> bpy.types.Mesh:
    """Ящик из квадов. Нижний борт толстый: это ещё не прорезанный постамент."""
    x_outer_min = box["x_outer_min"]
    x_outer_max = box["x_outer_max"]
    x_inner_min = box["x_inner_min"]
    x_inner_max = box["x_inner_max"]
    y_outer_min = box["y_outer_min"]
    y_outer_max = box["y_outer_max"]
    y_pedestal = box["y_pedestal"]
    y_inner_max = box["y_inner_max"]
    floor_z = box["floor_z"]
    height = OUTER_HEIGHT

    xs = (x_outer_min, x_inner_min, x_inner_max, x_outer_max)
    ys = (y_outer_min, y_pedestal, y_inner_max, y_outer_max)

    bm = bmesh.new()
    welded: dict[tuple[float, float, float], bmesh.types.BMVert] = {}

    def vert(x: float, y: float, z: float) -> bmesh.types.BMVert:
        key = (round(x, 6), round(y, 6), round(z, 6))
        found = welded.get(key)
        if found is None:
            found = bm.verts.new(key)
            welded[key] = found
        return found

    def face(coords: list[tuple[float, float, float]]) -> None:
        verts = [vert(*point) for point in coords]
        bm.faces.new(verts)

    for x0, x1 in zip(xs, xs[1:]):
        for y0, y1 in zip(ys, ys[1:]):
            face([(x0, y0, 0.0), (x0, y1, 0.0), (x1, y1, 0.0), (x1, y0, 0.0)])

    for x0, x1 in zip(xs, xs[1:]):
        face([(x0, y_outer_min, 0.0), (x1, y_outer_min, 0.0), (x1, y_outer_min, height), (x0, y_outer_min, height)])
        face([(x1, y_outer_max, 0.0), (x0, y_outer_max, 0.0), (x0, y_outer_max, height), (x1, y_outer_max, height)])

    for y0, y1 in zip(ys, ys[1:]):
        face([(x_outer_min, y1, 0.0), (x_outer_min, y0, 0.0), (x_outer_min, y0, height), (x_outer_min, y1, height)])
        face([(x_outer_max, y0, 0.0), (x_outer_max, y1, 0.0), (x_outer_max, y1, height), (x_outer_max, y0, height)])

    face([(x_inner_min, y_pedestal, floor_z), (x_inner_max, y_pedestal, floor_z), (x_inner_max, y_inner_max, floor_z), (x_inner_min, y_inner_max, floor_z)])
    face([(x_inner_min, y_inner_max, floor_z), (x_inner_max, y_inner_max, floor_z), (x_inner_max, y_inner_max, height), (x_inner_min, y_inner_max, height)])
    face([(x_inner_min, y_pedestal, floor_z), (x_inner_min, y_pedestal, height), (x_inner_max, y_pedestal, height), (x_inner_max, y_pedestal, floor_z)])
    face([(x_inner_min, y_pedestal, floor_z), (x_inner_min, y_inner_max, floor_z), (x_inner_min, y_inner_max, height), (x_inner_min, y_pedestal, height)])
    face([(x_inner_max, y_inner_max, floor_z), (x_inner_max, y_pedestal, floor_z), (x_inner_max, y_pedestal, height), (x_inner_max, y_inner_max, height)])

    for x0, x1 in zip(xs, xs[1:]):
        face([(x0, y_outer_min, height), (x1, y_outer_min, height), (x1, y_pedestal, height), (x0, y_pedestal, height)])
        face([(x0, y_inner_max, height), (x1, y_inner_max, height), (x1, y_outer_max, height), (x0, y_outer_max, height)])

    face([(x_outer_min, y_pedestal, height), (x_inner_min, y_pedestal, height), (x_inner_min, y_inner_max, height), (x_outer_min, y_inner_max, height)])
    face([(x_inner_max, y_pedestal, height), (x_outer_max, y_pedestal, height), (x_outer_max, y_inner_max, height), (x_inner_max, y_inner_max, height)])

    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    lowest = min(bm.faces, key=lambda item: item.calc_center_median().z)
    if lowest.normal.z > 0.0:
        bmesh.ops.reverse_faces(bm, faces=list(bm.faces))
    bm.normal_update()

    bm.edges.ensure_lookup_table()
    open_edges = [edge for edge in bm.edges if len(edge.link_faces) != 2]
    if open_edges:
        raise RuntimeError(f"Корпус лотка не замкнут: {len(open_edges)} открытых рёбер.")

    mesh = bpy.data.meshes.new("DiceTrayMesh")
    bm.to_mesh(mesh)
    bm.free()
    mesh.validate(verbose=False, clean_customdata=False)
    return mesh


def make_slot_cutter(index: int, rectangle: tuple[float, float, float, float], slot_z: float) -> bpy.types.Object:
    """Куб чуть выше крышки постамента, дно реза — пол ячейки."""
    x0, x1, y0, y1 = rectangle
    overlap = 0.004
    size_x = x1 - x0
    size_y = y1 - y0
    size_z = SLOT_DEPTH + overlap
    center_z = (slot_z + OUTER_HEIGHT + overlap) * 0.5

    mesh = bpy.data.meshes.new(f"SlotCutter{index}")
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, verts=list(bm.verts), vec=(size_x, size_y, size_z))
    bmesh.ops.translate(bm, verts=list(bm.verts), vec=((x0 + x1) * 0.5, (y0 + y1) * 0.5, center_z))
    bm.to_mesh(mesh)
    bm.free()

    cutter = bpy.data.objects.new(mesh.name, mesh)
    bpy.context.collection.objects.link(cutter)
    cutter.hide_render = True
    cutter.display_type = "WIRE"
    return cutter


def add_slot_booleans(tray: bpy.types.Object, rectangles: list[tuple[float, float, float, float]], slot_z: float) -> list[bpy.types.Object]:
    cutters = []
    for index, rectangle in enumerate(rectangles):
        cutter = make_slot_cutter(index, rectangle, slot_z)
        modifier = tray.modifiers.new(name=f"KeepSlot_{index}", type="BOOLEAN")
        modifier.operation = "DIFFERENCE"
        modifier.object = cutter
        set_enum(modifier, "solver", ("MANIFOLD", "EXACT", "FLOAT"))
        if hasattr(modifier, "use_hole_tolerant"):
            modifier.use_hole_tolerant = True
        if hasattr(modifier, "use_self"):
            modifier.use_self = False
        cutters.append(cutter)
    return cutters


def add_bevel_all_corners(tray: bpy.types.Object) -> None:
    """
    Скругляет каждый угол корпуса и ячеек.
    ANGLE отсекает только рёбра, где грани реально сходятся, а не швы на плоскости.
    """
    modifier = tray.modifiers.new(name="Bevel", type="BEVEL")
    modifier.width = BEVEL_WIDTH
    modifier.segments = BEVEL_SEGMENTS
    modifier.affect = "EDGES"
    modifier.limit_method = "ANGLE"
    modifier.angle_limit = BEVEL_ANGLE
    modifier.offset_type = "OFFSET"
    modifier.profile_type = "SUPERELLIPSE"
    modifier.profile = BEVEL_PROFILE
    modifier.use_clamp_overlap = True
    modifier.loop_slide = False
    modifier.harden_normals = True
    modifier.material = -1
    set_enum(modifier, "miter_outer", ("MITER_ARC", "ARC"))
    set_enum(modifier, "miter_inner", ("MITER_PATCH", "MITER_SHARP", "PATCH", "SHARP"))


def apply_modifiers(obj: bpy.types.Object) -> None:
    bpy.context.view_layer.update()
    depsgraph = bpy.context.evaluated_depsgraph_get()
    evaluated = obj.evaluated_get(depsgraph)
    baked = bpy.data.meshes.new_from_object(evaluated, preserve_all_data_layers=True, depsgraph=depsgraph)
    baked.name = "DiceTrayMesh"
    previous = obj.data
    obj.modifiers.clear()
    obj.data = baked
    if previous.users == 0:
        bpy.data.meshes.remove(previous)


def delete_cutters(cutters: list[bpy.types.Object]) -> None:
    for cutter in cutters:
        mesh = cutter.data
        bpy.data.objects.remove(cutter, do_unlink=True)
        if mesh.users == 0:
            bpy.data.meshes.remove(mesh)


def assert_healthy_mesh(
    mesh: bpy.types.Mesh,
    slot_z: float,
    rectangles: list[tuple[float, float, float, float]],
) -> None:
    xs = [vertex.co.x for vertex in mesh.vertices]
    ys = [vertex.co.y for vertex in mesh.vertices]
    zs = [vertex.co.z for vertex in mesh.vertices]
    slack = 0.01
    if (
        max(abs(min(xs)), abs(max(xs))) > OUTER_WIDTH * 0.5 + slack
        or max(abs(min(ys)), abs(max(ys))) > OUTER_DEPTH * 0.5 + slack
        or min(zs) < -slack
        or max(zs) > OUTER_HEIGHT + slack
    ):
        raise RuntimeError(
            "Фаска или boolean разъехались: "
            f"x {min(xs):.3f}..{max(xs):.3f}, y {min(ys):.3f}..{max(ys):.3f}, z {min(zs):.3f}..{max(zs):.3f}"
        )

    for index, (x0, x1, y0, y1) in enumerate(rectangles):
        found = False
        for polygon in mesh.polygons:
            center = polygon.center
            inside = x0 - 0.003 <= center.x <= x1 + 0.003 and y0 - 0.003 <= center.y <= y1 + 0.003
            if polygon.normal.z > 0.5 and abs(center.z - slot_z) < 0.003 and inside:
                found = True
                break
        if not found:
            raise RuntimeError(f"У ячейки {index} нет дна.")


def _enabled(sockets, name: str, socket_type: str):
    found = [sock for sock in sockets if sock.name == name and sock.enabled and sock.type == socket_type]
    if not found:
        raise RuntimeError(f"Нет активного сокета {name}/{socket_type}")
    return found[0]


def _mix_rgba(tree: bpy.types.NodeTree, blend: str):
    node = tree.nodes.new("ShaderNodeMix")
    node.data_type = "RGBA"
    node.blend_type = blend
    factor = _enabled(node.inputs, "Factor", "VALUE")
    color_a = _enabled(node.inputs, "A", "RGBA")
    color_b = _enabled(node.inputs, "B", "RGBA")
    result = _enabled(node.outputs, "Result", "RGBA")
    return node, factor, color_a, color_b, result


def ensure_wood_group() -> bpy.types.NodeTree:
    """Светлое дерево: продольные жилки и тёмные трещины. Тон задаёт вход Base Color."""
    existing = bpy.data.node_groups.get("CrackedWood")
    if existing is not None:
        return existing

    tree = bpy.data.node_groups.new("CrackedWood", "ShaderNodeTree")
    base = tree.interface.new_socket(name="Base Color", in_out="INPUT", socket_type="NodeSocketColor")
    base.default_value = hex_to_linear_rgba(WALL_COLOR)
    tree.interface.new_socket(name="Color", in_out="OUTPUT", socket_type="NodeSocketColor")
    tree.interface.new_socket(name="Roughness", in_out="OUTPUT", socket_type="NodeSocketFloat")
    tree.interface.new_socket(name="Normal", in_out="OUTPUT", socket_type="NodeSocketVector")

    nodes = tree.nodes
    links = tree.links
    group_in = nodes.new("NodeGroupInput")
    group_in.location = (-1500, 0)
    group_out = nodes.new("NodeGroupOutput")
    group_out.location = (1300, 0)

    coord = nodes.new("ShaderNodeTexCoord")
    warp = nodes.new("ShaderNodeTexNoise")
    warp.inputs["Scale"].default_value = 1.6
    warp.inputs["Detail"].default_value = 3.0
    links.new(coord.outputs["Object"], warp.inputs["Vector"])
    centered = nodes.new("ShaderNodeVectorMath")
    centered.operation = "SUBTRACT"
    links.new(warp.outputs["Color"], centered.inputs[0])
    centered.inputs[1].default_value = (0.5, 0.5, 0.5)
    nudge = nodes.new("ShaderNodeVectorMath")
    nudge.operation = "SCALE"
    nudge.inputs["Scale"].default_value = 0.035
    links.new(centered.outputs["Vector"], nudge.inputs[0])
    warped = nodes.new("ShaderNodeVectorMath")
    warped.operation = "ADD"
    links.new(coord.outputs["Object"], warped.inputs[0])
    links.new(nudge.outputs["Vector"], warped.inputs[1])

    separate = nodes.new("ShaderNodeSeparateXYZ")
    links.new(warped.outputs["Vector"], separate.inputs["Vector"])

    def stripe(axis_socket, scale: float):
        combine = nodes.new("ShaderNodeCombineXYZ")
        links.new(axis_socket, combine.inputs["X"])
        wave = nodes.new("ShaderNodeTexWave")
        wave.wave_type = "BANDS"
        wave.bands_direction = "X"
        wave.inputs["Scale"].default_value = scale
        wave.inputs["Distortion"].default_value = 2.4
        wave.inputs["Detail"].default_value = 2.0
        links.new(combine.outputs["Vector"], wave.inputs["Vector"])
        return wave.outputs["Fac"]

    # Пол: волокна вдоль ширины. Стенки: горизонтальные волокна.
    along_floor = stripe(separate.outputs["Y"], 28.0)
    along_walls = stripe(separate.outputs["Z"], 22.0)
    geometry = nodes.new("ShaderNodeNewGeometry")
    absolute_normal = nodes.new("ShaderNodeVectorMath")
    absolute_normal.operation = "ABSOLUTE"
    links.new(geometry.outputs["Normal"], absolute_normal.inputs[0])
    normal_axes = nodes.new("ShaderNodeSeparateXYZ")
    links.new(absolute_normal.outputs["Vector"], normal_axes.inputs["Vector"])

    grain_mix = nodes.new("ShaderNodeMix")
    grain_mix.data_type = "FLOAT"
    links.new(normal_axes.outputs["Z"], _enabled(grain_mix.inputs, "Factor", "VALUE"))
    value_inputs = [sock for sock in grain_mix.inputs if sock.name in {"A", "B"} and sock.enabled and sock.type == "VALUE"]
    links.new(along_walls, value_inputs[0])
    links.new(along_floor, value_inputs[1])
    grain_scale = nodes.new("ShaderNodeMath")
    grain_scale.operation = "MULTIPLY"
    grain_scale.inputs[1].default_value = 0.7
    links.new(_enabled(grain_mix.outputs, "Result", "VALUE"), grain_scale.inputs[0])

    def split_lines(scale_xyz: tuple[float, float, float], location: tuple[float, float, float], center: float, width: float):
        """Тонкая тёмная линия вдоль вытянутого шума, а не сетка ячеек."""
        split_map = nodes.new("ShaderNodeMapping")
        split_map.inputs["Scale"].default_value = scale_xyz
        split_map.inputs["Location"].default_value = location
        links.new(warped.outputs["Vector"], split_map.inputs["Vector"])
        noise = nodes.new("ShaderNodeTexNoise")
        noise.inputs["Scale"].default_value = 1.0
        noise.inputs["Detail"].default_value = 2.0
        noise.inputs["Roughness"].default_value = 0.45
        links.new(split_map.outputs["Vector"], noise.inputs["Vector"])
        ramp = nodes.new("ShaderNodeValToRGB")
        ramp.color_ramp.elements[0].position = 0.0
        ramp.color_ramp.elements[0].color = (0.0, 0.0, 0.0, 1.0)
        ramp.color_ramp.elements[1].position = max(0.02, center - width)
        ramp.color_ramp.elements[1].color = (0.0, 0.0, 0.0, 1.0)
        peak = ramp.color_ramp.elements.new(center)
        peak.color = (1.0, 1.0, 1.0, 1.0)
        tail = ramp.color_ramp.elements.new(min(0.98, center + width))
        tail.color = (0.0, 0.0, 0.0, 1.0)
        links.new(noise.outputs["Fac"], ramp.inputs["Fac"])
        separate = nodes.new("ShaderNodeSeparateColor")
        links.new(ramp.outputs["Color"], separate.inputs["Color"])
        return separate.outputs["Red"]

    along = split_lines((0.45, 7.0, 0.7), (0.2, 0.4, 0.1), 0.50, 0.03)
    across = split_lines((6.5, 0.4, 1.0), (1.3, 0.2, 0.6), 0.46, 0.02)
    cracks = nodes.new("ShaderNodeMath")
    cracks.operation = "MAXIMUM"
    links.new(along, cracks.inputs[0])
    links.new(across, cracks.inputs[1])

    wood = _mix_rgba(tree, "MIX")
    links.new(group_in.outputs["Base Color"], wood[2])
    wood[3].default_value = hex_to_linear_rgba(FIBER_COLOR)
    links.new(grain_scale.outputs["Value"], wood[1])

    cracked = _mix_rgba(tree, "MIX")
    links.new(wood[4], cracked[2])
    cracked[3].default_value = hex_to_linear_rgba(CRACK_COLOR)
    links.new(cracks.outputs["Value"], cracked[1])
    links.new(cracked[4], group_out.inputs["Color"])

    rough_grain = nodes.new("ShaderNodeMath")
    rough_grain.operation = "MULTIPLY_ADD"
    rough_grain.inputs[1].default_value = 0.08
    rough_grain.inputs[2].default_value = ROUGHNESS - 0.04
    links.new(grain_scale.outputs["Value"], rough_grain.inputs[0])
    rough = nodes.new("ShaderNodeMath")
    rough.operation = "MULTIPLY_ADD"
    rough.inputs[1].default_value = 0.12
    links.new(cracks.outputs["Value"], rough.inputs[0])
    links.new(rough_grain.outputs["Value"], rough.inputs[2])
    links.new(rough.outputs["Value"], group_out.inputs["Roughness"])

    height_grain = nodes.new("ShaderNodeMath")
    height_grain.operation = "MULTIPLY"
    height_grain.inputs[1].default_value = 0.22
    links.new(grain_scale.outputs["Value"], height_grain.inputs[0])
    height = nodes.new("ShaderNodeMath")
    height.operation = "MULTIPLY_ADD"
    height.inputs[1].default_value = -0.55
    links.new(cracks.outputs["Value"], height.inputs[0])
    links.new(height_grain.outputs["Value"], height.inputs[2])
    bump = nodes.new("ShaderNodeBump")
    bump.inputs["Strength"].default_value = 0.22
    bump.inputs["Distance"].default_value = 0.003
    links.new(height.outputs["Value"], bump.inputs["Height"])
    links.new(bump.outputs["Normal"], group_out.inputs["Normal"])
    return tree


def make_wood_material(name: str, hex_color: str) -> bpy.types.Material:
    material = bpy.data.materials.new(name)
    color = hex_to_linear_rgba(hex_color)
    material.diffuse_color = color
    material.roughness = ROUGHNESS
    material.metallic = 0.0

    nodes = material.node_tree.nodes
    links = material.node_tree.links
    principled = nodes.get("Principled BSDF")
    if principled is None or principled.bl_idname != "ShaderNodeBsdfPrincipled":
        principled = next(node for node in nodes if node.bl_idname == "ShaderNodeBsdfPrincipled")

    group = nodes.new("ShaderNodeGroup")
    group.node_tree = ensure_wood_group()
    group.location = (-280, 0)
    group.inputs["Base Color"].default_value = color
    links.new(group.outputs["Color"], principled.inputs["Base Color"])
    links.new(group.outputs["Roughness"], principled.inputs["Roughness"])
    links.new(group.outputs["Normal"], principled.inputs["Normal"])
    principled.inputs["Metallic"].default_value = 0.0
    principled.inputs["Coat Weight"].default_value = 0.0
    principled.inputs["Sheen Weight"].default_value = 0.0
    principled.inputs["Emission Strength"].default_value = 0.0
    return material


def is_resting_surface(center_z: float, normal_z: float, slot_z: float) -> bool:
    if normal_z < -0.35 and center_z <= FLOOR_THICKNESS:
        return True
    if normal_z > 0.35 and center_z <= FLOOR_THICKNESS + BEVEL_WIDTH:
        return True
    return normal_z > 0.35 and abs(center_z - slot_z) <= BEVEL_WIDTH * 1.35


def paint_mesh(mesh: bpy.types.Mesh, slot_z: float) -> None:
    for polygon in mesh.polygons:
        polygon.material_index = 1 if is_resting_surface(polygon.center.z, polygon.normal.z, slot_z) else 0
        polygon.use_smooth = True


def add_slot_empties(tray: bpy.types.Object, rectangles: list[tuple[float, float, float, float]], slot_z: float) -> None:
    flat: list[float] = []
    for index, (x0, x1, y0, y1) in enumerate(rectangles):
        center = ((x0 + x1) * 0.5, (y0 + y1) * 0.5, slot_z)
        empty = bpy.data.objects.new(f"KeepSlot_{index}", None)
        empty.empty_display_type = "PLAIN_AXES"
        empty.empty_display_size = 0.012
        empty.parent = tray
        empty.location = center
        bpy.context.collection.objects.link(empty)
        flat.extend(center)
    tray["keepSlotCount"] = SLOT_COUNT
    tray["keepSlots"] = flat


def unwrap(obj: bpy.types.Object) -> None:
    """Неперекрывающиеся UV, чтобы запечённое дерево легло на все грани."""
    bpy.context.view_layer.objects.active = obj
    for candidate in list(bpy.data.objects):
        if candidate is not None:
            candidate.select_set(candidate == obj)
    with bpy.context.temp_override(object=obj, active_object=obj, selected_objects=[obj]):
        bpy.ops.object.mode_set(mode="EDIT")
        bpy.ops.mesh.select_all(action="SELECT")
        bpy.ops.uv.smart_project(island_margin=0.03, scale_to_bounds=True)
        bpy.ops.object.mode_set(mode="OBJECT")
    if not obj.data.uv_layers:
        raise RuntimeError("UV-развёртка не создалась.")


def _bake_image(name: str, colorspace: str) -> bpy.types.Image:
    image = bpy.data.images.new(name, TEXTURE_SIZE, TEXTURE_SIZE, alpha=False, float_buffer=False)
    image.colorspace_settings.name = colorspace
    image.pack()
    return image


def _set_bake_target(material: bpy.types.Material, image: bpy.types.Image) -> None:
    nodes = material.node_tree.nodes
    target = nodes.get("BakeTarget")
    if target is None:
        target = nodes.new("ShaderNodeTexImage")
        target.name = "BakeTarget"
        target.location = (600, -400)
    target.image = image
    for node in nodes:
        node.select = False
    target.select = True
    nodes.active = target


def bake_wood_maps(obj: bpy.types.Object) -> dict[str, bpy.types.Image]:
    """Запекает ноды в карты: в glTF уходит текстура, а не дерево нодов."""
    addon_utils.enable("cycles", default_set=True)
    scene = bpy.context.scene
    previous_engine = scene.render.engine
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = 1
    scene.cycles.use_adaptive_sampling = False
    scene.cycles.use_denoising = False
    scene.render.bake.margin = 16
    scene.render.bake.use_clear = True

    images = {
        "albedo": _bake_image("WoodAlbedo", "sRGB"),
        "roughness": _bake_image("WoodRoughness", "Non-Color"),
        "normal": _bake_image("WoodNormal", "Non-Color"),
    }
    passes = (
        ("albedo", "DIFFUSE", {"pass_filter": {"COLOR"}}),
        ("roughness", "ROUGHNESS", {}),
        ("normal", "NORMAL", {"normal_space": "TANGENT"}),
    )

    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    try:
        for key, bake_type, extra in passes:
            materials = [material for material in obj.data.materials if material is not None]
            if not materials:
                raise RuntimeError("На лотке нет материалов для запекания.")
            for material in materials:
                _set_bake_target(material, images[key])
            with bpy.context.temp_override(object=obj, active_object=obj, selected_objects=[obj]):
                bpy.ops.object.bake(type=bake_type, **extra)
    finally:
        scene.render.engine = previous_engine
    return images


def _image_material(name: str, albedo: bpy.types.Image, roughness: bpy.types.Image, normal: bpy.types.Image) -> bpy.types.Material:
    material = bpy.data.materials.new(name)
    material.roughness = ROUGHNESS
    material.metallic = 0.0
    nodes = material.node_tree.nodes
    links = material.node_tree.links
    principled = next(node for node in nodes if node.bl_idname == "ShaderNodeBsdfPrincipled")

    def tex(image: bpy.types.Image, x: float) -> bpy.types.ShaderNodeTexImage:
        node = nodes.new("ShaderNodeTexImage")
        node.image = image
        node.location = (x, 0)
        return node

    color = tex(albedo, -700)
    rough = tex(roughness, -700)
    rough.location.y = -280
    normal_tex = tex(normal, -700)
    normal_tex.location.y = -560
    normal_map = nodes.new("ShaderNodeNormalMap")
    normal_map.location = (-380, -560)
    links.new(color.outputs["Color"], principled.inputs["Base Color"])
    links.new(rough.outputs["Color"], principled.inputs["Roughness"])
    links.new(normal_tex.outputs["Color"], normal_map.inputs["Color"])
    links.new(normal_map.outputs["Normal"], principled.inputs["Normal"])
    principled.inputs["Metallic"].default_value = 0.0
    principled.inputs["Coat Weight"].default_value = 0.0
    principled.inputs["Sheen Weight"].default_value = 0.0
    return material


def drop_empty_material_slots(mesh: bpy.types.Mesh) -> None:
    for index in range(len(mesh.materials) - 1, -1, -1):
        if mesh.materials[index] is None:
            mesh.materials.pop(index=index)


def strip_bake_targets(obj: bpy.types.Object) -> None:
    for material in obj.data.materials:
        if material is None:
            continue
        target = material.node_tree.nodes.get("BakeTarget")
        if target is not None:
            material.node_tree.nodes.remove(target)


def add_edit_camera() -> None:
    """Камера и свет только в .blend, в glb они не попадают."""
    bpy.ops.object.light_add(type="AREA", location=(0.18, -0.28, 0.36))
    light = bpy.context.active_object
    light.name = "TrayKey"
    light.data.energy = 45
    light.data.size = 0.45
    bpy.ops.object.camera_add(location=(0.26, -0.32, 0.2))
    camera = bpy.context.active_object
    camera.name = "TrayCamera"
    direction = Vector((0.0, -0.02, 0.018)) - camera.location
    camera.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    bpy.context.scene.camera = camera


def save_blend(filepath: str, tray: bpy.types.Object) -> None:
    strip_bake_targets(tray)
    if hasattr(bpy.data, "orphans_purge"):
        bpy.data.orphans_purge(do_recursive=True)
    bpy.context.view_layer.objects.active = tray
    bpy.ops.wm.save_as_mainfile(filepath=filepath, compress=True)


def resolve_export_path() -> str:
    if EXPORT_PATH:
        export_path = bpy.path.abspath(EXPORT_PATH) if EXPORT_PATH.startswith("//") else EXPORT_PATH
        os.makedirs(os.path.dirname(os.path.abspath(export_path)), exist_ok=True)
        return os.path.abspath(export_path)

    try:
        script_dir = os.path.dirname(os.path.abspath(__file__))
    except NameError:
        script_dir = bpy.path.abspath("//") or os.getcwd()

    project_root = os.path.abspath(os.path.join(script_dir, "..", ".."))
    if os.path.isdir(os.path.join(project_root, "Assets")):
        export_dir = os.path.join(project_root, "Assets", "_Project", "Art", "DiceTray")
    else:
        export_dir = os.path.join(script_dir, "export")

    os.makedirs(export_dir, exist_ok=True)
    return os.path.join(export_dir, EXPORT_NAME)


def select_hierarchy(root: bpy.types.Object) -> None:
    bpy.context.view_layer.update()
    for candidate in list(bpy.data.objects):
        if candidate is None or candidate.name not in bpy.context.view_layer.objects:
            continue
        candidate.select_set(False)

    def walk(obj: bpy.types.Object) -> None:
        obj.select_set(True)
        for child in obj.children:
            walk(child)

    walk(root)
    bpy.context.view_layer.objects.active = root


def export_glb(root: bpy.types.Object, filepath: str) -> None:
    addon_utils.enable("io_scene_gltf2", default_set=True)
    if not hasattr(bpy.ops.export_scene, "gltf"):
        raise RuntimeError("Экспортёр glTF 2.0 (io_scene_gltf2) не включился.")

    select_hierarchy(root)
    operator = bpy.ops.export_scene.gltf
    supported = set(operator.get_rna_type().properties.keys())
    kwargs = {
        "filepath": filepath,
        "export_format": "GLB",
        "use_selection": True,
        "export_apply": True,
    }
    optional = {
        "export_yup": True,
        "export_materials": "EXPORT",
        "export_cameras": False,
        "export_lights": False,
        "export_texcoords": True,
        "export_normals": True,
        "export_animations": False,
        "export_extras": True,
    }
    for key, value in optional.items():
        if key in supported:
            kwargs[key] = value

    with bpy.context.temp_override(object=root, active_object=root, selected_objects=[root, *root.children]):
        result = operator(**kwargs)
    if "FINISHED" not in result:
        raise RuntimeError(f"Экспорт glTF завершился со статусом {set(result)}")


def configure_scene() -> None:
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0
    scene.unit_settings.length_unit = "METERS"
    world = scene.world
    if world is not None and world.node_tree is not None:
        background = world.node_tree.nodes.get("Background")
        if background is not None:
            background.inputs["Color"].default_value = (0.85, 0.85, 0.85, 1.0)
            background.inputs["Strength"].default_value = 0.6


def create_dice_tray() -> bpy.types.Object:
    box = layout()
    rectangles = slot_rectangles(box)
    validate_dimensions(box, rectangles)

    mesh = build_open_tray(box)
    wall = make_wood_material("TrayWall", WALL_COLOR)
    floor = make_wood_material("TrayFloor", FLOOR_COLOR)
    mesh.materials.append(wall)
    mesh.materials.append(floor)

    tray = bpy.data.objects.new("DiceTray", mesh)
    bpy.context.collection.objects.link(tray)
    tray.location = (0.0, 0.0, 0.0)
    tray["asset"] = "dice_tray"
    tray["units"] = "meters"
    tray["pedestalSide"] = "-Y"
    bpy.context.view_layer.objects.active = tray

    cutters = add_slot_booleans(tray, rectangles, box["slot_z"])
    add_bevel_all_corners(tray)
    apply_modifiers(tray)
    delete_cutters(cutters)

    paint_mesh(tray.data, box["slot_z"])
    drop_empty_material_slots(tray.data)
    assert_healthy_mesh(tray.data, box["slot_z"], rectangles)
    unwrap(tray)
    add_slot_empties(tray, rectangles, box["slot_z"])
    tray["wallThickness"] = WALL_THICKNESS
    return tray


def main() -> None:
    require_blender_53()
    clear_scene()
    configure_scene()
    tray = create_dice_tray()
    glb_path = resolve_export_path()
    blend_path = os.path.join(os.path.dirname(glb_path), BLEND_NAME)

    maps = bake_wood_maps(tray)
    baked = [
        _image_material("TrayWallBaked", maps["albedo"], maps["roughness"], maps["normal"]),
        _image_material("TrayFloorBaked", maps["albedo"], maps["roughness"], maps["normal"]),
    ]
    original = list(tray.data.materials)
    for index, material in enumerate(baked):
        tray.data.materials[index] = material
    try:
        export_glb(tray, glb_path)
    finally:
        for index, material in enumerate(original):
            tray.data.materials[index] = material
        for material in baked:
            bpy.data.materials.remove(material)

    add_edit_camera()
    save_blend(blend_path, tray)

    pit_width = OUTER_WIDTH - 2.0 * WALL_THICKNESS
    pit_depth = OUTER_DEPTH - WALL_THICKNESS - PEDESTAL_DEPTH
    print(
        f"DiceTray ({bpy.app.version_string}): "
        f"{len(tray.data.polygons)} полигонов, "
        f"борты {WALL_THICKNESS * 1000:.1f} мм, "
        f"яма {pit_width * 1000:.0f}×{pit_depth * 1000:.0f} мм, "
        f"{SLOT_COUNT} ячеек, "
        f"blend → {blend_path}, glb → {glb_path}"
    )


if __name__ == "__main__":
    main()

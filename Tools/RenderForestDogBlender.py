import bpy
import math
import os
from mathutils import Vector

OUTPUT_DIR = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "Assets", "Resources", "Floresta"))
RESOLUTION = 768

MAIN_COL = None
NO_OUTLINE_COL = None


def srgb_to_linear(c):
    res = []
    for v in c:
        if v <= 0.04045:
            res.append(v / 12.92)
        else:
            res.append(((v + 0.055) / 1.055) ** 2.4)
    return tuple(res)


def material(name, rgb, roughness=0.86, emission_boost=0.34):
    lin = srgb_to_linear(rgb)
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*lin, 1.0)
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    bsdf = nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = (*lin, 1.0)
        bsdf.inputs["Roughness"].default_value = roughness
        if "Specular IOR Level" in bsdf.inputs:
            bsdf.inputs["Specular IOR Level"].default_value = 0.14
        elif "Specular" in bsdf.inputs:
            bsdf.inputs["Specular"].default_value = 0.14
        if "Emission Color" in bsdf.inputs:
            bsdf.inputs["Emission Color"].default_value = (*lin, 1.0)
            bsdf.inputs["Emission Strength"].default_value = emission_boost
    return mat


def link_to_collection(obj, outlined=True):
    target_col = MAIN_COL if outlined else NO_OUTLINE_COL
    if target_col is not None and obj.name not in target_col.objects:
        target_col.objects.link(obj)
    for col in list(obj.users_collection):
        if col != target_col:
            col.objects.unlink(obj)


def sphere(name, location, scale, mat, rotation=(0, 0, 0), outlined=True, segments=36, rings=24):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments, ring_count=rings, location=location)
    obj = bpy.context.object
    obj.name = name
    obj.scale = scale
    obj.rotation_euler = rotation
    obj.data.materials.append(mat)
    for face in obj.data.polygons:
        face.use_smooth = True
    link_to_collection(obj, outlined=outlined)
    return obj


def cylinder_between(name, a, b, radius, mat, outlined=True, vertices=24):
    a, b = Vector(a), Vector(b)
    direction = b - a
    bpy.ops.mesh.primitive_cylinder_add(
        vertices=vertices, radius=radius, depth=direction.length, location=(a + b) / 2
    )
    obj = bpy.context.object
    obj.name = name
    obj.rotation_mode = "QUATERNION"
    obj.rotation_quaternion = direction.to_track_quat("Z", "Y")
    obj.data.materials.append(mat)
    for face in obj.data.polygons:
        face.use_smooth = True
    link_to_collection(obj, outlined=outlined)
    return obj


def curve(name, points, bevel_depth, mat, outlined=True, taper_end=0.65):
    data = bpy.data.curves.new(name, "CURVE")
    data.dimensions = "3D"
    data.resolution_u = 20
    data.bevel_depth = bevel_depth
    data.bevel_resolution = 6
    data.use_fill_caps = True
    spline = data.splines.new("BEZIER")
    spline.bezier_points.add(len(points) - 1)
    n = max(1, len(points) - 1)
    for idx, (point, co) in enumerate(zip(spline.bezier_points, points)):
        point.co = co
        point.handle_left_type = "AUTO"
        point.handle_right_type = "AUTO"
        t = idx / float(n)
        point.radius = 1.0 * (1.0 - t) + taper_end * t
    obj = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat)
    link_to_collection(obj, outlined=outlined)
    return obj


def set_common_materials():
    return {
        "ink": material("StorybookInk", (0.21, 0.11, 0.08), emission_boost=0.10),
        "cream": material("WarmCream", (0.99, 0.94, 0.84), emission_boost=0.38),
        "white": material("SoftIvory", (1.00, 0.99, 0.96), emission_boost=0.42),
        "tongue": material("HappyTongue", (0.99, 0.48, 0.58), emission_boost=0.40),
        "blush": material("CheekBlush", (0.99, 0.54, 0.58), emission_boost=0.44),
        "nose": material("DogNose", (0.20, 0.12, 0.10), emission_boost=0.12),
        "eye": material("EspressoEye", (0.14, 0.07, 0.05), emission_boost=0.08),
        "highlight": material("EyeSparkle", (1.00, 1.00, 0.98), emission_boost=0.78),
        "gold": material("MedalGold", (0.99, 0.80, 0.24), emission_boost=0.44),
    }


def add_storybook_eyes(head_center, iris_rgb, brow_mat, m):
    hx, hy, hz = head_center
    iris_mat = material("DogIris", iris_rgb, emission_boost=0.38)
    eye_configs = [
        ("LeftEye", hx - 0.17, hy - 0.43, hz + 0.08, 1.00, 0.06),
        ("RightEye", hx + 0.21, hy - 0.39, hz + 0.08, 0.94, -0.07),
    ]
    for prefix, ex, ey, ez, sc, tilt in eye_configs:
        sphere(f"{prefix}_Rim", (ex, ey + 0.012, ez), (0.120 * sc, 0.055, 0.138 * sc), m["ink"], (0, tilt, 0), outlined=False)
        sphere(f"{prefix}_White", (ex, ey + 0.002, ez), (0.104 * sc, 0.052, 0.120 * sc), m["white"], (0, tilt, 0), outlined=False)
        sphere(f"{prefix}_Iris", (ex + 0.006, ey - 0.014, ez - 0.004), (0.084 * sc, 0.044, 0.100 * sc), iris_mat, (0, tilt, 0), outlined=False)
        sphere(f"{prefix}_Pupil", (ex + 0.008, ey - 0.026, ez - 0.004), (0.058 * sc, 0.036, 0.072 * sc), m["eye"], (0, tilt, 0), outlined=False)
        sphere(f"{prefix}_Glint1", (ex - 0.020 * sc, ey - 0.042, ez + 0.032 * sc), (0.028 * sc, 0.020, 0.030 * sc), m["highlight"], outlined=False)
        sphere(f"{prefix}_Glint2", (ex + 0.024 * sc, ey - 0.040, ez - 0.026 * sc), (0.013 * sc, 0.016, 0.015 * sc), m["highlight"], outlined=False)
        sphere(f"{prefix}_Brow", (ex - 0.008 * sc, ey + 0.010, ez + 0.168 * sc), (0.072 * sc, 0.032, 0.024 * sc), brow_mat, (0, tilt * 1.6, 0), outlined=False)


def cone_leg_between(name, a, b, r_top, r_bot, mat, outlined=True, vertices=24):
    a, b = Vector(a), Vector(b)
    direction = b - a
    bpy.ops.mesh.primitive_cone_add(
        vertices=vertices, radius1=r_top, radius2=r_bot, depth=direction.length, location=(a + b) / 2
    )
    obj = bpy.context.object
    obj.name = name
    obj.rotation_mode = "QUATERNION"
    obj.rotation_quaternion = direction.to_track_quat("Z", "Y")
    obj.data.materials.append(mat)
    for face in obj.data.polygons:
        face.use_smooth = True
    link_to_collection(obj, outlined=outlined)
    return obj


def build_forest_dog(m, variant):
    if variant == 0:
        # Malhado creme/caramelo com coleira e lenço azul-celeste
        coat = material("DogCreamCoat", (0.97, 0.92, 0.83), emission_boost=0.30)
        spot = material("DogCaramelSpot", (0.70, 0.40, 0.19), emission_boost=0.28)
        belly = m["cream"]
        scarf = material("ScarfSky", (0.28, 0.66, 0.93), emission_boost=0.34)
        iris_rgb = (0.38, 0.22, 0.12)
    elif variant == 1:
        # Chocolate aconchegante com peito creme e coleira verde-bosque
        coat = material("DogChocoCoat", (0.55, 0.33, 0.19), emission_boost=0.28)
        spot = material("DogDarkChoco", (0.36, 0.20, 0.12), emission_boost=0.22)
        belly = material("DogChocoBelly", (0.96, 0.88, 0.75), emission_boost=0.34)
        scarf = material("ScarfForest", (0.26, 0.66, 0.38), emission_boost=0.34)
        iris_rgb = (0.44, 0.27, 0.14)
    else:
        # Caramelo dourado fofinho com coleira coral-vermelho
        coat = material("DogHoneyCoat", (0.89, 0.63, 0.34), emission_boost=0.32)
        spot = material("DogChestnutEar", (0.62, 0.36, 0.18), emission_boost=0.26)
        belly = m["cream"]
        scarf = material("ScarfCoral", (0.93, 0.37, 0.39), emission_boost=0.36)
        iris_rgb = (0.34, 0.20, 0.11)

    # Corpo orgânico mais esculpido: peito fofo + dorso suave + quadril arredondado
    sphere("BodyMid", (-0.18, 0.0, 0.86), (0.74, 0.44, 0.46), coat)
    sphere("BodyChest", (0.24, -0.05, 0.92), (0.48, 0.44, 0.47), coat)
    sphere("BodyRump", (-0.54, 0.02, 0.88), (0.44, 0.42, 0.44), coat)
    sphere("ChestFluff", (0.36, -0.14, 0.90), (0.38, 0.36, 0.38), belly, outlined=False)
    sphere("ChestTuft", (0.46, -0.34, 0.84), (0.16, 0.14, 0.16), belly, (0.1, 0.0, -0.2), outlined=False)
    sphere("BackSpot", (-0.34, -0.25, 1.00), (0.33, 0.22, 0.25), spot, (0.1, -0.15, 0.1), outlined=False)
    sphere("RumpSpot", (-0.62, -0.18, 0.88), (0.23, 0.20, 0.22), spot, outlined=False)

    # 4 Patinhas orgânicas com coxas/ombros suaves, perninhas afiladas e patinhas fofas
    leg_configs = [
        (-0.56, 0.14, -0.04),  # Traseira esquerda (fundo)
        (-0.26, -0.14, -0.02), # Traseira direita (frente)
        (0.18, 0.14, 0.03),    # Dianteira esquerda (fundo)
        (0.44, -0.14, 0.04),   # Dianteira direita (frente)
    ]
    for idx, (lx, ly, lean_x) in enumerate(leg_configs):
        leg_mat = spot if (variant == 0 and idx % 2 == 0) else coat
        # Coxa/ombro arredondado integrando ao corpo
        sphere(f"Haunch_{idx}", (lx - lean_x * 0.5, ly, 0.64), (0.19, 0.17, 0.22), leg_mat, outlined=False)
        # Perninha afilada naturalmente
        cone_leg_between(f"Leg_{idx}", (lx, ly, 0.62), (lx + lean_x, ly, 0.16), 0.145, 0.105, leg_mat)
        # Patinha arredondada com dedinhos sutis
        sphere(f"Paw_{idx}", (lx + lean_x + 0.04, ly - 0.02, 0.115), (0.155, 0.145, 0.100), belly)
        sphere(f"Toe_{idx}", (lx + lean_x + 0.12, ly - 0.06, 0.095), (0.065, 0.065, 0.060), belly, outlined=False)

    # Rabinho fofo levantado e alegre com pontinha clara bem contornada
    curve("Tail", [(-0.84, 0.02, 0.94), (-1.18, 0.02, 1.18), (-1.10, 0.02, 1.50)], 0.125, spot, taper_end=0.80)
    sphere("TailTip", (-1.08, 0.02, 1.52), (0.135, 0.125, 0.145), belly, outlined=True)

    # Coleira ajustada ao pescoço + bandaninha triangular charmosa + guizo dourado
    curve(
        "Collar",
        [(0.18, 0.12, 1.16), (0.38, -0.28, 1.14), (0.64, -0.26, 1.16), (0.76, 0.08, 1.20)],
        0.075,
        scarf,
        outlined=True,
        taper_end=0.95,
    )
    # Bandana triangular suave no peito
    bpy.ops.mesh.primitive_cone_add(vertices=20, radius1=0.20, radius2=0.04, depth=0.28, location=(0.50, -0.34, 1.00))
    bandana = bpy.context.object
    bandana.name = "Bandana"
    bandana.rotation_euler = (math.radians(172), math.radians(-14), math.radians(18))
    bandana.scale = (1.15, 0.42, 1.0)
    bandana.data.materials.append(scarf)
    for face in bandana.data.polygons:
        face.use_smooth = True
    link_to_collection(bandana, outlined=True)
    sphere("Medal", (0.50, -0.42, 1.09), (0.082, 0.058, 0.082), m["gold"], outlined=True)

    # Cabeça fofa e expressiva em 3/4 com bochechinhas peludas e topetinho duplo
    hx, hy, hz = (0.54, -0.10, 1.54)
    sphere("Head", (hx, hy, hz), (0.52, 0.47, 0.48), coat)
    sphere("CheekFluffL", (hx - 0.34, hy - 0.16, hz - 0.14), (0.20, 0.18, 0.16), coat, outlined=False)
    sphere("CheekFluffR", (hx + 0.34, hy - 0.10, hz - 0.14), (0.19, 0.17, 0.15), coat, outlined=False)
    sphere("TopTuftA", (hx - 0.06, hy - 0.08, hz + 0.44), (0.13, 0.11, 0.11), coat, (0.0, -0.32, 0.0))
    sphere("TopTuftB", (hx + 0.05, hy - 0.08, hz + 0.43), (0.10, 0.09, 0.09), coat, (0.0, 0.38, 0.0))
    # Mancha fofa sobre o olho esquerdo
    sphere("EyePatch", (hx - 0.19, hy - 0.33, hz + 0.08), (0.21, 0.14, 0.21), spot, (0, 0.18, 0), outlined=False)

    # Orelhas caídas macias e volumosas com leve curvatura
    sphere("EarLeft", (hx - 0.46, hy + 0.02, hz - 0.04), (0.20, 0.15, 0.37), spot, (0.08, 0.26, 0.12))
    sphere("EarRight", (hx + 0.46, hy + 0.12, hz - 0.04), (0.19, 0.14, 0.35), spot, (0.08, -0.26, -0.12))

    # Focinho fofo creme, narizinho arredondado, sorriso e linguinha rosada
    mx, my, mz = (hx + 0.04, hy - 0.39, hz - 0.12)
    sphere("Muzzle", (mx, my, mz), (0.27, 0.22, 0.185), belly)
    sphere("Nose", (mx + 0.01, my - 0.20, mz + 0.06), (0.092, 0.062, 0.068), m["nose"], outlined=False)
    sphere("NoseShine", (mx - 0.02, my - 0.245, mz + 0.082), (0.024, 0.016, 0.016), m["highlight"], outlined=False)
    curve("SmileL", [(mx + 0.01, my - 0.18, mz - 0.01), (mx - 0.07, my - 0.20, mz - 0.07), (mx - 0.15, my - 0.17, mz - 0.03)], 0.016, m["ink"], outlined=False, taper_end=1.0)
    curve("SmileR", [(mx + 0.01, my - 0.18, mz - 0.01), (mx + 0.09, my - 0.20, mz - 0.07), (mx + 0.16, my - 0.17, mz - 0.03)], 0.016, m["ink"], outlined=False, taper_end=1.0)
    sphere("Tongue", (mx + 0.01, my - 0.20, mz - 0.11), (0.070, 0.042, 0.084), m["tongue"], (0.25, 0, 0), outlined=False)

    # Bochechas rosadas e olhos brilhantes
    sphere("BlushL", (hx - 0.28, hy - 0.39, hz - 0.09), (0.082, 0.04, 0.048), m["blush"], outlined=False)
    sphere("BlushR", (hx + 0.31, hy - 0.34, hz - 0.09), (0.078, 0.04, 0.048), m["blush"], outlined=False)
    add_storybook_eyes((hx, hy, hz), iris_rgb, spot, m)


def setup_scene(name):
    global MAIN_COL, NO_OUTLINE_COL
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    for datablocks in (bpy.data.materials, bpy.data.meshes, bpy.data.curves, bpy.data.cameras, bpy.data.lights, bpy.data.collections):
        for block in list(datablocks):
            if block.users == 0:
                datablocks.remove(block)

    scene = bpy.context.scene
    MAIN_COL = bpy.data.collections.new("OutlinedBody")
    NO_OUTLINE_COL = bpy.data.collections.new("PaintedMarkings")
    scene.collection.children.link(MAIN_COL)
    scene.collection.children.link(NO_OUTLINE_COL)

    scene.render.engine = "CYCLES"
    scene.cycles.samples = 24
    scene.render.resolution_x = RESOLUTION
    scene.render.resolution_y = RESOLUTION
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.render.film_transparent = True
    scene.view_settings.view_transform = "Standard"
    scene.render.image_settings.color_depth = "8"

    scene.render.use_freestyle = True
    bpy.context.view_layer.use_freestyle = True
    line_set = bpy.context.view_layer.freestyle_settings.linesets[0]
    line_set.linestyle.color = srgb_to_linear((0.22, 0.11, 0.07))
    line_set.linestyle.thickness = 2.6
    line_set.select_silhouette = True
    line_set.select_border = False
    line_set.select_crease = False
    line_set.select_by_collection = True
    line_set.collection = MAIN_COL
    line_set.collection_negation = "INCLUSIVE"

    camera_data = bpy.data.cameras.new("Sprite camera")
    camera = bpy.data.objects.new("Sprite camera", camera_data)
    scene.collection.objects.link(camera)
    camera.location = (0.0, -12.0, 1.38)
    target = Vector((0.0, 0.0, 1.02))
    camera.rotation_euler = (target - Vector(camera.location)).to_track_quat("-Z", "Y").to_euler()
    camera_data.type = "ORTHO"
    camera_data.ortho_scale = 3.20
    scene.camera = camera

    def area(light_name, location, energy, size, rgb):
        light_data = bpy.data.lights.new(light_name, "AREA")
        light_data.energy = energy
        light_data.shape = "DISK"
        light_data.size = size
        light_data.color = srgb_to_linear(rgb)
        light_obj = bpy.data.objects.new(light_name, light_data)
        scene.collection.objects.link(light_obj)
        light_obj.location = location
        light_obj.rotation_euler = (Vector((0, 0, 1.0)) - Vector(location)).to_track_quat("-Z", "Y").to_euler()

    area("WarmKey", (-3.2, -6.5, 5.5), 520, 5.0, (1.0, 0.95, 0.88))
    area("FrontFill", (3.5, -6.0, 3.0), 350, 5.0, (0.96, 0.97, 1.0))
    area("TopRim", (0.5, 2.5, 5.5), 320, 4.0, (1.0, 0.93, 0.78))

    world = bpy.data.worlds.get("Soft studio world") or bpy.data.worlds.new("Soft studio world")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (*srgb_to_linear((0.92, 0.90, 0.86)), 1.0)
        bg.inputs["Strength"].default_value = 0.45

    scene.render.filepath = os.path.join(OUTPUT_DIR, name + ".png")


os.makedirs(OUTPUT_DIR, exist_ok=True)
for idx in range(3):
    setup_scene(f"animal_cachorro_{idx}")
    mats = set_common_materials()
    build_forest_dog(mats, idx)
    bpy.ops.render.render(write_still=True)

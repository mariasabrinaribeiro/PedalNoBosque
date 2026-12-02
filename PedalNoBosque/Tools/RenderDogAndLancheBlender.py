import bpy
import bmesh
import math
import os
import numpy as np
from mathutils import Vector, Euler

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
OUTPUT_DIR = os.path.abspath(os.path.join(SCRIPT_DIR, "..", "Assets", "Resources", "Floresta"))

DOG_RESOLUTION = 768
FOOD_RESOLUTION = 512

MAIN_COL = None
NO_OUTLINE_COL = None


def srgb_to_linear_scalar(v):
    if v <= 0.04045:
        return v / 12.92
    return ((v + 0.055) / 1.055) ** 2.4


def srgb_to_linear(c):
    return tuple(srgb_to_linear_scalar(v) for v in c)


def linear_to_srgb_array(arr):
    arr = np.clip(arr, 0.0, 1.0)
    return np.where(arr <= 0.0031308, arr * 12.92, 1.055 * np.power(arr, 1.0 / 2.4) - 0.055)


def storybook_material(
    name,
    base_rgb,
    shadow_rgb=None,
    roughness=0.80,
    specular=0.18,
    emission_boost=0.22,
    sheen=0.0,
    coat=0.0,
    gradient_z=None,
):
    """Cria material estilizado de livro ilustrado com profundidade suave e cores quentes."""
    lin_base = srgb_to_linear(base_rgb)
    if shadow_rgb is None:
        shadow_rgb = tuple(max(0.0, c * 0.78) for c in base_rgb)
    lin_shadow = srgb_to_linear(shadow_rgb)

    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*lin_base, 1.0)
    mat.use_nodes = True
    nt = mat.node_tree
    nodes = nt.nodes
    links = nt.links

    bsdf = nodes.get("Principled BSDF")
    if bsdf is None:
        return mat

    # Mistura suave de sombra/AO (ou gradiente vertical) para visual pintado à mão
    ao = nodes.new("ShaderNodeAmbientOcclusion")
    ao.samples = 8
    ao.inputs["Distance"].default_value = 0.45

    mix_col = nodes.new("ShaderNodeMix")
    mix_col.data_type = "RGBA"
    mix_col.inputs["A"].default_value = (*lin_shadow, 1.0)
    mix_col.inputs["B"].default_value = (*lin_base, 1.0)

    if gradient_z is not None:
        z_low, z_high = gradient_z
        geom = nodes.new("ShaderNodeNewGeometry")
        sep = nodes.new("ShaderNodeSeparateXYZ")
        map_r = nodes.new("ShaderNodeMapRange")
        map_r.clamp = True
        map_r.inputs["From Min"].default_value = z_low
        map_r.inputs["From Max"].default_value = z_high
        links.new(geom.outputs["Position"], sep.inputs["Vector"])
        links.new(sep.outputs["Z"], map_r.inputs["Value"])

        # Combina gradiente vertical + AO
        mult = nodes.new("ShaderNodeMath")
        mult.operation = "MULTIPLY"
        links.new(map_r.outputs["Result"], mult.inputs[0])
        links.new(ao.outputs["AO"], mult.inputs[1])
        links.new(mult.outputs["Value"], mix_col.inputs["Factor"])
    else:
        links.new(ao.outputs["AO"], mix_col.inputs["Factor"])

    links.new(mix_col.outputs["Result"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = roughness
    if "Specular IOR Level" in bsdf.inputs:
        bsdf.inputs["Specular IOR Level"].default_value = specular
    if "Sheen Weight" in bsdf.inputs and sheen > 0.0:
        bsdf.inputs["Sheen Weight"].default_value = sheen
        if "Sheen Roughness" in bsdf.inputs:
            bsdf.inputs["Sheen Roughness"].default_value = 0.65
    if "Coat Weight" in bsdf.inputs and coat > 0.0:
        bsdf.inputs["Coat Weight"].default_value = coat
        if "Coat Roughness" in bsdf.inputs:
            bsdf.inputs["Coat Roughness"].default_value = 0.18
    if "Emission Color" in bsdf.inputs:
        links.new(mix_col.outputs["Result"], bsdf.inputs["Emission Color"])
        bsdf.inputs["Emission Strength"].default_value = emission_boost

    return mat


def link_to_collection(obj, outlined=True):
    target_col = MAIN_COL if outlined else NO_OUTLINE_COL
    if target_col is not None and obj.name not in target_col.objects:
        target_col.objects.link(obj)
    for col in list(obj.users_collection):
        if col != target_col:
            col.objects.unlink(obj)


def smooth_shade(obj):
    if obj.type == "MESH":
        for poly in obj.data.polygons:
            poly.use_smooth = True


def add_subsurf(obj, levels=2):
    mod = obj.modifiers.new("Subsurf", "SUBSURF")
    mod.levels = levels
    mod.render_levels = levels
    return mod


def sphere(name, location, scale, mat, rotation=(0, 0, 0), outlined=True, segments=36, rings=24):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments, ring_count=rings, location=location)
    obj = bpy.context.object
    obj.name = name
    obj.scale = scale
    obj.rotation_euler = rotation
    obj.data.materials.append(mat)
    smooth_shade(obj)
    link_to_collection(obj, outlined=outlined)
    return obj


def capsule_between(name, a, b, r_a, r_b, mat, outlined=True, vertices=28):
    a_v, b_v = Vector(a), Vector(b)
    direction = b_v - a_v
    bpy.ops.mesh.primitive_cone_add(
        vertices=vertices, radius1=r_a, radius2=r_b, depth=direction.length, location=(a_v + b_v) * 0.5
    )
    obj = bpy.context.object
    obj.name = name
    obj.rotation_mode = "QUATERNION"
    obj.rotation_quaternion = direction.to_track_quat("Z", "Y")
    obj.data.materials.append(mat)
    smooth_shade(obj)
    link_to_collection(obj, outlined=outlined)
    return obj


def bezier_tube(name, points, bevel_depth, mat, radii=None, outlined=True, resolution=24, fill_caps=True):
    data = bpy.data.curves.new(name, "CURVE")
    data.dimensions = "3D"
    data.resolution_u = resolution
    data.bevel_depth = bevel_depth
    data.bevel_resolution = 8
    data.use_fill_caps = fill_caps
    spline = data.splines.new("BEZIER")
    spline.bezier_points.add(len(points) - 1)
    for idx, (pt, co) in enumerate(zip(spline.bezier_points, points)):
        pt.co = co
        pt.handle_left_type = "AUTO"
        pt.handle_right_type = "AUTO"
        if radii is not None:
            pt.radius = radii[idx]
    obj = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat)
    link_to_collection(obj, outlined=outlined)
    return obj


def build_metaball_mesh(name, elements, mat, resolution=0.042, threshold=0.6, outlined=True):
    """Cria forma orgânica 100% contínua (sem costuras entre esferas) via Metaball -> Mesh suavizado."""
    mb_data = bpy.data.metaballs.new(name + "_MB")
    mb_data.resolution = resolution
    mb_data.render_resolution = resolution
    mb_data.threshold = threshold
    mb_obj = bpy.data.objects.new(name, mb_data)
    bpy.context.collection.objects.link(mb_obj)

    for el in elements:
        e = mb_data.elements.new()
        e.type = el.get("type", "ELLIPSOID")
        e.co = el["co"]
        e.radius = el.get("radius", 0.5)
        if "size" in el:
            e.size_x, e.size_y, e.size_z = el["size"]
        if "rot" in el:
            e.rotation = Euler(el["rot"]).to_quaternion()
        if el.get("negative", False):
            e.use_negative = True

    bpy.context.view_layer.update()
    bpy.ops.object.select_all(action="DESELECT")
    mb_obj.select_set(True)
    bpy.context.view_layer.objects.active = mb_obj
    bpy.ops.object.convert(target="MESH")
    mesh_obj = bpy.context.object
    mesh_obj.name = name

    # Suavização leve para remover qualquer faceta do marching cubes
    smooth_mod = mesh_obj.modifiers.new("Smooth", "SMOOTH")
    smooth_mod.factor = 0.55
    smooth_mod.iterations = 4
    bpy.ops.object.modifier_apply(modifier=smooth_mod.name)

    mesh_obj.data.materials.append(mat)
    smooth_shade(mesh_obj)
    link_to_collection(mesh_obj, outlined=outlined)
    return mesh_obj


def setup_base_scene(resolution, ortho_scale, cam_loc, cam_target, outline_thickness=3.0, samples=36):
    global MAIN_COL, NO_OUTLINE_COL
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    for datablocks in (
        bpy.data.materials,
        bpy.data.meshes,
        bpy.data.curves,
        bpy.data.metaballs,
        bpy.data.cameras,
        bpy.data.lights,
        bpy.data.collections,
    ):
        for block in list(datablocks):
            if block.users == 0:
                datablocks.remove(block)

    scene = bpy.context.scene
    MAIN_COL = bpy.data.collections.new("OutlinedBody")
    NO_OUTLINE_COL = bpy.data.collections.new("PaintedMarkings")
    scene.collection.children.link(MAIN_COL)
    scene.collection.children.link(NO_OUTLINE_COL)

    scene.render.engine = "CYCLES"
    scene.cycles.samples = samples
    scene.cycles.use_denoising = True
    scene.render.resolution_x = resolution
    scene.render.resolution_y = resolution
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.render.image_settings.color_depth = "8"
    scene.render.film_transparent = True
    scene.view_settings.view_transform = "Standard"
    scene.view_settings.look = "None"
    scene.view_settings.exposure = 0.05

    scene.render.use_freestyle = True
    bpy.context.view_layer.use_freestyle = True
    line_set = bpy.context.view_layer.freestyle_settings.linesets[0]
    line_set.linestyle.color = srgb_to_linear((0.23, 0.11, 0.06))
    line_set.linestyle.thickness = outline_thickness
    line_set.linestyle.caps = "ROUND"
    line_set.select_silhouette = True
    line_set.select_border = False
    line_set.select_crease = False
    line_set.select_by_collection = True
    line_set.collection = MAIN_COL
    line_set.collection_negation = "INCLUSIVE"

    cam_data = bpy.data.cameras.new("SpriteCam")
    cam = bpy.data.objects.new("SpriteCam", cam_data)
    scene.collection.objects.link(cam)
    cam.location = cam_loc
    cam.rotation_euler = (Vector(cam_target) - Vector(cam_loc)).to_track_quat("-Z", "Y").to_euler()
    cam_data.type = "ORTHO"
    cam_data.ortho_scale = ortho_scale
    scene.camera = cam

    def add_area(light_name, loc, target, energy, size, rgb):
        ld = bpy.data.lights.new(light_name, "AREA")
        ld.energy = energy
        ld.shape = "DISK"
        ld.size = size
        ld.color = srgb_to_linear(rgb)
        lo = bpy.data.objects.new(light_name, ld)
        scene.collection.objects.link(lo)
        lo.location = loc
        lo.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()

    add_area("WarmKey", (-3.8, -6.2, 6.2), cam_target, 620, 5.2, (1.00, 0.95, 0.87))
    add_area("SoftFill", (4.2, -5.8, 3.2), cam_target, 340, 5.8, (0.94, 0.96, 1.00))
    add_area("GoldenRim", (0.8, 3.4, 5.2), cam_target, 360, 4.2, (1.00, 0.91, 0.72))

    world = bpy.data.worlds.get("StorybookWorld") or bpy.data.worlds.new("StorybookWorld")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (*srgb_to_linear((0.94, 0.91, 0.86)), 1.0)
        bg.inputs["Strength"].default_value = 0.42

    return scene


# ==============================================================================
# 1. CACHORRINHO DA TRILHA (Sentado fofo em 3/4, estilo storybook como o gato!)
# ==============================================================================

def add_puppy_eyes(hx, hy, hz, iris_rgb, brow_mat, mats):
    iris_mat = storybook_material(
        "PuppyIris", iris_rgb, tuple(c * 0.65 for c in iris_rgb), roughness=0.22, specular=0.6, emission_boost=0.28, coat=0.6
    )
    eye_configs = [
        ("EyeL", hx - 0.19, hy - 0.44, hz + 0.08, 1.04, 0.07),
        ("EyeR", hx + 0.19, hy - 0.42, hz + 0.08, 0.98, -0.07),
    ]
    for prefix, ex, ey, ez, sc, tilt in eye_configs:
        # Delineado escuro + cílio suave em cima
        sphere(f"{prefix}_Rim", (ex, ey + 0.014, ez + 0.004), (0.128 * sc, 0.055, 0.146 * sc), mats["ink"], (0, tilt, 0), outlined=False)
        sphere(f"{prefix}_White", (ex, ey + 0.002, ez), (0.112 * sc, 0.052, 0.128 * sc), mats["white"], (0, tilt, 0), outlined=False)
        sphere(f"{prefix}_Iris", (ex + 0.005, ey - 0.016, ez - 0.006), (0.092 * sc, 0.044, 0.108 * sc), iris_mat, (0, tilt, 0), outlined=False)
        sphere(f"{prefix}_Pupil", (ex + 0.008, ey - 0.028, ez - 0.006), (0.062 * sc, 0.036, 0.076 * sc), mats["eye"], (0, tilt, 0), outlined=False)
        sphere(f"{prefix}_GlintBig", (ex - 0.024 * sc, ey - 0.046, ez + 0.038 * sc), (0.032 * sc, 0.020, 0.034 * sc), mats["highlight"], outlined=False)
        sphere(f"{prefix}_GlintSmall", (ex + 0.026 * sc, ey - 0.044, ez - 0.028 * sc), (0.015 * sc, 0.015, 0.016 * sc), mats["highlight"], outlined=False)
        # Sobrancelha fofa inclinada
        sphere(f"{prefix}_Brow", (ex - 0.010 * sc, ey + 0.004, ez + 0.178 * sc), (0.074 * sc, 0.032, 0.026 * sc), brow_mat, (0, tilt * 1.9, 0), outlined=False)


def build_sculpted_ear(name, side, head_center, ear_mat, inner_mat):
    """Orelha caída macia e levemente curvada (subdividida, sem aspecto rígido de esfera)."""
    hx, hy, hz = head_center
    bm = bmesh.new()
    # Cria uma pá orgânica que afunila na raiz e arredonda na ponta
    rings = [
        (0.00, 0.13, 0.07, 0.00, 0.00),
        (-0.14, 0.19, 0.09, 0.09 * side, -0.02),
        (-0.34, 0.22, 0.09, 0.16 * side, -0.05),
        (-0.54, 0.19, 0.08, 0.18 * side, -0.04),
        (-0.68, 0.11, 0.05, 0.15 * side, -0.01),
    ]
    n_seg = 12
    ring_verts = []
    for z, rx, ry, ox, oy in rings:
        verts = []
        for i in range(n_seg):
            ang = 2.0 * math.pi * i / n_seg
            vx = ox + math.cos(ang) * rx
            vy = oy + math.sin(ang) * ry
            verts.append(bm.verts.new((vx, vy, z)))
        ring_verts.append(verts)

    for r in range(len(ring_verts) - 1):
        for i in range(n_seg):
            ni = (i + 1) % n_seg
            bm.faces.new((ring_verts[r][i], ring_verts[r][ni], ring_verts[r + 1][ni], ring_verts[r + 1][i]))

    # Fecha topo e ponta
    top_center = bm.verts.new((0.0, 0.0, 0.06))
    bot_center = bm.verts.new((0.14 * side, -0.01, -0.73))
    for i in range(n_seg):
        ni = (i + 1) % n_seg
        bm.faces.new((top_center, ring_verts[0][ni], ring_verts[0][i]))
        bm.faces.new((bot_center, ring_verts[-1][i], ring_verts[-1][ni]))

    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.location = (hx + 0.41 * side, hy + 0.02 + (0.04 if side > 0 else 0.0), hz + 0.24)
    obj.rotation_euler = (math.radians(6), math.radians(-10 * side), math.radians(-12 * side))
    obj.data.materials.append(ear_mat)
    add_subsurf(obj, 2)
    smooth_shade(obj)
    link_to_collection(obj, outlined=True)
    return obj


def build_puppy_variant(variant):
    mats = {
        "ink": storybook_material("PuppyInk", (0.21, 0.10, 0.07), (0.14, 0.06, 0.04), roughness=0.88, emission_boost=0.08),
        "cream": storybook_material("PuppyCream", (0.99, 0.94, 0.84), (0.90, 0.81, 0.68), roughness=0.84, sheen=0.32, emission_boost=0.28),
        "white": storybook_material("PuppyWhite", (1.00, 0.99, 0.97), (0.92, 0.90, 0.88), roughness=0.35, emission_boost=0.45),
        "tongue": storybook_material("PuppyTongue", (0.99, 0.45, 0.56), (0.84, 0.28, 0.40), roughness=0.42, specular=0.40, emission_boost=0.30, coat=0.35),
        "blush": storybook_material("PuppyBlush", (0.99, 0.56, 0.58), (0.92, 0.42, 0.46), roughness=0.90, emission_boost=0.38),
        "nose": storybook_material("PuppyNose", (0.20, 0.11, 0.09), (0.10, 0.05, 0.04), roughness=0.24, specular=0.65, emission_boost=0.08, coat=0.7),
        "eye": storybook_material("PuppyEye", (0.12, 0.06, 0.04), (0.06, 0.03, 0.02), roughness=0.14, specular=0.75, emission_boost=0.05, coat=0.8),
        "highlight": storybook_material("PuppySparkle", (1.00, 1.00, 0.99), (1.00, 1.00, 0.99), roughness=0.10, emission_boost=0.90),
        "gold": storybook_material("PuppyGold", (1.00, 0.82, 0.24), (0.82, 0.56, 0.10), roughness=0.25, specular=0.72, emission_boost=0.32, coat=0.5),
    }

    if variant == 0:
        # Malhado Creme & Caramelo + Bandana Azul-Celeste
        coat = storybook_material("CoatCream", (0.97, 0.92, 0.82), (0.85, 0.76, 0.62), roughness=0.84, sheen=0.35, emission_boost=0.24, gradient_z=(0.1, 2.2))
        spot = storybook_material("SpotCaramel", (0.76, 0.44, 0.20), (0.56, 0.28, 0.12), roughness=0.82, sheen=0.30, emission_boost=0.20)
        belly = mats["cream"]
        scarf = storybook_material("ScarfBlue", (0.24, 0.64, 0.94), (0.14, 0.44, 0.74), roughness=0.72, emission_boost=0.28)
        iris_rgb = (0.42, 0.24, 0.12)
    elif variant == 1:
        # Chocolate Aconchegante & Creme + Bandana Verde-Bosque
        coat = storybook_material("CoatChoco", (0.60, 0.36, 0.21), (0.42, 0.23, 0.12), roughness=0.82, sheen=0.34, emission_boost=0.20, gradient_z=(0.1, 2.2))
        spot = storybook_material("SpotDarkChoco", (0.39, 0.21, 0.12), (0.25, 0.13, 0.07), roughness=0.84, sheen=0.28, emission_boost=0.16)
        belly = storybook_material("BellyWarm", (0.97, 0.89, 0.76), (0.84, 0.72, 0.56), roughness=0.84, sheen=0.32, emission_boost=0.26)
        scarf = storybook_material("ScarfGreen", (0.26, 0.68, 0.38), (0.16, 0.48, 0.25), roughness=0.72, emission_boost=0.26)
        iris_rgb = (0.50, 0.30, 0.14)
    else:
        # Tricolor Mel & Castanho + Bandana Coral-Alegre
        coat = storybook_material("CoatHoney", (0.91, 0.64, 0.33), (0.72, 0.44, 0.18), roughness=0.82, sheen=0.36, emission_boost=0.24, gradient_z=(0.1, 2.2))
        spot = storybook_material("SpotChestnut", (0.54, 0.30, 0.16), (0.36, 0.18, 0.09), roughness=0.84, sheen=0.28, emission_boost=0.18)
        belly = mats["cream"]
        scarf = storybook_material("ScarfCoral", (0.94, 0.34, 0.38), (0.72, 0.20, 0.24), roughness=0.72, emission_boost=0.28)
        iris_rgb = (0.38, 0.22, 0.11)

    # 1) Corpo sentado orgânico e contínuo (Metaball -> Mesh sem emendas!)
    # Pose elegante em 3/4 virado para a direita/frente (como o gatinho do jogo)
    body_elements = [
        # Quadril sentado arredondado atrás-esquerda
        {"co": (-0.36, 0.08, 0.52), "radius": 0.62, "size": (0.86, 0.76, 0.78)},
        # Coxa dobrada sentada à esquerda
        {"co": (-0.42, -0.14, 0.44), "radius": 0.46, "size": (0.78, 0.68, 0.76)},
        # Tronco inclinado para cima (postura alerta e simpática)
        {"co": (-0.06, 0.02, 0.72), "radius": 0.56, "size": (0.78, 0.72, 0.88)},
        # Peito cheio
        {"co": (0.18, -0.06, 0.94), "radius": 0.52, "size": (0.78, 0.74, 0.80)},
        # Pescoço suave conectando ao crânio
        {"co": (0.24, -0.06, 1.24), "radius": 0.36, "size": (0.76, 0.72, 0.78)},
    ]
    build_metaball_mesh("PuppyBody", body_elements, coat, resolution=0.045, threshold=0.62, outlined=True)

    # Manchinha fofa no dorso/quadril (rente à superfície, sem contorno)
    sphere("BackPatch", (-0.44, -0.18, 0.64), (0.30, 0.22, 0.24), spot, (0.1, -0.22, 0.18), outlined=False)

    # Peitinho creme peludinho (3 tufos suaves integrados)
    sphere("ChestCreamMain", (0.28, -0.25, 0.92), (0.34, 0.28, 0.36), belly, (0.12, 0.0, -0.15), outlined=False)
    sphere("ChestTuftL", (0.14, -0.36, 0.86), (0.14, 0.11, 0.16), belly, (0.15, 0.15, 0.0), outlined=False)
    sphere("ChestTuftR", (0.38, -0.34, 0.84), (0.14, 0.11, 0.16), belly, (0.15, -0.18, 0.0), outlined=False)
    sphere("ChestTuftMid", (0.27, -0.40, 0.74), (0.15, 0.10, 0.14), belly, (0.2, 0.0, 0.0), outlined=False)

    # 2) Patinhas dianteiras sentadas juntas + patinha traseira dobrada (com dedinhos fofos!)
    front_legs = [
        ("FrontLegL", (0.04, -0.14, 0.78), (0.08, -0.22, 0.16), coat),
        ("FrontLegR", (0.38, -0.16, 0.78), (0.40, -0.24, 0.16), spot if variant == 0 else coat),
    ]
    for lname, top_p, bot_p, lmat in front_legs:
        capsule_between(lname, top_p, bot_p, 0.15, 0.115, lmat, outlined=True)
        # Patinha arredondada apoiada no chão (Z base ~ 0.05)
        px, py, pz = bot_p[0] + 0.05, bot_p[1] - 0.06, 0.125
        sphere(f"{lname}_Paw", (px, py, pz), (0.165, 0.155, 0.095), belly, outlined=True)
        # 3 dedinhos delicados
        for ti, dx in enumerate((-0.075, 0.0, 0.075)):
            sphere(f"{lname}_Toe{ti}", (px + dx * 0.85, py - 0.11, pz - 0.015), (0.052, 0.055, 0.052), belly, outlined=False)

    # Patinha traseira sentada apoiada ao lado esquerdo
    sphere("BackPaw", (-0.36, -0.34, 0.13), (0.18, 0.16, 0.10), belly, (0.0, 0.0, 0.25), outlined=True)
    for ti, dx in enumerate((-0.07, 0.01, 0.08)):
        sphere(f"BackToe{ti}", (-0.32 + dx, -0.45, 0.115), (0.050, 0.052, 0.048), belly, outlined=False)

    # 3) Rabinho fofo curvado e abanando alegre atrás
    bezier_tube(
        "Tail",
        [(-0.74, 0.08, 0.44), (-1.04, 0.08, 0.68), (-1.12, 0.06, 1.02), (-0.98, 0.04, 1.24)],
        bevel_depth=0.135,
        mat=spot,
        radii=[0.78, 1.05, 1.00, 0.68],
        outlined=True,
    )
    sphere("TailTip", (-0.97, 0.04, 1.25), (0.14, 0.12, 0.14), belly, outlined=True)

    # 4) Coleira limpa + Bandana de explorador bem posicionada fora do peito + Medalhinha dourada
    bezier_tube(
        "Collar",
        [(0.02, 0.10, 1.21), (0.14, -0.28, 1.15), (0.40, -0.28, 1.16), (0.50, 0.08, 1.22)],
        bevel_depth=0.068,
        mat=scarf,
        radii=[0.9, 1.0, 1.0, 0.9],
        outlined=True,
    )
    # Bandana triangular suave na frente da coleira (sem clipping!)
    bpy.ops.mesh.primitive_cone_add(vertices=24, radius1=0.22, radius2=0.035, depth=0.30, location=(0.28, -0.40, 1.01))
    bandana = bpy.context.object
    bandana.name = "Bandana"
    bandana.rotation_euler = (math.radians(176), math.radians(-4), math.radians(6))
    bandana.scale = (1.10, 0.36, 1.00)
    bandana.data.materials.append(scarf)
    add_subsurf(bandana, 1)
    smooth_shade(bandana)
    link_to_collection(bandana, outlined=True)
    sphere("GoldTag", (0.28, -0.48, 1.11), (0.080, 0.052, 0.080), mats["gold"], outlined=True)

    # 5) Cabeça orgânica contínua (Metaball -> Mesh com bochechinhas fofas + topetinho)
    hx, hy, hz = (0.28, -0.08, 1.66)
    head_elements = [
        {"co": (hx, hy, hz + 0.04), "radius": 0.56, "size": (0.94, 0.88, 0.88)},
        # Bochechinhas fofas mais largas na base do rosto (visual adorável de filhote!)
        {"co": (hx - 0.28, hy - 0.10, hz - 0.12), "radius": 0.32, "size": (0.88, 0.82, 0.76)},
        {"co": (hx + 0.28, hy - 0.08, hz - 0.12), "radius": 0.31, "size": (0.88, 0.82, 0.76)},
        # Topetinho fofo no alto da cabeça
        {"co": (hx - 0.04, hy - 0.06, hz + 0.48), "radius": 0.18, "size": (0.85, 0.75, 0.78)},
    ]
    build_metaball_mesh("PuppyHead", head_elements, coat, resolution=0.036, threshold=0.60, outlined=True)

    # Mancha carismática ao redor do olho esquerdo
    sphere("EyePatch", (hx - 0.20, hy - 0.34, hz + 0.08), (0.22, 0.15, 0.22), spot, (0.0, 0.16, 0.0), outlined=False)

    # 6) Orelhas caídas esculpidas e expressivas
    build_sculpted_ear("EarLeft", -1.0, (hx, hy, hz), spot, mats["cream"])
    build_sculpted_ear("EarRight", 1.0, (hx, hy, hz), spot, mats["cream"])

    # 7) Focinho creme arredondado, narizinho brilhante, sorriso e linguinha rosada
    mx, my, mz = (hx + 0.02, hy - 0.42, hz - 0.12)
    sphere("MuzzleBase", (mx, my, mz), (0.265, 0.21, 0.175), belly, outlined=True)
    sphere("MuzzleCheekL", (mx - 0.10, my - 0.09, mz - 0.02), (0.12, 0.10, 0.095), belly, outlined=False)
    sphere("MuzzleCheekR", (mx + 0.10, my - 0.09, mz - 0.02), (0.12, 0.10, 0.095), belly, outlined=False)

    sphere("Nose", (mx, my - 0.20, mz + 0.068), (0.095, 0.064, 0.070), mats["nose"], outlined=False)
    sphere("NoseShine", (mx - 0.026, my - 0.252, mz + 0.092), (0.026, 0.016, 0.016), mats["highlight"], outlined=False)

    bezier_tube(
        "SmileL",
        [(mx, my - 0.19, mz + 0.005), (mx - 0.065, my - 0.215, mz - 0.060), (mx - 0.145, my - 0.18, mz - 0.022)],
        bevel_depth=0.016,
        mat=mats["ink"],
        outlined=False,
    )
    bezier_tube(
        "SmileR",
        [(mx, my - 0.19, mz + 0.005), (mx + 0.065, my - 0.215, mz - 0.060), (mx + 0.145, my - 0.18, mz - 0.022)],
        bevel_depth=0.016,
        mat=mats["ink"],
        outlined=False,
    )
    sphere("Tongue", (mx, my - 0.21, mz - 0.105), (0.072, 0.044, 0.088), mats["tongue"], (0.24, 0.0, 0.0), outlined=False)

    # Bochechinhas rosadas e olhos grandes brilhantes
    sphere("BlushL", (hx - 0.30, hy - 0.40, hz - 0.10), (0.084, 0.042, 0.048), mats["blush"], outlined=False)
    sphere("BlushR", (hx + 0.30, hy - 0.38, hz - 0.10), (0.080, 0.042, 0.048), mats["blush"], outlined=False)
    add_puppy_eyes(hx, hy, hz, iris_rgb, spot, mats)


# ==============================================================================
# 2. LANCHES DO BOSQUE NO BLENDER (Sanduíche Gourmet + Hot Dog Caprichado)
# ==============================================================================

def create_wavy_lettuce_ring(name, z_height, mat):
    """Folha de alface crespa orgânica com babados senoidais ao redor do sanduíche."""
    bm = bmesh.new()
    n_u = 48
    n_v = 4
    r_inner = 0.42
    r_outer = 1.06
    grid = []
    for iv in range(n_v):
        tv = iv / float(n_v - 1)
        row = []
        for iu in range(n_u):
            ang = 2.0 * math.pi * iu / n_u
            ruffle = math.sin(ang * 9.0) * 0.11 * tv + math.cos(ang * 5.0 + 0.6) * 0.05 * tv
            rad = r_inner + (r_outer - r_inner) * tv + math.sin(ang * 9.0) * 0.07 * tv
            z = z_height + ruffle - 0.06 * (tv ** 2)
            row.append(bm.verts.new((math.cos(ang) * rad, math.sin(ang) * rad, z)))
        grid.append(row)

    for iv in range(n_v - 1):
        for iu in range(n_u):
            niu = (iu + 1) % n_u
            bm.faces.new((grid[iv][iu], grid[iv][niu], grid[iv + 1][niu], grid[iv + 1][iu]))

    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)

    sol = obj.modifiers.new("Solidify", "SOLIDIFY")
    sol.thickness = 0.055
    sol.offset = 0.0
    add_subsurf(obj, 1)
    obj.data.materials.append(mat)
    smooth_shade(obj)
    link_to_collection(obj, outlined=True)
    return obj


def create_melted_cheese_slice(name, z_height, mat):
    """Fatia de queijo cheddar quadrado com as 4 pontas derretendo suavemente para baixo."""
    bm = bmesh.new()
    grid_n = 12
    half = 0.94
    verts = []
    for iy in range(grid_n + 1):
        row = []
        y = -half + (2.0 * half) * (iy / float(grid_n))
        for ix in range(grid_n + 1):
            x = -half + (2.0 * half) * (ix / float(grid_n))
            dist = math.hypot(x, y)
            # Pontas que passam do raio do hambúrguer caem derretidas!
            droop = max(0.0, dist - 0.72) ** 1.45 * 0.62
            z = z_height - droop
            row.append(bm.verts.new((x, y, z)))
        verts.append(row)

    for iy in range(grid_n):
        for ix in range(grid_n):
            bm.faces.new((verts[iy][ix], verts[iy][ix + 1], verts[iy + 1][ix + 1], verts[iy + 1][ix]))

    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.rotation_euler = (0.0, 0.0, math.radians(24))

    sol = obj.modifiers.new("Solidify", "SOLIDIFY")
    sol.thickness = 0.055
    sol.offset = 0.0
    add_subsurf(obj, 1)
    obj.data.materials.append(mat)
    smooth_shade(obj)
    link_to_collection(obj, outlined=True)
    return obj


def build_gourmet_sandwich():
    bun_top_mat = storybook_material(
        "BriocheTop", (0.94, 0.64, 0.25), (0.76, 0.42, 0.14), roughness=0.46, specular=0.42, emission_boost=0.22, coat=0.28, gradient_z=(0.40, 1.05)
    )
    bun_bot_mat = storybook_material(
        "BriocheBot", (0.92, 0.68, 0.34), (0.74, 0.48, 0.20), roughness=0.68, specular=0.20, emission_boost=0.22
    )
    patty_mat = storybook_material(
        "GrilledPatty", (0.48, 0.22, 0.12), (0.30, 0.12, 0.06), roughness=0.58, specular=0.32, emission_boost=0.14
    )
    cheese_mat = storybook_material(
        "CheddarCheese", (1.00, 0.80, 0.14), (0.92, 0.58, 0.06), roughness=0.38, specular=0.45, emission_boost=0.28, coat=0.25
    )
    tomato_mat = storybook_material(
        "JuicyTomato", (0.94, 0.20, 0.18), (0.72, 0.10, 0.10), roughness=0.26, specular=0.62, emission_boost=0.22, coat=0.55
    )
    lettuce_mat = storybook_material(
        "CrispLettuce", (0.28, 0.82, 0.28), (0.14, 0.56, 0.18), roughness=0.48, specular=0.32, emission_boost=0.26
    )
    sesame_mat = storybook_material(
        "SesameSeed", (1.00, 0.94, 0.76), (0.88, 0.78, 0.54), roughness=0.42, specular=0.35, emission_boost=0.32
    )

    # 1) Pão inferior dourado fofinho
    bpy.ops.mesh.primitive_cylinder_add(vertices=40, radius=0.92, depth=0.26, location=(0.0, 0.0, -0.36))
    bot_bun = bpy.context.object
    bot_bun.name = "BottomBun"
    bev = bot_bun.modifiers.new("Bevel", "BEVEL")
    bev.width = 0.095
    bev.segments = 4
    add_subsurf(bot_bun, 1)
    bot_bun.data.materials.append(bun_bot_mat)
    smooth_shade(bot_bun)
    link_to_collection(bot_bun, outlined=True)

    # 2) Alface crespa bem viva saindo pelas bordas
    create_wavy_lettuce_ring("LettuceLeaf", -0.17, lettuce_mat)

    # 3) Hambúrguer / recheio suculento arredondado
    bpy.ops.mesh.primitive_cylinder_add(vertices=40, radius=0.94, depth=0.24, location=(0.0, 0.0, -0.02))
    patty = bpy.context.object
    patty.name = "Patty"
    bev_p = patty.modifiers.new("Bevel", "BEVEL")
    bev_p.width = 0.095
    bev_p.segments = 4
    add_subsurf(patty, 1)
    patty.data.materials.append(patty_mat)
    smooth_shade(patty)
    link_to_collection(patty, outlined=True)

    # 4) Fatia de queijo cheddar com cantinhos derretidos
    create_melted_cheese_slice("MeltedCheese", 0.14, cheese_mat)

    # 5) Duas fatias de tomate vermelho brilhante aparecendo na frente
    for idx, (tx, ty) in enumerate(((-0.34, -0.32), (0.36, -0.28))):
        bpy.ops.mesh.primitive_cylinder_add(vertices=32, radius=0.52, depth=0.11, location=(tx, ty, 0.24))
        tom = bpy.context.object
        tom.name = f"Tomato_{idx}"
        bt = tom.modifiers.new("Bevel", "BEVEL")
        bt.width = 0.035
        bt.segments = 3
        tom.data.materials.append(tomato_mat)
        smooth_shade(tom)
        link_to_collection(tom, outlined=True)

    # 6) Pão superior brioche em cúpula fofa
    bpy.ops.mesh.primitive_uv_sphere_add(segments=44, ring_count=28, radius=0.95, location=(0.0, 0.0, 0.30))
    top_bun = bpy.context.object
    top_bun.name = "TopBun"
    bm = bmesh.new()
    bm.from_mesh(top_bun.data)
    for v in bm.verts:
        if v.co.z < 0.0:
            v.co.z *= 0.12
        else:
            v.co.z *= 0.64
    bm.to_mesh(top_bun.data)
    bm.free()
    add_subsurf(top_bun, 1)
    top_bun.data.materials.append(bun_top_mat)
    smooth_shade(top_bun)
    link_to_collection(top_bun, outlined=True)

    # 7) Sementes de gergelim douradas distribuídas organicamente na cúpula
    sesame_spots = [
        (0.00, -0.10, 0.0),
        (-0.28, -0.24, 0.5),
        (0.30, -0.22, -0.4),
        (-0.54, -0.12, 0.8),
        (0.54, -0.10, -0.7),
        (-0.18, -0.52, 0.3),
        (0.20, -0.50, -0.3),
        (-0.46, -0.44, 0.6),
        (0.46, -0.42, -0.6),
        (0.02, -0.68, 0.1),
        (-0.32, 0.18, -0.5),
        (0.32, 0.18, 0.5),
        (0.00, 0.28, 0.2),
    ]
    for i, (sx, sy, yaw) in enumerate(sesame_spots):
        r2 = sx * sx + sy * sy
        if r2 >= 0.92 * 0.92:
            continue
        dome_z = 0.30 + math.sqrt(max(0.01, 0.95 * 0.95 - r2)) * 0.64
        nx, ny = sx / 0.95, sy / 0.95
        nz = math.sqrt(max(0.05, 1.0 - nx * nx - ny * ny))
        normal = Vector((nx, ny, nz * 1.45)).normalized()
        seed = sphere(
            f"Sesame_{i}",
            (sx, sy, dome_z + 0.006),
            (0.042, 0.072, 0.024),
            sesame_mat,
            outlined=False,
            segments=16,
            rings=10,
        )
        q = normal.to_track_quat("Z", "Y")
        seed.rotation_mode = "QUATERNION"
        seed.rotation_quaternion = q @ Euler((0.0, 0.0, yaw)).to_quaternion()


def build_gourmet_hotdog():
    bun_mat = storybook_material(
        "HotDogBun", (0.94, 0.67, 0.30), (0.76, 0.46, 0.18), roughness=0.56, specular=0.30, emission_boost=0.22, coat=0.16, gradient_z=(-0.25, 0.45)
    )
    sausage_mat = storybook_material(
        "GrilledSausage", (0.84, 0.26, 0.16), (0.58, 0.14, 0.09), roughness=0.26, specular=0.65, emission_boost=0.18, coat=0.55
    )
    mustard_mat = storybook_material(
        "Mustard", (1.00, 0.84, 0.12), (0.88, 0.62, 0.04), roughness=0.32, specular=0.45, emission_boost=0.32, coat=0.30
    )
    ketchup_mat = storybook_material(
        "Ketchup", (0.92, 0.16, 0.14), (0.68, 0.08, 0.08), roughness=0.22, specular=0.68, emission_boost=0.24, coat=0.55
    )
    lettuce_mat = storybook_material(
        "HotDogLettuce", (0.30, 0.82, 0.28), (0.14, 0.56, 0.18), roughness=0.48, specular=0.30, emission_boost=0.24
    )
    grill_mat = storybook_material(
        "GrillMark", (0.32, 0.11, 0.07), (0.20, 0.06, 0.04), roughness=0.65, emission_boost=0.06
    )

    root = bpy.data.objects.new("HotDogRoot", None)
    bpy.context.collection.objects.link(root)

    # 1) Pão de hot dog macio em duas metades abraçando a salsicha
    bun_l = bezier_tube(
        "BunBack",
        [(-0.92, 0.28, -0.02), (-0.30, 0.32, -0.04), (0.30, 0.32, -0.04), (0.92, 0.28, -0.02)],
        bevel_depth=0.34,
        mat=bun_mat,
        radii=[0.88, 1.04, 1.04, 0.88],
        outlined=True,
    )
    bun_r = bezier_tube(
        "BunFront",
        [(-0.92, -0.28, -0.06), (-0.30, -0.32, -0.08), (0.30, -0.32, -0.08), (0.92, -0.28, -0.06)],
        bevel_depth=0.33,
        mat=bun_mat,
        radii=[0.88, 1.04, 1.04, 0.88],
        outlined=True,
    )
    # Base do pão unindo as duas metades
    bun_base = bezier_tube(
        "BunBase",
        [(-0.88, 0.0, -0.22), (0.0, 0.0, -0.25), (0.88, 0.0, -0.22)],
        bevel_depth=0.28,
        mat=bun_mat,
        outlined=True,
    )

    # 2) Folhinhas crocantes de alface aparecendo na borda traseira
    for i, lx in enumerate((-0.62, -0.22, 0.20, 0.60)):
        leaf = sphere(
            f"HDLettuce_{i}",
            (lx, 0.24, 0.22 + (i % 2) * 0.04),
            (0.24, 0.14, 0.07),
            lettuce_mat,
            (math.radians(32), math.radians(-12 if i % 2 == 0 else 12), math.radians(18 * (i - 1.5))),
            outlined=True,
        )
        leaf.parent = root

    # 3) Salsicha suculenta e brilhante se estendendo além das pontas do pão
    sausage = bezier_tube(
        "Sausage",
        [(-1.20, -0.04, 0.10), (-0.42, 0.02, 0.18), (0.42, 0.02, 0.18), (1.20, -0.04, 0.10)],
        bevel_depth=0.27,
        mat=sausage_mat,
        radii=[0.90, 1.00, 1.00, 0.90],
        outlined=True,
    )

    # Marquinhas discretas de grelha
    for i, gx in enumerate((-0.72, -0.36, 0.0, 0.36, 0.72)):
        gm = sphere(f"Grill_{i}", (gx, -0.14, 0.34), (0.035, 0.16, 0.04), grill_mat, (0.0, 0.0, math.radians(22)), outlined=False)
        gm.parent = root

    # 4) Zigue-zague cremoso de mostarda dourada + toque de ketchup brilhante
    mustard_pts = []
    ketchup_pts = []
    steps = 11
    for i in range(steps):
        t = i / float(steps - 1)
        x = -0.94 + 1.88 * t
        wave = math.sin(t * math.pi * 5.0)
        z_arch = 0.44 - 0.05 * ((t - 0.5) * 2.0) ** 2
        mustard_pts.append((x, wave * 0.15 - 0.04, z_arch))
        ketchup_pts.append((x, -wave * 0.12 + 0.05, z_arch - 0.01))

    mustard = bezier_tube("MustardRibbon", mustard_pts, bevel_depth=0.056, mat=mustard_mat, outlined=True, resolution=20)
    ketchup = bezier_tube("KetchupRibbon", ketchup_pts, bevel_depth=0.042, mat=ketchup_mat, outlined=False, resolution=20)

    for obj in (bun_l, bun_r, bun_base, sausage, mustard, ketchup):
        obj.parent = root

    # Leve inclinação diagonal charmosa de ícone ilustrado
    root.rotation_euler = (math.radians(-6), math.radians(12), math.radians(-10))


# ==============================================================================
# 3. PÓS-PROCESSAMENTO: Medir pivô real das patas & compor medalhão do lanche
# ==============================================================================

def measure_alpha_pivot_y(png_path):
    img = bpy.data.images.load(png_path)
    w, h = img.size[0], img.size[1]
    px = np.array(img.pixels[:], dtype=np.float32).reshape((h, w, 4))
    alpha = px[:, :, 3]
    ys = np.where(alpha > 0.15)[0]
    bpy.data.images.remove(img)
    if len(ys) == 0:
        return 0.08
    min_y = int(ys.min())
    max_y = int(ys.max())
    return min_y / float(h), (max_y - min_y) / float(h)


def compose_food_badge(raw_png_path, out_png_path):
    """Compõe o lanche 3D renderizado sobre o medalhão creme circular padrão do jogo com sombra suave."""
    img = bpy.data.images.load(raw_png_path)
    w, h = img.size[0], img.size[1]
    # bpy.data.images armazena pixels em espaço linear ou sRGB dependendo da tag; lemos direto em sRGB [0..1]
    fg = np.array(img.pixels[:], dtype=np.float32).reshape((h, w, 4))
    bpy.data.images.remove(img)

    # Recorta o conteúdo não-transparente e centraliza com folga ideal dentro do círculo (68% do diâmetro)
    alpha = fg[:, :, 3]
    ys, xs = np.where(alpha > 0.04)
    if len(xs) > 0:
        y0, y1 = int(ys.min()), int(ys.max()) + 1
        x0, x1 = int(xs.min()), int(xs.max()) + 1
        crop = fg[y0:y1, x0:x1, :]
        ch, cw = crop.shape[:2]
        # Centraliza no canvas mantendo margem limpa dentro do medalhão
        canvas_fg = np.zeros((h, w, 4), dtype=np.float32)
        target_max = int(w * 0.72)
        scale = min(target_max / float(max(cw, 1)), target_max / float(max(ch, 1)))
        nw = max(1, int(round(cw * scale)))
        nh = max(1, int(round(ch * scale)))

        # Bilinear resize simples em numpy
        src_y = np.linspace(0, ch - 1, nh)
        src_x = np.linspace(0, cw - 1, nw)
        iy0 = np.floor(src_y).astype(np.int32)
        ix0 = np.floor(src_x).astype(np.int32)
        iy1 = np.minimum(iy0 + 1, ch - 1)
        ix1 = np.minimum(ix0 + 1, cw - 1)
        fy = (src_y - iy0)[:, None, None]
        fx = (src_x - ix0)[None, :, None]
        resized = (
            crop[iy0[:, None], ix0[None, :], :] * (1 - fy) * (1 - fx)
            + crop[iy0[:, None], ix1[None, :], :] * (1 - fy) * fx
            + crop[iy1[:, None], ix0[None, :], :] * fy * (1 - fx)
            + crop[iy1[:, None], ix1[None, :], :] * fy * fx
        )
        ox = (w - nw) // 2
        oy = (h - nh) // 2 + int(h * 0.015)
        canvas_fg[oy : oy + nh, ox : ox + nw, :] = resized
        fg = canvas_fg

    # Cria o medalhão creme circular suave com antialiasing (idêntico ao ParkSpriteFactory!)
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    cx, cy = (w - 1) * 0.5, (h - 1) * 0.5
    dist = np.hypot(xx - cx, yy - cy)

    r_outer = w * (28.5 / 64.0)
    r_inner = w * (25.2 / 64.0)
    aa_outer = np.clip((r_outer - dist) * 0.8 + 0.5, 0.0, 1.0)
    aa_inner = np.clip((r_inner - dist) * 0.8 + 0.5, 0.0, 1.0)

    bg = np.zeros((h, w, 4), dtype=np.float32)
    outer_col = np.array([1.00, 0.99, 0.92, 0.96], dtype=np.float32)
    inner_col = np.array([1.00, 0.96, 0.85, 1.00], dtype=np.float32)
    # Contorno quente super sutil na borda do medalhão
    rim_mask = np.clip(aa_outer - aa_inner, 0.0, 1.0)
    bg[:, :, :3] = outer_col[:3] * rim_mask[:, :, None] + inner_col[:3] * aa_inner[:, :, None]
    bg[:, :, 3] = np.clip(outer_col[3] * rim_mask + inner_col[3] * aa_inner, 0.0, 1.0)

    # Sombra de contato suave sob o lanche dentro do medalhão
    s_dist = np.hypot((xx - cx) / (w * 0.28), (yy - (cy - h * 0.19)) / (h * 0.085))
    shadow_a = np.clip(1.0 - s_dist, 0.0, 1.0) ** 2.0 * 0.22 * aa_inner
    bg[:, :, :3] = bg[:, :, :3] * (1.0 - shadow_a[:, :, None]) + np.array([0.45, 0.30, 0.16]) * shadow_a[:, :, None]

    # Alpha-over do lanche 3D sobre o medalhão
    fa = fg[:, :, 3:4]
    ba = bg[:, :, 3:4]
    out_a = fa + ba * (1.0 - fa)
    safe_a = np.maximum(out_a, 1e-5)
    out_rgb = (fg[:, :, :3] * fa + bg[:, :, :3] * ba * (1.0 - fa)) / safe_a
    out = np.concatenate([np.clip(out_rgb, 0.0, 1.0), np.clip(out_a, 0.0, 1.0)], axis=2)

    out_img = bpy.data.images.new("ComposedFood", width=w, height=h, alpha=True)
    out_img.filepath_raw = out_png_path
    out_img.file_format = "PNG"
    out_img.pixels[:] = out.ravel().tolist()
    out_img.save()
    bpy.data.images.remove(out_img)


def main():
    os.makedirs(OUTPUT_DIR, exist_ok=True)

    # 1) Renderiza as 3 variações do Cachorrinho da Trilha (sentado, orgânico, estilo livro ilustrado)
    for idx in range(3):
        scene = setup_base_scene(
            resolution=DOG_RESOLUTION,
            ortho_scale=2.72,
            cam_loc=(0.0, -11.5, 1.32),
            cam_target=(-0.10, 0.0, 1.06),
            outline_thickness=3.2,
            samples=32,
        )
        build_puppy_variant(idx)
        out_path = os.path.join(OUTPUT_DIR, f"animal_cachorro_{idx}.png")
        scene.render.filepath = out_path
        bpy.ops.render.render(write_still=True)
        piv_y, vis_h = measure_alpha_pivot_y(out_path)
        print(f"[DOG {idx}] Saved {out_path} | bottomPivotY={piv_y:.4f} | visibleHeightFrac={vis_h:.4f}")

    # 2) Renderiza o Sanduíche Gourmet do Bosque
    scene = setup_base_scene(
        resolution=FOOD_RESOLUTION,
        ortho_scale=2.48,
        cam_loc=(0.0, -9.5, 3.05),
        cam_target=(0.0, 0.0, 0.14),
        outline_thickness=2.7,
        samples=36,
    )
    build_gourmet_sandwich()
    raw_sand = os.path.join(OUTPUT_DIR, "_raw_food_sanduiche.png")
    final_sand = os.path.join(OUTPUT_DIR, "food_sanduiche.png")
    scene.render.filepath = raw_sand
    bpy.ops.render.render(write_still=True)
    compose_food_badge(raw_sand, final_sand)
    if os.path.exists(raw_sand):
        os.remove(raw_sand)
    print(f"[FOOD] Saved {final_sand}")

    # 3) Renderiza o Hot Dog Caprichado do Bosque
    scene = setup_base_scene(
        resolution=FOOD_RESOLUTION,
        ortho_scale=2.72,
        cam_loc=(0.0, -9.5, 4.10),
        cam_target=(0.0, 0.0, 0.04),
        outline_thickness=2.7,
        samples=36,
    )
    build_gourmet_hotdog()
    raw_hd = os.path.join(OUTPUT_DIR, "_raw_food_hotdog.png")
    final_hd = os.path.join(OUTPUT_DIR, "food_hotdog.png")
    scene.render.filepath = raw_hd
    bpy.ops.render.render(write_still=True)
    compose_food_badge(raw_hd, final_hd)
    if os.path.exists(raw_hd):
        os.remove(raw_hd)
    print(f"[FOOD] Saved {final_hd}")


if __name__ == "__main__":
    main()

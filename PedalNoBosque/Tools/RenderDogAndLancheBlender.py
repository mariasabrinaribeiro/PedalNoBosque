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
    world_patches=None,
):
    """
    Material de livro ilustrado em Cycles com AO suave, gradiente vertical opcional
    e manchas de pelagem pintadas direto no shader via máscaras elipsoidais 3D
    (zero esferas saltadas ou recortes!).
    world_patches: lista de dicts {"center": (x,y,z), "scale": (sx,sy,sz), "rgb": (r,g,b), "shadow": (r,g,b), "softness": 0.12}
    """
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

    ao = nodes.new("ShaderNodeAmbientOcclusion")
    ao.samples = 8
    ao.inputs["Distance"].default_value = 0.42

    geom = None
    if gradient_z is not None or world_patches:
        geom = nodes.new("ShaderNodeNewGeometry")

    # Fator base de sombra (AO ou AO * gradiente vertical)
    shade_factor_socket = ao.outputs["AO"]
    if gradient_z is not None:
        z_low, z_high = gradient_z
        sep = nodes.new("ShaderNodeSeparateXYZ")
        map_r = nodes.new("ShaderNodeMapRange")
        map_r.clamp = True
        map_r.inputs["From Min"].default_value = z_low
        map_r.inputs["From Max"].default_value = z_high
        links.new(geom.outputs["Position"], sep.inputs["Vector"])
        links.new(sep.outputs["Z"], map_r.inputs["Value"])

        mult = nodes.new("ShaderNodeMath")
        mult.operation = "MULTIPLY"
        links.new(map_r.outputs["Result"], mult.inputs[0])
        links.new(ao.outputs["AO"], mult.inputs[1])
        shade_factor_socket = mult.outputs["Value"]

    mix_base = nodes.new("ShaderNodeMix")
    mix_base.data_type = "RGBA"
    mix_base.inputs["A"].default_value = (*lin_shadow, 1.0)
    mix_base.inputs["B"].default_value = (*lin_base, 1.0)
    links.new(shade_factor_socket, mix_base.inputs["Factor"])
    current_col = mix_base.outputs["Result"]

    # Aplica manchas pintadas suavemente sobre a superfície real da malha
    if world_patches:
        for p in world_patches:
            cx, cy, cz = p["center"]
            sx, sy, sz = p["scale"]
            p_base = srgb_to_linear(p["rgb"])
            p_sh = srgb_to_linear(p.get("shadow", tuple(c * 0.78 for c in p["rgb"])))
            soft = p.get("softness", 0.10)

            sub = nodes.new("ShaderNodeVectorMath")
            sub.operation = "SUBTRACT"
            links.new(geom.outputs["Position"], sub.inputs[0])
            sub.inputs[1].default_value = (cx, cy, cz)

            div = nodes.new("ShaderNodeVectorMath")
            div.operation = "DIVIDE"
            links.new(sub.outputs["Vector"], div.inputs[0])
            div.inputs[1].default_value = (sx, sy, sz)

            length = nodes.new("ShaderNodeVectorMath")
            length.operation = "LENGTH"
            links.new(div.outputs["Vector"], length.inputs[0])

            mask = nodes.new("ShaderNodeMapRange")
            mask.clamp = True
            mask.inputs["From Min"].default_value = max(0.01, 1.0 - soft)
            mask.inputs["From Max"].default_value = 1.0 + soft
            mask.inputs["To Min"].default_value = 1.0
            mask.inputs["To Max"].default_value = 0.0
            links.new(length.outputs["Value"], mask.inputs["Value"])

            mix_p_shade = nodes.new("ShaderNodeMix")
            mix_p_shade.data_type = "RGBA"
            mix_p_shade.inputs["A"].default_value = (*p_sh, 1.0)
            mix_p_shade.inputs["B"].default_value = (*p_base, 1.0)
            links.new(shade_factor_socket, mix_p_shade.inputs["Factor"])

            mix_over = nodes.new("ShaderNodeMix")
            mix_over.data_type = "RGBA"
            links.new(mask.outputs["Result"], mix_over.inputs["Factor"])
            links.new(current_col, mix_over.inputs["A"])
            links.new(mix_p_shade.outputs["Result"], mix_over.inputs["B"])
            current_col = mix_over.outputs["Result"]

    links.new(current_col, bsdf.inputs["Base Color"])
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
        links.new(current_col, bsdf.inputs["Emission Color"])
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


def build_metaball_mesh(name, elements, mat, resolution=0.038, threshold=0.6, outlined=True):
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

    smooth_mod = mesh_obj.modifiers.new("Smooth", "SMOOTH")
    smooth_mod.factor = 0.55
    smooth_mod.iterations = 5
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
# 1. CACHORRINHO DA TRILHA — Orgânico, sentado, manchas pintadas no shader!
# ==============================================================================

def add_puppy_eyes(hx, hy, hz, iris_rgb, brow_mat, mats):
    iris_mat = storybook_material(
        "PuppyIris", iris_rgb, tuple(c * 0.62 for c in iris_rgb), roughness=0.20, specular=0.65, emission_boost=0.28, coat=0.6
    )
    eye_configs = [
        ("EyeL", hx - 0.19, hy - 0.46, hz + 0.06, 1.04, 0.06),
        ("EyeR", hx + 0.19, hy - 0.44, hz + 0.06, 0.98, -0.06),
    ]
    for prefix, ex, ey, ez, sc, tilt in eye_configs:
        sphere(f"{prefix}_Rim", (ex, ey + 0.015, ez + 0.005), (0.128 * sc, 0.050, 0.146 * sc), mats["ink"], (0, tilt, 0), outlined=False)
        sphere(f"{prefix}_White", (ex, ey + 0.003, ez), (0.112 * sc, 0.048, 0.128 * sc), mats["white"], (0, tilt, 0), outlined=False)
        sphere(f"{prefix}_Iris", (ex + 0.005, ey - 0.014, ez - 0.006), (0.092 * sc, 0.042, 0.108 * sc), iris_mat, (0, tilt, 0), outlined=False)
        sphere(f"{prefix}_Pupil", (ex + 0.008, ey - 0.026, ez - 0.006), (0.062 * sc, 0.034, 0.076 * sc), mats["eye"], (0, tilt, 0), outlined=False)
        sphere(f"{prefix}_GlintBig", (ex - 0.024 * sc, ey - 0.044, ez + 0.038 * sc), (0.032 * sc, 0.018, 0.034 * sc), mats["highlight"], outlined=False)
        sphere(f"{prefix}_GlintSmall", (ex + 0.025 * sc, ey - 0.042, ez - 0.026 * sc), (0.015 * sc, 0.014, 0.016 * sc), mats["highlight"], outlined=False)
        sphere(f"{prefix}_Brow", (ex - 0.008 * sc, ey + 0.004, ez + 0.175 * sc), (0.072 * sc, 0.030, 0.024 * sc), brow_mat, (0, tilt * 1.8, 0), outlined=False)


def build_sculpted_ear(name, side, head_center, ear_mat):
    hx, hy, hz = head_center
    bm = bmesh.new()
    rings = [
        (0.02, 0.12, 0.07, -0.04 * side, 0.00),
        (-0.12, 0.18, 0.09, 0.06 * side, -0.02),
        (-0.32, 0.21, 0.09, 0.14 * side, -0.04),
        (-0.52, 0.18, 0.08, 0.17 * side, -0.03),
        (-0.65, 0.10, 0.05, 0.14 * side, -0.01),
    ]
    n_seg = 12
    ring_verts = []
    for z, rx, ry, ox, oy in rings:
        verts = []
        for i in range(n_seg):
            ang = 2.0 * math.pi * i / n_seg
            verts.append(bm.verts.new((ox + math.cos(ang) * rx, oy + math.sin(ang) * ry, z)))
        ring_verts.append(verts)

    for r in range(len(ring_verts) - 1):
        for i in range(n_seg):
            ni = (i + 1) % n_seg
            bm.faces.new((ring_verts[r][i], ring_verts[r][ni], ring_verts[r + 1][ni], ring_verts[r + 1][i]))

    top_center = bm.verts.new((-0.05 * side, 0.0, 0.08))
    bot_center = bm.verts.new((0.13 * side, -0.01, -0.70))
    for i in range(n_seg):
        ni = (i + 1) % n_seg
        bm.faces.new((top_center, ring_verts[0][ni], ring_verts[0][i]))
        bm.faces.new((bot_center, ring_verts[-1][i], ring_verts[-1][ni]))

    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.location = (hx + 0.37 * side, hy + 0.02 + (0.03 if side > 0 else 0.0), hz + 0.24)
    obj.rotation_euler = (math.radians(5), math.radians(-8 * side), math.radians(-10 * side))
    obj.data.materials.append(ear_mat)
    add_subsurf(obj, 2)
    smooth_shade(obj)
    link_to_collection(obj, outlined=True)
    return obj


def build_puppy_variant(variant):
    mats = {
        "ink": storybook_material("PuppyInk", (0.21, 0.10, 0.07), (0.14, 0.06, 0.04), roughness=0.88, emission_boost=0.08),
        "cream": storybook_material("PuppyCream", (0.99, 0.94, 0.84), (0.90, 0.80, 0.66), roughness=0.84, sheen=0.32, emission_boost=0.26),
        "white": storybook_material("PuppyWhite", (1.00, 0.99, 0.97), (0.92, 0.90, 0.88), roughness=0.35, emission_boost=0.45),
        "tongue": storybook_material("PuppyTongue", (0.99, 0.45, 0.56), (0.84, 0.28, 0.40), roughness=0.40, specular=0.42, emission_boost=0.30, coat=0.35),
        "blush": storybook_material("PuppyBlush", (0.99, 0.56, 0.58), (0.92, 0.42, 0.46), roughness=0.90, emission_boost=0.38),
        "nose": storybook_material("PuppyNose", (0.20, 0.11, 0.09), (0.10, 0.05, 0.04), roughness=0.22, specular=0.68, emission_boost=0.08, coat=0.72),
        "eye": storybook_material("PuppyEye", (0.12, 0.06, 0.04), (0.06, 0.03, 0.02), roughness=0.14, specular=0.75, emission_boost=0.05, coat=0.8),
        "highlight": storybook_material("PuppySparkle", (1.00, 1.00, 0.99), (1.00, 1.00, 0.99), roughness=0.10, emission_boost=0.92),
        "gold": storybook_material("PuppyGold", (1.00, 0.82, 0.22), (0.80, 0.54, 0.08), roughness=0.22, specular=0.75, emission_boost=0.34, coat=0.55),
    }

    if variant == 0:
        coat_rgb, coat_sh = (0.97, 0.92, 0.82), (0.84, 0.75, 0.61)
        spot_rgb, spot_sh = (0.76, 0.44, 0.20), (0.56, 0.28, 0.12)
        belly_rgb, belly_sh = (0.99, 0.95, 0.87), (0.88, 0.80, 0.67)
        scarf_rgb, scarf_sh = (0.24, 0.64, 0.94), (0.14, 0.44, 0.74)
        iris_rgb = (0.42, 0.24, 0.12)
    elif variant == 1:
        coat_rgb, coat_sh = (0.60, 0.36, 0.21), (0.42, 0.23, 0.12)
        spot_rgb, spot_sh = (0.39, 0.21, 0.12), (0.25, 0.13, 0.07)
        belly_rgb, belly_sh = (0.97, 0.89, 0.76), (0.84, 0.72, 0.56)
        scarf_rgb, scarf_sh = (0.24, 0.68, 0.38), (0.14, 0.48, 0.24)
        iris_rgb = (0.50, 0.30, 0.14)
    else:
        coat_rgb, coat_sh = (0.91, 0.64, 0.33), (0.72, 0.44, 0.18)
        spot_rgb, spot_sh = (0.54, 0.30, 0.16), (0.36, 0.18, 0.09)
        belly_rgb, belly_sh = (0.99, 0.94, 0.84), (0.88, 0.79, 0.65)
        scarf_rgb, scarf_sh = (0.94, 0.34, 0.38), (0.72, 0.20, 0.24)
        iris_rgb = (0.38, 0.22, 0.11)

    hx, hy, hz = (0.22, -0.06, 1.54)

    # Materiais com manchas pintadas direto na malha (peito creme + mancha nas costas + mancha no olho!)
    body_mat = storybook_material(
        "PuppyBodyMat",
        coat_rgb,
        coat_sh,
        roughness=0.82,
        sheen=0.35,
        emission_boost=0.22,
        gradient_z=(0.05, 1.45),
        world_patches=[
            # Mancha macia nas costas/quadril
            {"center": (-0.42, -0.10, 0.76), "scale": (0.38, 0.42, 0.32), "rgb": spot_rgb, "shadow": spot_sh, "softness": 0.14},
            # Peitinho creme suave seguindo exatamente o volume do peito
            {"center": (0.24, -0.36, 0.84), "scale": (0.34, 0.34, 0.42), "rgb": belly_rgb, "shadow": belly_sh, "softness": 0.12},
            # Patinhas creme na base das pernas (meias fofinhas!)
            {"center": (0.04, -0.24, 0.10), "scale": (0.24, 0.26, 0.14), "rgb": belly_rgb, "shadow": belly_sh, "softness": 0.12},
            {"center": (0.40, -0.24, 0.10), "scale": (0.24, 0.26, 0.14), "rgb": belly_rgb, "shadow": belly_sh, "softness": 0.12},
        ],
    )
    head_mat = storybook_material(
        "PuppyHeadMat",
        coat_rgb,
        coat_sh,
        roughness=0.82,
        sheen=0.35,
        emission_boost=0.24,
        gradient_z=(1.05, 2.15),
        world_patches=[
            # Mancha fofa sobre o olho esquerdo pintada diretamente no crânio!
            {"center": (hx - 0.20, hy - 0.40, hz + 0.08), "scale": (0.23, 0.24, 0.22), "rgb": spot_rgb, "shadow": spot_sh, "softness": 0.10},
        ],
    )
    spot_mat = storybook_material("SpotSolid", spot_rgb, spot_sh, roughness=0.82, sheen=0.30, emission_boost=0.20)
    belly_mat = storybook_material("BellySolid", belly_rgb, belly_sh, roughness=0.84, sheen=0.32, emission_boost=0.26)
    scarf_mat = storybook_material("ScarfSolid", scarf_rgb, scarf_sh, roughness=0.68, emission_boost=0.26)

    # 1) Corpo + ombros + perninhas dianteiras fundidos numa ÚNICA malha orgânica contínua!
    body_elements = [
        # Quadril sentado fofo atrás-esquerda
        {"co": (-0.36, 0.08, 0.48), "radius": 0.60, "size": (0.86, 0.76, 0.76)},
        # Coxa dobrada sentada
        {"co": (-0.38, -0.14, 0.42), "radius": 0.46, "size": (0.78, 0.68, 0.74)},
        # Tronco inclinado acolhedor
        {"co": (-0.06, 0.00, 0.68), "radius": 0.56, "size": (0.78, 0.72, 0.86)},
        # Peito arredondado
        {"co": (0.18, -0.06, 0.88), "radius": 0.52, "size": (0.78, 0.74, 0.80)},
        # Pescoço curto e fofo conectando à cabeça
        {"co": (0.22, -0.06, 1.14), "radius": 0.34, "size": (0.78, 0.72, 0.72)},
        # Perninha dianteira esquerda fundida ao ombro (fofinha e firme até a pata)
        {"co": (0.04, -0.14, 0.58), "radius": 0.26, "size": (0.82, 0.80, 1.05)},
        {"co": (0.05, -0.18, 0.32), "radius": 0.24, "size": (0.84, 0.82, 1.15)},
        {"co": (0.06, -0.20, 0.17), "radius": 0.22, "size": (0.86, 0.84, 0.85)},
        # Perninha dianteira direita fundida ao ombro
        {"co": (0.37, -0.14, 0.58), "radius": 0.26, "size": (0.82, 0.80, 1.05)},
        {"co": (0.38, -0.18, 0.32), "radius": 0.24, "size": (0.84, 0.82, 1.15)},
        {"co": (0.39, -0.20, 0.17), "radius": 0.22, "size": (0.86, 0.84, 0.85)},
    ]
    build_metaball_mesh("PuppyBody", body_elements, body_mat, resolution=0.040, threshold=0.62, outlined=True)

    # Patinhas fofas com 3 dedinhos apoiadas firmemente no chão
    paws = [
        ("FrontPawL", (0.06, -0.24, 0.13), (0.165, 0.165, 0.10)),
        ("FrontPawR", (0.40, -0.24, 0.13), (0.165, 0.165, 0.10)),
        ("BackPaw", (-0.36, -0.32, 0.13), (0.185, 0.165, 0.10)),
    ]
    for pname, (px, py, pz), psc in paws:
        sphere(pname, (px, py, pz), psc, belly_mat, outlined=True)
        for ti, dx in enumerate((-0.072, 0.0, 0.072)):
            sphere(f"{pname}_Toe{ti}", (px + dx * 0.85, py - 0.115, pz - 0.014), (0.052, 0.054, 0.050), belly_mat, outlined=False)

    # 2) Rabinho fofo nascendo DENTRO do quadril (sem corte na base!) + pontinha clara arredondada
    bezier_tube(
        "Tail",
        [(-0.48, 0.08, 0.44), (-0.82, 0.08, 0.56), (-1.04, 0.06, 0.86), (-0.94, 0.04, 1.16)],
        bevel_depth=0.135,
        mat=spot_mat,
        radii=[0.85, 1.02, 0.96, 0.68],
        outlined=True,
    )
    sphere("TailTip", (-0.93, 0.04, 1.18), (0.14, 0.125, 0.145), belly_mat, outlined=True)

    # 3) Coleira ajustada + Bandana triangular limpa na frente do peito + Medalhinha dourada!
    bezier_tube(
        "Collar",
        [(-0.04, 0.06, 1.12), (0.08, -0.32, 1.07), (0.36, -0.32, 1.08), (0.46, 0.06, 1.12)],
        bevel_depth=0.066,
        mat=scarf_mat,
        radii=[0.90, 1.05, 1.05, 0.90],
        outlined=True,
    )
    # Bandana triangular suave (esfera esculpida em V sem arestas vivas no Freestyle!)
    bpy.ops.mesh.primitive_uv_sphere_add(segments=32, ring_count=20, radius=0.22, location=(0.22, -0.43, 0.91))
    bandana = bpy.context.object
    bandana.name = "Bandana"
    bm_b = bmesh.new()
    bm_b.from_mesh(bandana.data)
    for v in bm_b.verts:
        # Afina em ponta suave embaixo e achata em profundidade (Y)
        t = (v.co.z + 0.22) / 0.44  # 0 embaixo .. 1 em cima
        v.co.x *= (0.18 + 0.95 * t)
        v.co.y *= 0.32
        v.co.z *= 0.95
    bm_b.to_mesh(bandana.data)
    bm_b.free()
    bandana.data.materials.append(scarf_mat)
    add_subsurf(bandana, 1)
    smooth_shade(bandana)
    link_to_collection(bandana, outlined=True)
    sphere("GoldTag", (0.22, -0.50, 1.05), (0.084, 0.052, 0.084), mats["gold"], outlined=True)

    # 4) Cabeça fofa bem arredondada (sem calombo alto!) com bochechinhas largas
    head_elements = [
        {"co": (hx, hy, hz + 0.04), "radius": 0.59, "size": (0.98, 0.90, 0.90)},
        {"co": (hx - 0.27, hy - 0.08, hz - 0.12), "radius": 0.34, "size": (0.90, 0.84, 0.78)},
        {"co": (hx + 0.27, hy - 0.06, hz - 0.12), "radius": 0.33, "size": (0.90, 0.84, 0.78)},
    ]
    build_metaball_mesh("PuppyHead", head_elements, head_mat, resolution=0.034, threshold=0.60, outlined=True)

    # 5) Orelhas caídas macias esculpidas
    build_sculpted_ear("EarLeft", -1.0, (hx, hy, hz), spot_mat)
    build_sculpted_ear("EarRight", 1.0, (hx, hy, hz), spot_mat)

    # 6) Focinho creme fofo, narizinho brilhante, sorriso e linguinha rosada
    mx, my, mz = (hx + 0.01, hy - 0.43, hz - 0.13)
    sphere("MuzzleBase", (mx, my, mz), (0.265, 0.20, 0.172), belly_mat, outlined=True)
    sphere("MuzzleCheekL", (mx - 0.095, my - 0.085, mz - 0.018), (0.118, 0.096, 0.092), belly_mat, outlined=False)
    sphere("MuzzleCheekR", (mx + 0.095, my - 0.085, mz - 0.018), (0.118, 0.096, 0.092), belly_mat, outlined=False)

    sphere("Nose", (mx, my - 0.19, mz + 0.066), (0.094, 0.062, 0.068), mats["nose"], outlined=False)
    sphere("NoseShine", (mx - 0.025, my - 0.242, mz + 0.090), (0.026, 0.016, 0.016), mats["highlight"], outlined=False)

    bezier_tube(
        "SmileL",
        [(mx, my - 0.18, mz + 0.004), (mx - 0.064, my - 0.205, mz - 0.058), (mx - 0.142, my - 0.172, mz - 0.020)],
        bevel_depth=0.016,
        mat=mats["ink"],
        outlined=False,
    )
    bezier_tube(
        "SmileR",
        [(mx, my - 0.18, mz + 0.004), (mx + 0.064, my - 0.205, mz - 0.058), (mx + 0.142, my - 0.172, mz - 0.020)],
        bevel_depth=0.016,
        mat=mats["ink"],
        outlined=False,
    )
    sphere("Tongue", (mx, my - 0.20, mz - 0.102), (0.070, 0.042, 0.086), mats["tongue"], (0.24, 0.0, 0.0), outlined=False)

    # Bochechas rosadas e olhos brilhantes
    sphere("BlushL", (hx - 0.30, hy - 0.40, hz - 0.10), (0.082, 0.040, 0.046), mats["blush"], outlined=False)
    sphere("BlushR", (hx + 0.30, hy - 0.38, hz - 0.10), (0.078, 0.040, 0.046), mats["blush"], outlined=False)
    add_puppy_eyes(hx, hy, hz, iris_rgb, spot_mat, mats)


# ==============================================================================
# 2. LANCHES DO BOSQUE NO BLENDER (Sanduíche Gourmet + Hot Dog Arredondado!)
# ==============================================================================

def create_wavy_lettuce_ring(name, z_height, mat):
    bm = bmesh.new()
    n_u = 48
    n_v = 4
    r_inner = 0.42
    r_outer = 1.07
    grid = []
    for iv in range(n_v):
        tv = iv / float(n_v - 1)
        row = []
        for iu in range(n_u):
            ang = 2.0 * math.pi * iu / n_u
            ruffle = math.sin(ang * 9.0) * 0.095 * tv + math.cos(ang * 5.0 + 0.6) * 0.04 * tv
            rad = r_inner + (r_outer - r_inner) * tv + math.sin(ang * 9.0) * 0.065 * tv
            z = z_height + ruffle - 0.03 * (tv ** 2)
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

    bpy.ops.mesh.primitive_cylinder_add(vertices=40, radius=0.91, depth=0.25, location=(0.0, 0.0, -0.38))
    bot_bun = bpy.context.object
    bot_bun.name = "BottomBun"
    bev = bot_bun.modifiers.new("Bevel", "BEVEL")
    bev.width = 0.095
    bev.segments = 4
    add_subsurf(bot_bun, 1)
    bot_bun.data.materials.append(bun_bot_mat)
    smooth_shade(bot_bun)
    link_to_collection(bot_bun, outlined=True)

    # Alface elevada +0.035 acima do pão inferior (zero interseção!)
    create_wavy_lettuce_ring("LettuceLeaf", -0.14, lettuce_mat)

    bpy.ops.mesh.primitive_cylinder_add(vertices=40, radius=0.94, depth=0.24, location=(0.0, 0.0, -0.01))
    patty = bpy.context.object
    patty.name = "Patty"
    bev_p = patty.modifiers.new("Bevel", "BEVEL")
    bev_p.width = 0.095
    bev_p.segments = 4
    add_subsurf(patty, 1)
    patty.data.materials.append(patty_mat)
    smooth_shade(patty)
    link_to_collection(patty, outlined=True)

    create_melted_cheese_slice("MeltedCheese", 0.15, cheese_mat)

    for idx, (tx, ty) in enumerate(((-0.34, -0.32), (0.36, -0.28))):
        bpy.ops.mesh.primitive_cylinder_add(vertices=32, radius=0.52, depth=0.11, location=(tx, ty, 0.25))
        tom = bpy.context.object
        tom.name = f"Tomato_{idx}"
        bt = tom.modifiers.new("Bevel", "BEVEL")
        bt.width = 0.035
        bt.segments = 3
        tom.data.materials.append(tomato_mat)
        smooth_shade(tom)
        link_to_collection(tom, outlined=True)

    bpy.ops.mesh.primitive_uv_sphere_add(segments=44, ring_count=28, radius=0.95, location=(0.0, 0.0, 0.31))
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
        dome_z = 0.31 + math.sqrt(max(0.01, 0.95 * 0.95 - r2)) * 0.64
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


def build_rounded_capsule_mesh(name, length, radius, bend_z, loc, mat, outlined=True):
    """Cápsula 100% arredondada nas duas pontas (sem cortes planos!) com leve curvatura orgânica."""
    bm = bmesh.new()
    # Cria cápsula a partir de UV sphere esticada ao longo de X
    bmesh.ops.create_uvsphere(bm, u_segments=32, v_segments=24, radius=radius)
    half_len = length * 0.5
    for v in bm.verts:
        if v.co.x > 0.0:
            v.co.x += half_len
        elif v.co.x < 0.0:
            v.co.x -= half_len
        # Curvatura suave em arco
        t = v.co.x / max(0.01, half_len + radius)
        v.co.z -= bend_z * (t * t)
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.location = loc
    obj.data.materials.append(mat)
    add_subsurf(obj, 1)
    smooth_shade(obj)
    link_to_collection(obj, outlined=outlined)
    return obj


def build_gourmet_hotdog():
    bun_mat = storybook_material(
        "HotDogBun", (0.95, 0.68, 0.30), (0.76, 0.46, 0.16), roughness=0.52, specular=0.32, emission_boost=0.22, coat=0.20, gradient_z=(-0.25, 0.48)
    )
    sausage_mat = storybook_material(
        "GrilledSausage", (0.86, 0.27, 0.16), (0.58, 0.14, 0.08), roughness=0.24, specular=0.68, emission_boost=0.20, coat=0.58
    )
    mustard_mat = storybook_material(
        "Mustard", (1.00, 0.85, 0.12), (0.88, 0.62, 0.04), roughness=0.30, specular=0.45, emission_boost=0.34, coat=0.32
    )
    ketchup_mat = storybook_material(
        "Ketchup", (0.93, 0.16, 0.14), (0.68, 0.08, 0.08), roughness=0.20, specular=0.68, emission_boost=0.26, coat=0.58
    )
    lettuce_mat = storybook_material(
        "HotDogLettuce", (0.28, 0.82, 0.28), (0.14, 0.56, 0.18), roughness=0.46, specular=0.30, emission_boost=0.26
    )

    root = bpy.data.objects.new("HotDogRoot", None)
    bpy.context.collection.objects.link(root)

    # 1) Pão de hot dog fofinho com pontas 100% arredondadas!
    bun_back = build_rounded_capsule_mesh("BunBack", 1.28, 0.35, 0.04, (0.0, 0.26, -0.02), bun_mat, outlined=True)
    bun_front = build_rounded_capsule_mesh("BunFront", 1.28, 0.34, 0.04, (0.0, -0.26, -0.06), bun_mat, outlined=True)
    bun_base = build_rounded_capsule_mesh("BunBase", 1.20, 0.30, 0.03, (0.0, 0.00, -0.18), bun_mat, outlined=True)

    # 2) Folhinhas crocantes de alface espiando atrás da salsicha
    for i, lx in enumerate((-0.62, -0.22, 0.22, 0.62)):
        leaf = sphere(
            f"HDLettuce_{i}",
            (lx, 0.22, 0.26 + (i % 2) * 0.04),
            (0.24, 0.14, 0.075),
            lettuce_mat,
            (math.radians(34), math.radians(-10 if i % 2 == 0 else 10), math.radians(14 * (i - 1.5))),
            outlined=True,
        )
        leaf.parent = root

    # 3) Salsicha suculenta com pontas totalmente arredondadas!
    sausage = build_rounded_capsule_mesh("Sausage", 1.82, 0.28, 0.09, (0.0, 0.0, 0.19), sausage_mat, outlined=True)

    # 4) Zigue-zague cremoso de mostarda dourada + toque de ketchup brilhante
    mustard_pts = []
    ketchup_pts = []
    steps = 11
    for i in range(steps):
        t = i / float(steps - 1)
        x = -0.88 + 1.76 * t
        wave = math.sin(t * math.pi * 5.0)
        z_arch = 0.47 - 0.08 * ((t - 0.5) * 2.0) ** 2
        mustard_pts.append((x, wave * 0.14 - 0.03, z_arch))
        ketchup_pts.append((x, -wave * 0.11 + 0.05, z_arch - 0.015))

    mustard = bezier_tube("MustardRibbon", mustard_pts, bevel_depth=0.056, mat=mustard_mat, outlined=True, resolution=20)
    ketchup = bezier_tube("KetchupRibbon", ketchup_pts, bevel_depth=0.040, mat=ketchup_mat, outlined=False, resolution=20)

    for obj in (bun_back, bun_front, bun_base, sausage, mustard, ketchup):
        obj.parent = root

    root.rotation_euler = (math.radians(-6), math.radians(12), math.radians(-10))


# ==============================================================================
# 3. PÓS-PROCESSAMENTO: Medir pivô real & compor medalhão do lanche
# ==============================================================================

def measure_alpha_pivot_y(png_path):
    img = bpy.data.images.load(png_path)
    w, h = img.size[0], img.size[1]
    px = np.array(img.pixels[:], dtype=np.float32).reshape((h, w, 4))
    alpha = px[:, :, 3]
    ys = np.where(alpha > 0.15)[0]
    bpy.data.images.remove(img)
    if len(ys) == 0:
        return 0.08, 0.80
    min_y = int(ys.min())
    max_y = int(ys.max())
    return min_y / float(h), (max_y - min_y) / float(h)


def compose_food_badge(raw_png_path, out_png_path):
    img = bpy.data.images.load(raw_png_path)
    w, h = img.size[0], img.size[1]
    fg = np.array(img.pixels[:], dtype=np.float32).reshape((h, w, 4))
    bpy.data.images.remove(img)

    alpha = fg[:, :, 3]
    ys, xs = np.where(alpha > 0.04)
    if len(xs) > 0:
        y0, y1 = int(ys.min()), int(ys.max()) + 1
        x0, x1 = int(xs.min()), int(xs.max()) + 1
        crop = fg[y0:y1, x0:x1, :]
        ch, cw = crop.shape[:2]
        canvas_fg = np.zeros((h, w, 4), dtype=np.float32)
        target_max = int(w * 0.72)
        scale = min(target_max / float(max(cw, 1)), target_max / float(max(ch, 1)))
        nw = max(1, int(round(cw * scale)))
        nh = max(1, int(round(ch * scale)))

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
    rim_mask = np.clip(aa_outer - aa_inner, 0.0, 1.0)
    bg[:, :, :3] = outer_col[:3] * rim_mask[:, :, None] + inner_col[:3] * aa_inner[:, :, None]
    bg[:, :, 3] = np.clip(outer_col[3] * rim_mask + inner_col[3] * aa_inner, 0.0, 1.0)

    s_dist = np.hypot((xx - cx) / (w * 0.28), (yy - (cy - h * 0.19)) / (h * 0.085))
    shadow_a = np.clip(1.0 - s_dist, 0.0, 1.0) ** 2.0 * 0.22 * aa_inner
    bg[:, :, :3] = bg[:, :, :3] * (1.0 - shadow_a[:, :, None]) + np.array([0.45, 0.30, 0.16]) * shadow_a[:, :, None]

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

    # 1) Renderiza as 3 variações do Cachorrinho da Trilha
    for idx in range(3):
        scene = setup_base_scene(
            resolution=DOG_RESOLUTION,
            ortho_scale=2.55,
            cam_loc=(0.0, -11.5, 1.24),
            cam_target=(-0.10, 0.0, 1.02),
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
        ortho_scale=2.78,
        cam_loc=(0.0, -9.5, 4.10),
        cam_target=(0.0, 0.0, 0.06),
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

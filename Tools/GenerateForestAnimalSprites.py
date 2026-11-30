import bpy
import math
import os
from mathutils import Vector, Euler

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


def material(name, rgb, roughness=0.88, emission_boost=0.34):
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
            bsdf.inputs["Specular IOR Level"].default_value = 0.15
        elif "Specular" in bsdf.inputs:
            bsdf.inputs["Specular"].default_value = 0.15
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


def add_storybook_eyes_34(head_center, iris_rgb, brow_mat, m, spread=0.22, y_front=-0.42, z_off=0.06):
    hx, hy, hz = head_center
    iris_mat = material("IrisColor", iris_rgb, emission_boost=0.40)

    # Dois olhos expressivos em visão 3/4 (olho esquerdo mais próximo, olho direito ligeiramente em perspectiva)
    eye_configs = [
        ("LeftEye", hx - spread * 0.72, hy + y_front, hz + z_off, 1.00, 0.08),
        ("RightEye", hx + spread * 1.05, hy + y_front + 0.04, hz + z_off, 0.92, -0.10),
    ]
    for prefix, ex, ey, ez, sc, tilt in eye_configs:
        # Contorno escuro suave da órbita
        sphere(f"{prefix}_Rim", (ex, ey + 0.01, ez), (0.125 * sc, 0.055, 0.145 * sc), m["ink"], (0, tilt, 0), outlined=False)
        # Esclera creme-branca
        sphere(f"{prefix}_White", (ex, ey, ez), (0.112 * sc, 0.055, 0.130 * sc), m["white"], (0, tilt, 0), outlined=False)
        # Íris colorida
        sphere(f"{prefix}_Iris", (ex + 0.01, ey - 0.018, ez - 0.005), (0.088 * sc, 0.045, 0.105 * sc), iris_mat, (0, tilt, 0), outlined=False)
        # Pupila escura
        sphere(f"{prefix}_Pupil", (ex + 0.015, ey - 0.032, ez - 0.005), (0.058 * sc, 0.035, 0.072 * sc), m["eye"], (0, tilt, 0), outlined=False)
        # Brilho principal grande + brilho secundário (estilo livro ilustrado)
        sphere(f"{prefix}_Glint1", (ex - 0.022 * sc, ey - 0.048, ez + 0.035 * sc), (0.028 * sc, 0.022, 0.032 * sc), m["highlight"], outlined=False)
        sphere(f"{prefix}_Glint2", (ex + 0.030 * sc, ey - 0.046, ez - 0.032 * sc), (0.014 * sc, 0.018, 0.016 * sc), m["highlight"], outlined=False)
        # Sobrancelha simpática arqueada
        sphere(f"{prefix}_Brow", (ex - 0.01 * sc, ey + 0.01, ez + 0.175 * sc), (0.075 * sc, 0.035, 0.024 * sc), brow_mat, (0, tilt * 1.8, 0), outlined=False)


def set_materials():
    return {
        "ink": material("StorybookInk", (0.21, 0.11, 0.08), emission_boost=0.10),
        "cream": material("WarmCream", (0.99, 0.93, 0.80), emission_boost=0.38),
        "white": material("SoftIvory", (1.00, 0.99, 0.95), emission_boost=0.42),
        "pink": material("RosePink", (0.98, 0.56, 0.64), emission_boost=0.38),
        "blush": material("CheekBlush", (0.99, 0.48, 0.55), emission_boost=0.45),
        "hoof": material("WarmHoof", (0.30, 0.17, 0.12), emission_boost=0.20),
        "eye": material("EspressoEye", (0.14, 0.07, 0.05), emission_boost=0.08),
        "highlight": material("EyeSparkle", (1.00, 1.00, 0.98), emission_boost=0.75),
        "gold_bell": material("GoldenBell", (0.99, 0.78, 0.24), emission_boost=0.42),
    }


def build_cow_or_bull(m, bull=False):
    if bull:
        coat = material("BullTerracotta", (0.72, 0.38, 0.21), emission_boost=0.34)
        coat_dark = material("BullChestnut", (0.50, 0.24, 0.13), emission_boost=0.28)
        belly_mat = material("BullCreamBelly", (0.96, 0.85, 0.68), emission_boost=0.36)
        muzzle_mat = material("BullMuzzle", (0.94, 0.72, 0.58), emission_boost=0.36)
        collar_mat = material("BullCollarRed", (0.86, 0.28, 0.24), emission_boost=0.36)
        horn_mat = material("BullHornIvory", (0.98, 0.93, 0.80), emission_boost=0.38)
    else:
        coat = material("CowMilkCream", (0.96, 0.90, 0.79), emission_boost=0.22)
        coat_dark = material("CowChocolateSpot", (0.38, 0.22, 0.15), emission_boost=0.22)
        belly_mat = material("CowBelly", (0.99, 0.94, 0.86), emission_boost=0.22)
        muzzle_mat = material("CowPinkMuzzle", (0.98, 0.66, 0.73), emission_boost=0.26)
        collar_mat = material("CowCollarBlue", (0.34, 0.68, 0.94), emission_boost=0.30)
        horn_mat = material("CowHornCream", (0.94, 0.82, 0.60), emission_boost=0.26)

    # Corpo arredondado acolhedor e peito
    sphere("Body", (-0.18, 0.0, 0.98), (0.92, 0.54, 0.62), coat)
    sphere("Chest", (0.38, -0.06, 1.06), (0.54, 0.50, 0.58), coat_dark if bull else coat)
    sphere("BellyHighlight", (-0.08, -0.32, 0.82), (0.68, 0.26, 0.36), belly_mat, outlined=False)

    # Manchas pintadas suaves na vaquinha (sem contorno escuro interno)
    if not bull:
        sphere("CowSpot1", (-0.48, -0.36, 1.16), (0.32, 0.22, 0.26), coat_dark, (0.1, -0.2, 0.2), outlined=False)
        sphere("CowSpot2", (-0.02, -0.38, 1.02), (0.26, 0.22, 0.22), coat_dark, (-0.1, 0.15, -0.1), outlined=False)
        sphere("CowSpot3", (-0.62, -0.30, 0.86), (0.20, 0.20, 0.18), coat_dark, outlined=False)
        sphere("Udder", (-0.22, -0.18, 0.50), (0.24, 0.20, 0.16), muzzle_mat, outlined=False)

    # 4 Patinhas firmes com cascos arredondados
    leg_positions = [(-0.62, 0.12), (-0.22, -0.12), (0.24, 0.14), (0.52, -0.12)]
    for idx, (lx, ly) in enumerate(leg_positions):
        leg_col = coat_dark if (bull and idx >= 2) else coat
        cylinder_between(f"Leg_{idx}", (lx, ly, 0.62), (lx, ly, 0.16), 0.135, leg_col)
        sphere(f"Hoof_{idx}", (lx + 0.02, ly - 0.02, 0.12), (0.16, 0.16, 0.11), m["hoof"])

    # Cauda com tufo na ponta
    curve("Tail", [(-0.98, 0.0, 1.18), (-1.26, 0.0, 0.96), (-1.22, 0.0, 0.64)], 0.048, coat, taper_end=0.8)
    sphere("TailTuft", (-1.22, 0.0, 0.58), (0.11, 0.10, 0.16), coat_dark)

    # Coleira colorida e sininho dourado no pescoço
    sphere("Collar", (0.52, -0.16, 1.24), (0.36, 0.34, 0.12), collar_mat, (0.25, 0.45, 0.0), outlined=False)
    sphere("Bell", (0.64, -0.44, 1.04), (0.13, 0.11, 0.13), m["gold_bell"])

    # Cabeça grande expressiva em 3/4 voltada para a câmera
    hx, hy, hz = (0.68, -0.14, 1.72)
    sphere("Head", (hx, hy, hz), (0.52, 0.46, 0.48), coat)
    if not bull:
        sphere("HeadSpot", (hx - 0.26, hy - 0.16, hz + 0.22), (0.20, 0.18, 0.18), coat_dark, outlined=False)
    else:
        sphere("BullForelock", (hx + 0.02, hy - 0.26, hz + 0.36), (0.24, 0.20, 0.14), coat_dark, outlined=False)

    # Orelhas laterais abertas e simpáticas
    sphere("EarLeft", (hx - 0.46, hy + 0.04, hz + 0.12), (0.24, 0.12, 0.13), coat_dark if not bull else coat, (0.0, 0.25, 0.2))
    sphere("EarLeftInner", (hx - 0.46, hy - 0.03, hz + 0.11), (0.15, 0.06, 0.07), muzzle_mat, (0.0, 0.25, 0.2), outlined=False)
    sphere("EarRight", (hx + 0.48, hy + 0.12, hz + 0.12), (0.22, 0.12, 0.13), coat, (0.0, -0.25, -0.2))
    sphere("EarRightInner", (hx + 0.47, hy + 0.05, hz + 0.11), (0.14, 0.06, 0.07), muzzle_mat, (0.0, -0.25, -0.2), outlined=False)

    # Chifres curvos suaves (sem pontas triangulares quebradas!)
    if bull:
        curve("HornLeft", [(hx - 0.24, hy + 0.02, hz + 0.34), (hx - 0.52, hy - 0.04, hz + 0.52), (hx - 0.42, hy - 0.10, hz + 0.72)], 0.095, horn_mat, taper_end=0.35)
        curve("HornRight", [(hx + 0.28, hy + 0.08, hz + 0.34), (hx + 0.56, hy + 0.04, hz + 0.52), (hx + 0.46, hy - 0.02, hz + 0.72)], 0.090, horn_mat, taper_end=0.35)
    else:
        curve("HornLeft", [(hx - 0.20, hy + 0.02, hz + 0.36), (hx - 0.30, hy - 0.02, hz + 0.54)], 0.070, horn_mat, taper_end=0.55)
        curve("HornRight", [(hx + 0.24, hy + 0.08, hz + 0.36), (hx + 0.34, hy + 0.04, hz + 0.54)], 0.068, horn_mat, taper_end=0.55)

    # Focinho largo acolhedor com narinas e sorriso
    mx, my, mz = (hx + 0.08, hy - 0.34, hz - 0.18)
    sphere("Muzzle", (mx, my, mz), (0.38, 0.22, 0.23), muzzle_mat)
    sphere("NostrilL", (mx - 0.12, my - 0.19, mz + 0.04), (0.042, 0.028, 0.052), m["ink"], outlined=False)
    sphere("NostrilR", (mx + 0.14, my - 0.18, mz + 0.04), (0.040, 0.028, 0.050), m["ink"], outlined=False)
    curve("Smile", [(mx - 0.12, my - 0.19, mz - 0.08), (mx + 0.02, my - 0.21, mz - 0.13), (mx + 0.15, my - 0.18, mz - 0.08)], 0.018, m["ink"], outlined=False, taper_end=1.0)

    # Bochechas rosadas e dois olhos brilhantes em 3/4
    sphere("BlushL", (hx - 0.26, hy - 0.36, hz - 0.06), (0.09, 0.04, 0.055), m["blush"], outlined=False)
    sphere("BlushR", (hx + 0.34, hy - 0.30, hz - 0.06), (0.08, 0.04, 0.052), m["blush"], outlined=False)
    add_storybook_eyes_34((hx, hy, hz), (0.38, 0.21, 0.12), coat_dark, m, spread=0.21, y_front=-0.39, z_off=0.06)


def build_pig(m):
    pink = material("PigWarmPink", (0.96, 0.56, 0.67), emission_boost=0.22)
    pink_light = material("PigSoftBelly", (0.99, 0.72, 0.79), emission_boost=0.24)
    snout_pink = material("PigSnoutPink", (0.95, 0.42, 0.56), emission_boost=0.24)
    nostril_dark = material("PigNostril", (0.45, 0.15, 0.22), emission_boost=0.12)
    hoof_mat = material("PigHoof", (0.54, 0.24, 0.32), emission_boost=0.20)

    # Corpinho roliço fofo
    sphere("Body", (-0.14, 0.0, 0.88), (0.86, 0.56, 0.60), pink)
    sphere("Belly", (-0.06, -0.32, 0.76), (0.64, 0.26, 0.36), pink_light, outlined=False)

    # 4 Patinhas curtinhas
    leg_positions = [(-0.54, 0.12), (-0.18, -0.12), (0.22, 0.14), (0.48, -0.12)]
    for idx, (lx, ly) in enumerate(leg_positions):
        cylinder_between(f"Leg_{idx}", (lx, ly, 0.52), (lx, ly, 0.15), 0.13, pink)
        sphere(f"Hoof_{idx}", (lx + 0.02, ly - 0.02, 0.11), (0.15, 0.15, 0.095), hoof_mat)

    # Rabinho enrolado clássico
    curve(
        "CurlyTail",
        [(-0.92, 0.0, 1.04), (-1.18, 0.0, 1.20), (-1.28, 0.0, 1.04), (-1.14, 0.0, 0.92), (-1.04, 0.0, 1.06)],
        0.055,
        pink,
        taper_end=0.6,
    )

    # Cabeça redonda e bochechuda em 3/4
    hx, hy, hz = (0.58, -0.12, 1.48)
    sphere("Head", (hx, hy, hz), (0.52, 0.48, 0.50), pink)

    # Orelhinhas pontudas/dobradas para frente
    sphere("EarLeft", (hx - 0.32, hy - 0.02, hz + 0.42), (0.19, 0.14, 0.26), pink, (0.25, 0.38, 0.15))
    sphere("EarLeftInner", (hx - 0.31, hy - 0.08, hz + 0.40), (0.11, 0.06, 0.16), snout_pink, (0.25, 0.38, 0.15), outlined=False)
    sphere("EarRight", (hx + 0.34, hy + 0.06, hz + 0.42), (0.18, 0.14, 0.25), pink, (0.25, -0.35, -0.15))
    sphere("EarRightInner", (hx + 0.33, hy + 0.0, hz + 0.40), (0.10, 0.06, 0.15), snout_pink, (0.25, -0.35, -0.15), outlined=False)

    # Focinho redondo saliente com duas narinas ovais
    sx, sy, sz = (hx + 0.10, hy - 0.42, hz - 0.08)
    sphere("Snout", (sx, sy, sz), (0.25, 0.16, 0.20), snout_pink)
    sphere("NostrilL", (sx - 0.075, sy - 0.145, sz), (0.042, 0.028, 0.065), nostril_dark, outlined=False)
    sphere("NostrilR", (sx + 0.085, sy - 0.140, sz), (0.040, 0.028, 0.062), nostril_dark, outlined=False)
    curve("Smile", [(sx - 0.11, sy - 0.06, sz - 0.17), (sx + 0.01, sy - 0.09, sz - 0.21), (sx + 0.13, sy - 0.05, sz - 0.17)], 0.018, nostril_dark, outlined=False, taper_end=1.0)

    # Bochechas coradas e dois olhos expressivos
    sphere("BlushL", (hx - 0.26, hy - 0.40, hz - 0.08), (0.095, 0.04, 0.058), m["blush"], outlined=False)
    sphere("BlushR", (hx + 0.34, hy - 0.34, hz - 0.08), (0.085, 0.04, 0.052), m["blush"], outlined=False)
    add_storybook_eyes_34((hx, hy, hz), (0.36, 0.19, 0.14), nostril_dark, m, spread=0.20, y_front=-0.42, z_off=0.07)


def build_chimp(m):
    cocoa = material("ChimpWarmCocoa", (0.44, 0.25, 0.16), emission_boost=0.32)
    cocoa_dark = material("ChimpDarkFur", (0.30, 0.16, 0.10), emission_boost=0.24)
    peach = material("ChimpWarmPeach", (0.95, 0.72, 0.55), emission_boost=0.38)
    peach_dark = material("ChimpTanShade", (0.78, 0.52, 0.38), emission_boost=0.32)

    # Postura sentada/semi-ereta carismática estilo livro ilustrado
    sphere("Torso", (0.0, 0.0, 0.96), (0.56, 0.46, 0.64), cocoa)
    sphere("BellyPatch", (0.04, -0.28, 0.92), (0.38, 0.22, 0.44), peach, outlined=False)

    # Perninhas flexionadas e pés claros
    cylinder_between("LegL", (-0.28, -0.04, 0.58), (-0.30, -0.10, 0.18), 0.14, cocoa)
    sphere("FootL", (-0.26, -0.20, 0.13), (0.20, 0.22, 0.11), peach)
    cylinder_between("LegR", (0.28, -0.02, 0.58), (0.32, -0.08, 0.18), 0.14, cocoa)
    sphere("FootR", (0.36, -0.18, 0.13), (0.20, 0.22, 0.11), peach)

    # Braço esquerdo apoiado e braço direito acenando alegremente!
    cylinder_between("ArmL", (-0.42, -0.06, 1.24), (-0.54, -0.18, 0.68), 0.13, cocoa)
    sphere("HandL", (-0.54, -0.22, 0.62), (0.15, 0.14, 0.14), peach)
    cylinder_between("ArmR_Wave", (0.42, -0.06, 1.26), (0.76, -0.18, 1.62), 0.13, cocoa)
    sphere("HandR_Wave", (0.82, -0.20, 1.70), (0.16, 0.14, 0.16), peach)

    # Cabeça expressiva com máscara pêssego em formato de coração e orelhas grandes
    hx, hy, hz = (0.06, -0.10, 1.82)
    sphere("Head", (hx, hy, hz), (0.52, 0.46, 0.50), cocoa)
    # Topete fofo no topo da cabeça
    sphere("HairTuft1", (hx, hy - 0.05, hz + 0.48), (0.14, 0.12, 0.12), cocoa)
    sphere("HairTuft2", (hx + 0.12, hy - 0.05, hz + 0.45), (0.10, 0.10, 0.10), cocoa)

    # Orelhas redondas grandes nas duas laterais
    sphere("EarLeft", (hx - 0.54, hy + 0.04, hz + 0.02), (0.22, 0.12, 0.24), peach, (0, 0.15, 0.1))
    sphere("EarLeftInner", (hx - 0.53, hy - 0.03, hz + 0.02), (0.13, 0.06, 0.15), peach_dark, (0, 0.15, 0.1), outlined=False)
    sphere("EarRight", (hx + 0.56, hy + 0.10, hz + 0.02), (0.21, 0.12, 0.24), peach, (0, -0.15, -0.1))
    sphere("EarRightInner", (hx + 0.55, hy + 0.03, hz + 0.02), (0.12, 0.06, 0.15), peach_dark, (0, -0.15, -0.1), outlined=False)

    # Máscara facial clara (dois lóbulos superiores + focinho arredondado inferior)
    sphere("FaceMaskL", (hx - 0.14, hy - 0.28, hz + 0.06), (0.24, 0.12, 0.24), peach, outlined=False)
    sphere("FaceMaskR", (hx + 0.18, hy - 0.26, hz + 0.06), (0.23, 0.12, 0.24), peach, outlined=False)
    mx, my, mz = (hx + 0.04, hy - 0.36, hz - 0.16)
    sphere("Muzzle", (mx, my, mz), (0.34, 0.20, 0.21), peach)
    sphere("Nose", (mx + 0.02, my - 0.18, mz + 0.07), (0.075, 0.045, 0.055), cocoa_dark, outlined=False)
    curve("BigSmile", [(mx - 0.16, my - 0.16, mz - 0.03), (mx + 0.02, my - 0.20, mz - 0.10), (mx + 0.18, my - 0.15, mz - 0.03)], 0.020, cocoa_dark, outlined=False, taper_end=1.0)

    # Bochechas rosadas e olhos grandes brilhantes à frente da máscara facial
    sphere("BlushL", (hx - 0.24, hy - 0.42, hz - 0.08), (0.085, 0.04, 0.05), m["blush"], outlined=False)
    sphere("BlushR", (hx + 0.30, hy - 0.38, hz - 0.08), (0.080, 0.04, 0.05), m["blush"], outlined=False)
    add_storybook_eyes_34((hx, hy, hz), (0.34, 0.18, 0.10), cocoa_dark, m, spread=0.19, y_front=-0.43, z_off=0.06)


def build_big_cat(m, jaguar=False):
    if jaguar:
        coat = material("JaguarGold", (0.96, 0.68, 0.22), emission_boost=0.38)
        mark_dark = material("JaguarRosetteDark", (0.24, 0.12, 0.07), emission_boost=0.14)
        mark_inner = material("JaguarRosetteCenter", (0.76, 0.44, 0.14), emission_boost=0.32)
        iris_col = (0.28, 0.56, 0.22)  # Olhos verde-esmeralda/âmbar da onça
    else:
        coat = material("TigerAmber", (0.98, 0.52, 0.16), emission_boost=0.38)
        mark_dark = material("TigerStripeDark", (0.22, 0.10, 0.06), emission_boost=0.12)
        mark_inner = coat
        iris_col = (0.76, 0.44, 0.10)  # Olhos âmbar dourados do tigre

    cream = material("FelineCream", (1.00, 0.94, 0.82), emission_boost=0.42)
    nose_pink = material("FelinePinkNose", (0.94, 0.46, 0.52), emission_boost=0.38)

    # Corpo ágil e elegante com peito creme
    sphere("Body", (-0.18, 0.0, 0.92), (0.88, 0.48, 0.52), coat)
    sphere("Chest", (0.36, -0.06, 1.02), (0.48, 0.46, 0.52), coat)
    sphere("CreamChestBib", (0.46, -0.30, 0.98), (0.34, 0.24, 0.40), cream, outlined=False)
    sphere("CreamBelly", (-0.14, -0.26, 0.74), (0.64, 0.26, 0.30), cream, outlined=False)

    # Padronagem pintada RENTE ao corpo (outlined=False: zero espinhos, zero donuts saltados!)
    if jaguar:
        rosettes = [
            (-0.62, -0.34, 1.06, 0.15),
            (-0.24, -0.38, 1.14, 0.16),
            (0.14, -0.36, 1.08, 0.15),
            (-0.44, -0.38, 0.92, 0.14),
            (-0.04, -0.39, 0.94, 0.14),
        ]
        for idx, (rx, ry, rz, rad) in enumerate(rosettes):
            sphere(f"RosetteOuter_{idx}", (rx, ry, rz), (rad, 0.10, rad * 0.88), mark_dark, outlined=False)
            sphere(f"RosetteInner_{idx}", (rx, ry - 0.025, rz), (rad * 0.52, 0.09, rad * 0.46), mark_inner, outlined=False)
    else:
        stripes = [
            (-0.60, -0.32, 1.04, 0.065, 0.26, 0.18),
            (-0.34, -0.35, 1.08, 0.065, 0.28, 0.10),
            (-0.08, -0.36, 1.06, 0.065, 0.28, -0.05),
            (0.18, -0.34, 1.04, 0.062, 0.25, -0.14),
        ]
        for idx, (sx, sy, sz, w, h, lean) in enumerate(stripes):
            sphere(f"TigerStripe_{idx}", (sx, sy, sz), (w, 0.12, h), mark_dark, (0, lean, 0), outlined=False)

    # 4 Patas almofadadas com patinhas creme
    leg_positions = [(-0.62, 0.12), (-0.22, -0.12), (0.24, 0.14), (0.50, -0.12)]
    for idx, (lx, ly) in enumerate(leg_positions):
        cylinder_between(f"Leg_{idx}", (lx, ly, 0.58), (lx, ly, 0.16), 0.13, coat)
        sphere(f"Paw_{idx}", (lx + 0.04, ly - 0.03, 0.12), (0.17, 0.17, 0.11), cream)

    # Cauda longa expressiva curvada para cima
    tail_pts = [(-0.96, 0.0, 1.04), (-1.34, 0.0, 1.18), (-1.52, 0.0, 1.44)]
    curve("Tail", tail_pts, 0.085, coat, taper_end=0.75)
    sphere("TailTip", (-1.52, 0.0, 1.46), (0.095, 0.095, 0.095), mark_dark, outlined=False)
    sphere("TailBand1", (-1.22, -0.05, 1.13), (0.06, 0.08, 0.085), mark_dark, outlined=False)
    sphere("TailBand2", (-1.40, -0.05, 1.29), (0.06, 0.08, 0.085), mark_dark, outlined=False)

    # Cabeça felina amigável em 3/4 com bochechas fofas
    hx, hy, hz = (0.64, -0.12, 1.62)
    sphere("Head", (hx, hy, hz), (0.50, 0.45, 0.46), coat)
    # Bochechas fofas creme (ruffs laterais)
    sphere("CheekRuffL", (hx - 0.28, hy - 0.22, hz - 0.10), (0.26, 0.20, 0.22), cream, outlined=False)
    sphere("CheekRuffR", (hx + 0.34, hy - 0.16, hz - 0.10), (0.24, 0.20, 0.22), cream, outlined=False)

    # Marcas de testa e bochecha (sem contorno)
    if not jaguar:
        sphere("ForeheadStripe", (hx + 0.02, hy - 0.34, hz + 0.26), (0.045, 0.10, 0.14), mark_dark, outlined=False)
        sphere("CheekStripeL1", (hx - 0.34, hy - 0.34, hz - 0.06), (0.09, 0.06, 0.028), mark_dark, outlined=False)
        sphere("CheekStripeL2", (hx - 0.32, hy - 0.34, hz - 0.14), (0.08, 0.06, 0.026), mark_dark, outlined=False)
    else:
        sphere("HeadSpot1", (hx - 0.14, hy - 0.32, hz + 0.28), (0.055, 0.08, 0.055), mark_dark, outlined=False)
        sphere("HeadSpot2", (hx + 0.16, hy - 0.30, hz + 0.28), (0.055, 0.08, 0.055), mark_dark, outlined=False)

    # Orelhas arredondadas de felino
    sphere("EarLeft", (hx - 0.34, hy + 0.02, hz + 0.38), (0.18, 0.12, 0.19), mark_dark, (0, 0.25, 0.1))
    sphere("EarLeftInner", (hx - 0.33, hy - 0.04, hz + 0.36), (0.11, 0.06, 0.12), cream, (0, 0.25, 0.1), outlined=False)
    sphere("EarRight", (hx + 0.36, hy + 0.08, hz + 0.38), (0.17, 0.12, 0.19), mark_dark, (0, -0.25, -0.1))
    sphere("EarRightInner", (hx + 0.35, hy + 0.02, hz + 0.36), (0.10, 0.06, 0.12), cream, (0, -0.25, -0.1), outlined=False)

    # Focinho creme, narizinho rosado e sorriso felino
    mx, my, mz = (hx + 0.06, hy - 0.36, hz - 0.14)
    sphere("Muzzle", (mx, my, mz), (0.28, 0.18, 0.18), cream)
    sphere("Nose", (mx + 0.02, my - 0.16, mz + 0.06), (0.085, 0.05, 0.06), nose_pink, outlined=False)
    curve("SmileL", [(mx + 0.02, my - 0.16, mz - 0.02), (mx - 0.06, my - 0.17, mz - 0.08), (mx - 0.14, my - 0.14, mz - 0.04)], 0.016, mark_dark, outlined=False, taper_end=1.0)
    curve("SmileR", [(mx + 0.02, my - 0.16, mz - 0.02), (mx + 0.10, my - 0.17, mz - 0.08), (mx + 0.17, my - 0.14, mz - 0.04)], 0.016, mark_dark, outlined=False, taper_end=1.0)

    # Bochechas rosadas e olhos brilhantes em 3/4
    sphere("BlushL", (hx - 0.24, hy - 0.39, hz - 0.08), (0.085, 0.04, 0.05), m["blush"], outlined=False)
    sphere("BlushR", (hx + 0.32, hy - 0.33, hz - 0.08), (0.080, 0.04, 0.05), m["blush"], outlined=False)
    add_storybook_eyes_34((hx, hy, hz), iris_col, mark_dark, m, spread=0.20, y_front=-0.38, z_off=0.05)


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
    # Standard preserva as cores vibrantes e quentes de livro ilustrado (sem o acinzentado do AgX!)
    scene.view_settings.view_transform = "Standard"
    scene.render.image_settings.color_depth = "8"

    scene.render.use_freestyle = True
    bpy.context.view_layer.use_freestyle = True
    line_set = bpy.context.view_layer.freestyle_settings.linesets[0]
    line_set.linestyle.color = srgb_to_linear((0.23, 0.11, 0.07))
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
    camera.location = (0.05, -12.0, 1.55)
    target = Vector((0.05, 0.0, 1.15))
    camera.rotation_euler = (target - Vector(camera.location)).to_track_quat("-Z", "Y").to_euler()
    camera_data.type = "ORTHO"
    camera_data.ortho_scale = 3.55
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
        light_obj.rotation_euler = (Vector((0, 0, 1.1)) - Vector(location)).to_track_quat("-Z", "Y").to_euler()

    area("WarmKey", (-3.2, -6.5, 5.5), 520, 5.0, (1.0, 0.95, 0.88))
    area("FrontFill", (3.5, -6.0, 3.0), 340, 5.0, (0.95, 0.97, 1.0))
    area("TopRim", (0.5, 2.5, 5.5), 320, 4.0, (1.0, 0.92, 0.76))

    world = bpy.data.worlds.get("Soft studio world") or bpy.data.worlds.new("Soft studio world")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (*srgb_to_linear((0.92, 0.90, 0.86)), 1.0)
        bg.inputs["Strength"].default_value = 0.45

    scene.render.filepath = os.path.join(OUTPUT_DIR, name + ".png")


def render_one(name, builder):
    setup_scene(name)
    mats = set_materials()
    builder(mats)
    bpy.ops.render.render(write_still=True)


os.makedirs(OUTPUT_DIR, exist_ok=True)
render_one("animal_vaca", lambda mats: build_cow_or_bull(mats, bull=False))
render_one("animal_boi", lambda mats: build_cow_or_bull(mats, bull=True))
render_one("animal_porco", build_pig)
render_one("animal_chimpanze", build_chimp)
render_one("animal_tigre", lambda mats: build_big_cat(mats, jaguar=False))
render_one("animal_onca", lambda mats: build_big_cat(mats, jaguar=True))

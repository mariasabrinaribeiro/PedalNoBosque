import bpy
import bmesh
import math
import os
import sys
import numpy as np
from mathutils import Vector, Euler

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
OUTPUT_DIR = os.path.abspath(os.path.join(SCRIPT_DIR, "..", "Assets", "Resources", "Floresta"))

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
    roughness=0.55,
    specular=0.35,
    emission_boost=0.22,
    coat=0.0,
    gradient_z=None,
):
    lin_base = srgb_to_linear(base_rgb)
    if shadow_rgb is None:
        shadow_rgb = tuple(max(0.0, c * 0.76) for c in base_rgb)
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

    factor_out = ao.outputs["AO"]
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
        mult = nodes.new("ShaderNodeMath")
        mult.operation = "MULTIPLY"
        links.new(map_r.outputs["Result"], mult.inputs[0])
        links.new(ao.outputs["AO"], mult.inputs[1])
        factor_out = mult.outputs["Value"]

    mix_col = nodes.new("ShaderNodeMix")
    mix_col.data_type = "RGBA"
    mix_col.inputs["A"].default_value = (*lin_shadow, 1.0)
    mix_col.inputs["B"].default_value = (*lin_base, 1.0)
    links.new(factor_out, mix_col.inputs["Factor"])
    links.new(mix_col.outputs["Result"], bsdf.inputs["Base Color"])

    bsdf.inputs["Roughness"].default_value = roughness
    if "Specular IOR Level" in bsdf.inputs:
        bsdf.inputs["Specular IOR Level"].default_value = specular
    if "Coat Weight" in bsdf.inputs and coat > 0.0:
        bsdf.inputs["Coat Weight"].default_value = coat
        if "Coat Roughness" in bsdf.inputs:
            bsdf.inputs["Coat Roughness"].default_value = 0.16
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


def add_bevel(obj, width=0.05, segments=3):
    mod = obj.modifiers.new("Bevel", "BEVEL")
    mod.width = width
    mod.segments = segments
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


def cylinder(name, location, radius, depth, mat, rotation=(0, 0, 0), outlined=True, vertices=36, bevel=0.04):
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=depth, location=location)
    obj = bpy.context.object
    obj.name = name
    obj.rotation_euler = rotation
    if bevel > 0.0:
        add_bevel(obj, bevel, 3)
    obj.data.materials.append(mat)
    smooth_shade(obj)
    link_to_collection(obj, outlined=outlined)
    return obj


def cone(name, location, r1, r2, depth, mat, rotation=(0, 0, 0), outlined=True, vertices=36, bevel=0.03):
    bpy.ops.mesh.primitive_cone_add(vertices=vertices, radius1=r1, radius2=r2, depth=depth, location=location)
    obj = bpy.context.object
    obj.name = name
    obj.rotation_euler = rotation
    if bevel > 0.0:
        add_bevel(obj, bevel, 3)
    obj.data.materials.append(mat)
    smooth_shade(obj)
    link_to_collection(obj, outlined=outlined)
    return obj


def torus(name, location, major_r, minor_r, mat, rotation=(0, 0, 0), outlined=True):
    bpy.ops.mesh.primitive_torus_add(
        major_radius=major_r, minor_radius=minor_r, major_segments=36, minor_segments=16, location=location
    )
    obj = bpy.context.object
    obj.name = name
    obj.rotation_euler = rotation
    obj.data.materials.append(mat)
    smooth_shade(obj)
    link_to_collection(obj, outlined=outlined)
    return obj


def bezier_tube(name, points, bevel_depth, mat, radii=None, outlined=True, resolution=20, fill_caps=True):
    data = bpy.data.curves.new(name, "CURVE")
    data.dimensions = "3D"
    data.resolution_u = resolution
    data.bevel_depth = bevel_depth
    data.bevel_resolution = 6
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


def leaf_mesh(name, location, scale, rotation, mat, outlined=True):
    """Folha pontuda e levemente arqueada de livro ilustrado."""
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=20, v_segments=14, radius=1.0)
    for v in bm.verts:
        # Afina nas duas pontas ao longo de X e achata em Z com curvatura
        tx = abs(v.co.x)
        taper = max(0.08, 1.0 - 0.72 * (tx ** 1.5))
        v.co.y *= 0.52 * taper
        v.co.z = v.co.z * 0.14 + 0.12 * (1.0 - tx * tx)
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.location = location
    obj.scale = scale
    obj.rotation_euler = rotation
    add_subsurf(obj, 1)
    obj.data.materials.append(mat)
    smooth_shade(obj)
    link_to_collection(obj, outlined=outlined)
    return obj


def setup_base_scene(ortho_scale=2.55, cam_loc=(0.0, -9.5, 3.0), cam_target=(0.0, 0.0, 0.08), samples=28):
    global MAIN_COL, NO_OUTLINE_COL
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    for datablocks in (
        bpy.data.materials,
        bpy.data.meshes,
        bpy.data.curves,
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
    scene.render.resolution_x = FOOD_RESOLUTION
    scene.render.resolution_y = FOOD_RESOLUTION
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.render.image_settings.color_depth = "8"
    scene.render.film_transparent = True
    scene.view_settings.view_transform = "Standard"
    scene.view_settings.look = "None"
    scene.view_settings.exposure = 0.06

    scene.render.use_freestyle = True
    bpy.context.view_layer.use_freestyle = True
    line_set = bpy.context.view_layer.freestyle_settings.linesets[0]
    line_set.linestyle.color = srgb_to_linear((0.23, 0.11, 0.06))
    line_set.linestyle.thickness = 2.7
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

    def add_area(light_name, loc, energy, size, rgb):
        ld = bpy.data.lights.new(light_name, "AREA")
        ld.energy = energy
        ld.shape = "DISK"
        ld.size = size
        ld.color = srgb_to_linear(rgb)
        lo = bpy.data.objects.new(light_name, ld)
        scene.collection.objects.link(lo)
        lo.location = loc
        lo.rotation_euler = (Vector(cam_target) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()

    add_area("WarmKey", (-3.8, -6.2, 6.2), 640, 5.2, (1.00, 0.95, 0.87))
    add_area("SoftFill", (4.2, -5.8, 3.2), 350, 5.8, (0.94, 0.96, 1.00))
    add_area("GoldenRim", (0.8, 3.4, 5.2), 360, 4.2, (1.00, 0.91, 0.72))

    world = bpy.data.worlds.get("StorybookWorld") or bpy.data.worlds.new("StorybookWorld")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (*srgb_to_linear((0.94, 0.91, 0.86)), 1.0)
        bg.inputs["Strength"].default_value = 0.42

    return scene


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
        target_max = int(w * 0.70)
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


# ==============================================================================
# MODELOS DOS 16 ALIMENTOS RESTANTES
# ==============================================================================

def build_maca():
    red = storybook_material("AppleRed", (0.94, 0.16, 0.20), (0.66, 0.07, 0.10), roughness=0.22, specular=0.68, coat=0.65, gradient_z=(-0.6, 0.7))
    stem_m = storybook_material("AppleStem", (0.46, 0.25, 0.12), (0.28, 0.14, 0.06), roughness=0.75)
    leaf_m = storybook_material("AppleLeaf", (0.26, 0.80, 0.28), (0.13, 0.52, 0.16), roughness=0.45, coat=0.25)
    shine_m = storybook_material("AppleShine", (1.0, 0.85, 0.85), (1.0, 0.85, 0.85), roughness=0.1, emission_boost=0.65)

    bpy.ops.mesh.primitive_uv_sphere_add(segments=44, ring_count=32, radius=0.82, location=(0.0, 0.0, 0.02))
    apple = bpy.context.object
    apple.name = "AppleBody"
    bm = bmesh.new()
    bm.from_mesh(apple.data)
    for v in bm.verts:
        r_xy = math.hypot(v.co.x, v.co.y)
        if v.co.z > 0.25:
            # Cavidade suave no topo da maçã
            dip = max(0.0, 1.0 - (r_xy / 0.52) ** 2) * 0.26
            v.co.z = v.co.z * 0.94 - dip
        else:
            # Leve afunilamento simpático na base
            t = max(0.0, -v.co.z / 0.82)
            scale_xy = 1.0 - 0.16 * (t ** 1.6)
            v.co.x *= scale_xy
            v.co.y *= scale_xy
            if r_xy < 0.35 and v.co.z < -0.5:
                v.co.z += (0.35 - r_xy) * 0.22
    bm.to_mesh(apple.data)
    bm.free()
    add_subsurf(apple, 1)
    apple.data.materials.append(red)
    smooth_shade(apple)
    link_to_collection(apple, outlined=True)

    bezier_tube("Stem", [(0.0, 0.0, 0.56), (0.04, -0.02, 0.84), (0.16, -0.04, 1.04)], 0.055, stem_m, radii=[0.85, 1.0, 1.15], outlined=True)
    leaf_mesh("Leaf", (0.38, -0.06, 0.86), (0.36, 0.34, 0.34), (math.radians(-18), math.radians(-22), math.radians(-12)), leaf_m, outlined=True)
    sphere("Gloss", (-0.34, -0.58, 0.28), (0.14, 0.06, 0.22), shine_m, (0.2, -0.3, 0.2), outlined=False)


def build_cenoura():
    orange = storybook_material("CarrotOrange", (1.00, 0.48, 0.10), (0.80, 0.28, 0.04), roughness=0.40, specular=0.42, coat=0.25)
    crease_m = storybook_material("CarrotRing", (0.80, 0.30, 0.05), (0.65, 0.22, 0.04), roughness=0.65)
    green = storybook_material("CarrotTop", (0.24, 0.78, 0.26), (0.12, 0.50, 0.15), roughness=0.48)

    root = bpy.data.objects.new("CarrotRoot", None)
    bpy.context.collection.objects.link(root)

    # Corpo cônico gordinho arredondado nas duas pontas
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=36, v_segments=28, radius=0.44)
    for v in bm.verts:
        # Estica de z=-1.05 (ponta fina) até z=+0.65 (ombro gordinho)
        tz = (v.co.z + 0.44) / 0.88  # 0..1
        v.co.z = -1.02 + tz * 1.66
        w_scale = 0.22 + 0.92 * (tz ** 0.65)
        v.co.x *= w_scale
        v.co.y *= w_scale
    mesh = bpy.data.meshes.new("CarrotMesh")
    bm.to_mesh(mesh)
    bm.free()
    body = bpy.data.objects.new("CarrotBody", mesh)
    bpy.context.collection.objects.link(body)
    add_subsurf(body, 1)
    body.data.materials.append(orange)
    smooth_shade(body)
    link_to_collection(body, outlined=True)
    body.parent = root

    # Sulcos horizontais sutis de cenoura ilustrada
    for rz, rr in ((0.20, 0.37), (-0.15, 0.31), (-0.50, 0.24)):
        ring = sphere(f"Groove_{rz}", (0.0, -rr + 0.02, rz), (0.16, 0.03, 0.028), crease_m, outlined=False)
        ring.parent = root

    # Tufo alegre de folhas verdes no topo
    for ang_deg, tilt in ((-34, -28), (0, -6), (34, 28)):
        lf = leaf_mesh(
            f"CarrotLeaf_{ang_deg}",
            (math.sin(math.radians(ang_deg)) * 0.22, 0.0, 0.88),
            (0.42, 0.38, 0.38),
            (math.radians(10), math.radians(-62), math.radians(90 + tilt)),
            green,
            outlined=True,
        )
        lf.parent = root

    root.rotation_euler = (math.radians(8), math.radians(42), math.radians(-12))


def build_nozes():
    nut_m = storybook_material("AcornBody", (0.78, 0.46, 0.18), (0.54, 0.28, 0.10), roughness=0.32, specular=0.52, coat=0.45)
    cap_m = storybook_material("AcornCap", (0.44, 0.23, 0.10), (0.26, 0.12, 0.05), roughness=0.72, specular=0.22)
    leaf_m = storybook_material("OakLeaf", (0.30, 0.76, 0.26), (0.15, 0.48, 0.14), roughness=0.50)

    # Folha verde na base + duas bolotas fofas (uma maior à frente, outra inclinada ao lado)
    leaf_mesh("OakLeafBg", (-0.18, 0.18, -0.38), (0.72, 0.56, 0.50), (math.radians(18), math.radians(12), math.radians(25)), leaf_m, outlined=True)

    configs = [
        ("AcornA", (-0.28, 0.06, -0.02), 0.92, (math.radians(6), math.radians(-22), math.radians(8))),
        ("AcornB", (0.34, -0.14, -0.08), 1.02, (math.radians(10), math.radians(18), math.radians(-8))),
    ]
    for name, loc, sc, rot in configs:
        grp = bpy.data.objects.new(name + "_Grp", None)
        bpy.context.collection.objects.link(grp)
        grp.location = loc
        grp.scale = (sc, sc, sc)
        grp.rotation_euler = rot

        # Corpo ovalado com pontinha embaixo
        nut = sphere(name + "_Nut", (0, 0, -0.10), (0.46, 0.46, 0.56), nut_m, outlined=True)
        tip = cone(name + "_Tip", (0, 0, -0.62), 0.16, 0.02, 0.20, nut_m, (math.radians(180), 0, 0), outlined=True, bevel=0.02)
        # Chapéu (boina) texturizado da bolota
        cap = sphere(name + "_Cap", (0, 0, 0.26), (0.54, 0.54, 0.30), cap_m, outlined=True)
        stem = cylinder(name + "_Stem", (0, 0, 0.58), 0.055, 0.24, cap_m, (0, math.radians(12), 0), outlined=True, bevel=0.02)
        for o in (nut, tip, cap, stem):
            o.parent = grp


def build_mel():
    jar_gold = storybook_material("HoneyGold", (1.00, 0.72, 0.10), (0.84, 0.46, 0.04), roughness=0.20, specular=0.70, coat=0.65, gradient_z=(-0.6, 0.5))
    lid_wood = storybook_material("HoneyCloth", (0.90, 0.52, 0.18), (0.68, 0.34, 0.10), roughness=0.62)
    label_m = storybook_material("HoneyLabel", (1.00, 0.95, 0.78), (0.90, 0.82, 0.60), roughness=0.75)
    drip_m = storybook_material("HoneyDrip", (1.00, 0.78, 0.12), (0.88, 0.54, 0.05), roughness=0.14, specular=0.78, coat=0.75)
    bee_hex = storybook_material("HoneyEmblem", (0.92, 0.56, 0.08), (0.76, 0.42, 0.04), roughness=0.50)

    # Pote bojudo de mel
    pot = sphere("HoneyPot", (0.0, 0.0, -0.08), (0.78, 0.74, 0.72), jar_gold, outlined=True)
    cylinder("PotBase", (0.0, 0.0, -0.62), 0.54, 0.20, jar_gold, outlined=True, bevel=0.06)
    # Faixa creme do rótulo + favinho dourado no centro
    cylinder("LabelBand", (0.0, -0.03, -0.10), 0.76, 0.42, label_m, outlined=False, bevel=0.03)
    cylinder("HexIcon", (0.0, -0.78, -0.10), 0.16, 0.05, bee_hex, (math.radians(90), 0, 0), outlined=False, vertices=6, bevel=0.01)

    # Tampa de madeira/pano com cordinha e mel escorrendo pela borda!
    cylinder("PotNeck", (0.0, 0.0, 0.48), 0.56, 0.20, lid_wood, outlined=True, bevel=0.05)
    sphere("PotLidTop", (0.0, 0.0, 0.62), (0.64, 0.62, 0.22), lid_wood, outlined=True)
    torus("Twine", (0.0, 0.0, 0.46), 0.57, 0.045, bee_hex, outlined=True)

    # Gotas grossas de mel dourado escorrendo com pontas arredondadas
    bezier_tube("HoneyDripA", [(0.34, -0.44, 0.44), (0.38, -0.58, 0.22), (0.36, -0.64, 0.00)], 0.082, drip_m, radii=[0.95, 0.85, 1.05], outlined=True, fill_caps=False)
    sphere("HoneyDropA", (0.36, -0.64, -0.02), (0.105, 0.095, 0.115), drip_m, outlined=True)
    bezier_tube("HoneyDripB", [(-0.24, -0.50, 0.44), (-0.26, -0.62, 0.29)], 0.070, drip_m, radii=[0.95, 1.05], outlined=True, fill_caps=False)
    sphere("HoneyDropB", (-0.26, -0.62, 0.27), (0.090, 0.082, 0.098), drip_m, outlined=True)


def build_sementes():
    leaf_m = storybook_material("SeedLeaf", (0.28, 0.80, 0.30), (0.14, 0.52, 0.16), roughness=0.46, coat=0.20)
    hull_m = storybook_material("SeedDark", (0.28, 0.22, 0.20), (0.15, 0.11, 0.10), roughness=0.38, specular=0.48, coat=0.35)
    stripe_m = storybook_material("SeedCream", (0.97, 0.93, 0.82), (0.84, 0.78, 0.64), roughness=0.50)

    # Folha larga acolhendo 3 sementes de girassol listradas gordinhas
    leaf_mesh("BaseLeaf", (0.0, 0.0, -0.18), (1.08, 1.18, 0.70), (math.radians(14), math.radians(-8), math.radians(16)), leaf_m, outlined=True)

    seed_layout = [
        ("Seed1", (-0.36, -0.08, 0.12), (math.radians(18), math.radians(-16), math.radians(28))),
        ("Seed2", (0.34, -0.06, 0.12), (math.radians(18), math.radians(16), math.radians(-26))),
        ("Seed3", (0.00, 0.16, 0.22), (math.radians(24), math.radians(0), math.radians(4))),
    ]
    for sname, sloc, srot in seed_layout:
        sg = bpy.data.objects.new(sname + "_G", None)
        bpy.context.collection.objects.link(sg)
        sg.location = sloc
        sg.rotation_euler = srot
        # Gota de semente
        bm = bmesh.new()
        bmesh.ops.create_uvsphere(bm, u_segments=24, v_segments=18, radius=0.32)
        for v in bm.verts:
            ty = (v.co.y + 0.32) / 0.64
            v.co.x *= 0.68 * (0.35 + 0.85 * math.sin(ty * math.pi * 0.85))
            v.co.z *= 0.42
            v.co.y *= 1.25
        m = bpy.data.meshes.new(sname + "_M")
        bm.to_mesh(m)
        bm.free()
        so = bpy.data.objects.new(sname, m)
        bpy.context.collection.objects.link(so)
        add_subsurf(so, 1)
        so.data.materials.append(hull_m)
        smooth_shade(so)
        link_to_collection(so, outlined=True)
        so.parent = sg
        # Listras claras características da semente de girassol
        for dx in (-0.085, 0.0, 0.085):
            st = sphere(f"{sname}_St_{dx}", (dx, 0.0, 0.11), (0.026, 0.30, 0.04), stripe_m, outlined=False)
            st.parent = sg


def build_frutas_silvestres():
    berry_purple = storybook_material("BerryPurple", (0.44, 0.16, 0.72), (0.24, 0.07, 0.44), roughness=0.22, specular=0.68, coat=0.65)
    berry_blue = storybook_material("BerryBlue", (0.24, 0.34, 0.82), (0.12, 0.18, 0.54), roughness=0.24, specular=0.65, coat=0.60)
    berry_red = storybook_material("BerryRuby", (0.92, 0.16, 0.32), (0.64, 0.07, 0.18), roughness=0.22, specular=0.68, coat=0.65)
    leaf_m = storybook_material("BerryLeaf", (0.24, 0.78, 0.28), (0.12, 0.50, 0.15), roughness=0.46)

    leaf_mesh("LeafL", (-0.46, 0.16, 0.26), (0.58, 0.52, 0.48), (math.radians(16), math.radians(-22), math.radians(38)), leaf_m, outlined=True)
    leaf_mesh("LeafR", (0.46, 0.16, 0.26), (0.58, 0.52, 0.48), (math.radians(16), math.radians(22), math.radians(-38)), leaf_m, outlined=True)

    # Cacho farto de mirtilos/amoras + framboesa rubi central
    sphere("BlueberryL", (-0.42, -0.10, -0.06), (0.42, 0.42, 0.40), berry_blue, outlined=True)
    sphere("BlackberryBack", (0.00, 0.12, 0.22), (0.44, 0.44, 0.42), berry_purple, outlined=True)
    sphere("BlueberryR", (0.44, -0.08, -0.04), (0.42, 0.42, 0.40), berry_purple, outlined=True)
    # Framboesa de gominhos na frente
    rasp_center = (0.02, -0.32, -0.18)
    sphere("RaspCore", rasp_center, (0.34, 0.34, 0.34), berry_red, outlined=True)
    for az in range(8):
        ang = 2.0 * math.pi * az / 8.0
        sphere(f"DrupeMid_{az}", (rasp_center[0] + math.cos(ang) * 0.24, rasp_center[1] + math.sin(ang) * 0.24, rasp_center[2]), (0.14, 0.14, 0.14), berry_red, outlined=True)
        sphere(f"DrupeTop_{az}", (rasp_center[0] + math.cos(ang + 0.4) * 0.16, rasp_center[1] + math.sin(ang + 0.4) * 0.16, rasp_center[2] + 0.18), (0.13, 0.13, 0.13), berry_red, outlined=True)


def build_pao():
    crust = storybook_material("BreadCrust", (0.90, 0.56, 0.20), (0.68, 0.36, 0.10), roughness=0.48, specular=0.35, coat=0.22, gradient_z=(-0.4, 0.55))
    crumb = storybook_material("BreadSlash", (1.00, 0.90, 0.62), (0.90, 0.74, 0.42), roughness=0.72)

    # Pão artesanal italiano/brioche dourado e fofinho
    loaf = sphere("BreadLoaf", (0.0, 0.0, 0.0), (1.02, 0.74, 0.62), crust, (0.0, 0.0, math.radians(-16)), outlined=True)
    bm = bmesh.new()
    bm.from_mesh(loaf.data)
    for v in bm.verts:
        if v.co.z < -0.15:
            v.co.z = -0.15 + (v.co.z + 0.15) * 0.32
    bm.to_mesh(loaf.data)
    bm.free()
    add_subsurf(loaf, 1)

    # 3 cortes diagonais claros bem visíveis na frente do pão artesanal
    for i, ox in enumerate((-0.38, 0.0, 0.38)):
        sphere(
            f"BreadScore_{i}",
            (ox, -0.22, 0.49 - abs(ox) * 0.12),
            (0.10, 0.38, 0.09),
            crumb,
            (math.radians(24), math.radians(8 * (ox / 0.38 if ox != 0 else 0)), math.radians(22)),
            outlined=False,
        )


def build_refrigerante():
    can_red = storybook_material("SodaRed", (0.92, 0.14, 0.18), (0.66, 0.06, 0.10), roughness=0.24, specular=0.68, coat=0.62)
    stripe_w = storybook_material("SodaStripe", (1.00, 0.99, 0.97), (0.88, 0.88, 0.90), roughness=0.30)
    alu = storybook_material("Aluminum", (0.86, 0.89, 0.93), (0.62, 0.66, 0.72), roughness=0.22, specular=0.80, coat=0.50)
    straw_m = storybook_material("StrawYellow", (1.00, 0.84, 0.16), (0.86, 0.64, 0.06), roughness=0.35)

    grp = bpy.data.objects.new("SodaGrp", None)
    bpy.context.collection.objects.link(grp)

    body = cylinder("CanBody", (0, 0, -0.08), 0.56, 1.32, can_red, outlined=True, bevel=0.09)
    wave = cylinder("CanStripe", (0, 0, -0.08), 0.576, 0.28, stripe_w, outlined=False, bevel=0.025)
    rim_top = torus("CanRimTop", (0, 0, 0.58), 0.50, 0.055, alu, outlined=True)
    lid = cylinder("CanLid", (0, 0, 0.56), 0.49, 0.06, alu, outlined=False, bevel=0.01)
    rim_bot = torus("CanRimBot", (0, 0, -0.74), 0.49, 0.05, alu, outlined=True)
    straw = bezier_tube("Straw", [(0.12, 0.0, 0.56), (0.16, -0.02, 0.98), (0.42, -0.06, 1.12)], 0.058, straw_m, outlined=True)

    for o in (body, wave, rim_top, lid, rim_bot, straw):
        o.parent = grp
    grp.rotation_euler = (0.0, math.radians(-8), 0.0)


def build_suco():
    juice_m = storybook_material("OrangeJuice", (1.00, 0.60, 0.08), (0.88, 0.38, 0.02), roughness=0.18, specular=0.72, coat=0.68, gradient_z=(-0.7, 0.5))
    glass_rim = storybook_material("GlassRim", (0.94, 0.98, 1.00), (0.78, 0.88, 0.94), roughness=0.15, specular=0.85, emission_boost=0.38)
    straw_g = storybook_material("GreenStraw", (0.24, 0.80, 0.34), (0.12, 0.54, 0.20), roughness=0.32)
    peel_m = storybook_material("OrangePeel", (1.00, 0.50, 0.06), (0.84, 0.32, 0.02), roughness=0.38)
    pulp_m = storybook_material("OrangePulp", (1.00, 0.82, 0.24), (0.94, 0.64, 0.10), roughness=0.35)

    # Copo arredondado de suco de laranja fresquinho
    cone("JuiceCup", (0.0, 0.0, -0.10), 0.48, 0.64, 1.28, juice_m, outlined=True, bevel=0.07)
    torus("CupTopRim", (0.0, 0.0, 0.54), 0.62, 0.055, glass_rim, outlined=True)
    cylinder("JuiceFoam", (0.0, 0.0, 0.48), 0.59, 0.08, pulp_m, outlined=False, bevel=0.02)

    # Rodela de laranja encaixada na borda + canudinho verde dobrado
    cylinder("OrangeSliceOuter", (-0.56, -0.10, 0.56), 0.34, 0.09, peel_m, (math.radians(82), math.radians(-15), math.radians(18)), outlined=True, bevel=0.02)
    cylinder("OrangeSliceInner", (-0.56, -0.11, 0.56), 0.27, 0.095, pulp_m, (math.radians(82), math.radians(-15), math.radians(18)), outlined=False, bevel=0.01)
    bezier_tube("JuiceStraw", [(0.18, 0.04, 0.48), (0.24, 0.02, 0.96), (0.50, -0.04, 1.08)], 0.058, straw_g, outlined=True)


def build_coxinha():
    crust = storybook_material("CoxinhaGold", (0.94, 0.58, 0.16), (0.70, 0.36, 0.07), roughness=0.46, specular=0.36, coat=0.20, gradient_z=(-0.65, 0.85))
    leaf_m = storybook_material("Parsley", (0.24, 0.78, 0.26), (0.12, 0.50, 0.14), roughness=0.48)
    napkin_m = storybook_material("PaperCup", (1.00, 0.98, 0.92), (0.88, 0.82, 0.72), roughness=0.78)

    # Forminha de papel plissada discreta na base + coxinha dourada em gota clássica!
    cone("PaperBase", (0.0, 0.0, -0.52), 0.52, 0.68, 0.32, napkin_m, outlined=True, vertices=20, bevel=0.03)

    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=40, v_segments=32, radius=0.72)
    for v in bm.verts:
        # Gota: base gordinha embaixo, ponta crocante afilada em cima!
        tz = (v.co.z + 0.72) / 1.44  # 0 embaixo .. 1 em cima
        v.co.z = -0.56 + tz * 1.62
        if tz > 0.38:
            u = min(1.0, max(0.0, (tz - 0.38) / 0.62))
            taper = max(0.06, (1.0 - u) ** 0.85)
            v.co.x *= taper
            v.co.y *= taper
        else:
            swell = 1.0 + 0.10 * math.sin((tz / 0.38) * math.pi)
            v.co.x *= swell
            v.co.y *= swell
    mesh = bpy.data.meshes.new("CoxinhaMesh")
    bm.to_mesh(mesh)
    bm.free()
    cx_obj = bpy.data.objects.new("CoxinhaBody", mesh)
    bpy.context.collection.objects.link(cx_obj)
    add_subsurf(cx_obj, 1)
    cx_obj.data.materials.append(crust)
    smooth_shade(cx_obj)
    link_to_collection(cx_obj, outlined=True)

    leaf_mesh("GarnishL", (-0.58, -0.26, -0.44), (0.34, 0.30, 0.30), (math.radians(20), math.radians(-14), math.radians(32)), leaf_m, outlined=True)


def build_doces():
    stick_m = storybook_material("LollyStick", (1.00, 0.99, 0.96), (0.86, 0.84, 0.82), roughness=0.35)
    pink_m = storybook_material("CandyPink", (0.98, 0.34, 0.66), (0.78, 0.16, 0.46), roughness=0.22, specular=0.68, coat=0.62)
    yellow_m = storybook_material("CandyYellow", (1.00, 0.86, 0.24), (0.88, 0.64, 0.08), roughness=0.24, specular=0.65, coat=0.58)
    blue_m = storybook_material("CandySky", (0.28, 0.78, 1.00), (0.14, 0.52, 0.82), roughness=0.22, specular=0.68, coat=0.62)

    grp = bpy.data.objects.new("CandyGrp", None)
    bpy.context.collection.objects.link(grp)

    st = cylinder("Stick", (-0.12, 0.04, -0.52), 0.065, 0.95, stick_m, outlined=True, bevel=0.02)
    disc = cylinder("LollyDisc", (-0.12, 0.0, 0.22), 0.64, 0.22, pink_m, (math.radians(82), 0, 0), outlined=True, bevel=0.08)

    # Espiral cremosa amarela e azul na frente do pirulito
    pts_y = []
    pts_b = []
    for i in range(26):
        t = i / 25.0
        ang = t * math.pi * 3.6
        r = 0.05 + 0.48 * t
        pts_y.append((-0.12 + math.cos(ang) * r, -0.11, 0.22 + math.sin(ang) * r))
        pts_b.append((-0.12 + math.cos(ang + math.pi) * r * 0.88, -0.11, 0.22 + math.sin(ang + math.pi) * r * 0.88))
    sw_y = bezier_tube("SwirlY", pts_y, 0.048, yellow_m, outlined=False, resolution=12)
    sw_b = bezier_tube("SwirlB", pts_b, 0.042, blue_m, outlined=False, resolution=12)

    for o in (st, disc, sw_y, sw_b):
        o.parent = grp
    grp.rotation_euler = (0.0, math.radians(16), 0.0)

    # Bombom embrulhado fofo ao lado na base
    sphere("BonbonCenter", (0.48, -0.24, -0.44), (0.26, 0.24, 0.24), blue_m, outlined=True)
    cone("WrapL", (0.20, -0.24, -0.44), 0.18, 0.03, 0.22, yellow_m, (0, math.radians(90), 0), outlined=True, bevel=0.02)
    cone("WrapR", (0.76, -0.24, -0.44), 0.18, 0.03, 0.22, yellow_m, (0, math.radians(-90), 0), outlined=True, bevel=0.02)


def build_pipoca():
    red_m = storybook_material("BucketRed", (0.92, 0.16, 0.20), (0.68, 0.07, 0.10), roughness=0.42)
    white_m = storybook_material("BucketWhite", (1.00, 0.99, 0.96), (0.88, 0.86, 0.82), roughness=0.45)
    pop_light = storybook_material("PopLight", (1.00, 0.96, 0.66), (0.90, 0.76, 0.34), roughness=0.62)
    pop_butter = storybook_material("PopButter", (1.00, 0.86, 0.32), (0.86, 0.62, 0.12), roughness=0.58)

    # Balde listrado vermelho e branco por setores alternados!
    n_stripes = 12
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=n_stripes * 2, radius1=0.48, radius2=0.68, depth=1.02)
    mesh = bpy.data.meshes.new("PopBucketMesh")
    bm.to_mesh(mesh)
    bm.free()
    bucket = bpy.data.objects.new("PopBucket", mesh)
    bucket.location = (0.0, 0.0, -0.26)
    bpy.context.collection.objects.link(bucket)
    bucket.data.materials.append(white_m)
    bucket.data.materials.append(red_m)
    for poly in bucket.data.polygons:
        if abs(poly.normal.z) < 0.5:
            ang = math.atan2(poly.center.y, poly.center.x) + math.pi
            sector = int((ang / (2.0 * math.pi)) * n_stripes) % 2
            poly.material_index = sector
        poly.use_smooth = False
    add_bevel(bucket, 0.02, 2)
    link_to_collection(bucket, outlined=True)

    torus("BucketRim", (0.0, 0.0, 0.25), 0.67, 0.045, red_m, outlined=True)

    # Nuvem fofa de pipocas amanteigadas transbordando no topo!
    kernels = [
        (0.0, 0.0, 0.56, 0.34, pop_light),
        (-0.36, -0.18, 0.42, 0.28, pop_butter),
        (0.36, -0.16, 0.42, 0.28, pop_light),
        (-0.16, -0.36, 0.38, 0.26, pop_light),
        (0.20, -0.34, 0.40, 0.26, pop_butter),
        (-0.42, 0.16, 0.40, 0.27, pop_light),
        (0.42, 0.18, 0.40, 0.27, pop_butter),
        (0.0, 0.32, 0.44, 0.28, pop_butter),
        (-0.18, 0.06, 0.68, 0.24, pop_butter),
        (0.20, -0.04, 0.66, 0.24, pop_light),
    ]
    for idx, (kx, ky, kz, kr, km) in enumerate(kernels):
        sphere(f"Pop_{idx}_A", (kx, ky, kz), (kr, kr * 0.92, kr * 0.88), km, outlined=True)
        sphere(f"Pop_{idx}_B", (kx + kr * 0.35, ky - kr * 0.25, kz + kr * 0.22), (kr * 0.62, kr * 0.62, kr * 0.58), km, outlined=True)


def build_salada_frutas_bosque():
    wood_m = storybook_material("WoodBowl", (0.66, 0.36, 0.18), (0.44, 0.22, 0.10), roughness=0.62)
    wood_rim = storybook_material("WoodRim", (0.82, 0.52, 0.26), (0.62, 0.36, 0.16), roughness=0.55)
    red_m = storybook_material("FruitRed", (0.94, 0.18, 0.22), (0.68, 0.08, 0.12), roughness=0.25, coat=0.55)
    org_m = storybook_material("FruitOrange", (1.00, 0.62, 0.10), (0.84, 0.38, 0.04), roughness=0.28, coat=0.50)
    purp_m = storybook_material("FruitBerry", (0.48, 0.18, 0.76), (0.26, 0.08, 0.48), roughness=0.24, coat=0.55)
    green_m = storybook_material("FruitLeaf", (0.28, 0.80, 0.28), (0.14, 0.52, 0.16), roughness=0.45)

    # Tigela rústica de madeira arredondada
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=40, v_segments=24, radius=0.88)
    for v in bm.verts:
        if v.co.z > 0.08:
            v.co.z = 0.08
        else:
            v.co.z *= 0.74
    m = bpy.data.meshes.new("SaladBowlMesh")
    bm.to_mesh(m)
    bm.free()
    bowl = bpy.data.objects.new("SaladBowl", m)
    bowl.location = (0.0, 0.0, -0.10)
    bpy.context.collection.objects.link(bowl)
    add_subsurf(bowl, 1)
    bowl.data.materials.append(wood_m)
    smooth_shade(bowl)
    link_to_collection(bowl, outlined=True)
    torus("BowlRim", (0.0, 0.0, -0.02), 0.85, 0.055, wood_rim, outlined=True)

    # Frutas coloridas e folhinhas preenchendo a tigela
    sphere("AppleChunk", (-0.34, -0.14, 0.20), (0.34, 0.30, 0.28), red_m, outlined=True)
    sphere("OrangeChunk", (0.32, -0.16, 0.20), (0.34, 0.32, 0.28), org_m, outlined=True)
    sphere("TopStrawb", (0.00, 0.06, 0.34), (0.32, 0.32, 0.32), red_m, outlined=True)
    sphere("BerryA", (-0.10, -0.36, 0.18), (0.20, 0.20, 0.20), purp_m, outlined=True)
    sphere("BerryB", (0.44, 0.18, 0.22), (0.22, 0.22, 0.22), purp_m, outlined=True)
    sphere("BerryC", (-0.44, 0.18, 0.22), (0.22, 0.22, 0.22), org_m, outlined=True)
    leaf_mesh("SaladMintL", (-0.54, 0.0, 0.24), (0.34, 0.30, 0.30), (0.2, -0.4, 0.4), green_m, outlined=True)
    leaf_mesh("SaladMintR", (0.54, -0.02, 0.24), (0.34, 0.30, 0.30), (0.2, 0.4, -0.4), green_m, outlined=True)


def build_cesta_da_lua():
    wicker = storybook_material("Wicker", (0.76, 0.48, 0.22), (0.52, 0.30, 0.12), roughness=0.68)
    cloth_moon = storybook_material("MoonCloth", (0.48, 0.38, 0.84), (0.28, 0.20, 0.58), roughness=0.62)
    star_gold = storybook_material("MoonGold", (1.00, 0.86, 0.26), (0.86, 0.62, 0.08), roughness=0.22, specular=0.75, emission_boost=0.38, coat=0.55)
    berry_glow = storybook_material("MoonBerry", (0.66, 0.44, 1.00), (0.40, 0.22, 0.76), roughness=0.25, emission_boost=0.32, coat=0.55)
    apple_red = storybook_material("BasketApple", (0.94, 0.20, 0.24), (0.68, 0.08, 0.12), roughness=0.25, coat=0.55)

    # Cesta de vime com alça arqueada + toalhinha lilás noturna + frutas & estrela dourada!
    cone("WickerBase", (0.0, 0.0, -0.34), 0.56, 0.82, 0.66, wicker, outlined=True, bevel=0.05)
    torus("WickerRim", (0.0, 0.0, 0.00), 0.80, 0.065, cloth_moon, outlined=True)
    bezier_tube("BasketHandle", [(-0.76, 0.0, 0.02), (-0.54, 0.0, 0.82), (0.54, 0.0, 0.82), (0.76, 0.0, 0.02)], 0.072, wicker, outlined=True)

    sphere("MoonApple", (-0.30, -0.10, 0.18), (0.30, 0.30, 0.28), apple_red, outlined=True)
    sphere("MoonFruitA", (0.28, -0.12, 0.18), (0.28, 0.28, 0.26), berry_glow, outlined=True)
    sphere("MoonFruitB", (0.02, 0.14, 0.22), (0.26, 0.26, 0.24), star_gold, outlined=True)
    # Estrelinha/medalhão lunar brilhante pendurado na frente da cesta
    cylinder("MoonStar", (0.0, -0.74, -0.22), 0.22, 0.07, star_gold, (math.radians(80), 0, 0), outlined=True, vertices=5, bevel=0.02)


def build_geleia_silvestre():
    jam_m = storybook_material("WildJam", (0.54, 0.14, 0.62), (0.30, 0.06, 0.38), roughness=0.20, specular=0.72, coat=0.68, gradient_z=(-0.65, 0.45))
    cloth_pink = storybook_material("GinghamLid", (0.96, 0.46, 0.72), (0.76, 0.26, 0.52), roughness=0.65)
    twine_m = storybook_material("JamTwine", (0.94, 0.78, 0.50), (0.74, 0.56, 0.30), roughness=0.70)
    label_m = storybook_material("JamLabel", (1.00, 0.96, 0.86), (0.90, 0.84, 0.72), roughness=0.72)

    cylinder("JamJar", (0.0, 0.0, -0.14), 0.64, 1.04, jam_m, outlined=True, bevel=0.14)
    cylinder("JamLabel", (0.0, 0.0, -0.16), 0.660, 0.42, label_m, outlined=False, bevel=0.025)
    sphere("LabelBerry", (0.0, -0.665, -0.16), (0.15, 0.05, 0.15), jam_m, outlined=False)

    # Tampinha de tecido franzido fofa no topo com cordinha
    sphere("ClothCap", (0.0, 0.0, 0.48), (0.72, 0.72, 0.24), cloth_pink, outlined=True)
    cone("ClothRuffle", (0.0, 0.0, 0.34), 0.76, 0.62, 0.18, cloth_pink, outlined=True, vertices=18, bevel=0.02)
    torus("JamCord", (0.0, 0.0, 0.38), 0.65, 0.042, twine_m, outlined=True)


def build_tortinha_de_maca():
    pastry = storybook_material("PiePastry", (0.94, 0.64, 0.24), (0.72, 0.42, 0.12), roughness=0.52, specular=0.32, coat=0.18)
    filling = storybook_material("AppleFilling", (0.88, 0.26, 0.16), (0.64, 0.14, 0.08), roughness=0.22, specular=0.68, coat=0.62)
    pan_m = storybook_material("PieCrustBase", (0.80, 0.48, 0.18), (0.58, 0.32, 0.10), roughness=0.62)

    # Base canelada de tortinha + recheio brilhante de maçã com canela + tiras trançadas (lattice)!
    cone("PieBase", (0.0, 0.0, -0.22), 0.72, 0.90, 0.40, pan_m, outlined=True, vertices=24, bevel=0.05)
    cylinder("PieFilling", (0.0, 0.0, -0.02), 0.80, 0.12, filling, outlined=False, bevel=0.03)

    # Borda ondulada de massa folhada ao redor
    n_crimps = 18
    for i in range(n_crimps):
        ang = 2.0 * math.pi * i / n_crimps
        sphere(f"Crimp_{i}", (math.cos(ang) * 0.84, math.sin(ang) * 0.84, 0.04), (0.16, 0.16, 0.10), pastry, outlined=True)

    # Tiras de massa cruzadas em treliça sobre o recheio
    for offset in (-0.36, 0.0, 0.36):
        half_len = math.sqrt(max(0.05, 0.78 * 0.78 - offset * offset))
        bezier_tube(f"LatX_{offset}", [(-half_len, offset, 0.06), (0.0, offset, 0.12), (half_len, offset, 0.06)], 0.068, pastry, outlined=True)
        bezier_tube(f"LatY_{offset}", [(offset, -half_len, 0.07), (offset, 0.0, 0.13), (offset, half_len, 0.07)], 0.068, pastry, outlined=True)


FOOD_JOBS = [
    ("food_maca.png", build_maca, 2.50, (0.0, -9.5, 2.35), (0.0, 0.0, 0.12)),
    ("food_cenoura.png", build_cenoura, 2.68, (0.0, -9.5, 2.60), (0.0, 0.0, 0.05)),
    ("food_nozes.png", build_nozes, 2.55, (0.0, -9.5, 2.95), (0.0, 0.0, 0.02)),
    ("food_mel.png", build_mel, 2.48, (0.0, -9.5, 2.45), (0.0, 0.0, 0.04)),
    ("food_sementes.png", build_sementes, 2.58, (0.0, -9.5, 4.40), (0.0, 0.0, 0.02)),
    ("food_frutas_silvestres.png", build_frutas_silvestres, 2.45, (0.0, -9.5, 3.10), (0.0, 0.0, 0.02)),
    ("food_pao.png", build_pao, 2.42, (0.0, -9.5, 3.60), (0.0, 0.0, 0.08)),
    ("food_refrigerante.png", build_refrigerante, 2.62, (0.0, -9.5, 2.45), (0.08, 0.0, 0.12)),
    ("food_suco.png", build_suco, 2.62, (0.0, -9.5, 2.55), (0.0, 0.0, 0.12)),
    ("food_coxinha.png", build_coxinha, 2.55, (0.0, -9.5, 2.25), (0.0, 0.0, 0.14)),
    ("food_doces.png", build_doces, 2.60, (0.0, -9.5, 2.20), (0.08, 0.0, 0.02)),
    ("food_pipoca.png", build_pipoca, 2.56, (0.0, -9.5, 2.65), (0.0, 0.0, 0.12)),
    ("food_salada_frutas_bosque.png", build_salada_frutas_bosque, 2.48, (0.0, -9.5, 3.85), (0.0, 0.0, 0.04)),
    ("food_cesta_da_lua.png", build_cesta_da_lua, 2.58, (0.0, -9.5, 2.85), (0.0, 0.0, 0.12)),
    ("food_geleia_silvestre.png", build_geleia_silvestre, 2.46, (0.0, -9.5, 2.45), (0.0, 0.0, 0.04)),
    ("food_tortinha_de_maca.png", build_tortinha_de_maca, 2.38, (0.0, -9.5, 4.55), (0.0, 0.0, 0.00)),
]


def main():
    os.makedirs(OUTPUT_DIR, exist_ok=True)
    only_filter = None
    if "--" in sys.argv:
        extra = sys.argv[sys.argv.index("--") + 1 :]
        if extra:
            only_filter = set(extra)

    for filename, builder, ortho, cam_loc, cam_target in FOOD_JOBS:
        if only_filter and filename not in only_filter:
            continue
        scene = setup_base_scene(ortho_scale=ortho, cam_loc=cam_loc, cam_target=cam_target, samples=28)
        builder()
        raw_path = os.path.join(OUTPUT_DIR, "_raw_" + filename)
        final_path = os.path.join(OUTPUT_DIR, filename)
        scene.render.filepath = raw_path
        bpy.ops.render.render(write_still=True)
        compose_food_badge(raw_path, final_path)
        if os.path.exists(raw_path):
            os.remove(raw_path)
        print(f"[FOOD OK] {final_path}")


if __name__ == "__main__":
    main()

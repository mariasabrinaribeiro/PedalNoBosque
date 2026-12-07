import math
import os
import bpy

OUT_DIR = os.path.abspath(
    os.path.join(os.path.dirname(__file__), "..", "Resources", "UI")
)
os.makedirs(OUT_DIR, exist_ok=True)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def setup_studio(res_x, res_y):
    scene = bpy.context.scene
    # Use EEVEE (Next in Blender 5.x) with transparent film for fast, crisp RGBA anti-aliased UI pieces
    if "BLENDER_EEVEE_NEXT" in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items.keys():
        scene.render.engine = "BLENDER_EEVEE_NEXT"
    else:
        scene.render.engine = "BLENDER_EEVEE"

    scene.render.resolution_x = res_x
    scene.render.resolution_y = res_y
    scene.render.resolution_percentage = 100
    scene.render.film_transparent = True
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.render.image_settings.color_depth = "8"

    scene.view_settings.view_transform = "Standard"
    scene.view_settings.look = "None"
    scene.view_settings.exposure = 0.0

    world = bpy.data.worlds.new("UIStudioWorld")
    scene.world = world
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs[0].default_value = (1.0, 1.0, 1.0, 1.0)
        bg.inputs[1].default_value = 0.55

    # Orthographic front/top camera looking down -Z
    cam_data = bpy.data.cameras.new("UICam")
    cam_data.type = "ORTHO"
    cam_data.ortho_scale = 2.0
    cam_obj = bpy.data.objects.new("UICam", cam_data)
    scene.collection.objects.link(cam_obj)
    cam_obj.location = (0.0, 0.0, 5.0)
    cam_obj.rotation_euler = (0.0, 0.0, 0.0)
    scene.camera = cam_obj

    # Soft key light from top-left + subtle fill from bottom-right
    key_data = bpy.data.lights.new("Key", type="AREA")
    key_data.energy = 85.0
    key_data.size = 4.5
    key_obj = bpy.data.objects.new("Key", key_data)
    scene.collection.objects.link(key_obj)
    key_obj.location = (-1.8, 2.2, 4.5)
    key_obj.rotation_euler = (math.radians(-22), math.radians(-18), 0.0)

    fill_data = bpy.data.lights.new("Fill", type="AREA")
    fill_data.energy = 35.0
    fill_data.size = 5.0
    fill_obj = bpy.data.objects.new("Fill", fill_data)
    scene.collection.objects.link(fill_obj)
    fill_obj.location = (2.0, -1.5, 4.0)
    fill_obj.rotation_euler = (math.radians(18), math.radians(20), 0.0)


def make_mat(name, color, roughness=0.38, metallic=0.0, specular=0.45):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = (*color, 1.0)
        bsdf.inputs["Roughness"].default_value = roughness
        bsdf.inputs["Metallic"].default_value = metallic
        if "Specular IOR Level" in bsdf.inputs:
            bsdf.inputs["Specular IOR Level"].default_value = specular
    return mat


def add_bevel(obj, width=0.04, segments=4):
    mod = obj.modifiers.new("Bevel", "BEVEL")
    mod.width = width
    mod.segments = segments
    mod.limit_method = "NONE"
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.shade_smooth()


def render_to(filename):
    path = os.path.join(OUT_DIR, filename)
    bpy.context.scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    print(f"[OrlaUI] Rendered {path}")


def build_card_panel():
    clear_scene()
    setup_studio(256, 256)
    bpy.context.scene.camera.data.ortho_scale = 2.15

    # Neutral white-tinted cushioned panel so Unity Image.color tints cleanly
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0.0, 0.0, 0.0))
    panel = bpy.context.active_object
    panel.scale = (1.84, 1.84, 0.28)
    bpy.ops.object.transform_apply(scale=True)
    add_bevel(panel, width=0.14, segments=6)
    panel.data.materials.append(make_mat("CardMat", (0.97, 0.96, 0.98), roughness=0.42, specular=0.35))

    # Subtle inner rim border
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0.0, 0.0, -0.02))
    rim = bpy.context.active_object
    rim.scale = (1.92, 1.92, 0.22)
    bpy.ops.object.transform_apply(scale=True)
    add_bevel(rim, width=0.15, segments=6)
    rim.data.materials.append(make_mat("RimMat", (1.0, 0.92, 0.96), roughness=0.32, specular=0.5))

    render_to("ui_card_panel.png")


def build_pill_button():
    clear_scene()
    setup_studio(256, 128)
    cam = bpy.context.scene.camera
    cam.data.ortho_scale = 2.16

    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0.0, 0.0, 0.0))
    pill = bpy.context.active_object
    pill.scale = (1.92, 0.88, 0.30)
    bpy.ops.object.transform_apply(scale=True)
    add_bevel(pill, width=0.18, segments=6)
    pill.data.materials.append(make_mat("PillMat", (0.98, 0.97, 0.99), roughness=0.36, specular=0.45))

    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0.0, 0.0, -0.03))
    rim = bpy.context.active_object
    rim.scale = (1.98, 0.94, 0.22)
    bpy.ops.object.transform_apply(scale=True)
    add_bevel(rim, width=0.19, segments=6)
    rim.data.materials.append(make_mat("PillRimMat", (1.0, 0.94, 0.97), roughness=0.28, specular=0.55))

    render_to("ui_pill_primary.png")


def build_pill_secondary():
    clear_scene()
    setup_studio(256, 128)
    cam = bpy.context.scene.camera
    cam.data.ortho_scale = 2.16

    # Slightly flatter inner face + crisp outer border rim for secondary/utility buttons
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0.0, 0.0, 0.0))
    pill = bpy.context.active_object
    pill.scale = (1.88, 0.84, 0.24)
    bpy.ops.object.transform_apply(scale=True)
    add_bevel(pill, width=0.16, segments=6)
    pill.data.materials.append(make_mat("SecPillMat", (0.94, 0.93, 0.96), roughness=0.46, specular=0.30))

    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0.0, 0.0, -0.02))
    rim = bpy.context.active_object
    rim.scale = (1.98, 0.94, 0.20)
    bpy.ops.object.transform_apply(scale=True)
    add_bevel(rim, width=0.19, segments=6)
    rim.data.materials.append(make_mat("SecRimMat", (1.0, 0.96, 0.98), roughness=0.30, specular=0.50))

    render_to("ui_pill_secondary.png")


def build_coin_icon():
    clear_scene()
    setup_studio(128, 128)
    bpy.context.scene.camera.data.ortho_scale = 2.15

    gold = make_mat("Gold", (0.98, 0.78, 0.24), roughness=0.25, metallic=0.35, specular=0.7)
    gold_inner = make_mat("GoldInner", (0.92, 0.65, 0.14), roughness=0.35, metallic=0.25, specular=0.5)

    bpy.ops.mesh.primitive_cylinder_add(vertices=48, radius=0.82, depth=0.24, location=(0.0, 0.0, 0.0))
    coin = bpy.context.active_object
    add_bevel(coin, width=0.06, segments=4)
    coin.data.materials.append(gold)

    bpy.ops.mesh.primitive_cylinder_add(vertices=48, radius=0.64, depth=0.26, location=(0.0, 0.0, 0.01))
    inner = bpy.context.active_object
    add_bevel(inner, width=0.03, segments=3)
    inner.data.materials.append(gold_inner)

    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0.0, 0.0, 0.15))
    bar = bpy.context.active_object
    bar.scale = (0.20, 0.56, 0.08)
    bpy.ops.object.transform_apply(scale=True)
    add_bevel(bar, width=0.03, segments=3)
    bar.data.materials.append(gold)

    bpy.context.scene.camera.location = (0.0, -0.35, 5.0)
    bpy.context.scene.camera.rotation_euler = (math.radians(4.0), 0.0, 0.0)
    render_to("ui_icon_coin.png")


def build_star_icon():
    clear_scene()
    setup_studio(128, 128)
    bpy.context.scene.camera.data.ortho_scale = 2.15

    gold = make_mat("StarGold", (1.0, 0.82, 0.24), roughness=0.24, metallic=0.2, specular=0.65)
    mesh = bpy.data.meshes.new("StarMesh")
    verts = []
    outer_r = 0.86
    inner_r = 0.42
    for i in range(10):
        ang = math.radians(90.0 + i * 36.0)
        r = outer_r if i % 2 == 0 else inner_r
        verts.append((math.cos(ang) * r, math.sin(ang) * r, 0.0))
    verts.append((0.0, 0.0, 0.22))
    verts.append((0.0, 0.0, -0.18))
    faces = []
    for i in range(10):
        nxt = (i + 1) % 10
        faces.append((i, nxt, 10))
        faces.append((nxt, i, 11))
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    star = bpy.data.objects.new("Star", mesh)
    bpy.context.scene.collection.objects.link(star)
    add_bevel(star, width=0.04, segments=3)
    star.data.materials.append(gold)

    render_to("ui_icon_star.png")


def build_cone_icon():
    clear_scene()
    setup_studio(128, 128)
    bpy.context.scene.camera.data.ortho_scale = 2.25

    waffle = make_mat("Waffle", (0.88, 0.64, 0.36), roughness=0.55)
    berry = make_mat("Berry", (0.94, 0.36, 0.58), roughness=0.35)
    vanilla = make_mat("Vanilla", (0.99, 0.94, 0.84), roughness=0.35)

    bpy.ops.mesh.primitive_cone_add(vertices=32, radius1=0.40, radius2=0.04, depth=1.02, location=(0.0, -0.34, 0.0))
    cone = bpy.context.active_object
    cone.rotation_euler = (math.radians(90.0), 0.0, 0.0)
    cone.data.materials.append(waffle)
    bpy.context.view_layer.objects.active = cone
    bpy.ops.object.shade_smooth()

    bpy.ops.mesh.primitive_uv_sphere_add(segments=28, ring_count=18, radius=0.42, location=(-0.14, 0.28, 0.06))
    s1 = bpy.context.active_object
    s1.data.materials.append(berry)
    bpy.context.view_layer.objects.active = s1
    bpy.ops.object.shade_smooth()

    bpy.ops.mesh.primitive_uv_sphere_add(segments=28, ring_count=18, radius=0.38, location=(0.18, 0.38, 0.02))
    s2 = bpy.context.active_object
    s2.data.materials.append(vanilla)
    bpy.context.view_layer.objects.active = s2
    bpy.ops.object.shade_smooth()

    render_to("ui_icon_cone.png")


def build_gear_icon():
    clear_scene()
    setup_studio(128, 128)
    bpy.context.scene.camera.data.ortho_scale = 2.15

    cream = make_mat("GearCream", (0.98, 0.94, 0.96), roughness=0.32, specular=0.5)
    pink = make_mat("GearAccent", (0.94, 0.42, 0.64), roughness=0.35)

    bpy.ops.mesh.primitive_torus_add(major_radius=0.52, minor_radius=0.17, major_segments=32, minor_segments=14, location=(0.0, 0.0, 0.0))
    ring = bpy.context.active_object
    ring.data.materials.append(cream)
    bpy.context.view_layer.objects.active = ring
    bpy.ops.object.shade_smooth()

    for i in range(8):
        ang = math.radians(i * 45.0)
        bpy.ops.mesh.primitive_cube_add(size=1.0, location=(math.cos(ang) * 0.72, math.sin(ang) * 0.72, 0.0))
        tooth = bpy.context.active_object
        tooth.scale = (0.22, 0.22, 0.22)
        tooth.rotation_euler = (0.0, 0.0, ang)
        bpy.ops.object.transform_apply(scale=True)
        add_bevel(tooth, width=0.04, segments=3)
        tooth.data.materials.append(cream)

    bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=16, radius=0.22, location=(0.0, 0.0, 0.06))
    center = bpy.context.active_object
    center.data.materials.append(pink)
    bpy.context.view_layer.objects.active = center
    bpy.ops.object.shade_smooth()

    render_to("ui_icon_gear.png")


if __name__ == "__main__":
    import sys
    if "--only-secondary" in sys.argv:
        build_pill_secondary()
    else:
        build_card_panel()
        build_pill_primary = build_pill_button
        build_pill_primary()
        build_pill_secondary()
        build_coin_icon()
        build_star_icon()
        build_cone_icon()
        build_gear_icon()

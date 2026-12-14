import bpy
import os
import math

OUTPUT_DIR = os.path.abspath(
    os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "Resources", "Floresta", "Figurino")
)
os.makedirs(OUTPUT_DIR, exist_ok=True)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def setup_ortho_2d_render(out_path):
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE_NEXT" if "BLENDER_EEVEE_NEXT" in [
        e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items
    ] else "BLENDER_EEVEE"
    scene.render.resolution_x = 1024
    scene.render.resolution_y = 1024
    scene.render.resolution_percentage = 100
    scene.render.film_transparent = True
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.view_settings.view_transform = "Standard"
    scene.render.filepath = out_path

    # Freestyle contorno suave estilo livro infantil (#38261B)
    scene.render.use_freestyle = True
    vl = scene.view_layers[0]
    vl.use_freestyle = True
    ls = vl.freestyle_settings.linesets.new("StorybookOutline")
    ls.linestyle.color = (0.22, 0.14, 0.10)
    ls.linestyle.thickness = 4.2
    ls.select_silhouette = True
    ls.select_border = True
    ls.select_crease = True

    # Camera ortografica cobrindo [-1.65, 1.65] em X e [0, 3.3] em Y (pixelsPerUnit = 1024 / 3.3, pivot y = 68/1024)
    cam_data = bpy.data.cameras.new("Ortho2DCam")
    cam_data.type = "ORTHO"
    cam_data.ortho_scale = 3.3
    cam_obj = bpy.data.objects.new("Ortho2DCam", cam_data)
    scene.collection.objects.link(cam_obj)
    # Centro da imagem 3.3u com pivot na base (68/1024 * 3.3 ~= 0.219)
    cam_obj.location = (0.0, -5.0, 1.431)
    cam_obj.rotation_euler = (math.radians(90.0), 0.0, 0.0)
    scene.camera = cam_obj

    # Iluminacao plana/suave (sem brilho 3D duro)
    world = bpy.data.worlds.new("FlatWorld")
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs[0].default_value = (1.0, 1.0, 1.0, 1.0)
        bg.inputs[1].default_value = 1.25
    scene.world = world


def make_toon_mat(name, base_rgba):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    links = mat.node_tree.links
    nodes.clear()
    out = nodes.new("ShaderNodeOutputMaterial")
    emit = nodes.new("ShaderNodeEmission")
    emit.inputs[0].default_value = base_rgba
    emit.inputs[1].default_value = 1.0
    links.new(emit.outputs[0], out.inputs[0])
    return mat


def add_ellipsoid(name, loc, scale, rot_deg, mat):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=16, location=loc)
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = scale
    obj.rotation_euler = tuple(math.radians(a) for a in rot_deg)
    obj.data.materials.append(mat)
    return obj


def add_cone(name, loc, scale, rot_deg, mat):
    bpy.ops.mesh.primitive_cone_add(vertices=16, location=loc)
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = scale
    obj.rotation_euler = tuple(math.radians(a) for a in rot_deg)
    obj.data.materials.append(mat)
    return obj


def render_helmet_raposa():
    clear_scene()
    setup_ortho_2d_render(os.path.join(OUTPUT_DIR, "helmet_raposa.png"))
    fox_orange = make_toon_mat("FoxOrange", (0.94, 0.49, 0.24, 1.0))
    fox_cream = make_toon_mat("FoxCream", (0.99, 0.94, 0.84, 1.0))
    # Posicao alinhada a cabeca em girl_bike.png (x ~ -0.05, z ~ 2.48)
    add_ellipsoid("CapBase", (-0.04, 0.0, 2.47), (0.34, 0.28, 0.24), (0, -8, 0), fox_orange)
    add_ellipsoid("RimCream", (-0.01, -0.04, 2.34), (0.32, 0.25, 0.08), (0, -6, 0), fox_cream)
    add_cone("EarLeft", (-0.22, 0.0, 2.73), (0.09, 0.07, 0.16), (0, -14, 0), fox_orange)
    add_cone("EarRight", (0.08, -0.02, 2.75), (0.09, 0.07, 0.16), (0, 10, 0), fox_orange)
    add_cone("EarInnerL", (-0.21, -0.05, 2.72), (0.05, 0.04, 0.10), (0, -14, 0), fox_cream)
    add_cone("EarInnerR", (0.08, -0.06, 2.74), (0.05, 0.04, 0.10), (0, 10, 0), fox_cream)
    bpy.ops.render.render(write_still=True)


def render_capa_amarela():
    clear_scene()
    setup_ortho_2d_render(os.path.join(OUTPUT_DIR, "char_capa_amarela.png"))
    yellow_main = make_toon_mat("RainYellow", (0.97, 0.80, 0.24, 1.0))
    yellow_trim = make_toon_mat("RainTrim", (0.86, 0.64, 0.16, 1.0))
    # Posicao alinhada ao tronco em girl_bike.png (x ~ -0.26, z ~ 1.72)
    add_ellipsoid("CoatBody", (-0.25, 0.0, 1.70), (0.24, 0.18, 0.31), (0, -18, 0), yellow_main)
    add_ellipsoid("CoatSleeve", (-0.12, -0.04, 1.78), (0.16, 0.09, 0.09), (0, -28, 0), yellow_main)
    add_ellipsoid("CoatCollar", (-0.19, -0.03, 1.98), (0.18, 0.12, 0.06), (0, -10, 0), yellow_trim)
    bpy.ops.render.render(write_still=True)


def render_cachecol_outono():
    clear_scene()
    setup_ortho_2d_render(os.path.join(OUTPUT_DIR, "acc_cachecol_outono.png"))
    scarf_coral = make_toon_mat("ScarfCoral", (0.90, 0.42, 0.22, 1.0))
    scarf_gold = make_toon_mat("ScarfGold", (0.96, 0.76, 0.34, 1.0))
    # Posicao alinhada ao pescoco em girl_bike.png (x ~ -0.18, z ~ 2.02)
    add_ellipsoid("ScarfRing", (-0.16, -0.02, 2.03), (0.19, 0.12, 0.08), (0, -8, 0), scarf_coral)
    add_ellipsoid("ScarfTail", (-0.37, 0.01, 1.96), (0.21, 0.06, 0.07), (0, 22, 0), scarf_coral)
    add_ellipsoid("ScarfStripe", (-0.42, -0.01, 1.94), (0.07, 0.065, 0.068), (0, 22, 0), scarf_gold)
    bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    render_helmet_raposa()
    render_capa_amarela()
    render_cachecol_outono()
    print("WARDROBE_2D_EXPORT_OK", OUTPUT_DIR)

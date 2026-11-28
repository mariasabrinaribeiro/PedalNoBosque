"""
build_interiors_v54.py
----------------------
Blender 5.3 procedural 3D generator for OPEN-FRONT DOLLHOUSE INTERIORS facing -Z (toward camera!):
  1. CoastalCafe_Base.fbx       - "Café das Fadas": open panoramic -Z storefront, pastel tile floor,
                                  pastry display counter with cakes/donuts/espresso machine, 2 cozy booths!
  2. CoastalCafe_RoofFade.fbx   - Pink/cream striped coastal awning + roof + front signboard facing -Z
                                  (disappears cleanly at 0% alpha so you see the crisp interior!).
  3. PetRestaurant_Base.fbx     - "Restaurante Pet das Fadas": dedicated Pet Restaurant for Dogs, Cats &
                                  Cockatiels! Open -Z storefront, pet treat counter, plush dog beds & bone bowls,
                                  pastel cat climbing tower & fish bowls, cockatiel wooden perches & seed dishes!
  4. PetRestaurant_RoofFade.fbx - Mint/pink scalloped roof + paw signboard facing -Z (clean roof fade!).

Coordinate reminder (FBX axis_forward='-Z', axis_up='Y', bake_space_transform=True):
  Blender +X -> Unity -X
  Blender +Y -> Unity -Z  (FRONT facing the Game Camera!)
  Blender -Y -> Unity +Z  (BACK wall!)
  Blender +Z -> Unity +Y  (UP!)
"""

import math
import os
import bpy
import bmesh

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
ORLA3D_DIR = os.path.dirname(SCRIPT_DIR)
MODELS_DIR = os.path.join(ORLA3D_DIR, "Models")
os.makedirs(MODELS_DIR, exist_ok=True)

MATERIALS = {}


def srgb_to_linear(c):
    if c <= 0.04045:
        return c / 12.92
    return ((c + 0.055) / 1.055) ** 2.4


def hex_to_rgba(hex_str, alpha=1.0):
    hex_str = hex_str.lstrip("#")
    r = srgb_to_linear(int(hex_str[0:2], 16) / 255.0)
    g = srgb_to_linear(int(hex_str[2:4], 16) / 255.0)
    b = srgb_to_linear(int(hex_str[4:6], 16) / 255.0)
    return (r, g, b, alpha)


def get_mat(name, hex_color, roughness=0.50, emission_hex=None, emission_strength=0.0):
    if name in MATERIALS:
        return MATERIALS[name]
    mat = bpy.data.materials.new(name=name)
    nt = mat.node_tree
    bsdf = next((n for n in nt.nodes if n.type == "BSDF_PRINCIPLED"), None)
    if bsdf is None:
        bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    rgba = hex_to_rgba(hex_color, 1.0)
    if "Base Color" in bsdf.inputs:
        bsdf.inputs["Base Color"].default_value = rgba
    if "Roughness" in bsdf.inputs:
        bsdf.inputs["Roughness"].default_value = roughness
    if emission_hex and emission_strength > 0.0:
        if "Emission Color" in bsdf.inputs:
            bsdf.inputs["Emission Color"].default_value = hex_to_rgba(emission_hex)
        if "Emission Strength" in bsdf.inputs:
            bsdf.inputs["Emission Strength"].default_value = emission_strength
    mat.diffuse_color = rgba
    MATERIALS[name] = mat
    return mat


def init_palette():
    get_mat("AC_Cream", "#FFF6E5", 0.48)
    get_mat("AC_StoneWhite", "#F4EFE6", 0.65)
    get_mat("AC_StoneWarm", "#E5D9C4", 0.68)
    get_mat("AC_WoodWarm", "#B97A4B", 0.62)
    get_mat("AC_WoodLight", "#DCA572", 0.58)
    get_mat("AC_WoodDark", "#6F4329", 0.64)
    get_mat("AC_PinkBerry", "#F26E97", 0.46)
    get_mat("AC_PinkSoft", "#FFAAC6", 0.46)
    get_mat("AC_MintTeal", "#4EC7B6", 0.46)
    get_mat("AC_MintSoft", "#98E8DA", 0.46)
    get_mat("AC_Lavender", "#BEA4E6", 0.50)
    get_mat("AC_Coral", "#F5826D", 0.48)
    get_mat("AC_SunnyYellow", "#FFD45E", 0.46)
    get_mat("AC_Gold", "#F5BE4F", 0.34)
    get_mat("AC_SkyBlue", "#70C6F4", 0.44)
    get_mat("AC_Strawberry", "#F2557A", 0.45)
    get_mat("AC_BushGreen", "#52B55E", 0.56)
    get_mat("AC_LanternGlow", "#FFF0B8", 0.20, "#FFE082", 2.2)


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    MATERIALS.clear()


def ensure_collection(name):
    col = bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(col)
    return col


def add_mesh_obj(name, bm, mat, col, location=(0, 0, 0), rotation=(0, 0, 0), scale=(1, 1, 1)):
    mesh = bpy.data.meshes.new(name + "_Mesh")
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    col.objects.link(obj)
    obj.location = location
    obj.rotation_euler = rotation
    obj.scale = scale
    if mat is not None:
        obj.data.materials.append(mat)
    for p in mesh.polygons:
        p.use_smooth = True
    return obj


def make_box(name, size, mat, col, location=(0, 0, 0), rotation=(0, 0, 0), bevel=0.03):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x *= size[0]
        v.co.y *= size[1]
        v.co.z *= size[2]
    if bevel > 0:
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=min(bevel, min(size) * 0.35), segments=2, affect="EDGES", clamp_overlap=True)
    return add_mesh_obj(name, bm, mat, col, location=location, rotation=rotation)


def make_cyl(name, r1, r2, depth, mat, col, location=(0, 0, 0), rotation=(0, 0, 0), segs=12, bevel=0.015):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=segs, radius1=r1, radius2=r2, depth=depth)
    if bevel > 0:
        edges = [e for e in bm.edges if len(e.link_faces) == 2 and abs(e.link_faces[0].normal.dot(e.link_faces[1].normal)) < 0.7]
        if edges:
            bmesh.ops.bevel(bm, geom=edges, offset=min(bevel, min(r1, r2, depth) * 0.25), segments=1, affect="EDGES", clamp_overlap=True)
    return add_mesh_obj(name, bm, mat, col, location=location, rotation=rotation)


def make_sphere(name, radius, mat, col, location=(0, 0, 0), scale=(1, 1, 1), u_segs=12, v_segs=8):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=u_segs, v_segments=v_segs, radius=radius)
    return add_mesh_obj(name, bm, mat, col, location=location, scale=scale)


def join_and_export(parts, name, col):
    bpy.ops.object.select_all(action="DESELECT")
    for o in parts:
        o.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    if len(parts) > 1:
        bpy.ops.object.join()
    joined = bpy.context.view_layer.objects.active
    joined.name = name
    joined.data.name = name + "_Mesh"
    bpy.context.scene.cursor.location = (0, 0, 0)
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")

    filepath = os.path.join(MODELS_DIR, f"{name}.fbx")
    bpy.ops.export_scene.fbx(
        filepath=filepath,
        use_selection=True,
        global_scale=1.0,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        bake_space_transform=True,
        object_types={"MESH"},
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
        axis_forward="-Z",
        axis_up="Y",
        add_leaf_bones=False,
        bake_anim=False,
    )
    print(f"[FBX Exported] {filepath}")
    return joined


# ==============================================================================
# 1. CAFÉ DAS FADAS — OPEN-FRONT DOLLHOUSE FACING -Z (CAMERA!)
# ==============================================================================
def build_coastal_cafe_base(col):
    m_cream = MATERIALS["AC_Cream"]
    m_pink = MATERIALS["AC_PinkSoft"]
    m_berry = MATERIALS["AC_PinkBerry"]
    m_mint = MATERIALS["AC_MintSoft"]
    m_teal = MATERIALS["AC_MintTeal"]
    m_wood = MATERIALS["AC_WoodLight"]
    m_wood_d = MATERIALS["AC_WoodWarm"]
    m_gold = MATERIALS["AC_Gold"]
    m_yel = MATERIALS["AC_SunnyYellow"]
    m_straw = MATERIALS["AC_Strawberry"]
    m_glow = MATERIALS["AC_LanternGlow"]
    m_stone = MATERIALS["AC_StoneWhite"]

    parts = []
    # Cozy checkered pastel floor terrace (6.2 x 4.2, z=0..0.14)
    parts.append(make_box("CafeFloor", (6.2, 4.2, 0.14), m_stone, col, location=(0, 0, 0.07), bevel=0.03))
    for gx in range(-4, 5):
        for gy in range(-2, 3):
            tile_m = m_pink if (gx + gy) % 2 == 0 else m_cream
            parts.append(make_box(f"CF_Tile_{gx}_{gy}", (0.58, 0.62, 0.02), tile_m, col, location=(gx * 0.62, gy * 0.68, 0.145), bevel=0.008))

    # Back wall (-Y in Blender -> +Z in Unity, AWAY from camera) + Left & Right walls
    parts.append(make_box("CafeBackWall", (6.1, 0.24, 2.75), m_cream, col, location=(0, -1.96, 1.48), bevel=0.04))
    parts.append(make_box("CafeBackTrim", (6.15, 0.28, 0.42), m_pink, col, location=(0, -1.96, 0.34), bevel=0.03))
    parts.append(make_box("CafeWallL", (0.24, 3.9, 2.75), m_cream, col, location=(-2.95, 0, 1.48), bevel=0.04))
    parts.append(make_box("CafeWallR", (0.24, 3.9, 2.75), m_cream, col, location=(2.95, 0, 1.48), bevel=0.04))

    # OPEN-FRONT DOLLHOUSE FACADE (+Y in Blender -> -Z in Unity, facing the CAMERA!):
    # Only two cute corner columns + low flower window boxes -> 100% open view right inside!
    for sx in (-2.95, 2.95):
        parts.append(make_cyl(f"CafeFrontCol_{sx}", 0.16, 0.15, 2.72, m_pink, col, location=(sx, 1.94, 1.46), segs=12))
    for sx in (-2.05, 2.05):
        parts.append(make_box(f"CafeLowHalfWall_{sx}", (1.55, 0.22, 0.72), m_pink, col, location=(sx, 1.94, 0.48), bevel=0.03))
        parts.append(make_box(f"CafeWindowSill_{sx}", (1.65, 0.28, 0.10), m_cream, col, location=(sx, 1.94, 0.86), bevel=0.02))

    # Pastry & Coffee Display Counter along the back wall (clearly visible from the camera!)
    parts.append(make_box("CafeCounter", (3.5, 0.76, 0.92), m_wood, col, location=(0, -1.10, 0.58), bevel=0.04))
    parts.append(make_box("CafeCounterTop", (3.62, 0.86, 0.10), m_cream, col, location=(0, -1.10, 1.06), bevel=0.03))
    parts.append(make_box("CafeCounterTrim", (3.54, 0.12, 0.22), m_berry, col, location=(0, -0.72, 0.78), bevel=0.02))

    # Visible pastries, pink cake, cupcakes & espresso machine ON the counter!
    parts.append(make_cyl("CafeCakeBase", 0.24, 0.24, 0.20, m_cream, col, location=(-0.95, -1.06, 1.20), segs=14))
    parts.append(make_cyl("CafeCakeTop", 0.25, 0.25, 0.08, m_berry, col, location=(-0.95, -1.06, 1.32), segs=14))
    for ci, cx in enumerate((-0.25, 0.05, 0.35)):
        parts.append(make_cyl(f"Cupcake_{ci}", 0.08, 0.10, 0.10, m_wood, col, location=(cx, -1.04, 1.16), segs=10))
        parts.append(make_sphere(f"CupTop_{ci}", 0.09, [m_pink, m_mint, m_yel][ci], col, location=(cx, -1.04, 1.24), u_segs=10, v_segs=8))
    # Cute mint espresso machine on the right side of counter
    parts.append(make_box("EspressoBody", (0.56, 0.42, 0.48), m_teal, col, location=(1.15, -1.12, 1.34), bevel=0.04))
    parts.append(make_box("EspressoTrim", (0.58, 0.44, 0.08), m_gold, col, location=(1.15, -1.12, 1.60), bevel=0.02))

    # Back wall menu shelves + warm sconce globes
    parts.append(make_box("BackShelf", (3.8, 0.26, 0.08), m_wood_d, col, location=(0, -1.78, 1.85), bevel=0.02))
    for gx in (-1.4, 0.0, 1.4):
        parts.append(make_sphere(f"WallLamp_{gx}", 0.14, m_glow, col, location=(gx, -1.76, 2.25), u_segs=10, v_segs=8))

    # Two cozy interior pastel café tables + round stools on left & right wings
    for sx in (-1.85, 1.85):
        parts.append(make_cyl(f"InTblTop_{sx}", 0.48, 0.48, 0.08, m_cream, col, location=(sx, 0.55, 0.78), segs=14))
        parts.append(make_cyl(f"InTblLeg_{sx}", 0.08, 0.12, 0.68, m_wood_d, col, location=(sx, 0.55, 0.44), segs=10))
        parts.append(make_cyl(f"InStoolA_{sx}", 0.22, 0.22, 0.44, m_pink, col, location=(sx - 0.62, 0.55, 0.34), segs=12))
        parts.append(make_cyl(f"InStoolB_{sx}", 0.22, 0.22, 0.44, m_mint, col, location=(sx + 0.62, 0.55, 0.34), segs=12))

    return join_and_export(parts, "CoastalCafe_Base", col)


def build_coastal_cafe_roof(col):
    m_cream = MATERIALS["AC_Cream"]
    m_berry = MATERIALS["AC_PinkBerry"]
    m_pink = MATERIALS["AC_PinkSoft"]
    m_wood_d = MATERIALS["AC_WoodWarm"]
    m_gold = MATERIALS["AC_Gold"]

    parts = []
    # Charming pastel pink roof + striped front awning facing -Z (camera!)
    parts.append(make_box("CafeRoofDeck", (6.45, 4.45, 0.22), m_pink, col, location=(0, 0, 2.92), bevel=0.05))
    parts.append(make_box("CafeRoofCrown", (5.9, 3.8, 0.36), m_berry, col, location=(0, -0.10, 3.16), bevel=0.08))
    # Striped front awning overhanging +Y (Blender +Y -> Unity -Z camera!)
    for i in range(9):
        ax = -2.6 + i * 0.65
        am = m_berry if i % 2 == 0 else m_cream
        parts.append(make_box(f"CafeAwn_{i}", (0.64, 0.95, 0.12), am, col, location=(ax, 2.42, 2.74), rotation=(-0.34, 0, 0), bevel=0.02))
    # Signboard plaque on FRONT (+Y -> Unity -Z camera!)
    parts.append(make_box("CafeSignTrim", (3.25, 0.14, 0.62), m_gold, col, location=(0, 2.26, 3.30), bevel=0.03))
    parts.append(make_box("CafeSignFace", (3.08, 0.18, 0.48), m_cream, col, location=(0, 2.28, 3.30), bevel=0.02))

    return join_and_export(parts, "CoastalCafe_RoofFade", col)


# ==============================================================================
# 2. RESTAURANTE PET DAS FADAS — DEDICATED PET RESTAURANT (DOGS, CATS, CALOPSITAS!)
# ==============================================================================
def build_pet_restaurant_base(col):
    m_cream = MATERIALS["AC_Cream"]
    m_mint = MATERIALS["AC_MintSoft"]
    m_teal = MATERIALS["AC_MintTeal"]
    m_pink = MATERIALS["AC_PinkSoft"]
    m_berry = MATERIALS["AC_PinkBerry"]
    m_lav = MATERIALS["AC_Lavender"]
    m_wood = MATERIALS["AC_WoodLight"]
    m_wood_d = MATERIALS["AC_WoodWarm"]
    m_coral = MATERIALS["AC_Coral"]
    m_yel = MATERIALS["AC_SunnyYellow"]
    m_sky = MATERIALS["AC_SkyBlue"]
    m_glow = MATERIALS["AC_LanternGlow"]
    m_stone = MATERIALS["AC_StoneWhite"]

    parts = []
    # Bright mint/cream floor terrace (6.2 x 4.2)
    parts.append(make_box("PetFloor", (6.2, 4.2, 0.14), m_stone, col, location=(0, 0, 0.07), bevel=0.03))
    for gx in range(-4, 5):
        for gy in range(-2, 3):
            tile_m = m_mint if (gx + gy) % 2 == 0 else m_cream
            parts.append(make_box(f"PF_Tile_{gx}_{gy}", (0.58, 0.62, 0.02), tile_m, col, location=(gx * 0.62, gy * 0.68, 0.145), bevel=0.008))

    # Back wall (-Y -> Unity +Z) + Left/Right walls (open -Z front facing camera!)
    parts.append(make_box("PetBackWall", (6.1, 0.24, 2.75), m_cream, col, location=(0, -1.96, 1.48), bevel=0.04))
    parts.append(make_box("PetBackTrim", (6.15, 0.28, 0.42), m_teal, col, location=(0, -1.96, 0.34), bevel=0.03))
    parts.append(make_box("PetWallL", (0.24, 3.9, 2.75), m_cream, col, location=(-2.95, 0, 1.48), bevel=0.04))
    parts.append(make_box("PetWallR", (0.24, 3.9, 2.75), m_cream, col, location=(2.95, 0, 1.48), bevel=0.04))

    # Open-front dollhouse frame (+Y -> Unity -Z camera!)
    for sx in (-2.95, 2.95):
        parts.append(make_cyl(f"PetFrontCol_{sx}", 0.16, 0.15, 2.72, m_teal, col, location=(sx, 1.94, 1.46), segs=12))
    for sx in (-2.05, 2.05):
        parts.append(make_box(f"PetLowWall_{sx}", (1.55, 0.22, 0.66), m_mint, col, location=(sx, 1.94, 0.45), bevel=0.03))
        parts.append(make_box(f"PetSill_{sx}", (1.65, 0.28, 0.10), m_cream, col, location=(sx, 1.94, 0.80), bevel=0.02))

    # Pet Treat Bar Counter along back wall (Dog biscuits, Cat fish jars, Seed bowls!)
    parts.append(make_box("PetCounter", (3.2, 0.74, 0.88), m_wood, col, location=(0, -1.15, 0.56), bevel=0.04))
    parts.append(make_box("PetCounterTop", (3.32, 0.84, 0.10), m_cream, col, location=(0, -1.15, 1.02), bevel=0.03))
    parts.append(make_box("PetCounterStripe", (3.24, 0.10, 0.20), m_teal, col, location=(0, -0.78, 0.74), bevel=0.02))
    # Glowing treat jars on counter
    for ji, (jx, jm) in enumerate([(-0.95, m_coral), (-0.30, m_sky), (0.35, m_yel), (0.95, m_pink)]):
        parts.append(make_cyl(f"TreatJar_{ji}", 0.12, 0.12, 0.26, jm, col, location=(jx, -1.12, 1.20), segs=12))
        parts.append(make_cyl(f"TreatLid_{ji}", 0.13, 0.13, 0.05, m_cream, col, location=(jx, -1.12, 1.35), segs=12))

    # DOG LOUNGE (Left interior wing): 2 plush pastel dog beds + food & water bowls!
    for di, dy in enumerate((0.25, 1.05)):
        parts.append(make_cyl(f"DogBed_{di}", 0.48, 0.52, 0.18, m_pink if di == 0 else m_coral, col, location=(-1.95, dy, 0.22), segs=14))
        parts.append(make_cyl(f"DogPillow_{di}", 0.36, 0.36, 0.10, m_cream, col, location=(-1.95, dy, 0.28), segs=12))
        parts.append(make_cyl(f"DogBowl_{di}", 0.16, 0.18, 0.12, m_sky, col, location=(-1.28, dy, 0.20), segs=12))

    # CAT PLAY & DINE TOWER (Right interior wing): 2-tier pastel cat tree + fish bowls!
    parts.append(make_box("CatTreeBase", (0.76, 0.76, 0.12), m_lav, col, location=(2.10, -0.10, 0.20), bevel=0.03))
    parts.append(make_cyl("CatPost1", 0.09, 0.09, 0.72, m_wood, col, location=(1.92, -0.10, 0.58), segs=10))
    parts.append(make_cyl("CatPost2", 0.09, 0.09, 1.22, m_wood, col, location=(2.26, -0.10, 0.83), segs=10))
    parts.append(make_box("CatPerch1", (0.58, 0.58, 0.10), m_pink, col, location=(1.92, -0.10, 0.96), bevel=0.03))
    parts.append(make_box("CatPerch2", (0.54, 0.54, 0.10), m_mint, col, location=(2.26, -0.10, 1.46), bevel=0.03))
    parts.append(make_cyl("CatBowlA", 0.15, 0.17, 0.11, m_lav, col, location=(1.55, 0.85, 0.20), segs=12))
    parts.append(make_cyl("CatBowlB", 0.15, 0.17, 0.11, m_sky, col, location=(2.05, 0.85, 0.20), segs=12))

    # COCKATIEL (CALOPSITA) PERCH STAND (Center-right bright wooden perch + golden seed dish!)
    parts.append(make_cyl("BirdStandBase", 0.26, 0.28, 0.10, m_wood_d, col, location=(0.25, 0.72, 0.19), segs=12))
    parts.append(make_cyl("BirdStandPole", 0.045, 0.045, 1.12, m_wood, col, location=(0.25, 0.72, 0.76), segs=10))
    parts.append(make_cyl("BirdPerchBar", 0.035, 0.035, 0.68, m_wood_d, col, location=(0.25, 0.72, 1.28), rotation=(0, math.pi * 0.5, 0), segs=10))
    parts.append(make_cyl("BirdSeedCup", 0.10, 0.11, 0.10, m_yel, col, location=(0.56, 0.72, 1.28), segs=10))

    # Warm back lamps
    for gx in (-1.4, 0.0, 1.4):
        parts.append(make_sphere(f"PetWallLamp_{gx}", 0.14, m_glow, col, location=(gx, -1.76, 2.22), u_segs=10, v_segs=8))

    return join_and_export(parts, "PetRestaurant_Base", col)


def build_pet_restaurant_roof(col):
    m_cream = MATERIALS["AC_Cream"]
    m_teal = MATERIALS["AC_MintTeal"]
    m_mint = MATERIALS["AC_MintSoft"]
    m_berry = MATERIALS["AC_PinkBerry"]
    m_gold = MATERIALS["AC_Gold"]

    parts = []
    parts.append(make_box("PetRoofDeck", (6.45, 4.45, 0.22), m_mint, col, location=(0, 0, 2.92), bevel=0.05))
    parts.append(make_box("PetRoofCrown", (5.9, 3.8, 0.36), m_teal, col, location=(0, -0.10, 3.16), bevel=0.08))
    # Mint/Cream striped front awning facing -Z camera
    for i in range(9):
        ax = -2.6 + i * 0.65
        am = m_teal if i % 2 == 0 else m_cream
        parts.append(make_box(f"PetAwn_{i}", (0.64, 0.95, 0.12), am, col, location=(ax, 2.42, 2.74), rotation=(-0.34, 0, 0), bevel=0.02))
    # Signboard plaque + cute paw-print emblem facing -Z camera!
    parts.append(make_box("PetSignTrim", (3.45, 0.14, 0.64), m_gold, col, location=(0, 2.26, 3.30), bevel=0.03))
    parts.append(make_box("PetSignFace", (3.28, 0.18, 0.50), m_cream, col, location=(0, 2.28, 3.30), bevel=0.02))
    # Paw emblem on left of signboard
    parts.append(make_sphere("PawPad", 0.11, m_berry, col, location=(-1.32, 2.38, 3.24), scale=(1.1, 0.35, 0.95), u_segs=10, v_segs=8))
    for tx, tz in [(-1.42, 3.38), (-1.32, 3.42), (-1.22, 3.38)]:
        parts.append(make_sphere(f"PawToe_{tx}", 0.048, m_berry, col, location=(tx, 2.38, tz), scale=(1.0, 0.4, 1.0), u_segs=8, v_segs=6))

    return join_and_export(parts, "PetRestaurant_RoofFade", col)


def main():
    clear_scene()
    init_palette()
    col = ensure_collection("Interiors_v54")
    build_coastal_cafe_base(col)
    build_coastal_cafe_roof(col)
    build_pet_restaurant_base(col)
    build_pet_restaurant_roof(col)
    print("[Open-Front Dollhouse Interiors v54 Export Complete]")


if __name__ == "__main__":
    main()

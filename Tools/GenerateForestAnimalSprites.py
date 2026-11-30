import bpy
import math
import os
from mathutils import Vector


OUTPUT_DIR = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "Assets", "Resources", "Floresta"))
RESOLUTION = 768


def material(name, color, roughness=0.82):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1.0)
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Roughness"].default_value = roughness
    return mat


def sphere(name, location, scale, mat, segments=32, rings=20):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments, ring_count=rings, location=location)
    obj = bpy.context.object
    obj.name = name
    obj.scale = scale
    obj.data.materials.append(mat)
    for face in obj.data.polygons:
        face.use_smooth = True
    return obj


def cone(name, location, radius, depth, mat, rotation=(0, 0, 0)):
    bpy.ops.mesh.primitive_cone_add(vertices=24, radius1=radius, radius2=0.0, depth=depth, location=location, rotation=rotation)
    obj = bpy.context.object
    obj.name = name
    obj.data.materials.append(mat)
    for face in obj.data.polygons:
        face.use_smooth = True
    bevel = obj.modifiers.new("Soft handmade edges", "BEVEL")
    bevel.width = 0.035
    bevel.segments = 3
    return obj


def curve(name, points, bevel_depth, mat):
    data = bpy.data.curves.new(name, "CURVE")
    data.dimensions = "3D"
    data.resolution_u = 16
    data.bevel_depth = bevel_depth
    data.bevel_resolution = 4
    spline = data.splines.new("BEZIER")
    spline.bezier_points.add(len(points) - 1)
    for point, co in zip(spline.bezier_points, points):
        point.co = co
        point.handle_left_type = "AUTO"
        point.handle_right_type = "AUTO"
    obj = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(mat)
    return obj


def cylinder_between(name, a, b, radius, mat, vertices=20):
    a, b = Vector(a), Vector(b)
    direction = b - a
    bpy.ops.mesh.primitive_cylinder_add(vertices=vertices, radius=radius, depth=direction.length, location=(a + b) / 2)
    obj = bpy.context.object
    obj.name = name
    obj.rotation_mode = "QUATERNION"
    obj.rotation_quaternion = direction.to_track_quat("Z", "Y")
    obj.data.materials.append(mat)
    bevel = obj.modifiers.new("Rounded joints", "BEVEL")
    bevel.width = min(radius * 0.45, 0.09)
    bevel.segments = 3
    for face in obj.data.polygons:
        face.use_smooth = True
    return obj


def torus(name, location, major_radius, minor_radius, mat, rotation=(math.pi / 2, 0, 0)):
    bpy.ops.mesh.primitive_torus_add(major_segments=32, minor_segments=12, location=location,
                                     major_radius=major_radius, minor_radius=minor_radius, rotation=rotation)
    obj = bpy.context.object
    obj.name = name
    obj.data.materials.append(mat)
    for face in obj.data.polygons:
        face.use_smooth = True
    return obj


def spot(name, x, z, sx, sz, mat, y=-0.47, rotation=0.0):
    obj = sphere(name, (x, y, z), (sx, 0.055, sz), mat, 24, 16)
    obj.rotation_euler[1] = rotation
    return obj


def ellipsoid_surface_y(x, z, cx, cz, rx, ry, rz, lift=0.025):
    nx = (x - cx) / rx
    nz = (z - cz) / rz
    return -ry * math.sqrt(max(0.08, 1.0 - nx * nx - nz * nz)) - lift


def eye(x, z, white, iris, pupil, highlight):
    sphere("Eye socket", (x, -0.55, z), (0.14, 0.075, 0.18), white)
    sphere("Iris", (x + 0.015, -0.617, z), (0.082, 0.045, 0.105), iris)
    sphere("Pupil", (x + 0.03, -0.65, z), (0.043, 0.025, 0.065), pupil)
    sphere("Eye glint", (x + 0.005, -0.675, z + 0.04), (0.022, 0.018, 0.028), highlight, 16, 12)


def set_materials():
    return {
        "ink": material("Deep cocoa outline", (0.16, 0.085, 0.06)),
        "cream": material("Warm cream", (0.98, 0.88, 0.68)),
        "white": material("Soft ivory", (0.99, 0.97, 0.87)),
        "pink": material("Rose pink", (0.94, 0.42, 0.47)),
        "hoof": material("Warm dark hooves", (0.25, 0.14, 0.10)),
        "eye": material("Espresso eyes", (0.10, 0.055, 0.04)),
        "highlight": material("Eye sparkle", (1.0, 1.0, 0.96)),
    }


def cow(m, bull=False):
    body = material("Warm cocoa bull" if bull else "Buttercream cow", (.43,.25,.18) if bull else (.93,.89,.78))
    patch = material("Cream bull markings" if bull else "Chestnut cow patches", (.93,.86,.71) if bull else (.28,.14,.10))
    nose = material("Muzzle blush", (.76,.36,.37) if bull else (.90,.47,.48))
    horn = material("Ivory horns", (0.93, 0.80, 0.58))
    sphere("Rounded body", (-0.12, 0, 1.05), (1.15, 0.53, 0.70), body)
    sphere("Shoulder", (0.50, 0, 1.12), (0.48, 0.50, 0.60), body)
    for x, z, sx, sz, rot in [(-.72,1.28,.30,.22,-.35),(-.12,1.48,.27,.19,.25),(.24,.76,.24,.18,-.2)]:
        spot("Distinct coat marking", x, z, sx, sz, patch,
             y=ellipsoid_surface_y(x,z,-.12,1.05,1.15,.53,.70), rotation=rot)
    sphere("Neck", (0.62, 0, 1.35), (.40, .43, .62), body)
    sphere("Head", (0.86, 0, 1.83), (.45, .42, .46), body)
    sphere("Forelock", (.88, -.01, 2.20), (.30, .36, .15), patch)
    sphere("Muzzle", (1.18, -.28, 1.68), (.31, .26, .22), nose)
    for x in (1.10, 1.26): sphere("Nostril", (x, -.516, 1.73), (.038, .025, .048), m["ink"], 16, 12)
    for side in (-1, 1):
        sphere("Soft ear", (.69, side * .33, 2.02), (.26, .22, .12), body)
        cone("Strong curved horn" if bull else "Little horn", (.82, side * .27, 2.20), .17 if bull else .13, .48 if bull else .36, horn, (0, -.20, 0))
    eye(.98, 1.91, m["white"], material("Cow iris", (.34,.20,.13)), m["eye"], m["highlight"])
    for x in (-.64, -.05, .37, .66):
        cylinder_between("Sturdy leg", (x, 0, .62), (x + .04, 0, .12), .12, body)
        sphere("Split hoof", (x + .04, -.01, .11), (.16,.19,.11), m["hoof"])
    sphere("Udder", (.06, -.12, .48), (.31,.25,.20), nose)
    curve("Switching tail", [(-1.12, 0, 1.35), (-1.42, 0, 1.10), (-1.38, 0, .78)], .045, body)
    sphere("Tail tuft", (-1.38, 0, .75), (.10,.09,.20), patch)
    if bull:
        sphere("Forehead crest",(.80,-.18,2.17),(.28,.28,.16),patch)
    else:
        for x,z in [(-.72,1.30),(-.60,1.24),(-.13,1.51)]:
            spot("Coat glint",x,z,.035,.026,m["white"],y=ellipsoid_surface_y(x,z,-.12,1.05,1.15,.53,.70)-.015)


def pig(m):
    pink = material("Peach pink coat", (.93, .48, .53))
    pale = material("Pale pink muzzle", (1.0, .69, .68))
    dark = material("Nostril rose", (.42, .17, .19))
    hoof = material("Dusky pink hooves", (.50, .25, .25))
    sphere("Round pig body", (-.10, 0, .94), (1.00,.54,.66), pink)
    sphere("Shoulder", (.48, 0, 1.06), (.48,.50,.57), pink)
    sphere("Head", (.83, 0, 1.55), (.48,.44,.48), pink)
    sphere("Snout rim", (1.18,-.30,1.43), (.34,.22,.25), pink)
    sphere("Velvety snout", (1.22,-.45,1.45), (.25,.12,.18), pale)
    for x in (1.14, 1.30): sphere("Nostril", (x,-.563,1.48), (.055,.025,.075), dark, 20, 12)
    for x, side in ((.61,-1),(.98,1)):
        ear = sphere("Leaf-shaped ear", (x,side*.12,1.93), (.22,.16,.36), pink)
        ear.rotation_euler[1] = -.35 if x < .8 else .35
        sphere("Inner ear", (x,side*.225,1.94), (.115,.035,.22), pale)
    eye(.88,1.64,m["white"],material("Pig iris",(.35,.18,.13)),m["eye"],m["highlight"])
    sphere("Rosy cheek",(.93,-.414,1.34),(.12,.035,.07),material("Pig cheek blush",(1.0,.58,.60)))
    curve("Friendly smile",[(1.05,-.53,1.28),(1.18,-.55,1.25),(1.29,-.52,1.29)],.018,dark)
    for x in (-.56,-.07,.39,.67):
        cylinder_between("Short leg",(x,0,.56),(x+.04,0,.12),.13,pink)
        sphere("Cloven hoof",(x+.04,-.02,.11),(.16,.18,.10),hoof)
    curve("Curly tail",[(-1.0,0,1.10),(-1.27,0,1.25),(-1.40,0,1.13),(-1.30,0,1.00),(-1.17,0,1.11)],.065,pink)


def chimp(m):
    fur = material("Cocoa brown fur", (.30,.16,.12))
    light = material("Toasted face and chest", (.67,.42,.30))
    face = material("Deep warm face", (.20,.10,.09))
    sphere("Rounded torso",(-.08,0,1.05),(.69,.48,.77),fur)
    sphere("Chest bib",(.28,-.30,1.16),(.39,.10,.53),light)
    sphere("Head",(.49,0,1.93),(.48,.43,.50),fur)
    sphere("Face mask",(.72,-.31,1.91),(.31,.16,.32),face)
    sphere("Muzzle",(.88,-.39,1.77),(.27,.14,.17),light)
    sphere("Nose",(.93,-.53,1.88),(.11,.045,.075),face)
    for x,side in ((.22,-1),(.72,1)):
        sphere("Round ear",(x,side*.34,1.98),(.18,.14,.22),light)
        sphere("Ear center",(x,side*.44,1.98),(.085,.035,.12),face)
    eye(.70,2.03,m["white"],material("Chimp iris",(.32,.17,.11)),m["eye"],m["highlight"])
    curve("Gentle smile",[(.82,-.47,1.75),(.91,-.50,1.72),(1.00,-.47,1.75)],.018,face)
    for x,z in [(-.48,1.18),(-.36,1.41),(-.18,1.57),(.06,1.65)]:
        sphere("Soft fur tuft",(x,-.10,z),(.13,.15,.17),light,20,12)
    for x in (-.40,.23):
        cylinder_between("Long leg",(x,0,.55),(x+.03,0,.13),.15,fur)
        sphere("Foot",(x+.12,-.08,.11),(.25,.20,.12),face)
    cylinder_between("Near long arm",(.34,-.32,1.48),(.48,-.35,.55),.16,fur)
    sphere("Near hand",(.54,-.36,.51),(.21,.13,.15),face)
    cylinder_between("Far long arm",(-.18,.23,1.45),(-.34,.23,.73),.14,fur)
    sphere("Far hand",(-.34,.23,.68),(.18,.14,.15),face)
    for x in (.25,.38,.51): sphere("Head curl",(x,-.02,2.35),(.11,.12,.13),light,20,12)


def big_cat(m, jaguar=False):
    gold = material("Jaguar gold" if jaguar else "Tiger amber", (.86,.48,.17) if not jaguar else (.91,.66,.28))
    cream = material("Pale belly and muzzle", (.97,.85,.64))
    stripe = material("Dark tiger stripes", (.19,.10,.07))
    rosette = material("Jaguar rosettes", (.24,.12,.07))
    ear_inner = material("Warm inner ear", (.87,.37,.30))
    sphere("Long feline body",(-.08,0,.95),(1.10,.46,.53),gold)
    sphere("Shoulder",(.55,0,1.08),(.50,.45,.62),gold)
    sphere("Belly",(-.05,-.10,.67),(.75,.38,.21),cream)
    sphere("Head",(.90,-.01,1.55),(.44,.39,.42),gold)
    sphere("Cheek",(1.05,-.30,1.38),(.32,.18,.24),cream)
    sphere("Muzzle",(1.20,-.40,1.47),(.24,.15,.16),cream)
    sphere("Nose",(1.32,-.53,1.54),(.10,.045,.07),stripe)
    for x,side in ((.68,-1),(1.07,1)):
        sphere("Rounded ear",(x,side*.17,1.90),(.18,.16,.18),stripe)
        sphere("Ear center",(x,side*.265,1.91),(.10,.04,.10),ear_inner)
    eye(1.00,1.65,m["white"],material("Feline amber iris",(.70,.38,.10)),stripe,m["highlight"])
    for x in (-.72,-.18,.35,.70):
        cylinder_between("Padded leg",(x,0,.65),(x+.02,0,.12),.13,gold)
        sphere("Paw",(x+.05,-.06,.12),(.22,.18,.13),gold)
    tail_points=[(-1.08,0,1.06),(-1.42,0,.86),(-1.58,0,.57),(-1.42,0,.40),(-1.24,0,.47)]
    curve("Ringed tail" if not jaguar else "Long tail",tail_points,.09,gold)
    if jaguar:
        # Rosettes have a dark ring and a warm center, making this read distinctly from the striped tiger.
        for x,z in [(-.75,1.12),(-.38,1.30),(.03,1.10),(.42,1.32),(-.46,.83),(.03,.87),(.47,.86)]:
            face_y=ellipsoid_surface_y(x,z,-.08,.95,1.10,.46,.53)
            torus("Rosette ring",(x,face_y,z),.105,.028,rosette)
            spot("Rosette center",x,z,.035,.035,material("Rosette center ochre",(.44,.25,.12)),y=face_y-.05)
    else:
        for x,z,lean in [(-.72,1.32,-.2),(-.40,1.42,.15),(-.08,1.43,-.15),(.24,1.39,.18),(.52,1.30,-.2),(-.50,.90,.1),(-.08,.85,-.1),(.35,.91,.16)]:
            spot("Dark tiger stripe",x,z,.055,.25,stripe,
                 y=ellipsoid_surface_y(x,z,-.08,.95,1.10,.46,.53), rotation=lean)
        for x,z in [(-1.55,.58),(-1.46,.53),(-1.37,.49)]:
            spot("Tail ring",x,z,.055,.09,stripe,y=-.06)


def setup_scene(name):
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    for datablocks in (bpy.data.materials, bpy.data.meshes, bpy.data.curves, bpy.data.cameras, bpy.data.lights):
        for block in list(datablocks):
            if block.users == 0:
                datablocks.remove(block)

    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 48
    scene.render.resolution_x = RESOLUTION
    scene.render.resolution_y = RESOLUTION
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.render.film_transparent = True
    scene.view_settings.view_transform = "AgX"
    scene.render.image_settings.color_depth = "8"
    scene.render.use_freestyle = True
    bpy.context.view_layer.use_freestyle = True
    line_set = bpy.context.view_layer.freestyle_settings.linesets[0]
    line_set.linestyle.color = (.20, .105, .075)
    line_set.linestyle.thickness = 2.2
    line_set.select_silhouette = True
    line_set.select_border = True

    camera_data = bpy.data.cameras.new("Sprite camera")
    camera = bpy.data.objects.new("Sprite camera", camera_data)
    scene.collection.objects.link(camera)
    camera.location = (0.0, -12.0, 2.7)
    target = Vector((0.0, 0.0, 1.18))
    camera.rotation_euler = (target - Vector(camera.location)).to_track_quat("-Z", "Y").to_euler()
    camera_data.type = "ORTHO"
    camera_data.ortho_scale = 4.15
    scene.camera = camera

    def area(name, location, energy, size, color):
        light_data = bpy.data.lights.new(name, "AREA")
        light_data.energy = energy
        light_data.shape = "DISK"
        light_data.size = size
        light_data.color = color
        light_obj = bpy.data.objects.new(name, light_data)
        scene.collection.objects.link(light_obj)
        light_obj.location = location
        light_obj.rotation_euler = (Vector((0, 0, 1)) - Vector(location)).to_track_quat("-Z", "Y").to_euler()

    area("Softbox warm key", (-3.8, -5.0, 7.0), 650, 4.0, (1.0, .83, .68))
    area("Sky fill", (4.0, -3.0, 4.5), 390, 3.5, (.68, .82, 1.0))
    area("Rim light", (1.5, 3.0, 5.0), 500, 3.0, (1.0, .78, .47))
    world = bpy.data.worlds.new("Soft studio world") if bpy.data.worlds.get("Soft studio world") is None else bpy.data.worlds["Soft studio world"]
    scene.world = world
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (.54,.62,.72,1)
    world.node_tree.nodes["Background"].inputs["Strength"].default_value = .30
    scene.render.filepath = os.path.join(OUTPUT_DIR, name + ".png")


def render_one(name, builder):
    setup_scene(name)
    mats = set_materials()
    builder(mats)
    bpy.ops.render.render(write_still=True)


os.makedirs(OUTPUT_DIR, exist_ok=True)
render_one("animal_vaca", cow)
render_one("animal_boi", lambda mats: cow(mats, bull=True))
render_one("animal_porco", pig)
render_one("animal_chimpanze", chimp)
render_one("animal_tigre", lambda mats: big_cat(mats, jaguar=False))
render_one("animal_onca", lambda mats: big_cat(mats, jaguar=True))

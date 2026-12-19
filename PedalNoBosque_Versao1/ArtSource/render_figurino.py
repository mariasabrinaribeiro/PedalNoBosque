"""Render wardrobe overlays registered to the 500-unit reference of girl_bike.png."""
from pathlib import Path
import math
import sys
import bpy

OUTPUT = Path(__file__).resolve().parents[1] / "Assets/Resources/Floresta/Figurino"
INK = "43342D"


def polygon(points, color, layer):
    mesh = bpy.data.meshes.new("Recorte")
    mesh.from_pydata([(x - 250, 250 - y, layer * 0.05) for x, y in points], [], [tuple(range(len(points)))])
    mesh.update()
    obj = bpy.data.objects.new("Papel ilustrado", mesh)
    bpy.context.collection.objects.link(obj)
    material = bpy.data.materials.get(color)
    if material is None:
        material = bpy.data.materials.new(color)
        material.use_nodes = True
        rgb = [int(color[i:i+2], 16) / 255 for i in (0, 2, 4)]
        linear = [v / 12.92 if v <= .04045 else ((v + .055) / 1.055) ** 2.4 for v in rgb]
        nodes = material.node_tree.nodes
        emission = nodes.new("ShaderNodeEmission")
        emission.inputs["Color"].default_value = (*linear, 1)
        material.node_tree.links.new(emission.outputs[0], nodes.get("Material Output").inputs["Surface"])
    obj.data.materials.append(material)


def oval(x, y, rx, ry, color, layer):
    polygon([(x + rx * math.cos(i * math.tau / 32), y + ry * math.sin(i * math.tau / 32))
             for i in range(32)], color, layer)


def flower(x, y, size, petals, center, layer):
    for i in range(5):
        angle = i * math.tau / 5
        oval(x + size * .6 * math.cos(angle), y + size * .6 * math.sin(angle),
             size * .43, size * .43, petals, layer)
    oval(x, y, size * .35, size * .35, center, layer + 1)


def helmet(base, light, shadow, petals):
    polygon([(185,106),(185,89),(191,74),(201,63),(218,54),(238,48),(258,49),
             (276,55),(290,66),(299,80),(304,93),(277,96),(260,102),(245,113),
             (224,114),(214,122),(206,134),(193,134),(188,122)], INK, 1)
    polygon([(188,103),(189,87),(197,73),(211,62),(230,54),(249,51),(266,54),
             (282,62),(292,74),(301,90),(273,94),(258,100),(243,110),(222,111),
             (210,121),(203,131),(195,131),(190,120)], base, 2)
    polygon([(191,93),(195,78),(204,68),(219,60),(235,55),(253,54),(270,59),
             (280,65),(261,61),(236,64),(219,72),(209,82),(205,94),(206,103),
             (201,113),(196,108)], light, 3)
    polygon([(191,111),(205,116),(219,105),(242,106),(256,99),(274,94),
             (300,90),(273,94),(258,100),(243,110),(222,111),(210,121),(203,131),(195,131)], shadow, 4)
    flower(246,82,10,petals,"E9BD68",5)
    flower(263,77,5,petals,"E9BD68",5)


def jersey(base, light, shadow):
    polygon([(232,181),(241,185),(249,194),(254,204),(263,211),(267,220),
             (253,222),(245,218),(239,211)], INK, 1)
    polygon([(234,184),(241,188),(247,196),(252,206),(261,213),(263,218),
             (253,219),(247,215),(241,210)], base, 2)
    polygon([(218,180),(226,176),(235,181),(242,193),(243,206),(239,216),
             (230,217),(227,222),(235,237),(235,254),(221,259),(197,255),
             (180,249),(171,241),(181,230),(192,209),(202,190)], INK, 1)
    polygon([(219,183),(226,179),(234,184),(239,193),(240,205),(237,213),
             (226,214),(224,222),(232,238),(232,252),(220,256),(199,252),
             (182,247),(175,241),(186,227),(195,208),(205,191)], base, 2)
    polygon([(177,241),(190,244),(208,249),(232,248),(232,252),(220,256),
             (199,252),(182,247)], shadow, 3)
    polygon([(207,191),(219,183),(226,179),(234,184),(238,193),
             (229,191),(220,192),(213,199),(210,207),(205,205)], light, 3)
    polygon([(210,203),(217,211),(225,215),(222,220),(214,217),(207,210)], shadow, 4)
    flower(198,231,7,"F5E8CD","E4AA64",5)


def scarf(base="AB6481", light="DB9DA9"):
    polygon([(216,169),(228,166),(243,176),(249,180),(244,189),(232,186),
             (225,181),(213,197),(203,202),(206,190),(212,181)], INK, 1)
    polygon([(218,171),(228,169),(242,179),(246,181),(243,186),(232,183),
             (223,178),(213,193),(207,198),(210,190),(216,180)], base, 2)
    polygon([(219,171),(228,170),(242,179),(236,178),(227,174),(219,175)], light, 3)


def ribbon(points, color, layer):
    smooth = []
    for i in range(len(points)):
        a, b, c, d = [points[(i + j) % len(points)] for j in (-1, 0, 1, 2)]
        for step in range(8):
            t = step / 8
            smooth.append(tuple(.5 * (2*b[k] + (c[k]-a[k])*t +
                (2*a[k]-5*b[k]+4*c[k]-d[k])*t*t +
                (-a[k]+3*b[k]-3*c[k]+d[k])*t*t*t) for k in (0, 1)))
    polygon(smooth, color, layer)


def long_hair():
    ribbon([(210,130),(215,147),(210,163),(196,182),(190,201),(180,222),
            (153,235),(122,241),(95,258),(103,243),(86,245),(103,224),
            (133,215),(152,196),(135,200),(103,199),(84,207),(95,190),
            (118,180),(103,178),(81,178),(95,170),(126,153),(159,153),(187,147)], "43291F", 1)
    ribbon([(207,135),(211,149),(206,162),(191,182),(186,200),(176,218),
            (151,231),(120,237),(102,249),(108,239),(94,240),(109,226),
            (136,218),(160,193),(135,196),(104,196),(91,201),(100,192),
            (127,180),(106,175),(91,175),(104,169),(128,157),(159,157),(188,151)], "A66434", 2)
    ribbon([(208,139),(197,157),(168,172),(137,173),(113,184),(100,194),
            (127,186),(154,188),(182,177),(205,157)], "D99953", 3)
    ribbon([(201,164),(193,187),(181,205),(157,226),(128,230),(107,239),
            (122,228),(146,216),(164,202),(176,180)], "BB793F", 3)
    ribbon([(187,153),(163,161),(142,159),(123,162),(107,171),(130,166),
            (155,166),(172,163)], "E5AD65", 4)
    ribbon([(175,195),(157,214),(136,222),(120,231),(146,225),(166,214)], "E1A15A", 4)


def render(name, build):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 4
    scene.view_settings.view_transform = "Standard"
    scene.render.resolution_x = scene.render.resolution_y = 512
    scene.render.resolution_percentage = 100
    scene.render.film_transparent = True
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    bpy.ops.object.camera_add(location=(0, 0, 16))
    scene.camera = bpy.context.object
    scene.camera.data.type = "ORTHO"
    scene.camera.data.ortho_scale = 500
    build()
    scene.render.filepath = str(OUTPUT / (name + ".png"))
    bpy.ops.render.render(write_still=True)


OUTPUT.mkdir(parents=True, exist_ok=True)
for name, build in (
    ("helmet_salvia", lambda: helmet("638F76","A1BE91","416B59","FFF0D4")),
    ("helmet_lavanda", lambda: helmet("927BAE","C1ADD5","6B567F","F7DCE4")),
    ("char_colete_mel", lambda: jersey("C68B48","E9BC70","996138")),
    ("char_colete_amora", lambda: jersey("8A5D79","BD879B","674256")),
    ("acc_lenco_amora", scarf),
    ("girl_hair_long", long_hair),
    ("helmet_ceu", lambda: helmet("577D9D","A4C7D9","405E80","F4E5BE")),
    ("char_colete_folha", lambda: jersey("597E65","93AB7B","3B604C")),
    ("acc_lenco_mel", lambda: scarf("B78045","E6B96F")),
):
    if "--" not in sys.argv or name in sys.argv[sys.argv.index("--") + 1:]:
        render(name, build)

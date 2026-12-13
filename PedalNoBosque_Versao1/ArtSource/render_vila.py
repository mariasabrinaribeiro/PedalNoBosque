"""Render original lateral village sprites with Blender's orthographic camera."""
from pathlib import Path
import math
import sys

import bpy

OUTPUT = Path(sys.argv[sys.argv.index("--") + 1]).resolve()


def ink(name, hex_color):
    material = bpy.data.materials.new(name)
    material.diffuse_color = tuple((int(hex_color[i:i+2], 16) / 255) ** 2.2
                                   for i in (0, 2, 4)) + (1,)
    return material


def box(name, x, z, width, height, material, depth=0):
    bpy.ops.mesh.primitive_cube_add(size=1, location=(x, depth, z))
    obj = bpy.context.object
    obj.name = name
    obj.dimensions = (width, 0.06, height)
    obj.data.materials.append(material)
    return obj


def shape(name, points, depth, material):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata([(x, depth, z) for x, z in points], [], [tuple(range(len(points)))])
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.data.materials.append(material)


def oval(name, x, z, rx, rz, material, depth):
    shape(name, [(x + rx*math.cos(i*math.tau/16), z + rz*math.sin(i*math.tau/16))
                 for i in range(16)], depth, material)


def planter(x, z, colors):
    shape("Vaso de barro", [(x-.21,z+.14),(x+.21,z+.14),(x+.14,z),(x-.14,z)], -.47, colors["roof"])
    box("Borda do vaso", x, z+.16, .46, .085, colors["tile"], -.51)
    for j in range(-2, 3):
        oval("Folhagem do vaso", x+j*.074, z+.26+(.06 if j%2==0 else .02), .09, .10, colors["leaf"], -.46)
        if j != 0:
            oval("Flor do vaso", x+j*.088, z+.33+(.045 if j%2==0 else 0), .034, .035,
                 colors["flower"] if j%2==0 else colors["cream"], -.54)


def produce_basket(x, z, colors, fruit):
    shape("Cesto de vime", [(x-.26,z+.20),(x+.26,z+.20),(x+.19,z),(x-.19,z)], -.55, colors["edge"])
    for stripe in range(3):
        box("Trança de vime", x, z+.036+stripe*.057, .36+stripe*.028, .027, colors["wood"], -.61)
    for index, dx in enumerate((-.13, -.05, .07, .16)):
        dz = .01 if index%2 else .055
        oval("Fruta", x+dx, z+.23+dz, .074, .070, fruit, -.54)
        oval("Reflexo da fruta", x+dx-.022, z+.251+dz, .024, .019, colors["cream"], -.58)
    box("Borda do cesto", x, z+.19, .55, .063, colors["cream"], -.64)


def cottage_palette():
    return {name: ink(name, color) for name, color in {
        "outline": "362923", "wood": "805137", "edge": "A46A48",
        "plaster": "E8C994", "stone": "76756B", "roof": "934837",
        "tile": "B95C43", "moss": "617943", "leaf": "344F38",
        "glass": "FFC36D", "cream": "F9E2B6", "flower": "DE836F",
        "day_glass": "A4BCC0", "roof_light": "D17856", "moss_light": "82A15D", "shadow": "5B3B2C",
    }.items()}


def window(x, z, colors):
    box("Moldura", x, z, .62, .68, colors["outline"], -.17)
    box("Vidraça", x, z, .47, .52, colors["day_glass"], -.24)
    box("Reflexo no vidro", x-.12, z+.105, .17, .20, colors["cream"], -.27)
    box("Caixilho vertical", x, z, .052, .52, colors["wood"], -.30)
    box("Caixilho horizontal", x, z+.02, .47, .052, colors["wood"], -.30)
    for side in (-1, 1):
        shutter_x = x + side*.421
        box("Veneziana verde", shutter_x, z, .22, .62, colors["leaf"], -.18)
        for slat in range(4):
            box("Lâmina da veneziana", shutter_x, z-.20+slat*.127, .15, .035, colors["moss_light"], -.23)
    box("Peitoril", x, z-.32, .72, .095, colors["edge"], -.31)
    for index in range(5):
        box("Folhas da floreira", x + (index-2)*.10, z-.37+(index%2)*.045,
            .115, .14, colors["leaf"], -.35)
        if index % 2 == 0:
            box("Flor", x + (index-2)*.10, z-.30, .069, .058, colors["flower"], -.39)


def cottage(colors, variant):
    roof = colors["tile"] if variant == 0 else colors["moss"]
    box("Embasamento", 0, .13, 4.04, .26, colors["outline"])
    for index in range(11):
        box("Pedra", -1.79+index*.357, .125+(index%2)*.02, .32, .15, colors["stone"], -.06)
    box("Parede de reboco", 0, 1.28, 3.88, 2.19, colors["plaster"])
    box("Sombra sob o beiral", 0, 2.025, 3.87, .38, colors["cream"], -.045)
    for x in (-1.80, 1.80):
        box("Linha lateral do reboco", x, 1.24, .15, 1.72, colors["cream"], -.05)
    for side in (-1, 1):
        for j in range(5):
            x = side * (1.64 - (j%3)*.11)
            z = .53 + j*.119
            box("Marca no reboco", x, z, .10 + (j%2)*.07, .019, colors["cream"], -.07)
    for x in (-1.88, -.63, .63, 1.88):
        box("Viga", x, 1.29, .14, 2.12, colors["wood"], -.08)
    box("Travessa", 0, .37, 3.84, .13, colors["wood"], -.08)
    box("Chaminé", .99, 3.05, .44, .74, colors["roof"], .08)
    box("Coroamento da chaminé", .99, 3.40, .58, .16, colors["outline"], .08)
    shape("Contorno do telhado", [(-2.26, 2.16), (0, 3.51), (2.26, 2.16)], -.12, colors["outline"])
    shape("Telhado", [(-2.06, 2.26), (0, 3.43), (2.06, 2.26)], -.18, roof)
    for index in range(5):
        z = 2.31 + index*.195
        half = (3.43-z)*1.65
        box("Fileira de telhas", 0, z, 2*half, .042, colors["roof"] if variant == 0 else colors["leaf"], -.24)
        hilite = colors["roof_light"] if variant == 0 else colors["moss_light"]
        for tile in range(11):
            x = (tile-5)*.34 + (index%2)*.17
            if abs(x) + .12 < half:
                box("Borda da telha", x, z+.055, .22, .055, hilite, -.27)
                box("Junta da telha", x+.13, z+.086, .032, .10, colors["outline"], -.26)
    box("Pingadeira", 0, 2.20, 4.22, .10, colors["shadow"], -.30)
    box("Friso de madeira", 0, 2.24, 4.24, .047, colors["edge"], -.35)
    box("Base da porta", 0, .81, .96, 1.17, colors["outline"], -.15)
    oval("Arco de pedra", 0, 1.38, .48, .39, colors["outline"], -.16)
    oval("Arco de madeira", 0, 1.38, .35, .29, colors["wood"], -.20)
    for i in range(7):
        angle = (i+.5)*math.pi/7
        oval("Pedra do arco", .425*math.cos(angle), 1.38+.34*math.sin(angle),
             .047, .062, colors["stone"], -.24)
    box("Madeira da porta", 0, .83, .70, 1.19, colors["wood"], -.22)
    for x in (-.26, 0, .26):
        box("Junta da porta", x, .82, .025, 1.14, colors["edge"], -.28)
    box("Bandeira da porta", 0, 1.37, .53, .29, colors["outline"], -.30)
    box("Vidro da porta", 0, 1.37, .42, .19, colors["glass"], -.34)
    box("Puxador", .26, .89, .10, .09, colors["glass"], -.33)
    box("Degrau", 0, .175, 1.32, .13, colors["stone"], -.32)
    box("Borda do degrau", 0, .235, 1.32, .044, colors["cream"], -.36)
    diamond = [(-.22,2.60), (0,2.83), (.22,2.60), (0,2.38)]
    shape("Rosácea do frontão", diamond, -.39, colors["shadow"])
    oval("Vidro da rosácea", 0, 2.60, .109, .110, colors["day_glass"], -.43)
    box("Travessa da rosácea", 0, 2.60, .21, .033, colors["wood"], -.48)
    planter(-1.54, .17, colors)
    planter(1.52, .17, colors)
    for x in (-1.24, 1.24):
        window(x, 1.41, colors)


def kiosk(colors):
    for x in (-1.72, 1.72):
        box("Montante", x, 1.31, .20, 2.62, colors["wood"])
    box("Fundos", 0, 1.47, 3.28, 1.70, colors["shadow"], .12)
    for index in range(7):
        box("Tábuas ao fundo", 0, 1.18+index*.166, 3.26, .142,
            colors["wood"] if index%2 else colors["shadow"], .04)
    for side in (-1, 1):
        x = side * 1.71
        box("Face da coluna", x, 1.43, .17, 2.17, colors["edge"], -.36)
        box("Sombra da coluna", x + side*.055, 1.43, .049, 2.18, colors["shadow"], -.41)
        shape("Mão francesa", [(x,2.31), (x-side*.40,2.31), (x,1.91)],
              -.43, colors["wood"])
        shape("Mão francesa iluminada", [(x,2.30), (x-side*.36,2.30), (x,2.03)],
              -.47, colors["edge"])
    box("Prateleira", 0, 1.67, 3.20, .12, colors["edge"], -.06)
    for index, x in enumerate((-1.2, -.81, -.34, .25, .76, 1.19)):
        fill = colors[("glass", "flower", "moss")[index % 3]]
        box("Pote", x, 1.86, .24, .32, fill, -.07)
        box("Rótulo do pote", x, 1.84, .17, .10, colors["cream"], -.15)
        box("Reflexo do pote", x-.065, 1.94, .038, .11, colors["cream"], -.16)
        box("Tampa", x, 2.02, .28, .065, colors["cream"], -.13)
    box("Frente do balcão", 0, .52, 3.62, 1.01, colors["wood"], -.15)
    for index in range(8):
        box("Ripa", -1.52+index*.435, .53, .055, .89, colors["edge"], -.22)
    for x in (-1.08, 0, 1.08):
        box("Painel rebaixado", x, .54, .94, .62, colors["shadow"], -.26)
        box("Moldura do painel", x, .55, .80, .49, colors["edge"], -.31)
        box("Miolo do painel", x, .55, .70, .37, colors["wood"], -.36)
        box("Veio da madeira", x-.11, .57, .38, .035, colors["edge"], -.40)
    shape("Face superior do balcão", [(-2.08,1.09),(-1.85,1.26),(1.85,1.26),(2.08,1.09)],
          -.43, colors["edge"])
    box("Tampo", 0, 1.075, 4.15, .15, colors["outline"], -.62)
    box("Borda iluminada do balcão", 0, 1.118, 4.12, .055, colors["cream"], -.68)
    box("Rodapé", 0, .12, 3.66, .18, colors["shadow"], -.31)
    box("Friso inferior do tampo", 0, 1.023, 4.02, .035, colors["edge"], -.68)
    shape("Cobertura", [(-2.1, 2.49), (-1.89, 3.19), (1.89, 3.19), (2.1, 2.49)], -.33, colors["outline"])
    for index in range(9):
        center = (index-4)*.447
        color = colors["moss"] if index % 2 == 0 else colors["cream"]
        shape("Faixa de tecido", [(center-.223, 2.54), (center*.91-.2, 3.10),
              (center*.91+.2, 3.10), (center+.223, 2.54),
              (center+.18, 2.43), (center+.10, 2.38), (center-.10, 2.38),
              (center-.18, 2.43)], -.40, color)
        shape("Luz no tecido", [(center*.91-.16,3.06), (center*.91+.13,3.06),
              (center+.16,2.79), (center-.16,2.82)], -.44,
              colors["moss_light"] if index%2 == 0 else colors["plaster"])
        box("Bainha do toldo", center, 2.425, .28, .035, colors["leaf"] if index%2 == 0 else colors["edge"], -.46)
    # Fruit and breads sit on the outward-facing counter.
    produce_basket(-1.03, 1.19, colors, colors["flower"])
    produce_basket(1.03, 1.19, colors, colors["glass"])
    for index in range(3):
        x = -.21 + index*.21
        oval("Pão artesanal", x, 1.29, .14, .095, colors["glass"], -.55)
        box("Corte da massa", x-.044, 1.315, .063, .026, colors["cream"], -.61)
    for x in (-1.65, 1.65):
        planter(x, .065, colors)
    for x in (-1.38, 1.38):
        box("Suporte do toldo", x, 2.52, .095, .32, colors["shadow"], -.49)
    box("Friso do toldo", 0, 3.10, 3.78, .06, colors["edge"], -.49)
    for y in (.27, .84):
        for x in (-1.58, 1.58):
            oval("Ferragem do balcão", x, y, .043, .043, colors["glass"], -.49)
    for side in (-1, 1):
        x = side*1.61
        box("Lanterna", x, 2.21, .23, .27, colors["outline"], -.46)
        box("Vidro da lanterna", x, 2.21, .15, .17, colors["day_glass"], -.50)
        box("Base da lanterna", x, 2.08, .28, .06, colors["wood"], -.52)


def village_verge(colors):
    ground = ink("Terra da entrada", "746344")
    path = ink("Areia da entrada", "A8885C")
    flagstone = ink("Laje quente", "A79A77")
    edge = ink("Folhas da margem", "5B793E")
    shade = ink("Folhas em sombra", "3F5837")
    shape("Margem irregular", [(-2.36,.12),(-2.16,.28),(-1.57,.37),(-.57,.33),
          (.13,.40),(1.35,.34),(2.14,.26),(2.36,.13),(1.91,.065),(.76,.045),
          (-.30,.08),(-1.26,.045),(-2.02,.062)], 0, ground)
    shape("Entrada arenosa", [(-1.84,.13),(-1.5,.25),(-.86,.31),(.55,.31),(1.47,.26),
          (1.92,.13),(.93,.09),(.13,.11),(-.98,.095)], -.07, path)
    for i, (x, z) in enumerate([(-1.29,.21),(-.83,.20),(-.35,.23),(.13,.20),
                                 (.65,.23),(1.12,.19),(1.55,.17)]):
        width = .20 + (i%3)*.025
        shape("Laje", [(x-width,z-.045),(x-width*.76,z+.058),(x+width*.65,z+.065),
              (x+width,z-.009),(x+width*.55,z-.061),(x-width*.74,z-.057)],
              -.12, flagstone)
    for sign in (-1, 1):
        for i in range(6):
            x = sign*(1.61+i*.105)
            z = .14+(i%3)*.039
            oval("Musgo na margem", x, z, .14, .069, shade, -.22)
            oval("Folhas claras", x-.021, z+.044, .094, .057, edge, -.27)
            if i in (1, 4):
                oval("Flor baixa", x, z+.085, .023, .025, colors["cream"], -.32)


def kiosk_lights(colors):
    for x in (-1.61, 1.61):
        box("Lanterna acesa", x, 2.21, .15, .17, colors["glass"], -.50)
        box("Núcleo dourado", x, 2.21, .076, .10, colors["cream"], -.57)


def render(name, draw, bottom):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    draw(cottage_palette())
    bpy.ops.object.camera_add(location=(0, -12, bottom+1.70), rotation=(math.pi/2, 0, 0))
    scene.camera = bpy.context.object
    scene.camera.data.type = "ORTHO"
    scene.camera.data.ortho_scale = 4.85
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.light = "FLAT"
    scene.display.shading.color_type = "MATERIAL"
    scene.display.shading.show_shadows = False
    scene.display.shading.show_cavity = False
    scene.display.render_aa = "OFF"
    scene.view_settings.view_transform = "Standard"
    scene.render.film_transparent = True
    scene.render.resolution_x = 384
    scene.render.resolution_y = 288
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.render.filepath = str(OUTPUT / (name + ".png"))
    bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    render("vila_lateral_0", lambda colors: cottage(colors, 0), .08)
    render("vila_lateral_1", lambda colors: cottage(colors, 1), .08)
    render("cozinha_lateral", kiosk, 0)
    render("cozinha_lanternas", kiosk_lights, 0)
    render("vila_soleira", village_verge, .08)

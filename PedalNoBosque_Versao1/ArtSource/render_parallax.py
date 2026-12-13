"""Build transparent 2D scenery sprites with an orthographic Blender camera."""
from pathlib import Path
import math
import random
import sys

import bpy

sys.path.insert(0, str(Path(__file__).resolve().parent))
from render_vila import OUTPUT, ink, shape


def ellipse(name, x, y, rx, ry, depth, material, sides=18):
    points = [
        (x + rx * math.cos(i * math.tau / sides),
         y + ry * math.sin(i * math.tau / sides))
        for i in range(sides)
    ]
    shape(name, points, depth, material)


def cloud(variant):
    shade = ink("Sombra azul de nuvem", "A8C6D5")
    middle = ink("Luz difusa", "D6E6E7")
    light = ink("Luz quente", "FAF5DE")
    profiles = (
        [(-1.42, .54, .65, .23), (-.85, .72, .72, .39), (-.22, .84, .68, .55),
         (.46, .71, .64, .38), (1.07, .57, .61, .24), (1.59, .50, .42, .15)],
        [(-1.38, .47, .67, .16), (-.79, .54, .71, .26), (-.16, .62, .85, .35),
         (.57, .60, .77, .28), (1.29, .48, .70, .16)],
        [(-1.39, .53, .56, .24), (-.84, .69, .66, .38), (-.30, 1.00, .59, .51),
         (.31, .89, .59, .44), (.94, .63, .62, .34), (1.46, .51, .56, .18)],
    )
    for x, y, rx, ry in profiles[variant]:
        ellipse("Volume inferior", x, y, rx, ry, 0, shade, 22)
        ellipse("Volume médio", x-.05, y+.09, rx*.94, ry*.86, -.1, middle, 22)
        ellipse("Frente iluminada", x-.13, y+ry*.35, rx*.73, ry*.61, -.2, light, 22)
    ellipse("Fiapo de nuvem", -2.17, .53, .19, .045, 0, middle)


def ridge():
    far = ink("Azul distante", "9FB7C5")
    face = ink("Névoa na rocha", "B8C9CB")
    dark = ink("Sombra atmosférica", "91ACBD")
    peakline = [(-6,.40), (-5.3,.60), (-4.55,1.18), (-4.0,1.01), (-3.5,1.35),
                (-2.58,2.07), (-1.87,1.60), (-1.38,1.51), (-.62,1.02),
                (.19,1.40), (.87,1.32), (1.55,1.92), (2.10,1.51),
                (2.62,1.43), (3.31,.97), (3.92,1.20), (4.80,.68), (6,.40)]
    shape("Cordilheira", [(-6,-.22), (6,-.22), *reversed(peakline)], 0, far)
    shape("Luz na encosta oeste", [(-4.43,.76), (-2.58,2.07), (-2.26,1.31),
          (-1.64,.89), (-2.65,1.07), (-3.11,.84)], -.1, face)
    shape("Sombra da crista", [(-2.58,2.07), (-1.87,1.60), (-1.38,1.51),
          (-.84,.96), (-1.67,1.16), (-2.09,1.34)], -.1, dark)
    shape("Luz no pico leste", [(.39,.74), (1.55,1.92), (1.72,1.44),
          (1.45,1.51), (1.60,1.02), (1.12,1.25)], -.1, face)


def woodland(variant):
    rng = random.Random(36 + variant)
    shaded = ink("Copas em sombra", "547765")
    foliage = ink("Copas em luz suave", "779580")
    bright = ink("Luz no topo", "90A991")
    trunk = ink("Troncos em contraluz", "635E4B")
    for i in range(11):
        x = -2.10 + i*.42
        h = rng.uniform(.71, 1.43) * (1 - .20 * abs(x))
        w = rng.uniform(.19, .32)
        shape("Tronco", [(x-.035,.13), (x+.037,.13), (x+.02,h*.95), (x-.02,h*.95)],
              0, trunk)
        if (i + variant) % 3 == 0:
            for layer in range(3):
                base = h * (.31 + layer*.18)
                span = w * (1.20 - layer*.22)
                shape("Copa de pinheiro", [(x-span,base), (x,base+.29), (x+span,base)], -.11, shaded)
                shape("Luz no pinheiro", [(x-span*.71,base+.035), (x,base+.29), (x+.02,base+.045)], -.2, foliage)
        else:
            ellipse("Copa baixa", x, h*.58, w, h*.32, -.1, shaded, 13)
            ellipse("Copa arredondada", x-.08, h*.73, w*.82, h*.24, -.2, foliage, 13)
            ellipse("Luz de copa", x-.12, h*.83, w*.46, h*.105, -.3, bright, 11)


def fern():
    deep = ink("Nervura escura", "293F32")
    leaves = ink("Verde de samambaia", "607A47")
    tips = ink("Luz nas folhas", "8F9C54")
    for lean, height in [(-1.0, .72), (.97, .68), (-.65, 1.12), (.65, 1.17),
                         (-.22, 1.39), (.23, 1.47), (.03, .87)]:
        def point(t):
            return lean * (1.74*t*t + .14*t), height*(1.7*t - .7*t*t)

        for index in range(27):
            t = index / 26
            x, y = point(t)
            ellipse("Nervura", x, y, .025, .042 - t*.017, -.25, deep, 8)

        for index in range(1, 9):
            t = (index + .55) / 10
            x, y = point(t)
            length = (.12 + .28*math.sin(math.pi*t)) * (1 - .48*t)
            for side in (-1, 1):
                tip_x = x + side*length
                tip_y = y + length*.45
                points = [(x,y-.025), (x+side*length*.4,y-.01),
                          (tip_x,tip_y), (x+side*length*.69,y+length*.46),
                          (x+side*length*.30,y+length*.28), (x,y+.028)]
                shape("Folíolo sombreado", points, -.27, deep)
                shape("Folíolo", [(x,y+.005), (x+side*length*.38,y+.019),
                      (tip_x,tip_y), (x+side*length*.63,y+length*.37),
                      (x+side*length*.27,y+length*.23)], -.30, leaves if side < 0 else tips)

def moon_glade():
    stone = ink("Pedra azul", "344451")
    facet = ink("Face de pedra", "566973")
    moss = ink("Musgo noturno", "4D6962")
    stem = ink("Hastes", "6E9A9C")
    shaded = ink("Sombra do cogumelo", "367783")
    cap = ink("Cúpula luminosa", "72CDD0")
    glint = ink("Pontos luminosos", "CEF2D9")

    for i, (x, width, height) in enumerate([(-2.35,.58,.53), (-1.65,.73,.82), (-.72,1.0,1.13),
            (.30,.86,.88), (1.1,.88,.69), (1.94,.69,.52), (2.45,.52,.43)]):
        shape("Pedra da clareira", [(x-width*.55,.10), (x-width*.45,height*.68),
              (x-width*.19,height), (x+width*.28,height*.83), (x+width*.54,.22),
              (x+width*.42,.12)], i*.025, stone)
        shape("Face fria", [(x-width*.45,height*.68), (x-width*.19,height),
              (x+width*.28,height*.83), (x+width*.04,height*.56), (x-width*.09,.18)],
              i*.025-.20, facet)
        ellipse("Musgo", x-width*.11, height*.74, width*.20, .055, -.40, moss, 11)

    for x, y, width in [(-2.16,.46,.23), (-1.45,1.04,.41), (-.65,.55,.28), (.3,1.35,.53),
                         (.73,.83,.31), (1.44,.60,.32), (2.14,.68,.25)]:
        shape("Haste curva", [(x-.09,.12),(x-.045,y),(x+.065,y),(x+.047,.12)], -.52, stem)
        ellipse("Lamelas", x, y, width, width*.27, -.63, shaded, 15)
        points = [(x-width,y), (x+width,y)] + [
            (x+width*math.cos(i*math.pi/12), y+width*.62*math.sin(i*math.pi/12))
            for i in range(1,12)
        ]
        shape("Chapéu azul", points, -.70, cap)
        ellipse("Reflexo", x-width*.25, y+width*.34, width*.32, width*.075, -.75, glint, 10)
        ellipse("Ponto", x+width*.30, y+width*.22, width*.07, width*.07, -.75, glint, 8)


def render_sprite(name, draw, width, height, scale, center):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    draw()
    bpy.ops.object.camera_add(location=(0,-12,center), rotation=(math.pi/2,0,0))
    scene.camera = bpy.context.object
    scene.camera.data.type = "ORTHO"
    scene.camera.data.ortho_scale = scale
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.light = "FLAT"
    scene.display.shading.color_type = "MATERIAL"
    scene.display.render_aa = "OFF"
    scene.view_settings.view_transform = "Standard"
    scene.render.film_transparent = True
    scene.render.resolution_x = width
    scene.render.resolution_y = height
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.render.filepath = str(OUTPUT / (name + ".png"))
    bpy.ops.render.render(write_still=True)


if "--glade-only" in sys.argv:
    render_sprite("clareira_lunar", moon_glade, 256, 96, 6.15, .98)
else:
    if "--fern-only" not in sys.argv:
        for index in range(3):
            render_sprite(f"parallax_nuvem_{index}", lambda: cloud(index), 192, 72, 5, .87)
            render_sprite(f"parallax_bosque_{index}", lambda: woodland(index), 208, 72, 4.9, .84)
        render_sprite("parallax_montanhas", ridge, 512, 112, 12, 1.0)
        render_sprite("clareira_lunar", moon_glade, 256, 96, 6.15, .98)
    render_sprite("parallax_samambaia", fern, 144, 72, 4.4, .98)
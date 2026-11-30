import bpy
import math
from pathlib import Path

output = Path(__file__).resolve().parent.parent / "Assets/Resources/PedalIllustrations"
output.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)

def color(hex_value):
    values = [int(hex_value[i:i+2], 16) / 255 for i in (0, 2, 4)]
    return tuple(v / 12.92 if v < .04045 else ((v + .055) / 1.055)**2.4 for v in values) + (1,)

def paint(obj, shade):
    material = bpy.data.materials.get(shade)
    if material is None:
        material = bpy.data.materials.new(shade)
        material.diffuse_color = color(shade)
    obj.data.materials.append(material)
    return obj

ink = "50332e"
layer = 0

def oval(x, y, w, h, shade, angle=0):
    global layer
    layer += 1
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=12, radius=1, location=(x,y,layer*.025))
    obj = bpy.context.object
    obj.scale = (w,h,.02)
    obj.rotation_euler.z = angle
    paint(obj, shade)

def shape(x,y,w,h,shade,angle=0):
    oval(x,y,w+.035,h+.035,ink,angle)
    oval(x,y,w,h,shade,angle)

def line(a,b,width,shade):
    dx,dy=b[0]-a[0],b[1]-a[1]
    oval((a[0]+b[0])/2,(a[1]+b[1])/2,math.hypot(dx,dy)/2+width,width,shade,math.atan2(dy,dx))

bpy.ops.object.camera_add(location=(0,0,10))
cam = bpy.context.object
cam.data.type = 'ORTHO'
cam.data.ortho_scale = 2.65
scene = bpy.context.scene
scene.camera = cam
scene.render.engine = 'BLENDER_WORKBENCH'
scene.display.shading.light = 'FLAT'
scene.display.shading.color_type = 'MATERIAL'
scene.display.shading.show_shadows = False
scene.display.shading.show_cavity = False
scene.display.shading.show_specular_highlight = False
scene.render.film_transparent = True
scene.render.resolution_x = scene.render.resolution_y = 256
scene.render.resolution_percentage = 100
scene.view_settings.view_transform = 'Standard'
scene.render.image_settings.color_mode = 'RGBA'

def save(name):
    global layer
    scene.render.filepath = str(output / (name + ".png"))
    bpy.ops.render.render(write_still=True)
    for obj in list(scene.objects):
        if obj != cam:
            bpy.data.objects.remove(obj, do_unlink=True)
    layer = 0

def eyes(x,y,blink):
    if blink:
        line((x-.12,y),(x+.05,y-.025),.024,ink)
        return
    oval(x,y,.083,.105,"362723")
    oval(x+.021,y+.04,.029,.029,"fff5da")

def dog(name, blink=False, happy=False, basket=False):
    if not basket:
        shape(-.61,-.24,.33,.11,"bd783f",.62)
        shape(-.28,-.48,.49,.35,"cd8b4d")
        shape(-.50,-.71,.21,.15,"e1a566")
        shape(.16,-.71,.21,.15,"f4c68e")
    else:
        shape(-.04,-.5,.57,.29,"d29758")
        shape(.36,-.68,.18,.12,"f7cb92")
    shape(-.33,.32,.27,.46,"a96a40",-.38)
    shape(.08,.13,.59,.52,"e6aa66")
    oval(.08,.31,.34,.26,"f0ba76")
    shape(-.33,.18,.21,.39,"ab6940",-.28)
    oval(-.36,.19,.12,.27,"cb8a62",-.28)
    oval(.34,-.06,.31,.23,"ffe1ad")
    oval(.32,-.18,.16,.078,"a75e49")
    if happy:
        oval(.35,-.235,.092,.084,"e8888d")
    oval(.55,.005,.115,.08,"49302b")
    oval(.574,.035,.038,.021,"795248")
    eyes(.28,.22,blink)
    oval(.31,.036,.09,.035,"e8a185")
    save(name)

dog("ForestDog", happy=True)
for name, blink, happy in [("Calm",False,False),("Blink",True,False),("Happy",False,True),("Joy",True,True)]:
    dog("Puppy"+name, blink,happy,True)

for name in ["Cervo","Raposa","Coelho"]:
    deer, rabbit = name == "Cervo", name == "Coelho"
    base = "ad693d" if deer else ("bdb3aa" if rabbit else "d4773d")
    cream = "f9e2bd"
    if deer:
        for x in [-.46,-.15,.21,.42]:
            shape(x,-.55,.072,.36,base,-.12)
            oval(x+.02,-.84,.095,.05,ink)
        shape(-.72,-.14,.18,.10,cream,.5)
    elif rabbit:
        shape(-.63,-.38,.22,.18,cream)
    else:
        shape(-.68,-.41,.48,.22,base,-.36)
        oval(-.99,-.29,.16,.13,cream,-.36)
    shape(-.20,-.32,.58,.31 if deer else .42,base)
    if deer:
        for x,y in [(-.51,-.24),(-.38,-.15),(-.22,-.22),(-.05,-.15)]:
            oval(x,y,.056,.036,cream)
        shape(.27,.05,.20,.46,base,-.48)
        for x in [.23,.47]:
            line((x,.55),(x-.1,1.03),.037,ink)
            line((x-.05,.81),(x-.21,.94),.026,ink)
    else:
        shape(-.36,-.67,.26,.13,cream)
        shape(.23,-.69,.20,.11,cream)
    ear_h = .46 if rabbit else .22
    for x,angle in [(.12,.30),(.43,-.18)]:
        shape(x,.48+ear_h/3,.115,ear_h,base,angle)
        oval(x,.52+ear_h/3,.061,ear_h*.65,"dda196",angle)
    shape(.36,.27,.39,.29 if deer else .33,base)
    oval(.51,.16,.25,.17,cream)
    oval(.724,.225,.08,.059,ink)
    eyes(.44,.38,False)
    oval(.41,.20,.059,.03,"e2a187")
    save(name)

shape(0,-.18,.73,.37,"c58c53")
for y in [-.42,-.30,-.18,-.06]:
    span = .59 if y < -.36 else .68
    line((-span,y),(span,y),.024,"e6ba7e")
    for i in range(7):
        x=(i-3)*.16 + (.075 if y in [-.30,-.06] else 0)
        line((x,y-.054),(x+.026,y+.049),.018,"8f5d39")
shape(0,.06,.76,.13,"e2b47a")
oval(0,.079,.66,.055,"765039")
line((-.60,.12),(-.39,.49),.049,"926039")
line((-.39,.49),(0,.65),.049,"926039")
line((0,.65),(.39,.49),.049,"926039")
line((.39,.49),(.60,.12),.049,"926039")
save("Basket")

for x in [-.69,.69]:
    shape(x,-.38,.39,.39,"efe4cc")
    oval(x,-.38,.29,.29,"839e94")
    oval(x,-.38,.263,.263,"ebe6d3")
    for angle in [0, math.pi/4, math.pi/2, 3*math.pi/4]:
        oval(x,-.38,.26,.012,"9b9788",angle)
    oval(x,-.38,.062,.062,ink)
for a,b in [((-.69,-.38),(-.36,.18)),((-.36,.18),(.04,-.36)),((-.69,-.38),(.04,-.36)),
            ((.04,-.36),(.53,.29)),((.53,.29),(-.36,.18)),((.69,-.38),(.53,.29))]:
    line(a,b,.052,ink)
    line(a,b,.031,"f8ddd4")
line((.53,.29),(.46,.55),.034,"7e7464")
line((.46,.55),(.67,.60),.044,ink)
line((-.52,.27),(-.26,.27),.052,ink)
oval(.04,-.36,.083,.083,"a47f60")
save("Bicycle")

shape(0,.08,.72,.55,"bc8674")
oval(-.08,.22,.53,.31,"f1c2a7")
line((-.18,-.32),(.75,-.34),.115,ink)
line((-.18,-.30),(.75,-.32),.075,"dbab91")
for x,y in [(-.41,.19),(-.23,.39),(.05,.42)]:
    oval(x,y,.046,.10,"9d6858",-.32)
save("Helmet")

shape(0,-.13,.43,.49,"c78f52")
shape(0,-.13,.30,.35,"fff0aa")
line((-.44,-.57),(.44,-.57),.086,ink)
line((-.44,.32),(.44,.32),.086,ink)
shape(0,.53,.18,.16,"be9867")
save("Lantern")

shape(0,-.10,.67,.47,"c78078")
shape(0,.43,.73,.22,"f0baa5")
shape(-.65,-.12,.19,.44,"d5a28e",-.20)
shape(.65,-.12,.19,.44,"d5a28e",.20)
oval(0,-.11,.29,.24,"f3d3b1")
save("Outfit")

shape(-.54,.06,.37,.69,"a2603d",-.43)
oval(-.66,.23,.22,.42,"c48253",-.46)
oval(-.72,.48,.105,.19,"e6ad70",-.55)
shape(-.05,-.42,.48,.43,"b8794e")
oval(.11,-.40,.28,.32,"f5d2a0")
shape(-.30,-.71,.24,.117,"c08758")
shape(.23,-.70,.23,.105,"e7b788")
shape(.17,.48,.13,.24,"b8794e",.27)
oval(.18,.48,.069,.13,"e5a18c",.27)
shape(.36,.23,.36,.31,"c78b54")
oval(.47,.11,.23,.154,"f9dfb4")
oval(.63,.175,.075,.053,ink)
eyes(.43,.30,False)
oval(.46,.145,.074,.024,"e5a48c")
shape(.45,-.37,.17,.19,"ac7041",.27)
oval(.43,-.25,.17,.079,"754c30",.27)
shape(.26,-.40,.15,.085,"d3a071",.43)
save("Esquilo")

# ─── Boi (Touro acolhedor do campo com chifres curvos e sininho dourado) ───
for lx in [-.50, -.20, .18, .42]:
    shape(lx, -.58, .095, .32, "7a4429", -.06)
    oval(lx+.01, -.84, .11, .06, ink)
shape(-.76, -.18, .24, .07, "7a4429", .55)
oval(-.92, -.34, .11, .08, "4a2718", .4)
shape(-.16, -.24, .64, .40, "965534")
oval(-.12, -.20, .48, .28, "ad6844")
shape(.22, -.08, .32, .36, "854a2c", -.22)
# Sininho dourado no pescoço
line((.12, -.28), (.34, -.02), .035, "c94a38")
shape(.28, -.36, .09, .10, "f2c14e")
# Chifres curvos marfim bem separados nas laterais do topo da cabeça
shape(.12, .58, .18, .085, "f7ecd5", .52)
shape(.56, .57, .18, .085, "f7ecd5", -.52)
# Orelhas laterais
shape(.08, .38, .16, .09, "7a4429", .35)
shape(.56, .36, .16, .09, "7a4429", -.35)
# Cabeça e focinho largo
shape(.35, .24, .37, .32, "965534")
oval(.35, .32, .24, .18, "b36e48")
shape(.48, .08, .28, .19, "e8b89a")
oval(.42, .10, .045, .035, ink)
oval(.58, .10, .045, .035, ink)
eyes(.38, .30, False)
oval(.33, .14, .065, .032, "e28d7b")
save("Boi")

# ─── Vaca (Vaquinha malhada estilo storybook com manchas chocolate e focinho rosado) ───
for lx in [-.48, -.18, .18, .40]:
    shape(lx, -.58, .088, .32, "f7f1e3", -.05)
    oval(lx+.01, -.84, .105, .058, ink)
shape(-.74, -.20, .22, .065, "f7f1e3", .52)
oval(-.89, -.34, .10, .075, "593a2e", .4)
# Úbere rosado discreto
oval(-.18, -.54, .18, .11, "f4b6c2")
shape(-.16, -.25, .60, .38, "fffaf0")
# Manchas orgânicas chocolate
oval(-.38, -.15, .22, .16, "593a2e", .25)
oval(-.02, -.28, .19, .15, "593a2e", -.30)
oval(-.22, -.02, .14, .10, "593a2e", .10)
# Sininho no pescoço
line((.12, -.28), (.32, -.04), .032, "5aa9e6")
shape(.26, -.35, .085, .095, "f2c14e")
# Chifrinhos curtos e orelhas
shape(.18, .56, .11, .07, "f5deb3", .45)
shape(.48, .55, .11, .07, "f5deb3", -.45)
shape(.08, .38, .16, .09, "593a2e", .38)
oval(.08, .38, .09, .045, "f4b6c2", .38)
shape(.55, .36, .16, .09, "fffaf0", -.35)
# Cabeça e focinho rosa
shape(.35, .24, .35, .30, "fffaf0")
oval(.24, .34, .15, .13, "593a2e", .20)
shape(.48, .09, .27, .18, "f7bac5")
oval(.42, .11, .042, .032, "8c4a58")
oval(.57, .11, .042, .032, "8c4a58")
eyes(.38, .30, False)
oval(.32, .16, .065, .032, "f28da0")
save("Vaca")

# ─── Porco (Porquinho rosado roliço e simpático com focinho redondo e rabinho enrolado) ───
for lx in [-.42, -.16, .16, .38]:
    shape(lx, -.60, .085, .24, "f29bab", -.05)
    oval(lx+.01, -.80, .095, .052, "8c4654")
# Rabinho enrolado
oval(-.74, -.16, .12, .10, "f29bab", .45)
oval(-.74, -.16, .05, .04, "ffe3e8", .45)
# Corpo roliço rosado
shape(-.14, -.30, .58, .40, "f7b2c0")
oval(-.10, -.26, .44, .29, "fcd2da")
# Cabeça e orelhas caidinhas fofas
shape(.32, .14, .38, .33, "f7b2c0")
oval(.30, .20, .26, .22, "fcd2da")
shape(.16, .44, .15, .18, "f29bab", .48)
oval(.16, .44, .08, .11, "e07b8e", .48)
shape(.44, .45, .15, .18, "f29bab", -.35)
oval(.44, .45, .08, .11, "e07b8e", -.35)
# Focinho saliente característico do porquinho
shape(.58, .08, .18, .15, "ff8fa3")
oval(.54, .08, .038, .052, "7a2e3d")
oval(.63, .08, .038, .052, "7a2e3d")
eyes(.38, .22, False)
oval(.34, .04, .075, .038, "ef6f86")
save("Porco")

# ─── Chimpanzé (Macaquinho sorridente do bosque com orelhas grandes e máscara pêssego) ───
# Cauda/apoio e perninhas flexionadas
shape(-.36, -.64, .18, .22, "593728", .25)
shape(.12, -.64, .18, .22, "593728", -.20)
shape(-.34, -.80, .18, .09, "d99b78")
shape(.16, -.80, .18, .09, "d99b78")
# Tronco e barriguinha clara
shape(-.10, -.32, .44, .38, "633d2c")
oval(-.04, -.34, .28, .26, "8a5a42")
# Braços longos acolhedores
shape(-.38, -.26, .14, .34, "593728", .32)
shape(.26, -.28, .14, .34, "593728", -.38)
shape(.38, -.52, .13, .10, "e3a884")
# Orelhas redondas grandes nas laterais da cabeça
shape(-.12, .28, .18, .20, "e3a884", .15)
oval(-.12, .28, .10, .12, "c48360", .15)
shape(.54, .28, .18, .20, "e3a884", -.15)
oval(.54, .28, .10, .12, "c48360", -.15)
# Cabeça de pelagem cacau e rosto expressivo claro
shape(.22, .26, .37, .33, "633d2c")
oval(.24, .30, .25, .20, "e8b290")
shape(.30, .10, .26, .17, "f2c4a6")
oval(.32, .14, .048, .034, ink)
line((.18, .04), (.42, .05), .024, "7a4232")
eyes(.20, .30, False)
eyes(.38, .30, False)
oval(.12, .16, .062, .032, "eb8f7a")
oval(.44, .16, .062, .032, "eb8f7a")
save("Chimpanze")

# ─── Tigre (Tigre dourado amigável com listras escuras e barriguinha creme) ───
for lx in [-.46, -.16, .18, .42]:
    shape(lx, -.58, .092, .30, "e88b2e", -.08)
    oval(lx+.02, -.82, .115, .065, "fff1d6")
# Cauda longa listrada (inclinada para cima/esquerda: ang = -0.35)
shape(-.72, -.14, .34, .085, "e88b2e", -.35)
oval(-.64, -.17, .048, .078, ink, -.35)
oval(-.78, -.12, .048, .078, ink, -.35)
oval(-.93, -.06, .075, .078, ink, -.35)
# Corpo dourado e peito creme
shape(-.14, -.26, .58, .35, "f29638")
oval(-.08, -.34, .42, .20, "fff1d6")
# Listras do dorso
for sx, sy, ang in [(-.42, -.12, .18), (-.26, -.08, .12), (-.10, -.10, .08), (.06, -.12, -.05)]:
    oval(sx, sy, .042, .18, ink, ang)
# Orelhas arredondadas de felino
shape(.14, .54, .13, .14, "d97c24", .25)
oval(.14, .54, .07, .08, "fff1d6", .25)
shape(.48, .53, .13, .14, "d97c24", -.25)
oval(.48, .53, .07, .08, "fff1d6", -.25)
# Cabeça de tigre com bochechas fofas creme e listras laterais
shape(.34, .25, .38, .31, "f29638")
oval(.20, .20, .18, .16, "fff1d6")
oval(.48, .18, .22, .16, "fff1d6")
oval(.15, .26, .07, .025, ink, .2)
oval(.16, .20, .07, .025, ink, -.1)
oval(.33, .45, .035, .09, ink)
oval(.46, .14, .18, .12, "fff6e5")
oval(.58, .20, .075, .055, "d96b70")
eyes(.38, .32, False)
oval(.34, .16, .065, .032, "eb8f7a")
save("Tigre")

# ─── Onça (Onça-pintada brasileira dourada com rosetas características) ───
for lx in [-.46, -.16, .18, .42]:
    shape(lx, -.58, .088, .30, "dfa03b", -.08)
    oval(lx+.02, -.82, .11, .062, "faeccf")
# Cauda pintada (inclinada para cima/esquerda: ang = -0.35)
shape(-.72, -.14, .34, .082, "dfa03b", -.35)
for tx, ty in [(-.64, -.17), (-.78, -.12), (-.93, -.06)]:
    oval(tx, ty, .052, .052, ink)
# Corpo amarelo-ocre e barriga clara
shape(-.14, -.26, .57, .34, "eab046")
oval(-.08, -.35, .40, .18, "faeccf")
# Rosetas típicas da onça-pintada (anel escuro com centro caramelo)
for rx, ry in [(-.42, -.18), (-.24, -.14), (-.06, -.20), (-.32, -.30), (.10, -.16)]:
    oval(rx, ry, .078, .068, ink)
    oval(rx, ry, .042, .035, "b87324")
# Orelhas redondas
shape(.15, .52, .12, .13, "c98d2e", .25)
oval(.15, .52, .065, .07, "faeccf", .25)
shape(.47, .51, .12, .13, "c98d2e", -.25)
oval(.47, .51, .065, .07, "faeccf", -.25)
# Cabeça e focinho
shape(.34, .24, .36, .29, "eab046")
oval(.22, .36, .048, .042, ink)
oval(.30, .42, .045, .038, ink)
oval(.48, .15, .21, .14, "faeccf")
oval(.59, .20, .072, .052, "c9656a")
eyes(.38, .31, False)
oval(.34, .16, .062, .030, "e58c78")
save("Onca")


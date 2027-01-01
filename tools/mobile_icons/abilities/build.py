"""Planche du HUD tactile. BAT_SHEET pointe vers Characters/Designs/dash_bat_face.png."""
import json
import math
import os
import sys
from pathlib import Path
sys.path.insert(0, os.environ['SPRITEKIT'])
import bpy
import spritekit as sk

palette = json.loads((Path(sk.KIT).parent / 'assets/enhanced.json').read_text())
for name, rgb in dict(ice='61DAFF', frost='C8FAFF', blue='297BEC',
                      deep='25238B', jade='22C4A5', mint='81FFE7', teal='0C4F64').items():
    palette['colors'][name] = dict(hex=rgb, line='ink')
sk.new(px=84, palette=palette)
frames = []


def collect():
    previous = set(o for frame in frames for o in frame)
    frames.append([o for o in sk.meshes() if o not in previous])


def plate(points, color, y, group, angle=0):
    c, s = math.cos(angle), math.sin(angle)
    points = [(x*c-z*s, 42+x*s+z*c) for x,z in points]
    n = len(points)
    verts = [(x, d, z) for d in (y, y+.7) for x,z in points]
    faces = [list(range(n)), list(reversed(range(n,2*n)))]
    for i in range(n):
        j = (i+1) % n
        faces.append((i, i+n, j+n, j))
    m = bpy.data.meshes.new(group)
    m.from_pydata(verts, [], faces)
    m.update()
    o = bpy.data.objects.new(group, m)
    bpy.context.scene.collection.objects.link(o)
    sk.group(o, group)
    m.materials.append(sk.toon(color))


def diamond(w, h, color, y, group):
    plate([(0,h),(-w,0),(0,-h),(w,0)], color, y, group)


# Dash : trois lames de vitesse sous la pose ailes ouvertes du jeu.
for i, (x, z) in enumerate(((-20,-8),(0,-16),(20,-8))):
    plate([(x-9,z-15),(x-7,z+5),(x+18,z+17),(x+11,z)],'red',2,'vitesse')
    plate([(x-9,z-15),(x-3,z+1),(x+13,z+11),(x+7,z)],'gold_l',1,'vitesse')

# Reprendre directement les pixels de la premiere case, sans modifier la planche.
bat = bpy.data.images.load(os.environ['BAT_SHEET'])
pixels = bat.pixels[:]
verts, faces, colors = [], [], []
for z in range(144):
    for x in range(144):
        i = 4*((bat.size[1]-144+z)*bat.size[0]+x)
        if pixels[i+3] < .5:
            continue
        rgb = pixels[i:i+3]
        key = min(palette['colors'], key=lambda k: sum((a-b)**2 for a,b in
                  zip(sk._lin(palette['colors'][k]['hex']), rgb)))
        colors.append(key)
        j = len(verts)
        verts.extend([((x+u-72)*.70,0,49+(z+v-83)*.70) for u,v in [(0,0),(1,0),(1,1),(0,1)]])
        faces.append((j,j+1,j+2,j+3))
m = bpy.data.meshes.new('Ailes ouvertes')
m.from_pydata(verts, [], faces)
m.update()
o = bpy.data.objects.new('Chauve-souris',m)
bpy.context.scene.collection.objects.link(o)
sk.group(o, 'vol')
keys = sorted(set(colors))
for k in keys:
    m.materials.append(sk.toon([(-1,k)]))
for p,k in zip(m.polygons, colors):
    p.material_index = keys.index(k)
collect()

# Pouvoir a debloquer : sertissage en etoile autour d'un rubis taille.
for i in range(8):
    a = math.pi*i/4
    h = [37,33,36,33][i%4]
    plate([(-8,9),(0,h),(8,9)],'gold',0,'sun',a)
    plate([(-8,9),(0,h),(0,9)],'gold_l',-1,'sun',a)
sk.ball('Serti',(0,-3,42),(19,3,19),'bronze','sun')
diamond(20,25,'gold_l',-7,'stone')
diamond(16,21,'wine',-8,'stone')
diamond(14,18,'red',-9,'stone')
plate([(-14,0),(0,18),(-1,4)],'blush',-10,'stone')
plate([(-14,0),(0,-18),(14,0),(0,-8)],'red_m',-11,'stone')
plate([(-8,4),(-2,12),(1,8),(-5,1)],'white',-12,'stone')
collect()

# Invisibilite : oeil en amande, iris turquoise et barre oblique.
def eye(w,h):
    return [(w*math.cos(t*math.pi/24), h*math.sin(t*math.pi/24)**3) for t in range(48)]
plate(eye(37,23),'jade',1,'eye')
plate(eye(34,19),'mint',0,'eye')
plate(eye(29,15),'teal',-1,'eye')
sk.ball('Iris',(0,-2,42),(14,4,14),'mint','eye')
sk.ball('Pupille',(0,-6,42),(8,2,11),'teal','eye')
sk.ball('Reflet',(-6,-9,48),3.5,'white','eye')
plate([(-31,-24),(-24,-31),(31,24),(24,31)],'teal',-10,'slash')
plate([(-30,-25),(-26,-29),(30,26),(26,30)],'mint',-11,'slash')
plate([(-30,-25),(-28,-27),(28,28),(26,30)],'white',-12,'slash')
collect()

# Sablier en laiton et sable carmin.
for side in [-1,1]:
    x = side*24
    sk.tube('Montant',(x,0,42),3,3,55,'gold','rail')
    sk.ball('Bague',(x,0,42),4,'gold_l','rail')
    a = 0 if side == 1 else math.pi
    plate([(-19,25),(-16,12),(0,-4),(16,12),(19,25)],'moon',0,'glass',a)
    plate([(-16,23),(-14,14),(0,-1),(14,14),(16,23)],'skin',-1,'glass',a)
    sk.box('Traverse',(0,-2,42+side*28),(59,7,8),'gold','rim')
    sk.box('Filet',(0,-6,42+side*30),(58,1,3),'gold_l','rim')
    sk.box('Socle',(0,-1,42+side*34),(45,5,4),'bronze','rim')
    sk.box('Eclat',(0,-4,42+side*35),(44,1,2),'gold_l','rim')
plate([(-14,16),(14,16),(0,-1)],'red',-2,'glass')
plate([(-15,-23),(-14,-18),(0,-10),(14,-18),(15,-23)],'red',-2,'glass')
sk.box('Sable',(0,-2,36),(3,1,18),'red_l','glass')
collect()

# Gel : six branches de cristal biseautees.
for n in range(6):
    a = math.pi*n/3
    for w,col,y in [(4,'blue',1),(2.5,'frost',0)]:
        plate([(-w,4),(-w,33),(0,38),(w,33),(w,4)],col,y,'ice',a)
        for k in (-1,1):
            plate([(0,14-w),(k*(11+w/2),25-w/2),(k*(11-w/2),25+w),(0,14+w)],col,y,'ice',a)
    plate([(0,36),(3,33),(3,5),(0,5)],'ice',-1,'ice',a)
plate([(15*math.sin(t*math.pi/3),15*math.cos(t*math.pi/3)) for t in range(6)],'deep',-2,'ice')
diamond(12,14,'ice',-3,'ice')
diamond(7,10,'white',-4,'ice')
collect()

sk.variants(frames)
sk.render('idle',frames=range(1,len(frames)+1), views=('side',),target=(0,0,42),min_island=2)
sk.done('abilities')

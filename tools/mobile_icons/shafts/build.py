"""Fleche du chasseur et carreau d'elite, pointe vers +X, meme gabarit que les originaux."""
import os
import sys
sys.path.insert(0, os.environ['SPRITEKIT'])
import bpy
import spritekit as sk

sk.new(px=60, palette='enhanced')


def facet(name, verts, y, color, group):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata([(x, y, z+30) for x,z in verts], [], [list(range(len(verts)))])
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    sk.group(obj, group)
    mesh.materials.append(sk.toon([(-1,color)]))


frames = []
for elite in [False, True]:
    before = set(sk.meshes())
    sk.box('Fut',(-4,0,30),(34,3,4),'hair_l' if elite else 'bronze','wood')
    sk.box('Reflet',(-5,-2,31),(33,1,1.5),'skin' if elite else 'gold_l','wood')
    for s in (-1,1):
        col = ('red_l' if s>0 else 'red') if elite else ('white' if s>0 else 'shade2')
        facet('Empennage',[(-24,5*s),(-17,5*s),(-12,0),(-20,0)],-3,col,'tail')
    for x in (-12,8):
        sk.box('Bague',(x,-3,30),(3,2,6),'gold' if elite else 'red','ring')
    w = 7 if elite else 5
    for s in (-1,1):
        facet('Pointe',[(8,0),(10,2*s),(9,w*s),(24,0)],-4,'white' if s>0 else 'shade2','tip')
        if elite:
            facet('Garde',[(7,0),(5,5*s),(13,0)],-5,'gold_l' if s>0 else 'bronze','tip')
    frames.append([o for o in sk.meshes() if o not in before])

sk.variants(frames)
sk.render('idle',frames=(1,2),views=('side',),target=(0,0,30),min_island=2)
sk.done('shafts')

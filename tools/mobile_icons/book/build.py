"""Grimoire du sang. La tranche et le signet restent visibles en petit."""
import os, sys
sys.path.insert(0, os.environ['SPRITEKIT'])
import math
import bpy
import spritekit as sk

sk.new(px=84, palette='enhanced')
book = sk.empty('Grimoire', (0, 0, 43))
book.rotation_euler = tuple(map(math.radians, (-27, 10, -24)))


def block(name, x, y, z, width, depth, height, color, group='cuir'):
    return sk.box(name, (x, y, z), (width, depth, height), color, group, book)


def relief(name, contour, y, height, face, edge, group='fer'):
    """Motif en relief. Les points sont donnes dans le plan de la couverture."""
    n = len(contour)
    verts = [(x, depth, z) for depth in (y - height, y) for x, z in contour]
    faces = [list(range(n)), list(reversed(range(n, 2*n)))]
    for i in range(n):
        j = (i + 1) % n
        faces.append((i, i+n, j+n, j))
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(obj)
    obj.parent = book
    sk.group(obj, group)
    mesh.materials.append(sk.toon(face))
    mesh.materials.append(sk.toon(edge))
    for poly in mesh.polygons:
        poly.material_index = int(poly.index != 0)


# Les cahiers de parchemin debordent du dos, entre deux plats de cuir.
block('Plat arriere', 0, 8.5, 0, 52, 3, 58, 'cape_l', 'fond')
for i, color in enumerate(('skin_d', 'skin_s', 'skin_m', 'skin', 'skin_m', 'skin_s', 'skin_d')):
    block('Cahier', 0, 6-i*2, 0, 49 - (i % 2)*.7, 2, 55 - (i % 2)*.7, color, 'pages')
block('Plat avant', 0, -8.5, 0, 52, 3, 58, 'cape_m')
block('Cuir cramoisi', 3, -10.2, 0, 44, .6, 56, 'red_d')
block('Biseau', 3, -10.6, 27, 44, .45, 2, 'red')
block('Biseau droit', 24, -10.6, 0, 2, .45, 54, 'red_m')
block('Gorge', -17, -10.6, 0, 2, .6, 57, 'cape_d')
block('Filet', -14.5, -10.6, 0, 2, .6, 57, 'red')

# Dos bombe ponctue de quatre nerfs en laiton.
spine = sk.tube('Reliure', (-23, 0, 0), 5, 5, 58, 'cape', 'dos', book)
spine.scale.y = 2.25
for z in (-24, -16, 16, 24):
    band = sk.tube('Nerf', (-23, 0, z), 5.7, 5.7, 3.4, 'gold', 'nerfs', book)
    band.scale.y = 2.16

# Coins proteges et monture sombre en losange.
for sign in (-1, 1):
    corner = [(26, 29*sign), (13, 29*sign), (26, 16*sign)]
    relief('Coin', corner, -9, 2.4, 'gold_flat', 'bronze')
    block('Eclat du coin', 21, -11.65, 27.8*sign, 9, .65, 2.4, 'gold_l', 'fer')
    block('Rivet', 22, -11.9, 24.7*sign, 2.6, .9, 2.6, 'bronze', 'fer')
    block('Retour du coin', 25.8, -8.6, 23.3*sign, 1.3, 4.2, 11.6, 'bronze', 'fer')
relief('Ecusson', [(4, 23), (-12, 1), (4, -22), (21, 1)], -10.4, 1,
       'cape_m', 'cape_d', 'cuir')
for sign in (-1, 1):
    cx = 4
    wing = [(cx+sign*x, z) for x, z in ((8, 3), (18, 8), (16, 2), (13, 1), (13, -3), (8, -6))]
    relief('Aile', wing, -11.1, 1.4, 'gold_flat', 'bronze')

# La sertissure et le rubis reprennent la silhouette d'une goutte de sang.
drop = [(0, 14), (-8, 2), (-10, -4), (-9, -9), (-5, -13),
        (0, -14), (5, -13), (9, -9), (10, -4), (8, 2)]
for scale, y, color, side in ((1.38, -11.4, 'ink', 'cape_d'),
                              (1.22, -12.6, 'gold_l', 'bronze'),
                              (1, -13.8, 'wine', 'cape_d')):
    relief('Serti', [(4+scale*x, scale*z) for x, z in drop], y, 1.3, color, side, 'rubis')
relief('Coeur', [(4, 11), (-3, 0), (-4, -6), (0, -11), (7, -11),
                 (12, -6), (11, 0)], -15, .7, 'red', 'red_m', 'rubis')
relief('Facette', [(4, 11), (-3, 0), (-4, -6), (0, -11), (3, -5)],
       -15.6, .4, 'red_m', 'red_d', 'rubis')
relief('Reflet', [(5, 7), (5, -1), (11, -6), (10, 0)], -15.7, .6,
       'red_l', 'red', 'rubis')
sk.ball('Feu', (8, -16.3, -1.5), (2.1, .9, 3.3), 'white', 'rubis', book)

# Signet fourchu, glisse sous la tranche basse, devant le plat arriere.
relief('Signet', [(3, -25), (4, -38), (9, -34), (14, -38), (14, -25)],
       1, 2, 'red', 'wine', 'ruban')
block('Pli du signet', 5.4, -1.3, -31, 2.7, .8, 10, 'wine', 'ruban')

sk.render('idle', views=('side',), target=(0, 0, 42), min_island=2)
sk.done('book')

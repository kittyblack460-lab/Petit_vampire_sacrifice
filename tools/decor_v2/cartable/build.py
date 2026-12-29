# Affaires d'etudiants posees dans l'herbe, 3 variantes : cartable de cuir, pile de cahiers avec crayon, ballon creme et cramoisi.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "_planche_v3_campus"))
from commun import *
sk.new(px=60, palette='decor'); CUIR = r5('cuivre0', 'cuivre1', 'cuivre2', 'cuivre3', 'cuivre4'); CUIR2 = r5('cuivre0', 'cuivre1', 'bois2', 'bois3', 'bois4')
def prendre(f):
    a = set(bpy.context.scene.objects); f(); return [o for o in bpy.context.scene.objects if o not in a and o.type == 'MESH']
def sac():
    planche('corps', (0, 0, 11), (32, 13, 21), CUIR2, 'sac', b=2.4); planche('feuille', (6, 1.5, 24), (13, 1, 10), 'skin', 'papier', rot=(0, .16, 0)); planche('livre', (-6, 2, 23.5), (11, 3, 8), 'eau', 'livre', rot=(0, -.08, 0))
    dk.plate('rabat', [(-16.6, 23), (-16.6, 14), (-13, 9.6), (13, 9.6), (16.6, 14), (16.6, 23)], 2.4, CUIR, 'rabat', loc=(0, -7.4, 0), bevel=.8); planche('dessus', (0, -1, 22.4), (33, 14, 2.4), CUIR, 'rabat')
    for s in (-1, 1): planche(f'sangle{s}', (s * 9, -9.4, 13.6), (4, 1.2, 15), 'bois2', f'sangle{s}'); planche(f'boucle{s}', (s * 9, -10.4, 9.6), (5.6, 1.2, 4.6), 'gold', f'boucle{s}')
    dk.limb('poignee', [(-6, -2, 23), (-5.4, -2, 27.5), (0, -2, 29), (5.4, -2, 27.5), (6, -2, 23)], [1.5] * 5, CUIR2, 'poignee', seg=8)
def cahiers():
    z = 0
    for i, (c, w, h, a) in enumerate((('tuile', 33, 5.4, .10), ('eau', 30, 4.6, -.16), ('vertdegris', 31, 5, .05), ('cape_e', 25, 4, .3))):
        e = sk.empty(f'e{i}', (i % 2 - .5, 0, z)); e.rotation_euler.z = a; K = dict(parent=e); planche(f'pages{i}', (0, 0, h / 2), (w - 1.6, 20, h - 1.8), 'skin_m', f'cahier{i}', b=.2, **K)
        for q in (.7, h - .7): planche(f'couv{i}{q}', (0, 0, q), (w, 22, 1.5), c if i < 3 else PRUNE, f'cahier{i}', b=.3, **K)
        planche(f'dos{i}', (-w / 2, 0, h / 2), (1.6, 22, h), c if i < 3 else PRUNE, f'cahier{i}', b=.4, **K); z += h
    barre('crayon', (-9, -7, z + 1.6), (9, 2, z + 1.6), 1.6, 'gold', 'crayon'); barre('mine', (9, 2, z + 1.6), (13, 4, z + 1.6), 1.6, 'skin_m', 'crayon', r2=.4); barre('gomme', (-9, -7, z + 1.6), (-11.4, -8.2, z + 1.6), 1.7, 'red_m', 'crayon')
def ballon():
    g = (1 + 5 ** .5) / 2; S = [V(p).normalized() for a in (-1, 1) for b in (-g, g) for p in ((0, a, b), (a, b, 0), (b, 0, a))]; from mathutils import Matrix
    M = Matrix.Rotation(.42, 3, 'X') @ Matrix.Rotation(.35, 3, 'Z')
    S = [M @ q for q in S]
    def motif(x, y, z):
        d = sorted((V((x, y, z)).normalized().angle(q) for q in S)); return 1 if d[0] < .36 else 2 if d[2] - d[1] < .055 and d[0] > .36 and d[0] < .62 and d[1] - d[0] > -1 and abs(d[1] - d[0]) < .07 else 0
    sk.ball('ballon', (0, 0, 11), 11, [CREME[0], CRAM[0], 'skin_d'], 'ballon', paint=motif, seg=160)
sk.variants([prendre(sac), prendre(cahiers), prendre(ballon)]); sk.render(frames=range(1, 4)); sk.done('cartable')

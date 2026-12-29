# Haie taillee, 3 images : milieu (se raccorde en x tous les 150 px), bout gauche, bout droit.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "_planche_v3_vegetation"))
from commun import *
import bpy
neuf(150); P0 = 150; Y, HT = 11, 40; R, U, d, _ = sk._axes('decor')
def surface(rnd):
    """points et normales d'un troncon : dessus plat bien eclaire, face avant, arete arrondie."""
    pts = []
    for _ in range(2600):
        x = rnd.uniform(-75, 75); s = rnd.random()
        if s < .42: pts.append((V((x, rnd.uniform(-Y, Y), HT)), V((0, -1, 1))))
        else: z = rnd.uniform(1, HT); k = max(0, (z - HT + 7) / 7); pts.append((V((x, -Y + k * k * 2, z)), V((.12, -1, .12 + k * .9)) if z > 7 else V((0, -1, -.5))))
    return pts
def troncon(nom, x0, x1, bout=0):
    """garde les feuilles du motif entre x0 et x1 ; bout = -1 / 1 : ferme l'extremite."""
    p = dk.Pile(['buis']); rnd = random.Random(11); L = []
    for q, n in surface(rnd):
        b = dk.loop_noise(q.x + 75, q.y * .7 + q.z, P0, P0, 15, 3) * .42; L.append((q, V((n.x + b, n.y, n.z + b * .8)).normalized(), 6.5 * rnd.uniform(.8, 1.2), rnd.random() * 6.28, rnd.random()))
    for q, e, h, a, r in L:
        for k in (-1, 0, 1):
            c = q + V((k * P0, 0, 0))
            if x0 <= c.x <= x1: feuille(p, c + d * r, e, h, (R, U), RONDE, a)
    o = [p.build(nom, 'haie'), sk.box(nom + '_c', ((x0 + x1) / 2, 0, HT / 2), (x1 - x0, 2 * Y - 2, HT - 1), 'buis', 'haie')]
    if bout:
        x = x0 if bout < 0 else x1; o += [touffes(nom + '_bout', [(x - bout * 1, 0, 22, 13, 12, 24)], 'buis', 'haie', touffe=12, leaf=6.5, mix=.7, seed=4), bpy.data.objects[nom + '_bout_noyau0'],
              touffes(nom + '_boule', [(x - bout * 2, -1, 45, 12, 11, 11)], 'buis', 'boule', touffe=11, leaf=6, mix=.65, seed=7), bpy.data.objects[nom + '_boule_noyau0']]
    return o
sk.variants([troncon('milieu', -84, 84), troncon('gauche', -46, 84, -1), troncon('droite', -84, 46, 1)])
sk.render(frames=range(1, 4), edges='EW'); sk.done('haie')

# Chasseur d'elite : manteau pourpre, plume rouge, epaulettes et ourlet d'or, grande arbalete doree.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'commun_ennemis'))
from humain import *

def equip(c, h, p):
    ph = p['ph']; b = 2.4 * sin(ph - .2)
    # plume : une longue lame souple, en retard sur le chapeau
    P = [(-7, 1), (-12, 6), (-18, 9.4 + b * .5)]; G = ('plume', 42)
    bombe(h, G, 'red', [(-6, 0), (-9, 7), (-14, 11 + b * .3), (-20, 12 + b * .6), (-25, 8.6 + b), (-20, 7.4 + b * .6), (-15, 4 + b * .3), (-9, -.6)], 0, 4); membre(h, G, 'gold_l', [(x, z, 5) for x, z in P[:3]], [.9, .8, .5], 4, 6)
    plaque(h, ('chapeau', 40), 'gold_l', [(3.6, 8.6), (5.2, 11), (6.8, 8.6), (9, 7.4), (6.8, 6.2), (5.2, 3.6), (3.6, 6.2), (1.4, 7.4)], 12)         # croix pointue
    # epaulettes : un dome d'or cercle de bronze et une pointe relevee
    for x, s, n, z in ((-10.5, -1, 36, 13.6), (11, 1, 33, 13)):
        q = R(x, z, 0, 1, c); G = ('epaule%d' % (s > 0), n)
        membre(q, G, OR, [(s * 2, 0, 0), (s * 6, 2.6, 0), (s * 9.6, 8, 0)], [3.4, 2.6, .3], 5, 10, .8)
        bille(q, G, OR, 0, -.8, 2, (6, 5, 5)); membre(q, G, 'bronze', [(-5.6, -3, 5), (0, -4.6, 7.6), (5.6, -3, 5)], [.8, 1, .8], 4, 6); plaque(q, G, 'red', [(-1.4, .4), (.2, 2.2), (1.8, .4), (.2, -1.6)], 9)
OR = [[(-1, 'bronze'), (.05, 'gold'), (.8, 'gold_l')]]
def E(f, dz):
    def g(i, t):
        d = f(i, t); rec = 3 if d.get('deux') else 0; d['b'] = (d['b'][0] - rec * .3, d['b'][1] + dz, d['b'][2]); a = d['arb']; d['arb'] = (a[0] - rec, a[1] + dz, a[2], a[3] * (1.04 if rec else 1.06)); d['larg'] = 1.25
        if 'pieu' in d: q = d['pieu']; d['pieu'] = (q[0] - 1, q[1] + dz, q[2])
        personnage(d, True, equip)
    return g
ECH[0] = .94; PIED_X[:] = [x / .94 for x in PIED_X]        # toujours 4 px par image au sol
debut(84)
anim('marche', 8, E(marche, 1)); anim('attente', 4, E(attente, 1), 180); anim('attaque', 4, E(attaque, 1), 90)
fin('chasseur_elite')

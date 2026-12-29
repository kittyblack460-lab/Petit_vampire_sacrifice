# Hipster : bonnet a revers, longue echarpe qui flotte, tresse sur l epaule, appareil photo. Demarche tranquille.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "commun_filles"))
from fille import *
debut(cheveux='9a3412', robe='b45309', accent=dict(base='9f1239', teintes=['42082A', '6A0D30', '8A1036', 'B51A46', 'E8627E']), peau='d89a67', iris='7A3E12', jean='4560A8', laine=dict(base='E2A33C', sombre='6A1A2A'))
def dessin(P):
    b = P.bob; w = P.sin(1, 1.2); w2 = P.sin(2, 2.2); tr = 1 if P.marche else 0
    jambes(P, 'jean', 'cuir', 'botte', haut=4, leve=3, epais=2.5)
    cou(P)
    tissu('jupe', [(0, 20 + b, 6, 5), (0, 16 + b, 7, 5.8), (-.3 - w * .3, 9.4 + b, 8.4, 6.8)], ['d', 'blanc'], lambda a, t, x, z: 1 if abs(a) < .42 else 0, plis=6, ampl=.6)
    buste(P, ['d', 'blanc'], lambda a, t, x, z: 1 if abs(a) < .4 else 0, r=(5.2, 6, 6, 6.4), bas=17)
    X, Z = P.tx, P.tz
    tige('cheveux_dos', [(X - 5, 5, Z + 14), (X - 8, 6, Z + 5), (X - 8 - w * .5, 6, Z - 3), (X - 9.6 - w, 6, Z - 9)], [5, 5.6, 4.6, .8], 'h', bumps=.6)
    # pan d'echarpe qui flotte derriere
    e = [(-3, -3, 30 + b), (-8.5 - tr, 0, 27 + b), (-12 - tr * 3.4 - w * .4, 2, 20 + b + tr * 3 + w * .3), (-13 - tr * 7 - w2 * .5, 2, 10.6 + b + tr * 5.6 + w2 * .6)]
    q0, q1 = V(e[2]), V(e[3]); u = (q1 - q0).normalized(); n = V((-u.z, 0, u.x)); tige('echarpe', e[:2] + [q0], [2.4, 2.9, 3.2], 'a'); L = (q1 - q0).length
    def pan(a, c, y, mat, l=3.6): plat('echarpe', [(p.x, p.z) for p in (q0 + u * a - n * l, q0 + u * c - n * l, q0 + u * c + n * l, q0 + u * a + n * l)], y, mat)
    pan(-1.5, L, -1.5, 'a'); pan(L - 6.4, L - 4.4, -2, 'blanc'); pan(L - 3, L - 1.4, -2, 'blanc')
    for d in (-2.6, 0, 2.6): tige('echarpe', [q1 + n * d - u, q1 + n * d + u * 2.6], 1.05, 'a', sub=1)
    tete(P, 'vif', 'coin', 'droit')
    cheveux(P, 'hip', [(-5.8, -9), (-6.2, 7), (-6, 12), (-3, 15), (1, 14), (4, 16), (7, 14), (10, 15.4), (11.2, 12), (11.4, 6), (11.4, -9)], raies=6)
    meche(P, [(11, -6, 14), (12.4, -7, 7), (11.6 - w * .3, -7, 0), (12.6 - w * .5, -7, -4)], [1.5, 1.9, 1.6, .5])
    # bonnet
    boule('bonnet', (X, 1, Z + 20), (12.4, 11, 6.6), 'laine', 2.4, seg=48); tige('bonnet2', [(X - 12, -4, Z + 16.6), (X - 6, -11, Z + 16.8), (X + 3, -12.4, Z + 17.4), (X + 10, -9, Z + 17.4), (X + 13, -3, Z + 17)], 2.4, 'laine', sub=5); 
    for k in range(9): motif('bonnet2', ['R', 'R', 'R'], X - 10 + k * 3 - (k > 4), Z + 18, -17, {'R': 'laine2'})
    pompon('bonnet3', (X - 4 - w * .4, Z + 25.6), 3.5, ['a', 'a_l', 'a'], y=-2, n=26)
    # echarpe enroulee
    tissu('col', [(1.4, 33.4 + b, 6, 5), (1.2, 31 + b, 7.6, 6.4), (.8, 27.4 + b, 7, 6)], ['a', 'a_l'], lambda a, t, x, z: 1 if .3 < a < .75 and t > .2 else 0, creux=1.8, plis=5, ampl=.5)
    # tresse
    for k in range(5): boule('tresse', (-6.6 + (k % 2) * 1.4 - w * .12 * k, -12, 32 + b - k * 3), (2.6 - k * .15, 2, 2.1), 'h', 2.2, (0, .5 if k % 2 else -.5, 0))
    tige('tresse', [(-6 - w * .6, -12, 18.6 + b), (-6.2 - w * .7, -12, 15.4 + b)], [1.3, 1.7], 'h', sub=1); tige('tresse2', [(-6 - w * .6, -13, 19.4 + b), (-6 - w * .6, -13, 18.4 + b)], 1.7, 'a_l', sub=1)
    # appareil photo
    g = P.geste if not P.charme else 0; z = 21.4 + b + g * 8; x = 9 + g * 1.4
    tige('sangle', [(-1, -8.4, 28 + b), (x - 5, -12, z + 2)], .75, 'cuir', sub=2); tige('sangle', [(6.6, -8, 28 + b), (x + 4.6, -12, z + 2)], .75, 'cuir', sub=2)
    bloc('photo', (x, -14, z), (12, 3, 7.4), 'argent'); bloc('photo', (x, -14.2, z - 1), (12, 3.2, 4), 'noir'); bloc('photo', (x - 1, -14, z + 4.4), (4.6, 3, 2), 'argent'); boule('photo2', (x + .6, -17, z - .4), (3.4, 2, 3.4), 'noir'); boule('photo2', (x + .6, -19, z - .4), (2, 1, 2), 'verre_p'); motif('photo2', ['E'], round(x), round(z) + 1, -22, {'E': 'eclat'})
    if g == 1: motif('eclair', ['....##....', '....##....', '...####...', '##########', '##########', '...####...', '....##....', '....##....'], round(x) + 6, round(z) + 8, -25, {'#': 'eclat'})
    bras(P, 'p', (x - 6.4, z - b - 1.6), 'd', y=-17, r=(2.9, 2.7, 2.4), revers='blanc', sens=1); bras(P, 'l', (x + 5.6, z - b - 2), 'd', y=-8, r=(2.8, 2.6, 2.3), revers='blanc', sens=1, grp='bras_c')
import fille; fille.rampe('a_l', 'E8A0A8'); fille.rampe('verre_p', '5FB4E8')
finir('fille_hipster', dessin, menton=29, prio={'echarpe': 6.5, 'bonnet': 13, 'bonnet2': 14, 'bonnet3': 15, 'col': 11.5, 'tresse': 13.2, 'tresse2': 13.4, 'sangle': 12, 'photo': 14.4, 'photo2': 14.6, 'bras_p': 15, 'bras_c': 11.8, 'eclair': 18}, bob='calme', coeur=((-30, 41), (20, 45)))

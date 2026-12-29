# Capitaine pom-pom : enorme noeud, queue de cheval haute, deux gros pompons dores. Elle marche en rebondissant.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'commun_filles'))
from fille import *
debut(cheveux=dict(base='facc15', sombre='6A1C10'), robe='be123c', accent=dict(base='fbbf24', sombre='7A200C'), peau='fed7aa', iris='2F7DE0')

def dessin(P):
    b = P.bob; w = P.sin(1.0, 1.6); w2 = P.sin(2.0, 2.4)
    jambes(P, 'blanc', 'd', 'basket', semelle='blanc', leve=4)
    ray = lambda a, t, x, z: 1 if t > .86 or .62 < t < .74 else 0
    tissu('jupe', [(0, 19 + b, 5, 4.4), (0, 16 + b, 7.2, 6), (-.3 - w * .2, 9 + b, 10.2, 8)], ['d', 'a'], ray, plis=12, ampl=1.1, pointu=True, creux=1)
    cou(P)
    def maillot(a, t, x, z):                                      # manches longues, chevron dore, col blanc
        c = 24.6 + b + abs(a) * 3.4
        return 1 if c < z < c + 1.9 or t > .93 else 2 if z > c + 4.2 else 0
    buste(P, ['d', 'a', 'blanc'], maillot, bas=17)
    X, Z = tete(P, 'vif', 'rire', 'fier', oreille=True)
    for k, (dx, r) in enumerate(((0, 4.4), (-3.6, 3.4))):         # queue de cheval haute
        tige('cheveux_dos', [(X - 6, 6, Z + 20), (X - 12 + dx * .5, 7, Z + 20), (X - 16 + dx - w * .4, 7, Z + 12 + w * .4), (X - 15.5 + dx - w, 7, Z + 2), (X - 18 + dx * .6 - w2, 7, Z - 7 + k * 3)], [3, r + .8, r + .6, r, .7], 'h', bumps=.5, ridges=(3, 5))
    cheveux(P, 'cheer', [(-5, -9), (-5.4, 7), (-5.8, 12), (-3, 15.5), (1, 18), (3, 17), (6, 18.2), (10, 15), (11.4, 11), (12, 6), (12, -9)], [[(-14, -3), (-14, 7), (-8, 6), (-6, 9), (-4, 6), (-4, -3)]], raies=7, raie=(-9, 22))
    meche(P, [(11, -6, 15), (12, -7, 10), (11.8 - w * .3, -7, 5)], [1.4, 1.4, .5])
    for sx, rr in ((-1, 1), (1, .9)):                             # grand noeud : deux boucles relevees, deux pans
        c = V((X - 3, -1, Z + 22.8)); q = c + V((sx * 9.4 * rr, 0, 2.2 + .2 * w)); tige('noeud', [c, c + V((sx * 4.4, 0, 1.6)), q], [1.5, 2.9 * rr, 3.5 * rr], 'd'); tige('noeud', [c + V((sx * 4, -4, 1.6)), q + V((-sx * .6, -4, 0))], [.8, 1.8], 'a', sub=2)
        tige('noeud', [c, c + V((sx * 3.4 - w * .3, 0, -5))], [1.4, 2], 'd', sub=2)
    boule('noeud2', (X - 3, -6, Z + 22.6), (2.3, 2, 2.5), 'a', 2.6)
    if P.marche: u = P.balance(.4); hp, hl = (-9.5 + u * 2.5, 19 + abs(u) * 2 + u * 1.5), (11.5 + u * 2, 21.5 - u * 2.5)
    else: hp, hl = (-9, 18.5 + P.geste * 1.5), (11.5, 20 + P.geste * 9)
    if P.charme: hp, hl = ((-8.5, 19 + P.sin(0, .7)), (10, 22.5 + P.sin(.8, .7)))
    m = bras(P, 'p', hp, 'd', revers='a'); pompon('pompon_p', (m.x - .8, m.z - .6), 6, ['a', 'a_f', 'a', 'blanc', 'a_f'], P.a * 2.1, y=-13)
    m = bras(P, 'l', hl, 'd', revers='a', sens=1); pompon('pompon_l', (m.x + 1.4, m.z + .4), 5.6, ['a', 'a_f', 'a', 'blanc', 'a_f'], 1 + P.a * 2.1, y=0)
finir('fille_cheer', dessin, menton=29, prio={'noeud': 13, 'noeud2': 14, 'pompon_p': 16, 'pompon_l': 9}, bob='saute', coeur=((18, 31), (17, 46)))

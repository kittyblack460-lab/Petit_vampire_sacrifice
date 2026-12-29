# Corbeau, profil vers la droite. 0-3 pose (repos, picore, regarde en l'air, s'ebroue), 4-5 decollage, 6-9 boucle de vol. Pied a 7 px du bas.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_effets'))
from commun import *
sk.new(px=60, palette='decor'); im = []
P = [[(-1, 'hair_d'), (-.30, 'hair'), (.30, 'hair_m'), (.78, 'hair_l')]]; A = [[(-1, 'hair_d'), (.05, 'hair'), (.55, 'hair_m')]]
AILE = [(4.0, 0), (6.2, 6), (5.6, 12), (2.6, 20), (1.2, 16.4), (-.8, 21.6), (-1.8, 16.6), (-4.4, 20.4), (-4.6, 14.6), (-7.6, 17), (-6.6, 10.6), (-9.6, 11), (-7.6, 5), (-6.5, 0)]
def aile(cote, ang, grand, pos, rot_y=0):
    """cote -1 = proche. ang : 90 dressee, 0 a plat, negatif vers le bas."""
    p = dk.Pile([P[0], 'hair_l']); a = math.radians(ang); c = (-1, 5)
    v = lambda q: (q[0] * grand, cote * q[1] * grand * math.cos(a), q[1] * grand * math.sin(a))
    for i in range(len(AILE)): p.face([v(c), v(AILE[i]), v(AILE[(i + 1) % len(AILE)])], 1 if i in (0, 1, 2) else 0)
    o = p.build('aile', 'aile' + str(cote)); o.location = pos; o.rotation_euler.y = rot_y; return o
def corbeau(corps=(0, 9.5), pente=-24, tete=(8.2, 15.2), bec=0, pattes=True, ailes=None, repli=0, bec_ouvert=0):
    x, h = corps; r = math.radians(-pente) * -1
    o = [sk.ball('corps', (x, 0, h), (8.8, 4.8, 5.2), P, 'corps', rot=(0, math.radians(pente), 0)), sk.ball('cou', (x + (tete[0] - x) * .6, 0, h + (tete[1] - h) * .6), (4.4, 3.6, 4.0), P, 'corps'),
         sk.ball('tete', (tete[0], 0, tete[1]), (3.9, 3.5, 3.6), P, 'corps')]
    b = math.radians(bec); bx, bz = tete[0] + 5.0 * math.cos(b), tete[1] + 5.0 * math.sin(b) - .3
    for d, m in (((0, 'fer3'),) if not bec_ouvert else ((.28, 'fer3'), (-.28, 'fer2'))):
        o.append(sk.tube('bec', (bx, 0, bz), 1.7, .25, 6, m, 'bec', rot=(0, math.pi / 2 - b - d, 0)))
    o.append(sk.ball('oeil', (tete[0] + 1.4, -3.2, tete[1] + .8), 1.15, 'red_l', 'corps'))
    q = math.radians(pente); cx, cz = x - 8.0 * math.cos(q), h + 8.0 * math.sin(q)          # queue
    o.append(dk.plate('queue', [(2, 2.0), (-8.5, .6), (-9.5, -1.0), (-8.4, -2.2), (2, -2.4)], 3, 'hair', 'corps', loc=(cx, .6, cz), rot=(0, q * .75, 0)))
    if pattes:
        for i, px in enumerate((-.8, 2.2)): o += [sk.box('patte', (x + px, -1 + i * 2, 2.6), (1.3, 1.3, 5.4), 'fer3', 'pattes'), sk.box('doigts', (x + px + .9, -1 + i * 2, .5), (4.2, 1.6, 1.0), 'fer3', 'pattes')]
    if ailes is None:                                                                    # ailes repliees
        pts = [(4.6, 2.8), (1, 4.2), (-6, 2.4), (-12.6, -2.2), (-9.4, -2.6), (-7.0, -3.4), (-3.2, -3.4), (1.4, -2.8), (4.4, -.4)]
        o.append(dk.plate('aile_pliee', [(u, w + repli * (.25 * abs(u))) for u, w in pts], 2.4, A, 'aile', loc=(x - .4, -4.6, h + .6 + repli), rot=(0, q, 0), bevel=.6))
        o.append(dk.plate('reflet', [(3.6, 2.0), (.8, 3.2), (-3.4, 2.4), (.2, 1.8)], .6, 'hair_l', 'aile', loc=(x - .4, -6.2, h + .8 + repli), rot=(0, q, 0)))
    else:
        a, g = ailes; o += [aile(1, a, g * .92, (x + 1.5, 1.5, h + 2.6)), aile(-1, a, g, (x + .5, -2.0, h + 2.6))]
    return o
im = [corbeau(), corbeau((0, 9.0), 8, (9.4, 8.2), -48), corbeau((0, 9.8), -30, (7.4, 16.6), 24, bec_ouvert=1), corbeau((0, 9.6), -20, (7.6, 14.6), -6, repli=1.6),
      corbeau((0, 8.0), -14, (8.6, 12.2), 4, ailes=(58, .92)), corbeau((0, 13.5), -38, (7.2, 20.4), 12, ailes=(82, 1.12)),
      corbeau((0, 15), -14, (8.8, 18.6), 2, False, (34, 1.12)), corbeau((0, 16.5), -10, (9.0, 19.4), 0, False, (-26, 1.10)), corbeau((0, 17), -8, (9.0, 19.8), 0, False, (-58, 1.0)), corbeau((0, 15.6), -12, (8.9, 19.0), 2, False, (72, 1.12))]
bande(im, 'corbeau', soft=None, vue='decor', ms=[260, 220, 260, 200, 80, 80, 80, 80, 80, 80], min_island=4)

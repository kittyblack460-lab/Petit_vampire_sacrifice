# Ange de pierre : grandes ailes levees, tete penchee, mains sur le pommeau d'une epee, socle avec un rubis, un peu de lierre.
import math, os, sys; sys.path.insert(0, os.environ['SPRITEKIT'])
import spritekit as sk, decorkit as dk
if os.environ.get('INCL'): sk.VIEWS['decor'] = (-90, float(os.environ['INCL']))
sk.new(px=144, palette='decor')
# socle
sk.box('marche', (0, 0, 2.5), (46, 26, 5), 'pierre'); sk.box('de', (0, 0, 15), (34, 19, 21), 'pierre'); sk.box('tablette', (0, 0, 27.5), (41, 24, 5), 'pierre')
dk.plate('cadre', dk.arch(20, 17, 9, z=6.5), 2, 'pierre0', 'cadre', loc=(0, -9.8, 0)); dk.facet(sk.ball('rubis', (0, -11.5, 13.5), (4, 1.6, 5), 'red', 'rubis', seg=8))
# robe : tube a plis, evase en bas ; le buste et les bras sont du meme groupe, seul l'eclairage les separe
dk.limb('robe', [(0, -1, 29), (0, -1, 36), (0, 0, 50), (0, 1, 60), (0, 1, 70), (0, 1, 79)], [13, 11.5, 9, 7.5, 8.5, 5.5], 'statue', 'robe', seg=96, bumps=1.3, ridges=(9, 7), twist=.03, seed=.8)
for s in (-1, 1):
    sk.ball(f'epaule{s}', (s * 7.5, 0, 76), (5, 4.6, 4.4), 'statue', 'robe')
    dk.limb(f'bras{s}', [(s * 9, 0, 76), (s * 12.5, -4, 67), (s * 8, -9, 61), (s * 1.5, -11.5, 62.5)], [4, 4.4, 3.4, 2.6], 'statue', 'robe', seg=12)
    dk.limb(f'manche{s}', [(s * 12, -4, 67), (s * 12.5, -5, 58), (s * 11.5, -6, 52)], [4, 3, .8], 'statue', 'robe', seg=10)
# epee, pointe en bas
sk.box('lame', (0, -13, 44), (4.4, 1.6, 30), 'statue5', 'epee'); sk.box('garde', (0, -13.6, 59), (16, 2.6, 3), 'statue', 'garde'); sk.ball('pommeau', (0, -13.6, 67), 2.8, 'statue', 'garde')
# tete : visage clair et uni, yeux clos, sans bouche (illisible a cette taille), cheveux plus sombres qui s'arretent aux epaules
tete = sk.empty('tete', (0, -3, 83)); clair = [(-1, 'statue2'), (-.25, 'statue3'), (.05, 'statue4')]
sk.ball('chevelure', (0, 2, 11), (12, 10, 11.5), 'statue_ombre', 'cheveux', tete); sk.ball('visage', (0, -3.6, 7.6), (8.6, 7, 9.2), [clair], 'visage', tete)
for s in (-1, 1):
    dk.limb(f'meche{s}', [(0, -9.5, 19), (s * 6, -9.5, 17), (s * 10, -6, 10), (s * 11, -4, 2), (s * 12.5, -4, -3)], [1.6, 2.8, 3.2, 3, 1.6], 'statue_ombre', 'cheveux', tete, seg=10)
    sk.box(f'oeil{s}', (s * 3.6, -12, 6.6), (3.8, 1.6, 1.5), 'statue1', 'visage', tete, rot=(0, s * .3, 0))
# ailes : deux rangs de plumes en eventail sur un os courbe
def plume(nom, x, z, ang, lon, lar, y, mat, grp):
    c, s = math.cos(ang), math.sin(ang); p = [(x + u * lon * c - v * lar * s, z + u * lon * s + v * lar * c) for u, v in ((0, -.4), (.4, -.5), (.78, -.44), (.93, -.24), (1, 0), (.93, .24), (.78, .44), (.4, .5), (0, .4))]
    dk.plate(nom, p, 2.4, mat, grp, loc=(0, y, 0), bevel=1)
for s in (-1, 1):
    os_ = lambda t: (5 + 29 * math.sin(t * 1.45), 74 + 30 * t ** 1.1)      # de l'epaule (0) au poignet (1)
    for rang, (n, l0, l1, lar, y, a0, a1, mat) in enumerate(((10, 26, 23, 9.5, 9, 74, -80, 'statue_ombre'), (7, 16, 15, 9.5, 7, 55, -78, 'statue'))):
        for i in range(n):
            t = i / (n - 1); x, z = os_(1 - max(0, t * 1.2 - .2) * .85); a = math.radians(a0 + (a1 - a0) * t ** .85); a = a if s > 0 else math.pi - a
            plume(f'plume{s}_{rang}_{i}', s * x, z, a, l0 + (l1 - l0) * t + 7 * math.sin(math.pi * t) * (1 - rang * .6), lar, y - i * .25, mat, f'plume{s}_{rang}_{i % 3}')
    dk.limb(f'os{s}', [(s * os_(t)[0], 4.5, os_(t)[1]) for t in (0, .3, .6, .85, 1.02)], [3, 3.6, 4, 4.2, 2.4], 'statue', f'os{s}', seg=12)
# lierre au pied
dk.foliage('lierre', [(-20, -11, 3, 5, 3, 3.5), (-16, -11, 9, 4, 3, 4.5), (-18, -10, 16, 3, 2, 4), (20, -12, 2.5, 4, 3, 3)], 'feuille', leaf=5, cover=2, jitter=.25, seed=5)
sk.render(); sk.done('statue_ange')

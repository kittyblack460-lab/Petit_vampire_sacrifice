# Urnes de pierre : 1 voilee d'un drap, 2 fleurie de roses et de lierre.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), '_planche_v3_savoir'))
from savoir import *
sk.new(px=84, palette='decor')
def socle(n, h):
    sk.box(n + '0', (0, 0, 2.5), (29, 22, 5), 'pierre', n + '0'); sk.box(n + '1', (0, 0, 5 + h / 2), (20, 16, h), CLAIRE, n + '1'); sk.box(n + '2', (0, 0, 6.5 + h), (26, 20, 4), CLAIRE, n + '2'); return 8.5 + h
def urne(n, z, couvercle):
    sk.lathe(n, [(7.5, 0), (7.5, 2), (3.4, 4), (3.4, 6), (8, 9), (13, 15), (14, 21), (11.6, 26), (9, 28), (9, 30), (12.4, 31), (12.4, 33.4)] + ([(10, 35), (6, 39), (2.4, 41), (2.4, 42)] if couvercle else [(9, 33.4), (9, 30)]), CLAIRE, n, loc=(0, 0, z), rings=1)
    for s in (-1, 1): dk.limb(f'{n}a{s}', [(s * 12, 0, z + 25), (s * 18.4, 0, z + 26), (s * 18, 0, z + 18), (s * 12.6, 0, z + 14.6)], [1.9, 2, 1.9, 1.7], CLAIRE, n + 'a', seg=10)
def voilee():
    z = socle('a', 13); dk.plate('a_x', CROIX(0, 11.5, .72), 2, 'statue1', 'a_x', loc=(0, -8.6, 0)); urne('au', z, True); sk.ball('a_f', (0, 0, z + 43.6), (2.8, 2.8, 3), 'gold', 'a_f', seg=14)
    dk.limb('a_d', [(-10, -5, z + 34), (-2, -12, z + 31), (6, -14, z + 22), (10, -13, z + 10), (8, -12.6, z - 2)], [3, 4.6, 5, 5, 3.4], VIO, 'a_d', seg=36, bumps=1.1, ridges=(5, 3)); brins('ab', [(17, -10, .9)], seed=2)
def fleurie():
    z = socle('b', 11); dk.facet(sk.ball('b_r', (0, -9, 10.6), (3.4, 1.6, 4), 'red', 'b_r', seg=8)); urne('bu', z, False)
    dk.foliage('b_f', [(-3, 0, z + 39, 9, 8, 8), (8, 1, z + 37, 7, 7, 6.5), (-13, -3, z + 33, 6, 6, 5.4), (14, -3, z + 30, 4.6, 5, 6)], 'feuille', leaf=6, cover=2, jitter=.2, seed=4)
    for i, (x, zz, m) in enumerate(((-10, 35.6, 'sakura'), (0, 41, 'sakura'), (9.6, 37, 'rosepale'), (0, 31.6, 'rosepale'))): sk.ball(f'b_ro{i}', (x, -11, z + zz), (4.4, 3, 4.2), m, f'b_ro{i}', seg=16); sk.ball(f'b_rc{i}', (x - .4, -13.8, z + zz + .3), (2, 1.4, 1.8), 'rosepale2' if m == 'rosepale' else 'sakura1', f'b_ro{i}', seg=10)
    lierre('b_l', [[(8, z + 32), (12, z + 22), (10, z + 10)]], -14.4, seed=3, ampleur=3.6, taille=5, densite=1); mousse('b_m', [(-13, -8, 3, 5, 3, 3.6)], 5); brins('bb', [(15, -11, .9)], seed=7)
VIO = rampe('hair_m', 'hair_l', 'moon', 'shade2', 'shade'); S = []
for f in (voilee, fleurie): a = noms(); f(); S.append(objs_apres(a))
visibles(S); sk.render(frames=(1, 2)); sk.done('urne')

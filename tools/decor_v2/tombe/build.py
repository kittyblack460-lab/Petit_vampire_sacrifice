# Cinq steles : ogive au rosier, croix pointue, dalle penchee au croissant, stele cassee, petite double.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), '_planche_v3_savoir'))
from savoir import *
sk.new(px=84, palette='decor')
def ogive():
    sk.box('a_base', (0, 0, 3), (40, 18, 6), 'pierre', 'a_base'); dk.plate('a', dk.arch(32, 47, 26, z=6), 10, CLAIRE, 'a', bevel=1.6); dk.plate('a_creux', dk.arch(23, 35, 20, z=11), 1.4, 'statue2', 'a_c', loc=(0, -5.2, 0))
    dk.plate('a_croix', CROIX(0, 32, 1.15), 2, 'statue4', 'a_x', loc=(0, -6.4, 0)); [sk.box(f'a_l{i}', (0, -6, 17.5 - 4 * i), (15 - 5 * i, 1.4, 2), 'statue1', 'a_c') for i in range(2)]
    mousse('a_m', [(-15, -7, 7.5, 5, 3, 3.4), (-12, -7, 12, 3, 2, 3)], 3); brins('a_b', [(16, -11, 1), (-19, -10, .8)], seed=2)
def croix():
    sk.box('b_m', (0, 0, 3), (36, 20, 6), 'pierre', 'b_m'); sk.box('b_s', (0, 0, 9), (24, 14, 8), CLAIRE, 'b_s'); p = [(-5, 12), (5, 12), (3.6, 36), (12, 35), (14, 32.4), (20, 39), (14, 45.6), (12, 43), (3.6, 42), (4, 52), (6.4, 54), (0, 63), (-6.4, 54), (-4, 52), (-3.6, 42), (-12, 43), (-14, 45.6), (-20, 39), (-14, 32.4), (-12, 35), (-3.6, 36)]
    dk.plate('b', p, 7, CLAIRE, 'b', bevel=1.4); dk.facet(sk.ball('b_r', (0, -4, 39), (3, 1.6, 3.6), 'red', 'b_r', seg=8))
    lierre('b_l', [[(-13, 0), (-9, 8), (-4, 15), (1, 22)]], lambda a, b: -10 if b < 6 else -7.4 if b < 13 else -4, seed=4, ampleur=3.4, taille=5, densite=1.3); brins('b_b', [(18, -11, .9)], seed=5)
def penchee():
    t = lambda q: tourne(q, .2, (0, 4)); dk.plate('c', t(cintre(31, 45, z=-3)), 10, CLAIRE, 'c', bevel=1.6, loc=(1, 0, 0)); dk.plate('c_c', t(cintre(23, 35, z=3)), 1.4, 'statue2', 'c_c', loc=(1, -5.2, 0)); dk.plate('c_l', t(lune(-1, 25, 7, tourne=.5)), 2, 'statue4', 'c_l', loc=(1, -6.4, 0)); dk.plate('c_t', t([(-7, 10), (6, 10), (6, 12.2), (-7, 12.2)]), 1.4, 'statue1', 'c_c', loc=(1, -6, 0))
    sk.ball('c_terre', (2, -5, 0), (24, 11, 5), 'terre', 'c_terre'); mousse('c_m', [(13, -6, 11, 3.4, 3, 6), (12, -7, 5, 5, 3, 3.4)], 7); brins('c_b', [(-17, -11, 1.1), (4, -15, .8), (22, -8, .8)], seed=8)
def cassee():
    sk.box('d_base', (-3, 0, 3), (38, 18, 6), 'pierre', 'd_base'); dk.plate('d', [(-17, 6), (11, 6), (11, 19), (7, 23), (4, 21), (-1, 28), (-5, 26), (-9, 34), (-13, 32), (-17, 37)], 10, CLAIRE, 'd', bevel=1.4); [sk.box(f'd_l{i}', (-4 - 2 * i, -5.4, 16 - 4.4 * i), (18 - 4 * i, 1.4, 2.2), 'statue1', 'd_t') for i in range(2)]
    q = [(-15, 0), (-9, -3), (-4, 3), (2, 0), (6, 6), (14, 5), (14, 9), (9, 18), (0, 25), (-9, 18), (-15, 8)]; o = dk.plate('d2', tourne([(a, b) for a, b in q], -1.02, (0, 8)), 9, CLAIRE, 'd2', bevel=1.4, loc=(20, -7, 2), rot=(-.25, 0, 0)); dk.plate('d2x', tourne(CROIX(-.5, 12, .75), -1.02, (0, 8)), 2, 'statue1', 'd2x', loc=(20, -12, 2), rot=(-.25, 0, 0))
    dk.facet(sk.ball('d_p', (-19, -12, 2), (4.4, 4, 3), CLAIRE, 'd_p', seg=8)); mousse('d_m', [(-14, -6, 9, 4, 3, 5)], 9); brins('d_b', [(3, -13, 1), (-27, -7, .8)], seed=11)
def double():
    sk.box('e_base', (0, 0, 2.5), (48, 17, 5), 'pierre', 'e_base')
    for s in (-1, 1): h = 29 if s < 0 else 34; dk.plate(f'e{s}', dk.arch(21, h, h - 13, x=s * 10.6, z=5), 9, CLAIRE, f'e{s}', bevel=1.4); dk.plate(f'e_c{s}', dk.arch(13.4, h - 9, h - 17, x=s * 10.6, z=9), 1.4, 'statue2', f'e_c{s}', loc=(0, -4.8, 0)); sk.box(f'e_t{s}', (s * 10.6, -5.6, 14), (7, 1.4, 2.2), 'statue1', f'e_c{s}')
    for s in (-1, 1): dk.plate(f'e_x{s}', CROIX(s * 10.6, 24.5 if s > 0 else 21.5, .62), 2, 'statue4', f'e_x{s}', loc=(0, -5.8, 0))

    [sk.ball(f'e_r{i}', (x, -15, z), (3.2, 2.4, 3), m, f'e_r{i}', seg=14) for i, (x, z, m) in enumerate(((-5, 6.6, 'sakura'), (5, 6.6, 'sakura'), (0, 10, 'rosepale')))]; mousse('e_f', [(0, -9.6, 3, 8, 3, 3.6)], 4); mousse('e_m', [(20, -5, 6.5, 5, 3, 3), (-19, -4, 33 - 28, 3.4, 3, 3)], 13); brins('e_b', [(-25, -8, .9)], seed=14)
S = []
for f in (ogive, croix, penchee, cassee, double): a = noms(); f(); S.append(objs_apres(a))
visibles(S); sk.render(frames=range(1, 6)); sk.done('tombe')

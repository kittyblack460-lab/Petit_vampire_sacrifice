# Crypte : petit mausolee gothique, porche a gable et grille de fer, toit d'ardoise, deux lanternes a flamme de lune.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), '_planche_v3_savoir'))
from savoir import *
sk.new(px=192, palette='decor')
MU = (MUR_C, MUR_P, MUR_C); TA = rampe('ardoise0', 'ardoise1', 'ardoise2', 'ardoise3', 'ardoise4'); TB = rampe('ardoise0', 'ardoise1', 'ardoise2', 'hair_l', 'moon'); F = 'pierre1'; YA = 26
sk.box('dalle', (0, YA - 6, 2.5), (162, 28, 5), 'pierre', 'dalle')
mur('mur', -66, 66, 5, 72, YA, MU, bw=24, bh=11, fond=F, clair=.2, droite=.12); corniche('plinthe', -68, 68, YA, 5, 7, 6, CLAIRE, dents=False); corniche('corn', -70, 70, YA, 68, 8, 9, CLAIRE, pas=10)
toit('toit', -72, 72, YA - 9, 76, 52, 46, (TA, TA, TB), tw=13, th=9, droite=.2, clair=.2, coupe=(12, 12)); crete('crete', -58, 58, YA + 43, 123, 12, 14, 'fer')
for s in (-1, 1): contrefort(f'cf{s}', s * 70, YA + 2, 4, 15, 66, (MUR_C,), (13, 10, 7), CLAIRE, 32, 11, F)
# porche
YP = 6; marches('marche', 0, -8, YP, 64, 2, 4, CLAIRE, 8); mur('porche', -31, 31, 8, 84, YP, MU, bw=20, bh=11, fond=F, clair=.22, trous=[(-20, 0, 20, 55), (-10, 55, 10, 69)], epais=22); G = [(-37, 82), (37, 82), (0, 132)]
dk.plate('gable_f', G, 18, 'pierre2', 'gable', loc=(0, YP + 9, 0)); mur('gable', -36, 36, 82, 130, YP - .5, (MUR_C, MUR_P), bw=13, bh=7, grp='gable', dans=lambda x, z: abs(x) < (130 - z) * .74 - 2, clair=.25)
for s in (-1, 1):                                         # rampants et toits du porche
    q = [(0, 129), (s * 41, 74), (s * 41, 82), (0, 138)]; dk.plate(f'rampant{s}', q if s < 0 else q[::-1], 26, CLAIRE, f'rampant{s}', loc=(0, YP + 7, 0), bevel=1.6)
    for k in (.3, .6): sk.ball(f'crochet{s}{k}', (s * 41 * k, YP - 2, 137 - 55.5 * k + 2.4), (3, 3, 2.8), CLAIRE, f'rampant{s}', seg=12)
    sk.box(f'pil{s}', (s * 31, YP - 2, 43), (9, 9, 70), CLAIRE, f'pil{s}'); sk.box(f'pil_c{s}', (s * 31, YP - 2, 79), (13, 13, 5), CLAIRE, f'pil_c{s}'); sk.box(f'pil_b{s}', (s * 31, YP - 2, 11), (13, 13, 7), CLAIRE, f'pil_c{s}')
fleuron('croix', 0, YP - 2, 136, 1.15, CLAIRE); dk.plate('medaillon', cercle(0, 102, 10.5, 28), 4, CLAIRE, 'medaillon', loc=(0, YP - 3, 0), bevel=1); dk.plate('medaillon2', cercle(0, 102, 7.6, 28), 2, 'statue1', 'medaillon2', loc=(0, YP - 5.4, 0)); dk.plate('chauve', lune(0, 102, 5.6, tourne=.5), 2, 'statue5', 'chauve', loc=(0, YP - 6.6, 0))
# porte : arc a deux ressauts, fond bleu nuit, grille
dk.plate('arc1', dk.arch(48, 72, z=8), 12, CLAIRE, 'arc1', loc=(0, YP - 5, 0), bevel=1.8, holes=[dk.arch(37, 63, z=8)]); dk.plate('arc2', dk.arch(39, 65, z=8), 6, 'statue_ombre', 'arc2', loc=(0, YP - 4, 0), bevel=1, holes=[dk.arch(31, 58, z=8)])
dk.plate('nuit', dk.arch(36, 62, z=8), 1, 'saule1', 'nuit', loc=(0, YP - 1.4, 0)); dk.plate('nuit2', dk.arch(24, 46, z=8), 1, 'saule2', 'nuit', loc=(0, YP - 1.9, 0))
FE = [[-1, 'fer1'], [.1, 'fer3'], [.7, 'fer4']]
for x in (-12.4, -6.4, 6.4, 12.4): h = 50 if abs(x) < 8 else 40; sk.box(f'barreau{x}', (x, YP - 4, 8 + h / 2), (2, 2, h), FE, 'grille'); dk.plate(f'lance{x}', [(x - 2.6, 8 + h - 3), (x + 2.6, 8 + h - 3), (x, 8 + h + 4)], 2, FE, 'grille', loc=(0, YP - 4, 0))
for x in (0,): sk.box(f'battant{x}', (x, YP - 4, 36), (3, 2, 56), FE, 'grille')
for z in (12, 33): sk.box(f'trav{z}', (0, YP - 4.4, z), (32, 2.4, 2.6), FE, 'grille')
jante('heurt', 3, 1.6, 2, 'gold', 'heurt', loc=(3.4, YP - 6.4, 33), rot=(math.pi / 2, 0, 0), seg=24)
for s in (-1, 1): lanterne(f'lan{s}', s * 50, YA - 11, 36, 1.12, 11, 'fer', ('astral0', 'astral1', 'astral2', 'astral3'))
lierre('li', [[(-62, 6), (-60, 30), (-64, 52), (-60, 76)], [(-60, 30), (-46, 26)]], YA - 12, seed=3, ampleur=6); lierre('li2', [[(28, 8), (31, 30), (29, 50)]], YP - 7, seed=8, ampleur=4.4, densite=.8)
mousse('ma', [(-74, -2, 4, 9, 5, 5), (-60, 0, 3, 7, 5, 4)], 5); mousse('mb', [(70, -1, 4, 10, 5, 5)], 6); brins('b', [(46, -2, 1.1), (-42, -3, 1)], seed=9)
ACC['lueurs'] = [ecran((s * 50, YA - 18, 44)) for s in (-1, 1)]; json.dump(ACC, open(os.path.join(sk.OUT, 'accroches.json'), 'w')); print('LUEURS', ACC['lueurs'])
sk.render(); sk.done('crypte')

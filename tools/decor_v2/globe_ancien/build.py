# Grand globe terrestre : mers bleu nuit, terres sable, meridien de laiton, pied tourne.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), '_planche_v3_savoir'))
from savoir import *
from mathutils import noise
sk.new(px=84, palette='decor')
sk.lathe('pied', [(15, 0), (15, 3), (11, 5), (5, 7), (3.4, 10), (5.4, 13), (3, 16), (3, 21)], 'cuivre', 'pied', rings=1); sk.lathe('bague', [(15.6, 1.6), (15.6, 3.4)], 'gold', 'bague')
Z = 44; A = sk.empty('axe', (0, 0, Z)); A.rotation_euler = (0, math.radians(23), 0); R0 = 21.5
LAITON = rampe('cuivre1', 'cuivre2', 'cuivre3', 'cuivre4', 'gold_l'); TER = rampe('bois2', 'bois3', 'bois4', 'cuivre4', 'skin_s'); MER = rampe('eau0', 'eau1', 'eau2', 'eau3', 'eau4')
def terre(x, y, z): n = V((x, y, z)).normalized(); return int(noise.noise(n * 1.55 + V((3.1, 7.4, 1.2))) + .35 * noise.noise(n * 3.6 + V((5, 1, 9))) > .06)
sk.ball('globe', (0, 0, 0), R0, [MER, TER], 'globe', A, paint=terre)
jante('meridien', 25.4, 2.3, 4, LAITON, 'meridien', A, rot=(math.pi / 2, 0, 0)); [sk.ball(f'pole{s}', (0, 0, s * 25), 2.8, 'gold', 'meridien', A, seg=14) for s in (-1, 1)]
dk.limb('berceau', [(-26 * math.cos(math.radians(a)), 0, Z - 26 * math.sin(math.radians(a))) for a in range(0, 181, 20)], [1.8] * 10, 'cuivre', 'pied', seg=10)
for s in (-1, 1): sk.ball(f'bout{s}', (s * 26.4, 0, Z + 1), 3, 'gold', f'bout{s}', seg=14)
sk.render(); sk.done('globe_ancien')

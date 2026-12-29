# Grille vue de cote (elle s'eloigne vers le nord), raccord en y (150 px) : dessus du muret, poteau et fers de lance qui se suivent.
import os, sys; sys.path[:0] = [os.environ['SPRITEKIT'], os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_v3_lumieres')]
from commun import *
neuf(150); CLAIR = [[(-1, 'ferb2'), (-.2, 'ferb3'), (.5, 'ferb4')]]; T = 150 / S20; e = lambda p: (p - 75) / S20     # p = hauteur a l'ecran dans la tuile
for i, (a, b) in enumerate(((0, 47), (47, 97), (97, 150))): sk.box(f'pierre{i}', (0, (e(a) + e(b)) / 2, 4), (13, (b - a - 1.4) / S20, 8), [[(-1, 'pierre1'), (.3, 'pierre2'), (.7, 'pierre3')]], 'muret')
sk.box('ame', (0, 0, 2), (13, T, 4), 'pierre1', 'muret')
for z in (15, 45): sk.box(f'lisse{z}', (0, 0, z), (2.4, T, 3), CLAIR, f'lisse{z}')
for i in range(1, 5):
    y = e(25 * i); sk.tube(f'barreau{i}', (0, y, 28), 1.5, 1.5, 42, CLAIR, f'barreau{i}'); pointe(f'lance{i}', 0, y - 1, 47, 13, 4, f'lance{i}', [[(-1, 'ferb2'), (-.1, 'ferb3'), (.25, 'ferb4')]])
dk.facet(sk.lathe('poteau', [(6.5, 7), (6.5, 11), (4, 14), (3.8, 50), (5.6, 52), (5.6, 55), (3, 57)], CLAIR, 'poteau', seg=8, rings=0, loc=(0, e(0), 0))); sk.ball('pomme', (0, e(0), 61), 4.6, CLAIR, 'pomme'); pointe('pic', 0, e(0), 64, 8, 2.2, 'pomme')
sk.render(tile='y'); sk.done('grille_cote')

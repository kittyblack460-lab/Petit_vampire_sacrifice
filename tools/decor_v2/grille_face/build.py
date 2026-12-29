# Grille du campus vue de face, raccord en x (150 px) : muret bas, barreaux en fer de lance, un poteau par tuile.
import os, sys; sys.path[:0] = [os.environ['SPRITEKIT'], os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_v3_lumieres')]
from commun import *
neuf(150)
for i, (a, b) in enumerate(((-74.3, -26), (-24.6, 21), (22.4, 74.3))): sk.box(f'pierre{i}', ((a + b) / 2, 0, 4), (b - a, 12, 8), PIERRE, 'muret')
sk.box('ame', (0, 1, 3), (150, 10, 6), 'pierre1', 'muret')
for z in (15, 45): sk.box(f'lisse{z}', (0, 0, z), (150, 2.4, 3), 'ferb', 'lisses')
for i in range(10):                                       # barreaux tous les 15 px ; le poteau prend la place du premier
    x = -75 + 15 * i
    if i == 0: continue
    haut = i % 2 == 0; h = 50 if haut else 45; sk.tube(f'barreau{i}', (x, -2, 8 + (h - 8) / 2), 1.5, 1.5, h - 8, 'ferb', 'barreaux'); pointe(f'lance{i}', x, -2, h - 1, 13 if haut else 10, 3.5 if haut else 2.9, 'lances')
for s in (-75,):
    dk.facet(sk.lathe('poteau', [(6.5, 7), (6.5, 11), (4, 14), (3.8, 50), (5.6, 52), (5.6, 55), (3, 57)], 'ferb', 'poteau', seg=8, rings=0, loc=(s, -2, 0))); sk.ball('pomme', (s, -2, 61), 4.6, 'ferb', 'pomme'); pointe('pic', s, -2, 64, 8, 2.2, 'pomme')
sk.render(tile='x'); sk.done('grille_face')

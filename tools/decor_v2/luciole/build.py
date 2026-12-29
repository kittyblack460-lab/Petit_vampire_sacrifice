# Luciole : petit corps, lueur doree qui pulse, 4 images. Taille reelle au centre.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_effets'))
from commun import *
sk.new(px=60, palette='decor'); im = []
for a, R in ((.45, 8), (.8, 11), (1, 14), (.7, 10)):
    im.append([lueur(0, 0, R * 1.5, .34 * a, 'FFB93A', 3), lueur(0, 0, R * .62, .75 * a, 'FFE27A', 3), nappe('step(1, .5, r)', (4.4, 4.4), (0, 0), 0, 'FFF9DA'), nappe('step(1, .4, r)', (3.4, 2.2), (0, 2.6), 0, '3B2A30')])
bande(im, 'luciole', soft='colour', ms=160)

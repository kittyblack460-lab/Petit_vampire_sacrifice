# Petit gradin de bois du terrain : trois rangs, escalier au milieu, croisillons dessous, un fanion cramoisi et un fanion creme aux deux bouts.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "_planche_v3_campus"))
from commun import *
sk.new(px=168, palette='decor'); W = 142; P, D = 15, 24; E = 13        # hauteur et profondeur d'un rang, demi-largeur de l'escalier
for k in range(3):
    z, y = P * (k + 1), k * D
    for s in (-1, 1):
        c = s * (W / 2 + E) / 2; w = W / 2 - E
        sk.box(f'fond{k}', (c, y + 4, z - 10), (w, 2, 17), 'bois1', 'creux')
        planche(f'siege{k}', (c, y + 2, z), (w, 13, 3), BOIS, f'siege{k}{s}'); planche(f'chant{k}', (c, y - 5, z - 1.6), (w, 2, 5), BOIS, f'siege{k}{s}')
        planche(f'pas{k}', (c, y + 13, z - 2), (w, 9, 2), 'bois2', f'pas{k}')
        for a, b in ((0, 1), (1, 0)): barre('croix', (c - w * .46 + w * .92 * a, y + .5, z - 3), (c - w * .46 + w * .92 * b, y + .5, z - 14), 1.5, 'bois3', f'croix{k}')
        for x in (c - w / 2 + 2.4, c + w / 2 - 2.4): planche(f'pied{k}', (x, y - .5, z / 2 - 2), (4.6, 3, z - 1), BOIS, f'pieds{k}{s}')
for j in range(6):                                        # escalier : deux marches par rang, pierre claire pour bien le lire
    z = P * (j + 1) / 2; y = j * D / 2 - 6; sk.box('contre', (0, y + 5, z / 2), (2 * E - 1, 9, z - 1), 'pierre2', f'marche{j}'); planche('marche', (0, y + 5, z), (2 * E - 1, 11, 2.4), r5('pierre1', 'pierre2', 'pierre3', 'pierre4', 'pierre4'), f'marche{j}')
for x, y, z, c in ((-46, 24, 2 * P, CRAM), (38, 48, 3 * P, PRUNEC)): planche('coussin', (x, y + 1, z + 3), (15, 11, 4.4), c, f'coussin{x}', b=1.6)
for s in (-1, 1):
    x = s * (W / 2 + 1.5); t = -s; c = CRAM if s < 0 else CREME; e = CREME if s < 0 else CRAM
    sk.tube('hampe', (x, -5, 49), 2, 2, 98, FERB, f'hampe{s}'); sk.ball('pomme', (x, -5, 100), 3.2, 'gold', f'hampe{s}')
    dk.plate('fanion', [(0, 96), (t * 29, 94), (t * 22, 85), (t * 29, 76), (0, 74)], 2, c, f'fanion{s}', loc=(x + t * 1.6, -5, 0)); dk.plate('bande', [(0, 88), (t * 24, 87.6), (t * 22, 85), (t * 24, 82.4), (0, 82)], 1, e, f'fanion{s}', loc=(x + t * 1.6, -7, 0))
sk.render(); sk.done('gradin')

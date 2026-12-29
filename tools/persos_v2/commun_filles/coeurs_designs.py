#!/usr/bin/env python3
"""Etudiantes charmees des designs Actuel, Ameliore et Seduisant : retire les coeurs flottants et agrandit ceux des yeux.
Usage : coeurs_designs.py SOURCE SORTIE  (dossiers contenant design_X_fille_amoureuse.png ; SOURCE = planches d'origine, jamais deja traitees)"""
import sys
import numpy as np
from PIL import Image
from coeurs import COULEURS as H, YEUX, coeur, contour
# design : (case, gauche du coeur proche, haut par rapport au haut des yeux d'origine)
DESIGNS = {'a': (52, 26, -1), 'b': (52, 23, 0), 'c': (72, 26, -3)}

def ilots(m):
    vu = np.zeros(m.shape, bool); r = []
    for y, x in zip(*np.where(m)):
        if vu[y, x]: continue
        pile = [(y, x)]; vu[y, x] = True; l = []
        while pile:
            a, b = pile.pop(); l.append((a, b))
            for p in range(max(0, a - 1), min(m.shape[0], a + 2)):
                for q in range(max(0, b - 1), min(m.shape[1], b + 2)):
                    if m[p, q] and not vu[p, q]: vu[p, q] = True; pile.append((p, q))
        r.append(l)
    return r

def coeurs_roses(cases):
    """Taches roses identiques sur les dix etudiantes : (y, x) des pixels."""
    t = cases[0].astype(int); r, g, b = t[..., 0], t[..., 1], t[..., 2]
    fixe = (cases == cases[0]).all((0, 3)) & (t[..., 3] == 255)
    return [l for l in ilots(fixe & (r > 190) & (g < 150) & (b > 70) & (b < 200) & (r - g > 90)) if len(l) > 2]

def main(src, out):
    for d, (c, gx, gy) in DESIGNS.items():
        A = np.array(Image.open(f'{src}/design_{d}_fille_amoureuse.png').convert('RGBA')); formes = {}
        case = lambda f: np.stack([A[r * c:(r + 1) * c, f * c:(f + 1) * c] for r in range(10)])
        coin = lambda l: (min(y for y, x in l), min(x for y, x in l))
        dehors = lambda l: max(x for y, x in l) < 16 or min(x for y, x in l) > (37 if d != 'c' else 52)
        for f in range(8):                                                       # formes completes, relevees sur les coeurs bien detaches
            for i in ilots(case(f)[0][..., 3] == 255):
                roses = [l for l in coeurs_roses(case(f)) if l[0] in i]
                if len(i) < 80 and roses: y, x = coin(roses[0]); formes[len(roses[0])] = {(a - y, b - x) for a, b in i}
        for f in range(8):
            cs = case(f); roses = coeurs_roses(cs); plein = cs[0][..., 3] == 255
            petits = [l for l in ilots(plein) if len(l) < 80]; colles = set()
            for l in roses:
                if not dehors(l) or any(l[0] in i for i in petits): continue
                y, x = coin(l); m = {(a + y, b + x) for a, b in formes[len(l)]}  # coeur colle aux cheveux : leur trait est garde
                for a, b in m:
                    voisins = [(a + 1, b), (a - 1, b), (a, b + 1), (a, b - 1)]; sombre = cs[0][a, b, :3].max() < 60
                    if not (sombre and any(v not in m and 0 <= v[0] < c and 0 <= v[1] < c and plein[v] and cs[0][v][:3].max() >= 60 for v in voisins)): colles.add((a, b))
            haut = min(coin(l)[0] for l in roses if not dehors(l))
            for r in range(10):
                k = A[r * c:(r + 1) * c, f * c:(f + 1) * c]
                for i in petits:
                    for p in i: k[p] = 0
                for p in colles: k[p] = 0
                for w, x, y in YEUX[d][0]:
                    for i, ligne in enumerate(contour(coeur(w))):
                        for j, ch in enumerate(ligne):
                            if ch != '.': k[haut + gy + y + i - 1, gx + x + j - 1] = H[ch] + (255,)
            print(d, f, 'flottants', len(petits), 'colles', len(colles), 'yeux', haut)
        Image.fromarray(A).save(f'{out}/design_{d}_fille_amoureuse.png')

main(sys.argv[1], sys.argv[2])

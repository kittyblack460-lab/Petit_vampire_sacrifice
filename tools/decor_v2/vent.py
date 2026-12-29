#!/usr/bin/env python3
"""Cartes de vent <asset>_vent.png : lues par CampusWind.shader, elles disent quels pixels des images Blender bougent.
R = force du mouvement (debordee de quelques pixels autour du feuillage), V = 255 si le pixel est souple (feuille, tissu, ampoule).
Le tri tronc / feuillage vient des couleurs de la palette fixe decor.json : a relancer si une de ces images change.
Usage : python3 tools/decor_v2/vent.py [asset ...]"""
import json, os, sys
import numpy as np
from PIL import Image
from scipy import ndimage as nd

HERE = os.path.dirname(os.path.abspath(__file__))
V2 = os.path.join(HERE, '..', '..', 'Assets/Resources/GothicArt/World/V2')
COLORS = {k: tuple(int(v['hex'][i:i + 2], 16) for i in (0, 2, 4))
          for k, v in json.load(open(os.path.expanduser('~/.claude/skills/blender-pixel-asset/assets/decor.json')))['colors'].items()}
# Ecorce propre aux arbres refaits (hors de la palette commune)
for i, h in enumerate(('21101A', '3A1F2A', '4F2F3A', '694850', '927072', 'C2A09A')):
    COLORS[f'ecorceb{i}'] = tuple(int(h[j:j + 2], 16) for j in (0, 2, 4))
WOOD, IRON, STONE = ('ecorce', 'ecorceb', 'bois'), ('fer', 'night'), ('pierre', 'statue', 'pave', 'ardoise')
SPILL = 10  # debordement, au moins l'amplitude maximale du shader en pixels


def below(soft):   # distance sous le haut du feuillage, colonne par colonne : une branche pend
    y = np.arange(soft.shape[0])[:, None]
    top = np.where(soft.any(0), soft.argmax(0), 0)[None, :]
    return np.clip(y - top, 0, None).astype(float)


def height(soft):  # 0 au pied du feuillage, 1 en haut
    ys = np.where(soft.any(1))[0]
    y = np.arange(soft.shape[0])[:, None] * np.ones((1, soft.shape[1]))
    return np.clip((ys.max() - y) / max(1, ys.max() - ys.min()), 0, 1)


def crown(s): return .55 + .45 * height(s)
def weeping(s): return .16 + .84 * np.clip(below(s) / 130., 0, 1) ** 1.1
def spire(s): return height(s) ** 1.5
def fir(s):
    x = np.abs(np.arange(s.shape[1])[None, :] - s.shape[1] / 2.) * np.ones((s.shape[0], 1))
    return np.clip(.75 * height(s) ** 1.4 + .35 * np.clip(x / 55., 0, 1), 0, 1)
def blade(s): return .15 + .85 * height(s)
def even(v): return lambda s: np.full(s.shape, v)
def cloth(s): return np.clip((below(s) - 3) / 58., 0, 1) ** .8
def rope(s):   # nulle aux poteaux, forte au milieu, un peu plus sur les ampoules
    x = np.abs(np.arange(s.shape[1])[None, :] / s.shape[1] * 2 - 1) * np.ones((s.shape[0], 1))
    return np.clip(1.25 * (1 - (x / .84) ** 2), 0, 1) * np.clip(.55 + below(s) / 26., 0, 1)


# asset : largeur de case, couleurs rigides, force ; un rectangle facultatif borne la partie souple (x0, x1, y0, y1)
RULES = {
    'sakura_grand': (256, WOOD, crown), 'erable_sang': (256, WOOD, crown),
    'sakura_pleureur': (256, WOOD, weeping), 'saule_lune': (256, WOOD, weeping),
    'cypres': (256, WOOD, spire), 'pin_nocturne': (256, WOOD, fir), 'foret_fond': (256, WOOD, fir),
    'buisson_sauvage': (84, (), blade), 'buisson_roses': (84, (), blade), 'topiaire': (84, STONE, blade),
    'arche_roses': (168, IRON + ('gold', 'bronze'), even(.55)), 'parterre_fleurs': (112, STONE, blade),
    'touffe_herbe': (60, (), blade), 'fleurs_nuit': (60, (), blade),
    'banniere': (112, IRON, cloth, (34, 78, 18, 84)),
    'guirlande_cafe': (256, (), rope, (22, 234, 143, 206)), 'guirlande_lampions': (256, (), rope, (22, 234, 143, 206)),
}


def cell_map(rgb, alpha, rigid, force, box):
    solid = alpha > 0
    stiff = np.zeros(solid.shape, bool)
    for name, c in COLORS.items():
        if name.rstrip('0123456789') in rigid: stiff |= (rgb == c).all(-1)
    ink = (rgb == COLORS['ink']).all(-1)
    if box:
        keep = np.zeros(solid.shape, bool); keep[box[2]:box[3], box[0]:box[1]] = True
        stiff |= ~keep
    # le trait sombre suit la matiere la plus proche
    near = nd.distance_transform_edt(~(solid & ~ink), return_distances=False, return_indices=True)
    soft = solid & ~stiff[near[0], near[1]] & ~(stiff & ~ink)
    # Miettes : un pixel isole d'une matiere dans l'autre se dechirerait
    lab, n = nd.label(soft, np.ones((3, 3)))
    if n:
        size = nd.sum(soft, lab, range(1, n + 1)); soft &= ~np.isin(lab, 1 + np.where(size < 6)[0])
    if not soft.any(): return np.zeros(solid.shape + (3,), np.uint8)
    w = force(soft)
    dist, idx = nd.distance_transform_edt(~soft, return_indices=True)
    r = np.where(dist <= SPILL, w[idx[0], idx[1]], 0)
    return np.dstack([np.clip(r * 255, 0, 255), soft * 255, np.zeros(soft.shape)]).astype(np.uint8)


for asset in sys.argv[1:] or RULES:
    rule = RULES[asset]; cell, rigid, force = rule[:3]; box = rule[3] if len(rule) > 3 else None
    im = np.array(Image.open(f'{V2}/{asset}.png').convert('RGBA'))
    out = np.concatenate([cell_map(im[:, x:x + cell, :3], im[:, x:x + cell, 3], rigid, force, box) for x in range(0, im.shape[1], cell)], 1)
    Image.fromarray(out).save(f'{V2}/{asset}_vent.png')
    print(f'{asset:20} souple {100 * (out[..., 1] > 0).sum() / max(1, (im[..., 3] > 0).sum()):4.0f} %  force max {out[..., 0].max()}')

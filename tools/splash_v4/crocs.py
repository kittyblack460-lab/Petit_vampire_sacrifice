"""Crocs en aplats : canines courbes, ivoire, une ombre franche, un reflet, contour noir. La racine passe dans l'ombre de l'oeil."""
import math
import numpy as np

C = {k: tuple(int(v[i:i + 2], 16) for i in (0, 2, 4)) for k, v in dict(
    contour='10040A', os='F4E6D2', ombre='C09A90', ombre2='6E4A60', reflet='FFFFFF', sang='C81830', sang2='860D22').items()}
W, H = 320, 180
YY, XX = np.mgrid[0:H, 0:W].astype(float)


def dilate(m):
    r = m.copy(); r[1:] |= m[:-1]; r[:-1] |= m[1:]; r[:, 1:] |= m[:, :-1]; r[:, :-1] |= m[:, 1:]; return r


def croc(img, x, tip, large, long, sens, cote, noir=None, rouge=0.0):
    """(x, tip) : pointe ; sens : 1 croc du haut, -1 croc du bas ; cote : -1 gauche, 1 droite (la pointe rentre vers le logo) ;
    noir : ordonnee, colonne par colonne, ou la racine entre dans l'ombre (None : jamais) ; rouge : part tachee (0 a 1)."""
    v = (tip - YY - .5) * sens; u = np.clip(v / long, 0, 1)
    w = large / 2 * np.sin(np.clip(u / .70, 0, 1) * math.pi / 2) ** .9
    axe = x + cote * large * .42 * (1 - (1 - u) ** 2)                            # courbure : l'axe se redresse vers la racine
    f = (XX + .5 - axe) / np.maximum(w, .6); m = (v >= 0) & (np.abs(f) <= 1)
    prof = np.full((H, W), 99.) if noir is None else (YY + .5 - noir) * sens; m &= prof > 0
    if m.sum() < 45: return                                                     # trop peu visible pour se lire comme un croc
    img[dilate(m) & ~m & (prof > 0)] = C['contour']
    ton = np.zeros((H, W, 3), np.uint8); ton[:] = C['os']
    ton[f > .34 - .30 * u] = C['ombre']                                         # lumiere venant de la gauche, comme le logo
    ton[(np.abs(f * w + w * .42) < 1) & (u > .26) & (u < .56)] = C['reflet']
    if rouge > 0:
        h = 20 * rouge + 2.6 * np.sin(XX * 1.1); ton[v < h] = C['sang']; ton[(v < h) & (f > .2)] = C['sang2']
    ton[prof < 8] = C['ombre']; ton[prof < 4.5] = C['ombre2']                   # racine : deux aplats paralleles a l'oeil
    img[m] = ton[m]

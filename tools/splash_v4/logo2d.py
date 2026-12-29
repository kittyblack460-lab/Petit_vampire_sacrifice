"""OFG STUDIO en aplats : deux tons et un contour, puis les quatre entailles nettes et les fissures de la morsure."""
import os
import sys
import numpy as np
from PIL import Image, ImageDraw
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'splash_v2'))
import logo
from crocs import W, H, XX, YY, dilate

X, Y = 50, 72
PLEIN, OMBRE, CLAIR, NOIR = (236, 228, 238), (150, 134, 164), (255, 255, 255), (16, 4, 10)
# points d'impact (haut du O, haut du G, bas du O, bas du G) : pointes des crocs, eclats et filets en partent
PLAIES = [(92, 86), (224, 86), (109, 121), (216, 122)]
# entailles : un V anguleux par croc, qui ne traverse pas le trait : O reste un O ferme, G reste un G
ENTAILLES = [[(86, 73), (89, 79), (88, 81), (91, 85), (92, 85), (94, 82), (93, 80), (96, 76), (97, 73)],
             [(218, 73), (221, 79), (220, 81), (223, 85), (224, 85), (226, 81), (225, 79), (228, 76), (229, 73)],
             [(105, 131), (107, 125), (106, 123), (109, 119), (110, 119), (112, 122), (111, 125), (114, 131)],
             [(211, 131), (214, 125), (213, 124), (215, 121), (217, 120), (218, 123), (217, 125), (220, 131)]]
# fissures : lignes brisees, deux pixels au depart puis un seul
FISSURES = [[(89, 81), (84, 84), (82, 82), (77, 87), (78, 93)], [(92, 84), (93, 90)],
            [(221, 81), (216, 83), (214, 87), (208, 87), (205, 93)], [(225, 82), (231, 82), (234, 85)],
            [(107, 123), (101, 123), (99, 121), (93, 125)], [(111, 121), (114, 115), (112, 110), (115, 104)],
            [(218, 123), (223, 125), (226, 121), (232, 124), (235, 117)]]
ECART = {'O': (-2, 1), 'G': (2, 1), 'F': (0, -1)}                 # les lettres mordues s'ecartent un peu


def _plein(m):
    a = np.zeros((H, W), bool); a[Y:Y + logo.LOGO_H, X:X + logo.LOGO_W] = m; return a


MASQUES = {c: _plein(logo._letter_mask(c)) for c in 'OFG'}
STUDIO = _plein(logo._studio_mask())


def _sans_miettes(m, mini=14):
    """Retire les morceaux de lettre trop petits pour se lire autrement que comme une salete."""
    reste, garde = m.copy(), np.zeros_like(m)
    while reste.any():
        g = np.zeros_like(m); g[tuple(np.argwhere(reste)[0])] = True
        while True:
            n = dilate(g) & reste
            if (n == g).all(): break
            g = n
        reste &= ~g
        if g.sum() >= mini: garde |= g
    return garde


def _lettres(casse):
    """(pixels de lettre, ombre plate) du logo intact ou mordu."""
    if not casse:
        t = MASQUES['O'] | MASQUES['F'] | MASQUES['G']; return t, t & ~(np.roll(t, -2, 0) & np.roll(t, -2, 1))
    t = np.zeros((H, W), bool)
    for c, m in MASQUES.items(): t |= np.roll(m, ECART[c][::-1], (0, 1))
    im = Image.new('L', (W * 6, H * 6)); d = ImageDraw.Draw(im)
    for p in ENTAILLES: d.polygon([(x * 6, y * 6) for x, y in p], fill=255)
    t &= np.asarray(im.resize((W, H), Image.BOX)) < 128
    ombre = t & ~(np.roll(t, -2, 0) & np.roll(t, -2, 1))
    im = Image.new('L', (W, H)); d = ImageDraw.Draw(im)
    for p in FISSURES:
        d.line(p, fill=255); d.line([(p[0][0], p[0][1] + 1), (p[1][0], p[1][1] + 1)], fill=255)
    t = _sans_miettes(t & (np.asarray(im) == 0)); return t, ombre & t


_etats = {}


def dessine(img, casse=False, visible=None, front=None, reflet=None):
    """visible : masque d'apparition ; front : lisiere claire de l'apparition ; reflet : position du reflet diagonal."""
    if casse not in _etats: _etats[casse] = _lettres(casse)
    tout, ombre = _etats[casse]; vis = np.ones((H, W), bool) if visible is None else visible
    img[dilate(dilate(tout | STUDIO)) & vis] = NOIR
    img[(tout | STUDIO) & vis] = PLEIN; img[(ombre | (STUDIO & ~np.roll(STUDIO, -1, 0))) & vis] = OMBRE
    if front is not None: img[(tout | STUDIO) & vis & front] = OMBRE
    if reflet is not None:
        p = XX + YY * .6 - reflet; img[tout & vis & ((np.abs(p) < 7) | (np.abs(p + 12) < 1.6)) & ~ombre] = CLAIR

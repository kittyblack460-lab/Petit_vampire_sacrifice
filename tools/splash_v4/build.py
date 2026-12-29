#!/usr/bin/env python3
"""Ouverture V4 « OFG Studio », en vraie 2D : des yeux, des crocs, le logo. Ni visage, ni bouche, ni maree.

    python3 tools/splash_v4/build.py [--gif dossier]

Ecrit les planches du jeu dans Assets/Resources/GothicArt/SplashV4/ (118 images 320x180, 20 par seconde,
morsure a l'image 50 : memes reperes que OfgSplashScreenV2.cs).
"""
import math
import os
import sys
from multiprocessing import Pool
import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__)); sys.path[:0] = [HERE, os.path.join(HERE, '..', 'splash_v2')]
import crocs
import logo
import logo2d
import yeux
from crocs import W, H, XX, YY, dilate

ROOT = os.path.abspath(os.path.join(HERE, '..', '..')); OUT = os.path.join(ROOT, 'Assets', 'Resources', 'GothicArt', 'SplashV4')
COLS, ROWS, FPS = 6, 11, 20
LOGO, REFLET, YEUX, CROCS, ARME, OUVERT, TENDU, SAUT, MORD = .15, .70, 1.15, 1.60, 1.85, 2.10, 2.25, 2.40, 2.50
LACHE, CREDIT, FERME, NUIT, FIN = 3.30, 3.65, 4.55, 5.25, 5.80
N = int(round(FIN * FPS)); YEUX_Y = 28
ROUGE, ROUGE2, ROSE = (200, 24, 48), (134, 13, 34), (255, 106, 112)
CIEL = [(13, 3, 5), (22, 5, 10), (34, 7, 14), (50, 10, 20), (72, 13, 28)]
LUNE, PRES, FEU, GRIS = (160, 18, 40), (11, 3, 7), (226, 120, 40), (96, 80, 100)
# fondus sans trame : chaque couleur descend d'un cran a la fois jusqu'au noir du titre, toujours en aplats
PLUS_SOMBRE = {CIEL[0]: CIEL[0], PRES: CIEL[0], logo2d.NOIR: CIEL[0], CIEL[1]: CIEL[0], CIEL[2]: CIEL[1], CIEL[3]: CIEL[2], CIEL[4]: CIEL[3],
               ROUGE2: CIEL[4], LUNE: ROUGE2, ROUGE: LUNE, ROSE: LUNE, FEU: ROUGE2, GRIS: CIEL[4], logo2d.OMBRE: GRIS,
               logo2d.PLEIN: logo2d.OMBRE, logo2d.CLAIR: logo2d.PLEIN}
CRANS = 7                                                         # nombre de crans entre la couleur la plus claire et le noir


def ramp(t, a, b): return max(0.0, min(1.0, (t - a) / (b - a)))
def ss(u): return u * u * (3 - 2 * u)
def mix(a, b, u): return a + (b - a) * u


def cles(t, *k):
    """Valeur tenue entre deux dates : ((date, valeur), ...)."""
    v = k[0][1]
    for d, x in k:
        if t >= d - 1e-6: v = x
    return v


def assombrit(img, n):
    if n <= 0: return img
    v = img[..., 0].astype(int) << 16 | img[..., 1].astype(int) << 8 | img[..., 2]; out = img.copy()
    for c in np.unique(v):
        a = b = (int(c) >> 16, int(c) >> 8 & 255, int(c) & 255)
        for _ in range(n): b = PLUS_SOMBRE[b]
        if a != b: out[v == c] = b
    return out


def regard(t):
    """Paupieres (0 : vraiment closes), direction du regard en pixels entiers, pupille, iris embrase."""
    # une fente rouge, puis l'ouverture ; un battement ; satisfait, a demi ferme ; un clin des deux yeux ; il se rendort
    lid = cles(t, (0, 0), (YEUX + .10, .35), (YEUX + .15, .80), (YEUX + .20, 1), (1.40, .45), (1.45, 0), (1.55, .60), (1.60, 1),
               (MORD + .40, .92), (MORD + .50, .80), (MORD + .60, .70), (LACHE - .10, .62), (3.90, .35), (3.95, 0), (4.05, .40), (4.10, .62),
               (FERME, .48), (FERME + .05, .30), (FERME + .10, 0))
    gx = cles(t, (0, 0), (1.60, -3), (1.65, -6), (1.80, 0), (1.85, 6), (2.00, 2), (2.05, 0))       # a gauche, a droite, puis le logo
    gy = cles(t, (0, 0), (2.00, 1), (2.05, 2), (MORD, 0))
    fente = mix(4.0, 1.45, ss(ramp(t, OUVERT - .05, TENDU)))
    if t >= MORD: fente = mix(8.2, 4.6, ss(ramp(t, MORD + .2, LACHE)))
    return lid, gx, gy, fente, OUVERT <= t < MORD


# chaque croc du haut puis du bas : ecart vers l'exterieur, ordonnee de la pointe
POSES = {CROCS: (4, 42, 1, 186), ARME: (9, 66, 3, 160), OUVERT: (15, 82, 5, 143), TENDU: (15, 82, 5, 143), SAUT: (18, 75, 7, 151), MORD: (0, 92, 0, 117)}


def machoire(t):
    """(ecart, pointe) des crocs du haut puis du bas ; None tant qu'ils sont invisibles."""
    if t < CROCS or t > LACHE + .45: return None
    if t >= MORD:
        f = ramp(t, LACHE, LACHE + .45) ** 1.6; q = [0, 2, -1, 1, 0][min(4, int((t - MORD) * FPS))]
        return 0, 92 + q - 52 * f, 0, 117 - q + 68 * f
    d = sorted(POSES); i = max(k for k, v in enumerate(d) if t >= v); u = ramp(t, d[i], d[i + 1])
    u = u ** 1.6 if d[i + 1] == MORD else 1 - (1 - u) ** 2                 # chaque pose arrive vite et se tient ; la morsure accelere
    return tuple(mix(a, b, u) for a, b in zip(POSES[d[i]], POSES[d[i + 1]]))


def _poly(pts):
    im = Image.new('L', (W * 4, H * 4)); ImageDraw.Draw(im).polygon([(x * 4, y * 4) for x, y in pts], fill=255)
    return np.asarray(im.resize((W, H), Image.BOX)) > 127


def _tour(x, l, y, toit, creneaux=False):
    """Tour : corps, encorbellement, puis fleche ou creneaux."""
    m = (np.abs(XX + .5 - x) < l / 2) & (YY >= y) | (np.abs(XX + .5 - x) < l / 2 + 2) & (YY >= y) & (YY < y + 4)
    if creneaux: return m | (np.abs(XX + .5 - x) < l / 2 + 2) & (YY >= y - 3) & (YY < y) & ((XX - int(x - l / 2) + 2) % 5 < 3)
    return m | _poly([(x - l / 2 - 3, y), (x, y - toit), (x + l / 2 + 3, y)])


def fond():
    """Nuit en aplats : lune rouge a deux tons, halos ronds, nuages en bandes, chateau en deux plans de part et d'autre du logo."""
    d = np.hypot(XX - 158, YY - 38); img = np.zeros((H, W, 3), np.uint8); img[:] = CIEL[1]
    for r, c in ((150, 2), (96, 3), (56, 4)): img[d < r] = CIEL[c]
    for x, y in ((18, 14), (47, 33), (12, 52), (84, 8), (298, 20), (271, 38), (309, 57), (243, 9), (66, 58), (258, 64)): img[y:y + 2, x:x + 2] = CIEL[4]
    img[d < 20.5] = ROUGE; img[(d < 20.5) & (np.hypot(XX - 164, YY - 33) > 21)] = LUNE     # croissant d'ombre
    for x, y, q in ((150, 30, 4), (165, 44, 5), (168, 29, 3), (153, 46, 2.5)): img[(np.hypot(XX - x, (YY - y) * 1.15) < q) & (d < 19)] = LUNE
    for x, y, l, h in ((74, 40, 62, 5), (96, 45, 46, 5), (238, 26, 60, 5), (214, 31, 40, 5), (258, 60, 44, 5), (62, 66, 34, 5)):
        dx = np.clip(np.abs(XX - x) - l / 2 + h / 2, 0, None); img[np.hypot(dx, YY - y) < h / 2 + .3] = CIEL[1]
    loin = YY > 152 + 3 * np.sin(XX * .05)
    for x, l, y, toit in ((8, 9, 112, 26), (47, 10, 104, 30), (66, 7, 122, 18), (253, 7, 120, 18), (274, 10, 102, 32), (313, 9, 110, 26)): loin |= _tour(x, l, y, toit)
    pres = YY > 160 + 2 * np.sin(XX * .07 + 1)
    for x, l, y, toit, c in ((27, 15, 108, 34, 0), (58, 14, 138, 0, 1), (6, 14, 142, 0, 1), (294, 15, 106, 36, 0), (262, 14, 140, 0, 1), (315, 12, 140, 0, 1)): pres |= _tour(x, l, y, toit, c)
    pres |= (YY > 150) & ((XX < 74) | (XX > 246))
    sans = np.zeros((H, W), bool)
    for x, y in ((58, 138), (6, 142), (262, 140), (315, 140)): sans |= (np.abs(XX + .5 - x) < 10) & (YY < y + 1) & (YY > y - 4)   # creneaux : trop fins pour un lisere
    img[loin] = CIEL[1]; img[pres] = PRES
    for m, c in ((loin & ~pres, CIEL[4]), (pres, ROUGE2)):                                  # lisere de lune sur les faces tournees vers elle
        g = m & (XX < 158) & ~np.roll(m, -1, 1); r = m & (XX > 158) & ~np.roll(m, 1, 1); img[(g | r) & (YY < 150) & ~sans] = c
    for x, y in ((25, 116), (25, 128), (292, 114), (292, 127), (56, 145), (260, 147)): img[y:y + 4, x:x + 3] = FEU
    return img


def pose(img, x, y, motif, c):
    """Petit motif (liste de pixels) en coordonnees entieres."""
    x, y = int(round(x)), int(round(y))
    for i, j in motif:
        if 0 <= x + i < W and 0 <= y + j < H: img[y + j, x + i] = c


def particules():
    r = np.random.RandomState(12); sang, eclats = [], []
    for i, (x, y) in enumerate(logo2d.PLAIES):
        for _ in range(6 if i < 2 else 4):
            a = r.rand() * 2 * math.pi; v = 45 + 85 * r.rand(); sang.append((x, y, math.cos(a) * v, math.sin(a) * v - 40, r.randint(0, 2)))
        for _ in range(5 if i < 2 else 3):
            a = -math.pi * r.rand(); v = 40 + 80 * r.rand(); eclats.append((x, y, math.cos(a) * v, math.sin(a) * v, r.randint(3, 6), r.randint(0, 4)))
    return sang, eclats


CARRE = [(0, 0), (1, 0), (0, 1), (1, 1)]
GOUTTE = [(0, -2), (0, -1), (1, -1), (-1, 0), (0, 0), (1, 0), (2, 0), (-1, 1), (0, 1), (1, 1), (2, 1), (0, 2), (1, 2)]
OMBRE_GOUTTE = [(2, 0), (2, 1), (1, 2)]


class Rendu:
    def __init__(self):
        self.fond = fond(); self.sang, self.eclats = particules(); self.credit = logo.small_text('MADE WITH UNITY')
        # la racine des crocs entre dans l'ombre de l'oeil : meme courbe que la paupiere, quelques pixels plus bas
        lo = np.interp(np.arange(-64, 64) + .5, yeux.X0[yeux.IN], yeux.LO[yeux.IN]); n = np.full(W, 60.); n[216 - 64:216 + 64] = np.maximum(YEUX_Y + lo + 10, 41)
        self.noir = {1: n, -1: n[::-1]}

    def oeil(self, img, t):
        eteint = cles(t, (0, 2), (YEUX, 1), (YEUX + .05, 0), (FERME + .20, 1), (FERME + .25, 2), (FERME + .30, 3))      # l'oeil clos s'allume et s'eteint par crans
        if t < YEUX or eteint > 2: return
        lid, gx, gy, fente, braise = regard(t)
        for cx, mir in ((104, True), (216, False)):
            o = yeux.oeil(lid, gx, gy, fente, braise, mir); y0 = YEUX_Y - yeux.EH // 2; x0 = cx - yeux.EW // 2; c = max(0, -y0); s = o[c:]; m = s[..., 3] > 0
            if eteint:
                for _ in range(eteint):
                    q = s[..., :3].copy()
                    for a, b in (('bord2', 'bord'), ('bord', 'fard'), ('fard', 'cil')): s[(q == yeux.C[a]).all(-1), :3] = yeux.C[b]
            img[y0 + c:y0 + yeux.EH, x0:x0 + yeux.EW][m] = s[m][:, :3]

    def coulures(self, img, t):
        """Quatre filets fins ; deux gouttes seulement se detachent, sur les deux sons de goutte du jeu."""
        for (x, _), y, k, d, chute in zip(logo2d.PLAIES, (88, 88, 126, 127), (1, .7, .55, .7), (.15, .3, .45, .25), (3.65, None, None, 4.00)):
            s = t - MORD - d
            if s <= 0: continue
            n = int(26 * k * ss(ramp(s, 0, 1.4))) + 2
            if chute and t >= chute: n = int(n * mix(.72, 1, ss(ramp(t, chute + .2, chute + .9))))        # le filet se retracte quand la goutte part
            pose(img, x, y, [(0, q) for q in range(n)], ROUGE); pose(img, x + 1, y, [(0, q) for q in range(n)], ROUGE2)
            b = y + n; pose(img, x, b, GOUTTE, ROUGE); pose(img, x, b, OMBRE_GOUTTE, ROUGE2); pose(img, x, b, [(0, 0)], ROSE)
            if chute and t >= chute:
                f = t - chute; c = y + int(26 * k) + 5 + 190 * f * f; pose(img, x, c, GOUTTE, ROUGE); pose(img, x, c, OMBRE_GOUTTE, ROUGE2)

    def image(self, t):
        i = int(t * FPS); mordu = t >= MORD
        # la nuit : elle se leve, se referme autour des yeux, revient quand ils se ferment
        n = max(0, CRANS - i) if t < 1 else cles(t, (0, 0), (YEUX - .05, 1), (YEUX, 3), (YEUX + .05, 5), (YEUX + .10, 6), (YEUX + .15, CRANS)) if t < 3 else max(0, CRANS - 2 - (i - 96)) if i >= 96 else CRANS
        img = assombrit(self.fond, min(n, CRANS)).copy()
        self.oeil(img, t)
        p = YY + XX * .25 - mix(68, 236, ramp(t, LOGO, LOGO + .5)); vis = None if t > LOGO + .5 else p < 0     # le logo se decouvre d'un trait net
        r = ramp(t, REFLET, REFLET + .4); logo2d.dessine(img, mordu, vis, p > -9, mix(60, 390, r) if 0 < r < 1 else None)
        self.coulures(img, t); m = machoire(t)
        s = t - MORD
        if s >= 0:
            for x, y, vx, vy, g in self.sang: pose(img, x + vx * s, y + vy * s + 170 * s * s, CARRE + ([(0, 2), (1, 2)] if g else []), ROUGE)
            for x, y, vx, vy, q, o in self.eclats:                                        # triangles plats
                X, Y = x + vx * s, y + vy * s + 150 * s * s; o = (o + int(s * 6)) % 4
                for j in range(q): pose(img, X, Y, [(a if o % 2 else -a, j if o < 2 else -j) for a in range(q - j)], logo2d.PLEIN if j < q - 2 else logo2d.OMBRE)
        if m:
            for (x, _), c, dy in zip(logo2d.PLAIES[:2], (-1, 1), (0, -2)): crocs.croc(img, x + c * m[0], m[1] + dy, 21, 58, 1, c, self.noir[c], .3 if mordu else 0)
            for (x, _), c, dy in zip(logo2d.PLAIES[2:], (-1, 1), (0, 2)): crocs.croc(img, x + c * m[2], m[3] + dy, 20, 70, -1, c, None, .28 if mordu else 0)
        if t >= CREDIT:
            h, w = self.credit.shape; x0, y0 = 160 - w // 2, 162; b = dilate(np.pad(self.credit, 1)); img[y0 - 1:y0 + h + 1, x0 - 1:x0 + w + 1][b] = CIEL[0]
            img[y0:y0 + h, x0:x0 + w][self.credit] = cles(t, (0, CIEL[4]), (CREDIT + .05, GRIS), (CREDIT + .10, logo2d.OMBRE), (CREDIT + .15, logo2d.PLEIN))
        if MORD <= t < MORD + .05: img = self.impact(img)
        return assombrit(img, int(round((t - NUIT) * FPS / 1.4)) + 1 if t >= NUIT else 0)

    @staticmethod
    def impact(img):
        """Une seule image en aplats : formes blanches, contours noirs, iris rouge vif, fond sang."""
        v = [tuple(c) for c in np.unique(img.reshape(-1, 3), axis=0).tolist()]; out = np.empty_like(img); out[:] = ROUGE2
        blanc = {logo2d.PLEIN, logo2d.OMBRE, logo2d.CLAIR} | {crocs.C[k] for k in ('os', 'ombre', 'ombre2', 'reflet')} | {yeux.C[k] for k in ('blanc', 'blanc2', 'blanc3', 'veine', 'reflet', 'reflet2')}
        for c in v:
            m = (img == c).all(-1)
            if c in blanc: out[m] = (255, 255, 255)
            elif c in yeux.IRIS or c == ROUGE: out[m] = ROUGE
            elif c in (logo2d.NOIR, yeux.C['cil']): out[m] = CIEL[0]
        return out


_R = None


def _un(i):
    global _R
    _R = _R or Rendu(); return _R.image(i / FPS + 1e-4)


def main():
    with Pool(6) as p: out = p.map(_un, range(N), chunksize=6)
    b = int(round(MORD * FPS)); fr = out[:b + 1] + [out[b + 1]] * 2 + out[b + 1:]
    u = np.unique(np.concatenate([np.unique(f.reshape(-1, 3), axis=0) for f in fr]), axis=0); assert len(u) <= 256
    pal = Image.new('P', (1, 1)); pal.putpalette(u.flatten().tolist() + [0] * (768 - 3 * len(u))); os.makedirs(OUT, exist_ok=True); per = COLS * ROWS

    def indexe(im):                                               # indexation exacte : aucune couleur voisine confondue
        cle = lambda c: c[..., 0].astype(int) << 16 | c[..., 1].astype(int) << 8 | c[..., 2]
        p = Image.fromarray(np.searchsorted(cle(u), cle(np.asarray(im))).astype(np.uint8)); p.putpalette(pal.getpalette()); return p

    for s in range(0, len(fr), per):
        im = Image.new('RGB', (COLS * W, ROWS * H), CIEL[0])
        for i, f in enumerate(fr[s:s + per]): im.paste(Image.fromarray(f), (i % COLS * W, i // COLS * H))
        q = os.path.join(OUT, f'ofg_sheet_{s // per}.png'); p = indexe(im); p.save(q, optimize=True); print(q, os.path.getsize(q) // 1024, 'Ko')
    print('images', len(fr), 'couleurs', len(u))
    if '--gif' in sys.argv:
        d = sys.argv[sys.argv.index('--gif') + 1]; os.makedirs(d, exist_ok=True)
        big = [indexe(f).resize((960, 540), 0) for f in fr]
        big[0].save(os.path.join(d, 'ofg_studio_v4.gif'), save_all=True, append_images=big[1:], duration=[50] * (len(big) - 1) + [700], loop=0, optimize=False, disposal=1)
        c = Image.new('RGB', (3 * 645, 4 * 365), (90, 90, 90))
        for k, i in enumerate((20, 24, 27, 38, 44, 50, 53, 58, 70, 81, 88, 103)): c.paste(Image.fromarray(fr[i]).resize((640, 360), 0), (k % 3 * 645, k // 3 * 365))
        c.save(os.path.join(d, 'planche_v4.png'))


if __name__ == '__main__': main()

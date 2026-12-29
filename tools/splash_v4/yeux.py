"""Les yeux du vampire en aplats : amande tranchante, iris rouge en flammes, pupille fendue, vraie paupiere close."""
import math
import numpy as np
from PIL import Image, ImageDraw

EW, EH = 128, 72                     # calque d'un oeil ; l'origine (0, 0) de l'oeil est au centre
YY, XX = np.mgrid[0:EH, 0:EW].astype(float)
XX = XX - EW // 2 + .5; YY = YY - EH // 2 + .5
C = {k: tuple(int(v[i:i + 2], 16) for i in (0, 2, 4)) for k, v in dict(
    pupille='10040A', cil='16050A', bord='6B0F20', bord2='A8182E', fard='2A0812',
    blanc='E6D6DC', blanc2='B796A8', blanc3='6E4A60', veine='C0506A',
    i0='2C0008', i1='5E0412', i2='980A20', i3='CE1630', i4='F5303E', i5='FF6450', i6='FFB066', reflet='FFFFFF', reflet2='FFB0B0').items()}
TONS = ['i0', 'i1', 'i2', 'i3', 'i4', 'i5', 'i6']
IRIS = {C[k] for k in TONS}

# contour ouvert, de l'angle interne (x < 0) a l'angle externe (x > 0)
_UP = [(-43, 13), (-34, 6), (-18, -3), (0, -9), (16, -13), (32, -16), (42, -17.5), (50, -20)]
_LO = [(-43, 13), (-32, 16), (-18, 18.5), (-2, 19), (14, 16), (28, 8), (40, -4), (50, -20)]


def _curve(p):
    x = np.linspace(-43, 50, 400); y = np.interp(x, *zip(*p))
    for _ in range(3):
        y[1:-1] = np.convolve(np.pad(y, 14, mode='edge'), np.ones(29) / 29, 'valid')[1:-1]
    return np.interp(XX[0], x, y, left=99, right=99)


UP, LO = _curve(_UP), _curve(_LO)
CLOS = UP * .15 + LO * .85                                        # ligne ou les deux paupieres se rejoignent
X0 = XX[0]; IN = (X0 >= -43) & (X0 <= 50)
R = 17.5
_r = np.random.RandomState(5)
FLAMMES = 20
LONGUEUR = np.array([14.6, 11.6, 13.4, 12.2] * 5)[np.concatenate([_r.permutation(4) + 4 * k for k in range(5)])]


def _dilate(m):
    r = m.copy(); r[1:] |= m[:-1]; r[:-1] |= m[1:]; r[:, 1:] |= m[:, :-1]; r[:, :-1] |= m[:, 1:]; return r


def _nettoie(rgb, zone):
    """Remplace tout pixel isole de la zone (aucun voisin de sa couleur) par la couleur la plus presente autour de lui."""
    for _ in range(2):
        v = np.where(zone, rgb[..., 0].astype(int) << 16 | rgb[..., 1].astype(int) << 8 | rgb[..., 2], -1)
        p = np.pad(v, 1, constant_values=-1); vois = [p[1 + j:p.shape[0] - 1 + j, 1 + i:p.shape[1] - 1 + i] for j in (-1, 0, 1) for i in (-1, 0, 1) if i or j]
        for y, x in np.argwhere(zone & ~np.any([n == v for n in vois], 0)):
            n = [int(q[y, x]) for q in vois if q[y, x] >= 0]
            if n: c = max(sorted(set(n)), key=n.count); rgb[y, x] = (c >> 16, c >> 8 & 255, c & 255)


def _iris(cx, cy, fente, braise, up):
    """Anneau sombre, flammes pointues sur deux tons, couronne dentelee, liseret ardent le long de la pupille."""
    dx, dy = XX - cx, YY - cy; r = np.hypot(dx, dy); on = r <= R
    p = (np.arctan2(dy, dx) / (2 * math.pi) + .5) * FLAMMES; k = np.floor(p).astype(int) % FLAMMES; q = np.abs(p % 1 - .5) * 2
    lon = LONGUEUR[k]; rc = 5.0 + .45 * fente                      # la couronne recule quand la pupille s'ouvre
    t = np.full((EH, EW), 2)
    t[(r > 11.5) & (q > 1.25 - (r - 11.5) * .13)] = 1              # encoches sombres entre deux flammes
    t[q < (lon + 1.6 - r) / (lon + 1.6 - rc) * 1.15] = 3
    t[q < (lon - 1.8 - r) / (lon - 1.8 - rc) * 1.05] = 4
    t[(r < rc + 1.0 + 2.4 * (k % 2)) & (q < 1.1 - (r - rc) * .25)] = 5
    demi = np.clip(fente * (1 - (np.abs(dy) / 14.5) ** 1.8), 0, None)
    t[(np.abs(dx) < demi + (2.1 if braise else 1.1)) & (np.abs(dy) < (9 if braise else 7))] = 6
    bas = (r > R - 6.5) & (r < R - 2.6) & (dy > 0) & (np.abs(dx) < dy * 1.1)   # croissant de lumiere en bas
    t[bas] = np.minimum(t[bas] + 1, 5)
    if braise: t[(t == 3) & (r < R - 3)] = 4            # le regard s'embrase avant la morsure
    t[r > R - 2.6] = 1; t[r > R - 1.2] = 0
    ombre = YY < up + 6.5; t[ombre] = np.maximum(t[ombre] - 1, 0)  # ombre portee de la paupiere : un ton de moins
    out = np.array([C[c] for c in TONS], np.uint8)[t]
    out[(np.abs(dx) < demi) & (np.abs(dy) < 14.5)] = C['pupille']
    return out, on


def _poly(pts):
    im = Image.new('L', (EW * 6, EH * 6)); ImageDraw.Draw(im).polygon([((x + EW // 2) * 6, (y + EH // 2) * 6) for x, y in pts], fill=255)
    return np.asarray(im.resize((EW, EH), Image.BOX)) > 110


def _cils(up, lid):
    """Trois pointes qui prolongent le trait ; elles basculent vers le bas quand la paupiere descend."""
    m = np.zeros((EH, EW), bool); b = 1 - lid
    for bx, larg, l, h in ((47, 5, 10, 5), (39, 6, 11, 5.5), (29, 6, 10, 5)):
        y0, y1 = (np.interp(v, X0[IN], up[IN]) for v in (bx - larg, bx)); h = h * (1 - 1.1 * b)
        m |= _poly([(bx - larg, y0 - 4.5), (bx + l * .5, y1 - 4.2 - h * .35), (bx + l, y1 - 3 - h), (bx + l * .45, y1 - 1.5), (bx, y1 + .5)])
    return m


def oeil(lid=1.0, gx=0, gy=0, fente=2.6, braise=False, miroir=False):
    """RGBA d'un oeil. lid : 0 ferme, 1 ouvert ; (gx, gy) : regard en pixels entiers ; miroir : oeil gauche de l'image."""
    out = np.zeros((EH, EW, 4), np.uint8); x = XX; s = -1 if miroir else 1
    def put(m, c): out[m] = (*C[c], 255)
    clos = lid < .12; lid = 0 if clos else lid
    up = CLOS + (UP - CLOS) * lid; lo = CLOS + (LO - CLOS) * lid; col = IN[None, :]
    bout = np.clip(np.minimum((X0 + 43) / 16, (50 - X0) / 10), 0, 1); bout = np.sin(bout * math.pi / 2)   # effile les bandes vers les deux angles
    ep = 1.4 + 3.2 * bout; fa = (5.5 if lid > .3 else 7.5) * bout ** .8
    put(col & (YY <= up) & (YY > up - ep - fa), 'fard')
    put(_cils(up, lid), 'bord')
    dedans = col & (YY > up) & (YY < lo) if not clos else np.zeros((EH, EW), bool)
    if not clos:
        put(dedans, 'blanc')
        put(dedans & ((YY > lo - 3) | (((x - 2) / 31) ** 2 + ((YY - 2) / 17) ** 2 > 1)), 'blanc2')
        if lid > .7:                                                               # veines : deux branches nettes par cote
            im = Image.new('L', (EW, EH)); d = ImageDraw.Draw(im); o = lambda p: [(a + EW // 2, b + EH // 2) for a, b in p]
            for p in ([(-37, 12), (-31, 10), (-27, 11), (-21, 8)], [(-31, 10), (-27, 7), (-24, 7)],
                      [(42, -8), (37, -3), (33, -3), (28, 2)], [(37, -3), (34, 1), (31, 5)]): d.line(o(p), fill=255)
            put(dedans & (np.asarray(im) > 0), 'veine')
        put(dedans & (YY < up + 5), 'blanc3')
        put(dedans & (x < -36), 'i3')                                              # larmier : pointe interne
        cx, cy = 4 + gx * s, 3 + gy
        ir, on = _iris(cx, cy, fente, braise, up); m = dedans & on; out[m, :3] = ir[m]
        _nettoie(out[..., :3], dedans)
        haut = float(np.interp(cx, X0[IN], up[IN]))                                # reflets : du meme cote pour les deux yeux
        rx, ry = cx - 6 * s, max(cy - 6, math.ceil(haut) + 5)
        if lid > .45:
            put(dedans & (np.abs(x - rx) < 3) & (np.abs(YY - ry) < 3) & (np.abs(x - rx) + np.abs(YY - ry) < 4.5), 'reflet')
            put(dedans & (np.abs(x - cx - 6 * s) < 1) & (np.abs(YY - cy - 7) < 1), 'reflet2')
    if clos:                                                                       # vraie paupiere close : un trait, un pli, des cils
        put(col & (YY <= up) & (YY > up - 2.6 * bout - .6), 'cil'); put(col & (YY <= up + .3) & (YY > up - .4 - 1.4 * bout), 'bord2')
        put(col & (YY <= up - 6) & (YY > up - 7.1) & (X0 > -26) & (X0 < 34), 'bord')
    else:                                                                          # trait noir epais, arete rouge, lisere inferieur continu
        put(col & (YY <= up) & (YY > up - ep), 'cil')
        put(col & (YY <= up - ep + .4) & (YY > up - ep - 1.7 * np.clip(bout * 1.6 - .3, 0, 1)), 'bord2')
        corps = dedans | (col & (YY <= up + .5) & (YY > up - 1.5)); un = _dilate(corps) & ~corps & (YY > up); deux = _dilate(corps | un) & ~corps & ~un & (YY > up)
        libre = out[..., 3] == 0; put(un & libre, 'cil'); put(deux & libre & (YY > up + 1), 'bord')
    return out[:, ::-1] if miroir else out

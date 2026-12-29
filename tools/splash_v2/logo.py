"""Logo « OFG STUDIO » en pixel art gothique (plume large simulee), intact puis brise."""
import math
import numpy as np
from PIL import Image, ImageDraw

SS = 6                       # surechantillonnage avant seuillage en pixels francs
LOGO_W, LOGO_H = 220, 84     # sprite logo ; place en (50, 56) dans la scene 320x180
LOGO_X, LOGO_Y = 50, 56

STEEL = [(38, 30, 44), (86, 78, 98), (132, 124, 146), (182, 174, 194), (226, 220, 232), (255, 250, 252)]
OUTLINE = (16, 5, 10)


def _stamp(d, x, y, nib, ang):
    """Empreinte d'une plume plate : segment incline, un peu epais."""
    dx, dy = math.cos(ang) * nib / 2, math.sin(ang) * nib / 2
    tx, ty = 0.9, 0.9
    pts = [(x - dx - tx, y - dy), (x - dx, y - dy - ty), (x + dx, y + dy - ty),
           (x + dx + tx, y + dy), (x + dx, y + dy + ty), (x - dx, y - dy + ty)]
    d.polygon([(p[0] * SS, p[1] * SS) for p in pts], fill=255)


def _stroke(d, pts, nib=11.0, ang=math.radians(38)):
    for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
        n = max(2, int(math.hypot(x1 - x0, y1 - y0) * 4))
        for i in range(n + 1):
            t = i / n
            _stamp(d, x0 + (x1 - x0) * t, y0 + (y1 - y0) * t, nib, ang)


# Traces dans une boite 52 x 56, origine en haut a gauche de la lettre.
GLYPHS = {
    'O': [[(27, 4), (9, 14), (9, 42), (24, 52)], [(27, 4), (43, 14), (43, 42), (24, 52)]],
    'F': [[(18, 8), (18, 44), (11, 51)], [(11, 51), (25, 51)],
          [(6, 10), (14, 4), (30, 9), (46, 4)], [(18, 27), (30, 30), (39, 25)], [(39, 21), (39, 33)]],
    'G': [[(42, 9), (28, 4), (9, 14), (9, 42), (24, 52), (42, 43)], [(42, 31), (42, 46)], [(28, 28), (42, 31)]],
}
LETTER_X = {'O': 22, 'F': 85, 'G': 146}
LETTER_Y = 4

SMALL = {
    'S': ["01111", "11000", "11100", "01110", "00111", "00011", "11110"],
    'T': ["111111", "101101", "001100", "001100", "001100", "001100", "011110"],
    'U': ["110011", "110011", "110011", "110011", "110011", "110011", "011110"],
    'D': ["111100", "110110", "110011", "110011", "110011", "110110", "111100"],
    'I': ["1111", "0110", "0110", "0110", "0110", "0110", "1111"],
    'O': ["011110", "110011", "110011", "110011", "110011", "110011", "011110"],
}

FONT35 = {
    'M': ["10001", "11011", "10101", "10001", "10001"], 'A': ["010", "101", "111", "101", "101"],
    'D': ["110", "101", "101", "101", "110"], 'E': ["111", "100", "110", "100", "111"],
    'W': ["10001", "10001", "10101", "11011", "10001"], 'I': ["1", "1", "1", "1", "1"],
    'T': ["111", "010", "010", "010", "010"], 'H': ["101", "101", "111", "101", "101"],
    'U': ["101", "101", "101", "101", "111"], 'N': ["1001", "1101", "1011", "1001", "1001"],
    'Y': ["101", "101", "010", "010", "010"], ' ': ["00", "00", "00", "00", "00"],
}


def _letter_mask(ch):
    im = Image.new('L', (LOGO_W * SS, LOGO_H * SS))
    d = ImageDraw.Draw(im)
    for path in GLYPHS[ch]:
        _stroke(d, [(x + LETTER_X[ch], y + LETTER_Y) for x, y in path])
    a = np.asarray(im.resize((LOGO_W, LOGO_H), Image.BOX))
    return a > 118


def _studio_mask():
    m = np.zeros((LOGO_H, LOGO_W), bool)
    total = sum(len(SMALL[c][0]) for c in 'STUDIO') + 5 * 7
    x = (LOGO_W - total) // 2
    for c in 'STUDIO':
        for j, row in enumerate(SMALL[c]):
            for i, v in enumerate(row):
                if v == '1':
                    m[70 + j, x + i] = True
        x += len(SMALL[c][0]) + 7
    return m


def _dilate(m):
    r = m.copy()
    r[1:] |= m[:-1]; r[:-1] |= m[1:]; r[:, 1:] |= m[:, :-1]; r[:, :-1] |= m[:, 1:]
    return r


def _shade(mask, y0, y1):
    """Acier biseaute : arete claire en haut a gauche, arete sombre en bas a droite."""
    h, w = mask.shape
    out = np.zeros((h, w, 4), np.uint8)
    pad = np.pad(mask, 2)
    up = pad[1:-3, 2:-2]; left = pad[2:-2, 1:-3]; down = pad[3:-1, 2:-2]; right = pad[2:-2, 3:-1]
    down2 = pad[4:, 2:-2]
    for y in range(h):
        t = (y - y0) / max(1, y1 - y0)
        for x in range(w):
            if not mask[y, x]:
                continue
            v = 4.0 - 2.0 * t
            f = v - int(v)
            k = int(v) + (1 if f > 0.62 or (f > 0.42 and (x + y) % 2) else 0)
            if not up[y, x] or not left[y, x]:
                k = 5 if t < 0.6 else 4
            elif not down[y, x] or not right[y, x]:
                k = 1
            elif not down2[y, x]:
                k = 2
            out[y, x] = (*STEEL[max(0, min(5, k))], 255)
    return out


def _with_outline(rgba):
    m = rgba[..., 3] > 0
    ring = _dilate(_dilate(m)) & ~m
    out = rgba.copy()
    out[ring] = (*OUTLINE, 255)
    return out


def build():
    """Renvoie {nom: sprite RGBA} pour O, F, G et STUDIO, tous au format LOGO_W x LOGO_H."""
    parts = {c: _shade(_letter_mask(c), LETTER_Y, LETTER_Y + 56) for c in 'OFG'}
    studio = _shade(_studio_mask(), 66, 80)
    for x in list(range(30, 62)) + list(range(158, 190)):    # filets de part et d'autre de STUDIO
        studio[73, x] = (*STEEL[2], 255)
        studio[74, x] = (*STEEL[0], 255)
    for cx in (63, 156):
        for dy in range(-2, 3):
            for dx in range(-2, 3):
                if abs(dx) + abs(dy) <= 2:
                    studio[73 + dy, cx + dx] = (196, 24, 44, 255) if abs(dx) + abs(dy) < 2 else (110, 8, 24, 255)
    parts['STUDIO'] = studio
    return parts


def small_text(text):
    rows = [[] for _ in range(5)]
    for c in text:
        for j in range(5):
            rows[j] += [v == '1' for v in FONT35[c][j]] + [False]
    return np.array(rows)

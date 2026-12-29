"""Decor, vampire et sang de l'ouverture V2, dessines en 320x180 (surechantillonnage x4 puis palette)."""
import math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

W, H, S = 320, 180, 4
CX = 160
MOON = (158, 38, 17)          # meme place que la lune de l'ecran titre
BG = (13, 3, 5)               # LandingArtCatalog.LetterboxColor

PALETTE = np.array([
    (13, 3, 5), (8, 3, 6), (18, 6, 10), (26, 8, 14), (38, 10, 18), (54, 12, 22), (74, 14, 26), (98, 16, 30),
    (128, 18, 34), (160, 22, 38), (196, 26, 46), (230, 44, 60), (255, 92, 96), (255, 170, 168),
    (22, 16, 26), (32, 24, 36), (46, 36, 50), (64, 52, 68), (86, 72, 90), (112, 98, 118), (146, 134, 152),
    (182, 174, 194), (226, 220, 232), (255, 250, 252), (86, 78, 98), (132, 124, 146), (38, 30, 44), (16, 5, 10),
    (120, 92, 88), (176, 148, 134), (220, 200, 178), (248, 238, 218), (90, 40, 46), (60, 24, 32),
    (255, 206, 120), (104, 6, 18), (174, 14, 30), (44, 4, 10)], np.float32)
BAYER = np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]], np.float32) / 16 - 0.47


def quantize(rgb, dither=9.0):
    """Reduit a la palette avec un leger tramage ordonne : c'est lui qui donne le grain 8-bit."""
    t = np.tile(BAYER, (H // 4 + 1, W // 4 + 1))[:H, :W, None] * dither
    lum = rgb.mean(axis=2, keepdims=True)
    x = rgb + t * np.clip(lum / 60, 0.25, 1)
    w = np.array([0.9, 1.2, 0.8], np.float32)
    d = (((x[:, :, None, :] - PALETTE[None, None]) * w) ** 2).sum(-1)
    return PALETTE[d.argmin(-1)].astype(np.uint8)


class Layer:
    """Calque RGBA surechantillonne ; coordonnees en pixels de scene."""

    def __init__(self):
        self.im = Image.new('RGBA', (W * S, H * S))
        self.d = ImageDraw.Draw(self.im)

    def poly(self, pts, col, a=255):
        self.d.polygon([(x * S, y * S) for x, y in pts], fill=(*col, a))

    def line(self, pts, col, w=1.0, a=255):
        self.d.line([(x * S, y * S) for x, y in pts], fill=(*col, a), width=max(1, int(w * S)), joint='curve')

    def disc(self, x, y, rx, ry, col, a=255):
        self.d.ellipse([(x - rx) * S, (y - ry) * S, (x + rx) * S, (y + ry) * S], fill=(*col, a))

    def soft(self, r, fn):
        """Dessine via fn dans un calque floute, limite a ce qui est deja opaque."""
        t = Layer(); fn(t)
        im = t.im.filter(ImageFilter.GaussianBlur(r * S))
        a = np.asarray(im.getchannel('A'), np.float32) * np.asarray(self.im.getchannel('A'), np.float32) / 255
        im.putalpha(Image.fromarray(a.astype(np.uint8)))
        self.im.alpha_composite(im); self.d = ImageDraw.Draw(self.im)

    def arr(self):
        """RGBA premultiplie en 320x180."""
        a = np.asarray(self.im, np.float32)
        al = a[..., 3:] / 255
        p = np.concatenate([a[..., :3] * al, al], -1)
        return p.reshape(H, S, W, S, 4).mean((1, 3))


def over(rgb, prem, k=1.0):
    return rgb * (1 - prem[..., 3:] * k) + prem[..., :3] * k


def mir(pts):
    return [(2 * CX - x, y) for x, y in pts][::-1]


YY, XX = np.mgrid[0:H, 0:W].astype(np.float32)


def radial(cx, cy, rx, ry):
    return np.clip(1 - np.sqrt(((XX - cx) / rx) ** 2 + ((YY - cy) / ry) ** 2), 0, 1)[..., None]


# ---------------------------------------------------------------- decor
def _castle(l, base, col, seed, tall, step):
    r = np.random.RandomState(seed); x = -6
    while x < W + 8:
        w = r.randint(9, 18); edge = abs(x + w / 2 - CX) / 160
        h = tall * (0.28 + 0.75 * edge) * (0.7 + 0.5 * r.rand())
        l.poly([(x, base), (x, base - h), (x + w, base - h), (x + w, base)], col)
        if r.rand() < 0.72:
            s = h * (0.45 + 0.4 * r.rand())
            l.poly([(x - 1, base - h), (x + w / 2, base - h - s), (x + w + 1, base - h)], col)
            l.line([(x + w / 2, base - h - s - 4), (x + w / 2, base - h)], col, 0.8)
        else:
            for c in range(0, w - 1, 4):
                l.poly([(x + c, base - h), (x + c, base - h - 3), (x + c + 2, base - h - 3), (x + c + 2, base - h)], col)
        x += w + r.randint(-2, step)


def build_background():
    t = (YY / H)[..., None]
    sky = np.array([9, 4, 9]) * (1 - t) + np.array([52, 10, 20]) * t
    r = np.random.RandomState(7)
    clouds = np.zeros((H, W), np.float32)
    for k in range(5):
        n = r.rand(5 * 2 ** k // 2 + 3, 4 * 2 ** k // 2 + 2)
        clouds += np.asarray(Image.fromarray((n * 255).astype(np.uint8)).resize((W, H), Image.BICUBIC), np.float32) / 255 / 1.7 ** k
    clouds = (clouds - clouds.min()) / (clouds.max() - clouds.min())
    band = np.exp(-((YY - 66) / 34) ** 2)
    near = np.exp(-(((XX - MOON[0]) / 90) ** 2 + ((YY - MOON[1]) / 40) ** 2))
    c = np.clip((clouds - 0.46) * 4, 0, 1) * (band * 0.6 + near * 0.5)
    sky = sky + c[..., None] * np.array([84, 14, 26])
    far, close = Layer(), Layer()
    _castle(far, 150, (30, 9, 16), 11, 62, 5)
    _castle(close, 168, (12, 5, 9), 23, 58, 14)
    close.poly([(0, 164), (0, 180), (320, 180), (320, 164)], (12, 5, 9))
    for x in range(3, 320, 7):
        close.line([(x, 158), (x, 168)], (12, 5, 9), 0.9)
    close.line([(0, 162), (320, 162)], (12, 5, 9), 0.9)
    return sky.astype(np.float32), far.arr(), close.arr()


def draw_moon(rgb, k, warm):
    """k = luminosite, warm = 0 lune rouge -> 1 lune claire du titre."""
    x, y, r = MOON
    glow = radial(x, y, 78, 62) ** 2
    rgb = rgb + glow * np.array([150, 20, 34]) * k
    l = Layer()
    steps = [((160, 22, 38), (128, 18, 34)), ((196, 26, 46), (160, 22, 38)), ((255, 92, 96), (230, 44, 60)),
             ((255, 170, 168), (255, 92, 96)), ((226, 220, 232), (182, 174, 194))]
    c, d = steps[min(4, int(warm * 4.99))]          # paliers francs : pas de brun entre rouge et blanc
    l.disc(x, y, r, r, c)
    for dx, dy, q in ((-7, -5, 4.5), (-2, -8, 3), (6, 5, 5), (10, 1, 3), (-8, 8, 2.2)):
        l.disc(x + dx, y + dy, q, q * 0.8, d)
    return over(rgb, l.arr(), min(1, k * 1.2))


def draw_mist(rgb, t, k):
    m = np.zeros((H, W), np.float32)
    for i, (y, a, f, v) in enumerate(((150, 11, 0.021, 9), (160, 9, 0.034, -13), (170, 10, 0.027, 17))):
        crest = y + 5 * np.sin(XX * f * 2 + t * v * 0.12 + i) + 3 * np.sin(XX * f * 5 - t * v * 0.2)
        m += np.clip((YY - crest) / a, 0, 1) * 0.24
    return rgb * (1 - m[..., None] * k) + m[..., None] * k * np.array([70, 18, 32])


# ---------------------------------------------------------------- vampire
def draw_vampire(ey, lip, low, rise, lit, lid):
    """ey : ligne des yeux, lip : levre haute, low : levre basse, rise : montee du corps, lit : lumiere."""
    skin, shade, deep = (98, 82, 100), (48, 32, 48), (14, 6, 11)
    hi, rim = (152, 132, 150), (206, 32, 50)
    l = Layer()
    ry = rise
    # Cape a grand col, derriere la tete
    collar = [(CX, 190), (52, 190), (8, 150 + ry), (22, 62 + ry), (10, 18 + ry), (58, 58 + ry), (86, 112 + ry), (CX, 150 + ry)]
    for p in (collar, mir(collar)):
        l.poly(p, (20, 6, 11))
    inner = [(82, 176 + ry), (34, 146 + ry), (32, 70 + ry), (24, 38 + ry), (56, 68 + ry), (82, 116 + ry)]
    for p in (inner, mir(inner)):
        l.poly(p, (74, 10, 22))
    for p in (collar[2:6], mir(collar)[2:6]):
        l.line(p, rim, 0.9, 190)
    for k in range(3):
        f = [(30 + k * 13, 60 + k * 14 + ry), (44 + k * 14, 150 + ry)]
        l.line(f, (40, 6, 14), 1.5); l.line(mir(f), (40, 6, 14), 1.5)

    # Oreilles pointues puis masse des cheveux
    ear = [(78, ey + 14), (52, ey - 17), (70, ey - 6), (86, ey - 4)]
    for p in (ear, mir(ear)):
        l.poly(p, skin)
    e2 = [(77, ey + 8), (60, ey - 10), (74, ey - 2)]
    for p in (e2, mir(e2)):
        l.poly(p, (72, 18, 32))
    hair = [(74, ey + 22), (68, ey - 6), (76, ey - 34), (106, ey - 60), (CX, ey - 70)]
    l.poly(hair + mir(hair), (10, 5, 9))

    # Visage : machoire basse mobile + partie haute
    cy = low + 27
    face = [(CX, ey - 26), (128, ey - 34), (98, ey - 24), (84, ey - 2), (82, ey + 16), (90, (lip + low) / 2 + 2),
            (100, low + 4), (122, low + 20), (142, cy), (CX, cy + 1)]
    l.poly(face + mir(face), skin)

    def shadows(t):
        side = [(80, ey - 30), (80, ey + 10), (88, low), (120, low + 30), (108, low + 6), (100, lip + 4), (108, ey + 20), (92, ey + 2), (98, ey - 24)]
        cheek = [(92, ey + 18), (126, ey + 19), (118, lip + 6), (104, (lip + low) / 2)]
        socket = [(98, ey - 4), (110, ey - 10), (144, ey - 1), (148, ey + 6), (136, ey + 9), (106, ey + 8)]
        for p in (side, cheek):
            t.poly(p, shade); t.poly(mir(p), shade)
        t.poly(socket, deep); t.poly(mir(socket), deep)
        t.poly([(151, ey + 4), (149, ey + 18), (155, ey + 20)], shade); t.poly(mir([(151, ey + 4), (149, ey + 18), (155, ey + 20)]), shade)
    l.soft(2.2, shadows)

    def lights(t):
        for p in ([(90, ey + 13), (122, ey + 15), (108, ey + 19)], [(118, ey - 25), (146, ey - 22), (144, ey - 12), (120, ey - 15)],
                  [(126, low + 12), (150, low + 16), (150, low + 22), (134, low + 20)]):
            t.poly(p, hi); t.poly(mir(p), hi)
        t.poly([(157, ey - 6), (163, ey - 6), (164, ey + 15), (156, ey + 15)], hi)
    l.soft(1.1, lights)

    # Pointe de cheveux, sourcils coleriques
    peak = [(82, ey - 2), (80, ey - 40), (CX, ey - 60), (CX, ey - 13), (142, ey - 27), (112, ey - 27), (94, ey - 18)]
    for p in (peak, mir(peak)):
        l.poly(p, (10, 5, 9))
    for k in range(4):
        s = [(98 + k * 14, ey - 60), (90 + k * 13, ey - 30 - k)]
        l.line(s, (46, 30, 46), 0.8); l.line(mir(s), (46, 30, 46), 0.8)
    brow = [(100, ey - 13), (122, ey - 12), (147, ey - 2), (146, ey + 2), (120, ey - 7)]
    for p in (brow, mir(brow)):
        l.poly(p, (9, 4, 8))
    frown = [(153, ey - 11), (155, ey - 3)]
    l.line(frown, shade, 1); l.line(mir(frown), shade, 1)

    # Nez
    n = [(149, ey + 17), (152, ey + 13), (CX, ey + 21), (152, ey + 20)]
    for p in (n, mir(n)):
        l.poly(p, shade)
    for sx in (-1, 1):
        l.disc(CX + sx * 5, ey + 18.4, 2.1, 1.0, deep)

    # Bouche beante
    gape = max(0.0, low - lip)
    if gape > 1:
        mouth = [(96, lip + 8), (112, lip - 1), (142, lip - 3), (CX, lip), (CX, low + 1), (134, low + 3), (110, low - 2)]
        l.poly(mouth, (24, 3, 9)); l.poly(mir(mouth), (24, 3, 9))
        throat = [(120, lip + 6), (CX, lip + 4), (CX, low - 6), (126, low - 8)]
        l.poly(throat, (9, 2, 5)); l.poly(mir(throat), (9, 2, 5))
        tongue = [(126, low + 1), (134, low - 8), (CX, low - 10), (CX, low + 3)]
        l.poly(tongue, (90, 12, 26)); l.poly(mir(tongue), (90, 12, 26)); l.line([(CX, low - 9), (CX, low)], (54, 6, 16), 1)
        for x, h in ((116, 6), (128, 7), (140, 8), (152, 9)):          # dents du fond de scene
            u = [(x - 5, lip - 1), (x + 5.4, lip - 2), (x + 3.4, lip + h), (x - 2.6, lip + h + 1)]
            b = [(x - 1, low + 2), (x + 8, low + 3), (x + 6, low - h * 0.6), (x + 1, low - h * 0.6)]
            for p in (u, mir(u)):
                l.poly(p, (176, 148, 134))
            for p in (b, mir(b)):
                l.poly(p, (120, 92, 88))
        ul = [(94, lip + 9), (110, lip - 3), (142, lip - 7), (CX, lip - 4), (CX, lip), (142, lip - 2), (112, lip + 1)]
        ll = [(110, low - 3), (134, low + 2), (CX, low), (CX, low + 6), (134, low + 7)]
        for p in (ul, mir(ul), ll, mir(ll)):
            l.poly(p, (128, 18, 34))
        for p in ([(110, lip - 2.5), (142, lip - 6.4), (CX, lip - 3.4)], [(118, low), (134, low + 3), (CX, low + 1.5)]):
            l.line(p, (196, 26, 46), 0.7); l.line(mir(p), (196, 26, 46), 0.7)
    else:
        p = [(112, lip), (142, lip - 2), (CX, lip)]
        l.line(p, (110, 16, 30), 1.6); l.line(mir(p), (110, 16, 30), 1.6)

    # Lisere rouge de contre-jour
    for p in ([(84, ey - 2), (82, ey + 16), (90, (lip + low) / 2 + 2), (100, low + 4), (122, low + 20), (142, cy)],
              [(78, ey + 6), (52, ey - 17), (70, ey - 6)]):
        l.line(p, rim, 1.0); l.line(mir(p), rim, 1.0)
    a = l.arr()
    a[..., :3] *= lit
    return a, eye_layer(ey, lid)


def eye_layer(ey, lid):
    l = Layer()
    if lid <= 0.03:
        return l.arr()
    o = lid
    for m in (False, True):
        f = mir if m else (lambda q: q)
        l.poly(f([(108, ey - 3.5 * o), (124, ey - 4 * o + 1), (143, ey + 4), (132, ey + 2 + 4.5 * o), (116, ey + 1 + 3.5 * o)]), (196, 26, 46))
        l.poly(f([(113, ey - 2 * o), (125, ey - 2 * o + 1), (137, ey + 3.5), (130, ey + 1 + 3.8 * o), (118, ey + 1 + 2.4 * o)]), (255, 92, 96))
        x = 2 * CX - 126 if m else 126
        l.disc(x, ey + 1.2, 4.2, 4.2 * o, (255, 206, 120))
        l.disc(x, ey + 1.2, 1.1, 4.0 * o, (16, 5, 10))
        if o > 0.6:
            l.disc(x - 2, ey - 0.6, 0.9, 0.9, (255, 250, 252))
    return l.arr()


# ---------------------------------------------------------------- crocs (devant le logo)
UP_X, LOW_X = 66, 50


def draw_fangs(lip, low, bloody):
    l = Layer()
    for sg in (-1, 1):
        def P(x, y, base):
            return CX + sg * (base + x), y
        u = [P(6.5, lip + 1, UP_X), P(7, lip + 9, UP_X), P(3.6, lip + 19, UP_X), P(0, lip + 28, UP_X), P(-2.4, lip + 18, UP_X), P(-6, lip + 8, UP_X), P(-7, lip - 1, UP_X)]
        l.poly(u, (220, 200, 178))
        l.poly([P(6.5, lip + 1, UP_X), P(7, lip + 9, UP_X), P(3.6, lip + 19, UP_X), P(0, lip + 28, UP_X), P(1.6, lip + 15, UP_X), P(3, lip + 4, UP_X)], (146, 116, 108))
        l.line([P(-3.4, lip + 3, UP_X), P(-2.6, lip + 10, UP_X), P(-0.8, lip + 18, UP_X)], (255, 250, 252), 1.3)
        g = [P(9, lip + 4, UP_X), P(8, lip - 3, UP_X), P(-9, lip - 5, UP_X), P(-9, lip + 1, UP_X), P(0, lip + 2.6, UP_X)]
        l.poly(g, (128, 18, 34)); l.line([g[1], g[2]], (196, 26, 46), 0.8)
        b = [P(5.5, low + 1, LOW_X), P(4.6, low - 8, LOW_X), P(0, low - 19, LOW_X), P(-3.6, low - 9, LOW_X), P(-5.5, low + 1, LOW_X)]
        l.poly(b, (220, 200, 178))
        l.poly([P(5.5, low + 1, LOW_X), P(4.6, low - 8, LOW_X), P(0, low - 19, LOW_X), P(1.4, low - 8, LOW_X), P(2.4, low + 1, LOW_X)], (146, 116, 108))
        l.line([P(-2.6, low - 1, LOW_X), P(-1.6, low - 9, LOW_X)], (255, 250, 252), 1.1)
        g = [P(8, low + 3, LOW_X), P(7, low - 1.5, LOW_X), P(0, low - 0.4, LOW_X), P(-8, low - 0.6, LOW_X), P(-8, low + 4, LOW_X)]
        l.poly(g, (128, 18, 34)); l.line(g[1:4], (196, 26, 46), 0.7)
        if bloody:
            l.poly([P(3.2, lip + 19, UP_X), P(0, lip + 28, UP_X), P(-2.2, lip + 18, UP_X), P(-0.6, lip + 14, UP_X), P(1, lip + 18, UP_X)], (196, 26, 46))
            l.poly([P(2.8, low - 13, LOW_X), P(0, low - 19, LOW_X), P(-2.4, low - 12, LOW_X), P(0, low - 10, LOW_X)], (196, 26, 46))
    return l.arr()

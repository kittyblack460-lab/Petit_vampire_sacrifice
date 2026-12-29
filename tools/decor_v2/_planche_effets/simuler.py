"""Simulation (controle visuel seulement) des rayons de lune, de l'eclaircissement, de la pluie et de la Lune de Sang
sur une capture du jeu. simuler.py CAPTURE cx cy demi_hauteur ANCIENNE_AMBIANCE NOUVELLE_AMBIANCE SOL SORTIE [pluie|sang]"""
import sys, os, math, random
import numpy as np
from PIL import Image
D = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'); A = lambda n: np.asarray(Image.open(f'{D}/{n}/out/{n}.png').convert('RGBA')).astype(np.float32) / 255
ref, cx, cy, hh = sys.argv[1], *map(float, sys.argv[2:5]); old, new = (np.array([float(v) for v in s.split(',')]) for s in sys.argv[5:7]); sol = float(sys.argv[7]); out = sys.argv[8]; mode = (sys.argv[9:] + [''])[0]
im = np.asarray(Image.open(ref).convert('RGB')).astype(np.float32) / 255; H, W = im.shape[:2]; s = H / (2 * hh)
Y, X = np.mgrid[0:H, 0:W]; wx = cx + (X + .5 - W / 2) / s; wy = cy - (Y + .5 - H / 2) / s
def ech(tex, u, v):
    """Echantillon bilineaire, u v de 0 a 1 (v vers le haut), 0 dehors."""
    h, w = tex.shape[:2]; x = u * w - .5; y = (1 - v) * h - .5; ok = (u > 0) & (u < 1) & (v > 0) & (v < 1); x = np.clip(x, 0, w - 1.001); y = np.clip(y, 0, h - 1.001)
    i, j = x.astype(int), y.astype(int); f, g = (x - i)[..., None], (y - j)[..., None]
    return ((tex[j, i] * (1 - f) + tex[j, i + 1] * f) * (1 - g) + (tex[j + 1, i] * (1 - f) + tex[j + 1, i + 1] * f) * g) * ok[..., None]
def quad(tex, x, y, w, h, rot, px=.5, py=.5):
    c, z = math.cos(math.radians(rot)), math.sin(math.radians(rot)); dx, dy = wx - x, wy - y
    return ech(tex, (dx * c + dy * z) / w + px, (-dx * z + dy * c) / h + py)
def ecran(im, c): return im + np.clip(c, 0, 1) * (1 - im)
def sur(im, q, a=1): k = q[..., 3:] * a; return im * (1 - k) + q[..., :3] * k
im = im / old * new * sol
SITES = [(39.5,47.3),(64.45,47.3),(39.5,27.2),(64.45,27.2),(30.61,44.3),(73.34,44.3),(37.19,12.6),(66.76,12.6),(34.07,25.3),(69.88,25.3),(46.4,33.2),(58.6,41.0),(51.6,20.4),(52.4,53.8)]
if mode == 'sang':
    v = np.array([128, 6, 43]) / 255 * new; im = im * .58 + v * .42
R, F = A('rayon_lune'), A('flaque_lune'); teinte = np.array([.62, .78, 1.0]) if mode != 'sang' else np.array([1.0, .20, .30]); f = {'': 1, 'pluie': .12, 'sang': .8}[mode]; ANG = -27; total = np.zeros_like(im)
for i, (x, y) in enumerate(SITES):
    g = (i * .618) % 1; k = f * (.62 + .38 * ((i * .382) % 1)); w = 3.6 + 1.2 * g; L = 13 + 3 * g
    im = ecran(im, quad(F, x, y, w * 1.5, w * .86, 0)[..., 3:] * teinte * .36 * k)
    d2 = ((wx - x) / (w * .75)) ** 2 + ((wy - y) / (w * .46)) ** 2; im *= 1 + .29 * k * np.exp(-3 * d2)[..., None] * teinte
    a = R[:, 256 * (i % 3):256 * (i % 3) + 256]; b = R[:, 256 * ((i + 1) % 3):256 * ((i + 1) % 3) + 256]
    total = 1 - (1 - total) * (1 - (quad(a, x, y, w * 2, L * 256 / 246, ANG, .5, .06)[..., 3:] * .6 + quad(b, x, y, w * 2, L * 256 / 246, ANG, .5, .06)[..., 3:] * .4) * teinte * .62 * k)
im = ecran(im, total); P = A('poussiere'); rnd = random.Random(2)
for i, (x, y) in enumerate(SITES):
    for j in range(5):
        h = rnd.uniform(.6, 9); u = rnd.uniform(-1.2, 1.2); a = math.radians(-ANG); fr = rnd.randrange(6); im = sur(im, quad(P[:, 60 * fr:60 * fr + 60], x + h * math.sin(a) + u * math.cos(a), y + h * math.cos(a) - u * math.sin(a), 1.2, 1.2, 0), .8 * f)
if mode:
    sang = mode == 'sang'; G = A('goutte_pluie_sang' if sang else 'goutte_pluie'); S = A('eclaboussure_sang' if sang else 'eclaboussure'); T = A('tache_sang'); O = Image.fromarray((np.clip(im, 0, 1) * 255).astype('uint8')).convert('RGBA'); ang = -14 if sang else -16; amb = np.append(np.minimum(new, 1.0), 1)
    dens = .86 if sang else .62; hw = W / 2 / s + 2
    def poser(tex, x, y, sc, rot, px, py, al):
        t = Image.fromarray((np.clip(tex * amb, 0, 1) * 255).astype('uint8')); n = int(60 * s / 37.5 * sc); t = t.resize((n, int(n)), 1); 
        if rot: t = t.rotate(rot, 2, center=(px * n, (1 - py) * n))
        q = np.asarray(t).copy(); q[..., 3] = (q[..., 3] * al).astype('uint8'); t = Image.fromarray(q); X0 = int(W / 2 + (x - cx) * s - px * n); Y0 = int(H / 2 - (y - cy) * s - (1 - py) * n)
        O.alpha_composite(t, (max(0, X0), max(0, Y0)), (max(0, -X0), max(0, -Y0))) if X0 < W and Y0 < H and X0 > -n and Y0 > -n else None
    if sang:
        for _ in range(60): poser(T[:, 60 * rnd.randrange(4):][:, :60], cx + rnd.uniform(-hw, hw), cy + rnd.uniform(-hh, hh), rnd.uniform(.7, 1), 0, .5, .5, rnd.uniform(.3, .8))
    for _ in range(int(115 * dens)): poser(S[:, 60 * rnd.randrange(6):][:, :60], cx + rnd.uniform(-hw, hw), cy + rnd.uniform(-hh, hh), rnd.choice((.6, .8, 1)), 0, .5, 22 / 60, .85)
    for couche, n, al, sc in ((0, 215, .68, 1), (1, 172, .95, 1), (2, 43, .50, 1.2)):
        for _ in range(int(n * dens)): poser(G[:, 60 * couche:60 * couche + 60], cx + rnd.uniform(-hw, hw), cy + rnd.uniform(-hh - 2, hh + 2), sc, ang, .5, 5 / 60, al)
    im = np.asarray(O.convert('RGB')) / 255
im = np.clip(im, 0, 1); g = (im[..., 0] * .299 + im[..., 1] * .587 + im[..., 2] * .114) * 255; g0 = np.asarray(Image.open(ref).convert('L')); print(out.split('/')[-1], 'mediane %.0f -> %.0f, 10e centile %.0f -> %.0f, 99e %.0f' % (np.median(g0), np.median(g), np.percentile(g0, 10), np.percentile(g, 10), np.percentile(g, 99)))
Image.fromarray((im * 255).astype('uint8')).save(out)

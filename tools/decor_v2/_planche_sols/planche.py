"""Planche de controle finale : place entiere aux tailles du jeu, en clair et de nuit, puis l'autel aux 4 paliers. Assemblage PIL seulement."""
import math, numpy as np; from PIL import Image
from place import *
E = R + '/Builds/sprites/persos_v2/_ref_ennemis/'
def ennemi(n, ppu, f='walk_1'): i = Image.open(f'{E}{n}/{f}.png').convert('RGBA'); k = U / ppu; return i.resize((round(i.width * k), round(i.height * k)), 0)
halo = ouvre('halo_rond'); ombre = ouvre('ombre_longue')
def teinte(a, rgb, k): b = np.asarray(a).astype(float).copy(); b[..., :3] = rgb; b[..., 3] *= k; return Image.fromarray(b.round().astype(np.uint8))
def nuit(p, lum, joueurs=(), amb=(.70, .73, 1.0)):
    """Meme calcul que decor_v2/_pilote/scene.py, ambiance eclaircie de 20 %."""
    n = np.zeros((p.H, p.W, 3)) + np.array(amb); air = np.zeros_like(n)
    def ch(c, x, y, w, h, rgb, k):
        a = np.asarray(halo.resize((w, h), Image.BICUBIC)).astype(float)[..., 3:] / 255; X, Y = round(p.px(x, y)[0] - w / 2), round(p.px(x, y)[1] - h / 2); x0, y0, x1, y1 = max(0, X), max(0, Y), min(p.W, X + w), min(p.H, Y + h)
        if x1 > x0 and y1 > y0: c[y0:y1, x0:x1] += a[y0 - Y:y1 - Y, x0 - X:x1 - X] * k * np.array(rgb)
    for x, y, w, rgb, k, a in lum: ch(n, x, y, w, round(w * .8), rgb, k); ch(air, x, y, w // 2, w // 2, [255 * c for c in rgb], a)
    for x, y in joueurs: ch(n, x, y + .6, 260, 220, (.42, .42, .55), 1)
    s = np.asarray(p.im.convert('RGB')).astype(float) * n.clip(0, 1.35); return Image.fromarray((255 - (255 - s.clip(0, 255)) * (1 - air / 255).clip(0, 1)).clip(0, 255).round().astype(np.uint8))
def bougies(p, x, y, k): return [(x + 2.95 * math.cos(a), y + 2.95 * math.sin(a) + .75, 150, (1, .6, .3), k, .28) for a in [i * math.pi / 4 + math.pi / 8 for i in range(8)]]
def personnages(p, l):
    for im, x, y, pied in l: s = round(256 * .32); o = teinte(ombre.resize((s, s)), (13, 5, 20), .55); p.pose(o, x + (s / 2 - 224 * .32) / U, y - (s / 2 - 32 * .32) / U)
    for im, x, y, pied in sorted(l, key=lambda q: -q[2]): p.perso(im, x, y, pied)
if __name__ == '__main__':
    p = Place(); p.sols(); p.anneau(); p.autel(1, t=1)
    for k in range(9): p.pose(case('dalle_sentier', k % 8), -15.4 + k * 1.05, 11.4 - .8 * math.sin(k * .7)) if k < 6 else None
    p.pose(case('medaillon', 2), 0, -11.6)
    gens = [(vampire(), -2.2, -5.9, 6), (ennemi('werewolf', 25), 3.0, -6.6, 3), (ennemi('hunter', 28), -7.4, 2.2, 2), (ennemi('exorcist', 25), 7.6, 4.2, 3)]; personnages(p, gens); p.im.convert('RGB').save(S + '/_planche_clair.png')
    n = nuit(p, bougies(p, 0, 0, .55) + [(0, 0, 560, (.9, .25, .35), .5, .10)], [(-2.2, -5.9)]); n.save(S + '/_planche.png')
    q = Place(1360, 760, 340, 190); q.nappe(ouvre('tile_parvis'), -12, -18, 30, 8); L = []
    for k in range(4):
        x, y = (0, 0) if k < 1 else (18.1, 0) if k == 1 else (0, -10.1) if k == 2 else (18.1, -10.1)
    im = Image.new('RGB', (1440, 1440))
    for k in range(4):
        q = Place(720, 720); q.im.paste(fond('tile_parvis', 720, 720)); q.anneau(); q.autel(k, noeuds=(0, 0, 4, 8)[k], t=k * 1.3); personnages(q, [(vampire(), 1.6, -6.4, 6), (ennemi('werewolf', 25), -4.6, -4.6, 3)][:2 if k < 3 else 1])
        L = [(0, 0, 420, (.9, .25, .35), .3 + .15 * k, .05 + .05 * k)] + (bougies(q, 0, 0, .55) if k else []); im.paste(nuit(q, L, [(1.6, -6.4)]), (k % 2 * 720, k // 2 * 720))
    im.save(S + '/_planche_autel_paliers.png')

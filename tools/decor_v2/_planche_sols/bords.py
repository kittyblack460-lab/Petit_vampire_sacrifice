"""Bords des allees et bordure du parvis, dans un repere local (s le long du bord, t vers l'herbe) puis tournes ou retournes."""
import math, random
import spritekit as sk, decorkit as dk, commun as cm
PAL = cm.palette(); PAL['colors'].update({n: {'hex': h} for n, h in (('paveA', '3B3250'), ('paveB', '443958'), ('paveC', '4B3F62'), ('paveH', '6A5C88'))})
pierre = lambda plat, haut: [[-1, 'pave1'], [-.2, 'pave3'], [.3, plat], [.62, 'pave6' if haut == 'pave7' else 'pave7'], [.9, haut]]
PAVES = [pierre('paveA', 'pave7'), pierre('paveB', 'pave7'), pierre('paveC', 'paveH')]
# margelle : pierre plus claire que le parvis, meme famille violette
PAL['colors'].update({n: {'hex': h} for n, h in (('marge0', '2C2342'), ('marge1', '4C4169'), ('marge2', '5A4D79'), ('marge3', '75679A'), ('marge4', '9587B3'))})
MARGE = [[-1, 'pave1'], [-.35, 'marge0'], [.0, 'marge1'], [.35, 'marge2'], [.62, 'marge3'], [.92, 'marge4']]; MARCHE = [[-1, 'pave1'], [-.35, 'pave2'], [.0, 'pave3'], [.35, 'marge1'], [.62, 'marge2'], [.92, 'marge3']]

class Pose(dk.Pile):
    """Pile dont chaque face passe par une transformation du plan ; le sens des faces est toujours remis vers le haut."""
    def __init__(self, mats, f): super().__init__(mats); self.tf = f
    def face(self, pts, mat=0, normal=None): super().face(cm._haut([(*self.tf(p[0], p[1]), p[2]) for p in pts]), mat, normal)
tourne = lambda k: {0: lambda x, y: (x, y), 1: lambda x, y: (-y, x), 2: lambda x, y: (-x, -y), 3: lambda x, y: (y, -x)}[k % 4]      # quarts de tour dans le sens direct
ident = tourne(0)

def brin(pile, rnd, x, y, lon, lar, ang, z, mat):
    dx, dy = math.sin(ang), math.cos(ang); px, py = dy * lar / 2, -dx * lar / 2
    pile.face([(x - px, y - py, z), (x + px, y + py, z), (x + dx * lon * .6 + px * .9, y + dy * lon * .6 + py * .9, z), (x + dx * lon, y + dy * lon, z), (x + dx * lon * .6 - px * .9, y + dy * lon * .6 - py * .9, z)], mat)

def decoupe(rnd, s0, s1, ferme=True):
    """Bord de pavage decoupe : paves serres contre l'allee, plus ou moins longs, trous d'herbe, quelques-uns a demi enfouis, un isole. Rend [(s, t, l, h, ton, enfoui)]."""
    out = []; s = s0; avant = 0; loin = 0
    while s < s1 - 9:
        l = min(rnd.choice((13, 17, 21, 25, 29)), s1 - s); l = l if s1 - s - l > 9 else s1 - s
        fin = rnd.choice([q for q in (-5, 0, 3, 7, 11, 15) if abs(q - avant) > 2]); avant = fin
        if fin > -5: out.append((s + l / 2, (fin - 13) / 2, l - 1.6, fin + 13, rnd.choice((0, 1, 1, 2)), .1 + .2 * rnd.random()))
        if fin < 12 and rnd.random() < .34: h = rnd.uniform(8, 12); out.append((s + l / 2 + rnd.uniform(-3, 3), max(fin, -2) + 1.5 + h / 2, min(l - 2, rnd.uniform(11, 19)), h, rnd.choice((0, 0, 1)), .75))
        if loin < 1 and s > (s0 + s1) / 2 - 30 and rnd.random() < .4: loin += 1; out.append((s, rnd.uniform(24, 29), rnd.uniform(9, 13), rnd.uniform(8, 10), 0, .7))
        s += l
    return out

def lisiere(nom, d, zone, pierres, rnd, per=None, bruit=0, touffes=(), cerne=1.6):
    """L'herbe mange le bord du pave. d(x, y) = distance vers l'herbe (0 = limite exacte, negatif = pave), en repere image.
    zone : (x0, y0, x1, y1) ; pierres : [(x, y, l, h, ton)] ; per = (px, py) decalage de repetition."""
    terre = dk.Pile(['terre2', 'terre3']); herbe = dk.Pile(['herbe2', 'herbe3', 'herbe4', 'herbe5', 'feuille3']); pav = dk.Pile(PAVES + ['pave1', 'pave2']); W = 150
    n1 = lambda x, y: dk.loop_noise(x, y, W, W, 21, 40 + bruit) * 5.5 + dk.loop_noise(x, y, W, W, 9, 50 + bruit) * 2.5
    n2 = lambda x, y: dk.loop_noise(x, y, W, W, 27, 60 + bruit) + .5 * dk.loop_noise(x, y, W, W, 12, 61 + bruit)
    x0, y0, x1, y1 = zone; p = 2.0; ny = int((y1 - y0) / p); nx = int((x1 - x0) / p)
    for j in range(ny):
        for i in range(nx):
            x, y = x0 + (i + .5) * p, y0 + (j + .5) * p; e = d(x, y); a = e + n1(x, y); c = [(x - p / 2, y - p / 2), (x + p / 2, y - p / 2), (x + p / 2, y + p / 2), (x - p / 2, y + p / 2)]
            if e > 9: continue
            if a > -13: cm.poly(terre, c, 1, 0)
            if a > -10: cm.poly(herbe, c, 2, 1)
    lots = [(0, 0)] if not per else [(-per[0], -per[1]), (0, 0), per]
    m = [x0, y0, x1, y1]
    if per: a = 0 if per[0] else 1; m[a], m[a + 2] = -per[a] / 2, per[a] / 2
    b0 = []
    for _ in range(int((m[2] - m[0]) * (m[3] - m[1]) / 5)):      # brins : memes nappes que tile_herbe, pointes vers le haut de l'image
        x, y = rnd.uniform(m[0], m[2]), rnd.uniform(m[1], m[3]); e = d(x, y); a = e + n1(x, y)
        if a < -11 or e > 13 + n1(y, x): continue
        n = n2(x, y); b0.append((x, y, rnd.uniform(5, 8) if a < -4 else rnd.uniform(6, 10), 3, rnd.gauss(0, .3), 3 + (y0 - y) * .001, 2 if n > .02 else 0 if n < -.66 else 1))
    for x, y in touffes:
        for a, l, c in ((-.8, 7, 2), (.75, 8, 2), (-.25, 11, 3), (.3, 9, 3)): b0.append((x + a * 3.5, y, l, 2.6, a * .9, 9, c))
    for x, y, l, h, ton, *enf in pierres:
        f = dk.rough_rect(x - l / 2, y - h / 2, l, h, min(3.5, h * .28), 1.1, rnd)
        for ox, oy in lots:
            q = [(a + ox, b + oy) for a, b in f]; cm.poly(pav, dk.inset(q, -cerne), 4, 3); pav.slab(q, 4.2, 7.5, 2.1, ton)
        if enf and enf[0]:                                 # pierre a demi enfouie : l'herbe avance en nappe depuis le cote pelouse
            bout = max(d(x + i * l / 2, y + j * h / 2) for i in (-1, 1) for j in (-1, 1)); prof = enf[0] * min(h, l) * 1.25
            for _ in range(int(l * h / 2.2)):
                a, b = x + rnd.uniform(-.56, .56) * l, y + rnd.uniform(-.56, .56) * h
                if bout - d(a, b) < prof * (1 + 1.1 * dk.loop_noise(a, b, W, W, 8, 70 + bruit)): b0.append((a, b - 2.5, rnd.uniform(4, 6.5), 3, rnd.gauss(0, .3), 8.2, 2 if n2(a, b) > .02 else 1))
        for _ in range(int(l / 5)):                        # l'herbe revient sur le bas de la pierre
            b0.append((x + rnd.uniform(-.5, .5) * l, y - h / 2 - rnd.uniform(1, 4), rnd.uniform(4, 7), 2.6, rnd.gauss(0, .35), 8, rnd.choice((1, 2, 2))))
    for x, y, lon, lar, ang, z, c in b0:
        for ox, oy in lots: brin(herbe, rnd, x + ox, y + oy, lon, lar, ang, z, c)
    return [q.build(f'{nom}_{n}', 'sol') for n, q in (('terre', terre), ('herbe', herbe), ('paves', pav)) if q.f]

# ---------- margelle du parvis ----------
T = (-28, -26.5, -18, -14.5, 12.5, 16, 24.5)                # joint, petite marche, chanfrein, dessus, chanfrein, marche basse
def profil(m, seg):
    """seg(t0, z0, t1, z1, mat) pose une bande entre deux distances. mats : 0 margelle, 1 marche, 2 joint, 3 ombre."""
    seg(T[0], 0, T[1], 0, 2); seg(T[1], 1, T[1] + 1.6, 3, 1); seg(T[1] + 1.6, 3, T[2], 3, 1); seg(T[2], 3, T[3], 8.5, 0); seg(T[3], 8.5, T[4], 8.5, 0); seg(T[4], 8.5, T[5], 3, 0); seg(T[5], 3, T[6] - 1.6, 3, 1); seg(T[6] - 1.6, 3, T[6], 1, 1); seg(T[6], 0, T[6] + 1.8, 0, 3)
def droit(m, s0, s1):
    profil(m, lambda a, za, b, zb, k: m.face([(s0, a, za), (s1, a, za), (s1, b, zb), (s0, b, zb)], k))
def joint(m, s, z=9.5): m.face([(s - .75, T[1], z), (s + .75, T[1], z), (s + .75, T[6], z), (s - .75, T[6], z)], 2)
def ogive(m, s, t, l, h, z, ep=2.2):
    cm.sillon(m, [(s + x, t + y) for x, y in dk.arch(l, h, spring=h * .38, n=5)], ep, z, 0, True)
def panneau(m, s, l=42):
    """Une pierre de margelle : cadre grave, rose au milieu, deux ogives."""
    z = 9.2; a, b = T[3] + 2.6, T[4] - 2.4; cm.sillon(m, [(s - l / 2 + 4, a), (s + l / 2 - 4, a)], 1.8, z); cm.sillon(m, [(s - l / 2 + 4, b), (s + l / 2 - 4, b)], 1.8, z)
    for k in (-1, 1): ogive(m, s + k * 13, a + 3.6, 9, b - a - 6.6, z)
    c = (a + b) / 2
    for q in range(4): t = q * math.pi / 2 + math.pi / 4; cm.disque(m, *cm.pol(3.5, t, (s, c)), 3.1, z + .1, 2, 12); cm.disque(m, *cm.pol(3.5, t, (s, c)), 2.1, z + .3, 4, 10)
    cm.disque(m, s, c, 1.3, z + .5, 5, 8)
MATS = [MARGE, MARCHE, 'pave1', 'pave1', 'marge3', 'lie3', 'lie1', 'lie2', 'lie0', 'pave2']
def pile_marge(f): return Pose(MATS, f)
def des(m, x, y, r=23):
    """De de pierre des angles : bloc chanfreine, filet grave, rose cramoisie incrustee."""
    ch = lambda q, c: [(x + a, y + b) for a, b in ((q, -q + c), (q, q - c), (q - c, q), (-q + c, q), (-q, q - c), (-q, -q + c), (-q + c, -q), (q - c, -q))]
    e = [ch(r + 1.8, 6.5), ch(r, 6), ch(r - 2, 5.6), ch(r - 4.5, 5), ch(r - 8, 4)]
    cm.poly(m, e[0], 9.6, 2); cm.bande(m, e[1], e[2], 10, 12, 0); cm.bande(m, e[2], e[3], 12, 15.5, 0); cm.poly(m, e[3], 15.5, 0); cm.sillon(m, e[4], 2.2, 16, 0, True)
    cm.disque(m, x, y, 11.6, 16.2, 8, 24); cm.rose(m, x, y, 13, 17, (8, 7, 5), math.pi / 2, ((1, 5, .62), (.5, 5, .55)))
def eclats(m, rnd, s0, s1, n):
    for _ in range(n):
        s, t = rnd.uniform(s0, s1), rnd.choice((rnd.uniform(T[3], T[4]), rnd.uniform(T[5], T[6]), rnd.uniform(T[1] + 2, T[2]))); cm.mousse(m, rnd, s, t, rnd.uniform(1, 1.9), 10, 9)
def herbe_au_pied(nom, f, rnd, pos, per=0):
    """Brins au pied de la marche basse. pos : [(s, t)]. Les brins montent toujours vers le haut de l'image."""
    v = dk.Pile(['herbe2', 'herbe3', 'herbe4', 'herbe5'])
    for s, t in pos:
        g = [(rnd.uniform(-4, 4), rnd.uniform(-2, 2), rnd.uniform(4, 7.5), rnd.gauss(0, .4), rnd.choice((1, 2, 2, 3))) for _ in range(5)]
        for o in ((-per, 0, per) if per else (0,)):
            x, y = f(s + o, t)
            for a, b, l, an, c in g: brin(v, rnd, x + a, y + b - 3, l, 2.7, an, 11, c)
    return v.build(nom, 'sol')
def seuil(m, s0, s1):
    """Dalles de passage, a fleur de sol, entre deux des : la ou l'allee entre sur le parvis."""
    for a, za, b, zb, k in ((-16, 0, -14.5, 0, 2), (-14.5, 1, -12.5, 3, 1), (-12.5, 3, 12.5, 3, 1), (12.5, 3, 14.5, 1, 1), (14.5, 0, 16, 0, 2)): m.face([(s0, a, za), (s1, a, za), (s1, b, zb), (s0, b, zb)], k)
def seuil_dalle(m, s, rnd):
    z = 4; m.face([(s - 21.75, -14.5, z), (s - 20.25, -14.5, z), (s - 20.25, 14.5, z), (s - 21.75, 14.5, z)], 2)
    for t in (-8.5, 8.5): cm.sillon(m, [(s - 17, t), (s + 17, t)], 1.8, z, 1)
    for a in range(4): cm.poly(m, cm.place([(0, 0), (2.4, 3), (0, 6.5), (-2.4, 3)], s, 0, a * math.pi / 2), z + .2, 0)
    for _ in range(2): cm.mousse(m, rnd, s + rnd.uniform(-17, 17), rnd.uniform(-11, 11), rnd.uniform(1, 1.7), 5, 9)

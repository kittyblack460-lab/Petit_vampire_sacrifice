"""Outils communs aux sols et a l'autel : gravures en creux, anneaux, runes, roses, dallage. 1 unite = 1 px, vue du dessus."""
import math, random
import spritekit as sk, decorkit as dk

def palette():
    """Palette decor, plus quelques teintes intermediaires des dalles (entre pave et ardoise) : meme famille, contraste faible."""
    p = sk._palette('decor')
    for n, h in (('dalle0', '3A2F54'), ('dalle1', '40355C'), ('dalle2', '473B65'), ('dalle3', '5A4D7A'), ('dalle4', '6E6091'), ('lie0', '321833'), ('lie1', '481E3F'), ('lie2', '5C2A4C'), ('lie3', '743A5E')): p['colors'][n] = {'hex': h}
    for k in range(3): p['ramps']['dalle_' + 'abc'[k]] = [[-1, 'pave1'], [-.2, 'pave3'], [.3, f'dalle{k}'], [.66, 'dalle3'], [.93, 'dalle4']]
    return p

def pol(r, a, c=(0, 0)): return (c[0] + r * math.cos(a), c[1] + r * math.sin(a))
def arc(r, a0, a1, c=(0, 0), pas=2.5):
    n = max(2, int(abs(a1 - a0) * r / pas)); return [pol(r, a0 + (a1 - a0) * i / n, c) for i in range(n + 1)]
def cercle(r, c=(0, 0), pas=2.5): return arc(r, 0, 2 * math.pi, c, pas)[:-1]
def octo(d, c=(0, 0), n=8, tour=None):
    """Polygone regulier a n cotes, d = distance du centre aux cotes ; un cote a plat en haut."""
    a0 = math.pi / n if tour is None else tour; return [pol(d / math.cos(math.pi / n), a0 + 2 * math.pi * k / n, c) for k in range(n)]
def place(pts, x=0, y=0, ang=0, s=1): c, d = math.cos(ang) * s, math.sin(ang) * s; return [(x + p[0] * c - p[1] * d, y + p[0] * d + p[1] * c) for p in pts]

def _cotes(pts, l, ferme):
    """points decales de l a gauche et a droite d'une ligne, avec angles propres"""
    n = len(pts); g, d = [], []
    for i in range(n):
        a = pts[i - 1] if ferme or i else pts[i]; b = pts[(i + 1) % n] if ferme or i < n - 1 else pts[i]; p = pts[i]
        def nor(u, v): x, y = v[0] - u[0], v[1] - u[1]; k = math.hypot(x, y) or 1; return (-y / k, x / k)
        n1 = nor(a, p) if a != p else nor(p, b); n2 = nor(p, b) if b != p else n1; m = (n1[0] + n2[0], n1[1] + n2[1]); k = l / max(.5, 1 + n1[0] * n2[0] + n1[1] * n2[1])
        g.append((p[0] + m[0] * k, p[1] + m[1] * k)); d.append((p[0] - m[0] * k, p[1] - m[1] * k))
    return g, d
def _haut(f): 
    s = sum(f[i][0] * f[(i + 1) % len(f)][1] - f[(i + 1) % len(f)][0] * f[i][1] for i in range(len(f))); return f if s > 0 else f[::-1]
def trait(pile, pts, l, z, mat=0, ferme=False):
    """Ruban plat de largeur l."""
    g, d = _cotes(pts, l / 2, ferme); n = len(pts)
    for i in range(n if ferme else n - 1): j = (i + 1) % n; pile.face(_haut([(*d[i], z), (*d[j], z), (*g[j], z), (*g[i], z)]), mat)
def sillon(pile, pts, l, z, mat=0, ferme=False, creux=1.6):
    """Gravure en V posee juste au-dessus de la face : un bord eclaire, un bord sombre. creux < 0 = nervure en relief."""
    g, d = _cotes(pts, l / 2, ferme); n = len(pts); h, b = (z + creux, z) if creux > 0 else (z, z - creux)
    for i in range(n if ferme else n - 1):
        j = (i + 1) % n
        for c in (g, d): pile.face(_haut([(*c[i], h), (*c[j], h), (*pts[j], b), (*pts[i], b)]), mat)
def couronne(pile, r0, r1, z, mat=0, c=(0, 0), z1=None, n=180):
    """Anneau plat de r0 a r1 (ou en pente si z1 est donne)."""
    for i in range(n):
        a, b = 2 * math.pi * i / n, 2 * math.pi * (i + 1) / n; pile.face([(*pol(r0, a, c), z), (*pol(r1, a, c), z if z1 is None else z1), (*pol(r1, b, c), z if z1 is None else z1), (*pol(r0, b, c), z)], mat)
def bande(pile, ext, inte, z0, z1, mat=0, saut=()):
    """Surface entre deux contours de meme nombre de points (z0 dehors, z1 dedans)."""
    n = len(ext)
    for i in range(n):
        if i in saut: continue
        j = (i + 1) % n; pile.face(_haut([(*ext[i], z0), (*ext[j], z0), (*inte[j], z1), (*inte[i], z1)]), mat)
def poly(pile, pts, z, mat=0): pile.face([(x, y, z) for x, y in _haut(pts)], mat)
def disque(pile, x, y, r, z, mat=0, n=16): poly(pile, cercle_n(r, (x, y), n), z, mat)
def cercle_n(r, c, n): return [pol(r, 2 * math.pi * (i + .5) / n, c) for i in range(n)]

# runes : traits dans une case de 2 de large (-1..1) et 2 de haut
RUNES = [[[(-.6, -1), (-.6, 1), (.6, .3), (-.6, -.2)]], [[(-.7, -1), (-.7, 1)], [(-.7, .9), (.7, .2)], [(-.7, .2), (.7, -.5)]],
         [[(0, -1), (0, 1)], [(-.7, 1), (0, .3), (.7, 1)]], [[(-.7, 1), (.7, -1)], [(.7, 1), (-.7, -1)], [(-.8, 0), (.8, 0)]],
         [[(-.6, -1), (-.6, 1), (.6, .1), (.6, -1)]], [[(0, 1), (.7, .3), (0, -.4), (-.7, .3), (0, 1)], [(0, -.4), (-.6, -1)], [(0, -.4), (.6, -1)]],
         [[(-.7, -1), (0, 1), (.7, -1)], [(-.4, -.2), (.4, -.2)]], [[(.6, 1), (-.6, .3), (.6, -.3), (-.6, -1)]],
         [[(0, -1), (0, 1)], [(-.7, .5), (.7, .5)], [(-.5, -.3), (.5, -.3)]], [[(-.7, 1), (-.7, -1)], [(.7, 1), (.7, -1)], [(-.7, .5), (.7, -.4)]],
         [[(0, -1), (0, .1), (-.7, 1)], [(0, .1), (.7, 1)]], [[(-.7, .1), (0, 1), (.7, .1)], [(0, 1), (0, -1)], [(-.5, -.6), (.5, -.6)]]]
def rune(k, x, y, ang, s): return [place(t, x, y, ang, s) for t in RUNES[k % len(RUNES)]]

def rose(pile, x, y, r, z, mats=(0, 1, 2), tour=0, rangs=((1, 5, .56), (.66, 5, .5), (.34, 3, .5))):
    """Rose vue du dessus : rangs de petales, sans cote eclaire (elle peut tourner). mats : sombre, moyen, clair."""
    for k, (d, n, l) in enumerate(rangs):
        for i in range(n):
            a = tour + 2 * math.pi * (i + .5 * k) / n; c = pol(r * d * .52, a, (x, y)); q = r * d * l
            for e, m in ((1, mats[0]), (.8, mats[1]), (.42, mats[2])):
                o = pol(q * (1 - e) * .8, a, c); poly(pile, [(o[0] + q * e * (math.cos(t) * math.cos(a) * .82 - math.sin(t) * math.sin(a) * 1.08), o[1] + q * e * (math.cos(t) * math.sin(a) * .82 + math.sin(t) * math.cos(a) * 1.08)) for t in [j * math.pi / 8 for j in range(16)]], z + k * .5 + i * .06 + (1 - e) * .04, m)
    disque(pile, x, y, r * .13, z + 2.2, mats[0])

def fissure(pile, rnd, x, y, a, lon, z, mat=0, l=1.9, pas=4):
    """Fente brisee, fine aux deux bouts."""
    p = [(x, y)]; n = max(3, int(lon / pas))
    base = a
    for i in range(n): a = base + rnd.uniform(-.8, .8); p.append((p[-1][0] + pas * math.cos(a), p[-1][1] + pas * math.sin(a)))
    sillon(pile, p, l, z, mat); return p
def mousse(pile, rnd, x, y, s, z, mat=0):
    t = rnd.random() * 6; poly(pile, [(x + s * rnd.uniform(.75, 1.1) * math.cos(k * 1.047 + t), y + s * .85 * rnd.uniform(.75, 1.1) * math.sin(k * 1.047 + t)) for k in range(6)], z, mat)

def opus(nc, nl, tailles, fixes, rnd, essais=16000):
    """Dallage noble : grandes dalles posees sans croix ni longue ligne droite, avec des dalles imposees. Rend [(col, lig, l, h)]."""
    mieux = None
    for _ in range(essais):
        pris = {}; out = []; rate = 0
        def pose(x, y, w, h):
            for j in range(h):
                for i in range(w): pris[(x + i) % nc, (y + j) % nl] = len(out)
            out.append((x, y, w, h))
        for f in fixes: pose(*f)
        ordre = [(x, y) for y in range(nl) for x in range(nc)]; bord = [(nc - 1, y) for y in range(nl)] + [(x, nl - 1) for x in range(nc)]; rnd.shuffle(bord)
        for x, y in bord + ordre:
                if (x, y) in pris: continue
                ok = [(w, h, p) for w, h, p in tailles if all(((x + i) % nc, (y + j) % nl) not in pris for j in range(h) for i in range(w))]
                w, h, p = rnd.choices(ok, [p for *_, p in ok])[0]; pose(x, y, w, h)
        def ligne(cle, n, m):                              # plus long joint droit
            best = 0
            for a in range(n):
                run = 0
                for b in range(2 * m):
                    run = run + 1 if cle(a, b % m) else 0; best = max(best, run)
            return best
        v = ligne(lambda x, y: pris[x, y] != pris[(x - 1) % nc, y], nc, nl); u = ligne(lambda y, x: pris[x, y] != pris[x, (y - 1) % nl], nl, nc)
        croix = sum(len({pris[x, y], pris[(x - 1) % nc, y], pris[x, (y - 1) % nl], pris[(x - 1) % nc, (y - 1) % nl]}) == 4 for x in range(nc) for y in range(nl))
        note = croix * 2 + max(u, v) * 3 + 1.2 * sum(w * h == 1 for _, _, w, h in out)
        if mieux is None or note < mieux[0]: mieux = (note, list(out), croix, u, v)
    print('NOTE opus', mieux[0], 'croix', mieux[2], 'joints', mieux[3], mieux[4]); return mieux[1]

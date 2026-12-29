#!/usr/bin/env python3
"""Coeurs dans les yeux des etudiantes charmees : dessins partages par fille.py, coeurs_designs.py et la planche du battement.
Usage : coeurs.py SORTIE  -> planche coeurs_yeux.png (gros coeurs du battement, une ligne par dessin)."""
COULEURS = {'#': (240, 56, 110), 'E': (255, 255, 254), 'c': (255, 154, 184), 'm': (200, 30, 90), 'O': (22, 8, 30)}
FORMES = {
 6: ['##..##', '######', '######', '.####.', '..##..'],
 7: ['.##.##.', '#######', '#######', '.#####.', '..###..', '...#...'],
 8: ['.##..##.', '########', '########', '########', '.######.', '..####..', '...##...'],
 9: ['.##...##.', '####.####', '#########', '#########', '.#######.', '..#####..', '...###...', '....#....'],
 10: ['.###..###.', '##########', '##########', '##########', '##########', '.########.', '..######..', '...####...', '....##....'],
 11: ['.###...###.', '#####.#####', '###########', '###########', '###########', '.#########.', '..#######..', '...#####...', '....###....', '.....#.....'],
 12: ['.####..####.'] + ['############'] * 5 + ['.##########.', '..########..', '...######...', '....####....', '.....##.....'],
 13: ['.####...####.', '######.######'] + ['#############'] * 4 + ['.###########.', '..#########..', '...#######...', '....#####....', '.....###.....', '......#......'],
}

def coeur(w):
    """Coeur ombre de w pixels de large : reflet en haut a gauche, ombre a droite et en bas."""
    g = [list(l) for l in FORMES[w]]; n = len(g)
    for i, l in enumerate(g):
        p = [j for j, c in enumerate(l) if c == '#']
        for j in p[len(p) - (1 if i < n // 2 else 2):]: l[j] = 'm'
    g[1][1] = 'E'
    if w >= 8: g[1][2] = g[2][1] = 'E'
    if w >= 9: g[1][3] = g[3][1] = 'c'
    return [''.join(l) for l in g]

def contour(l):
    """Ajoute un trait sombre d'un pixel autour du dessin."""
    w = len(l[0]); g = ['.' * (w + 2)] + ['.' + x + '.' for x in l] + ['.' * (w + 2)]
    v = lambda i, j: 0 <= i < len(g) and 0 <= j < w + 2 and g[i][j] != '.'
    return [''.join(c if c != '.' else 'O' if v(i - 1, j) or v(i + 1, j) or v(i, j - 1) or v(i, j + 1) else '.' for j, c in enumerate(x)) for i, x in enumerate(g)]

# Par dessin : coeurs au repos, puis gros coeurs du battement (largeur, gauche, haut), mesures depuis le coin du coeur proche au repos.
# L'ordre des lignes est celui de CharmHeartEyes.cs.
YEUX = {
 'v2':       ([(9, 0, 0), (8, 12, 0)], [(11, -1, -1), (10, 11, -1)]),
 'a':        ([(8, 0, 0)], [(10, -1, -1)]),
 'b':        ([(7, 0, 0), (7, 8, 0)], [(8, -1, -1), (8, 8, -1)]),
 'c':        ([(11, 0, 0), (10, 16, 0)], [(13, -1, -1), (12, 15, -1)]),
 'original': ([(7, 0, 0), (7, 9, 0)], [(8, -1, -1), (8, 9, -1)]),
 'original_cote': ([(7, 0, 0)], [(8, -1, -1)]),
}
SANS_TRAIT = ('original', 'original_cote')
CASE = (40, 20); REFLET = (10, 6)                                                # le reflet du coeur au repos tombe toujours sur ce pixel

def planche(sortie):
    from PIL import Image
    im = Image.new('RGBA', (CASE[0], CASE[1] * len(YEUX)))
    for r, (nom, (_, gros)) in enumerate(YEUX.items()):
        for w, x, y in gros:
            nu = nom in SANS_TRAIT; d = coeur(w) if nu else contour(coeur(w)); e = 0 if nu else 1
            for i, ligne in enumerate(d):
                for j, ch in enumerate(ligne):
                    px, py = REFLET[0] - 1 + x + j - e, REFLET[1] - 1 + y + i - e
                    if ch == '.': continue
                    assert 0 <= px < CASE[0] and 0 <= py < CASE[1], (nom, px, py)
                    im.putpixel((px, r * CASE[1] + py), COULEURS[ch] + (255,))
    im.save(sortie)

if __name__ == '__main__':
    import sys; planche(sys.argv[1])

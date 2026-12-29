# Terrain de sport gothique trace a la craie sur l'herbe : lignes de 4 a 5 px usees, chauve-souris au centre, buts en ogive. 512 x 344, vue du dessus, fond transparent.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_v3_sols'))
from commun3 import *
W, H = 512, 344; sk.new(px=(W, H), palette=palette()); rnd = random.Random(5); X, Y = 236, 152
herbe = dk.Pile(['usee0', 'usee1', 'usee2', 'herbe4', 'terre3'])
for cx, cy, rx, ry, g in ((-188, -4, 34, 42, 3), (190, 6, 32, 40, 8), (34, -88, 44, 22, 14)):      # herbe fatiguee devant les buts et pres du centre
    for _ in range(int(rx * ry * 1.9)):
        x, y = rnd.uniform(-1.4, 1.4) * rx, rnd.uniform(-1.4, 1.4) * ry; d = bosse(x, y, rx, ry, g, 15, .38)
        if d > 1 or (d > .78 and rnd.random() < .55): continue
        brin(herbe, cx + x, cy + y - 3, rnd.uniform(5, 8), 3, rnd.gauss(0, .35), 1 + (1 - d) * .5, 0 if d > .62 else 1 if d > .3 or rnd.random() < .6 else 2)
craie = dk.Pile(['craie0', 'craie1', 'craie2'])
usure = lambda x, y: dk.loop_noise(x + 256, y + 256, 512, 512, 34, 7) + .6 * dk.loop_noise(x + 256, y + 256, 512, 512, 9, 19)
def grain(x, y, r, moins=0):                                        # une touche de craie ; absente ou grise la ou le trait est use
    n = usure(x, y) + rnd.gauss(0, .16) - moins
    if n < -.72: return
    cm.poly(craie, galet(rnd, x, y, r, 1, 6, .12), 2 + min(1, max(0, n + .7)) , 0 if n < -.42 else 1 if n < .12 else 2)
def ligne(pts, l=4.6, ferme=False):
    pts = pts + pts[:1] if ferme else pts
    for (a, b), (c, d) in zip(pts, pts[1:]):
        n = max(1, int(math.hypot(c - a, d - b) / 1.1)); ux, uy = (c - a) / n, (d - b) / n; k = math.hypot(ux, uy) or 1
        for i in range(n + 1):
            for s in (-1, 0, 1): grain(a + ux * i - uy / k * s * (l / 2 - 1.25), b + uy * i + ux / k * s * (l / 2 - 1.25), 1.35)
R = 62; T = math.asin(1)
ligne([(-X, -Y), (X, -Y), (X, Y), (-X, Y)], 5, True); ligne([(0, R), (0, Y)]); ligne([(0, -R), (0, -Y)]); ligne(cm.cercle(R), 4.6, True)
for s in (-1, 1):
    og = [(s * (X - z), x) for x, z in dk.arch(136, 92, spring=22, n=12)]; ligne(og[1:] + og[:1])                 # surface de but en ogive couchee
    ligne([(s * (X - 22), -34), (s * (X - 22), 34)], 4); ligne([(s * X, 34), (s * (X - 22), 34)], 4); ligne([(s * X, -34), (s * (X - 22), -34)], 4)
    for t in (-1, 1): ligne([(s * X, t * (Y - 20)), (s * (X - 11), t * (Y - 11)), (s * (X - 20), t * Y)], 4)
# chauve-souris stylisee, pleine : demi-silhouette puis miroir
demi = [(0, 15), (4, 16), (9, 25), (11, 14), (10.5, 7), (8, 3), (14, 6), (22, 16), (34, 22), (53, 20), (47, 9), (46, -6), (38, 1), (32, -10), (25, -2), (17, -10), (11, -6), (7, -17), (0, -24)]
bat = demi + [(-x, y) for x, y in demi[-2:0:-1]]
def dedans(x, y, p):
    k = False
    for (a, b), (c, d) in zip(p, p[1:] + p[:1]):
        if (b > y) != (d > y) and x < (c - a) * (y - b) / (d - b) + a: k = not k
    return k
for i in range(-54, 55):
    for j in range(-28, 29):
        if dedans(i, j, bat) and not (abs(abs(i) - 4.5) < 1.6 and abs(j - 10) < 1.6): grain(i, j, 1.05, .22)
brins = dk.Pile(['herbe4', 'herbe5', 'herbe3'])
for _ in range(150):                                       # des brins repassent sur les traits : la craie est dans l'herbe
    t = rnd.random(); x, y = rnd.choice(((rnd.uniform(-X, X), rnd.choice((-Y, Y))), (rnd.choice((-X, 0, X)), rnd.uniform(-Y, Y)), cm.pol(R, t * 6.28), cm.pol(R, t * 6.28 + 2)))
    if abs(x) < 3 and abs(y) < R: continue
    brin(brins, x, y - 4, rnd.uniform(4, 7), 2.6, rnd.gauss(0, .5), 5, rnd.choice((0, 0, 1)))
brins.build('brins', 'sol'); herbe.build('herbe', 'sol'); craie.build('craie', 'sol'); sk.render(views=('sol',), min_island=5); sk.done('terrain_sport')

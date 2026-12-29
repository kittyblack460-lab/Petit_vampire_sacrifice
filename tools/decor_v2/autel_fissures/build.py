# Fissures incandescentes : anneau brise autour de la rose, huit fentes vers les bougies, fourches qui mordent la margelle. Le jeu les teinte et les fait battre.
import math, os, random, sys; sys.path[:0] = [os.environ['SPRITEKIT'], os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_sols')]
import spritekit as sk, decorkit as dk, commun as cm, autel as au
PI = math.pi; sk.new(px=300, palette=au.PAL); rnd = random.Random(12); p = dk.Pile(['flamme0', 'flamme1', 'flamme2', 'flamme3', 'flamme4'])
T = [(1, 0), (.72, 1), (.5, 2), (.3, 3)]
def fend(x, y, a, lon, l0, l1, pas=7, z=2, cible=None):
    q = [(x, y)]; n = max(3, int(lon / pas)); b = a
    for i in range(n):
        b = a + rnd.uniform(.25, .75) * (1 if i % 2 else -1); q.append((q[-1][0] + pas * math.cos(b), q[-1][1] + pas * math.sin(b)))
        a += math.sin(math.atan2(cible[1] - q[-1][1], cible[0] - q[-1][0]) - a) * .5 if cible else 0
    au.fente(p, q, l0, l1, z, T); return q
r = [cm.pol(35 + rnd.uniform(-2.6, 2.6), 2 * PI * k / 34) for k in range(34)]; r.append(r[0])
for i in range(8): au.fente(p, r[i * 4 + (i > 3) * 1:][:5], 6.5, 4.5, 3, T + [(.14, 4)])
for k, a in enumerate(au.ANGLES):
    q = fend(*cm.pol(35, a), a, 66, 7.5, 3.5, cible=cm.pol(104, a), z=3)
    for i, s in ((3, 1), (5, -1), (7, 1 if k % 2 else -1)): fend(*q[i], a + s * rnd.uniform(.6, .95), rnd.uniform(17, 32) if i < 7 else 28, 4, .9, 6, 2)
    if k % 2 == 0: fend(*cm.pol(100, a + .24), a + .3, 34, 3.4, .8, 6, 2)
p.build('fissures', 'sol'); sk.render(views=('sol',), edges='NSEW', min_island=4); sk.done('autel_fissures')

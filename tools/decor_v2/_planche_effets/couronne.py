"""Eclaboussure en couronne, vraie forme 3D vue du decor : 6 images."""
from commun import *
def couronne(nom, creux, corps, clair, eclat):
    sk.new(px=60, palette='decor'); im = []; n = 7
    def bille(r, a, h, t, m, k): return sk.ball(f'b{k}', (r * math.cos(a), r * math.sin(a), h), t, m, grp='eau')
    def bord(r0, r1, h, pointes, k):
        """Paroi evasee dont le haut monte en pointes."""
        N = n * 6; p = dk.Pile([corps, clair, creux])
        for i in range(N):
            q = []
            for j in (i, i + 1):
                a = 2 * math.pi * j / N; e = max(0, math.cos(a * n)) ** 1.5; hh = h * (.45 + pointes * e)
                q.append(((r0 * math.cos(a), r0 * math.sin(a), 0), (r1 * math.cos(a), r1 * math.sin(a), hh)))
            face = math.sin(2 * math.pi * (i + .5) / N) < 0                   # paroi avant : claire ; interieur : creux
            p.face([q[0][0], q[1][0], q[1][1], q[0][1]], (1 if math.cos(2 * math.pi * (i + .5) / N * n) > .55 else 0) if face else 2)
        return p.build(f'paroi{k}', 'eau')
    def anneau(r, l, m, k, trous=0):
        N = 40; p = dk.Pile([m, clair])
        for i in range(N):
            if trous and (i * 7 + k) % trous == 0: continue
            a, b = 2 * math.pi * i / N, 2 * math.pi * (i + 1) / N
            p.face([(R * math.cos(t), R * math.sin(t), .05) for R, t in ((r - l, a), (r, a), (r, b), (r - l, b))], 1 if .25 < a < 1.5 else 0)
        return p.build(f'anneau{k}', 'eau')
    A = [2 * math.pi * i / n for i in range(n)]
    im.append([anneau(5, 5, corps, 0), sk.tube('jet', (0, 0, 4), 1.9, .8, 8, eclat, 'eau')])
    im.append([anneau(8, 8, creux, 1), bord(5.5, 8.5, 8, .9, 1)] + [bille(9, a, 8.6, 1.25, eclat, 10 + i) for i, a in enumerate(A) if i % 2 == 0])
    im.append([anneau(11, 11, creux, 2), bord(7.5, 12, 9, 1.0, 2)] + [bille(13.5, a, 12.5, 1.4, eclat, 20 + i) for i, a in enumerate(A)] + [bille(0, 0, 11, 1.7, eclat, 29)])
    im.append([anneau(13, 3.4, corps, 3), bord(11, 14, 4, .8, 3)] + [bille(17.5, a + .1, 10, 1.4, clair, 30 + i) for i, a in enumerate(A)] + [bille(0, 0, 14.5, 1.4, eclat, 39)])
    im.append([anneau(16, 2.6, corps, 4, 6), anneau(6, 2, corps, 5)] + [bille(20.5, a + .15, 3.4, 1.3, clair, 40 + i) for i, a in enumerate(A)])
    im.append([anneau(19, 1.9, corps, 6, 3), anneau(9, 1.7, corps, 7, 4)] + [bille(23, a + .15, .8, 1.1, corps, 50 + i) for i, a in enumerate(A) if i % 2])
    bande(im, nom, soft=None, vue='decor', ms=55, min_island=1, outline=None, foot=22)

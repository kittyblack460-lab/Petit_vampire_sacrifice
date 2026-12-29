"""Controle : format, marges, hauteur, zone libre au-dessus de la tete, pied pose qui recule de 3 px par image."""
import os, numpy as np
from PIL import Image
D = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
for i in 'study barista artist goth cheer queen cheer_junior geek goth_junior hipster'.split():
    r = []
    for c, n in (('marche', 8), ('attente', 4), ('charmee_marche', 8), ('charmee_attente', 4)):
        a = np.asarray(Image.open(f'{D}/fille_{i}/out/fille_{i}_{c}.png').convert('RGBA')); assert a.shape == (84, 84 * n, 4), a.shape; f = [a[:, 84 * k:84 * k + 84] for k in range(n)]
        m = np.stack([x[..., 3] > 0 for x in f]); assert set(np.unique(a[..., 3])) <= {0, 255}
        ys = np.where(m.any((0, 2)))[0]; xs = np.where(m.any((0, 1)))[0]; bas = {int(np.where(q.any(1))[0].max()) for q in m}
        r.append(f"{c}: haut {77 - ys.min()} px, bas {bas}, marges g{xs.min()} d{83 - xs.max()}")
        if n == 8:                                                     # pied pose : decalage qui superpose le mieux les 3 rangs de la semelle
            out = []
            for k in range(8):
                p, q = f[k][73:77].astype(int), f[(k + 1) % 8][73:77].astype(int); x0 = 42 + [5, 2, -1, -4][k % 4]; best = []
                if k % 4 == 3: continue
                for d in range(-7, 5):
                    A = p[:, x0 - 4:x0 + 5]; B = q[:, x0 - 4 + d:x0 + 5 + d]; best.append((np.abs(A - B).sum(), d))
                out.append(min(best)[1])
            r.append(f'recul du pied pose {out}')
    print(i, '|', ' | '.join(r))

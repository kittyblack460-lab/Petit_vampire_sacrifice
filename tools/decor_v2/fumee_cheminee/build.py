# Fumee de cheminee : volutes douces qui montent, gonflent, derivent vers la droite et se dissipent. Boucle de 8 images, blanche (le jeu teinte).
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), '_planche_batiments'))
from commun import *
sk.new(px=112, palette='decor'); N = 9; sets = []
LOBES = ((0, 0, 1), (.62, .28, .62), (-.58, .16, .66), (.1, .6, .58), (-.2, -.5, .5))
for k in range(8):
    objs = []
    for i in range(N):                                    # la bouffee i prend la place de la bouffee i+1 a la fin de la boucle
        p = (i + k / 8) / N; y = -48 + 88 * p ** .92; x = 20 * p ** 1.7 + 4.2 * math.sin(p * 7.5); r = 5.5 + 14 * p ** .8; o = .46 * min(1, p * 7 + .1) * (1 - p) ** 1.25
        for j, (a, b, c) in enumerate(LOBES):
            t = p * 3.2 + .4; X, Y = a * math.cos(t) - b * math.sin(t), a * math.sin(t) + b * math.cos(t); m = dk.soft_mat(f'{o:.4f} * (1 - step(0.12, 1, r)) * (0.62 + 0.62 * noise(9, {j + 1}))'); objs.append(dk.card(f'f{k}_{i}_{j}', m, (x + X * r, y + Y * r, -(i * 6 + j)), (r * c * 2.5,) * 2))
    sets.append(objs)
sk.variants(sets); sk.render(views=('sol',), frames=range(1, 9), ms=165, soft='white', target=(0, 0, 0)); json.dump({'pied': 'bouche de la cheminee, centre, a 7 px du bas'}, open(os.path.join(sk.OUT, 'accroches.json'), 'w')); sk.done('fumee_cheminee')

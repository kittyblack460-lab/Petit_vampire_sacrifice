# Vapeur de tasse : deux filets qui ondulent, montent et se dissipent. Image douce blanche, boucle de 8 images. Bas du filet a 7 px du bas, au milieu.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "_planche_v3_campus"))
from commun import *
sk.new(px=60, palette='decor'); N = 34; sets = []
for k in range(8):
    objs = []; ph = 2 * math.pi * k / 8
    for w, (x0, haut, amp, dec, f) in enumerate(((-3.6, 43, 4.2, 0, 1), (3.6, 33, 3.6, .35, .85))):
        for i in range(N):                                # l'onde monte d'une periode par boucle
            p = (i + .5) / N; y = -22 + haut * p; x = x0 + 3 * p + amp * p ** .7 * math.sin(6.6 * p + dec - ph); r = 2.3 + 4.6 * p; o = f * .30 * min(1, p * 5) * (1 - p) ** 1.05 * (1 + .35 * math.sin(9 * p + dec - ph))
            objs.append(dk.card('v', dk.soft_mat(f'{o:.4f} * (1 - step(0, 1, r))'), (x, y, i + w * 40), (r * 2, r * 2.2)))
    sets.append(objs)
sk.variants(sets); sk.render(views=('sol',), frames=range(1, 9), ms=150, soft='white', target=(0, 0, 0)); sk.done('vapeur_tasse')

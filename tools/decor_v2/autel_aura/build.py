# Contour protecteur de l'autel : double cercle or et cramoisi, 12 ogives, croix et croissants. Tourne : aucune lumiere orientee.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_effets'))
from commun import *
sk.new(px=256, palette='decor'); R = 123; OR = 'FFD873'; CR = 'F0264E'; CL = 'FFF3D6'
nappe('.50 * exp(-pow((r - .93) / .075, 2)) * step(1, .95, r) + .10 * step(.55, .92, r) * step(.95, .92, r)', (252, 252), couleur=CR)
for c, l, coul, f in ((.955, .010, OR, 1), (.905, .0065, CR, .95), (.790, .0065, CR, .75)): nappe(f'{f} * exp(-pow((r - {c}) / {l}, 2))', (252, 252), couleur=coul)
P = lambda r, a: (r * R * math.cos(a), r * R * math.sin(a))
for i in range(12):
    a = 2 * math.pi * i / 12; d = 2 * math.pi / 24; pointe = P(.945, a)
    for s in (-1, 1):                                                                 # ogive : deux arcs qui se rejoignent
        pts = [P(.80 + .145 * math.sin(t * math.pi / 2) ** .8, a + s * d * .92 * (1 - t ** 1.9)) for t in (j / 5 for j in range(6))]
        for p, q in zip(pts, pts[1:]): trait(*p, *q, 2.0, OR, .9)
    if i % 3 == 0:                                                                    # croix pointue
        trait(*P(.815, a), *P(.905, a), 3.0, CL, 1); u, v = P(.868, a - .035), P(.868, a + .035); trait(*u, *v, 3.0, CL, 1); lueur(*P(.868, a), 13, .5, OR)
    else:
        x, y = P(.855, a); nappe('step(1, .8, r) * step(.70, .92, sqrt(pow(x - .55, 2) + pow(y, 2)))', (10, 10), (x, y), math.degrees(a), CL)
    lueur(*P(.79, a + d), 6, 1, CR, 2)
sk.render(views=('sol',), soft='colour'); sk.done('autel_aura')

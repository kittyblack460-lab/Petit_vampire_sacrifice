# Onde du sacrifice : anneau blanc net au bord, trainee de lumiere vers le centre, eclats en ogive. A teinter et a agrandir.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_effets'))
from commun import *
sk.new(px=256, palette='decor')
nappe('.95 * exp(-pow((r - .90) / .022, 2)) + .42 * exp(-pow((r - .90) / .07, 2)) * step(1, .95, r)', (252, 252))
nappe('.40 * step(.42, .90, r) * step(.92, .88, r) * (.45 + .55 * pow(.5 + .5 * sin(a * 24 + 1.5 * sin(a * 5)), 2))', (252, 252))
nappe('.55 * exp(-pow((r - .775) / .010, 2))', (252, 252))
for i in range(24):
    a = 2 * math.pi * i / 24; g = i % 2 == 0; R = 126; r0, r1 = (.70, .885) if g else (.80, .885)
    nappe(f'{.85 if g else .6} * step(1, .3, abs(y) / max(.03, pow({"(x + 1) / 2"}, 1.4)))', ((r1 - r0) * R, 13 if g else 9), ((r0 + r1) / 2 * R * math.cos(a), (r0 + r1) / 2 * R * math.sin(a)), math.degrees(a))
sk.render(views=('sol',), soft='white'); sk.done('onde_sacrifice')

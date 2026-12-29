# Seuil du parvis : dalles a fleur de sol entre deux des de pierre, la ou une allee entre sur la place. N S E O, repetition de 84.
import os, random, sys; sys.path[:0] = [os.environ['SPRITEKIT'], os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_sols')]
import spritekit as sk, bords as bd
sk.new(px=84, palette=bd.PAL); lots = []
for k, nom in ((0, 'N'), (2, 'S'), (3, 'E'), (1, 'O')):
    m = bd.pile_marge(bd.tourne(k)); rnd = random.Random(k); bd.seuil(m, -60, 60)
    for s in (-63, -21, 21, 63): bd.seuil_dalle(m, s, random.Random(k * 9 + s % 84))
    lots.append([m.build('seuil' + nom, 'sol')])
sk.variants(lots); sk.render(frames=range(1, 5), views=('sol',), edges='NSEW'); sk.done('seuil_parvis')

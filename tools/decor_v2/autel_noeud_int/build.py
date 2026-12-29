# Coeur des noeuds rituels : etoile a 4, 6 puis 8 pointes, croissant de lune au centre. Tourne en sens inverse. Meme centre que autel_noeud.
import math, os, random, sys; sys.path[:0] = [os.environ['SPRITEKIT'], os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_sols')]
import spritekit as sk, decorkit as dk, commun as cm, autel as au
PI = math.pi; sk.new(px=112, palette=au.PAL); lots = []
TONS = [dict(f='sang0', a='sang2', b='sang4', c='or2'), dict(f='or0', a='or1', b='or2', c='ivoire'), dict(f='arcane0', a='arcane1', b='or2', c='arcane3')]      # runique (sang), majeur (or), eclipse (violet et or)
for rang, T in enumerate(TONS):
    p = dk.Pile([T['f'], T['a'], T['b'], T['c']]); R = 27.5
    if rang == 0: L = [[cm.pol(R if i % 2 == 0 else 9.5, PI / 2 + i * PI / 4) for i in range(8)]]
    else: n = 3 if rang == 1 else 4; L = [[cm.pol(R, PI / 2 + j * PI / n + i * 2 * PI / n) for i in range(n)] for j in (0, 1)]
    for j, l in enumerate(L): cm.trait(p, l, 3.8, 1 + j, 0, True); cm.trait(p, l, 1.9, 1.3 + j, 1 + j if rang else 2, True)
    if rang: cm.trait(p, cm.cercle(12, pas=1.5), 3.4, 4, 0, True); cm.trait(p, cm.cercle(12, pas=1.5), 1.5, 4.2, 1, True)
    au.lune(p, 0, 0, 7.4 if rang else 6.6, PI / 4, 5, [(1.2, 0), (0, 3 if rang != 1 else 2)])
    for i in range((4, 6, 8)[rang]): x, y = cm.pol(R, PI / 2 + i * 2 * PI / (4, 6, 8)[rang]); cm.disque(p, x, y, 2.9, 6, 0, 10); cm.disque(p, x, y, 1.7, 6.2, 3, 8)
    lots.append([p.build(f'coeur{rang}', 'sol')])
sk.variants(lots); sk.render(frames=range(1, 4), views=('sol',), edges='NSEW'); sk.done('autel_noeud_int')

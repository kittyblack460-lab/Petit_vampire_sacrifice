# Lampadaire a deux lanternes : meme socle, meme bague d'or et memes lanternes que le lampadaire, deux bras en volute.
import os, sys; sys.path[:0] = [os.environ['SPRITEKIT'], os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_v3_lumieres')]
from commun import *
neuf(144); F = 'ferb'
dk.facet(sk.lathe('socle', [(13, 0), (13, 4), (10, 6), (9, 12), (6, 15), (5.5, 18), (7, 19), (7, 22), (4, 24)], F, 'socle', seg=8, rings=0))
sk.lathe('fut', [(3, 23), (2.8, 42), (5, 43), (5, 47), (2.8, 48), (2.5, 108), (4.5, 109), (4.5, 112), (2, 114)], F, 'fut'); sk.lathe('bague', [(5.5, 43.6), (5.5, 46.2)], 'gold', 'bague')
dk.plate('lune', croissant(0, 122, 9.5, .25, PI / 2, ouv=38), 3, 'ferb3', 'lune', loc=(0, -1, 0))
pts = {}
for s in (-1, 1):                                         # bras : une grande courbe qui part du fut et porte la lanterne
    dk.limb(f'bras{s}', [(0, -1, 56), (s * 10, -1, 52), (s * 22, -1, 54), (s * 27, -1, 62), (s * 27, -1, 68)], [2, 2, 2, 2, 2], F, 'bras', seg=10)
    dk.limb(f'vol{s}', [(s * 1, -1, 74), (s * 8, -1, 73), (s * 12, -1, 67), (s * 9, -1, 61.5), (s * 5.5, -1, 64.5), (s * 7.5, -1, 67.5)], [1.4, 1.5, 1.5, 1.4, 1.3, 1.2], F, 'vol', seg=8)
    pts['flamme' + ('_g' if s < 0 else '_d')] = lanterne(f'l{s}', s * 27, 0, 67, .86, croix=False); sk.ball(f'pomme{s}', (s * 27, 0, 109.5), 2.6, F, f'pomme{s}')
notes(144, **pts); sk.render(); sk.done('lampadaire_double')

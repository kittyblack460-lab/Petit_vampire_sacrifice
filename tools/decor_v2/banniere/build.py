# Six bannieres de quartier : hampe de fer, etendard qui pend, un embleme clair. Ordre : livre, tasse et croissant, rose, etoile, croix pointue, chauve-souris.
import os, sys; sys.path[:0] = [os.environ['SPRITEKIT'], os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '_planche_v3_lumieres')]
from commun import *
neuf(112)
# hampe commune
dk.facet(sk.lathe('pied', [(12, 0), (12, 3.5), (9, 5.5), (7, 10), (4.5, 13), (3, 16)], 'ferb', 'pied', seg=8, rings=0))
sk.lathe('fut', [(2.6, 14), (2.4, 98)], 'ferb', 'fut'); sk.lathe('bague', [(4.2, 95), (4.2, 98)], 'ferb', 'bague'); pointe('lance', 0, -1, 97, 13, 4.2)
sk.tube('traverse', (0, -4, 91), 1.7, 1.7, 48, 'ferb', 'traverse', rot=(0, PI / 2, 0))
for s in (-1, 1): sk.ball(f'pomme{s}', (s * 25, -4, 91), 3, 'ferb', 'traverse')
CL = [[(-1, 'shade2'), (-.2, 'shade'), (.2, 'statue5')]]; Y, Z = -9, 63; lots = []; O = [[(-1, 'shade2')]]
def pl(n, pts, mat=CL, y=0, d=2.4, b=.7, **k): return dk.plate(n, pts, d, mat, 'embleme', loc=(0, Y - y, 0), bevel=b, **k)
def livre():
    r = []
    for s in (-1, 1):
        r.append(pl(f'couv{s}', [(0, Z - 11.5), (s * 15.5, Z - 8.5), (s * 15.5, Z + 9.5), (0, Z + 6)][::s], 'tviolet1', -1, b=0)); r.append(pl(f'page{s}', [(s * .8, Z - 8.5), (s * 7, Z - 7.8), (s * 13.6, Z - 5), (s * 13.6, Z + 11), (s * 7, Z + 10.4), (s * .8, Z + 7.6)][::s]))
        for t in (4.6, .2): r.append(pl(f'ligne{s}{t}', [(s * 3.8, Z + t - 1.2), (s * 10.8, Z + t + 1), (s * 10.8, Z + t + 2.8), (s * 3.8, Z + t + .6)][::s], 'tviolet2', 2, 1, 0))
    return r
def tasse():
    q = Z - 11; r = [pl('lune', croissant(1, Z + 12, 8.6, .42, .45))]
    r += [pl('bol', [(-6, q - 2), (4, q - 2), (8, q + 2), (9, q + 9), (-11, q + 9), (-10, q + 2)]), pl('sou', [(-12, q - 6.4), (10, q - 6.4), (12.5, q - 3.6), (-14.5, q - 3.6)]), pl('anse', cercle(10.6, q + 4.4, 5, 14), y=-.4, holes=[cercle(10.8, q + 4.4, 2.4, 12)], b=.3)]
    return r
def rose():
    r = [pl(f'feu{s}', [(s * 4, Z - 6), (s * 11, Z - 13.5), (s * 17, Z - 12), (s * 14.5, Z - 5.5), (s * 8, Z - 2)][::s], 'vertdegris3', -1) for s in (-1, 1)]
    for k in range(5): a = PI / 2 + k * 2 * PI / 5; r.append(pl(f'pet{k}', cercle(6.6 * math.cos(a), Z + 2 + 6.6 * math.sin(a), 6.7, 16)))
    # coeur enroule
    r.append(pl('coeur1', cercle(0, Z + 2, 7.4, 20), 'trose2', 2, 1, 0)); r.append(pl('coeur2', cercle(.8, Z + 2.7, 5.6, 18), 'statue5', 3, 1, 0)); r.append(pl('coeur3', cercle(-.2, Z + 1.9, 3.4, 16), 'trose2', 4, 1, 0)); r.append(pl('coeur4', cercle(.5, Z + 2.4, 1.7, 12), 'statue5', 5, 1, 0)); return r
def astre():
    r = [pl('petite', etoile(0, Z, 11, 4.6, 4, PI / 4), 'shade2', -.6, b=0)]; P = etoile(0, Z, 18, 4.6); m = dk.Pile(['statue5', 'shade'])
    for k in range(8): m.face([(P[k][0], Y - 1, P[k][1]), (P[(k + 1) % 8][0], Y - 1, P[(k + 1) % 8][1]), (0, Y - 4, Z)], k % 2)
    r.append(m.build('grande', 'embleme')); return r
def croix():
    b = lambda x, z, l, w, a: [(x + u * math.cos(a) - v * math.sin(a), z + u * math.sin(a) + v * math.cos(a)) for u, v in ((0, -w), (l * .62, -w), (l * .74, -w * 2), (l, 0), (l * .74, w * 2), (l * .62, w), (0, w))]
    r = [pl(f'br{k}', b(0, Z + 4, l, 2.5, a)) for k, (l, a) in enumerate(((13.5, 0), (13.5, PI / 2), (13.5, PI), (24, -PI / 2)))]; r.append(pl('noeud', etoile(0, Z + 4, 5.4, 3.9, 4, PI / 4), y=1)); return r
def souris():
    d = [(0, 3), (2, 5), (3.6, 9.4), (5, 4.4), (8, 5.2), (11, 9.6), (18, 7), (16.2, 2), (16, -4), (12.6, -1.6), (9.6, -6), (6, -3.2), (3, -8), (0, -11.5)]
    return [pl('bat', [(x, Z + 1 + z) for x, z in d][::1] + [(-x, Z + 1 + z) for x, z in d[-2:0:-1]])] + [pl(f'oeil{s}', cercle(s * 1.9, Z + 1.6, 1.15, 8), 'tcram1', 3, 1, 0) for s in (-1, 1)]
bas = lambda x: 24 + 11 * (abs(x) / 21) ** 1.15
for k, (t, e) in enumerate((('tviolet', livre), ('tambre', tasse), ('trose', rose), ('tbleu', astre), ('tvert', croix), ('tcram', souris))):
    L = [etoffe(f'drap{k}', 42, 91, bas, t, y=-5, grp='drap', ph=.5)]; L.append(sk.tube(f'ourlet{k}', (0, -5, 91), 2.7, 2.7, 41, t, 'ourlet', rot=(0, PI / 2, 0))); L += e(); lots.append(L)
sk.variants(lots); sk.render(frames=range(1, 7), ms=700, priority={'embleme': 50}); sk.done('banniere')

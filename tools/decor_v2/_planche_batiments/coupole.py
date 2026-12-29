"""Coupole et lunette de l'observatoire : la meme forme sert au batiment (fixe, sans lunette) et a l'image animee."""
from commun import *
RC = 112                                                  # rayon ; l'origine du repere est le point avant de la base
BLEU_D = rampe('eau0', 'eau1', 'eau2', 'eau3', 'eau4'); BLEU_S = rampe('saule0', 'saule1', 'saule2', 'saule3', 'saule4')
def sph(az, el, r=RC): a, e = math.radians(az), math.radians(el); return V((r * math.cos(e) * math.sin(a), -r * math.cos(e) * math.cos(a), r * math.sin(e)))
def coupole(x, y, z, az=0, lunette=True):
    """(x, y, z) = centre de la base ; az : direction visee, 0 = camera, 90 = droite. Renvoie l'axe a faire tourner."""
    ax = sk.empty('axe_coupole', (x, y, z)); ax.rotation_euler.z = 0
    def plaque(a, b, c): i = int((math.degrees(math.atan2(b, a)) + 15) % 360 // 30); e = math.degrees(math.asin(max(-1, min(1, c / RC)))); return int((i * 5 + (e > 41) * 2) % 7 == 0)      # quelques plaques de cuivre remplacees
    sk.lathe('dome', [(RC * math.cos(math.radians(e)), RC * math.sin(math.radians(e))) for e in range(0, 90, 3)] + [(.1, RC)], [BLEU_D, BLEU_S], 'dome', ax, paint=plaque, seg=120, rings=.3)
    for i in range(12): dk.limb(f'cote{i}', [sph(i * 30 + 15, e, RC + .6) for e in range(0, 91, 9)], [1.7] * 11, 'cuivre', 'cotes', ax, seg=6, sub=2)
    sk.lathe('base', [(RC + 1, -4), (RC + 6, -3), (RC + 6, 5), (RC + 2, 7), (RC, 7)], 'cuivre', 'base', ax, seg=64, rings=0)
    for e, h in ((41, 2.4),): sk.lathe(f'cercle{e}', [(RC * math.cos(math.radians(e - 1)) + 1.6, RC * math.sin(math.radians(e - 1))), (RC * math.cos(math.radians(e + 1)) + 1.6, RC * math.sin(math.radians(e + 1)))], 'cuivre', 'cotes', ax, seg=64, rings=1)
    # fente : ouverture sombre, lueur au fond, deux rails
    p = dk.Pile(['pierre0', 'fer1'] + (['verre0', 'verre1'] if lunette else ['bois2', 'bois3']))      # la version fixe n'eclaire pas : elle reste cachee sous l'image animee
    W = 15; d = V((math.sin(math.radians(az)), -math.cos(math.radians(az)), 0)); t = V((math.cos(math.radians(az)), math.sin(math.radians(az)), 0)); P = lambda e, w, r: d * (r * math.cos(math.radians(e))) + V((0, 0, r * math.sin(math.radians(e)))) + t * w
    es = list(range(10, 101, 6))
    for a, b in zip(es, es[1:]): p.face((P(a, -W, RC + 3), P(a, W, RC + 3), P(b, W, RC + 3), P(b, -W, RC + 3)), 3 if a < 16 else 2 if a < 28 else 1 if a < 46 else 0)
    p.build('fente', 'fente', ax)
    for s in (-1, 1): dk.limb(f'rail{s}', [P(e, s * (W + 1.5), RC + 3.4) for e in range(8, 104, 8)], [2.6] * 12, 'cuivre', 'rails', ax, seg=8, sub=2)
    for e in (8, 101): dk.limb(f'bout{e}', [P(e, -W - 1, RC + 3.4), P(e, W + 1, RC + 3.4)], [2.6, 2.6], 'cuivre', 'rails', ax, seg=8, sub=1)
    # volets ecartes
    for s in (-1, 1):
        p = dk.Pile([BLEU_D])
        for a, b in zip(range(14, 92, 6), range(20, 98, 6)): p.face((P(a, s * (W + 4), RC + 4), P(a, s * (W + 13), RC + 3), P(b, s * (W + 13), RC + 3), P(b, s * (W + 4), RC + 4))[::s])
        p.build(f'volet{s}', 'volets', ax)
    if lunette:
        el = 43; q = lambda r: tuple(P(el, 0, r)); seg = lambda n, a, b, ra, rb, m, g='lunette': dk.limb(n, [q(a), q(b)], [ra, rb], m, g, ax, seg=20, sub=1)
        seg('tube1', 84, 132, 9.5, 9.5, 'cuivre'); seg('tube2', 130, 154, 11.5, 11.5, 'cuivre'); seg('tube3', 152, 160, 13.5, 13.5, 'gold', 'bague'); seg('bague1', 127, 132, 13, 13, 'gold', 'bague'); seg('bague2', 112, 115, 11.4, 11.4, 'gold', 'bague'); seg('verre', 159, 161, 10.6, 10.6, [[-1, 'astral1'], [.3, 'astral2'], [.75, 'astral3']], 'verre')
        c = P(el, 0, 0) ; n = P(el + 90, 0, 1).normalized(); m = lambda r: tuple(V(q(r)) + n * 15); dk.limb('chercheur', [m(108), m(140)], [3, 3], 'gold', 'chercheur', ax, seg=10, sub=1); dk.limb('ch1', [tuple(V(q(120)) + n * 8), m(120)], [1.6, 1.6], 'cuivre', 'chercheur', ax, seg=6, sub=1)
    sk.lathe('faite', [(7, RC - 1), (5, RC + 4), (2, RC + 6), (1.6, RC + 12)], 'cuivre', 'faite', ax, seg=20, rings=0); sk.ball('faite2', (0, 0, RC + 14), 3.6, 'gold', 'faite', ax, seg=16)
    return ax

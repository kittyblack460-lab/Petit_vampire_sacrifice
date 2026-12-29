# Observatoire : rotonde a pans sous la grande coupole, ailes basses a toit d'ardoise bleue, pavillons ronds a petits domes, frise des phases de la lune.
import os, sys; sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), '_planche_batiments'))
from commun import *; from coupole import *
sk.new(px=(732, 470), palette='decor')
BA = rampe('saule0', 'saule2', 'eau2', 'eau3', 'eau4'); BB = rampe('saule0', 'saule2', 'saule3', 'saule4', 'eau4'); BC = rampe('pierre1', 'pierre2', 'pierre3', 'pierre4', 'statue4'); MUR = (BA, BB, BA, BC); F = 'saule1'
TA = rampe('eau0', 'saule1', 'eau1', 'eau2', 'eau3'); TB = rampe('saule0', 'saule1', 'saule1', 'saule2', 'saule3'); TOIT = (TA, TA, TB); TR = 'statue'; TO = 'statue_ombre'
YA = 46; YR = 24; AP = 124; YC = YR + AP; W8 = AP * math.tan(math.pi / 8); H = 176; ZD = 232      # nu des ailes, nu de la rotonde, apotheme, centre
for s in (-1, 1):
    n = 'g' if s < 0 else 'd'; a, b = sorted((s * 96, s * 312)); xs = [s * (146 + 54 * i) for i in range(3)]
    mur('aile' + n, a, b, 0, 142, YA, MUR, bw=32, bh=13, fond=F, droite=.14, trous=[(x - 14, 42, x + 14, 104) for x in xs]); corniche('plin' + n, a, b, YA, 12, 7, 9, TO, dents=False); corniche('corn' + n, a, b, YA, 134, 11, 12, TR, pas=12)
    vues = {-1: [('lampe', None, BLEU), ('lampe', ('lunette', -3, 2, .95, 1), CHAUD), ('eteinte', None, BLEU)], 1: [('faible', None, BLEU), ('eteinte', None, BLEU), ('livres', None, CHAUD)]}[s]
    for i, x in enumerate(xs): fenetre(f'f{n}{i}', x, YA, 44, 28, 78, vues[i][0], trim=TR, bord=5, sil=vues[i][1], gamme=vues[i][2], meneaux=0 if vues[i][1] else 1, traverses=(.62,) if vues[i][1] else (.34, .64))
    for i in range(2): contrefort(f'c{n}{i}', s * (173 + 54 * i), YA, 0, 14, 128, (BC, BA), (18, 13, 9), TR, 34, 13, F)
    toit('toit' + n, a, b, YA - 11, 145, 92, 70, TOIT, tw=15, th=11, droite=.14, clair=.12, sombre=.1); sk.box('chen' + n, ((a + b) / 2, YA - 12, 146), (b - a, 4, 4), 'cuivre', 'chen' + n); crete('cr' + n, a, b, YA + 82, 217, 14, 17, 'cuivre')
    # verriere de toit : bande vitree bleue
    f, nn = pente(s * 206 - 30, YA - 11, 145, 92, 70); p = dk.Pile(['astral0', 'astral1', 'saule3', 'saule4'])
    for i in range(4):
        for j in range(3): u, v = 2.5 + i * 14, 34 + j * 16; p.face((f(u, v, 3), f(u + 12, v, 3), f(u + 12, v + 14, 3), f(u, v + 14, 3)), (0 if j else 1) if s < 0 and i + j < 5 else 3 if (i + j) == 3 else 2)
    p.build('tv' + n); q = [f(0, 32, 2.4), f(60, 32, 2.4), f(60, 83, 2.4), f(0, 83, 2.4)]; [dk.limb(f'tvc{n}{k}', [q[k - 1], q[k]], [2, 2], 'cuivre', 'tvc' + n, seg=8, sub=1) for k in range(4)]
    # pavillon rond a petit dome
    x, y, r = s * 316, YA + 8, 38
    tour('tr' + n, x, y, 0, 172, r, MUR, fond=F, bw=22, bh=13); anneau('tra' + n, x, y, 0, r + 1, 15, TO, 5); anneau('trb' + n, x, y, 104, r + 1, 7, TR, 3); anneau('trc' + n, x, y, 164, r, 13, TR, 7)
    fenetre('trf' + n, x, y - r - 1, 30, 22, 60, 'faible' if s < 0 else 'lampe', trim=TR, bord=4, gamme=BLEU, traverses=(.45,), larmier=False); rosace('tro' + n, x, y - r, 138, 13, TR, ('astral0', 'astral2', 'astral1', 'astral3'), 6)
    sk.lathe('dm' + n, [((r + 3) * math.cos(t), (r + 3) * 1.05 * math.sin(t)) for t in [math.pi / 2 * k / 14 for k in range(14)]] + [(.1, (r + 3) * 1.05)], BLEU_D, 'dm' + n, loc=(x, y, 178), rings=1)
    for k in range(-3, 4): t0 = math.radians(k * 30 + 15); dk.limb(f'dmc{n}{k}', [(x + (r + 3.6) * math.cos(e) * math.sin(t0), y - (r + 3.6) * math.cos(e) * math.cos(t0), 178 + (r + 3.6) * 1.05 * math.sin(e)) for e in [math.pi / 2 * j / 8 for j in range(9)]], [1.4] * 9, 'cuivre', 'dmc' + n, seg=6, sub=2)
    z = 178 + (r + 3) * 1.05; sk.lathe('sp' + n, [(6, -2), (4, 3), (1.8, 5), (1.6, 14)], 'cuivre', 'sp' + n, loc=(x, y, z), rings=0, seg=16)      # sphere armillaire
    if s < 0:
        for k, (rx, ro) in enumerate(((0, .5), (1.2, -.4), (.5, 0))): bpy.ops.mesh.primitive_torus_add(major_radius=13, minor_radius=1.3, major_segments=40, minor_segments=8); o = sk._finish(bpy.context.object, f'arm{k}', 'arm', 'gold', None); o.location = (x, y, z + 27); o.rotation_euler = (math.pi / 2 - .25 + rx, ro, 0)
        sk.ball('armb', (x, y, z + 27), 4.4, 'astral', 'armb', seg=20)
    else: dk.plate('lune' + n, croissant(x + 1, z + 28, 14, tourne=.35), 4, 'gold', 'sp' + n, loc=(0, y, 0), bevel=1.3)
    buisson('bu' + n, s * 206, YA - 17, 0, 62, 18, 'cypres', seed=4 + s); buisson('bv' + n, s * 262, YA - 17, 0, 34, 14, 'cypres', seed=9 + s, fleurs='astral2' if False else 'rosepale', part=.08)
# ---- rotonde a pans ----
def pan(cle, angle):
    def f():
        mur('rot' + cle, -W8, W8, 0, H, YR, MUR, bw=32, bh=13, fond=F, epais=8, droite=.1, trous=[(-34, 0, 34, 106)] if cle == 'c' else [(-15, 50, 15, 118)]); corniche('rp' + cle, -W8, W8, YR, 12, 7, 9, TO, dents=False); corniche('rc' + cle, -W8 - 4, W8 + 4, YR, H - 8, 12, 13, TR, pas=13)
        if cle != 'c': fenetre('rf' + cle, 0, YR, 52, 34, 88, 'lampe' if cle == 'd' else 'faible', trim=TR, gamme=BLEU, traverses=(.34, .62), larmier=False)
        mur('tamb' + cle, -W8 + 3, W8 - 3, H + 4, ZD - 4, YR + 8, (BA, BB), bw=26, bh=12, fond=F, epais=8); corniche('tc' + cle, -W8, W8, YR + 8, ZD - 8, 10, 10, TR, pas=11)
        for i in range(5):                                # phases de la lune
            x = -40 + 20 * i; dk.plate(f'ph{cle}{i}', cercle(x, H + 24, 7.6, 20), 3, 'cuivre', f'ph{cle}', loc=(0, YR + 6.5, 0), bevel=1); k = i - 2
            if k == 0: dk.plate(f'pl{cle}{i}', cercle(x, H + 24, 5.6, 18), 2, 'gold', f'pl{cle}', loc=(0, YR + 4, 0))
            else: dk.plate(f'pl{cle}{i}', croissant(x + (0 if k < 0 else 0), H + 24, 5.8, .35 if abs(k) == 1 else .8, 0 if k > 0 else math.pi), 2, 'gold', f'pl{cle}', loc=(0, YR + 4, 0))
    if angle: tourner(f, (0, YC, 0), angle)
    else: f()
pan('g', -45); pan('d', 45); pan('c', 0)
dk.facet(sk.lathe('noyau', [(AP / math.cos(math.pi / 8) - 6, 0), (AP / math.cos(math.pi / 8) - 6, H + 2), (AP / math.cos(math.pi / 8) - 12, H + 4), (AP / math.cos(math.pi / 8) - 12, ZD), (.1, ZD + 1)], TO, 'noyau', loc=(0, YC, 0), seg=8, rings=0)); bpy.data.objects['noyau'].rotation_euler.z = math.pi / 8
for s in (-1, 1): contrefort(f'cr{s}', s * (W8 + 3), YR + 4, 0, 17, H - 10, (BC, BA), (20, 15, 11), TR, 52, 13, F); acc('lunes', (s * (W8 + 3), YR, H))
coupole(0, YC, ZD + 4, 23, lunette=False); acc('coupole', (0, YC - RC - 6, ZD), note='pied de coupole_telescope')
# ---- portail ----
marches('perron', 0, 0, YR - 4, 150, 3, 5, TO, 15)
for i, (w, h, d, m) in enumerate(((94, 140, 20, TR), (82, 128, 14, TO), (72, 118, 9, 'cuivre'))): dk.plate(f'port{i}', dk.arch(w, h, z=12), d, m, f'port{i}', loc=(0, YR - d / 2 + 1, 0), bevel=2, holes=[dk.arch(w - 12, h - 11, z=11)])
porte('porte', 0, YR, 14, 62, 102, bois=rampe('saule0', 'eau0', 'saule1', 'saule2', 'saule3'), pentures='cuivre', imposte=.28); ST = [(((9, 3.4)[k % 2]) * math.sin(k * math.pi / 8), 163 + ((12, 3.4)[k % 2] if k % 4 == 0 else (6, 3.4)[k % 2]) * math.cos(k * math.pi / 8)) for k in range(15, -1, -1)]
dk.plate('etoile', ST, 5, 'gold', 'etoile', loc=(0, YR - 14, 0), bevel=1)
for s in (-1, 1): lanterne(f'lan{s}', s * 66, YR - 12, 78, 1.2, 14); sk.lathe(f'glo{s}', [(7, 0), (7, 3), (3, 5), (2.4, 13), (5, 15)], 'cuivre', f'glo{s}', loc=(s * 84, 12, 0), rings=0, seg=20); sk.ball(f'glob{s}', (s * 84, 12, 24), 9.5, BLEU_D, f'glob{s}'); bpy.ops.mesh.primitive_torus_add(major_radius=11.5, minor_radius=1.2, major_segments=40, minor_segments=8); o = sk._finish(bpy.context.object, f'glot{s}', f'glot{s}', 'gold', None); o.location = (s * 84, 12, 24); o.rotation_euler = (.5, .4 * s, 0)
lierre('l1', [[(-346, 2), (-342, 60), (-332, 110), (-336, 160)], [(-342, 60), (-322, 96)]], lambda a, b: YA + 8 - math.sqrt(max(1, 41 ** 2 - (a + 316) ** 2)), 'saule', seed=3, ampleur=8); lierre('l2', [[(280, 2), (276, 60), (284, 120)]], YA - 3, 'saule', seed=5, ampleur=6)
finir('bat_observatoire')

"""Modele commun des dix etudiantes : corps articule, visage, marche, attente, version charmee.
Repere spritekit : 1 unite = 1 px, sol z = 0, regarde vers +X, camera du cote -Y (vue 'side').
Chaque build.py decrit une etudiante avec une fonction dessin(P) appelee pour chacune des 24 images ;
tout ce qu'elle cree n'est visible que sur son image. La tete et le buste bougent par pixels entiers : le visage reste net.
Hauteur : 54 px cheveux compris, 60 au plus avec coiffe. Au-dessus, le jeu affiche la barre de charme : rien n'y entre."""
import json, math, os, sys
sys.path.insert(0, os.environ['SPRITEKIT'])
import bpy
from mathutils import Vector as V
import spritekit as sk, decorkit as dk
T = 2 * math.pi
_NEW = []; _MESH = {}

# ---------- couleurs ----------
def _rgb(h): h = h.lstrip('#'); return [int(h[i:i + 2], 16) for i in (0, 2, 4)]
def mix(a, b, k): return ''.join('%02X' % round(x + (y - x) * k) for x, y in zip(_rgb(a), _rgb(b)))
SEUILS = (-1, -.5, -.05, .32, .88)

def rampe(nom, base, sombre='1E0A32', clair='FFF2FF', force=1, teintes=None, line=None, seuils=SEUILS):
    """5 teintes, la 4e est la couleur exacte du catalogue (c'est aussi celle d'une face plate vue de face)."""
    t = teintes or [mix(base, sombre, .62 * force), mix(base, sombre, .38 * force), mix(base, sombre, .17 * force), base.lstrip('#').upper(), mix(base, clair, .3)]
    c = PAL['colors']; r = PAL['ramps']
    for i, h in enumerate(t): c[f'{nom}{i}'] = {'hex': h, 'line': line or (f'{nom}0' if i > 1 else 'ink')}
    r[nom] = [[s, f'{nom}{i}'] for i, s in enumerate(seuils)]
    r[nom + '_f'] = [[s, f'{nom}{max(0, i - 1)}'] for i, s in enumerate(seuils)]          # cote lointain : une teinte plus sombre

def debut(cheveux, robe, accent, peau, iris, **plus):
    """Scene vide et palette de l'etudiante. cheveux/robe/accent/peau : couleurs du GirlCatalog."""
    global PAL
    PAL = json.load(open(os.path.join(sk.KIT, '..', 'assets', 'enhanced.json')))
    for n, v in (('h', cheveux), ('d', robe), ('a', accent)): rampe(n, **v) if isinstance(v, dict) else rampe(n, v)
    p = peau.lstrip('#'); c = PAL['colors']; fonce = sum(_rgb(p)) < 540
    for i, h in enumerate((mix(p, '7A2A50', .55), mix(p, '9A3A60', .34), mix(p, 'B04A70', .15), p.upper())): c[f's{i}'] = {'hex': h, 'line': 's0' if i else 'h0'}
    c['s0']['line'] = 'ink'
    PAL['ramps']['s'] = [[-1, 's0'], [-.6, 's1'], [-.22, 's2'], [.08, 's3']]; PAL['ramps']['s_f'] = [[-1, 's0'], [-.3, 's1'], [.3, 's2']]
    c['joue'] = {'hex': mix(p, 'F0406C' if fonce else 'FF7A98', .42), 'line': 's0'}; c['joue2'] = {'hex': mix(p, 'F0305C' if fonce else 'FF5A80', .62), 'line': 's0'}
    c['nez'] = {'hex': mix(p, 'A84468', .24), 'line': 's0', 'keep': True}
    c['ciel'] = {'hex': '4FB8F0', 'line': 'ink'}
    k = lambda n, h: c.__setitem__(n, {'hex': h, 'line': 'ink', 'keep': True, 'weight': 1.4})
    k('oeil_d', mix(iris, '1A0628', .62)); k('oeil', iris.lstrip('#').upper()); k('oeil_c', mix(iris, 'FFFFFF', .45)); k('oeil_b', 'F4EEFB'); k('eclat', 'FFFFFE')
    k('coeur_d', '7E0F3C'); k('coeur', 'F0386E'); k('coeur_c', 'FF9AB8'); k('levre', 'C2305A' if not fonce else 'A82448'); k('levre_c', 'E8688A'); k('levre_d', '6E1836'); k('monture', '2A1C40')
    rampe('blanc', 'F2ECFA', teintes=['7F739E', 'A79CC2', 'CDC4E0', 'F2ECFA', 'FFFFFF']); rampe('noir', '5E5088', teintes=['1E1732', '32284F', '483C70', '62548E', 'A396D0'])
    rampe('cuir', '7A4229', teintes=['2B1316', '4A2420', '6A3828', '8E5236', 'C48A5C']); rampe('or', 'F5A21A', teintes=['6A2E0C', 'A85A0A', 'D98414', 'F8B62E', 'FFE79A']); rampe('argent', '9D95B3', teintes=['3A3150', '5F5680', '8A80A8', 'B9B1D0', 'EFEAF6'])
    for n, v in plus.items(): rampe(n, **v) if isinstance(v, dict) else rampe(n, v)
    sk.new(px=84, palette=PAL)

# ---------- pieces ----------
def _obj(name, me, grp, loc=(0, 0, 0), rot=(0, 0, 0), scale=(1, 1, 1)):
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); sk.group(o, grp); o.location = loc; o.rotation_euler = rot; o.scale = scale; _NEW.append(o); return o

def _mesh(name, v, f, mats, idx=None, smooth=True):
    me = bpy.data.meshes.new(name); me.from_pydata(v, [], f); me.update()
    for m in ([mats] if isinstance(mats, str) else mats): me.materials.append(sk.toon(m))
    if idx: me.polygons.foreach_set('material_index', idx)
    me.polygons.foreach_set('use_smooth', [smooth] * len(me.polygons)); return me

def boule(grp, loc, r, mat, e=2, rot=(0, 0, 0), seg=28):
    """Boule (e = 2) ou bloc arrondi (e = 3, 4). r : rayon ou (rx, ry, rz)."""
    k = ('b', mat, e, seg)
    if k not in _MESH:
        v = []; f = []; n = seg // 2
        for i in range(n + 1):
            t = math.pi * i / n
            for j in range(seg):
                a = T * j / seg; p = (math.sin(t) * math.cos(a), math.sin(t) * math.sin(a), math.cos(t)); q = sum(abs(c) ** e for c in p) ** (1 / e); v.append([c / q for c in p])
        for i in range(n): f += [(i * seg + j, (i + 1) * seg + j, (i + 1) * seg + (j + 1) % seg, i * seg + (j + 1) % seg) for j in range(seg)]
        _MESH[k] = _mesh('boule', v, f, mat)
    return _obj(grp, _MESH[k], grp, loc, rot, (r,) * 3 if isinstance(r, (int, float)) else r)

def tige(grp, pts, radii, mat, **k):
    """Tube courbe effile : bras, jambe, meche, ruban, manche."""
    radii = [radii] * len(pts) if isinstance(radii, (int, float)) else radii
    o = dk.limb(grp, pts, radii, mat, grp, **{'seg': 12, 'sub': 5, **k}); _NEW.append(o); return o

def plat(grp, pts, y, mat, loc=(0, 0, 0), rot=0):
    """Forme decoupee plate face a la camera, contour [(x, z), ...]."""
    return _obj(grp, _mesh(grp, [(x, 0, z) for x, z in pts], [tuple(range(len(pts)))], mat, smooth=False), grp, (loc[0], y, loc[2]), (0, math.radians(rot), 0))

def bloc(grp, loc, size, mat, rot=(0, 0, 0)):
    k = ('c', mat)
    if k not in _MESH:
        v = [(x, y, z) for x in (-.5, .5) for y in (-.5, .5) for z in (-.5, .5)]
        _MESH[k] = _mesh('bloc', v, [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)], mat, smooth=False)
    return _obj(grp, _MESH[k], grp, loc, rot, size)

def motif(grp, lignes, x, z, y, couleurs, rot=0):
    """Petit relief de facettes d'un pixel (yeux, bouche, ecusson). x, z : coin haut gauche, entiers."""
    k = ('m', tuple(lignes), json.dumps(couleurs, sort_keys=True))
    if k not in _MESH:
        names = sorted(set(couleurs.values())); v = []; f = []; idx = []
        for j, l in enumerate(lignes):
            for i, c in enumerate(l):
                if c in couleurs: n = len(v); v += [(i, 0, -j - 1), (i + 1, 0, -j - 1), (i + 1, 0, -j), (i, 0, -j)]; f.append((n, n + 1, n + 2, n + 3)); idx.append(names.index(couleurs[c]))
        _MESH[k] = _mesh('motif', v, f, names, idx, False)
    return _obj(grp, _MESH[k], grp, (x, y, z), (0, math.radians(rot), 0))

def _cr(p, q, r, s, t): return .5 * (2 * q + (r - p) * t + (2 * p - 5 * q + 4 * r - s) * t * t + (3 * q - p - 3 * r + s) * t ** 3)
FACE = .55      # angle (radians) du milieu du corps : elle est tournee de trois quarts vers la droite
def tissu(grp, anneaux, mats, peindre=None, plis=0, ampl=0, tourne=0, seg=96, sub=5, creux=1.2, bord=None, y=0, pointu=False, ombre=True):
    """Volume drape : anneaux [(x, z, rx, ry), ...] de haut en bas. plis : nombre de plis, ampl : profondeur en bas (px).
    peindre(a, t, x, z) -> indice de matiere ; a = angle (0 = milieu du corps, + = vers la droite), t = 0 en haut, 1 en bas.
    creux : le bord bas s'arrondit vers la camera. bord(a) : decoupe du bas (px ajoutes en z)."""
    mats = [mats] if isinstance(mats, str) else list(mats); nm = len(mats); mats = mats + [m + '_f' for m in mats] if plis and ombre else mats
    P = [V(a) for a in anneaux]; R = []
    for i in range(len(P) - 1):
        a, b, c, d = P[max(0, i - 1)], P[i], P[i + 1], P[min(len(P) - 1, i + 2)]
        R += [_cr(a, b, c, d, k / sub) for k in range(sub + (i == len(P) - 2))]
    v = []; f = []; idx = []; n = len(R) - 1
    for i, (cx, cz, rx, ry) in enumerate(R):
        t = i / n
        for j in range(seg):
            a = T * j / seg - math.pi; s = math.cos(plis * a + tourne) if plis else 0
            if pointu: s = 1 - 2 * abs(((plis * a + tourne) / T) % 1 * 2 - 1)
            w = 1 + s * ampl * t / max(rx, 1); z = cz - creux * t * math.cos(a) + (bord(a - FACE) * t ** 3 if bord else 0)
            v.append((cx + rx * w * math.sin(a), y - ry * w * math.cos(a), z))
    for i in range(n):
        for j in range(seg):
            f.append((i * seg + j, (i + 1) * seg + j, (i + 1) * seg + (j + 1) % seg, i * seg + (j + 1) % seg))
            a = T * (j + .5) / seg - math.pi; q = int(peindre((a - FACE + math.pi) % T - math.pi, (i + .5) / n, v[i * seg + j][0], v[i * seg + j][2])) if peindre else 0
            idx.append(q + nm * int(bool(plis and ombre) and i / n > .2 and math.cos(plis * a + tourne) < -.35))                  # creux des plis plus sombre
    f.append(tuple(range(seg))[::-1]); idx.append(0)
    return _obj(grp, _mesh(grp, v, f, mats, idx), grp)

def dans(p, x, z):
    r = False
    for (x0, z0), (x1, z1) in zip(p, p[1:] + p[:1]):
        if (z0 > z) != (z1 > z) and x < (x1 - x0) * (z - z0) / (z1 - z0) + x0: r = not r
    return r

def coque(cle, grp, loc, centre, r, mat, ouvert=(), coupe=(), e=2.4, raies=0, prof=.35, raie=(3, 26), mats2=None, peindre=None):
    """Calotte de cheveux, bonnet : bloc arrondi. ouvert : contours (x, z) evides devant (le visage) ; coupe : evides partout.
    raies : nombre de meches gravees qui partent du point raie."""
    k = ('q', cle)
    if k not in _MESH:
        seg, n = 200, 120; v = []; f = []; idx = []
        for i in range(n + 1):
            t = math.pi * i / n
            for j in range(seg):
                a = T * j / seg; p = (math.sin(t) * math.cos(a), math.sin(t) * math.sin(a), math.cos(t)); q = sum(abs(c) ** e for c in p) ** (1 / e); p = [c / q for c in p]
                if raies: g = math.atan2(p[0] * r[0] + centre[0] - raie[0], raie[1] - p[2] * r[2] - centre[2]); s = 1 - prof / 12 * (1 - abs(math.sin(raies * g))) ** 2 * 3; p = [c * s for c in p]
                v.append((centre[0] + p[0] * r[0], centre[1] + p[1] * r[1], centre[2] + p[2] * r[2]))
        for i in range(n):
            for j in range(seg):
                q = (i * seg + j, (i + 1) * seg + j, (i + 1) * seg + (j + 1) % seg, i * seg + (j + 1) % seg); x, y, z = (sum(v[w][c] for w in q) / 4 for c in range(3))
                if any(dans(o, x, z) for o in coupe) or (y < centre[1] and any(dans(o, x, z) for o in ouvert)): continue
                f.append(q); idx.append(peindre(x, y, z) if peindre else 0)
        _MESH[k] = _mesh('coque', v, f, mats2 or mat, idx)
    return _obj(grp, _MESH[k], grp, loc)

def coude(a, b, l1, l2, sens):
    """Articulation de deux os dans le plan de l'image. sens : +1 plie vers la gauche/bas (coude), -1 vers la droite (genou)."""
    a, b = V(a), V(b); d = b - a; L = max(1e-3, math.hypot(d.x, d.z)); k = min(L, (l1 + l2) * .999); c = (l1 * l1 - l2 * l2 + k * k) / (2 * k); h = math.sqrt(max(0, l1 * l1 - c * c)); u = V((d.x / L, 0, d.z / L)); n = V((-u.z, 0, u.x))
    m = a + u * c + n * h * -sens; m.y = (a.y + b.y) / 2; return m

# ---------- pose ----------
class Pose:
    """clip, i (image), n, a (phase 0..1), marche, charme, bob (px entiers), geste (0..1 : petit geste d'attente)."""
    def sin(s, lag=0, ampl=1, tours=None): return ampl * math.sin(T * s.a * (tours or (2 if s.marche else 1)) - lag)
    def balance(s, lag=0, ampl=1): return ampl * math.sin(T * s.a - lag)
CLIPS = (('marche', 1, 8, False), ('attente', 11, 4, False), ('charmee_marche', 21, 8, True), ('charmee_attente', 31, 4, True))
BOB = {'calme': (0, 0, 1, 1), 'saute': (0, 1, 2, 1), 'glisse': (0, 0, 0, 1), 'lourd': (0, -1, 0, 0), 'leger': (0, 1, 1, 1)}

def pieds(P, x0=0, leve=3.2):
    """Positions des deux pieds : (x, z, angle du pied). Au sol 4 images sur 8, recul exact de 3 px par image."""
    r = []
    for ph in (0, 4):
        k = (P.i + ph) % 8
        r.append([(5, 0, -8), (2, 0, 0), (-1, 0, 0), (-4, 0, 0), (-7, 1.2, 32), (-6, leve, 38), (0, leve, 10), (5, 1.6, -14)][k])
    if P.charme: r = [(x, z + (.0 if z == 0 else .6), 16 if z == 0 else ang + 12) for x, z, ang in r]     # sur la pointe
    return [(x + x0, z, ang) for x, z, ang in r]

def jambes(P, bas='s', chaussure='cuir', style='basse', hanche=15, ecart=(-3.2, 3.2), raye=None, epais=2.2, semelle=None, tige_mat=None, haut=6, leve=3.2):
    """bas : matiere de la jambe ; style : basse, botte, basket, talon. raye : (matiere A, matiere B) pour des bas rayes."""
    ps = pieds(P, 0, leve) if P.marche else [(ecart[0], 0, 0), (ecart[1], 0, 0)]
    if P.charme and not P.marche: ps[1] = (ecart[1] - 1, .6 + .6 * P.geste, 24)                        # un pied se souleve, reveuse
    for c, (x, z, ang), dx, y in (('p', ps[0], -1.2 if P.marche else 0, -2.6), ('l', ps[1], 1.4 if P.marche else 0, 2.6)):
        s = '' if c == 'p' else '_f'; g = 'jambe_' + c; x += dx; an = math.radians(ang); bz = P.bob
        toe = 1.2 if ang > 0 and z == 0 else 0
        A = V((x - 1.2 - math.sin(an) * 1.5, y, z + 3 + max(0, math.sin(an)) * 2.6 + toe * .3)); H = V(((-1.6 if c == 'p' else 1.8), y, hanche + bz)); K = coude(H, A, 6.6, 6.6, -1)
        H2 = H + (H - K).normalized() * .5
        if raye:
            pts = [H2, K, A]; tige(g, pts, [epais + .5, epais, epais - .3], raye[0] + s)
            for t in (.25, .75, 1.25, 1.75):                                                            # anneaux du bas raye
                a0, b0 = (pts[int(t)], pts[int(t) + 1]); u = a0.lerp(b0, t % 1); w = (b0 - a0).normalized() * .85; tige(g, [u - w, u + w], epais + .35, raye[1] + s, sub=1)
        else: tige(g, [H2, K, A], [epais + .5, epais, epais - .3], bas + s)
        R = lambda dx_, dz: V((A.x + dx_ * math.cos(an) + (dz) * math.sin(an), y, A.z - dx_ * math.sin(an) + dz * math.cos(an)))
        ch = chaussure + s; rot = (0, an, 0)
        if style == 'botte':
            B = A + (K - A).normalized() * haut; tige(g, [A - V((0, 0, .6)), B], [2.7, 3.1], (tige_mat or chaussure) + s, sub=2); tige(g, [B - (K - A).normalized() * .6, B + (K - A).normalized() * .9], 3.5, (tige_mat or chaussure) + s, sub=1)
            boule(g, R(1.5, -1.2), (4.1, 2.6, 2.1), ch, 2.7, rot)
        elif style == 'basket':
            boule(g, R(1.5, -1), (3.9, 2.5, 2.2), ch, 2.7, rot)
        elif style == 'talon':
            B = A + (K - A).normalized() * haut; tige(g, [A - V((0, 0, .4)), B], [2.2, 2.7], ch, sub=2); boule(g, R(1.6, -1.3), (3.7, 2.2, 1.8), ch, 2.4, rot); tige(g, [R(-1.2, -.6), R(-1.5, -2.9)], [1.3, .9], ch, sub=1)
        else: boule(g, R(1.4, -1.35), (3.7, 2.4, 1.8), ch, 2.5, rot)
        if semelle: bloc(g, R(1.4, -2.5), (7.4, 4.8, 1.3), semelle + s, rot)
    return ps

def bras(P, cote, main, mat, epaule=None, peau='s', r=(2.6, 2.3, 2.1), l=(6.2, 6), sens=None, grp=None, y=None, manche=1.0, revers=None, dessus=0):
    """cote 'p' (proche) ou 'l' (lointain). main : (x, z) du poignet par rapport au corps. manche : part du bras couverte (1 = longue)."""
    s = '' if cote == 'p' else '_f'; g = grp or 'bras_' + cote; y = y if y is not None else (-7.5 if cote == 'p' else 3)
    S = V((*(epaule or ((-4.4, 27.2) if cote == 'p' else (5, 27))), 0)); S = V((S.x + P.bx, y, S.y + P.bob)); M = V((main[0] + P.bx, y - dessus, main[1] + P.bob))
    E = coude(S, M, *l, sens if sens is not None else (1 if cote == 'p' else 1))
    M = E + (M - E).normalized() * min((M - E).length, l[1] + .6); w = E.lerp(M, .72)
    if manche >= 1: tige(g, [S, E, w], [r[0], r[1], r[2]], mat + s)
    else:
        tige(g, [S, E, w], [r[0] - .5, r[1] - .3, r[2] - .2], peau + s); q = S.lerp(E, .9) if manche < .6 else E.lerp(w, .25); tige(g, [S, S.lerp(E, .5), q], [r[0] + .1, r[1] + .3, r[1] + .4], mat + s)
    if revers: u = (w - E).normalized(); tige(g, [w - u * .8, w + u * .5], r[2] + .55, revers + s, sub=1)
    boule(g, E.lerp(M, 1.0), (2.25, 2.1, 2.2), peau + s, 2.4); return M

def cou(P): tige('cou', [(1.2 + P.bx, 1, 27 + P.bob), (1.8 + P.bx, 1, 33 + P.bob)], 2.3, 's_f', sub=1)

def buste(P, mats, peindre=None, haut=29.5, taille=19, bas=15, r=(4.8, 5.3, 4.7, 5.8), **k):
    """r : rayon aux epaules (haut), poitrine, taille, bas."""
    b = P.bob; x = P.bx; m = (haut + taille) / 2
    return tissu('buste', [(x + .4, haut + b, r[0] * .62, 3.4), (x + .3, haut - 2.2 + b, r[0], 4.2), (x + .4, m + b, r[1], 4.6), (x + .1, taille + b, r[2], 4), (x, bas + b, r[3], 4.8)], mats, peindre, **{'creux': .8, **k})

# ---------- tete ----------
YEUX = {                                                       # W blanc, D iris fonce, I iris, C iris clair, E eclat, # cils
 'grand':  (('.#####', '##DED.', '.WDDDW', '.WIIIW', '..CCC.'), ('#####', 'DED#.', 'DDDW.', 'IIIW.', 'CCC..')),
 'vif':    (('#.####', '######', '.WDEDW', '.WDIDW', '..CCC.'), ('#####', '####.', 'DEDW.', 'DIDW.', 'CCC..')),
 'mi_clos':(('......', '#.....', '######', '.WDEDW', '..III.'), ('.....', '.....', '#####', 'DEDW.', 'III..')),
 'ferme':  (('......', '......', '#....#', '.####.', '......'), ('.....', '.....', '....#', '####.', '.....')),
 'joie':   (('......', '..##..', '.#..#.', '#....#', '......'), ('.....', '.##..', '#..#.', '....#', '.....')),
 'charme': (('.#####', '##HEH.', '.HHHHH', '.HKHHE', '..KKK.'), ('#####', 'HEH#.', 'HHHH.', 'KHHE.', 'KKK..')),
 'reve':   (('......', '#.....', '######', '.HEHHH', '..KKK.'), ('.....', '.....', '#####', 'HEHH.', 'KKK..')),
}
COUL = {'#': 'ink', 'W': 'oeil_b', 'D': 'oeil_d', 'I': 'oeil', 'C': 'oeil_c', 'E': 'eclat', 'H': 'coeur', 'K': 'coeur_c'}
BOUCHES = {'sage': (('LLL', '.l.'), 2, 5), 'sourire': (('L..L', '.LL.'), 2, 5), 'moue': (('.LL.', '.ll.'), 2, 4), 'fine': (('LLL', '.l.'), 3, 4), 'coin': (('...L', 'LLL.'), 2, 5), 'rire': (('DDDD', 'LccL', '.LL.'), 2, 5), 'o': (('LL', 'LL'), 3, 5), 'reveuse': (('L..L', '.LL.'), 2, 5)}

def tete(P, yeux='grand', bouche='sourire', sourcils=None, oreille=False, lunettes=None, un_oeil=False, joues=True):
    """Crane et visage. L'origine de la tete (P.tx, P.tz) est le menton, entiers. Renvoie (tx, tz)."""
    X, Z = P.tx, P.tz
    boule('tete', (X + 2, 0, Z + 11), (10.2, 7.5, 11), 's', 2.7, seg=48)
    if oreille: boule('tete', (X - 5.6, -9.5, Z + 8.5), (1.7, 1.2, 2.3), 's', 2)
    yv = -14
    if P.charme: yeux, bouche = ('reve' if P.clos else 'charme'), 'reveuse'
    elif P.clos: yeux = 'ferme'
    a, b = YEUX[yeux]
    if not un_oeil: motif('tete', a, X - 4, Z + 12, yv, COUL)
    motif('tete', b, X + 6, Z + 12, yv, COUL)
    lignes, mx, mz = BOUCHES[bouche]; motif('tete', lignes, X + mx, Z + mz, yv, {'L': 'levre', 'l': 'levre_c', 'D': 'levre_d', 'c': 'levre_c'})
    motif('tete', ['N'], X + 4, Z + 7, yv, {'N': 'nez'})
    if P.charme: motif('tete', ['.JJJ.', 'JJJJJ'], X - 6, Z + 7, yv + .5, {'J': 'joue2'}); motif('tete', ['.JJJ', 'JJJJ'], X + 8, Z + 7, yv + .5, {'J': 'joue2'})
    elif joues: motif('tete', ['JJJ', 'JJJ'], X - 5, Z + 7, yv + .5, {'J': 'joue'}); motif('tete', ['JJ', 'JJ'], X + 9, Z + 7, yv + .5, {'J': 'joue'})
    if sourcils:
        s = {'droit': (['SSSS'], ['SSS']), 'doux': (['.SS.', 'S..S'], ['SS.', '..S']), 'fier': (['SS..', '..SS'], ['.SS', 'S..']), 'triste': (['..SS', 'SS..'], ['SS.', '..S'])}['doux' if P.charme else sourcils]
        motif('tete', s[0], X - 3, Z + 15, yv, {'S': 'h0'}); motif('tete', s[1], X + 6, Z + 15, yv, {'S': 'h0'})
    if lunettes == 'rondes':
        motif('tete', ['..####..', '.#....#.', '#......#', '#......#', '#......#', '.#....#.', '..####..'], X - 5, Z + 13, yv - 1, {'#': 'monture'}); motif('tete', ['..###', '.#...', '#....', '#....', '#....', '.#...', '..###'], X + 5, Z + 13, yv - 1, {'#': 'monture'}); motif('tete', ['##'], X + 3, Z + 11, yv - 1, {'#': 'monture'})
    if lunettes == 'carrees':
        motif('tete', ['########', '#......#', '#......#', '#......#', '#......#', '########'], X - 5, Z + 13, yv - 1, {'#': 'monture'}); motif('tete', ['#######', '#.....#', '#.....#', '#.....#', '#.....#', '#######'], X + 5, Z + 13, yv - 1, {'#': 'monture'}); motif('tete', ['##'], X + 3, Z + 11, yv - 1, {'#': 'monture'})
    return X, Z

VISAGE = [(-6.5, -6), (-7, 4), (-6.6, 10), (-5, 14.5), (-1, 16.5), (3, 15), (6, 17), (9.5, 15.5), (11.6, 12), (12.6, 6), (12.6, -6)]
def cheveux(P, cle='c', ouvert=VISAGE, coupe=(), r=(12.4, 11, 12), centre=(.6, 1, 12.4), raies=7, mat='h', **k):
    return coque(cle, 'cheveux', (P.tx, 0, P.tz), centre, r, mat, [ouvert], coupe, raies=raies, **k)

def meche(P, pts, radii, mat='h', grp='cheveux', **k):
    """Meche dans le repere de la tete : pts [(x, y, z), ...]."""
    return tige(grp, [(P.tx + x, y, P.tz + z) for x, y, z in pts], radii, mat, **k)

def pompon(grp, c, r, mats, tour=0, n=46, y=0):
    """Boule de franges : houppes pointues tournees vers l'exterieur, en teintes melees."""
    boule(grp, (c[0], y, c[1]), r * .78, mats[0] + '_f')
    for i in range(n):
        t = 1 - 2 * (i + .5) / n; s = math.sqrt(1 - t * t); g = i * 2.39996 + tour; p = V((s * math.cos(g), s * math.sin(g), t))
        if p.y > .35: continue
        k = .7 + .1 * (i % 3); q = p.to_track_quat('Z', 'Y').to_euler()
        boule(grp, (c[0] + p.x * r * k, y + p.y * r * .75, c[1] + p.z * r * k), (r * .17, r * .17, r * .36), mats[i % len(mats)], 2, q, seg=12)

COEUR = (['.##..##.', '#E######', '########', '.######.', '..####..', '...##...'], ['##..##', '#E####', '######', '.####.', '..##..'])
def coeurs(P, places):
    """Petits coeurs qui montent en ondulant sur les cotes de la tete, en boucle."""
    for k, (x, z) in enumerate(places):
        t = (P.a + k * .5) % 1
        if t > .8: continue
        motif(f'coeur{k}', COEUR[0 if .15 < t < .65 else 1], round(x + 1.4 * math.sin(T * t)), round(z + 9 * t), -30, {'#': 'coeur', 'E': 'eclat'})

# ---------- rendu ----------
PRIO = {'jambe_l': 1, 'cou': 3, 'bras_l': 2, 'dos': 0, 'cheveux_dos': 1, 'jambe_p': 4, 'jupe': 6, 'buste': 5, 'veste': 7, 'col': 9, 'tete': 10, 'visage': 11, 'cheveux': 12, 'lunettes': 13, 'bras_p': 14, 'objet': 13, 'couvre': 15, 'coeur0': 20, 'coeur1': 21, 'coeur2': 22}
def finir(nom, dessin, prio=None, bob='calme', pas=100, attente=(520, 180, 420, 160), coeur=((-23, 40), (17, 44)), menton=30):
    """coeur : coin haut gauche de depart des coeurs. Ils restent sur les cotes, sous 58 px de haut."""
    voulu = os.environ.get('CLIPS', '').split(',') if os.environ.get('CLIPS') else None
    sc = bpy.context.scene
    for clip, f0, n, ch in CLIPS:
        if voulu and clip not in voulu: continue
        for i in range(n):
            P = Pose(); P.clip, P.i, P.n, P.a, P.charme, P.marche, P.f = clip, i, n, i / n, ch, 'marche' in clip, f0 + i
            P.geste = (0, .6, 1, .6)[i] if not P.marche else 0; P.bx = 0; P.clos = (i == 3 and not ch or i in (1, 2) and ch) if not P.marche else (ch and i in (6, 7))
            P.bob = BOB['leger' if ch and bob != 'glisse' else bob][i % 4] if P.marche else (0, 0, 1, 1)[i]
            P.tx, P.tz = 1, menton + P.bob
            _NEW.clear(); dessin(P)
            if ch: coeurs(P, coeur)
            for o in _NEW:
                for g, h in ((P.f - 1, True), (P.f, False), (P.f + 1, True)): o.hide_render = h; o.keyframe_insert('hide_render', frame=g)
                o.hide_render = True
    sc.frame_start, sc.frame_end = 1, 34; pr = {**PRIO, **(prio or {})}; pr = {g: pr.get(g, 8) for g in sk.S['groups']}
    for clip, f0, n, ch in CLIPS:
        if voulu and clip not in voulu: continue
        sk.render(clip, frames=range(f0, f0 + n), ms=pas if 'marche' in clip else list(attente), priority=pr)
    sk.done(nom)

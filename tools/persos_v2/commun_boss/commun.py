"""Boite a outils de Morgana, Varehim et des boss (depart : commun_ennemis/commun.py). Tout est de la geometrie Blender, reconstruite pour chaque image.
Repere : x vers la droite, z vers le haut, d vers la camera. Chaque groupe est un calque (numero = ordre d'empilement)."""
import json, math, os, sys; sys.path.insert(0, os.environ['SPRITEKIT'])
import bpy, numpy as np
import spritekit as sk
A = os.path.join(os.environ['SPRITEKIT'], '..', 'assets'); TAU = 2 * math.pi
sin = lambda t: math.sin(TAU * t)
rad = math.radians

# ---------- palette : Enhanced + quelques matieres du decor + matieres des ennemis ----------
NEW = {  # nom : (teintes du sombre au clair, seuils, trait entre pieces)
 'cuir':    (['33223A', '5E4252', '8C6468', 'B48A84', 'E2C8DA'], [-1, -.35, .12, .6, .9], '24172B'),
 'pourpre': (['3A0E28', '6A1838', '9A2648', 'C44A62', 'F2AEBE'], [-1, -.35, .12, .6, .9], '260818'),
 'feutre':  (['241930', '3E2D4A', '5C4666', '836A92', 'C4B2E2'], [-1, -.3, .2, .62, .9], '1C1326'),
 'argent':  (['4A5284', '7F8FBC', 'B7C8E4', 'F0F6FF'], [-1, -.35, .1, .62], '2A2450'),
 'halo':    (['5E3A44', '94605A', 'C48C7C'], [-1, -.1, .5], '2A1220'),
 'gant':    (['241A34', '443656', '6A587F', 'A898CC'], [-1, -.2, .35, .85], '1C1326'),
 'robe':    (['6F6796', 'A79FC6', 'D8D2EA', 'FFFFFF'], [-1, -.42, .02, .6], '4A4270'),
 'robe_i':  (['3A3460', '5A5284', '8078AA'], [-1, -.1, .5], '241C40'),
 'loup':    (['232A48', '3F4A72', '606E9C', '8A9AC6', 'D2DEF8'], [-1, -.34, .1, .56, .88], '181C34'),
 'alpha':   (['360A1A', '66132A', '96213E', 'C44258', 'F8A2A8'], [-1, -.34, .1, .56, .88], '2A0814'),
 'violet':  (['2C1656', '4C2698', '7040CC', '9A6CEC', 'D4B8FF'], [-1, -.32, .16, .66, .92], '1E0F3C'),   # Morgana : etoffe
 'mauve':   (['46347E', '6C56B4', '957CDC', 'BCA6F4', 'EEE4FF'], [-1, -.3, .1, .62, .9], '34245E'),    # Morgana : cheveux
 'baton':   (['2E1C44', '5A3E74', '8662A0', 'BC9AD0'], [-1, -.3, .3, .8], '1E0F3C'),
 'spectre': (['1E1238', '33225E', '4E388A', '7858C4', 'BCA4F8'], [-1, -.3, .18, .66, .9], '170C2C'),   # Varehim : robe
 'fenrir':  (['2A1732', '46304E', '6A4C68', '967490', 'D0AEBE'], [-1, -.34, .12, .62, .93], '1E0C1E'),   # pelage de cendre, reflet de braise
 'acier':   (['3E4674', '6E7CAC', 'A4B4D6', 'D8E4F6', 'FFFFFF'], [-1, -.35, .08, .6, .9], '262C50'),   # Valen
 'ivoire':  (['8A7CB0', 'BDB2D8', 'E6DFF2', 'FFFFFF'], [-1, -.42, .02, .6], '5E5084'),                # Seraphina
 'rosee':   (['A83A66', 'DE6A92', 'FF9DB8', 'FFD0DC', 'FFF2F4'], [-1, -.35, .08, .6, .9], '6E1A44'),  # Avatar : plumes
 'soleil':  (['B8600E', 'F09A18', 'FFC83E', 'FFE88C', 'FFFBE4'], [-1, -.4, .05, .55, .88], '7A3A0C'), # or clair des saints
 'hale':    (['7E3E48', 'B4705E', 'DDA080', 'F8D0AA'], [-1, -.6, -.2, .15], '5A2438'),               # Solarius : peau
 'pourpre_v': (['3E1A48', '64306E', '8C4C94', 'B87ABC'], [-1, -.3, .3, .85], '28102E'),
 'sang':    (['6E0C2A', 'B4163C', 'F03456', 'FF7C92', 'FFDCE0'], [-1, -.35, .1, .62, .9], '3A0418'),
 'chien':   (['301E5C', '533490', '7A55BC', 'A07CDE', 'E2D2FC'], [-1, -.34, .1, .56, .88], '221546'),
}
def palette():
    base = json.load(open(f'{A}/enhanced.json')); deco = json.load(open(f'{A}/decor.json')); c, r = base['colors'], base['ramps']
    for n in ('bois', 'astral', 'flamme'):
        r[n] = deco['ramps'][n]
        for _, k in r[n]: c[k] = dict(deco['colors'][k])
    for k in ('astral1', 'astral2', 'astral3'): c[k].update(keep=True, weight=1.5)
    for n, (cs, th, line) in NEW.items():
        c[n + '_t'] = {'hex': line, 'line': 'ink'}
        doux = n in ('loup', 'alpha', 'chien')      # poil : traits interieurs dans la couleur du poil, pas en noir
        for i, h in enumerate(cs): c[f'{n}{i}'] = {'hex': h, 'line': f'{n}{max(0, i - 2)}' if doux and i > 1 else n + '_t'}
        r[n] = [[t, f'{n}{i}'] for i, t in enumerate(th)]; r[n + '_loin'] = [[t, f'{n}{max(0, i - 1)}'] for i, t in enumerate(th)]
    c.update(vert_d={'hex': '3F7A1C', 'line': 'ink'}, vert={'hex': '8CE03A', 'line': 'ink', 'weight': 1.5, 'keep': True, 'glow': True}, vert_l={'hex': 'E9FFA0', 'line': 'ink', 'weight': 1.5, 'keep': True, 'glow': True},
             ambre={'hex': 'FFB21E', 'line': 'ink', 'weight': 1.5, 'keep': True, 'glow': True}, ambre_l={'hex': 'FFE98A', 'line': 'ink', 'weight': 1.5, 'keep': True, 'glow': True},
             croc={'hex': 'FFFDF2', 'line': 'ink', 'weight': 1.5, 'keep': True}, croc_d={'hex': 'C9C2D8', 'line': 'ink'}, gueule={'hex': '4A0618', 'line': 'ink'}, vide={'hex': '100818', 'line': 'ink'})
    c['white']['keep'] = True
    r['arcane'] = deco['ramps']['arcane']
    for _, k in r['arcane']: c[k] = dict(deco['colors'][k])
    for i, h in enumerate(('A01040', 'F02C54', 'FF7A88', 'FFE8E0')): c[f'eclipse{i}'] = {'hex': h, 'line': 'ink', 'glow': True, 'weight': 1.15}      # magie rouge
    c['lune'] = {'hex': 'FFF3D0', 'line': 'ink', 'glow': True}; c['lune_o'] = {'hex': 'E8CFA0', 'line': 'ink', 'glow': True}
    r['eclipse'] = [[t, f'eclipse{i}'] for i, t in enumerate((-1, -.3, .15, .6))]
    for n, h in dict(cil='1C0A30', sourcil='3A2168', sclere='DCD0F2', iris_r='F02850', iris_d='8A0E36', iris_c='FFB0B4', levre='D8204C', levre_d='6A0E30', peau_o='D9B2D0', nez='D6AEC6', rose_j='FFA9C0', or_sourcil='B0761E').items(): c[n] = {'hex': h, 'line': 'ink', 'keep': True, 'weight': 1.3}
    for n in ('violet', 'mauve', 'spectre', 'fenrir'):
        for i in (2, 3, 4): c[f'{n}{i}']['line'] = f'{n}0'
    for v in c.values():
        if v.get('line') not in c: v['line'] = 'ink'
    return base

# ---------- reperes ----------
class R:
    """Repere 2D : origine, angle en degres (positif = penche vers l'avant), echelle."""
    def __init__(s, x=0, z=0, a=0, k=1, parent=None):
        if parent: x, z = parent.p(x, z); a += parent.a; k *= parent.k
        s.x, s.z, s.a, s.k = x, z, a, k; s.c, s.s = math.cos(rad(a)), math.sin(rad(a))
    def p(s, x, z): x *= s.k; z *= s.k; return s.x + x * s.c + z * s.s, s.z - x * s.s + z * s.c
W = R()
PAS = 20                      # epaisseur d'un calque
ECH = [1.0]                   # taille generale du personnage, autour du pied
CUR = []; ORDRE = {}
def g3(t, x, z, d, n): X, Z = t.p(x, z); return (X * ECH[0], -(d * t.k + n * PAS), Z * ECH[0])
def _mesh(g, n, mat, v, f, lisse=True):
    ORDRE[g] = n; me = bpy.data.meshes.new(g); me.from_pydata(v, [], f); me.update(); o = bpy.data.objects.new(g, me); bpy.context.scene.collection.objects.link(o)
    sk._finish(o, g, g, mat, None, smooth=lisse); CUR.append(o); return o

# ---------- formes ----------  G = (nom du groupe, calque)
def bille(t, G, mat, x, z, d, r, rot=0, n=20):
    rx, rz, rd = r if isinstance(r, tuple) else (r,) * 3; q = R(x, z, rot, 1, t); v = []; m = n // 2
    for i in range(m + 1):
        b = math.pi * i / m
        for k in range(n): a = TAU * k / n; X, Z = q.p(rx * math.sin(b) * math.cos(a), rz * math.cos(b)); v.append((X * ECH[0], -((d + rd * math.sin(b) * math.sin(a)) * t.k + G[1] * PAS), Z * ECH[0]))
    f = [(i * n + k, i * n + (k + 1) % n, (i + 1) * n + (k + 1) % n, (i + 1) * n + k) for i in range(m) for k in range(n)]
    return _mesh(G[0], G[1], mat, v, f)

def courbe(pts, sub=5, ferme=False):
    """Courbe lisse par tous les points."""
    P = [np.array(p, float) for p in pts]; n = len(P); out = []
    at = (lambda i: P[i % n]) if ferme else (lambda i: P[min(n - 1, max(0, i))])
    for i in range(n if ferme else n - 1):
        a, b, c, e = at(i - 1), at(i), at(i + 1), at(i + 2)
        for k in range(sub): u = k / sub; out.append(.5 * (2 * b + (c - a) * u + (2 * a - 5 * b + 4 * c - e) * u * u + (3 * b - a - 3 * c + e) * u ** 3))
    if not ferme: out.append(P[-1])
    return out

def membre(t, G, mat, pts, rayons, sub=5, n=12, plat=1.0):
    """Tube courbe. pts : (x, z) ou (x, z, d). rayons : un par point. plat : epaisseur vers la camera / largeur."""
    P = [(tuple(p) + (0,))[:3] + (r,) for p, r in zip(pts, rayons)]; C = courbe(P, sub) if sub > 1 else [np.array(p, float) for p in P]; v = []
    for i, q in enumerate(C):
        a, b = C[max(0, i - 1)], C[min(len(C) - 1, i + 1)]; tx, tz = b[0] - a[0], b[1] - a[1]; L = math.hypot(tx, tz) or 1; nx, nz = -tz / L, tx / L; r = max(.05, q[3])
        for k in range(n): w = TAU * k / n; v.append(g3(t, q[0] + nx * r * math.cos(w), q[1] + nz * r * math.cos(w), q[2] + r * plat * math.sin(w), G[1]))
    f = [(i * n + k, i * n + (k + 1) % n, (i + 1) * n + (k + 1) % n, (i + 1) * n + k) for i in range(len(C) - 1) for k in range(n)] + [tuple(range(n)), tuple(range(len(v) - n, len(v)))]
    return _mesh(G[0], G[1], mat, v, f)

def plaque(t, G, mat, pts, d=0, rond=False):
    """Decoupe plate, face a la camera."""
    if rond: pts = [tuple(p) for p in courbe(pts, 5, True)]
    return _mesh(G[0], G[1], mat, [g3(t, x, z, d, G[1]) for x, z in pts], [tuple(range(len(pts)))], False)

def bombe(t, G, mat, pts, d=0, h=5, rond=True, c=None, n=7):
    """Decoupe gonflee comme un coussin : silhouette libre, lumiere de volume. c : centre du coussin."""
    if rond: pts = [tuple(p) for p in courbe(pts, 5, True)]
    c = c or (sum(p[0] for p in pts) / len(pts), sum(p[1] for p in pts) / len(pts)); v = []; m = len(pts)
    for i in range(n + 1):
        s = math.cos(math.pi / 2 * i / n)
        for x, z in pts: v.append(g3(t, c[0] + (x - c[0]) * s, c[1] + (z - c[1]) * s, d + h * math.sin(math.pi / 2 * i / n), G[1]))
    f = [(i * m + k, i * m + (k + 1) % m, (i + 1) * m + (k + 1) % m, (i + 1) * m + k) for i in range(n) for k in range(m)]
    return _mesh(G[0], G[1], mat, v, f)

def nappe(t, G, mat, F, nu=36, nv=14, cond=None):
    """Tissu : F(u, v) -> (x, z, d), u et v de 0 a 1. mat peut etre une liste, cond(u, v) choisit."""
    v = [g3(t, *F(i / nu, j / nv), G[1]) for j in range(nv + 1) for i in range(nu + 1)]; w = nu + 1
    f = [(j * w + i, j * w + i + 1, (j + 1) * w + i + 1, (j + 1) * w + i) for j in range(nv) for i in range(nu)]
    o = _mesh(G[0], G[1], mat, v, f)
    if cond: o.data.polygons.foreach_set('material_index', [int(cond((i + .5) / nu, (j + .5) / nv)) for j in range(nv) for i in range(nu)])
    return o

def pointes(t, G, mat, bord, long_, larg, ang, d=0, plat=.5):
    """Touffes de poils pointues le long d'une suite de points ; ang : direction en degres (0 = droite, 90 = haut)."""
    for i, (x, z) in enumerate(bord):
        L, a = (long_[i % len(long_)] if isinstance(long_, (list, tuple)) else long_), rad(ang(i) if callable(ang) else ang)
        membre(t, G, mat, [(x - math.cos(a) * larg * .5, z - math.sin(a) * larg * .5, d), (x + math.cos(a) * L * .45, z + math.sin(a) * L * .45, d), (x + math.cos(a) * L, z + math.sin(a) * L, d)], [larg, larg * .72, .2], 4, 10, plat)

def genou(a, b, l1, l2, sens=1):
    """Articulation entre a et b (x, z) : sens 1 = plie vers la droite quand b est sous a."""
    dx, dz = b[0] - a[0], b[1] - a[1]; L = min(math.hypot(dx, dz), l1 + l2 - .01) or .01; k = (l1 * l1 - l2 * l2 + L * L) / (2 * L); h = math.sqrt(max(0, l1 * l1 - k * k)); ux, uz = dx / L, dz / L
    return a[0] + ux * k - uz * h * sens, a[1] + uz * k + ux * h * sens

def eclat(t, G, x, z, r, c1='white', c2='astral2', d=8):
    """Etincelle a quatre branches."""
    if r <= 0: return
    e = max(.8, r * .13); f = lambda R_, E: [(x, z + R_), (x + E, z + E), (x + R_, z), (x + E, z - E), (x, z - R_), (x - E, z - E), (x - R_, z), (x - E, z + E)]
    plaque(t, G, c2, f(r, e * 1.7), d); plaque(t, G, c1, f(r * .72, e), d + 1)

def motif(t, G, lignes, x, z, coul, d=0):
    """Relief de facettes d'un pixel (yeux, bouche). x, z : coin haut gauche, cale sur la grille."""
    X, Z = t.p(x, z); X, Z = round(X * ECH[0]), round(Z * ECH[0]); v = []; f = []; idx = []; noms = sorted(set(coul.values()))
    for j, l in enumerate(lignes):
        for i, k in enumerate(l):
            if k in coul: n = len(v); Y = -(d + G[1] * PAS); v += [(X + i, Y, Z - j - 1), (X + i + 1, Y, Z - j - 1), (X + i + 1, Y, Z - j), (X + i, Y, Z - j)]; f.append((n, n + 1, n + 2, n + 3)); idx.append(noms.index(coul[k]))
    if not f: return
    o = _mesh(G[0], G[1], noms, v, f, False); o.data.polygons.foreach_set('material_index', idx); return o

def croissant(t, G, mat, x, z, r, creux=.35, a=0, d=0, n=18, ep=0):
    """Croissant de lune. a : direction de l'ouverture (0 = droite, 90 = haut)."""
    q = R(x, z, -a, 1, t); o = math.radians(48); P = [(r * math.cos(o + (TAU - 2 * o) * k / n), r * math.sin(o + (TAU - 2 * o) * k / n)) for k in range(n + 1)]
    x0, z0 = P[0]; c = x0 - r * creux; rr = math.hypot(x0 - c, z0); b = math.atan2(z0, x0 - c); P += [(c + rr * math.cos(b + (TAU - 2 * b) * k / n), rr * math.sin(b + (TAU - 2 * b) * k / n)) for k in range(n - 1, 0, -1)]
    return bombe(q, G, mat, P, d, ep, False) if ep else plaque(q, G, mat, P, d)

def disque(t, G, mat, x, z, r, d=0, n=36):
    rx, rz = r if isinstance(r, tuple) else (r, r); return plaque(t, G, mat, [(x + rx * math.cos(TAU * k / n), z + rz * math.sin(TAU * k / n)) for k in range(n)], d)

def anneau(t, G, mat, x, z, r, e, d=0, a0=0, a1=1, n=40):
    """Arc plat de rayon r (ou (rx, rz)) et d'epaisseur e, de a0 a a1 (tours)."""
    rx, rz = r if isinstance(r, tuple) else (r, r); v = []
    for k in range(n + 1): a = TAU * (a0 + (a1 - a0) * k / n); v += [g3(t, x + (rx + s * e) * math.cos(a), z + (rz + s * e) * math.sin(a), d, G[1]) for s in (-.5, .5)]
    return _mesh(G[0], G[1], mat, v, [(2 * k, 2 * k + 1, 2 * k + 3, 2 * k + 2) for k in range(n)], False)

def flamme(t, G, x, z, L, w, a, ph, k=0, d=0, tons=('flamme1', 'flamme2', 'flamme3')):
    """Langue de feu en trois tons ; a : direction (90 = haut) ; elle danse deux fois par boucle."""
    L *= 1 + .16 * sin(2 * ph + k * .37); q = R(x, z, 90 - a, 1, t); y = 2.2 * sin(ph + k * .29)
    for i, m in enumerate(tons):
        e = (1, .7, .4)[i]; l = L * (1, .74, .46)[i]; b = w * .25 * i
        membre(q, G, m, [(0, b - w * .4), (-.1 * w, l * .28), (y * .5 * e, l * .62), (y * e, l)], [w * e * .8, w * e, w * e * .58, .2], 5, 10, .3)
        o = CUR[-1]; o.location.y = -(d + i * 3.2)

def hasard(*k):
    """Nombre fixe de 0 a 1 tire de quelques entiers."""
    v = 2166136261
    for i in k: v = ((v ^ (int(i) + 911)) * 16777619) & 0xffffffff; v ^= v >> 13
    return (v * 1274126177 & 0xffffffff) / 2 ** 32

def trous(cond, pas=3, boite=(-54, 0, 54, 104)):
    """Fenetres decoupees devant tout (matiere holdout) : le personnage s'efface la ou cond(x, z) est vrai."""
    m = bpy.data.materials.get('TROU')
    if not m:
        m = bpy.data.materials.new('TROU'); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); h = nt.nodes.new('ShaderNodeHoldout'); s = nt.nodes.new('ShaderNodeOutputMaterial'); nt.links.new(h.outputs[0], s.inputs[0])
    v = []; f = []
    for i in range(int(boite[0] // pas), int(boite[2] // pas)):
        for j in range(int(boite[1] // pas), int(boite[3] // pas)):
            if cond((i + .5) * pas, (j + .5) * pas): n = len(v); v += [(i * pas, -894, j * pas), ((i + 1) * pas, -894, j * pas), ((i + 1) * pas, -894, (j + 1) * pas), (i * pas, -894, (j + 1) * pas)]; f.append((n, n + 1, n + 2, n + 3))
    if f: o = _mesh('trou', 47, 'ink', v, f, False); o.data.materials.clear(); o.data.materials.append(m)

# ---------- images ----------
CLIPS = []; NF = [0]
def anim(nom, n, dessin, ms=100):
    """dessin(i, i / n) construit toute l'image i."""
    seul = os.environ.get('SEUL')                       # essai rapide : SEUL=marche:0,3
    if seul and not any(s.split(':')[0] == nom for s in seul.split()): return
    imgs = list(range(n))
    if seul: s = next(s for s in seul.split() if s.split(':')[0] == nom); imgs = [int(k) for k in s.split(':')[1].split(',')] if ':' in s else imgs
    fr = []
    for i in imgs:
        NF[0] += 1; f = NF[0]; CUR.clear(); dessin(i, i / n); fr.append(f)
        for o in CUR:
            for q, h in ((f - 1, True), (f, False), (f + 1, True)): o.hide_render = h; o.keyframe_insert('hide_render', frame=q)
    CLIPS.append((nom, fr, ms))
def debut(px): sk.new(px=px, palette=palette())
def fin(nom, **k):
    for c, fr, ms in CLIPS: sk.render(c, frames=fr, ms=ms, priority=dict(ORDRE), min_island=k.get('ilot', 3))
    sk.done(nom)

def pied(x, z, a, pointe, talon):
    """Repere d'un pied : il tourne sur la pointe ou sur le talon sans s'enfoncer dans le sol."""
    s = math.sin(rad(a)); h = max(0, pointe * s, -talon * s); return R(x + (pointe * (1 - math.cos(rad(a))) if a > 0 else 0), z + (h if z < 1.5 else h * .6), a)

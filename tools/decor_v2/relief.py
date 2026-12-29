#!/usr/bin/env python3
"""Normal maps du sol de la map v2 : <asset>_relief.png, a cote de l'image dans Resources/GothicArt/World/V2.
Rejoue le build.py d'origine dans Blender et enregistre l'orientation reelle des faces a la place des identifiants de groupe.
Rouge = pente vers la droite, vert = pente vers le haut de l'image, bleu = face au ciel ; (128, 128, 255) = plat.

Usage : tools/decor_v2/relief.py [ASSET ...]        (sans argument : tous les sols)
Modeles lus ici, sauf ceux qui dependent de _planche_v3_sols, garde seulement dans Builds/sprites/decor_v2. Deux rendus a la fois.
Refaire le relief quand une image du sol change."""
import os, subprocess, sys

ASSETS = ['tile_allee', 'tile_parvis', 'tile_terrasse', 'tile_terre', 'tile_herbe', 'bord_allee', 'coin_allee', 'bord_terrasse', 'coin_terrasse',
          'bord_terre', 'coin_terre', 'bordure_parvis', 'bout_parvis', 'seuil_parvis', 'dalle_sentier', 'anneau_autel', 'medaillon',
          'decal_racines', 'decal_mousse', 'decal_terre_usee']
Z_MAX = 40.0            # hauteur (px) codee dans le bleu du rendu brut
HERBE = .45             # force du relief de l'herbe et de la mousse, tire de leurs hauteurs : leurs brins sont des aplats


def dans_blender(build):
    """Cote Blender : meme scene, meme camera, seul le materiau de la seconde passe change."""
    import bpy, runpy
    sys.path.insert(0, os.environ['SPRITEKIT'])
    import spritekit as sk

    def normales():
        m = bpy.data.materials.get('SK_RELIEF')
        if m: return m
        m = bpy.data.materials.new('SK_RELIEF'); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); N = nt.nodes.new; tie = nt.links.new
        g, a, b, z, c, e, o = (N('ShaderNode' + t) for t in ('NewGeometry', 'SeparateXYZ', 'SeparateXYZ', 'Math', 'CombineXYZ', 'Emission', 'OutputMaterial'))
        tie(g.outputs['Normal'], a.inputs[0]); tie(g.outputs['Position'], b.inputs[0])
        for i in (0, 1):
            k = N('ShaderNodeMath'); k.operation = 'MULTIPLY_ADD'; k.inputs[1].default_value = k.inputs[2].default_value = .5; tie(a.outputs[i], k.inputs[0]); tie(k.outputs[0], c.inputs[i])
        z.operation = 'DIVIDE'; z.inputs[1].default_value = Z_MAX; tie(b.outputs[2], z.inputs[0]); tie(z.outputs[0], c.inputs[2])
        tie(c.outputs[0], e.inputs[0]); tie(e.outputs[0], o.inputs[0]); return m
    sk._id_material = normales
    sys.argv = [build]; runpy.run_path(build, run_name='__main__')


def assembler(asset, out, dest):
    """Cote images : moyenne par pixel, herbe tiree des hauteurs, controle de l'alignement avec l'image du jeu."""
    import json
    import numpy as np
    from PIL import Image
    M = json.load(open(f'{out}/meta.json')); ss = M['ss']; c = M['clips'][0]; t = c['tile']; B = c['border']; jeu = np.asarray(Image.open(f'{dest}/{asset}.png').convert('RGBA')).astype(int)
    bandes, justes = [], []
    lin = lambda v: np.where(v <= .04045, v / 12.92, ((v + .055) / 1.055) ** 2.4)
    bloc = lambda a: a.reshape(a.shape[0] // ss, ss, a.shape[1] // ss, ss, -1).transpose(0, 2, 1, 3, 4).reshape(a.shape[0] // ss, a.shape[1] // ss, ss * ss, -1)
    for k in range(c['n']):
        coul, brut = (np.asarray(Image.open(f"{out}/raw/{c['clip']}_{c['view']}_{x}{k}.png").convert('RGBA')).astype(np.float32) / 255 for x in 'ci')
        coul, brut = bloc(coul), bloc(brut); plein = brut[..., 3:] > .5; n = np.maximum(plein.sum(2), 1); v = lin(brut[..., :3])
        xy = ((v[..., :2] * 2 - 1) * plein).sum(2) / n; z = (v[..., 2:] * plein).sum(2)[..., 0] / n[..., 0] * Z_MAX; med = np.median(coul[..., :3], 2) * 255; la = plein.mean(2)[..., 0] >= .5
        by, bx = B * ('y' in t), B * ('x' in t); coupe = lambda a: a[by:a.shape[0] - by, bx:a.shape[1] - bx]; xy, z, med, la = map(coupe, (xy, z, med, la))
        h, w = z.shape; img = jeu[:h, k * w:(k + 1) * w]; dessin = img[..., 3] > 127; vert = dessin & (img[..., 1] > img[..., 0]) & (img[..., 1] > img[..., 2])
        justes.append((np.abs(med - img[..., :3]).max(-1) < 6)[dessin & la].mean())
        def pente(axe, sens):                             # hauteur du voisin suivant moins celle du precedent, dans la meme herbe
            r = [np.where(np.roll(vert, d, axe), np.roll(z, d, axe), z) for d in (-1, 1)]
            return np.clip(r[0] - r[1], -2.5, 2.5) / 2 * sens
        dx, dy = pente(1, 1), pente(0, -1); brin = np.stack((-dx, -dy), -1) * HERBE; brin /= np.sqrt(1 + (brin ** 2).sum(-1, keepdims=True))
        xy = np.where(vert[..., None], brin, xy); xy = np.where((dessin & la)[..., None], xy, 0)
        haut = np.sqrt(np.clip(1 - (xy ** 2).sum(-1), 0, 1)); bandes.append(np.round(np.dstack((xy * 127 + 128, haut * 127 + 128))).clip(0, 255).astype(np.uint8))
    img = np.concatenate(bandes, 1); ok = min(justes)
    assert img.shape[:2] == jeu.shape[:2], f'{asset} : {img.shape} au lieu de {jeu.shape}'
    pente = np.hypot(img[..., 0] / 127. - 1, img[..., 1] / 127. - 1)
    print(f"{asset}: {c['n']} image(s), {ok:.0%} des pixels identiques a l'image du jeu, pente moyenne {pente.mean():.2f}, max {pente.max():.2f}" + ('' if ok > .8 else '   ALIGNEMENT DOUTEUX, rien n\'est ecrit'))
    if ok > .8: Image.fromarray(img).save(f'{dest}/{asset}_relief.png')
    return ok > .8


if __name__ == '__main__':
    if '--blender' in sys.argv: dans_blender(sys.argv[sys.argv.index('--blender') + 1]); sys.exit()
    if sys.argv[1:2] == ['--assembler']: sys.exit(not assembler(*sys.argv[2:5]))
    from concurrent.futures import ThreadPoolExecutor
    ici = os.path.dirname(os.path.abspath(__file__)); jeu = os.path.dirname(os.path.dirname(ici)); kit = os.path.expanduser('~/.claude/skills/blender-pixel-asset/scripts')
    blender = os.environ.get('BLENDER', '/Applications/Blender.app/Contents/MacOS/Blender')

    def un(asset):
        build = f'{ici}/{asset}/build.py'
        if '_planche_v3_sols' in open(build).read(): build = f'{jeu}/Builds/sprites/decor_v2/{asset}/build.py'
        out = f'{jeu}/Builds/sprites/relief/{asset}'; os.makedirs(out, exist_ok=True); env = dict(os.environ, SPRITE_OUT=out, SPRITEKIT=kit)
        with open(f'{out}/blender.log', 'w') as log: subprocess.run([blender, '-b', '--factory-startup', '--disable-autoexec', '--python-exit-code', '1', '--python', os.path.abspath(__file__), '--', '--blender', build], env=env, stdout=log, stderr=log)
        if 'SPRITEKIT DONE' not in open(f'{out}/blender.log').read(): print(f'{asset}: Blender a echoue, voir {out}/blender.log'); return False
        return subprocess.run(['bash', '-c', f'. "{kit}/env.sh"; py "$@"', 'relief', os.path.abspath(__file__), '--assembler', asset, out, f'{jeu}/Assets/Resources/GothicArt/World/V2'], env=env).returncode == 0
    with ThreadPoolExecutor(2) as file: sys.exit(not all(list(file.map(un, sys.argv[1:] or ASSETS))))

"""Planches de controle (PIL : assemblage seulement). planche.py -> ../_planche_filles/"""
import os, numpy as np
from PIL import Image
D = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); DV = os.path.join(D, '..', 'decor_v2'); O = os.path.join(D, '_planche_filles'); R = os.path.abspath(os.path.join(D, '..', '..', '..'))
IDS = [i for i in 'study barista artist goth cheer queen cheer_junior geek goth_junior hipster'.split() if os.path.exists(f'{D}/fille_{i}/out/fille_{i}_marche.png')]
rd = lambda p: Image.open(p).convert('RGBA'); case = lambda s, k: s.crop((84 * k, 0, 84 * k + 84, 84))
F = {(i, c): rd(f'{D}/fille_{i}/out/fille_{i}_{c}.png') for i in IDS for c in ('marche', 'attente', 'charmee_marche', 'charmee_attente')}
VA, VC = (rd(f'{R}/Assets/Resources/GothicArt/Characters/Designs/design_v3_{x}.png') for x in ('attente', 'course'))
halo = rd(f'{DV}/halo_rond/out/halo_rond.png'); lamp = rd(f'{DV}/lampadaire/out/lampadaire.png')
def sol(n, w, h):
    t = rd(f'{DV}/{n}/out/{n}.png'); o = Image.new('RGBA', (w, h)); [o.paste(t, (x, y)) for x in range(0, w, t.width) for y in range(0, h, t.height)]; return o
def ombre(sc, x, y):
    a = np.asarray(halo.resize((52, 20))).astype(float).copy(); a[..., :3] = (13, 5, 20); a[..., 3] *= .8; sc.alpha_composite(Image.fromarray(a.astype(np.uint8)), (x - 26, y - 11))
def scene(k=0, pas=56, clips=('attente', 'marche', 'charmee_marche', 'charmee_attente')):
    w = 84 + pas * (len(IDS) + 1) + 40; h = 88 * len(clips); sc = sol('tile_allee', w, h)
    for r in range(len(clips)):
        if r % 2: sc.paste(sol('tile_herbe', w, 88), (0, 88 * r))
    for r, c in enumerate(clips):
        im = [case(VC if 'marche' in c else VA, k % (8 if 'marche' in c else 4))] + [case(F[i, c], k % (8 if 'marche' in c else 4)) for i in IDS]
        for j, a in enumerate(im):
            x, y = 40 + pas * j, 82 + 88 * r
            if j: ombre(sc, x, y)
            sc.alpha_composite(a, (x - 42, y - 78 if y >= 78 else 0))
        sc.alpha_composite(lamp.crop((36, 56, 108, 144)), (w - 72, 88 * r))
    return sc.convert('RGB')
def fois(a, rgb): return Image.fromarray((np.asarray(a).astype(float) * np.array(rgb)).clip(0, 255).astype(np.uint8))
if __name__ == '__main__':
    os.makedirs(O, exist_ok=True); s = scene(); s.save(f'{O}/taille_reelle_neutre.png'); n = fois(s, (.7, .7, .7)); n.save(f'{O}/nuit_x0.7.png'); b = fois(s, (.62, .65, .92)); b.save(f'{O}/nuit_bleue.png')
    v = Image.new('RGB', (s.width, s.height * 2)); v.paste(s, (0, 0)); v.paste(n, (0, s.height)); v = v.resize((v.width * 2, v.height * 2), 0); v.save(f'{O}/_planche.png')
    # silhouettes en noir
    w = 60 * len(IDS); o = Image.new('RGB', (w, 160), (196, 190, 214))
    for r, c in enumerate(('attente', 'marche')):
        for j, i in enumerate(IDS): a = case(F[i, c], 0 if not r else 3); o.paste((12, 6, 20), (60 * j - 12, 80 * r), a.split()[3])
    o.resize((w * 3, 480), 0).save(f'{O}/silhouettes.png')
    for nom, cl in (('marche', ('marche',)), ('charmee', ('charmee_marche',)), ('attente', ('attente', 'charmee_attente'))):
        fr = [scene(k, 60, cl) for k in range(8 if nom != 'attente' else 4)]; fr = [f.resize((f.width * 2, f.height * 2), 0) for f in fr]
        fr[0].save(f'{O}/{nom}.gif', save_all=True, append_images=fr[1:], duration=100 if nom != 'attente' else [520, 180, 420, 160], loop=0)

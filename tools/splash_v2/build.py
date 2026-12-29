#!/usr/bin/env python3
"""Ouverture V2 « OFG Studio » : rend l'animation complete en 320x180.

    python3 tools/splash_v2/build.py [--gif dossier]

Ecrit les planches lues par le jeu dans Assets/Resources/GothicArt/SplashV2/ et, avec --gif,
le GIF et une planche-contact. Les instants sont repris dans OfgSplashScreenV2.cs.
"""
import math
import os
import sys
from multiprocessing import Pool
import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import logo
import scene as sc
from scene import W, H, CX, over, radial

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
OUT = os.path.join(ROOT, 'Assets', 'Resources', 'GothicArt', 'SplashV2')
FPS, COLS, ROWS = 20, 6, 11

# --- instants cles (secondes) ---
LOGO_IN, SHEEN, EYES, REVEAL, OPEN, HOLD, SNAP, BITE = 0.15, 0.70, 1.15, 1.55, 1.70, 2.25, 2.40, 2.50
RELEASE, EYES_SHUT, CREDIT, TIDE, FULL, END = 3.05, 3.35, 3.55, 4.30, 5.15, 5.80
N = int(round(END * FPS))

GROUND = 172.0
UP_Y, LOW_Y = 74, 106          # points de percement
WOUNDS = [(CX - 66, 66, 1.0, 0.00), (CX + 66, 68, 1.1, 0.08), (CX - 50, 107, .7, 0.16), (CX + 50, 107, .75, 0.24)]


def c01(v): return max(0.0, min(1.0, v))
def ramp(t, a, b): return c01((t - a) / (b - a))
def ss(u): return u * u * (3 - 2 * u)
def out3(u): return 1 - (1 - u) ** 3
def mix(a, b, u): return a + (b - a) * u


# ---------------------------------------------------------------- logo brise
def shatter(parts):
    """Coupe O et G suivant une fissure en zigzag partant de la morsure ; renvoie des morceaux independants."""
    yy, xx = np.mgrid[0:logo.LOGO_H, 0:logo.LOGO_W]
    out = []
    for name, wx, slope in (('O', 44, 0.35), ('G', 173, -0.12)):
        zig = np.array([0, 2, 3, 1, -1, -2, 0, 2])[(yy // 4) % 8]
        side = xx > wx + (yy - 34) * slope + zig
        for keep, sg in ((side, 1), (~side, -1)):
            p = parts[name].copy()
            p[~keep] = 0
            out.append((name, sg, p))
    fy = 36 + np.array([0, 1, 3, 2, 0, -2, -1, 1])[(xx // 3) % 8]
    for keep, sg in ((yy < fy, -1), (yy >= fy, 1)):
        p = parts['F'].copy(); p[~keep] = 0
        out.append(('F', sg, p))
    out.append(('STUDIO', 0, parts['STUDIO']))
    return out


# decalage final (x, y) et angle de chaque morceau : quelques pixels, le nom reste lisible
REST = {('O', 1): (2, 4, -5), ('O', -1): (-4, 1, 4), ('G', 1): (3, 4, -3), ('G', -1): (-3, 0, 3),
        ('F', -1): (1, -3, 5), ('F', 1): (0, 3, 0), ('STUDIO', 0): (0, 0, 0)}


def place(sprite, dx, dy, ang):
    im = Image.fromarray(sprite)
    if abs(ang) > 0.2:
        box = im.getbbox()
        im = im.rotate(ang, Image.NEAREST, center=((box[0] + box[2]) / 2, (box[1] + box[3]) / 2))
    full = Image.new('RGBA', (W, H))
    full.paste(im, (logo.LOGO_X + round(dx), logo.LOGO_Y + round(dy)))
    return logo._with_outline(np.asarray(full))


def stain(rgba, t):
    """Sang qui imbibe l'acier autour des quatre plaies, en restant dans les lettres."""
    k = ramp(t, BITE, BITE + 0.5)
    a = rgba.astype(np.float32)
    steel = (a[..., 3] > 0) & (a[..., :3].sum(-1) > 60)
    for i, (x, y, s, _) in enumerate(WOUNDS):
        ang = np.arctan2(sc.YY - y, sc.XX - x)
        d = np.hypot(sc.XX - x, (sc.YY - y) * 0.8) / (1 + .22 * np.sin(ang * 3 + i * 2) + .14 * np.cos(ang * 5 - i))
        r = 11 * s * (0.45 + 0.55 * k)
        lum = a[..., :3].mean(-1) / 255
        for rad, col in ((r, (196, 26, 46)), (r * .72, (160, 22, 38)), (r * .4, (74, 14, 26))):
            m = steel & (d < rad)
            a[m, :3] = np.array(col) * (0.62 + 0.5 * lum[m, None])
    return np.clip(a, 0, 255).astype(np.uint8)


# ---------------------------------------------------------------- particules deterministes
def make_bits():
    r = np.random.RandomState(41)
    blood, shards = [], []
    for wx, wy, s, _ in WOUNDS:
        for _i in range(int(30 * s)):
            an = r.rand() * 2 * math.pi; v = 40 + 150 * r.rand() ** 1.5
            blood.append((wx, wy, math.cos(an) * v, math.sin(an) * v - 45, r.randint(0, 4), .45 + .6 * r.rand()))
    for _i in range(26):
        o = WOUNDS[r.randint(0, 2)]; an = -math.pi * r.rand(); v = 30 + 95 * r.rand()
        shards.append((o[0] + r.randint(-10, 11), o[1] + r.randint(-6, 12), math.cos(an) * v, math.sin(an) * v, r.randint(1, 4), r.rand() * 9))
    embers = [(r.rand() * W, r.rand() * H, 5 + 9 * r.rand(), r.rand() * 6.3, r.randint(0, 3)) for _i in range(26)]
    return blood, shards, embers


def px(img, x, y, col):
    x, y = int(round(x)), int(round(y))
    if 0 <= x < W and 0 <= y < H:
        img[y, x] = col


def draw_embers(img, embers, t, k):
    cols = [(98, 16, 30), (160, 22, 38), (230, 44, 60)]
    for x, y, v, ph, c in embers:
        if math.sin(t * 2.4 + ph * 3) < -0.35 or k < 0.4:
            continue
        px(img, x + 4 * math.sin(t * .9 + ph), (y - v * t) % H, cols[c])


def draw_blood(img, blood, t):
    s = t - BITE
    if s < 0:
        return
    for x, y, vx, vy, size, life in blood:
        if s > life:
            continue
        drag = (1 - math.exp(-1.6 * s)) / 1.6
        X, Y = x + vx * drag, y + vy * s + 160 * s * s
        d = max(1.0, math.hypot(vx * math.exp(-1.6 * s), vy + 320 * s))
        ux, uy = vx * math.exp(-1.6 * s) / d, (vy + 320 * s) / d
        for q in range(size + 1):
            px(img, X - ux * q, Y - uy * q, (230, 44, 60) if q == 0 else (160, 22, 38))
        if size == 3:
            px(img, X + 1, Y, (196, 26, 46)); px(img, X, Y + 1, (128, 18, 34)); px(img, X + 1, Y + 1, (128, 18, 34))


def draw_shards(img, shards, t):
    s = t - BITE
    if s < 0:
        return
    for x, y, vx, vy, size, ph in shards:
        X, Y = x + vx * s * .8, y + vy * s + 135 * s * s
        if Y > H:
            continue
        w = 1 + int(abs(math.sin(ph + s * 9)) * size)
        for j in range(size):
            for i in range(max(1, w - j)):
                px(img, X + i, Y + j, logo.STEEL[4 if i + j == 0 else 2])


def draw_drip(img, x, y, scale, s):
    """Coulure organique : large a la plaie, fine au milieu, goutte ronde qui se detache."""
    if s <= 0:
        return
    grow = 46 * scale * ss(c01(s / 1.5))
    for q in range(int(grow)):
        u = q / max(1.0, grow)
        hw = mix(2.6, 0.7, min(1, u * 1.7)) * scale + (0.5 if u > .85 else 0)
        wob = 0.8 * math.sin(q * .16 + x)
        for i in range(int(round(-hw)), int(round(hw)) + 1):
            c = (230, 44, 60) if i == int(round(-hw)) and hw > .8 else ((104, 6, 18) if i == int(round(hw)) and hw > .8 else (174, 14, 30))
            px(img, x + wob + i, y + q, c)
    tip = y + grow; wob = 0.8 * math.sin(grow * .16 + x)
    drops = [(tip, 1.0)]
    for d0 in (1.05, 1.75):
        f = s - d0 * (1.25 - .25 * scale)
        if f > 0:
            drops.append((tip + 3 + 210 * f * f, .9))
    shape = ["..#..", ".###.", "#o###", "#####", ".###."] if scale > .9 else [".#.", "#o#", "###"]
    for yy, _k in drops:
        if yy > H + 4:
            continue
        for j, row in enumerate(shape):
            for i, ch in enumerate(row):
                if ch != '.':
                    px(img, x + wob + i - len(row) // 2, yy + j - 1, (255, 170, 168) if ch == 'o' else (196, 26, 46))


def draw_tide(img, t):
    """Maree de sang : monte jusqu'a couvrir le logo, la lune s'y reflete."""
    u = ramp(t, TIDE, FULL)
    if u <= 0:
        return
    level = mix(H + 8, 58, ss(u))
    x = np.arange(W)
    amp = 1.0 + 3.0 * math.sin(math.pi * min(1, u))
    surf = level + amp * np.sin(x * .055 + t * 5) + amp * .6 * np.sin(x * .13 - t * 7.5)
    depth = sc.YY - surf[None, :]
    bands = [(0, (230, 44, 60)), (1, (196, 26, 46)), (3, (160, 22, 38)), (8, (128, 18, 34)), (20, (98, 16, 30)), (40, (74, 14, 26)), (70, (54, 12, 22))]
    checker = ((sc.XX + sc.YY) % 2) * 2.0
    for d, c in bands:
        img[(depth - (checker if d >= 8 else 0)) >= d] = c
    refl = (np.abs(sc.XX - 158 - 3 * np.sin(sc.YY * .7 + t * 6)) < 15 - depth * .16) & (depth > 5) & (depth < 80) & ((sc.YY.astype(int) % 5) < 2)
    img[refl] = (196, 26, 46)
    n = np.random.RandomState(5).rand(H, W)
    glint = (np.maximum(n, np.roll(n, 1, 1)) > .994) & (depth > 4) & (np.sin(t * 6 + n * 900) > 0)
    img[glint] = (230, 44, 60)


# ---------------------------------------------------------------- chronologie
def vampire_pose(t):
    if t < EYES:
        return None
    lift = ss(ramp(t, OPEN, HOLD)); antic = ss(ramp(t, HOLD, SNAP)); snap = ramp(t, SNAP, BITE) ** 3
    away = ss(ramp(t, RELEASE, RELEASE + .75))
    ey = mix(20, 8, lift) - 2 * antic
    lip = mix(39, 32, lift) - 3 * antic
    low = mix(136, 150, lift) + 4 * antic
    ey, lip, low = mix(ey, 21, snap), mix(lip, 47, snap), mix(low, 126, snap)
    if BITE <= t < RELEASE:
        q = math.sin(t * 70) * .8
        lip += q; low -= q
    ey -= 26 * away; lip -= 34 * away; low += 44 * away
    lit = mix(0, .34, ss(ramp(t, REVEAL - .3, REVEAL + .1))) + .66 * ss(ramp(t, OPEN, OPEN + .4))
    lid = out3(ramp(t, EYES, EYES + .25))
    if 1.42 <= t < 1.52:
        lid *= .15                                    # un clignement, juste avant de se montrer
    lid *= 1 - ramp(t, EYES_SHUT, EYES_SHUT + .22)
    shown = ss(ramp(t, EYES, EYES + .5)) * (1 - ss(ramp(t, RELEASE + .15, RELEASE + .75)))
    return ey, lip, low, 40 * (1 - ss(ramp(t, EYES, OPEN + .3))) + 60 * away, lit, lid, shown


class Renderer:
    def __init__(self):
        self.sky, self.far, self.near = sc.build_background()
        self.parts = logo.build()
        self.pieces = shatter(self.parts)
        self.blood, self.shards, self.embers = make_bits()
        self.credit = logo.small_text('MADE WITH UNITY')

    def logo_layer(self, t):
        full = np.zeros((H, W, 4), np.uint8)
        k = 0.0 if t < BITE else (out3(ramp(t, BITE, BITE + .16)) + .28 * math.sin(math.pi * ramp(t, BITE, BITE + .3)))
        src = self.pieces if t >= BITE else [(n, 0, p) for n, p in self.parts.items()]
        for name, sg, spr in src:
            dx, dy, ang = REST.get((name, sg), (0, 0, 0)) if t >= BITE else (0, 0, 0)
            r = place(spr, dx * k, dy * k, ang * k)
            m = r[..., 3] > 0
            full[m] = r[m]
        if t >= BITE:
            full = stain(full, t)
        # apparition : trame qui se remplit du haut vers le bas
        u = ramp(t, LOGO_IN, LOGO_IN + .5)
        if u < 1:
            th = np.tile(sc.BAYER, (H // 4 + 1, W // 4 + 1))[:H, :W] + .47
            full[th + (sc.YY - logo.LOGO_Y) / logo.LOGO_H > u * 2.05] = 0
        # reflet diagonal, uniquement sur les lettres
        s = ramp(t, SHEEN, SHEEN + .4)
        if 0 < s < 1:
            pos = sc.XX + sc.YY * .6 - mix(60, 380, s)
            steel = full[..., :3].sum(-1) > 200
            full[steel & (np.abs(pos) < 7) & (full[..., 3] > 0)] = (255, 250, 252, 255)
            full[steel & (np.abs(pos + 13) < 2) & (full[..., 3] > 0)] = (255, 250, 252, 255)
        return full

    def frame(self, t):
        pose = vampire_pose(t)
        gone = ramp(t, FULL + .15, END - .05)
        rgb = sc.draw_moon(self.sky.copy(), mix(.25, 1, ss(ramp(t, 0, .5))) , ss(ramp(t, FULL - .5, FULL + .1)))
        rgb = over(over(rgb, self.far), self.near)
        rgb = sc.draw_mist(rgb, t, 1)
        if pose:
            ey, lip, low, rise, lit, lid, shown = pose
            a, e = sc.draw_vampire(ey, lip, low, rise, lit, lid)
            rgb = rgb * (1 - .62 * shown)
            rgb = over(rgb, a, shown)
            rgb = over(rgb, e)
            halo = (radial(126, ey + 1, 30, 15) + radial(194, ey + 1, 30, 15)) ** 2
            rgb = rgb + halo * np.array([130, 16, 24]) * lid
        if BITE + .04 <= t < BITE + .6:                      # onde de choc : anneau fin, pas une tache
            u = (t - BITE) / .6
            d = np.hypot((sc.XX - CX) / 1.5, sc.YY - 88)
            ring = np.clip(1 - np.abs(d - 12 - 150 * out3(u)) / (5 * (1 - u) + 1), 0, 1) * (1 - u)
            rgb = rgb + ring[..., None] * np.array([190, 40, 50])
        rgb = rgb * mix(.12, 1, ss(ramp(t, 0, .45)))
        img = sc.quantize(np.clip(rgb, 0, 255))
        draw_embers(img, self.embers, t, ramp(t, 0, .8))

        lg = self.logo_layer(t)
        m = lg[..., 3] > 0
        img[m] = lg[m][:, :3]
        if t >= BITE + .05:
            for x, y, s, dl in WOUNDS:
                draw_drip(img, x, y, s, t - BITE - .1 - dl)
        draw_shards(img, self.shards, t)
        if pose and t >= REVEAL and pose[6] > .5:
            f = sc.draw_fangs(pose[1], pose[2], t >= BITE)
            a = f[..., 3].copy()
            f[..., :3] *= pose[4]
            col = sc.quantize(f[..., :3] / np.maximum(a[..., None], 1e-3), 0)
            edge = logo._dilate(a > .5) & ~(a > .5)
            img[edge] = logo.OUTLINE
            img[a > .5] = col[a > .5]
        draw_blood(img, self.blood, t)
        if CREDIT <= t:
            h, w = self.credit.shape
            x0, y0 = CX - w // 2, 151
            c = (86, 72, 90) if t < CREDIT + .1 else (146, 134, 152)
            img[y0:y0 + h, x0:x0 + w][self.credit] = c
        draw_tide(img, t)

        # Impact : une image en negatif sang/ivoire, puis plus aucun voile sur la scene
        if BITE <= t < BITE + .05:
            lum = img.astype(np.float32).mean(-1)
            img[:] = np.array([98, 16, 30])
            img[lum > 34] = (196, 26, 46); img[lum > 84] = (255, 250, 252)
        if gone > 0:                                    # tout s'eteint, la lune en dernier
            k = np.clip(1.25 - gone * 1.9 + .75 * (radial(158, 38, 60, 50)[..., 0] ** .5), 0, 1) * (1 - ramp(gone, .82, 1))
            f = img * k[..., None] + np.array(sc.BG) * (1 - k[..., None])
            img = sc.quantize(f.astype(np.float32), 7)
            if gone >= .97:
                img[:] = sc.BG
        return img


_R = None


def _render(i):
    global _R
    _R = _R or Renderer()
    return _R.frame(i / FPS + 1e-4)


def frames():
    """Suite d'images du jeu. L'arret sur image de la morsure est fait par repetition."""
    with Pool(max(1, min(6, (os.cpu_count() or 2) - 2))) as pool:
        out = pool.map(_render, range(N), chunksize=6)
    b = int(round(BITE * FPS))
    return out[:b + 1] + [out[b + 1]] * 2 + out[b + 1:]


def main():
    fr = frames()
    os.makedirs(OUT, exist_ok=True)
    per = COLS * ROWS
    for s in range(0, len(fr), per):
        sheet = Image.new('RGB', (COLS * W, ROWS * H), sc.BG)
        for i, f in enumerate(fr[s:s + per]):
            sheet.paste(Image.fromarray(f), ((i % COLS) * W, (i // COLS) * H))
        p = os.path.join(OUT, f'ofg_sheet_{s // per}.png')
        sheet.quantize(64, dither=Image.NONE).save(p, optimize=True)
        print(p, os.path.getsize(p) // 1024, 'Ko')
    print('images :', len(fr), 'duree :', len(fr) / FPS)
    if '--gif' in sys.argv:
        d = sys.argv[sys.argv.index('--gif') + 1]; os.makedirs(d, exist_ok=True)
        pal = Image.fromarray(np.concatenate(fr[::6])).quantize(64, dither=Image.NONE)
        big = [Image.fromarray(f).quantize(palette=pal, dither=Image.NONE).resize((960, 540), Image.NEAREST) for f in fr]
        g = os.path.join(d, 'ofg_studio_v2.gif')
        big[0].save(g, save_all=True, append_images=big[1:], duration=[50] * (len(big) - 1) + [700], loop=0, optimize=False, disposal=1)
        print(g, os.path.getsize(g) // 1024, 'Ko')
        pick = [8, 18, 27, 33, 38, 47, 50, 53, 60, 66, 74, 86, 92, 99, 106, 112]
        c = Image.new('RGB', (4 * 485, 4 * 275), (70, 70, 70))
        for k, i in enumerate(pick):
            c.paste(Image.fromarray(fr[min(i, len(fr) - 1)]).resize((480, 270), Image.NEAREST), ((k % 4) * 485, (k // 4) * 275))
        c.save(os.path.join(d, 'planche_v2.png'))


if __name__ == '__main__':
    main()

"""place.py : assemble une vraie place comme WorldV2Ground.cs (memes tailles, memes ordres, tuiles en partant du bas a gauche). Controle seulement."""
import os, math, random; from PIL import Image
from vue import fond, D
U = 37.5; ouvre = lambda a, s='': Image.open(f'{D}/{a}/out/{a}{s}.png').convert('RGBA')
def case(a, i=0, w=None, s=''): im = ouvre(a, s); w = w or im.height; return im.crop((i * w, 0, i * w + w, im.height))
class Place:
    def __init__(s, W=1280, H=1000, cx=None, cy=None, fin=True):
        s.W, s.H = W, H; s.cx, s.cy = cx or W / 2, cy or H / 2; s.im = fond('tile_herbe', W, H); s.fin = fin
    def px(s, x, y): return s.cx + x * U, s.cy - y * U       # unites depuis l'autel -> pixels
    def pose(s, im, x, y):
        X, Y = s.px(x, y); X, Y = round(X - im.width / 2), round(Y - im.height / 2); s.im.alpha_composite(im, (max(0, X), max(0, Y)), (max(0, -X), max(0, -Y))) if X < s.W and Y < s.H and X + im.width > 0 and Y + im.height > 0 else None
    def nappe(s, im, x0, y0, x1, y1):
        """Rectangle en unites rempli par la tuile a partir du coin bas gauche."""
        a, b = s.px(x0, y1); c, d = s.px(x1, y0); a, b, c, d = map(round, (a, b, c, d)); w, h = im.size
        for X in range(a, c, w):
            for Y in range(d, b, -h):
                q = im.crop((0, max(0, h - (Y - b)), min(w, c - X), h)); X0, Y0 = X, Y - q.height
                if X0 < s.W and Y0 < s.H and X0 + q.width > 0 and Y0 + q.height > 0: s.im.alpha_composite(q, (max(0, X0), max(0, Y0)), (max(0, -X0), max(0, -Y0)))
    def sols(s, L=30):
        pw, ph, gw, gh = 6.2 / 2, 5.5 / 2, 21.74 / 2, 18.70 / 2; al = ouvre('tile_allee'); e = 42 / U
        s.nappe(al, -pw, -L, pw, L); s.nappe(al, -L, -ph, L, ph); s.nappe(ouvre('tile_parvis'), -gw, -gh, gw, gh)
        def bord(asset, k, a, b, at):
            t = case(asset, k); q = t.width / U / 2; a, b = a + e, b - e; s.nappe(t, a, at - q, b, at + q) if k < 2 else s.nappe(t, at - q, a, at + q, b)
        for k, sg in ((0, 1), (1, -1)):
            bord('bordure_parvis', k, -gw, -pw, sg * gh); bord('bordure_parvis', k, pw, gw, sg * gh); bord('bord_allee', k, -L, -gw, sg * ph); bord('bord_allee', k, gw, L, sg * ph)
            if s.fin: bord('seuil_parvis', k, -pw, pw, sg * gh)
        for k, sg in ((2, 1), (3, -1)):
            bord('bordure_parvis', k, -gh, -ph, sg * gw); bord('bordure_parvis', k, ph, gh, sg * gw); bord('bord_allee', k, -L, -gh, sg * pw); bord('bord_allee', k, gh, L, sg * pw)
            if s.fin: bord('seuil_parvis', k, -ph, ph, sg * gw)
        for i, (sx, sy) in enumerate(((1, 1), (-1, 1), (1, -1), (-1, -1))):
            s.pose(case('bordure_parvis', 4 + i), sx * gw, sy * gh); a = 'bout_parvis' if s.fin else 'coin_allee'
            s.pose(case(a, i if s.fin else 4 + i), sx * pw, sy * gh); s.pose(case(a, 4 + i), sx * gw, sy * ph)
    def anneau(s):
        for i, (sx, sy) in enumerate(((1, 1), (-1, 1), (1, -1), (-1, -1))): s.pose(case('anneau_autel', i), sx * 128 / U, sy * 128 / U)

    def tourne(s, im, x, y, ech=1, ang=0, ex=None):
        """Comme le jeu en filtre Point : echelle puis rotation, sans lissage."""
        im = im.resize((round(im.width * (ex or ech)), round(im.height * ech)), 0); s.pose(im.rotate(ang, Image.NEAREST, expand=True) if ang else im, x, y)
    def autel(s, palier, x=0, y=0, noeuds=0, rituel=0, t=0, graine=1):
        """Memes tailles et memes ordres que AltarEvolutionService et AltarGroundMemoryService (sans les teintes ni les lueurs)."""
        s.pose(case('autel_socle', min(palier, 1)), x, y); rnd = random.Random(graine)
        if palier >= 2: s.pose(ouvre('autel_fissures'), x, y)
        if palier >= 3: s.tourne(ouvre('autel_couronne'), x, y, 256 / 30 * U * 1.04 / 320, -10 * t); s.tourne(ouvre('autel_couronne_int'), x, y, 256 / 34 * U * 1.04 / 300, 16 * t)
        P = [0, 180, 90, 270, 45, 225, 135, 315]; N = [90, 270, 0, 180, 45, 225, 135, 315]
        for k in range(12 if noeuds else 0): a = math.radians(k * 30 + 15); r = 4.25 + k % 3 * .14; s.tourne(case('autel_petale_noir', k % 3), x + r * math.cos(a), y + r * math.sin(a), 32 / 26 * U / 60 * (.86 + k % 3 * .11), k * 30 + 57)
        for k in range(noeuds):
            rang = min(2, max(0, palier - 1)) if k % 2 == 0 else max(0, palier - 2); a = math.radians(N[k]); r = 6.15 if k < 4 else 7.85; e = (.94, 1.06, 1.18)[rang] * 128 / 52 * U / 112
            m = (3.6 + r) / 2; s.tourne(ouvre('autel_ligne'), x + m * math.cos(a), y + m * math.sin(a), .85 + rang * .14, N[k], (r - 3.6) / 4)
            s.tourne(case('autel_noeud', rang), x + r * math.cos(a), y + r * math.sin(a), e, N[k] + 9 * t); s.tourne(case('autel_noeud_int', rang), x + r * math.cos(a), y + r * math.sin(a), e, -N[k] - 14 * t)
            s.tourne(ouvre('autel_impulsion'), x + (r - 1.6) * math.cos(a), y + (r - 1.6) * math.sin(a), 32 / 24 * U / 60, N[k] + 180)
        s.tourne(case('autel_sceau', rituel), x, y, 1, 4 * t)
        if palier >= 1:
            for k in sorted(range(8), key=lambda k: -math.sin(k * math.pi / 4 + math.pi / 8)):
                a = k * math.pi / 4 + math.pi / 8; q = case('autel_bougie', k % 4, 60); z = 24 / 18 * U / 60; q = q.resize((round(60 * z),) * 2, 0); s.pose(q, x + 2.95 * math.cos(a), y + 2.95 * math.sin(a) + (q.height / 2 - 7 * z) / U)
    def perso(s, f, x, y, pied=6): im = f if isinstance(f, Image.Image) else Image.open(f).convert('RGBA'); s.pose(im, x, y + (im.height / 2 - pied) / U)
S = os.environ.get('SORTIE', D + '/_planche_sols'); R = D.rsplit('/Builds', 1)[0]
def vampire(k=0): v = Image.open(R + '/Assets/Resources/GothicArt/Characters/Designs/design_v3_attente.png').convert('RGBA'); return v.crop((84 * k, 0, 84 * k + 84, 84))
if __name__ == '__main__':
    p = Place(); p.sols(); p.anneau(); p.autel(3, noeuds=8, t=1.5); p.perso(vampire(), 2.2, -6.2); p.im.convert('RGB').save(S + '/place.png')
    q = Place(1360, 360, 180, 180); q.im.paste(fond('tile_parvis', 1360, 360))
    for k in range(4): q.autel(k, k * 340 / U + (0 if k < 3 else .1), 0, t=k * 1.0, rituel=0)
    q.im.convert('RGB').save(S + '/paliers.png')

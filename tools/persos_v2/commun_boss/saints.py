"""Pieces des boss de lumiere : ailes de plumes, bottes, cape royale, lance, visages dores."""
from sorciere import *
from humain import PIED_X, PIED_Z, PIED_A, REBOND, jambe
CO_OR = dict(CO, R='gold', D='bronze', C='gold_l', G='gold', E='gold_l', S='or_sourcil', K='cil')

def ailes(x, z, s, a0, a1, L, ph=0, w=3.4, n=8, tons=('soleil', 'soleil'), G='aile', rang=8, courbe_=10, W_=W, petit=.55, bat=4):
    """Aile de plumes. (x, z) attache, s : cote, a0 et a1 : angles de la premiere (haute) et de la derniere plume, 0 = vers l'exterieur, 90 = haut."""
    def plume(k, u, l, w, m, g, d):
        a = a0 + (a1 - a0) * u + bat * sin(ph - u * .25); P = []; X, Z = x + s * 3 * u * math.cos(rad(a)), z
        for i in range(5): v = i / 4; b = rad(a - courbe_ * v); P.append((X + s * l * v * math.cos(b), Z + l * v * math.sin(b), d))
        membre(W_, g, m, P, [w * .6, w, w * 1.08, w * .92, .4], 4, 10, .35)
    for k in range(n): u = k / (n - 1); plume(k, u, L * (1 - .42 * u ** 1.3), w, tons[0], ('%s%d%d' % (G, s, k % 3), rang + (k % 3) * .02), k * .4)
    for k in range(n - 2): u = (k + .4) / (n - 2.4); plume(k, u, L * petit * (1 - .3 * u), w * .85, tons[1], ('%sp%d%d' % (G, s, k % 2), rang + .3 + (k % 2) * .02), 1 + k * .4)
    a = rad(a0 + bat * sin(ph)); membre(W_, ('%sb%d' % (G, s), rang + .5), tons[1], [(x - s, z - 2), (x + s * L * .2 * math.cos(a), z + L * .24 * math.sin(a) + 1), (x + s * L * .5 * math.cos(a), z + L * .52 * math.sin(a))], [2.8, 3.2, 1.6], 4, 10, .6)

def botte(G, x, z, a, mat, tige_=9):
    ch = pied(x, z, a, 7, 4.6); membre(ch, G, mat, [(-1, tige_), (-.8, 3.4)], [3.6, 3.2], 1); bombe(ch, G, mat, [(-4.2, .2), (-4, 4.2), (.5, 5.2), (5, 3.4), (6.8, 1.6), (6.4, .1), (1, 0)], 1, 4)

def cape(c, G, ret, ph, H, larg, mat='red', bord='gold', dedans=None, bas=0, ouv=0):
    """Cape qui tombe des epaules (z = H) jusqu'a l'ourlet, vue derriere le corps."""
    def F(u, v):
        w = -1 + 2 * u; x = w * (9 + (larg - 9) * v ** .9) - ret * v ** 1.6 - max(0, -w) * ret * .7 * v ** 2 + 1.1 * sin(ph - v * .4 + w * .2) * v
        return x, H - (H - bas) * v + math.sin(u * 22) * .5 * v + 1.2 * sin(ph + w * .4) * v * v + ouv * w * w * v, math.sin(u * 22) * 2 * v
    return nappe(c, G, [mat, bord], F, 48, 24, lambda u, v: v > .9 or u < .035 or u > .965)

def rayons(x, z, r0, r1, n, ph, G, m='gold_l', w=1.3, a0=0, a1=360):
    for k in range(n):
        a = rad(a0 + (a1 - a0) * (k + ph) / n); R1 = r1 if k % 2 else r0 + (r1 - r0) * .62; membre(W, G, m, [(x + r0 * math.cos(a), z + r0 * math.sin(a)), (x + R1 * math.cos(a), z + R1 * math.sin(a))], [w, .4], 1, 6)

def croix_pointue(t, G, m, x, z, h, d=0, w=1.5):
    plaque(t, G, m, [(x - w * .7, z - h), (x + w * .7, z - h), (x + w, z), (x, z + h), (x - w, z)], d); plaque(t, G, m, [(x - h * .62, z - w * .6), (x, z - w), (x + h * .62, z - w * .6), (x + h * .62, z + w * .6), (x, z + w), (x - h * .62, z + w * .6)], d)

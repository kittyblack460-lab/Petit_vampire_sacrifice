# Herbe de nuit : aplats calmes, bords en brins, touffes rares. Vue du dessus, raccord sur 4 cotes.
import math, os, random, sys; sys.path.insert(0, os.environ['SPRITEKIT'])
import spritekit as sk, decorkit as dk
P = 300; PAL = sk._palette('decor')      # herbe eclaircie pour la map v3 : memes ecarts entre teintes, donc meme contraste
PAL['colors'].update({n: {'hex': h} for n, h in {'herbe1': '192F29', 'herbe2': '1E3B32', 'herbe3': '23453A', 'herbe4': '294F41', 'herbe5': '34624E', 'feuille3': '327A60'}.items()}); sk.new(px=P, palette=PAL); rnd = random.Random(4)

def brin(pile, x, y, lon, lar, ang, z, mat):
    """Un brin pointu couche vers le haut de l'image ; la pointe passe au-dessus du brin suivant."""
    dx, dy = math.sin(ang), math.cos(ang); px, py = dy * lar / 2, -dx * lar / 2; b = rnd.uniform(-.25, .25) * lon
    pile.face([(x - px, y - py, z), (x + px, y + py, z), (x + dx * lon * .6 + px * .9 + b * dy * .4, y + dy * lon * .6 + py * .9, z + .1), (x + dx * lon + b * dy, y + dy * lon, z + .2), (x + dx * lon * .6 - px * .9 + b * dy * .4, y + dy * lon * .6 - py * .9, z + .1)], mat)

fond = dk.Pile(['herbe3']); fond.face([(-160, -160, 0), (160, -160, 0), (160, 160, 0), (-160, 160, 0)]); fond.build('fond', 'sol')
nappe = dk.Pile(['herbe2', 'herbe4'])
for k in range(26000):                                   # nappes sombres et claires : chaque nappe est faite de brins de la meme teinte
    x, y = rnd.uniform(-P / 2, P / 2), rnd.uniform(-P / 2, P / 2)
    n = dk.loop_noise(x, y, P, P, 27, 2) + .5 * dk.loop_noise(x, y, P, P, 12, 9)
    if n > .1: brin(nappe, x, y, rnd.uniform(7, 11), 3, rnd.gauss(0, .3), 1, 1)
    elif n < -.62: brin(nappe, x, y, rnd.uniform(6, 9), 3, rnd.gauss(0, .3), 1.5, 0)
nappe.build('nappe', 'sol')
touffes = dk.Pile(['herbe2', 'herbe4', 'herbe5', 'feuille3']); pose = []
while len(pose) < 64:                                    # touffes reparties regulierement, donc sans dessin qui se repete
    x, y = rnd.uniform(-P / 2, P / 2), rnd.uniform(-P / 2, P / 2)
    if all(math.hypot((x - a + P / 2) % P - P / 2, (y - b + P / 2) % P - P / 2) > 27 for a, b in pose): pose.append((x, y))
for i, (x, y) in enumerate(pose):
    s = rnd.uniform(.8, 1.2); m = 2 if i % 3 else 3
    for a, l in ((-.5, 7), (.6, 6), (.1, 7)): brin(touffes, x + a * 4 + 1, y - 2 + abs(a), l * s * .7, 3.6, a * 1.3, 2, 0)
    for a, l in ((-.8, 7), (.75, 8), (-.25, 11), (.3, 9))[:4 if i % 2 else 3]: brin(touffes, x + a * 3.5, y, l * s, 2.6, a * .9, 3, m if abs(a) < .5 else 2)
touffes.build('touffes', 'sol')
sk.render(views=('sol',), tile='xy'); sk.done('tile_herbe')

# Fiche de style, décor de la map v2

**Regarder d'abord** `_pilote/scene.png` (nuit), `_pilote/scene_neutre.png` et les `build.py` du pilote. Tout vient de Blender : aucune retouche en Python. Repère : 1 unité = 1 px, 37,5 px par unité Unity, vampire = 54 px.

**Ambiance, règle pour tous : nocturne et gothique.** Bleus et violets profonds, pierre froide, reflets de lune en haut à droite. La chaleur est réservée aux flammes et aux vitres. Cramoisi en petites touches (rubis, rose, ruban) ; seuls les sakuras et l'érable en portent beaucoup. Fer forgé, ogives, pointes, croix, volutes. Ne pas noircir l'image : le jeu assombrit et bleuit déjà la nuit.

| Matière | Rampe | | Matière | Rampe |
|---|---|---|---|---|
| Sol herbe | `herbe1` à `herbe5`, aplats | | Fer, grilles, lampes | `fer` |
| Pavés | `pave_a`, `pave_b`, `pave_c`, joints `pave0` | | Socles, murs, margelles | `pierre`, creux `pierre0` |
| Terre, racines | `terre`, `ecorce` | | Statues, tombes | `statue`, plan arrière `statue_ombre` |
| Buissons, lierre, pin | `feuille` | | Toits | `ardoise`, `tuile` |
| Cyprès, saule | `cypres`, `saule` | | Coupole, laiton | `vertdegris`, `cuivre`, `gold` |
| Sakura, érable | `sakura`, `erable` | | Mobilier | `bois` |
| Eau | `eau` | | Sororité, trims | `brique`, `rosepale` |

Lumière : `verre`, `flamme` ; magie : `astral` (bleu), `arcane` (violet). Elles seules sortent dans `_lumiere.png`.

**Vues** : `decor`, 20° retenus (15° cache les dessus, 25° assombrit les façades) ; `sol` pour tuiles et détails au sol. Dans les rampes, un mur de face prend la 3e teinte sur 5, un dessus la plus claire, un sol plat celle du milieu.
**Pied** : origine = pied, à 7 px du bas, au milieu. Sols et images douces : centre, sauf `ombre_longue`, pied à 32 px du bord droit et 32 px du haut.
**Tailles (dessin)** : lampadaire 126 px, statue 133, grand sakura 227, socle de statue 46 de large. Banc : assise vers 18 à 20. Porte : au moins 75.
**Lampadaire** : cœur de flamme à (72, 60) depuis le haut à gauche de la case, soit 77 px (2,05 unités) au-dessus du pied. Noter cette position dans `build.py` pour chaque source de lumière.
**Épaisseurs** : contour 1 px automatique ; détail d'au moins 2 px, barreau 3, plume ou lame 4 et plus, feuille 8 à 9 (5 pour le lierre).
**Sols** : écart-type de gris 6 à 13 (herbe 6, allée 13 joints compris), 3 teintes voisines, fissures et mousse rares. Rien d'unique : la tuile se répète toutes les 8 unités.
**Images douces** : blanches, `soft='white'`, alpha 0 au bord. Halo : cœur serré, puis long voile, jamais un disque.

**Erreurs à éviter**
- Trop de groupes : un trait apparaît entre chaque pièce. Réunir ce qui forme un bloc (bras + robe) ; séparer les masses de feuillage.
- Deux masses au même niveau qui se traversent : traits brisés. Même groupe, ou décaler en Y.
- `jitter` du feuillage au-dessus de 0,2 : moucheté illisible.
- Vitre de la même taille que son trou : liseré jaune. La faire 2 px plus large, derrière le cadre.
- Yeux et bouche sur une petite statue : garder deux traits, sinon tête de mort.
- Moonlight ou ombre au sol dans le PNG : non, le jeu les pose.

**Commandes**
```bash
K=~/.claude/skills/blender-pixel-asset/scripts; D=~/Downloads/CrimsonCampus_Unity2D/Builds/sprites/decor_v2
$K/make_sprite.sh $D/ASSET/build.py $D/ASSET/out      # puis regarder out/preview.png (et _3x3.png pour une tuile)
```
**Modèle** (sol : copier `tile_allee` ; arbre : `sakura_grand` ; lampe : `lampadaire` ; image douce : `halo_rond`)
```python
import os, sys; sys.path.insert(0, os.environ['SPRITEKIT'])
import spritekit as sk, decorkit as dk
sk.new(px=84, palette='decor')                          # ou px=(750, 450)
sk.box('socle', (0, 0, 4), (30, 18, 8), 'pierre')       # x, y (avant = -Y), z ; tailles
dk.plate('stele', dk.arch(24, 40, z=8), 7, 'statue', bevel=1)
sk.render(); sk.done('ASSET')                           # nom exact du plan
```
Livrer `out/ASSET.png` (et `_lumiere.png`), `preview.png`, `CHECKS OK`, et les défauts restants.

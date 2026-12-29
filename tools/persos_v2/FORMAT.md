# Format des personnages v2
- Dossier `persos_v2/<nom>/` avec `build.py` et `out/`. Une planche par animation : `<nom>_<anim>.png`, une ligne de cases carrées.
- Case 84 (humains), 112 (loups, chien, Varehim, Morgana), 144 (boss). 37,5 px/unité, pied au milieu et à 6 px du bas, tourné vers la droite (le jeu retourne l'image pour la gauche).
- Mêmes proportions que le vampire Enhanced : grosse tête, petit corps trapu, environ 54 px de haut ; un élément fort par personnage.
- `marche` 8 images en boucle, sans glissement ; `attente` 4 images (respiration, cheveux, tissu) ; autres animations dans la mission.
- Une même animation garde le corps à la même place dans la case : aucun saut quand le jeu change d'animation.
- Pas d'ombre au sol, pas de contour Moonlight, au moins 2 px vides autour.

# Crimson Campus — Guide agent (Unity 2D)

## Le jeu
Jeu Unity 2D pixel art 100 % procédural (aucun asset importé, aucun emoji). Tu es un vampire sur un campus : tu charmes des étudiantes, elles te suivent en meute, tu les sacrifies à l'Autel Cramoisi pour du sang et des améliorations.

- `Assets/Scripts/CrimsonCampusManager.cs` : moteur (namespace `CrimsonCampus`), IA, dash, sacrifice, ennemis, UI en `OnGUI`. À attacher seul sur un GameObject `CrimsonCampusGame`.
- `Assets/Scripts/CrimsonData.cs` : données (campus, étudiantes, boutique, sauvegarde).
- `Assets/Scripts/PixelSpriteFactory.cs` : sprites générés en code.
- `Assets/Scripts/RetroAudioManager.cs` : synthé audio 8-bit.
- `Assets/Editor/CrimsonCI.cs` : méthodes CI (`Compile`, `RunSmokeTest`, `BuildMac`). Crée la scène `Assets/Scenes/Main.unity` à la volée.
- `tools/mini_unity.sh` : orchestration MacBook → Mac mini.
- `tools/version.sh` : gestion simple des versions, essais (branches) et retours arrière sur GitHub (`https://github.com/kittyblack460-lab/Petit_vampire_sacrifice`).

Mécaniques : Dash Chauve-Souris (invincible), Clin d'œil (onde de charme), Sacrifice de la meute, Chasseur de Vampire (6+ fidèles), Loups-Garous (300+ sang non dépensé), mort définitive.

### Commandes
| Action | Clavier / souris | Manette |
|---|---|---|
| Déplacer | ZQSD / WASD / flèches / clic gauche maintenu | Stick gauche |
| Dash | Shift ou clic droit | B, LB, RB |
| Clin d'œil | Espace / E | A |
| Sacrifice | F | X, Y |
| Recommencer (mort) | R / Entrée | A, Start |

Entrées via l'Input Manager classique (`Input.GetAxisRaw("Horizontal"/"Vertical")`, `KeyCode.JoystickButtonN`). Player Settings → Active Input Handling doit être « Old » ou « Both ». La numérotation des boutons peut varier selon la manette sur macOS.

## Règle d'or
MacBook = source du code. Mac mini = exécution. **Ne jamais lancer Unity sur l'arbre de travail local** : toujours sur une copie jetable sur le mini.

## Compilation / test / build sur le Mac mini
```
tools/mini_unity.sh compile   # compile seulement
tools/mini_unity.sh test      # smoke test : 8 s de Play, report.json {passed}
tools/mini_unity.sh build     # .app + .dmg (hdiutil)
```
Ce que fait le script :
1. Lit `~/.config/crimsoncampus/config.json` (hors Git : `user`, `host`, `hostKeyAlias`, `fastHost`, `t7`, `unity`).
2. Vérifie SSH (`StrictHostKeyChecking=yes`, clé `~/.ssh/mini_ed25519`) et que le T7 est monté. T7 absent/plein → arrêt, pas de repli sur le disque interne.
3. `rsync` de l'instantané local (modifs non commitées incluses, sans `Library/Temp/Builds/.git`) vers `/tmp/cc_<id>` sur le mini (chemin court : socket Unity ≤ 104 caractères).
4. Lance Unity 6000.3.0f1 en batchmode, `-executeMethod CrimsonCI.<méthode>`, journal sur le T7.
5. **Rapatrie** `<T7>/CrimsonCampus/<id>/` vers `Builds/mini_<id>/` sur le MacBook (via `ssh … tar -cf - | tar -xf -`).
6. Supprime la copie jetable `/tmp/cc_<id>`.

Succès = code de sortie 0 (+ `report.json` `passed:true` pour `test`). En cas d'échec : `grep "error CS" Builds/mini_<id>/unity.log`.

### Accès au mini
- Alias SSH `mini` (`~/.ssh/config`) : `192.168.1.20`, utilisateur `maximeprebeg`, `HostKeyAlias 192.168.1.20`. `ssh mini hostname` → `mac-1.home`.
- IP en DHCP : si elle change, retrouver via `dns-sd -G v4 Macmini-de-Maxime.local` ou `arp -a`, puis mettre à jour config + `~/.ssh/config`. Ne jamais accepter une clé d'hôte inconnue sans vérifier l'empreinte (`SHA256:UbaCr5v0dK+zu8aX1kmXXeq1+bQhkRxGCB2Jwge8hM8`).
- `fastHost` vide sur ce MacBook M4 (pont Thunderbolt 10.77.0.x branché sur le M5 seulement).
- Stockage : `/Volumes/T7 Stockage/CrimsonCampus/<id>` (logs, builds). Unity : `/Applications/Unity/Unity-6000.3.0f1/Unity.app/Contents/MacOS/Unity`.
- Peu de RAM : max 4 Unity en parallèle, espacés de 30 s. Pas d'écran physique (virtuel ~1240x700).

### Rapatrier à la main
```
ssh mini "tar -C '/Volumes/T7 Stockage/CrimsonCampus/<id>' -cf - ." | tar -xf - -C Builds/mini_<id>
```
(`rsync` vers `~/Downloads` échoue depuis un shell lancé hors sandbox : « Operation not permitted » ; utiliser `tar`.)

Lancer un build sur le mini : `ssh mini "open '/Volumes/T7 Stockage/CrimsonCampus/<id>/CrimsonCampus.app'"`. Si le player ne démarre pas sur le mini, lancer le `.app` rapatrié sur le MacBook.

## Pièges
- Le smoke test ne vérifie que l'absence d'exception venant de `CrimsonCampus`/`Assets/Scripts` (les exceptions internes de l'éditeur sont ignorées). Les lambdas sont perdus au rechargement de domaine : utiliser `SessionState` + `[InitializeOnLoadMethod]`.
- Compilation OK ≠ gameplay OK. Manette non testable sur le mini.
- `.dmg` non signé / non notarisé (confirmation Gatekeeper au 1er lancement).
- Si une tâche paraît « perdue », relire le journal avant de conclure.
- Fin de travail : supprimer les copies jetables ; garder les rapports.

## GitHub, versions & branches (mode simple pour la créatrice)

Dépôt GitHub : `https://github.com/kittyblack460-lab/Petit_vampire_sacrifice`

### Règle de communication (très important)
La créatrice du jeu ne connaît pas Git ni GitHub. Quand elle demande quelque chose :
- **Zéro jargon Git** : ne jamais lui demander d'exécuter une commande Git ni parler de `commit`, `branch`, `merge`, `rebase`, `HEAD`, `tag`, `stash` ou `SHA` (sauf si Maxime demande les détails techniques).
- **Vocabulaire simple à utiliser avec elle** :
  - `main` = **la version officielle du jeu**
  - branche `idee/<nom>` = **un essai / un brouillon** (sans risque pour le jeu qui marche)
  - commit + push = **une sauvegarde sur GitHub**
  - tag `vX.Y.Z` = **une version numérotée** (à laquelle on peut toujours revenir)
  - rollback = **revenir à une ancienne version** (toujours avec copie de secours automatique : rien n'est jamais perdu)
- **Réflexe de sécurité** : avant toute grosse modification ou nouvelle idée, ouvrir un essai isolé (`tools/version.sh try <nom>`) et la rassurer en une phrase (*« Je garde la version actuelle bien au chaud pendant qu'on fait cet essai »*). Quand elle valide le résultat, lui proposer simplement d'enregistrer une nouvelle version officielle (`vX.Y.Z`) sur GitHub.
- **Retour en arrière facile** : si elle veut revenir à une version d'avant, lui lister les versions en français clair (`tools/version.sh list` + `CHANGELOG.md`), exécuter `tools/version.sh rollback <vX.Y.Z>`, puis proposer de reconstruire le `.dmg` (`tools/mini_unity.sh build`).

### Commandes `tools/version.sh`
```bash
tools/version.sh status                         # État actuel (version officielle vs essai, modifs)
tools/version.sh list                           # Liste des versions numérotées (vX.Y.Z) et essais
tools/version.sh try <nom-court>                # Crée/ouvre une branche d'essai idee/<nom-court>
tools/version.sh save "<message>"               # Sauvegarde + push sur GitHub (branche courante)
tools/version.sh release <vX.Y.Z> "<résumé>"    # Valide sur main, met à jour VERSION, tag + push
tools/version.sh rollback <vX.Y.Z>              # Sauvegarde auto + restaure main à <vX.Y.Z> + push
tools/version.sh discard                        # Archive l'essai courant et revient sur main
```

### Règles Git strictes
- **Jamais de perte de travail** : interdit d'utiliser `git push --force` sur `main` ou `git reset --hard` sans branche de secours `sauvegarde/...` préalable.
- Mettre à jour `CHANGELOG.md` (résumé simple en français) à chaque nouvelle version `vX.Y.Z`.
- Ne jamais versionner `Builds/`, `Library/`, `Temp/`, `.local/`, `SoundtrackPrototypes/*.wav` (garder les `.mjs`), ni `~/.config/crimsoncampus/config.json`.

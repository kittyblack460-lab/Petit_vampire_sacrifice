# Crimson Campus — Règles projet pour Gemini

## Règle obligatoire : Build, test et compilation sur le Mac mini

À **chaque fois** que l'utilisateur demande de **compiler**, **tester** ou **builder** le jeu (`.app` / `.dmg`) :

1. **Ne jamais lancer Unity localement sur le MacBook.** Le MacBook contient uniquement les sources ; toute exécution Unity doit se faire sur le **Mac mini** (`mac-1.home`) sur une copie jetable.
2. **Toujours utiliser `tools/mini_unity.sh`** (qui exécute sur le Mac mini **et rapatrie automatiquement** les artefacts sur le MacBook) :
   - `tools/mini_unity.sh compile` — compilation C# uniquement (`CrimsonCI.Compile`).
   - `tools/mini_unity.sh test` — smoke test Unity de 8 s en Play mode (`CrimsonCI.RunSmokeTest` → `Builds/mini_<id>/report.json` avec `{"passed":true}`).
   - `tools/mini_unity.sh build` — build complet macOS `CrimsonCampus.app` + patch `Info.plist` GameController + re-signature ad-hoc + création de `CrimsonCampus.dmg` (`CrimsonCI.BuildMac`), puis **rapatriement automatique** sur le MacBook dans `Builds/mini_<id>/`.

## Ce que fait automatiquement `tools/mini_unity.sh`

1. Lit la config hors Git `~/.config/crimsoncampus/config.json` (`user`, `host`, `hostKeyAlias`, `fastHost`, `t7`, `unity`).
2. Vérifie l'accès SSH (`StrictHostKeyChecking=yes`, clé `~/.ssh/mini_ed25519`) et la disponibilité du disque externe `/Volumes/T7 Stockage` (arrêt immédiat si absent/plein, sans repli sur le disque interne).
3. Synchronise l'état local (modifications non commitées incluses, hors `Library/Temp/Builds/.git`) vers `/tmp/cc_<id>` sur le Mac mini.
4. Lance Unity `6000.3.0f1` en `-batchmode` avec sortie dans `/Volumes/T7 Stockage/CrimsonCampus/<id>/`.
5. **Rapatrie** l'intégralité du dossier de sortie sur le MacBook dans `Builds/mini_<id>/` via `ssh … tar -cf - | tar -xf -`.
6. Supprime la copie jetable `/tmp/cc_<id>` sur le Mac mini.

## Procédure attendue à chaque demande de build

1. Si du code a été modifié avant le build, lancer d'abord `tools/mini_unity.sh test` et vérifier `{"passed":true}` dans `Builds/mini_<id>/report.json`.
2. Lancer `tools/mini_unity.sh build`.
   - Note : le script accède à `~/.config/crimsoncampus/config.json` et au réseau SSH (`mini`), donc il nécessite l'exécution hors sandbox si le sandbox bloque cet accès.
3. Une fois le build terminé (code de sortie `0`, aucune `error CS` dans `Builds/mini_<id>/unity.log`), vérifier la présence de `Builds/mini_<id>/CrimsonCampus.dmg` et la signature (`codesign --verify --deep --strict Builds/mini_<id>/CrimsonCampus.app`).
4. Donner directement à l'utilisateur le lien cliquable vers le `.dmg` rapatrié sur le MacBook (`Builds/mini_<id>/CrimsonCampus.dmg`).

## Dépannage & accès Mac mini

- **Alias SSH** : `mini` (`192.168.1.20`, utilisateur `maximeprebeg`, `HostKeyAlias 192.168.1.20`).
- **Si l'IP DHCP du Mac mini change** : retrouver l'IP via `dns-sd -G v4 Macmini-de-Maxime.local` ou `arp -a`, mettre à jour `~/.config/crimsoncampus/config.json` et `~/.ssh/config`. Ne jamais accepter une clé d'hôte inconnue sans vérifier l'empreinte (`SHA256:UbaCr5v0dK+zu8aX1kmXXeq1+bQhkRxGCB2Jwge8hM8`).
- **Rapatriement manuel** (toujours via `tar`, jamais `rsync` vers `~/Downloads`) :
  ```bash
  mkdir -p Builds/mini_<id>
  ssh mini "tar -C '/Volumes/T7 Stockage/CrimsonCampus/<id>' -cf - ." | tar -xf - -C Builds/mini_<id>
  ```
- **En cas d'échec de compilation** : inspecter `grep "error CS" Builds/mini_<id>/unity.log`.
- **Architecture détaillée du jeu** : voir `AGENT.md`.

## Structure du projet & architecture

- **Point d'entrée unique** : `Assets/Scripts/CrimsonCampusManager.cs` (`partial class`, namespace `CrimsonCampus`), seul `MonoBehaviour` attaché au GameObject `CrimsonCampusGame`. La scène `Assets/Scenes/Main.unity` est générée à la volée par `Assets/Editor/CrimsonCI.cs` (ne pas créer de scène manuelle).
- **Organisation des scripts (`Assets/Scripts/`)** :
  - Racine : façades et contrôleurs (`CrimsonCampusManager.cs`, `CrimsonData.cs`, `CrimsonBalance.cs`, `CrimsonPauseMenu.cs`, `CampusAtmosphereController.cs`, `RetroAudioManager.cs`, `PixelSpriteFactory.cs`, `*SpriteAtlas.cs`).
  - `Services/Player/` : déplacement, Dash (`CrimsonCampusManager.Player.cs`) et couche manette unifiée (`CrimsonGamepad.cs`).
  - `Services/Hud/` : tout l'UI `OnGUI` modulaire (`HudScale`, `HudStyles`, `HudTopBar`, `HudBottomDock`, `HudPanels`, `HudMinimap`, `HudOverlay`, `HudFx*`, `GamepadVectorDiagram`).
  - `Services/CrimsonData/` & `Services/CrimsonBalance/` : catalogues (campus, 10 archétypes d'étudiantes, boutique, 10 reliques méta, 30 missions, 5 sceaux/boss, 6 PNJ mystères), sauvegarde (`SaveState`) et formules d'équilibrage.
  - `Services/Followers/`, `Services/Enemies/`, `Services/Boss/`, `Services/Mystery/`, `Services/Ritual/`, `Services/Projectiles/`, `Services/Progression/`, `Services/Tutorial/`, `Services/Economy/`, `Services/Run/`, `Services/Save/`, `Services/World/`, `Services/Camera/`.
  - `Services/PixelSprite/`, `Services/*SpriteAtlas/`, `Services/CampusAtmosphere/`, `Services/RetroAudio/` : rendu procédural pixel art, VFX poolés et synthétiseur audio 8-bit.
- **Ressources & éditeur** : `Assets/Resources/GothicArt/` (UI, polices `Almendra`/`CrimsonPro`, sprites générés par `tools/generate_gothic_assets.mjs`), `Assets/Editor/GothicAssetImporter.cs` et `Assets/Editor/CrimsonCI.cs`.

## Règles de gameplay, UI & manette à préserver

- **Zéro emoji dans le jeu et l'UI** : utiliser uniquement du texte ASCII/français et les icônes générées (`PixelSpriteFactory.GetUiIcon` / `BossMysterySpriteAtlas.GetUiIconExtension`).
- **HUD responsive Retina (`OnGUI`)** : tout dessin d'interface doit utiliser `UiW`, `UiH`, `GetDrawerWidth()`, `WorldToUiPoint()` et `GuiLocalToUiPoint()` (`HudScale.cs`), jamais `Screen.width`/`Screen.height` directement (réservés aux vignettes plein écran dessinées avant `GUI.matrix` et au sélecteur de résolution).
- **Manette macOS** : toujours passer par `CrimsonGamepad` (`PadButton.*`, `MoveVector`), jamais par `KeyCode.JoystickButtonN` en dur. `CrimsonGamepad` utilise nativement Apple `GameController.framework` sur macOS avec repli Input Manager (`PadMoveX/Y`, `PadDpadX/Y`, `PadLT/RT` configurés dans `CrimsonCI.cs`).
- **Affichage des touches** : `Pause → Commandes` affiche les actions directement sur le schéma vectoriel interactif (`GamepadVectorDiagram.cs`) avec surbrillance en direct ; mettre ce schéma à jour si un raccourci change.
- **Menus & ralenti `×0.10`** : quand le Grimoire, la Pause ou une modale est ouvert, bloquer tout déplacement joueur et toute fuite d'input à la fermeture, et conserver `Time.timeScale = 0.10f` (animations HUD/menus/audio en `Time.unscaledDeltaTime` et `Time.unscaledTime`).
- **Pouvoirs actifs verrouillés au départ** :
  - **Baiser de Charme (`[A]` / `ESPACE`)** : verrouillé en début de run (`60 Sang`, *Baiser de Charme* dans `Boutique → Pouvoirs`, ou relique *Magnétisme Nocturne* / *Crocs Sanglants*). Le charme passif par aura à l'approche reste actif dès le départ.
  - **Dash Chauve-Souris (`[B/LB/RB/LT/RT]` / `SHIFT`)** : verrouillé en début de run (`120 Sang`, *Forme Chauve-Souris* dans `Boutique → Pouvoirs`, ou relique *Réflexes Nocturnes* / *Ailes Nocturnes*).
  - Le tutoriel (`CrimsonTutorial.cs`) doit rester aligné sur cet ordre (`Bouger → Approcher/Charmer → Autel/Sacrifier → Grimoire/Débloquer → Dash → Prêt`).
- **Les 3 monnaies (toujours explicites)** :
  - **Sang** (run) : achats `Boutique` (`Pouvoirs` & `Look`) et offrandes `Lune Éternelle` — chaque bouton doit afficher `Sang`.
  - **Charme** (palier d'attraction) : débloque les archétypes d'étudiantes (`Meute → Archétypes` affiche `Requis : Charme X`).
  - **Roses Éternelles** (permanentes) : achats `Éternel → Reliques` — chaque bouton doit afficher `Roses`.
- **Sauvegarde & CI** :
  - Ne jamais changer le bundle ID `com.crimsoncampus.game` (`CrimsonCI.cs`) afin de préserver les sauvegardes `PlayerPrefs` entre builds.
  - Toute nouvelle donnée persistante dans `SaveState` doit être rétro-compatible et validée dans `SaveState.EnsureValid()`.
  - Le projet n'inclut pas `ProjectSettings/` dans le dépôt : toute configuration projet nécessaire (`InputManager`, `PlayerSettings`, `Info.plist`) doit être appliquée par `Assets/Editor/CrimsonCI.cs`.
  - En Play mode / smoke test (`CrimsonCI.RunSmokeTest`), utiliser `SessionState` + `[InitializeOnLoadMethod]` pour survivre au rechargement de domaine.
  - Conserver la structure modulaire en classes partielles : placer les nouvelles fonctionnalités dans `Assets/Scripts/Services/<domaine>/` plutôt que de grossir `CrimsonCampusManager.cs`.
  - **Limite stricte de taille** : ne jamais dépasser **1 000 lignes** par fichier source ; découper systématiquement en sous-fichiers ou classes partielles dès qu'un fichier approche ou dépasse ce seuil.
  - Mettre à jour `IsPointerOverUi()` (`CrimsonCampusManager.Run.cs`) dès qu'une nouvelle zone cliquable permanente est ajoutée au HUD.

## GitHub, gestion des versions & mode simple (sans jargon)

Le dépôt GitHub officiel du projet est : `https://github.com/kittyblack460-lab/Petit_vampire_sacrifice`.

### Règle de simplicité absolue pour l'utilisatrice

La créatrice du jeu ne connaît pas Git / GitHub. Quand elle demande une modification, une nouvelle idée, une sauvegarde ou un retour en arrière :

1. **Gérer tout Git/GitHub en coulisses** : ne jamais lui demander d'exécuter des commandes Git et ne jamais utiliser de jargon technique (`commit`, `rebase`, `HEAD`, `merge`, `branch`, `tag`, `stash`, `SHA`, `push --force`, `detached HEAD`), sauf si Maxime le demande explicitement.
2. **Parler en français simple et rassurant** :
   - `main` → **la version officielle du jeu**
   - branche `idee/<nom>` → **un essai / un brouillon** (sans risque pour la version qui fonctionne)
   - commit + push → **une sauvegarde sur GitHub**
   - tag `vX.Y.Z` → **une version numérotée** (point de retour garanti)
   - merge → **valider l'essai dans le jeu officiel**
   - rollback → **revenir à une version précédente** (toujours avec une copie de secours automatique : rien n'est jamais perdu)
3. **Protéger automatiquement le jeu avant toute nouveauté** :
   - Avant une nouvelle fonctionnalité, un changement visuel important ou une expérience (*« j'aimerais tester… »*), lancer `tools/version.sh try <nom-court>` pour travailler sur un essai isolé `idee/<nom-court>` sans toucher à `main`.
   - Lui dire simplement : *« J'ai gardé la version actuelle du jeu bien au chaud et je fais cet essai à côté — si ça ne te plaît pas, on revient en arrière en un clic. »*
   - Une fois le résultat validé (et testé via `tools/mini_unity.sh test`), lui proposer simplement : *« Ça te plaît ? Tu veux que j'enregistre ça comme nouvelle version officielle (ex. v1.1.0) sur GitHub ? »*
4. **Rendre le retour à une version précédente immédiat et sans risque** :
   - Si elle dit *« je préférais avant »*, *« annule »* ou *« remets l'ancienne version »*, lui montrer la liste simple des versions disponibles (`tools/version.sh list` + `CHANGELOG.md`), puis exécuter `tools/version.sh rollback <vX.Y.Z>` (ou `tools/version.sh discard` pour annuler un essai en cours).
   - Proposer ensuite de recompiler le `.dmg` (`tools/mini_unity.sh build`) pour rejouer tout de suite à la version restaurée.

### Outil obligatoire : `tools/version.sh`

Toujours passer par `tools/version.sh` (qui synchronise automatiquement avec GitHub ; nécessite l'accès réseau hors sandbox pour `save`, `release` et `rollback`) :

- `tools/version.sh status` — affiche la version actuelle, l'espace de travail (`main` ou `idee/...`) et s'il y a des modifications non sauvegardées.
- `tools/version.sh list` — liste toutes les versions officielles numérotées (`vX.Y.Z`) et les essais en cours.
- `tools/version.sh try <nom>` — crée (ou ouvre) une branche d'essai `idee/<nom>` à partir de `main`.
- `tools/version.sh save "<message>"` — sauvegarde toutes les modifications sur la branche courante et les envoie sur GitHub.
- `tools/version.sh release <vX.Y.Z> "<description>"` — valide l'essai dans `main`, met à jour `VERSION`, crée le tag annoté `vX.Y.Z` et pousse `main` + le tag sur GitHub. Penser à ajouter une entrée courte et lisible dans `CHANGELOG.md` avant la release.
- `tools/version.sh rollback <vX.Y.Z>` — **retour arrière non destructif** : crée d'abord une branche de secours `sauvegarde/avant-retour-<date>` (avec les modifs non sauvegardées si besoin), puis restaure `main` exactement à `<vX.Y.Z>` via un nouveau commit propre et pousse sur GitHub.
- `tools/version.sh discard` — archive l'essai courant dans `sauvegarde/essai-<date>` puis revient sur la version officielle `main`.

### Conventions & règles de sécurité Git

- **Zéro perte de travail** : ne **jamais** exécuter `git push --force` sur `main`, ni `git reset --hard` / `git clean -fd` sans sauvegarde préalable dans une branche `sauvegarde/...`.
- **Numérotation des versions** (`VERSION` + tag Git + `CHANGELOG.md`) :
  - `vX.Y.Z+1` (correctif) : petit bug ou réglage léger.
  - `vX.Y+1.0` (nouveauté) : nouvelle mécanique, visuel, son, boss ou contenu jouable.
  - `vX+1.0.0` (jalon majeur) : grosse refonte ou version majeure complète.
- **Fichiers exclus de Git (`.gitignore`)** : `Builds/`, `Library/`, `Temp/`, `Obj/`, `Logs/`, `UserSettings/`, `.local/`, `Assets/Scenes/Main.unity*`, `SoundtrackPrototypes/*.wav` (les scripts `.mjs` restent versionnés), `.DS_Store`, et les secrets/configs locales (`~/.config/crimsoncampus/config.json`).

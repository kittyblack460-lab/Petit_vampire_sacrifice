# Vampire Ascension — Règles projet pour Gemini

Projet **Vampire Ascension** (dépôt `CrimsonCampus_Unity2D`, bundle ID inchangé `com.crimsoncampus.game`). Pour l'architecture détaillée, voir `AGENT.md` ; pour Steam Deck, voir `STEAM_DECK.md`.

## Règle obligatoire : Build, test et compilation sur le Mac mini

À **chaque fois** que l'utilisateur demande de **compiler**, **tester** ou **builder** le jeu :

1. **Ne jamais lancer Unity localement sur le MacBook.** Toute exécution Unity se fait sur le **Mac mini** (`mac-1.home`) sur une copie jetable (`/tmp/cc_<id>`).
2. **Toujours utiliser `tools/mini_unity.sh`** (lit `~/.config/crimsoncampus/config.json`, vérifie SSH `StrictHostKeyChecking=yes` + `~/.ssh/mini_ed25519` et `/Volumes/T7 Stockage` sans repli interne, synchronise les sources locales vers `/tmp/cc_<id>`, exécute Unity `6000.3.0f1` en `-batchmode` avec sortie sur T7, rapatrie automatiquement dans `Builds/mini_<id>/` via `tar`, puis supprime `/tmp/cc_<id>`) :
   - `tools/mini_unity.sh compile` — compilation C# uniquement (`CrimsonCI.Compile`).
   - `tools/mini_unity.sh test` — smoke test Unity de 8 s en Play mode + `CrimsonAudioAudit` (`CrimsonCI.RunSmokeTest` → `Builds/mini_<id>/report.json` avec `{"passed":true}`).
   - `tools/mini_unity.sh build` — build macOS complet `Vampire Ascension.app` + patch `Info.plist` GameController + re-signature ad-hoc + `VampireAscension.dmg` (`CrimsonCI.BuildMac`).
   - Cibles multi-plateformes : `build_linux|steamdeck`, `build_windows|proton`, `build_win8_exe` (via Unity 2021.3 LTS), `build_win8_portable|build_webgl`, ainsi que les modes démo/export.

### Procédure de build & dépannage Mac mini

1. Si du code a été modifié avant le build, lancer d'abord `tools/mini_unity.sh test` et vérifier `{"passed":true}` dans `Builds/mini_<id>/report.json`.
2. Lancer `tools/mini_unity.sh build` (nécessite une exécution hors sandbox si le sandbox bloque `~/.config/crimsoncampus/config.json` ou SSH `mini`).
3. Vérifier le code de sortie `0`, l'absence d'`error CS` (`grep "error CS" Builds/mini_<id>/unity.log`), la présence de `Builds/mini_<id>/VampireAscension.dmg` et la signature : `codesign --verify --deep --strict "Builds/mini_<id>/Vampire Ascension.app"`.
4. Donner directement à l'utilisateur le lien cliquable vers `Builds/mini_<id>/VampireAscension.dmg`.

- **Accès SSH** : alias `mini` (`192.168.1.20`, utilisateur `maximeprebeg`, `HostKeyAlias 192.168.1.20`). Si l'IP DHCP change : retrouver l'IP via `dns-sd -G v4 Macmini-de-Maxime.local` ou `arp -a`, mettre à jour `~/.config/crimsoncampus/config.json` et `~/.ssh/config`, et toujours vérifier l'empreinte (`SHA256:UbaCr5v0dK+zu8aX1kmXXeq1+bQhkRxGCB2Jwge8hM8`).
- **Rapatriement manuel** (toujours via `tar`, jamais `rsync` vers `~/Downloads`) :
  ```bash
  mkdir -p Builds/mini_<id> && ssh mini "tar -C '/Volumes/T7 Stockage/CrimsonCampus/<id>' -cf - ." | tar -xf - -C Builds/mini_<id>
  ```

## Structure du projet (synthèse)

- **Point d'entrée** : `Assets/Scripts/CrimsonCampusManager.cs` (`partial class`, namespace `CrimsonCampus`) + 3 autres `MonoBehaviour`. La scène `Assets/Scenes/Main.unity` est générée à la volée par `CrimsonCI` (ne pas créer de scène manuelle).
- **Modules métier** : `Assets/Scripts/Services/*` (37 sous-dossiers couvrant joueur, manette, HUD, données, équilibrage, ennemis/boss, audio, sprites, sauvegarde, etc.).
- **Ressources** : `Assets/Resources/GothicArt/` (UI, polices `Almendra`/`CrimsonPro`, sprites générés par `tools/generate_gothic_assets.mjs`).
- **Éditeur & CI** : `Assets/Editor/CrimsonCI*.cs` et `Assets/Editor/GothicAssetImporter.cs` (génération de scène, configuration projet, smoke tests, audit audio et builds).
- **Documentation détaillée** : voir `AGENT.md` (architecture complète) et `STEAM_DECK.md` (configuration et builds Steam Deck).

## Règles de gameplay, UI, manette & CI à préserver

- **Zéro emoji & 6 langues** : aucun emoji dans le jeu ni l'UI (texte + icônes générées via `PixelSpriteFactory.GetUiIcon`). Localiser systématiquement via `CrimsonLoc` (FR/EN/ES/DE/IT/PT) — ne jamais hardcoder du FR seul.
- **HUD Retina (`OnGUI`)** : tout dessin d'interface doit utiliser `UiW`, `UiH`, `GetDrawerWidth()`, `WorldToUiPoint()` et `GuiLocalToUiPoint()` (`HudScale.cs`), jamais `Screen.width`/`Screen.height` directement (réservés aux vignettes plein écran avant `GUI.matrix` et au sélecteur de résolution). Mettre à jour `IsPointerOverUi()` (`CrimsonCampusManager.Run.cs`) pour toute nouvelle zone cliquable permanente.
- **Manette multi-OS** : toujours passer par `CrimsonGamepad` (`PadButton.*`, `MoveVector` — macOS `GameController.framework`, Linux/SteamOS, Windows/Proton, WebGL ; jamais `KeyCode.JoystickButtonN`), avec haptique et LED natives. Mettre à jour `GamepadVectorDiagram.cs` (`Pause → Commandes`) si un raccourci change.
- **Menus & ralenti `×0.02`** : quand le Grimoire, la Pause ou une modale est ouvert, bloquer tout déplacement joueur et toute fuite d'input à la fermeture, et conserver `MenuSlowMotionScale = 0.02f` (animations HUD/menus/audio en `Time.unscaledDeltaTime` et `Time.unscaledTime`).
- **Pouvoirs & boucle de run** :
  - **Baiser de Charme** (`90` Sang, `[A]` / `ESPACE`) et **Dash Chauve-Souris** (`160` Sang, `[B/LB/RB/LT/RT]` / `SHIFT`) verrouillés en début de run (coûts définis dans `CrimsonCampusManager.Player.cs` ; charme passif par aura actif dès le départ) + **3 Super-Pouvoirs** `[X]`.
  - Tutoriel 10 étapes (`CrimsonTutorial.cs`) aligné sur cet ordre. Boucle principale : `10T` Sang → **Duel Final Morgana** + **3 cartes NG+** + **Armoire du Château** (onglet Lune et 5 anciens boss désactivés).
- **Les 3 monnaies (toujours explicites)** : **Sang** (achats `Boutique`, afficher `Sang`), **Charme** (paliers d'archétypes d'étudiantes), **Roses** (permanentes, `Éternel → Reliques`).
- **Audio, sauvegarde & CI** :
  - Conserver la parité 1:1 `RetroSfxBank`/`RetroAudioMixConfig` (vérifiée par `CrimsonAudioAudit` dans `tools/mini_unity.sh test`).
  - Ne jamais changer le bundle ID `com.crimsoncampus.game` ; sauvegarde duale `PlayerPrefs` (`v4`) + `crimson_save.json` rétro-compatible et validée dans `SaveState.EnsureValid()`.
  - Aucun `ProjectSettings/` dans Git : toute configuration (`InputManager`, `PlayerSettings`, `Info.plist`) est appliquée par `Assets/Editor/CrimsonCI*.cs`. En smoke test, utiliser `SessionState` + `[InitializeOnLoadMethod]`.
  - **Modularité & limite stricte `< 1 000 lignes` par fichier** : placer les nouveautés dans `Assets/Scripts/Services/<domaine>/` et découper en classes partielles dès qu'un fichier approche ce seuil.

## GitHub, gestion des versions & mode simple (sans jargon)

Dépôt officiel : `https://github.com/kittyblack460-lab/Petit_vampire_sacrifice`.

### Règle de simplicité absolue pour la créatrice

La créatrice du jeu ne connaît pas Git / GitHub :

1. **Tout gérer en coulisses, sans jargon** : ne jamais lui demander de commande Git ni utiliser de termes techniques (`commit`, `rebase`, `HEAD`, `merge`, `branch`, `tag`, `stash`, `SHA`, `push --force`, `detached HEAD`), sauf demande explicite de Maxime.
2. **Parler en français simple et rassurant** :
   - `main` → **la version officielle du jeu** ; `idee/<nom>` → **un essai / un brouillon** (sans risque) ; commit + push → **une sauvegarde sur GitHub** ; tag `vX.Y.Z` → **une version numérotée** ; merge → **valider l'essai dans le jeu officiel** ; rollback → **revenir à une version précédente** (toujours avec une copie de secours automatique : rien n'est jamais perdu).
3. **Protéger avant toute nouveauté** : avant une fonctionnalité, un changement visuel important ou une expérience (*« j'aimerais tester… »*), lancer `tools/version.sh try <nom-court>` et lui dire : *« J'ai gardé la version actuelle du jeu bien au chaud et je fais cet essai à côté — si ça ne te plaît pas, on revient en arrière en un clic. »* Une fois validé et testé (`tools/mini_unity.sh test`), proposer : *« Ça te plaît ? Tu veux que j'enregistre ça comme nouvelle version officielle (ex. v1.1.0) sur GitHub ? »*
4. **Retour arrière immédiat et sans risque** : si elle dit *« je préférais avant »*, *« annule »* ou *« remets l'ancienne version »*, montrer la liste simple (`tools/version.sh list` + `CHANGELOG.md`), exécuter `tools/version.sh rollback <vX.Y.Z>` (ou `tools/version.sh discard` pour un essai en cours), puis proposer `tools/mini_unity.sh build`.

### Outil obligatoire : `tools/version.sh`

Toujours passer par `tools/version.sh` (accès réseau hors sandbox requis pour `save`, `release`, `rollback`) :

- `status` — version actuelle, espace de travail (`main` ou `idee/...`) et modifications non sauvegardées.
- `list` — liste des versions officielles numérotées (`vX.Y.Z`) et des essais en cours.
- `try <nom>` — crée ou ouvre un essai `idee/<nom>` à partir de `main`.
- `save "<message>"` — sauvegarde les modifications sur la branche courante et pousse sur GitHub.
- `release <vX.Y.Z> "<description>"` — valide l'essai dans `main`, met à jour `VERSION`, crée le tag annoté `vX.Y.Z` et pousse sur GitHub (ajouter une entrée lisible dans `CHANGELOG.md` avant).
- `rollback <vX.Y.Z>` — retour arrière non destructif : crée `sauvegarde/avant-retour-<date>`, restaure `main` à `<vX.Y.Z>` via un commit propre et pousse.
- `discard` — archive l'essai courant dans `sauvegarde/essai-<date>` puis revient sur `main`.

### Conventions & règles de sécurité Git

- **Zéro perte de travail** : ne **jamais** exécuter `git push --force` sur `main`, ni `git reset --hard` / `git clean -fd` sans sauvegarde préalable dans `sauvegarde/...`.
- **Versionnage** (`VERSION` + tag Git + `CHANGELOG.md`) : `vX.Y.Z+1` (correctif), `vX.Y+1.0` (nouveauté), `vX+1.0.0` (jalon majeur).
- **Exclus de Git (`.gitignore`)** : `Builds/`, `Library/`, `Temp/`, `Obj/`, `Logs/`, `UserSettings/`, `.local/`, `Assets/Scenes/Main.unity*`, `SoundtrackPrototypes/*.wav` (scripts `.mjs` versionnés), `.DS_Store`, `~/.config/crimsoncampus/config.json`.

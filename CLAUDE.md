# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

# Vampire Ascension — Guide opérationnel (Claude Code)

> Architecture complète & état du gameplay : `AGENT.md` · Spécificités Steam Deck : `STEAM_DECK.md`.

## Build & tests obligatoires sur le Mac mini
- **Ne jamais lancer Unity localement sur le MacBook** : le MacBook contient uniquement les sources ; toute compilation, test ou build tourne sur le Mac mini (`mac-1.home`) sur une copie jetable via `tools/mini_unity.sh`.
- **Procédure standard** :
  1. Après toute modification de code, lancer `tools/mini_unity.sh test` et vérifier `{"passed":true}` dans `Builds/mini_<id>/report.json` (inclut le smoke test 8 s + `CrimsonAudioAudit`).
  2. Lancer `tools/mini_unity.sh build` (produit `Vampire Ascension.app` patché `Info.plist` + re-signé ad-hoc et `VampireAscension.dmg` rapatriés dans `Builds/mini_<id>/`).
  3. Vérifier l'absence d'`error CS` dans `Builds/mini_<id>/unity.log`, la présence du `.dmg` et la signature (`codesign --verify --deep --strict "Builds/mini_<id>/Vampire Ascension.app"`).
- **Cibles `tools/mini_unity.sh`** : `compile`, `test`, `build` (macOS), `build_linux|steamdeck`, `build_windows|proton`, `build_win8_exe` (Unity `2021.3 LTS`), `build_win8_portable|build_webgl`.
- **Portée réelle de `test`** : il n'y a ni tests unitaires ni test isolé à lancer. Le smoke test échoue sur une exception du jeu pendant 8 s ou sur l'audit audio, mais il ne quitte jamais les écrans splash / intro / titre : `Start()` est couvert, **pas la boucle de jeu**. Pour exercer du gameplay, lancer la démo du domaine (`tools/mini_unity.sh morgana_demo`, `superpowers_demo`, `dash_demo`, `varehim_portal_demo`, `gameover_demo`… ; liste complète dans le `case` du script) et regarder les captures dans `Builds/mini_<id>/`. Sinon, dire que le gameplay n'a pas été vérifié.
- **Accès SSH & dépannage Mac mini** :
  - Alias SSH `mini` (`192.168.1.20`, `HostKeyAlias 192.168.1.20`, clé `~/.ssh/mini_ed25519`), config hors Git `~/.config/crimsoncampus/config.json`, disque requis `/Volumes/T7 Stockage` (arrêt si absent/plein).
  - Si l'IP DHCP change : retrouver via `dns-sd -G v4 Macmini-de-Maxime.local` ou `arp -a` ; ne jamais accepter une clé inconnue sans vérifier `SHA256:UbaCr5v0dK+zu8aX1kmXXeq1+bQhkRxGCB2Jwge8hM8`.
  - Rapatriement manuel (toujours via `tar`, jamais `rsync` vers `~/Downloads`) :
    ```bash
    mkdir -p Builds/mini_<id> && ssh mini "tar -C '/Volumes/T7 Stockage/CrimsonCampus/<id>' -cf - ." | tar -xf - -C Builds/mini_<id>
    ```
  - En cas d'échec de compilation : `grep "error CS" Builds/mini_<id>/unity.log`.

## Architecture en bref
- **Un seul gros objet** : `CrimsonCampusManager` est une `partial class` répartie sur plus de 100 fichiers (`Assets/Scripts/Services/<domaine>/CrimsonCampusManager.*.cs`, mais aussi `CrimsonPauseMenu`, `CrimsonTutorial`, `CrimsonBossSystem`, `CrimsonCompanions`…). Tous partagent les mêmes champs privés : chercher un nom dans tout `Assets/Scripts` avant d'ajouter un champ ou une méthode.
- **Brancher un nouveau système** : tout part de `Assets/Scripts/CrimsonCampusManager.cs`, sans enregistrement automatique. Appeler `InitX()` dans `Start()`, `UpdateX(dt)` dans `Update()`, `DrawX()` dans l'unique `OnGUI()`, et réinitialiser l'état de run dans `ResetRunKeepMeta()` (`Services/Run/CrimsonCampusManager.Run.cs`), où convergent mort, pause, Ascension, nouvelle partie et passage à un nouveau défi NG+ (un simple changement de carte ne remet pas la run à zéro). La scène n'est pas rechargée : tout état oublié là fuit dans la run suivante.
- **Mort punitive** : la mort efface Roses, reliques et améliorations ; seule l'Ascension volontaire conserve Roses et reliques. Exception : mourir pendant le duel de Morgana relance le duel sans rien effacer (`MorganaRetry.cs`).
- **`Update()` est une cascade de `return`** : splash → intro → titre → pause → mort → victoire → modales (confirmation, cartes, armoire) → Grimoire → jeu normal. Chaque branche rappelle elle-même les `UpdateX` voulus : un système qui doit vivre pendant le Grimoire ou la pause doit y être ajouté aussi. Les drapeaux `_xxxClosedThisFrame` absorbent l'input de fermeture.
- **Temps** : `slowDt` dans les menus ; en jeu, `worldDt` (ralenti des super-pouvoirs + hitstop) pour le monde et les ennemis, `dt` pour le joueur.
- **Données** : `SaveState` (`_state`) porte l'état persistant et celui de la run ; `GameCatalog` donne accès aux catalogues (`Services/CrimsonData/`) ; les formules vont dans `Services/CrimsonBalance/`, exposées par la façade `CrimsonBalance`.
- **Visuels** : sprites dessinés en C# (`PixelDraw`, façades `*SpriteAtlas` → services du domaine) ; ambiance et VFX dans `CampusAtmosphereController`, qui reçoit l'état du jeu via `AtmosphereFrameState`.

## Invariants & pièges à respecter
- **Zéro emoji & localisation** : aucun emoji dans le jeu ou l'UI (texte + icônes générées) ; passer par `CrimsonLoc` (6 langues) pour tout texte affiché. Préférer `Pick6(fr, en, es, de, it, pt)` : `Pick(fr, en, es)` retombe sur l'anglais en DE/IT/PT si la phrase manque aux dictionnaires.
- **HUD `OnGUI` Retina** : utiliser exclusivement `HudScale.cs` (`UiW`, `UiH`, `GetDrawerWidth()`, `WorldToUiPoint()`, `GuiLocalToUiPoint()`), jamais `Screen.width`/`Screen.height` directement ; mettre à jour `IsPointerOverUi()` pour toute nouvelle zone cliquable permanente.
- **Manette** : toujours passer par `CrimsonGamepad` (`PadButton.*`, `MoveVector`), jamais `KeyCode.JoystickButtonN` en dur ; mettre à jour `GamepadVectorDiagram.cs` dès qu'un raccourci change.
- **Menus, Pause & Grimoire** : bloquer tout déplacement joueur et toute fuite d'input à la fermeture ; conserver `MenuSlowMotionScale = 0.02f` ; piloter animations, HUD et audio en `Time.unscaledDeltaTime` / `Time.unscaledTime`.
- **Gameplay & économie** : laisser les pouvoirs actifs verrouillés en début de run (coûts définis dans `CrimsonCampusManager.Player.cs`) ; afficher explicitement les **3 monnaies** (`Sang`, `Charme`, `Roses`).
- **Audio & CI** : chaque clé passée à `_audio.Play(...)` / `_audio.PlayAt(...)` doit avoir un profil 1:1 dans `RetroSfxBank` + `RetroAudioMixConfig` (`CrimsonAudioAudit` fait échouer `test` sinon).
- **Sauvegarde & projet Unity** :
  - Ne jamais changer le bundle ID `com.crimsoncampus.game` ; valider toute nouvelle donnée persistante rétro-compatible dans `SaveState.EnsureValid()`.
  - Aucun `ProjectSettings/` dans Git : toute configuration projet (`InputManager`, `PlayerSettings`, `Info.plist`) doit être appliquée par `Assets/Editor/CrimsonCI*.cs`.
  - En Play mode / smoke test, utiliser `SessionState` + `[InitializeOnLoadMethod]` pour survivre au rechargement de domaine.
- **Modularité stricte** : **< 1 000 lignes** par fichier source ; placer les nouvelles fonctionnalités dans `Assets/Scripts/Services/<domaine>/` en classes partielles.

## GitHub & mode simple pour la créatrice
Dépôt : `https://github.com/kittyblack460-lab/Petit_vampire_sacrifice`.

- **Zéro jargon Git avec la créatrice** : gérer Git en coulisses et parler en français simple (`main` = *version officielle*, `idee/<nom>` = *essai/brouillon*, commit+push = *sauvegarde sur GitHub*, tag `vX.Y.Z` = *version numérotée*, rollback = *retour à une ancienne version avec copie de secours automatique*).
- **Workflow sécurisé** : avant toute nouveauté ou expérience, isoler sur un essai (`tools/version.sh try <nom>`) ; une fois validé et testé, proposer une nouvelle version officielle (`release` + entrée courte dans `CHANGELOG.md`).
- **Attention** : `save` et `release` font `git add -A` puis poussent sur GitHub ; vérifier `git status` avant, et ne les lancer que sur demande.
- **Commandes `tools/version.sh`** :
  ```bash
  tools/version.sh status                       # État courant (officielle vs essai, modifs)
  tools/version.sh list                         # Versions numérotées (vX.Y.Z) et essais en cours
  tools/version.sh try <nom-court>              # Ouvre/crée un essai isolé idee/<nom-court>
  tools/version.sh save "<message>"             # Sauvegarde et pousse sur GitHub
  tools/version.sh release <vX.Y.Z> "<résumé>"  # Valide sur main, maj VERSION, tag + push
  tools/version.sh rollback <vX.Y.Z>            # Branche de secours auto + restaure main à <vX.Y.Z>
  tools/version.sh discard                      # Archive l'essai dans sauvegarde/ et revient sur main
  ```
- **Sécurité Git** : jamais de `git push --force` sur `main` ni de `git reset --hard` / `git clean -fd` sans sauvegarde préalable dans `sauvegarde/...`. Ne jamais versionner `Builds/`, `Library/`, `Temp/`, `.local/`, `Assets/Scenes/Main.unity*`, `SoundtrackPrototypes/*.wav` ni `~/.config/crimsoncampus/config.json`.

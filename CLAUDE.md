# Vampire Ascension — Guide opérationnel (Claude Code)

> Architecture complète & état du gameplay : `AGENT.md` · Spécificités Steam Deck : `STEAM_DECK.md`.

## Build & tests obligatoires sur le Mac mini
- **Ne jamais lancer Unity localement sur le MacBook** : le MacBook contient uniquement les sources ; toute compilation, test ou build tourne sur le Mac mini (`mac-1.home`) sur une copie jetable via `tools/mini_unity.sh`.
- **Procédure standard** :
  1. Après toute modification de code, lancer `tools/mini_unity.sh test` et vérifier `{"passed":true}` dans `Builds/mini_<id>/report.json` (inclut le smoke test 8 s + `CrimsonAudioAudit`).
  2. Lancer `tools/mini_unity.sh build` (produit `Vampire Ascension.app` patché `Info.plist` + re-signé ad-hoc et `VampireAscension.dmg` rapatriés dans `Builds/mini_<id>/`).
  3. Vérifier l'absence d'`error CS` dans `Builds/mini_<id>/unity.log`, la présence du `.dmg` et la signature (`codesign --verify --deep --strict "Builds/mini_<id>/Vampire Ascension.app"`).
- **Cibles `tools/mini_unity.sh`** : `compile`, `test`, `build` (macOS), `build_linux|steamdeck`, `build_windows|proton`, `build_win8_exe` (Unity `2021.3 LTS`), `build_win8_portable|build_webgl`.
- **Accès SSH & dépannage Mac mini** :
  - Alias SSH `mini` (`192.168.1.20`, `HostKeyAlias 192.168.1.20`, clé `~/.ssh/mini_ed25519`), config hors Git `~/.config/crimsoncampus/config.json`, disque requis `/Volumes/T7 Stockage` (arrêt si absent/plein).
  - Si l'IP DHCP change : retrouver via `dns-sd -G v4 Macmini-de-Maxime.local` ou `arp -a` ; ne jamais accepter une clé inconnue sans vérifier `SHA256:UbaCr5v0dK+zu8aX1kmXXeq1+bQhkRxGCB2Jwge8hM8`.
  - Rapatriement manuel (toujours via `tar`, jamais `rsync` vers `~/Downloads`) :
    ```bash
    mkdir -p Builds/mini_<id> && ssh mini "tar -C '/Volumes/T7 Stockage/CrimsonCampus/<id>' -cf - ." | tar -xf - -C Builds/mini_<id>
    ```
  - En cas d'échec de compilation : `grep "error CS" Builds/mini_<id>/unity.log`.

## Invariants & pièges à respecter
- **Zéro emoji & localisation** : aucun emoji dans le jeu ou l'UI (texte + icônes générées) ; passer par `CrimsonLoc` (6 langues) pour tout texte affiché.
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

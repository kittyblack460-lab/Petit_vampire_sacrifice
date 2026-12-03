# Vampire Ascension (Crimson Campus) — Guide Steam Deck

Ce guide résume tout ce qui a été préparé pour rendre le jeu **Steam Deck Ready**, ainsi que les étapes simples pour exporter et jouer sur Steam Deck.

## Ce qui est déjà prêt dans le jeu

- **Détection automatique Steam Deck / SteamOS / Proton / Gamescope** (`CrimsonSteamDeck`) :
  - Mode manette activé automatiquement dès le premier écran (invites `[A]`, `[B]`, `[X]`, `[Y]`, `[LB/RB]`, `[STICK / CROIX]` visibles immédiatement).
  - Curseur de la souris masqué automatiquement dès que tu joues à la manette (réapparaît proprement si tu utilises le trackpad ou une souris).
- **Contrôles 100 % manette (zéro souris requise)** :
  - Mapping natif corrigé et séparé pour **SteamOS (Linux)**, **Proton (Windows XInput)** et **macOS** : stick gauche, croix directionnelle, `A/B/X/Y`, `LB/RB`, gâchettes `LT/RT`, `VIEW (Select)` et `MENU (Start)` sans aucun conflit entre gâchettes et D-Pad.
  - Navigation manette complète sur **tous les écrans** : écran titre, choix de partie, Pause, Options, Commandes, Codex, Grimoire, modales de confirmation et **sélection des Pactes sur l'écran de mort** (`LB/RB` pour choisir, `Y` pour activer/désactiver).
  - Le survol souris ne parasite plus le focus manette dans les menus.
- **Écran 1280×800 (16:10) & lisibilité portable** :
  - Plein écran fenêtré natif (`1280×800` par défaut), sans déformation de l'écran titre ni du HUD.
  - Option **Échelle UI** dans `Pause → Options` (`Auto`, `100%`, `110%`, `120%`), avec léger agrandissement automatique (`+8 %`) en mode `Auto` sur l'écran 7 pouces du Steam Deck.
- **Autonomie batterie & mise en veille** :
  - Option **Limite FPS** dans `Pause → Options` (`Auto`, `90 FPS`, `60 FPS`, `45 FPS`, `30 FPS`) — le mode `Auto` suit la fréquence configurée dans Gamescope (40/60/90 Hz).
  - **Pause + sauvegarde automatiques** quand tu appuies sur le bouton `STEAM`, le bouton `...` ou que tu mets la console en veille.
- **Sauvegardes prêtes pour Steam Cloud (Auto-Cloud)** :
  - Chaque sauvegarde est écrite à la fois dans `PlayerPrefs` et dans un fichier JSON atomique `crimson_save.json`.
  - Si un fichier plus récent arrive par Steam Cloud, le jeu le charge automatiquement sans jamais écraser ta meilleure progression.

### Chemins Steam Cloud Auto-Cloud (Steamworks)

- **Linux / SteamOS** : `~/.config/unity3d/CrimsonCampus/Vampire Ascension/crimson_save.json`
- **Windows / Proton** : `%USERPROFILE%/AppData/LocalLow/CrimsonCampus/Vampire Ascension/crimson_save.json`
- **macOS** : `~/Library/Application Support/CrimsonCampus/Vampire Ascension/crimson_save.json`

---

## Exporter une version jouable pour Steam Deck

Le Mac mini dispose actuellement du module macOS uniquement (`MacStandaloneSupport`). Pour générer le fichier Steam Deck, il suffit d'ajouter une seule fois un module dans **Unity Hub** sur le Mac mini :

1. Sur le Mac mini, ouvre **Unity Hub → Installs → Unity 6000.3.0f1 → ⚙️ Add Modules**.
2. Coche **Linux Build Support (Mono)** *(recommandé : version native SteamOS)* et/ou **Windows Build Support (Mono)** *(fonctionne sur Steam Deck via Proton)*.
3. Depuis le MacBook, lance simplement :
   - **Version native SteamOS (Linux)** : `tools/mini_unity.sh build_linux` → produit `Builds/mini_<id>/VampireAscension_SteamDeck_Linux.tar.gz`
   - **Version Windows (Proton)** : `tools/mini_unity.sh build_windows` → produit `Builds/mini_<id>/VampireAscension_Windows_Proton.zip`

## Tester sur Steam Deck (mode Jeu non-Steam)

1. Copie l'archive sur le Steam Deck (clé USB, Warpinator, KDE Connect ou SSH) et extrais-la en **Mode Bureau** (par exemple dans `~/Games/VampireAscension_SteamDeck/`).
2. Ouvre **Steam** (Mode Bureau) → **Jeux → Ajouter un jeu non-Steam à ma bibliothèque**.
3. Sélectionne `launch_steamdeck.sh` *(version Linux)* ou `VampireAscension.exe` *(version Windows, puis Propriétés → Compatibilité → cocher Proton)*.
4. Reviens en **Mode Jeu** et lance le jeu avec la disposition de manette standard **Manette avec joystick** (*Gamepad with Joystick Trackpad*).

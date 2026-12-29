# Vampire Ascension — Référence technique & architecture

> Guide opérationnel agents (build Mac mini, invariants, GitHub) : `CLAUDE.md` · Spécificités Steam Deck : `STEAM_DECK.md`.

## Identité & environnement
- **Titre** : **Vampire Ascension** (dépôt local `CrimsonCampus_Unity2D`, GitHub `https://github.com/kittyblack460-lab/Petit_vampire_sacrifice`).
- **Bundle ID** : `com.crimsoncampus.game` (invariant — conserve les sauvegardes `PlayerPrefs`).
- **Moteur** : Unity `6000.3.0f1` (macOS, Linux/Steam Deck, Windows 10/11, WebGL) + Unity `2021.3 LTS` (export natif Windows 8).
- **Direction technique** : jeu 2D pixel art & audio 100 % procéduraux, zéro emoji dans le jeu/UI, localisation en **6 langues** (`CrimsonLoc`).

## Architecture du code
- **4 `MonoBehaviour` uniquement** :
  - `CrimsonCampusManager` (`partial class`, namespace `CrimsonCampus`) : point d'entrée unique sur le GameObject `CrimsonCampusGame`.
  - `RetroAudioManager` : synthétiseur audio 8-bit procédural.
  - `CampusAtmosphereController` : ambiance, éclairages et cycle visuel.
  - `CrimsonHdrPostProcess` : post-traitement HDR / OLED / Ultrawide.
- **Scène générée** : `Assets/Scenes/Main.unity` est reconstruite à la volée par `Assets/Editor/CrimsonCI.cs` (exclue de Git ; ni scène manuelle ni `ProjectSettings/` versionnés).
- **Organisation (~359 fichiers `.cs`)** : 14 façades/contrôleurs à la racine d'`Assets/Scripts/` + 37 sous-dossiers dans `Assets/Scripts/Services/` regroupés en 6 blocs :
  1. **Gameplay cœur (10)** : `Player`, `Followers`, `Enemies`, `Ritual`, `Projectiles`, `Economy`, `Progression`, `Run`, `Camera`, `Effects`.
  2. **Mécaniques majeures (6)** : `Morgana`, `NgPlus`, `SuperPowers`, `TreeClimb`, `Merchants`, `Boss` *(héritage désactivé)*.
  3. **UI & Narration (7)** : `Hud`, `Wardrobe`, `Tutorial`, `Landing`, `Story`, `Victory`, `Splash`.
  4. **Rendu, Sprites & Monde (7)** : `World`, `PixelSprite`, `CharacterSpriteAtlas`, `EnvironmentSprites`, `BossSprites`, `VfxSpriteAtlas`, `CampusAtmosphere`.
  5. **Audio (1)** : `RetroAudio`.
  6. **Données, Plateforme & Ops (6)** : `CrimsonData`, `CrimsonBalance`, `Display`, `Platform`, `Save`, `Telemetry`.
- **Éléments retirés / remplacés** : `Services/Mystery/` a été supprimé ; les 5 boss/sceaux de `Services/Boss/` sont désactivés au profit de la jauge **10T Sang** + **Duel Final contre Morgana**.
- **Règle de modularité** : limite stricte **< 1 000 lignes** par fichier `.cs` ; ajouter toute nouveauté dans `Assets/Scripts/Services/<domaine>/`.

## État actuel du gameplay
- **Boucle & fin de run** : charmer des étudiantes en meute et les sacrifier jusqu'à **10T Sang** → **Duel Final contre Morgana** (3 actes, 5 cristaux en Normal / 9 en NG+, cinématique de couronnement + livre illustré 4 pages).
- **Duel de Morgana** (`Services/Morgana/`) : boucle Orbes (début d'acte) → Charme → Frappe à l'Autel → Étourdie 2,5 s.
  - `MorganaRules.cs` : équité et nombre de cristaux par acte. Une touche tue, donc 1,1 s d'annonce au moins, deux dangers à la fois au plus, jamais rayons + lances.
  - `MorganaObjective.cs` : l'état unique du but, qui pilote bandeau, flèches, balise de l'Autel et carte d'explication.
  - `MorganaTelegraphs.cs` : zones au sol, à garder identiques aux tests de collision de `MorganaHazards.cs`. Couleurs fixes : rouge = danger, or = but, rose = charme, violet = Morgana.
  - `MorganaOrbFx.cs` : orbes en 3 temps (visée, verrouillage, tir), un couloir par orbe avec un passage sûr entre deux ; l'orbe suit exactement son couloir.
  - `MorganaFxArt.cs` + `CrimsonCampusManager.MorganaFx.cs` : catalogue des planches d'effets `Resources/GothicArt/MorganaFx/` (nom, nombre d'images, pied, net ou doux ; 37,5 px par unité) et leur affichage. Changer un effet = remplacer sa planche ; changer le nombre d'images = corriger le catalogue. Les zones mortelles sont dans le code, pas dans les images. Sources Blender hors Git : `Builds/sprites/morgana_fx/` (règles dans `BRIEF.md`).
  - `MorganaArenaSceneBuilder.cs` : décor de l'arène ; il masque les `Lamp_*` et `Prop_brazier_*` de la carte pour les remplacer par leur version violette, et les rend dans `Destroy()`.
  - `MorganaStrikeFx.cs` : moments forts et fin ; `MorganaBossArt.cs` : poses de `design_b_morgana_boss.png` (6 lignes de 8 cases).
  - `MorganaRetry.cs` : mourir pendant le duel relance le duel (acte I, intro de 2,5 s) sans rien effacer ; `morganaFinalDuelPending` reste vrai, donc quitter puis CONTINUER y ramène aussi. Hors duel, la mort reste punitive.
  - Captures du vrai duel : `Vampire Ascension.app/Contents/MacOS/Vampire Ascension -captureMorgana <dossier> [-capturePart stills|duel|deaths] [-captureMap classic|cloister|alleys|ballroom] [-captureLang 0-5]`.
- **Cartes & New Game+** : 4 cartes jouables (**Campus Cramoisi** + 3 cartes NG+ : **Cloître**, **Ruelles**, **Bal**) et 2 compagnons NG+ (**Nightmare**, **Escorte 3 Chauves-Souris**).
- **3 monnaies explicites** :
  - **Sang** (run) : achats `Boutique` et offrandes.
  - **Charme** (palier d'attraction) : débloque les archétypes d'étudiantes.
  - **Roses Éternelles** (permanentes) : reliques méta de l'onglet `Éternel`.
- **Grimoire** : 2 onglets (`Boutique` / `Éternel`), ouvrant en ralenti `MenuSlowMotionScale = 0.02f`.
- **Pouvoirs actifs & Super-Pouvoirs** :
  - Verrouillés au départ (`CrimsonCampusManager.Player.cs`) : **Baiser de Charme** (`90 Sang`) et **Dash Chauve-Souris** (`160 Sang`), chacun doté d'une évolution (*Onde Hypnotique+*, *Double Dash*) ; le charme passif par aura reste actif dès le début.
  - **3 Super-Pouvoirs `[X]`** : *Invisibilité*, *Temps Ralenti*, *Gel Glacial*.
- **Armoire du Château** : 8 catégories, 47 cosmétiques déblocables, 4 réveils après l'Ascension (offerts) + 3 presets.
- **Contenu & équilibrage** : 10 archétypes d'étudiantes + cliques, 14 reliques méta, 8 types d'ennemis avec télégraphes et équilibrages meute/Varehim, Mode God, tutoriel interactif en 10 étapes (`CrimsonTutorial.cs`).

## Systèmes transverses & outils
- **Rendu HDR / OLED / Ultrawide** : shaders dans `Assets/Resources/GothicArt/Shaders/`, `ColorSpace.Gamma` par défaut en CI ; HUD `OnGUI` responsive Retina via `HudScale.cs`.
- **Manette, haptique & Steam Deck** : couche multi-OS `CrimsonGamepad` (Apple `GameController.framework` sur macOS, repli Input Manager/XInput), haptique multi-plateforme (CoreHaptics / XInput / WebGL), LED DualSense, profil Steam Deck (`CrimsonSteamDeck`, voir `STEAM_DECK.md`).
- **Audio 100 % procédural** : musique adaptative 3 paliers (96 / 112 / 128 BPM, Sol mineur harmonique) et **71 SFX** vérifiés par `CrimsonAudioAudit` (correspondance 1:1 `RetroSfxBank` + `RetroAudioMixConfig`).
- **Sauvegarde hybride** : `PlayerPrefs` (`v4`) + fichier atomique `crimson_save.json`, migré et validé dans `SaveState.EnsureValid()`.
- **Outils hors Unity** : générateurs d'assets `tools/*.mjs`, analyse de télémétrie `tools/analyze_runs.py`, versionnage `tools/version.sh`, orchestration CI `tools/mini_unity.sh`.

## Commandes CI & builds (`tools/mini_unity.sh`)
Toute exécution Unity se fait sur le Mac mini (`mac-1.home`) dans une copie jetable (`/tmp/cc_<id>`), sortie sur `/Volumes/T7 Stockage/CrimsonCampus/<id>/` rapatriée automatiquement vers `Builds/mini_<id>/` :

```bash
tools/mini_unity.sh compile              # Compilation C# uniquement (CrimsonCI.Compile)
tools/mini_unity.sh test                 # Smoke test 8 s Play mode + CrimsonAudioAudit → report.json {passed:true}
tools/mini_unity.sh build                # macOS : Vampire Ascension.app (re-signé ad-hoc) + VampireAscension.dmg
tools/mini_unity.sh build_linux          # Linux x86_64 (alias : steamdeck)
tools/mini_unity.sh build_windows        # Windows x64 (alias : proton)
tools/mini_unity.sh build_win8_exe       # Windows 8 natif via Unity 2021.3 LTS
tools/mini_unity.sh build_win8_portable  # WebGL portable (alias : build_webgl)
```
- **Modes démo & exports éditeur** : `demo`, `ascension_demo`, `superpowers_demo`, `landing_demo`, `spider_demo`, `aura_showcase`, `gameover_demo`, `morgana_demo`, `monsters_export`, `audit_capture`, `wardrobe_preview` (`Assets/Editor/CrimsonCI*.cs`).

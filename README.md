# Vampire Ascension (Crimson Campus)

Jeu d'action-roguelite gothique 2D en pixel art sous Unity 6 : charme les étudiantes, sacrifie à l'Autel jusqu'à 10T Sang pour affronter Morgana en Duel Final, débloque les 3 cartes NG+ (Cloître, Ruelles, Bal) et leurs compagnons, personnalise ton vampire dans l'Armoire du Château (6 catégories, 3 presets), et maîtrise 3 Super-Pouvoirs et 14 reliques. Disponible en 6 langues, 100 % jouable à la manette et sur Steam Deck, avec support HDR/OLED et audio 100 % procédural.

## Jouer sur Android et iOS

Le jeu se joue en paysage. Pose le pouce gauche sur le joystick et glisse pour avancer. Plus le pouce s’éloigne du centre, plus le vampire va vite. Le pouce droit peut déclencher une action en même temps.

- Pour **zoomer**, pose deux doigts sur le terrain, en dehors des commandes, et écarte-les. Rapproche-les pour revenir au cadrage initial. Le zoom va de 1× à 2× et revient à 1× en début de partie.
- Dans l’**armoire**, trois onglets sont visibles à la fois. Balaye l’en-tête ou touche une flèche pour voir les trois autres. Dans la galerie, glisse horizontalement pour changer d’onglet et verticalement pour parcourir les objets. Touche un objet pour l’équiper ou essayer un modèle verrouillé.
- Le **livre** ouvre le Grimoire. Fais défiler la liste verticalement et touche une amélioration pour l’acheter. Touche la croix ou la carte hors du panneau pour revenir au jeu.
- Dans le Grimoire et les options, glisse vers la gauche pour avancer d’un onglet et vers la droite pour revenir. Dans le Grimoire, balaie les cartes pour parcourir les sous-onglets ou l’en-tête pour changer de section. Un geste court ramène la page en place.
- L’**aura** attire les étudiantes proches. Le Baiser de Charme et son évolution sont désactivés sur mobile. Près d’un arbre utilisable, un bouton apparaît pour monter ou descendre.
- Le **dash** (160 Sang) suit la direction du joystick ou celle du vampire au repos. Le cadenas indique un pouvoir à acheter. Le chiffre indique les secondes de recharge.
- Reste dans le cercle de l’**autel** avec ta meute pour que le sacrifice se déclenche automatiquement.
- **Super** reste verrouillé jusqu’au premier achat dans le Grimoire. Le premier pouvoir s’équipe automatiquement. Touche **Super** pour l’activer et utilise `>>` pour changer de pouvoir si tu en possèdes plusieurs.
- En haut à droite, **II** met la partie en pause. L’application sauvegarde aussi lors du passage en arrière-plan.

Au premier lancement sur mobile, le jeu utilise la langue du téléphone si elle fait partie des six langues disponibles (français, anglais, espagnol, allemand, italien et portugais). Sinon, il démarre en anglais. La langue enregistrée reste prioritaire.

### Produire les versions mobiles sur le Mac mini

Depuis la racine du dépôt, ces commandes laissent tous les fichiers produits dans le dossier du T7 indiqué par le script. Elles utilisent Unity 6000.3.0f1 avec Android Build Support (SDK, NDK, OpenJDK) et iOS Build Support. Le script privilégie la copie du Mac mini dans `~/Unity/CrimsonMobile-6000.3.0f1`, puis l’éditeur de la configuration locale.

```bash
tools/mini_unity.sh test_mobile     # Audio, zoom, armoire, gestes, achats, langues, collisions et poursuite
tools/mini_unity.sh build_android   # VampireAscension.apk de test, ARM64, Android 8 ou plus
tools/mini_unity.sh build_ios       # iOS/Unity-iPhone.xcodeproj pour iPhone et iPad, iOS 15 ou plus
VERIFY_IOS=1 tools/mini_unity.sh build_ios   # Ajoute la compilation Xcode sans signature dans Unsigned/
IOS_SIMULATOR=1 tools/mini_unity.sh build_ios   # Produit une application séparée pour le simulateur dans Simulator/
```

Pour Android, installe l’APK de test sur un appareil ARM64. Pour iOS, ouvre le projet dans Xcode sur le Mac mini, choisis ton équipe dans **Signing & Capabilities** de la cible **Unity-iPhone**, sélectionne l’appareil connecté et lance **Run**. L’identifiant du jeu est `com.crimsoncampus.game`. L’export Unity seul ne produit pas d’IPA signé.

Le script du mini adapte l’export Unity 6000.3.0f1 au cycle de vie des fenêtres d’iOS 27 avant de lancer Xcode. En cas d’export manuel avec cette version de Unity, exécute `python3 tools/ios_scene.py chemin/vers/iOS` sur le mini avant de compiler. Le script préserve les exports qui possèdent déjà leur propre configuration de scènes.

## Documentation & repères
- Version actuelle : [`VERSION`](VERSION) · Historique : [`CHANGELOG.md`](CHANGELOG.md)
- Guide Steam Deck : [`STEAM_DECK.md`](STEAM_DECK.md) · Architecture technique : [`AGENT.md`](AGENT.md)

## Pour travailler simplement sur le jeu

Tu peux tout simplement demander à ton assistant IA en français courant :
- **Essayer une nouvelle idée sans risque** : *« On va tester une nouvelle idée pour [X], garde la version actuelle au chaud »*
- **Sauvegarder l'avancement** : *« Sauvegarde ce qu'on vient de faire sur GitHub »*
- **Valider une nouvelle version officielle** : *« Cette version est super, publie-la comme nouvelle version officielle »*
- **Revenir à une ancienne version** : *« Finalement je préférais la version d'avant, remets la version v1.0.0 »*
- **Voir toutes les versions enregistrées** : *« Montre-moi la liste des anciennes versions du jeu »*

L'assistant utilise automatiquement `tools/version.sh` et crée toujours une sauvegarde de sécurité avant tout retour en arrière : **rien n'est jamais perdu**.

## Commandes rapides (`tools/version.sh`)

```bash
tools/version.sh status                         # Voir la version et l'état actuel
tools/version.sh list                           # Lister toutes les versions et essais en cours
tools/version.sh try nouvelle-idee              # Créer un essai isolé (sans toucher au jeu officiel)
tools/version.sh save "Petit ajustement HUD"    # Sauvegarder l'avancement sur GitHub
tools/version.sh release v1.1.0 "Nouveau boss"  # Publier une nouvelle version officielle numérotée
tools/version.sh rollback v1.0.0                # Revenir proprement à v1.0.0 (avec sauvegarde auto)
tools/version.sh discard                        # Abandonner l'essai en cours et revenir au jeu officiel
```

## Build & test (Mac mini)

```bash
tools/mini_unity.sh compile              # Vérification de compilation C#
tools/mini_unity.sh test                 # Smoke test Unity (8 s en Play mode)
tools/mini_unity.sh build                # macOS : Vampire Ascension.app + VampireAscension.dmg
tools/mini_unity.sh build_linux          # Steam Deck / Linux natif (.tar.gz)
tools/mini_unity.sh build_windows        # Windows / Steam Deck Proton (.zip)
tools/mini_unity.sh build_win8_exe       # Windows 8 natif via Unity 2021.3 LTS (.zip)
tools/mini_unity.sh build_win8_portable  # Windows 8 WebGL hors-ligne portable (.zip)
```

Voir [`AGENT.md`](AGENT.md), [`CLAUDE.md`](CLAUDE.md) et [`GEMINI.md`](GEMINI.md) pour l'architecture et les règles projet.

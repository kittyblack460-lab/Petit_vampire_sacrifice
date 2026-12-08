# Vampire Ascension (Crimson Campus)

Jeu d'action-roguelite gothique 2D en pixel art sous Unity 6 : charme les étudiantes, sacrifie à l'Autel jusqu'à 10T Sang pour affronter Morgana en Duel Final, débloque les 3 cartes NG+ (Cloître, Ruelles, Bal) et leurs compagnons, personnalise ton vampire dans l'Armoire du Château (6 catégories, 3 presets), et maîtrise 3 Super-Pouvoirs et 14 reliques. Disponible en 6 langues, 100 % jouable à la manette et sur Steam Deck, avec support HDR/OLED et audio 100 % procédural.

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

# Petit Vampire — Crimson Campus (Unity 2D)

Jeu d'action-arcade 2D en pixel art gothique dans lequel tu incarnes un petit vampire sur un campus : charme des étudiantes pour former ta meute, esquive les chasseurs et loups-garous en forme de chauve-souris, et accomplis tes rituels à l'Autel Cramoisi.

## Version actuelle
Voir le fichier [`VERSION`](VERSION) et l'historique détaillé dans [`CHANGELOG.md`](CHANGELOG.md).

## Gérer les versions simplement (sans connaître GitHub)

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
tools/mini_unity.sh compile   # Vérification de compilation C#
tools/mini_unity.sh test      # Smoke test Unity (8 s en Play mode)
tools/mini_unity.sh build     # Génération de CrimsonCampus.app + CrimsonCampus.dmg
```

Voir [`GEMINI.md`](GEMINI.md) et [`AGENT.md`](AGENT.md) pour les règles techniques et d'architecture complètes.

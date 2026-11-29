#!/usr/bin/env bash
# Outil simple de gestion des versions et branches Git/GitHub pour Petit Vampire (Crimson Campus).
# Conçu pour qu'un humain ou un assistant IA puisse versionner, tester des idées
# et revenir en arrière sans jamais perdre de travail ni faire de force-push.
#
# Commandes :
#   tools/version.sh status
#   tools/version.sh list
#   tools/version.sh try <nom-court>
#   tools/version.sh save "<message>"
#   tools/version.sh release <vX.Y.Z> "<description>"
#   tools/version.sh rollback <vX.Y.Z|commit>
#   tools/version.sh discard
set -euo pipefail

ROOT="$(git rev-parse --show-toplevel 2>/dev/null || true)"
if [ -z "$ROOT" ]; then
  echo "Erreur : ce dossier n'est pas un dépôt Git."
  exit 1
fi
cd "$ROOT"

CMD="${1:-status}"
shift || true

slugify() {
  printf '%s' "$1" \
    | iconv -f UTF-8 -t ASCII//TRANSLIT 2>/dev/null \
    | tr '[:upper:]' '[:lower:]' \
    | sed -E 's/[^a-z0-9]+/-/g; s/^-+//; s/-+$//'
}

current_branch() {
  git symbolic-ref --short HEAD 2>/dev/null || echo "(détaché)"
}

has_changes() {
  [ -n "$(git status --porcelain)" ]
}

ensure_clean_or_fail() {
  if has_changes; then
    echo "Des modifications locales ne sont pas encore sauvegardées."
    echo "Lance d'abord : tools/version.sh save \"<message>\""
    exit 2
  fi
}

push_safe() {
  local ref="$1"
  if git remote get-url origin >/dev/null 2>&1; then
    git push -u origin "$ref"
  else
    echo "Note : aucun dépôt distant 'origin' configuré (sauvegardé en local uniquement)."
  fi
}

case "$CMD" in
  status)
    BR="$(current_branch)"
    VER="$(cat VERSION 2>/dev/null || echo 'inconnue')"
    LATEST_TAG="$(git tag -l 'v*' --sort=-v:refname | head -n 1 || true)"
    echo "=== État du projet ==="
    echo "Version actuelle   : ${VER} (dernier tag : ${LATEST_TAG:-aucun})"
    if [ "$BR" = "main" ]; then
      echo "Espace de travail  : Version officielle (main)"
    else
      echo "Espace de travail  : Essai / branche '${BR}'"
    fi
    if has_changes; then
      echo "Modifications      : OUI (non sauvegardées)"
      git status --short
    else
      echo "Modifications      : Aucune (tout est sauvegardé)"
    fi
    ;;

  list)
    echo "=== Versions officielles enregistrées (tags) ==="
    if [ -z "$(git tag -l 'v*')" ]; then
      echo "(aucune version numérotée pour l'instant)"
    else
      git tag -l 'v*' --sort=-v:refname --format='%(refname:short) | %(creatordate:short) | %(contents:subject)'
    fi
    echo ""
    echo "=== Essais / branches locales ==="
    git branch --format='%(if)%(HEAD)%(then)* %(else)  %(end)%(refname:short) (%(committerdate:short)) %(contents:subject)'
    ;;

  try)
    RAW_NAME="${1:-}"
    if [ -z "$RAW_NAME" ]; then
      echo "Usage : tools/version.sh try <nom-de-l-idee>"
      exit 1
    fi
    SLUG="$(slugify "$RAW_NAME")"
    if [ -z "$SLUG" ]; then
      echo "Nom d'essai invalide : $RAW_NAME"
      exit 1
    fi
    BRANCH="idee/${SLUG}"
    if git show-ref --verify --quiet "refs/heads/${BRANCH}"; then
      echo "Bascule sur l'essai existant : ${BRANCH}"
      git checkout "$BRANCH"
    else
      if [ "$(current_branch)" != "main" ]; then
        ensure_clean_or_fail
        git checkout main
      fi
      git checkout -b "$BRANCH"
      echo "Nouvel essai créé : ${BRANCH} (la version officielle 'main' reste intacte)."
    fi
    ;;

  save)
    MSG="${1:-Sauvegarde intermediaire}"
    BR="$(current_branch)"
    if ! has_changes; then
      echo "Rien à sauvegarder localement. Synchronisation avec GitHub..."
      push_safe "$BR"
      exit 0
    fi
    git add -A
    git commit -m "$MSG"
    push_safe "$BR"
    echo "Sauvegardé et envoyé sur GitHub (branche : ${BR})."
    ;;

  release)
    TAG="${1:-}"
    DESC="${2:-Version officielle}"
    if [ -z "$TAG" ]; then
      echo "Usage : tools/version.sh release <vX.Y.Z> \"<description>\""
      exit 1
    fi
    case "$TAG" in
      v[0-9]*.[0-9]*.[0-9]*) ;;
      *)
        echo "Le numéro de version doit être au format vX.Y.Z (ex: v1.1.0)."
        exit 1
        ;;
    esac
    if git rev-parse -q --verify "refs/tags/${TAG}" >/dev/null; then
      echo "Erreur : la version ${TAG} existe déjà."
      exit 1
    fi

    BR="$(current_branch)"
    if has_changes; then
      git add -A
      git commit -m "Préparation ${TAG} : ${DESC}"
    fi

    if [ "$BR" != "main" ]; then
      git checkout main
      git merge --no-ff "$BR" -m "Valider l'essai '${BR}' pour ${TAG} : ${DESC}"
    fi

    printf "%s\n" "${TAG#v}" > VERSION
    git add VERSION
    if ! git diff --cached --quiet; then
      git commit -m "Version ${TAG} : ${DESC}"
    fi

    git tag -a "$TAG" -m "${TAG} — ${DESC}"
    push_safe main
    if git remote get-url origin >/dev/null 2>&1; then
      git push origin "$TAG"
    fi
    echo "Version officielle ${TAG} publiée sur GitHub !"
    ;;

  rollback)
    TARGET="${1:-}"
    if [ -z "$TARGET" ]; then
      echo "Usage : tools/version.sh rollback <vX.Y.Z|commit>"
      echo "Astuce : lance 'tools/version.sh list' pour voir les versions disponibles."
      exit 1
    fi
    if ! git rev-parse -q --verify "${TARGET}^{commit}" >/dev/null; then
      echo "Erreur : version ou commit introuvable : ${TARGET}"
      exit 1
    fi

    STAMP="$(date +%Y%m%d-%H%M%S)"
    BACKUP_BR="sauvegarde/avant-retour-${STAMP}"
    ORIG_BR="$(current_branch)"

    # 1. Sauvegarde de sécurité de l'état actuel (rien n'est jamais perdu)
    git checkout -b "$BACKUP_BR"
    if has_changes; then
      git add -A
      git commit -m "Sauvegarde automatique avant retour à ${TARGET}"
    fi
    push_safe "$BACKUP_BR" || true

    # 2. Retour sur main et restauration propre sans réécrire l'historique
    git checkout main
    git rm -rf --quiet .
    git checkout "${TARGET}" -- .
    if [ -f VERSION ]; then
      :
    else
      printf "%s\n" "${TARGET#v}" > VERSION
    fi
    git add -A
    if git diff --cached --quiet; then
      echo "Le jeu correspond déjà exactement à ${TARGET}."
    else
      git commit -m "Retour à la version ${TARGET} (sauvegarde dans ${BACKUP_BR})"
    fi
    push_safe main
    echo "Retour à ${TARGET} terminé ! L'état précédent a été sauvegardé dans la branche '${BACKUP_BR}' (depuis '${ORIG_BR}')."
    ;;

  discard)
    BR="$(current_branch)"
    if [ "$BR" = "main" ]; then
      echo "Tu es déjà sur la version officielle (main) — impossible d'abandonner 'main'."
      exit 1
    fi
    STAMP="$(date +%Y%m%d-%H%M%S)"
    BACKUP_BR="sauvegarde/essai-${STAMP}"
    if has_changes; then
      git add -A
      git commit -m "Archive automatique avant abandon de ${BR}"
    fi
    git branch "$BACKUP_BR" "$BR"
    git checkout main
    git branch -D "$BR"
    echo "Essai '${BR}' fermé (copie de secours gardée dans '${BACKUP_BR}'). Retour sur la version officielle (main)."
    ;;

  *)
    echo "Commande inconnue : $CMD"
    echo "Commandes disponibles : status | list | try | save | release | rollback | discard"
    exit 1
    ;;
esac

#!/usr/bin/env bash
# Films du vrai jeu, sur le Mac mini : tools/fx_capture.sh NOM [NOM...]   ->  Builds/fx/NOM_<heure>/
# NOM = une scene de Services/Run/FxCases (liste dans GetFxCase, Services/Run/CrimsonCampusManager.FxCapture.cs).
# Construit le jeu une fois, lance chaque scene, rapatrie images, journal, planche.png et film.gif.
set -euo pipefail
cd "$(dirname "$0")/.."
[ $# -gt 0 ] || { sed -n 2,4p "$0"; exit 2; }
if [ -z "${FX_PLACE:-}" ]; then FX_PLACE=1 exec python3 tools/fx_file.py "$0" "$@"; fi
CFG="$HOME/.config/crimsoncampus/config.json"
j() { /usr/bin/plutil -extract "$1" raw -o - "$CFG"; }
SSHO=(-o BatchMode=yes -o ConnectTimeout=6 -o StrictHostKeyChecking=yes -o HostKeyAlias="$(j hostKeyAlias)" -i "$HOME/.ssh/mini_ed25519" -o IdentitiesOnly=yes)
TARGET="$(j host)"; FAST=$(j fastHost); UNITY=$(j unity)
if [ -n "$FAST" ] && ping -c1 -t2 "$FAST" >/dev/null 2>&1; then TARGET="$FAST"; fi
DEST="$(j user)@$TARGET"; SSH="ssh ${SSHO[*]} $DEST"
STAMP="$(date +%H%M%S)_$$"; COPY="/tmp/cc_fx_$STAMP"
trap '$SSH "rm -rf $COPY" || true' EXIT
$SSH "mkdir -p '$COPY/p' '$COPY/o'"
rsync -az -e "ssh ${SSHO[*]}" --exclude Library --exclude Temp --exclude Builds --exclude .git --exclude .local --exclude /VERSION ./ "$DEST:$COPY/p/"
set +e
$SSH "'$UNITY' -batchmode -quit -projectPath '$COPY/p' -executeMethod CrimsonCI.BuildMac -logFile '$COPY/o/unity.log' -buildOutput '$COPY/o'"
RC=$?
set -e
if [ $RC -ne 0 ]; then
  mkdir -p Builds/fx; $SSH "cat '$COPY/o/unity.log'" > "Builds/fx/echec_$STAMP.log"
  grep "error CS" "Builds/fx/echec_$STAMP.log" | sort -u | head -20 || true
  echo "CONSTRUCTION EN ECHEC : Builds/fx/echec_$STAMP.log"; exit 1
fi
film() {
  local CASE="$1" OUT ERR FAIL=0
  OUT="Builds/fx/${CASE}_$STAMP"; mkdir -p "$OUT"
  $SSH "bash -s" <<EOF
A='$COPY/o/Vampire Ascension.app/Contents/MacOS/Vampire Ascension'
mkdir -p '$COPY/$CASE' '$COPY/home/Library/Preferences' '$COPY/home/Library/Application Support'
CFFIXED_USER_HOME='$COPY/home' "\$A" -captureFx '$COPY/$CASE' -fxCase '$CASE' -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile '$COPY/$CASE/player.log' >/dev/null 2>&1 &
P=\$!
for i in \$(seq 1 ${FX_MAX:-240}); do sleep 1; [ -f '$COPY/$CASE/done.txt' ] && break; kill -0 \$P 2>/dev/null || break; done
sleep 1; kill \$P 2>/dev/null || true
EOF
  $SSH "tar -C '$COPY/$CASE' -cf - ." | tar -xf - -C "$OUT"
  ERR=$(grep -cE "Exception|FxCapture\] scene inconnue" "$OUT/player.log" || true)
  [ -f "$OUT/done.txt" ] || { echo "$CASE : scene non terminee"; FAIL=1; }
  [ "$ERR" = 0 ] || { echo "$CASE : $ERR erreur(s) dans player.log"; grep -m3 -A4 "Exception" "$OUT/player.log" || true; FAIL=1; }
  python3 tools/fx_planche.py "$OUT"
  return $FAIL
}
# Toutes les scenes tournent en meme temps, 3 au plus
PIDS=(); FAIL=0
for CASE in "$@"; do
  film "$CASE" & PIDS+=($!)
  if [ ${#PIDS[@]} -ge 3 ]; then wait "${PIDS[0]}" || FAIL=1; PIDS=("${PIDS[@]:1}"); fi
done
for P in "${PIDS[@]}"; do wait "$P" || FAIL=1; done
exit $FAIL

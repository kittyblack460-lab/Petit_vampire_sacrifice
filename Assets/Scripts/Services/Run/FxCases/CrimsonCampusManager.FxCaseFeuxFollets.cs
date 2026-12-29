using System.Collections;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // Scene filmee par : tools/fx_capture.sh feux_follets
        private IEnumerator FxCaseFeuxFollets(string outDir)
        {
            // 1. Immobile au cimetiere, puis il approche : les feux follets s'effacent et leur lumiere avec eux
            FxDecorStage(new Vector2(13.0f, 25.0f));
            yield return FxWait(90, f => FxDecorAlone());
            yield return FxDecorFilm(outDir, "cimetiere", 60, null);
            yield return FxDecorFilm(outDir, "approche", 90, f => FxWalk(new Vector2(17.2f, 26.8f)));

            // 2. Pres des sakuras, sur l'herbe
            FxDecorStage(new Vector2(91.0f, 40.0f));
            yield return FxWait(90, f => FxDecorAlone());
            yield return FxDecorFilm(outDir, "herbe", 60, null);

            // 3. Sol mouille
            FxDecorStage(new Vector2(13.0f, 25.0f));
            _state.runSurvivalTimeSec = 2 * CrimsonNightPactBalance.GetNightPhaseDurationSec(_state) + 1f;
            yield return FxWait(150, f => FxDecorAlone());
            yield return FxDecorFilm(outDir, "pluie", 20, null);
        }
    }
}

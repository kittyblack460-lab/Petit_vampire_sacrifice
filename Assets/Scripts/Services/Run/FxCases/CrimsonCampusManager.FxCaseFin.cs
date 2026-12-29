using System.Collections;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // Fins du jeu et panneau de victoire, filmes par : tools/fx_capture.sh fin_roi fin_soleil
        private IEnumerator FxEnding(string outDir, string name, VictoryEndingKind ending, int skip, int film)
        {
            FxStage(WorldConfig.AltarPos + new Vector2(0f, -7f));
            for (int i = 0; i < 12; i++)
            {
                int type = i % GameCatalog.GirlTypes.Length;
                _followers.Add(CreateGirlEntity(GameCatalog.GirlTypes[type], _playerPos + new Vector2(i % 4 - 1.5f, -2f - i / 4), true));
                _state.girlCounts[type]++;
            }
            yield return FxWait(60, f => ClearEnemies());
            _state.vampireKingUnlocked = _state.gameCompletedOnce = _state.eternalNightAchieved = true;
            StartVictoryInGameSequence(ending);
            yield return FxWait(skip);
            yield return FxFilm(outDir, name, film, null);
            CleanupVictorySequence();
            _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
            _playerGo.transform.localScale = Vector3.one;
            RefreshPlayerSprite();
            _hudHidden = false;
            OpenVictoryOverlayModal();
            yield return FxWait(60);
            yield return FxFilm(outDir, name + "_panneau", 48, null, 4);
            _showVictoryOverlay = false;
        }
    }
}

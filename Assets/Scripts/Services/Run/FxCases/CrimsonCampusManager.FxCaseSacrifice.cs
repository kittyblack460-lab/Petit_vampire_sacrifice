using System.Collections;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // Scenes filmees par : tools/fx_capture.sh sacrifice
        // Le sacrifice loin de l'autel n'existe pas dans le jeu (WorldConfig.SacrificeOutsideAltarEnabled = false).
        private IEnumerator FxCaseSacrifice(string outDir)
        {
            yield return FxSacrifice(outDir, "s01", 1, 0f);
            yield return FxSacrifice(outDir, "s05", 5, 0f);
            yield return FxSacrifice(outDir, "s20", 20, 0f);
            yield return FxSacrifice(outDir, "lune", 8, 60f);
            yield return FxSacrifice(outDir, "s32", 32, 0f);
            CrimsonVfxSettings.SetScreenShakeEnabled(false); // confort : le noir devient un simple assombrissement
            yield return FxSacrifice(outDir, "calme", 5, 0f);
            CrimsonVfxSettings.SetScreenShakeEnabled(true);
            CrimsonVfxSettings.SetVfxLevel(CrimsonVfxSettings.LevelLow, false);
            yield return FxSacrifice(outDir, "faible", 5, 0f);
            CrimsonVfxSettings.SetVfxLevel(CrimsonVfxSettings.LevelNormal, false);
            _state.gameCompletedOnce = true; // sinon la carte est refusee
            SwitchMapVariant("cloister", false); // carte changee juste apres un sacrifice : rien ne doit rester
            yield return FxSacrifice(outDir, "cloitre", 5, 0f);
        }

        /// <summary>Le vrai chemin du jeu : le vampire est dans le cercle, l'autel se charge tout seul, puis l'impact.
        /// NOM_choc : toutes les images autour de l'impact. NOM_suite : une sur deux pendant la retombee.</summary>
        private IEnumerator FxSacrifice(string outDir, string name, int count, float moon)
        {
            FxStage(WorldConfig.AltarPos + new Vector2(0f, -7f), 0, moon);
            yield return FxWait(45, f => { ClearEnemies(); ClearList(_roamingGirls); });
            for (int i = 0; i < GameCatalog.GirlTypes.Length; i++) _state.girlCounts[i] = 0;
            _state.moonCharge = 0f; // sinon la lune se leve d'elle-meme et teinte la prise
            for (int i = 0; i < count; i++)
            {
                int type = i % GameCatalog.GirlTypes.Length;
                float ang = i * 2.399f;
                Vector2 pos = _playerPos + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang) * 0.6f) * (1.4f + 0.45f * Mathf.Sqrt(i));
                _followers.Add(CreateGirlEntity(GameCatalog.GirlTypes[type], pos, true));
                _state.girlCounts[type]++;
            }
            yield return FxWait(20, f => ClearEnemies());
            _playerPos = WorldConfig.AltarPos + new Vector2(0f, -2.2f);
            _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
            for (int f = 0; f < 90 && _ritualFx.Count == 0; f++) { ClearEnemies(); yield return null; }
            if (_ritualFx.Count == 0) { Debug.LogException(new System.InvalidOperationException("[FxCapture] sacrifice non demarre : " + name)); yield break; }
            RitualSigilFx ritual = _ritualFx[_ritualFx.Count - 1];
            for (int f = 0; f < 400 && ritual.Elapsed < ritual.ClimaxTime - 0.4f; f++) { ClearEnemies(); yield return null; }
            yield return FxFilm(outDir, name + "_choc", 48, f => ClearEnemies(), 1);
            yield return FxFilm(outDir, name + "_suite", 150, f => ClearEnemies(), 2);
        }
    }
}

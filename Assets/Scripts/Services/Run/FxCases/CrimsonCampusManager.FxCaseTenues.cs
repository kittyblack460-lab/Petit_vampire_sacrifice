using System.Collections;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // Garde-robe sur le nouveau vampire : tenue, coiffure, couleur, yeux, tete, visage, cou
        private static readonly string[][] FxLooks =
        {
            new[] { "campus", "messy", "chestnut", "emerald", "none", "gothic_glasses", "none" },
            new[] { "crimson_noble", "low_ponytail", "midnight", "crimson_vivid", "plumed_hat", "none", "none" },
            new[] { "ivory_prince", "medium_wavy", "ash_blonde", "lunar_ice", "royal_crown", "none", "none" },
            new[] { "amethyst_goth", "long_goth", "gothic_violet", "amethyst", "witch_hat", "none", "bat_necklace" },
            new[] { "cloister_sovereign", "classic", "moon_silver", "emerald", "top_hat", "gold_monocle", "none" },
            new[] { "black_rose_lord", "messy", "crimson", "amethyst", "top_hat", "masquerade_mask", "black_rose_brooch" },
            new[] { "golden_gothic", "long_goth", "snow_white", "solar_gold", "none", "masquerade_mask", "none" },
            new[] { "classic", "classic", "midnight", "default", "none", "none", "crimson_scarf" }
        };

        private void FxWear(string[] look)
        {
            _state.lifetimeBlood = 1e12;
            _state.vampireKingUnlocked = _state.mapCloisterCompleted = _state.mapAlleysCompleted = _state.goldenGothicSuitUnlocked = true;
            _state.wardrobeOutfitId = look[0];
            _state.wardrobeHairStyleId = look[1];
            _state.wardrobeHairColorId = look[2];
            _state.wardrobeEyeColorId = look[3];
            _state.wardrobeHeadAccessoryId = look[4];
            _state.wardrobeFaceAccessoryId = look[5];
            _state.wardrobeNeckAccessoryId = look[6];
        }

        // En jeu, huit apparences, de cote, de face, de dos et en biais : tools/fx_capture.sh tenues
        private IEnumerator FxCaseTenues(string outDir)
        {
            Time.captureFramerate = 60;
            _usingGamepad = true;
            Vector2 cour = WorldConfig.AltarPos + new Vector2(0f, -6.5f);
            FxCapeStage(cour);
            yield return FxWait(200);
            for (int i = 0; i < FxLooks.Length; i++)
            {
                FxWear(FxLooks[i]);
                yield return FxCapeRest(cour, 0);
                yield return FxFilm(outDir, "jeu_" + i, 100, f =>
                {
                    FxCapeQuiet();
                    Vector2 go = f < 25 ? Vector2.right : f < 45 ? new Vector2(-1f, -1f) : f < 65 ? Vector2.up : new Vector2(1f, 1f);
                    _pointerTarget = f >= 6 && f < 80 ? _playerPos + go.normalized * 3f : (Vector2?)null;
                }, 5);
            }
        }

        // L'Armoire : le piedestal dans quatre directions, puis la marche : tools/fx_capture.sh tenues_armoire
        private IEnumerator FxCaseTenuesArmoire(string outDir)
        {
            FxStage(WorldConfig.AltarPos + new Vector2(0f, -7f));
            _hudHidden = false;
            FxWear(FxLooks[0]);
            yield return FxWait(30);
            OpenWardrobeModal(false);
            for (int i = 0; i < FxLooks.Length; i++)
            {
                FxWear(FxLooks[i]);
                _wardrobeTab = i % 5;
                _wardrobePreviewDir = i % WardrobeDirOrder.Length;
                _wardrobePreviewWalk = i >= 4;
                yield return FxWait(20);
                yield return FxFilm(outDir, "armoire_" + i, 24, null, 8);
            }
            SwitchWardrobeTab(WardrobeRebirthTab);
            yield return FxWait(40);
            yield return FxFilm(outDir, "reveil", 60, null, 10);
            CloseWardrobeModal(true);
        }

        // Les grandes scenes gardent la tenue : mort, Ascension et reveil : tools/fx_capture.sh tenues_scenes
        private IEnumerator FxCaseTenuesScenes(string outDir)
        {
            FxStage(WorldConfig.AltarPos + new Vector2(0f, -5f));
            FxWear(FxLooks[3]);
            yield return FxWait(80, f => FxCapeQuiet());
            StartSelfSacrificeAscension(false, 5, false);
            yield return FxFilm(outDir, "ascension", 330, f => ClearEnemies(), 10);
            yield return FxWait(120, f => ClearEnemies());
            FxStage(WorldConfig.AltarPos + new Vector2(0f, -7f));
            FxWear(FxLooks[1]);
            yield return FxWait(60, f => FxCapeQuiet());
            TriggerDeath(EnemyKind.Hunter);
            yield return FxFilm(outDir, "mort", 180, null, 6);
        }
    }
}

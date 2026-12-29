using System;
using System.Collections;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // Scenes filmees par : tools/fx_capture.sh pouvoirs_dash pouvoirs_charme pouvoirs_sacrifice   (lumiere des pouvoirs sur le relief du sol)
        private static Vector2 FxPouvoirsStone => WorldConfig.AltarPos + new Vector2(-4.5f, -6.6f);
        private static Vector2 FxPouvoirsGrass => new Vector2(36.5f, 40.6f);

        private IEnumerator FxCasePouvoirsDash(string outDir)
        {
            if (!_state.upgrades.Contains("double_dash")) _state.upgrades.Add("double_dash");
            Vector2 stone = FxPouvoirsStone, grass = FxPouvoirsGrass;

            // Dash simple, second dash, puis les deux enchaines
            yield return FxPouvoirsDash(outDir, "dash_simple_pierre", stone, 2, 26);
            yield return FxPouvoirsDash(outDir, "dash_double_pierre", stone, 1, 26);
            yield return FxPouvoirsDash(outDir, "dash_simple_herbe", grass, 2, 26);
            yield return FxPouvoirsDash(outDir, "dash_double_herbe", grass, 1, 26);
            yield return FxPouvoirsDash(outDir, "dash_enchaines", stone, 2, 40, true);

            // Pierre mouillee
            yield return FxSolShot(stone, 2, 0f, 1f);
            yield return FxFilm(outDir, "dash_simple_mouille", 26, f => { FxSolCalm(); if (f == 3) FxPouvoirsGo(2); }, 1);
        }

        // Baiser, avec des etudiantes a differentes distances
        private IEnumerator FxCasePouvoirsCharme(string outDir)
        {
            Action<int> calm = f => { ClearEnemies(); ClearList(_roamingGirls); };
            foreach (bool onStone in new[] { true, false })
            {
                FxStage(onStone ? WorldConfig.AltarPos + new Vector2(0f, -7.5f) : FxPouvoirsGrass);
                yield return FxWait(45, calm);
                yield return FxFilm(outDir, onStone ? "charme_pierre" : "charme_herbe", 60, f =>
                {
                    ClearEnemies();
                    if (f == 0)
                    {
                        ClearList(_roamingGirls);
                        for (int i = 0; i < 5; i++)
                        {
                            float a = i * Mathf.PI * 0.4f + 0.4f;
                            GirlEntity g = CreateGirlEntity(GameCatalog.GirlTypes[i % GameCatalog.GirlTypes.Length], _playerPos + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.7f) * (3.2f + i * 0.5f), false);
                            g.CharmProgress = i == 4 ? 0f : 0.5f; // la derniere est touchee sans etre charmee
                            _roamingGirls.Add(g);
                        }
                    }
                    if (f == 4) { _pulseCooldown = 0f; TriggerCharmPulse(); }
                }, 2);
            }
        }

        // Sacrifice, puis remise a zero en plein pouvoir : aucune lumiere ne doit rester
        private IEnumerator FxCasePouvoirsSacrifice(string outDir)
        {
            Action<int> calm = f => { ClearEnemies(); ClearList(_roamingGirls); };
            yield return FxSacrifice(outDir, "sacrifice", 5, 0f);
            FxStage(FxPouvoirsStone);
            yield return FxWait(60, calm);
            yield return FxFilm(outDir, "remise", 16, f =>
            {
                calm(f);
                if (f == 2) FxLumieresDash(0f);
                if (f == 5) ResetRunKeepMeta();
            }, 1);
        }

        private IEnumerator FxPouvoirsDash(string outDir, string name, Vector2 at, int charges, int frames, bool chain = false)
        {
            FxStage(at);
            yield return FxWait(60, f => { ClearEnemies(); ClearList(_roamingGirls); });
            yield return FxFilm(outDir, name, frames, f =>
            {
                ClearEnemies();
                ClearList(_roamingGirls);
                if (f == 3) FxPouvoirsGo(charges);
                if (chain && f > 3 && _dashTimer <= 0f && _dashCharges == 1 && !_secondDashLook) FxPouvoirsGo(1);
            }, 1);
        }

        private void FxPouvoirsGo(int charges)
        {
            _facingAngle = 0f;
            _usingGamepad = true; // sinon le dash vise la souris du Mac
            _dashCharges = charges;
            _dashCooldown = 0f;
            TriggerBatDash();
        }
    }
}

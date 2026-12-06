using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Core Post-Game / New Game+ coordinator:
    /// - All maps share the exact same enemy roster & spawning rules (wolves, alpha/boss wolf, hunters, priests).
    /// - Only the 4 extra map challenges belong to New Game+:
    ///   1. Map 1 (classic): Varehim "Despierto" seals the Altar 15s every 30s — ONLY after finishing the game (Post-Game NG+);
    ///      in Normal Game (before finishing), Map 1 has NO Varehim at the Altar.
    ///   2. Map 2 (cloister): Lethal Holy Water Fountains.
    ///   3. Map 3 (alleys): Lethal Floor Wooden Spikes.
    ///   4. Map 4 (ballroom): Lethal Solar Rays descending from the sky.
    /// </summary>
    public partial class CrimsonCampusManager
    {
        private NgPlusScenarioKind GetActiveNgPlusScenario()
        {
            MapVariantDefinition map = GetActiveMap();
            return map != null ? map.NgPlusScenario : NgPlusScenarioKind.VarehimAltar;
        }

        private bool IsVarehimAltarMap()
        {
            return GetActiveNgPlusScenario() == NgPlusScenarioKind.VarehimAltar;
        }

        private bool HasUnlockedPostGame()
        {
            return _state != null && (_state.gameCompletedOnce || _state.eternalNightAchieved);
        }

        /// <summary>
        /// Map 1's Varehim Altar-blocking challenge ONLY activates in New Game+ after finishing the game.
        /// Never active on Map 1 during the Normal Game!
        /// </summary>
        private bool IsMap1NgPlusVarehimActive()
        {
            return IsVarehimAltarMap()
                && _state != null
                && _state.gameCompletedOnce
                && _state.ngPlusActive;
        }

        private bool IsNgPlusMapActive()
        {
            return GetActiveNgPlusScenario() != NgPlusScenarioKind.VarehimAltar || IsMap1NgPlusVarehimActive();
        }

        /// <summary>
        /// Eternal Night only makes Map 1 peaceful when New Game+ is NOT active.
        /// In New Game+ (Map 1 NG+ or Maps 2..4), enemies and map challenges remain active in Post-Game.
        /// </summary>
        private bool IsPeacefulEternalNightActive()
        {
            return _state != null && _state.eternalNightAchieved && !IsNgPlusMapActive();
        }

        private void InitNgPlusForActiveMap()
        {
            ClearNgPlusEntities();
            ResetNgPlusVarehimState();
            BuildNgPlusMapHazards();
        }

        private void ClearNgPlusEntities()
        {
            CleanupNgPlusVarehimVisuals();
            ClearNgPlusHazards();
        }

        private void UpdateNgPlusSystems(float worldDt, float realDt)
        {
            if (_isDead || IsVictorySequenceActive() || _bossActive || IsMorganaDuelActive() || IsTutorialSafePhase())
            {
                if (_bossActive || IsMorganaDuelActive() || IsVictorySequenceActive())
                    CleanupNgPlusVarehimVisuals();
                return;
            }

            if (IsMap1NgPlusVarehimActive())
            {
                UpdateNgPlusVarehim(realDt);
            }
            else if (_varehimAltarLockLeft > 0f || _varehimAltarGo != null)
            {
                ResetNgPlusVarehimState();
            }

            if (GetActiveNgPlusScenario() != NgPlusScenarioKind.VarehimAltar)
            {
                UpdateNgPlusHazards(worldDt);
            }
        }

        private int CountActiveWerewolfBosses()
        {
            int n = 0;
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e != null && !e.IsRetreating && !IsEnemyTreeRetreating(e) && e.Kind == EnemyKind.WerewolfBoss)
                    n++;
            }
            return n;
        }
    }
}

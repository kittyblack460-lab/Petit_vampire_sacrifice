using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Core Post-Game / New Game+ coordinator:
    /// - All maps share the exact same enemy roster & spawning rules (wolves, alpha/boss wolf, hunters, priests).
    /// - Map 1 (classic — Main Game): Classic courtyard before Morgana's Final Duel (Altar is never sealed by Varehim).
    /// - Post-Game / New Game+ consists of the 3 Extra Maps (Morgana's lingering curses after her defeat):
    ///   1. Extra Map 1 (cloister): Lethal Holy Water Fountains -> Reward: Nightmare (+5% Blood).
    ///   2. Extra Map 2 (alleys): Lethal Floor Wooden Spikes -> Reward: Bat Entourage (+3% Speed).
    ///   3. Extra Map 3 (ballroom): Lethal Solar Rays -> Reward: Golden Gothic Suit & Daylight Mastery.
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
            return _state != null && (_state.gameCompletedOnce || _state.eternalNightAchieved || _state.vampireKingUnlocked);
        }

        /// <summary>
        /// Disabled: Varehim no longer seals the Crimson Altar on Map 1 (base map).
        /// </summary>
        private bool IsMap1NgPlusVarehimActive()
        {
            return false;
        }

        private bool IsNgPlusMapActive()
        {
            return GetActiveNgPlusScenario() != NgPlusScenarioKind.VarehimAltar;
        }

        /// <summary>
        /// Eternal Night makes the completed map peaceful (classic map or after completing an extra map).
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
                {
                    CleanupNgPlusVarehimVisuals();
                    if (_ngShockwaves.Count > 0) ClearNgShockwaves();
                }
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
            else if (_ngShockwaves.Count > 0)
            {
                UpdateNgShockwaves(worldDt, IsFreezeSuperActive());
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

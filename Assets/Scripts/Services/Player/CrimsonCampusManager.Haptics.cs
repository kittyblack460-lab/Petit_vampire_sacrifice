using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // RETOUR HAPTIQUE MANETTE (PROXIMITE ENNEMIS + IMPULSIONS TACTILES)
        // =====================================================================
        private const float HapticProximityStartDist = 14.0f;
        private const float HapticProximityCloseDist = 1.6f;
        private const float HapticProximityMinIntensity = 0.045f;
        private const float HapticProximityMaxIntensity = 0.44f;
        private const float HapticProximityPackBonusMax = 0.10f;
        private const float HapticProximityTelegraphBonus = 0.08f;

        private float _hapticPulsePhase;

        private void UpdateGamepadHaptics(float unscaledDt)
        {
            if (!_hapticsEnabled || !CrimsonGamepad.HapticsSupported || (!_usingGamepad && !CrimsonGamepad.IsConnected))
            {
                CrimsonGamepad.SetContinuousHaptics(0f, 0.2f);
                CrimsonGamepad.UpdateHaptics(unscaledDt);
                return;
            }

            if (IsVictorySequenceActive())
            {
                float quake = GetVictoryHapticSeismicIntensity();
                CrimsonGamepad.SetContinuousHaptics(quake * 0.85f, Mathf.Lerp(0.14f, 0.42f, quake));
                CrimsonGamepad.UpdateHaptics(unscaledDt);
                return;
            }

            if (!_usingGamepad)
            {
                CrimsonGamepad.SetContinuousHaptics(0f, 0.2f);
                CrimsonGamepad.UpdateHaptics(unscaledDt);
                return;
            }

            bool gameplayActive = !_onSplashScreen
                && !_onLandingScreen
                && !_paused
                && !_drawerOpen
                && !_showConfirmModal
                && !_isDead
                && !_showVictoryOverlay
                && _state != null
                && !_state.eternalNightAchieved
                && !IsPlayerInTree();

            if (!gameplayActive)
            {
                _hapticPulsePhase = 0f;
                CrimsonGamepad.SetContinuousHaptics(0f, 0.2f);
                CrimsonGamepad.UpdateHaptics(unscaledDt);
                return;
            }

            float closestDist = float.MaxValue;
            int closeEnemyCount = 0;
            bool imminentAttack = false;

            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e == null) continue;
                if (e.StunTimer > 0f || IsEnemyTreeRetreating(e)) continue;

                float d = Vector2.Distance(e.Pos, _playerPos);
                if (d < closestDist) closestDist = d;
                if (d < 8.5f) closeEnemyCount++;
                if (d < 7.5f && (e.LungeActive > 0f || e.TelegraphTimer > 0f))
                    imminentAttack = true;
            }

            if (_bossActive && _bossStunTimer <= 0f)
            {
                float bd = Vector2.Distance(_bossWorldPos, _playerPos);
                if (bd < closestDist) closestDist = bd;
                if (bd < 9.5f) closeEnemyCount++;
                if (bd < 8.5f && (_bossLungeTimer > 0f || _bossTelegraphTimer > 0f))
                    imminentAttack = true;
            }

            if (closestDist >= HapticProximityStartDist)
            {
                _hapticPulsePhase = 0f;
                CrimsonGamepad.SetContinuousHaptics(0f, 0.15f);
                CrimsonGamepad.UpdateHaptics(unscaledDt);
                return;
            }

            float span = Mathf.Max(0.1f, HapticProximityStartDist - HapticProximityCloseDist);
            float norm = Mathf.Clamp01((HapticProximityStartDist - closestDist) / span);
            // Courbe progressive : legere vibration a moyenne portee qui monte nettement a l'approche
            float curved = Mathf.Pow(norm, 1.55f);

            float baseIntensity = Mathf.Lerp(HapticProximityMinIntensity, HapticProximityMaxIntensity, curved);

            // Leger renfort si plusieurs ennemis encerclent ou si une attaque est imminente
            float packBonus = closeEnemyCount > 1
                ? Mathf.Min(HapticProximityPackBonusMax, (closeEnemyCount - 1) * 0.035f) * norm
                : 0f;
            float attackBonus = imminentAttack ? HapticProximityTelegraphBonus * Mathf.Lerp(0.4f, 1f, norm) : 0f;

            // Modulation organique en battement de coeur (plus rapide quand l'ennemi se rapproche)
            float pulseHz = Mathf.Lerp(1.6f, 4.2f, norm);
            _hapticPulsePhase = (_hapticPulsePhase + unscaledDt * pulseHz) % 1f;
            float heartbeatMod = 0.80f + 0.20f * Mathf.Sin(_hapticPulsePhase * Mathf.PI * 2f);

            float finalIntensity = Mathf.Clamp((baseIntensity + packBonus + attackBonus) * heartbeatMod, 0f, 0.56f);
            float sharpness = Mathf.Lerp(0.10f, 0.48f, curved) + (imminentAttack ? 0.12f : 0f);

            CrimsonGamepad.SetContinuousHaptics(finalIntensity, Mathf.Clamp01(sharpness));
            CrimsonGamepad.UpdateHaptics(unscaledDt);
        }

        private void TriggerHapticDash()
        {
            if (!_hapticsEnabled || !_usingGamepad) return;
            CrimsonGamepad.TriggerHapticPulse(0.36f, 0.65f, 0.08f);
        }

        private void TriggerHapticCharmPulse()
        {
            if (!_hapticsEnabled || !_usingGamepad) return;
            CrimsonGamepad.TriggerHapticPulse(0.24f, 0.40f, 0.07f);
        }

        private void TriggerHapticPerfectDodge()
        {
            if (!_hapticsEnabled || !_usingGamepad) return;
            CrimsonGamepad.TriggerHapticPulse(0.62f, 0.82f, 0.11f);
        }

        private void TriggerHapticSacrifice(int count)
        {
            if (!_hapticsEnabled || !_usingGamepad) return;
            float strength = Mathf.Lerp(0.38f, 0.64f, Mathf.Clamp01((count - 1) / 10f));
            CrimsonGamepad.TriggerHapticPulse(strength, 0.35f, 0.15f);
        }

        private void TriggerHapticShieldBreak()
        {
            if (!_hapticsEnabled || !_usingGamepad) return;
            CrimsonGamepad.TriggerHapticPulse(0.80f, 0.55f, 0.20f);
        }

        private void TriggerHapticDeath()
        {
            if (!_hapticsEnabled || !_usingGamepad) return;
            CrimsonGamepad.SetContinuousHaptics(0f, 0.2f);
            CrimsonGamepad.TriggerHapticPulse(0.88f, 0.28f, 0.26f);
        }

        private void TriggerHapticOptionConfirm()
        {
            if (!_hapticsEnabled) return;
            CrimsonGamepad.TriggerHapticPulse(0.34f, 0.50f, 0.09f);
        }

        private void TriggerHapticSplashBite()
        {
            if (!_hapticsEnabled || !CrimsonGamepad.HapticsSupported) return;
            if (!_usingGamepad && !CrimsonGamepad.IsConnected) return;
            CrimsonGamepad.TriggerHapticPulse(0.68f, 0.78f, 0.14f);
        }

        private void TriggerHapticVictoryQuakePulse(float intensity, float sharpness, float duration)
        {
            if (!_hapticsEnabled || !CrimsonGamepad.HapticsSupported) return;
            if (!_usingGamepad && !CrimsonGamepad.IsConnected) return;
            CrimsonGamepad.TriggerHapticPulse(Mathf.Clamp01(intensity), Mathf.Clamp01(sharpness), Mathf.Max(0.05f, duration));
        }
    }
}

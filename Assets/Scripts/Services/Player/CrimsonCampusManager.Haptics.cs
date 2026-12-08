using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // RETOUR HAPTIQUE & LUMINEUX MANETTE (XBOX / PLAYSTATION DUALSENSE)
        // =====================================================================
        private const float HapticProximityStartDist = 14.0f;
        private const float HapticProximityCloseDist = 1.6f;
        private const float HapticProximityMinIntensity = 0.045f;
        private const float HapticProximityMaxIntensity = 0.44f;
        private const float HapticProximityPackBonusMax = 0.10f;
        private const float HapticProximityTelegraphBonus = 0.08f;

        // Palette LED DualSense / DualShock 4 (gothique cramoisi -> danger -> lune -> victoire -> mort)
        private static readonly Color LedMenuColor = new Color(0.42f, 0.05f, 0.24f, 1f);
        private static readonly Color LedCalmCampusColor = new Color(0.55f, 0.06f, 0.18f, 1f);
        private static readonly Color LedDangerColor = new Color(1.00f, 0.08f, 0.12f, 1f);
        private static readonly Color LedBloodMoonA = new Color(1.00f, 0.04f, 0.28f, 1f);
        private static readonly Color LedBloodMoonB = new Color(0.82f, 0.00f, 0.48f, 1f);
        private static readonly Color LedBossDuelA = new Color(0.68f, 0.08f, 1.00f, 1f);
        private static readonly Color LedBossDuelB = new Color(0.92f, 0.10f, 0.30f, 1f);
        private static readonly Color LedVictoryGold = new Color(1.00f, 0.80f, 0.22f, 1f);
        private static readonly Color LedDeathEmber = new Color(0.32f, 0.01f, 0.03f, 1f);

        private static readonly Color LedFlashGirlPink = new Color(1.00f, 0.36f, 0.66f, 1f);
        private static readonly Color LedFlashSacrificeStart = new Color(1.00f, 0.36f, 0.16f, 1f);
        private static readonly Color LedFlashSacrificeGold = new Color(1.00f, 0.78f, 0.16f, 1f);
        private static readonly Color LedFlashSacrificeBlood = new Color(1.00f, 0.08f, 0.24f, 1f);
        private static readonly Color LedFlashSacrificeEclipse = new Color(0.76f, 0.28f, 1.00f, 1f);
        private static readonly Color LedFlashDeathPeak = new Color(1.00f, 0.00f, 0.03f, 1f);
        private static readonly Color LedFlashDeathTail = new Color(0.60f, 0.00f, 0.04f, 1f);
        private static readonly Color LedFlashDashViolet = new Color(0.62f, 0.22f, 1.00f, 1f);
        private static readonly Color LedFlashCharmRose = new Color(1.00f, 0.28f, 0.56f, 1f);
        private static readonly Color LedFlashDodgeGold = new Color(1.00f, 0.90f, 0.45f, 1f);
        private static readonly Color LedFlashShieldBreak = new Color(1.00f, 0.56f, 0.64f, 1f);

        private float _hapticPulsePhase;
        private float _lastGirlHapticTime = -10f;
        private float _lastGirlLightTime = -10f;
        private float _hapticAftershockTimer;
        private float _hapticAftershockStrength;
        private float _hapticAftershockLowFreq;

        private bool CanTriggerEventHaptic()
        {
            return _hapticsEnabled && CrimsonGamepad.HapticsSupported && (_usingGamepad || CrimsonGamepad.IsConnected);
        }

        private void UpdateGamepadHaptics(float unscaledDt)
        {
            float closestDist = float.MaxValue;
            int closeEnemyCount = 0;
            bool imminentAttack = false;
            float dangerNorm = 0f;
            float heartbeatMod = 1f;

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

            bool needProximityScan = gameplayActive && (
                (_hapticsEnabled && CrimsonGamepad.HapticsSupported && _usingGamepad)
                || CrimsonGamepad.LightSupported);

            if (needProximityScan)
            {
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

                if (closestDist < HapticProximityStartDist)
                {
                    float span = Mathf.Max(0.1f, HapticProximityStartDist - HapticProximityCloseDist);
                    dangerNorm = Mathf.Clamp01((HapticProximityStartDist - closestDist) / span);
                    float pulseHz = Mathf.Lerp(1.6f, 4.2f, dangerNorm);
                    _hapticPulsePhase = (_hapticPulsePhase + unscaledDt * pulseHz) % 1f;
                    heartbeatMod = 0.80f + 0.20f * Mathf.Sin(_hapticPulsePhase * Mathf.PI * 2f);
                }
                else
                {
                    _hapticPulsePhase = 0f;
                }
            }
            else
            {
                _hapticPulsePhase = 0f;
            }

            // Replique haptique differee (paliers de sacrifice 20+ et 30+)
            if (_hapticAftershockTimer > 0f)
            {
                _hapticAftershockTimer -= unscaledDt;
                if (_hapticAftershockTimer <= 0f)
                {
                    _hapticAftershockTimer = 0f;
                    float afterStrength = _hapticAftershockStrength;
                    float afterLowFreq = _hapticAftershockLowFreq;
                    _hapticAftershockStrength = 0f;
                    _hapticAftershockLowFreq = 0f;

                    if (afterStrength > 0f && CanTriggerEventHaptic())
                    {
                        float afterDuration = afterStrength >= 0.65f ? 0.34f : 0.24f;
                        CrimsonGamepad.TriggerHapticPulse(afterStrength, afterLowFreq, afterDuration, true);
                    }
                }
            }

            // 1. Mise a jour du retour haptique (vibrations)
            if (!_hapticsEnabled || !CrimsonGamepad.HapticsSupported || (!_usingGamepad && !CrimsonGamepad.IsConnected))
            {
                CrimsonGamepad.SetContinuousHaptics(0f, 0.2f);
                CrimsonGamepad.UpdateHaptics(unscaledDt);
            }
            else if (IsVictorySequenceActive())
            {
                float quake = GetVictoryHapticSeismicIntensity();
                CrimsonGamepad.SetContinuousHaptics(quake * 0.85f, Mathf.Lerp(0.14f, 0.42f, quake));
                CrimsonGamepad.UpdateHaptics(unscaledDt);
            }
            else if (!_usingGamepad || !gameplayActive || dangerNorm <= 0f)
            {
                CrimsonGamepad.SetContinuousHaptics(0f, 0.18f);
                CrimsonGamepad.UpdateHaptics(unscaledDt);
            }
            else
            {
                // Courbe progressive : legere vibration a moyenne portee qui monte nettement a l'approche
                float curved = Mathf.Pow(dangerNorm, 1.55f);
                float baseIntensity = Mathf.Lerp(HapticProximityMinIntensity, HapticProximityMaxIntensity, curved);
                float packBonus = closeEnemyCount > 1
                    ? Mathf.Min(HapticProximityPackBonusMax, (closeEnemyCount - 1) * 0.035f) * dangerNorm
                    : 0f;
                float attackBonus = imminentAttack ? HapticProximityTelegraphBonus * Mathf.Lerp(0.4f, 1f, dangerNorm) : 0f;

                float finalIntensity = Mathf.Clamp((baseIntensity + packBonus + attackBonus) * heartbeatMod, 0f, 0.56f);
                float sharpness = Mathf.Lerp(0.10f, 0.48f, curved) + (imminentAttack ? 0.12f : 0f);

                CrimsonGamepad.SetContinuousHaptics(finalIntensity, Mathf.Clamp01(sharpness));
                CrimsonGamepad.UpdateHaptics(unscaledDt);
            }

            // 2. Mise a jour du retour lumineux DualSense / DualShock 4
            UpdateGamepadLight(unscaledDt, gameplayActive, dangerNorm, heartbeatMod, imminentAttack);
        }

        private void UpdateGamepadLight(float unscaledDt, bool gameplayActive, float dangerNorm, float heartbeatMod, bool imminentAttack)
        {
            if (!CrimsonGamepad.LightSupported)
                return;

            float t = Time.unscaledTime;
            Color ambient;

            if (_isDead)
            {
                // Rouge braise faiblissant apres le flash mortel
                float ember = 0.55f + 0.45f * (0.5f + 0.5f * Mathf.Sin(t * 2.2f));
                ambient = LedDeathEmber * ember;
                ambient.a = 1f;
            }
            else if (IsVictorySequenceActive() || _showVictoryOverlay || (_state != null && _state.eternalNightAchieved))
            {
                float shimmer = 0.5f + 0.5f * Mathf.Sin(t * 2.6f);
                ambient = Color.Lerp(LedCalmCampusColor, LedVictoryGold, 0.45f + 0.55f * shimmer);
            }
            else if (!gameplayActive)
            {
                // Respiration gothique pourpre-violette dans les menus / pause / grimoire
                float breath = 0.78f + 0.22f * Mathf.Sin(t * 1.5f);
                ambient = LedMenuColor * breath;
                ambient.a = 1f;
            }
            else if (_state != null && _state.moonTimeLeft > 0f)
            {
                // Lune de Sang : pulsation ecarlate-magenta intense
                float pulse = 0.5f + 0.5f * Mathf.Sin(t * 6.0f);
                ambient = Color.Lerp(LedBloodMoonA, LedBloodMoonB, pulse);
            }
            else if (_bossActive || IsMorganaDuelActive())
            {
                // Boss / Duel contre Morgana : lueur royale violet-cramoisi
                float pulse = 0.5f + 0.5f * Mathf.Sin(t * 4.2f);
                ambient = Color.Lerp(LedBossDuelA, LedBossDuelB, pulse);
            }
            else
            {
                // Campus calme -> passe au rouge vif battant en rythme a l'approche d'un ennemi
                float calmBreath = 0.85f + 0.15f * Mathf.Sin(t * 1.8f);
                Color baseCalm = LedCalmCampusColor * calmBreath;
                baseCalm.a = 1f;

                if (dangerNorm > 0.01f)
                {
                    float dangerBlend = Mathf.Clamp01(Mathf.Pow(dangerNorm, 1.15f) + (imminentAttack ? 0.25f : 0f));
                    Color pulsingDanger = LedDangerColor * Mathf.Lerp(0.65f, 1.0f, (heartbeatMod - 0.6f) / 0.4f);
                    pulsingDanger.a = 1f;
                    ambient = Color.Lerp(baseCalm, pulsingDanger, dangerBlend);
                }
                else
                {
                    ambient = baseCalm;
                }
            }

            CrimsonGamepad.SetLightAmbient(ambient);
            CrimsonGamepad.UpdateLight(unscaledDt);
        }

        private void TriggerHapticGirlObtained()
        {
            float now = Time.unscaledTime;
            if (CrimsonGamepad.LightSupported && now - _lastGirlLightTime >= 0.08f)
            {
                _lastGirlLightTime = now;
                // Flash rose charme vif et bref sur la barre lumineuse DualSense
                CrimsonGamepad.TriggerLightFlash(LedFlashGirlPink, 0.30f, priority: 2, holdRatio: 0.42f);
            }

            if (!CanTriggerEventHaptic()) return;
            if (now - _lastGirlHapticTime < 0.065f) return;
            _lastGirlHapticTime = now;
            // Petite mini vibration legere et nette a l'obtention d'une nouvelle fille
            CrimsonGamepad.TriggerHapticPulse(0.26f, 0.78f, 0.08f);
        }

        private void TriggerHapticDash()
        {
            if (CrimsonGamepad.LightSupported)
                CrimsonGamepad.TriggerLightFlash(LedFlashDashViolet, 0.18f, priority: 1, holdRatio: 0.35f);

            if (!CanTriggerEventHaptic()) return;
            CrimsonGamepad.TriggerHapticPulse(0.34f, 0.65f, 0.08f);
        }

        private void TriggerHapticCharmPulse()
        {
            if (CrimsonGamepad.LightSupported)
                CrimsonGamepad.TriggerLightFlash(LedFlashCharmRose, 0.22f, priority: 1, holdRatio: 0.40f);

            if (!CanTriggerEventHaptic()) return;
            CrimsonGamepad.TriggerHapticPulse(0.18f, 0.45f, 0.06f);
        }

        private void TriggerHapticPerfectDodge()
        {
            if (CrimsonGamepad.LightSupported)
                CrimsonGamepad.TriggerLightFlash(LedFlashDodgeGold, 0.26f, priority: 2, holdRatio: 0.45f);

            if (!CanTriggerEventHaptic()) return;
            CrimsonGamepad.TriggerHapticPulse(0.62f, 0.82f, 0.11f);
        }

        private void TriggerHapticSacrificeStart()
        {
            if (CrimsonGamepad.LightSupported)
                CrimsonGamepad.TriggerLightFlash(LedFlashSacrificeStart, 0.34f, priority: 2, holdRatio: 0.45f);

            if (!CanTriggerEventHaptic()) return;
            // Legere impulsion d'amorce quand le rituel commence
            CrimsonGamepad.TriggerHapticPulse(0.28f, 0.52f, 0.09f);
        }

        private void TriggerHapticSacrifice(int count)
        {
            SacrificeImpactProfile profile = SacrificeImpactCalculator.Evaluate(count, false);

            if (CrimsonGamepad.LightSupported)
            {
                // Eclat lumineux hierarchise selon le palier de sacrifice (Standard -> 10+ -> 20+ -> 30+)
                if (profile.Tier == SacrificeImpactTier.Cataclysm30)
                {
                    CrimsonGamepad.TriggerLightDualFlash(
                        LedFlashSacrificeEclipse,
                        LedFlashSacrificeBlood,
                        profile.LedDuration,
                        priority: 4,
                        holdRatio: 0.62f);
                }
                else if (profile.Tier == SacrificeImpactTier.Major20)
                {
                    CrimsonGamepad.TriggerLightDualFlash(
                        LedFlashSacrificeGold,
                        LedFlashSacrificeBlood,
                        profile.LedDuration,
                        priority: 4,
                        holdRatio: 0.56f);
                }
                else if (profile.Tier == SacrificeImpactTier.Grand10)
                {
                    CrimsonGamepad.TriggerLightDualFlash(
                        LedFlashSacrificeGold,
                        LedFlashSacrificeBlood,
                        profile.LedDuration,
                        priority: 3,
                        holdRatio: 0.52f);
                }
                else
                {
                    CrimsonGamepad.TriggerLightDualFlash(
                        LedFlashSacrificeGold,
                        LedFlashSacrificeBlood,
                        profile.LedDuration,
                        priority: 3,
                        holdRatio: 0.46f);
                }
            }

            if (!CanTriggerEventHaptic())
            {
                _hapticAftershockTimer = 0f;
                _hapticAftershockStrength = 0f;
                _hapticAftershockLowFreq = 0f;
                return;
            }

            CrimsonGamepad.TriggerHapticPulse(
                profile.HapticStrength,
                profile.HapticLowFreq,
                profile.HapticDuration,
                true);

            if (profile.HapticAftershockDelay > 0f && profile.HapticAftershockStrength > 0f)
            {
                _hapticAftershockTimer = profile.HapticAftershockDelay;
                _hapticAftershockStrength = profile.HapticAftershockStrength;
                _hapticAftershockLowFreq = Mathf.Max(0.14f, profile.HapticLowFreq - 0.06f);
            }
            else
            {
                _hapticAftershockTimer = 0f;
                _hapticAftershockStrength = 0f;
                _hapticAftershockLowFreq = 0f;
            }
        }

        private void TriggerHapticShieldBreak()
        {
            if (CrimsonGamepad.LightSupported)
                CrimsonGamepad.TriggerLightDualFlash(LedFlashShieldBreak, LedDangerColor, 0.34f, priority: 3, holdRatio: 0.40f);

            if (!CanTriggerEventHaptic()) return;
            CrimsonGamepad.TriggerHapticPulse(0.80f, 0.55f, 0.20f, true);
        }

        private void TriggerHapticDeath()
        {
            _hapticAftershockTimer = 0f;
            _hapticAftershockStrength = 0f;
            _hapticAftershockLowFreq = 0f;

            if (CrimsonGamepad.LightSupported)
            {
                // Flash rouge sang intense a pleine luminosite a la mort
                CrimsonGamepad.TriggerLightDualFlash(LedFlashDeathPeak, LedFlashDeathTail, 0.76f, priority: 5, holdRatio: 0.58f);
            }

            if (!CanTriggerEventHaptic()) return;
            CrimsonGamepad.SetContinuousHaptics(0f, 0.2f);
            // Vibration forte plein regime a la mort
            CrimsonGamepad.TriggerHapticPulse(1.0f, 0.18f, 0.56f, true);
        }

        private void TriggerHapticDeathGroundImpact()
        {
            if (CrimsonGamepad.LightSupported)
                CrimsonGamepad.TriggerLightDualFlash(LedFlashDeathPeak, LedDeathEmber, 0.40f, priority: 5, holdRatio: 0.42f);

            if (!CanTriggerEventHaptic()) return;
            // Secousse lourde secondaire a l'impact au sol
            CrimsonGamepad.TriggerHapticPulse(0.80f, 0.14f, 0.24f, true);
        }

        private void TriggerHapticOptionConfirm()
        {
            if (CrimsonGamepad.LightSupported)
                CrimsonGamepad.TriggerLightFlash(LedFlashGirlPink, 0.20f, priority: 2, holdRatio: 0.40f);

            if (!_hapticsEnabled) return;
            CrimsonGamepad.TriggerHapticPulse(0.34f, 0.50f, 0.09f, true);
        }

        private void TriggerHapticSplashBite()
        {
            if (CrimsonGamepad.LightSupported)
                CrimsonGamepad.TriggerLightFlash(LedFlashDeathPeak, 0.28f, priority: 3, holdRatio: 0.45f);

            if (!CanTriggerEventHaptic()) return;
            CrimsonGamepad.TriggerHapticPulse(0.68f, 0.78f, 0.14f);
        }

        private void TriggerHapticVictoryQuakePulse(float intensity, float sharpness, float duration)
        {
            if (CrimsonGamepad.LightSupported)
                CrimsonGamepad.TriggerLightDualFlash(LedVictoryGold, LedFlashSacrificeBlood, Mathf.Max(0.24f, duration * 1.4f), priority: 4, holdRatio: 0.45f);

            if (!CanTriggerEventHaptic()) return;
            CrimsonGamepad.TriggerHapticPulse(Mathf.Clamp01(intensity), Mathf.Clamp01(sharpness), Mathf.Max(0.05f, duration));
        }
    }
}

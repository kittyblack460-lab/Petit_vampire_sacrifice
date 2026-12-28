using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private void UpdateTimers(float dt)
        {
            if (_state.moonTimeLeft > 0f)
            {
                _state.moonTimeLeft = Mathf.Max(0f, _state.moonTimeLeft - dt);
                if (_state.moonTimeLeft <= 0f) _state.moonCharge = 0f;
            }

            if (_pulseCooldown > 0f)
                _pulseCooldown = Mathf.Max(0f, _pulseCooldown - dt);

            int maxDashCharges = GetMaxDashCharges();
            if (_dashCharges > maxDashCharges)
                _dashCharges = maxDashCharges;
            if (_dashCharges < maxDashCharges)
            {
                if (_dashCooldown <= 0f)
                    _dashCooldown = CrimsonBalance.CalcDashCooldown(_state, batDashCooldown, batDashWingsCooldown);
                _dashCooldown -= dt;
                if (_dashCooldown <= 0f)
                {
                    _dashCharges++;
                    if (_dashCharges < maxDashCharges)
                        _dashCooldown = CrimsonBalance.CalcDashCooldown(_state, batDashCooldown, batDashWingsCooldown);
                    else
                        _dashCooldown = 0f;
                }
            }
            else if (_dashCooldown > 0f)
            {
                _dashCooldown = 0f;
            }

            if (_dashInvulnTimer > 0f)
                _dashInvulnTimer = Mathf.Max(0f, _dashInvulnTimer - dt);

            if (_pulseWaveAlpha > 0f)
            {
                _pulseWaveScale += dt * 13f;
                _pulseWaveAlpha = Mathf.Max(0f, _pulseWaveAlpha - dt * 2.0f);
                _pulseWaveSr.enabled = _pulseWaveAlpha > 0.01f;
                _pulseWaveSr.transform.localScale = Vector3.one * _pulseWaveScale;
                _pulseWaveSr.color = new Color(1f, 1f, 1f, _pulseWaveAlpha);
            }

            bool atAltar = IsPlayerAtAltar();
            int totalGirls = GetTotalGirls();
            bool altarBlocked = IsAltarBlockedByVarehim() || IsAltarBlockedByMorgana();
            const float altarChargeDuration = AltarVisualService.ChargeTime;
            if (atAltar && totalGirls > 0 && !altarBlocked)
            {
                _altarTimer += dt;
                _altarChargeSr.enabled = true;
                float prog = Mathf.Clamp01(_altarTimer / altarChargeDuration);
                _altarChargeSr.transform.localScale = Vector3.one * (WorldConfig.AltarSanctuaryRadius * (0.25f + prog * 0.75f));
                if (_altarTimer >= altarChargeDuration)
                {
                    SacrificeCrowd(true);
                }
            }
            else
            {
                _altarTimer = altarBlocked ? 0f : Mathf.Max(0f, _altarTimer - dt * 2f);
                _altarChargeSr.enabled = _altarTimer > 0.02f;
                if (_altarChargeSr.enabled)
                {
                    float prog = Mathf.Clamp01(_altarTimer / altarChargeDuration);
                    _altarChargeSr.transform.localScale = Vector3.one * (WorldConfig.AltarSanctuaryRadius * (0.25f + prog * 0.75f));
                }
            }

            if (_altarRepelFxCooldown > 0f)
                _altarRepelFxCooldown = Mathf.Max(0f, _altarRepelFxCooldown - dt);
            TickGodModeTimers(dt);

            _altarRingSr.transform.Rotate(0f, 0f, dt * 14f);
            AltarVisualService.TickSanctuaryAura(
                _altarSanctuarySr,
                IsAltarSanctuaryActive(),
                atAltar,
                _enemies.Count > 0,
                ref _altarSanctuaryPulse,
                dt);
            UpdateAltarAscensionVisual(false);
            UpdateAltarDesign();
            float altarCharge01 = Mathf.Clamp01(_altarTimer / altarChargeDuration);
            _altarGroundMemory?.Tick(dt, altarCharge01);
            if (_altarEvolution != null && _state != null)
            {
                float goalProg = CrimsonBalance.CalcBloodGoalProgress01(_state.runBlood);
                if (_altarEvolution.Tick(dt, goalProg, IsMorganaDuelActive(), _fx, out int newAltarTier))
                {
                    _audio?.Play("altar_tier_up");
                    string toast = AltarEvolutionService.GetTierLocalizedToast(newAltarTier);
                    if (!string.IsNullOrEmpty(toast)) ShowToast(toast);
                }
            }
            UpdatePassiveBloodTithe(dt);
        }

        private void UpdateAltarAscensionVisual(bool force)
        {
            if (_altarRingSr == null || _state == null) return;
            bool canAscend = CrimsonBalance.CalcRunPrestigePoints(_state, true, false) >= 1 && !IsAscensionBlockedByVarehim();
            if (!force && canAscend == _altarShowingAscension) return;
            _altarShowingAscension = canAscend;
            _altarRingSr.sprite = canAscend
                ? PixelSpriteFactory.GetAltarAscensionSprite()
                : PixelSpriteFactory.GetAltarSprite();
        }

        private void UpdatePassiveBloodTithe(float dt)
        {
            double perSec = CrimsonBalance.CalcPassiveBloodPerSec(_state, GetBloodMultiplier());
            if (perSec <= 0.0)
            {
                _passiveBloodAccum = 0.0;
                _passiveBloodTickTimer = 0f;
                return;
            }

            _passiveBloodAccum += perSec * dt;
            _passiveBloodTickTimer += dt;
            if (_passiveBloodTickTimer >= 0.5f)
            {
                _passiveBloodTickTimer -= 0.5f;
                if (_passiveBloodAccum > 0.0)
                {
                    double gain = _passiveBloodAccum;
                    _passiveBloodAccum = 0.0;
                    _state.blood += gain;
                    _state.runBlood += gain;
                    _state.lifetimeBlood += gain;
                    if (_state.runBlood > _state.bestRunBlood)
                        _state.bestRunBlood = _state.runBlood;

                    if (_followers.Count > 0)
                    {
                        GirlEntity src = _followers[UnityEngine.Random.Range(0, _followers.Count)];
                        SpawnParticle(
                            src.Pos + Vector2.up * 0.7f,
                            Vector2.zero,
                            0.55f,
                            GameCatalog.Hex("#e11d48"),
                            ParticleKind.BloodOrb,
                            0.75f);
                    }
                }
            }
        }
    }
}

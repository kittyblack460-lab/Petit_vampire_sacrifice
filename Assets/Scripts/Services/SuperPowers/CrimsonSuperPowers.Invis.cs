using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // SUPER POUVOIR 1 : INVISIBILITE (VOILE ETHERE)
        // =====================================================================
        private float _invisTimeLeft;
        private float _invisWispAccum;
        private float _invisRippleAccum;
        private bool _invisWhispered;
        private bool _invisWarned;

        private bool IsPlayerInvisible()
        {
            return _invisTimeLeft > 0f && !_isDead;
        }

        private bool IsInvisWarningPhase()
        {
            return IsPlayerInvisible() && _invisTimeLeft <= 1.0f;
        }

        private void ApplyInvisAuraVisual(SpriteRenderer auraSr)
        {
            if (auraSr == null) return;
            float etherShimmer = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.6f);
            auraSr.color = new Color(0.74f, 0.95f, 0.94f, 0.07f + 0.04f * etherShimmer);
        }

        private void TriggerSuperInvisibility()
        {
            if (_state == null || _isDead || IsPlayerClimbingOrDropping()) return;
            if (!IsSuperPowerOwned("super_invis")) return;
            if (IsAnySuperPowerActive()) return;
            if (_superPowerCooldownLeft > 0f)
            {
                ShowSuperCooldownToast("Invisibilite", "Invisibility", "Invisibilidad", _superPowerCooldownLeft);
                return;
            }

            _invisTimeLeft = GetSuperPowerMaxDuration("super_invis");
            _superPowerCooldownLeft = GetSuperPowerMaxCooldown("super_invis");
            NotifyContextTipSuperPowerUsed();
            _invisWispAccum = 0f;
            _invisRippleAccum = 0f;
            _invisWhispered = false;
            _invisWarned = false;

            BeginInvisVeil();

            int confusionCount = 0;
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e == null || e.Kind == EnemyKind.Varehim) continue;
                e.TelegraphTimer = 0f;
                e.LungeActive = 0f;
                if (e.TelegraphSr != null) e.TelegraphSr.enabled = false;
                if (confusionCount < 6 && Vector2.Distance(_playerPos, e.Pos) <= 14f)
                {
                    SpawnInvisMark(e, confusionCount);
                    confusionCount++;
                }
            }
            NotifyVarehimImmuneToSuperPower();

            _audio?.Play("invis_enter");
            _audio?.SetSuperPowerAudioState(true, false, false);
            Color moonPearl = GameCatalog.Hex("#e2e8f0");
            SpawnFloatLabel(
                _playerPos + Vector2.up * 1.9f,
                CrimsonLoc.Pick("VOILE ETHERE ! (5.5s)", "ETHEREAL VEIL! (5.5s)", "VELO ETEREO! (5.5s)"),
                moonPearl);
            ShowToast(CrimsonLoc.Pick(
                "Invisibilite activee : les ennemis et projecteurs perdent ta trace (5.5s) !",
                "Invisibility active: enemies & spotlights lose your trail (5.5s)!",
                "Invisibilidad activa: enemigos y focos pierden tu rastro (5.5s)!"));
            RefreshPlayerSprite();
        }

        private void ResetSuperInvisState()
        {
            _invisTimeLeft = 0f;
            _invisWispAccum = 0f;
            _invisRippleAccum = 0f;
            _invisWhispered = false;
            _invisWarned = false;
            HideInvisVeil();
            ApplyPlayerInvisMaterial(false);
        }

        private void UpdateSuperInvis(float dt)
        {
            if (_invisTimeLeft <= 0f) return;
            _invisTimeLeft = Mathf.Max(0f, _invisTimeLeft - dt);
            _hunterHeat = Mathf.Max(0f, _hunterHeat - 28f * dt);

            if (_invisTimeLeft > 0f)
            {
                StepInvisVeil(dt);
                bool moving = _playerMoving || _dashTimer > 0f;
                float wispInterval = moving ? 0.30f : 0.85f;
                _invisWispAccum += dt;
                if (_invisWispAccum >= wispInterval)
                {
                    _invisWispAccum = 0f;
                    SpawnInvisTrailPuff(moving);
                }

                // L'air ondule la ou il vient de passer ; aucune silhouette ne reste derriere lui
                if (moving)
                {
                    _invisRippleAccum += dt;
                    if (_invisRippleAccum >= (_dashTimer > 0f ? 0.035f : 0.15f))
                    {
                        _invisRippleAccum = 0f;
                        SpawnInvisRipple(GetInvisFeet() + Vector2.up * 0.62f, _dashTimer > 0f ? 1f : 0.85f, 0.48f);
                    }
                }
                else
                {
                    _invisRippleAccum = 0f;
                }

                if (!_invisWhispered && _invisTimeLeft <= 3.2f)
                {
                    _invisWhispered = true;
                    _audio?.Play("invis_whisper");
                }
                if (!_invisWarned && _invisTimeLeft <= 1.0f)
                {
                    _invisWarned = true;
                    _audio?.Play("invis_whisper");
                    WarnInvisVeil();
                }
            }
            else
            {
                _audio?.Play("invis_exit");
                ApplyPlayerInvisMaterial(false);
                RefreshPlayerSprite();
            }
        }

        private void EnsureInvisWorldVeils() { }
        private void HideInvisWorldVeils() { }
        private void UpdateInvisWorldVeils(bool invisOn, Vector3 camPos, float camW, float camH, float t) { }
    }
}

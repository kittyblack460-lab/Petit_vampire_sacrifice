using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // SUPER POUVOIR 1 : INVISIBILITE (VOILE ETHERE)
        // =====================================================================
        private static readonly Color InvisWispTint = new Color(0.74f, 0.96f, 0.94f, 0.50f);
        private static readonly Color InvisTrailStartTint = new Color(0.78f, 0.96f, 0.95f, 0.30f);
        private static readonly Color InvisTrailEndTint = new Color(0.60f, 0.96f, 0.89f, 0f);

        private float _invisTimeLeft;
        private float _invisWispAccum;
        private float _invisAfterimageAccum;
        private bool _invisWhispered;
        private bool _invisWarned;
        private bool _invisConvergeSecond;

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
            _invisAfterimageAccum = 0f;
            _invisWhispered = false;
            _invisWarned = false;
            _invisConvergeSecond = false;

            if (_playerSr != null && _playerSr.sprite != null && _playerGo != null)
                _fx?.SpawnInvisDecoyFade(_playerSr.sprite, _playerGo.transform.position, _playerSr.flipX);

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
                    _fx?.SpawnConfusionCue(e.Pos + Vector2.up * 1.45f);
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
            _invisAfterimageAccum = 0f;
            _invisWhispered = false;
            _invisWarned = false;
            _invisConvergeSecond = false;
            ApplyPlayerInvisMaterial(false);
        }

        private void UpdateSuperInvis(float dt)
        {
            if (_invisTimeLeft <= 0f) return;
            _invisTimeLeft = Mathf.Max(0f, _invisTimeLeft - dt);
            _hunterHeat = Mathf.Max(0f, _hunterHeat - 28f * dt);

            if (_invisTimeLeft > 0f)
            {
                bool moving = _playerMoving || _dashTimer > 0f;
                float wispInterval = moving ? 0.24f : 0.45f;
                _invisWispAccum += dt;
                if (_invisWispAccum >= wispInterval)
                {
                    _invisWispAccum = 0f;
                    Vector2 wispPos = _playerPos + new Vector2(
                        Random.Range(-0.22f, 0.22f),
                        Random.Range(0.05f, 0.30f));
                    _fx?.SpawnInvisMistWisp(wispPos, InvisWispTint);
                }

                if (moving)
                {
                    _invisAfterimageAccum += dt;
                    if (_invisAfterimageAccum >= 0.14f)
                    {
                        _invisAfterimageAccum = 0f;
                        if (_playerSr != null && _playerSr.sprite != null && _playerGo != null)
                        {
                            _fx?.SpawnAfterimage(
                                _playerSr.sprite,
                                _playerGo.transform.position,
                                _playerSr.flipX,
                                InvisTrailStartTint,
                                0.28f,
                                _playerSr.sortingOrder - 1,
                                _playerGo.transform.localScale,
                                _playerGo.transform.localEulerAngles.z,
                                InvisTrailEndTint);
                        }
                    }
                }
                else
                {
                    _invisAfterimageAccum = 0f;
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
                    _fx?.SpawnInvisRematerializeConverge(_playerPos + Vector2.up * 0.45f);
                }
                if (!_invisConvergeSecond && _invisTimeLeft <= 0.55f)
                {
                    _invisConvergeSecond = true;
                    _fx?.SpawnInvisRematerializeConverge(_playerPos + Vector2.up * 0.45f);
                }
            }
            else
            {
                _audio?.Play("invis_exit");
                _fx?.SpawnInvisExitBurst(_playerPos + Vector2.up * 0.45f);
                ApplyPlayerInvisMaterial(false);
                RefreshPlayerSprite();
            }
        }

        private void EnsureInvisWorldVeils() { }
        private void HideInvisWorldVeils() { }
        private void UpdateInvisWorldVeils(bool invisOn, Vector3 camPos, float camW, float camH, float t) { }
    }
}

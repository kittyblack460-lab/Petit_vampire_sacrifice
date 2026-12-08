using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        public const double CharmPulseUnlockCost = 90.0;
        public const double BatDashUnlockCost = 160.0;
        private float _dashLockToastCooldown;
        private float _pulseLockToastCooldown;

        private bool IsCharmPulseUnlocked()
        {
            if (_state == null) return false;
            return _state.upgrades != null && (_state.upgrades.Contains("charm_pulse") || _state.upgrades.Contains("fangs"));
        }

        private void BuyCharmPulseUnlock()
        {
            if (_state == null || IsCharmPulseUnlocked() || _state.blood < CharmPulseUnlockCost) return;
            _state.blood -= CharmPulseUnlockCost;
            if (!_state.upgrades.Contains("charm_pulse"))
                _state.upgrades.Add("charm_pulse");
            _slotPulseReadyFlash = 1f;
            _audio?.Play("buy");
            SpawnBurst(_playerPos + Vector2.up * 0.8f, 12, GameCatalog.Hex("#ff8095"));
            _fx?.SpawnUpgradeBurst(_playerPos + Vector2.up * 0.5f);
            SpawnFloatLabel(_playerPos + Vector2.up * 1.9f, CrimsonLoc.Pick("BAISER DE CHARME DEBLOQUE !", "CHARM KISS UNLOCKED!", "BESO DE ENCANTO DESBLOQUEADO!"), GameCatalog.Hex("#ff8095"));
            NotifyRankProgressChanged();
            ShowToast(CrimsonLoc.Pick(
                "Baiser de Charme acquis : onde de charme [A / ESPACE] debloquee !",
                "Charm Kiss acquired: charm wave [A / SPACE] unlocked!",
                "Beso de Encanto adquirido: onda de encanto [A / ESPACIO] desbloqueada!"));
            NotifyTutorialUpgradeBought();
            NotifyMissionEvent(MissionEventType.UpgradeBought, 1.0);
            TelemetryOnPurchase("charm_pulse", "power", CharmPulseUnlockCost, "blood", 1);
            SaveGame(false);
        }

        private bool IsDashUnlocked()
        {
            if (_state == null) return false;
            return _state.upgrades != null && (_state.upgrades.Contains("bat_dash") || _state.upgrades.Contains("wings"));
        }

        private void BuyBatDashUnlock()
        {
            if (_state == null || IsDashUnlocked() || _state.blood < BatDashUnlockCost) return;
            _state.blood -= BatDashUnlockCost;
            if (!_state.upgrades.Contains("bat_dash"))
                _state.upgrades.Add("bat_dash");
            _dashCharges = GetMaxDashCharges();
            _dashCooldown = 0f;
            _slotDashReadyFlash = 1f;
            _audio?.Play("buy");
            SpawnBurst(_playerPos + Vector2.up * 0.8f, 12, GameCatalog.Hex("#c084fc"));
            _fx?.SpawnUpgradeBurst(_playerPos + Vector2.up * 0.5f);
            SpawnFloatLabel(_playerPos + Vector2.up * 1.9f, CrimsonLoc.Pick("DASH CHAUVE-SOURIS DEBLOQUE !", "BAT DASH UNLOCKED!", "DASH MURCIELAGO DESBLOQUEADO!"), GameCatalog.Hex("#c084fc"));
            NotifyRankProgressChanged();
            ShowToast(CrimsonLoc.Pick(
                "Forme Chauve-Souris acquise : Dash debloque !",
                "Bat Form acquired: Dash unlocked!",
                "Forma Murcielago adquirida: Dash desbloqueado!"));
            NotifyTutorialDashUnlocked();
            NotifyTutorialUpgradeBought();
            NotifyMissionEvent(MissionEventType.UpgradeBought, 1.0);
            TelemetryOnPurchase("bat_dash", "power", BatDashUnlockCost, "blood", 1);
            SaveGame(false);
        }

        // =====================================================================
        // DASH CHAUVE-SOURIS (TRANSFORMATION, INVINCIBILITE & NUEE)
        // =====================================================================
        public void TriggerBatDash()
        {
            if (_dashTimer > 0f || _isDead || IsPlayerClimbingOrDropping() || IsAscensionAnimActive()) return;
            if (!IsDashUnlocked())
            {
                if (Time.unscaledTime >= _dashLockToastCooldown)
                {
                    _dashLockToastCooldown = Time.unscaledTime + 2.2f;
                    ShowToast(CrimsonLoc.Pick(
                        $"Dash verrouille : debloque Forme Chauve-Souris ({GameCatalog.FormatNumber(BatDashUnlockCost)} Sang)",
                        $"Dash locked: unlock Bat Form ({GameCatalog.FormatNumber(BatDashUnlockCost)} Blood)",
                        $"Dash bloqueado: desbloquea Forma Murcielago ({GameCatalog.FormatNumber(BatDashUnlockCost)} Sangre)"));
                }
                return;
            }
            if (_dashCharges <= 0) return;

            Vector2 dir = ReadKeyboardDirection();
            if (dir.sqrMagnitude < 0.01f && !_usingGamepad && !IsPointerOverUi())
            {
                Vector3 wp = _cam.ScreenToWorldPoint(Input.mousePosition);
                Vector2 toMouse = new Vector2(wp.x, wp.y) - _playerPos;
                if (toMouse.sqrMagnitude > 0.25f) dir = toMouse.normalized;
            }
            if (dir.sqrMagnitude < 0.01f)
            {
                dir = new Vector2(Mathf.Cos(_facingAngle), Mathf.Sin(_facingAngle));
            }

            _dashDir = dir.normalized;
            _facingAngle = Mathf.Atan2(_dashDir.y, _dashDir.x);
            // Invulnerabilite strictement limitee a la forme Chauve-Souris : aucune invulnerabilite fantome apres le dash
            float dashDur = batDashDuration + CrimsonBalance.CalcDashInvulnBonus(_state);
            _dashTimer = dashDur;
            _dashInvulnTimer = dashDur;
            _dashCharges = Math.Max(0, _dashCharges - 1);
            if (_dashCooldown <= 0f)
                _dashCooldown = CrimsonBalance.CalcDashCooldown(_state, batDashCooldown, batDashWingsCooldown);
            _dashTrailAccum = 0f;
            _dashAfterimageAccum = 0f;
            _pointerTarget = null;
            for (int i = 0; i < _enemies.Count; i++)
                _enemies[i].PerfectDodgedThisDash = false;

            _audio.Play("bat_dash");
            TriggerShake(0.12f, 0.14f);
            TriggerHapticDash();
            NotifyHudSlotTriggered(0);
            NotifyTutorialDashed();
            TelemetryOnDashUsed();
            _fx?.SpawnDashBurst(_playerPos + Vector2.up * 0.4f, _dashDir, true);

            // Nuee de mini chauves-souris au depart
            for (int i = 0; i < 6; i++)
            {
                Vector2 spread = -_dashDir * UnityEngine.Random.Range(1.2f, 3.2f) + UnityEngine.Random.insideUnitCircle * 1.8f;
                SpawnParticle(_playerPos + Vector2.up * 0.5f, spread, UnityEngine.Random.Range(0.35f, 0.65f), Color.white, ParticleKind.MiniBat, UnityEngine.Random.Range(0.7f, 1.1f));
            }
        }

        // Manette unifiee (macOS GameController.framework + repli Unity Input Manager)
        private static bool PadDown(PadButton btn)
        {
            return CrimsonGamepad.GetButtonDown(btn);
        }

        private static bool PadHeld(PadButton btn)
        {
            return CrimsonGamepad.GetButton(btn);
        }

        private Vector2 ReadKeyboardDirection()
        {
            Vector2 pad = CrimsonGamepad.MoveVector;
            if (pad.sqrMagnitude > 0.04f)
                return pad.magnitude > 1f ? pad.normalized : pad;

            float dx = 0f;
            float dy = 0f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) dx += 1f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.Q) || Input.GetKey(KeyCode.LeftArrow)) dx -= 1f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.Z) || Input.GetKey(KeyCode.UpArrow)) dy += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) dy -= 1f;
            Vector2 v = new Vector2(dx, dy);
            return v.sqrMagnitude > 0.001f ? v.normalized : Vector2.zero;
        }

        private void UpdatePlayerMovement(float dt)
        {
            if (_paused || _drawerOpen || _showConfirmModal || _showVictoryOverlay || _isDead)
            {
                _pointerTarget = null;
                _playerMoving = false;
                return;
            }
            if (IsPlayerClimbingOrDropping() || IsAscensionAnimActive())
            {
                _pointerTarget = null;
                _playerMoving = false;
                if (IsAscensionAnimActive())
                    UpdateAuraVisual(dt);
                return;
            }

            if (_dashTimer > 0f)
            {
                _dashTimer = Mathf.Max(0f, _dashTimer - dt);
                float dashSpd = GetPlayerSpeed() * batDashSpeedMult;
                float nx = _playerPos.x + _dashDir.x * dashSpd * dt;
                float ny = _playerPos.y + _dashDir.y * dashSpd * dt;

                if (!IsPointBlocked(nx, _playerPos.y, 0.45f)) _playerPos.x = nx;
                if (!IsPointBlocked(_playerPos.x, ny, 0.45f)) _playerPos.y = ny;
                ClampPlayerInsideMorganaArena();
                TryBreakMorganaAnchorsByDash(_playerPos);

                _dashTrailAccum += dt;
                if (_dashTrailAccum >= 0.035f)
                {
                    _dashTrailAccum = 0f;
                    Vector2 off = UnityEngine.Random.insideUnitCircle * 0.35f;
                    SpawnParticle(_playerPos + off + Vector2.up * 0.4f, -_dashDir * 1.4f + UnityEngine.Random.insideUnitCircle * 0.8f, 0.42f, Color.white, ParticleKind.MiniBat, 0.85f);
                }

                _playerMoving = true;
                _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
                _playerGo.transform.localScale = new Vector3(1.12f, 0.88f, 1f);
                _playerSr.sortingOrder = (IsSlowMoSuperActive() || IsFreezeSuperActive() || IsPlayerInvisible())
                    ? 5605
                    : (Mathf.RoundToInt(-_playerPos.y * 100f) + 5);
                RefreshPlayerSprite();

                _dashAfterimageAccum += dt;
                if (_dashAfterimageAccum >= 0.042f)
                {
                    _dashAfterimageAccum = 0f;
                    _fx?.SpawnAfterimage(
                        _playerSr.sprite,
                        _playerGo.transform.position,
                        _playerSr.flipX,
                        new Color(0.88f, 0.16f, 0.42f, 0.58f),
                        0.24f,
                        _playerSr.sortingOrder - 2);
                }

                // Fin du dash : petite explosion de chauves-souris & onde de sortie
                if (_dashTimer <= 0f)
                {
                    _dashInvulnTimer = 0f;
                    _fx?.SpawnDashBurst(_playerPos + Vector2.up * 0.4f, _dashDir, false);
                    for (int i = 0; i < 4; i++)
                        SpawnParticle(_playerPos + Vector2.up * 0.5f, UnityEngine.Random.insideUnitCircle * 2.2f, 0.45f, Color.white, ParticleKind.MiniBat, 0.8f);
                }

                UpdateAuraVisual(dt);
                return;
            }

            Vector2 move = ReadKeyboardDirection();

            if (Input.GetMouseButton(0) && !IsPointerOverUi())
            {
                Vector3 wp = _cam.ScreenToWorldPoint(Input.mousePosition);
                _pointerTarget = new Vector2(wp.x, wp.y);
            }
            if (move.sqrMagnitude > 0.001f)
            {
                _pointerTarget = null;
            }
            else if (_pointerTarget.HasValue)
            {
                Vector2 delta = _pointerTarget.Value - _playerPos;
                if (delta.magnitude > 0.35f)
                    move = delta / delta.magnitude;
                else if (!Input.GetMouseButton(0))
                    _pointerTarget = null;
            }

            if (move.sqrMagnitude > 0.001f)
            {
                if (move.sqrMagnitude > 1f) move.Normalize();
                float spd = GetPlayerSpeed();
                float nx = _playerPos.x + move.x * spd * dt;
                float ny = _playerPos.y + move.y * spd * dt;

                if (!IsPointBlocked(nx, _playerPos.y, 0.55f)) _playerPos.x = nx;
                if (!IsPointBlocked(_playerPos.x, ny, 0.55f)) _playerPos.y = ny;
                ClampPlayerInsideMorganaArena();

                float targetAngle = Mathf.Atan2(move.y, move.x);
                float diff = Mathf.DeltaAngle(_facingAngle * Mathf.Rad2Deg, targetAngle * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                _facingAngle += diff * Mathf.Min(1f, dt * 8.5f);

                _playerMoving = true;
                _playerWalkTimer += dt * 9.5f;
                if (Mathf.Abs(move.x) > Mathf.Abs(move.y))
                    _playerDir = move.x > 0f ? 3 : 2;
                else
                    _playerDir = move.y > 0f ? 1 : 0;

                _footstepDustTimer += dt;
                if (_footstepDustTimer >= 0.24f)
                {
                    _footstepDustTimer = 0f;
                    _fx?.SpawnFootstepDust(_playerPos + Vector2.up * 0.08f, new Color(0.68f, 0.62f, 0.78f, 0.52f));
                }

                if (_state.upgrades.Contains("cologne") && UnityEngine.Random.value < dt * 6f)
                {
                    SpawnParticle(_playerPos + UnityEngine.Random.insideUnitCircle * 0.4f, new Vector2(0f, -0.4f), 0.75f, GameCatalog.Hex("#fb7185"), ParticleKind.Heart, 0.35f);
                }
            }
            else
            {
                _playerMoving = false;
                _footstepDustTimer = 0.14f;
            }

            // Subtil rebond de marche / respiration au repos (squash-and-stretch)
            if (_playerMoving)
            {
                float hop = Mathf.Abs(Mathf.Sin(_playerWalkTimer * Mathf.PI * 0.5f)) * 0.055f;
                _playerGo.transform.localScale = new Vector3(1f - hop * 0.45f, 1f + hop, 1f);
            }
            else
            {
                float breath = Mathf.Sin(Time.time * 3.2f) * 0.02f;
                _playerGo.transform.localScale = new Vector3(1f - breath * 0.4f, 1f + breath, 1f);
            }

            float etherFloatY = IsPlayerInvisible() ? (0.14f + Mathf.Sin(Time.time * 3.8f) * 0.09f) : 0f;
            _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y + etherFloatY, 0f);
            _playerSr.sortingOrder = (IsSlowMoSuperActive() || IsFreezeSuperActive() || IsPlayerInvisible())
                ? 5600
                : Mathf.RoundToInt(-_playerPos.y * 100f);
            RefreshPlayerSprite();
            UpdateAuraVisual(dt);
        }

        private float _auraPowerVisual01 = -1f;

        private void UpdateAuraVisual(float dt)
        {
            if (_auraSr == null) return;
            bool hideAura = _isDead || IsPlayerClimbingOrDropping() || IsAscensionAnimActive();
            _auraSr.enabled = !hideAura;
            if (hideAura)
            {
                UpdateBloodShieldVisual(dt);
                return;
            }

            float targetPower01 = CrimsonBalance.CalcCharmPowerProgress01(_state);
            if (_auraPowerVisual01 < 0f || dt <= 0f)
                _auraPowerVisual01 = targetPower01;
            else
                _auraPowerVisual01 = Mathf.MoveTowards(_auraPowerVisual01, targetPower01, dt * 1.8f);

            _auraSr.sprite = VfxSpriteAtlas.GetCharmAuraSprite(_auraPowerVisual01);
            float rotSpeed = Mathf.Lerp(16f, 28f, _auraPowerVisual01);
            _auraSr.transform.Rotate(0f, 0f, dt * rotSpeed);

            float auraR = GetCharmAuraRadius();
            float pulse = Mathf.Sin(Time.time * 4f) * 0.12f;
            float r = auraR + pulse;
            Vector3 ps = _playerGo.transform.localScale;
            float invX = Mathf.Abs(ps.x) > 0.01f ? 1f / ps.x : 1f;
            float invY = Mathf.Abs(ps.y) > 0.01f ? 1f / ps.y : 1f;
            _auraSr.transform.localScale = new Vector3(r * invX, r * invY, 1f);
            if (IsPlayerInvisible())
            {
                float etherShimmer = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4.4f);
                _auraSr.color = new Color(0.76f, 0.95f, 0.96f, 0.32f + 0.14f * etherShimmer);
            }
            else if (IsSlowMoSuperActive())
            {
                _auraSr.color = new Color(1.0f, 0.86f, 0.45f, 0.85f);
            }
            else
            {
                string auraId = _state != null ? _state.wardrobeAuraColorId : null;
                if (string.IsNullOrEmpty(auraId) || auraId == WardrobeCatalog.DefaultAuraColorId)
                {
                    _auraSr.color = Color.white;
                }
                else
                {
                    WardrobeAuraColorDef auraDef = WardrobeCatalog.FindAuraColor(auraId);
                    if (auraDef != null
                        && auraDef.Id != WardrobeCatalog.DefaultAuraColorId
                        && WardrobeCatalog.IsAuraColorUnlocked(_state, auraDef))
                    {
                        Color primary = PixelDraw.Hex(auraDef.PrimaryHex);
                        Color sec = PixelDraw.Hex(auraDef.SecondaryHex);
                        float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * 2.6f);
                        Color tint = Color.Lerp(primary, sec, wave * 0.35f);
                        _auraSr.color = new Color(
                            Mathf.Lerp(1f, tint.r, 0.85f),
                            Mathf.Lerp(1f, tint.g, 0.85f),
                            Mathf.Lerp(1f, tint.b, 0.85f),
                            0.96f);
                    }
                    else
                    {
                        _auraSr.color = Color.white;
                    }
                }
            }
            UpdateBloodShieldVisual(dt);
        }

        private void UpdateBloodShieldVisual(float dt)
        {
            if (_bloodShieldSr != null)
                _bloodShieldSr.enabled = false;
        }

        private void RefreshPlayerSprite()
        {
            if (_isDead)
            {
                ApplyDeathPlayerVisuals();
                return;
            }
            if (IsAscensionAnimActive())
            {
                ApplyAscensionPlayerVisuals();
                return;
            }
            if (IsVictorySequenceActive() && ApplyVictoryCoronationPlayerVisuals())
            {
                return;
            }
            if (_dashTimer > 0f)
            {
                int batFrame = Mathf.FloorToInt(Time.time * 28f) % 4;
                _playerSr.sprite = PixelSpriteFactory.GetBatDashSprite(batFrame);
                _playerSr.flipX = _dashDir.x < -0.1f;
                _playerSr.color = IsPlayerInvisible()
                    ? GetEtherealInvisPlayerTint()
                    : Color.white;
                return;
            }

            _playerSr.flipX = false;
            bool isIdle = !_playerMoving;
            int frame = isIdle
                ? (Mathf.FloorToInt(Time.time * 2.2f) % 2)
                : (Mathf.FloorToInt(_playerWalkTimer) % 4);
            bool hasKingRegalia = _state != null && _state.vampireKingUnlocked;
            VampireAppearance appearance = WardrobeCatalog.BuildAppearance(_state);
            bool hasGoldenGothic = appearance.OutfitId == "golden_gothic";
            bool showKingCrown = hasKingRegalia && appearance.ShowCrown;
            _playerSr.sprite = PixelSpriteFactory.GetVampireSprite(
                _state.upgrades.Contains("hair"),
                _state.upgrades.Contains("eyes"),
                _state.upgrades.Contains("fangs"),
                _state.upgrades.Contains("cape"),
                _state.upgrades.Contains("rose"),
                _state.upgrades.Contains("wings"),
                _playerDir,
                frame,
                isIdle,
                showKingCrown,
                hasKingRegalia,
                hasGoldenGothic,
                appearance
            );
            // Apparition etheree clair de lune/opale en Invisibilite, ou affaibli apres fuite dans un arbre
            if (IsPlayerInvisible())
                _playerSr.color = GetEtherealInvisPlayerTint();
            else if (IsPlayerTreeWeakened())
            {
                float w = GetTreeWeaknessLevel();
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 7.5f);
                _playerSr.color = Color.Lerp(Color.white, new Color(0.82f, 0.64f, 0.76f, 0.92f), Mathf.Clamp01(0.35f + w * 0.45f) * (0.7f + 0.3f * pulse));
            }
            else
                _playerSr.color = Color.white;
        }

        private Color GetEtherealInvisPlayerTint()
        {
            float t = Time.unscaledTime;
            float shimmer = 0.5f + 0.5f * Mathf.Sin(t * 3.4f);
            float breath = 0.5f + 0.5f * Mathf.Sin(t * 5.2f);
            Color moonSilver = new Color(0.89f, 0.94f, 0.99f, 1f);
            Color opalTeal = new Color(0.60f, 0.96f, 0.89f, 1f);
            Color c = Color.Lerp(opalTeal, moonSilver, shimmer);

            if (IsInvisWarningPhase())
            {
                float warnProgress = 1f - Mathf.Clamp01(_invisTimeLeft / 1.4f);
                float fastFlicker = 0.5f + 0.5f * Mathf.Sin(t * (16f + warnProgress * 14f));
                c = Color.Lerp(c, new Color(0.97f, 0.99f, 1f, 1f), 0.25f + 0.45f * fastFlicker * (0.5f + 0.5f * warnProgress));
                float baseAlpha = Mathf.Lerp(0.38f, 0.85f, fastFlicker);
                c.a = Mathf.Lerp(baseAlpha, 1.0f, warnProgress * 0.65f);
                return c;
            }

            c.a = 0.28f + 0.16f * breath;
            return c;
        }
    }
}

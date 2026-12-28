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
        private float _dashTotalDuration = 0.28f;
        private float _dashLandingTimer;
        private float _dashArcOffsetY;
        private const float DashLandingDuration = 0.11f;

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

        private bool CanTriggerGameplayAction()
        {
            return !_isQuitting
                && !_isDead
                && !_paused
                && !_drawerOpen
                && !_showConfirmModal
                && !_showMapSelectorModal
                && !_showWardrobeModal
                && !_showVictoryOverlay
                && !IsVictorySequenceActive()
                && !IsPlayerClimbingOrDropping()
                && !IsAscensionAnimActive()
                && !IsMorganaIntroLocked()
                && !IsMorganaOpeningVisitBlocking();
        }

        // =====================================================================
        // DASH CHAUVE-SOURIS (TRANSFORMATION, INVINCIBILITE & NUEE)
        // =====================================================================
        public void TriggerBatDash()
        {
            if (_dashTimer > 0f || !CanTriggerGameplayAction()) return;
            if (!IsDashUnlocked())
            {
                if (Time.unscaledTime >= _dashLockToastCooldown)
                {
                    _dashLockToastCooldown = Time.unscaledTime + 2.2f;
                    ShowToast(CrimsonLoc.Pick6(
                        $"Dash verrouille : debloque Forme Chauve-Souris ({GameCatalog.FormatNumber(BatDashUnlockCost)} Sang)",
                        $"Dash locked: unlock Bat Form ({GameCatalog.FormatNumber(BatDashUnlockCost)} Blood)",
                        $"Dash bloqueado: desbloquea Forma Murcielago ({GameCatalog.FormatNumber(BatDashUnlockCost)} Sangre)",
                        $"Dash gesperrt: Schalte die Fledermausform frei ({GameCatalog.FormatNumber(BatDashUnlockCost)} Blut)",
                        $"Scatto bloccato: sblocca la Forma Pipistrello ({GameCatalog.FormatNumber(BatDashUnlockCost)} Sangue)",
                        $"Dash bloqueado: desbloqueie a Forma Morcego ({GameCatalog.FormatNumber(BatDashUnlockCost)} Sangue)"));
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

            // Silhouette vampire remanente juste avant la metamorphose en chauve-souris
            if (_playerSr != null && _playerSr.sprite != null)
            {
                Vector3 ghostPos = _playerGo != null
                    ? _playerGo.transform.position
                    : new Vector3(_playerPos.x, _playerPos.y, 0f);
                Vector3 ghostScale = _playerGo != null ? _playerGo.transform.localScale : Vector3.one;
                _fx?.SpawnAfterimage(
                    _playerSr.sprite,
                    ghostPos,
                    _playerSr.flipX,
                    new Color(0.68f, 0.28f, 0.96f, 0.66f),
                    0.22f,
                    _playerSr.sortingOrder - 1,
                    ghostScale,
                    0f);
            }

            _dashDir = dir.normalized;
            _facingAngle = Mathf.Atan2(_dashDir.y, _dashDir.x);
            // Invulnerabilite strictement limitee a la forme Chauve-Souris : aucune invulnerabilite fantome apres le dash
            float dashDur = batDashDuration + CrimsonBalance.CalcDashInvulnBonus(_state);
            _dashTotalDuration = Mathf.Max(0.05f, dashDur);
            _dashTimer = dashDur;
            _dashInvulnTimer = dashDur;
            _dashLandingTimer = 0f;
            _dashArcOffsetY = 0f;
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
            if (!IsMorganaDuelActive())
                _fx?.SpawnDashBurst(_playerPos + Vector2.up * 0.4f, _dashDir, true);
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
            // Utilise LeftStick en gameplay pour que D-Pad Gauche/Droite change de Super Pouvoir sans deplacer le joueur
            Vector2 pad = CrimsonGamepad.LeftStick;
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
            if (_paused || _drawerOpen || _showConfirmModal || _showMapSelectorModal || _showWardrobeModal || _showVictoryOverlay || _isDead)
            {
                _pointerTarget = null;
                _playerMoving = false;
                return;
            }
            if (IsMorganaIntroLocked() || IsMorganaOpeningVisitBlocking())
            {
                _pointerTarget = null;
                _playerMoving = false;
                _dashTimer = 0f;
                _dashInvulnTimer = 0f;
                float introBreath = Mathf.Sin(Time.unscaledTime * 3.2f) * 0.02f;
                if (_playerGo != null)
                {
                    _playerGo.transform.localScale = new Vector3(1f - introBreath * 0.4f, 1f + introBreath, 1f);
                    _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
                }
                _playerDir = 1;
                _facingAngle = Mathf.PI * 0.5f;
                RefreshPlayerSprite();
                UpdateAuraVisual(dt);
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
                float totalDur = Mathf.Max(0.05f, _dashTotalDuration);
                float prevElapsed = Mathf.Clamp(totalDur - _dashTimer, 0f, totalDur);
                _dashTimer = Mathf.Max(0f, _dashTimer - dt);
                float elapsed = Mathf.Clamp(totalDur - _dashTimer, 0f, totalDur);
                float prog = elapsed / totalDur;
                float midProg = Mathf.Clamp01((prevElapsed + elapsed) * 0.5f / totalDur);

                // Courbe de vitesse organique (vif au depart, freinage doux a la sortie) — distance totale strictement conservee
                float speedCurve = 1f + 0.18f * Mathf.Cos(midProg * Mathf.PI);
                float dashSpd = GetPlayerSpeed() * batDashSpeedMult * speedCurve;
                float nx = _playerPos.x + _dashDir.x * dashSpd * dt;
                float ny = _playerPos.y + _dashDir.y * dashSpd * dt;

                if (!IsPointBlocked(nx, _playerPos.y, 0.45f)) _playerPos.x = nx;
                if (!IsPointBlocked(_playerPos.x, ny, 0.45f)) _playerPos.y = ny;
                ClampPlayerInsideMorganaArena();
                TryBreakMorganaAnchorsByDash(_playerPos);

                _dashTrailAccum += dt;
                if (_dashTrailAccum >= 0.055f)
                {
                    _dashTrailAccum = 0f;
                    Vector2 off = UnityEngine.Random.insideUnitCircle * 0.32f;
                    SpawnParticle(_playerPos + off + Vector2.up * (0.4f + _dashArcOffsetY), -_dashDir * 1.4f + UnityEngine.Random.insideUnitCircle * 0.75f, 0.40f, Color.white, ParticleKind.MiniBat, 0.82f);
                }

                // Envol en cloche + inclinaison directionnelle douce + squash/stretch vivant
                _dashArcOffsetY = Mathf.Sin(prog * Mathf.PI) * 0.22f;
                float dashEtherY = IsPlayerInvisible() ? (0.14f + Mathf.Sin(Time.time * 3.8f) * 0.09f) : 0f;
                float rawTilt = -_dashDir.x * 13f + (_dashDir.x >= 0f ? _dashDir.y : -_dashDir.y) * 5.5f;
                float bankEnv = Mathf.Sin(Mathf.Pow(prog, 0.72f) * Mathf.PI);
                float tiltDeg = rawTilt * bankEnv;

                float wingPulse = Mathf.Sin(elapsed * 21f * Mathf.PI * 0.5f) * 0.035f;
                float stretchEnv = Mathf.Sin(prog * Mathf.PI);
                float dsx, dsy;
                if (prog < 0.22f)
                {
                    float u = prog / 0.22f;
                    float ease = 1f - (1f - u) * (1f - u);
                    dsx = Mathf.Lerp(1.20f, 1.12f, ease);
                    dsy = Mathf.Lerp(0.82f, 0.90f, ease);
                }
                else
                {
                    dsx = Mathf.Lerp(1.02f, 1.12f, stretchEnv) + wingPulse;
                    dsy = Mathf.Lerp(0.98f, 0.90f, stretchEnv) - wingPulse * 0.8f;
                }
                Vector3 dashScale = new Vector3(dsx, dsy, 1f);

                _playerMoving = true;
                _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y + _dashArcOffsetY + dashEtherY, 0f);
                _playerGo.transform.localRotation = Quaternion.Euler(0f, 0f, tiltDeg);
                _playerGo.transform.localScale = dashScale;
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
                        _playerSr.sortingOrder - 2,
                        dashScale,
                        tiltDeg);
                }

                // Fin du dash : onde de sortie & amorce du rebond d'atterrissage
                if (_dashTimer <= 0f)
                {
                    _dashInvulnTimer = 0f;
                    _dashArcOffsetY = 0f;
                    _dashLandingTimer = DashLandingDuration;
                    _playerGo.transform.localRotation = Quaternion.identity;
                    if (!IsMorganaDuelActive())
                        _fx?.SpawnDashBurst(_playerPos + Vector2.up * 0.4f, _dashDir, false);
                }

                UpdateAuraVisual(dt);
                return;
            }

            Vector2 move = ReadKeyboardDirection();

            if (_blockWorldMouseUntilRelease)
            {
                if (!Input.GetMouseButton(0))
                    _blockWorldMouseUntilRelease = false;
            }
            if (!_blockWorldMouseUntilRelease && Input.GetMouseButton(0) && !IsPointerOverUi())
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
            _dashArcOffsetY = 0f;
            _playerGo.transform.localRotation = Quaternion.identity;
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

            if (_dashLandingTimer > 0f)
            {
                _dashLandingTimer = Mathf.Max(0f, _dashLandingTimer - dt);
                float lt = 1f - (_dashLandingTimer / DashLandingDuration);
                float settle = Mathf.Sin(lt * Mathf.PI * 1.5f) * (1f - lt);
                Vector3 curS = _playerGo.transform.localScale;
                _playerGo.transform.localScale = new Vector3(curS.x * (1f + settle * 0.11f), curS.y * (1f - settle * 0.10f), 1f);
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
            bool hideAura = _isDead
                || IsPlayerClimbingOrDropping()
                || IsAscensionAnimActive()
                || IsVictorySequenceActive()
                || _showVictoryOverlay
                || IsMorganaDuelActive();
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
            if (_dashTimer > 0f && _dashArcOffsetY > 0.0001f)
            {
                Vector3 worldDown = new Vector3(0f, -_dashArcOffsetY, 0f);
                Vector3 localDown = Quaternion.Inverse(_playerGo.transform.localRotation) * worldDown;
                _auraSr.transform.localPosition = new Vector3(localDown.x * invX, localDown.y * invY, 0f);
            }
            else if (_auraSr.transform.localPosition.sqrMagnitude > 0.000001f)
            {
                _auraSr.transform.localPosition = Vector3.zero;
            }
            if (IsPlayerInvisible())
            {
                ApplyInvisAuraVisual(_auraSr);
            }
            else if (IsSlowMoSuperActive())
            {
                ApplySlowMoAuraVisual(_auraSr);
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
            if (_dashTimer > 0f)
            {
                float dashProg = 1f - Mathf.Clamp01(_dashTimer / Mathf.Max(0.05f, _dashTotalDuration));
                float dimEnv = Mathf.Sin(dashProg * Mathf.PI);
                Color ac = _auraSr.color;
                ac.a *= Mathf.Lerp(1f, 0.55f, dimEnv);
                _auraSr.color = ac;
            }
            if (IsMorganaDuelActive())
            {
                // Keep the Morgana boss arena calm and eye-friendly: soften the player's charm aura ring
                Color dc = _auraSr.color;
                dc.r = Mathf.Lerp(dc.r, 0.85f, 0.45f);
                dc.g = Mathf.Lerp(dc.g, 0.18f, 0.45f);
                dc.b = Mathf.Lerp(dc.b, 0.30f, 0.45f);
                dc.a *= 0.16f;
                _auraSr.color = dc;
            }
            UpdateBloodShieldVisual(dt);
        }

        private void UpdateBloodShieldVisual(float dt)
        {
            if (_bloodShieldSr != null)
                _bloodShieldSr.enabled = false;
        }

        private Material _playerDefaultMaterial;

        private void ApplyPlayerInvisMaterial(bool invisible)
        {
            if (_playerSr == null) return;
            if (_playerDefaultMaterial == null)
            {
                Material cur = _playerSr.sharedMaterial;
                if (cur != null && cur != CrimsonHdrMaterials.SubtleRim)
                    _playerDefaultMaterial = cur;
            }

            if (invisible)
            {
                CrimsonHdrMaterials.ApplySubtleRim(_playerSr);
            }
            else if (_playerDefaultMaterial != null && _playerSr.sharedMaterial != _playerDefaultMaterial)
            {
                _playerSr.sharedMaterial = _playerDefaultMaterial;
            }
        }

        private void RefreshPlayerSprite()
        {
            if (_isDead)
            {
                ApplyPlayerInvisMaterial(false);
                ApplyDeathPlayerVisuals();
                return;
            }
            if (IsAscensionAnimActive())
            {
                ApplyPlayerInvisMaterial(false);
                ApplyAscensionPlayerVisuals();
                return;
            }
            if (IsVictorySequenceActive())
            {
                ApplyPlayerInvisMaterial(false);
                if (ApplyVictoryCoronationPlayerVisuals())
                    return;
            }
            if (_playerSr == null) return;

            bool invisible = IsPlayerInvisible();
            ApplyPlayerInvisMaterial(invisible);

            if (_dashTimer > 0f)
            {
                float dashElapsed = Mathf.Max(0f, _dashTotalDuration - _dashTimer);
                int batFrame = Mathf.FloorToInt(dashElapsed * 21f) % 4;
                _playerSr.sprite = PixelSpriteFactory.GetBatDashSprite(batFrame);
                _playerSr.flipX = _dashDir.x < -0.1f;
                _playerSr.color = invisible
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
            if (!TryApplyPlayerDesign(isIdle))
            {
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
            }
            // Apparition etheree clair de lune/opale en Invisibilite, ou affaibli apres fuite dans un arbre
            if (invisible)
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
            float shimmer = 0.5f + 0.5f * Mathf.Sin(t * 2.4f);
            float breath = 0.5f + 0.5f * Mathf.Sin(t * 2.1f);
            Color moonSilver = new Color(0.89f, 0.94f, 0.99f, 1f);
            Color opalTeal = new Color(0.66f, 0.96f, 0.91f, 1f);
            Color c = Color.Lerp(opalTeal, moonSilver, 0.35f + 0.50f * shimmer);

            if (IsInvisWarningPhase())
            {
                float warnProgress = 1f - Mathf.Clamp01(_invisTimeLeft / 1.0f);
                // 2-3 battements doux et nets (~2.5 Hz) remontant l'opacite de 0.36 -> 0.78 -> 1.0
                float beatWave = 0.5f - 0.5f * Mathf.Cos(warnProgress * Mathf.PI * 5f);
                float risingFloor = Mathf.Lerp(0.36f, 0.78f, warnProgress * warnProgress);
                float beatPeak = Mathf.Lerp(0.64f, 1.0f, warnProgress);
                float alpha = Mathf.Lerp(risingFloor, beatPeak, beatWave);
                c = Color.Lerp(c, new Color(0.97f, 0.99f, 1f, 1f), Mathf.Clamp01(0.20f + 0.55f * warnProgress + 0.20f * beatWave));
                c.a = Mathf.Clamp01(alpha);
                return c;
            }

            c.a = 0.34f + 0.08f * breath;
            return c;
        }
    }
}

using System;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // DUEL FINAL DE RITUEL CONTRE MORGANA (A 100% / 10T SANG)
        // - Carte Principale : 6 Sceaux (3 Phases strictes, ~1 min) -> Roi Vampire
        // - Cartes New Game+ : 12 Sceaux (3 Phases strictes, ~2 min) -> Victoire Extra
        // - Etats : DuelIntro (10.0s) -> DuelActive -> PhaseTransition (2.2s/2.5s) -> DuelDefeat (2.8s)
        // =====================================================================
        private void TryStartMorganaFinalDuel()
        {
            if (_state == null || _isDead || _state.eternalNightAchieved || IsVictorySequenceActive()) return;
            if (IsMorganaDuelActive()) return;

            _state.morganaFinalDuelPending = true;
            _drawerOpen = false;
            _showConfirmModal = false;
            _showMapSelectorModal = false;
            _showWardrobeModal = false;
            _pointerTarget = null;
            _altarTimer = 0f;
            if (_altarChargeSr != null) _altarChargeSr.enabled = false;

            // Parametrage dynamique Normal vs New Game+
            _morganaIsNgPlusDuel = IsNgPlusMapActive();
            _morganaThemeScenario = GetActiveNgPlusScenario();
            _morganaShieldMaxSeals = _morganaIsNgPlusDuel ? MorganaDefaultNgPlusSeals : MorganaDefaultNormalSeals;
            _morganaShieldSeals = _morganaShieldMaxSeals;
            _morganaPrevSealsForGhost = _morganaShieldMaxSeals;
            _morganaSealDamageGhostTimer = 0f;
            _morganaLastBrokenSealIndex = -1;
            _morganaDuelPhase = 1;
            _morganaTargetPhase = 1;
            _morganaTransitionDuration = MorganaPhase2TransSec;
            _morganaTransitionBurstDone = false;
            _morganaHitFlashTimer = 0f;
            _morganaStunTimer = 0f;
            _morganaCounterStacks = 0;
            _morganaFreezeElapsed = 0f;
            _morganaFreezeBroken = false;
            _morganaGodModeKnockCd = 0f;
            _morganaAltarDenyToastCd = 0f;
            _morganaOrbitAngle = Mathf.PI * 0.5f;
            _morganaLastKnownPlayerPos = _playerPos;

            ResetMorganaPatternCooldownsForPhase(1);

            // Bannit tous les ennemis/dangers & Varehim pour un duel 1v1 pur contre Morgana
            CleanupNgPlusVarehimVisuals();
            _varehimAltarLockLeft = 0f;
            BanishAllEnemiesForMorganaDuel();
            ClearMorganaDuelHazards();

            // Dissipe la meute preexistante dans l'onde d'arrivee (empeche tout burst precharge pendant l'intro)
            DispersePreExistingPackIntoArena();

            // Ramene le joueur dans l'Arene Lunaire s'il etait trop loin de l'Autel
            Vector2 relPlayer = _playerPos - WorldConfig.AltarPos;
            if (relPlayer.magnitude > MorganaArenaRadius - 2.4f)
            {
                Vector2 dir = relPlayer.sqrMagnitude > 0.01f ? relPlayer.normalized : Vector2.down;
                Vector2 pullPos = WorldConfig.AltarPos + dir * (MorganaArenaRadius - 3.5f);
                if (!IsPointBlocked(pullPos.x, pullPos.y, 0.55f))
                {
                    _playerPos = pullPos;
                    _prevPlayerPosForVel = pullPos;
                    if (_playerGo != null)
                        _playerGo.transform.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
                }
            }

            _morganaMode = MorganaMode.DuelIntro;
            _morganaModeElapsed = 0f;
            _morganaCastPoseTimer = 0f;

            SpawnMorganaArenaVisuals();
            Vector2 startSpot = WorldConfig.AltarPos + new Vector2(0f, 6.2f);
            EnsureMorganaVisualsSpawned(startSpot, true);

            BeginMorganaIntroChoreography();
            SaveGame(false);
        }

        private void DispersePreExistingPackIntoArena()
        {
            if (_followers.Count <= 0) return;

            GetMorganaThemeColors(out Color primary, out _, out _);
            for (int i = _followers.Count - 1; i >= 0; i--)
            {
                GirlEntity g = _followers[i];
                if (g == null) continue;
                g.Following = false;
                g.CharmProgress = 0f;
                if (g.HeartIndicatorSr != null) g.HeartIndicatorSr.enabled = false;
                if (TryFindMorganaArenaGirlSpawnPos(out Vector2 spot))
                    g.Pos = spot;
                if (g.Go != null)
                    g.Go.transform.position = new Vector3(g.Pos.x, g.Pos.y, 0f);
                _roamingGirls.Add(g);
                SpawnBurst(g.Pos + Vector2.up * 0.5f, 3, primary);
            }
            _followers.Clear();
            if (_state != null && _state.girlCounts != null)
            {
                for (int i = 0; i < _state.girlCounts.Length; i++)
                    _state.girlCounts[i] = 0;
            }
        }

        private void ResetMorganaPatternCooldownsForPhase(int phase)
        {
            float ngSpeed = _morganaIsNgPlusDuel ? 0.86f : 1.0f;
            _morganaOrbCooldown = (phase >= 3 ? 1.50f : (phase == 2 ? 1.85f : 1.90f)) * ngSpeed;
            _morganaCurseCooldown = (phase >= 3 ? 3.20f : (phase == 2 ? 3.90f : 3.40f)) * ngSpeed;
            _morganaTeleportCooldown = (phase >= 3 ? 5.20f : (phase == 2 ? 6.00f : 6.40f)) * ngSpeed;
            _morganaTeleportTelegraphLeft = 0f;
            _morganaBeamCooldown = (phase >= 3 ? 4.40f : 4.80f) * ngSpeed;
            _morganaMirageCooldown = (phase >= 3 ? 10.5f : 11.5f) * ngSpeed;
            _morganaSoulStealCooldown = (phase >= 3 ? 7.2f : 8.5f) * ngSpeed;
            _morganaLanceStormCooldown = 3.8f * ngSpeed;
            _morganaLanceSecondWaveLeft = 0f;
            _morganaCometCooldown = 4.6f * ngSpeed;
            _morganaCometBurstRemaining = 0;
            _morganaCometBurstTimer = 0f;
            _morganaShockwaveCooldown = 6.2f * ngSpeed;
        }

        private float ComputeMorganaBossDt(float worldDt, float realDt)
        {
            // Gel Glacial : fige projectiles/sbires 5.0s, mais Morgana brise la glace a 1.8s !
            if (IsFreezeSuperActive())
            {
                if (!_morganaFreezeBroken)
                {
                    _morganaFreezeElapsed += realDt;
                    if (_morganaFreezeElapsed >= MorganaFreezeResistSec)
                    {
                        _morganaFreezeBroken = true;
                        _fx?.SpawnIceShardsBurst(_morganaPos + Vector2.up * 0.7f, 16);
                        SpawnBurst(_morganaPos + Vector2.up * 0.8f, 14, GameCatalog.Hex("#bae6fd"));
                        SpawnParticle(_morganaPos, Vector2.zero, 0.65f, GameCatalog.Hex("#38bdf8"), ParticleKind.PerfectDodgeRing, 1.85f);
                        _audio?.PlayAt("ice_shatter", _morganaPos);
                        TriggerShake(0.24f, 0.24f);
                        SpawnFloatLabel(
                            _morganaPos + Vector2.up * 2.4f,
                            CrimsonLoc.Pick("GLACE BRISEE !", "ICE SHATTERED!", "HIELO ROTO!"),
                            GameCatalog.Hex("#bae6fd"));
                        ShowMorganaDialogue(
                            CrimsonLoc.Pick(
                                "\"Du givre ? Ridicule ! Ta glace ne peut retenir la Souveraine de l'Eclipse !\"",
                                "\"Frost? Pathetic! Your ice cannot hold the Sovereign of the Eclipse!\"",
                                "\"Escarcha? Patetico! Tu hielo no puede retener a la Soberana del Eclipse!\""),
                            CrimsonLoc.Pick("RESISTANCE GLACIALE (1.8s)", "FROST RESISTANCE (1.8s)", "RESISTENCIA GLACIAL (1.8s)"),
                            3.6f,
                            true);
                    }
                    else
                    {
                        return 0f;
                    }
                }
            }
            else
            {
                _morganaFreezeElapsed = 0f;
                _morganaFreezeBroken = false;
            }

            // Temps Ralenti : Morgana tourne a 65% (35% de frein), ses projectiles restent a 50% (worldDt)
            if (IsSlowMoSuperActive())
                return realDt * 0.65f;

            return worldDt;
        }

        private void UpdateMorganaFinalDuel(float worldDt, float realDt)
        {
            if (!IsPlayerInvisible())
                _morganaLastKnownPlayerPos = _playerPos;

            UpdateMorganaArenaAndAnchors(worldDt, realDt);

            if (_morganaMode == MorganaMode.DuelIntro)
            {
                UpdateMorganaIntroChoreography(realDt);
                return;
            }

            if (_morganaMode == MorganaMode.PhaseTransition)
            {
                _morganaModeElapsed += realDt;
                _altarTimer = 0f;
                float dur = Mathf.Max(0.2f, _morganaTransitionDuration);
                float t = Mathf.Clamp01(_morganaModeElapsed / dur);
                Vector2 altarHoverPos = WorldConfig.AltarPos + new Vector2(0f, 5.6f);
                _morganaPos = Vector2.Lerp(_morganaPos, altarHoverPos, Mathf.Min(1f, realDt * 4.5f));
                float lift = Mathf.Sin(t * Mathf.PI) * 1.65f;
                _morganaCastPoseTimer = 0.25f;

                if (!_morganaTransitionBurstDone && t >= 0.45f)
                {
                    _morganaTransitionBurstDone = true;
                    _morganaDuelPhase = _morganaTargetPhase;
                    GetMorganaThemeColors(out Color primary, out Color secondary, out Color accent);
                    _audio?.Play("wolf_boss_shockwave");
                    _crimsonFlashAlpha = 0.56f;
                    TriggerShake(0.45f, 0.44f);
                    SpawnBurst(_morganaPos + Vector2.up * 1.0f, 28, _morganaDuelPhase >= 3 ? secondary : primary);
                    SpawnParticle(_morganaPos, Vector2.zero, 0.95f, accent, ParticleKind.AscensionBeam, 1.75f);
                    SpawnMorganaShockwave(_morganaPos, _morganaDuelPhase >= 3 ? 13.5f : 11.5f);
                    if (_morganaDuelPhase >= 3)
                        SpawnMorganaShockwave(WorldConfig.AltarPos, 10.5f);
                }

                UpdateMorganaDuelVisuals(realDt, 1f, lift);
                UpdateMorganaShockwaves(worldDt);

                if (_morganaModeElapsed >= dur)
                {
                    _morganaDuelPhase = _morganaTargetPhase;
                    _morganaMode = MorganaMode.DuelActive;
                    _morganaModeElapsed = 0f;
                    ResetMorganaPatternCooldownsForPhase(_morganaDuelPhase);
                    SpawnMorganaEclipseAnchorsForPhase(_morganaDuelPhase);
                    if (_morganaDuelPhase == 2)
                        SpawnMorganaMiragePair();
                    EnsureMorganaArenaCrowdPopulated();
                }
                return;
            }

            if (_morganaMode == MorganaMode.DuelDefeat)
            {
                const float defeatDur = 2.45f;
                _morganaModeElapsed += realDt;
                float elapsed = _morganaModeElapsed;
                float dtScale = elapsed < 0.28f ? 0.08f : 1.0f;

                if (elapsed < 0.28f)
                {
                    // Acte 1 (0.00s -> 0.28s) : Hit-Stop & gel d'impact avec vibration cristalline
                    float act1T = Mathf.Clamp01(elapsed / 0.28f);
                    Vector2 shatterJitter = new Vector2(
                        Mathf.Sin(elapsed * 165f),
                        Mathf.Cos(elapsed * 142f)) * (0.14f * (1f - act1T * 0.25f));
                    UpdateMorganaDuelVisuals(realDt * dtScale, 1f, 0.12f * act1T, shatterJitter);

                    if (_morganaAntagSr != null)
                    {
                        float flash = 0.5f + 0.5f * Mathf.Sin(elapsed * 72f);
                        Color hitCol = Color.Lerp(GameCatalog.Hex("#fef08a"), Color.white, flash);
                        _morganaAntagSr.color = new Color(hitCol.r, hitCol.g, hitCol.b, 1f);
                    }
                }
                else if (elapsed < 2.00f)
                {
                    // Acte 2 (0.28s -> 2.00s) : Eclatement & dissipation spiralee or-violet
                    float act2T = Mathf.Clamp01((elapsed - 0.28f) / 1.72f);
                    float lift = EaseOutCubic(act2T) * 2.95f;
                    float fade = Mathf.Lerp(1f, 0.24f, act2T * act2T);
                    Vector2 jitter = UnityEngine.Random.insideUnitCircle * (0.16f * (1f - act2T * 0.65f));
                    UpdateMorganaDuelVisuals(realDt * dtScale, fade, lift, jitter);

                    // Dissipation propre de l'Eclipse vers 0
                    float eclipseCeiling = 0.35f * (1f - act2T);
                    _morganaEclipseBlend = Mathf.Min(
                        Mathf.MoveTowards(_morganaEclipseBlend, 0f, realDt * 0.9f),
                        eclipseCeiling);

                    // Contraction & effacement du portail et de l'aura obscure
                    float collapse = Mathf.Clamp01(1f - act2T * 1.15f);
                    if (_morganaPortalGo != null && _morganaPortalSr != null)
                    {
                        _morganaPortalGo.transform.localScale *= collapse;
                        Color pc = _morganaPortalSr.color;
                        _morganaPortalSr.color = new Color(pc.r, pc.g, pc.b, pc.a * collapse);
                    }
                    if (_morganaAntagAuraGo != null && _morganaAntagAuraSr != null)
                    {
                        _morganaAntagAuraGo.transform.localScale *= collapse;
                        Color ac = _morganaAntagAuraSr.color;
                        _morganaAntagAuraSr.color = new Color(ac.r, ac.g, ac.b, ac.a * collapse);
                    }

                    // Bouffees spiralees or-violet autour de Morgana en elevation
                    if (UnityEngine.Random.value < realDt * 18f)
                    {
                        float spiralAng = elapsed * 9.5f;
                        float spiralRad = Mathf.Lerp(0.45f, 1.85f, act2T);
                        Vector2 spiralPos = _morganaPos
                            + Vector2.up * (0.75f + lift * 0.85f)
                            + new Vector2(Mathf.Cos(spiralAng) * spiralRad, Mathf.Sin(spiralAng) * spiralRad * 0.62f);
                        Color burstCol = (UnityEngine.Random.value < 0.55f)
                            ? GameCatalog.Hex("#fef08a")
                            : GameCatalog.Hex("#c084fc");
                        SpawnBurst(spiralPos, 4, burstCol);
                    }
                }
                else
                {
                    // Acte 3 (2.00s -> 2.45s) : Respiration limpide & implosion lumineuse
                    float act3T = Mathf.Clamp01((elapsed - 2.00f) / (defeatDur - 2.00f));
                    float fade = Mathf.Lerp(0.24f, 0f, act3T);
                    float lift = 2.95f + act3T * 0.55f;
                    UpdateMorganaDuelVisuals(realDt, fade, lift, Vector2.zero);

                    _morganaEclipseBlend = Mathf.MoveTowards(_morganaEclipseBlend, 0f, realDt * 1.4f);
                    if (_morganaAntagGo != null && _morganaAntagSr != null)
                    {
                        float pinch = Mathf.Max(0.05f, 1f - act3T * 0.85f);
                        _morganaAntagGo.transform.localScale *= pinch;
                        Color impCol = Color.Lerp(GameCatalog.Hex("#fef08a"), GameCatalog.Hex("#e2e8f0"), act3T);
                        _morganaAntagSr.color = new Color(impCol.r, impCol.g, impCol.b, fade);
                    }
                    if (_morganaPortalSr != null)
                        _morganaPortalSr.color = new Color(1f, 1f, 1f, 0f);
                    if (_morganaAntagAuraSr != null)
                        _morganaAntagAuraSr.color = new Color(1f, 1f, 1f, 0f);
                }

                UpdateMorganaShockwaves(realDt * dtScale);

                if (_morganaModeElapsed >= defeatDur)
                {
                    bool wasNgPlus = _morganaIsNgPlusDuel;
                    Vector2 finalePos = _morganaPos + Vector2.up * 2.4f;
                    SpawnBurst(finalePos, 36, GameCatalog.Hex("#fef08a"));
                    SpawnBurst(finalePos, 30, GameCatalog.Hex("#e2e8f0"));
                    SpawnParticle(finalePos, Vector2.zero, 1.15f, GameCatalog.Hex("#fef08a"), ParticleKind.PerfectDodgeRing, 2.8f);
                    _morganaEclipseBlend = 0f;
                    DestroyMorganaVisuals();
                    ClearMorganaDuelHazards();
                    _morganaMode = MorganaMode.Inactive;
                    if (_state != null) _state.morganaFinalDuelPending = false;
                    if (wasNgPlus)
                        TriggerExtraMapSpellBreakVictory();
                    else
                        TriggerEternalNightVictory();
                }
                return;
            }

            // DuelActive : logique combat multi-phases
            float bossDt = ComputeMorganaBossDt(worldDt, realDt);
            if (_morganaStunTimer > 0f)
                _morganaStunTimer = Mathf.Max(0f, _morganaStunTimer - realDt);

            bool canAct = bossDt > 0.00001f && _morganaStunTimer <= 0f;
            if (canAct && _morganaTeleportTelegraphLeft <= 0f)
            {
                float orbitSpeed = _morganaDuelPhase >= 3 ? 0.68f : (_morganaDuelPhase == 2 ? 0.50f : 0.38f);
                if (_morganaIsNgPlusDuel) orbitSpeed *= 1.12f;
                _morganaOrbitAngle += bossDt * orbitSpeed;

                float orbitRx = _morganaDuelPhase >= 3 ? 8.2f : 7.0f;
                float orbitRy = _morganaDuelPhase >= 3 ? 6.6f : 5.6f;
                Vector2 desired = WorldConfig.AltarPos + new Vector2(
                    Mathf.Cos(_morganaOrbitAngle) * orbitRx,
                    Mathf.Sin(_morganaOrbitAngle) * orbitRy);
                if (!IsPointBlocked(desired.x, desired.y, 0.85f))
                    _morganaPos = Vector2.Lerp(_morganaPos, desired, Mathf.Min(1f, bossDt * 4.2f));
            }

            UpdateMorganaDuelVisuals(realDt, 1f, 0f);
            UpdateMorganaDuelPatterns(canAct ? bossDt : 0f, worldDt, realDt);
            UpdateMorganaOrbs(worldDt);
            UpdateMorganaCurseCircles(worldDt);
            UpdateMorganaEclipseBeams(worldDt, canAct ? bossDt : 0f);
            UpdateMorganaMirages(canAct ? bossDt : 0f, worldDt);
            UpdateMorganaShockwaves(worldDt);

            EnsureMorganaArenaCrowdPopulated();
        }

        private void EnsureMorganaArenaCrowdPopulated()
        {
            int targetCrowd = Mathf.Max(14, GetMorganaMinRitualFollowers() + 6);
            int curTotal = _roamingGirls.Count + _followers.Count;
            if (curTotal < targetCrowd)
                SpawnRoamingGirl();
        }

        private void UpdateMorganaDuelVisuals(float dt, float alpha, float extraLift, Vector2 extraOffset = default)
        {
            float hover = Mathf.Sin(_morganaAnimT * 3.8f) * 0.20f + extraLift;
            Vector2 drawPos = _morganaPos + extraOffset;
            GetMorganaThemeColors(out Color primary, out Color secondary, out Color accent);
            bool frozenNow = IsFreezeSuperActive() && !_morganaFreezeBroken;

            if (_morganaAntagGo != null && _morganaAntagSr != null)
            {
                _morganaAntagGo.transform.position = new Vector3(drawPos.x, drawPos.y + hover, 0f);
                float baseScale = _morganaDuelPhase >= 3 ? 1.50f : (_morganaDuelPhase == 2 ? 1.38f : 1.30f);
                float hitScale = _morganaHitFlashTimer > 0f ? (1f + 0.16f * Mathf.Sin(_morganaHitFlashTimer * 40f)) : 1f;
                _morganaAntagGo.transform.localScale = Vector3.one * (baseScale * hitScale * Mathf.Lerp(0.45f, 1f, alpha));
                _morganaAntagSr.sprite = MorganaDuelSpriteAtlas.GetSprite(GetCurrentMorganaAnimPose(), _morganaAnimFrame, _morganaDuelPhase >= 3);
                _morganaAntagSr.flipX = _playerPos.x < _morganaPos.x;
                _morganaAntagSr.sortingOrder = Mathf.RoundToInt(-_morganaPos.y * 100f) + 12;

                Color tint;
                if (_morganaHitFlashTimer > 0f)
                    tint = Color.Lerp(secondary, accent, 0.5f + 0.5f * Mathf.Sin(_morganaHitFlashTimer * 35f));
                else if (frozenNow)
                    tint = GameCatalog.Hex("#bae6fd");
                else if (_morganaStunTimer > 0f)
                    tint = Color.Lerp(Color.white, accent, 0.55f + 0.35f * Mathf.Sin(_morganaAnimT * 26f));
                else if (_morganaDuelPhase >= 3)
                    tint = Color.Lerp(Color.white, secondary, 0.22f);
                else
                    tint = Color.white;
                _morganaAntagSr.color = new Color(tint.r, tint.g, tint.b, alpha);
            }

            if (_morganaPortalGo != null && _morganaPortalSr != null)
            {
                float portalVis = _morganaMode == MorganaMode.DuelIntro
                    ? Mathf.Max(alpha, Mathf.Clamp01(_morganaModeElapsed / 0.85f))
                    : alpha;
                _morganaPortalGo.transform.position = new Vector3(drawPos.x, drawPos.y - 0.18f, 0f);
                _morganaPortalGo.transform.Rotate(0f, 0f, dt * (_morganaDuelPhase >= 3 ? 150f : 86f));
                float ps = ((_morganaDuelPhase >= 3 ? 2.05f : 1.70f) + 0.18f * Mathf.Sin(_morganaAnimT * 5.2f)) * portalVis;
                _morganaPortalGo.transform.localScale = new Vector3(ps, ps * 0.60f, 1f);
                Color pCol = _morganaDuelPhase >= 3 ? secondary : primary;
                _morganaPortalSr.color = new Color(pCol.r, pCol.g, pCol.b, 0.90f * portalVis);
            }

            if (_morganaAntagAuraGo != null && _morganaAntagAuraSr != null)
            {
                _morganaAntagAuraGo.transform.position = new Vector3(drawPos.x, drawPos.y + 0.50f + hover * 0.4f, 0f);
                float baseAura = _morganaDuelPhase >= 3 ? 2.85f : 2.30f;
                float shieldScale = (_morganaShieldSeals > 0 ? baseAura : 1.15f) + 0.25f * Mathf.Sin(_morganaAnimT * 6.8f);
                _morganaAntagAuraGo.transform.localScale = Vector3.one * (shieldScale * alpha);
                Color aCol = _morganaHitFlashTimer > 0f
                    ? accent
                    : (frozenNow ? GameCatalog.Hex("#38bdf8") : (_morganaDuelPhase >= 3 ? secondary : primary));
                _morganaAntagAuraSr.color = new Color(aCol.r, aCol.g, aCol.b, (_morganaShieldSeals > 0 ? 0.62f : 0.25f) * alpha);
            }

            // Cristaux du Bouclier Lunaire en orbite autour de Morgana
            bool isIntro = _morganaMode == MorganaMode.DuelIntro;
            int visibleLimit = isIntro
                ? Mathf.Clamp(Mathf.CeilToInt(_morganaIntroCrystalsLit01 * _morganaShieldMaxSeals), 0, _morganaShieldSeals)
                : _morganaShieldSeals;
            int intactCount = isIntro ? Mathf.Max(1, _morganaShieldMaxSeals) : Mathf.Max(1, _morganaShieldSeals);
            for (int i = 0; i < _morganaCrystalGos.Count; i++)
            {
                GameObject cGo = _morganaCrystalGos[i];
                SpriteRenderer cSr = _morganaCrystalSrs[i];
                if (cGo == null || cSr == null) continue;

                bool intact = i < visibleLimit && _morganaMode != MorganaMode.DuelDefeat;
                cGo.SetActive(intact);
                if (!intact) continue;

                float baseAng = _morganaAnimT * (1.75f + _morganaDuelPhase * 0.45f) + i * (Mathf.PI * 2f / intactCount);
                float rx = _morganaDuelPhase >= 3 ? 2.05f : 1.75f;
                float ry = _morganaDuelPhase >= 3 ? 1.32f : 1.14f;
                Vector3 cPos = new Vector3(
                    drawPos.x + Mathf.Cos(baseAng) * rx,
                    drawPos.y + 0.78f + hover + Mathf.Sin(baseAng) * ry,
                    0f);
                cGo.transform.position = cPos;
                float baseCs = _morganaIsNgPlusDuel ? 0.58f : 0.70f;
                float pulse = baseCs + 0.08f * Mathf.Sin(_morganaAnimT * 7f + i * 1.2f);
                float cAlpha = isIntro ? Mathf.Max(alpha, 0.92f) : alpha;
                cGo.transform.localScale = Vector3.one * (pulse * cAlpha);
                Color cCol = _morganaDuelPhase >= 3 ? secondary : primary;
                cSr.color = new Color(cCol.r, cCol.g, cCol.b, cAlpha);
                cSr.sortingOrder = Mathf.RoundToInt(-cPos.y * 100f) + 18;
            }
        }

        // =====================================================================
        // FRAPPE DE RITUEL : VERROUS DE PHASE STRICTS & RE-SCELLEMENT DE L'AUTEL
        // =====================================================================
        private void OnMorganaSacrificeTriggered(int sacrificedCount, bool atAltar, Vector2 ritualCenter)
        {
            if (sacrificedCount <= 0) return;
            // Strictement invulnerable pendant DuelIntro, PhaseTransition, DuelDefeat ou si l'Autel est scelle
            if (_morganaMode != MorganaMode.DuelActive) return;
            if (IsAltarSealedByMorganaAnchors()) return;

            int minReq = GetMorganaMinRitualFollowers();
            int critReq = GetMorganaCritRitualFollowers();
            int effectiveCount = sacrificedCount + _morganaCounterStacks * 4;
            if (!atAltar || effectiveCount < minReq)
            {
                SpawnFloatLabel(
                    _morganaPos + Vector2.up * 2.4f,
                    CrimsonLoc.Pick($"CORTEGE TROP FAIBLE ({effectiveCount}/{minReq})", $"COVEN TOO SMALL ({effectiveCount}/{minReq})", $"SEQUITO MUY PEQUENO ({effectiveCount}/{minReq})"),
                    GameCatalog.Hex("#fb7185"));
                return;
            }

            bool usedCounterBonus = _morganaCounterStacks > 0;
            _morganaCounterStacks = 0;

            int rawBreak = effectiveCount >= critReq ? 2 : 1;

            // Verrous de Phase stricts : jamais de phase sautee (4 & 2 en Normal ; 8 & 4 en NG+)
            int p1Floor = (_morganaShieldMaxSeals * 2) / 3;
            int p2Floor = _morganaShieldMaxSeals / 3;
            int phaseFloor = _morganaDuelPhase == 1 ? p1Floor : (_morganaDuelPhase == 2 ? p2Floor : 0);

            int beforeSeals = _morganaShieldSeals;
            _morganaShieldSeals = Math.Max(phaseFloor, _morganaShieldSeals - rawBreak);
            int actualBroken = Math.Max(1, beforeSeals - _morganaShieldSeals);
            bool cappedByPhaseLock = (beforeSeals - rawBreak) < phaseFloor;

            _morganaPrevSealsForGhost = beforeSeals;
            _morganaSealDamageGhostTimer = 0.90f;
            _morganaLastBrokenSealIndex = _morganaShieldSeals;

            // Eclats amethyste et or sur les cristaux brises en orbite
            Color amethystCol = GameCatalog.Hex("#c084fc");
            Color goldCol = GameCatalog.Hex("#fde047");
            for (int ci = _morganaShieldSeals; ci < beforeSeals; ci++)
            {
                if (ci >= 0 && ci < _morganaCrystalGos.Count && _morganaCrystalGos[ci] != null)
                {
                    Vector3 cp3 = _morganaCrystalGos[ci].transform.position;
                    Vector2 cp = new Vector2(cp3.x, cp3.y);
                    SpawnBurst(cp, 14, amethystCol);
                    SpawnBurst(cp, 10, goldCol);
                    SpawnParticle(cp, Vector2.zero, 0.60f, goldCol, ParticleKind.PerfectDodgeRing, 1.35f);
                }
            }

            _morganaHitFlashTimer = 0.78f;
            _morganaOrbCooldown = Mathf.Max(_morganaOrbCooldown, 1.45f);

            // Rayon cramoisi-or de l'Autel jusqu'a Morgana + nuee d'ames
            Vector2 strikeTarget = _morganaPos + Vector2.up * 0.90f;
            SpawnMorganaBloodStrikeBeam(ritualCenter + Vector2.up * 0.45f, strikeTarget, GameCatalog.Hex("#fde047"), GameCatalog.Hex("#ef1d42"), 0.72f);

            int wispCount = Mathf.Clamp(sacrificedCount + 4, 6, 14);
            for (int i = 0; i < wispCount; i++)
            {
                Vector2 offset = UnityEngine.Random.insideUnitCircle * 1.15f;
                Color wCol = (i % 2 == 0) ? GameCatalog.Hex("#ff2a55") : GameCatalog.Hex("#fde047");
                _fx?.SpawnSoulWisp(ritualCenter + offset + Vector2.up * 0.4f, strikeTarget, wCol);
            }

            GetMorganaThemeColors(out Color primary, out _, out Color accent);
            SpawnBurst(strikeTarget, 24, accent);
            SpawnBurst(strikeTarget, 18, primary);
            SpawnParticle(strikeTarget, Vector2.zero, 0.75f, accent, ParticleKind.PerfectDodgeRing, 2.0f);
            TriggerShake(0.42f, 0.38f);
            _crimsonFlashAlpha = 0.45f;
            _audio?.Play("boss_hit");

            // Nettoie les orbes proches pour offrir une respiration apres la frappe
            for (int i = _morganaOrbs.Count - 1; i >= 0; i--)
            {
                if (_morganaOrbs[i]?.Go != null) Destroy(_morganaOrbs[i].Go);
                _morganaOrbs.RemoveAt(i);
            }

            string hitLabel;
            if (actualBroken >= 2)
                hitLabel = CrimsonLoc.Pick("RITUEL CRITIQUE ! -2 SCEAUX", "CRITICAL RITUAL! -2 SEALS", "RITUAL CRITICO! -2 SELLOS");
            else if (cappedByPhaseLock)
                hitLabel = CrimsonLoc.Pick("PALIER DE PHASE ATTEINT !", "PHASE THRESHOLD REACHED!", "UMBRAL DE FASE ALCANZADO!");
            else if (usedCounterBonus)
                hitLabel = CrimsonLoc.Pick("FRAPPE CONTRE-ECLIPSE ! -1 SCEAU", "COUNTER-ECLIPSE STRIKE! -1 SEAL", "GOLPE CONTRA-ECLIPSE! -1 SELLO");
            else
                hitLabel = CrimsonLoc.Pick("BOUCLIER FISSURE ! -1 SCEAU", "SHIELD CRACKED! -1 SEAL", "ESCUDO AGRIETADO! -1 SELLO");
            SpawnFloatLabel(_morganaPos + Vector2.up * 2.65f, hitLabel, GameCatalog.Hex("#fde047"));

            if (_morganaShieldSeals <= 0)
            {
                StartMorganaDefeatSequence();
                return;
            }

            if (_morganaDuelPhase == 1 && _morganaShieldSeals <= p1Floor)
            {
                StartMorganaPhaseTransition(2);
                return;
            }
            if (_morganaDuelPhase == 2 && _morganaShieldSeals <= p2Floor)
            {
                StartMorganaPhaseTransition(3);
                return;
            }

            // Re-scelle l'Autel apres chaque frappe reussie !
            SpawnMorganaEclipseAnchorsForPhase(_morganaDuelPhase);
            ShowMorganaDialogue(
                CrimsonLoc.Pick(
                    "\"Bien joue... mais l'Eclipse referme ton Autel ! Brise mes nouvelles Ancres si tu peux !\"",
                    "\"Well played... yet the Eclipse reseals your Altar! Shatter my new Anchors if you can!\"",
                    "\"Bien jugado... pero el Eclipse vuelve a sellar tu Altar! Rompe mis nuevas Anclas si puedes!\""),
                CrimsonLoc.Pick($"SCEAUX RESTANTS : {_morganaShieldSeals} / {_morganaShieldMaxSeals}", $"SEALS LEFT: {_morganaShieldSeals} / {_morganaShieldMaxSeals}", $"SELLOS RESTANTES: {_morganaShieldSeals} / {_morganaShieldMaxSeals}"),
                3.9f,
                true);
        }

        private void StartMorganaPhaseTransition(int nextPhase)
        {
            _morganaMode = MorganaMode.PhaseTransition;
            _morganaModeElapsed = 0f;
            _morganaTargetPhase = Mathf.Clamp(nextPhase, 2, 3);
            _morganaTransitionDuration = _morganaTargetPhase >= 3 ? MorganaPhase3TransSec : MorganaPhase2TransSec;
            _morganaTransitionBurstDone = false;
            _morganaStunTimer = 0f;
            _morganaAltarSealed = true;
            _altarTimer = 0f;
            if (_altarChargeSr != null) _altarChargeSr.enabled = false;

            ClearMorganaDuelHazards();
            ClearMorganaEclipseAnchors();
            ClearProjectiles();
            if (_enemies.Count > 0) ClearEnemies();

            _audio?.Play("boss_spawn");
            TriggerShake(0.40f, 0.36f);
            _crimsonFlashAlpha = 0.50f;

            if (_morganaTargetPhase == 2)
            {
                ShowMorganaBanner(
                    CrimsonLoc.Pick("ACTE II", "ACT II", "ACTO II"),
                    CrimsonLoc.Pick("FUREUR DE LA LUNE NOIRE", "BLACK MOON FURY", "FURIA DE LA LUNA NEGRA"),
                    CrimsonLoc.Pick("RAYONS ROTATIFS  |  MIRAGES  |  VOL D'AMES", "ROTATING BEAMS  |  MIRAGES  |  SOUL STEAL", "RAYOS ROTATIVOS  |  ESPEJISMOS  |  ROBO DE ALMAS"),
                    MorganaPhase2TransSec,
                    2);
                ShowMorganaDialogue(
                    CrimsonLoc.Pick(
                        "\"Mon bouclier...! Tu m'obliges a dechainer la Lune Noire ! Admire mes Mirages et mes Rayons !\"",
                        "\"My shield...! You force me to unleash the Black Moon! Behold my Mirages and Beams!\"",
                        "\"Mi escudo...! Me obligas a desatar la Luna Negra! Contempla mis Espejismos y Rayos!\""),
                    CrimsonLoc.Pick("PHASE II - INVULNERABLE PENDANT LA TRANSITION", "PHASE II - INVULNERABLE DURING TRANSITION", "FASE II - INVULNERABLE EN TRANSICION"),
                    4.8f,
                    true);
            }
            else
            {
                ShowMorganaBanner(
                    CrimsonLoc.Pick("ACTE III - CLIMAX", "ACT III - CLIMAX", "ACTO III - CLIMAX"),
                    CrimsonLoc.Pick("ECLIPSE TOTALE", "TOTAL ECLIPSE", "ECLIPSE TOTAL"),
                    CrimsonLoc.Pick("TEMPETE DE LANCES  |  COMETES  |  ONDES DE CHOC", "LANCE STORM  |  COMETS  |  SHOCKWAVES", "TORMENTA DE LANZAS  |  COMETAS  |  ONDAS DE CHOQUE"),
                    MorganaPhase3TransSec,
                    3);
                ShowMorganaDialogue(
                    CrimsonLoc.Pick(
                        "\"ASSEZ ! Le ciel entier va s'embraser ! Sous l'Eclipse Totale, rien ne survivra !\"",
                        "\"ENOUGH! The entire sky will burn! Beneath the Total Eclipse, nothing survives!\"",
                        "\"BASTA! Todo el cielo ardera! Bajo el Eclipse Total, nada sobrevivira!\""),
                    CrimsonLoc.Pick("PHASE III - ECLIPSE TOTALE", "PHASE III - TOTAL ECLIPSE", "FASE III - ECLIPSE TOTAL"),
                    5.2f,
                    true);
            }
        }

        private void StartMorganaDefeatSequence()
        {
            const float defeatDur = 2.45f;
            _morganaMode = MorganaMode.DuelDefeat;
            _morganaModeElapsed = 0f;
            _morganaAltarSealed = false;
            ClearMorganaDuelHazards();
            ClearMorganaEclipseAnchors();
            ClearProjectiles();
            if (_enemies.Count > 0) ClearEnemies();
            ClearHolyWaterZones();
            DestroyMorganaShieldCrystals();

            _audio?.Play("boss_defeat");
            _audio?.Play("victory_eclipse_shatter");
            _crimsonFlashAlpha = 0.32f;
            _morganaEclipseBlend = Mathf.Min(_morganaEclipseBlend, 0.35f);
            TriggerShake(0.54f, 0.48f);

            // Onde de choc blanc-or d'eclatement d'Eclipse (purement visuelle, sans degats)
            SpawnMorganaShockwave(_morganaPos, 15.5f);
            if (_morganaShockwaves.Count > 0)
            {
                MorganaShockwave shatterWave = _morganaShockwaves[_morganaShockwaves.Count - 1];
                shatterWave.HitPlayer = true;
                if (shatterWave.Sr != null)
                {
                    shatterWave.Sr.sprite = PixelSpriteFactory.GetRingSprite(
                        "morgana_eclipse_shatter_ring",
                        64,
                        Color.clear,
                        GameCatalog.Hex("#fef08a"),
                        4.5f);
                    shatterWave.Sr.color = GameCatalog.Hex("#fffbeb");
                }
            }

            // Couronne radiale de 8 eclats cristallins or et blanc-argent autour de Morgana
            Vector2 shatterCenter = _morganaPos + Vector2.up * 0.85f;
            Color shardGold = GameCatalog.Hex("#fef08a");
            Color shardSilver = GameCatalog.Hex("#e2e8f0");
            for (int i = 0; i < 8; i++)
            {
                float ang = i * (Mathf.PI * 2f / 8f);
                Vector2 shardPos = shatterCenter + new Vector2(Mathf.Cos(ang) * 1.45f, Mathf.Sin(ang) * 1.10f);
                SpawnBurst(shardPos, 6, (i % 2 == 0) ? shardGold : shardSilver);
            }

            // Rayon massif de l'Autel vers Morgana
            SpawnMorganaBloodStrikeBeam(WorldConfig.AltarPos + Vector2.up * 0.45f, _morganaPos + Vector2.up * 0.9f, shardGold, GameCatalog.Hex("#ef1d42"), 1.55f);
            SpawnBurst(shatterCenter, 28, shardGold);
            SpawnBurst(shatterCenter, 22, shardSilver);
            SpawnParticle(_morganaPos, Vector2.zero, 1.45f, shardGold, ParticleKind.AscensionBeam, 2.0f);

            string victorySub = _morganaIsNgPlusDuel
                ? CrimsonLoc.Pick6(
                    "SORTILEGE BRISE ! RECOMPENSE DEBLOQUEE !",
                    "SPELL BROKEN! REWARD UNLOCKED!",
                    "HECHIZO ROTO! RECOMPENSA DESBLOQUEADA!",
                    "ZAUBER GEBROCHEN! BELOHNUNG FREIGESCHALTET!",
                    "INCANTESIMO SPEZZATO! RICOMPENSA SBLOCCATA!",
                    "FEITICO QUEBRADO! RECOMPENSA DESBLOQUEADA!")
                : CrimsonLoc.Pick6(
                    "COURONNEMENT DU ROI VAMPIRE !",
                    "CORONATION OF THE VAMPIRE KING!",
                    "CORONACION DEL REY VAMPIRO!",
                    "KRONUNG DES VAMPIRKONIGS!",
                    "INCORONAZIONE DEL RE VAMPIRO!",
                    "COROACAO DO REI VAMPIRO!");
            ShowMorganaBanner(
                CrimsonLoc.Pick6("VICTOIRE", "VICTORY", "VICTORIA", "SIEG", "VITTORIA", "VITORIA"),
                CrimsonLoc.Pick6(
                    "MORGANA VAINCUE !",
                    "MORGANA DEFEATED!",
                    "MORGANA DERROTADA!",
                    "MORGANA BESIEGT!",
                    "MORGANA SCONFITTA!",
                    "MORGANA DERROTADA!"),
                victorySub,
                defeatDur,
                3);

            ShowMorganaDialogue(
                CrimsonLoc.Pick6(
                    "\"Impossible... l'Eclipse s'effondre... la Lune de Sang te repond a toi... NOOON !\"",
                    "\"Impossible... the Eclipse shatters... the Blood Moon answers to YOU... NOOO!\"",
                    "\"Imposible... el Eclipse se derrumba... la Luna de Sangre te responde a ti... NOOO!\"",
                    "\"Unmoglich... die Finsternis zerbricht... der Blutmond gehorcht DIR... NEIN!\"",
                    "\"Impossibile... l'Eclissi si infrange... la Luna di Sangue risponde a TE... NOOO!\"",
                    "\"Impossivel... o Eclipse se desfaz... a Lua de Sangue responde a VOCE... NAOO!\""),
                victorySub,
                4.0f,
                true);
        }
    }
}

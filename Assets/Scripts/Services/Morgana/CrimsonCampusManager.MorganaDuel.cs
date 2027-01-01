using System;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private static readonly Color MorganaSoftGold = GameCatalog.Hex("#e6be5c");

        private void SpawnMorganaGoldenGleam(Vector2 origin, float endRadius = 6.6f, float duration = 0.80f, float peakAlpha = 0.48f)
        {
            _fx?.SpawnSoftRing(origin, "morgana_gold_gleam_thin", MorganaSoftGold, 0.70f, endRadius, duration, 5432, peakAlpha);
        }

        // =====================================================================
        // DUEL FINAL DE RITUEL CONTRE MORGANA (A 100% / 10T SANG)
        // - Carte Principale : 5 cristaux (actes 1 / 2 / 2) -> Roi Vampire
        // - Cartes New Game+ : 9 cristaux (actes 2 / 3 / 4) -> Victoire Extra
        // - Regles et equite : MorganaRules.cs
        // - Etats : DuelIntro (10.0s) -> DuelActive -> PhaseTransition (3.0s/3.4s) -> DuelDefeat (4.0s, MorganaStrikeFx.cs)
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
            _morganaShieldMaxSeals = GetMorganaTotalCrystals();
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
            _morganaStrikeStunLeft = 0f;
            _morganaKnockVel = Vector2.zero;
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
            RevealHiddenPack();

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
            float ngSpeed = _morganaIsNgPlusDuel ? 0.88f : 1.0f;
            _morganaOrbCooldown = (phase >= 3 ? 2.05f : (phase == 2 ? 2.30f : 2.40f)) * ngSpeed;
            _morganaCurseCooldown = (phase >= 3 ? 4.20f : (phase == 2 ? 4.80f : 4.40f)) * ngSpeed;
            _morganaTeleportCooldown = (phase >= 3 ? 6.60f : (phase == 2 ? 7.40f : 7.80f)) * ngSpeed;
            _morganaTeleportTelegraphLeft = 0f;
            _morganaBeamCooldown = (phase >= 3 ? 5.50f : 6.00f) * ngSpeed;
            _morganaMirageCooldown = (phase >= 3 ? 13.0f : 14.2f) * ngSpeed;
            _morganaSoulStealCooldown = (phase >= 3 ? 8.8f : 10.0f) * ngSpeed;
            _morganaLanceStormCooldown = 5.0f * ngSpeed;
            _morganaLanceSecondWaveLeft = 0f;
            _morganaCometCooldown = 6.2f * ngSpeed;
            _morganaCometBurstRemaining = 0;
            _morganaCometBurstTimer = 0f;
            _morganaShockwaveCooldown = 7.8f * ngSpeed;
            ResetMorganaPreShootState();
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
                            _morganaPos + Vector2.up * GetMorganaHeadHeight(),
                            CrimsonLoc.Pick("GLACE BRISEE !", "ICE SHATTERED!", "HIELO ROTO!"),
                            GameCatalog.Hex("#bae6fd"));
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

            // Temps Ralenti : Morgana tourne a 35% (65% de frein), ses projectiles restent a 20% (worldDt)
            if (IsSlowMoSuperActive())
                return realDt * 0.35f;

            return worldDt;
        }

        private void UpdateMorganaFinalDuel(float worldDt, float realDt)
        {
            if (!IsPlayerInvisible())
                _morganaLastKnownPlayerPos = _playerPos;

            UpdateMorganaArenaAndAnchors(worldDt, realDt);
            UpdateMorganaKnockback(realDt);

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
                bool hurt = _morganaModeElapsed < MorganaTransHurtSec;
                if (!hurt) _morganaPos = Vector2.Lerp(_morganaPos, altarHoverPos, Mathf.Min(1f, realDt * 5.5f));
                float rise = Mathf.Clamp01((_morganaModeElapsed - MorganaTransHurtSec) / Mathf.Max(0.1f, dur - MorganaTransHurtSec));
                float lift = Mathf.Sin(rise * Mathf.PI) * (_morganaTargetPhase >= 3 ? 2.6f : 1.8f);
                _morganaCastPoseTimer = 0.25f;

                if (!_morganaTransitionBurstDone && t >= 0.5f)
                {
                    _morganaTransitionBurstDone = true;
                    _morganaDuelPhase = _morganaTargetPhase;
                    _audio?.Play("wolf_boss_shockwave");
                    TriggerShake(0.34f, 0.30f);
                    SpawnMorganaGoldenGleam(_morganaPos + Vector2.up * GetMorganaChestHeight(), 10f, 0.9f, 0.6f);
                    PlayMorganaFx("eclipse_onde", _morganaPos + Vector2.up * 0.3f, 3.2f, 0.75f, -9927);
                    SpawnBurst(_morganaPos + Vector2.up * GetMorganaChestHeight(), 24, MorganaSignatureViolet);
                    SpawnMorganaShockwave(_morganaPos, _morganaDuelPhase >= 3 ? 10.2f : 9.2f, 0f, true);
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
                UpdateMorganaDefeat(realDt);
                return;
            }

            // DuelActive : logique combat multi-phases
            float bossDt = ComputeMorganaBossDt(worldDt, realDt);
            if (_morganaStunTimer > 0f)
                _morganaStunTimer = Mathf.Max(0f, _morganaStunTimer - realDt);
            if (_morganaStrikeStunLeft > 0f)
                _morganaStrikeStunLeft = Mathf.Max(0f, _morganaStrikeStunLeft - realDt);

            bool heldByRitual = IsMorganaHeldByRitual();
            if (heldByRitual) HoldMorganaDuringRitual();
            bool canAct = bossDt > 0.00001f && _morganaStunTimer <= 0f && !heldByRitual;
            if (!canAct && IsMorganaPreShooting())
                CancelMorganaPreShoot();
            if (canAct && _morganaTeleportTelegraphLeft <= 0f && !IsMorganaRooted())
            {
                float orbitSpeed = _morganaDuelPhase >= 3 ? 0.52f : (_morganaDuelPhase == 2 ? 0.40f : 0.30f);
                if (_morganaIsNgPlusDuel) orbitSpeed *= 1.10f;
                _morganaOrbitAngle += bossDt * orbitSpeed;

                float orbitRx = _morganaDuelPhase >= 3 ? 8.2f : 7.0f;
                float orbitRy = _morganaDuelPhase >= 3 ? 5.8f : 5.2f;
                Vector2 desired = WorldConfig.AltarPos + new Vector2(
                    Mathf.Cos(_morganaOrbitAngle) * orbitRx,
                    Mathf.Sin(_morganaOrbitAngle) * orbitRy);
                if (!IsPointBlocked(desired.x, desired.y, 0.85f))
                    _morganaPos = Vector2.Lerp(_morganaPos, desired, Mathf.Min(1f, bossDt * 3.8f));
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
            bool preShooting = IsMorganaPreShooting();
            float preProg = preShooting ? GetMorganaPreShootProgress01() : 0f;
            float preLift = preShooting ? (0.34f * EaseOutCubic(preProg)) : 0f;
            Vector2 preTremor = Vector2.zero;
            if (preShooting && preProg > 0.55f)
            {
                float amp = Mathf.Lerp(0.02f, 0.09f, (preProg - 0.55f) / 0.45f);
                preTremor = new Vector2(Mathf.Sin(_morganaAnimT * 64f) * amp, Mathf.Cos(_morganaAnimT * 52f) * amp * 0.6f);
            }

            float hover = Mathf.Sin(_morganaAnimT * 3.8f) * 0.20f + extraLift + preLift;
            Vector2 drawPos = _morganaPos + extraOffset + preTremor + _morganaRecoil;
            bool frozenNow = IsFreezeSuperActive() && !_morganaFreezeBroken;

            if (_morganaAntagGo != null && _morganaAntagSr != null)
            {
                _morganaAntagGo.transform.position = new Vector3(drawPos.x, drawPos.y + hover, 0f);
                float baseScale = GetMorganaBaseScale();
                float hitScale = _morganaHitFlashTimer > 0f ? (1f + 0.16f * Mathf.Sin(_morganaHitFlashTimer * 40f)) : 1f;
                float uniformS = baseScale * hitScale * Mathf.Lerp(0.45f, 1f, alpha);
                if (preShooting)
                {
                    // Anticipation squash/stretch : se comprime puis s'etire avant de tirer
                    float sx = uniformS * Mathf.Lerp(1.0f, 0.90f, Mathf.Sin(preProg * Mathf.PI * 0.85f));
                    float sy = uniformS * (1.0f + 0.14f * EaseOutCubic(preProg));
                    if (preProg > 0.85f)
                    {
                        float burstPop = (preProg - 0.85f) / 0.15f;
                        sx *= 1f + 0.16f * burstPop;
                        sy *= 1f + 0.06f * burstPop;
                    }
                    _morganaAntagGo.transform.localScale = new Vector3(sx, sy, 1f);
                }
                else
                {
                    _morganaAntagGo.transform.localScale = Vector3.one * uniformS;
                }

                Sprite duelSprite = GetMorganaDuelSprite(out bool directional);
                if (duelSprite != null) _morganaAntagSr.sprite = duelSprite;
                _morganaAntagSr.flipX = !directional && _playerPos.x < _morganaPos.x;
                _morganaAntagSr.sortingOrder = Mathf.RoundToInt(-_morganaPos.y * 100f) + 12;

                Color tint;
                if (_morganaHitFlashTimer > 0f)
                    tint = Color.Lerp(Color.white, MorganaSoftGold, 0.22f + 0.14f * Mathf.Sin(_morganaHitFlashTimer * 14f));
                else if (frozenNow)
                    tint = GameCatalog.Hex("#bae6fd");
                else if (_morganaStunTimer > 0f)
                    tint = Color.Lerp(Color.white, MorganaSoftGold, 0.20f);
                else if (preShooting)
                    tint = Color.Lerp(Color.white, MorganaDangerRed, 0.18f * preProg);
                else
                    tint = Color.white;
                _morganaAntagSr.color = new Color(tint.r, tint.g, tint.b, alpha * UpdateMorganaOcclusionFade(dt));
            }

            if (_morganaPortalGo != null && _morganaPortalSr != null)
            {
                float portalVis = _morganaMode == MorganaMode.DuelIntro
                    ? Mathf.Max(alpha, Mathf.Clamp01(_morganaModeElapsed / 0.85f))
                    : alpha;
                _morganaPortalGo.transform.position = new Vector3(drawPos.x, drawPos.y - 0.18f, 0f);
                _morganaPortalSr.transform.Rotate(0f, 0f, dt * 32f);
                float bodyK = MorganaUsesBossArt ? 1.5f : 1f;
                float ps = (1.45f + 0.05f * Mathf.Sin(_morganaAnimT * 2.6f)) * portalVis * bodyK;
                _morganaPortalGo.transform.localScale = new Vector3(ps, ps * 0.54f, 1f);
                _morganaPortalSr.color = new Color(1f, 1f, 1f, 0.80f * portalVis);
            }

            if (_morganaAntagAuraGo != null && _morganaAntagAuraSr != null)
            {
                _morganaAntagAuraGo.transform.position = new Vector3(drawPos.x, drawPos.y + (MorganaUsesBossArt ? 2.3f : 1.1f) + hover, 0f);
                float baseAura = MorganaUsesBossArt ? 1.25f : 0.75f;
                float shieldScale = (_morganaShieldSeals > 0 ? baseAura : baseAura * 0.7f) + 0.03f * Mathf.Sin(_morganaAnimT * 2.8f);
                _morganaAntagAuraSr.sprite = MorganaFxArt.Loop("aura", _morganaAnimT, 9f);
                _morganaAntagAuraSr.sortingOrder = Mathf.RoundToInt(-_morganaPos.y * 100f) + 10;
                _morganaAntagAuraGo.transform.localScale = Vector3.one * (shieldScale * alpha);
                Color aCol = frozenNow ? GameCatalog.Hex("#bae6fd") : Color.white;
                _morganaAntagAuraSr.color = new Color(aCol.r, aCol.g, aCol.b, (_morganaShieldSeals > 0 ? 0.75f : 0.35f) * alpha * _morganaOcclusionFade);
            }

            // Cristaux du Bouclier Lunaire en orbite autour de Morgana
            bool isIntro = _morganaMode == MorganaMode.DuelIntro;
            int visibleLimit = isIntro
                ? Mathf.Clamp(Mathf.CeilToInt(_morganaIntroCrystalsLit01 * _morganaShieldMaxSeals), 0, _morganaShieldSeals)
                : _morganaShieldSeals;
            int intactCount = isIntro ? Mathf.Max(1, _morganaShieldMaxSeals) : Mathf.Max(1, _morganaShieldSeals);
            string crystalArt = GetMorganaCrystalArt();
            float orbitK = MorganaUsesBossArt ? 1.45f : 1f;
            float orbitY = MorganaUsesBossArt ? 2.15f : 0.78f;
            for (int i = 0; i < _morganaCrystalGos.Count; i++)
            {
                GameObject cGo = _morganaCrystalGos[i];
                SpriteRenderer cSr = _morganaCrystalSrs[i];
                if (cGo == null || cSr == null) continue;

                bool intact = i < visibleLimit && _morganaMode != MorganaMode.DuelDefeat;
                cGo.SetActive(intact);
                if (!intact) continue;

                float baseAng = _morganaAnimT * (1.75f + _morganaDuelPhase * 0.45f) + i * (Mathf.PI * 2f / intactCount);
                float rx = orbitK * (_morganaDuelPhase >= 3 ? 2.05f : 1.75f) * (preShooting ? Mathf.Lerp(1f, 0.78f, preProg) : 1f);
                float ry = orbitK * (_morganaDuelPhase >= 3 ? 1.32f : 1.14f) * (preShooting ? Mathf.Lerp(1f, 0.78f, preProg) : 1f);
                Vector3 cPos = new Vector3(
                    drawPos.x + Mathf.Cos(baseAng) * rx,
                    drawPos.y + orbitY + hover + Mathf.Sin(baseAng) * ry,
                    0f);
                cGo.transform.position = cPos;
                float baseCs = (_morganaIsNgPlusDuel ? 0.80f : 1f) * (MorganaUsesBossArt ? 1f : 0.8f);
                float pulse = baseCs + 0.04f * Mathf.Sin(_morganaAnimT * 7f + i * 1.2f);
                float cAlpha = isIntro ? Mathf.Max(alpha, 0.92f) : alpha;
                cGo.transform.localScale = Vector3.one * (pulse * cAlpha);
                cSr.sprite = MorganaFxArt.Loop(crystalArt, _morganaAnimT + i * 0.17f, 10f);
                cSr.color = new Color(1f, 1f, 1f, cAlpha);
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
                    _morganaPos + Vector2.up * GetMorganaHeadHeight(),
                    CrimsonLoc.Pick6($"CORTEGE TROP FAIBLE ({effectiveCount}/{minReq})", $"COVEN TOO SMALL ({effectiveCount}/{minReq})", $"SEQUITO MUY PEQUENO ({effectiveCount}/{minReq})", $"GEFOLGE ZU KLEIN ({effectiveCount}/{minReq})", $"CORTEO TROPPO DEBOLE ({effectiveCount}/{minReq})", $"CORTEJO MUITO PEQUENO ({effectiveCount}/{minReq})"),
                    GameCatalog.Hex("#fb7185"));
                return;
            }

            bool usedCounterBonus = _morganaCounterStacks > 0;
            _morganaCounterStacks = 0;

            int rawBreak = effectiveCount >= critReq ? 2 : 1;

            // Un acte n'est jamais saute : la frappe s'arrete au dernier cristal de l'acte
            int phaseFloor = GetMorganaActFloor(_morganaDuelPhase);

            int beforeSeals = _morganaShieldSeals;
            _morganaShieldSeals = Math.Max(phaseFloor, _morganaShieldSeals - rawBreak);
            int actualBroken = Math.Max(1, beforeSeals - _morganaShieldSeals);

            _morganaPrevSealsForGhost = beforeSeals;
            _morganaSealDamageGhostTimer = 0.90f;
            _morganaLastBrokenSealIndex = _morganaShieldSeals;

            _morganaHitFlashTimer = 0.45f;
            ClearMorganaDuelHazards();

            StartMorganaStrikeFx(actualBroken, _morganaShieldSeals <= 0);
            _audio?.Play("boss_hit");

            string hitLabel;
            if (actualBroken >= 2)
                hitLabel = CrimsonLoc.Pick6("COUP DOUBLE ! -2 CRISTAUX", "DOUBLE STRIKE! -2 CRYSTALS", "GOLPE DOBLE! -2 CRISTALES", "DOPPELSCHLAG! -2 KRISTALLE", "COLPO DOPPIO! -2 CRISTALLI", "GOLPE DUPLO! -2 CRISTAIS");
            else if (usedCounterBonus)
                hitLabel = CrimsonLoc.Pick6("CONTRE-ECLIPSE ! -1 CRISTAL", "COUNTER-ECLIPSE! -1 CRYSTAL", "CONTRA-ECLIPSE! -1 CRISTAL", "KONTER-FINSTERNIS! -1 KRISTALL", "CONTRO-ECLISSI! -1 CRISTALLO", "CONTRA-ECLIPSE! -1 CRISTAL");
            else
                hitLabel = CrimsonLoc.Pick6("CRISTAL BRISE !", "CRYSTAL SHATTERED!", "CRISTAL ROTO!", "KRISTALL ZERBROCHEN!", "CRISTALLO SPEZZATO!", "CRISTAL QUEBRADO!");
            SpawnFloatLabel(_morganaPos + Vector2.up * (GetMorganaHeadHeight() + 0.2f), hitLabel, GameCatalog.Hex("#fde047"));

            if (_morganaShieldSeals <= 0)
            {
                StartMorganaDefeatSequence();
                return;
            }

            if (_morganaShieldSeals <= phaseFloor)
            {
                StartMorganaPhaseTransition(_morganaDuelPhase + 1);
                return;
            }

            // Fenetre sure pour charmer le prochain cortege. Les orbes ne reviennent qu'a l'acte suivant.
            BeginMorganaStrikeStun();
        }

        private void StartMorganaPhaseTransition(int nextPhase)
        {
            _morganaMode = MorganaMode.PhaseTransition;
            _morganaModeElapsed = 0f;
            _morganaTargetPhase = Mathf.Clamp(nextPhase, 2, 3);
            _morganaTransitionDuration = _morganaTargetPhase >= 3 ? MorganaPhase3TransSec : MorganaPhase2TransSec;
            _morganaTransitionBurstDone = false;
            _morganaStunTimer = 0f;
            _morganaStrikeStunLeft = 0f;
            _morganaAltarSealed = true;
            _altarTimer = 0f;
            if (_altarChargeSr != null) _altarChargeSr.enabled = false;

            ClearMorganaDuelHazards();
            ClearMorganaEclipseAnchors();
            ClearProjectiles();
            if (_enemies.Count > 0) ClearEnemies();

            _audio?.Play("boss_spawn");
            TriggerShake(0.28f, 0.24f);

            if (_morganaTargetPhase == 2)
            {
                ShowMorganaBanner(
                    CrimsonLoc.Pick("ACTE II", "ACT II", "ACTO II"),
                    CrimsonLoc.Pick("FUREUR DE LA LUNE NOIRE", "BLACK MOON FURY", "FURIA DE LA LUNA NEGRA"),
                    CrimsonLoc.Pick("RAYONS ROTATIFS  |  MIRAGES  |  VOL D'AMES", "ROTATING BEAMS  |  MIRAGES  |  SOUL STEAL", "RAYOS ROTATIVOS  |  ESPEJISMOS  |  ROBO DE ALMAS"),
                    MorganaPhase2TransSec,
                    2);
            }
            else
            {
                ShowMorganaBanner(
                    CrimsonLoc.Pick("ACTE III - CLIMAX", "ACT III - CLIMAX", "ACTO III - CLIMAX"),
                    CrimsonLoc.Pick("ECLIPSE TOTALE", "TOTAL ECLIPSE", "ECLIPSE TOTAL"),
                    CrimsonLoc.Pick("TEMPETE DE LANCES  |  COMETES  |  ONDES DE CHOC", "LANCE STORM  |  COMETS  |  SHOCKWAVES", "TORMENTA DE LANZAS  |  COMETAS  |  ONDAS DE CHOQUE"),
                    MorganaPhase3TransSec,
                    3);
            }
        }

        private void StartMorganaDefeatSequence()
        {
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
            _morganaEclipseBlend = Mathf.Min(_morganaEclipseBlend, 0.18f);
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
                MorganaDefeatSec,
                3);
        }
    }
}

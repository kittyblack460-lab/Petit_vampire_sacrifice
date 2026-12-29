using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // ANIMATION DE SACRIFICE AMELIOREE (RITUEL MULTI-PHASES)
        // =====================================================================
        public void SacrificeCrowd(bool atAltar)
        {
            int count = GetTotalGirls();
            if (count <= 0) return;
            if (!CanSacrificeAt(atAltar)) return;

            double comboMult = GetCrowdComboMult();
            double payout = GetCrowdSacrificeValue(atAltar);
            _teddyBonusSacrificeBlood = 0.0;
            CountActivePredators(out int activeHunters, out int activeWolves, out _, out _);
            bool wasHunted = (activeHunters + activeWolves) > 0 || _bossActive || IsMorganaDuelActive();
            _state.runSacrificeCount++;
            if (wasHunted)
            {
                _state.runHuntedSacrifices++;
                _state.lifetimeHuntedSacrifices++;
            }
            if (atAltar)
            {
                _state.lifetimeAltarSacrifices++;
                if (count > _state.bestAltarPackSize) _state.bestAltarPackSize = count;
            }
            Vector2 center = atAltar ? WorldConfig.AltarPos : _playerPos;

            for (int i = 0; i < GameCatalog.GirlTypes.Length; i++)
            {
                _state.sacrificedCounts[i] += _state.girlCounts[i];
                _state.girlCounts[i] = 0;
            }
            _state.lifetimeSacrificed += count;
            _altarTimer = 0f;
            _hunterHeat = CrimsonBalance.HasPact(_state, BloodPactFlags.PermanentHunt) ? 35f : 0f;
            _packWarningShownForCycle = false;
            _packCriticalWarningShownForCycle = false;
            NotifyHudSlotTriggered(2);

            bool cascadeEnabled = SacrificeAudioCascade.ShouldPlayForCount(count);
            SacrificeCascadePlan cascadePlan = cascadeEnabled ? SacrificeAudioCascade.BuildPlan(count) : null;
            if (cascadePlan == null) cascadeEnabled = false;

            List<GirlEntity> orderedFollowers = _followers;
            if (cascadeEnabled && _followers.Count > 1)
            {
                // Trie les filles de la plus proche a la plus eloignee de l'autel
                // pour un entonnoir naturel cale sur la montee grave -> aigu du clavecin.
                orderedFollowers = new List<GirlEntity>(_followers);
                orderedFollowers.Sort((a, b) =>
                {
                    float da = (a.Pos - center).sqrMagnitude;
                    float db = (b.Pos - center).sqrMagnitude;
                    return da.CompareTo(db);
                });
            }

            int totalGhosts = orderedFollowers.Count;
            for (int fIdx = 0; fIdx < totalGhosts; fIdx++)
            {
                GirlEntity f = orderedFollowers[fIdx];
                f.HeartIndicatorSr.enabled = false;
                if (f.TeddyIndicatorSr != null) f.TeddyIndicatorSr.enabled = false;
                Vector2 rel = f.Pos - center;
                float ang = Mathf.Atan2(rel.y, rel.x);
                float rad = Mathf.Max(0.8f, rel.magnitude);

                GameObject beamGo = new GameObject("SacrificeBeam");
                beamGo.transform.position = new Vector3(f.Pos.x, f.Pos.y, 0f);
                beamGo.transform.localScale = new Vector3(0.75f, 0.1f, 1f);
                SpriteRenderer beamSr = beamGo.AddComponent<SpriteRenderer>();
                beamSr.sprite = AltarVisualService.GetRitualBeamSprite();
                beamSr.sortingOrder = 5000;

                float ghostDur = cascadeEnabled
                    ? SacrificeAudioCascade.GetGhostArrivalTime(fIdx, totalGhosts, cascadePlan)
                    : 0.85f;
                float spinRad = cascadeEnabled
                    ? Mathf.Lerp(2.4f, 11.5f, Mathf.Clamp01((ghostDur - 0.18f) / 2.6f))
                    : 5.2f;

                _sacrificeGhosts.Add(new SacrificeGhost
                {
                    Girl = f,
                    Go = f.Go,
                    Sr = f.Sr,
                    BeamGo = beamGo,
                    BeamSr = beamSr,
                    CenterPos = center,
                    Angle = ang,
                    StartRadius = rad,
                    Elapsed = 0f,
                    Duration = ghostDur,
                    SpinTotalRad = spinRad
                });
            }
            _followers.Clear();

            GameObject sigilGo = new GameObject("RitualSigil");
            sigilGo.transform.position = new Vector3(center.x, center.y, 0f);
            SpriteRenderer sigilSr = sigilGo.AddComponent<SpriteRenderer>();
            sigilSr.sprite = AltarVisualService.GetRitualSealSprite();
            sigilSr.sortingOrder = -9950;
            sigilGo.transform.localScale = Vector3.one * 0.1f; // 144px / 18ppu = 8u diam (radius 4u) -> 0.1 = 0.4u radius

            float climaxTime = (cascadeEnabled && cascadePlan != null) ? cascadePlan.ClimaxTimeSec : 0.78f;
            float totalSigilDuration = climaxTime + 0.57f;

            RitualSigilFx ritual = new RitualSigilFx
            {
                Go = sigilGo,
                Sr = sigilSr,
                CenterPos = center,
                Elapsed = 0f,
                Duration = totalSigilDuration,
                ClimaxTime = climaxTime,
                ClimaxDone = false,
                PendingPayout = payout,
                AtAltar = atAltar,
                WasHunted = wasHunted,
                SacrificedCount = count,
                ComboMult = comboMult,
                CascadeEnabled = cascadeEnabled,
                CascadePlan = cascadePlan,
                CascadeNextAudioIdx = 0,
                CascadeNextVisualIdx = 0
            };
            _ritualFx.Add(ritual);

            if (!cascadeEnabled)
                _audio.Play("sacrifice_start");
            TriggerHapticSacrificeStart();
        }

        // Changement de decor pendant un sacrifice : les effets en cours prennent les images de la nouvelle map
        private void RefreshRitualSprites()
        {
            for (int i = 0; i < _ritualFx.Count; i++)
                _ritualFx[i].Sr.sprite = AltarVisualService.GetRitualSealSprite();
            for (int i = 0; i < _sacrificeGhosts.Count; i++)
                _sacrificeGhosts[i].BeamSr.sprite = AltarVisualService.GetRitualBeamSprite();
        }

        private void UpdateSacrificeAnimations(float dt)
        {
            for (int i = _sacrificeGhosts.Count - 1; i >= 0; i--)
            {
                SacrificeGhost g = _sacrificeGhosts[i];
                g.Elapsed += dt;
                float t = Mathf.Clamp01(g.Elapsed / g.Duration);

                bool duel = IsMorganaDuelActive(), calmDuel = duel && !IsMorganaStrikeShow();
                Vector2 pos;
                if (duel) PoseDuelGhost(g, t, calmDuel, out pos);
                else PoseSacrificeGhost(g, out pos);

                g.BeamGo.transform.position = new Vector3(pos.x, pos.y, 0f);
                if (calmDuel)
                {
                    g.BeamSr.enabled = false;
                }
                else
                {
                    g.BeamSr.enabled = true;
                    float beamHeight = Mathf.Sin(t * Mathf.PI) * (duel ? 3.8f : 1.25f); // une lueur qui monte du sceau, pas un rayon tombe du ciel
                    g.BeamGo.transform.localScale = new Vector3(Mathf.Lerp(0.9f, 0.2f, t), Mathf.Max(0.05f, beamHeight), 1f);
                    g.BeamSr.color = duel ? new Color(1f, 1f, 1f, 1f - t * 0.75f) : new Color(1f, 0.30f, 0.42f, 0.75f - t * 0.5f);
                }

                if (t >= 1f)
                {
                    if (!calmDuel)
                    {
                        _fx?.SpawnSoulWisp(pos, _playerPos + Vector2.up * 0.6f, GameCatalog.Hex("#fb7185"));
                    }

                    Destroy(g.Go);
                    Destroy(g.BeamGo);
                    _sacrificeGhosts.RemoveAt(i);
                }
            }

            for (int i = _ritualFx.Count - 1; i >= 0; i--)
            {
                RitualSigilFx fx = _ritualFx[i];
                fx.Elapsed += dt;
                float climaxAt = fx.ClimaxTime > 0.05f ? fx.ClimaxTime : 0.78f;
                float preT = Mathf.Clamp01(fx.Elapsed / climaxAt);
                float postT = Mathf.Clamp01((fx.Elapsed - climaxAt) / Mathf.Max(0.15f, fx.Duration - climaxAt));

                fx.Go.transform.Rotate(0f, 0f, -dt * (120f + preT * 260f));
                // GetAltarSigilSprite(true) has 144px/18ppu = 8u diameter (4u radius), so divide target radius by 4f
                float sigilRadius = !fx.ClimaxDone
                    ? Mathf.Lerp(0.4f, 4.4f, Mathf.Sqrt(preT))
                    : Mathf.Lerp(4.4f, 5.5f, postT);
                fx.Go.transform.localScale = Vector3.one * (sigilRadius / 4f);
                bool calmDuelSigil = IsMorganaDuelActive() && !IsMorganaStrikeShow();
                if (calmDuelSigil)
                {
                    fx.Sr.enabled = false;
                }
                else
                {
                    fx.Sr.enabled = true;
                    Color seal = IsMorganaDuelActive() ? Color.white : new Color(1f, 0.32f, 0.85f); // le sceau du rituel est orange : ramene au rouge
                    fx.Sr.color = new Color(seal.r, seal.g, seal.b, !fx.ClimaxDone ? 0.92f : Mathf.Lerp(0.92f, 0f, postT));
                }

                if (fx.CascadeEnabled && !fx.ClimaxDone && fx.CascadePlan != null && fx.CascadePlan.Events != null)
                {
                    List<SacrificeCascadeEvent> events = fx.CascadePlan.Events;

                    // 1. Planification audio a l'echantillon (lookahead 75 ms via PlayScheduled)
                    // En pause (ralenti x0.02), on attend la reprise pour ne pas avancer la partition.
                    if (!_paused && Time.timeScale > 0.15f)
                    {
                        const float AudioLookaheadSec = 0.075f;
                        while (fx.CascadeNextAudioIdx < events.Count
                            && events[fx.CascadeNextAudioIdx].TimeSec <= fx.Elapsed + AudioLookaheadSec)
                        {
                            SacrificeCascadeEvent ev = events[fx.CascadeNextAudioIdx];
                            double delay = System.Math.Max(0.0, (ev.TimeSec - fx.Elapsed) / System.Math.Max(0.25, Time.timeScale));
                            Vector2 soundPos = fx.CenterPos + new Vector2(ev.PanOffsetWorldX, 0f);
                            _audio?.ScheduleSacrificeHarp(ev.ScaleIndex, delay, ev.Volume, soundPos);

                            if (ev.OctaveSupportIdx >= 0)
                            {
                                _audio?.ScheduleSacrificeHarp(
                                    ev.OctaveSupportIdx,
                                    delay + 0.008,
                                    ev.Volume * 0.84f,
                                    fx.CenterPos - new Vector2(ev.PanOffsetWorldX * 0.6f, 0f));
                            }

                            if (ev.IsGrandFinal)
                            {
                                _audio?.ScheduleSacrificeHarp(
                                    Mathf.Clamp(ev.ScaleIndex - 3, 0, 28),
                                    delay + 0.014,
                                    ev.Volume * 0.82f,
                                    fx.CenterPos);
                                _audio?.ScheduleSacrificeHarp(
                                    Mathf.Clamp(ev.ScaleIndex + 2, 0, 28),
                                    delay + 0.020,
                                    ev.Volume * 0.86f,
                                    fx.CenterPos + new Vector2(2.6f, 0f));
                            }

                            if (ev.BellVariantIndex >= 0)
                            {
                                _audio?.ScheduleSacrificeBell(
                                    ev.BellVariantIndex,
                                    delay + 0.004,
                                    Mathf.Clamp(ev.Volume * 0.85f, 0.55f, 1.0f),
                                    fx.CenterPos);
                            }

                            fx.CascadeNextAudioIdx++;
                        }
                    }

                    // 2. Effets visuels d'autel cales sur l'instant exact d'arrivee de chaque fille
                    while (fx.CascadeNextVisualIdx < events.Count && fx.Elapsed >= events[fx.CascadeNextVisualIdx].TimeSec)
                    {
                        if (!calmDuelSigil)
                        {
                            float sparkFrac = events.Count > 1 ? fx.CascadeNextVisualIdx / (float)(events.Count - 1) : 0.5f;
                            Color sparkColor = Color.Lerp(GameCatalog.Hex("#fb7185"), GameCatalog.Hex("#e11d48"), sparkFrac);
                            SpawnParticle(
                                fx.CenterPos + UnityEngine.Random.insideUnitCircle * 0.55f,
                                new Vector2(UnityEngine.Random.Range(-1.1f, 1.1f), UnityEngine.Random.Range(1.4f, 2.8f)),
                                0.34f,
                                sparkColor,
                                ParticleKind.BloodOrb,
                                0.52f);
                        }
                        fx.CascadeNextVisualIdx++;
                    }
                }

                if (!fx.ClimaxDone && fx.Elapsed >= climaxAt)
                {
                    fx.ClimaxDone = true;
                    _state.blood += fx.PendingPayout;
                    _state.runBlood += fx.PendingPayout;
                    _state.lifetimeBlood += fx.PendingPayout;
                    if (_state.runBlood > _state.bestRunBlood)
                        _state.bestRunBlood = _state.runBlood;
                    if (fx.PendingPayout > _state.bestSingleSacrifice)
                        _state.bestSingleSacrifice = fx.PendingPayout;

                    OnBossSacrificeTriggered(fx.SacrificedCount, fx.AtAltar);
                    OnMorganaSacrificeTriggered(fx.SacrificedCount, fx.AtAltar, fx.CenterPos);
                    int retreatedEnemies = DisperseEnemiesAfterSacrifice(fx.SacrificedCount, fx.AtAltar, fx.CenterPos);
                    NotifyTutorialSacrificed();
                    NotifyMissionEvent(MissionEventType.SacrificeDone, fx.SacrificedCount);
                    TelemetryOnSacrifice(fx.SacrificedCount, fx.PendingPayout, fx.AtAltar, fx.WasHunted);

                    SacrificeImpactProfile impact = SacrificeImpactCalculator.Evaluate(fx.SacrificedCount, fx.AtAltar);
                    TriggerShake(impact.ShakeDuration, impact.ShakeIntensity);
                    if (impact.AftershockDelay > 0f && impact.AftershockIntensity > 0f)
                    {
                        _sacrificeAftershockTimer = impact.AftershockDelay;
                        _sacrificeAftershockIntensity = impact.AftershockIntensity;
                    }
                    TriggerSacrificeCameraZoomPunch(impact.CameraZoomFactor, impact.CameraZoomDuration);
                    TriggerSacrificeHitstop(impact.HitstopDuration, impact.HitstopTimeScale);
                    TriggerHapticSacrifice(fx.SacrificedCount);
                    bool inMorganaDuel = IsMorganaDuelActive() && !IsMorganaStrikeShow();
                    if (!inMorganaDuel)
                        _crimsonFlashAlpha = Mathf.Max(_crimsonFlashAlpha, impact.FlashAlpha);
                    if (IsMorganaDuelActive())
                    {
                        _fx?.SpawnSacrificeClimax(fx.CenterPos, fx.SacrificedCount, fx.AtAltar, true); // en duel, la colonne de sang fait le spectacle
                        if (!inMorganaDuel)
                            SpawnParticle(fx.CenterPos + Vector2.up * 1.1f, new Vector2(0f, -1.6f), 0.65f, Color.white, ParticleKind.FangBite, 1.35f);
                    }
                    else
                        _sacrificeShow.Play(transform, fx.CenterPos, fx.SacrificedCount, impact.WaveRadius);

                    if (_state.moonTimeLeft <= 0f)
                    {
                        float chargePerGirl = CrimsonBalance.CalcMoonChargePerSacrifice(_state);
                        _state.moonCharge = Mathf.Min(100f, _state.moonCharge + fx.SacrificedCount * chargePerGirl);
                        if (_state.moonCharge >= 100f)
                        {
                            _state.moonCharge = 100f;
                            _state.moonTimeLeft = 18f;
                            _state.lifetimeBloodMoons++;
                            TelemetryOnBloodMoonStarted();
                            _audio.Play("moon");
                            ShowToast(CrimsonLoc.Pick("LUNE DE SANG (FRENESIE) ! x2 Sang & Vitesse, mais les Loups s'enragent (18s) !", "BLOOD MOON FRENZY! x2 Blood & Speed, but Werewolves go berserk (18s)!", "LUNA DE SANGRE (FRENESI)! x2 Sangre y Velocidad, pero los Lobos se enfurecen (18s)!"));
                            NotifyMissionEvent(MissionEventType.BloodMoonStarted, 1.0);
                        }
                        else
                        {
                            _audio.Play(impact.SfxKey);
                        }
                    }
                    else
                    {
                        _audio.Play(impact.SfxKey);
                    }

                    if (fx.AtAltar || Vector2.Distance(fx.CenterPos, WorldConfig.AltarPos) <= WorldConfig.AltarRadius + 4.5f)
                    {
                        _altarGroundMemory?.RecordSacrifice(WorldConfig.AltarPos, impact);
                        _state.runAltarMemoryMinor = Mathf.Min(
                            AltarGroundMemoryService.MaxGroundMarks,
                            _state.runAltarMemoryMinor + impact.GroundPetalCount + impact.GroundRuneCount);
                        _state.runAltarMemoryMajor = Mathf.Min(12, _state.runAltarMemoryMajor + impact.GroundMajorSealCount);
                        _state.runAltarMemoryEclipse = Mathf.Min(6, _state.runAltarMemoryEclipse + impact.GroundEclipseGlyphCount);
                    }
                    _altarGroundMemory?.TriggerSacrificeSurge(impact.Tier);

                    string tierBanner = impact.GetLocalizedTierBanner();
                    if (!string.IsNullOrEmpty(tierBanner))
                        SpawnFloatLabel(_playerPos + Vector2.up * 2.55f, tierBanner, impact.BannerColor);

                    string comboTag = fx.ComboMult >= 1.25
                        ? $" (COMBO x{fx.ComboMult:0.0}!)"
                        : "";
                    string tag = comboTag
                        + (fx.AtAltar ? CrimsonLoc.Pick(" (AUTEL +50%)", " (ALTAR +50%)", " (ALTAR +50%)") : "")
                        + (fx.WasHunted ? CrimsonLoc.Pick(" (TRAQUE !)", " (HUNTED!)", " (CAZADO!)") : "");
                    string retreatTag = retreatedEnemies > 0
                        ? CrimsonLoc.Pick6(
                            $" | {retreatedEnemies} ennemi(s) quittent le campus !",
                            $" | {retreatedEnemies} enemy(s) leave campus!",
                            $" | {retreatedEnemies} enemigo(s) se retiran!",
                            $" | {retreatedEnemies} Feind(e) verlassen den Campus!",
                            $" | {retreatedEnemies} nemico(i) lasciano il campus!",
                            $" | {retreatedEnemies} inimigo(s) deixam o campus!")
                        : "";
                    SpawnFloatLabel(_playerPos + Vector2.up * 1.8f, "+" + GameCatalog.FormatNumber(fx.PendingPayout) + " " + T("Sang").ToUpperInvariant() + tag, GameCatalog.Hex("#fda4af"));
                    ShowToast(CrimsonLoc.Pick6(
                        $"{fx.SacrificedCount} fidele(s) sacrifiee(s) : +{GameCatalog.FormatNumber(fx.PendingPayout)} Sang{tag}{retreatTag}",
                        $"{fx.SacrificedCount} follower(s) sacrificed: +{GameCatalog.FormatNumber(fx.PendingPayout)} Blood{tag}{retreatTag}",
                        $"{fx.SacrificedCount} fiel(es) sacrificado(s): +{GameCatalog.FormatNumber(fx.PendingPayout)} Sangre{tag}{retreatTag}",
                        $"{fx.SacrificedCount} Anhangerin(nen) geopfert: +{GameCatalog.FormatNumber(fx.PendingPayout)} Blut{tag}{retreatTag}",
                        $"{fx.SacrificedCount} seguace(i) sacrificati: +{GameCatalog.FormatNumber(fx.PendingPayout)} Sangue{tag}{retreatTag}",
                        $"{fx.SacrificedCount} fiel(eis) sacrificado(s): +{GameCatalog.FormatNumber(fx.PendingPayout)} Sangue{tag}{retreatTag}"));
                    SaveGame(false);
                }

                if (fx.Elapsed >= fx.Duration)
                {
                    Destroy(fx.Go);
                    _ritualFx.RemoveAt(i);
                }
            }
            UpdateSacrificeShow(dt);
        }
    }
}

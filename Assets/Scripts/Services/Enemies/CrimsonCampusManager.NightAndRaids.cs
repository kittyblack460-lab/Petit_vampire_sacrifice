using System;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // PALIERS DE NUIT (MINUIT -> 2H -> 4H -> PRE-AUBE) & BATTUES INQUISITION
        // =====================================================================
        private int _currentNightPhase;
        private float _inquisitionRaidTimeLeft;
        private float _inquisitionRaidCooldown;
        private bool _raidEverTriggeredThisRun;

        private void ResetNightAndRaidsState()
        {
            _currentNightPhase = CrimsonBalance.CalcNightPhase(_state);
            _inquisitionRaidTimeLeft = 0f;
            _inquisitionRaidCooldown = 25f; // 1ere battue ~25s apres l'arrivee a 2h00 (~5:25)
            _raidEverTriggeredThisRun = false;
        }

        private int GetCurrentNightPhase()
        {
            return _currentNightPhase;
        }

        private float GetNightAttackIntervalMult()
        {
            return CrimsonBalance.CalcNightAttackIntervalMult(_currentNightPhase);
        }

        private bool IsInquisitionRaidActive()
        {
            return _inquisitionRaidTimeLeft > 0f;
        }

        private void UpdateNightEscalationAndRaids(float dt)
        {
            if (_state == null) return;

            if (IsPeacefulEternalNightActive())
            {
                _currentNightPhase = 0;
                _inquisitionRaidTimeLeft = 0f;
                return;
            }

            int nextPhase = CrimsonBalance.CalcNightPhase(_state);
            if (nextPhase > _currentNightPhase)
            {
                _currentNightPhase = nextPhase;
                TelemetryOnNightPhaseChanged(_currentNightPhase);
                _audio?.Play("threat_up");
                TriggerShake(0.18f, 0.22f);

                string phaseLabel = CrimsonBalance.GetNightPhaseFullLabel(_currentNightPhase);
                if (_currentNightPhase == 1)
                {
                    ShowToast(CrimsonLoc.Pick6(
                        $"{phaseLabel} ! Attaques ennemies accelerees & Battues de l'Inquisition actives.",
                        $"{phaseLabel}! Faster enemy attacks & Inquisition Raids unlocked.",
                        $"{phaseLabel}! Ataques enemigos mas rapidos y Batidas de la Inquisicion activas.",
                        $"{phaseLabel}! Feinde greifen schneller an & Razzien der Inquisition beginnen.",
                        $"{phaseLabel}! Attacchi nemici piu veloci e Retate dell'Inquisizione attive.",
                        $"{phaseLabel}! Ataques inimigos mais rapidos e Batidas da Inquisicao ativas."));
                    if (!_raidEverTriggeredThisRun)
                        _inquisitionRaidCooldown = Mathf.Min(_inquisitionRaidCooldown, 25f);
                }
                else if (_currentNightPhase == 2)
                {
                    ShowToast(CrimsonLoc.Pick6(
                        $"{phaseLabel} ! Ennemis plus vifs et projecteurs solaires en alerte !",
                        $"{phaseLabel}! Enemies strike faster and solar spotlights activate!",
                        $"{phaseLabel}! Enemigos mas rapidos y focos solares en alerta!",
                        $"{phaseLabel}! Schnellere Feinde und Sonnenscheinwerfer im Einsatz!",
                        $"{phaseLabel}! Nemici piu rapidi e riflettori solari in allerta!",
                        $"{phaseLabel}! Inimigos mais rapidos e holofotes solares em alerta!"));
                    if (_inquisitionRaidTimeLeft <= 0f)
                        _inquisitionRaidCooldown = Mathf.Min(_inquisitionRaidCooldown, 14f);
                }
                else if (_currentNightPhase >= 3)
                {
                    ShowToast(CrimsonLoc.Pick6(
                        $"{phaseLabel} ! L'Inquisition deploie toutes ses forces avant le jour !",
                        $"{phaseLabel}! The Inquisition unleashes full force before sunrise!",
                        $"{phaseLabel}! La Inquisicion despliega toda su fuerza antes del alba!",
                        $"{phaseLabel}! Die Inquisition setzt vor Sonnenaufgang alle Krafte ein!",
                        $"{phaseLabel}! L'Inquisizione schiera tutte le sue forze prima dell'alba!",
                        $"{phaseLabel}! A Inquisicao usa toda a sua forca antes do amanhecer!"));
                    if (_inquisitionRaidTimeLeft <= 0f)
                        _inquisitionRaidCooldown = Mathf.Min(_inquisitionRaidCooldown, 10f);
                }
            }
            else if (nextPhase < _currentNightPhase)
            {
                _currentNightPhase = nextPhase;
            }

            // Pas de Battue pendant le tutoriel initial, un duel de Boss ou le duel final de Morgana
            if (IsTutorialSafePhase() || _bossActive || IsMorganaDuelActive())
            {
                _inquisitionRaidTimeLeft = 0f;
                return;
            }

            // Battue en cours (20s)
            if (_inquisitionRaidTimeLeft > 0f)
            {
                _inquisitionRaidTimeLeft = Mathf.Max(0f, _inquisitionRaidTimeLeft - dt);
                if (_inquisitionRaidTimeLeft <= 0f)
                {
                    EndInquisitionRaid();
                }
                return;
            }

            // Declenchement des Battues a partir de 2h00 ou si le joueur devient tres puissant (Rang 3+ apres 2m30)
            bool powerRaidUnlocked = CrimsonBalance.CalcVampireRank(_state) >= 3 && _state.runSurvivalTimeSec >= 150f;
            bool canTriggerRaid = !IsPlayerClimbingOrDropping() && (CrimsonBalance.CalcNightPhase(_state) >= 1 || powerRaidUnlocked);
            if (!canTriggerRaid) return;

            _inquisitionRaidCooldown -= dt;
            if (_inquisitionRaidCooldown <= 0f)
            {
                StartInquisitionRaid();
            }
        }

        private void StartInquisitionRaid()
        {
            _raidEverTriggeredThisRun = true;
            _inquisitionRaidTimeLeft = CrimsonNightPactBalance.InquisitionRaidDurationSec;
            int raidPhase = Math.Max(1, CrimsonBalance.CalcNightPhase(_state));
            int rank = CrimsonBalance.CalcVampireRank(_state);
            int highRankTier = CrimsonBalance.CalcHighRankDifficultyTier(rank);
            bool fastDawn = CrimsonBalance.HasPact(_state, BloodPactFlags.FastDawn);
            bool permHunt = CrimsonBalance.HasPact(_state, BloodPactFlags.PermanentHunt);
            float rankCdMult = highRankTier >= 2 ? 0.78f : (highRankTier == 1 ? 0.88f : 1.0f);
            _inquisitionRaidCooldown = Mathf.Max(55f, CrimsonBalance.CalcInquisitionRaidCooldown(raidPhase, fastDawn, permHunt) * rankCdMult);

            // Centre d'encerclement : entre la cour centrale (Autel) et le joueur
            Vector2 center = Vector2.Lerp(WorldConfig.AltarPos, _playerPos, 0.55f);

            float survivalTime = Mathf.Max(0f, _state.runSurvivalTimeSec);
            bool allowAlphaInRaid = CrimsonBalance.ShouldSpawnAlphaWerewolf(_state, GetTotalGirls(), IsNgPlusMapActive());
            EnemyKind[] squad;
            if (highRankTier >= 2 || raidPhase >= 2 || survivalTime >= 360f)
            {
                // Escouade equilibree : au maximum 1 Chasseur, 1 Exorciste, 1 Loup Alpha (si > 15 filles) + Loups
                squad = new[]
                {
                    EnemyKind.HunterElite,
                    EnemyKind.Exorcist,
                    allowAlphaInRaid ? EnemyKind.WerewolfAlpha : EnemyKind.Werewolf,
                    EnemyKind.Werewolf
                };
            }
            else
            {
                squad = new[] { EnemyKind.HunterElite, EnemyKind.Werewolf, EnemyKind.Werewolf };
            }

            int maxTotal = CrimsonBalance.CalcMaxTotalEnemies(_state, true, GetTotalGirls(), IsNgPlusMapActive());
            int spawned = 0;
            float baseAngle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            for (int i = 0; i < squad.Length; i++)
            {
                if (CountActiveNonRetreatingEnemies() >= maxTotal) break;
                EnemyKind k = squad[i];
                if (!IsUnderStrictRosterCap(k))
                {
                    // Si le slot unique (Pretre/Chasseur/Chef Loup) est deja pris, complete avec un Loup-Garou
                    k = EnemyKind.Werewolf;
                }
                float ang = baseAngle + (i * Mathf.PI * 2f / squad.Length);
                Vector2 pos = FindEncirclementSpawnPos(center, ang, 14.5f);
                SpawnEnemyAt(k, pos, CrimsonNightPactBalance.InquisitionRaidDurationSec + 0.5f, true, true);
                spawned++;
            }

            _audio?.Play("raid_horn");
            _fx?.TriggerRaidStartLightning();
            TelemetryOnRaidStarted(_currentNightPhase, spawned);
            TriggerShake(0.24f, 0.28f);
            _crimsonFlashAlpha = Mathf.Max(_crimsonFlashAlpha, 0.26f);
            ShowToast(CrimsonLoc.Pick(
                "BATTUE DE L'INQUISITION (20s) ! Une escouade encercle la cour !",
                "INQUISITION RAID (20s)! A coordinated squad surrounds the courtyard!",
                "BATIDA DE LA INQUISICION (20s)! Un escuadron rodea el patio!"));
        }

        private Vector2 FindEncirclementSpawnPos(Vector2 center, float targetAngle, float radius)
        {
            bool sanctuaryActive = IsAltarSanctuaryActive();
            for (int attempt = 0; attempt < 16; attempt++)
            {
                float a = targetAngle + (attempt == 0 ? 0f : ((attempt % 2 == 0 ? 1f : -1f) * (attempt / 2) * 0.22f));
                float r = radius + (attempt > 6 ? 2.2f : 0f);
                Vector2 cand = center + new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
                cand.x = Mathf.Clamp(cand.x, WorldConfig.BorderPad + 1.5f, WorldConfig.WorldW - WorldConfig.BorderPad - 1.5f);
                cand.y = Mathf.Clamp(cand.y, WorldConfig.BorderPad + 1.5f, WorldConfig.WorldH - WorldConfig.BorderPad - 1.5f);
                if (!IsPointBlocked(cand.x, cand.y, 0.9f)
                    && Vector2.Distance(cand, _playerPos) >= 8.5f
                    && (!sanctuaryActive || Vector2.Distance(cand, WorldConfig.AltarPos) > AltarEnemyBarrierRadius + 1.8f))
                {
                    return cand;
                }
            }
            return _playerPos + new Vector2(Mathf.Cos(targetAngle) * 14f, Mathf.Sin(targetAngle) * 14f);
        }

        private void EndInquisitionRaid()
        {
            const float keepAttackingDistSq = 5.5f * 5.5f;
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e == null || !e.IsRaidUnit || e.Kind == EnemyKind.Varehim || e.IsRetreating) continue;
                // Ne jamais annuler une attaque/bond de raid deja engage pres du joueur
                if (e.LungeActive > 0f || e.TelegraphTimer > 0f || (e.Pos - _playerPos).sqrMagnitude < keepAttackingDistSq)
                    e.PendingRaidRetreat = true;
                else
                    StartEnemyRetreat(e, false);
            }

            if (!_isDead)
            {
                TelemetryOnRaidSurvived();
                _audio?.Play("raid_survived");
                double bonus = Math.Round(Math.Max(45.0, 60.0 * GetBloodMultiplier()));
                _state.blood += bonus;
                _state.runBlood += bonus;
                _state.lifetimeBlood += bonus;
                if (_state.runBlood > _state.bestRunBlood)
                    _state.bestRunBlood = _state.runBlood;

                SpawnFloatLabel(
                    _playerPos + Vector2.up * 1.9f,
                    CrimsonLoc.Pick6($"BATTUE SURVECUE ! +{GameCatalog.FormatNumber(bonus)}", $"RAID SURVIVED! +{GameCatalog.FormatNumber(bonus)}", $"BATIDA SUPERADA! +{GameCatalog.FormatNumber(bonus)}", $"RAZZIA UBERLEBT! +{GameCatalog.FormatNumber(bonus)}", $"RETATA SUPERATA! +{GameCatalog.FormatNumber(bonus)}", $"BATIDA SUPERADA! +{GameCatalog.FormatNumber(bonus)}"),
                    GameCatalog.Hex("#f2cc72"));
                ShowToast(CrimsonLoc.Pick6(
                    $"L'escouade de l'Inquisition se replie ! (+{GameCatalog.FormatNumber(bonus)} Sang)",
                    $"The Inquisition raid withdraws! (+{GameCatalog.FormatNumber(bonus)} Blood)",
                    $"La batida de la Inquisicion se retira! (+{GameCatalog.FormatNumber(bonus)} Sangre)",
                    $"Die Inquisition zieht sich zuruck! (+{GameCatalog.FormatNumber(bonus)} Blut)",
                    $"La squadra dell'Inquisizione si ritira! (+{GameCatalog.FormatNumber(bonus)} Sangue)",
                    $"O esquadrao da Inquisicao recua! (+{GameCatalog.FormatNumber(bonus)} Sangue)"));
            }
        }

        private void DrawInquisitionRaidBanner(float cx, float y)
        {
            if (!IsInquisitionRaidActive() || _bossActive || IsPeacefulEternalNightActive() || IsMorganaDuelActive()) return;

            float pulse = 0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 8.5f);
            float w = 274f;
            float h = 24f;
            Rect r = new Rect(cx - w * 0.5f, y, w, h);

            Color prev = GUI.color;
            GUI.color = new Color(1f, 0.85f + 0.15f * pulse, 0.85f + 0.15f * pulse, 0.96f);
            GUI.Box(r, GUIContent.none, _alertBannerStyle);

            Color accent = GameCatalog.Hex("#f2cc72");
            GUI.color = new Color(accent.r, accent.g, accent.b, pulse);
            GUI.DrawTexture(new Rect(r.x + 2f, r.y + 2f, 3f, r.height - 4f), _whiteTex);
            GUI.DrawTexture(new Rect(r.xMax - 5f, r.y + 2f, 3f, r.height - 4f), _whiteTex);

            GUI.color = Color.white;
            Texture2D icon = PixelSpriteFactory.GetUiIcon("hunter");
            if (icon != null)
                GUI.DrawTexture(new Rect(r.x + 8f, r.y + 4f, 16f, 16f), icon);

            GUI.color = GameCatalog.Hex("#fde047");
            string lbl = CrimsonLoc.Pick6(
                $"BATTUE INQUISITION  {_inquisitionRaidTimeLeft:0.0}s",
                $"INQUISITION RAID  {_inquisitionRaidTimeLeft:0.0}s",
                $"BATIDA INQUISICION  {_inquisitionRaidTimeLeft:0.0}s",
                $"RAZZIA DER INQUISITION  {_inquisitionRaidTimeLeft:0.0}s",
                $"RETATA INQUISIZIONE  {_inquisitionRaidTimeLeft:0.0}s",
                $"BATIDA DA INQUISICAO  {_inquisitionRaidTimeLeft:0.0}s");
            GUI.Label(new Rect(r.x + 26f, r.y + 2f, r.width - 34f, r.height - 4f), lbl, _keyStyle);
            GUI.color = prev;
        }
    }
}

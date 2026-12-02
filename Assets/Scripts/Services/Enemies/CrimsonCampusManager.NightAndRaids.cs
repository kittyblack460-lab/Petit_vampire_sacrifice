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
            _inquisitionRaidCooldown = 14f; // 1ere battue 14s apres l'arrivee a 2h00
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

            if (_state.eternalNightAchieved)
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
                    ShowToast(CrimsonLoc.Pick(
                        $"{phaseLabel} ! Attaques ennemies accelerees & Battues de l'Inquisition actives.",
                        $"{phaseLabel}! Faster enemy attacks & Inquisition Raids unlocked.",
                        $"{phaseLabel}! Ataques enemigos mas rapidos y Batidas de la Inquisicion activas."));
                    if (!_raidEverTriggeredThisRun)
                        _inquisitionRaidCooldown = Mathf.Min(_inquisitionRaidCooldown, 12f);
                }
                else if (_currentNightPhase == 2)
                {
                    ShowToast(CrimsonLoc.Pick(
                        $"{phaseLabel} ! Ennemis plus vifs et projecteurs solaires en alerte !",
                        $"{phaseLabel}! Enemies strike faster and solar spotlights activate!",
                        $"{phaseLabel}! Enemigos mas rapidos y focos solares en alerta!"));
                    if (_inquisitionRaidTimeLeft <= 0f)
                        _inquisitionRaidCooldown = Mathf.Min(_inquisitionRaidCooldown, 6f);
                }
                else if (_currentNightPhase >= 3)
                {
                    ShowToast(CrimsonLoc.Pick(
                        $"{phaseLabel} ! L'Inquisition deploie toutes ses forces avant le jour !",
                        $"{phaseLabel}! The Inquisition unleashes full force before sunrise!",
                        $"{phaseLabel}! La Inquisicion despliega toda su fuerza antes del alba!"));
                    if (_inquisitionRaidTimeLeft <= 0f)
                        _inquisitionRaidCooldown = Mathf.Min(_inquisitionRaidCooldown, 4f);
                }
            }
            else if (nextPhase < _currentNightPhase)
            {
                _currentNightPhase = nextPhase;
            }

            // Pas de Battue pendant le tutoriel initial ou un duel de Boss
            if (IsTutorialSafePhase() || _bossActive)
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

            // Declenchement des Battues des le Rang 2+, 2h00 (phase >= 1), ou Pacte Traque Permanente apres 45s (jamais en arbre)
            int rank = CrimsonBalance.CalcVampireRank(_state);
            bool canTriggerRaid = !IsPlayerClimbingOrDropping() && (_currentNightPhase >= 1
                || rank >= 2
                || (CrimsonBalance.HasPact(_state, BloodPactFlags.PermanentHunt) && _state.runSurvivalTimeSec >= 45f));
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
            int rank = CrimsonBalance.CalcVampireRank(_state);
            int effectivePhase = Math.Max(_currentNightPhase, Math.Min(3, rank - 1));
            bool fastDawn = CrimsonBalance.HasPact(_state, BloodPactFlags.FastDawn);
            bool permHunt = CrimsonBalance.HasPact(_state, BloodPactFlags.PermanentHunt);
            float baseCd = CrimsonBalance.CalcInquisitionRaidCooldown(effectivePhase, fastDawn, permHunt);
            _inquisitionRaidCooldown = Mathf.Max(42f, baseCd * (rank >= 3 ? 0.88f : 1f));

            // Centre d'encerclement : entre la cour centrale (Autel) et le joueur
            Vector2 center = Vector2.Lerp(WorldConfig.AltarPos, _playerPos, 0.55f);

            EnemyKind[] squad;
            if (rank >= 4)
            {
                squad = new[] { EnemyKind.HunterElite, EnemyKind.WerewolfAlpha, EnemyKind.PackHound, EnemyKind.Exorcist, EnemyKind.Hunter };
            }
            else if (effectivePhase >= 3)
            {
                squad = new[] { EnemyKind.HunterElite, EnemyKind.PackHound, EnemyKind.Exorcist, EnemyKind.Hunter };
            }
            else if (effectivePhase == 2)
            {
                squad = new[] { EnemyKind.HunterElite, EnemyKind.PackHound, EnemyKind.Exorcist };
            }
            else
            {
                squad = new[] { EnemyKind.Hunter, EnemyKind.PackHound, EnemyKind.Exorcist };
            }

            float baseAngle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            for (int i = 0; i < squad.Length; i++)
            {
                float ang = baseAngle + (i * Mathf.PI * 2f / squad.Length);
                Vector2 pos = FindEncirclementSpawnPos(center, ang, 14.5f);
                SpawnEnemyAt(squad[i], pos, CrimsonNightPactBalance.InquisitionRaidDurationSec + 0.5f, true, true);
            }

            _audio?.Play("hunter_alert");
            TelemetryOnRaidStarted(_currentNightPhase, squad.Length);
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
            for (int i = 0; i < _enemies.Count; i++)
            {
                if (_enemies[i].IsRaidUnit && _enemies[i].LifeLeft > 1.2f)
                    _enemies[i].LifeLeft = 1.2f;
            }

            if (!_isDead)
            {
                TelemetryOnRaidSurvived();
                double bonus = Math.Round(Math.Max(45.0, 60.0 * GetBloodMultiplier()));
                _state.blood += bonus;
                _state.runBlood += bonus;
                _state.lifetimeBlood += bonus;
                if (_state.runBlood > _state.bestRunBlood)
                    _state.bestRunBlood = _state.runBlood;

                SpawnFloatLabel(
                    _playerPos + Vector2.up * 1.9f,
                    CrimsonLoc.Pick($"BATTUE SURVECUE ! +{GameCatalog.FormatNumber(bonus)}", $"RAID SURVIVED! +{GameCatalog.FormatNumber(bonus)}", $"BATIDA SUPERADA! +{GameCatalog.FormatNumber(bonus)}"),
                    GameCatalog.Hex("#f2cc72"));
                ShowToast(CrimsonLoc.Pick(
                    $"L'escouade de l'Inquisition se replie ! (+{GameCatalog.FormatNumber(bonus)} Sang)",
                    $"The Inquisition raid withdraws! (+{GameCatalog.FormatNumber(bonus)} Blood)",
                    $"La batida de la Inquisicion se retira! (+{GameCatalog.FormatNumber(bonus)} Sangre)"));
            }
        }

        private void DrawInquisitionRaidBanner(float cx, float y)
        {
            if (!IsInquisitionRaidActive() || _bossActive || _state.eternalNightAchieved) return;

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
            string lbl = CrimsonLoc.Pick(
                $"BATTUE INQUISITION  {_inquisitionRaidTimeLeft:0.0}s",
                $"INQUISITION RAID  {_inquisitionRaidTimeLeft:0.0}s",
                $"BATIDA INQUISICION  {_inquisitionRaidTimeLeft:0.0}s");
            GUI.Label(new Rect(r.x + 26f, r.y + 2f, r.width - 34f, r.height - 4f), lbl, _keyStyle);
            GUI.color = prev;
        }
    }
}

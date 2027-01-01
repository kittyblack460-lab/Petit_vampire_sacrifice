using System;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // MISSIONS DE CAMPAGNE (30) & CONTRATS DE RUN RENOUVELABLES
        // =====================================================================
        private float _missionBannerTimer;
        private string _missionBannerTitle = "";
        private string _missionBannerReward = "";
        private float _missionPollAccum;
        private int _missionSubTab;
        private int _missionChapter = 1;

        private bool _missionStylesInit;
        private GUIStyle _missionTrackerTitleStyle;
        private GUIStyle _missionTrackerSubStyle;
        private GUIStyle _missionTrackerRightStyle;
        private GUIStyle _missionBannerTitleStyle;
        private GUIStyle _missionBannerSubStyle;

        private void EnsureMissionStyles()
        {
            if (_missionStylesInit || !_stylesInit) return;
            _missionStylesInit = true;

            _missionTrackerTitleStyle = new GUIStyle(_keyStyle)
            {
                fontSize = 11,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false
            };

            _missionTrackerSubStyle = new GUIStyle(_keyStyle)
            {
                fontSize = 10,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false
            };

            _missionTrackerRightStyle = new GUIStyle(_keyStyle)
            {
                fontSize = 10,
                alignment = TextAnchor.MiddleRight,
                wordWrap = false
            };

            _missionBannerTitleStyle = new GUIStyle(_centerBoldStyle)
            {
                fontSize = 13,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false
            };
            _missionBannerTitleStyle.normal.textColor = GameCatalog.Hex("#f2cc72");

            _missionBannerSubStyle = new GUIStyle(_smallStyle)
            {
                fontSize = 11,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false
            };
            _missionBannerSubStyle.normal.textColor = GameCatalog.Hex("#f5e6e8");
        }

        private void InitMissions()
        {
            _missionBannerTimer = 0f;
            _missionBannerTitle = "";
            _missionBannerReward = "";
            _missionPollAccum = 0f;

            if (_state == null) return;

            if (_state.activeContractTarget <= 0 || _state.activeContractType < 0 || _state.activeContractType > 3)
                RollNextRunContract(false);

            EvaluateStoryMissions(true);
        }

        private void UpdateMissions(float dt)
        {
            // Attend la fin de la carte-titre de Morgana (meme zone d'ecran)
            if (_missionBannerTimer > 0f && _morganaBannerTimer <= 0f)
                _missionBannerTimer = Mathf.Max(0f, _missionBannerTimer - dt);

            if (_state == null) return;

            _missionPollAccum += dt;
            if (_missionPollAccum >= 0.5f)
            {
                _missionPollAccum = 0f;
                EvaluateStoryMissions(false);
            }
        }

        private void NotifyMissionEvent(MissionEventType ev, double value = 1.0)
        {
            if (_state == null) return;

            // 1. Avancement du Contrat de Run actif
            int addCount = Math.Max(1, (int)Math.Round(value));
            bool contractMatches =
                (_state.activeContractType == 0 && ev == MissionEventType.SacrificeDone) ||
                (_state.activeContractType == 1 && ev == MissionEventType.GirlCharmed) ||
                (_state.activeContractType == 2 && ev == MissionEventType.PerfectDodge) ||
                (_state.activeContractType == 3 && ev == MissionEventType.BloodMoonStarted);

            if (contractMatches && _state.activeContractTarget > 0)
            {
                _state.activeContractProgress += addCount;
                if (_state.activeContractProgress >= _state.activeContractTarget)
                    CompleteActiveRunContract();
            }

            // 2. Evaluation en chaine des Missions de Campagne
            EvaluateStoryMissions(false);
        }

        private void CompleteActiveRunContract()
        {
            if (_state == null) return;

            _state.completedRunContracts++;
            CalcRunContractRewards(out double bloodReward, out int roseReward);

            _state.blood += bloodReward;
            _state.runBlood += bloodReward;
            _state.lifetimeBlood += bloodReward;
            if (_state.runBlood > _state.bestRunBlood) _state.bestRunBlood = _state.runBlood;

            _state.roses += roseReward;
            _state.lifetimeRoses += roseReward;

            _audio?.Play("mission_complete");
            SpawnBurst(_playerPos + Vector2.up * 0.9f, 10, GameCatalog.Hex("#f2cc72"));
            if (!_touchMode) SpawnFloatLabel(_playerPos + Vector2.up * 1.9f, CrimsonLoc.Pick6("CONTRAT", "CONTRACT", "CONTRATO", "AUFTRAG", "CONTRATTO", "CONTRATO") + $" +{GameCatalog.FormatNumber(bloodReward)} / +{roseReward}R", GameCatalog.Hex("#f2cc72"));
            ShowToast(CrimsonLoc.Pick6(
                $"Contrat OK : +{GameCatalog.FormatNumber(bloodReward)} / +{roseReward}R",
                $"Contract OK: +{GameCatalog.FormatNumber(bloodReward)} / +{roseReward}R",
                $"Contrato OK: +{GameCatalog.FormatNumber(bloodReward)} / +{roseReward}R",
                $"Auftrag OK: +{GameCatalog.FormatNumber(bloodReward)} / +{roseReward}R",
                $"Contratto OK: +{GameCatalog.FormatNumber(bloodReward)} / +{roseReward}R",
                $"Contrato OK: +{GameCatalog.FormatNumber(bloodReward)} / +{roseReward}R"));

            RollNextRunContract(true);
            _state.EnsureValid();
            SaveGame(false);
        }

        private void CalcRunContractRewards(out double bloodReward, out int roseReward)
        {
            double mult = GetBloodMultiplier();
            int done = _state != null ? _state.completedRunContracts : 0;
            int seals = _state != null ? _state.lunarSealsBroken : 0;
            bloodReward = Math.Round(Math.Max(180.0, mult * (240.0 + done * 45.0)));
            roseReward = Mathf.Clamp(1 + (done / 5) + (seals >= 2 ? 1 : 0), 1, 3);
        }

        private void RollNextRunContract(bool avoidCurrent)
        {
            if (_state == null) return;
            int prev = _state.activeContractType;
            int next = (prev + 1 + UnityEngine.Random.Range(0, 3)) % 4;
            if (avoidCurrent && next == prev) next = (prev + 1) % 4;

            // En Nuit Eternelle il n'y a plus d'ennemis : evite les contrats d'Esquive Parfaite
            if (_state.eternalNightAchieved && next == 2) next = 0;

            _state.activeContractType = next;
            _state.activeContractProgress = 0;
            int tier = _state.completedRunContracts;

            switch (next)
            {
                case 0: // Sacrifier fideles
                    _state.activeContractTarget = 8 + Math.Min(24, tier * 2);
                    break;
                case 1: // Charmer fideles
                    _state.activeContractTarget = 10 + Math.Min(30, tier * 2);
                    break;
                case 2: // Esquives Parfaites
                    _state.activeContractTarget = 2 + Math.Min(4, tier / 3);
                    break;
                default: // Lunes de Sang
                    _state.activeContractTarget = 1 + (tier >= 6 ? 1 : 0);
                    break;
            }
        }

        private static string GetRunContractLabel(int contractType, int target)
        {
            switch (contractType)
            {
                case 1: return CrimsonLoc.Pick6($"Charmer {target} etudiantes", $"Charm {target} students", $"Encantar {target} estudiantes", $"Bezaubere {target} Studentinnen", $"Affascina {target} studentesse", $"Encante {target} estudantes");
                case 2: return CrimsonLoc.Pick6($"{target} Esquives Parfaites", $"{target} Perfect Dodges", $"{target} Esquives Perfectos", $"{target} Perfekte Ausweicher", $"{target} Schivate Perfette", $"{target} Esquivas Perfeitas");
                case 3: return target > 1
                    ? CrimsonLoc.Pick6($"{target} Lunes de Sang", $"{target} Blood Moons", $"{target} Lunas de Sangre", $"{target} Blutmonde", $"{target} Lune di Sangue", $"{target} Luas de Sangue")
                    : CrimsonLoc.Pick("1 Lune de Sang", "1 Blood Moon", "1 Luna de Sangre");
                default: return CrimsonLoc.Pick6($"Sacrifier {target} fideles", $"Sacrifice {target} followers", $"Sacrificar {target} fieles", $"Opfere {target} Anhangerinnen", $"Sacrifica {target} seguaci", $"Sacrifique {target} fieis");
            }
        }

        private double GetMissionProgressValue(MissionTargetType targetType)
        {
            if (_state == null) return 0.0;

            switch (targetType)
            {
                case MissionTargetType.SacrificeCount:
                    return _state.lifetimeSacrificed;
                case MissionTargetType.CharmCount:
                    return _state.lifetimeGirls;
                case MissionTargetType.SexyUpgradesOwned:
                    return _state.upgrades != null ? _state.upgrades.Count : 0;
                case MissionTargetType.PerfectDodges:
                    return Math.Max(_state.lifetimePerfectDodges, _state.runPerfectDodges);
                case MissionTargetType.Ascensions:
                    return _state.semesters;
                case MissionTargetType.AltarSacrificePackSize:
                    return _state.bestAltarPackSize;
                case MissionTargetType.BloodMoonsTriggered:
                    return _state.lifetimeBloodMoons;
                case MissionTargetType.EternalMoonBlood:
                    return _state.runBlood;
                case MissionTargetType.SealsBroken:
                    return CalcBloodGoalMilestoneIndex(_state.runBlood);
                case MissionTargetType.MetaUpgradesBought:
                    return CrimsonBalance.CalcTotalMetaLevelsBought(_state);
                case MissionTargetType.HuntedSacrifices:
                    return Math.Max(_state.lifetimeHuntedSacrifices, _state.runHuntedSacrifices);
                case MissionTargetType.AllureReached:
                    return GetAllure();
                case MissionTargetType.MaxThreatTierReached:
                    return Math.Max(_state.bestThreatTier, _state.runMaxThreatTier);
                case MissionTargetType.TitheLevelReached:
                    return _state.repTithe;
                case MissionTargetType.WingsAndQueenOwned:
                    return (_state.upgrades != null && _state.upgrades.Contains("wings") && GetAllure() >= 62) ? 1.0 : 0.0;
                case MissionTargetType.LifetimeRoses:
                    return Math.Max(_state.lifetimeRoses, _state.roses);
                case MissionTargetType.BestSingleSacrifice:
                    return _state.bestSingleSacrifice;
                case MissionTargetType.EternalNightAchieved:
                    return _state.eternalNightAchieved ? 1.0 : 0.0;
                default:
                    return 0.0;
            }
        }

        private static string FormatMissionMetric(MissionTargetType type, double val)
        {
            if (type == MissionTargetType.EternalMoonBlood || type == MissionTargetType.BestSingleSacrifice)
                return GameCatalog.FormatNumber(val);
            return Math.Floor(val).ToString("0");
        }

        private static string FormatMissionReward(double blood, int roses)
        {
            string s = CrimsonLoc.T("Sang");
            if (blood > 0.0 && roses > 0)
                return $"+{GameCatalog.FormatNumber(blood)} {s}  +{roses} R";
            if (blood > 0.0)
                return $"+{GameCatalog.FormatNumber(blood)} {s}";
            if (roses > 0)
                return $"+{roses} R";
            return $"+3% {s}";
        }

        private void EvaluateStoryMissions(bool silent)
        {
            if (_state == null) return;

            bool anyCompleted = false;
            int guard = 0;

            while (_state.currentStoryMissionIndex < GameCatalog.StoryMissions.Length && guard < 35)
            {
                guard++;
                MissionDef m = GameCatalog.StoryMissions[_state.currentStoryMissionIndex];
                double currentVal = GetMissionProgressValue(m.TargetType);
                if (currentVal < m.TargetValue) break;

                if (m.RewardBlood > 0.0)
                {
                    _state.blood += m.RewardBlood;
                    _state.runBlood += m.RewardBlood;
                    _state.lifetimeBlood += m.RewardBlood;
                    if (_state.runBlood > _state.bestRunBlood) _state.bestRunBlood = _state.runBlood;
                }

                if (m.RewardRoses > 0)
                {
                    _state.roses += m.RewardRoses;
                    _state.lifetimeRoses += m.RewardRoses;
                }

                _state.currentStoryMissionIndex++;
                _state.completedStoryMissions = Math.Max(_state.completedStoryMissions, _state.currentStoryMissionIndex);
                anyCompleted = true;

                if (!silent)
                {
                    string rew = FormatMissionReward(m.RewardBlood, m.RewardRoses);
                    _missionBannerTimer = 3.6f;
                    _missionBannerTitle = $"M{m.Index + 1}/30  {T(m.Title).ToUpperInvariant()}";
                    _missionBannerReward = $"{rew}  (+3% {T("Sang")})";
                    _audio?.Play("mission_complete");
                    SpawnBurst(_playerPos + Vector2.up * 0.9f, 12, GameCatalog.Hex("#f2cc72"));
                    if (!_touchMode) SpawnFloatLabel(_playerPos + Vector2.up * 2.0f, $"M{m.Index + 1} OK  {rew}", GameCatalog.Hex("#f2cc72"));
                }
            }

            if (anyCompleted)
            {
                _state.EnsureValid();
                SaveGame(false);
            }
        }

        private bool HasMissionHighlight()
        {
            return _missionBannerTimer > 0f;
        }

        private void DrawMissionHudTracker()
        {
            if (_state == null || !IsMissionsTabUnlocked()) return;
            EnsureMissionStyles();

            // Affiche uniquement la banniere ephemere de mission accomplie (les details restent dans le Grimoire > MISSIONS).
            // Evite tout empilement si une banniere de Sceau est deja visible.
            if (_missionBannerTimer > 0f && _morganaBannerTimer <= 0f && _sealBreakBannerTimer <= 0f && !string.IsNullOrEmpty(_missionBannerTitle))
            {
                float alpha = Mathf.Clamp01(_missionBannerTimer * 1.4f) * Mathf.Clamp01((3.6f - _missionBannerTimer) * 4.5f);
                float bw = Mathf.Min(370f, UiW - 32f);
                float bh = 46f;
                float by = _bossActive ? 162f : 78f;
                Rect br = new Rect((UiW - bw) * 0.5f, by, bw, bh);

                Color prev = GUI.color;
                GUI.color = new Color(0.95f, 0.78f, 0.34f, 0.25f * alpha);
                GUI.DrawTexture(new Rect(br.x - 3f, br.y - 3f, br.width + 6f, br.height + 6f), _whiteTex);
                GUI.color = new Color(1f, 1f, 1f, alpha * 0.96f);
                GUI.Box(br, GUIContent.none, _panelStyle);
                GUI.color = new Color(0.95f, 0.80f, 0.40f, alpha);
                GUI.DrawTexture(new Rect(br.x + 3f, br.y + 2f, br.width - 6f, 2f), _whiteTex);

                Texture2D mIcon = ResolveProgressionIcon("mission");
                if (mIcon != null)
                {
                    GUI.color = new Color(1f, 1f, 1f, alpha);
                    GUI.DrawTexture(new Rect(br.x + 10f, br.y + 11f, 18f, 18f), mIcon);
                }

                GUI.color = new Color(1f, 1f, 1f, alpha);
                GUI.Label(new Rect(br.x + 32f, br.y + 3f, br.width - 42f, 19f), _missionBannerTitle, _missionBannerTitleStyle);
                GUI.Label(new Rect(br.x + 32f, br.y + 21f, br.width - 42f, 17f), _missionBannerReward, _missionBannerSubStyle);
                GUI.color = prev;
            }
        }
    }
}

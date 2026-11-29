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

            if (_state.activeContractTarget <= 0 || _state.activeContractType < 0 || _state.activeContractType > 4)
                RollNextRunContract(false);

            EvaluateStoryMissions(true);
        }

        private void UpdateMissions(float dt)
        {
            if (_missionBannerTimer > 0f)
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
                (_state.activeContractType == 3 && ev == MissionEventType.BloodMoonStarted) ||
                (_state.activeContractType == 4 && ev == MissionEventType.MysteryInteracted);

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
            SpawnFloatLabel(_playerPos + Vector2.up * 1.9f, $"CONTRAT +{GameCatalog.FormatNumber(bloodReward)} / +{roseReward}R", GameCatalog.Hex("#f2cc72"));
            ShowToast(CrimsonLoc.Pick(
                $"Contrat OK : +{GameCatalog.FormatNumber(bloodReward)} / +{roseReward}R",
                $"Contract OK: +{GameCatalog.FormatNumber(bloodReward)} / +{roseReward}R",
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
            int next = (prev + 1 + UnityEngine.Random.Range(0, 3)) % 5;
            if (avoidCurrent && next == prev) next = (prev + 1) % 5;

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
                case 3: // Lunes de Sang
                    _state.activeContractTarget = 1 + (tier >= 6 ? 1 : 0);
                    break;
                default: // Personnages Mysteres
                    _state.activeContractTarget = 1;
                    break;
            }
        }

        private static string GetRunContractLabel(int contractType, int target)
        {
            switch (contractType)
            {
                case 0: return CrimsonLoc.Pick($"Sacrifier {target} fideles", $"Sacrifice {target} followers", $"Sacrificar {target} fieles");
                case 1: return CrimsonLoc.Pick($"Charmer {target} etudiantes", $"Charm {target} students", $"Encantar {target} estudiantes");
                case 2: return CrimsonLoc.Pick($"{target} Esquives Parfaites", $"{target} Perfect Dodges", $"{target} Esquives Perfectos");
                case 3: return target > 1
                    ? CrimsonLoc.Pick($"{target} Lunes de Sang", $"{target} Blood Moons", $"{target} Lunas de Sangre")
                    : CrimsonLoc.Pick("1 Lune de Sang", "1 Blood Moon", "1 Luna de Sangre");
                default: return CrimsonLoc.Pick("1 Personnage Mystere", "1 Mystery Character", "1 Personaje Misterioso");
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
                case MissionTargetType.MysteryEncounters:
                    return _state.mysteryEncounters;
                case MissionTargetType.AltarSacrificePackSize:
                    return _state.bestAltarPackSize;
                case MissionTargetType.BloodMoonsTriggered:
                    return _state.lifetimeBloodMoons;
                case MissionTargetType.EternalMoonBlood:
                    return _state.eternalMoonBlood;
                case MissionTargetType.SealsBroken:
                    return _state.lunarSealsBroken;
                case MissionTargetType.MetaUpgradesBought:
                    return CrimsonBalance.CalcTotalMetaLevelsBought(_state);
                case MissionTargetType.HuntedSacrifices:
                    return Math.Max(_state.lifetimeHuntedSacrifices, _state.runHuntedSacrifices);
                case MissionTargetType.AllureReached:
                    return GetAllure();
                case MissionTargetType.UniqueMysteries:
                    return _state.discoveredMysteries != null ? _state.discoveredMysteries.Count : 0;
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
                    SpawnFloatLabel(_playerPos + Vector2.up * 2.0f, $"M{m.Index + 1} OK  {rew}", GameCatalog.Hex("#f2cc72"));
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
            if (_missionBannerTimer > 0f && _sealBreakBannerTimer <= 0f && !string.IsNullOrEmpty(_missionBannerTitle))
            {
                float alpha = Mathf.Clamp01(_missionBannerTimer * 1.4f) * Mathf.Clamp01((3.6f - _missionBannerTimer) * 4.5f);
                float bw = Mathf.Min(370f, UiW - 32f);
                float bh = 46f;
                float by = _bossActive ? 138f : 116f;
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

        private static readonly string[] ChapterRomans = { "I", "II", "III", "IV", "V", "VI" };

        private void DrawMissionsTab()
        {
            if (_state == null) return;
            EnsureMissionStyles();

            _missionSubTab = DrawSubTabBar("miss_sub", _missionSubTab, new[] { T("ACTIF"), T("JOURNAL") });

            int totalMissions = GameCatalog.StoryMissions.Length;
            int doneMissions = Math.Min(totalMissions, _state.completedStoryMissions);
            int pctBonus = doneMissions * 3;

            if (_missionSubTab == 0)
            {
                // 1. Resume compact
                GUILayout.BeginVertical(_cardStyle);
                GUILayout.BeginHorizontal();
                Texture2D mTex = ResolveProgressionIcon("mission");
                if (mTex != null) GUILayout.Box(mTex, GUIStyle.none, GUILayout.Width(20), GUILayout.Height(20));
                GUILayout.Label($"{doneMissions}/{totalMissions}   (+{pctBonus}% {T("Sang")})", _boldStyle);
                GUILayout.EndHorizontal();
                DrawMissionTabBar(totalMissions > 0 ? (float)doneMissions / totalMissions : 1f, GameCatalog.Hex("#f2cc72"));
                GUILayout.EndVertical();

                GUILayout.Space(6);

                // 2. Mission active
                if (_state.currentStoryMissionIndex < totalMissions)
                {
                    MissionDef active = GameCatalog.StoryMissions[_state.currentStoryMissionIndex];
                    double cur = Math.Min(active.TargetValue, GetMissionProgressValue(active.TargetType));
                    float frac = active.TargetValue > 0.0 ? Mathf.Clamp01((float)(cur / active.TargetValue)) : 0f;

                    GUILayout.BeginVertical(_cardBuyStyle);
                    GUILayout.BeginHorizontal();
                    Texture2D aIcon = ResolveProgressionIcon(active.IconKey);
                    if (aIcon != null) GUILayout.Box(aIcon, GUIStyle.none, GUILayout.Width(24), GUILayout.Height(24));
                    GUILayout.BeginVertical();
                    GUILayout.Label($"M{active.Index + 1}. {T(active.Title)}", _boldStyle);
                    GUILayout.Label(T(active.Description), _smallStyle);
                    GUILayout.EndVertical();
                    GUILayout.EndHorizontal();

                    GUILayout.Space(3);
                    DrawMissionTabBar(frac, Color.Lerp(GameCatalog.Hex("#ef1d42"), GameCatalog.Hex("#f2cc72"), frac));
                    GUILayout.Label($"{FormatMissionMetric(active.TargetType, cur)} / {FormatMissionMetric(active.TargetType, active.TargetValue)}   |   {FormatMissionReward(active.RewardBlood, active.RewardRoses)}", _smallStyle);
                    GUILayout.EndVertical();
                }
                else
                {
                    GUILayout.BeginVertical(_cardBuyStyle);
                    Color prev = GUI.color;
                    GUI.color = GameCatalog.Hex("#86efac");
                    GUILayout.Label(CrimsonLoc.Pick("CAMPAGNE 30/30  (+90% Sang)", "CAMPAIGN 30/30  (+90% Blood)", "CAMPANA 30/30  (+90% Sangre)"), _boldStyle);
                    GUI.color = prev;
                    GUILayout.EndVertical();
                }

                GUILayout.Space(6);

                // 3. Contrat de run actif
                GUILayout.BeginVertical(_cardStyle);
                CalcRunContractRewards(out double cBlood, out int cRoses);
                int cProg = Math.Min(_state.activeContractTarget, _state.activeContractProgress);
                float cFrac = _state.activeContractTarget > 0 ? Mathf.Clamp01((float)cProg / _state.activeContractTarget) : 0f;

                GUILayout.Label(CrimsonLoc.Pick($"CONTRAT  ({cProg}/{_state.activeContractTarget})", $"CONTRACT  ({cProg}/{_state.activeContractTarget})", $"CONTRATO  ({cProg}/{_state.activeContractTarget})"), _boldStyle);
                GUILayout.Label(GetRunContractLabel(_state.activeContractType, _state.activeContractTarget), _smallStyle);
                DrawMissionTabBar(cFrac, GameCatalog.Hex("#fb7185"));
                GUILayout.Label(CrimsonLoc.Pick(
                    $"+{GameCatalog.FormatNumber(cBlood)} Sang  +{cRoses} R   (Faits : {_state.completedRunContracts})",
                    $"+{GameCatalog.FormatNumber(cBlood)} Blood  +{cRoses} R   (Done: {_state.completedRunContracts})",
                    $"+{GameCatalog.FormatNumber(cBlood)} Sangre  +{cRoses} R   (Hechos: {_state.completedRunContracts})"), _smallStyle);
                GUILayout.EndVertical();
                return;
            }

            // Sous-onglet JOURNAL : selecteur par chapitre (5 missions par chapitre)
            GUILayout.BeginHorizontal();
            for (int c = 1; c <= 6; c++)
            {
                if (DrawGrimoireActionButton("chap_" + c, ChapterRomans[c - 1], _missionChapter == c ? _btnGoldStyle : _btnDarkStyle, true, GUILayout.Height(24)))
                {
                    _missionChapter = c;
                    _shopScroll.y = 0f;
                }
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(5);

            bool headerDrawn = false;
            for (int i = 0; i < totalMissions; i++)
            {
                MissionDef m = GameCatalog.StoryMissions[i];
                if (m.Chapter != _missionChapter) continue;

                if (!headerDrawn)
                {
                    headerDrawn = true;
                    Color prev = GUI.color;
                    GUI.color = GameCatalog.Hex("#f2cc72");
                    GUILayout.Label(T(m.ChapterTitle).ToUpperInvariant(), _boldStyle);
                    GUI.color = prev;
                    GUILayout.Space(3);
                }

                bool completed = m.Index < _state.currentStoryMissionIndex;
                bool isActive = m.Index == _state.currentStoryMissionIndex;

                GUILayout.BeginVertical(isActive ? _cardBuyStyle : _cardStyle);
                Color prevCol = GUI.color;
                if (completed)
                {
                    GUI.color = GameCatalog.Hex("#86efac");
                    GUILayout.Label($"[OK] M{m.Index + 1}. {T(m.Title)}", _boldStyle);
                    GUI.color = GameCatalog.Hex("#9f8e9b");
                    GUILayout.Label($"{T(m.Description)}  ({FormatMissionReward(m.RewardBlood, m.RewardRoses)})", _smallStyle);
                }
                else if (isActive)
                {
                    double cur = Math.Min(m.TargetValue, GetMissionProgressValue(m.TargetType));
                    GUI.color = GameCatalog.Hex("#f2cc72");
                    GUILayout.Label($"[>] M{m.Index + 1}. {T(m.Title)}", _boldStyle);
                    GUI.color = GameCatalog.Hex("#f5e6e8");
                    GUILayout.Label($"{T(m.Description)}  ({FormatMissionMetric(m.TargetType, cur)}/{FormatMissionMetric(m.TargetType, m.TargetValue)})", _smallStyle);
                    GUI.color = GameCatalog.Hex("#f2cc72");
                    GUILayout.Label(FormatMissionReward(m.RewardBlood, m.RewardRoses), _smallStyle);
                }
                else
                {
                    GUI.color = GameCatalog.Hex("#8f7d8b");
                    GUILayout.Label($"M{m.Index + 1}. {T(m.Title)}", _boldStyle);
                    GUILayout.Label($"{T(m.Description)}  ({FormatMissionReward(m.RewardBlood, m.RewardRoses)})", _smallStyle);
                }
                GUI.color = prevCol;
                GUILayout.EndVertical();

                Rect cardR = GUILayoutUtility.GetLastRect();
                float cardHov = TrackHudHover("mission_row_" + m.Index, cardR, true);
                if (cardHov > 0.01f) DrawBloodyHoverOverlay(cardR, cardHov * (isActive ? 0.72f : 0.28f), false);
                GUILayout.Space(3);
            }
        }

        private void DrawMissionTabBar(float frac, Color fillColor)
        {
            Rect barRect = GUILayoutUtility.GetRect(10f, 7f, GUILayout.ExpandWidth(true));
            Color prev = GUI.color;
            GUI.color = new Color(0.08f, 0.02f, 0.09f, 0.92f);
            GUI.DrawTexture(barRect, _whiteTex);
            float f = Mathf.Clamp01(frac);
            if (f > 0.002f)
            {
                GUI.color = fillColor;
                GUI.DrawTexture(new Rect(barRect.x + 1f, barRect.y + 1f, (barRect.width - 2f) * f, barRect.height - 2f), _whiteTex);
            }
            GUI.color = prev;
        }
    }
}

using System;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // LA LUNE ETERNELLE - 5 SCEAUX, OFFRANDES & VICTOIRE NUIT ETERNELLE
        // =====================================================================
        private bool _showVictoryOverlay;
        private float _sealBreakBannerTimer;
        private string _sealBreakBannerText = "";

        private bool _moonStylesInit;
        private GUIStyle _moonTinyLeftStyle;
        private GUIStyle _moonTinyRightStyle;
        private GUIStyle _moonVictoryTitleStyle;
        private GUIStyle _moonVictorySubStyle;
        private GUIStyle _moonBannerStyle;

        private void EnsureEternalMoonStyles()
        {
            if (_moonStylesInit || !_stylesInit) return;
            _moonStylesInit = true;

            _moonTinyLeftStyle = new GUIStyle(_keyStyle)
            {
                fontSize = 11,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false
            };

            _moonTinyRightStyle = new GUIStyle(_keyStyle)
            {
                fontSize = 11,
                alignment = TextAnchor.MiddleRight,
                wordWrap = false
            };

            _moonVictoryTitleStyle = new GUIStyle(_titleStyle)
            {
                fontSize = 24,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };
            _moonVictoryTitleStyle.normal.textColor = GameCatalog.Hex("#f2cc72");

            _moonVictorySubStyle = new GUIStyle(_boldStyle)
            {
                fontSize = 15,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };
            _moonVictorySubStyle.normal.textColor = GameCatalog.Hex("#fb7185");

            _moonBannerStyle = new GUIStyle(_centerBoldStyle)
            {
                fontSize = 13,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };
            _moonBannerStyle.normal.textColor = GameCatalog.Hex("#f2cc72");
        }

        private static Texture2D ResolveProgressionIcon(string iconKey)
        {
            Texture2D ext = BossMysterySpriteAtlas.GetUiIconExtension(iconKey);
            if (ext != null) return ext;
            return PixelSpriteFactory.GetUiIcon(iconKey);
        }

        private void InitEternalMoon()
        {
            _sealBreakBannerTimer = 0f;
            _sealBreakBannerText = "";
            _showVictoryOverlay = _state != null && _state.eternalNightAchieved && !_state.victoryModalDismissed;
        }

        private void UpdateEternalMoon(float dt)
        {
            if (_sealBreakBannerTimer > 0f)
                _sealBreakBannerTimer = Mathf.Max(0f, _sealBreakBannerTimer - dt);

            if (IsPeacefulEternalNightActive())
            {
                _hunterHeat = 0f;
                _lastThreatTier = 0;
                if (!IsVictorySequenceActive())
                {
                    if (_enemies.Count > 0) ClearEnemies();
                    if (_projectiles.Count > 0) ClearProjectiles();
                }
            }
        }

        private bool IsCurrentSealReadyForBoss()
        {
            return false;
        }

        private bool IsMoonOfferRowActive()
        {
            return false;
        }

        private void ComputeMoonOfferPreview(double fraction, out double spend, out double added)
        {
            spend = 0.0;
            added = 0.0;
            if (_state == null || _state.eternalNightAchieved) return;
            if (_state.lunarSealsBroken >= GameCatalog.LunarSeals.Length) return;

            double f = Math.Max(0.05, Math.Min(1.0, fraction));
            double cap = CrimsonBalance.GetCurrentSealBloodCap(_state);
            double remaining = Math.Max(0.0, cap - _state.eternalMoonBlood);
            if (remaining <= 0.0 || _state.blood < 1.0) return;

            double desiredSpend = Math.Floor(_state.blood * f);
            if (desiredSpend < 1.0) desiredSpend = Math.Min(_state.blood, 1.0);

            if (desiredSpend >= remaining)
            {
                added = remaining;
                spend = Math.Min(_state.blood, Math.Ceiling(remaining));
            }
            else
            {
                spend = desiredSpend;
                added = desiredSpend;
            }
        }

        private void OfferBloodToEternalMoon(double fraction)
        {
            if (_state == null || _state.eternalNightAchieved || _isDead) return;
            if (_state.lunarSealsBroken >= GameCatalog.LunarSeals.Length) return;

            double cap = CrimsonBalance.GetCurrentSealBloodCap(_state);
            if (_state.eternalMoonBlood >= cap)
            {
                LunarSealDef readySeal = GameCatalog.LunarSeals[_state.lunarSealsBroken];
                BossDef readyBoss = GameCatalog.Bosses[Mathf.Clamp(readySeal.BossIndex, 0, GameCatalog.Bosses.Length - 1)];
                ShowToast(CrimsonLoc.Pick("SCEAU PRET : ", "SEAL READY: ", "SELLO LISTO: ") + T(readyBoss.Name));
                return;
            }

            ComputeMoonOfferPreview(fraction, out double spend, out double added);
            if (spend <= 0.0 || added <= 0.0)
            {
                ShowToast(CrimsonLoc.Pick("Sang insuffisant", "Not enough Blood", "Sangre insuficiente"));
                return;
            }

            _state.blood = Math.Max(0.0, _state.blood - spend);
            _state.eternalMoonBlood = Math.Min(cap, _state.eternalMoonBlood + added);
            _state.EnsureValid();

            _audio?.Play("moon_offer");
            SpawnBurst(_playerPos + Vector2.up * 0.9f, 10, GameCatalog.Hex("#f2cc72"));
            SpawnBurst(_playerPos + Vector2.up * 0.7f, 8, GameCatalog.Hex("#ef1d42"));
            SpawnParticle(_playerPos + Vector2.up * 0.4f, Vector2.zero, 0.85f, GameCatalog.Hex("#f2cc72"), ParticleKind.AscensionBeam, 1.1f);

            string moonWord = T("LUNE");
            string floatTxt = $"+{GameCatalog.FormatNumber(added)} {moonWord}";
            SpawnFloatLabel(_playerPos + Vector2.up * 1.9f, floatTxt, GameCatalog.Hex("#f2cc72"));

            NotifyTutorialMoonOffered();
            NotifyMissionEvent(MissionEventType.EternalMoonOffered, added);
            SaveGame(false);

            if (_state.eternalMoonBlood >= cap)
            {
                LunarSealDef seal = GameCatalog.LunarSeals[_state.lunarSealsBroken];
                BossDef boss = GameCatalog.Bosses[Mathf.Clamp(seal.BossIndex, 0, GameCatalog.Bosses.Length - 1)];
                TriggerShake(0.24f, 0.25f);
                ShowToast(CrimsonLoc.Pick("BOSS PRET : ", "BOSS READY: ", "JEFE LISTO: ") + T(boss.Name));
            }
        }

        private void OnSealBossDefeated(int sealIndex)
        {
            if (_state == null) return;
            int idx = Mathf.Clamp(sealIndex, 0, GameCatalog.LunarSeals.Length - 1);
            LunarSealDef seal = GameCatalog.LunarSeals[idx];
            BossDef boss = GameCatalog.Bosses[Mathf.Clamp(seal.BossIndex, 0, GameCatalog.Bosses.Length - 1)];

            int nextBroken = Math.Max(_state.lunarSealsBroken + 1, idx + 1);
            _state.lunarSealsBroken = Math.Min(GameCatalog.LunarSeals.Length, nextBroken);
            _state.lifetimeBossesDefeated++;

            int rewardRoses = Math.Max(0, boss.RewardRoses);
            _state.roses += rewardRoses;
            _state.lifetimeRoses += rewardRoses;

            // Sceau III (index 2) : offrande bonus de Sang immediate
            if (idx == 2 || _state.lunarSealsBroken == 3)
            {
                double sealBlood = Math.Round(Math.Max(150.0, 220.0 * GetBloodMultiplier()));
                _state.blood += sealBlood;
                _state.runBlood += sealBlood;
                _state.lifetimeBlood += sealBlood;
                if (_state.runBlood > _state.bestRunBlood) _state.bestRunBlood = _state.runBlood;
                ShowToast(CrimsonLoc.Pick(
                    "Sceau III brise : +" + GameCatalog.FormatNumber(sealBlood) + " Sang !",
                    "Seal III broken: +" + GameCatalog.FormatNumber(sealBlood) + " Blood!",
                    "Sello III roto: +" + GameCatalog.FormatNumber(sealBlood) + " Sangre!"));
            }

            _state.EnsureValid();
            NotifyMissionEvent(MissionEventType.BossDefeated, 1);

            _sealBreakBannerTimer = 4.2f;
            _sealBreakBannerText = $"{T(seal.Name).ToUpperInvariant()} {CrimsonLoc.Pick("BRISE", "BROKEN", "ROTO")}  |  +{rewardRoses} R";
            _crimsonFlashAlpha = 0.45f;
            TriggerShake(0.45f, 0.38f);
            SpawnBurst(_playerPos + Vector2.up * 0.9f, 18, seal.AccentColor);
            SpawnParticle(_playerPos + Vector2.up * 0.3f, Vector2.zero, 1.35f, GameCatalog.Hex("#f2cc72"), ParticleKind.AscensionBeam, 1.6f);
            SpawnFloatLabel(_playerPos + Vector2.up * 2.2f, $"SCEAU BRISE ! +{rewardRoses} R", GameCatalog.Hex("#f2cc72"));

            if (_state.lunarSealsBroken >= 5)
            {
                TriggerEternalNightVictory();
                return;
            }

            SaveGame(false);
        }

        private void TriggerEternalNightVictory()
        {
            if (_state == null) return;

            _state.eternalNightAchieved = true;
            _state.gameCompletedOnce = true;
            _state.vampireKingUnlocked = true;
            _state.victoryModalDismissed = false;
            _showVictoryOverlay = false;
            _hunterHeat = 0f;
            _lastThreatTier = 0;

            _state.EnsureValid();
            NotifyMissionEvent(MissionEventType.BossDefeated, 1);
            SaveGame(false);

            StartVictoryInGameSequence(VictoryEndingKind.MorganaKingCoronation);
        }

        private static string FormatPlayTime(float totalSec)
        {
            int s = Mathf.Max(0, Mathf.FloorToInt(totalSec));
            int h = s / 3600;
            int m = (s % 3600) / 60;
            int sec = s % 60;
            return $"{h:00}:{m:00}:{sec:00}";
        }

        // Bandeau visuel ultra-fin des 5 Sceaux (zero mur de texte, cliquable -> onglet LUNE)
        private void DrawEternalMoonMiniBar()
        {
            if (_state == null || _showVictoryOverlay || !IsMoonTabUnlocked()) return;
            EnsureEternalMoonStyles();

            Rect r = GetEternalMoonMiniBarRect();

            float hov = TrackHudHover("hud_eternal_moon_mini", r, true);
            GUI.Box(r, GUIContent.none, _panelStyle);
            if (hov > 0.01f) DrawBloodyHoverOverlay(r, hov * 0.55f, false);

            if (GUI.Button(r, GUIContent.none, GUIStyle.none))
            {
                OpenGrimoireTab(GrimoireTabMoon);
                _audio?.Play("click");
            }

            Color prev = GUI.color;
            Texture2D moonIcon = ResolveProgressionIcon("eternal_moon");
            if (moonIcon != null)
                GUI.DrawTexture(new Rect(r.x + 7f, r.y + 4f, 15f, 15f), moonIcon);

            if (_state.eternalNightAchieved)
            {
                GUI.color = GameCatalog.Hex("#f2cc72");
                GUI.Label(new Rect(r.x + 26f, r.y + 4f, r.width - 32f, 17f), T("NUIT ETERNELLE"), _moonTinyLeftStyle);
                GUI.color = prev;
                return;
            }

            int sealIdx = Mathf.Clamp(_state.lunarSealsBroken, 0, GameCatalog.LunarSeals.Length - 1);
            LunarSealDef seal = GameCatalog.LunarSeals[sealIdx];
            bool bossReady = IsCurrentSealReadyForBoss();
            float sealFrac = seal.BloodReq > 0.0 ? Mathf.Clamp01((float)(_state.eternalMoonBlood / seal.BloodReq)) : 0f;

            // 5 pastilles visuelles des Sceaux (or = brise, cramoisi = en cours, sombre = verrouille)
            float pipX = r.x + 27f;
            for (int i = 0; i < GameCatalog.LunarSeals.Length; i++)
            {
                if (i < _state.lunarSealsBroken)
                    GUI.color = GameCatalog.Hex("#f2cc72");
                else if (i == _state.lunarSealsBroken)
                    GUI.color = bossReady
                        ? Color.Lerp(GameCatalog.Hex("#f2cc72"), Color.white, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f))
                        : GameCatalog.Hex("#ef1d42");
                else
                    GUI.color = new Color(0.28f, 0.18f, 0.30f, 0.85f);

                GUI.DrawTexture(new Rect(pipX + i * 13f, r.y + 6f, 9f, 7f), _whiteTex);
            }

            // Badge court a droite : BOSS (pulsant) ou % du Sceau
            if (bossReady)
            {
                float pulse = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 7.5f);
                GUI.color = new Color(0.98f, 0.85f, 0.42f, pulse);
                GUI.Label(new Rect(r.xMax - 70f, r.y + 3f, 62f, 16f), "BOSS !", _moonTinyRightStyle);
            }
            else if (_bossActive)
            {
                GUI.color = GameCatalog.Hex("#fb7185");
                GUI.Label(new Rect(r.xMax - 70f, r.y + 3f, 62f, 16f), "BOSS", _moonTinyRightStyle);
            }
            else
            {
                GUI.color = GameCatalog.Hex("#d4b4be");
                GUI.Label(new Rect(r.xMax - 64f, r.y + 3f, 56f, 16f), $"{Mathf.RoundToInt(sealFrac * 100f)}%", _moonTinyRightStyle);
            }

            // Fine jauge du Sceau actuel en bas du bandeau
            Rect pBar = new Rect(r.x + 7f, r.yMax - 6f, r.width - 14f, 3.5f);
            GUI.color = new Color(0.08f, 0.02f, 0.09f, 0.92f);
            GUI.DrawTexture(pBar, _whiteTex);
            if (sealFrac > 0.002f)
            {
                GUI.color = bossReady ? GameCatalog.Hex("#f2cc72") : Color.Lerp(GameCatalog.Hex("#c41230"), GameCatalog.Hex("#f2cc72"), sealFrac);
                GUI.DrawTexture(new Rect(pBar.x, pBar.y, pBar.width * sealFrac, pBar.height), _whiteTex);
            }

            GUI.color = prev;
        }

        private void DrawEternalMoonTab()
        {
            if (_state == null) return;
            EnsureEternalMoonStyles();

            double overallFrac = Math.Max(0.0, Math.Min(1.0, _state.eternalMoonBlood / CrimsonBalance.EternalMoonFinalTarget));
            double overallPct = overallFrac * 100.0;
            bool bossReady = IsCurrentSealReadyForBoss();

            // 1. En-tete : Progression globale 50 B Sang + Chrono
            GUILayout.BeginVertical(_state.eternalNightAchieved || bossReady ? _cardBuyStyle : _cardStyle);
            GUILayout.BeginHorizontal();
            Texture2D moonTex = ResolveProgressionIcon("eternal_moon");
            if (moonTex != null) GUILayout.Box(moonTex, GUIStyle.none, GUILayout.Width(24), GUILayout.Height(24));
            GUILayout.BeginVertical();
            GUILayout.Label($"{GameCatalog.FormatNumber(_state.eternalMoonBlood)} / {GameCatalog.FormatNumber(CrimsonBalance.EternalMoonFinalTarget)} ({overallPct:0.0}%)", _boldStyle);
            GUILayout.Label(CrimsonLoc.Pick($"Sceaux : {_state.lunarSealsBroken}/5  |  x{CrimsonBalance.CalcLunarSealBloodMult(_state):0.00}  |  {FormatPlayTime(_state.totalPlayTimeSec)}", $"Seals: {_state.lunarSealsBroken}/5  |  x{CrimsonBalance.CalcLunarSealBloodMult(_state):0.00}  |  {FormatPlayTime(_state.totalPlayTimeSec)}", $"Sellos: {_state.lunarSealsBroken}/5  |  x{CrimsonBalance.CalcLunarSealBloodMult(_state):0.00}  |  {FormatPlayTime(_state.totalPlayTimeSec)}"), _smallStyle);
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();

            GUILayout.Space(3);
            DrawMoonProgressBar((float)overallFrac, GameCatalog.Hex("#f2cc72"));

            if (_state.eternalNightAchieved)
            {
                GUILayout.Space(4);
                Color pCol = GUI.color;
                GUI.color = GameCatalog.Hex("#f2cc72");
                GUILayout.Label(CrimsonLoc.Pick("NUIT ETERNELLE : 0 danger | x2 Sang | +25% Vitesse", "ETERNAL NIGHT: 0 danger | x2 Blood | +25% Speed", "NOCHE ETERNA: 0 peligro | x2 Sangre | +25% Velocidad"), _boldStyle);
                GUI.color = pCol;
                GUILayout.Space(4);
                if (DrawGrimoireActionButton("moon_show_victory", CrimsonLoc.Pick("BILAN VICTOIRE", "VICTORY SUMMARY", "RESUMEN VICTORIA"), _btnGoldStyle, true, GUILayout.Height(30)))
                {
                    _showVictoryOverlay = true;
                    _drawerOpen = false;
                }
            }
            GUILayout.EndVertical();

            // 2. Sceau en cours : Offrande de Sang ou Invocation du Boss
            if (!_state.eternalNightAchieved && _state.lunarSealsBroken < GameCatalog.LunarSeals.Length)
            {
                LunarSealDef curSeal = GameCatalog.LunarSeals[_state.lunarSealsBroken];
                BossDef curBoss = GameCatalog.Bosses[Mathf.Clamp(curSeal.BossIndex, 0, GameCatalog.Bosses.Length - 1)];
                double curSealBlood = Math.Min(_state.eternalMoonBlood, curSeal.BloodReq);
                float sealFrac = curSeal.BloodReq > 0.0 ? Mathf.Clamp01((float)(curSealBlood / curSeal.BloodReq)) : 0f;

                GUILayout.Space(6);
                GUILayout.BeginVertical(bossReady ? _cardBuyStyle : _cardStyle);
                GUILayout.Label(curSeal.Name, _boldStyle);
                GUILayout.Label($"{GameCatalog.FormatNumber(curSealBlood)} / {GameCatalog.FormatNumber(curSeal.BloodReq)} {T("Sang")}", _smallStyle);
                DrawMoonProgressBar(sealFrac, curSeal.AccentColor);
                GUILayout.Space(4);

                if (bossReady)
                {
                    Color prevCol = GUI.color;
                    GUI.color = GameCatalog.Hex("#f2cc72");
                    GUILayout.Label($"{CrimsonLoc.Pick("BOSS", "BOSS", "JEFE")} : {T(curBoss.Name)}", _boldStyle);
                    GUI.color = prevCol;
                    GUILayout.Label(T(curBoss.PatternHint), _smallStyle);
                    GUILayout.Label($"+{curBoss.RewardRoses} R  |  {T(curSeal.PerkDescription)}", _smallStyle);
                    GUILayout.Space(5);

                    float pulse = 0.86f + 0.14f * Mathf.Sin(Time.unscaledTime * 7f);
                    GUI.color = new Color(1f, pulse, 0.72f + 0.28f * pulse, 1f);
                    if (DrawGrimoireActionButton("moon_invoke_boss", $"{CrimsonLoc.Pick("INVOQUER", "SUMMON", "INVOCAR")} {T(curBoss.Name).ToUpperInvariant()}", _btnGoldStyle, true, GUILayout.Height(36)))
                    {
                        _drawerOpen = false;
                        StartSealBossFight(_state.lunarSealsBroken);
                    }
                    GUI.color = prevCol;
                }
                else if (_bossActive)
                {
                    Color prevCol = GUI.color;
                    GUI.color = GameCatalog.Hex("#fb7185");
                    GUILayout.Label($"{CrimsonLoc.Pick("COMBAT", "FIGHT", "COMBATE")} : {T(curBoss.Name)}", _boldStyle);
                    GUI.color = prevCol;
                    GUILayout.Label(T(curBoss.PatternHint), _smallStyle);
                }
                else
                {
                    ComputeMoonOfferPreview(0.25, out _, out double add25);
                    ComputeMoonOfferPreview(0.50, out _, out double add50);
                    ComputeMoonOfferPreview(1.00, out _, out double add100);

                    string sWord = T("Sang");
                    string lbl25 = add25 > 0.0 ? $"25% {sWord}\n+{GameCatalog.FormatNumber(add25)}" : $"25% {sWord}\n0";
                    string lbl50 = add50 > 0.0 ? $"50% {sWord}\n+{GameCatalog.FormatNumber(add50)}" : $"50% {sWord}\n0";
                    string lbl100 = add100 > 0.0 ? $"100% {sWord}\n+{GameCatalog.FormatNumber(add100)}" : $"100% {sWord}\n0";

                    Rect rowR = GUILayoutUtility.GetRect(10f, 44f, GUILayout.ExpandWidth(true));
                    const float offerGap = 5f;
                    float offerW = Mathf.Max(40f, (rowR.width - offerGap * 2f) / 3f);
                    Rect r25 = new Rect(rowR.x, rowR.y, offerW, rowR.height);
                    Rect r50 = new Rect(rowR.x + offerW + offerGap, rowR.y, offerW, rowR.height);
                    Rect r100 = new Rect(rowR.x + (offerW + offerGap) * 2f, rowR.y, Mathf.Max(40f, rowR.width - (offerW + offerGap) * 2f), rowR.height);

                    if (DrawGrimoireActionButtonRect("moon_offer_25", r25, lbl25, add25 > 0.0 ? _btnRedStyle : _btnDarkStyle, add25 > 0.0, true))
                        OfferBloodToEternalMoon(0.25);
                    if (add25 > 0.0 && IsTutorialHighlightMorganaOffer())
                        DrawTutorialInlineButtonHighlight(r25, GameCatalog.Hex("#fde047"));
                    if (DrawGrimoireActionButtonRect("moon_offer_50", r50, lbl50, add50 > 0.0 ? _btnRedStyle : _btnDarkStyle, add50 > 0.0, true))
                        OfferBloodToEternalMoon(0.50);
                    if (DrawGrimoireActionButtonRect("moon_offer_100", r100, lbl100, add100 > 0.0 ? _btnGoldStyle : _btnDarkStyle, add100 > 0.0, true))
                        OfferBloodToEternalMoon(1.00);
                }
                GUILayout.EndVertical();
            }

            // 3. Les 5 Sceaux Lunaires directement en dessous (0 sous-onglet)
            GUILayout.Space(8);
            Color prevSec = GUI.color;
            GUI.color = GameCatalog.Hex("#c084fc");
            GUILayout.Label(CrimsonLoc.Pick("LES 5 SCEAUX LUNAIRES", "THE 5 LUNAR SEALS", "LOS 5 SELLOS LUNARES"), _boldStyle);
            GUI.color = prevSec;
            Rect divR = GUILayoutUtility.GetRect(40f, 5f, GUILayout.ExpandWidth(true));
            if (Event.current != null && Event.current.type == EventType.Repaint)
                DrawSarcophagusDivider(divR, false);
            GUILayout.Space(3);

            for (int i = 0; i < GameCatalog.LunarSeals.Length; i++)
            {
                LunarSealDef seal = GameCatalog.LunarSeals[i];
                BossDef boss = GameCatalog.Bosses[Mathf.Clamp(seal.BossIndex, 0, GameCatalog.Bosses.Length - 1)];
                bool broken = i < _state.lunarSealsBroken;
                bool current = !broken && i == _state.lunarSealsBroken;

                string statusTag = broken ? "[OK]" : (current ? (bossReady ? "[BOSS]" : "[>]") : "[-]");
                Color statusCol = broken
                    ? GameCatalog.Hex("#86efac")
                    : (current ? GameCatalog.Hex("#f2cc72") : GameCatalog.Hex("#8e7b8a"));

                GUILayout.BeginVertical(current ? _cardBuyStyle : _cardStyle);
                GUILayout.BeginHorizontal();
                Texture2D bossIcon = ResolveProgressionIcon(broken ? "eternal_moon" : "boss");
                if (bossIcon != null) GUILayout.Box(bossIcon, GUIStyle.none, GUILayout.Width(20), GUILayout.Height(20));

                GUILayout.BeginVertical();
                Color prevCol = GUI.color;
                GUI.color = statusCol;
                GUILayout.Label($"{statusTag} {T(seal.Name)}", _boldStyle);
                GUI.color = broken ? GameCatalog.Hex("#d4b4be") : (current ? GameCatalog.Hex("#f5e6e8") : GameCatalog.Hex("#9c8a98"));
                GUILayout.Label($"{GameCatalog.FormatNumber(seal.BloodReq)} {T("Sang")}  |  {T(boss.Name)}", _smallStyle);
                GUILayout.Label(T(seal.PerkDescription), _smallStyle);
                GUI.color = prevCol;
                GUILayout.EndVertical();
                GUILayout.EndHorizontal();
                GUILayout.EndVertical();

                Rect cardR = GUILayoutUtility.GetLastRect();
                float cardHov = TrackHudHover("seal_card_" + seal.Id, cardR, true, false);
                if (cardHov > 0.01f) DrawCleanHoverOverlay(cardR, cardHov * (current ? 0.72f : 0.35f), GameCatalog.Hex("#f2cc72"));
                GUILayout.Space(4);
            }
        }

        private void DrawMoonProgressBar(float frac, Color fillColor)
        {
            Rect barRect = GUILayoutUtility.GetRect(10f, 8f, GUILayout.ExpandWidth(true));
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

        private void DrawEternalVictoryOverlay()
        {
            EnsureEternalMoonStyles();

            // 1. Banniere de Sceau brise en haut au centre
            if (_sealBreakBannerTimer > 0f && !string.IsNullOrEmpty(_sealBreakBannerText))
            {
                float alpha = Mathf.Clamp01(_sealBreakBannerTimer * 1.3f) * Mathf.Clamp01((4.2f - _sealBreakBannerTimer) * 4.0f);
                float bw = Mathf.Min(440f, UiW - 32f);
                float bh = 44f;
                Rect br = new Rect((UiW - bw) * 0.5f, _bossActive ? 138f : 116f, bw, bh);

                Color prev = GUI.color;
                GUI.color = new Color(0.95f, 0.80f, 0.35f, 0.30f * alpha);
                GUI.DrawTexture(new Rect(br.x - 3f, br.y - 3f, br.width + 6f, br.height + 6f), _whiteTex);
                GUI.color = new Color(1f, 1f, 1f, alpha * 0.96f);
                GUI.Box(br, GUIContent.none, _panelStyle);
                GUI.color = new Color(0.96f, 0.82f, 0.42f, alpha);
                GUI.DrawTexture(new Rect(br.x + 4f, br.y + 2f, br.width - 8f, 2f), _whiteTex);
                GUI.DrawTexture(new Rect(br.x + 4f, br.yMax - 4f, br.width - 8f, 2f), _whiteTex);
                GUI.Label(new Rect(br.x + 14f, br.y + 4f, br.width - 28f, br.height - 8f), _sealBreakBannerText, _moonBannerStyle);
                GUI.color = prev;
            }

            if (!_showVictoryOverlay || _state == null) return;

            // 2. Modal plein ecran de victoire Nuit Eternelle
            Color prevC = GUI.color;
            GUI.color = new Color(0.04f, 0.01f, 0.06f, 0.88f);
            GUI.DrawTexture(new Rect(0f, 0f, UiW, UiH), _whiteTex);
            GUI.color = Color.white;

            float w = Mathf.Min(580f, UiW - 28f);
            float h = Mathf.Min(522f, UiH - 24f);
            Rect r = new Rect((UiW - w) * 0.5f, (UiH - h) * 0.5f, w, h);

            float glowPulse = 0.25f + 0.15f * Mathf.Sin(Time.unscaledTime * 3.5f);
            GUI.color = new Color(0.95f, 0.78f, 0.38f, glowPulse);
            GUI.DrawTexture(new Rect(r.x - 5f, r.y - 5f, r.width + 10f, r.height + 10f), _whiteTex);
            GUI.color = Color.white;

            DrawSarcophagusPanel(r, showTopCrest: true, showCornerSkulls: true, showBotGem: true, showCross: false, velvetDarkenAlpha: 0.38f);

            // Embleme & lunes dorees
            float topY = r.y + 12f;
            if (_gothicCrestTex != null)
            {
                float bob = Mathf.Sin(Time.unscaledTime * 2.8f) * 2.5f;
                GUI.DrawTexture(new Rect(r.x + w * 0.5f - 32f, topY + bob, 64f, 64f), _gothicCrestTex);
                topY += 68f;
            }
            else
            {
                topY += 8f;
            }

            string vTitle;
            string vSub;
            string vReward;
            switch (_lastCompletedVictoryEnding)
            {
                case VictoryEndingKind.CloisterBloodFountains:
                    vTitle = CrimsonLoc.Pick("SORTILEGE DES FONTAINES BRISE !", "FOUNTAIN CURSE SHATTERED!", "HECHIZO DE LAS FUENTES ROTO!");
                    vSub = CrimsonLoc.Pick("COMPAGNON DEBLOQUE : NIGHTMARE", "COMPANION UNLOCKED: NIGHTMARE", "COMPANERO DESBLOQUEADO: NIGHTMARE");
                    vReward = CrimsonLoc.Pick(
                        "Nightmare (chat noir aux yeux rouges) vous suit partout et donne +5% de Sang !",
                        "Nightmare (black cat with red eyes) follows you everywhere and grants +5% Blood!",
                        "Nightmare (gato negro de ojos rojos) te acompana en todos los mapas y da +5% de Sangre!");
                    break;
                case VictoryEndingKind.AlleysBlackRoses:
                    vTitle = CrimsonLoc.Pick("SORTILEGE DES PIQUES BRISE !", "SPIKE CURSE SHATTERED!", "HECHIZO DE LOS PICOS ROTO!");
                    vSub = CrimsonLoc.Pick("ESCORTE DE CHAUVES-SOURIS DEBLOQUEE", "BAT ENTOURAGE UNLOCKED", "SEQUITO DE MURCIELAGOS DESBLOQUEADO");
                    vReward = CrimsonLoc.Pick(
                        "Des roses noires fleurissent partout — 3 chauves-souris vous entourent (+3% Vitesse) !",
                        "Black roses bloom across the floor — 3 royal bats orbit you (+3% Speed)!",
                        "Brotan rosas negras del piso — 3 murcielagos te rodean (+3% Velocidad)!");
                    break;
                case VictoryEndingKind.BallroomSolarAscension:
                    vTitle = CrimsonLoc.Pick("SOUVERAIN DU JOUR ET DE LA NUIT !", "LORD OF DAY AND NIGHT!", "SOBERANO DEL DIA Y LA NOCHE!");
                    vSub = CrimsonLoc.Pick("FINAL ULTIME — COSTUME DORE GOTHIQUE", "GRAND FINALE — GOLDEN GOTHIC SUIT", "FINAL DEFINITIVO — TRAJE DORADO GOTICO");
                    vReward = CrimsonLoc.Pick(
                        "Vous avez absorbe le soleil ! Costume Dore Gothique debloque — vous pouvez marcher de jour !",
                        "You absorbed the sun! Golden Gothic Suit unlocked — you can walk even in broad daylight!",
                        "Absorbiste el sol! Traje Dorado Gotico desbloqueado — ahora puedes salir incluso de dia!");
                    break;
                default:
                    vTitle = CrimsonLoc.Pick("LE ROI DES VAMPIRES !", "THE VAMPIRE KING!", "EL REY DE LOS VAMPIROS!");
                    vSub = CrimsonLoc.Pick("COURONNE & CAPE ROYALE DEBLOQUEES", "ROYAL CROWN & CAPE UNLOCKED", "CORONA Y CAPA REAL DESBLOQUEADAS");
                    vReward = CrimsonLoc.Pick(
                        "Morgana est vaincue ! Brise ses 3 derniers sortileges dans les 3 cartes extra !",
                        "Morgana is vanquished! Shatter her 3 lingering curses across the 3 extra maps!",
                        "Morgana ha caido! Rompe sus 3 ultimos hechizos en los 3 mapas extra!");
                    break;
            }

            GUI.Label(new Rect(r.x + 16f, topY, w - 32f, 34f), vTitle, _moonVictoryTitleStyle);
            topY += 32f;
            GUI.Label(new Rect(r.x + 16f, topY, w - 32f, 24f), vSub, _moonVictorySubStyle);
            topY += 28f;

            GUI.Label(
                new Rect(r.x + 24f, topY, w - 48f, 34f),
                vReward,
                _centerBoldStyle);
            topY += 38f;

            // Tableau recapitulatif de la campagne
            float statsH = Mathf.Max(114f, r.yMax - topY - 112f);
            Rect statsBox = new Rect(r.x + 22f, topY, w - 44f, statsH);
            GUI.Box(statsBox, GUIContent.none, _cardStyle);

            float sy = statsBox.y + 10f;
            float lineH = 21f;
            string s1 = CrimsonLoc.Pick($"Temps de run : {FormatSurvivalTime(_state.runSurvivalTimeSec, false)}   |   Total : {FormatPlayTime(_state.totalPlayTimeSec)}", $"Run time: {FormatSurvivalTime(_state.runSurvivalTimeSec, false)}   |   Total: {FormatPlayTime(_state.totalPlayTimeSec)}", $"Tiempo partida: {FormatSurvivalTime(_state.runSurvivalTimeSec, false)}   |   Total: {FormatPlayTime(_state.totalPlayTimeSec)}");
            string s2 = CrimsonLoc.Pick($"Sang de la run : {GameCatalog.FormatNumber(_state.runBlood)} / 10T   |   Runs : {Math.Max(1, _state.totalRuns + 1)}", $"Run Blood: {GameCatalog.FormatNumber(_state.runBlood)} / 10T   |   Runs: {Math.Max(1, _state.totalRuns + 1)}", $"Sangre partida: {GameCatalog.FormatNumber(_state.runBlood)} / 10T   |   Partidas: {Math.Max(1, _state.totalRuns + 1)}");
            string s3 = CrimsonLoc.Pick($"Ascensions : {_state.semesters}   |   Reliques : {CrimsonBalance.CalcTotalMetaLevelsBought(_state)}", $"Ascensions: {_state.semesters}   |   Relics: {CrimsonBalance.CalcTotalMetaLevelsBought(_state)}", $"Ascensiones: {_state.semesters}   |   Reliquias: {CrimsonBalance.CalcTotalMetaLevelsBought(_state)}");
            string s4 = CrimsonLoc.Pick($"Missions : {_state.completedStoryMissions}/{GameCatalog.StoryMissions.Length}   |   Contrats : {_state.completedRunContracts}", $"Missions: {_state.completedStoryMissions}/{GameCatalog.StoryMissions.Length}   |   Contracts: {_state.completedRunContracts}", $"Misiones: {_state.completedStoryMissions}/{GameCatalog.StoryMissions.Length}   |   Contratos: {_state.completedRunContracts}");
            string s5 = CrimsonLoc.Pick($"Sang a vie : {GameCatalog.FormatNumber(_state.lifetimeBlood)}   |   Roses : {_state.roses}", $"Lifetime Blood: {GameCatalog.FormatNumber(_state.lifetimeBlood)}   |   Roses: {_state.roses}", $"Sangre total: {GameCatalog.FormatNumber(_state.lifetimeBlood)}   |   Rosas: {_state.roses}");

            GUI.color = GameCatalog.Hex("#f2cc72");
            GUI.Label(new Rect(statsBox.x + 10f, sy, statsBox.width - 20f, lineH), s1, _centerBoldStyle);
            GUI.color = GameCatalog.Hex("#f5e6e8");
            GUI.Label(new Rect(statsBox.x + 10f, sy + lineH, statsBox.width - 20f, lineH), s2, _centerBoldStyle);
            GUI.Label(new Rect(statsBox.x + 10f, sy + lineH * 2f, statsBox.width - 20f, lineH), s3, _centerBoldStyle);
            GUI.Label(new Rect(statsBox.x + 10f, sy + lineH * 3f, statsBox.width - 20f, lineH), s4, _centerBoldStyle);
            GUI.color = GameCatalog.Hex("#d4b4be");
            GUI.Label(new Rect(statsBox.x + 10f, sy + lineH * 4f, statsBox.width - 20f, lineH), s5, _centerBoldStyle);
            GUI.color = Color.white;

            // Boutons d'action (2 rangees : Continuer en avant, puis Revoir la cinematique + Nouvelle partie)
            float innerW = w - 44f;
            float row1Y = r.yMax - 98f;
            float row2Y = r.yMax - 52f;
            float btnGap = 12f;
            float halfW = (innerW - btnGap) * 0.5f;

            if (DrawBloodyButton("victory_ngplus", new Rect(r.x + 22f, row1Y, halfW, 38f), CrimsonLoc.Pick("POST-GAME : 3 CARTES EXTRA", "POST-GAME: 3 EXTRA MAPS", "POST-GAME: 3 MAPAS EXTRA"), _btnGoldStyle))
            {
                _showVictoryOverlay = false;
                _state.victoryModalDismissed = true;
                _state.gameCompletedOnce = true;
                SaveGame(false);
                OpenMapSelectorModal();
            }

            if (DrawBloodyButton("victory_continue", new Rect(r.x + 22f + halfW + btnGap, row1Y, halfW, 38f), CrimsonLoc.Pick("CONTINUER (NUIT ETERNELLE)", "CONTINUE (ETERNAL NIGHT)", "CONTINUAR (NOCHE ETERNA)"), _btnDarkStyle))
            {
                _showVictoryOverlay = false;
                _state.victoryModalDismissed = true;
                _state.ngPlusActive = false;
                InitNgPlusForActiveMap();
                SaveGame(false);
                ShowToast(CrimsonLoc.Pick("NUIT ETERNELLE ACTIVE", "ETERNAL NIGHT ACTIVE", "NOCHE ETERNA ACTIVA"));
            }

            if (DrawBloodyButton("victory_replay_cinematic", new Rect(r.x + 22f, row2Y, halfW, 36f), CrimsonLoc.Pick("REVOIR L'ANIMATION FINALE", "REPLAY ENDING ANIMATION", "VER ANIMACION FINAL"), _btnPurpleStyle))
            {
                _showVictoryOverlay = false;
                StartVictoryInGameSequence(_lastCompletedVictoryEnding);
            }

            if (DrawBloodyButton("victory_newgame", new Rect(r.x + 22f + halfW + btnGap, row2Y, halfW, 36f), CrimsonLoc.Pick("NOUVELLE PARTIE", "NEW GAME", "NUEVA PARTIDA"), _btnRedStyle))
            {
                OpenConfirm(
                    T("Reinitialiser ?"),
                    T("Tout effacer (Sang, Meute, Ameliorations et Roses) pour repartir de zero ?"),
                    () =>
                    {
                        _showVictoryOverlay = false;
                        ResetEverythingInternal();
                        ShowToast(T("Partie reinitialisee."));
                    });
            }

            GUI.color = prevC;
        }
    }
}

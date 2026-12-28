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
            // Differe l'affichage de la modale de victoire jusqu'a l'entree en jeu (CloseLandingAndEnterGame)
            // pour ne pas bloquer le bouton Armoire / Continuer sur l'ecran titre.
            _showVictoryOverlay = false;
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
                ShowToast(CrimsonLoc.Pick6(
                    "Sceau III brise : +" + GameCatalog.FormatNumber(sealBlood) + " Sang !",
                    "Seal III broken: +" + GameCatalog.FormatNumber(sealBlood) + " Blood!",
                    "Sello III roto: +" + GameCatalog.FormatNumber(sealBlood) + " Sangre!",
                    "Siegel III gebrochen: +" + GameCatalog.FormatNumber(sealBlood) + " Blut!",
                    "Sigillo III spezzato: +" + GameCatalog.FormatNumber(sealBlood) + " Sangue!",
                    "Selo III quebrado: +" + GameCatalog.FormatNumber(sealBlood) + " Sangue!"));
            }

            _state.EnsureValid();
            NotifyMissionEvent(MissionEventType.BossDefeated, 1);

            _sealBreakBannerTimer = 4.2f;
            _sealBreakBannerText = $"{T(seal.Name).ToUpperInvariant()} {CrimsonLoc.Pick("BRISE", "BROKEN", "ROTO")}  |  +{rewardRoses} R";
            _crimsonFlashAlpha = 0.45f;
            TriggerShake(0.45f, 0.38f);
            SpawnBurst(_playerPos + Vector2.up * 0.9f, 18, seal.AccentColor);
            SpawnParticle(_playerPos + Vector2.up * 0.3f, Vector2.zero, 1.35f, GameCatalog.Hex("#f2cc72"), ParticleKind.AscensionBeam, 1.6f);
            SpawnFloatLabel(_playerPos + Vector2.up * 2.2f, CrimsonLoc.Pick6("SCEAU BRISE !", "SEAL BROKEN!", "SELLO ROTO!", "SIEGEL GEBROCHEN!", "SIGILLO SPEZZATO!", "SELO QUEBRADO!") + $" +{rewardRoses} R", GameCatalog.Hex("#f2cc72"));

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
            CaptureVictoryRunRecords();
            SaveGame(false);

            _victoryIsReplay = false;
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
                GUI.Label(new Rect(r.xMax - 70f, r.y + 3f, 62f, 16f), CrimsonLoc.Pick6("BOSS !", "BOSS!", "JEFE!", "BOSS!", "BOSS!", "CHEFE!"), _moonTinyRightStyle);
            }
            else if (_bossActive)
            {
                GUI.color = GameCatalog.Hex("#fb7185");
                GUI.Label(new Rect(r.xMax - 70f, r.y + 3f, 62f, 16f), CrimsonLoc.Pick("BOSS", "BOSS", "JEFE"), _moonTinyRightStyle);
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
            GUILayout.Label(CrimsonLoc.Pick6($"Sceaux : {_state.lunarSealsBroken}/5  |  x{CrimsonBalance.CalcLunarSealBloodMult(_state):0.00}  |  {FormatPlayTime(_state.totalPlayTimeSec)}", $"Seals: {_state.lunarSealsBroken}/5  |  x{CrimsonBalance.CalcLunarSealBloodMult(_state):0.00}  |  {FormatPlayTime(_state.totalPlayTimeSec)}", $"Sellos: {_state.lunarSealsBroken}/5  |  x{CrimsonBalance.CalcLunarSealBloodMult(_state):0.00}  |  {FormatPlayTime(_state.totalPlayTimeSec)}", $"Siegel: {_state.lunarSealsBroken}/5  |  x{CrimsonBalance.CalcLunarSealBloodMult(_state):0.00}  |  {FormatPlayTime(_state.totalPlayTimeSec)}", $"Sigilli: {_state.lunarSealsBroken}/5  |  x{CrimsonBalance.CalcLunarSealBloodMult(_state):0.00}  |  {FormatPlayTime(_state.totalPlayTimeSec)}", $"Selos: {_state.lunarSealsBroken}/5  |  x{CrimsonBalance.CalcLunarSealBloodMult(_state):0.00}  |  {FormatPlayTime(_state.totalPlayTimeSec)}"), _smallStyle);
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
                    OpenVictoryOverlayModal();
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

                string statusTag = broken ? "[OK]" : (current ? (bossReady ? "[" + CrimsonLoc.Pick("BOSS", "BOSS", "JEFE") + "]" : "[>]") : "[-]");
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
    }
}

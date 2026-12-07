using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // Plaque essentielle haut-gauche : Sang (+Dime si active), Meute
        // (Charme & Roses sont affiches dans l'en-tete du Grimoire pour alleger le HUD)
        private void DrawMinimalTopLeftStats()
        {
            double passive = _state != null ? CrimsonBalance.CalcPassiveBloodPerSec(_state, GetBloodMultiplier()) : 0.0;
            int girls = GetTotalGirls();

            float w = 188f;
            if (passive > 0.0) w += 68f;
            if (girls >= 2) w += 66f;

            float introSlide = (1f - EaseOutCubic(_hudIntroT)) * -64f;
            Rect r = new Rect(HudLeft + 14f, 14f + introSlide, w, 46f);
            float plaqueHov = TrackHudHover("hud_stats_plaque", r, true);
            GUI.Box(r, GUIContent.none, _panelStyle);
            if (plaqueHov > 0.01f) DrawBloodyHoverOverlay(r, plaqueHov * 0.55f, false);

            float x = r.x + 12f;
            float y = r.y + 10f;

            // Sang (pulse or/cramoisi si seuil Loup-Garou depasse)
            double wolfThresh = CrimsonBalance.CalcWerewolfBloodThreshold(_state);
            bool wolfRisk = !_state.eternalNightAchieved && _state.blood >= wolfThresh;
            Color bloodCol = wolfRisk
                ? Color.Lerp(GameCatalog.Hex("#f2cc72"), GameCatalog.Hex("#ff3855"), 0.5f + 0.5f * Mathf.Sin(Time.time * 5f))
                : Color.Lerp(GameCatalog.Hex("#f5e6e8"), GameCatalog.Hex("#ff4563"), _bloodPopT * 0.8f);
            DrawCompactStat(x, y, 96f, "blood", GameCatalog.FormatNumber(_displayedBlood), bloodCol, _bloodPopT, wolfRisk);
            x += 98f;

            if (passive > 0.0)
            {
                Color prev = GUI.color;
                GUI.color = GameCatalog.Hex("#ff8095");
                GUI.Label(new Rect(x - 4f, y + 2f, 68f, 22f), "+" + GameCatalog.FormatNumber(passive) + "/s", _smallStyle);
                GUI.color = prev;
                x += 68f;
            }

            // Fin separateur vertical entre le Sang et le compteur de filles
            Color prevSep = GUI.color;
            GUI.color = new Color(0.72f, 0.35f, 0.48f, 0.36f);
            GUI.DrawTexture(new Rect(x - 5f, r.y + 10f, 1f, r.height - 20f), _whiteTex);
            GUI.color = prevSep;

            // Compteur de filles (icone fille pixel-art + couleur progressive vers le seuil Chasseur) + badge Combo Sang
            int hunterThresh = CrimsonBalance.CalcHunterThreshold(_state);
            bool packDanger = !_state.eternalNightAchieved && girls >= hunterThresh;
            Color packCol = packDanger
                ? Color.Lerp(GameCatalog.Hex("#ff3855"), Color.white, 0.35f + 0.35f * Mathf.Sin(Time.time * 7f))
                : (girls >= followerRedStartCount ? GameCatalog.Hex("#ff8095") : GameCatalog.Hex("#f5e6e8"));
            DrawCompactStat(x, y, 64f, "girl", girls.ToString(), packCol, _girlsPopT);
            if (girls >= 2)
            {
                DrawPackComboPill(x + 62f, y, girls, GetCrowdComboMult(), packDanger);
            }
        }

        private void DrawCompactStat(float x, float y, float w, string iconKey, string val, Color textCol, float popT, bool urgentPulse = false)
        {
            HudCompactStat.Draw(x, y, w, iconKey, val, textCol, popT, _statValStyle, _whiteTex, urgentPulse);
        }

        private Rect GetMinimapRect()
        {
            float w = 136f;
            float h = 92f;
            float introOff = (1f - EaseOutCubic(_hudIntroT)) * 130f;
            float drawerEase = EaseOutCubic(_drawerAnimT);
            float shopW = GetDrawerWidth();
            float closedX = HudRight - 14f + introOff - w;
            float openX = Mathf.Max(HudLeft + 14f, (HudRight - shopW - 10f) - w - 10f);
            float x = Mathf.Lerp(closedX, openX, drawerEase);
            float y = Mathf.Lerp(68f, 14f, drawerEase);
            return new Rect(x, y, w, h);
        }

        // Coin haut-droit : Grimoire [B], Pause [||], Son, et mini-radar discret
        private void DrawMinimalTopRightTools()
        {
            float toolsVis = 1f - EaseOutCubic(_drawerAnimT);
            Color prevCol = GUI.color;

            if (toolsVis > 0.02f)
            {
                float introOff = (1f - EaseOutCubic(_hudIntroT)) * 130f;
                float slideOff = (1f - toolsVis) * 145f;
                float right = HudRight - 14f + introOff + slideOff;

                GUI.color = new Color(1f, 1f, 1f, toolsVis);

                // 1. Bouton Grimoire [B / SEL]
                Rect grimBase = new Rect(right - 48f, 14f, 48f, 48f);
                float grimHov = TrackHudHover("btn_grimoire", grimBase, !_drawerOpen);
                Rect grimRect = ApplyHoverTransform(grimBase, grimHov, 2f, 2f);
                _tutorialRectGrimoireBtn = grimRect;
                if (GUI.Button(grimRect, GUIContent.none, _btnDarkStyle))
                {
                    if (_drawerOpen)
                    {
                        CloseDrawerAndMerchant();
                    }
                    else if (IsPlayerClimbingOrDropping())
                    {
                        ShowToast(CrimsonLoc.Pick(
                            "Descends de l'arbre pour ouvrir le Grimoire !",
                            "Climb down from the tree to open the Grimoire!",
                            "Baja del arbol para abrir el Grimorio!"));
                    }
                    else
                    {
                        OpenGrimoireTab(NormalizeVisibleGrimoireTab(_activeTab));
                    }
                    SpawnHudBloodBurst(grimRect, 7);
                }
                if (_hudSlotTex != null) GUI.DrawTexture(grimRect, _hudSlotTex);
                float gIconGrow = grimHov * 2.5f;
                GUI.DrawTexture(new Rect(grimRect.x + 9f - gIconGrow * 0.5f, grimRect.y + 5f - gIconGrow * 0.5f, 30f + gIconGrow, 30f + gIconGrow), PixelSpriteFactory.GetUiIcon("grimoire"));
                GUI.Label(new Rect(grimRect.x, grimRect.yMax - 16f, grimRect.width, 16f), GetActionHint("grimoire"), _keyStyle);
                DrawBloodyHoverOverlay(grimRect, grimHov, true);

                // Indicateur haute visibilite : Relique/Ascension prete (or) ou amelioration Boutique disponible (or/cramoisi)
                bool firstSelfSacReady = IsFirstSelfSacrificeReady();
                bool eternalReady = IsSeleneAwake() && _state != null && (HasAffordableMetaUpgrade() || CrimsonBalance.CalcRunPrestigePoints(_state, true, false) >= 1);
                int shopReadyCount = CountAffordableShopTotal();
                bool shopReady = shopReadyCount > 0 || HasAffordableUpgrade();
                if (firstSelfSacReady || eternalReady || shopReady)
                {
                    float gp = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 6.5f);
                    Color frameCol = (firstSelfSacReady || eternalReady)
                        ? GameCatalog.Hex("#fde047")
                        : Color.Lerp(GameCatalog.Hex("#f2cc72"), GameCatalog.Hex("#ff3855"), 0.35f * (1f - gp));

                    // Halo + bordure lumineuse 2px autour du bouton Grimoire
                    GUI.color = new Color(frameCol.r, frameCol.g, frameCol.b, (0.20f + 0.16f * gp) * toolsVis);
                    GUI.DrawTexture(new Rect(grimRect.x - 3f, grimRect.y - 3f, grimRect.width + 6f, grimRect.height + 6f), _whiteTex);

                    GUI.color = new Color(frameCol.r, frameCol.g, frameCol.b, (0.78f + 0.22f * gp) * toolsVis);
                    GUI.DrawTexture(new Rect(grimRect.x - 1f, grimRect.y - 1f, grimRect.width + 2f, 2f), _whiteTex);
                    GUI.DrawTexture(new Rect(grimRect.x - 1f, grimRect.yMax - 1f, grimRect.width + 2f, 2f), _whiteTex);
                    GUI.DrawTexture(new Rect(grimRect.x - 1f, grimRect.y - 1f, 2f, grimRect.height + 2f), _whiteTex);
                    GUI.DrawTexture(new Rect(grimRect.xMax - 1f, grimRect.y - 1f, 2f, grimRect.height + 2f), _whiteTex);

                    // Pastille compteur haute visibilite + onde expansive en haut a droite du Grimoire
                    float wave = Mathf.Repeat(Time.unscaledTime * 1.35f, 1f);
                    float ringPad = wave * 9f;
                    int badgeTotal = shopReadyCount + (eternalReady ? CountAffordableEternalTotal() : 0);
                    string badgeTxt = badgeTotal > 9 ? "9+" : (badgeTotal > 0 ? badgeTotal.ToString() : "!");
                    Color badgeCol = (firstSelfSacReady || eternalReady) ? GameCatalog.Hex("#fde047") : GameCatalog.Hex("#ff2a55");
                    Rect badgeR = new Rect(grimRect.xMax - 17f, grimRect.y - 5f, 21f, 16f);

                    GUI.color = new Color(badgeCol.r, badgeCol.g, badgeCol.b, (1f - wave) * 0.65f * toolsVis);
                    GUI.DrawTexture(new Rect(badgeR.x - ringPad * 0.5f, badgeR.y - ringPad * 0.5f, badgeR.width + ringPad, badgeR.height + ringPad), _whiteTex);

                    GUI.color = new Color(badgeCol.r, badgeCol.g, badgeCol.b, 0.98f * toolsVis);
                    GUI.DrawTexture(badgeR, _whiteTex);
                    GUI.color = new Color(1f, 0.98f, 0.85f, 0.90f * toolsVis);
                    GUI.DrawTexture(new Rect(badgeR.x, badgeR.y, badgeR.width, 1f), _whiteTex);
                    GUI.DrawTexture(new Rect(badgeR.x, badgeR.yMax - 1f, badgeR.width, 1f), _whiteTex);
                    GUI.DrawTexture(new Rect(badgeR.x, badgeR.y, 1f, badgeR.height), _whiteTex);
                    GUI.DrawTexture(new Rect(badgeR.xMax - 1f, badgeR.y, 1f, badgeR.height), _whiteTex);

                    GUI.color = (firstSelfSacReady || eternalReady)
                        ? new Color(0.08f, 0.02f, 0.07f, toolsVis)
                        : new Color(1f, 0.98f, 0.96f, toolsVis);
                    GUI.Label(new Rect(badgeR.x - 1f, badgeR.y - 1f, badgeR.width + 2f, badgeR.height + 2f), badgeTxt, _keyStyle);
                    GUI.color = new Color(1f, 1f, 1f, toolsVis);
                }

                // 2. Bouton Menu / Pause discret (||)
                Rect pauseBase = new Rect(grimBase.x - 42f, 20f, 36f, 36f);
                float pauseHov = TrackHudHover("btn_pause", pauseBase, !_drawerOpen);
                Rect pauseRect = ApplyHoverTransform(pauseBase, pauseHov, 1.5f, 1.5f);
                if (GUI.Button(pauseRect, "||", _btnDarkStyle))
                {
                    SetPaused(true);
                    SpawnHudBloodBurst(pauseRect, 5);
                }
                DrawBloodyHoverOverlay(pauseRect, pauseHov, false);

                // 3. Bouton Son discret
                Rect sndBase = new Rect(pauseBase.x - 42f, 20f, 36f, 36f);
                float sndHov = TrackHudHover("btn_sound", sndBase, !_drawerOpen);
                Rect sndRect = ApplyHoverTransform(sndBase, sndHov, 1.5f, 1.5f);
                if (GUI.Button(sndRect, GUIContent.none, _btnDarkStyle))
                {
                    _state.soundOn = !_state.soundOn;
                    _audio.SoundEnabled = _state.soundOn;
                    SaveGame(false);
                    SpawnHudBloodBurst(sndRect, 5);
                }
                GUI.DrawTexture(new Rect(sndRect.x + 8f, sndRect.y + 8f, 20f, 20f),
                    PixelSpriteFactory.GetUiIcon(_state.soundOn ? "sound_on" : "sound_off"));
                DrawBloodyHoverOverlay(sndRect, sndHov, false);
            }

            // Mini-radar gothique compact (136x92), toujours visible et glissant en haut-droit de la zone jouable
            GUI.color = Color.white;
            Rect mm = GetMinimapRect();
            DrawMinimap(mm.x, mm.y, mm.width, mm.height, 1f);
            GUI.color = prevCol;
        }

        private static string FormatSurvivalTime(float totalSec, bool includeTenths)
        {
            float clamped = Mathf.Max(0f, totalSec);
            int totalTenths = Mathf.FloorToInt(clamped * 10f);
            int tenths = totalTenths % 10;
            int whole = totalTenths / 10;
            int h = whole / 3600;
            int m = (whole % 3600) / 60;
            int s = whole % 60;
            if (h > 0)
                return includeTenths ? $"{h}:{m:00}:{s:00}.{tenths}" : $"{h}:{m:00}:{s:00}";
            return includeTenths ? $"{m:00}:{s:00}.{tenths}" : $"{m:00}:{s:00}";
        }

        private GUIStyle _timerDigitStyle;

        private void EnsureTimerDigitStyle()
        {
            if (_timerDigitStyle != null || !_stylesInit) return;
            _timerDigitStyle = new GUIStyle(_centerBoldStyle)
            {
                fontSize = 15,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false
            };
        }

        private Rect GetSurvivalTimerRect()
        {
            Rect mm = GetMinimapRect();
            return new Rect(mm.x, mm.yMax + 6f, mm.width, 30f);
        }

        private float GetTopCenterBelowTimerY()
        {
            float introSlide = (1f - EaseOutCubic(_hudIntroT)) * -64f;
            return 74f + introSlide;
        }

        private static Color GetNightPhaseAccentColor(int phase)
        {
            switch (phase)
            {
                case 1: return GameCatalog.Hex("#c084fc");
                case 2: return GameCatalog.Hex("#fb923c");
                case 3: return GameCatalog.Hex("#f2cc72");
                default: return GameCatalog.Hex("#c41230");
            }
        }

        // Chrono de survie epure a droite sous la minimap : uniquement sablier + chiffres
        private void DrawSurvivalTimerPill()
        {
            if (_state == null || _isDead || _showVictoryOverlay) return;
            EnsureTimerDigitStyle();

            bool slowMo = IsMenuSlowMotionActive();
            int phase = _currentNightPhase;
            bool hasHours = _state.runSurvivalTimeSec >= 3600f;
            Rect r = GetSurvivalTimerRect();
            float hov = TrackHudHover("hud_survival_timer", r, !slowMo);

            Color prev = GUI.color;
            GUI.color = Color.white;
            GUI.Box(r, GUIContent.none, _panelStyle);
            if (hov > 0.01f) DrawBloodyHoverOverlay(r, hov * 0.45f, false);

            // Fin liseret superieur discret (or doux en ralenti menu, sinon teinte de la nuit)
            Color accent = slowMo ? GameCatalog.Hex("#f2cc72") : GetNightPhaseAccentColor(phase);
            float accentAlpha = slowMo ? (0.65f + 0.30f * Mathf.Sin(Time.unscaledTime * 3.5f)) : 0.72f;
            GUI.color = new Color(accent.r, accent.g, accent.b, accentAlpha);
            GUI.DrawTexture(new Rect(r.x + 5f, r.y + 2f, r.width - 10f, 2f), _whiteTex);

            // Bloc centre : icone sablier + chiffres uniquement (ex. 01:03)
            float iconX = r.x + (hasHours ? 18f : 28f);
            Texture2D icon = PixelSpriteFactory.GetUiIcon("hourglass");
            if (icon != null)
            {
                GUI.color = slowMo ? GameCatalog.Hex("#f2cc72") : Color.white;
                GUI.DrawTexture(new Rect(iconX, r.y + 7f, 16f, 16f), icon);
            }

            string timeTxt = FormatSurvivalTime(_state.runSurvivalTimeSec, false);
            GUI.color = slowMo ? GameCatalog.Hex("#f2cc72") : GameCatalog.Hex("#f5e6e8");
            GUI.Label(new Rect(iconX + 22f, r.y + 2f, r.xMax - (iconX + 26f), r.height - 4f), timeTxt, _timerDigitStyle ?? _centerBoldStyle);

            GUI.color = prev;
        }

        // Alertes temporaires de combat (predateurs actifs, Varehim & battue) sous la barre de Sang centrale
        private void DrawMinimalThreatPill()
        {
            bool varehimActive = GetActiveVarehimTimeLeft() > 0f;
            bool varehimAltarLocked = IsAltarBlockedByVarehim();
            bool peacefulEternal = IsPeacefulEternalNightActive();
            if (peacefulEternal && !varehimActive && !varehimAltarLocked) return;

            CountActivePredators(out int activeHunters, out int activeWolves, out int activeElites, out int activeAlphas);
            CountSpecialEnemies(out int activeHounds, out int activeExorcists);
            int activeWolfBosses = CountActiveWerewolfBosses();
            bool raidActive = !peacefulEternal && IsInquisitionRaidActive();
            bool showNormalPredators = !peacefulEternal && (activeHunters > 0 || activeWolves > 0);

            if (!varehimActive && !varehimAltarLocked && !showNormalPredators && !raidActive) return;

            float shopW = GetDrawerWidth();
            float cx = Mathf.Lerp(HudCenterX, HudLeft + (HudSafeW - shopW) * 0.5f, EaseOutCubic(_drawerAnimT));
            float nextBannerY = GetTopCenterBelowTimerY();

            if (varehimAltarLocked)
            {
                nextBannerY = DrawVarehimAltarLockBanner(cx, nextBannerY);
                GUI.color = Color.white;
            }

            if (varehimActive)
            {
                nextBannerY = DrawVarehimHuntBanner(cx, nextBannerY);
                GUI.color = Color.white;
            }

            // Puces compactes cote-a-cote uniquement quand des predateurs sont actifs
            if (showNormalPredators)
            {
                float chipY = nextBannerY;
                float chipH = 26f;
                float pulse = 0.80f + 0.20f * Mathf.Sin(Time.unscaledTime * 9f);
                float alpha = 0.96f * Mathf.Max(0.35f, _threatAnimT);

                bool both = activeHunters > 0 && activeWolves > 0;
                float chipW = both ? 140f : 162f;
                float gap = 6f;
                float startX = both ? (cx - chipW - gap * 0.5f) : (cx - chipW * 0.5f);

                if (activeHunters > 0)
                {
                    DrawPredatorChip(
                        new Rect(startX, chipY, chipW, chipH),
                        "hunter",
                        HudThreatBannerText.Hunters(activeHunters, activeElites, activeHounds, activeExorcists),
                        activeElites > 0 ? GameCatalog.Hex("#f2cc72") : GameCatalog.Hex("#66d9ff"),
                        pulse, alpha);
                    startX += chipW + gap;
                }

                if (activeWolves > 0)
                {
                    DrawPredatorChip(
                        new Rect(startX, chipY, chipW, chipH),
                        "wolf",
                        HudThreatBannerText.Wolves(activeWolves, activeAlphas, activeWolfBosses),
                        activeWolfBosses > 0 ? GameCatalog.Hex("#fb923c") : (activeAlphas > 0 ? GameCatalog.Hex("#ff4563") : GameCatalog.Hex("#ff9c42")),
                        pulse, alpha);
                }

                nextBannerY = chipY + chipH + 5f;
                GUI.color = Color.white;
            }

            if (raidActive)
            {
                DrawInquisitionRaidBanner(cx, nextBannerY);
            }
        }

        private void DrawPredatorChip(Rect r, string iconKey, string label, Color accent, float pulse, float alpha)
        {
            Color prev = GUI.color;
            GUI.color = new Color(1f, pulse, pulse, alpha);
            GUI.Box(r, GUIContent.none, _alertBannerStyle);

            GUI.color = new Color(accent.r, accent.g, accent.b, alpha);
            GUI.DrawTexture(new Rect(r.x + 2f, r.y + 2f, 3f, r.height - 4f), _whiteTex);
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(new Rect(r.x + 8f, r.y + 3f, 16f, 16f), PixelSpriteFactory.GetUiIcon(iconKey));

            GUI.color = new Color(accent.r, accent.g, accent.b, alpha);
            GUI.Label(new Rect(r.x + 26f, r.y + 2f, r.width - 30f, r.height - 4f), label, _keyStyle);
            DrawBloodyHoverOverlay(r, 0.45f * pulse, false);
            GUI.color = prev;
        }
    }
}

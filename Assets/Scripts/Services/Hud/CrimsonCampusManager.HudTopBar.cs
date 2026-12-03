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
            Rect r = new Rect(14f, 14f + introSlide, w, 46f);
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

            // Meute (couleur progressive vers le seuil Chasseur) + badge Combo Sang en direct
            int hunterThresh = CrimsonBalance.CalcHunterThreshold(_state);
            bool packDanger = !_state.eternalNightAchieved && girls >= hunterThresh;
            Color packCol = packDanger
                ? Color.Lerp(GameCatalog.Hex("#ff3855"), Color.white, 0.35f + 0.35f * Mathf.Sin(Time.time * 7f))
                : (girls >= followerRedStartCount ? GameCatalog.Hex("#ff8095") : GameCatalog.Hex("#f5e6e8"));
            DrawCompactStat(x, y, 64f, "heart", girls.ToString(), packCol, _girlsPopT);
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
            float closedX = UiW - 14f + introOff - w;
            float openX = Mathf.Max(14f, (UiW - shopW - 10f) - w - 10f);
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
                float right = UiW - 14f + introOff + slideOff;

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

        private Rect GetSurvivalTimerRect()
        {
            float shopW = GetDrawerWidth();
            float drawerEase = EaseOutCubic(_drawerAnimT);
            float cx = Mathf.Lerp(UiW * 0.5f, (UiW - shopW) * 0.5f, drawerEase);
            bool slowMo = IsMenuSlowMotionActive();
            bool hasHours = _state != null && _state.runSurvivalTimeSec >= 3600f;
            int pactPct = _state != null ? CrimsonBalance.CalcBloodPactBonusPct(_state.activeBloodPacts) : 0;
            float baseW = slowMo ? (hasHours ? 222f : 200f) : (hasHours ? 176f : 156f);
            if (pactPct > 0) baseW += 48f;
            float w = baseW;
            float h = 30f;
            float introSlide = (1f - EaseOutCubic(_hudIntroT)) * -58f;
            float y = 14f + introSlide;

            float x = cx - w * 0.5f;
            float minX = GetTopLeftHudRect().xMax + 10f;
            float maxX = Mathf.Min(UiW - shopW * drawerEase - 16f - w, GetMinimapRect().x - 10f - w);
            if (minX <= maxX)
                x = Mathf.Clamp(x, minX, maxX);
            else
                x = Mathf.Max(14f, Mathf.Min(x, maxX));

            return new Rect(x, y, w, h);
        }

        private float GetTopCenterBelowTimerY()
        {
            float introSlide = (1f - EaseOutCubic(_hudIntroT)) * -58f;
            return 50f + introSlide;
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

        // Chrono de survie + heure de la nuit en haut au centre (ralenti a x0.10 dans les menus)
        private void DrawSurvivalTimerPill()
        {
            if (_state == null || _isDead || _showVictoryOverlay) return;

            bool slowMo = IsMenuSlowMotionActive();
            int phase = _currentNightPhase;
            int pactPct = CrimsonBalance.CalcBloodPactBonusPct(_state.activeBloodPacts);
            Rect r = GetSurvivalTimerRect();
            float hov = TrackHudHover("hud_survival_timer", r, !slowMo);

            Color prev = GUI.color;
            GUI.color = Color.white;
            GUI.Box(r, GUIContent.none, _panelStyle);
            if (hov > 0.01f) DrawBloodyHoverOverlay(r, hov * 0.45f, false);

            // Fin liseret superieur (or doux en ralenti menu, sinon couleur du palier de nuit)
            Color accent = slowMo ? GameCatalog.Hex("#f2cc72") : GetNightPhaseAccentColor(phase);
            float accentAlpha = slowMo ? (0.65f + 0.30f * Mathf.Sin(Time.unscaledTime * 3.5f)) : 0.78f;
            GUI.color = new Color(accent.r, accent.g, accent.b, accentAlpha);
            GUI.DrawTexture(new Rect(r.x + 5f, r.y + 2f, r.width - 10f, 2f), _whiteTex);

            // Icone sablier gothique
            Texture2D icon = PixelSpriteFactory.GetUiIcon("hourglass");
            if (icon != null)
            {
                GUI.color = slowMo ? GameCatalog.Hex("#f2cc72") : Color.white;
                GUI.DrawTexture(new Rect(r.x + 8f, r.y + 7f, 16f, 16f), icon);
            }

            // Badge heure de la nuit (00h / 02h / 04h / AUBE)
            string phaseTxt = _state.eternalNightAchieved
                ? CrimsonLoc.Pick("ETERN.", "ETERN.", "ETERN.")
                : CrimsonBalance.GetNightPhaseShortLabel(phase);
            GUI.color = _state.eternalNightAchieved ? GameCatalog.Hex("#c084fc") : GetNightPhaseAccentColor(phase);
            GUI.Label(new Rect(r.x + 25f, r.y + 5f, 38f, r.height - 10f), phaseTxt, _keyStyle);

            string timeTxt = FormatSurvivalTime(_state.runSurvivalTimeSec, slowMo);
            float rightReserve = (slowMo ? 34f : 0f) + (pactPct > 0 ? 48f : 0f);
            GUI.color = slowMo ? GameCatalog.Hex("#f2cc72") : GameCatalog.Hex("#f5e6e8");
            GUI.Label(new Rect(r.x + 62f, r.y + 3f, r.width - 68f - rightReserve, r.height - 6f), timeTxt, _centerBoldStyle);

            float rightCursor = r.xMax - 4f;
            if (slowMo)
            {
                rightCursor -= 34f;
                GUI.color = new Color(0.95f, 0.80f, 0.45f, 0.88f);
                GUI.Label(new Rect(rightCursor, r.y + 5f, 34f, r.height - 10f), "x0.1", _keyStyle);
            }
            if (pactPct > 0)
            {
                rightCursor -= 48f;
                GUI.color = GameCatalog.Hex("#ff6b8b");
                GUI.Label(new Rect(rightCursor, r.y + 5f, 48f, r.height - 10f), $"+{pactPct}%R", _keyStyle);
            }

            GUI.color = prev;
        }

        // Jauge de Menace compacte & puces predateurs en haut-centre ("Show, don't tell")
        private void DrawMinimalThreatPill()
        {
            if (_state.eternalNightAchieved) return;

            int followers = GetTotalGirls();
            int threatTier = CrimsonBalance.CalcEffectiveThreatTier(_state, followers);
            double wolfThresh = CrimsonBalance.CalcWerewolfBloodThreshold(_state);
            bool wolfRisk = _state.blood >= wolfThresh;
            CountActivePredators(out int activeHunters, out int activeWolves, out int activeElites, out int activeAlphas);
            CountSpecialEnemies(out int activeHounds, out int activeExorcists);

            // Cache la jauge tant qu'aucune tension n'est presente
            if (_hunterHeat <= 2f && threatTier <= 0 && _enemies.Count == 0 && !wolfRisk && !IsInquisitionRaidActive()) return;

            float shopW = GetDrawerWidth();
            float cx = Mathf.Lerp(UiW * 0.5f, (UiW - shopW) * 0.5f, EaseOutCubic(_drawerAnimT));
            float y = GetTopCenterBelowTimerY();

            double riskMult = CrimsonBalance.CalcRiskBloodMultiplier(_state, activeHunters, activeWolves, threatTier);
            float boxW = wolfRisk ? 242f : 216f;
            float boxH = 30f;
            Rect boxR = new Rect(cx - boxW * 0.5f, y, boxW, boxH);
            GUI.Box(boxR, GUIContent.none, _panelStyle);

            Color prev = GUI.color;
            // Icone menace + niveau compact
            GUI.DrawTexture(new Rect(boxR.x + 8f, y + 6f, 18f, 18f), PixelSpriteFactory.GetUiIcon("threat"));
            float barX = boxR.x + 30f;
            if (threatTier > 0)
            {
                GUI.color = threatTier >= 4 ? GameCatalog.Hex("#ff4563") : GameCatalog.Hex("#f2cc72");
                GUI.Label(new Rect(boxR.x + 26f, y + 5f, 36f, 20f), "N." + threatTier, _keyStyle);
                barX = boxR.x + 62f;
            }

            float rightPad = wolfRisk ? 28f : 9f;
            float barW = Mathf.Max(74f, boxR.xMax - rightPad - barX);
            Rect frameR = new Rect(barX, y + 5f, barW, 20f);

            float heatFrac = Mathf.Clamp01(_hunterHeat / 100f);
            GUI.color = new Color(0.08f, 0.02f, 0.09f, 0.92f);
            GUI.DrawTexture(new Rect(frameR.x + 2f, frameR.y + 2f, frameR.width - 4f, frameR.height - 4f), _whiteTex);

            if (heatFrac > 0.005f)
            {
                Color fillCol = heatFrac >= 0.75f
                    ? Color.Lerp(GameCatalog.Hex("#ef1d42"), GameCatalog.Hex("#f2cc72"), 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f))
                    : Color.Lerp(GameCatalog.Hex("#38bdf8"), GameCatalog.Hex("#ef1d42"), heatFrac);
                GUI.color = fillCol;
                GUI.DrawTexture(new Rect(frameR.x + 3f, frameR.y + 3f, (frameR.width - 6f) * heatFrac, frameR.height - 6f), _whiteTex);
            }

            GUI.color = Color.white;
            if (_threatBarFrameTex != null)
                GUI.DrawTexture(frameR, _threatBarFrameTex, ScaleMode.StretchToFill);

            int thresh = CrimsonBalance.CalcHunterThreshold(_state);
            string gaugeTxt = riskMult > 1.05
                ? $"{followers}/{thresh}  x{riskMult:0.0}"
                : $"{followers}/{thresh}";
            GUI.color = _hunterHeat >= 80f ? GameCatalog.Hex("#fde047") : GameCatalog.Hex("#f5e6e8");
            GUI.Label(new Rect(frameR.x, frameR.y + 1f, frameR.width, frameR.height - 2f), gaugeTxt, _keyStyle);

            // Indicateur visuel Loup-Garou (icone pulsante sans texte)
            if (wolfRisk)
            {
                float wp = 0.60f + 0.40f * Mathf.Sin(Time.unscaledTime * 7f);
                GUI.color = new Color(1f, 0.72f, 0.35f, wp);
                GUI.DrawTexture(new Rect(boxR.xMax - 24f, y + 6f, 18f, 18f), PixelSpriteFactory.GetUiIcon("wolf"));
            }

            GUI.color = prev;

            // Puces compactes cote-a-cote pour les predateurs actifs (1-2 mots + icone)
            float nextBannerY = boxR.yMax + 5f;
            if (activeHunters > 0 || activeWolves > 0)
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
                        HudThreatBannerText.Wolves(activeWolves, activeAlphas),
                        activeAlphas > 0 ? GameCatalog.Hex("#ff4563") : GameCatalog.Hex("#ff9c42"),
                        pulse, alpha);
                }

                nextBannerY = chipY + chipH + 5f;
                GUI.color = Color.white;
            }

            if (IsInquisitionRaidActive())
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

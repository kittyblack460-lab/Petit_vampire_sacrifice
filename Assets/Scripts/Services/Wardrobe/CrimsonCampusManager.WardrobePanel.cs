using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Visual 4-tab Castle Wardrobe Panel:
    /// - Tab 0: TENUES (8 outfits, 3-column grid)
    /// - Tab 1: ACCESSOIRES (3 stacked cumulative slots: TETE, VISAGE, COU)
    /// - Tab 2: COIFFURE (5 hairstyles + 8 circular hair color swatches)
    /// - Tab 3: YEUX & AURA (7 vampiric eye colors + 6 gothic aura tints)
    /// Includes golden NEW badges per tab and per item, Presets + Surprise bar,
    /// focused Item Details + Blood/Objective progression bar, and Landing/Pause footer.
    /// </summary>
    public partial class CrimsonCampusManager
    {
        private Rect _wardrobeActiveScrollVis;

        private void DrawWardrobeOptionsPanel(Rect panelR)
        {
            GUI.BeginGroup(panelR);
            float w = panelR.width;
            float h = panelR.height;

            // Suivi souris unique en espace panelR pour eviter les conflits de coordonnees ScrollView / palette
            if (!_usingGamepad && Event.current != null && Event.current.type == EventType.Repaint)
            {
                Vector2 panelMp = Event.current.mousePosition;
                if ((panelMp - _wardrobeLastMousePos).sqrMagnitude >= 4f)
                {
                    _wardrobeLastMousePos = panelMp;
                    _wardrobeHoverLocked = false;
                }
            }

            // Dark gothic velvet panel backdrop
            GUI.color = new Color(0.07f, 0.03f, 0.10f, 0.92f);
            GUI.DrawTexture(new Rect(0f, 0f, w, h), _whiteTex);

            // Warm flickering torchlight spill along the left edge next to the castle stage
            Texture2D radialGlow = WardrobeCastleBackdrop.GetRadialLightTexture();
            if (radialGlow != null)
            {
                float torchSpill = _wardrobeStageAnim != null ? _wardrobeStageAnim.RightTorchFlicker : 0.9f;
                GUI.color = new Color(1f, 0.52f, 0.14f, 0.09f * torchSpill);
                GUI.DrawTexture(new Rect(-70f, h * 0.12f, 150f, h * 0.56f), radialGlow);
            }

            GUI.color = new Color(0.86f, 0.66f, 0.36f, 0.35f);
            GUI.DrawTexture(new Rect(0f, 0f, w, 1.5f), _whiteTex);
            GUI.DrawTexture(new Rect(0f, h - 1.5f, w, 1.5f), _whiteTex);
            GUI.DrawTexture(new Rect(0f, 0f, 1.5f, h), _whiteTex);
            GUI.DrawTexture(new Rect(w - 1.5f, 0f, 1.5f, h), _whiteTex);
            GUI.color = Color.white;

            // 1. Main Section Tabs: [LB/L1] TENUES | ACCESSOIRES | COIFFURE | YEUX & AURA | DASH | REVEIL [RB/R1]
            bool showPadBadges = WardrobeGamepadBadges.ShouldShowGamepadBadges(_usingGamepad);
            float tabY = 10f;
            float tabH = 32f;
            float tabGap = 5f;
            float shoulderSlotW = showPadBadges ? 26f : 0f;
            float tabsStartX = 14f + (showPadBadges ? shoulderSlotW + 4f : 0f);
            float tabsAvailW = w - 28f - (showPadBadges ? (shoulderSlotW + 4f) * 2f : 0f);
            string[] tabLabels =
            {
                CrimsonLoc.Pick("TENUES", "OUTFITS", "TRAJES"),
                CrimsonLoc.Pick("ACCESSOIRES", "ACCESSORIES", "ACCESORIOS"),
                CrimsonLoc.Pick("COIFFURE", "HAIRSTYLE", "PEINADO"),
                CrimsonLoc.Pick("YEUX & AURA", "EYES & AURA", "OJOS Y AURA"),
                "DASH",
                CrimsonLoc.Pick6("REVEIL", "AWAKENING", "DESPERTAR", "ERWACHEN", "RISVEGLIO", "DESPERTAR")
            };
            if (_touchMode)
            {
                DrawTouchWardrobePanel(w, h, tabLabels);
                GUI.EndGroup();
                return;
            }
            float[] tabWidths = GetWardrobeTabWidths(tabLabels, _tabActiveStyle, tabsAvailW - tabGap * (WardrobeTabCount - 1));

            if (showPadBadges)
            {
                float bh = 16f;
                Rect lbR = new Rect(14f, tabY + (tabH - bh) * 0.5f, shoulderSlotW, bh);
                Rect rbR = new Rect(w - 14f - shoulderSlotW, tabY + (tabH - bh) * 0.5f, shoulderSlotW, bh);
                WardrobeGamepadBadges.DrawBadge(lbR, WardrobeGamepadBadges.BadgeKind.LB, _whiteTex);
                WardrobeGamepadBadges.DrawBadge(rbR, WardrobeGamepadBadges.BadgeKind.RB, _whiteTex);
            }

            float tabX = tabsStartX;
            for (int i = 0; i < WardrobeTabCount; i++)
            {
                Rect tr = new Rect(tabX, tabY, tabWidths[i], tabH);
                tabX += tabWidths[i] + tabGap;
                if (DrawBloodyButton($"wd_tab_{i}", tr, tabLabels[i], _wardrobeTab == i ? _tabActiveStyle : _tabInactiveStyle))
                {
                    SwitchWardrobeTab(i);
                }
                if (_wardrobeTab == i)
                    DrawLandingStyleFocusGlow(tr, GameCatalog.Hex("#e11d48"), 0.72f);

                int unseenTab = GetWardrobeUnseenInTab(i);
                if (unseenTab > 0)
                    DrawWardrobeTabNewBadge(tr, unseenTab);
            }

            // 2. Presets (1 / 2 / 3 / Save) & Surprise bar
            float presetsY = tabY + tabH + 6f;
            float presetsH = 32f;
            Rect presetsR = new Rect(14f, presetsY, w - 28f, presetsH);
            DrawWardrobePresetsBar(presetsR);

            // 3. Layout bottom blocks (Footer + Details Bar + optional Hair Colors tray)
            float footerH = 42f;
            float detailsH = 68f;
            float colorTrayH = _wardrobeTab == 2 ? 78f : 0f;
            float gridY = presetsR.yMax + 6f;
            float detailsY = h - footerH - detailsH - 4f;
            float colorTrayY = detailsY - colorTrayH - (_wardrobeTab == 2 ? 6f : 0f);
            float gridBottom = _wardrobeTab == 2 ? (colorTrayY - 6f) : (detailsY - 6f);
            float gridH = Mathf.Max(110f, gridBottom - gridY);

            Rect gridViewport = new Rect(14f, gridY, w - 28f, gridH);
            if (_wardrobeTab == 0) DrawWardrobeOutfitsGrid(gridViewport);
            else if (_wardrobeTab == 1) DrawWardrobeAccessoriesScroll(gridViewport);
            else if (_wardrobeTab == 2) DrawWardrobeHairStylesGrid(gridViewport);
            else if (_wardrobeTab == WardrobeDashTab) DrawWardrobeDashScroll(gridViewport);
            else if (_wardrobeTab == WardrobeRebirthTab) DrawWardrobeRebirthScroll(gridViewport);
            else DrawWardrobeEyesAndAuraScroll(gridViewport);

            if (_wardrobeTab == 2)
            {
                Rect colorTrayR = new Rect(14f, colorTrayY, w - 28f, colorTrayH);
                DrawWardrobeHairColorCircles(colorTrayR);
            }

            // 4. Focused Item Details & Progression bar
            Rect detailsR = new Rect(14f, detailsY, w - 28f, detailsH);
            DrawWardrobeDetailsBar(detailsR);

            // 5. Footer action button(s): Back to Title (from Landing), Back to Pause / Play, or Close (from Victory)
            float footY = h - footerH + 4f;
            if (_wardrobeReturnToLanding)
            {
                float backW = Mathf.Clamp(w * 0.56f, 210f, 320f);
                string backTitleLbl = CrimsonLoc.Pick("RETOUR ACCUEIL", "BACK TO TITLE", "VOLVER AL INICIO");
                if (DrawWardrobeBadgeButton("wd_back_landing", new Rect((w - backW) * 0.5f, footY, backW, 34f), backTitleLbl, _btnRedStyle,
                    showPadBadges, WardrobeGamepadBadges.BadgeKind.East, false, false))
                {
                    _blockWorldMouseUntilRelease = true;
                    CloseWardrobeModal(resumeGameDirectly: false);
                    GUI.EndGroup();
                    return;
                }
            }
            else if (_wardrobeReturnToPause)
            {
                float actBtnW = (w - 38f) * 0.5f;
                string backLbl = CrimsonLoc.Pick("RETOUR PAUSE", "BACK TO PAUSE", "VOLVER A PAUSA");
                string playLbl = CrimsonLoc.Pick("JOUER", "PLAY", "SEGUIR JUGANDO");
                if (DrawWardrobeBadgeButton("wd_back_pause", new Rect(14f, footY, actBtnW, 34f), backLbl, _btnDarkStyle,
                    showPadBadges, WardrobeGamepadBadges.BadgeKind.East, false, false))
                {
                    _blockWorldMouseUntilRelease = true;
                    CloseWardrobeModal(resumeGameDirectly: false);
                    GUI.EndGroup();
                    return;
                }
                if (DrawWardrobeBadgeButton("wd_resume_play", new Rect(24f + actBtnW, footY, actBtnW, 34f), playLbl, _btnRedStyle,
                    showPadBadges, WardrobeGamepadBadges.BadgeKind.Start, false, false))
                {
                    _blockWorldMouseUntilRelease = true;
                    CloseWardrobeModal(resumeGameDirectly: true);
                    GUI.EndGroup();
                    return;
                }
            }
            else
            {
                float playW = Mathf.Clamp(w * 0.56f, 210f, 320f);
                string playLbl = CrimsonLoc.Pick("JOUER", "PLAY", "SEGUIR JUGANDO");
                if (DrawWardrobeBadgeButton("wd_resume_play", new Rect((w - playW) * 0.5f, footY, playW, 34f), playLbl, _btnRedStyle,
                    showPadBadges, WardrobeGamepadBadges.BadgeKind.East, false, false))
                {
                    _blockWorldMouseUntilRelease = true;
                    CloseWardrobeModal(resumeGameDirectly: true);
                    GUI.EndGroup();
                    return;
                }
            }

            GUI.EndGroup();
        }

        private void DrawWardrobeTabNewBadge(Rect tabR, int unseenCount)
        {
            string txt = unseenCount == 1 ? "NEW" : (unseenCount > 9 ? "+9" : ("+" + unseenCount));
            float bw = unseenCount == 1 ? 30f : 24f;
            float bh = 13f;
            Rect br = new Rect(tabR.xMax - bw + 2f, tabR.y - 4f, bw, bh);
            DrawWardrobeNewPill(br, txt);
        }

        private void DrawWardrobeNewPill(Rect r, string text)
        {
            float pulse = 0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 5.2f);
            GUI.color = PixelDraw.Hex("#3b1a07");
            GUI.DrawTexture(new Rect(r.x - 1f, r.y - 1f, r.width + 2f, r.height + 2f), _whiteTex);
            GUI.color = Color.Lerp(GameCatalog.Hex("#d99a26"), GameCatalog.Hex("#fde047"), pulse * 0.65f);
            GUI.DrawTexture(r, _whiteTex);
            GUI.color = PixelDraw.Hex("#18070d");
            GUI.Label(r, text, new GUIStyle(_keyStyle) { alignment = TextAnchor.MiddleCenter, fontSize = 8 });
            GUI.color = Color.white;
        }

        private void DrawWardrobeOutfitsGrid(Rect viewport)
        {
            int count = WardrobeCatalog.Outfits.Length;
            const int cols = 3;
            float gap = 8f;
            int rows = Mathf.CeilToInt(count / (float)cols);
            float tileH = _touchMode ? 170f : 114f;
            float contentH = rows * (tileH + gap) + 4f;
            bool hasScroll = contentH > viewport.height;
            float innerW = viewport.width - (hasScroll ? 18f : 4f);
            float tileW = Mathf.Floor((innerW - gap * (cols - 1)) / cols);

            if (hasScroll && _wardrobeHoverLocked && count > 0)
            {
                int focusRow = Mathf.Clamp(_wardrobeFocusIdx, 0, count - 1) / cols;
                ScrollWardrobeIntoView(viewport.height, focusRow * (tileH + gap), tileH + 4f);
            }

            BeginWardrobeGrid(viewport, innerW, contentH);
            _wardrobeActiveScrollVis = new Rect(_wardrobeScroll.x, _wardrobeScroll.y, innerW, viewport.height);
            for (int i = 0; i < count; i++)
            {
                WardrobeOutfitDef o = WardrobeCatalog.Outfits[i];
                int col = i % cols;
                int row = i / cols;
                Rect tileR = new Rect(col * (tileW + gap) + 2f, row * (tileH + gap) + 2f, tileW, tileH);

                bool unlocked = WardrobeCatalog.IsOutfitUnlocked(_state, o);
                bool equipped = _state.wardrobeOutfitId == o.Id && string.IsNullOrEmpty(_wardrobePreviewOutfitId);
                bool tryingLocked = _wardrobePreviewOutfitId == o.Id;
                bool unseen = unlocked && WardrobeCatalog.IsItemUnseen(_state, WardrobeCatalog.MakeItemKey("outfit:", o.Id));
                string lockBadge = unlocked ? "" : WardrobeCatalog.GetOutfitLockText(o);
                Texture2D iconTex = WardrobeItemIconService.GetOutfitThumbnail(o.Id);

                if (DrawWardrobeTileCard(tileR, o.GetName(), iconTex, unlocked, equipped, tryingLocked,
                    o.IsLegendary, unseen, lockBadge, 0, i, 74f))
                {
                    SelectWardrobeOutfit(i);
                }
            }
            GUI.EndScrollView();
        }

        private void DrawWardrobeAccessoriesScroll(Rect viewport)
        {
            int cols = _touchMode ? 3 : 4;
            float gap = 6f;
            float headerH = _touchMode ? 40f : 22f;
            float sectionGap = 8f;
            float tileH = _touchMode ? 156f : 88f;

            WardrobeAccessoryDef[][] groups =
            {
                WardrobeCatalog.GetAccessoriesForSlot(WardrobeAccessorySlot.Head),
                WardrobeCatalog.GetAccessoriesForSlot(WardrobeAccessorySlot.Face),
                WardrobeCatalog.GetAccessoriesForSlot(WardrobeAccessorySlot.Neck)
            };

            float[] sectionTops = new float[3];
            float totalH = 2f;
            for (int s = 0; s < 3; s++)
            {
                sectionTops[s] = totalH;
                int rows = Mathf.CeilToInt(groups[s].Length / (float)cols);
                totalH += headerH + 4f + rows * (tileH + gap) + sectionGap;
            }

            bool hasScroll = totalH > viewport.height;
            float innerW = viewport.width - (hasScroll ? 18f : 4f);
            float tileW = Mathf.Floor((innerW - gap * (cols - 1) - 4f) / cols);

            if (hasScroll && _wardrobeHoverLocked)
            {
                int fSec = Mathf.Clamp(_wardrobeFocusSubSection, 0, 2);
                int fIdx = Mathf.Clamp(_wardrobeFocusIdx, 0, groups[fSec].Length - 1);
                int fRow = fIdx / cols;
                float top = sectionTops[fSec] + headerH + 4f + fRow * (tileH + gap);
                ScrollWardrobeIntoView(viewport.height, top - headerH, tileH + headerH + 8f);
            }

            BeginWardrobeGrid(viewport, innerW, totalH);
            _wardrobeActiveScrollVis = new Rect(_wardrobeScroll.x, _wardrobeScroll.y, innerW, viewport.height);
            for (int s = 0; s < 3; s++)
            {
                WardrobeAccessorySlot slot = (WardrobeAccessorySlot)s;
                WardrobeAccessoryDef[] defs = groups[s];
                float y = sectionTops[s];

                string eqId = WardrobeCatalog.GetEquippedAccessoryForSlot(_state, slot);
                string eqName = WardrobeCatalog.FindAccessory(eqId).GetName();
                DrawWardrobeSectionHeader(new Rect(2f, y, innerW - 4f, headerH), WardrobeCatalog.GetSlotLabel(slot), eqName);

                float gridTop = y + headerH + 4f;
                string prevId = GetPreviewAccessoryForSlot(slot);

                for (int i = 0; i < defs.Length; i++)
                {
                    WardrobeAccessoryDef a = defs[i];
                    int col = i % cols;
                    int row = i / cols;
                    Rect tileR = new Rect(2f + col * (tileW + gap), gridTop + row * (tileH + gap), tileW, tileH);

                    bool unlocked = WardrobeCatalog.IsAccessoryUnlocked(_state, a);
                    bool equipped = eqId == a.Id && string.IsNullOrEmpty(prevId);
                    bool tryingLocked = prevId == a.Id;
                    bool isLegendary = a.UnlockKind == WardrobeUnlockKind.VampireKingStory;
                    bool unseen = unlocked && a.Id != WardrobeCatalog.DefaultAccessoryId
                        && WardrobeCatalog.IsItemUnseen(_state, WardrobeCatalog.MakeItemKey("acc:", a.Id));
                    string lockBadge = unlocked ? "" : WardrobeCatalog.GetAccessoryLockText(a);
                    Texture2D iconTex = WardrobeStyleIconService.GetAccessoryThumbnail(a.Id);

                    if (DrawWardrobeTileCard(tileR, a.GetName(), iconTex, unlocked, equipped, tryingLocked,
                        isLegendary, unseen, lockBadge, s, i, 50f))
                    {
                        SelectWardrobeAccessory(slot, i);
                    }
                }
            }
            GUI.EndScrollView();
        }

        private void DrawWardrobeHairStylesGrid(Rect viewport)
        {
            int count = WardrobeCatalog.HairStyles.Length;
            const int cols = 3;
            float gap = 8f;
            int rows = Mathf.CeilToInt(count / (float)cols);
            float tileH = _touchMode ? 170f : 114f;
            float contentH = rows * (tileH + gap) + 4f;
            bool hasScroll = contentH > viewport.height;
            float innerW = viewport.width - (hasScroll ? 18f : 4f);
            float tileW = Mathf.Floor((innerW - gap * (cols - 1)) / cols);

            if (hasScroll && _wardrobeHoverLocked && _wardrobeFocusSubSection == 0 && count > 0)
            {
                int focusRow = Mathf.Clamp(_wardrobeFocusIdx, 0, count - 1) / cols;
                ScrollWardrobeIntoView(viewport.height, focusRow * (tileH + gap), tileH + 4f);
            }

            string hairCol = GetEffectivePreviewHairColorId();
            BeginWardrobeGrid(viewport, innerW, contentH);
            _wardrobeActiveScrollVis = new Rect(_wardrobeScroll.x, _wardrobeScroll.y, innerW, viewport.height);
            for (int i = 0; i < count; i++)
            {
                WardrobeHairStyleDef hs = WardrobeCatalog.HairStyles[i];
                int col = i % cols;
                int row = i / cols;
                Rect tileR = new Rect(col * (tileW + gap) + 2f, row * (tileH + gap) + 2f, tileW, tileH);

                bool unlocked = WardrobeCatalog.IsHairStyleUnlocked(_state, hs);
                bool equipped = _state.wardrobeHairStyleId == hs.Id && string.IsNullOrEmpty(_wardrobePreviewHairStyleId);
                bool tryingLocked = _wardrobePreviewHairStyleId == hs.Id;
                bool unseen = unlocked && WardrobeCatalog.IsItemUnseen(_state, WardrobeCatalog.MakeItemKey("hair:", hs.Id));
                string lockBadge = unlocked ? "" : WardrobeCatalog.FormatBloodShort(hs.RequiredLifetimeBlood);
                Texture2D iconTex = WardrobeItemIconService.GetHairStyleThumbnail(hs.Id, hairCol);

                if (DrawWardrobeTileCard(tileR, hs.GetName(), iconTex, unlocked, equipped, tryingLocked,
                    false, unseen, lockBadge, 0, i, 72f))
                {
                    SelectWardrobeHairStyle(i);
                }
            }
            GUI.EndScrollView();
        }

        private void DrawWardrobeEyesAndAuraScroll(Rect viewport)
        {
            float gap = 7f;
            float headerH = _touchMode ? 40f : 22f;
            float sectionGap = 10f;

            int eyeCols = _touchMode ? 3 : 4;
            int eyeCount = WardrobeCatalog.EyeColors.Length;
            int eyeRows = Mathf.CeilToInt(eyeCount / (float)eyeCols);
            float eyeTileH = _touchMode ? 156f : 88f;

            const int auraCols = 3;
            int auraCount = WardrobeCatalog.AuraColors.Length;
            int auraRows = Mathf.CeilToInt(auraCount / (float)auraCols);
            float auraTileH = _touchMode ? 156f : 92f;

            float eyeTop = 2f;
            float auraTop = eyeTop + headerH + 4f + eyeRows * (eyeTileH + gap) + sectionGap;
            float totalH = auraTop + headerH + 4f + auraRows * (auraTileH + gap) + 4f;

            bool hasScroll = totalH > viewport.height;
            float innerW = viewport.width - (hasScroll ? 18f : 4f);
            float eyeTileW = Mathf.Floor((innerW - gap * (eyeCols - 1) - 4f) / eyeCols);
            float auraTileW = Mathf.Floor((innerW - gap * (auraCols - 1) - 4f) / auraCols);

            if (hasScroll && _wardrobeHoverLocked)
            {
                if (_wardrobeFocusSubSection == 0)
                {
                    int fRow = Mathf.Clamp(_wardrobeFocusIdx, 0, eyeCount - 1) / eyeCols;
                    ScrollWardrobeIntoView(viewport.height, eyeTop + fRow * (eyeTileH + gap), eyeTileH + headerH + 8f);
                }
                else
                {
                    int fRow = Mathf.Clamp(_wardrobeFocusIdx, 0, auraCount - 1) / auraCols;
                    ScrollWardrobeIntoView(viewport.height, auraTop + fRow * (auraTileH + gap), auraTileH + headerH + 8f);
                }
            }

            BeginWardrobeGrid(viewport, innerW, totalH);
            _wardrobeActiveScrollVis = new Rect(_wardrobeScroll.x, _wardrobeScroll.y, innerW, viewport.height);

            // Sub-section 0: Eye Colors
            string eyeTitle = CrimsonLoc.Pick("COULEUR DES YEUX", "EYE COLOR", "COLOR DE OJOS");
            string curEyeName = WardrobeCatalog.FindEyeColor(_state.wardrobeEyeColorId).GetName();
            DrawWardrobeSectionHeader(new Rect(2f, eyeTop, innerW - 4f, headerH), eyeTitle, curEyeName);

            float eyeGridY = eyeTop + headerH + 4f;
            for (int i = 0; i < eyeCount; i++)
            {
                WardrobeEyeColorDef e = WardrobeCatalog.EyeColors[i];
                int col = i % eyeCols;
                int row = i / eyeCols;
                Rect tileR = new Rect(2f + col * (eyeTileW + gap), eyeGridY + row * (eyeTileH + gap), eyeTileW, eyeTileH);

                bool unlocked = WardrobeCatalog.IsEyeColorUnlocked(_state, e);
                bool equipped = _state.wardrobeEyeColorId == e.Id && string.IsNullOrEmpty(_wardrobePreviewEyeColorId);
                bool tryingLocked = _wardrobePreviewEyeColorId == e.Id;
                bool unseen = unlocked && WardrobeCatalog.IsItemUnseen(_state, WardrobeCatalog.MakeItemKey("eye:", e.Id));
                string lockBadge = unlocked ? "" : WardrobeCatalog.FormatBloodShort(e.RequiredLifetimeBlood);
                Texture2D iconTex = WardrobeStyleIconService.GetEyeColorThumbnail(e.Id, e.DarkHex, e.MidHex, e.HiHex);

                if (DrawWardrobeTileCard(tileR, e.GetName(), iconTex, unlocked, equipped, tryingLocked,
                    false, unseen, lockBadge, 0, i, 48f))
                {
                    SelectWardrobeEyeColor(i);
                }
            }

            // Sub-section 1: Aura Tints
            string auraTitle = CrimsonLoc.Pick("TEINTE D'AURA", "AURA TINT", "COLOR DE AURA");
            string curAuraName = WardrobeCatalog.FindAuraColor(_state.wardrobeAuraColorId).GetName();
            DrawWardrobeSectionHeader(new Rect(2f, auraTop, innerW - 4f, headerH), auraTitle, curAuraName);

            float auraGridY = auraTop + headerH + 4f;
            for (int i = 0; i < auraCount; i++)
            {
                WardrobeAuraColorDef a = WardrobeCatalog.AuraColors[i];
                int col = i % auraCols;
                int row = i / auraCols;
                Rect tileR = new Rect(2f + col * (auraTileW + gap), auraGridY + row * (auraTileH + gap), auraTileW, auraTileH);

                bool unlocked = WardrobeCatalog.IsAuraColorUnlocked(_state, a);
                bool equipped = _state.wardrobeAuraColorId == a.Id && string.IsNullOrEmpty(_wardrobePreviewAuraColorId);
                bool tryingLocked = _wardrobePreviewAuraColorId == a.Id;
                bool unseen = unlocked && WardrobeCatalog.IsItemUnseen(_state, WardrobeCatalog.MakeItemKey("aura:", a.Id));
                string lockBadge = unlocked ? "" : WardrobeCatalog.FormatBloodShort(a.RequiredLifetimeBlood);
                Texture2D iconTex = WardrobeStyleIconService.GetAuraColorThumbnail(a.Id, a.PrimaryHex, a.SecondaryHex);

                if (DrawWardrobeTileCard(tileR, a.GetName(), iconTex, unlocked, equipped, tryingLocked,
                    false, unseen, lockBadge, 1, i, 52f))
                {
                    SelectWardrobeAuraColor(i);
                }
            }

            GUI.EndScrollView();
        }

        private void ScrollWardrobeIntoView(float viewportH, float itemTop, float itemH)
        {
            float itemBot = itemTop + itemH;
            if (itemTop < _wardrobeScroll.y) _wardrobeScroll.y = Mathf.Max(0f, itemTop);
            else if (itemBot > _wardrobeScroll.y + viewportH) _wardrobeScroll.y = Mathf.Max(0f, itemBot - viewportH);
        }

        private void DrawWardrobeSectionHeader(Rect r, string title, string equippedName)
        {
            if (_touchMode)
            {
                GUI.color = TouchGold;
                GUI.Label(r, title, _wardrobeTouchText);
                GUI.color = Color.white;
                return;
            }
            GUI.color = new Color(0.11f, 0.04f, 0.16f, 0.86f);
            GUI.DrawTexture(r, _whiteTex);
            GUI.color = new Color(0.86f, 0.66f, 0.36f, 0.35f);
            GUI.DrawTexture(new Rect(r.x, r.yMax - 1f, r.width, 1f), _whiteTex);

            GUI.color = GameCatalog.Hex("#f2cc72");
            GUI.Label(new Rect(r.x + 8f, r.y, r.width * 0.50f, r.height), title,
                new GUIStyle(_keyStyle) { alignment = TextAnchor.MiddleLeft, fontSize = 10 });

            GUI.color = new Color(0.84f, 0.78f, 0.92f, 0.86f);
            GUI.Label(new Rect(r.x + r.width * 0.45f, r.y, r.width * 0.55f - 8f, r.height), equippedName,
                new GUIStyle(_smallStyle) { alignment = TextAnchor.MiddleRight, fontSize = 10 });
            GUI.color = Color.white;
        }

        private bool DrawWardrobeTileCard(
            Rect r,
            string label,
            Texture2D iconTex,
            bool unlocked,
            bool equipped,
            bool tryingLocked,
            bool isLegendary,
            bool isUnseen,
            string lockBadge,
            int subSection,
            int idx,
            float maxIconSz)
        {
            if (_touchMode)
                return DrawTouchWardrobeTile(r, label, iconTex, equipped, tryingLocked, isUnseen,
                    unlocked ? "" : lockBadge, subSection, idx);

            if (!_usingGamepad && Event.current != null && Event.current.type == EventType.Repaint)
            {
                Vector2 mp = Event.current.mousePosition;
                if (!_wardrobeHoverLocked && _wardrobeActiveScrollVis.Contains(mp) && r.Contains(mp))
                {
                    _wardrobeFocusZone = WardrobeFocusZone.Grid;
                    _wardrobeFocusSubSection = subSection;
                    _wardrobeFocusIdx = idx;
                }
            }

            bool focused = IsWardrobeGridFocused() && _wardrobeFocusSubSection == subSection && _wardrobeFocusIdx == idx;

            Color bg = equipped
                ? new Color(0.26f, 0.08f, 0.16f, 0.96f)
                : (tryingLocked
                    ? new Color(0.18f, 0.09f, 0.18f, 0.92f)
                    : (unlocked
                        ? (focused ? new Color(0.18f, 0.09f, 0.24f, 0.94f) : new Color(0.11f, 0.06f, 0.16f, 0.90f))
                        : new Color(0.06f, 0.04f, 0.09f, 0.84f)));
            GUI.color = bg;
            GUI.DrawTexture(r, _whiteTex);

            Color border = equipped
                ? GameCatalog.Hex("#f59e0b")
                : (tryingLocked
                    ? GameCatalog.Hex("#fb7185")
                    : (isUnseen
                        ? GameCatalog.Hex("#facc15")
                        : (isLegendary
                            ? new Color(0.95f, 0.72f, 0.25f, unlocked ? 0.82f : 0.48f)
                            : (focused ? GameCatalog.Hex("#e11d48") : new Color(0.55f, 0.40f, 0.65f, 0.30f)))));
            float bw = (equipped || focused || tryingLocked || isUnseen) ? 2f : 1f;
            GUI.color = border;
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, bw), _whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.yMax - bw, r.width, bw), _whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.y, bw, r.height), _whiteTex);
            GUI.DrawTexture(new Rect(r.xMax - bw, r.y, bw, r.height), _whiteTex);
            GUI.color = Color.white;

            float textReserve = unlocked ? 24f : 30f;
            float iconAreaH = r.height - textReserve - 6f;
            float iconSz = Mathf.Min(r.width - 14f, iconAreaH, maxIconSz);
            Rect iconR = new Rect(r.x + (r.width - iconSz) * 0.5f, r.y + 6f + (iconAreaH - iconSz) * 0.45f, iconSz, iconSz);
            if (iconTex != null)
            {
                GUI.color = unlocked ? Color.white : new Color(0.75f, 0.70f, 0.82f, 0.52f);
                GUI.DrawTexture(iconR, iconTex, ScaleMode.ScaleToFit, true);
                GUI.color = Color.white;
            }

            if (isUnseen)
            {
                string newLbl = r.width >= 112f
                    ? CrimsonLoc.Pick("NOUVEAU", "NEW", "NUEVO")
                    : "NEW";
                float nw = newLbl.Length > 4 ? 50f : 30f;
                DrawWardrobeNewPill(new Rect(r.x + 4f, r.y + 4f, nw, 13f), newLbl);
            }
            else if (isLegendary)
            {
                Rect legR = new Rect(r.x + 4f, r.y + 4f, 42f, 13f);
                GUI.color = new Color(0.85f, 0.58f, 0.10f, unlocked ? 0.88f : 0.48f);
                GUI.DrawTexture(legR, _whiteTex);
                GUI.color = PixelDraw.Hex("#140812");
                GUI.Label(legR, "GAME+", new GUIStyle(_keyStyle) { alignment = TextAnchor.MiddleCenter, fontSize = 8 });
                GUI.color = Color.white;
            }

            if (equipped)
            {
                Rect eqR = new Rect(r.xMax - 22f, r.y + 4f, 18f, 14f);
                GUI.color = new Color(0.95f, 0.72f, 0.18f, 0.92f);
                GUI.DrawTexture(eqR, _whiteTex);
                GUI.color = PixelDraw.Hex("#140812");
                GUI.Label(eqR, "OK", new GUIStyle(_keyStyle) { alignment = TextAnchor.MiddleCenter, fontSize = 8 });
                GUI.color = Color.white;
            }

            int titleFs = r.width < 110f ? 9 : 10;
            if (unlocked)
            {
                GUI.color = equipped ? GameCatalog.Hex("#fde047") : Color.white;
                GUI.Label(new Rect(r.x + 3f, r.yMax - 21f, r.width - 6f, 18f), label,
                    new GUIStyle(_smallStyle) { alignment = TextAnchor.MiddleCenter, fontSize = titleFs });
            }
            else
            {
                GUI.color = new Color(0.78f, 0.72f, 0.84f, 0.88f);
                GUI.Label(new Rect(r.x + 3f, r.yMax - 28f, r.width - 6f, 13f), label,
                    new GUIStyle(_smallStyle) { alignment = TextAnchor.MiddleCenter, fontSize = titleFs });
                GUI.color = isLegendary ? GameCatalog.Hex("#fbbf24") : GameCatalog.Hex("#fb7185");
                GUI.Label(new Rect(r.x + 3f, r.yMax - 15f, r.width - 6f, 13f), lockBadge,
                    new GUIStyle(_smallStyle) { alignment = TextAnchor.MiddleCenter, fontSize = 8 });
            }
            GUI.color = Color.white;

            if (Event.current != null && Event.current.type == EventType.MouseDown && Event.current.button == 0
                && _wardrobeActiveScrollVis.Contains(Event.current.mousePosition) && r.Contains(Event.current.mousePosition))
            {
                _wardrobeFocusZone = WardrobeFocusZone.Grid;
                _wardrobeFocusSubSection = subSection;
                _wardrobeFocusIdx = idx;
                Event.current.Use();
                return true;
            }
            return false;
        }

        private void DrawWardrobeHairColorCircles(Rect r)
        {
            int count = WardrobeCatalog.HairColors.Length;
            bool trayFocused = IsWardrobeGridFocused() && _wardrobeTab == 2 && _wardrobeFocusSubSection == 1;
            int focusedColIdx = count > 0 ? Mathf.Clamp(_wardrobeColorFocusIdx, 0, count - 1) : 0;

            GUI.color = trayFocused
                ? new Color(0.12f, 0.04f, 0.15f, 0.94f)
                : new Color(0.05f, 0.02f, 0.08f, 0.88f);
            GUI.DrawTexture(r, _whiteTex);
            if (trayFocused)
            {
                float pulse = 0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 7f);
                GUI.color = new Color(0.92f, 0.18f, 0.36f, 0.68f + 0.28f * pulse);
                GUI.DrawTexture(new Rect(r.x, r.y, r.width, 2f), _whiteTex);
                GUI.DrawTexture(new Rect(r.x, r.yMax - 2f, r.width, 2f), _whiteTex);
                GUI.DrawTexture(new Rect(r.x, r.y, 2f, r.height), _whiteTex);
                GUI.DrawTexture(new Rect(r.xMax - 2f, r.y, 2f, r.height), _whiteTex);
            }
            else
            {
                GUI.color = new Color(0.86f, 0.66f, 0.36f, 0.32f);
                GUI.DrawTexture(new Rect(r.x, r.y, r.width, 1f), _whiteTex);
                GUI.DrawTexture(new Rect(r.x, r.yMax - 1f, r.width, 1f), _whiteTex);
            }
            GUI.color = Color.white;

            string activeColId = GetEffectivePreviewHairColorId();
            WardrobeHairColorDef displayDef = trayFocused && count > 0
                ? WardrobeCatalog.HairColors[focusedColIdx]
                : WardrobeCatalog.FindHairColor(activeColId);
            bool displayLocked = !WardrobeCatalog.IsHairColorUnlocked(_state, displayDef);

            string leftTitle = CrimsonLoc.Pick("COULEUR DE CHEVEUX", "HAIR COLOR", "COLOR DE CABELLO");
            GUI.color = trayFocused ? GameCatalog.Hex("#fde047") : GameCatalog.Hex("#f2cc72");
            GUI.Label(new Rect(r.x + 12f, r.y + 3f, r.width * 0.56f, 18f),
                leftTitle,
                new GUIStyle(_keyStyle) { alignment = TextAnchor.MiddleLeft, fontSize = 10 });

            GUI.color = displayLocked ? GameCatalog.Hex("#fb7185") : Color.white;
            string rightTag = displayLocked
                ? $"{displayDef.GetName()} ({WardrobeCatalog.FormatBloodShort(displayDef.RequiredLifetimeBlood)})"
                : displayDef.GetName();
            GUI.Label(new Rect(r.x + r.width * 0.45f, r.y + 3f, r.width * 0.55f - 12f, 18f), rightTag,
                new GUIStyle(_smallStyle) { alignment = TextAnchor.MiddleRight, fontSize = 10 });
            GUI.color = Color.white;

            float availW = r.width - 24f;
            float circleSz = Mathf.Clamp(Mathf.Min(36f, (availW - (count - 1) * 8f) / count), 26f, 38f);
            float gap = count > 1 ? Mathf.Min(14f, (availW - circleSz * count) / (count - 1)) : 0f;
            float rowW = circleSz * count + gap * (count - 1);
            float startX = r.x + (r.width - rowW) * 0.5f;
            float cy = r.y + 24f + Mathf.Max(0f, (r.height - 28f - circleSz) * 0.5f);

            for (int i = 0; i < count; i++)
            {
                WardrobeHairColorDef hc = WardrobeCatalog.HairColors[i];
                bool unlocked = WardrobeCatalog.IsHairColorUnlocked(_state, hc);
                bool selected = activeColId == hc.Id;
                bool unseen = unlocked && WardrobeCatalog.IsItemUnseen(_state, WardrobeCatalog.MakeItemKey("haircol:", hc.Id));
                bool circleFocused = trayFocused && focusedColIdx == i;
                Rect cr = new Rect(startX + i * (circleSz + gap), cy, circleSz, circleSz);

                if (!_usingGamepad && Event.current != null && Event.current.type == EventType.Repaint)
                {
                    Vector2 mp = Event.current.mousePosition;
                    if (!_wardrobeHoverLocked && cr.Contains(mp))
                    {
                        _wardrobeFocusZone = WardrobeFocusZone.Grid;
                        _wardrobeFocusSubSection = 1;
                        _wardrobeColorFocusIdx = i;
                    }
                }

                if (circleFocused)
                {
                    float p = 0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 8f);
                    Rect fr = new Rect(cr.x - 3f, cr.y - 3f, cr.width + 6f, cr.height + 6f);
                    GUI.color = new Color(0.95f, 0.20f, 0.40f, 0.24f * p);
                    GUI.DrawTexture(fr, _whiteTex);
                    GUI.color = new Color(0.98f, 0.84f, 0.88f, 0.85f * p);
                    GUI.DrawTexture(new Rect(fr.x, fr.y, fr.width, 2f), _whiteTex);
                    GUI.DrawTexture(new Rect(fr.x, fr.yMax - 2f, fr.width, 2f), _whiteTex);
                    GUI.DrawTexture(new Rect(fr.x, fr.y, 2f, fr.height), _whiteTex);
                    GUI.DrawTexture(new Rect(fr.xMax - 2f, fr.y, 2f, fr.height), _whiteTex);
                }

                Texture2D circleTex = WardrobeItemIconService.GetColorCircleTexture(hc.Id, selected, !unlocked);
                GUI.color = Color.white;
                GUI.DrawTexture(cr, circleTex, ScaleMode.ScaleToFit, true);

                if (unseen)
                {
                    DrawWardrobeNewPill(new Rect(cr.xMax - 18f, cr.y - 3f, 22f, 11f), "NEW");
                }

                if (Event.current != null && Event.current.type == EventType.MouseDown && Event.current.button == 0 && cr.Contains(Event.current.mousePosition))
                {
                    _wardrobeFocusZone = WardrobeFocusZone.Grid;
                    _wardrobeFocusSubSection = 1;
                    _wardrobeColorFocusIdx = i;
                    SelectWardrobeHairColor(i);
                    Event.current.Use();
                }
            }
        }

        private void SelectWardrobeOutfit(int index)
        {
            if (_state == null || index < 0 || index >= WardrobeCatalog.Outfits.Length) return;
            WardrobeOutfitDef def = WardrobeCatalog.Outfits[index];
            if (!WardrobeCatalog.IsOutfitUnlocked(_state, def))
            {
                _wardrobePreviewOutfitId = def.Id;
                _wardrobePreviewLockReason = $"{def.GetName()}  -  {WardrobeCatalog.GetOutfitLockText(def)}";
                _wardrobeEquipFlash = 0.35f;
                _audio?.Play("click");
                return;
            }
            _state.wardrobeOutfitId = def.Id;
            MarkWardrobeItemSeen(WardrobeCatalog.MakeItemKey("outfit:", def.Id));
            _wardrobePreviewOutfitId = null;
            RefreshWardrobeLockBanner();
            OnWardrobeEquipSuccess();
        }

        private void SelectWardrobeAccessory(WardrobeAccessorySlot slot, int indexInSlot)
        {
            if (_state == null) return;
            WardrobeAccessoryDef[] defs = WardrobeCatalog.GetAccessoriesForSlot(slot);
            if (indexInSlot < 0 || indexInSlot >= defs.Length) return;
            WardrobeAccessoryDef def = defs[indexInSlot];
            if (!WardrobeCatalog.IsAccessoryUnlocked(_state, def))
            {
                SetPreviewAccessoryForSlot(slot, def.Id);
                _wardrobePreviewLockReason = $"{def.GetName()}  -  {WardrobeCatalog.GetAccessoryLockText(def)}";
                _wardrobeEquipFlash = 0.35f;
                _audio?.Play("click");
                return;
            }
            WardrobeCatalog.SetEquippedAccessoryForSlot(_state, slot, def.Id);
            if (def.Id != WardrobeCatalog.DefaultAccessoryId)
                MarkWardrobeItemSeen(WardrobeCatalog.MakeItemKey("acc:", def.Id));
            SetPreviewAccessoryForSlot(slot, null);
            RefreshWardrobeLockBanner();
            OnWardrobeEquipSuccess();
        }

        private void SelectWardrobeHairStyle(int index)
        {
            if (_state == null || index < 0 || index >= WardrobeCatalog.HairStyles.Length) return;
            WardrobeHairStyleDef def = WardrobeCatalog.HairStyles[index];
            if (!WardrobeCatalog.IsHairStyleUnlocked(_state, def))
            {
                _wardrobePreviewHairStyleId = def.Id;
                _wardrobePreviewLockReason = $"{def.GetName()}  -  {WardrobeCatalog.FormatBloodShort(def.RequiredLifetimeBlood)}";
                _wardrobeEquipFlash = 0.35f;
                _audio?.Play("click");
                return;
            }
            _state.wardrobeHairStyleId = def.Id;
            MarkWardrobeItemSeen(WardrobeCatalog.MakeItemKey("hair:", def.Id));
            _wardrobePreviewHairStyleId = null;
            RefreshWardrobeLockBanner();
            OnWardrobeEquipSuccess();
        }

        private void SelectWardrobeHairColor(int colorIndex)
        {
            if (_state == null || colorIndex < 0 || colorIndex >= WardrobeCatalog.HairColors.Length) return;
            WardrobeHairColorDef def = WardrobeCatalog.HairColors[colorIndex];
            if (!WardrobeCatalog.IsHairColorUnlocked(_state, def))
            {
                _wardrobePreviewHairColorId = def.Id;
                _wardrobePreviewLockReason = $"{def.GetName()}  -  {WardrobeCatalog.FormatBloodShort(def.RequiredLifetimeBlood)}";
                _wardrobeEquipFlash = 0.35f;
                _audio?.Play("click");
                return;
            }
            _state.wardrobeHairColorId = def.Id;
            MarkWardrobeItemSeen(WardrobeCatalog.MakeItemKey("haircol:", def.Id));
            _wardrobePreviewHairColorId = null;
            RefreshWardrobeLockBanner();
            OnWardrobeEquipSuccess();
        }

        private void SelectWardrobeEyeColor(int index)
        {
            if (_state == null || index < 0 || index >= WardrobeCatalog.EyeColors.Length) return;
            WardrobeEyeColorDef def = WardrobeCatalog.EyeColors[index];
            if (!WardrobeCatalog.IsEyeColorUnlocked(_state, def))
            {
                _wardrobePreviewEyeColorId = def.Id;
                _wardrobePreviewLockReason = $"{def.GetName()}  -  {WardrobeCatalog.FormatBloodShort(def.RequiredLifetimeBlood)}";
                _wardrobeEquipFlash = 0.35f;
                _audio?.Play("click");
                return;
            }
            _state.wardrobeEyeColorId = def.Id;
            MarkWardrobeItemSeen(WardrobeCatalog.MakeItemKey("eye:", def.Id));
            _wardrobePreviewEyeColorId = null;
            RefreshWardrobeLockBanner();
            OnWardrobeEquipSuccess();
        }

        private void SelectWardrobeAuraColor(int index)
        {
            if (_state == null || index < 0 || index >= WardrobeCatalog.AuraColors.Length) return;
            WardrobeAuraColorDef def = WardrobeCatalog.AuraColors[index];
            if (!WardrobeCatalog.IsAuraColorUnlocked(_state, def))
            {
                _wardrobePreviewAuraColorId = def.Id;
                _wardrobePreviewLockReason = $"{def.GetName()}  -  {WardrobeCatalog.FormatBloodShort(def.RequiredLifetimeBlood)}";
                _wardrobeEquipFlash = 0.35f;
                _audio?.Play("click");
                return;
            }
            _state.wardrobeAuraColorId = def.Id;
            MarkWardrobeItemSeen(WardrobeCatalog.MakeItemKey("aura:", def.Id));
            _wardrobePreviewAuraColorId = null;
            RefreshWardrobeLockBanner();
            OnWardrobeEquipSuccess();
        }

        private void OnWardrobeEquipSuccess()
        {
            _wardrobeEquipFlash = 0.95f;
            _wardrobeStageAnim?.TriggerEquipBurst();
            RefreshWardrobePlayerVisuals();
            RefreshWardrobeActivePresetMatch();
            TriggerHapticOptionConfirm();
            _audio?.Play("mystery_chime");
        }

        private void ActivateFocusedWardrobeItem()
        {
            if (_wardrobeTab == 0)
            {
                SelectWardrobeOutfit(_wardrobeFocusIdx);
            }
            else if (_wardrobeTab == 1)
            {
                WardrobeAccessorySlot slot = (WardrobeAccessorySlot)Mathf.Clamp(_wardrobeFocusSubSection, 0, 2);
                SelectWardrobeAccessory(slot, _wardrobeFocusIdx);
            }
            else if (_wardrobeTab == 2)
            {
                if (_wardrobeFocusSubSection == 1) SelectWardrobeHairColor(_wardrobeColorFocusIdx);
                else SelectWardrobeHairStyle(_wardrobeFocusIdx);
            }
            else if (_wardrobeTab == WardrobeDashTab)
            {
                SelectWardrobeDashStyle(_wardrobeFocusIdx);
            }
            else if (_wardrobeTab == WardrobeRebirthTab)
            {
                SelectWardrobeRebirth(_wardrobeFocusIdx);
            }
            else
            {
                if (_wardrobeFocusSubSection == 1) SelectWardrobeAuraColor(_wardrobeFocusIdx);
                else SelectWardrobeEyeColor(_wardrobeFocusIdx);
            }
        }
    }
}

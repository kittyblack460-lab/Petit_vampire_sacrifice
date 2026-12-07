using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Visual 3-section Wardrobe Panel:
    /// - Tab 0: TRAJES (visual grid of actual gothic outfit icons)
    /// - Tab 1: ACCESORIOS (visual grid of bat necklace, gothic glasses, gothic hats, royal crown)
    /// - Tab 2: PEINADO (visual grid of hairstyles + circular hair color selector underneath)
    /// Clicking any unlocked item equips it immediately on the vampire standing on the pedestal;
    /// clicking a locked item lets you try it on as a preview and shows its unlock requirement.
    /// </summary>
    public partial class CrimsonCampusManager
    {
        private void DrawWardrobeOptionsPanel(Rect panelR)
        {
            GUI.BeginGroup(panelR);
            float w = panelR.width;
            float h = panelR.height;

            // Dark gothic velvet panel backdrop
            GUI.color = new Color(0.07f, 0.03f, 0.10f, 0.92f);
            GUI.DrawTexture(new Rect(0f, 0f, w, h), _whiteTex);

            // Subtle warm flickering torchlight spill along the left edge closest to the castle chamber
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

            // 3 Main Section Tabs: TRAJES | ACCESORIOS | PEINADO
            float tabY = 14f;
            float tabGap = 8f;
            float tabW = (w - 32f - tabGap * 2f) / 3f;
            string[] tabLabels =
            {
                CrimsonLoc.Pick("TENUES", "OUTFITS", "TRAJES"),
                CrimsonLoc.Pick("ACCESSOIRES", "ACCESSORIES", "ACCESORIOS"),
                CrimsonLoc.Pick("COIFFURE", "HAIRSTYLE", "PEINADO")
            };

            for (int i = 0; i < 3; i++)
            {
                Rect tr = new Rect(16f + i * (tabW + tabGap), tabY, tabW, 34f);
                if (DrawBloodyButton($"wd_tab_{i}", tr, tabLabels[i], _wardrobeTab == i ? _tabActiveStyle : _tabInactiveStyle))
                {
                    if (_wardrobeTab != i)
                    {
                        _wardrobeTab = i;
                        _wardrobeFocusIdx = GetActiveWardrobeItemIndex(i);
                        _wardrobeFocusInColors = false;
                        if (i == 2) _wardrobeColorFocusIdx = GetActiveWardrobeHairColorIndex();
                        _wardrobeScroll = Vector2.zero;
                        _audio?.Play("click");
                    }
                }
                if (_wardrobeTab == i)
                    DrawLandingStyleFocusGlow(tr, GameCatalog.Hex("#e11d48"), 0.72f);
            }

            // Bottom action bar height + optional circular Hair Color bar inside PEINADO tab
            float footerH = 48f;
            float colorTrayH = _wardrobeTab == 2 ? 84f : 0f;
            float gridY = tabY + 44f;
            float gridH = Mathf.Max(140f, h - gridY - footerH - colorTrayH - 12f);

            Rect gridViewport = new Rect(14f, gridY, w - 28f, gridH);
            DrawWardrobeVisualGrid(gridViewport);

            if (_wardrobeTab == 2)
            {
                Rect colorTrayR = new Rect(14f, gridViewport.yMax + 8f, w - 28f, colorTrayH - 6f);
                DrawWardrobeHairColorCircles(colorTrayR);
            }

            // Bottom buttons: Back to Pause / Keep Playing
            float footY = h - footerH + 6f;
            float actBtnW = (w - 42f) * 0.5f;
            string backLbl = CrimsonLoc.Pick("RETOUR PAUSE", "BACK TO PAUSE", "VOLVER A PAUSA");
            string playLbl = CrimsonLoc.Pick("JOUER", "PLAY", "SEGUIR JUGANDO");
            if (_usingGamepad)
            {
                backLbl = $"[{CrimsonGamepadLabels.CancelShort()}] {backLbl}";
                playLbl = $"[{CrimsonGamepadLabels.StartShort()}] {playLbl}";
            }
            if (DrawBloodyButton("wd_back_pause", new Rect(16f, footY, actBtnW, 34f), backLbl, _btnDarkStyle))
            {
                CloseWardrobeModal(resumeGameDirectly: false);
                GUI.EndGroup();
                return;
            }
            if (DrawBloodyButton("wd_resume_play", new Rect(26f + actBtnW, footY, actBtnW, 34f), playLbl, _btnRedStyle))
            {
                CloseWardrobeModal(resumeGameDirectly: true);
                GUI.EndGroup();
                return;
            }

            GUI.EndGroup();
        }

        private void DrawWardrobeVisualGrid(Rect viewport)
        {
            int count = GetWardrobeTabItemCount(_wardrobeTab);
            const int cols = 3;
            float gap = 10f;
            int rows = Mathf.CeilToInt(count / (float)cols);
            float tileH = _wardrobeTab == 2 ? 126f : 122f;
            float contentH = rows * (tileH + gap) + 4f;
            bool hasScroll = contentH > viewport.height;
            float innerW = viewport.width - (hasScroll ? 18f : 4f);
            float tileW = Mathf.Floor((innerW - gap * (cols - 1)) / cols);

            if (hasScroll && _wardrobeHoverLocked && !(_wardrobeTab == 2 && _wardrobeFocusInColors) && count > 0)
            {
                int focusRow = Mathf.Clamp(_wardrobeFocusIdx, 0, count - 1) / cols;
                float focusTop = focusRow * (tileH + gap);
                float focusBot = focusTop + tileH + 4f;
                if (focusTop < _wardrobeScroll.y) _wardrobeScroll.y = focusTop;
                else if (focusBot > _wardrobeScroll.y + viewport.height) _wardrobeScroll.y = focusBot - viewport.height;
            }

            _wardrobeScroll = GUI.BeginScrollView(viewport, _wardrobeScroll, new Rect(0f, 0f, innerW, contentH));
            for (int i = 0; i < count; i++)
            {
                int col = i % cols;
                int row = i / cols;
                Rect tileR = new Rect(col * (tileW + gap) + 2f, row * (tileH + gap) + 2f, tileW, tileH);
                DrawWardrobeVisualTile(tileR, _wardrobeTab, i);
            }
            GUI.EndScrollView();
        }

        private void DrawWardrobeVisualTile(Rect r, int tab, int idx)
        {
            string label;
            Texture2D iconTex;
            bool unlocked;
            bool equipped;
            bool tryingLocked;
            bool isLegendary = false;
            string lockBadge = "";

            if (tab == 0)
            {
                WardrobeOutfitDef o = WardrobeCatalog.Outfits[idx];
                label = o.GetName();
                iconTex = WardrobeItemIconService.GetOutfitThumbnail(o.Id);
                unlocked = WardrobeCatalog.IsOutfitUnlocked(_state, o);
                equipped = _state.wardrobeOutfitId == o.Id && string.IsNullOrEmpty(_wardrobePreviewOutfitId);
                tryingLocked = _wardrobePreviewOutfitId == o.Id;
                isLegendary = o.IsLegendary;
                if (!unlocked) lockBadge = WardrobeCatalog.GetOutfitLockText(o);
            }
            else if (tab == 1)
            {
                WardrobeAccessoryDef a = WardrobeCatalog.Accessories[idx];
                label = a.GetName();
                iconTex = WardrobeItemIconService.GetAccessoryThumbnail(a.Id);
                unlocked = WardrobeCatalog.IsAccessoryUnlocked(_state, a);
                equipped = _state.wardrobeAccessoryId == a.Id && string.IsNullOrEmpty(_wardrobePreviewAccessoryId);
                tryingLocked = _wardrobePreviewAccessoryId == a.Id;
                isLegendary = a.UnlockKind == WardrobeUnlockKind.VampireKingStory;
                if (!unlocked) lockBadge = WardrobeCatalog.GetAccessoryLockText(a);
            }
            else
            {
                WardrobeHairStyleDef hs = WardrobeCatalog.HairStyles[idx];
                label = hs.GetName();
                iconTex = WardrobeItemIconService.GetHairStyleThumbnail(hs.Id, GetEffectivePreviewHairColorId());
                unlocked = WardrobeCatalog.IsHairStyleUnlocked(_state, hs);
                equipped = _state.wardrobeHairStyleId == hs.Id && string.IsNullOrEmpty(_wardrobePreviewHairStyleId);
                tryingLocked = _wardrobePreviewHairStyleId == hs.Id;
                if (!unlocked) lockBadge = WardrobeCatalog.FormatBloodShort(hs.RequiredLifetimeBlood);
            }

            // Mouse hover focus tracking
            if (!_usingGamepad && Event.current != null && Event.current.type == EventType.Repaint)
            {
                Vector2 mp = Event.current.mousePosition;
                if ((mp - _wardrobeLastMousePos).sqrMagnitude >= 4f)
                {
                    _wardrobeLastMousePos = mp;
                    _wardrobeHoverLocked = false;
                }
                if (!_wardrobeHoverLocked && r.Contains(mp))
                {
                    _wardrobeFocusInColors = false;
                    _wardrobeFocusIdx = idx;
                }
            }

            bool focused = !(_wardrobeTab == 2 && _wardrobeFocusInColors) && _wardrobeFocusIdx == idx;

            // Tile surface
            Color bg = equipped
                ? new Color(0.26f, 0.08f, 0.16f, 0.96f)
                : (tryingLocked
                    ? new Color(0.18f, 0.09f, 0.18f, 0.92f)
                    : (unlocked
                        ? (focused ? new Color(0.18f, 0.09f, 0.24f, 0.94f) : new Color(0.11f, 0.06f, 0.16f, 0.90f))
                        : new Color(0.06f, 0.04f, 0.09f, 0.84f)));
            GUI.color = bg;
            GUI.DrawTexture(r, _whiteTex);

            // Tile border
            Color border = equipped
                ? GameCatalog.Hex("#f59e0b")
                : (tryingLocked
                    ? GameCatalog.Hex("#fb7185")
                    : (isLegendary
                        ? new Color(0.95f, 0.72f, 0.25f, unlocked ? 0.82f : 0.48f)
                        : (focused ? GameCatalog.Hex("#e11d48") : new Color(0.55f, 0.40f, 0.65f, 0.30f))));
            float bw = (equipped || focused || tryingLocked) ? 2f : 1f;
            GUI.color = border;
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, bw), _whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.yMax - bw, r.width, bw), _whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.y, bw, r.height), _whiteTex);
            GUI.DrawTexture(new Rect(r.xMax - bw, r.y, bw, r.height), _whiteTex);
            GUI.color = Color.white;

            // Subtle inner dark pedestal glow behind the item icon
            float iconAreaH = r.height - 34f;
            float iconSz = Mathf.Min(r.width - 20f, iconAreaH - 6f, 78f);
            Rect iconR = new Rect(r.x + (r.width - iconSz) * 0.5f, r.y + 8f + (iconAreaH - iconSz) * 0.45f, iconSz, iconSz);
            if (iconTex != null)
            {
                GUI.color = unlocked ? Color.white : new Color(0.75f, 0.70f, 0.82f, 0.52f);
                GUI.DrawTexture(iconR, iconTex, ScaleMode.ScaleToFit, true);
                GUI.color = Color.white;
            }

            // Top-right mini badge for Game+ Legendary or Equipped check
            if (equipped)
            {
                Rect eqR = new Rect(r.xMax - 24f, r.y + 4f, 20f, 16f);
                GUI.color = new Color(0.95f, 0.72f, 0.18f, 0.92f);
                GUI.DrawTexture(eqR, _whiteTex);
                GUI.color = PixelDraw.Hex("#140812");
                GUI.Label(eqR, "OK", new GUIStyle(_keyStyle) { alignment = TextAnchor.MiddleCenter, fontSize = 9 });
                GUI.color = Color.white;
            }
            else if (isLegendary)
            {
                Rect legR = new Rect(r.x + 4f, r.y + 4f, 44f, 14f);
                GUI.color = new Color(0.85f, 0.58f, 0.10f, unlocked ? 0.88f : 0.48f);
                GUI.DrawTexture(legR, _whiteTex);
                GUI.color = PixelDraw.Hex("#140812");
                GUI.Label(legR, "GAME+", new GUIStyle(_keyStyle) { alignment = TextAnchor.MiddleCenter, fontSize = 8 });
                GUI.color = Color.white;
            }

            // Short title (or lock pill when locked) along bottom of tile
            if (unlocked)
            {
                GUI.color = equipped ? GameCatalog.Hex("#fde047") : Color.white;
                GUI.Label(new Rect(r.x + 4f, r.yMax - 24f, r.width - 8f, 20f), label,
                    new GUIStyle(_smallStyle) { alignment = TextAnchor.MiddleCenter, fontSize = 11 });
            }
            else
            {
                GUI.color = new Color(0.78f, 0.72f, 0.84f, 0.88f);
                GUI.Label(new Rect(r.x + 4f, r.yMax - 30f, r.width - 8f, 14f), label,
                    new GUIStyle(_smallStyle) { alignment = TextAnchor.MiddleCenter, fontSize = 10 });
                GUI.color = isLegendary ? GameCatalog.Hex("#fbbf24") : GameCatalog.Hex("#fb7185");
                GUI.Label(new Rect(r.x + 4f, r.yMax - 16f, r.width - 8f, 14f), lockBadge,
                    new GUIStyle(_smallStyle) { alignment = TextAnchor.MiddleCenter, fontSize = 9 });
            }
            GUI.color = Color.white;

            // Click anywhere on the visual tile to equip (or preview if locked)!
            if (Event.current != null && Event.current.type == EventType.MouseDown && Event.current.button == 0 && r.Contains(Event.current.mousePosition))
            {
                _wardrobeFocusInColors = false;
                _wardrobeFocusIdx = idx;
                SelectWardrobeItem(tab, idx);
                Event.current.Use();
            }
        }

        private void DrawWardrobeHairColorCircles(Rect r)
        {
            int count = WardrobeCatalog.HairColors.Length;
            bool trayFocused = _wardrobeTab == 2 && _wardrobeFocusInColors;
            int focusedColIdx = count > 0 ? Mathf.Clamp(_wardrobeColorFocusIdx, 0, count - 1) : 0;

            // Dark velvet tray behind the color circles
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

            // Header line: "COULEUR DE CHEVEUX" + active/focused color name
            string leftTitle = CrimsonLoc.Pick("COULEUR DE CHEVEUX", "HAIR COLOR", "COLOR DE CABELLO");
            if (_usingGamepad)
            {
                leftTitle = trayFocused
                    ? $"{leftTitle}  [{CrimsonGamepadLabels.Confirm()}]"
                    : $"{leftTitle}  [{CrimsonGamepadLabels.North()}]";
            }
            GUI.color = trayFocused ? GameCatalog.Hex("#fde047") : GameCatalog.Hex("#f2cc72");
            GUI.Label(new Rect(r.x + 12f, r.y + 4f, r.width * 0.56f, 18f),
                leftTitle,
                new GUIStyle(_keyStyle) { alignment = TextAnchor.MiddleLeft, fontSize = 11 });

            GUI.color = displayLocked ? GameCatalog.Hex("#fb7185") : Color.white;
            string rightTag = displayLocked
                ? $"{displayDef.GetName()} ({WardrobeCatalog.FormatBloodShort(displayDef.RequiredLifetimeBlood)})"
                : displayDef.GetName();
            GUI.Label(new Rect(r.x + r.width * 0.45f, r.y + 4f, r.width * 0.55f - 12f, 18f), rightTag,
                new GUIStyle(_smallStyle) { alignment = TextAnchor.MiddleRight, fontSize = 11 });
            GUI.color = Color.white;

            // Row of 8 clickable & gamepad-navigable circular hair color swatches!
            float availW = r.width - 24f;
            float circleSz = Mathf.Clamp(Mathf.Min(38f, (availW - (count - 1) * 8f) / count), 28f, 40f);
            float gap = count > 1 ? Mathf.Min(14f, (availW - circleSz * count) / (count - 1)) : 0f;
            float rowW = circleSz * count + gap * (count - 1);
            float startX = r.x + (r.width - rowW) * 0.5f;
            float cy = r.y + 26f + Mathf.Max(0f, (r.height - 30f - circleSz) * 0.5f);

            for (int i = 0; i < count; i++)
            {
                WardrobeHairColorDef hc = WardrobeCatalog.HairColors[i];
                bool unlocked = WardrobeCatalog.IsHairColorUnlocked(_state, hc);
                bool selected = activeColId == hc.Id;
                bool circleFocused = trayFocused && focusedColIdx == i;
                Rect cr = new Rect(startX + i * (circleSz + gap), cy, circleSz, circleSz);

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

                if (Event.current != null && Event.current.type == EventType.MouseDown && Event.current.button == 0 && cr.Contains(Event.current.mousePosition))
                {
                    _wardrobeFocusInColors = true;
                    _wardrobeColorFocusIdx = i;
                    SelectWardrobeHairColor(i);
                    Event.current.Use();
                }
            }
        }
    }
}

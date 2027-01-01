using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private TabSwipe _wardrobeSwipe;
        private GUIStyle _wardrobeTouchText, _wardrobeTouchButton, _wardrobeTouchActive, _wardrobeTouchBadge;
        private bool _wardrobeGridTracking, _wardrobeGridDragging;
        private float _wardrobeGridStartY, _wardrobeGridStartOffset;

        private void DrawTouchWardrobePanel(float w, float h, string[] labels)
        {
            if (_wardrobeTouchText == null)
            {
                _wardrobeTouchText = new GUIStyle(_centerBoldStyle) { fontSize = 22, wordWrap = true, padding = new RectOffset() };
                _wardrobeTouchBadge = new GUIStyle(_centerBoldStyle) { fontSize = 19, padding = new RectOffset() };
                _wardrobeTouchButton = new GUIStyle(_btnDarkStyle) { fontSize = 22, wordWrap = true, padding = new RectOffset(2, 2, 0, 0) };
                _wardrobeTouchActive = new GUIStyle(_btnGoldStyle) { fontSize = 22, wordWrap = true, padding = new RectOffset(2, 2, 0, 0) };
            }
            const float top = 118f;
            Rect body = new Rect(12f, top, w - 24f, h - top - 88f);
            int swipe = _wardrobeSwipe.Track(new Rect(0f, 0f, w, body.yMax), body.width);
            if (swipe != 0)
            {
                _wardrobeGridTracking = false;
                SwitchWardrobeTab(_wardrobeTab + swipe * (_wardrobeSwipe.StartY < top ? 3 : 1));
            }
            // L'en-tete avance de trois categories, la galerie d'une seule.
            if (GUI.Button(new Rect(10f, 12f, 60f, 64f), "<", _wardrobeTouchButton)) SwitchWardrobeTab(_wardrobeTab - 3);
            if (GUI.Button(new Rect(w - 70f, 12f, 60f, 64f), ">", _wardrobeTouchButton)) SwitchWardrobeTab(_wardrobeTab + 3);
            int first = _wardrobeTab / 3 * 3;
            float slot = (w - 148f) / 3f;
            for (int i = first; i < first + 3; i++)
            {
                Rect tab = new Rect(78f + (i - first) * slot, 12f, slot - 8f, 64f);
                if (GUI.Button(tab, labels[i], _wardrobeTab == i ? _wardrobeTouchActive : _wardrobeTouchButton))
                {
                    SwitchWardrobeTab(i);
                    ResetWardrobeFocusZoneToGrid();
                }
                if (GetWardrobeUnseenInTab(i) > 0) TouchDisc(new Vector2(tab.xMax - 7f, tab.y + 6f), 6f, TouchGold);
            }

            // Six reperes indiquent la position de la selection et les autres onglets disponibles.
            for (int i = 0; i < WardrobeTabCount; i++)
            {
                GUI.color = i == _wardrobeTab ? TouchGold : new Color(0.52f, 0.33f, 0.43f);
                GUI.DrawTexture(new Rect(18f + i * 22f, 94f, 16f, 6f), _whiteTex);
            }
            GUI.color = Color.white;
            GUI.Label(new Rect(162f, 79f, w - 174f, 34f), CrimsonLoc.Pick6(
                "Glisse de côté pour changer d’onglet", "Swipe sideways to switch tabs",
                "Desliza para cambiar de pestaña", "Zum Tabwechsel seitlich wischen",
                "Scorri di lato per cambiare scheda", "Deslize para os lados para trocar de aba"), _wardrobeTouchBadge);

            Rect moving = BeginSwipePanel(body, _wardrobeSwipe.Offset);
            GUI.BeginGroup(moving);
            Rect grid = new Rect(0f, 0f, body.width, body.height);
            bool presets = _wardrobeFocusZone == WardrobeFocusZone.PresetsBar;
            if (presets) DrawTouchWardrobePresets(grid);
            else if (_wardrobeTab == 0) DrawWardrobeOutfitsGrid(grid);
            else if (_wardrobeTab == 1) DrawWardrobeAccessoriesScroll(grid);
            else if (_wardrobeTab == 2)
            {
                grid.height -= 108f;
                DrawWardrobeHairStylesGrid(grid);
                DrawTouchHairTray(new Rect(0f, grid.yMax + 6f, grid.width, 102f));
            }
            else if (_wardrobeTab == WardrobeDashTab) DrawWardrobeDashScroll(grid);
            else if (_wardrobeTab == WardrobeRebirthTab) DrawWardrobeRebirthScroll(grid);
            else DrawWardrobeEyesAndAuraScroll(grid);
            GUI.EndGroup();
            GUI.EndGroup();

            float bw = (w - 16f) / (_wardrobeReturnToPause ? 3f : 2f);
            Rect button = new Rect(12f, h - 76f, bw - 8f, 64f);
            string fav = CrimsonLoc.Pick6("FAVORIS", "PRESETS", "FAVORITOS", "FAVORITEN", "PREFERITI", "FAVORITOS");
            if (GUI.Button(button, presets ? labels[_wardrobeTab] : fav, presets ? _wardrobeTouchActive : _wardrobeTouchButton))
            {
                if (presets) ResetWardrobeFocusZoneToGrid();
                else _wardrobeFocusZone = WardrobeFocusZone.PresetsBar;
                _audio?.Play("click");
            }
            button.x += bw;
            if (_wardrobeReturnToPause)
            {
                if (GUI.Button(button, T("PAUSE"), _wardrobeTouchButton))
                {
                    _blockWorldMouseUntilRelease = true;
                    CloseWardrobeModal(false);
                    return;
                }
                button.x += bw;
            }
            if (GUI.Button(button, _wardrobeReturnToLanding ? T("RETOUR") : CrimsonLoc.Pick("JOUER", "PLAY", "SEGUIR JUGANDO"),
                _wardrobeTouchActive))
            {
                _blockWorldMouseUntilRelease = true;
                CloseWardrobeModal(!_wardrobeReturnToLanding);
            }
        }

        private void DrawTouchWardrobePresets(Rect r)
        {
            EnsureWardrobePresetSlots();
            float width = r.width / 3f;
            float y = r.center.y - 126f;
            for (int i = 0; i < 3; i++)
            {
                Rect slot = new Rect(i * width + 5f, y, width - 10f, 140f);
                WardrobePresetSlot preset = _state.wardrobePresets[i];
                bool saved = preset != null && preset.hasData;
                string label = (i + 1) + "\n" + (saved ? WardrobeCatalog.FindOutfit(preset.outfitId).GetName()
                    : CrimsonLoc.Pick("SAUVER", "SAVE", "GUARDAR"));
                if (GUI.Button(slot, label, IsPresetMatchingCurrent(i) ? _wardrobeTouchActive : _wardrobeTouchButton))
                {
                    _wardrobePresetsFocusIdx = i;
                    ActivateFocusedWardrobeControl();
                }
                if (_wardrobePresetsFocusIdx == i) DrawPauseFocusFrame(slot, true);
            }
            for (int i = 0; i < 2; i++)
            {
                Rect action = new Rect(5f + i * r.width / 2f, y + 158f, r.width / 2f - 10f, 78f);
                string label = i == 0 ? CrimsonLoc.Pick("SAUVER", "SAVE", "GUARDAR") + " " + (FindDefaultPresetSaveTarget() + 1)
                    : CrimsonLoc.Pick("SURPRISE", "SURPRISE", "SORPRESA");
                if (GUI.Button(action, label, _wardrobeTouchButton))
                {
                    _wardrobePresetsFocusIdx = i + 3;
                    ActivateFocusedWardrobeControl();
                }
                if (_wardrobePresetsFocusIdx == i + 3) DrawPauseFocusFrame(action, true);
            }
        }

        private void DrawTouchHairTray(Rect r)
        {
            string active = GetEffectivePreviewHairColorId();
            GUI.Label(new Rect(r.x, r.y, r.width, 32f),
                CrimsonLoc.Pick("COULEUR DE CHEVEUX", "HAIR COLOR", "COLOR DE CABELLO") + "   " +
                WardrobeCatalog.FindHairColor(active).GetName(), _wardrobeTouchBadge);
            float step = r.width / WardrobeCatalog.HairColors.Length;
            float size = Mathf.Min(64f, step - 4f);
            for (int i = 0; i < WardrobeCatalog.HairColors.Length; i++)
            {
                WardrobeHairColorDef color = WardrobeCatalog.HairColors[i];
                Rect cell = new Rect(r.x + i * step, r.y + 34f, step, 68f);
                Texture2D circle = WardrobeItemIconService.GetColorCircleTexture(color.Id, active == color.Id,
                    !WardrobeCatalog.IsHairColorUnlocked(_state, color));
                GUI.DrawTexture(new Rect(cell.center.x - size / 2f, cell.center.y - size / 2f, size, size), circle);
                if (GUI.Button(cell, GUIContent.none, GUIStyle.none))
                {
                    _wardrobeFocusZone = WardrobeFocusZone.Grid;
                    _wardrobeFocusSubSection = 1;
                    _wardrobeColorFocusIdx = i;
                    SelectWardrobeHairColor(i);
                }
            }
        }

        private void BeginWardrobeGrid(Rect view, float width, float height)
        {
            Rect content = new Rect(0f, 0f, width, height);
            if (!_touchMode)
            {
                _wardrobeScroll = GUI.BeginScrollView(view, _wardrobeScroll, content);
                return;
            }
            Event e = Event.current;
            float limit = Mathf.Max(0f, height - view.height);
            if (GUI.enabled && e.isMouse && e.button == 0)
            {
                if (e.type == EventType.MouseDown)
                {
                    _wardrobeGridTracking = view.Contains(e.mousePosition);
                    _wardrobeGridDragging = false;
                    _wardrobeGridStartY = e.mousePosition.y;
                    _wardrobeGridStartOffset = _wardrobeScroll.y;
                    _wardrobeHoverLocked = false;
                }
                if (_wardrobeGridTracking && (e.type == EventType.MouseDrag || e.type == EventType.MouseUp))
                {
                    float delta = _wardrobeGridStartY - e.mousePosition.y;
                    if (e.type == EventType.MouseUp) _wardrobeGridTracking = false;
                    if (_wardrobeGridDragging || Mathf.Abs(delta) > 10f)
                    {
                        _wardrobeGridDragging = true;
                        GUIUtility.hotControl = 0;
                        _wardrobeScroll.y = _wardrobeGridStartOffset + delta;
                        e.Use();
                    }
                }
            }
            _wardrobeScroll.y = Mathf.Clamp(_wardrobeScroll.y, 0f, limit);
            if (limit > 0f)
            {
                Rect track = new Rect(view.xMax - 10f, view.y, 8f, view.height);
                GUI.color = new Color(0.37f, 0.15f, 0.21f);
                GUI.DrawTexture(track, _whiteTex);
                float thumb = Mathf.Max(38f, view.height * view.height / height);
                GUI.color = TouchGold;
                GUI.DrawTexture(new Rect(track.x, track.y + (track.height - thumb) * _wardrobeScroll.y / limit,
                    track.width, thumb), _whiteTex);
                GUI.color = Color.white;
            }
            _wardrobeScroll = GUI.BeginScrollView(view, _wardrobeScroll, content, false, false, GUIStyle.none, GUIStyle.none);
        }

        private bool DrawTouchWardrobeTile(Rect r, string label, Texture2D icon, bool equipped, bool preview,
            bool unseen, string locked, int section, int idx)
        {
            bool focused = IsWardrobeGridFocused() && _wardrobeFocusSubSection == section && _wardrobeFocusIdx == idx;
            GUI.color = equipped ? TouchGold : preview ? TouchRose : new Color(0.38f, 0.21f, 0.36f);
            GUI.DrawTexture(r, _whiteTex);
            GUI.color = equipped ? new Color(0.25f, 0.08f, 0.14f) : new Color(0.11f, 0.05f, 0.15f);
            float pad = equipped || preview ? 4f : 2f;
            GUI.DrawTexture(new Rect(r.x + pad, r.y + pad, r.width - 2f * pad, r.height - 2f * pad), _whiteTex);
            GUI.color = Color.white;
            if (_usingGamepad && focused) DrawPauseFocusFrame(r, true);
            bool isLocked = !string.IsNullOrEmpty(locked);
            float titleY = r.yMax - (isLocked ? 84f : 58f);
            if (icon != null)
            {
                GUI.color = isLocked ? new Color(0.84f, 0.77f, 0.87f, 0.72f) : Color.white;
                GUI.DrawTexture(new Rect(r.x + 8f, r.y + 6f, r.width - 16f, titleY - r.y - 6f), icon, ScaleMode.ScaleToFit);
            }
            GUI.color = equipped ? TouchGold : Color.white;
            GUI.Label(new Rect(r.x + 6f, titleY, r.width - 12f, 54f), label, _wardrobeTouchText);
            if (isLocked)
            {
                GUI.color = TouchRose;
                GUI.Label(new Rect(r.x + 4f, r.yMax - 32f, r.width - 8f, 28f), locked, _wardrobeTouchBadge);
            }
            GUI.color = Color.white;
            if (unseen) TouchDisc(new Vector2(r.x + 14f, r.y + 14f), 7f, TouchGold);
            if (equipped) GUI.Label(new Rect(r.xMax - 44f, r.y + 4f, 40f, 28f), "OK", _wardrobeTouchBadge);
            // GUI.Button valide au relachement, apres interception d'un glissement.
            if (!GUI.Button(r, GUIContent.none, GUIStyle.none)) return false;
            _wardrobeFocusZone = WardrobeFocusZone.Grid;
            _wardrobeFocusSubSection = section;
            _wardrobeFocusIdx = idx;
            return true;
        }
    }
}

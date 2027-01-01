using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Full controller accessibility & Xbox/PlayStation visual prompts for the Castle Wardrobe:
    /// - 3 seamless focus zones (Grid, Presets/Surprise Bar, Pedestal Controls Bar) so EVERY button
    ///   is reachable via D-pad / Left Stick + Confirm;
    /// - Direct shortcuts (LT/RT or Right Stick to rotate, X/Square Walk,
    ///   Select/Touchpad Full Form, LB/RB or L1/R1 Tabs, B/Circle Back, Start Play);
    /// - Crisp Retina Xbox/PlayStation/Steam Deck button badges on pedestal, tabs & footer controls.
    /// </summary>
    public partial class CrimsonCampusManager
    {
        private enum WardrobeFocusZone
        {
            Grid = 0,
            PresetsBar = 1, // 0..2 = Fav 1..3, 3 = Sauver, 4 = Surprise
            PedestalBar = 2 // 0 = <, 1 = Walk, 2 = >, 3 = Form+, 4 = Reset (when visible)
        }

        private WardrobeFocusZone _wardrobeFocusZone = WardrobeFocusZone.Grid;
        private int _wardrobePresetsFocusIdx;
        private int _wardrobePedestalFocusIdx;
        private float _wardrobeRightStickRepeat;

        private bool IsWardrobeGridFocused() => _wardrobeFocusZone == WardrobeFocusZone.Grid;

        private int GetWardrobePedestalButtonCount() => HasWardrobeLockedPreview() ? 5 : 4;

        private void ResetWardrobeFocusZoneToGrid()
        {
            _wardrobeFocusZone = WardrobeFocusZone.Grid;
            _wardrobeRightStickRepeat = 0f;
        }

        private void TickWardrobeRightStickRotation(float udt)
        {
            if (_wardrobeRightStickRepeat > 0f)
                _wardrobeRightStickRepeat = Mathf.Max(0f, _wardrobeRightStickRepeat - udt);

            float rx = CrimsonGamepad.RightStick.x;
            if (Mathf.Abs(rx) > 0.45f)
            {
                if (_wardrobeRightStickRepeat <= 0f)
                {
                    StepWardrobePreviewDir(rx > 0f ? 1 : -1);
                    _wardrobeRightStickRepeat = 0.24f;
                }
            }
            else if (Mathf.Abs(rx) < 0.25f)
            {
                _wardrobeRightStickRepeat = 0f;
            }
        }

        private void HandleWardrobeZoneNavigation(int navH, int navV)
        {
            if (_wardrobeFocusZone == WardrobeFocusZone.PresetsBar)
            {
                const int presetBtnCount = 5;
                if (navH != 0)
                {
                    _wardrobePresetsFocusIdx = (_wardrobePresetsFocusIdx + navH + presetBtnCount) % presetBtnCount;
                    return;
                }
                if (navV > 0)
                {
                    _wardrobeFocusZone = WardrobeFocusZone.Grid;
                    EnterWardrobeGridFromTop();
                    return;
                }
                if (navV < 0)
                {
                    _wardrobeFocusZone = WardrobeFocusZone.PedestalBar;
                    _wardrobePedestalFocusIdx = Mathf.Clamp(_wardrobePedestalFocusIdx, 0, GetWardrobePedestalButtonCount() - 1);
                    return;
                }
                return;
            }

            if (_wardrobeFocusZone == WardrobeFocusZone.PedestalBar)
            {
                int pedCount = GetWardrobePedestalButtonCount();
                _wardrobePedestalFocusIdx = Mathf.Clamp(_wardrobePedestalFocusIdx, 0, pedCount - 1);
                if (navH != 0)
                {
                    _wardrobePedestalFocusIdx = (_wardrobePedestalFocusIdx + navH + pedCount) % pedCount;
                    return;
                }
                if (navV < 0)
                {
                    _wardrobeFocusZone = WardrobeFocusZone.Grid;
                    EnterWardrobeGridFromBottom();
                    return;
                }
                if (navV > 0)
                {
                    _wardrobeFocusZone = WardrobeFocusZone.PresetsBar;
                    _wardrobePresetsFocusIdx = Mathf.Clamp(_wardrobePresetsFocusIdx, 0, 4);
                    return;
                }
                return;
            }

            // Grid zone: returns true if vertical step exits top (-1) or bottom (+1) of grid
            int exitDir = StepWardrobeGridNavigation(navH, navV);
            if (exitDir < 0)
            {
                _wardrobeFocusZone = WardrobeFocusZone.PresetsBar;
                _wardrobePresetsFocusIdx = Mathf.Clamp(_wardrobePresetsFocusIdx, 0, 4);
            }
            else if (exitDir > 0)
            {
                _wardrobeFocusZone = WardrobeFocusZone.PedestalBar;
                _wardrobePedestalFocusIdx = Mathf.Clamp(_wardrobePedestalFocusIdx, 0, GetWardrobePedestalButtonCount() - 1);
            }
        }

        private void EnterWardrobeGridFromTop()
        {
            _wardrobeFocusSubSection = 0;
            _wardrobeFocusIdx = 0;
        }

        private void EnterWardrobeGridFromBottom()
        {
            if (_wardrobeTab == 0)
            {
                _wardrobeFocusSubSection = 0;
                _wardrobeFocusIdx = Mathf.Max(0, WardrobeCatalog.Outfits.Length - 1);
            }
            else if (_wardrobeTab == 1)
            {
                _wardrobeFocusSubSection = 2;
                int len = WardrobeCatalog.GetAccessoriesForSlot(WardrobeAccessorySlot.Neck).Length;
                _wardrobeFocusIdx = Mathf.Max(0, len - 1);
            }
            else if (_wardrobeTab == 2)
            {
                _wardrobeFocusSubSection = 1;
                _wardrobeColorFocusIdx = Mathf.Clamp(_wardrobeColorFocusIdx, 0, WardrobeCatalog.HairColors.Length - 1);
            }
            else if (_wardrobeTab == WardrobeDashTab)
            {
                _wardrobeFocusSubSection = 0;
                _wardrobeFocusIdx = GetActiveWardrobeDashStyleIndex();
            }
            else if (_wardrobeTab == WardrobeRebirthTab)
            {
                _wardrobeFocusSubSection = 0;
                _wardrobeFocusIdx = WardrobeCatalog.Rebirths.Length - RebirthCols;
            }
            else
            {
                _wardrobeFocusSubSection = 1;
                _wardrobeFocusIdx = Mathf.Max(0, WardrobeCatalog.AuraColors.Length - 1);
            }
        }

        private int StepWardrobeGridNavigation(int navH, int navV)
        {
            if (_wardrobeTab == 0)
            {
                int count = WardrobeCatalog.Outfits.Length;
                const int cols = 3;
                _wardrobeFocusIdx = Mathf.Clamp(_wardrobeFocusIdx, 0, count - 1);
                if (navH != 0)
                {
                    _wardrobeFocusIdx = (_wardrobeFocusIdx + navH + count) % count;
                    return 0;
                }
                if (navV < 0)
                {
                    if (_wardrobeFocusIdx - cols >= 0) { _wardrobeFocusIdx -= cols; return 0; }
                    return -1;
                }
                if (navV > 0)
                {
                    if (_wardrobeFocusIdx / cols < (count - 1) / cols) { _wardrobeFocusIdx = Mathf.Min(_wardrobeFocusIdx + cols, count - 1); return 0; }
                    return 1;
                }
                return 0;
            }

            if (_wardrobeTab == 1)
            {
                int cols = _touchMode ? 3 : 4;
                int sec = Mathf.Clamp(_wardrobeFocusSubSection, 0, 2);
                WardrobeAccessoryDef[] cur = WardrobeCatalog.GetAccessoriesForSlot((WardrobeAccessorySlot)sec);
                int len = cur.Length;
                _wardrobeFocusIdx = Mathf.Clamp(_wardrobeFocusIdx, 0, len - 1);

                if (navH != 0)
                {
                    _wardrobeFocusIdx = (_wardrobeFocusIdx + navH + len) % len;
                    return 0;
                }
                int col = _wardrobeFocusIdx % cols;
                if (navV > 0)
                {
                    if (_wardrobeFocusIdx / cols < (len - 1) / cols) { _wardrobeFocusIdx = Mathf.Min(_wardrobeFocusIdx + cols, len - 1); return 0; }
                    if (sec < 2)
                    {
                        _wardrobeFocusSubSection = sec + 1;
                        int nextLen = WardrobeCatalog.GetAccessoriesForSlot((WardrobeAccessorySlot)_wardrobeFocusSubSection).Length;
                        _wardrobeFocusIdx = Mathf.Min(col, nextLen - 1);
                        return 0;
                    }
                    return 1;
                }
                if (navV < 0)
                {
                    if (_wardrobeFocusIdx - cols >= 0) { _wardrobeFocusIdx -= cols; return 0; }
                    if (sec > 0)
                    {
                        _wardrobeFocusSubSection = sec - 1;
                        int prevLen = WardrobeCatalog.GetAccessoriesForSlot((WardrobeAccessorySlot)_wardrobeFocusSubSection).Length;
                        int lastRowStart = ((prevLen - 1) / cols) * cols;
                        _wardrobeFocusIdx = Mathf.Min(lastRowStart + col, prevLen - 1);
                        return 0;
                    }
                    return -1;
                }
                return 0;
            }

            if (_wardrobeTab == 2)
            {
                int hsCount = WardrobeCatalog.HairStyles.Length;
                int hcCount = WardrobeCatalog.HairColors.Length;
                const int cols = 3;
                if (_wardrobeFocusSubSection == 1)
                {
                    if (navH != 0) { _wardrobeColorFocusIdx = (_wardrobeColorFocusIdx + navH + hcCount) % hcCount; return 0; }
                    if (navV < 0)
                    {
                        _wardrobeFocusSubSection = 0;
                        if (hsCount > cols && _wardrobeFocusIdx < cols)
                            _wardrobeFocusIdx = Mathf.Min(hsCount - 1, cols + (_wardrobeFocusIdx % cols));
                        return 0;
                    }
                    if (navV > 0) return 1;
                    return 0;
                }

                if (navH != 0) { _wardrobeFocusIdx = (_wardrobeFocusIdx + navH + hsCount) % hsCount; return 0; }
                if (navV > 0)
                {
                    if (_wardrobeFocusIdx / cols < (hsCount - 1) / cols) { _wardrobeFocusIdx = Mathf.Min(_wardrobeFocusIdx + cols, hsCount - 1); return 0; }
                    _wardrobeFocusSubSection = 1;
                    _wardrobeColorFocusIdx = Mathf.Clamp(_wardrobeColorFocusIdx, 0, hcCount - 1);
                    return 0;
                }
                if (navV < 0)
                {
                    if (_wardrobeFocusIdx - cols >= 0) { _wardrobeFocusIdx -= cols; return 0; }
                    return -1;
                }
                return 0;
            }

            if (_wardrobeTab == WardrobeDashTab) return StepWardrobeDashNavigation(navH, navV);
            if (_wardrobeTab == WardrobeRebirthTab) return StepWardrobeRebirthNavigation(navH, navV);

            // Tab 3: SubSection 0 = Eyes (4 cols), SubSection 1 = Aura (3 cols)
            int eyeLen = WardrobeCatalog.EyeColors.Length;
            int auraLen = WardrobeCatalog.AuraColors.Length;
            if (_wardrobeFocusSubSection == 0)
            {
                int cols = _touchMode ? 3 : 4;
                _wardrobeFocusIdx = Mathf.Clamp(_wardrobeFocusIdx, 0, eyeLen - 1);
                if (navH != 0) { _wardrobeFocusIdx = (_wardrobeFocusIdx + navH + eyeLen) % eyeLen; return 0; }
                if (navV > 0)
                {
                    if (_wardrobeFocusIdx / cols < (eyeLen - 1) / cols) { _wardrobeFocusIdx = Mathf.Min(_wardrobeFocusIdx + cols, eyeLen - 1); return 0; }
                    _wardrobeFocusSubSection = 1;
                    _wardrobeFocusIdx = Mathf.Min(_wardrobeFocusIdx % cols, auraLen - 1);
                    return 0;
                }
                if (navV < 0)
                {
                    if (_wardrobeFocusIdx - cols >= 0) { _wardrobeFocusIdx -= cols; return 0; }
                    return -1;
                }
                return 0;
            }

            const int auraCols = 3;
            _wardrobeFocusIdx = Mathf.Clamp(_wardrobeFocusIdx, 0, auraLen - 1);
            if (navH != 0) { _wardrobeFocusIdx = (_wardrobeFocusIdx + navH + auraLen) % auraLen; return 0; }
            if (navV > 0)
            {
                if (_wardrobeFocusIdx + auraCols < auraLen) { _wardrobeFocusIdx += auraCols; return 0; }
                return 1;
            }
            if (navV < 0)
            {
                if (_wardrobeFocusIdx - auraCols >= 0) { _wardrobeFocusIdx -= auraCols; return 0; }
                _wardrobeFocusSubSection = 0;
                int lastStart = ((eyeLen - 1) / 4) * 4;
                _wardrobeFocusIdx = Mathf.Min(lastStart + (_wardrobeFocusIdx % 4), eyeLen - 1);
                return 0;
            }
            return 0;
        }

        private void ActivateFocusedWardrobeControl()
        {
            if (_wardrobeFocusZone == WardrobeFocusZone.PresetsBar)
            {
                if (_wardrobePresetsFocusIdx >= 0 && _wardrobePresetsFocusIdx < 3)
                {
                    EnsureWardrobePresetSlots();
                    WardrobePresetSlot slot = _state != null ? _state.wardrobePresets[_wardrobePresetsFocusIdx] : null;
                    if (slot != null && slot.hasData) LoadWardrobePreset(_wardrobePresetsFocusIdx);
                    else SaveWardrobePreset(_wardrobePresetsFocusIdx);
                }
                else if (_wardrobePresetsFocusIdx == 3)
                {
                    SaveWardrobePreset(FindDefaultPresetSaveTarget());
                }
                else
                {
                    RandomizeWardrobeLook();
                }
                return;
            }

            if (_wardrobeFocusZone == WardrobeFocusZone.PedestalBar)
            {
                switch (_wardrobePedestalFocusIdx)
                {
                    case 0:
                        StepWardrobePreviewDir(-1);
                        break;
                    case 1:
                        _wardrobePreviewWalk = !_wardrobePreviewWalk;
                        _audio?.Play("click");
                        break;
                    case 2:
                        StepWardrobePreviewDir(1);
                        break;
                    case 3:
                        _wardrobePreviewFullForm = !_wardrobePreviewFullForm;
                        _audio?.Play("click");
                        break;
                    case 4:
                        if (HasWardrobeLockedPreview())
                        {
                            ResetWardrobeLockedPreview();
                            _wardrobePedestalFocusIdx = 0;
                        }
                        break;
                }
                return;
            }

            ActivateFocusedWardrobeItem();
        }

        private bool DrawWardrobeBadgeButton(
            string id,
            Rect r,
            string label,
            GUIStyle style,
            bool showBadge,
            WardrobeGamepadBadges.BadgeKind badgeKind,
            bool badgeOnRight,
            bool isFocused)
        {
            bool clicked = DrawBloodyButton(id, r, "", style);
            if (isFocused)
                WardrobeGamepadBadges.DrawFocusFrame(r, _whiteTex, GameCatalog.Hex("#e11d48"));

            float badgeH = Mathf.Clamp(r.height - 8f, 13f, 17f);
            float badgeW = showBadge ? WardrobeGamepadBadges.MeasureWidth(badgeKind, badgeH) : 0f;
            float pad = 4f;
            bool hasLabel = !string.IsNullOrEmpty(label);

            if (showBadge)
            {
                if (!hasLabel)
                {
                    Rect br = new Rect(r.x + (r.width - badgeW) * 0.5f, r.y + (r.height - badgeH) * 0.5f, badgeW, badgeH);
                    WardrobeGamepadBadges.DrawBadge(br, badgeKind, _whiteTex);
                }
                else
                {
                    float bx = badgeOnRight ? (r.xMax - pad - badgeW) : (r.x + pad);
                    Rect br = new Rect(bx, r.y + (r.height - badgeH) * 0.5f, badgeW, badgeH);
                    WardrobeGamepadBadges.DrawBadge(br, badgeKind, _whiteTex);

                    Rect tr = badgeOnRight
                        ? new Rect(r.x + 3f, r.y, r.width - badgeW - pad - 5f, r.height)
                        : new Rect(br.xMax + 3f, r.y, r.xMax - (br.xMax + 3f) - 3f, r.height);
                    DrawWardrobeButtonLabel(tr, label, style);
                }
            }
            else if (hasLabel)
            {
                DrawWardrobeButtonLabel(r, label, style);
            }

            return clicked;
        }

        private void DrawWardrobeButtonLabel(Rect r, string label, GUIStyle baseStyle)
        {
            GUIStyle lblStyle = new GUIStyle(baseStyle)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = r.width < 58f ? 10 : (r.width < 92f ? 11 : 12),
                padding = new RectOffset(1, 1, 0, 0)
            };
            lblStyle.normal.background = null;
            lblStyle.hover.background = null;
            lblStyle.active.background = null;
            GUI.color = Color.white;
            GUI.Label(r, label, lblStyle);
        }
    }
}

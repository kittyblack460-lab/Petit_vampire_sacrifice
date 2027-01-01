using System;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Full-screen Gothic Castle Wardrobe chamber opened from the Landing Screen or Pause Menu.
    /// Features a layered gothic castle stage (brick walls, vaulted ceiling, hanging chandelier,
    /// velvet curtains, bookshelf, ancestral mirror, floor candelabras, creeping mist, rose petals,
    /// custom-tinted aura, animated bats, carved pedestal & Full Form preview) and
    /// 5-tab visual customization (Outfits, 3-slot Accessories, Hairstyles/Colors, Eyes & Aura, Dash form).
    /// </summary>
    public partial class CrimsonCampusManager
    {
        private bool _showWardrobeModal;
        private bool _wardrobeClosedThisFrame;
        private bool _wardrobeReturnToPause;
        private bool _wardrobeReturnToLanding;
        private bool _wardrobePreviewFullForm;
        private int _wardrobeTab; // 0 = Outfits, 1 = Accessories (3 slots), 2 = Hair, 3 = Eyes & Aura, 4 = Dash, 5 = Rebirth
        private int _wardrobeFocusSubSection;
        private int _wardrobeFocusIdx;
        private int _wardrobeColorFocusIdx;
        private Vector2 _wardrobeScroll;
        private float _wardrobePadRepeatV;
        private float _wardrobePadRepeatH;
        private bool _wardrobeHoverLocked;
        private Vector2 _wardrobeLastMousePos;
        private int _wardrobePreviewDir; // 0 = Front, 3 = Right, 1 = Back, 2 = Left
        private bool _wardrobePreviewWalk;
        private float _wardrobeEquipFlash;
        private float _wardrobeAutoUnlockNextCheck;
        private int _wardrobeToastedUnlockCount = -1;
        private WardrobeStageAnimator _wardrobeStageAnim;

        // Temporary try-on overrides (previewing locked items without equipping/saving them)
        private string _wardrobePreviewOutfitId;
        private string _wardrobePreviewHeadAccId;
        private string _wardrobePreviewFaceAccId;
        private string _wardrobePreviewNeckAccId;
        private string _wardrobePreviewHairStyleId;
        private string _wardrobePreviewHairColorId;
        private string _wardrobePreviewEyeColorId;
        private string _wardrobePreviewAuraColorId;
        private string _wardrobePreviewLockReason;

        private static readonly int[] WardrobeDirOrder = { 0, 3, 1, 2 };

        private string GetPreviewAccessoryForSlot(WardrobeAccessorySlot slot)
        {
            switch (slot)
            {
                case WardrobeAccessorySlot.Head: return _wardrobePreviewHeadAccId;
                case WardrobeAccessorySlot.Face: return _wardrobePreviewFaceAccId;
                case WardrobeAccessorySlot.Neck: return _wardrobePreviewNeckAccId;
                default: return _wardrobePreviewHeadAccId;
            }
        }

        private void SetPreviewAccessoryForSlot(WardrobeAccessorySlot slot, string id)
        {
            switch (slot)
            {
                case WardrobeAccessorySlot.Head: _wardrobePreviewHeadAccId = id; break;
                case WardrobeAccessorySlot.Face: _wardrobePreviewFaceAccId = id; break;
                case WardrobeAccessorySlot.Neck: _wardrobePreviewNeckAccId = id; break;
            }
        }

        private void RefreshWardrobePlayerVisuals()
        {
            if (_playerGo != null && _playerSr != null) RefreshPlayerSprite();
            if (_auraSr != null) UpdateAuraVisual(0f);
        }

        private void OpenWardrobeModal(bool returnToPause, bool returnToLanding = false)
        {
            if (_isDead || (!returnToLanding && _showVictoryOverlay) || IsVictorySequenceActive() || IsAscensionAnimActive() || IsMorganaIntroLocked()) return;
            CloseDrawerAndMerchant();
            _showWardrobeModal = true;
            _wardrobeClosedThisFrame = false;
            _wardrobeReturnToPause = returnToPause;
            _wardrobeReturnToLanding = returnToLanding;
            _wardrobePreviewFullForm = false;
            _wardrobeTab = 0;
            _wardrobeSwipe = default;
            _wardrobeFocusSubSection = 0;
            _wardrobeFocusIdx = GetActiveWardrobeItemIndex(0);
            _wardrobeColorFocusIdx = GetActiveWardrobeHairColorIndex();
            ResetWardrobeFocusZoneToGrid();
            _wardrobeScroll = Vector2.zero;
            _wardrobePreviewDir = 0;
            _wardrobePreviewWalk = false;
            _wardrobeEquipFlash = 0.55f;
            _wardrobePresetFeedbackTimer = 0f;
            _wardrobePresetFeedbackText = null;
            if (_wardrobeStageAnim == null) _wardrobeStageAnim = new WardrobeStageAnimator();
            _wardrobeStageAnim.TriggerEquipBurst();
            RefreshWardrobeAuraLight();
            _wardrobeStageAnim.Room.Open();
            _wardrobePadRepeatV = 0.18f;
            _wardrobePadRepeatH = 0.18f;
            _wardrobeHoverLocked = false;
            _pointerTarget = null;
            ClearWardrobeTryOnPreview();
            RefreshWardrobeActivePresetMatch();
            if (_wardrobeActivePresetIdx < 0)
            {
                _wardrobeSelectedPresetSlot = -1;
                _wardrobeSelectedPresetSlot = FindDefaultPresetSaveTarget();
            }
            if (_state != null)
                _wardrobeToastedUnlockCount = WardrobeCatalog.CountUnlockedTotal(_state);
            _audio?.Play("mystery_chime");
        }

        private void CloseWardrobeModal(bool resumeGameDirectly = false)
        {
            MarkCurrentWardrobeTabSeen();
            _showWardrobeModal = false;
            _wardrobeClosedThisFrame = true;
            _pointerTarget = null;
            ClearWardrobeTryOnPreview();
            RefreshWardrobePlayerVisuals();
            if (_state != null) SaveGame(false);
            _audio?.Play("click");
            if (_wardrobeReturnToLanding)
            {
                _wardrobeReturnToLanding = false;
                return;
            }
            if (!resumeGameDirectly && _wardrobeReturnToPause)
            {
                SetPaused(true);
                _pauseFocusIdx = PauseItemWardrobe;
            }
        }

        private void SwitchWardrobeTab(int newTab)
        {
            int clamped = ((newTab % WardrobeTabCount) + WardrobeTabCount) % WardrobeTabCount;
            if (clamped == _wardrobeTab) return;
            MarkCurrentWardrobeTabSeen();
            _wardrobeTab = clamped;
            _wardrobeFocusSubSection = 0;
            _wardrobeFocusIdx = GetActiveWardrobeItemIndex(_wardrobeTab);
            ResetWardrobeFocusZoneToGrid();
            if (_wardrobeTab == 2) _wardrobeColorFocusIdx = GetActiveWardrobeHairColorIndex();
            _wardrobeScroll = Vector2.zero;
            _audio?.Play("click");
        }

        private int GetActiveWardrobeItemIndex(int tab)
        {
            if (_state == null) return 0;
            if (tab == 0)
            {
                for (int i = 0; i < WardrobeCatalog.Outfits.Length; i++)
                    if (WardrobeCatalog.Outfits[i].Id == _state.wardrobeOutfitId) return i;
            }
            else if (tab == 1)
            {
                return GetActiveWardrobeAccessoryIndex(WardrobeAccessorySlot.Head);
            }
            else if (tab == 2)
            {
                for (int i = 0; i < WardrobeCatalog.HairStyles.Length; i++)
                    if (WardrobeCatalog.HairStyles[i].Id == _state.wardrobeHairStyleId) return i;
            }
            else if (tab == 3)
            {
                return GetActiveWardrobeEyeColorIndex();
            }
            else if (tab == WardrobeDashTab)
            {
                return GetActiveWardrobeDashStyleIndex();
            }
            else if (tab == WardrobeRebirthTab)
            {
                return GetActiveWardrobeRebirthIndex();
            }
            return 0;
        }

        private int GetActiveWardrobeAccessoryIndex(WardrobeAccessorySlot slot)
        {
            WardrobeAccessoryDef[] defs = WardrobeCatalog.GetAccessoriesForSlot(slot);
            string eq = WardrobeCatalog.GetEquippedAccessoryForSlot(_state, slot);
            for (int i = 0; i < defs.Length; i++)
                if (defs[i].Id == eq) return i;
            return 0;
        }

        private int GetActiveWardrobeHairColorIndex()
        {
            string activeId = GetEffectivePreviewHairColorId();
            for (int i = 0; i < WardrobeCatalog.HairColors.Length; i++)
                if (WardrobeCatalog.HairColors[i].Id == activeId) return i;
            return 0;
        }

        private int GetActiveWardrobeEyeColorIndex()
        {
            string activeId = !string.IsNullOrEmpty(_wardrobePreviewEyeColorId)
                ? _wardrobePreviewEyeColorId
                : (_state != null ? _state.wardrobeEyeColorId : WardrobeCatalog.DefaultEyeColorId);
            for (int i = 0; i < WardrobeCatalog.EyeColors.Length; i++)
                if (WardrobeCatalog.EyeColors[i].Id == activeId) return i;
            return 0;
        }

        private int GetActiveWardrobeAuraColorIndex()
        {
            string activeId = GetEffectivePreviewAuraColorId();
            for (int i = 0; i < WardrobeCatalog.AuraColors.Length; i++)
                if (WardrobeCatalog.AuraColors[i].Id == activeId) return i;
            return 0;
        }

        private void StepWardrobePreviewDir(int delta)
        {
            _wardrobePreviewDir = (_wardrobePreviewDir + delta + WardrobeDirOrder.Length) % WardrobeDirOrder.Length;
            _audio?.Play("click");
        }

        private string GetEffectivePreviewHairColorId()
        {
            if (!string.IsNullOrEmpty(_wardrobePreviewHairColorId)) return _wardrobePreviewHairColorId;
            return _state != null ? _state.wardrobeHairColorId : WardrobeCatalog.DefaultHairColorId;
        }

        private string GetEffectivePreviewAuraColorId()
        {
            if (!string.IsNullOrEmpty(_wardrobePreviewAuraColorId)) return _wardrobePreviewAuraColorId;
            return _state != null ? _state.wardrobeAuraColorId : WardrobeCatalog.DefaultAuraColorId;
        }

        private void GetEffectivePreviewAuraColors(out Color primary, out Color secondary)
        {
            WardrobeAuraColorDef def = WardrobeCatalog.FindAuraColor(GetEffectivePreviewAuraColorId());
            primary = PixelDraw.Hex(def.PrimaryHex);
            secondary = PixelDraw.Hex(def.SecondaryHex);
        }

        private VampireAppearance BuildPedestalPreviewAppearance()
        {
            VampireAppearance baseApp = WardrobeCatalog.BuildAppearance(_state);
            string outfit = string.IsNullOrEmpty(_wardrobePreviewOutfitId) ? baseApp.OutfitId : _wardrobePreviewOutfitId;
            string hair = string.IsNullOrEmpty(_wardrobePreviewHairStyleId) ? baseApp.HairStyleId : _wardrobePreviewHairStyleId;
            string color = string.IsNullOrEmpty(_wardrobePreviewHairColorId) ? baseApp.HairColorId : _wardrobePreviewHairColorId;
            string head = string.IsNullOrEmpty(_wardrobePreviewHeadAccId) ? baseApp.HeadAccessoryId : _wardrobePreviewHeadAccId;
            string face = string.IsNullOrEmpty(_wardrobePreviewFaceAccId) ? baseApp.FaceAccessoryId : _wardrobePreviewFaceAccId;
            string neck = string.IsNullOrEmpty(_wardrobePreviewNeckAccId) ? baseApp.NeckAccessoryId : _wardrobePreviewNeckAccId;
            string eye = string.IsNullOrEmpty(_wardrobePreviewEyeColorId) ? baseApp.EyeColorId : _wardrobePreviewEyeColorId;
            string aura = string.IsNullOrEmpty(_wardrobePreviewAuraColorId) ? baseApp.AuraColorId : _wardrobePreviewAuraColorId;
            bool showCrown = head == "royal_crown";
            return new VampireAppearance(outfit, hair, color, showCrown, head, face, neck, eye, aura);
        }

        private void HandleWardrobeModalInput()
        {
            if (!_showWardrobeModal) return;

            float udt = Mathf.Min(0.06f, Time.unscaledDeltaTime);
            if (_wardrobeStageAnim == null) _wardrobeStageAnim = new WardrobeStageAnimator();
            RefreshWardrobeAuraLight();
            _wardrobeStageAnim.Update(udt);
            if (_wardrobeEquipFlash > 0f)
                _wardrobeEquipFlash = Mathf.Max(0f, _wardrobeEquipFlash - udt * 1.9f);
            if (_wardrobePresetFeedbackTimer > 0f)
                _wardrobePresetFeedbackTimer = Mathf.Max(0f, _wardrobePresetFeedbackTimer - udt);
            if (_wardrobePadRepeatV > 0f)
                _wardrobePadRepeatV = Mathf.Max(0f, _wardrobePadRepeatV - udt);
            if (_wardrobePadRepeatH > 0f)
                _wardrobePadRepeatH = Mathf.Max(0f, _wardrobePadRepeatH - udt);

            if (Input.GetKeyDown(KeyCode.Escape) || PadDown(PadButton.B))
            {
                CloseWardrobeModal(resumeGameDirectly: false);
                return;
            }
            if (PadDown(PadButton.Start) || Input.GetKeyDown(KeyCode.P))
            {
                CloseWardrobeModal(resumeGameDirectly: !_wardrobeReturnToLanding);
                return;
            }

            // Switch category tabs (LB/PageUp/Shift+Tab, RB/E/PageDown/Tab) — Q reste libre pour ZQSD gauche
            bool shiftHeld = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            if (PadDown(PadButton.LB) || Input.GetKeyDown(KeyCode.PageUp) || (shiftHeld && Input.GetKeyDown(KeyCode.Tab)))
            {
                SwitchWardrobeTab(_wardrobeTab - 1);
                return;
            }
            if (PadDown(PadButton.RB) || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.PageDown) || (!shiftHeld && Input.GetKeyDown(KeyCode.Tab)))
            {
                SwitchWardrobeTab(_wardrobeTab + 1);
                return;
            }

            // Pedestal controls & quick shortcuts (always active in all tabs)
            TickWardrobeRightStickRotation(udt);
            if (PadDown(PadButton.LT) || Input.GetKeyDown(KeyCode.Comma) || Input.GetKeyDown(KeyCode.LeftBracket))
                StepWardrobePreviewDir(-1);
            else if (PadDown(PadButton.RT) || Input.GetKeyDown(KeyCode.Period) || Input.GetKeyDown(KeyCode.RightBracket))
                StepWardrobePreviewDir(1);

            if (PadDown(PadButton.X))
            {
                _wardrobePreviewWalk = !_wardrobePreviewWalk;
                _audio?.Play("click");
            }
            if (PadDown(PadButton.Select) || Input.GetKeyDown(KeyCode.F))
            {
                _wardrobePreviewFullForm = !_wardrobePreviewFullForm;
                _audio?.Play("click");
            }
            if (Input.GetKeyDown(KeyCode.X))
            {
                RandomizeWardrobeLook();
                return;
            }
            if (Input.GetKeyDown(KeyCode.R) && HasWardrobeLockedPreview())
            {
                ResetWardrobeLockedPreview();
            }

            Vector2 stick = CrimsonGamepad.MoveVector;
            int navH = 0;
            int navV = 0;

            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.Q) || PadDown(PadButton.DpadLeft))
            { navH = -1; _wardrobePadRepeatH = 0.22f; }
            else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D) || PadDown(PadButton.DpadRight))
            { navH = 1; _wardrobePadRepeatH = 0.22f; }
            else if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.Z) || PadDown(PadButton.DpadUp))
            { navV = -1; _wardrobePadRepeatV = 0.22f; }
            else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S) || PadDown(PadButton.DpadDown))
            { navV = 1; _wardrobePadRepeatV = 0.22f; }
            else
            {
                float ax = Mathf.Abs(stick.x);
                float ay = Mathf.Abs(stick.y);
                if (ax > 0.55f && ax >= ay && _wardrobePadRepeatH <= 0f)
                { navH = stick.x > 0f ? 1 : -1; _wardrobePadRepeatH = 0.20f; }
                else if (ay > 0.55f && ay > ax && _wardrobePadRepeatV <= 0f)
                { navV = stick.y > 0f ? -1 : 1; _wardrobePadRepeatV = 0.20f; }
            }

            if (Mathf.Abs(stick.x) <= 0.35f) _wardrobePadRepeatH = 0f;
            if (Mathf.Abs(stick.y) <= 0.35f) _wardrobePadRepeatV = 0f;

            if (navH != 0 || navV != 0)
            {
                HandleWardrobeZoneNavigation(navH, navV);
                _wardrobeHoverLocked = true;
                _audio?.Play("click");
            }

            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) ||
                Input.GetKeyDown(KeyCode.Space) || PadDown(PadButton.A))
            {
                ActivateFocusedWardrobeControl();
            }
        }

        private void DrawWardrobeModal()
        {
            if (_state == null) return;

            GUI.color = new Color(0.03f, 0.01f, 0.05f, 0.92f);
            GUI.DrawTexture(new Rect(0f, 0f, UiW, UiH), _whiteTex);
            GUI.color = Color.white;

            float pad = _touchMode ? 6f : Mathf.Clamp(UiW * 0.022f, 10f, 26f);
            float maxW = Mathf.Min(UiW - pad * 2f, _touchMode ? 1460f : 1120f);
            float maxH = Mathf.Min(UiH - pad * 2f, _touchMode ? 820f : 660f);
            Rect modalR = new Rect((UiW - maxW) * 0.5f, (UiH - maxH) * 0.5f, maxW, maxH);

            DrawSarcophagusPanel(modalR, showTopCrest: true, showCornerSkulls: true, showBotGem: true, showCross: false);

            float innerPad = _touchMode ? 12f : 14f;
            float contentY = modalR.y + innerPad;
            float contentH = modalR.height - 2f * innerPad;
            float stageW = Mathf.Floor((modalR.width - innerPad * 3f) * 0.43f);
            if (_touchMode) stageW = Mathf.Min(stageW, maxW - 3f * innerPad - 690f, 510f);
            float panelW = (modalR.width - innerPad * 3f) - stageW;

            Rect stageR = new Rect(modalR.x + innerPad, contentY, stageW, contentH);
            Rect panelR = new Rect(stageR.xMax + innerPad, contentY, panelW, contentH);

            DrawWardrobeCastleStage(stageR);
            DrawWardrobeOptionsPanel(panelR);
        }

        // La couleur d'aura essayee ou portee eclaire vraiment la piece
        private void RefreshWardrobeAuraLight()
        {
            GetEffectivePreviewAuraColors(out Color primary, out _);
            _wardrobeStageAnim.Room.SetAura(primary);
        }

        private void DrawWardrobeCastleStage(Rect stageR)
        {
            if (_wardrobeStageAnim == null) _wardrobeStageAnim = new WardrobeStageAnimator();

            GUI.BeginGroup(stageR);
            float w = stageR.width;
            float h = stageR.height;
            float t = Time.unscaledTime;

            // 1. Salle du chateau modelisee en 3D : couvre toute la scene, calee sur le sol
            float roomScale = Mathf.Max(w / WardrobeRoomArt.Width, h / WardrobeRoomArt.Height);
            Rect roomR = new Rect((w - WardrobeRoomArt.Width * roomScale) * 0.5f, h - WardrobeRoomArt.Height * roomScale,
                WardrobeRoomArt.Width * roomScale, WardrobeRoomArt.Height * roomScale);
            GUI.color = new Color(0.05f, 0.03f, 0.10f, 1f);
            GUI.DrawTexture(new Rect(0f, 0f, w, h), _whiteTex);
            _wardrobeStageAnim.Room.Draw(roomR);

            // 2. Aura, vampire (ou forme du Dash, ou reveil) sur le piedestal, puis quelques petales devant lui
            float vampFeetY = roomR.y + WardrobeRoomRenderer.FeetY * roomScale;
            float vampCx = roomR.x + WardrobeRoomRenderer.FeetX * roomScale;
            GetEffectivePreviewAuraColors(out Color auraPrimary, out _);
            _wardrobeStageAnim.DrawPedestalAuraAndEquipFx(vampCx, vampFeetY, _wardrobeEquipFlash, auraPrimary, _whiteTex);
            if (!TryDrawRebirthOnPedestal(vampCx, vampFeetY, w) && !TryDrawDashFormOnPedestal(vampCx, vampFeetY, t, w)) DrawVampireOnPedestal(vampCx, vampFeetY, t);
            _wardrobeStageAnim.Room.DrawFrontPetals(roomR);

            if (_touchMode)
            {
                DrawTouchWardrobePreview(w, h);
                GUI.EndGroup();
                return;
            }

            // 3. Stage UI overlays: Title, Preset feedback, Locked Preview + Reset, Controls, Stats
            GUI.color = new Color(0.05f, 0.02f, 0.08f, 0.80f);
            GUI.DrawTexture(new Rect(10f, 8f, w - 20f, 26f), _whiteTex);
            GUI.color = GameCatalog.Hex("#f2cc72");
            GUI.Label(new Rect(10f, 8f, w - 20f, 26f),
                CrimsonLoc.Pick("ARMOIRE DU CHATEAU", "CASTLE WARDROBE", "ARMARIO DEL CASTILLO"),
                new GUIStyle(_titleStyle) { fontSize = 13, alignment = TextAnchor.MiddleCenter });
            GUI.color = Color.white;

            if (_wardrobePresetFeedbackTimer > 0f && !string.IsNullOrEmpty(_wardrobePresetFeedbackText))
            {
                float a = Mathf.Clamp01(_wardrobePresetFeedbackTimer * 1.4f);
                Rect fbR = new Rect(22f, 38f, w - 44f, 22f);
                GUI.color = new Color(0.10f, 0.04f, 0.14f, 0.86f * a);
                GUI.DrawTexture(fbR, _whiteTex);
                GUI.color = new Color(0.95f, 0.76f, 0.28f, 0.78f * a);
                GUI.DrawTexture(new Rect(fbR.x, fbR.yMax - 1f, fbR.width, 1f), _whiteTex);
                GUI.color = new Color(1f, 0.90f, 0.45f, a);
                GUI.Label(fbR, _wardrobePresetFeedbackText,
                    new GUIStyle(_smallStyle) { alignment = TextAnchor.MiddleCenter, fontSize = 10 });
                GUI.color = Color.white;
            }

            bool showPadBadges = WardrobeGamepadBadges.ShouldShowGamepadBadges(_usingGamepad);
            bool pedZone = _wardrobeFocusZone == WardrobeFocusZone.PedestalBar;

            if (HasWardrobeLockedPreview())
            {
                Rect lockR = new Rect(12f, h - 108f, w - 24f, 26f);
                GUI.color = new Color(0.24f, 0.06f, 0.12f, 0.94f);
                GUI.DrawTexture(lockR, _whiteTex);
                GUI.color = GameCatalog.Hex("#f59e0b");
                GUI.DrawTexture(new Rect(lockR.x, lockR.y, lockR.width, 1f), _whiteTex);
                GUI.DrawTexture(new Rect(lockR.x, lockR.yMax - 1f, lockR.width, 1f), _whiteTex);

                float resetW = 94f;
                Rect textR = new Rect(lockR.x + 6f, lockR.y, lockR.width - resetW - 12f, lockR.height);
                string prefix = CrimsonLoc.Pick("APERCU : ", "PREVIEW: ", "PRUEBA: ");
                string reason = string.IsNullOrEmpty(_wardrobePreviewLockReason)
                    ? CrimsonLoc.Pick("Objet verrouille", "Locked item", "Objeto bloqueado")
                    : _wardrobePreviewLockReason;
                GUI.color = GameCatalog.Hex("#fde047");
                GUI.Label(textR, prefix + reason,
                    new GUIStyle(_smallStyle) { alignment = TextAnchor.MiddleLeft, fontSize = 10 });
                GUI.color = Color.white;

                bool resetFocused = pedZone && _wardrobePedestalFocusIdx == 4;
                string resetLbl = showPadBadges
                    ? CrimsonLoc.Pick("Remettre", "Reset", "Quitar")
                    : CrimsonLoc.Pick("[R] Remettre", "[R] Reset", "[R] Quitar");
                Rect resetR = new Rect(lockR.xMax - resetW - 3f, lockR.y + 2f, resetW, lockR.height - 4f);
                if (DrawWardrobeBadgeButton("wd_reset_preview", resetR, resetLbl, _btnDarkStyle,
                    showPadBadges && resetFocused, WardrobeGamepadBadges.BadgeKind.South, false, resetFocused))
                {
                    ResetWardrobeLockedPreview();
                }
            }

            // Pedestal controls bar: < (LT/L2) | Face/Marche (X/Square) | > (RT/R2) | Forme+ (View/Pad)
            float ctrlY = h - 76f;
            float btnH = 27f;
            float gap = 5f;
            float arrowW = showPadBadges ? 44f : 32f;
            float fullW = Mathf.Clamp(w * (showPadBadges ? 0.22f : 0.20f), showPadBadges ? 78f : 70f, 102f);
            float midW = Mathf.Clamp(w - 24f - arrowW * 2f - fullW - gap * 3f, 96f, 176f);
            float groupW = arrowW * 2f + midW + fullW + gap * 3f;
            float gx = (w - groupW) * 0.5f;

            if (DrawWardrobeBadgeButton("wd_rot_l", new Rect(gx, ctrlY, arrowW, btnH), "<", _btnDarkStyle,
                showPadBadges, WardrobeGamepadBadges.BadgeKind.LT, true, pedZone && _wardrobePedestalFocusIdx == 0))
            {
                StepWardrobePreviewDir(-1);
            }
            gx += arrowW + gap;

            string dirName = GetWardrobeDirLabel(WardrobeDirOrder[_wardrobePreviewDir]);
            string walkLbl = _wardrobePreviewWalk
                ? (showPadBadges ? CrimsonLoc.Pick("Marche", "Walk", "Andar") : $"{dirName} ({CrimsonLoc.Pick("Marche", "Walk", "Andar")})")
                : dirName;
            if (DrawWardrobeBadgeButton("wd_walk_tog", new Rect(gx, ctrlY, midW, btnH), walkLbl, _wardrobePreviewWalk ? _tabActiveStyle : _btnDarkStyle,
                showPadBadges, WardrobeGamepadBadges.BadgeKind.West, false, pedZone && _wardrobePedestalFocusIdx == 1))
            {
                _wardrobePreviewWalk = !_wardrobePreviewWalk;
                _audio?.Play("click");
            }
            gx += midW + gap;

            if (DrawWardrobeBadgeButton("wd_rot_r", new Rect(gx, ctrlY, arrowW, btnH), ">", _btnDarkStyle,
                showPadBadges, WardrobeGamepadBadges.BadgeKind.RT, false, pedZone && _wardrobePedestalFocusIdx == 2))
            {
                StepWardrobePreviewDir(1);
            }
            gx += arrowW + gap;

            string formLbl = CrimsonLoc.Pick("Forme+", "Form+", "Forma+");
            if (DrawWardrobeBadgeButton("wd_fullform_tog", new Rect(gx, ctrlY, fullW, btnH), formLbl, _wardrobePreviewFullForm ? _tabActiveStyle : _btnDarkStyle,
                showPadBadges, WardrobeGamepadBadges.BadgeKind.Select, false, pedZone && _wardrobePedestalFocusIdx == 3))
            {
                _wardrobePreviewFullForm = !_wardrobePreviewFullForm;
                _audio?.Play("click");
            }

            // Bottom lifetime blood & collection counter pill
            Rect infoR = new Rect(12f, h - 40f, w - 24f, 30f);
            GUI.color = new Color(0.06f, 0.02f, 0.09f, 0.86f);
            GUI.DrawTexture(infoR, _whiteTex);
            GUI.color = new Color(0.88f, 0.68f, 0.35f, 0.35f);
            GUI.DrawTexture(new Rect(infoR.x, infoR.y, infoR.width, 1f), _whiteTex);
            GUI.color = Color.white;

            int unlockedCnt = WardrobeCatalog.CountUnlockedTotal(_state);
            int totalCnt = WardrobeCatalog.CountTotalItems();
            string statsLine = CrimsonLoc.Pick6(
                $"Sang total : {GameCatalog.FormatNumber(_state.lifetimeBlood)}   |   Collection : {unlockedCnt}/{totalCnt}",
                $"Total Blood: {GameCatalog.FormatNumber(_state.lifetimeBlood)}   |   Unlocked: {unlockedCnt}/{totalCnt}",
                $"Sangre total: {GameCatalog.FormatNumber(_state.lifetimeBlood)}   |   Coleccion: {unlockedCnt}/{totalCnt}",
                $"Blut gesamt: {GameCatalog.FormatNumber(_state.lifetimeBlood)}   |   Freigeschaltet: {unlockedCnt}/{totalCnt}",
                $"Sangue totale: {GameCatalog.FormatNumber(_state.lifetimeBlood)}   |   Sbloccati: {unlockedCnt}/{totalCnt}",
                $"Sangue total: {GameCatalog.FormatNumber(_state.lifetimeBlood)}   |   Desbloqueados: {unlockedCnt}/{totalCnt}");
            GUI.Label(infoR, statsLine, new GUIStyle(_smallStyle) { alignment = TextAnchor.MiddleCenter, fontSize = 11 });

            GUI.color = new Color(0.86f, 0.66f, 0.36f, 0.42f);
            GUI.DrawTexture(new Rect(0f, 0f, w, 1.5f), _whiteTex);
            GUI.DrawTexture(new Rect(0f, h - 1.5f, w, 1.5f), _whiteTex);
            GUI.DrawTexture(new Rect(0f, 0f, 1.5f, h), _whiteTex);
            GUI.DrawTexture(new Rect(w - 1.5f, 0f, 1.5f, h), _whiteTex);
            GUI.color = Color.white;

            GUI.EndGroup();
        }

        private GUIStyle _previewButton, _previewActiveButton, _previewCaption;
        private readonly GUIContent _previewCopy = new GUIContent();

        private void DrawTouchWardrobePreview(float w, float h)
        {
            if (_previewButton == null)
            {
                _previewButton = new GUIStyle(_btnDarkStyle) { fontSize = 21, padding = new RectOffset() };
                _previewActiveButton = new GUIStyle(_btnRedStyle) { fontSize = 21, padding = new RectOffset() };
                _previewCaption = new GUIStyle(_centerBoldStyle)
                {
                    alignment = TextAnchor.MiddleCenter, padding = new RectOffset(),
                    wordWrap = true, clipping = TextClipping.Clip
                };
            }
            void Caption(Rect bounds, string copy, int size, Color color)
            {
                _previewCopy.text = copy;
                _previewCaption.fontSize = size;
                while (_previewCaption.fontSize > 15 && _previewCaption.CalcHeight(_previewCopy, bounds.width) > bounds.height)
                    _previewCaption.fontSize--;
                GUI.color = color;
                GUI.Label(bounds, _previewCopy, _previewCaption);
                GUI.color = Color.white;
            }

            bool preview = HasWardrobeLockedPreview();
            if (Event.current.type == EventType.Repaint)
            {
                ResolveFocusedWardrobeDetails(out string name, out string desc, out bool unlocked,
                    out bool equipped, out _, out _, out var kind, out double blood);
                GUI.color = new Color(0.055f, 0.02f, 0.09f, 0.88f);
                GUI.DrawTexture(new Rect(0f, 0f, w, 114f), _whiteTex);
                GUI.DrawTexture(new Rect(0f, h - 128f, w, 128f), _whiteTex);
                Caption(new Rect(10f, 3f, w - 20f, 44f), name, 25, TouchGold);
                Caption(new Rect(12f, 46f, w - 24f, 64f), desc, 19, Color.white);
                string status;
                if (_wardrobePresetFeedbackTimer > 0f && !string.IsNullOrEmpty(_wardrobePresetFeedbackText))
                    status = _wardrobePresetFeedbackText;
                else if (!unlocked)
                    status = kind == WardrobeUnlockKind.LifetimeBlood && blood > 0
                        ? CrimsonLoc.Pick6("Sang", "Blood", "Sangre", "Blut", "Sangue", "Sangue") + "  "
                            + GameCatalog.FormatNumber(_state.lifetimeBlood) + " / " + GameCatalog.FormatNumber(blood)
                        : WardrobeCatalog.GetUnlockObjectiveDesc(_state, kind, blood);
                else if (preview)
                    status = CrimsonLoc.Pick6("Aperçu", "Preview", "Vista previa", "Vorschau", "Anteprima", "Prévia");
                else
                    status = (equipped ? CrimsonLoc.Pick6("Équipé", "Equipped", "Equipado", "Angelegt", "Equipaggiato", "Equipado") + "   ·   " : "")
                        + WardrobeCatalog.CountUnlockedTotal(_state) + " / " + WardrobeCatalog.CountTotalItems();
                Caption(new Rect(8f, h - 126f, w - (preview ? 133f : 16f), 56f), status, 19, unlocked ? TouchGold : TouchRose);
            }
            GUI.color = Color.white;
            if (preview && GUI.Button(new Rect(w - 120f, h - 124f, 112f, 52f),
                CrimsonLoc.Pick6("Annuler", "Reset", "Quitar", "Zurück", "Annulla", "Cancelar"), _previewActiveButton))
                ResetWardrobeLockedPreview();
            float y = h - 64f;
            float mid = (w - 150f) * 0.5f;
            if (GUI.Button(new Rect(8f, y, 58f, 56f), "<", _previewButton)) StepWardrobePreviewDir(-1);
            if (GUI.Button(new Rect(72f, y, mid, 56f), CrimsonLoc.Pick6("Marche", "Walk", "Andar", "Gehen", "Passo", "Andar"),
                _wardrobePreviewWalk ? _previewActiveButton : _previewButton))
            {
                _wardrobePreviewWalk = !_wardrobePreviewWalk;
                _audio?.Play("click");
            }
            if (GUI.Button(new Rect(78f + mid, y, 58f, 56f), ">", _previewButton)) StepWardrobePreviewDir(1);
            if (GUI.Button(new Rect(142f + mid, y, mid, 56f), CrimsonLoc.Pick6("Forme+", "Form+", "Forma+", "Form+", "Forma+", "Forma+"),
                _wardrobePreviewFullForm ? _previewActiveButton : _previewButton))
            {
                _wardrobePreviewFullForm = !_wardrobePreviewFullForm;
                _audio?.Play("click");
            }
        }

        private const float WardrobeVampireScale = 3f;

        private void DrawVampireOnPedestal(float cx, float feetY, float t)
        {
            VampireAppearance appearance = BuildPedestalPreviewAppearance();
            // Le meme vampire que dans le jeu, avec chaque piece essayee
            Sprite dressed = VampireDressArt.GetPose(appearance, WardrobeDirOrder[_wardrobePreviewDir], !_wardrobePreviewWalk, true, t);
            if (dressed != null)
            {
                DrawWardrobeDashSprite(dressed, false, cx, feetY, WardrobeVampireScale, _wardrobeStageAnim != null ? _wardrobeStageAnim.Room.ActorTint : Color.white);
                return;
            }
            bool hasKingRegalia = _state.vampireKingUnlocked;
            bool showCrown = appearance.ShowCrown;
            bool isGolden = appearance.OutfitId == "golden_gothic";
            int dir = WardrobeDirOrder[_wardrobePreviewDir];
            bool isIdle = !_wardrobePreviewWalk;
            int frame = isIdle ? (Mathf.FloorToInt(t * 2.2f) % 2) : (Mathf.FloorToInt(t * 7.5f) % 4);

            bool showHair = _wardrobePreviewFullForm || _state.upgrades.Contains("hair");
            bool showEyes = _wardrobePreviewFullForm || _wardrobeTab == 3
                || appearance.EyeColorId != WardrobeCatalog.DefaultEyeColorId
                || _state.upgrades.Contains("eyes");
            bool showFangs = _wardrobePreviewFullForm || _state.upgrades.Contains("fangs");
            bool showCape = _wardrobePreviewFullForm || _state.upgrades.Contains("cape");
            bool showRose = _wardrobePreviewFullForm || _state.upgrades.Contains("rose");
            bool showWings = _wardrobePreviewFullForm || _state.upgrades.Contains("wings");

            Sprite sp = PixelSpriteFactory.GetVampireSprite(
                showHair,
                showEyes,
                showFangs,
                showCape,
                showRose,
                showWings,
                dir,
                frame,
                isIdle,
                showCrown,
                hasKingRegalia,
                isGolden,
                appearance);

            if (sp == null || sp.texture == null) return;

            float pixelScale = 4.6f;
            float drawW = sp.texture.width * pixelScale;
            float drawH = sp.texture.height * pixelScale;
            float bobFloat = isIdle ? Mathf.Sin(t * 2.8f) * 1.5f : 0f;
            Rect vampR = new Rect(cx - drawW * 0.5f, feetY - drawH * 0.90f + bobFloat, drawW, drawH);

            GUI.color = _wardrobeStageAnim != null ? _wardrobeStageAnim.Room.ActorTint : Color.white;
            GUI.DrawTexture(vampR, sp.texture, ScaleMode.ScaleToFit, true);
            GUI.color = Color.white;
        }

        private static string GetWardrobeDirLabel(int dir)
        {
            switch (dir)
            {
                case 1: return CrimsonLoc.Pick("Dos", "Back", "Espalda");
                case 2: return CrimsonLoc.Pick("Gauche", "Left", "Izquierda");
                case 3: return CrimsonLoc.Pick("Droite", "Right", "Derecha");
                default: return CrimsonLoc.Pick("Face", "Front", "Frente");
            }
        }
    }
}

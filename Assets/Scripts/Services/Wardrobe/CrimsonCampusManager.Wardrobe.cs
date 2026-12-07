using System;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Full-screen Gothic Castle Wardrobe chamber opened cleanly from the Pause Menu
    /// (zero extra gameplay HUD icons). Features procedural castle brick walls, flickering sconces,
    /// animated flying bats, the vampire standing on a carved pedestal, and a 3-tab visual selector
    /// (Outfits, Accessories, Hairstyles + Hair Color circles).
    /// </summary>
    public partial class CrimsonCampusManager
    {
        private bool _showWardrobeModal;
        private bool _wardrobeClosedThisFrame;
        private bool _wardrobeReturnToPause;
        private int _wardrobeTab; // 0 = Outfits, 1 = Accessories, 2 = Hairstyles (+ Color Circles)
        private int _wardrobeFocusIdx;
        private bool _wardrobeFocusInColors;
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

        // Temporary try-on overrides (for previewing locked items on the pedestal without saving them)
        private string _wardrobePreviewOutfitId;
        private string _wardrobePreviewAccessoryId;
        private string _wardrobePreviewHairStyleId;
        private string _wardrobePreviewHairColorId;
        private string _wardrobePreviewLockReason;

        private static readonly int[] WardrobeDirOrder = { 0, 3, 1, 2 };

        private int GetWardrobeUnseenCount()
        {
            if (_state == null) return 0;
            int unlocked = WardrobeCatalog.CountUnlockedTotal(_state);
            int seen = _state.wardrobeSeenUnlockCount < 0 ? unlocked : _state.wardrobeSeenUnlockCount;
            return Mathf.Max(0, unlocked - seen);
        }

        private void TickWardrobeUnlockNotification()
        {
            if (_state == null || _onSplashScreen || _onStoryScreen || _onLandingScreen) return;
            float now = Time.unscaledTime;
            if (now < _wardrobeAutoUnlockNextCheck) return;
            _wardrobeAutoUnlockNextCheck = now + 0.85f;

            int unlocked = WardrobeCatalog.CountUnlockedTotal(_state);
            if (_state.wardrobeSeenUnlockCount < 0)
            {
                _state.wardrobeSeenUnlockCount = unlocked;
                _wardrobeToastedUnlockCount = unlocked;
                return;
            }
            if (_wardrobeToastedUnlockCount < 0)
            {
                _wardrobeToastedUnlockCount = Mathf.Max(unlocked, _state.wardrobeSeenUnlockCount);
                return;
            }
            if (unlocked > _wardrobeToastedUnlockCount)
            {
                _wardrobeToastedUnlockCount = unlocked;
                string itemName = FindHighestUnlockedWardrobeItemName(_state);
                ShowToast(CrimsonLoc.Pick(
                    $"Armoire : {itemName} debloque ! (Pause > Armoire)",
                    $"Wardrobe: {itemName} unlocked! (Pause > Wardrobe)",
                    $"Armario: {itemName} desbloqueado! (Pausa > Armario)"));
                _audio?.Play("mystery_chime");
            }
        }

        private static string FindHighestUnlockedWardrobeItemName(SaveState state)
        {
            if (state == null) return "";
            if (state.mapBallroomCompleted && state.wardrobeOutfitId != "golden_gothic")
                return WardrobeCatalog.FindOutfit("golden_gothic").GetName();
            if (state.mapAlleysCompleted && state.wardrobeOutfitId != "black_rose_lord")
                return WardrobeCatalog.FindOutfit("black_rose_lord").GetName();
            if (state.mapCloisterCompleted && state.wardrobeOutfitId != "cloister_sovereign")
                return WardrobeCatalog.FindOutfit("cloister_sovereign").GetName();

            double bestReq = -1;
            string bestName = "";
            for (int i = 0; i < WardrobeCatalog.Outfits.Length; i++)
            {
                var o = WardrobeCatalog.Outfits[i];
                if (o.UnlockKind == WardrobeUnlockKind.LifetimeBlood && WardrobeCatalog.IsOutfitUnlocked(state, o) && o.RequiredLifetimeBlood > bestReq)
                {
                    bestReq = o.RequiredLifetimeBlood;
                    bestName = o.GetName();
                }
            }
            for (int i = 0; i < WardrobeCatalog.Accessories.Length; i++)
            {
                var a = WardrobeCatalog.Accessories[i];
                if (a.UnlockKind == WardrobeUnlockKind.LifetimeBlood && WardrobeCatalog.IsAccessoryUnlocked(state, a) && a.RequiredLifetimeBlood > bestReq)
                {
                    bestReq = a.RequiredLifetimeBlood;
                    bestName = a.GetName();
                }
            }
            for (int i = 0; i < WardrobeCatalog.HairStyles.Length; i++)
            {
                var h = WardrobeCatalog.HairStyles[i];
                if (WardrobeCatalog.IsHairStyleUnlocked(state, h) && h.RequiredLifetimeBlood > bestReq)
                {
                    bestReq = h.RequiredLifetimeBlood;
                    bestName = h.GetName();
                }
            }
            for (int i = 0; i < WardrobeCatalog.HairColors.Length; i++)
            {
                var c = WardrobeCatalog.HairColors[i];
                if (WardrobeCatalog.IsHairColorUnlocked(state, c) && c.RequiredLifetimeBlood > bestReq)
                {
                    bestReq = c.RequiredLifetimeBlood;
                    bestName = c.GetName();
                }
            }
            return string.IsNullOrEmpty(bestName)
                ? CrimsonLoc.Pick("Nouveau style", "New style", "Nuevo estilo")
                : bestName;
        }

        private void ClearWardrobeTryOnPreview()
        {
            _wardrobePreviewOutfitId = null;
            _wardrobePreviewAccessoryId = null;
            _wardrobePreviewHairStyleId = null;
            _wardrobePreviewHairColorId = null;
            _wardrobePreviewLockReason = null;
        }

        private void OpenWardrobeModal(bool returnToPause)
        {
            if (_isDead || _showVictoryOverlay || IsVictorySequenceActive()) return;
            CloseDrawerAndMerchant();
            _showWardrobeModal = true;
            _wardrobeClosedThisFrame = false;
            _wardrobeReturnToPause = returnToPause;
            _wardrobeTab = 0;
            _wardrobeFocusIdx = GetActiveWardrobeItemIndex(0);
            _wardrobeFocusInColors = false;
            _wardrobeColorFocusIdx = GetActiveWardrobeHairColorIndex();
            _wardrobeScroll = Vector2.zero;
            _wardrobePreviewDir = 0;
            _wardrobePreviewWalk = false;
            _wardrobeEquipFlash = 0.55f;
            if (_wardrobeStageAnim == null) _wardrobeStageAnim = new WardrobeStageAnimator();
            _wardrobeStageAnim.Initialize();
            _wardrobeStageAnim.TriggerEquipBurst();
            _wardrobePadRepeatV = 0.18f;
            _wardrobePadRepeatH = 0.18f;
            _wardrobeHoverLocked = false;
            _pointerTarget = null;
            ClearWardrobeTryOnPreview();
            if (_state != null)
            {
                int unlocked = WardrobeCatalog.CountUnlockedTotal(_state);
                _state.wardrobeSeenUnlockCount = unlocked;
                _wardrobeToastedUnlockCount = unlocked;
            }
            _audio?.Play("mystery_chime");
        }

        private void CloseWardrobeModal(bool resumeGameDirectly = false)
        {
            _showWardrobeModal = false;
            _wardrobeClosedThisFrame = true;
            _pointerTarget = null;
            ClearWardrobeTryOnPreview();
            RefreshPlayerSprite();
            if (_state != null) SaveGame(false);
            _audio?.Play("click");
            if (!resumeGameDirectly && _wardrobeReturnToPause)
            {
                SetPaused(true);
                _pauseFocusIdx = 2;
            }
        }

        private int GetWardrobeTabItemCount(int tab)
        {
            if (tab == 0) return WardrobeCatalog.Outfits.Length;
            if (tab == 1) return WardrobeCatalog.Accessories.Length;
            return WardrobeCatalog.HairStyles.Length;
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
                for (int i = 0; i < WardrobeCatalog.Accessories.Length; i++)
                    if (WardrobeCatalog.Accessories[i].Id == _state.wardrobeAccessoryId) return i;
            }
            else
            {
                for (int i = 0; i < WardrobeCatalog.HairStyles.Length; i++)
                    if (WardrobeCatalog.HairStyles[i].Id == _state.wardrobeHairStyleId) return i;
            }
            return 0;
        }

        private int GetActiveWardrobeHairColorIndex()
        {
            string activeId = GetEffectivePreviewHairColorId();
            for (int i = 0; i < WardrobeCatalog.HairColors.Length; i++)
                if (WardrobeCatalog.HairColors[i].Id == activeId) return i;
            return 0;
        }

        private void StepWardrobePreviewDir(int delta)
        {
            _wardrobePreviewDir = (_wardrobePreviewDir + delta + WardrobeDirOrder.Length) % WardrobeDirOrder.Length;
            _audio?.Play("click");
        }

        private void SelectWardrobeItem(int tab, int index)
        {
            if (_state == null) return;
            if (tab == 0)
            {
                if (index < 0 || index >= WardrobeCatalog.Outfits.Length) return;
                WardrobeOutfitDef def = WardrobeCatalog.Outfits[index];
                if (!WardrobeCatalog.IsOutfitUnlocked(_state, def))
                {
                    _wardrobePreviewOutfitId = def.Id;
                    _wardrobePreviewLockReason = $"{def.GetName()}  —  {WardrobeCatalog.GetOutfitLockText(def)}";
                    _wardrobeEquipFlash = 0.35f;
                    _audio?.Play("click");
                    return;
                }
                _state.wardrobeOutfitId = def.Id;
                _wardrobePreviewOutfitId = null;
                _wardrobePreviewLockReason = null;
            }
            else if (tab == 1)
            {
                if (index < 0 || index >= WardrobeCatalog.Accessories.Length) return;
                WardrobeAccessoryDef def = WardrobeCatalog.Accessories[index];
                if (!WardrobeCatalog.IsAccessoryUnlocked(_state, def))
                {
                    _wardrobePreviewAccessoryId = def.Id;
                    _wardrobePreviewLockReason = $"{def.GetName()}  —  {WardrobeCatalog.GetAccessoryLockText(def)}";
                    _wardrobeEquipFlash = 0.35f;
                    _audio?.Play("click");
                    return;
                }
                _state.wardrobeAccessoryId = def.Id;
                _state.wardrobeShowCrown = def.Id == "royal_crown";
                _wardrobePreviewAccessoryId = null;
                _wardrobePreviewLockReason = null;
            }
            else
            {
                if (index < 0 || index >= WardrobeCatalog.HairStyles.Length) return;
                WardrobeHairStyleDef def = WardrobeCatalog.HairStyles[index];
                if (!WardrobeCatalog.IsHairStyleUnlocked(_state, def))
                {
                    _wardrobePreviewHairStyleId = def.Id;
                    _wardrobePreviewLockReason = $"{def.GetName()}  —  {WardrobeCatalog.FormatBloodShort(def.RequiredLifetimeBlood)}";
                    _wardrobeEquipFlash = 0.35f;
                    _audio?.Play("click");
                    return;
                }
                _state.wardrobeHairStyleId = def.Id;
                _wardrobePreviewHairStyleId = null;
                _wardrobePreviewLockReason = null;
            }

            _wardrobeEquipFlash = 1f;
            _wardrobeStageAnim?.TriggerEquipBurst();
            RefreshPlayerSprite();
            TriggerHapticOptionConfirm();
            _audio?.Play("mystery_chime");
        }

        private void SelectWardrobeHairColor(int colorIndex)
        {
            if (_state == null || colorIndex < 0 || colorIndex >= WardrobeCatalog.HairColors.Length) return;
            WardrobeHairColorDef def = WardrobeCatalog.HairColors[colorIndex];
            if (!WardrobeCatalog.IsHairColorUnlocked(_state, def))
            {
                _wardrobePreviewHairColorId = def.Id;
                _wardrobePreviewLockReason = $"{def.GetName()}  —  {WardrobeCatalog.FormatBloodShort(def.RequiredLifetimeBlood)}";
                _wardrobeEquipFlash = 0.35f;
                _audio?.Play("click");
                return;
            }
            _state.wardrobeHairColorId = def.Id;
            _wardrobePreviewHairColorId = null;
            _wardrobePreviewLockReason = null;
            _wardrobeEquipFlash = 0.9f;
            _wardrobeStageAnim?.TriggerEquipBurst();
            RefreshPlayerSprite();
            TriggerHapticOptionConfirm();
            _audio?.Play("mystery_chime");
        }

        private string GetEffectivePreviewHairColorId()
        {
            if (!string.IsNullOrEmpty(_wardrobePreviewHairColorId)) return _wardrobePreviewHairColorId;
            return _state != null ? _state.wardrobeHairColorId : WardrobeCatalog.DefaultHairColorId;
        }

        private VampireAppearance BuildPedestalPreviewAppearance()
        {
            VampireAppearance baseApp = WardrobeCatalog.BuildAppearance(_state);
            string outfit = string.IsNullOrEmpty(_wardrobePreviewOutfitId) ? baseApp.OutfitId : _wardrobePreviewOutfitId;
            string hair = string.IsNullOrEmpty(_wardrobePreviewHairStyleId) ? baseApp.HairStyleId : _wardrobePreviewHairStyleId;
            string color = string.IsNullOrEmpty(_wardrobePreviewHairColorId) ? baseApp.HairColorId : _wardrobePreviewHairColorId;
            string acc = string.IsNullOrEmpty(_wardrobePreviewAccessoryId) ? baseApp.AccessoryId : _wardrobePreviewAccessoryId;
            bool crown = acc == "royal_crown";
            return new VampireAppearance(outfit, hair, color, crown, acc);
        }

        private void HandleWardrobeModalInput()
        {
            if (!_showWardrobeModal) return;

            float udt = Mathf.Min(0.06f, Time.unscaledDeltaTime);
            if (_wardrobeStageAnim == null) _wardrobeStageAnim = new WardrobeStageAnimator();
            _wardrobeStageAnim.Update(udt);
            if (_wardrobeEquipFlash > 0f)
                _wardrobeEquipFlash = Mathf.Max(0f, _wardrobeEquipFlash - udt * 1.9f);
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
                CloseWardrobeModal(resumeGameDirectly: true);
                return;
            }

            // Switch 3 category tabs (LB/RB, Q/E, Tab)
            if (PadDown(PadButton.LB) || Input.GetKeyDown(KeyCode.Q))
            {
                _wardrobeTab = (_wardrobeTab + 2) % 3;
                _wardrobeFocusIdx = GetActiveWardrobeItemIndex(_wardrobeTab);
                _wardrobeFocusInColors = false;
                if (_wardrobeTab == 2) _wardrobeColorFocusIdx = GetActiveWardrobeHairColorIndex();
                _wardrobeScroll = Vector2.zero;
                _audio?.Play("click");
                return;
            }
            if (PadDown(PadButton.RB) || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Tab))
            {
                _wardrobeTab = (_wardrobeTab + 1) % 3;
                _wardrobeFocusIdx = GetActiveWardrobeItemIndex(_wardrobeTab);
                _wardrobeFocusInColors = false;
                if (_wardrobeTab == 2) _wardrobeColorFocusIdx = GetActiveWardrobeHairColorIndex();
                _wardrobeScroll = Vector2.zero;
                _audio?.Play("click");
                return;
            }

            // Rotate vampire on pedestal (LT/RT)
            if (PadDown(PadButton.LT)) StepWardrobePreviewDir(-1);
            else if (PadDown(PadButton.RT)) StepWardrobePreviewDir(1);
            if (PadDown(PadButton.X))
            {
                _wardrobePreviewWalk = !_wardrobePreviewWalk;
                _audio?.Play("click");
            }
            if (_wardrobeTab == 2 && PadDown(PadButton.Y))
            {
                _wardrobeFocusInColors = !_wardrobeFocusInColors;
                if (_wardrobeFocusInColors && (_wardrobeColorFocusIdx < 0 || _wardrobeColorFocusIdx >= WardrobeCatalog.HairColors.Length))
                    _wardrobeColorFocusIdx = GetActiveWardrobeHairColorIndex();
                _wardrobeHoverLocked = true;
                _audio?.Play("click");
            }

            // Grid + Hair Color navigation (Left/Right/Up/Down)
            int count = GetWardrobeTabItemCount(_wardrobeTab);
            int cols = 3;
            Vector2 stick = CrimsonGamepad.MoveVector;
            int navH = 0;
            int navV = 0;

            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A) || PadDown(PadButton.DpadLeft))
            {
                navH = -1;
                _wardrobePadRepeatH = 0.22f;
            }
            else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D) || PadDown(PadButton.DpadRight))
            {
                navH = 1;
                _wardrobePadRepeatH = 0.22f;
            }
            else if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.Z) || PadDown(PadButton.DpadUp))
            {
                navV = -1;
                _wardrobePadRepeatV = 0.22f;
            }
            else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S) || PadDown(PadButton.DpadDown))
            {
                navV = 1;
                _wardrobePadRepeatV = 0.22f;
            }
            else
            {
                float ax = Mathf.Abs(stick.x);
                float ay = Mathf.Abs(stick.y);
                if (ax > 0.55f && ax >= ay && _wardrobePadRepeatH <= 0f)
                {
                    navH = stick.x > 0f ? 1 : -1;
                    _wardrobePadRepeatH = 0.20f;
                }
                else if (ay > 0.55f && ay > ax && _wardrobePadRepeatV <= 0f)
                {
                    navV = stick.y > 0f ? -1 : 1;
                    _wardrobePadRepeatV = 0.20f;
                }
            }

            if (Mathf.Abs(stick.x) <= 0.35f) _wardrobePadRepeatH = 0f;
            if (Mathf.Abs(stick.y) <= 0.35f) _wardrobePadRepeatV = 0f;

            if (_wardrobeTab == 2 && _wardrobeFocusInColors)
            {
                int colorCount = WardrobeCatalog.HairColors.Length;
                if (navH != 0 && colorCount > 0)
                {
                    _wardrobeColorFocusIdx = (_wardrobeColorFocusIdx + navH + colorCount) % colorCount;
                    _wardrobeHoverLocked = true;
                    _audio?.Play("click");
                }
                else if (navV < 0)
                {
                    _wardrobeFocusInColors = false;
                    if (count > cols && _wardrobeFocusIdx < cols)
                        _wardrobeFocusIdx = Mathf.Min(count - 1, cols + (_wardrobeFocusIdx % cols));
                    _wardrobeHoverLocked = true;
                    _audio?.Play("click");
                }
                else if (navV > 0)
                {
                    _wardrobeFocusInColors = false;
                    if (count > 0)
                        _wardrobeFocusIdx = Mathf.Clamp(_wardrobeFocusIdx % cols, 0, count - 1);
                    _wardrobeHoverLocked = true;
                    _audio?.Play("click");
                }

                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) ||
                    Input.GetKeyDown(KeyCode.Space) || PadDown(PadButton.A))
                {
                    SelectWardrobeHairColor(_wardrobeColorFocusIdx);
                }
                return;
            }

            if (navH != 0 && count > 0)
            {
                _wardrobeFocusIdx = (_wardrobeFocusIdx + navH + count) % count;
                _wardrobeHoverLocked = true;
                _audio?.Play("click");
            }
            else if (navV != 0 && count > 0)
            {
                if (_wardrobeTab == 2)
                {
                    if (navV > 0)
                    {
                        if (_wardrobeFocusIdx + cols < count)
                            _wardrobeFocusIdx += cols;
                        else
                        {
                            _wardrobeFocusInColors = true;
                            if (_wardrobeColorFocusIdx < 0 || _wardrobeColorFocusIdx >= WardrobeCatalog.HairColors.Length)
                                _wardrobeColorFocusIdx = GetActiveWardrobeHairColorIndex();
                        }
                    }
                    else
                    {
                        if (_wardrobeFocusIdx - cols >= 0)
                            _wardrobeFocusIdx -= cols;
                        else
                        {
                            _wardrobeFocusInColors = true;
                            if (_wardrobeColorFocusIdx < 0 || _wardrobeColorFocusIdx >= WardrobeCatalog.HairColors.Length)
                                _wardrobeColorFocusIdx = GetActiveWardrobeHairColorIndex();
                        }
                    }
                }
                else
                {
                    _wardrobeFocusIdx = (_wardrobeFocusIdx + navV * cols + count * 4) % count;
                }
                _wardrobeHoverLocked = true;
                _audio?.Play("click");
            }

            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) ||
                Input.GetKeyDown(KeyCode.Space) || PadDown(PadButton.A))
            {
                SelectWardrobeItem(_wardrobeTab, _wardrobeFocusIdx);
            }
        }

        private void DrawWardrobeModal()
        {
            if (_state == null) return;

            GUI.color = new Color(0.03f, 0.01f, 0.05f, 0.92f);
            GUI.DrawTexture(new Rect(0f, 0f, UiW, UiH), _whiteTex);
            GUI.color = Color.white;

            float pad = Mathf.Clamp(UiW * 0.025f, 12f, 28f);
            float maxW = Mathf.Min(UiW - pad * 2f, 1080f);
            float maxH = Mathf.Min(UiH - pad * 2f, 640f);
            Rect modalR = new Rect((UiW - maxW) * 0.5f, (UiH - maxH) * 0.5f, maxW, maxH);

            DrawSarcophagusPanel(modalR, showTopCrest: true, showCornerSkulls: true, showBotGem: true, showCross: false);

            float innerPad = 14f;
            float contentY = modalR.y + 14f;
            float contentH = modalR.height - 28f;
            float stageW = Mathf.Floor((modalR.width - innerPad * 3f) * 0.44f);
            float panelW = (modalR.width - innerPad * 3f) - stageW;

            Rect stageR = new Rect(modalR.x + innerPad, contentY, stageW, contentH);
            Rect panelR = new Rect(stageR.xMax + innerPad, contentY, panelW, contentH);

            DrawWardrobeCastleStage(stageR);
            DrawWardrobeOptionsPanel(panelR);
        }

        private void DrawWardrobeCastleStage(Rect stageR)
        {
            if (_wardrobeStageAnim == null)
            {
                _wardrobeStageAnim = new WardrobeStageAnimator();
                _wardrobeStageAnim.Initialize();
            }

            GUI.BeginGroup(stageR);
            float w = stageR.width;
            float h = stageR.height;
            float t = Time.unscaledTime;

            // 1. Tiled pixel-art gothic castle brick wall
            Texture2D brickTex = WardrobeCastleBackdrop.GetBrickWallTile();
            float tileScale = 1.65f;
            Rect uv = new Rect(0f, 0f, w / (brickTex.width * tileScale), h / (brickTex.height * tileScale));
            GUI.color = new Color(0.86f, 0.80f, 0.92f, 1f);
            GUI.DrawTextureWithTexCoords(new Rect(0f, 0f, w, h), brickTex, uv);

            // 2. Stone flagstone floor along bottom 25%
            float floorH = Mathf.Clamp(h * 0.25f, 95f, 150f);
            float floorY = h - floorH;
            Texture2D floorTex = WardrobeCastleBackdrop.GetFloorTile();
            Rect floorUv = new Rect(0f, 0f, w / (floorTex.width * 2.1f), floorH / (floorTex.height * 2.1f));
            GUI.color = new Color(0.82f, 0.78f, 0.92f, 1f);
            GUI.DrawTextureWithTexCoords(new Rect(0f, floorY, w, floorH), floorTex, floorUv);
            GUI.color = new Color(0.05f, 0.02f, 0.08f, 0.85f);
            GUI.DrawTexture(new Rect(0f, floorY - 3f, w, 6f), _whiteTex);

            // Precompute window & twin wall torch rects so wall firelight & flames stay perfectly aligned
            Texture2D winRef = WardrobeCastleBackdrop.GetGothicWindowSky();
            float winH = Mathf.Clamp(h * 0.42f, 145f, 225f);
            float winW = winH * ((float)winRef.width / winRef.height);
            Rect winR = new Rect((w - winW) * 0.5f, 34f, winW, winH);

            Texture2D torchRef = WardrobeCastleBackdrop.GetWallTorch(0);
            float torchW = 38f;
            float torchH = torchW * ((float)torchRef.height / torchRef.width);
            float torchY = Mathf.Clamp(h * 0.29f, 102f, 178f);
            float leftTorchX = Mathf.Max(14f, winR.x - torchW - 14f);
            float rightTorchX = Mathf.Min(w - 14f - torchW, winR.xMax + 14f);
            Rect leftTorchR = new Rect(leftTorchX, torchY, torchW, torchH);
            Rect rightTorchR = new Rect(rightTorchX, torchY, torchW, torchH);
            Vector2 leftFlamePos = new Vector2(leftTorchX + torchW * 0.5f, torchY + torchH * 0.36f);
            Vector2 rightFlamePos = new Vector2(rightTorchX + torchW * 0.5f, torchY + torchH * 0.36f);

            // 3. Dynamic warm flickering torchlight cast on the stone brick walls & flagstones
            _wardrobeStageAnim.DrawWallAndFloorFirelight(w, h, floorY, leftFlamePos, rightFlamePos);

            // 4. Layered Animated Gothic Arched Window (twinkling stars, drifting clouds & outside bats behind mullions!)
            _wardrobeStageAnim.DrawAnimatedGothicWindow(winR, _whiteTex);

            // 5. Flanking Crimson Castle Banners (gently rippling in the night breeze + warm torch tint)
            Texture2D leftBannerTex = WardrobeCastleBackdrop.GetGothicBannerAnimated(_wardrobeStageAnim.GetBannerAnimFrame(0));
            Texture2D rightBannerTex = WardrobeCastleBackdrop.GetGothicBannerAnimated(_wardrobeStageAnim.GetBannerAnimFrame(1));
            float banW = 46f;
            float banH = banW * ((float)leftBannerTex.height / leftBannerTex.width);
            if (winR.x > banW + 18f)
            {
                float lWarm = 0.90f + 0.10f * _wardrobeStageAnim.LeftTorchFlicker;
                float rWarm = 0.90f + 0.10f * _wardrobeStageAnim.RightTorchFlicker;
                GUI.color = new Color(lWarm, lWarm * 0.96f, 0.94f, 1f);
                GUI.DrawTexture(new Rect(18f, 46f, banW, banH), leftBannerTex);
                GUI.color = new Color(rWarm, rWarm * 0.96f, 0.94f, 1f);
                GUI.DrawTexture(new Rect(w - 18f - banW, 46f, banW, banH), rightBannerTex);
                GUI.color = Color.white;
            }

            // 6. Volumetric feathered moonlight shafts & floating moonlit dust motes
            _wardrobeStageAnim.DrawMoonlightShaftsAndDust(winR, floorY, w, h, _whiteTex);

            // 7. Twin 6-frame animated wall torches with smooth radial glow & rising glowing embers
            _wardrobeStageAnim.DrawAnimatedTorchesAndEmbers(leftTorchR, rightTorchR, leftFlamePos, rightFlamePos, _whiteTex);

            // 8. Castle bats swooping IN and OUT through the arched gothic window across the torchlit room!
            _wardrobeStageAnim.DrawWindowCrossingBats(winR, w, h);

            // 9. Carved Gothic Stone Pedestal
            Texture2D pedTex = WardrobeCastleBackdrop.GetCastlePedestal();
            float pedW = Mathf.Clamp(w * 0.58f, 175f, 250f);
            float pedH = pedW * ((float)pedTex.height / pedTex.width);
            float pedX = (w - pedW) * 0.5f;
            float pedY = floorY - pedH * 0.28f;
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(pedX, pedY, pedW, pedH), pedTex);

            // 10. Pedestal breathing aura, warm torch bounce & golden-crimson equip sparkle burst
            float vampFeetY = pedY + pedH * 0.24f;
            _wardrobeStageAnim.DrawPedestalAuraAndEquipFx(w * 0.5f, vampFeetY, pedW, _wardrobeEquipFlash, _whiteTex);

            // 11. Vampire standing proudly on top of the Pedestal!
            DrawVampireOnPedestal(w * 0.5f, vampFeetY, t);

            // 12. Stage Title Pill (top center)
            GUI.color = new Color(0.05f, 0.02f, 0.08f, 0.76f);
            GUI.DrawTexture(new Rect(10f, 8f, w - 20f, 26f), _whiteTex);
            GUI.color = GameCatalog.Hex("#f2cc72");
            GUIStyle chamberTitleStyle = new GUIStyle(_titleStyle) { fontSize = 13, alignment = TextAnchor.MiddleCenter };
            GUI.Label(new Rect(10f, 8f, w - 20f, 26f),
                CrimsonLoc.Pick("ARMOIRE DU CHATEAU", "CASTLE WARDROBE", "ARMARIO DEL CASTILLO"),
                chamberTitleStyle);
            GUI.color = Color.white;

            // Optional try-on lock banner if player clicked a locked item to try it on
            if (!string.IsNullOrEmpty(_wardrobePreviewLockReason))
            {
                Rect lockR = new Rect(14f, h - 112f, w - 28f, 26f);
                GUI.color = new Color(0.24f, 0.06f, 0.12f, 0.92f);
                GUI.DrawTexture(lockR, _whiteTex);
                GUI.color = GameCatalog.Hex("#f59e0b");
                GUI.DrawTexture(new Rect(lockR.x, lockR.y, lockR.width, 1f), _whiteTex);
                GUI.DrawTexture(new Rect(lockR.x, lockR.yMax - 1f, lockR.width, 1f), _whiteTex);
                GUI.color = GameCatalog.Hex("#fde047");
                string prefix = CrimsonLoc.Pick("APERCU VERROUILLE : ", "LOCKED PREVIEW: ", "VISTA BLOQUEADA: ");
                GUI.Label(lockR, prefix + _wardrobePreviewLockReason,
                    new GUIStyle(_smallStyle) { alignment = TextAnchor.MiddleCenter, fontSize = 10 });
                GUI.color = Color.white;
            }

            // 13. Pedestal Rotation & Walk Toggle Controls (bottom of stage)
            float ctrlY = h - 78f;
            float btnW = 36f;
            float btnH = 28f;
            float midW = Mathf.Clamp(w * 0.38f, 110f, 160f);
            float groupW = btnW * 2f + midW + 12f;
            float gx = (w - groupW) * 0.5f;

            if (DrawBloodyButton("wd_rot_l", new Rect(gx, ctrlY, btnW, btnH), "<", _btnDarkStyle))
                StepWardrobePreviewDir(-1);

            string dirName = GetWardrobeDirLabel(WardrobeDirOrder[_wardrobePreviewDir]);
            if (DrawBloodyButton("wd_walk_tog", new Rect(gx + btnW + 6f, ctrlY, midW, btnH),
                _wardrobePreviewWalk
                    ? $"{dirName} ({CrimsonLoc.Pick("Marche", "Walk", "Andar")})"
                    : dirName,
                _btnDarkStyle))
            {
                _wardrobePreviewWalk = !_wardrobePreviewWalk;
                _audio?.Play("click");
            }

            if (DrawBloodyButton("wd_rot_r", new Rect(gx + btnW + midW + 12f, ctrlY, btnW, btnH), ">", _btnDarkStyle))
                StepWardrobePreviewDir(1);

            // Lifetime blood & collection counter pill at bottom
            Rect infoR = new Rect(12f, h - 40f, w - 24f, 30f);
            GUI.color = new Color(0.06f, 0.02f, 0.09f, 0.84f);
            GUI.DrawTexture(infoR, _whiteTex);
            GUI.color = new Color(0.88f, 0.68f, 0.35f, 0.35f);
            GUI.DrawTexture(new Rect(infoR.x, infoR.y, infoR.width, 1f), _whiteTex);
            GUI.color = Color.white;

            int unlockedCnt = WardrobeCatalog.CountUnlockedTotal(_state);
            int totalCnt = WardrobeCatalog.CountTotalItems();
            string statsLine = CrimsonLoc.Pick(
                $"Sang total : {GameCatalog.FormatNumber(_state.lifetimeBlood)}   |   Collection : {unlockedCnt}/{totalCnt}",
                $"Total Blood: {GameCatalog.FormatNumber(_state.lifetimeBlood)}   |   Unlocked: {unlockedCnt}/{totalCnt}",
                $"Sangre total: {GameCatalog.FormatNumber(_state.lifetimeBlood)}   |   Coleccion: {unlockedCnt}/{totalCnt}");
            GUI.Label(infoR, statsLine, new GUIStyle(_smallStyle) { alignment = TextAnchor.MiddleCenter, fontSize = 11 });

            GUI.color = new Color(0.86f, 0.66f, 0.36f, 0.42f);
            GUI.DrawTexture(new Rect(0f, 0f, w, 1.5f), _whiteTex);
            GUI.DrawTexture(new Rect(0f, h - 1.5f, w, 1.5f), _whiteTex);
            GUI.DrawTexture(new Rect(0f, 0f, 1.5f, h), _whiteTex);
            GUI.DrawTexture(new Rect(w - 1.5f, 0f, 1.5f, h), _whiteTex);
            GUI.color = Color.white;

            GUI.EndGroup();
        }

        private void DrawVampireOnPedestal(float cx, float feetY, float t)
        {
            VampireAppearance appearance = BuildPedestalPreviewAppearance();
            bool hasKingRegalia = _state.vampireKingUnlocked;
            bool showCrown = appearance.ShowCrown;
            bool isGolden = appearance.OutfitId == "golden_gothic";
            int dir = WardrobeDirOrder[_wardrobePreviewDir];
            bool isIdle = !_wardrobePreviewWalk;
            int frame = isIdle ? (Mathf.FloorToInt(t * 2.2f) % 2) : (Mathf.FloorToInt(t * 7.5f) % 4);

            Sprite sp = PixelSpriteFactory.GetVampireSprite(
                _state.upgrades.Contains("hair"),
                _state.upgrades.Contains("eyes"),
                _state.upgrades.Contains("fangs"),
                _state.upgrades.Contains("cape"),
                _state.upgrades.Contains("rose"),
                _state.upgrades.Contains("wings"),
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

            GUI.color = Color.white;
            GUI.DrawTexture(vampR, sp.texture, ScaleMode.ScaleToFit, true);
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

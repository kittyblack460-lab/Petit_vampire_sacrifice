using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Castle Wardrobe companion module:
    /// - 3 saved outfit preset slots (Save / Load / Active highlight)
    /// - Surprise look randomizer (strictly among unlocked items)
    /// - Locked try-on preview reset helpers
    /// - Precise per-item & per-tab unseen ("NOUVEAU") badge delegation
    /// - Compact Presets + Surprise top bar & Item Details + Blood/Objective progression bar
    /// </summary>
    public partial class CrimsonCampusManager
    {
        private int _wardrobeActivePresetIdx = -1;
        private int _wardrobeSelectedPresetSlot = -1;
        private float _wardrobePresetFeedbackTimer;
        private string _wardrobePresetFeedbackText;

        private int GetWardrobeUnseenCount()
        {
            return WardrobeCatalog.CountUnseenTotal(_state);
        }

        private int GetWardrobeUnseenInTab(int tab)
        {
            return WardrobeCatalog.CountUnseenInTab(_state, tab);
        }

        private void MarkWardrobeItemSeen(string key)
        {
            WardrobeCatalog.MarkItemSeen(_state, key);
        }

        private void MarkCurrentWardrobeTabSeen()
        {
            WardrobeCatalog.MarkTabSeen(_state, _wardrobeTab);
        }

        private void TickWardrobeUnlockNotification()
        {
            if (_state == null || _onSplashScreen || _onStoryScreen || _onLandingScreen) return;
            float now = Time.unscaledTime;
            if (now < _wardrobeAutoUnlockNextCheck) return;
            _wardrobeAutoUnlockNextCheck = now + 0.85f;

            int unlocked = WardrobeCatalog.CountUnlockedTotal(_state);
            if (_wardrobeToastedUnlockCount < 0)
            {
                _wardrobeToastedUnlockCount = unlocked;
                return;
            }
            if (unlocked > _wardrobeToastedUnlockCount)
            {
                _wardrobeToastedUnlockCount = unlocked;
                string itemName = FindHighestUnlockedWardrobeItemName(_state);
                ShowToast(CrimsonLoc.Pick6(
                    $"Armoire : {itemName} debloque ! (Pause > Armoire)",
                    $"Wardrobe: {itemName} unlocked! (Pause > Wardrobe)",
                    $"Armario: {itemName} desbloqueado! (Pausa > Armario)",
                    $"Garderobe: {itemName} freigeschaltet! (Pause > Garderobe)",
                    $"Guardaroba: {itemName} sbloccato! (Pausa > Guardaroba)",
                    $"Guarda-Roupa: {itemName} desbloqueado! (Pausa > Guarda-Roupa)"));
                _audio?.Play("mystery_chime");
            }
        }

        private static string FindHighestUnlockedWardrobeItemName(SaveState state)
        {
            if (state == null) return "";
            if (state.mapBallroomCompleted && WardrobeCatalog.IsItemUnseen(state, "outfit:golden_gothic"))
                return WardrobeCatalog.FindOutfit("golden_gothic").GetName();
            if (state.mapAlleysCompleted && WardrobeCatalog.IsItemUnseen(state, "outfit:black_rose_lord"))
                return WardrobeCatalog.FindOutfit("black_rose_lord").GetName();
            if (state.mapCloisterCompleted && WardrobeCatalog.IsItemUnseen(state, "outfit:cloister_sovereign"))
                return WardrobeCatalog.FindOutfit("cloister_sovereign").GetName();
            if (state.vampireKingUnlocked && WardrobeCatalog.IsItemUnseen(state, "acc:royal_crown"))
                return WardrobeCatalog.FindAccessory("royal_crown").GetName();

            double bestReq = -1;
            string bestName = "";
            for (int i = 0; i < WardrobeCatalog.Outfits.Length; i++)
            {
                var o = WardrobeCatalog.Outfits[i];
                if (o.UnlockKind == WardrobeUnlockKind.LifetimeBlood && WardrobeCatalog.IsOutfitUnlocked(state, o) && o.RequiredLifetimeBlood > bestReq)
                { bestReq = o.RequiredLifetimeBlood; bestName = o.GetName(); }
            }
            for (int i = 0; i < WardrobeCatalog.Accessories.Length; i++)
            {
                var a = WardrobeCatalog.Accessories[i];
                if (a.UnlockKind == WardrobeUnlockKind.LifetimeBlood && WardrobeCatalog.IsAccessoryUnlocked(state, a) && a.RequiredLifetimeBlood > bestReq)
                { bestReq = a.RequiredLifetimeBlood; bestName = a.GetName(); }
            }
            for (int i = 0; i < WardrobeCatalog.HairStyles.Length; i++)
            {
                var h = WardrobeCatalog.HairStyles[i];
                if (WardrobeCatalog.IsHairStyleUnlocked(state, h) && h.RequiredLifetimeBlood > bestReq)
                { bestReq = h.RequiredLifetimeBlood; bestName = h.GetName(); }
            }
            for (int i = 0; i < WardrobeCatalog.HairColors.Length; i++)
            {
                var c = WardrobeCatalog.HairColors[i];
                if (WardrobeCatalog.IsHairColorUnlocked(state, c) && c.RequiredLifetimeBlood > bestReq)
                { bestReq = c.RequiredLifetimeBlood; bestName = c.GetName(); }
            }
            for (int i = 0; i < WardrobeCatalog.EyeColors.Length; i++)
            {
                var e = WardrobeCatalog.EyeColors[i];
                if (WardrobeCatalog.IsEyeColorUnlocked(state, e) && e.RequiredLifetimeBlood > bestReq)
                { bestReq = e.RequiredLifetimeBlood; bestName = e.GetName(); }
            }
            for (int i = 0; i < WardrobeCatalog.AuraColors.Length; i++)
            {
                var au = WardrobeCatalog.AuraColors[i];
                if (WardrobeCatalog.IsAuraColorUnlocked(state, au) && au.RequiredLifetimeBlood > bestReq)
                { bestReq = au.RequiredLifetimeBlood; bestName = au.GetName(); }
            }
            for (int i = 0; i < WardrobeCatalog.DashStyles.Length; i++)
            {
                var ds = WardrobeCatalog.DashStyles[i];
                if (WardrobeCatalog.IsDashStyleUnlocked(state, ds) && ds.RequiredLifetimeBlood > bestReq)
                { bestReq = ds.RequiredLifetimeBlood; bestName = ds.GetName(); }
            }
            return string.IsNullOrEmpty(bestName)
                ? CrimsonLoc.Pick("Nouveau style", "New style", "Nuevo estilo")
                : bestName;
        }

        private void ClearWardrobeTryOnPreview()
        {
            _wardrobePreviewOutfitId = null;
            _wardrobePreviewHeadAccId = null;
            _wardrobePreviewFaceAccId = null;
            _wardrobePreviewNeckAccId = null;
            _wardrobePreviewHairStyleId = null;
            _wardrobePreviewHairColorId = null;
            _wardrobePreviewEyeColorId = null;
            _wardrobePreviewAuraColorId = null;
            _wardrobePreviewDashStyleId = null;
            _wardrobePreviewLockReason = null;
        }

        private void RefreshWardrobeLockBanner()
        {
            if (!string.IsNullOrEmpty(_wardrobePreviewOutfitId))
            {
                WardrobeOutfitDef o = WardrobeCatalog.FindOutfit(_wardrobePreviewOutfitId);
                _wardrobePreviewLockReason = $"{o.GetName()}  -  {WardrobeCatalog.GetOutfitLockText(o)}";
                return;
            }
            if (!string.IsNullOrEmpty(_wardrobePreviewHeadAccId))
            {
                WardrobeAccessoryDef a = WardrobeCatalog.FindAccessory(_wardrobePreviewHeadAccId);
                _wardrobePreviewLockReason = $"{a.GetName()}  -  {WardrobeCatalog.GetAccessoryLockText(a)}";
                return;
            }
            if (!string.IsNullOrEmpty(_wardrobePreviewFaceAccId))
            {
                WardrobeAccessoryDef a = WardrobeCatalog.FindAccessory(_wardrobePreviewFaceAccId);
                _wardrobePreviewLockReason = $"{a.GetName()}  -  {WardrobeCatalog.GetAccessoryLockText(a)}";
                return;
            }
            if (!string.IsNullOrEmpty(_wardrobePreviewNeckAccId))
            {
                WardrobeAccessoryDef a = WardrobeCatalog.FindAccessory(_wardrobePreviewNeckAccId);
                _wardrobePreviewLockReason = $"{a.GetName()}  -  {WardrobeCatalog.GetAccessoryLockText(a)}";
                return;
            }
            if (!string.IsNullOrEmpty(_wardrobePreviewHairStyleId))
            {
                WardrobeHairStyleDef h = WardrobeCatalog.FindHairStyle(_wardrobePreviewHairStyleId);
                _wardrobePreviewLockReason = $"{h.GetName()}  -  {WardrobeCatalog.FormatBloodShort(h.RequiredLifetimeBlood)}";
                return;
            }
            if (!string.IsNullOrEmpty(_wardrobePreviewHairColorId))
            {
                WardrobeHairColorDef hc = WardrobeCatalog.FindHairColor(_wardrobePreviewHairColorId);
                _wardrobePreviewLockReason = $"{hc.GetName()}  -  {WardrobeCatalog.FormatBloodShort(hc.RequiredLifetimeBlood)}";
                return;
            }
            if (!string.IsNullOrEmpty(_wardrobePreviewEyeColorId))
            {
                WardrobeEyeColorDef e = WardrobeCatalog.FindEyeColor(_wardrobePreviewEyeColorId);
                _wardrobePreviewLockReason = $"{e.GetName()}  -  {WardrobeCatalog.FormatBloodShort(e.RequiredLifetimeBlood)}";
                return;
            }
            if (!string.IsNullOrEmpty(_wardrobePreviewAuraColorId))
            {
                WardrobeAuraColorDef au = WardrobeCatalog.FindAuraColor(_wardrobePreviewAuraColorId);
                _wardrobePreviewLockReason = $"{au.GetName()}  -  {WardrobeCatalog.FormatBloodShort(au.RequiredLifetimeBlood)}";
                return;
            }
            if (!string.IsNullOrEmpty(_wardrobePreviewDashStyleId))
            {
                WardrobeDashStyleDef ds = WardrobeCatalog.FindDashStyle(_wardrobePreviewDashStyleId);
                _wardrobePreviewLockReason = $"{ds.GetName()}  -  {WardrobeCatalog.FormatBloodShort(ds.RequiredLifetimeBlood)}";
                return;
            }
            _wardrobePreviewLockReason = null;
        }

        private bool HasWardrobeLockedPreview()
        {
            return !string.IsNullOrEmpty(_wardrobePreviewOutfitId)
                || !string.IsNullOrEmpty(_wardrobePreviewHeadAccId)
                || !string.IsNullOrEmpty(_wardrobePreviewFaceAccId)
                || !string.IsNullOrEmpty(_wardrobePreviewNeckAccId)
                || !string.IsNullOrEmpty(_wardrobePreviewHairStyleId)
                || !string.IsNullOrEmpty(_wardrobePreviewHairColorId)
                || !string.IsNullOrEmpty(_wardrobePreviewEyeColorId)
                || !string.IsNullOrEmpty(_wardrobePreviewAuraColorId)
                || !string.IsNullOrEmpty(_wardrobePreviewDashStyleId)
                || !string.IsNullOrEmpty(_wardrobePreviewLockReason);
        }

        private void ResetWardrobeLockedPreview()
        {
            if (!HasWardrobeLockedPreview()) return;
            ClearWardrobeTryOnPreview();
            RefreshWardrobeActivePresetMatch();
            _wardrobeEquipFlash = 0.35f;
            _audio?.Play("click");
        }

        private void EnsureWardrobePresetSlots()
        {
            if (_state == null) return;
            if (_state.wardrobePresets == null || _state.wardrobePresets.Length != 3)
            {
                WardrobePresetSlot[] resized = new WardrobePresetSlot[3];
                if (_state.wardrobePresets != null)
                {
                    int copyLen = Mathf.Min(3, _state.wardrobePresets.Length);
                    for (int i = 0; i < copyLen; i++)
                        resized[i] = _state.wardrobePresets[i];
                }
                _state.wardrobePresets = resized;
            }
            for (int i = 0; i < 3; i++)
            {
                if (_state.wardrobePresets[i] == null)
                    _state.wardrobePresets[i] = new WardrobePresetSlot();
            }
        }

        private void SetWardrobePresetFeedback(string text)
        {
            _wardrobePresetFeedbackText = text;
            _wardrobePresetFeedbackTimer = 2.4f;
        }

        private void RefreshWardrobeActivePresetMatch()
        {
            _wardrobeActivePresetIdx = -1;
            if (_state == null) return;
            EnsureWardrobePresetSlots();
            for (int i = 0; i < 3; i++)
            {
                if (IsPresetMatchingCurrent(i))
                {
                    _wardrobeActivePresetIdx = i;
                    _wardrobeSelectedPresetSlot = i;
                    return;
                }
            }
        }

        private int FindDefaultPresetSaveTarget()
        {
            EnsureWardrobePresetSlots();
            if (_wardrobeSelectedPresetSlot >= 0 && _wardrobeSelectedPresetSlot < 3)
                return _wardrobeSelectedPresetSlot;
            if (_state != null)
            {
                for (int i = 0; i < 3; i++)
                {
                    if (!_state.wardrobePresets[i].hasData)
                        return i;
                }
            }
            return 0;
        }

        private void SaveWardrobePreset(int slotIndex)
        {
            if (_state == null || slotIndex < 0 || slotIndex >= 3) return;
            EnsureWardrobePresetSlots();

            WardrobePresetSlot slot = _state.wardrobePresets[slotIndex];
            slot.outfitId = string.IsNullOrEmpty(_state.wardrobeOutfitId)
                ? WardrobeCatalog.DefaultOutfitId : _state.wardrobeOutfitId;
            slot.headAccessoryId = WardrobeCatalog.GetEquippedAccessoryForSlot(_state, WardrobeAccessorySlot.Head);
            slot.faceAccessoryId = WardrobeCatalog.GetEquippedAccessoryForSlot(_state, WardrobeAccessorySlot.Face);
            slot.neckAccessoryId = WardrobeCatalog.GetEquippedAccessoryForSlot(_state, WardrobeAccessorySlot.Neck);
            slot.hairStyleId = string.IsNullOrEmpty(_state.wardrobeHairStyleId)
                ? WardrobeCatalog.DefaultHairStyleId : _state.wardrobeHairStyleId;
            slot.hairColorId = string.IsNullOrEmpty(_state.wardrobeHairColorId)
                ? WardrobeCatalog.DefaultHairColorId : _state.wardrobeHairColorId;
            slot.eyeColorId = string.IsNullOrEmpty(_state.wardrobeEyeColorId)
                ? WardrobeCatalog.DefaultEyeColorId : _state.wardrobeEyeColorId;
            slot.auraColorId = string.IsNullOrEmpty(_state.wardrobeAuraColorId)
                ? WardrobeCatalog.DefaultAuraColorId : _state.wardrobeAuraColorId;
            slot.dashStyleId = WardrobeCatalog.ResolveDashStyle(_state).Id;
            slot.rebirthId = WardrobeCatalog.ResolveRebirth(_state).Id;
            slot.hasData = true;

            _wardrobeActivePresetIdx = slotIndex;
            _wardrobeSelectedPresetSlot = slotIndex;
            SaveGame(false);

            _wardrobeEquipFlash = 0.85f;
            _wardrobeStageAnim?.TriggerEquipBurst();
            TriggerHapticOptionConfirm();
            _audio?.Play("mystery_chime");

            int num = slotIndex + 1;
            SetWardrobePresetFeedback(CrimsonLoc.Pick6(
                $"Favori {num} enregistre !",
                $"Preset {num} saved!",
                $"Favorito {num} guardado!",
                $"Favorit {num} gespeichert!",
                $"Preferito {num} salvato!",
                $"Favorito {num} salvo!"));
        }

        private void LoadWardrobePreset(int slotIndex)
        {
            if (_state == null || slotIndex < 0 || slotIndex >= 3) return;
            EnsureWardrobePresetSlots();
            _wardrobeSelectedPresetSlot = slotIndex;

            WardrobePresetSlot slot = _state.wardrobePresets[slotIndex];
            int num = slotIndex + 1;
            if (slot == null || !slot.hasData)
            {
                _audio?.Play("click");
                SetWardrobePresetFeedback(CrimsonLoc.Pick6(
                    $"Emplacement {num} vide - cliquez Sauver",
                    $"Slot {num} empty - click Save",
                    $"Ranura {num} vacia - pulsa Guardar",
                    $"Platz {num} leer - klicke auf Speichern",
                    $"Slot {num} vuoto - clicca Salva",
                    $"Espaco {num} vazio - clique em Salvar"));
                return;
            }

            WardrobeOutfitDef outfit = WardrobeCatalog.FindOutfit(slot.outfitId);
            _state.wardrobeOutfitId = WardrobeCatalog.IsOutfitUnlocked(_state, outfit)
                ? outfit.Id : WardrobeCatalog.DefaultOutfitId;

            WardrobeCatalog.SetEquippedAccessoryForSlot(_state, WardrobeAccessorySlot.Head, slot.headAccessoryId);
            WardrobeCatalog.SetEquippedAccessoryForSlot(_state, WardrobeAccessorySlot.Face, slot.faceAccessoryId);
            WardrobeCatalog.SetEquippedAccessoryForSlot(_state, WardrobeAccessorySlot.Neck, slot.neckAccessoryId);

            WardrobeHairStyleDef hs = WardrobeCatalog.FindHairStyle(slot.hairStyleId);
            _state.wardrobeHairStyleId = WardrobeCatalog.IsHairStyleUnlocked(_state, hs)
                ? hs.Id : WardrobeCatalog.DefaultHairStyleId;

            WardrobeHairColorDef hc = WardrobeCatalog.FindHairColor(slot.hairColorId);
            _state.wardrobeHairColorId = WardrobeCatalog.IsHairColorUnlocked(_state, hc)
                ? hc.Id : WardrobeCatalog.DefaultHairColorId;

            WardrobeEyeColorDef eye = WardrobeCatalog.FindEyeColor(slot.eyeColorId);
            _state.wardrobeEyeColorId = WardrobeCatalog.IsEyeColorUnlocked(_state, eye)
                ? eye.Id : WardrobeCatalog.DefaultEyeColorId;

            WardrobeAuraColorDef aura = WardrobeCatalog.FindAuraColor(slot.auraColorId);
            _state.wardrobeAuraColorId = WardrobeCatalog.IsAuraColorUnlocked(_state, aura)
                ? aura.Id : WardrobeCatalog.DefaultAuraColorId;

            string presetDash = WardrobeCatalog.ResolvePresetDashStyle(_state, slot.dashStyleId);
            if (presetDash.Length > 0) _state.wardrobeDashStyleId = presetDash;
            string presetRebirth = WardrobeCatalog.ResolvePresetRebirth(slot.rebirthId);
            if (presetRebirth.Length > 0) _state.wardrobeRebirthId = presetRebirth;

            ClearWardrobeTryOnPreview();
            RefreshWardrobePlayerVisuals();
            SaveGame(false);

            _wardrobeActivePresetIdx = slotIndex;
            _wardrobeEquipFlash = 0.95f;
            _wardrobeStageAnim?.TriggerEquipBurst();
            TriggerHapticOptionConfirm();
            _audio?.Play("mystery_chime");

            SetWardrobePresetFeedback(CrimsonLoc.Pick6(
                $"Favori {num} equipe !",
                $"Preset {num} equipped!",
                $"Favorito {num} equipado!",
                $"Favorit {num} angelegt!",
                $"Preferito {num} equipaggiato!",
                $"Favorito {num} equipado!"));
        }

        private bool IsPresetMatchingCurrent(int slotIndex)
        {
            if (_state == null || slotIndex < 0 || slotIndex >= 3) return false;
            if (_state.wardrobePresets == null || _state.wardrobePresets.Length <= slotIndex) return false;
            WardrobePresetSlot p = _state.wardrobePresets[slotIndex];
            if (p == null || !p.hasData || HasWardrobeLockedPreview()) return false;

            string curOutfit = string.IsNullOrEmpty(_state.wardrobeOutfitId) ? WardrobeCatalog.DefaultOutfitId : _state.wardrobeOutfitId;
            string curHead = WardrobeCatalog.GetEquippedAccessoryForSlot(_state, WardrobeAccessorySlot.Head);
            string curFace = WardrobeCatalog.GetEquippedAccessoryForSlot(_state, WardrobeAccessorySlot.Face);
            string curNeck = WardrobeCatalog.GetEquippedAccessoryForSlot(_state, WardrobeAccessorySlot.Neck);
            string curHair = string.IsNullOrEmpty(_state.wardrobeHairStyleId) ? WardrobeCatalog.DefaultHairStyleId : _state.wardrobeHairStyleId;
            string curHairCol = string.IsNullOrEmpty(_state.wardrobeHairColorId) ? WardrobeCatalog.DefaultHairColorId : _state.wardrobeHairColorId;
            string curEye = string.IsNullOrEmpty(_state.wardrobeEyeColorId) ? WardrobeCatalog.DefaultEyeColorId : _state.wardrobeEyeColorId;
            string curAura = string.IsNullOrEmpty(_state.wardrobeAuraColorId) ? WardrobeCatalog.DefaultAuraColorId : _state.wardrobeAuraColorId;

            return NormId(p.outfitId, WardrobeCatalog.DefaultOutfitId) == curOutfit
                && NormId(p.headAccessoryId, WardrobeCatalog.DefaultAccessoryId) == curHead
                && NormId(p.faceAccessoryId, WardrobeCatalog.DefaultAccessoryId) == curFace
                && NormId(p.neckAccessoryId, WardrobeCatalog.DefaultAccessoryId) == curNeck
                && NormId(p.hairStyleId, WardrobeCatalog.DefaultHairStyleId) == curHair
                && NormId(p.hairColorId, WardrobeCatalog.DefaultHairColorId) == curHairCol
                && NormId(p.eyeColorId, WardrobeCatalog.DefaultEyeColorId) == curEye
                && NormId(p.auraColorId, WardrobeCatalog.DefaultAuraColorId) == curAura
                && (string.IsNullOrEmpty(p.dashStyleId) || p.dashStyleId == WardrobeCatalog.ResolveDashStyle(_state).Id)
                && (string.IsNullOrEmpty(p.rebirthId) || p.rebirthId == WardrobeCatalog.ResolveRebirth(_state).Id);
        }

        private static string NormId(string raw, string fallback)
        {
            return string.IsNullOrEmpty(raw) ? fallback : raw;
        }

        private void RandomizeWardrobeLook()
        {
            if (_state == null) return;

            List<string> outfits = new List<string>();
            for (int i = 0; i < WardrobeCatalog.Outfits.Length; i++)
                if (WardrobeCatalog.IsOutfitUnlocked(_state, WardrobeCatalog.Outfits[i]))
                    outfits.Add(WardrobeCatalog.Outfits[i].Id);

            List<string> heads = CollectUnlockedSlotAccessories(WardrobeAccessorySlot.Head);
            List<string> faces = CollectUnlockedSlotAccessories(WardrobeAccessorySlot.Face);
            List<string> necks = CollectUnlockedSlotAccessories(WardrobeAccessorySlot.Neck);

            List<string> hairStyles = new List<string>();
            for (int i = 0; i < WardrobeCatalog.HairStyles.Length; i++)
                if (WardrobeCatalog.IsHairStyleUnlocked(_state, WardrobeCatalog.HairStyles[i]))
                    hairStyles.Add(WardrobeCatalog.HairStyles[i].Id);

            List<string> hairColors = new List<string>();
            for (int i = 0; i < WardrobeCatalog.HairColors.Length; i++)
                if (WardrobeCatalog.IsHairColorUnlocked(_state, WardrobeCatalog.HairColors[i]))
                    hairColors.Add(WardrobeCatalog.HairColors[i].Id);

            List<string> eyeColors = new List<string>();
            for (int i = 0; i < WardrobeCatalog.EyeColors.Length; i++)
                if (WardrobeCatalog.IsEyeColorUnlocked(_state, WardrobeCatalog.EyeColors[i]))
                    eyeColors.Add(WardrobeCatalog.EyeColors[i].Id);

            List<string> auraColors = new List<string>();
            for (int i = 0; i < WardrobeCatalog.AuraColors.Length; i++)
                if (WardrobeCatalog.IsAuraColorUnlocked(_state, WardrobeCatalog.AuraColors[i]))
                    auraColors.Add(WardrobeCatalog.AuraColors[i].Id);

            List<string> dashStyles = CollectUnlockedDashStyles();

            string prevOutfit = NormId(_state.wardrobeOutfitId, WardrobeCatalog.DefaultOutfitId);
            string prevHead = WardrobeCatalog.GetEquippedAccessoryForSlot(_state, WardrobeAccessorySlot.Head);
            string prevFace = WardrobeCatalog.GetEquippedAccessoryForSlot(_state, WardrobeAccessorySlot.Face);
            string prevNeck = WardrobeCatalog.GetEquippedAccessoryForSlot(_state, WardrobeAccessorySlot.Neck);
            string prevHair = NormId(_state.wardrobeHairStyleId, WardrobeCatalog.DefaultHairStyleId);
            string prevHairCol = NormId(_state.wardrobeHairColorId, WardrobeCatalog.DefaultHairColorId);
            string prevEye = NormId(_state.wardrobeEyeColorId, WardrobeCatalog.DefaultEyeColorId);
            string prevAura = NormId(_state.wardrobeAuraColorId, WardrobeCatalog.DefaultAuraColorId);

            string prevDash = WardrobeCatalog.ResolveDashStyle(_state).Id;

            string pickOutfit = prevOutfit;
            string pickHead = prevHead;
            string pickFace = prevFace;
            string pickNeck = prevNeck;
            string pickHair = prevHair;
            string pickHairCol = prevHairCol;
            string pickEye = prevEye;
            string pickAura = prevAura;
            string pickDash = prevDash;

            bool hasChoices = outfits.Count > 1 || heads.Count > 1 || faces.Count > 1 || necks.Count > 1
                || hairStyles.Count > 1 || hairColors.Count > 1 || eyeColors.Count > 1 || auraColors.Count > 1 || dashStyles.Count > 1;

            for (int attempt = 0; attempt < 6; attempt++)
            {
                pickOutfit = PickRandomOrDefault(outfits, WardrobeCatalog.DefaultOutfitId);
                pickHead = PickRandomOrDefault(heads, WardrobeCatalog.DefaultAccessoryId);
                pickFace = PickRandomOrDefault(faces, WardrobeCatalog.DefaultAccessoryId);
                pickNeck = PickRandomOrDefault(necks, WardrobeCatalog.DefaultAccessoryId);
                pickHair = PickRandomOrDefault(hairStyles, WardrobeCatalog.DefaultHairStyleId);
                pickHairCol = PickRandomOrDefault(hairColors, WardrobeCatalog.DefaultHairColorId);
                pickEye = PickRandomOrDefault(eyeColors, WardrobeCatalog.DefaultEyeColorId);
                pickAura = PickRandomOrDefault(auraColors, WardrobeCatalog.DefaultAuraColorId);
                pickDash = PickRandomOrDefault(dashStyles, WardrobeCatalog.DefaultDashStyleId);

                if (!hasChoices) break;
                bool same = pickOutfit == prevOutfit && pickHead == prevHead && pickFace == prevFace
                    && pickNeck == prevNeck && pickHair == prevHair && pickHairCol == prevHairCol
                    && pickEye == prevEye && pickAura == prevAura && pickDash == prevDash;
                if (!same) break;
            }

            _state.wardrobeOutfitId = pickOutfit;
            WardrobeCatalog.SetEquippedAccessoryForSlot(_state, WardrobeAccessorySlot.Head, pickHead);
            WardrobeCatalog.SetEquippedAccessoryForSlot(_state, WardrobeAccessorySlot.Face, pickFace);
            WardrobeCatalog.SetEquippedAccessoryForSlot(_state, WardrobeAccessorySlot.Neck, pickNeck);
            _state.wardrobeHairStyleId = pickHair;
            _state.wardrobeHairColorId = pickHairCol;
            _state.wardrobeEyeColorId = pickEye;
            _state.wardrobeAuraColorId = pickAura;
            _state.wardrobeDashStyleId = pickDash;

            ClearWardrobeTryOnPreview();
            RefreshWardrobePlayerVisuals();
            SaveGame(false);
            RefreshWardrobeActivePresetMatch();

            _wardrobeEquipFlash = 1.0f;
            _wardrobeStageAnim?.TriggerEquipBurst();
            TriggerHapticOptionConfirm();
            _audio?.Play("mystery_chime");

            SetWardrobePresetFeedback(CrimsonLoc.Pick(
                "Style surprise applique !",
                "Surprise look applied!",
                "Estilo sorpresa aplicado!"));
        }

        private List<string> CollectUnlockedSlotAccessories(WardrobeAccessorySlot slot)
        {
            List<string> list = new List<string>();
            WardrobeAccessoryDef[] defs = WardrobeCatalog.GetAccessoriesForSlot(slot);
            for (int i = 0; i < defs.Length; i++)
            {
                if (WardrobeCatalog.IsAccessoryUnlocked(_state, defs[i]))
                    list.Add(defs[i].Id);
            }
            if (list.Count == 0)
                list.Add(WardrobeCatalog.DefaultAccessoryId);
            return list;
        }

        private static string PickRandomOrDefault(List<string> list, string fallback)
        {
            if (list == null || list.Count == 0) return fallback;
            return list[Random.Range(0, list.Count)];
        }

        private void DrawWardrobePresetsBar(Rect barR)
        {
            if (_state == null) return;
            EnsureWardrobePresetSlots();

            GUI.color = new Color(0.05f, 0.02f, 0.08f, 0.86f);
            GUI.DrawTexture(barR, _whiteTex);
            GUI.color = new Color(0.86f, 0.66f, 0.36f, 0.30f);
            GUI.DrawTexture(new Rect(barR.x, barR.y, barR.width, 1f), _whiteTex);
            GUI.DrawTexture(new Rect(barR.x, barR.yMax - 1f, barR.width, 1f), _whiteTex);
            GUI.color = Color.white;

            float padX = 8f;
            float btnH = Mathf.Max(22f, barR.height - 6f);
            float btnY = barR.y + (barR.height - btnH) * 0.5f;

            string favLabel = CrimsonLoc.Pick("FAVORIS :", "PRESETS:", "FAVORITOS:");
            float labelW = Mathf.Clamp(barR.width * 0.16f, 64f, 84f);
            GUI.color = GameCatalog.Hex("#f2cc72");
            GUI.Label(new Rect(barR.x + padX, barR.y, labelW, barR.height), favLabel,
                new GUIStyle(_keyStyle) { alignment = TextAnchor.MiddleLeft, fontSize = 10 });
            GUI.color = Color.white;

            float slotW = 30f;
            float gap = 5f;
            float curX = barR.x + padX + labelW + 2f;

            bool presetZoneFocused = _wardrobeFocusZone == WardrobeFocusZone.PresetsBar;
            bool showPadBadges = WardrobeGamepadBadges.ShouldShowGamepadBadges(_usingGamepad);

            for (int i = 0; i < 3; i++)
            {
                WardrobePresetSlot slot = _state.wardrobePresets[i];
                bool hasData = slot != null && slot.hasData;
                bool isMatch = IsPresetMatchingCurrent(i);
                bool isSelected = _wardrobeSelectedPresetSlot == i;
                bool isBtnFocused = presetZoneFocused && _wardrobePresetsFocusIdx == i;

                Rect sr = new Rect(curX, btnY, slotW, btnH);
                if (DrawBloodyButton($"wd_preset_{i}", sr, (i + 1).ToString(), isMatch ? _tabActiveStyle : _btnDarkStyle))
                {
                    _wardrobeFocusZone = WardrobeFocusZone.PresetsBar;
                    _wardrobePresetsFocusIdx = i;
                    if (hasData) LoadWardrobePreset(i);
                    else SaveWardrobePreset(i);
                }

                if (isBtnFocused)
                {
                    WardrobeGamepadBadges.DrawFocusFrame(sr, _whiteTex, GameCatalog.Hex("#e11d48"));
                }
                else if (isMatch || isSelected)
                {
                    Color rim = isMatch ? GameCatalog.Hex("#f59e0b") : new Color(0.95f, 0.72f, 0.25f, 0.50f);
                    float bw = isMatch ? 1.8f : 1f;
                    GUI.color = rim;
                    GUI.DrawTexture(new Rect(sr.x, sr.y, sr.width, bw), _whiteTex);
                    GUI.DrawTexture(new Rect(sr.x, sr.yMax - bw, sr.width, bw), _whiteTex);
                    GUI.DrawTexture(new Rect(sr.x, sr.y, bw, sr.height), _whiteTex);
                    GUI.DrawTexture(new Rect(sr.xMax - bw, sr.y, bw, sr.height), _whiteTex);
                }

                // Small golden indicator dot in top-right when slot holds a saved look
                if (hasData)
                {
                    GUI.color = isMatch ? GameCatalog.Hex("#fef08a") : GameCatalog.Hex("#f59e0b");
                    GUI.DrawTexture(new Rect(sr.xMax - 6f, sr.y + 3f, 4f, 4f), _whiteTex);
                }
                GUI.color = Color.white;

                curX += slotW + gap;
            }

            float saveW = Mathf.Clamp(barR.width * 0.19f, 70f, 94f);
            float surpriseW = Mathf.Clamp(barR.width * 0.24f, 90f, 118f);
            float rightEdge = barR.xMax - padX;
            Rect surpriseR = new Rect(rightEdge - surpriseW, btnY, surpriseW, btnH);
            Rect saveR = new Rect(Mathf.Min(curX + 4f, surpriseR.x - saveW - 6f), btnY, saveW, btnH);

            bool saveFocused = presetZoneFocused && _wardrobePresetsFocusIdx == 3;
            string saveLbl = CrimsonLoc.Pick("SAUVER", "SAVE", "GUARDAR");
            if (DrawWardrobeBadgeButton("wd_preset_save", saveR, saveLbl, _btnDarkStyle,
                showPadBadges && saveFocused, WardrobeGamepadBadges.BadgeKind.South, false, saveFocused))
            {
                _wardrobeFocusZone = WardrobeFocusZone.PresetsBar;
                _wardrobePresetsFocusIdx = 3;
                SaveWardrobePreset(FindDefaultPresetSaveTarget());
            }

            bool surpriseFocused = presetZoneFocused && _wardrobePresetsFocusIdx == 4;
            string surpriseLbl = showPadBadges
                ? CrimsonLoc.Pick("SURPRISE", "SURPRISE", "SORPRESA")
                : CrimsonLoc.Pick("SURPRISE [X]", "SURPRISE [X]", "SORPRESA [X]");
            if (DrawWardrobeBadgeButton("wd_surprise", surpriseR, surpriseLbl, _btnRedStyle,
                showPadBadges && surpriseFocused, WardrobeGamepadBadges.BadgeKind.South, false, surpriseFocused))
            {
                _wardrobeFocusZone = WardrobeFocusZone.PresetsBar;
                _wardrobePresetsFocusIdx = 4;
                RandomizeWardrobeLook();
            }
        }

        private void DrawWardrobeDetailsBar(Rect barR)
        {
            if (_state == null) return;

            ResolveFocusedWardrobeDetails(
                out string name,
                out string desc,
                out bool unlocked,
                out bool equipped,
                out bool tryingLocked,
                out bool isLegendary,
                out WardrobeUnlockKind unlockKind,
                out double reqBlood);

            GUI.color = new Color(0.05f, 0.02f, 0.09f, 0.92f);
            GUI.DrawTexture(barR, _whiteTex);
            Color topRim = !unlocked
                ? new Color(0.95f, 0.45f, 0.55f, 0.50f)
                : (equipped || isLegendary ? new Color(0.95f, 0.72f, 0.25f, 0.65f) : new Color(0.76f, 0.58f, 0.34f, 0.36f));
            GUI.color = topRim;
            GUI.DrawTexture(new Rect(barR.x, barR.y, barR.width, 1.5f), _whiteTex);
            GUI.DrawTexture(new Rect(barR.x, barR.yMax - 1f, barR.width, 1f), _whiteTex);
            GUI.color = Color.white;

            float px = barR.x + 10f;
            float pw = barR.width - 20f;

            // Row 1: Focused item name + status badge
            Rect nameR = new Rect(px, barR.y + 4f, pw - 96f, 18f);
            GUI.color = (equipped || isLegendary) ? GameCatalog.Hex("#fde047") : Color.white;
            GUI.Label(nameR, name, new GUIStyle(_titleStyle) { alignment = TextAnchor.MiddleLeft, fontSize = 12 });

            string statusTxt;
            Color statusBg;
            Color statusFg;
            if (equipped)
            {
                statusTxt = CrimsonLoc.Pick("EQUIPE", "EQUIPPED", "EQUIPADO");
                statusBg = new Color(0.95f, 0.72f, 0.18f, 0.92f);
                statusFg = PixelDraw.Hex("#140812");
            }
            else if (unlocked)
            {
                statusTxt = CrimsonLoc.Pick("DEBLOQUE", "UNLOCKED", "DESBLOQ.");
                statusBg = new Color(0.14f, 0.40f, 0.28f, 0.90f);
                statusFg = GameCatalog.Hex("#bbf7d0");
            }
            else if (tryingLocked)
            {
                statusTxt = CrimsonLoc.Pick("APERCU", "PREVIEW", "PRUEBA");
                statusBg = new Color(0.68f, 0.14f, 0.28f, 0.92f);
                statusFg = GameCatalog.Hex("#fde047");
            }
            else
            {
                statusTxt = CrimsonLoc.Pick("VERROUILLE", "LOCKED", "BLOQUEADO");
                statusBg = new Color(0.32f, 0.10f, 0.18f, 0.92f);
                statusFg = GameCatalog.Hex("#fda4af");
            }

            Rect badgeR = new Rect(barR.xMax - 92f, barR.y + 5f, 82f, 16f);
            GUI.color = statusBg;
            GUI.DrawTexture(badgeR, _whiteTex);
            GUI.color = statusFg;
            GUI.Label(badgeR, statusTxt, new GUIStyle(_keyStyle) { alignment = TextAnchor.MiddleCenter, fontSize = 9 });
            GUI.color = Color.white;

            // Row 2: Localized item description
            Rect descR = new Rect(px, barR.y + 23f, pw, 17f);
            GUI.color = new Color(0.88f, 0.84f, 0.94f, 0.94f);
            GUI.Label(descR, desc, new GUIStyle(_smallStyle) { alignment = TextAnchor.MiddleLeft, fontSize = 10 });
            GUI.color = Color.white;

            // Row 3: Progress bar (blood-locked), challenge objective (NG+/King), or quick hint
            Rect row3 = new Rect(px, barR.y + 44f, pw, 18f);
            if (!unlocked)
            {
                if (unlockKind == WardrobeUnlockKind.LifetimeBlood && reqBlood > 0.0)
                {
                    float progress = WardrobeCatalog.GetBloodProgress01(_state, reqBlood);
                    int pct = Mathf.Clamp(Mathf.FloorToInt(progress * 100f), 0, 100);
                    double curBlood = double.IsNaN(_state.lifetimeBlood) ? 0.0 : System.Math.Max(0.0, _state.lifetimeBlood);

                    float fillBarW = Mathf.Clamp(pw * 0.48f, 120f, 220f);
                    Rect trackR = new Rect(row3.x, row3.y + 4f, fillBarW, 10f);
                    GUI.color = new Color(0.14f, 0.05f, 0.16f, 0.95f);
                    GUI.DrawTexture(trackR, _whiteTex);

                    if (progress > 0.005f)
                    {
                        Rect fillR = new Rect(trackR.x + 1f, trackR.y + 1f, Mathf.Max(2f, (trackR.width - 2f) * progress), trackR.height - 2f);
                        GUI.color = Color.Lerp(GameCatalog.Hex("#be123c"), GameCatalog.Hex("#f59e0b"), progress);
                        GUI.DrawTexture(fillR, _whiteTex);
                    }

                    GUI.color = new Color(0.90f, 0.66f, 0.34f, 0.55f);
                    GUI.DrawTexture(new Rect(trackR.x, trackR.y, trackR.width, 1f), _whiteTex);
                    GUI.DrawTexture(new Rect(trackR.x, trackR.yMax - 1f, trackR.width, 1f), _whiteTex);

                    string curStr = GameCatalog.FormatNumber(curBlood);
                    string reqStr = GameCatalog.FormatNumber(reqBlood);
                    string bloodLine = CrimsonLoc.Pick6(
                        $"{curStr} / {reqStr} Sang  -  {pct}%",
                        $"{curStr} / {reqStr} Blood  -  {pct}%",
                        $"{curStr} / {reqStr} Sangre  -  {pct}%",
                        $"{curStr} / {reqStr} Blut  -  {pct}%",
                        $"{curStr} / {reqStr} Sangue  -  {pct}%",
                        $"{curStr} / {reqStr} Sangue  -  {pct}%");
                    GUI.color = GameCatalog.Hex("#fda4af");
                    GUI.Label(new Rect(trackR.xMax + 10f, row3.y, pw - fillBarW - 10f, row3.height), bloodLine,
                        new GUIStyle(_smallStyle) { alignment = TextAnchor.MiddleLeft, fontSize = 10 });
                }
                else
                {
                    string objText = WardrobeCatalog.GetUnlockObjectiveDesc(_state, unlockKind, reqBlood);
                    GUI.color = GameCatalog.Hex("#fbbf24");
                    GUI.Label(row3, objText, new GUIStyle(_smallStyle) { alignment = TextAnchor.MiddleLeft, fontSize = 10 });
                }
            }
            else
            {
                string hint = equipped && _wardrobeTab == WardrobeRebirthTab
                    ? CrimsonLoc.Pick6("Sera joue a votre prochaine Ascension.", "Will play at your next Ascension.", "Se vera en tu proxima Ascension.",
                        "Laeuft bei deinem naechsten Aufstieg.", "Si vedra alla tua prossima Ascensione.", "Aparecera na sua proxima Ascensao.")
                    : equipped
                    ? CrimsonLoc.Pick(
                        "Actuellement porte par votre vampire.",
                        "Currently worn by your vampire.",
                        "Actualmente llevado por tu vampiro.")
                    : CrimsonLoc.Pick(
                        "Cliquez pour equiper immediatement.",
                        "Click to equip immediately.",
                        "Haz clic para equipar al instante.");
                GUI.color = new Color(0.72f, 0.66f, 0.80f, 0.86f);
                GUI.Label(row3, hint, new GUIStyle(_smallStyle) { alignment = TextAnchor.MiddleLeft, fontSize = 10 });
            }
            GUI.color = Color.white;
        }

        private void ResolveFocusedWardrobeDetails(
            out string name,
            out string desc,
            out bool unlocked,
            out bool equipped,
            out bool tryingLocked,
            out bool isLegendary,
            out WardrobeUnlockKind unlockKind,
            out double reqBlood)
        {
            name = "";
            desc = "";
            unlocked = true;
            equipped = false;
            tryingLocked = false;
            isLegendary = false;
            unlockKind = WardrobeUnlockKind.LifetimeBlood;
            reqBlood = 0.0;

            if (_wardrobeTab == 0)
            {
                int idx = Mathf.Clamp(_wardrobeFocusIdx, 0, WardrobeCatalog.Outfits.Length - 1);
                WardrobeOutfitDef o = WardrobeCatalog.Outfits[idx];
                name = o.GetName();
                desc = o.GetDesc();
                unlocked = WardrobeCatalog.IsOutfitUnlocked(_state, o);
                equipped = _state.wardrobeOutfitId == o.Id && string.IsNullOrEmpty(_wardrobePreviewOutfitId);
                tryingLocked = _wardrobePreviewOutfitId == o.Id;
                isLegendary = o.IsLegendary;
                unlockKind = o.UnlockKind;
                reqBlood = o.RequiredLifetimeBlood;
                return;
            }

            if (_wardrobeTab == 1)
            {
                WardrobeAccessorySlot slot = (WardrobeAccessorySlot)Mathf.Clamp(_wardrobeFocusSubSection, 0, 2);
                WardrobeAccessoryDef[] defs = WardrobeCatalog.GetAccessoriesForSlot(slot);
                int idx = Mathf.Clamp(_wardrobeFocusIdx, 0, defs.Length - 1);
                WardrobeAccessoryDef a = defs[idx];
                name = $"{WardrobeCatalog.GetSlotLabel(slot)}  -  {a.GetName()}";
                desc = a.GetDesc();
                unlocked = WardrobeCatalog.IsAccessoryUnlocked(_state, a);
                string equippedSlotId = WardrobeCatalog.GetEquippedAccessoryForSlot(_state, slot);
                string previewSlotId = GetPreviewAccessoryForSlot(slot);
                equipped = equippedSlotId == a.Id && string.IsNullOrEmpty(previewSlotId);
                tryingLocked = previewSlotId == a.Id;
                isLegendary = a.UnlockKind == WardrobeUnlockKind.VampireKingStory;
                unlockKind = a.UnlockKind;
                reqBlood = a.RequiredLifetimeBlood;
                return;
            }

            if (_wardrobeTab == 2)
            {
                if (_wardrobeFocusSubSection == 1)
                {
                    int cIdx = Mathf.Clamp(_wardrobeColorFocusIdx, 0, WardrobeCatalog.HairColors.Length - 1);
                    WardrobeHairColorDef hc = WardrobeCatalog.HairColors[cIdx];
                    name = hc.GetName();
                    desc = CrimsonLoc.Pick(
                        "Teinte de chevelure gothique appliquee a toutes les coupes.",
                        "Gothic hair color applied across all hairstyles.",
                        "Tinte gotico aplicado a todos los peinados.");
                    unlocked = WardrobeCatalog.IsHairColorUnlocked(_state, hc);
                    equipped = _state.wardrobeHairColorId == hc.Id && string.IsNullOrEmpty(_wardrobePreviewHairColorId);
                    tryingLocked = _wardrobePreviewHairColorId == hc.Id;
                    reqBlood = hc.RequiredLifetimeBlood;
                }
                else
                {
                    int hIdx = Mathf.Clamp(_wardrobeFocusIdx, 0, WardrobeCatalog.HairStyles.Length - 1);
                    WardrobeHairStyleDef hs = WardrobeCatalog.HairStyles[hIdx];
                    name = hs.GetName();
                    desc = hs.GetDesc();
                    unlocked = WardrobeCatalog.IsHairStyleUnlocked(_state, hs);
                    equipped = _state.wardrobeHairStyleId == hs.Id && string.IsNullOrEmpty(_wardrobePreviewHairStyleId);
                    tryingLocked = _wardrobePreviewHairStyleId == hs.Id;
                    reqBlood = hs.RequiredLifetimeBlood;
                }
                return;
            }

            if (_wardrobeTab == WardrobeDashTab)
            {
                WardrobeDashStyleDef ds = WardrobeCatalog.DashStyles[Mathf.Clamp(_wardrobeFocusIdx, 0, WardrobeCatalog.DashStyles.Length - 1)];
                name = ds.GetName();
                desc = ds.GetDesc();
                unlocked = WardrobeCatalog.IsDashStyleUnlocked(_state, ds);
                equipped = _state.wardrobeDashStyleId == ds.Id && string.IsNullOrEmpty(_wardrobePreviewDashStyleId);
                tryingLocked = _wardrobePreviewDashStyleId == ds.Id;
                reqBlood = ds.RequiredLifetimeBlood;
                return;
            }

            if (_wardrobeTab == WardrobeRebirthTab)
            {
                WardrobeRebirthDef rb = WardrobeCatalog.Rebirths[Mathf.Clamp(_wardrobeFocusIdx, 0, WardrobeCatalog.Rebirths.Length - 1)];
                name = rb.GetName();
                desc = rb.GetDesc();
                equipped = WardrobeCatalog.ResolveRebirth(_state).Id == rb.Id;
                return;
            }

            // Tab 3: Eyes & Aura
            if (_wardrobeFocusSubSection == 1)
            {
                int aIdx = Mathf.Clamp(_wardrobeFocusIdx, 0, WardrobeCatalog.AuraColors.Length - 1);
                WardrobeAuraColorDef au = WardrobeCatalog.AuraColors[aIdx];
                name = au.GetName();
                desc = au.GetDesc();
                unlocked = WardrobeCatalog.IsAuraColorUnlocked(_state, au);
                equipped = _state.wardrobeAuraColorId == au.Id && string.IsNullOrEmpty(_wardrobePreviewAuraColorId);
                tryingLocked = _wardrobePreviewAuraColorId == au.Id;
                reqBlood = au.RequiredLifetimeBlood;
            }
            else
            {
                int eIdx = Mathf.Clamp(_wardrobeFocusIdx, 0, WardrobeCatalog.EyeColors.Length - 1);
                WardrobeEyeColorDef e = WardrobeCatalog.EyeColors[eIdx];
                name = e.GetName();
                desc = e.GetDesc();
                unlocked = WardrobeCatalog.IsEyeColorUnlocked(_state, e);
                equipped = _state.wardrobeEyeColorId == e.Id && string.IsNullOrEmpty(_wardrobePreviewEyeColorId);
                tryingLocked = _wardrobePreviewEyeColorId == e.Id;
                reqBlood = e.RequiredLifetimeBlood;
            }
        }
    }
}

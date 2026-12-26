using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // EVOLUTIONS DE POUVOIRS & SUPER POUVOIRS (COORDINATION PARTAGEE)
        // Implementations detaillees : CrimsonSuperPowers.Invis.cs / .SlowMo.cs / .Freeze.cs
        // =====================================================================
        private float _superPowerCooldownLeft;
        private float _superZoomBlend;
        private float _freezeZoomPunch;
        private float _superCdToastCooldown;

        private bool HasDoubleDash()
        {
            return _state != null && _state.upgrades != null && _state.upgrades.Contains("double_dash");
        }

        private bool HasCharmWavePlus()
        {
            return _state != null && _state.upgrades != null && _state.upgrades.Contains("charm_wave_plus");
        }

        private bool IsPowerEvolutionOwned(string id)
        {
            return _state != null && _state.upgrades != null && !string.IsNullOrEmpty(id) && _state.upgrades.Contains(id);
        }

        private bool IsPowerEvolutionPrereqMet(PowerEvolutionDef def)
        {
            if (def == null) return false;
            if (string.IsNullOrEmpty(def.RequiresUpgradeId)) return true;
            if (def.RequiresUpgradeId == "bat_dash") return IsDashUnlocked();
            if (def.RequiresUpgradeId == "charm_pulse") return IsCharmPulseUnlocked();
            return _state != null && _state.upgrades != null && _state.upgrades.Contains(def.RequiresUpgradeId);
        }

        private bool IsSuperPowerOwned(string id)
        {
            return _state != null && _state.upgrades != null && !string.IsNullOrEmpty(id) && _state.upgrades.Contains(id);
        }

        private bool HasAnySuperPowerOwned()
        {
            if (_state == null || _state.upgrades == null) return false;
            for (int i = 0; i < GameCatalog.SuperPowers.Length; i++)
            {
                if (_state.upgrades.Contains(GameCatalog.SuperPowers[i].Id))
                    return true;
            }
            return false;
        }

        private string GetEquippedSuperPowerId()
        {
            if (_state == null || _state.upgrades == null) return "";
            if (!string.IsNullOrEmpty(_state.equippedSuperPowerId) &&
                FindSuperPowerDef(_state.equippedSuperPowerId) != null &&
                _state.upgrades.Contains(_state.equippedSuperPowerId))
            {
                return _state.equippedSuperPowerId;
            }

            for (int i = 0; i < GameCatalog.SuperPowers.Length; i++)
            {
                string spId = GameCatalog.SuperPowers[i].Id;
                if (_state.upgrades.Contains(spId))
                {
                    _state.equippedSuperPowerId = spId;
                    return spId;
                }
            }

            _state.equippedSuperPowerId = "";
            return "";
        }

        private bool IsSuperPowerEquipped(string id)
        {
            return !string.IsNullOrEmpty(id) && GetEquippedSuperPowerId() == id;
        }

        private bool IsAnySuperPowerActive()
        {
            return IsPlayerInvisible() || IsSlowMoSuperActive() || IsFreezeSuperActive();
        }

        private float GetSuperPowerCameraZoomFactor()
        {
            if (_isDead) return 1f;
            float slowMoFactor = Mathf.Lerp(1f, 0.955f, Mathf.Clamp01(_superZoomBlend));
            float punchEase = _freezeZoomPunch * _freezeZoomPunch;
            float freezeFactor = Mathf.Lerp(1f, 0.98f, Mathf.Clamp01(punchEase));
            return Mathf.Min(slowMoFactor, freezeFactor);
        }

        private float GetSuperWorldTimeScale()
        {
            return IsSlowMoSuperActive() ? 0.20f : 1.0f;
        }

        private int GetMaxDashCharges()
        {
            return HasDoubleDash() ? 2 : 1;
        }

        private int GetCurrentDashCharges()
        {
            return Mathf.Clamp(_dashCharges, 0, GetMaxDashCharges());
        }

        private float GetSuperPowerTimeLeft(string id)
        {
            if (id == "super_invis") return _invisTimeLeft;
            if (id == "super_slowmo") return _slowMoTimeLeft;
            if (id == "super_freeze") return _freezeTimeLeft;
            return 0f;
        }

        private float GetSuperPowerCooldownLeft(string id)
        {
            return _superPowerCooldownLeft;
        }

        private float GetSharedSuperPowerCooldownLeft()
        {
            return _superPowerCooldownLeft;
        }

        private static SuperPowerDef FindSuperPowerDef(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < GameCatalog.SuperPowers.Length; i++)
            {
                if (GameCatalog.SuperPowers[i].Id == id)
                    return GameCatalog.SuperPowers[i];
            }
            return null;
        }

        private float GetSuperPowerMaxDuration(string id)
        {
            SuperPowerDef def = FindSuperPowerDef(id);
            if (def != null && def.DurationSec > 0f) return def.DurationSec;
            if (id == "super_invis") return 5.5f;
            if (id == "super_slowmo") return 5.0f;
            if (id == "super_freeze") return 5.0f;
            return 0f;
        }

        private float GetSuperPowerMaxCooldown(string id)
        {
            return CrimsonBalance.CalcSuperPowerCooldown(_state);
        }

        private bool EquipSuperPower(string id, bool showFeedback = true)
        {
            if (_state == null || string.IsNullOrEmpty(id)) return false;
            SuperPowerDef def = FindSuperPowerDef(id);
            if (def == null || !IsSuperPowerOwned(id)) return false;
            if (IsSuperPowerEquipped(id)) return true;

            if (IsAnySuperPowerActive())
            {
                if (showFeedback && Time.unscaledTime >= _superCdToastCooldown)
                {
                    _superCdToastCooldown = Time.unscaledTime + 1.4f;
                    ShowToast(CrimsonLoc.Pick(
                        "Impossible de changer de Super Pouvoir tant qu'un pouvoir est actif !",
                        "Cannot switch Super Power while one is active!",
                        "No puedes cambiar de Super Poder mientras uno este activo!"));
                }
                return false;
            }

            _state.equippedSuperPowerId = id;
            if (showFeedback)
            {
                _audio?.Play("mystery_chime");
                ShowToast(CrimsonLoc.Pick6(
                    $"Super Pouvoir equipe : {def.Name} ([X])",
                    $"Super Power equipped: {T(def.Name)} ([X])",
                    $"Super Poder equipado: {T(def.Name)} ([X])",
                    $"Superkraft ausgerustet: {T(def.Name)} ([X])",
                    $"Super Potere equipaggiato: {T(def.Name)} ([X])",
                    $"Super Poder equipado: {T(def.Name)} ([X])"));
            }
            SaveGame(false);
            return true;
        }

        private void CycleEquippedSuperPower(int delta)
        {
            if (_state == null || _state.upgrades == null || delta == 0) return;

            List<string> owned = new List<string>(3);
            for (int i = 0; i < GameCatalog.SuperPowers.Length; i++)
            {
                string spId = GameCatalog.SuperPowers[i].Id;
                if (_state.upgrades.Contains(spId))
                    owned.Add(spId);
            }
            if (owned.Count == 0) return;
            if (owned.Count == 1)
            {
                if (!IsSuperPowerEquipped(owned[0]))
                    EquipSuperPower(owned[0], false);
                return;
            }

            if (IsAnySuperPowerActive())
            {
                if (Time.unscaledTime >= _superCdToastCooldown)
                {
                    _superCdToastCooldown = Time.unscaledTime + 1.4f;
                    ShowToast(CrimsonLoc.Pick(
                        "Impossible de changer de Super Pouvoir tant qu'un pouvoir est actif !",
                        "Cannot switch Super Power while one is active!",
                        "No puedes cambiar de Super Poder mientras uno este activo!"));
                }
                return;
            }

            string curId = GetEquippedSuperPowerId();
            int curIdx = owned.IndexOf(curId);
            if (curIdx < 0) curIdx = 0;
            int step = delta > 0 ? 1 : -1;
            int nextIdx = (curIdx + step + owned.Count) % owned.Count;
            if (EquipSuperPower(owned[nextIdx], true))
                NotifyContextTipSuperPowerCycled();
        }

        private void BuyPowerEvolution(PowerEvolutionDef def)
        {
            if (_state == null || def == null) return;
            if (IsPowerEvolutionOwned(def.Id)) return;
            if (!CrimsonBalance.IsRankUnlocked(_state, def.RequiredRank)) return;
            if (!IsPowerEvolutionPrereqMet(def)) return;
            if (_state.blood < def.Cost) return;

            _state.blood -= def.Cost;
            _state.upgrades.Add(def.Id);

            if (def.Id == "double_dash")
            {
                _dashCharges = GetMaxDashCharges();
                _dashCooldown = 0f;
                _slotDashReadyFlash = 1f;
            }
            else if (def.Id == "charm_wave_plus")
            {
                _slotPulseReadyFlash = 1f;
            }

            _audio?.Play("buy");
            Color accent = GameCatalog.Hex(def.AccentHex);
            string fxTxt = def.Id == "double_dash"
                ? CrimsonLoc.Pick("DOUBLE DASH DEBLOQUE ! (2 CHARGES)", "DOUBLE DASH UNLOCKED! (2 CHARGES)", "DOBLE DASH DESBLOQUEADO! (2 CARGAS)")
                : CrimsonLoc.Pick("ONDE HYPNOTIQUE+ ! (+50% RAYON)", "HYPNOTIC WAVE+! (+50% RADIUS)", "ONDA HIPNOTICA+! (+50% RADIO)");
            OnRunUpgradePurchased(fxTxt, accent, true);

            ShowToast(CrimsonLoc.Pick6(
                "Evolution acquise : " + def.Name + " !",
                "Evolution acquired: " + T(def.Name) + "!",
                "Evolucion adquirida: " + T(def.Name) + "!",
                "Evolution erhalten: " + T(def.Name) + "!",
                "Evoluzione ottenuta: " + T(def.Name) + "!",
                "Evolucao adquirida: " + T(def.Name) + "!"));
            NotifyTutorialUpgradeBought();
            NotifyMissionEvent(MissionEventType.UpgradeBought, 1.0);
            TelemetryOnPurchase(def.Id, "power_evolution", def.Cost, "blood", 1);
            SaveGame(false);
        }

        private void BuySuperPower(SuperPowerDef def)
        {
            if (_state == null || def == null) return;
            if (IsSuperPowerOwned(def.Id)) return;
            if (!CrimsonBalance.IsRankUnlocked(_state, def.RequiredRank)) return;
            if (_state.blood < def.Cost) return;

            bool hadAnyBefore = HasAnySuperPowerOwned();
            bool hadEquippedBefore = !string.IsNullOrEmpty(GetEquippedSuperPowerId());

            _state.blood -= def.Cost;
            _state.upgrades.Add(def.Id);

            bool autoEquipped = false;
            if (!hadEquippedBefore)
            {
                _state.equippedSuperPowerId = def.Id;
                autoEquipped = true;
            }
            if (!hadAnyBefore)
                _superPowerCooldownLeft = 0f;

            _audio?.Play("buy");
            Color accent = GameCatalog.Hex(def.AccentHex);
            string fxTxt = CrimsonLoc.Pick6(
                $"SUPER POUVOIR [X] : {def.Name.ToUpperInvariant()} !",
                $"SUPER POWER [X]: {T(def.Name).ToUpperInvariant()}!",
                $"SUPER PODER [X]: {T(def.Name).ToUpperInvariant()}!",
                $"SUPERKRAFT [X]: {T(def.Name).ToUpperInvariant()}!",
                $"SUPER POTERE [X]: {T(def.Name).ToUpperInvariant()}!",
                $"SUPER PODER [X]: {T(def.Name).ToUpperInvariant()}!");
            OnRunUpgradePurchased(fxTxt, accent, true);

            if (autoEquipped)
            {
                ShowToast(CrimsonLoc.Pick6(
                    $"Super Pouvoir equipe : {def.Name} ([X] ou Bouton X) !",
                    $"Super Power equipped: {T(def.Name)} ([X] or X Button)!",
                    $"Super Poder equipado: {T(def.Name)} ([X] o Boton X)!",
                    $"Superkraft ausgerustet: {T(def.Name)} ([X] oder X-Taste)!",
                    $"Super Potere equipaggiato: {T(def.Name)} ([X] o Tasto X)!",
                    $"Super Poder equipado: {T(def.Name)} ([X] ou Botao X)!"));
            }
            else
            {
                ShowToast(CrimsonLoc.Pick6(
                    $"Super Pouvoir debloque : {def.Name} ! Equipe-le depuis la Boutique ou Croix Gauche/Droite.",
                    $"Super Power unlocked: {T(def.Name)}! Equip it from the Shop or D-Pad Left/Right.",
                    $"Super Poder desbloqueado: {T(def.Name)}! Equipalo desde la Tienda o Cruceta Izq/Der.",
                    $"Superkraft freigeschaltet: {T(def.Name)}! Im Shop oder mit Steuerkreuz links/rechts ausrusten.",
                    $"Super Potere sbloccato: {T(def.Name)}! Equipaggialo dal Negozio o con Croce Sx/Dx.",
                    $"Super Poder desbloqueado: {T(def.Name)}! Equipe na Loja ou com D-Pad Esq./Dir."));
            }

            int ownedSuperCount = 0;
            for (int i = 0; i < GameCatalog.SuperPowers.Length; i++)
            {
                if (_state.upgrades.Contains(GameCatalog.SuperPowers[i].Id))
                    ownedSuperCount++;
            }
            NotifyContextTipSuperPowerPurchased(ownedSuperCount);
            NotifyTutorialUpgradeBought();
            NotifyMissionEvent(MissionEventType.UpgradeBought, 1.0);
            TelemetryOnPurchase(def.Id, "super_power", def.Cost, "blood", 1);
            SaveGame(false);
        }

        private void TriggerEquippedSuperPower()
        {
            string equippedId = GetEquippedSuperPowerId();
            if (string.IsNullOrEmpty(equippedId)) return;
            TriggerSuperPower(equippedId);
        }

        private void TriggerSuperPower(string id)
        {
            if (!CanTriggerGameplayAction()) return;
            if (id == "super_invis") TriggerSuperInvisibility();
            else if (id == "super_slowmo") TriggerSuperSlowMo();
            else if (id == "super_freeze") TriggerSuperFreeze();
        }

        private static string FormatSuperCooldownShort(float cdLeft)
        {
            int totalSec = Mathf.Max(1, Mathf.CeilToInt(cdLeft));
            if (totalSec >= 60)
                return $"{totalSec / 60}:{totalSec % 60:00}";
            return $"{totalSec}s";
        }

        private void ShowSuperCooldownToast(string nameFr, string nameEn, string nameEs, float cdLeft)
        {
            if (Time.unscaledTime < _superCdToastCooldown) return;
            _superCdToastCooldown = Time.unscaledTime + 1.5f;
            string fmt = FormatSuperCooldownShort(cdLeft);
            ShowToast(CrimsonLoc.Pick6(
                $"{nameFr} en recharge ({fmt})",
                $"{nameEn} on cooldown ({fmt})",
                $"{nameEs} en recarga ({fmt})",
                $"{T(nameFr)} ladt auf ({fmt})",
                $"{T(nameFr)} in ricarica ({fmt})",
                $"{T(nameFr)} em recarga ({fmt})"));
        }

        private void ResetSuperPowersState()
        {
            _superPowerCooldownLeft = 0f;
            _superZoomBlend = 0f;
            _freezeZoomPunch = 0f;
            _superCdToastCooldown = 0f;
            ResetSuperReadyCue();

            ResetSuperInvisState();
            ResetSuperSlowMoState();
            ResetSuperFreezeState();

            HideSuperWorldVeils();
            _audio?.SetSuperPowerAudioState(false, false, false);
        }

        private void UpdateSuperPowers(float dt)
        {
            if (_state == null || _isDead || dt <= 0f) return;

            UpdateSuperInvis(dt);
            UpdateSuperSlowMo(dt);
            UpdateSuperFreeze(dt);

            // Facteur de zoom camera fluide (Temps Ralenti + micro-punch Gel Glacial)
            float udt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.1f);
            float targetZoom = IsSlowMoSuperActive() ? 1f : 0f;
            float zoomRate = IsSlowMoSuperActive() ? 7.5f : 5.5f;
            _superZoomBlend = Mathf.Lerp(_superZoomBlend, targetZoom, 1f - Mathf.Exp(-zoomRate * udt));
            if (Mathf.Abs(_superZoomBlend - targetZoom) < 0.001f)
                _superZoomBlend = targetZoom;
            if (_freezeZoomPunch > 0f)
                _freezeZoomPunch = Mathf.Max(0f, _freezeZoomPunch - udt * 2.8f);

            // Recharge partagee : ne se decompte qu'une fois le Super Pouvoir actif termine
            if (!IsAnySuperPowerActive() && _superPowerCooldownLeft > 0f)
                _superPowerCooldownLeft = Mathf.Max(0f, _superPowerCooldownLeft - dt);

            _audio?.SetSuperPowerAudioState(IsPlayerInvisible(), IsSlowMoSuperActive(), IsFreezeSuperActive());
            UpdateSuperWorldVeils();
        }
    }
}

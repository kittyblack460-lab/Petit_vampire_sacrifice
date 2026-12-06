using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // EVOLUTIONS DE POUVOIRS & SUPER POUVOIRS (INVISIBILITE / TEMPS RALENTI / GEL GLACIAL)
        // =====================================================================
        private float _superPowerCooldownLeft;

        private float _invisTimeLeft;
        private float _invisWispAccum;
        private float _invisAfterimageAccum;

        private float _slowMoTimeLeft;
        private float _slowMoTrailAccum;
        private float _slowMoTickAccum;
        private float _slowMoClockPulse;
        private int _slowMoTrailStep;
        private int _slowMoTickIndex;

        private float _freezeTimeLeft;
        private float _freezeSnowAccum;

        private float _superCdToastCooldown;

        private bool IsInvisWarningPhase()
        {
            return _invisTimeLeft > 0f && _invisTimeLeft <= 1.4f;
        }

        private float GetSuperPowerCameraZoomFactor()
        {
            if (_slowMoTimeLeft > 0f) return 0.94f;
            if (_freezeTimeLeft > 0f) return 0.97f;
            return 1f;
        }

        private bool IsFreezeCrackingPhase()
        {
            return _freezeTimeLeft > 0f && _freezeTimeLeft <= 1.2f;
        }

        private float GetFreezeCrackProgress01()
        {
            return _freezeTimeLeft > 0f ? 1f - Mathf.Clamp01(_freezeTimeLeft / 1.2f) : 0f;
        }

        private bool IsPositionReachedByFreezeWave(Vector2 pos)
        {
            _ = pos;
            return _freezeTimeLeft > 0f;
        }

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

        private bool IsPlayerInvisible()
        {
            return _invisTimeLeft > 0f && !_isDead;
        }

        private bool IsSlowMoSuperActive()
        {
            return _slowMoTimeLeft > 0f && !_isDead;
        }

        private bool IsFreezeSuperActive()
        {
            return _freezeTimeLeft > 0f && !_isDead;
        }

        private bool IsAnySuperPowerActive()
        {
            return IsPlayerInvisible() || IsSlowMoSuperActive() || IsFreezeSuperActive();
        }

        private float GetSuperWorldTimeScale()
        {
            return IsSlowMoSuperActive() ? 0.5f : 1.0f;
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
            if (id == "super_slowmo") return 3.0f;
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
                ShowToast(CrimsonLoc.Pick(
                    $"Super Pouvoir equipe : {def.Name} ([X])",
                    $"Super Power equipped: {T(def.Name)} ([X])",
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
            EquipSuperPower(owned[nextIdx], true);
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

            ShowToast(CrimsonLoc.Pick(
                "Evolution acquise : " + def.Name + " !",
                "Evolution acquired: " + T(def.Name) + "!",
                "Evolucion adquirida: " + T(def.Name) + "!"));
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
            string fxTxt = CrimsonLoc.Pick(
                $"SUPER POUVOIR [X] : {def.Name.ToUpperInvariant()} !",
                $"SUPER POWER [X]: {T(def.Name).ToUpperInvariant()}!",
                $"SUPER PODER [X]: {T(def.Name).ToUpperInvariant()}!");
            OnRunUpgradePurchased(fxTxt, accent, true);

            if (autoEquipped)
            {
                ShowToast(CrimsonLoc.Pick(
                    $"Super Pouvoir equipe : {def.Name} ([X] ou Bouton X) !",
                    $"Super Power equipped: {T(def.Name)} ([X] or X Button)!",
                    $"Super Poder equipado: {T(def.Name)} ([X] o Boton X)!"));
            }
            else
            {
                ShowToast(CrimsonLoc.Pick(
                    $"Super Pouvoir debloque : {def.Name} ! Equipe-le depuis la Boutique ou Croix Gauche/Droite.",
                    $"Super Power unlocked: {T(def.Name)}! Equip it from the Shop or D-Pad Left/Right.",
                    $"Super Poder desbloqueado: {T(def.Name)}! Equipalo desde la Tienda o Cruceta Izq/Der."));
            }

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
            ShowToast(CrimsonLoc.Pick(
                $"{nameFr} en recharge ({fmt})",
                $"{nameEn} on cooldown ({fmt})",
                $"{nameEs} en recarga ({fmt})"));
        }

        private void TriggerSuperInvisibility()
        {
            if (_state == null || _isDead || IsPlayerClimbingOrDropping()) return;
            if (!IsSuperPowerOwned("super_invis")) return;
            if (IsAnySuperPowerActive()) return;
            if (_superPowerCooldownLeft > 0f)
            {
                ShowSuperCooldownToast("Invisibilite", "Invisibility", "Invisibilidad", _superPowerCooldownLeft);
                return;
            }

            _invisTimeLeft = GetSuperPowerMaxDuration("super_invis");
            _superPowerCooldownLeft = GetSuperPowerMaxCooldown("super_invis");
            _invisWispAccum = 0f;
            _invisAfterimageAccum = 0f;

            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e.Kind == EnemyKind.Varehim) continue;
                e.TelegraphTimer = 0f;
                e.LungeActive = 0f;
                if (e.TelegraphSr != null) e.TelegraphSr.enabled = false;
            }
            NotifyVarehimImmuneToSuperPower();

            _audio?.Play("invis_enter");
            _audio?.SetSuperPowerAudioState(true, false);
            Color etherLavender = GameCatalog.Hex("#c4b5fd");
            Color moonPearl = GameCatalog.Hex("#e0e7ff");
            SpawnBurst(_playerPos + Vector2.up * 0.6f, 10, etherLavender);
            SpawnBurst(_playerPos + Vector2.up * 0.5f, 8, moonPearl);
            SpawnParticle(_playerPos + Vector2.up * 0.4f, Vector2.zero, 0.65f, etherLavender, ParticleKind.PerfectDodgeRing, 1.18f);
            for (int w = 0; w < 4; w++)
            {
                float ang = w * Mathf.PI * 0.5f + 0.4f;
                Vector2 from = _playerPos + new Vector2(Mathf.Cos(ang) * 0.55f, 0.35f);
                Vector2 to = from + new Vector2(Mathf.Cos(ang) * 0.65f, 1.65f);
                _fx?.SpawnSoulWisp(from, to, moonPearl);
            }
            SpawnFloatLabel(
                _playerPos + Vector2.up * 1.9f,
                CrimsonLoc.Pick("VOILE ETHERE ! (5.5s)", "ETHEREAL VEIL! (5.5s)", "VELO ETEREO! (5.5s)"),
                moonPearl);
            ShowToast(CrimsonLoc.Pick(
                "Invisibilite activee : les ennemis et projecteurs perdent ta trace (5.5s) !",
                "Invisibility active: enemies & spotlights lose your trail (5.5s)!",
                "Invisibilidad activa: enemigos y focos pierden tu rastro (5.5s)!"));
            RefreshPlayerSprite();
        }

        private void TriggerSuperSlowMo()
        {
            if (_state == null || _isDead || IsPlayerClimbingOrDropping()) return;
            if (!IsSuperPowerOwned("super_slowmo")) return;
            if (IsAnySuperPowerActive()) return;
            if (_superPowerCooldownLeft > 0f)
            {
                ShowSuperCooldownToast("Temps Ralenti", "Slow Time", "Tiempo Lento", _superPowerCooldownLeft);
                return;
            }

            _slowMoTimeLeft = GetSuperPowerMaxDuration("super_slowmo");
            _superPowerCooldownLeft = GetSuperPowerMaxCooldown("super_slowmo");
            _slowMoTrailAccum = 0f;
            _slowMoTickAccum = 0f;
            _slowMoTickIndex = 1;
            _slowMoClockPulse = 1f;

            _audio?.Play("clock_tick");
            _audio?.SetSuperPowerAudioState(false, true);
            TriggerShake(0.14f, 0.16f);
            Color violet = GameCatalog.Hex("#c084fc");
            Color cyan = GameCatalog.Hex("#67e8f9");
            SpawnBurst(_playerPos + Vector2.up * 0.6f, 10, violet);
            SpawnBurst(_playerPos + Vector2.up * 0.5f, 8, cyan);
            SpawnParticle(_playerPos + Vector2.up * 0.4f, Vector2.zero, 0.48f, violet, ParticleKind.PerfectDodgeRing, 1.05f);
            SpawnFloatLabel(
                _playerPos + Vector2.up * 1.9f,
                CrimsonLoc.Pick("TEMPS RALENTI ! (3.0s)", "SLOW TIME! (3.0s)", "TIEMPO LENTO! (3.0s)"),
                violet);
            ShowToast(CrimsonLoc.Pick(
                "Temps Ralenti : le campus tourne a 50% de vitesse (3.0s) !",
                "Slow Time: campus slowed to 50% speed (3.0s)!",
                "Tiempo Lento: el campus corre al 50% de velocidad (3.0s)!"));
            NotifyVarehimImmuneToSuperPower();
        }

        private void TriggerSuperFreeze()
        {
            if (_state == null || _isDead || IsPlayerClimbingOrDropping()) return;
            if (!IsSuperPowerOwned("super_freeze")) return;
            if (IsAnySuperPowerActive()) return;
            if (_superPowerCooldownLeft > 0f)
            {
                ShowSuperCooldownToast("Gel Glacial", "Glacial Freeze", "Hielo Glacial", _superPowerCooldownLeft);
                return;
            }

            _freezeTimeLeft = GetSuperPowerMaxDuration("super_freeze");
            _superPowerCooldownLeft = GetSuperPowerMaxCooldown("super_freeze");
            _freezeSnowAccum = 0f;

            _audio?.Play("ice_freeze");
            TriggerShake(0.20f, 0.22f);

            Color iceBlue = GameCatalog.Hex("#38bdf8");
            Color frostWhite = GameCatalog.Hex("#e0f2fe");

            SpawnParticle(_playerPos + Vector2.up * 0.4f, Vector2.zero, 0.62f, iceBlue, ParticleKind.PerfectDodgeRing, 1.45f);
            SpawnParticle(_playerPos + Vector2.up * 0.4f, Vector2.zero, 0.45f, frostWhite, ParticleKind.PerfectDodgeRing, 1.05f);
            SpawnBurst(_playerPos + Vector2.up * 0.6f, 14, iceBlue);
            SpawnBurst(_playerPos + Vector2.up * 0.5f, 10, frostWhite);

            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e.Kind == EnemyKind.Varehim) continue;
                e.TelegraphTimer = 0f;
                e.LungeActive = 0f;
                if (e.TelegraphSr != null) e.TelegraphSr.enabled = false;
                SpawnBurst(e.Pos + Vector2.up * 0.5f, 8, iceBlue);
                SpawnBurst(e.Pos + Vector2.up * 0.5f, 5, frostWhite);
            }
            NotifyVarehimImmuneToSuperPower();

            if (_bossActive && _bossGo != null)
            {
                _bossTelegraphTimer = 0f;
                _bossLungeTimer = 0f;
                _bossLungeChainLeft = 0;
                _bossSpiralShotsLeft = 0;
                _bossPendingAction = BossPendingAction.None;
                if (_bossTelegraphSr != null) _bossTelegraphSr.enabled = false;
                SpawnBurst(_bossWorldPos + Vector2.up * 0.7f, 12, iceBlue);
                SpawnBurst(_bossWorldPos + Vector2.up * 0.7f, 8, frostWhite);
            }

            SpawnFloatLabel(
                _playerPos + Vector2.up * 2.0f,
                CrimsonLoc.Pick("GEL GLACIAL ! (5s)", "GLACIAL FREEZE! (5s)", "HIELO GLACIAL! (5s)"),
                iceBlue);
            ShowToast(CrimsonLoc.Pick(
                "Gel Glacial : tous les ennemis et projectiles sont figes dans la glace (5s) !",
                "Glacial Freeze: all enemies and projectiles are frozen solid (5s)!",
                "Hielo Glacial: todos los enemigos y proyectiles quedan congelados (5s)!"));
        }

        private void ShatterAllFrozenIceFx()
        {
            _audio?.Play("ice_shatter");
            Color iceBlue = GameCatalog.Hex("#38bdf8");
            Color frostWhite = GameCatalog.Hex("#e0f2fe");

            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e == null || e.Kind == EnemyKind.Varehim) continue;
                if (e.IceBlockSr != null) e.IceBlockSr.enabled = false;
                if (e.Sr != null) e.Sr.color = Color.white;
                SpawnBurst(e.Pos + Vector2.up * 0.5f, 8, iceBlue);
                SpawnBurst(e.Pos + Vector2.up * 0.5f, 5, frostWhite);
            }

            if (_bossActive && _bossGo != null)
            {
                if (_bossIceSr != null) _bossIceSr.enabled = false;
                if (_bossSr != null) _bossSr.color = Color.white;
                SpawnBurst(_bossWorldPos + Vector2.up * 0.7f, 12, iceBlue);
                SpawnBurst(_bossWorldPos + Vector2.up * 0.7f, 8, frostWhite);
            }

            for (int i = 0; i < _projectiles.Count; i++)
            {
                if (_projectiles[i] != null && _projectiles[i].Sr != null)
                    _projectiles[i].Sr.color = Color.white;
            }
        }

        private void ResetSuperPowersState()
        {
            _superPowerCooldownLeft = 0f;

            _invisTimeLeft = 0f;
            _invisWispAccum = 0f;
            _invisAfterimageAccum = 0f;

            _slowMoTimeLeft = 0f;
            _slowMoTrailAccum = 0f;
            _slowMoTickAccum = 0f;
            _slowMoClockPulse = 0f;
            _slowMoTrailStep = 0;
            _slowMoTickIndex = 0;

            _freezeTimeLeft = 0f;
            _freezeSnowAccum = 0f;

            _superCdToastCooldown = 0f;

            for (int i = 0; i < _enemies.Count; i++)
            {
                if (_enemies[i] != null && _enemies[i].IceBlockSr != null)
                    _enemies[i].IceBlockSr.enabled = false;
            }
            if (_bossIceSr != null) _bossIceSr.enabled = false;

            HideSuperWorldVeils();
            _audio?.SetSuperPowerAudioState(false, false);
        }

        private void UpdateSuperPowers(float dt)
        {
            if (_state == null || _isDead || dt <= 0f) return;

            // 1. Invisibilite (effet ethere : brume nacree lavande/argent, lucioles astrales & echos fantomes)
            if (_invisTimeLeft > 0f)
            {
                _invisTimeLeft = Mathf.Max(0f, _invisTimeLeft - dt);
                _hunterHeat = Mathf.Max(0f, _hunterHeat - 28f * dt);
                if (!IsPlayerClimbingOrDropping())
                {
                    _invisWispAccum += dt;
                    if (_invisWispAccum >= 0.075f)
                    {
                        _invisWispAccum = 0f;
                        Vector2 off1 = UnityEngine.Random.insideUnitCircle * 0.62f;
                        Vector2 off2 = UnityEngine.Random.insideUnitCircle * 0.48f;
                        _fx?.SpawnFootstepDust(_playerPos + off1 + Vector2.up * 0.42f, new Color(0.84f, 0.86f, 1.0f, 0.66f));
                        _fx?.SpawnFootstepDust(_playerPos + off2 + Vector2.up * 0.24f, new Color(0.66f, 0.58f, 0.98f, 0.62f));
                        if (UnityEngine.Random.value < 0.45f)
                        {
                            Vector2 wispStart = _playerPos + new Vector2(UnityEngine.Random.Range(-0.55f, 0.55f), 0.20f);
                            Vector2 wispEnd = wispStart + new Vector2(UnityEngine.Random.Range(-0.35f, 0.35f), UnityEngine.Random.Range(1.0f, 1.8f));
                            _fx?.SpawnSoulWisp(wispStart, wispEnd, new Color(0.86f, 0.94f, 1.0f, 0.85f));
                        }
                    }

                    if (_playerSr != null && _playerSr.sprite != null && _playerGo != null)
                    {
                        _invisAfterimageAccum += dt;
                        float ghostInterval = (_playerMoving || _dashTimer > 0f) ? 0.085f : 0.22f;
                        if (_invisAfterimageAccum >= ghostInterval)
                        {
                            _invisAfterimageAccum = 0f;
                            Vector3 drift = new Vector3(UnityEngine.Random.Range(-0.06f, 0.06f), 0.05f, 0f);
                            Color etherGhost = (_playerMoving || _dashTimer > 0f)
                                ? new Color(0.76f, 0.78f, 1.0f, 0.38f)
                                : new Color(0.86f, 0.92f, 1.0f, 0.24f);
                            _fx?.SpawnAfterimage(
                                _playerSr.sprite,
                                _playerGo.transform.position + drift,
                                _playerSr.flipX,
                                etherGhost,
                                0.38f,
                                5590);
                        }
                    }
                }
                if (_invisTimeLeft <= 0f)
                    RefreshPlayerSprite();
            }

            // 2. Temps Ralenti (tic-tac d'horloge + trainee multi-frames cyan/violet + echo chromatique)
            if (_slowMoTimeLeft > 0f)
            {
                _slowMoTimeLeft = Mathf.Max(0f, _slowMoTimeLeft - dt);
                _slowMoClockPulse = Mathf.Max(0f, _slowMoClockPulse - dt * 2.4f);

                _slowMoTickAccum += dt;
                if (_slowMoTickAccum >= 0.52f && _slowMoTimeLeft > 0f)
                {
                    _slowMoTickAccum -= 0.52f;
                    _slowMoTickIndex++;
                    _slowMoClockPulse = 1f;
                    _audio?.Play(_slowMoTickIndex % 2 == 0 ? "clock_tock" : "clock_tick");
                    SpawnParticle(
                        _playerPos + Vector2.up * 0.4f,
                        Vector2.zero,
                        0.42f,
                        new Color(0.75f, 0.52f, 0.99f, 0.58f),
                        ParticleKind.PerfectDodgeRing,
                        0.85f);
                }

                if (_playerSr != null && _playerSr.sprite != null && _playerGo != null && !IsPlayerClimbingOrDropping())
                {
                    if (_playerMoving || _dashTimer > 0f)
                    {
                        _slowMoTrailAccum += dt;
                        if (_slowMoTrailAccum >= 0.030f)
                        {
                            _slowMoTrailAccum = 0f;
                            _slowMoTrailStep++;
                            int trailOrder = 5592;
                            Color mainTint = (_slowMoTrailStep % 2 == 0)
                                ? new Color(0.45f, 0.90f, 1.0f, 0.90f)
                                : new Color(0.68f, 0.44f, 1.0f, 0.84f);
                            _fx?.SpawnAfterimage(
                                _playerSr.sprite,
                                _playerGo.transform.position,
                                _playerSr.flipX,
                                mainTint,
                                0.48f,
                                trailOrder);

                            // Echo chromatique legerement decale pour effet de distorsion temporelle
                            if (_slowMoTrailStep % 2 == 0)
                            {
                                Vector2 perp = new Vector2(-Mathf.Sin(_facingAngle), Mathf.Cos(_facingAngle)) * 0.10f;
                                _fx?.SpawnAfterimage(
                                    _playerSr.sprite,
                                    _playerGo.transform.position + new Vector3(perp.x, perp.y, 0f),
                                    _playerSr.flipX,
                                    new Color(0.32f, 0.84f, 1.0f, 0.50f),
                                    0.22f,
                                    trailOrder - 1);
                            }
                        }
                    }
                }

                if (_slowMoTimeLeft <= 0f)
                    _slowMoClockPulse = 0f;
            }
            else if (_slowMoClockPulse > 0f)
            {
                _slowMoClockPulse = 0f;
            }

            // 3. Gel Glacial (givre ambiant + bris de glace a la fin des 5s)
            if (_freezeTimeLeft > 0f)
            {
                _freezeTimeLeft = Mathf.Max(0f, _freezeTimeLeft - dt);
                _freezeSnowAccum += dt;
                if (_freezeSnowAccum >= 0.07f)
                {
                    _freezeSnowAccum = 0f;
                    Vector2 camCenter = _cam != null
                        ? new Vector2(_cam.transform.position.x, _cam.transform.position.y)
                        : _playerPos;
                    Vector2 snowOff1 = new Vector2(UnityEngine.Random.Range(-7.5f, 7.5f), UnityEngine.Random.Range(-4.5f, 4.5f));
                    Vector2 snowOff2 = UnityEngine.Random.insideUnitCircle * 2.2f;
                    _fx?.SpawnFootstepDust(camCenter + snowOff1, new Color(0.76f, 0.94f, 1.0f, 0.72f));
                    _fx?.SpawnFootstepDust(_playerPos + snowOff2 + Vector2.up * 0.5f, new Color(0.45f, 0.84f, 1.0f, 0.68f));
                }

                if (_freezeTimeLeft <= 0f)
                    ShatterAllFrozenIceFx();
            }

            // Recharge partagee : ne se decompte qu'une fois le Super Pouvoir actif termine
            if (!IsAnySuperPowerActive() && _superPowerCooldownLeft > 0f)
                _superPowerCooldownLeft = Mathf.Max(0f, _superPowerCooldownLeft - dt);

            _audio?.SetSuperPowerAudioState(IsPlayerInvisible(), IsSlowMoSuperActive());
            UpdateSuperWorldVeils();
        }
    }
}

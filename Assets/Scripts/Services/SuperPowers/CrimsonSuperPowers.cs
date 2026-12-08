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
        private bool _invisWhispered;
        private bool _invisWarned;

        private float _slowMoTimeLeft;
        private float _slowMoTrailAccum;
        private float _slowMoTickAccum;
        private float _slowMoClockPulse;
        private int _slowMoTrailStep;
        private int _slowMoTickIndex;

        private float _freezeTimeLeft;
        private float _freezeSnowAccum;
        private Vector2 _freezeWaveOrigin;
        private float _freezeWaveElapsed;
        private int _freezeCrackStage;
        private bool _freezeWindPlayed;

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

        private bool IsInvisWarningPhase()
        {
            return IsPlayerInvisible() && _invisTimeLeft <= 1.0f;
        }

        private bool IsFreezeCrackingPhase()
        {
            return IsFreezeSuperActive() && _freezeTimeLeft <= 1.0f;
        }

        private float GetFreezeCrackProgress01()
        {
            return IsFreezeCrackingPhase() ? Mathf.Clamp01(1f - _freezeTimeLeft) : 0f;
        }

        private bool IsPositionReachedByFreezeWave(Vector2 worldPos)
        {
            if (!IsFreezeSuperActive() || _freezeWaveElapsed >= 0.45f) return true;
            return Vector2.Distance(_freezeWaveOrigin, worldPos) <= _freezeWaveElapsed * 48f + 1.5f;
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
            NotifyContextTipSuperPowerUsed();
            _invisWispAccum = 0f;
            _invisAfterimageAccum = 0f;
            _invisWhispered = false;
            _invisWarned = false;

            if (_playerSr != null && _playerSr.sprite != null && _playerGo != null)
                _fx?.SpawnInvisDecoyFade(_playerSr.sprite, _playerGo.transform.position, _playerSr.flipX);

            int confusionCount = 0;
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e == null || e.Kind == EnemyKind.Varehim) continue;
                e.TelegraphTimer = 0f;
                e.LungeActive = 0f;
                if (e.TelegraphSr != null) e.TelegraphSr.enabled = false;
                if (confusionCount < 6 && Vector2.Distance(_playerPos, e.Pos) <= 14f)
                {
                    _fx?.SpawnConfusionCue(e.Pos + Vector2.up * 1.45f);
                    confusionCount++;
                }
            }
            NotifyVarehimImmuneToSuperPower();

            _audio?.Play("invis_enter");
            _audio?.SetSuperPowerAudioState(true, false, false);
            Color paleOpal = GameCatalog.Hex("#99f6e4");
            Color moonPearl = GameCatalog.Hex("#e2e8f0");
            SpawnBurst(_playerPos + Vector2.up * 0.6f, 10, paleOpal);
            SpawnBurst(_playerPos + Vector2.up * 0.5f, 8, moonPearl);
            SpawnParticle(_playerPos + Vector2.up * 0.4f, Vector2.zero, 0.65f, paleOpal, ParticleKind.PerfectDodgeRing, 1.18f);
            for (int w = 0; w < 4; w++)
            {
                float ang = w * Mathf.PI * 0.5f + 0.4f;
                Vector2 from = _playerPos + new Vector2(Mathf.Cos(ang) * 0.55f, 0.35f);
                Vector2 to = from + new Vector2(Mathf.Cos(ang) * 0.65f, 1.65f);
                _fx?.SpawnSoulWisp(from, to, w % 2 == 0 ? moonPearl : paleOpal);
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
            NotifyContextTipSuperPowerUsed();
            _slowMoTrailAccum = 0f;
            _slowMoTickAccum = 0f;
            _slowMoTickIndex = 1;
            _slowMoClockPulse = 1f;

            _audio?.Play("time_enter");
            _audio?.SetSuperPowerAudioState(false, true, false);
            _fx?.SpawnChronoWave(_playerPos + Vector2.up * 0.4f, true);
            TriggerShake(0.14f, 0.16f);
            Color antiqueGold = GameCatalog.Hex("#fbbf24");
            Color amethyst = GameCatalog.Hex("#c084fc");
            SpawnBurst(_playerPos + Vector2.up * 0.6f, 10, antiqueGold);
            SpawnBurst(_playerPos + Vector2.up * 0.5f, 8, amethyst);
            SpawnParticle(_playerPos + Vector2.up * 0.4f, Vector2.zero, 0.48f, antiqueGold, ParticleKind.PerfectDodgeRing, 1.05f);
            SpawnFloatLabel(
                _playerPos + Vector2.up * 1.9f,
                CrimsonLoc.Pick("TEMPS RALENTI ! (3.0s)", "SLOW TIME! (3.0s)", "TIEMPO LENTO! (3.0s)"),
                antiqueGold);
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
            NotifyContextTipSuperPowerUsed();
            _freezeSnowAccum = 0f;
            _freezeWaveOrigin = _playerPos;
            _freezeWaveElapsed = 0f;
            _freezeCrackStage = 0;
            _freezeWindPlayed = false;
            _freezeZoomPunch = 1f;

            _audio?.Play("ice_freeze");
            _audio?.SetSuperPowerAudioState(false, false, true);
            _fx?.SpawnFrostWave(_playerPos + Vector2.up * 0.4f);
            TriggerShake(0.20f, 0.22f);

            Color iceBlue = GameCatalog.Hex("#38bdf8");
            Color mintWhite = GameCatalog.Hex("#cffafe");

            SpawnParticle(_playerPos + Vector2.up * 0.4f, Vector2.zero, 0.62f, iceBlue, ParticleKind.PerfectDodgeRing, 1.45f);
            SpawnParticle(_playerPos + Vector2.up * 0.4f, Vector2.zero, 0.45f, mintWhite, ParticleKind.PerfectDodgeRing, 1.05f);
            SpawnBurst(_playerPos + Vector2.up * 0.6f, 14, iceBlue);
            SpawnBurst(_playerPos + Vector2.up * 0.5f, 10, mintWhite);

            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e == null || e.Kind == EnemyKind.Varehim) continue;
                e.TelegraphTimer = 0f;
                e.LungeActive = 0f;
                if (e.TelegraphSr != null) e.TelegraphSr.enabled = false;
                SpawnBurst(e.Pos + Vector2.up * 0.5f, 8, iceBlue);
                SpawnBurst(e.Pos + Vector2.up * 0.5f, 5, mintWhite);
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
                SpawnBurst(_bossWorldPos + Vector2.up * 0.7f, 8, mintWhite);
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
            Color mintWhite = GameCatalog.Hex("#cffafe");

            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e == null || e.Kind == EnemyKind.Varehim) continue;
                if (e.IceBlockSr != null) e.IceBlockSr.enabled = false;
                if (e.Sr != null) e.Sr.color = Color.white;
                _fx?.SpawnIceShardsBurst(e.Pos + Vector2.up * 0.5f, 9);
                SpawnBurst(e.Pos + Vector2.up * 0.5f, 4, mintWhite);
            }

            if (_bossActive && _bossGo != null)
            {
                if (_bossIceSr != null) _bossIceSr.enabled = false;
                if (_bossSr != null) _bossSr.color = Color.white;
                _fx?.SpawnIceShardsBurst(_bossWorldPos + Vector2.up * 0.7f, 16);
                SpawnBurst(_bossWorldPos + Vector2.up * 0.7f, 6, mintWhite);
            }

            int projShards = 0;
            for (int i = 0; i < _projectiles.Count; i++)
            {
                ProjectileEntity p = _projectiles[i];
                if (p == null) continue;
                if (p.Sr != null) p.Sr.color = Color.white;
                if (projShards < 10)
                {
                    _fx?.SpawnIceShardsBurst(p.Pos, 4);
                    projShards++;
                }
            }
        }

        private void ResetSuperPowersState()
        {
            _superPowerCooldownLeft = 0f;

            _invisTimeLeft = 0f;
            _invisWispAccum = 0f;
            _invisAfterimageAccum = 0f;
            _invisWhispered = false;
            _invisWarned = false;

            _slowMoTimeLeft = 0f;
            _slowMoTrailAccum = 0f;
            _slowMoTickAccum = 0f;
            _slowMoClockPulse = 0f;
            _slowMoTrailStep = 0;
            _slowMoTickIndex = 0;

            _freezeTimeLeft = 0f;
            _freezeSnowAccum = 0f;
            _freezeWaveOrigin = Vector2.zero;
            _freezeWaveElapsed = 0f;
            _freezeCrackStage = 0;
            _freezeWindPlayed = false;

            _superZoomBlend = 0f;
            _freezeZoomPunch = 0f;

            _superCdToastCooldown = 0f;

            for (int i = 0; i < _enemies.Count; i++)
            {
                if (_enemies[i] != null && _enemies[i].IceBlockSr != null)
                    _enemies[i].IceBlockSr.enabled = false;
            }
            if (_bossIceSr != null) _bossIceSr.enabled = false;

            HideSuperWorldVeils();
            _audio?.SetSuperPowerAudioState(false, false, false);
        }

        private void UpdateSuperPowers(float dt)
        {
            if (_state == null || _isDead || dt <= 0f) return;

            // 1. Invisibilite (Clair de lune & Opale fantome : brume nacree, chuchotements & alerte finale)
            if (_invisTimeLeft > 0f)
            {
                _invisTimeLeft = Mathf.Max(0f, _invisTimeLeft - dt);
                _hunterHeat = Mathf.Max(0f, _hunterHeat - 28f * dt);

                if (!_invisWhispered && _invisTimeLeft > 0f && _invisTimeLeft <= 3.2f)
                {
                    _invisWhispered = true;
                    _audio?.Play("invis_whisper");
                }
                if (!_invisWarned && _invisTimeLeft > 0f && _invisTimeLeft <= 1.0f)
                {
                    _invisWarned = true;
                    _audio?.Play("invis_whisper");
                }

                if (!IsPlayerClimbingOrDropping())
                {
                    _invisWispAccum += dt;
                    if (_invisWispAccum >= 0.075f)
                    {
                        _invisWispAccum = 0f;
                        Vector2 off1 = UnityEngine.Random.insideUnitCircle * 0.62f;
                        Vector2 off2 = UnityEngine.Random.insideUnitCircle * 0.48f;
                        Color moonPearl = GameCatalog.Hex("#e2e8f0");
                        Color paleOpal = GameCatalog.Hex("#99f6e4");
                        _fx?.SpawnInvisMistWisp(_playerPos + off1 + Vector2.up * 0.42f, moonPearl);
                        _fx?.SpawnInvisMistWisp(_playerPos + off2 + Vector2.up * 0.24f, paleOpal);
                        if (UnityEngine.Random.value < 0.45f)
                        {
                            Vector2 wispStart = _playerPos + new Vector2(UnityEngine.Random.Range(-0.55f, 0.55f), 0.20f);
                            Vector2 wispEnd = wispStart + new Vector2(UnityEngine.Random.Range(-0.35f, 0.35f), UnityEngine.Random.Range(1.0f, 1.8f));
                            _fx?.SpawnSoulWisp(wispStart, wispEnd, new Color(paleOpal.r, paleOpal.g, paleOpal.b, 0.85f));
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
                                ? new Color(0.60f, 0.96f, 0.89f, 0.36f)
                                : new Color(0.89f, 0.91f, 0.94f, 0.24f);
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
                {
                    Color opalExit = GameCatalog.Hex("#99f6e4");
                    _audio?.Play("invis_exit");
                    SpawnParticle(_playerPos + Vector2.up * 0.4f, Vector2.zero, 0.42f, opalExit, ParticleKind.PerfectDodgeRing, 0.95f);
                    SpawnBurst(_playerPos + Vector2.up * 0.5f, 8, opalExit);
                    RefreshPlayerSprite();
                }
            }

            // 2. Temps Ralenti (Or Antique & Amethyste sombre : tic-tac accelere sur la fin + trainee doree/amethyste)
            if (_slowMoTimeLeft > 0f)
            {
                _slowMoTimeLeft = Mathf.Max(0f, _slowMoTimeLeft - dt);
                _slowMoClockPulse = Mathf.Max(0f, _slowMoClockPulse - dt * 2.4f);

                _slowMoTickAccum += dt;
                float tickInterval = _slowMoTimeLeft <= 0.65f ? 0.26f : 0.52f;
                if (_slowMoTickAccum >= tickInterval && _slowMoTimeLeft > 0f)
                {
                    _slowMoTickAccum = Mathf.Clamp(_slowMoTickAccum - tickInterval, 0f, tickInterval * 0.5f);
                    _slowMoTickIndex++;
                    _slowMoClockPulse = 1f;
                    _audio?.Play(_slowMoTickIndex % 2 == 0 ? "clock_tock" : "clock_tick");
                    Color tickRingCol = (_slowMoTickIndex % 2 == 0)
                        ? new Color(0.984f, 0.749f, 0.141f, 0.58f)
                        : new Color(0.753f, 0.518f, 0.988f, 0.58f);
                    SpawnParticle(
                        _playerPos + Vector2.up * 0.4f,
                        Vector2.zero,
                        0.42f,
                        tickRingCol,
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
                                ? new Color(0.984f, 0.749f, 0.141f, 0.88f)
                                : new Color(0.753f, 0.518f, 0.988f, 0.84f);
                            _fx?.SpawnAfterimage(
                                _playerSr.sprite,
                                _playerGo.transform.position,
                                _playerSr.flipX,
                                mainTint,
                                0.48f,
                                trailOrder);

                            if (_slowMoTrailStep % 2 == 0)
                            {
                                Vector2 perp = new Vector2(-Mathf.Sin(_facingAngle), Mathf.Cos(_facingAngle)) * 0.10f;
                                Color echoTint = (_slowMoTrailStep % 4 == 0)
                                    ? new Color(0.992f, 0.902f, 0.541f, 0.48f)
                                    : new Color(0.576f, 0.200f, 0.918f, 0.48f);
                                _fx?.SpawnAfterimage(
                                    _playerSr.sprite,
                                    _playerGo.transform.position + new Vector3(perp.x, perp.y, 0f),
                                    _playerSr.flipX,
                                    echoTint,
                                    0.22f,
                                    trailOrder - 1);
                            }
                        }
                    }
                }

                if (_slowMoTimeLeft <= 0f)
                {
                    _slowMoClockPulse = 0f;
                    _audio?.Play("time_exit");
                    _fx?.SpawnChronoWave(_playerPos + Vector2.up * 0.4f, false);
                }
            }
            else if (_slowMoClockPulse > 0f)
            {
                _slowMoClockPulse = 0f;
            }

            // 3. Gel Glacial (Givre Gothique : onde de givre, flocons cristallins, craquements & eclats)
            if (_freezeTimeLeft > 0f)
            {
                _freezeTimeLeft = Mathf.Max(0f, _freezeTimeLeft - dt);
                _freezeWaveElapsed += dt;

                if (!_freezeWindPlayed && _freezeTimeLeft > 0f && _freezeTimeLeft <= 3.6f)
                {
                    _freezeWindPlayed = true;
                    _audio?.Play("ice_wind_gust");
                }

                if (_freezeTimeLeft > 0f && IsFreezeCrackingPhase())
                {
                    if (_freezeCrackStage < 1 && _freezeTimeLeft <= 0.95f)
                    {
                        _freezeCrackStage = 1;
                        _audio?.Play("ice_crack");
                    }
                    else if (_freezeCrackStage < 2 && _freezeTimeLeft <= 0.55f)
                    {
                        _freezeCrackStage = 2;
                        _audio?.Play("ice_crack");
                    }
                    else if (_freezeCrackStage < 3 && _freezeTimeLeft <= 0.22f)
                    {
                        _freezeCrackStage = 3;
                        _audio?.Play("ice_crack");
                    }
                }

                _freezeSnowAccum += dt;
                if (_freezeSnowAccum >= 0.07f)
                {
                    _freezeSnowAccum = 0f;
                    Vector2 camCenter = _cam != null
                        ? new Vector2(_cam.transform.position.x, _cam.transform.position.y)
                        : _playerPos;
                    Vector2 snowOff1 = new Vector2(UnityEngine.Random.Range(-7.5f, 7.5f), UnityEngine.Random.Range(-4.5f, 4.5f));
                    Vector2 snowOff2 = UnityEngine.Random.insideUnitCircle * 2.2f;
                    _fx?.SpawnFrostCrystalFlake(camCenter + snowOff1, false);
                    _fx?.SpawnFrostCrystalFlake(_playerPos + snowOff2 + Vector2.up * 0.5f, true);
                }

                if (_freezeTimeLeft <= 0f)
                    ShatterAllFrozenIceFx();
            }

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

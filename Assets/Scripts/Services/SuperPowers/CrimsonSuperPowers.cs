using System;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // EVOLUTIONS DE POUVOIRS & SUPER POUVOIRS (INVISIBILITE / SLOW-MO / FORME SANGLANTE)
        // =====================================================================
        private float _invisTimeLeft;
        private float _invisCooldownLeft;
        private float _invisWispAccum;
        private float _invisAfterimageAccum;

        private float _slowMoTimeLeft;
        private float _slowMoCooldownLeft;
        private float _slowMoTrailAccum;
        private int _slowMoTrailStep;

        private float _bloodFormTimeLeft;
        private float _bloodFormCooldownLeft;
        private float _bloodFormAfterimageAccum;
        private float _bloodFormKillSfxCooldown;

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

        private bool IsPlayerInvisible()
        {
            return _invisTimeLeft > 0f && !_isDead;
        }

        private bool IsSlowMoSuperActive()
        {
            return _slowMoTimeLeft > 0f && !_isDead;
        }

        private bool IsBloodFormActive()
        {
            return _bloodFormTimeLeft > 0f && !_isDead;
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
            if (id == "super_bloodform") return _bloodFormTimeLeft;
            return 0f;
        }

        private float GetSuperPowerCooldownLeft(string id)
        {
            if (id == "super_invis") return _invisCooldownLeft;
            if (id == "super_slowmo") return _slowMoCooldownLeft;
            if (id == "super_bloodform") return _bloodFormCooldownLeft;
            return 0f;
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
            if (id == "super_bloodform") return 7.0f;
            return 0f;
        }

        private float GetSuperPowerMaxCooldown(string id)
        {
            SuperPowerDef def = FindSuperPowerDef(id);
            if (def != null && def.CooldownSec > 0f) return def.CooldownSec;
            if (id == "super_invis") return 65.0f;
            if (id == "super_slowmo") return 50.0f;
            if (id == "super_bloodform") return 70.0f;
            return 0f;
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

            _state.blood -= def.Cost;
            _state.upgrades.Add(def.Id);

            if (def.Id == "super_invis") _invisCooldownLeft = 0f;
            else if (def.Id == "super_slowmo") _slowMoCooldownLeft = 0f;
            else if (def.Id == "super_bloodform") _bloodFormCooldownLeft = 0f;

            _audio?.Play("buy");
            Color accent = GameCatalog.Hex(def.AccentHex);
            string keyHint = def.Id == "super_invis" ? "[1]"
                : (def.Id == "super_slowmo" ? "[2]" : "[3]");
            string fxTxt = CrimsonLoc.Pick(
                $"SUPER POUVOIR {keyHint} : {def.Name.ToUpperInvariant()} !",
                $"SUPER POWER {keyHint}: {T(def.Name).ToUpperInvariant()}!",
                $"SUPER PODER {keyHint}: {T(def.Name).ToUpperInvariant()}!");
            OnRunUpgradePurchased(fxTxt, accent, true);

            ShowToast(CrimsonLoc.Pick(
                $"Super Pouvoir debloque : {def.Name} ({keyHint} ou Croix directionnelle) !",
                $"Super Power unlocked: {T(def.Name)} ({keyHint} or D-Pad)!",
                $"Super Poder desbloqueado: {T(def.Name)} ({keyHint} o Cruceta)!"));
            NotifyTutorialUpgradeBought();
            NotifyMissionEvent(MissionEventType.UpgradeBought, 1.0);
            TelemetryOnPurchase(def.Id, "super_power", def.Cost, "blood", 1);
            SaveGame(false);
        }

        private void TriggerSuperPower(string id)
        {
            if (id == "super_invis") TriggerSuperInvisibility();
            else if (id == "super_slowmo") TriggerSuperSlowMo();
            else if (id == "super_bloodform") TriggerSuperBloodForm();
        }

        private void ShowSuperCooldownToast(string nameFr, string nameEn, string nameEs, float cdLeft)
        {
            if (Time.unscaledTime < _superCdToastCooldown) return;
            _superCdToastCooldown = Time.unscaledTime + 1.5f;
            int sec = Mathf.CeilToInt(cdLeft);
            ShowToast(CrimsonLoc.Pick(
                $"{nameFr} en recharge ({sec}s)",
                $"{nameEn} on cooldown ({sec}s)",
                $"{nameEs} en recarga ({sec}s)"));
        }

        private void TriggerSuperInvisibility()
        {
            if (_state == null || _isDead || IsPlayerClimbingOrDropping()) return;
            if (!IsSuperPowerOwned("super_invis")) return;
            if (_invisTimeLeft > 0f) return;
            if (_invisCooldownLeft > 0f)
            {
                ShowSuperCooldownToast("Invisibilite", "Invisibility", "Invisibilidad", _invisCooldownLeft);
                return;
            }

            _invisTimeLeft = GetSuperPowerMaxDuration("super_invis");
            _invisCooldownLeft = GetSuperPowerMaxCooldown("super_invis");
            _invisWispAccum = 0f;
            _invisAfterimageAccum = 0f;

            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                e.TelegraphTimer = 0f;
                e.LungeActive = 0f;
                if (e.TelegraphSr != null) e.TelegraphSr.enabled = false;
            }

            _audio?.Play("bat_dash");
            Color cyan = GameCatalog.Hex("#67e8f9");
            Color indigo = GameCatalog.Hex("#6366f1");
            SpawnBurst(_playerPos + Vector2.up * 0.6f, 10, cyan);
            SpawnBurst(_playerPos + Vector2.up * 0.5f, 6, indigo);
            SpawnParticle(_playerPos + Vector2.up * 0.4f, Vector2.zero, 0.55f, cyan, ParticleKind.PerfectDodgeRing, 1.05f);
            SpawnFloatLabel(
                _playerPos + Vector2.up * 1.9f,
                CrimsonLoc.Pick("INVISIBILITE ! (5.5s)", "INVISIBILITY! (5.5s)", "INVISIBILIDAD! (5.5s)"),
                cyan);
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
            if (_slowMoTimeLeft > 0f) return;
            if (_slowMoCooldownLeft > 0f)
            {
                ShowSuperCooldownToast("Temps Ralenti", "Slow Time", "Tiempo Lento", _slowMoCooldownLeft);
                return;
            }

            _slowMoTimeLeft = GetSuperPowerMaxDuration("super_slowmo");
            _slowMoCooldownLeft = GetSuperPowerMaxCooldown("super_slowmo");
            _slowMoTrailAccum = 0f;

            _audio?.Play("pulse");
            TriggerShake(0.14f, 0.16f);
            Color violet = GameCatalog.Hex("#a855f7");
            Color cyan = GameCatalog.Hex("#67e8f9");
            SpawnBurst(_playerPos + Vector2.up * 0.6f, 10, violet);
            SpawnBurst(_playerPos + Vector2.up * 0.5f, 8, cyan);
            SpawnFloatLabel(
                _playerPos + Vector2.up * 1.9f,
                CrimsonLoc.Pick("TEMPS RALENTI ! (3.0s)", "SLOW TIME! (3.0s)", "TIEMPO LENTO! (3.0s)"),
                violet);
            ShowToast(CrimsonLoc.Pick(
                "Temps Ralenti : le campus tourne a 50% de vitesse (3.0s) !",
                "Slow Time: campus slowed to 50% speed (3.0s)!",
                "Tiempo Lento: el campus corre al 50% de velocidad (3.0s)!"));
        }

        private void TriggerSuperBloodForm()
        {
            if (_state == null || _isDead || IsPlayerClimbingOrDropping()) return;
            if (!IsSuperPowerOwned("super_bloodform")) return;
            if (_bloodFormTimeLeft > 0f) return;
            if (_bloodFormCooldownLeft > 0f)
            {
                ShowSuperCooldownToast("Forme Sanglante", "Blood Form", "Forma Sangrienta", _bloodFormCooldownLeft);
                return;
            }

            _bloodFormTimeLeft = GetSuperPowerMaxDuration("super_bloodform");
            _bloodFormCooldownLeft = GetSuperPowerMaxCooldown("super_bloodform");
            _bloodFormAfterimageAccum = 0f;
            _bloodFormKillSfxCooldown = 0f;

            _audio?.Play("moon");
            TriggerShake(0.24f, 0.28f);
            _crimsonFlashAlpha = Mathf.Max(_crimsonFlashAlpha, 0.36f);
            Color crimson = GameCatalog.Hex("#ff2a55");
            SpawnBurst(_playerPos + Vector2.up * 0.7f, 14, crimson);
            SpawnParticle(_playerPos + Vector2.up * 0.6f, Vector2.zero, 0.60f, Color.white, ParticleKind.FangBite, 1.30f);
            SpawnParticle(_playerPos + Vector2.up * 0.4f, Vector2.zero, 0.55f, crimson, ParticleKind.PerfectDodgeRing, 1.20f);
            SpawnFloatLabel(
                _playerPos + Vector2.up * 2.0f,
                CrimsonLoc.Pick("FORME SANGLANTE ! (7s)", "BLOOD FORM! (7s)", "FORMA SANGRIENTA! (7s)"),
                crimson);
            ShowToast(CrimsonLoc.Pick(
                "Forme Sanglante : +20% vitesse & aura mortelle instantanee (7s) !",
                "Blood Form: +20% speed & instant kill aura on contact (7s)!",
                "Forma Sangrienta: +20% velocidad y aura letal al contacto (7s)!"));
            RefreshPlayerSprite();
        }

        private void ResetSuperPowersState()
        {
            _invisTimeLeft = 0f;
            _invisCooldownLeft = 0f;
            _invisWispAccum = 0f;
            _invisAfterimageAccum = 0f;

            _slowMoTimeLeft = 0f;
            _slowMoCooldownLeft = 0f;
            _slowMoTrailAccum = 0f;
            _slowMoTrailStep = 0;

            _bloodFormTimeLeft = 0f;
            _bloodFormCooldownLeft = 0f;
            _bloodFormAfterimageAccum = 0f;
            _bloodFormKillSfxCooldown = 0f;

            _superCdToastCooldown = 0f;
            HideSuperWorldVeils();
        }

        private void UpdateSuperPowers(float dt)
        {
            if (_state == null || _isDead || dt <= 0f) return;

            // 1. Invisibilite (brume spectrale ombre/cyan + silhouettes fantomes furtives)
            if (_invisTimeLeft > 0f)
            {
                _invisTimeLeft = Mathf.Max(0f, _invisTimeLeft - dt);
                _hunterHeat = Mathf.Max(0f, _hunterHeat - 28f * dt);
                if (!IsPlayerClimbingOrDropping())
                {
                    _invisWispAccum += dt;
                    if (_invisWispAccum >= 0.09f)
                    {
                        _invisWispAccum = 0f;
                        Vector2 off1 = UnityEngine.Random.insideUnitCircle * 0.52f;
                        Vector2 off2 = UnityEngine.Random.insideUnitCircle * 0.45f;
                        _fx?.SpawnFootstepDust(_playerPos + off1 + Vector2.up * 0.38f, new Color(0.28f, 0.86f, 1.0f, 0.78f));
                        _fx?.SpawnFootstepDust(_playerPos + off2 + Vector2.up * 0.25f, new Color(0.18f, 0.24f, 0.62f, 0.78f));
                    }

                    if ((_playerMoving || _dashTimer > 0f) && _playerSr != null && _playerSr.sprite != null && _playerGo != null)
                    {
                        _invisAfterimageAccum += dt;
                        if (_invisAfterimageAccum >= 0.11f)
                        {
                            _invisAfterimageAccum = 0f;
                            _fx?.SpawnAfterimage(
                                _playerSr.sprite,
                                _playerGo.transform.position,
                                _playerSr.flipX,
                                new Color(0.35f, 0.78f, 1.0f, 0.42f),
                                0.26f,
                                5590);
                        }
                    }
                }
                if (_invisTimeLeft <= 0f)
                    RefreshPlayerSprite();
            }
            else if (_invisCooldownLeft > 0f)
            {
                _invisCooldownLeft = Mathf.Max(0f, _invisCooldownLeft - dt);
            }

            // 2. Temps Ralenti (trainee multi-frames cyan/violet nette + echo chromatique)
            if (_slowMoTimeLeft > 0f)
            {
                _slowMoTimeLeft = Mathf.Max(0f, _slowMoTimeLeft - dt);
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
            }
            else if (_slowMoCooldownLeft > 0f)
            {
                _slowMoCooldownLeft = Mathf.Max(0f, _slowMoCooldownLeft - dt);
            }

            // 3. Forme Sanglante (aura mortelle instantanee & trainee cramoisie)
            if (_bloodFormKillSfxCooldown > 0f)
                _bloodFormKillSfxCooldown = Mathf.Max(0f, _bloodFormKillSfxCooldown - dt);

            if (_bloodFormTimeLeft > 0f)
            {
                _bloodFormTimeLeft = Mathf.Max(0f, _bloodFormTimeLeft - dt);

                if (_playerMoving && _dashTimer <= 0f && _playerSr != null && _playerSr.sprite != null && _playerGo != null && !IsPlayerClimbingOrDropping())
                {
                    _bloodFormAfterimageAccum += dt;
                    if (_bloodFormAfterimageAccum >= 0.065f)
                    {
                        _bloodFormAfterimageAccum = 0f;
                        _fx?.SpawnAfterimage(
                            _playerSr.sprite,
                            _playerGo.transform.position,
                            _playerSr.flipX,
                            new Color(0.98f, 0.12f, 0.28f, 0.78f),
                            0.32f,
                            5592);
                    }
                }

                if (!IsPlayerInTree() && !IsPlayerClimbingOrDropping())
                    UpdateBloodFormKillAura();

                if (_bloodFormTimeLeft <= 0f)
                    RefreshPlayerSprite();
            }
            else if (_bloodFormCooldownLeft > 0f)
            {
                _bloodFormCooldownLeft = Mathf.Max(0f, _bloodFormCooldownLeft - dt);
            }

            UpdateSuperWorldVeils();
        }

        private void UpdateBloodFormKillAura()
        {
            float killRadius = GetCharmAuraRadius() * 1.15f;
            float killRadiusSq = killRadius * killRadius;
            double bloodMult = GetBloodMultiplier();
            Color crimson = GameCatalog.Hex("#e11d48");
            Color neonCrimson = GameCatalog.Hex("#ff2a55");
            string bloodWord = T("Sang").ToUpperInvariant();

            for (int i = _roamingGirls.Count - 1; i >= 0; i--)
            {
                GirlEntity g = _roamingGirls[i];
                if ((g.Pos - _playerPos).sqrMagnitude > killRadiusSq) continue;

                Vector2 gPos = g.Pos;
                GirlArchetype gType = g.Type;
                if (g.Go != null) Destroy(g.Go);
                _roamingGirls.RemoveAt(i);

                double gain = Math.Round((gType != null ? gType.SacrificeBlood : 10.0) * bloodMult * 1.35);
                _state.blood += gain;
                _state.runBlood += gain;
                _state.lifetimeBlood += gain;
                if (_state.runBlood > _state.bestRunBlood)
                    _state.bestRunBlood = _state.runBlood;

                if (gType != null && gType.Index >= 0 && gType.Index < _state.sacrificedCounts.Length)
                    _state.sacrificedCounts[gType.Index]++;
                _state.lifetimeSacrificed++;

                if (_state.moonTimeLeft <= 0f)
                {
                    float charge = CrimsonBalance.CalcMoonChargePerSacrifice(_state) * 0.75f;
                    _state.moonCharge = Mathf.Min(100f, _state.moonCharge + charge);
                    if (_state.moonCharge >= 100f)
                    {
                        _state.moonCharge = 100f;
                        _state.moonTimeLeft = 18f;
                        _state.lifetimeBloodMoons++;
                        TelemetryOnBloodMoonStarted();
                        _audio?.Play("moon");
                        ShowToast(CrimsonLoc.Pick(
                            "LUNE DE SANG (FRENESIE) ! x2 Sang & Vitesse, mais les Loups s'enragent (18s) !",
                            "BLOOD MOON FRENZY! x2 Blood & Speed, but Werewolves go berserk (18s)!",
                            "LUNA DE SANGRE (FRENESI)! x2 Sangre y Velocidad, pero los Lobos se enfurecen (18s)!"));
                        NotifyMissionEvent(MissionEventType.BloodMoonStarted, 1.0);
                    }
                }

                NotifyMissionEvent(MissionEventType.SacrificeDone, 1.0);

                SpawnBurst(gPos + Vector2.up * 0.6f, 10, crimson);
                SpawnParticle(gPos + Vector2.up * 0.7f, new Vector2(0f, -1.2f), 0.55f, Color.white, ParticleKind.FangBite, 1.15f);
                for (int b = 0; b < 3; b++)
                {
                    Vector2 orbVel = UnityEngine.Random.insideUnitCircle * 2.4f + Vector2.up * 0.8f;
                    SpawnParticle(
                        gPos + Vector2.up * 0.5f,
                        orbVel,
                        UnityEngine.Random.Range(0.45f, 0.72f),
                        crimson,
                        ParticleKind.BloodOrb,
                        UnityEngine.Random.Range(0.75f, 1.05f));
                }
                _fx?.SpawnSoulWisp(gPos, _playerPos + Vector2.up * 0.6f, neonCrimson);
                SpawnFloatLabel(gPos + Vector2.up * 1.4f, "+" + GameCatalog.FormatNumber(gain) + " " + bloodWord, neonCrimson);

                if (_bloodFormKillSfxCooldown <= 0f)
                {
                    _bloodFormKillSfxCooldown = 0.14f;
                    _audio?.Play("sacrifice_boom");
                    TriggerShake(0.08f, 0.10f);
                }
            }
        }
    }
}

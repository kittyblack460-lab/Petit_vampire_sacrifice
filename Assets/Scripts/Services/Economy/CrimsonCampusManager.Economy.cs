using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // FORMULES DE PROGRESSION, BOUTIQUE & PRESTIGE (BRANCHEES SUR CrimsonBalance)
        // =====================================================================
        private int GetTotalGirls()
        {
            int s = 0;
            for (int i = 0; i < _state.girlCounts.Length; i++) s += _state.girlCounts[i];
            return s;
        }

        private int GetAllure() => CrimsonBalance.CalcAllure(_state);

        private double GetBloodMultiplier() => CrimsonBalance.CalcBloodMultiplier(_state);

        private double GetCrowdComboMult() => CrimsonBalance.CalcCrowdComboMult(_state, GetTotalGirls());

        private bool IsPlayerAtAltar()
        {
            return Vector2.Distance(_playerPos, WorldConfig.AltarPos) <= WorldConfig.AltarSanctuaryRadius;
        }

        private bool IsAltarSanctuaryActive()
        {
            return WorldConfig.AltarSanctuaryEnabled && !_bossActive;
        }

        private bool IsPlayerInAltarSanctuary()
        {
            return IsAltarSanctuaryActive() && IsPlayerAtAltar();
        }

        private bool CanSacrificeAt(bool atAltar)
        {
            return atAltar || WorldConfig.SacrificeOutsideAltarEnabled;
        }

        private double GetCrowdSacrificeValue(bool atAltar)
        {
            double baseVal = 0;
            for (int i = 0; i < GameCatalog.GirlTypes.Length; i++)
                baseVal += _state.girlCounts[i] * GameCatalog.GirlTypes[i].SacrificeBlood;
            if (baseVal <= 0) return 0;

            CountActivePredators(out int activeHunters, out int activeWolves, out _, out _);
            int threatTier = CrimsonBalance.CalcEffectiveThreatTier(_state, GetTotalGirls());
            double riskMult = CrimsonBalance.CalcRiskBloodMultiplier(_state, activeHunters, activeWolves, threatTier);
            return Math.Round(baseVal * GetBloodMultiplier() * GetCrowdComboMult() * riskMult * GetMysteryBloodBuffMult() * (atAltar ? 1.5 : 1.0));
        }

        private float GetCharmAuraRadius() => CrimsonBalance.CalcCharmAuraRadius(_state);

        private float GetCharmSpeedMult()
        {
            float m = CrimsonBalance.CalcCharmSpeedMult(_state, GetTotalGirls());
            if (_inSolarBeam) m *= 0.35f;
            if (_inHolyWater) m *= 0.25f;
            m *= GetTreeWeaknessCharmMult();
            return m;
        }

        private float GetPlayerSpeed()
        {
            float spd = CrimsonBalance.CalcPlayerSpeed(_state);
            if (_inHolyWater && _dashTimer <= 0f) spd *= 0.68f;
            spd *= GetTreeWeaknessSpeedMult();
            return spd;
        }

        private int GetMaxRoamingGirls() => CrimsonBalance.CalcMaxRoamingGirls(_state);

        private int GetRepLevel(string id)
        {
            if (id == "rep_glamour") return _state.repGlamour;
            if (id == "rep_boots") return _state.repBoots;
            if (id == "rep_party") return _state.repParty;
            if (id == "rep_ritual") return _state.repRitual;
            if (id == "rep_ward") return _state.repWard;
            if (id == "rep_tithe") return _state.repTithe;
            return 0;
        }

        private double GetRepCost(RepeatableUpgrade rep)
        {
            return Math.Floor(rep.BaseCost * Math.Pow(rep.CostMult, GetRepLevel(rep.Id)));
        }

        private string GetRepeatablePurchaseFeedback(string id, out Color col)
        {
            switch (id)
            {
                case "rep_glamour":
                    col = GameCatalog.Hex("#ff6b8b");
                    return CrimsonLoc.Pick("+10% SANG  +2 CHARME", "+10% BLOOD  +2 CHARM", "+10% SANGRE  +2 ENCANTO");
                case "rep_boots":
                    col = GameCatalog.Hex("#5eead4");
                    return CrimsonLoc.Pick("+15% VITESSE  +AURA", "+15% SPEED  +AURA", "+15% VELOCIDAD  +AURA");
                case "rep_party":
                    col = GameCatalog.Hex("#fb7185");
                    return CrimsonLoc.Pick("+4 ETUDIANTES  SPAWN+", "+4 STUDENTS  SPAWN+", "+4 ESTUDIANTES  SPAWN+");
                case "rep_ritual":
                    col = GameCatalog.Hex("#fbbf24");
                    return CrimsonLoc.Pick("+12% COMBO SANG !", "+12% BLOOD COMBO!", "+12% COMBO SANGRE!");
                case "rep_ward":
                    col = GameCatalog.Hex("#93c5fd");
                    return CrimsonLoc.Pick("SEUIL +1  DASH -8% CD", "SAFE +1  DASH -8% CD", "SEGURO +1  DASH -8% CD");
                case "rep_tithe":
                    col = GameCatalog.Hex("#ff9a76");
                    return CrimsonLoc.Pick("+2.5% SANG/S PASSIF", "+2.5% PASSIVE BLOOD/S", "+2.5% SANGRE/S PASIVA");
                default:
                    col = GameCatalog.Hex("#fde047");
                    return "+1";
            }
        }

        private void OnRunUpgradePurchased(string floatEffectText, Color floatColor, bool spawnBurstFx = true)
        {
            if (spawnBurstFx)
            {
                SpawnBurst(_playerPos + Vector2.up * 0.8f, 8, floatColor);
                _fx?.SpawnUpgradeBurst(_playerPos + Vector2.up * 0.5f);
            }
            if (!string.IsNullOrEmpty(floatEffectText))
                SpawnFloatLabel(_playerPos + Vector2.up * 1.65f, floatEffectText, floatColor);

            NotifyRankProgressChanged();
        }

        private void BuySexyUpgrade(SexyUpgrade u)
        {
            if (_state.upgrades.Contains(u.Id) || _state.blood < u.Cost) return;
            _state.blood -= u.Cost;
            _state.upgrades.Add(u.Id);
            _audio.Play("buy");
            int pct = Mathf.RoundToInt((float)((u.BloodMult - 1.0) * 100.0));
            string fxTxt = CrimsonLoc.Pick($"+{pct}% SANG  +{u.Allure} CHARME", $"+{pct}% BLOOD  +{u.Allure} CHARM", $"+{pct}% SANGRE  +{u.Allure} ENCANTO");
            OnRunUpgradePurchased(fxTxt, GameCatalog.Hex("#fde047"), true);
            ShowToast(CrimsonLoc.Pick(
                "Look acquis : " + u.Name + " (+" + pct + "% Sang, +" + u.Allure + " Charme)",
                "Look acquired: " + T(u.Name) + " (+" + pct + "% Blood, +" + u.Allure + " Charm)",
                "Estilo adquirido: " + T(u.Name) + " (+" + pct + "% Sangre, +" + u.Allure + " Encanto)"));
            RefreshPlayerSprite();
            NotifyTutorialUpgradeBought();
            NotifyMissionEvent(MissionEventType.UpgradeBought, 1.0);
            TelemetryOnPurchase(u.Id, "look", u.Cost, "blood", 1);
            SaveGame(false);
        }

        private void BuyRepeatable(RepeatableUpgrade rep)
        {
            int lvl = GetRepLevel(rep.Id);
            if (lvl >= rep.MaxLevel) return;
            double cost = GetRepCost(rep);
            if (_state.blood < cost) return;

            _state.blood -= cost;
            if (rep.Id == "rep_glamour") _state.repGlamour++;
            else if (rep.Id == "rep_boots") _state.repBoots++;
            else if (rep.Id == "rep_party") _state.repParty++;
            else if (rep.Id == "rep_ritual") _state.repRitual++;
            else if (rep.Id == "rep_ward") _state.repWard++;
            else if (rep.Id == "rep_tithe") _state.repTithe++;

            _audio.Play("buy");
            string fxTxt = GetRepeatablePurchaseFeedback(rep.Id, out Color fxCol);
            OnRunUpgradePurchased(fxTxt, fxCol, true);
            ShowToast($"{T(rep.Name)} {CrimsonLoc.Pick("Niv.", "Lv.", "Nv.")}{lvl + 1}  ({fxTxt})");
            NotifyTutorialUpgradeBought();
            NotifyMissionEvent(MissionEventType.UpgradeBought, 1.0);
            TelemetryOnPurchase(rep.Id, "repeatable", cost, "blood", lvl + 1);
            SaveGame(false);
        }

        private void BuyMetaUpgrade(MetaUpgradeDef def)
        {
            if (def == null) return;
            int lvl = CrimsonBalance.GetMetaLevel(_state, def.Id);
            if (lvl >= def.MaxLevel) return;
            int cost = CrimsonBalance.GetMetaUpgradeCost(def, lvl);
            if (_state.roses < cost) return;

            _state.roses -= cost;
            CrimsonBalance.SetMetaLevel(_state, def.Id, lvl + 1);

            _audio.Play("meta_buy");
            SpawnBurst(_playerPos + Vector2.up * 0.8f, 10, GameCatalog.Hex("#f2cc72"));
            _fx?.SpawnUpgradeBurst(_playerPos + Vector2.up * 0.5f);
            ShowToast($"{T(def.Name)} {CrimsonLoc.Pick("Niv.", "Lv.", "Nv.")}{lvl + 1}/{def.MaxLevel}");
            NotifyMissionEvent(MissionEventType.MetaUpgradeBought, 1.0);
            TelemetryOnPurchase(def.Id, "meta_relic", cost, "roses", lvl + 1);
            SaveGame(false);
        }

        private void PerformAscension(bool atAltar)
        {
            int gain = CrimsonBalance.CalcRunPrestigePoints(_state, atAltar, false);
            if (gain < 1) return;

            _state.roses += gain;
            _state.lifetimeRoses += gain;
            _state.semesters++;
            _state.totalRuns++;
            _state.EnsureValid();

            RecordRunEndTelemetry("ascension", EnemyKind.Hunter, "none", null);
            _audio.Play("prestige_ascend");
            ResetRunKeepMeta();
            NotifyMissionEvent(MissionEventType.AscensionDone, 1.0);

            Vector2 beamPos = atAltar ? WorldConfig.AltarPos : _playerPos;
            SpawnParticle(beamPos, Vector2.zero, 1.35f, GameCatalog.Hex("#f2cc72"), ParticleKind.AscensionBeam, 1.5f);
            SpawnParticle(_playerPos + Vector2.up * 0.4f, Vector2.zero, 0.75f, GameCatalog.Hex("#fde047"), ParticleKind.PerfectDodgeRing, 1.4f);
            _crimsonFlashAlpha = 0.52f;
            TriggerShake(0.35f, 0.36f);
            SpawnFloatLabel(_playerPos + Vector2.up * 2.0f, CrimsonLoc.Pick($"+{gain} ROSES ETERNELLES !", $"+{gain} ETERNAL ROSES!", $"+{gain} ROSAS ETERNAS!"), GameCatalog.Hex("#f2cc72"));

            _activeMerchantPanel = 0;
            _activeTab = 1;
            _prestigeSubTab = 1;
            _drawerOpen = true;
            _grimoireFocusIdx = 0;
            _shopScroll.y = 0f;
            SaveGame(false);
            ShowToast(CrimsonLoc.Pick(
                $"Ascension reussie ! +{gain} Rose(s) Eternelle(s) (Total : {_state.roses})",
                $"Ascension complete! +{gain} Eternal Rose(s) (Total: {_state.roses})",
                $"Ascension exitosa! +{gain} Rosa(s) Eterna(s) (Total: {_state.roses})"));
        }
    }
}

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
            return WorldConfig.AltarSanctuaryEnabled && !_bossActive && !IsAltarBlockedByVarehim();
        }

        private bool IsPlayerInAltarSanctuary()
        {
            return IsAltarSanctuaryActive() && IsPlayerAtAltar();
        }

        private bool CanSacrificeAt(bool atAltar)
        {
            if (IsAltarBlockedByVarehim() || IsAltarBlockedByMorgana()) return false;
            return atAltar || WorldConfig.SacrificeOutsideAltarEnabled;
        }

        private double GetCrowdSacrificeValue(bool atAltar)
        {
            double baseVal = 0;
            for (int i = 0; i < GameCatalog.GirlTypes.Length; i++)
                baseVal += _state.girlCounts[i] * GameCatalog.GirlTypes[i].SacrificeBlood;
            if (baseVal <= 0) return 0;
            if (_teddyBonusSacrificeBlood > 0.0)
                baseVal += _teddyBonusSacrificeBlood;

            CountActivePredators(out int activeHunters, out int activeWolves, out _, out _);
            int threatTier = CrimsonBalance.CalcEffectiveThreatTier(_state, GetTotalGirls());
            double riskMult = CrimsonBalance.CalcRiskBloodMultiplier(_state, activeHunters, activeWolves, threatTier);
            return Math.Round(baseVal * GetBloodMultiplier() * GetCrowdComboMult() * riskMult * (atAltar ? 1.5 : 1.0));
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
            spd *= GetTreeWeaknessSpeedMult();
            return spd;
        }

        private int GetMaxRoamingGirls() => CrimsonBalance.CalcMaxRoamingGirls(_state);

        private int GetRepLevel(string id)
        {
            if (id == "rep_glamour") return _state.repGlamour;
            if (id == "rep_boots") return _state.repBoots;
            if (id == "rep_party") return _state.repParty;
            if (id == "rep_lure") return _state.repLure;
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
                    return CrimsonLoc.Pick("+11% SANG  +2 CHARME", "+11% BLOOD  +2 CHARM", "+11% SANGRE  +2 ENCANTO");
                case "rep_boots":
                    col = GameCatalog.Hex("#5eead4");
                    return CrimsonLoc.Pick("+10% VITESSE  +0.5 AURA", "+10% SPEED  +0.5 AURA", "+10% VELOCIDAD  +0.5 AURA");
                case "rep_party":
                    col = GameCatalog.Hex("#fb7185");
                    return CrimsonLoc.Pick("+3 ETUDIANTES  SPAWN+", "+3 STUDENTS  SPAWN+", "+3 ESTUDIANTES  SPAWN+");
                case "rep_lure":
                    col = GameCatalog.Hex("#f472b6");
                    return CrimsonLoc.Pick("ATTRACTION MAP + !", "MAP LURE +!", "ATRACCION MAPA +!");
                case "rep_ritual":
                    col = GameCatalog.Hex("#fbbf24");
                    return CrimsonLoc.Pick("+10% COMBO  +12% SANG PASSIF", "+10% COMBO  +12% PASSIVE BLOOD", "+10% COMBO  +12% SANGRE PASIVA");
                case "rep_ward":
                    col = GameCatalog.Hex("#93c5fd");
                    return CrimsonLoc.Pick("-1 CHASSEUR  -23% LOUPS  -9% RECHARGE DASH", "-1 HUNTER  -23% WOLVES  -9% DASH COOLDOWN", "-1 CAZADOR  -23% LOBOS  -9% RECARGA DASH");
                case "rep_tithe":
                    col = GameCatalog.Hex("#ff9a76");
                    return CrimsonLoc.Pick("+3.5%/S SANG PASSIF / FILLE", "+3.5%/S PASSIVE BLOOD / GIRL", "+3.5%/S SANGRE PASIVA / CHICA");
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
            }
            if (!string.IsNullOrEmpty(floatEffectText))
                SpawnFloatLabel(_playerPos + Vector2.up * 1.65f, floatEffectText, floatColor);

            NotifyRankProgressChanged();
        }

        private void BuySexyUpgrade(SexyUpgrade u)
        {
            if (u == null || !CrimsonBalance.IsRankUnlocked(_state, u.RequiredRank)) return;
            if (_state.upgrades.Contains(u.Id) || _state.blood < u.Cost) return;
            int prevAllure = GetAllure();
            _state.blood -= u.Cost;
            _state.upgrades.Add(u.Id);
            _audio.Play("buy");
            int pct = Mathf.RoundToInt((float)((u.BloodMult - 1.0) * 100.0));
            string fxTxt = CrimsonLoc.Pick6($"+{pct}% SANG  +{u.Allure} CHARME", $"+{pct}% BLOOD  +{u.Allure} CHARM", $"+{pct}% SANGRE  +{u.Allure} ENCANTO", $"+{pct}% BLUT  +{u.Allure} CHARME", $"+{pct}% SANGUE  +{u.Allure} FASCINO", $"+{pct}% SANGUE  +{u.Allure} CHARME");
            OnRunUpgradePurchased(fxTxt, GameCatalog.Hex("#fde047"), true);
            ShowToast(CrimsonLoc.Pick6(
                "Look acquis : " + u.Name + " (+" + pct + "% Sang, +" + u.Allure + " Charme)",
                "Look acquired: " + T(u.Name) + " (+" + pct + "% Blood, +" + u.Allure + " Charm)",
                "Estilo adquirido: " + T(u.Name) + " (+" + pct + "% Sangre, +" + u.Allure + " Encanto)",
                "Neuer Look: " + T(u.Name) + " (+" + pct + "% Blut, +" + u.Allure + " Charme)",
                "Nuovo stile: " + T(u.Name) + " (+" + pct + "% Sangue, +" + u.Allure + " Fascino)",
                "Novo estilo: " + T(u.Name) + " (+" + pct + "% Sangue, +" + u.Allure + " Charme)"));
            NotifyNewGirlArchetypesUnlocked(prevAllure);
            RefreshPlayerSprite();
            NotifyTutorialUpgradeBought();
            NotifyMissionEvent(MissionEventType.UpgradeBought, 1.0);
            TelemetryOnPurchase(u.Id, "look", u.Cost, "blood", 1);
            SaveGame(false);
        }

        private void BuyRepeatable(RepeatableUpgrade rep)
        {
            if (rep == null || !CrimsonBalance.IsRankUnlocked(_state, rep.RequiredRank)) return;
            int lvl = GetRepLevel(rep.Id);
            if (lvl >= rep.MaxLevel) return;
            double cost = GetRepCost(rep);
            if (_state.blood < cost) return;

            int prevAllure = GetAllure();
            _state.blood -= cost;
            if (rep.Id == "rep_glamour") _state.repGlamour++;
            else if (rep.Id == "rep_boots") _state.repBoots++;
            else if (rep.Id == "rep_party") _state.repParty++;
            else if (rep.Id == "rep_lure") _state.repLure++;
            else if (rep.Id == "rep_ritual") _state.repRitual++;
            else if (rep.Id == "rep_ward") _state.repWard++;
            else if (rep.Id == "rep_tithe") _state.repTithe++;

            _audio.Play("buy");
            string fxTxt = GetRepeatablePurchaseFeedback(rep.Id, out Color fxCol);
            OnRunUpgradePurchased(fxTxt, fxCol, true);
            ShowToast($"{T(rep.Name)} {CrimsonLoc.Pick("Niv.", "Lv.", "Nv.")}{lvl + 1}  ({fxTxt})");
            NotifyNewGirlArchetypesUnlocked(prevAllure);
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
            if (def.Id == "meta_cliques")
                OnGirlCliqueRelicPurchased(lvl + 1);

            _audio.Play("meta_buy");
            SpawnBurst(_playerPos + Vector2.up * 0.8f, 10, GameCatalog.Hex("#f2cc72"));
            if (def.Id == "meta_radar" && lvl + 1 >= def.MaxLevel)
            {
                ShowToast(CrimsonLoc.Pick6(
                    $"{T(def.Name)} MAX : toute la carte revelee !",
                    $"{T(def.Name)} MAX: entire map revealed!",
                    $"{T(def.Name)} MAX: todo el mapa revelado!",
                    $"{T(def.Name)} MAX: ganze Karte aufgedeckt!",
                    $"{T(def.Name)} MAX: tutta la mappa rivelata!",
                    $"{T(def.Name)} MAX: mapa inteiro revelado!"));
            }
            else if (def.Id == "meta_fov")
            {
                int fovPct = Mathf.RoundToInt((CrimsonBalance.CalcCameraFovMultForLevel(lvl + 1) - 1f) * 100f);
                SpawnFloatLabel(_playerPos + Vector2.up * 1.65f, $"+{fovPct}% FOV", GameCatalog.Hex("#a5b4fc"));
                if (lvl + 1 >= def.MaxLevel)
                {
                    ShowToast(CrimsonLoc.Pick6(
                        $"{T(def.Name)} MAX : champ de vision +{fovPct}% !",
                        $"{T(def.Name)} MAX: +{fovPct}% field of view!",
                        $"{T(def.Name)} MAX: campo de vision +{fovPct}%!",
                        $"{T(def.Name)} MAX: Sichtfeld +{fovPct}%!",
                        $"{T(def.Name)} MAX: campo visivo +{fovPct}%!",
                        $"{T(def.Name)} MAX: campo de visao +{fovPct}%!"));
                }
                else
                {
                    ShowToast($"{T(def.Name)} {CrimsonLoc.Pick6("Niv.", "Lv.", "Nv.", "St.", "Liv.", "Nv.")}{lvl + 1}/{def.MaxLevel} (+{fovPct}% FOV)");
                }
            }
            else
            {
                ShowToast($"{T(def.Name)} {CrimsonLoc.Pick("Niv.", "Lv.", "Nv.")}{lvl + 1}/{def.MaxLevel}");
            }
            NotifyTutorialMetaBought();
            NotifyMissionEvent(MissionEventType.MetaUpgradeBought, 1.0);
            TelemetryOnPurchase(def.Id, "meta_relic", cost, "roses", lvl + 1);
            SaveGame(false);
        }

        private void PerformAscension(bool atAltar)
        {
            if (IsAscensionAnimActive()) return;
            if (IsAscensionBlockedByVarehim())
            {
                NotifyAscensionBlockedByVarehim();
                return;
            }
            int gain = Math.Max(CrimsonBalance.CalcRunPrestigePoints(_state, atAltar, false), GetTutorialGuaranteedAscensionRoses());
            if (gain < 1) return;

            RecordMorganaTauntMilestoneProgress(CrimsonBalance.CalcBloodGoalProgress01(Math.Max(_state.runBlood, _state.bestRunBlood)));

            _state.roses += gain;
            _state.lifetimeRoses += gain;
            _state.semesters++;
            _state.totalRuns++;
            NotifyTutorialAscended();
            _state.EnsureValid();

            RecordRunEndTelemetry("ascension", EnemyKind.Hunter, "none", null);
            ResetFirstAscensionHudState();
            NotifyMissionEvent(MissionEventType.AscensionDone, 1.0);
            SaveGame(false);

            StartSelfSacrificeAscension(atAltar, gain, true);
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private bool IsShopEvolutionVisible(PowerEvolutionDef evo)
        {
            return !_touchMode || evo.RequiresUpgradeId != "charm_pulse";
        }

        private int CountAffordableRepeatable()
        {
            if (_state == null) return 0;
            int count = 0;
            if (!_touchMode && !IsCharmPulseUnlocked() && _state.blood >= CharmPulseUnlockCost)
                count++;
            if (!IsDashUnlocked() && _state.blood >= BatDashUnlockCost)
                count++;
            foreach (RepeatableUpgrade rep in GameCatalog.RepeatableUpgrades)
            {
                if (CrimsonBalance.IsRankUnlocked(_state, rep.RequiredRank)
                    && GetRepLevel(rep.Id) < rep.MaxLevel
                    && _state.blood >= GetRepCost(rep))
                    count++;
            }
            return count;
        }

        private int CountAffordableSuperTab()
        {
            if (_state == null) return 0;
            int count = 0;
            for (int i = 0; i < GameCatalog.PowerEvolutions.Length; i++)
            {
                PowerEvolutionDef evo = GameCatalog.PowerEvolutions[i];
                if (IsShopEvolutionVisible(evo) && !IsPowerEvolutionOwned(evo.Id)
                    && CrimsonBalance.IsRankUnlocked(_state, evo.RequiredRank)
                    && IsPowerEvolutionPrereqMet(evo)
                    && _state.blood >= evo.Cost)
                    count++;
            }
            for (int i = 0; i < GameCatalog.SuperPowers.Length; i++)
            {
                SuperPowerDef sp = GameCatalog.SuperPowers[i];
                if (!IsSuperPowerOwned(sp.Id)
                    && CrimsonBalance.IsRankUnlocked(_state, sp.RequiredRank)
                    && _state.blood >= sp.Cost)
                    count++;
            }
            return count;
        }

        private int CountAffordableSexy()
        {
            if (_state == null) return 0;
            int count = 0;
            foreach (SexyUpgrade u in GameCatalog.SexyUpgrades)
            {
                if (CrimsonBalance.IsRankUnlocked(_state, u.RequiredRank)
                    && !_state.upgrades.Contains(u.Id)
                    && _state.blood >= u.Cost)
                    count++;
            }
            return count;
        }

        private int CountAffordableMetaUpgrades()
        {
            if (_state == null) return 0;
            int count = 0;
            for (int i = 0; i < GameCatalog.MetaUpgrades.Length; i++)
            {
                MetaUpgradeDef def = GameCatalog.MetaUpgrades[i];
                int lvl = CrimsonBalance.GetMetaLevel(_state, def.Id);
                if (lvl < def.MaxLevel && _state.roses >= CrimsonBalance.GetMetaUpgradeCost(def, lvl))
                    count++;
            }
            return count;
        }

        private int CountAffordableShopTotal() => CountAffordableRepeatable() + CountAffordableSuperTab() + CountAffordableSexy();

        private int CountAffordableEternalTotal()
        {
            if (_state == null) return 0;
            int count = CountAffordableMetaUpgrades();
            if (!IsAscensionBlockedByVarehim()
                && Math.Max(CrimsonBalance.CalcRunPrestigePoints(_state, IsPlayerAtAltar(), false), GetTutorialGuaranteedAscensionRoses()) >= 1)
                count++;
            return count;
        }

        private bool HasAffordableRepeatable() => CountAffordableRepeatable() > 0;
        private bool HasAffordableSuperTab() => CountAffordableSuperTab() > 0;
        private bool HasAffordableSexy() => CountAffordableSexy() > 0;

        private void DrawShopTab()
        {
            _shopSubTab = Mathf.Clamp(_shopSubTab, 0, 1);
            int pwrCnt = CountAffordableRepeatable() + CountAffordableSuperTab();
            int sexCnt = CountAffordableSexy();
            DrawSubTabBar(
                "shop_sub",
                _shopSubTab,
                idx => _shopSubTab = idx,
                new[] { T("POUVOIRS"), T("LOOK") },
                new[] { pwrCnt > 0, sexCnt > 0 },
                new[] { pwrCnt, sexCnt });

            if (_shopSubTab == 0)
            {
                if (!_touchMode)
                {
                    bool pulseUnlocked = IsCharmPulseUnlocked();
                    bool canBuyPulse = !pulseUnlocked && _state.blood >= CharmPulseUnlockCost;
                    string pulseKey = GetActionHint("wink");
                    if (DrawUnifiedUpgradeCard(new UpgradeCardSpec
                    {
                        Id = "charm_pulse",
                        IconKey = "eye",
                        Title = pulseUnlocked
                            ? CrimsonLoc.Pick("Baiser de Charme", "Charm Kiss", "Beso de Encanto")
                            : CrimsonLoc.Pick6($"Baiser de Charme  [{pulseKey}]", $"Charm Kiss  [{pulseKey}]", $"Beso de Encanto  [{pulseKey}]", $"Charme-Kuss  [{pulseKey}]", $"Bacio di Fascino  [{pulseKey}]", $"Beijo de Charme  [{pulseKey}]"),
                        RoleColor = GetUpgradeRoleColor("charm_pulse"),
                        Badges = GetCharmPulseBadges(),
                        Tagline = GetSimpleUpgradeTagline("charm_pulse"),
                        CanBuy = canBuyPulse,
                        IsDone = pulseUnlocked,
                        IsLocked = false,
                        IsGoldStyle = true,
                        CurrencyIconKey = "blood",
                        CurrencyLabel = T("Sang"),
                        PriceText = pulseUnlocked ? T("ACTIF") : GameCatalog.FormatNumber(CharmPulseUnlockCost),
                        CostProgress01 = (float)(_state.blood / Math.Max(1.0, CharmPulseUnlockCost))
                    }))
                        QueueGrimoireAction(BuyCharmPulseUnlock);
                }

                // Pouvoir deblocable : Forme Chauve-Souris (Dash)
                bool dashUnlocked = IsDashUnlocked();
                bool canBuyDash = !dashUnlocked && _state.blood >= BatDashUnlockCost;
                if (DrawUnifiedUpgradeCard(new UpgradeCardSpec
                {
                    Id = "bat_dash",
                    IconKey = _touchMode ? "dash" : "bat",
                    Title = dashUnlocked || _touchMode
                        ? CrimsonLoc.Pick("Forme Chauve-Souris", "Bat Form", "Forma Murcielago")
                        : CrimsonLoc.Pick("Forme Chauve-Souris  (Dash)", "Bat Form  (Dash)", "Forma Murcielago  (Dash)"),
                    RoleColor = GetUpgradeRoleColor("bat_dash"),
                    Badges = GetBatDashBadges(),
                    Tagline = GetSimpleUpgradeTagline("bat_dash"),
                    CanBuy = canBuyDash,
                    IsDone = dashUnlocked,
                    IsLocked = false,
                    IsGoldStyle = true,
                    CurrencyIconKey = "blood",
                    CurrencyLabel = T("Sang"),
                    PriceText = dashUnlocked ? T("ACTIF") : GameCatalog.FormatNumber(BatDashUnlockCost),
                    CostProgress01 = (float)(_state.blood / Math.Max(1.0, BatDashUnlockCost))
                }))
                    QueueGrimoireAction(BuyBatDashUnlock);

                foreach (RepeatableUpgrade rep in GameCatalog.RepeatableUpgrades)
                {
                    int lvl = GetRepLevel(rep.Id);
                    bool maxed = lvl >= rep.MaxLevel;
                    bool rankOk = CrimsonBalance.IsRankUnlocked(_state, rep.RequiredRank);
                    double cost = GetRepCost(rep);
                    bool canBuy = rankOk && !maxed && _state.blood >= cost;
                    string repPrice = maxed
                        ? "MAX"
                        : (!rankOk
                            ? CrimsonLoc.Pick6($"RANG {rep.RequiredRank}", $"RANK {rep.RequiredRank}", $"RANGO {rep.RequiredRank}", $"RANG {rep.RequiredRank}", $"RANGO {rep.RequiredRank}", $"RANK {rep.RequiredRank}")
                            : GameCatalog.FormatNumber(cost));

                    if (DrawUnifiedUpgradeCard(new UpgradeCardSpec
                    {
                        Id = rep.Id,
                        IconKey = rep.IconKey,
                        Title = T(rep.Name),
                        LevelBadge = $"{CrimsonLoc.Pick("N.", "Lv.", "Nv.")}{lvl}/{rep.MaxLevel}",
                        Level = lvl,
                        MaxLevel = rep.MaxLevel,
                        RoleColor = GetUpgradeRoleColor(rep.Id),
                        Badges = GetRepeatableBadges(rep),
                        RequiredRank = rep.RequiredRank,
                        CanBuy = canBuy,
                        IsDone = maxed,
                        IsLocked = !maxed && !rankOk,
                        IsGoldStyle = false,
                        CurrencyIconKey = "blood",
                        CurrencyLabel = T("Sang"),
                        PriceText = repPrice,
                        CostProgress01 = (float)(_state.blood / Math.Max(1.0, cost)),
                        PreviewId = rep.Id,
                        PreviewLabel = T(rep.Name)
                    }))
                    {
                        RepeatableUpgrade capturedRep = rep;
                        QueueGrimoireAction(() => BuyRepeatable(capturedRep));
                    }
                }

                DrawShopSuperSection();
            }
            else
            {
                foreach (SexyUpgrade u in GameCatalog.SexyUpgrades)
                {
                    bool owned = _state.upgrades.Contains(u.Id);
                    bool rankOk = CrimsonBalance.IsRankUnlocked(_state, u.RequiredRank);
                    bool locked = !owned && !rankOk;
                    bool canBuy = rankOk && !owned && _state.blood >= u.Cost;
                    string titleSuffix = u.ChangesSprite ? "  [" + T("LOOK") + "]" : "";
                    string priceTxt = owned
                        ? T("EQUIPE")
                        : (!rankOk
                            ? CrimsonLoc.Pick6($"RANG {u.RequiredRank}", $"RANK {u.RequiredRank}", $"RANGO {u.RequiredRank}", $"RANG {u.RequiredRank}", $"RANGO {u.RequiredRank}", $"RANK {u.RequiredRank}")
                            : GameCatalog.FormatNumber(u.Cost));

                    if (DrawUnifiedUpgradeCard(new UpgradeCardSpec
                    {
                        Id = u.Id,
                        IconKey = u.IconKey,
                        Title = T(u.Name) + titleSuffix,
                        RoleColor = GetUpgradeRoleColor(u.Id),
                        Badges = GetSexyUpgradeBadges(u),
                        RequiredRank = u.RequiredRank,
                        CanBuy = canBuy,
                        IsDone = owned,
                        IsLocked = locked,
                        IsGoldStyle = false,
                        DisableBloodFx = true,
                        CurrencyIconKey = "blood",
                        CurrencyLabel = T("Sang"),
                        PriceText = priceTxt,
                        CostProgress01 = (float)(_state.blood / Math.Max(1.0, u.Cost)),
                        PreviewId = u.Id,
                        PreviewLabel = T(u.Name)
                    }))
                    {
                        SexyUpgrade capturedU = u;
                        QueueGrimoireAction(() => BuySexyUpgrade(capturedU));
                    }
                }
            }
        }

        private static readonly string[] MetaBranchOrder = { "Economie", "Servants", "Survie", "Risque", "Meta" };

        private bool HasAffordableMetaUpgrade() => CountAffordableMetaUpgrades() > 0;

        private void DrawPrestigeTab()
        {
            bool atAltar = IsPlayerAtAltar();
            int gainHere = Math.Max(CrimsonBalance.CalcRunPrestigePoints(_state, atAltar, false), GetTutorialGuaranteedAscensionRoses());
            bool canAscend = gainHere >= 1 && !IsAscensionBlockedByVarehim();
            int metaCnt = CountAffordableMetaUpgrades();

            if (IsPactsSubTabUnlocked())
            {
                bool hasPacts = CrimsonBalance.CountActivePacts(_state.activeBloodPacts) > 0;
                _prestigeSubTab = Mathf.Clamp(_prestigeSubTab, 0, 1);
                DrawSubTabBar(
                    "prestige_sub",
                    _prestigeSubTab,
                    idx => _prestigeSubTab = idx,
                    new[] { T("RELIQUES"), T("PACTES") },
                    new[] { canAscend || metaCnt > 0, hasPacts },
                    new[] { (canAscend ? 1 : 0) + metaCnt, 0 });
            }
            else
            {
                _prestigeSubTab = 0;
            }

            if (_prestigeSubTab == 0)
            {
                DrawPrestigeAscensionSubTab(atAltar, gainHere);
                GUILayout.Space(8);
                DrawPrestigeRelicsSubTab();
            }
            else
            {
                DrawPrestigePactsSubTab();
            }
        }

        private void DrawPrestigeAscensionSubTab(bool atAltar, int gainHere)
        {
            EnsureAscensionStyles();
            bool blocked = IsAscensionBlockedByVarehim();
            bool canAscend = gainHere > 0 && !blocked;
            Color previous = GUI.color;
            GUILayout.BeginVertical(_cardBuyStyle);
            GUILayout.BeginHorizontal();
            float size = _touchMode ? 42f : 26f;
            Rect rose = GUILayoutUtility.GetRect(size, size, GUILayout.Width(size), GUILayout.Height(size));
            HudEternalRosePainter.DrawAnimatedRose(rose, _whiteTex, 1f, _rosesPopT, true, 0.22f);
            string title = T("ASCENSION");
            if (gainHere > 0)
                title += $"   +{gainHere} {FormatRoseWord(gainHere)}";
            GUI.color = GameCatalog.Hex("#f2cc72");
            GUILayout.Label(title, _ascHeading);
            GUILayout.EndHorizontal();

            GUIStyle rule = _ascLine;
            GUI.color = GameCatalog.Hex("#a7f3c5");
            GUILayout.Label(CrimsonLoc.Pick6(
                "Tu gardes tes Roses, tes reliques et ton record.",
                "You keep your Roses, relics and best score.",
                "Conservas tus Rosas, reliquias y récord.",
                "Du behältst Rosen, Relikte und Rekord.",
                "Conservi le Rose, le reliquie e il record.",
                "Você mantém suas Rosas, relíquias e recorde."), rule);
            GUI.color = GameCatalog.Hex("#ff9cad");
            GUILayout.Label(CrimsonLoc.Pick6(
                "Tu perds le Sang récolté, tes filles et tes améliorations.",
                "You lose the Blood you collected, your girls and upgrades.",
                "Pierdes la Sangre recogida, tus chicas y tus mejoras.",
                "Du verlierst gesammeltes Blut, Mädchen und Verbesserungen.",
                "Perdi il Sangue raccolto, le ragazze e i potenziamenti.",
                "Você perde o Sangue coletado, as garotas e as melhorias."), rule);

            // Le Sang récolté pendant cette partie compte, même s'il a déjà été dépensé.
            if (gainHere < 1)
            {
                double target = CrimsonBalance.CalcNextRoseBloodTarget(_state);
                string need = GameCatalog.FormatNumber(Math.Ceiling(target - _state.runBlood));
                GUI.color = GameCatalog.Hex("#f2cc72");
                GUILayout.Label(CrimsonLoc.Pick6(
                    $"Récolte encore {need} Sang pour gagner des Roses.",
                    $"Collect {need} more Blood to earn Roses.",
                    $"Recoge {need} más de Sangre para ganar Rosas.",
                    $"Sammle noch {need} Blut für Rosen.",
                    $"Raccogli ancora {need} Sangue per ottenere Rose.",
                    $"Colete mais {need} de Sangue para ganhar Rosas."), _ascLine);
            }
            if (blocked)
            {
                int seconds = Mathf.Max(1, Mathf.CeilToInt(GetVarehimAscensionBlockTimeLeft()));
                GUI.color = GameCatalog.Hex("#ff9cad");
                GUILayout.Label(CrimsonLoc.Pick6(
                    $"Varehim bloque l’Ascension encore {seconds} s.",
                    $"Varehim blocks Ascension for {seconds} more seconds.",
                    $"Varehim bloquea la Ascensión durante {seconds} s más.",
                    $"Varehim blockiert den Aufstieg noch {seconds} Sek.",
                    $"Varehim blocca l’Ascensione per altri {seconds} s.",
                    $"Varehim bloqueia a Ascensão por mais {seconds} s."), _ascLine);
            }

            GUI.color = previous;
            GUILayout.Space(6f);
            if (DrawGrimoireActionButton("btn_ascend", GetAscendVerbLabel(), canAscend ? _btnGoldStyle : _btnDarkStyle,
                canAscend, GUILayout.Height(_touchMode ? 72f : 44f), GUILayout.ExpandWidth(true)))
            {
                int gainAltar = Math.Max(CrimsonBalance.CalcRunPrestigePoints(_state, true, false), GetTutorialGuaranteedAscensionRoses());
                OpenAscensionConfirm(atAltar, gainHere, gainAltar);
            }
            if (canAscend && IsTutorialHighlightAscendButton())
                DrawTutorialInlineButtonHighlight(GUILayoutUtility.GetLastRect(), GameCatalog.Hex("#fde047"));
            GUILayout.EndVertical();
        }

        private void DrawPrestigeRelicsSubTab()
        {
            for (int b = 0; b < MetaBranchOrder.Length; b++)
            {
                string branch = MetaBranchOrder[b];

                GUILayout.Space(4);
                Color prevH = GUI.color;
                GUI.color = GameCatalog.Hex("#f2cc72");
                GUILayout.Label(T(branch).ToUpperInvariant(), GrimoireStyle(_smallStyle, 21));
                GUI.color = prevH;
                Rect divR = GUILayoutUtility.GetRect(40f, 5f, GUILayout.ExpandWidth(true));
                if (Event.current != null && Event.current.type == EventType.Repaint)
                    DrawSarcophagusDivider(divR, false);
                GUILayout.Space(2);

                for (int i = 0; i < GameCatalog.MetaUpgrades.Length; i++)
                {
                    MetaUpgradeDef def = GameCatalog.MetaUpgrades[i];
                    if (def.Branch != branch) continue;

                    int lvl = CrimsonBalance.GetMetaLevel(_state, def.Id);
                    bool maxed = lvl >= def.MaxLevel;
                    int cost = CrimsonBalance.GetMetaUpgradeCost(def, lvl);
                    bool canBuy = !maxed && _state.roses >= cost;

                    if (DrawUnifiedUpgradeCard(new UpgradeCardSpec
                    {
                        Id = "meta_" + def.Id,
                        IconKey = def.IconKey,
                        Title = T(def.Name),
                        LevelBadge = $"{lvl}/{def.MaxLevel}",
                        Level = lvl,
                        MaxLevel = def.MaxLevel,
                        RoleColor = GameCatalog.Hex("#f2cc72"),
                        Badges = GetMetaUpgradeBadges(def),
                        CanBuy = canBuy,
                        IsDone = maxed,
                        IsLocked = false,
                        IsGoldStyle = true,
                        CurrencyIconKey = "prestige",
                        CurrencyLabel = T("Roses"),
                        PriceText = maxed ? "MAX" : cost.ToString(),
                        CostProgress01 = (float)_state.roses / Mathf.Max(1, cost),
                        PreviewId = def.Id,
                        PreviewLabel = T(def.Name)
                    }))
                    {
                        MetaUpgradeDef capturedDef = def;
                        QueueGrimoireAction(() => BuyMetaUpgrade(capturedDef));
                    }
                }
            }
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private int CountAffordableRepeatable()
        {
            if (_state == null) return 0;
            int count = 0;
            if (!IsCharmPulseUnlocked() && _state.blood >= CharmPulseUnlockCost)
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
                if (!IsPowerEvolutionOwned(evo.Id)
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
                // 1. Pouvoir deblocable : Baiser de Charme [A / ESPACE]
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

                // 2. Pouvoir deblocable : Forme Chauve-Souris (Dash)
                bool dashUnlocked = IsDashUnlocked();
                bool canBuyDash = !dashUnlocked && _state.blood >= BatDashUnlockCost;
                if (DrawUnifiedUpgradeCard(new UpgradeCardSpec
                {
                    Id = "bat_dash",
                    IconKey = "bat",
                    Title = dashUnlocked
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
            int gainAltar = Math.Max(CrimsonBalance.CalcRunPrestigePoints(_state, true, false), GetTutorialGuaranteedAscensionRoses());
            double nextTarget = CrimsonBalance.CalcNextRoseBloodTarget(_state);
            double rosePct = (CrimsonBalance.CalcRoseBloodMult(_state) - 1.0) * 100.0;

            GUILayout.BeginVertical(_cardBuyStyle);
            GUILayout.BeginHorizontal();
            Rect ascRoseR = GUILayoutUtility.GetRect(26f, 26f, GUILayout.Width(26f), GUILayout.Height(26f));
            HudEternalRosePainter.DrawAnimatedRose(ascRoseR, _whiteTex, 1f, _rosesPopT, true, 0.22f);
            GUILayout.Label($"{T("ASCENSION")} #{_state.semesters + 1}", _titleStyle);
            GUILayout.EndHorizontal();

            GUILayout.Label(CrimsonLoc.Pick6(
                $"Roses : {_state.roses}  (+{rosePct:0}% Sang)",
                $"Roses: {_state.roses}  (+{rosePct:0}% Blood)",
                $"Rosas: {_state.roses}  (+{rosePct:0}% Sangre)",
                $"Rosen: {_state.roses}  (+{rosePct:0}% Blut)",
                $"Rose: {_state.roses}  (+{rosePct:0}% Sangue)",
                $"Rosas: {_state.roses}  (+{rosePct:0}% Sangue)"), _boldStyle);
            int altarPct = 10 + 15 * CrimsonBalance.GetMetaLevel(_state, "meta_testament");
            string altarHint = atAltar
                ? CrimsonLoc.Pick6($"BONUS AUTEL +{altarPct}% ACTIF", $"ALTAR +{altarPct}% BONUS ACTIVE", $"BONO ALTAR +{altarPct}% ACTIVO", $"ALTARBONUS +{altarPct}% AKTIV", $"BONUS ALTARE +{altarPct}% ATTIVO", $"BONUS DO ALTAR +{altarPct}% ATIVO")
                : CrimsonLoc.Pick6($"Ici : +{gainHere}  |  Autel (+{altarPct}%) : +{gainAltar}", $"Here: +{gainHere}  |  Altar (+{altarPct}%): +{gainAltar}", $"Aqui: +{gainHere}  |  Altar (+{altarPct}%): +{gainAltar}", $"Hier: +{gainHere}  |  Altar (+{altarPct}%): +{gainAltar}", $"Qui: +{gainHere}  |  Altare (+{altarPct}%): +{gainAltar}", $"Aqui: +{gainHere}  |  Altar (+{altarPct}%): +{gainAltar}");
            int pactPct = CrimsonBalance.CalcBloodPactBonusPct(_state.activeBloodPacts);
            if (pactPct > 0)
                altarHint += CrimsonLoc.Pick6($"  |  Pactes +{pactPct}%", $"  |  Pacts +{pactPct}%", $"  |  Pactos +{pactPct}%", $"  |  Pakte +{pactPct}%", $"  |  Patti +{pactPct}%", $"  |  Pactos +{pactPct}%");
            GUILayout.Label(altarHint, _smallStyle);

            float progFrac = nextTarget > 0.0 ? Mathf.Clamp01((float)(_state.runBlood / nextTarget)) : 0f;
            GUILayout.Label(CrimsonLoc.Pick6(
                $"Prochaine Rose : {GameCatalog.FormatNumber(_state.runBlood)} / {GameCatalog.FormatNumber(nextTarget)}",
                $"Next Rose: {GameCatalog.FormatNumber(_state.runBlood)} / {GameCatalog.FormatNumber(nextTarget)}",
                $"Proxima Rosa: {GameCatalog.FormatNumber(_state.runBlood)} / {GameCatalog.FormatNumber(nextTarget)}",
                $"Nachste Rose: {GameCatalog.FormatNumber(_state.runBlood)} / {GameCatalog.FormatNumber(nextTarget)}",
                $"Prossima Rosa: {GameCatalog.FormatNumber(_state.runBlood)} / {GameCatalog.FormatNumber(nextTarget)}",
                $"Proxima Rosa: {GameCatalog.FormatNumber(_state.runBlood)} / {GameCatalog.FormatNumber(nextTarget)}"), _smallStyle);
            Rect barRect = GUILayoutUtility.GetRect(10f, 8f, GUILayout.ExpandWidth(true));
            Color prev = GUI.color;
            GUI.color = new Color(0.08f, 0.02f, 0.09f, 0.9f);
            GUI.DrawTexture(barRect, _whiteTex);
            GUI.color = GameCatalog.Hex("#f2cc72");
            GUI.DrawTexture(new Rect(barRect.x + 1f, barRect.y + 1f, (barRect.width - 2f) * progFrac, barRect.height - 2f), _whiteTex);
            GUI.color = prev;

            GUILayout.Space(8);
            bool varehimBlocked = IsAscensionBlockedByVarehim();
            bool canAscendNow = gainHere >= 1 && !varehimBlocked;
            bool firstSelfSac = _state.semesters == 0 && canAscendNow;
            int varehimSecs = varehimBlocked ? Mathf.Max(1, Mathf.CeilToInt(GetVarehimAscensionBlockTimeLeft())) : 0;
            if (varehimBlocked)
            {
                Color prevVar = GUI.color;
                float vp = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 8f);
                GUI.color = Color.Lerp(GameCatalog.Hex("#f472b6"), Color.white, 0.28f * vp);
                GUILayout.Label(CrimsonLoc.Pick6(
                    $"Varehim est la : impossible de faire une Ascension tant qu'il n'est pas parti ({varehimSecs}s) !",
                    $"Varehim is here: Ascension blocked until he leaves ({varehimSecs}s)!",
                    $"Varehim esta aqui: Ascension bloqueada hasta que se vaya ({varehimSecs}s)!",
                    $"Varehim ist hier: Aufstieg gesperrt, bis er geht ({varehimSecs}s)!",
                    $"Varehim e qui: Ascensione bloccata finche non se ne va ({varehimSecs}s)!",
                    $"Varehim esta aqui: Ascensao bloqueada ate ele sair ({varehimSecs}s)!"), _boldStyle);
                GUI.color = prevVar;
                GUILayout.Space(4);
            }
            else if (firstSelfSac)
            {
                Color prevFirst = GUI.color;
                float fp = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 6f);
                GUI.color = Color.Lerp(GameCatalog.Hex("#f2cc72"), Color.white, 0.25f * fp);
                GUILayout.Label(CrimsonLoc.Pick(
                    "1er auto-sacrifice : offre-toi pour gagner tes premieres Roses Eternelles !",
                    "1st self-sacrifice: sacrifice yourself to earn your first Eternal Roses!",
                    "1er autosacrificio: sacrificate para ganar tus primeras Rosas Eternas!"), _boldStyle);
                GUI.color = prevFirst;
                GUILayout.Space(4);
            }
            string roseWord = FormatRoseWord(gainHere).ToUpperInvariant();
            string ascendLabel;
            if (varehimBlocked)
            {
                ascendLabel = CrimsonLoc.Pick6(
                    $"ASCENSION BLOQUEE - VAREHIM ({varehimSecs}s)",
                    $"ASCENSION BLOCKED - VAREHIM ({varehimSecs}s)",
                    $"ASCENSION BLOQUEADA - VAREHIM ({varehimSecs}s)",
                    $"AUFSTIEG GESPERRT - VAREHIM ({varehimSecs}s)",
                    $"ASCENSIONE BLOCCATA - VAREHIM ({varehimSecs}s)",
                    $"ASCENSAO BLOQUEADA - VAREHIM ({varehimSecs}s)");
            }
            else if (firstSelfSac)
            {
                ascendLabel = atAltar
                    ? CrimsonLoc.Pick6($"SE SACRIFIER - AUTEL (+{gainHere} {roseWord})", $"ALTAR SELF-SACRIFICE (+{gainHere} {roseWord})", $"SACRIFICIO ALTAR (+{gainHere} {roseWord})", $"SELBSTOPFER AM ALTAR (+{gainHere} {roseWord})", $"SACRIFICIO ALL'ALTARE (+{gainHere} {roseWord})", $"SACRIFICIO NO ALTAR (+{gainHere} {roseWord})")
                    : CrimsonLoc.Pick6($"SE SACRIFIER (+{gainHere} {roseWord})", $"SACRIFICE YOURSELF (+{gainHere} {roseWord})", $"SACRIFICARSE (+{gainHere} {roseWord})", $"DICH OPFERN (+{gainHere} {roseWord})", $"SACRIFICATI (+{gainHere} {roseWord})", $"SACRIFICAR-SE (+{gainHere} {roseWord})");
            }
            else
            {
                ascendLabel = atAltar
                    ? $"{T("ASCENSION AUTEL")} (+{gainHere})"
                    : $"{T("ASCENSION")} (+{gainHere})";
            }
            GUILayout.BeginHorizontal();
            GUILayout.Box(PixelSpriteFactory.GetUiIcon(varehimBlocked ? "varehim" : "ascend"), GUIStyle.none, GUILayout.Width(26), GUILayout.Height(26));
            Color prevBtnCol = GUI.color;
            if (varehimBlocked)
            {
                GUI.color = new Color(0.95f, 0.62f, 0.88f, 0.90f);
            }
            else if (firstSelfSac)
            {
                float bp = 0.84f + 0.16f * Mathf.Sin(Time.unscaledTime * 7f);
                GUI.color = new Color(1f, bp, 0.68f + 0.32f * bp, 1f);
            }
            GUIStyle ascendBtnStyle = varehimBlocked ? _btnDarkStyle : _btnGoldStyle;
            if (DrawGrimoireActionButton("btn_ascend", ascendLabel, ascendBtnStyle, canAscendNow, GUILayout.Height(34)))
            {
                string body = atAltar
                    ? CrimsonLoc.Pick6($"Ascension Autel (+10%) : +{gainHere} Rose(s) ?\nRun reinitialisee, Reliques conservees.", $"Altar Ascension (+10%): +{gainHere} Rose(s)?\nRun reset, Relics kept.", $"Ascension Altar (+10%): +{gainHere} Rosa(s)?\nPartida reiniciada, Reliquias conservadas.", $"Altar-Aufstieg (+10%): +{gainHere} Rose(n)?\nLauf zuruckgesetzt, Relikte bleiben.", $"Ascensione all'Altare (+10%): +{gainHere} Rosa(e)?\nPartita azzerata, Reliquie conservate.", $"Ascensao no Altar (+10%): +{gainHere} Rosa(s)?\nPartida zerada, Reliquias mantidas.")
                    : CrimsonLoc.Pick6($"Ascension : +{gainHere} Rose(s) ?\n(+10% sur l'Autel)", $"Ascension: +{gainHere} Rose(s)?\n(+10% at Altar)", $"Ascension: +{gainHere} Rosa(s)?\n(+10% en el Altar)", $"Aufstieg: +{gainHere} Rose(n)?\n(+10% am Altar)", $"Ascensione: +{gainHere} Rosa(e)?\n(+10% all'Altare)", $"Ascensao: +{gainHere} Rosa(s)?\n(+10% no Altar)");
                OpenConfirm(T("ASCENSION"), body, () => PerformAscension(atAltar));
            }
            if (canAscendNow && IsTutorialHighlightAscendButton())
                DrawTutorialInlineButtonHighlight(GUILayoutUtility.GetLastRect(), GameCatalog.Hex("#fde047"));
            GUI.color = prevBtnCol;
            GUILayout.EndHorizontal();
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
                GUILayout.Label(T(branch).ToUpperInvariant(), _smallStyle);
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

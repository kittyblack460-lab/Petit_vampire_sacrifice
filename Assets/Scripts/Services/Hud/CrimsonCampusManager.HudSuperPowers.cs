using System;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private const float SuperSlotSize = 54f;
        private const float SuperSlotGap = 8f;

        private int CountOwnedSuperPowers()
        {
            if (_state == null) return 0;
            int count = 0;
            for (int i = 0; i < GameCatalog.SuperPowers.Length; i++)
            {
                if (IsSuperPowerOwned(GameCatalog.SuperPowers[i].Id))
                    count++;
            }
            return count;
        }

        private Rect GetSuperPowersDockRect()
        {
            if (_state == null || !HasAnySuperPowerOwned()) return Rect.zero;
            int ownedCount = CountOwnedSuperPowers();
            if (ownedCount <= 0) return Rect.zero;

            Rect dock = GetBottomDockRect();
            float superW = ownedCount * SuperSlotSize + (ownedCount - 1) * SuperSlotGap;
            float superH = SuperSlotSize;

            float drawerEase = EaseOutCubic(_drawerAnimT);
            float availRight = UiW - GetDrawerWidth() * drawerEase - 14f;

            // Position preferee : a droite du dock principal, alignee sur le bas des slots d'action
            float rightX = dock.xMax + 14f;
            if (rightX + superW <= availRight)
            {
                float alignedY = dock.y + 15f + (64f - superH);
                return new Rect(rightX, alignedY, superW, superH);
            }

            // Repli propre (ecran etroit ou Grimoire ouvert) : centre juste au-dessus du dock
            float maxLeft = Mathf.Max(14f, availRight - superW);
            float fallbackX = Mathf.Clamp(dock.center.x - superW * 0.5f, 14f, maxLeft);
            float extraLift = 10f;
            if (ShouldShowUpgradeIncentive())
                extraLift = (_state.moonTimeLeft > 0f || IsAltarBottomPillVisible()) ? 84f : 64f;
            else if (_state.moonTimeLeft > 0f)
                extraLift = 24f;
            else if (IsPlayerAtAltar() && GetTotalGirls() == 0 && IsMoonTabUnlocked() && !_state.eternalNightAchieved)
                extraLift = 34f;

            float fallbackY = Mathf.Max(14f, dock.y - superH - extraLift);
            return new Rect(fallbackX, fallbackY, superW, superH);
        }

        private static string FormatSuperCooldown(float seconds)
        {
            int total = Mathf.Max(1, Mathf.CeilToInt(seconds));
            if (total >= 60)
                return $"{total / 60}:{total % 60:00}";
            return $"{total}s";
        }

        private string GetSuperPowerKeyHint(int canonicalIndex)
        {
            if (_usingGamepad)
            {
                if (canonicalIndex == 0) return "UP";
                if (canonicalIndex == 1) return "RGT";
                return "LFT";
            }
            return $"[{canonicalIndex + 1}]";
        }

        private void DrawSuperPowersDock()
        {
            if (_state == null || _isDead || _showVictoryOverlay || !HasAnySuperPowerOwned()) return;

            Rect area = GetSuperPowersDockRect();
            if (area.width <= 1f || area.height <= 1f) return;

            bool prevEn = GUI.enabled;
            Color prevCol = GUI.color;
            int visIdx = 0;

            for (int i = 0; i < GameCatalog.SuperPowers.Length; i++)
            {
                SuperPowerDef sp = GameCatalog.SuperPowers[i];
                if (!IsSuperPowerOwned(sp.Id)) continue;

                Rect baseR = new Rect(
                    area.x + visIdx * (SuperSlotSize + SuperSlotGap),
                    area.y,
                    SuperSlotSize,
                    SuperSlotSize);
                visIdx++;

                float timeLeft = GetSuperPowerTimeLeft(sp.Id);
                float maxDur = Mathf.Max(0.1f, GetSuperPowerMaxDuration(sp.Id));
                float cdLeft = GetSuperPowerCooldownLeft(sp.Id);
                float maxCd = Mathf.Max(0.1f, GetSuperPowerMaxCooldown(sp.Id));

                bool isActive = timeLeft > 0.01f;
                bool isCooling = !isActive && cdLeft > 0.01f;
                bool isReady = !isActive && !isCooling;
                Color accent = GameCatalog.Hex(sp.AccentHex);

                float hov = TrackHudHover("slot_sp_" + sp.Id, baseR, prevEn && isReady);
                Rect r = ApplyHoverTransform(baseR, hov, 3f, 2f);

                GUI.enabled = prevEn && isReady;
                bool clicked = GUI.Button(r, GUIContent.none, _btnDarkStyle);
                GUI.enabled = prevEn;

                if (clicked)
                {
                    TriggerSuperPower(sp.Id);
                    SpawnHudBloodBurst(r, 8);
                }

                // Cadre gothique du slot
                if (isActive)
                {
                    float pulse = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 10f);
                    GUI.color = Color.Lerp(Color.white, accent, 0.35f + 0.35f * pulse);
                }
                else if (isReady)
                {
                    GUI.color = Color.Lerp(Color.white, accent, 0.16f);
                }
                else
                {
                    GUI.color = new Color(0.42f, 0.36f, 0.46f, 0.85f);
                }

                if (_hudSlotTex != null) GUI.DrawTexture(r, _hudSlotTex);

                // Icone pixel-art 16x16 centree et mise a l'echelle proprement
                Texture2D icon = PixelSpriteFactory.GetUiIcon(sp.IconKey);
                if (icon != null)
                {
                    float iconGrow = hov * 3f + (isActive ? Mathf.Sin(Time.unscaledTime * 9f) * 1.5f : 0f);
                    float iconS = 28f + iconGrow;
                    GUI.color = isCooling ? new Color(0.55f, 0.50f, 0.62f, 0.82f) : Color.white;
                    GUI.DrawTexture(new Rect(r.x + (r.width - iconS) * 0.5f, r.y + 8f - iconGrow * 0.5f, iconS, iconS), icon);
                }

                // Survol sanglant gothique
                if (hov > 0.01f)
                    DrawBloodyHoverOverlay(r, hov, true);

                if (isActive)
                {
                    float pulse = 0.60f + 0.40f * Mathf.Sin(Time.unscaledTime * 11f);
                    // Halo exterieur pulsant
                    GUI.color = new Color(accent.r, accent.g, accent.b, 0.28f * pulse);
                    GUI.DrawTexture(new Rect(r.x - 3f, r.y - 3f, r.width + 6f, r.height + 6f), _whiteTex);

                    // Bordure coloree pulsante (2px)
                    GUI.color = Color.Lerp(accent, Color.white, 0.22f * pulse);
                    GUI.DrawTexture(new Rect(r.x, r.y, r.width, 2f), _whiteTex);
                    GUI.DrawTexture(new Rect(r.x, r.yMax - 2f, r.width, 2f), _whiteTex);
                    GUI.DrawTexture(new Rect(r.x, r.y, 2f, r.height), _whiteTex);
                    GUI.DrawTexture(new Rect(r.xMax - 2f, r.y, 2f, r.height), _whiteTex);

                    // Barre de duree restante lumineuse en haut du slot
                    float durFrac = Mathf.Clamp01(timeLeft / maxDur);
                    Rect barBg = new Rect(r.x + 4f, r.y + 3f, r.width - 8f, 4f);
                    GUI.color = new Color(0.05f, 0.01f, 0.07f, 0.90f);
                    GUI.DrawTexture(barBg, _whiteTex);
                    GUI.color = Color.Lerp(accent, Color.white, 0.30f);
                    GUI.DrawTexture(new Rect(barBg.x, barBg.y, barBg.width * durFrac, barBg.height), _whiteTex);

                    // Compte a rebours actif bien lisible en bas du slot
                    Rect timerBg = new Rect(r.x + 3f, r.yMax - 18f, r.width - 6f, 15f);
                    GUI.color = new Color(0.05f, 0.01f, 0.07f, 0.84f);
                    GUI.DrawTexture(timerBg, _whiteTex);
                    GUI.color = Color.Lerp(accent, Color.white, 0.45f);
                    GUI.Label(new Rect(r.x, r.yMax - 19f, r.width, 17f), timeLeft.ToString("0.0") + "s", _keyStyle);
                }
                else if (isCooling)
                {
                    // Voile sombre proportionnel au temps de recharge restant
                    float cdRatio = Mathf.Clamp01(cdLeft / maxCd);
                    float sweepH = (r.height - 6f) * cdRatio;
                    GUI.color = new Color(0.04f, 0.01f, 0.06f, 0.76f);
                    GUI.DrawTexture(new Rect(r.x + 3f, r.yMax - 3f - sweepH, r.width - 6f, sweepH), _whiteTex);

                    // Decompte lisible au centre
                    GUI.color = GameCatalog.Hex("#ff9eb2");
                    GUI.Label(new Rect(r.x, r.y + 13f, r.width, 22f), FormatSuperCooldown(cdLeft), _centerBoldStyle);

                    // Rappel touche discret en bas
                    GUI.color = new Color(0.70f, 0.62f, 0.72f, 0.65f);
                    GUI.Label(new Rect(r.x, r.yMax - 16f, r.width, 15f), GetSuperPowerKeyHint(i), _keyStyle);
                }
                else
                {
                    // Etat pret : liseret d'accent lumineux + rappel de touche
                    float readyPulse = 0.78f + 0.22f * Mathf.Sin(Time.unscaledTime * 4.5f + i * 1.1f);
                    GUI.color = new Color(accent.r, accent.g, accent.b, readyPulse);
                    GUI.DrawTexture(new Rect(r.x + 1f, r.y + 1f, r.width - 2f, 1.5f), _whiteTex);
                    GUI.DrawTexture(new Rect(r.x + 1f, r.yMax - 2.5f, r.width - 2f, 1.5f), _whiteTex);
                    GUI.DrawTexture(new Rect(r.x + 1f, r.y + 1f, 1.5f, r.height - 2f), _whiteTex);
                    GUI.DrawTexture(new Rect(r.xMax - 2.5f, r.y + 1f, 1.5f, r.height - 2f), _whiteTex);

                    GUI.color = hov > 0.1f ? Color.white : Color.Lerp(accent, Color.white, 0.45f);
                    GUI.Label(new Rect(r.x, r.yMax - 17f, r.width, 16f), GetSuperPowerKeyHint(i), _keyStyle);
                }
            }

            GUI.color = prevCol;
            GUI.enabled = prevEn;
        }

        private void DrawSuperSectionHeader(string title, string rightHint, Color accent)
        {
            GUILayout.BeginHorizontal();
            Color prev = GUI.color;
            GUI.color = accent;
            GUILayout.Label(title, _boldStyle);
            if (!string.IsNullOrEmpty(rightHint))
            {
                GUILayout.FlexibleSpace();
                GUI.color = GameCatalog.Hex("#d4b4be");
                GUILayout.Label(rightHint, _smallStyle);
            }
            GUI.color = prev;
            GUILayout.EndHorizontal();

            Rect lineR = GUILayoutUtility.GetRect(40f, 6f, GUILayout.ExpandWidth(true));
            if (Event.current != null && Event.current.type == EventType.Repaint)
                DrawSarcophagusDivider(lineR, true);
            GUILayout.Space(4);
        }

        private static string GetPowerEvolutionPrereqLabel(PowerEvolutionDef evo)
        {
            if (evo == null) return "";
            if (evo.RequiresUpgradeId == "bat_dash")
                return CrimsonLoc.Pick("Requis : Bat Dash", "Required: Bat Dash", "Requerido: Bat Dash");
            if (evo.RequiresUpgradeId == "charm_pulse")
                return CrimsonLoc.Pick("Requis : Baiser de Charme", "Required: Charm Kiss", "Requerido: Beso de Encanto");
            return CrimsonLoc.Pick("Prerequis manquant", "Prerequisite missing", "Prerrequisito faltante");
        }

        // Section integree au bas de BOUTIQUE -> POUVOIRS : Evolutions + Super Pouvoirs actifs [1/2/3]
        private void DrawShopSuperSection()
        {
            int curRank = CrimsonBalance.CalcVampireRank(_state);
            bool anyOwned = HasAnySuperPowerOwned();
            if (!anyOwned)
            {
                for (int i = 0; i < GameCatalog.PowerEvolutions.Length; i++)
                {
                    if (IsPowerEvolutionOwned(GameCatalog.PowerEvolutions[i].Id))
                    {
                        anyOwned = true;
                        break;
                    }
                }
            }

            // Au Rang 1, evite d'encombrer la liste avec 5 cartes verrouillees
            if (curRank < 2 && !anyOwned)
            {
                GUILayout.BeginVertical(_cardStyle);
                Color prevL = GUI.color;
                GUI.color = GameCatalog.Hex("#c084fc");
                GUILayout.Label(CrimsonLoc.Pick("EVOLUTIONS & SUPER POUVOIRS (RANG 2+)", "EVOLUTIONS & SUPER POWERS (RANK 2+)", "EVOLUCIONES Y SUPER PODERES (RANGO 2+)"), _boldStyle);
                GUI.color = GameCatalog.Hex("#c9bac5");
                GUILayout.Label(CrimsonLoc.Pick(
                    "Achete 7 ameliorations pour passer Rang 2 et debloquer les pouvoirs avances.",
                    "Buy 7 upgrades to reach Rank 2 and unlock advanced powers.",
                    "Compra 7 mejoras para subir a Rango 2 y desbloquear poderes avanzados."), _smallStyle);
                GUI.color = prevL;
                GUILayout.EndVertical();
                return;
            }

            // Section 1 : Evolutions de Pouvoirs
            DrawSuperSectionHeader(
                T("EVOLUTIONS DE POUVOIRS"),
                null,
                GameCatalog.Hex("#c084fc"));

            for (int i = 0; i < GameCatalog.PowerEvolutions.Length; i++)
            {
                PowerEvolutionDef evo = GameCatalog.PowerEvolutions[i];
                bool owned = IsPowerEvolutionOwned(evo.Id);
                bool rankOk = CrimsonBalance.IsRankUnlocked(_state, evo.RequiredRank);
                bool prereqOk = IsPowerEvolutionPrereqMet(evo);
                bool canBuy = !owned && rankOk && prereqOk && _state.blood >= evo.Cost;
                bool locked = !owned && (!rankOk || !prereqOk);

                string priceTxt;
                if (owned)
                    priceTxt = T("ACTIF");
                else if (!rankOk)
                    priceTxt = CrimsonLoc.Pick($"RANG {evo.RequiredRank}", $"RANK {evo.RequiredRank}", $"RANGO {evo.RequiredRank}");
                else if (!prereqOk)
                    priceTxt = CrimsonLoc.Pick("VERR.", "LOCKED", "BLOQ.");
                else
                    priceTxt = GameCatalog.FormatNumber(evo.Cost);

                if (DrawUnifiedUpgradeCard(new UpgradeCardSpec
                {
                    Id = "evo_" + evo.Id,
                    IconKey = evo.IconKey,
                    Title = T(evo.Name),
                    RoleColor = GameCatalog.Hex(evo.AccentHex),
                    Badges = GetPowerEvolutionBadges(evo),
                    Tagline = GetSimpleUpgradeTagline(evo.Id),
                    LockReason = (!owned && rankOk && !prereqOk) ? GetPowerEvolutionPrereqLabel(evo) : null,
                    RequiredRank = evo.RequiredRank,
                    CanBuy = canBuy,
                    IsDone = owned,
                    IsLocked = locked,
                    IsGoldStyle = true,
                    CurrencyIconKey = "blood",
                    CurrencyLabel = T("Sang"),
                    PriceText = priceTxt,
                    CostProgress01 = (float)(_state.blood / Math.Max(1.0, evo.Cost))
                }))
                    BuyPowerEvolution(evo);
            }

            GUILayout.Space(6);

            // Section 2 : Super Pouvoirs
            string superKeysHint = _usingGamepad ? "UP / RGT / LFT" : "[1] / [2] / [3]";
            DrawSuperSectionHeader(
                T("SUPER POUVOIRS"),
                superKeysHint,
                GameCatalog.Hex("#ff2a55"));

            for (int i = 0; i < GameCatalog.SuperPowers.Length; i++)
            {
                SuperPowerDef sp = GameCatalog.SuperPowers[i];
                bool owned = IsSuperPowerOwned(sp.Id);
                bool rankOk = CrimsonBalance.IsRankUnlocked(_state, sp.RequiredRank);
                bool canBuy = !owned && rankOk && _state.blood >= sp.Cost;
                bool locked = !owned && !rankOk;
                string keyTag = GetSuperPowerKeyHint(i);

                string priceTxt;
                if (owned)
                    priceTxt = $"{CrimsonLoc.Pick("PRET", "READY", "LISTO")} {keyTag}";
                else if (!rankOk)
                    priceTxt = CrimsonLoc.Pick($"RANG {sp.RequiredRank}", $"RANK {sp.RequiredRank}", $"RANGO {sp.RequiredRank}");
                else
                    priceTxt = GameCatalog.FormatNumber(sp.Cost);

                if (DrawUnifiedUpgradeCard(new UpgradeCardSpec
                {
                    Id = "sp_" + sp.Id,
                    IconKey = sp.IconKey,
                    Title = $"{T(sp.Name)}  {keyTag}",
                    RoleColor = GameCatalog.Hex(sp.AccentHex),
                    Badges = GetSuperPowerBadges(sp),
                    Tagline = GetSimpleUpgradeTagline(sp.Id),
                    RequiredRank = sp.RequiredRank,
                    CanBuy = canBuy,
                    IsDone = owned,
                    IsLocked = locked,
                    IsGoldStyle = true,
                    CurrencyIconKey = "blood",
                    CurrencyLabel = T("Sang"),
                    PriceText = priceTxt,
                    CostProgress01 = (float)(_state.blood / Math.Max(1.0, sp.Cost))
                }))
                    BuySuperPower(sp);
            }
        }
    }
}

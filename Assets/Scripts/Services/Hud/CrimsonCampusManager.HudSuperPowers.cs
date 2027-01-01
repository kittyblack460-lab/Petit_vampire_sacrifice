using System;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private GUIStyle _spTileLabelStyle;
        private GUIStyle _spTileTimerStyle;
        private GUIStyle _spBannerTitleStyle;
        private GUIStyle _spEquipBadgeTopStyle;
        private GUIStyle _spEquipBadgeSubStyle;
        private GUIStyle _spBannerBtnStyle;

        private void EnsureSuperHudStyles()
        {
            if (_spTileLabelStyle != null || !_stylesInit) return;

            _spTileLabelStyle = new GUIStyle(_keyStyle)
            {
                fontSize = 9,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                clipping = TextClipping.Overflow,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            ApplyGothicFont(_spTileLabelStyle, _gothicBodyBoldFont, FontStyle.Bold);
            _spTileTimerStyle = new GUIStyle(_spTileLabelStyle) { fontSize = 11 };

            _spBannerTitleStyle = new GUIStyle(_keyStyle)
            {
                fontSize = 10,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                clipping = TextClipping.Clip,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            ApplyGothicFont(_spBannerTitleStyle, _gothicBodyBoldFont, FontStyle.Bold);

            _spEquipBadgeTopStyle = new GUIStyle(_priceBtnStyle ?? _boldStyle)
            {
                fontSize = 12,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                clipping = TextClipping.Clip,
                padding = new RectOffset(1, 1, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };

            _spEquipBadgeSubStyle = new GUIStyle(_keyStyle)
            {
                fontSize = 10,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                clipping = TextClipping.Clip,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            ApplyGothicFont(_spEquipBadgeSubStyle, _gothicBodyBoldFont, FontStyle.Bold);

            _spBannerBtnStyle = new GUIStyle(_keyStyle)
            {
                fontSize = 10,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                clipping = TextClipping.Clip,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            ApplyGothicFont(_spBannerBtnStyle, _gothicBodyBoldFont, FontStyle.Bold);
        }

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

        private SuperPowerDef ResolveEquippedSuperPower()
        {
            string eqId = GetEquippedSuperPowerId();
            SuperPowerDef def = FindSuperPowerDef(eqId);
            if (def != null && IsSuperPowerOwned(def.Id))
                return def;

            for (int i = 0; i < GameCatalog.SuperPowers.Length; i++)
            {
                if (IsSuperPowerOwned(GameCatalog.SuperPowers[i].Id))
                    return GameCatalog.SuperPowers[i];
            }
            return null;
        }

        private string GetSuperPowerActivateKeyRaw()
        {
            return _usingGamepad ? CrimsonGamepadLabels.West() : "X";
        }

        private string GetSuperPowerActivateKeyHint()
        {
            return $"[{GetSuperPowerActivateKeyRaw()}]";
        }

        private static string FormatSuperCooldown(float seconds)
        {
            int total = Mathf.Max(1, Mathf.CeilToInt(seconds));
            if (total >= 60)
                return $"{total / 60}:{total % 60:00}";
            return $"{total}s";
        }

        private void DrawRectOutline(Rect r, float thickness)
        {
            if (_whiteTex == null) return;
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, thickness), _whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.yMax - thickness, r.width, thickness), _whiteTex);
            GUI.DrawTexture(new Rect(r.x, r.y, thickness, r.height), _whiteTex);
            GUI.DrawTexture(new Rect(r.xMax - thickness, r.y, thickness, r.height), _whiteTex);
        }

        private void DrawSuperSectionHeader(string title, string rightHint, Color accent)
        {
            GUILayout.BeginHorizontal();
            Color prev = GUI.color;
            GUI.color = accent;
            GUILayout.Label(title, GrimoireStyle(_boldStyle, 23));
            if (!string.IsNullOrEmpty(rightHint))
            {
                GUILayout.FlexibleSpace();
                GUI.color = GameCatalog.Hex("#d4b4be");
                GUILayout.Label(rightHint, GrimoireStyle(_smallStyle, 21));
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

        private void DrawEquippedSuperPowerBanner(float curCooldownSec)
        {
            EnsureSuperHudStyles();
            SuperPowerDef equipped = ResolveEquippedSuperPower();
            if (equipped == null) return;

            bool isRepaint = Event.current != null && Event.current.type == EventType.Repaint;
            bool isAnyActive = IsAnySuperPowerActive();
            int ownedCount = CountOwnedSuperPowers();
            int totalCount = GameCatalog.SuperPowers.Length;
            Color eqAccent = GameCatalog.Hex(equipped.AccentHex);
            string keyHint = GetSuperPowerActivateKeyHint();

            GUILayout.BeginVertical(_cardStyle);

            // Ligne 1 : Titre bandeau + compteur 1/3..3/3 + recharge actuelle
            GUILayout.BeginHorizontal();
            Rect hdrR = GUILayoutUtility.GetRect(120f, 16f, GUILayout.ExpandWidth(true));
            if (isRepaint)
            {
                string leftTitle = CrimsonLoc.Pick6(
                    $"POUVOIR EQUIPE {keyHint}",
                    $"EQUIPPED POWER {keyHint}",
                    $"PODER EQUIPADO {keyHint}",
                    $"AUSGERUSTETE KRAFT {keyHint}",
                    $"POTERE EQUIPAGGIATO {keyHint}",
                    $"PODER EQUIPADO {keyHint}");
                DrawShadowedLabel(hdrR, leftTitle, _spBannerTitleStyle ?? _keyStyle, GameCatalog.Hex("#fde047"), 0.85f);
            }
            string rightMeta = $"{ownedCount}/{totalCount}  |  {FormatSuperCooldown(curCooldownSec)}";
            Color prevC = GUI.color;
            GUI.color = GameCatalog.Hex("#d4b4be");
            GUILayout.Label(rightMeta, _keyStyle, GUILayout.ExpandWidth(false));
            GUI.color = prevC;
            GUILayout.EndHorizontal();

            // Ligne 2 : Resume du pouvoir equipe (icone + nom + statut)
            GUILayout.BeginHorizontal();
            Rect eqIconR = GUILayoutUtility.GetRect(22f, 22f, GUILayout.Width(22f), GUILayout.Height(22f));
            if (isRepaint)
            {
                Texture2D eqIc = PixelSpriteFactory.GetUiIcon(equipped.IconKey);
                if (eqIc != null)
                {
                    GUI.color = Color.white;
                    GUI.DrawTexture(eqIconR, eqIc);
                }
            }
            GUILayout.Space(4f);
            Rect eqNameR = GUILayoutUtility.GetRect(100f, 22f, GUILayout.ExpandWidth(true));
            if (isRepaint)
            {
                float cdLeft = GetSharedSuperPowerCooldownLeft();
                float timeLeft = GetSuperPowerTimeLeft(equipped.Id);
                string statusTxt;
                if (timeLeft > 0.01f)
                    statusTxt = $"{T(equipped.Name)}  ({timeLeft:0.0}s)";
                else if (cdLeft > 0.01f)
                    statusTxt = $"{T(equipped.Name)}  ({FormatSuperCooldown(cdLeft)})";
                else
                    statusTxt = $"{T(equipped.Name)}  -  {CrimsonLoc.Pick("PRET", "READY", "LISTO")}";
                DrawShadowedLabel(eqNameR, statusTxt, _cardTitleStyle, Color.Lerp(eqAccent, Color.white, 0.35f), 0.85f);
            }
            GUILayout.EndHorizontal();

            // Ligne 3 : Boutons compacts 1-clic de tous les pouvoirs possedes
            GUILayout.Space(3f);
            GUILayout.BeginHorizontal();
            for (int i = 0; i < GameCatalog.SuperPowers.Length; i++)
            {
                SuperPowerDef sp = GameCatalog.SuperPowers[i];
                if (!IsSuperPowerOwned(sp.Id)) continue;

                bool isEq = IsSuperPowerEquipped(sp.Id);
                bool canSwitch = !isEq && !isAnyActive;
                Color spCol = GameCatalog.Hex(sp.AccentHex);

                bool prevEn = GUI.enabled;
                GUI.enabled = prevEn && canSwitch;
                bool clicked = GUILayout.Button(GUIContent.none, isEq ? _btnGoldStyle : _btnDarkStyle, GUILayout.Height(24f), GUILayout.ExpandWidth(true));
                GUI.enabled = prevEn;

                Rect bR = GUILayoutUtility.GetLastRect();
                float hov = TrackHudHover("sp_banner_sw_" + sp.Id, bR, canSwitch, false);
                if (clicked)
                    EquipSuperPower(sp.Id);

                if (isRepaint && bR.width > 8f)
                {
                    if (isEq)
                    {
                        GUI.color = Color.Lerp(GameCatalog.Hex("#f59e0b"), GameCatalog.Hex("#fef08a"), 0.55f);
                        DrawRectOutline(bR, 1.5f);
                    }
                    else if (hov > 0.01f && canSwitch)
                    {
                        DrawCleanHoverOverlay(bR, hov, spCol);
                    }

                    Texture2D ic = PixelSpriteFactory.GetUiIcon(sp.IconKey);
                    float textOffsetX = 6f;
                    if (ic != null)
                    {
                        GUI.color = isEq ? Color.white : new Color(0.84f, 0.80f, 0.90f, isAnyActive ? 0.48f : 0.88f);
                        GUI.DrawTexture(new Rect(bR.x + 5f, bR.y + (bR.height - 14f) * 0.5f, 14f, 14f), ic);
                        textOffsetX = 22f;
                    }

                    Color txtCol = isEq
                        ? GameCatalog.Hex("#fff9db")
                        : (isAnyActive ? new Color(0.62f, 0.58f, 0.66f, 0.65f) : Color.Lerp(spCol, Color.white, 0.45f));
                    DrawShadowedLabel(
                        new Rect(bR.x + textOffsetX, bR.y, Mathf.Max(20f, bR.width - textOffsetX - 4f), bR.height),
                        T(sp.Name),
                        _spBannerBtnStyle ?? _keyStyle,
                        txtCol,
                        0.82f);
                    GUI.color = prevC;
                }

                RegisterSuperPowerHoverCandidate(sp.Id, bR, false);
            }
            GUILayout.EndHorizontal();

            GUILayout.EndVertical();

            Rect bannerR = GUILayoutUtility.GetLastRect();
            if (isRepaint && bannerR.height > 4f)
            {
                Color prevS = GUI.color;
                GUI.color = new Color(eqAccent.r, eqAccent.g, eqAccent.b, 0.92f);
                GUI.DrawTexture(new Rect(bannerR.x + 2f, bannerR.y + 3f, 3.5f, bannerR.height - 6f), _whiteTex);
                GUI.color = new Color(0.96f, 0.80f, 0.36f, 0.52f);
                DrawRectOutline(bannerR, 1f);
                GUI.color = prevS;
            }

            GUILayout.Space(5f);
        }

        private void DrawOwnedSuperPowerCard(SuperPowerDef sp, bool isEquipped, float curCooldownSec)
        {
            if (_touchMode)
            {
                bool active = IsAnySuperPowerActive();
                float timeLeft = isEquipped ? GetSuperPowerTimeLeft(sp.Id) : 0f;
                float recharge = isEquipped ? GetSharedSuperPowerCooldownLeft() : 0f;
                string status = isEquipped ? T("EQUIPE") : T("EQUIPER");
                if (timeLeft > 0.01f) status += $"\n{timeLeft:0.0}s";
                else if (recharge > 0.01f) status += "\n" + FormatSuperCooldown(recharge);
                bool selected = DrawUnifiedUpgradeCard(new UpgradeCardSpec
                {
                    Id = "equip_" + sp.Id,
                    Title = T(sp.Name),
                    IconKey = sp.IconKey,
                    RoleColor = GameCatalog.Hex(sp.AccentHex),
                    Badges = GetSuperPowerBadges(sp, curCooldownSec),
                    Tagline = GetSimpleUpgradeTagline(sp.Id),
                    CanBuy = !isEquipped && !active,
                    IsDone = isEquipped,
                    IsLocked = !isEquipped && active,
                    PriceText = status
                });
                if (selected) QueueGrimoireAction(() => EquipSuperPower(sp.Id));
                return;
            }

            EnsureSuperHudStyles();
            EnsureUpgradeCardStyles();
            bool isRepaint = Event.current != null && Event.current.type == EventType.Repaint;
            bool isAnyActive = IsAnySuperPowerActive();
            Color accent = GameCatalog.Hex(sp.AccentHex);
            string keyHint = GetSuperPowerActivateKeyHint();

            int actionIdx = _grimoireFrameActionCursor;
            string hoverKey = "card_sp_owned_" + sp.Id;
            bool isSelected = IsGrimoireCardSelected(actionIdx, hoverKey, out bool isFocused);

            GUILayout.BeginVertical(isSelected ? _ucSelectedCardStyle : _ucBlackCardStyle);
            GUILayout.BeginHorizontal();
            GUILayout.Space(5f);

            Rect iconR = GUILayoutUtility.GetRect(28f, 34f, GUILayout.Width(28f), GUILayout.Height(34f));
            if (isRepaint)
            {
                Texture2D ic = PixelSpriteFactory.GetUiIcon(sp.IconKey);
                if (ic != null)
                {
                    Color oldC = GUI.color;
                    GUI.color = (isEquipped || isSelected) ? Color.white : new Color(0.86f, 0.82f, 0.90f, 0.92f);
                    GUI.DrawTexture(new Rect(iconR.x, iconR.y + 3f, 28f, 28f), ic);
                    GUI.color = oldC;
                }
            }

            GUILayout.Space(4f);
            GUILayout.BeginVertical();

            Rect hdrR = GUILayoutUtility.GetRect(86f, 19f, GUILayout.ExpandWidth(true));
            if (isRepaint)
            {
                string titleTxt = isEquipped ? $"{T(sp.Name)}  {keyHint}" : T(sp.Name);
                Color titleCol = (isEquipped || isSelected) ? GameCatalog.Hex("#fff7f4") : GameCatalog.Hex("#e0d6dc");
                DrawShadowedLabel(hdrR, titleTxt, _cardTitleStyle, titleCol, 0.88f);
            }

            DrawUpgradeStatBadges(GetSuperPowerBadges(sp, curCooldownSec), 94f);

            string tagline = GetSimpleUpgradeTagline(sp.Id);
            if (!string.IsNullOrEmpty(tagline))
            {
                Color prevTag = GUI.color;
                GUI.color = (isEquipped || isSelected) ? GameCatalog.Hex("#ebe0e4") : GameCatalog.Hex("#b8aeb6");
                GUILayout.Label(tagline, _cardSubStyle);
                GUI.color = prevTag;
            }

            GUILayout.EndVertical();

            GUILayout.Space(4f);
            bool canEquipClick = !isEquipped && !isAnyActive;
            GUIStyle btnStyle = isSelected ? _ucSelectedBtnStyle : _ucBlackBtnStyle;
            bool clicked = DrawGrimoireActionButton(
                "equip_sp_" + sp.Id,
                "",
                btnStyle,
                canEquipClick,
                false,
                false,
                true,
                GUILayout.Width(92f),
                GUILayout.Height(40f));
            Rect btnR = GUILayoutUtility.GetLastRect();

            if (clicked && canEquipClick)
            {
                string spId = sp.Id;
                QueueGrimoireAction(() => EquipSuperPower(spId));
            }

            if (isRepaint)
            {
                Color prevB = GUI.color;
                if (isEquipped)
                {
                    string topLbl = CrimsonLoc.Pick("EQUIPE", "EQUIPPED", "EQUIPADO");
                    DrawShadowedLabel(new Rect(btnR.x + 2f, btnR.y + 4f, btnR.width - 4f, 17f), topLbl, _spEquipBadgeTopStyle, GameCatalog.Hex("#f5dce0"), 0.90f);
                    DrawShadowedLabel(new Rect(btnR.x + 2f, btnR.y + 21f, btnR.width - 4f, 15f), keyHint, _spEquipBadgeSubStyle, Color.Lerp(accent, Color.white, 0.55f), 0.85f);
                }
                else
                {
                    Color eqCol = canEquipClick ? GameCatalog.Hex("#fff6f2") : GameCatalog.Hex("#9c92a2");
                    DrawShadowedLabel(new Rect(btnR.x + 2f, btnR.y + 5f, btnR.width - 4f, 18f), T("EQUIPER"), _spEquipBadgeTopStyle, eqCol, 0.90f);
                    string sub = isAnyActive
                        ? CrimsonLoc.Pick("ACTIF...", "ACTIVE...", "ACTIVO...")
                        : keyHint;
                    DrawShadowedLabel(new Rect(btnR.x + 2f, btnR.y + 22f, btnR.width - 4f, 14f), sub, _spEquipBadgeSubStyle, GameCatalog.Hex("#d4c6d0"), 0.82f);
                }
                GUI.color = prevB;
            }

            GUILayout.EndHorizontal();
            GUILayout.EndVertical();

            Rect cardR = GUILayoutUtility.GetLastRect();
            if (isRepaint && cardR.height > 4f && isSelected)
            {
                DrawGrimoireCardFocusHighlight(cardR);
            }

            bool cardInView = Event.current != null && IsGrimoirePointInViewport(Event.current.mousePosition);
            TrackHudHover(hoverKey, cardR, cardInView, false);

            RegisterSuperPowerHoverCandidate(sp.Id, cardR, isFocused);
            GUILayout.Space(4f);
        }

        // Section integree au bas de BOUTIQUE -> POUVOIRS : Evolutions + Super Pouvoirs [X]
        private void DrawShopSuperSection()
        {
            int curRank = CrimsonBalance.CalcVampireRank(_state);
            bool anyOwned = HasAnySuperPowerOwned();
            if (!anyOwned)
            {
                for (int i = 0; i < GameCatalog.PowerEvolutions.Length; i++)
                {
                    if (IsShopEvolutionVisible(GameCatalog.PowerEvolutions[i]) && IsPowerEvolutionOwned(GameCatalog.PowerEvolutions[i].Id))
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
                GUILayout.Label(CrimsonLoc.Pick("EVOLUTIONS & SUPER POUVOIRS (RANG 2+)", "EVOLUTIONS & SUPER POWERS (RANK 2+)", "EVOLUCIONES Y SUPER PODERES (RANGO 2+)"), GrimoireStyle(_boldStyle, 23));
                GUI.color = GameCatalog.Hex("#c9bac5");
                GUILayout.Label(CrimsonLoc.Pick(
                    "Achete 7 ameliorations pour passer Rang 2 et debloquer les pouvoirs avances.",
                    "Buy 7 upgrades to reach Rank 2 and unlock advanced powers.",
                    "Compra 7 mejoras para subir a Rango 2 y desbloquear poderes avanzados."), GrimoireStyle(_smallStyle, 21));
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
                if (!IsShopEvolutionVisible(evo)) continue;
                bool owned = IsPowerEvolutionOwned(evo.Id);
                bool rankOk = CrimsonBalance.IsRankUnlocked(_state, evo.RequiredRank);
                bool prereqOk = IsPowerEvolutionPrereqMet(evo);
                bool canBuy = !owned && rankOk && prereqOk && _state.blood >= evo.Cost;
                bool locked = !owned && (!rankOk || !prereqOk);

                string priceTxt;
                if (owned)
                    priceTxt = T("ACTIF");
                else if (!rankOk)
                    priceTxt = CrimsonLoc.Pick6($"RANG {evo.RequiredRank}", $"RANK {evo.RequiredRank}", $"RANGO {evo.RequiredRank}", $"RANG {evo.RequiredRank}", $"RANGO {evo.RequiredRank}", $"RANK {evo.RequiredRank}");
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
                {
                    PowerEvolutionDef capturedEvo = evo;
                    QueueGrimoireAction(() => BuyPowerEvolution(capturedEvo));
                }
            }

            GUILayout.Space(6);

            // Section 2 : Super Pouvoirs (1 pouvoir equipe declenche par [X])
            float curCd = CrimsonBalance.CalcSuperPowerCooldown(_state);
            string cdHint = $"{GetSuperPowerActivateKeyHint()}  |  {CrimsonLoc.Pick("Recharge", "Cooldown", "Recarga")} : {FormatSuperCooldown(curCd)}";
            DrawSuperSectionHeader(
                T("SUPER POUVOIRS"),
                _touchMode ? FormatSuperCooldown(curCd) : cdHint,
                GameCatalog.Hex("#38bdf8"));

            if (!_touchMode && HasAnySuperPowerOwned())
                DrawEquippedSuperPowerBanner(curCd);

            for (int i = 0; i < GameCatalog.SuperPowers.Length; i++)
            {
                SuperPowerDef sp = GameCatalog.SuperPowers[i];
                bool owned = IsSuperPowerOwned(sp.Id);
                if (owned)
                {
                    DrawOwnedSuperPowerCard(sp, IsSuperPowerEquipped(sp.Id), curCd);
                    continue;
                }

                bool rankOk = CrimsonBalance.IsRankUnlocked(_state, sp.RequiredRank);
                bool canBuy = rankOk && _state.blood >= sp.Cost;
                bool locked = !rankOk;

                string priceTxt = !rankOk
                    ? CrimsonLoc.Pick6($"RANG {sp.RequiredRank}", $"RANK {sp.RequiredRank}", $"RANGO {sp.RequiredRank}", $"RANG {sp.RequiredRank}", $"RANGO {sp.RequiredRank}", $"RANK {sp.RequiredRank}")
                    : GameCatalog.FormatNumber(sp.Cost);

                int spActionIdx = _grimoireFrameActionCursor;
                bool spFocused = (_usingGamepad || _grimoireKeyboardFocus) && _drawerOpen && spActionIdx == _grimoireFocusIdx;

                GUILayout.BeginVertical();
                bool bought = DrawUnifiedUpgradeCard(new UpgradeCardSpec
                {
                    Id = "sp_" + sp.Id,
                    IconKey = sp.IconKey,
                    Title = T(sp.Name),
                    RoleColor = GameCatalog.Hex(sp.AccentHex),
                    Badges = GetSuperPowerBadges(sp, curCd),
                    Tagline = GetSimpleUpgradeTagline(sp.Id),
                    RequiredRank = sp.RequiredRank,
                    CanBuy = canBuy,
                    IsDone = false,
                    IsLocked = locked,
                    IsGoldStyle = true,
                    CurrencyIconKey = "blood",
                    CurrencyLabel = T("Sang"),
                    PriceText = priceTxt,
                    CostProgress01 = (float)(_state.blood / Math.Max(1.0, sp.Cost))
                });
                GUILayout.EndVertical();

                Rect cardR = GUILayoutUtility.GetLastRect();
                if (!_touchMode) RegisterSuperPowerHoverCandidate(sp.Id, cardR, spFocused);

                if (bought)
                {
                    SuperPowerDef capturedSp = sp;
                    QueueGrimoireAction(() => BuySuperPower(capturedSp));
                }
            }
        }
    }
}

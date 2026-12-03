using System;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private const float SuperSlotSize = 58f;
        private const float SuperMiniSize = 28f;
        private const float SuperMiniGap = 4f;
        private const float SuperSlotToListGap = 8f;
        private const float SuperMiniLabelH = 14f;

        private GUIStyle _spMiniLabelStyle;
        private GUIStyle _spBannerTitleStyle;
        private GUIStyle _spEquipBadgeTopStyle;
        private GUIStyle _spEquipBadgeSubStyle;
        private GUIStyle _spBannerBtnStyle;

        private void EnsureSuperHudStyles()
        {
            if (_spMiniLabelStyle != null || !_stylesInit) return;

            _spMiniLabelStyle = new GUIStyle(_keyStyle)
            {
                fontSize = 9,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                clipping = TextClipping.Clip,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            ApplyGothicFont(_spMiniLabelStyle, _gothicBodyBoldFont, FontStyle.Bold);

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

        private void ComputeSuperPowersDockLayout(out Rect slotRect, out Rect listRect, out Rect totalRect)
        {
            slotRect = Rect.zero;
            listRect = Rect.zero;
            totalRect = Rect.zero;

            if (_state == null || !HasAnySuperPowerOwned()) return;
            int ownedCount = CountOwnedSuperPowers();
            if (ownedCount <= 0) return;

            Rect dock = GetBottomDockRect();
            float tilesW = ownedCount * SuperMiniSize + (ownedCount - 1) * SuperMiniGap;
            float listW = Mathf.Max(48f, tilesW);
            float listH = SuperMiniLabelH + 2f + SuperMiniSize;

            float horizW = SuperSlotSize + SuperSlotToListGap + listW;
            float drawerEase = EaseOutCubic(_drawerAnimT);
            float availRight = UiW - GetDrawerWidth() * drawerEase - 14f;

            // 1. Position preferee : a droite du dock principal (slot [X] + mini-liste a droite)
            float rightX = dock.xMax + 14f;
            float alignedSlotY = dock.y + 15f + (64f - SuperSlotSize);
            if (rightX + horizW <= availRight)
            {
                slotRect = new Rect(rightX, alignedSlotY, SuperSlotSize, SuperSlotSize);
                listRect = new Rect(slotRect.xMax + SuperSlotToListGap, slotRect.yMax - listH, listW, listH);
                totalRect = new Rect(rightX, alignedSlotY, horizW, SuperSlotSize);
                return;
            }

            // 2. Repli compact a droite du dock : mini-liste au-dessus du slot [X]
            float stackedW = Mathf.Max(SuperSlotSize, listW);
            float stackedH = listH + 4f + SuperSlotSize;
            if (rightX + stackedW <= availRight && alignedSlotY - listH - 4f >= 14f)
            {
                slotRect = new Rect(rightX, alignedSlotY, SuperSlotSize, SuperSlotSize);
                listRect = new Rect(rightX, alignedSlotY - listH - 4f, listW, listH);
                totalRect = new Rect(rightX, listRect.y, stackedW, stackedH);
                return;
            }

            // 3. Repli centre au-dessus du dock (ecran etroit ou Grimoire ouvert)
            float maxLeft = Mathf.Max(14f, availRight - horizW);
            float fallbackX = Mathf.Clamp(dock.center.x - horizW * 0.5f, 14f, maxLeft);
            float extraLift = 10f;
            if (ShouldShowUpgradeIncentive())
                extraLift = (_state.moonTimeLeft > 0f || IsAltarBottomPillVisible()) ? 84f : 64f;
            else if (_state.moonTimeLeft > 0f)
                extraLift = 24f;

            float fallbackY = Mathf.Max(14f, dock.y - SuperSlotSize - extraLift);
            slotRect = new Rect(fallbackX, fallbackY, SuperSlotSize, SuperSlotSize);
            listRect = new Rect(slotRect.xMax + SuperSlotToListGap, slotRect.yMax - listH, listW, listH);
            totalRect = new Rect(fallbackX, fallbackY, horizW, SuperSlotSize);
        }

        private Rect GetSuperPowersDockRect()
        {
            ComputeSuperPowersDockLayout(out _, out _, out Rect totalRect);
            return totalRect;
        }

        private void DrawSuperPowersDock()
        {
            if (_state == null || _isDead || _showVictoryOverlay || !HasAnySuperPowerOwned()) return;

            EnsureSuperHudStyles();
            ComputeSuperPowersDockLayout(out Rect slotBase, out Rect listArea, out Rect totalArea);
            if (totalArea.width <= 1f || totalArea.height <= 1f) return;

            SuperPowerDef equipped = ResolveEquippedSuperPower();
            if (equipped == null) return;

            bool prevEn = GUI.enabled;
            Color prevCol = GUI.color;

            float timeLeft = GetSuperPowerTimeLeft(equipped.Id);
            float maxDur = Mathf.Max(0.1f, GetSuperPowerMaxDuration(equipped.Id));
            float cdLeft = GetSharedSuperPowerCooldownLeft();
            float maxCd = Mathf.Max(0.1f, GetSuperPowerMaxCooldown(equipped.Id));

            bool isActive = timeLeft > 0.01f;
            bool isAnyActive = IsAnySuperPowerActive();
            bool isCooling = !isActive && cdLeft > 0.01f;
            bool isReady = !isActive && !isCooling && !isAnyActive;
            Color accent = GameCatalog.Hex(equipped.AccentHex);
            string keyHint = GetSuperPowerActivateKeyHint();

            // 1. Slot principal [X] (58x58 px) du Super Pouvoir equipe
            float hov = TrackHudHover("slot_sp_equipped", slotBase, prevEn && isReady);
            Rect r = ApplyHoverTransform(slotBase, hov, 3f, 2f);

            GUI.enabled = prevEn && isReady;
            bool clicked = GUI.Button(r, GUIContent.none, _btnDarkStyle);
            GUI.enabled = prevEn;

            if (clicked)
            {
                TriggerEquippedSuperPower();
                SpawnHudBloodBurst(r, 8);
            }

            if (isActive)
            {
                float pulse = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 10f);
                GUI.color = Color.Lerp(Color.white, accent, 0.35f + 0.35f * pulse);
            }
            else if (isReady)
            {
                GUI.color = Color.Lerp(Color.white, accent, 0.18f);
            }
            else
            {
                GUI.color = new Color(0.42f, 0.36f, 0.46f, 0.85f);
            }

            if (_hudSlotTex != null) GUI.DrawTexture(r, _hudSlotTex);

            Texture2D icon = PixelSpriteFactory.GetUiIcon(equipped.IconKey);
            if (icon != null)
            {
                float iconGrow = hov * 3f + (isActive ? Mathf.Sin(Time.unscaledTime * 9f) * 1.5f : 0f);
                float iconS = 30f + iconGrow;
                GUI.color = isCooling ? new Color(0.55f, 0.50f, 0.62f, 0.82f) : Color.white;
                GUI.DrawTexture(new Rect(r.x + (r.width - iconS) * 0.5f, r.y + 8f - iconGrow * 0.5f, iconS, iconS), icon);
            }

            if (hov > 0.01f)
                DrawBloodyHoverOverlay(r, hov, true);

            if (isActive)
            {
                float pulse = 0.60f + 0.40f * Mathf.Sin(Time.unscaledTime * 11f);
                GUI.color = new Color(accent.r, accent.g, accent.b, 0.28f * pulse);
                GUI.DrawTexture(new Rect(r.x - 3f, r.y - 3f, r.width + 6f, r.height + 6f), _whiteTex);

                GUI.color = Color.Lerp(accent, Color.white, 0.22f * pulse);
                DrawRectOutline(r, 2f);

                float durFrac = Mathf.Clamp01(timeLeft / maxDur);
                Rect barBg = new Rect(r.x + 4f, r.y + 3f, r.width - 8f, 4f);
                GUI.color = new Color(0.05f, 0.01f, 0.07f, 0.90f);
                GUI.DrawTexture(barBg, _whiteTex);
                GUI.color = Color.Lerp(accent, Color.white, 0.30f);
                GUI.DrawTexture(new Rect(barBg.x, barBg.y, barBg.width * durFrac, barBg.height), _whiteTex);

                Rect timerBg = new Rect(r.x + 3f, r.yMax - 18f, r.width - 6f, 15f);
                GUI.color = new Color(0.05f, 0.01f, 0.07f, 0.84f);
                GUI.DrawTexture(timerBg, _whiteTex);
                GUI.color = Color.Lerp(accent, Color.white, 0.45f);
                GUI.Label(new Rect(r.x, r.yMax - 19f, r.width, 17f), timeLeft.ToString("0.0") + "s", _keyStyle);
            }
            else if (isCooling)
            {
                float cdRatio = Mathf.Clamp01(cdLeft / maxCd);
                float sweepH = (r.height - 6f) * cdRatio;
                GUI.color = new Color(0.04f, 0.01f, 0.06f, 0.76f);
                GUI.DrawTexture(new Rect(r.x + 3f, r.yMax - 3f - sweepH, r.width - 6f, sweepH), _whiteTex);

                GUI.color = GameCatalog.Hex("#ff9eb2");
                GUI.Label(new Rect(r.x, r.y + 14f, r.width, 22f), FormatSuperCooldown(cdLeft), _centerBoldStyle);

                GUI.color = new Color(0.70f, 0.62f, 0.72f, 0.68f);
                GUI.Label(new Rect(r.x, r.yMax - 16f, r.width, 15f), keyHint, _keyStyle);
            }
            else
            {
                float readyPulse = 0.76f + 0.24f * Mathf.Sin(Time.unscaledTime * 4.6f);
                GUI.color = new Color(accent.r, accent.g, accent.b, readyPulse);
                DrawRectOutline(new Rect(r.x + 1f, r.y + 1f, r.width - 2f, r.height - 2f), 1.5f);

                GUI.color = hov > 0.1f ? Color.white : Color.Lerp(accent, Color.white, 0.48f);
                GUI.Label(new Rect(r.x, r.yMax - 17f, r.width, 16f), keyHint, _keyStyle);
            }

            // 2. Liste compacte des pouvoirs debloques / equipe (mini-tuiles 28x28)
            DrawSuperPowerMiniList(listArea, prevEn, isAnyActive);

            GUI.color = prevCol;
            GUI.enabled = prevEn;
        }

        private void DrawSuperPowerMiniList(Rect listArea, bool prevEn, bool isAnyActive)
        {
            if (listArea.width <= 1f || listArea.height <= 1f) return;

            string eqHeader = CrimsonLoc.Pick("EQUIPE", "EQUIPPED", "EQUIPADO");
            DrawShadowedLabel(
                new Rect(listArea.x, listArea.y, listArea.width + 14f, SuperMiniLabelH),
                eqHeader,
                _spMiniLabelStyle ?? _keyStyle,
                GameCatalog.Hex("#f2cc72"),
                0.85f);

            float tileY = listArea.y + SuperMiniLabelH + 2f;
            int visIdx = 0;
            for (int i = 0; i < GameCatalog.SuperPowers.Length; i++)
            {
                SuperPowerDef sp = GameCatalog.SuperPowers[i];
                if (!IsSuperPowerOwned(sp.Id)) continue;

                Rect miniR = new Rect(
                    listArea.x + visIdx * (SuperMiniSize + SuperMiniGap),
                    tileY,
                    SuperMiniSize,
                    SuperMiniSize);
                visIdx++;

                bool isEq = IsSuperPowerEquipped(sp.Id);
                bool canSwitch = prevEn && !isEq && !isAnyActive;
                Color spAccent = GameCatalog.Hex(sp.AccentHex);

                float miniHov = TrackHudHover("slot_sp_mini_" + sp.Id, miniR, canSwitch, false);

                GUI.enabled = canSwitch;
                bool miniClicked = GUI.Button(miniR, GUIContent.none, _btnDarkStyle);
                GUI.enabled = prevEn;

                if (miniClicked)
                    EquipSuperPower(sp.Id);

                // Fond obsidienne + cadre slot
                GUI.color = isEq
                    ? new Color(0.13f, 0.08f, 0.18f, 0.96f)
                    : new Color(0.07f, 0.04f, 0.10f, isAnyActive ? 0.55f : 0.88f);
                GUI.DrawTexture(miniR, _whiteTex);

                if (_hudSlotTex != null)
                {
                    GUI.color = isEq
                        ? Color.Lerp(Color.white, GameCatalog.Hex("#fde047"), 0.32f)
                        : new Color(0.68f, 0.62f, 0.72f, isAnyActive ? 0.45f : 0.78f);
                    GUI.DrawTexture(miniR, _hudSlotTex);
                }

                Texture2D spIcon = PixelSpriteFactory.GetUiIcon(sp.IconKey);
                if (spIcon != null)
                {
                    float icS = isEq ? 19f : 17f;
                    float icAlpha = isEq ? 1f : (isAnyActive ? 0.42f : 0.82f);
                    GUI.color = new Color(1f, 1f, 1f, icAlpha);
                    GUI.DrawTexture(new Rect(miniR.x + (miniR.width - icS) * 0.5f, miniR.y + (miniR.height - icS) * 0.5f, icS, icS), spIcon);
                }

                if (isEq)
                {
                    float goldPulse = 0.78f + 0.22f * Mathf.Sin(Time.unscaledTime * 5.2f);
                    GUI.color = Color.Lerp(GameCatalog.Hex("#f59e0b"), GameCatalog.Hex("#fef08a"), goldPulse);
                    DrawRectOutline(miniR, 2f);

                    GUI.color = spAccent;
                    GUI.DrawTexture(new Rect(miniR.x + 5f, miniR.yMax - 3f, miniR.width - 10f, 2f), _whiteTex);
                }
                else
                {
                    GUI.color = new Color(spAccent.r, spAccent.g, spAccent.b, isAnyActive ? 0.22f : 0.46f);
                    DrawRectOutline(miniR, 1f);
                    if (miniHov > 0.01f && canSwitch)
                        DrawCleanHoverOverlay(miniR, miniHov, GameCatalog.Hex("#fde047"));
                }
            }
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
                string leftTitle = CrimsonLoc.Pick(
                    $"POUVOIR EQUIPE {keyHint}",
                    $"EQUIPPED POWER {keyHint}",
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
            EnsureSuperHudStyles();
            bool isRepaint = Event.current != null && Event.current.type == EventType.Repaint;
            bool isAnyActive = IsAnySuperPowerActive();
            Color accent = GameCatalog.Hex(sp.AccentHex);
            string keyHint = GetSuperPowerActivateKeyHint();

            GUILayout.BeginVertical(isEquipped ? _cardBuyStyle : _cardStyle);
            GUILayout.BeginHorizontal();
            GUILayout.Space(5f);

            Rect iconR = GUILayoutUtility.GetRect(28f, 34f, GUILayout.Width(28f), GUILayout.Height(34f));
            if (isRepaint)
            {
                Texture2D ic = PixelSpriteFactory.GetUiIcon(sp.IconKey);
                if (ic != null)
                {
                    Color oldC = GUI.color;
                    GUI.color = isEquipped ? Color.white : new Color(0.90f, 0.86f, 0.94f, 0.92f);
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
                Color titleCol = isEquipped ? GameCatalog.Hex("#fff9db") : GameCatalog.Hex("#f2eaee");
                DrawShadowedLabel(hdrR, titleTxt, _cardTitleStyle, titleCol, 0.88f);
            }

            DrawUpgradeStatBadges(GetSuperPowerBadges(sp, curCooldownSec), 94f);

            string tagline = GetSimpleUpgradeTagline(sp.Id);
            if (!string.IsNullOrEmpty(tagline))
            {
                Color prevTag = GUI.color;
                GUI.color = isEquipped ? GameCatalog.Hex("#f3e8ec") : GameCatalog.Hex("#c9bec6");
                GUILayout.Label(tagline, _cardSubStyle);
                GUI.color = prevTag;
            }

            GUILayout.EndVertical();

            GUILayout.Space(4f);
            int actionIdx = _grimoireFrameActionCursor;
            bool isFocused = (_usingGamepad || _grimoireKeyboardFocus) && _drawerOpen && actionIdx == _grimoireFocusIdx;

            bool canEquipClick = !isEquipped && !isAnyActive;
            GUIStyle btnStyle = isEquipped ? _btnGoldStyle : (canEquipClick ? _btnGoldStyle : _btnDarkStyle);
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
                EquipSuperPower(sp.Id);

            if (isRepaint)
            {
                Color prevB = GUI.color;
                if (isEquipped)
                {
                    string topLbl = CrimsonLoc.Pick("EQUIPE", "EQUIPPED", "EQUIPADO");
                    DrawShadowedLabel(new Rect(btnR.x + 2f, btnR.y + 4f, btnR.width - 4f, 17f), topLbl, _spEquipBadgeTopStyle, GameCatalog.Hex("#fef08a"), 0.90f);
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
            if (isRepaint && cardR.height > 4f)
            {
                if (isFocused)
                {
                    DrawGrimoireCardFocusHighlight(cardR);
                    DrawGrimoireFocusFrame(btnR);
                }
                else if (isEquipped)
                {
                    Color prevS = GUI.color;
                    float pulse = 0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 4.4f);
                    GUI.color = Color.Lerp(accent, GameCatalog.Hex("#fde047"), 0.45f);
                    GUI.DrawTexture(new Rect(cardR.x + 2f, cardR.y + 3f, 4f, cardR.height - 6f), _whiteTex);
                    GUI.color = Color.Lerp(GameCatalog.Hex("#f59e0b"), GameCatalog.Hex("#fef08a"), 0.55f * pulse);
                    DrawRectOutline(cardR, 1.5f);
                    GUI.color = prevS;
                    DrawLandingStyleFocusGlow(cardR, accent, 0.55f * pulse);
                }
                else
                {
                    Color prevS = GUI.color;
                    GUI.color = new Color(accent.r, accent.g, accent.b, 0.78f);
                    GUI.DrawTexture(new Rect(cardR.x + 2f, cardR.y + 3f, 3f, cardR.height - 6f), _whiteTex);
                    GUI.color = prevS;
                }
            }

            float cardHov = TrackHudHover("card_sp_owned_" + sp.Id, cardR, true, false);
            if (!isFocused && cardHov > 0.01f)
                DrawCleanHoverOverlay(cardR, cardHov * 0.65f, isEquipped ? GameCatalog.Hex("#fde047") : accent);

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

            // Section 2 : Super Pouvoirs (1 pouvoir equipe declenche par [X])
            float curCd = CrimsonBalance.CalcSuperPowerCooldown(_state);
            string cdHint = $"{GetSuperPowerActivateKeyHint()}  |  {CrimsonLoc.Pick("Recharge", "Cooldown", "Recarga")} : {FormatSuperCooldown(curCd)}";
            DrawSuperSectionHeader(
                T("SUPER POUVOIRS"),
                cdHint,
                GameCatalog.Hex("#38bdf8"));

            if (HasAnySuperPowerOwned())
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
                    ? CrimsonLoc.Pick($"RANG {sp.RequiredRank}", $"RANK {sp.RequiredRank}", $"RANGO {sp.RequiredRank}")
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
                RegisterSuperPowerHoverCandidate(sp.Id, cardR, spFocused);

                if (bought)
                    BuySuperPower(sp);
            }
        }
    }
}

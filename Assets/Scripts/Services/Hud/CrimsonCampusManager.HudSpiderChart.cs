using System;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // GRAPHE ARAIGNEE 8-BIT DES AMELIORATIONS (6 AXES + GAIN VS BASE)
        // =====================================================================
        private readonly float[] _spiderDisplayNorms = new float[SpiderStatsSnapshot.AxisCount];
        private readonly float[] _spiderPreviewNorms = new float[SpiderStatsSnapshot.AxisCount];
        private bool _spiderNormsInit;
        private bool _spiderChartCollapsed = true;

        private string _spiderPreviewId;
        private string _spiderPreviewLabel;
        private string _nextSpiderPreviewId;
        private string _nextSpiderPreviewLabel;

        private bool _spiderStylesInit;
        private GUIStyle _spiderTitleStyle;
        private GUIStyle _spiderAxisLabelLeftStyle;
        private GUIStyle _spiderAxisLabelRightStyle;
        private GUIStyle _spiderAxisValLeftStyle;
        private GUIStyle _spiderAxisValRightStyle;
        private GUIStyle _spiderCenterStyle;
        private GUIStyle _spiderLegendStyle;
        private GUIStyle _spiderMiniValStyle;
        private GUIStyle _spiderToggleStyle;

        private void EnsureSpiderChartStyles()
        {
            if (_spiderStylesInit || !_stylesInit) return;
            _spiderStylesInit = true;

            _spiderTitleStyle = new GUIStyle(_keyStyle)
            {
                fontSize = 11,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                clipping = TextClipping.Clip
            };

            _spiderAxisLabelLeftStyle = new GUIStyle(_smallStyle)
            {
                fontSize = _touchMode ? 18 : 11,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                clipping = TextClipping.Overflow,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };

            _spiderAxisLabelRightStyle = new GUIStyle(_spiderAxisLabelLeftStyle)
            {
                alignment = TextAnchor.MiddleRight
            };

            _spiderAxisValLeftStyle = new GUIStyle(_keyStyle)
            {
                fontSize = _touchMode ? 18 : 12,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                clipping = TextClipping.Overflow,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };

            _spiderAxisValRightStyle = new GUIStyle(_spiderAxisValLeftStyle)
            {
                alignment = TextAnchor.MiddleRight
            };

            _spiderCenterStyle = new GUIStyle(_spiderAxisValLeftStyle)
            {
                alignment = TextAnchor.MiddleCenter
            };

            _spiderLegendStyle = new GUIStyle(_smallStyle)
            {
                fontSize = _touchMode ? 17 : 10,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                clipping = TextClipping.Overflow,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };

            _spiderMiniValStyle = new GUIStyle(_keyStyle)
            {
                fontSize = 11,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                clipping = TextClipping.Clip,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            ApplyGothicFont(_spiderMiniValStyle, _gothicBodyBoldFont, FontStyle.Bold);

            _spiderToggleStyle = new GUIStyle(_keyStyle)
            {
                fontSize = 10,
                alignment = TextAnchor.MiddleRight,
                wordWrap = false,
                clipping = TextClipping.Clip,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            ApplyGothicFont(_spiderToggleStyle, _gothicBodyBoldFont, FontStyle.Bold);
        }

        private void ResetSpiderChartVisualState()
        {
            SpiderStatsSnapshot snap = SpiderStatsSnapshot.Compute(_state, GetTotalGirls(), null);
            for (int i = 0; i < SpiderStatsSnapshot.AxisCount; i++)
                _spiderDisplayNorms[i] = snap.GetNorm(i);
            _spiderNormsInit = true;
            _spiderPreviewId = null;
            _spiderPreviewLabel = null;
            _nextSpiderPreviewId = null;
            _nextSpiderPreviewLabel = null;
        }

        private void UpdateSpiderChartAnimation(float udt)
        {
            if (!_drawerOpen)
            {
                _spiderPreviewId = null;
                _spiderPreviewLabel = null;
            }
            if (_state == null) return;
            SpiderStatsSnapshot snap = SpiderStatsSnapshot.Compute(_state, GetTotalGirls(), null);
            if (!_spiderNormsInit)
            {
                for (int i = 0; i < SpiderStatsSnapshot.AxisCount; i++)
                    _spiderDisplayNorms[i] = snap.GetNorm(i);
                _spiderNormsInit = true;
                return;
            }

            float k = Mathf.Min(1f, udt * 10f);
            for (int i = 0; i < SpiderStatsSnapshot.AxisCount; i++)
            {
                float target = snap.GetNorm(i);
                _spiderDisplayNorms[i] = Mathf.Lerp(_spiderDisplayNorms[i], target, k);
                if (Mathf.Abs(_spiderDisplayNorms[i] - target) < 0.001f)
                    _spiderDisplayNorms[i] = target;
            }
        }

        private void BeginSpiderPreviewFrame()
        {
            if (Event.current != null && Event.current.type == EventType.Repaint)
            {
                _nextSpiderPreviewId = null;
                _nextSpiderPreviewLabel = null;
            }
        }

        private void RegisterSpiderPreviewCandidate(string upgradeId, string displayName, Rect cardR, bool isFocused)
        {
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            if (string.IsNullOrEmpty(upgradeId)) return;

            Vector2 mp = Event.current.mousePosition;
            bool hovered = cardR.height > 2f && IsGrimoirePointInViewport(mp) && cardR.Contains(mp);
            if (hovered)
            {
                _nextSpiderPreviewId = upgradeId;
                _nextSpiderPreviewLabel = displayName;
            }
            else if (isFocused && string.IsNullOrEmpty(_nextSpiderPreviewId))
            {
                _nextSpiderPreviewId = upgradeId;
                _nextSpiderPreviewLabel = displayName;
            }
        }

        private void CommitSpiderPreviewFrame()
        {
            if (Event.current != null && Event.current.type == EventType.Repaint)
            {
                _spiderPreviewId = _nextSpiderPreviewId;
                _spiderPreviewLabel = _nextSpiderPreviewLabel;
            }
        }

        private bool ShouldShowPinnedSpiderChart()
        {
            // Le radar reste dans la boutique. L'onglet Éternel commence par l'Ascension.
            return _state != null && _activeTab == GrimoireTabShop;
        }

        private float GetPinnedSpiderChartHeight()
        {
            if (!ShouldShowPinnedSpiderChart()) return 0f;
            if (_touchMode) return _spiderChartCollapsed ? 54f : 338f;
            return _spiderChartCollapsed ? 32f : 206f;
        }

        private static string GetSpiderShortAxisName(int axis)
        {
            switch (axis)
            {
                case 0: return CrimsonLoc.Pick("Vit.", "Spd.", "Vel.");
                case 1: return "Aura";
                case 2: return CrimsonLoc.Pick("Puiss.", "Pwr.", "Pod.");
                case 3: return CrimsonLoc.Pick("Sang", "Blood", "Sangre");
                case 4: return CrimsonLoc.Pick("App.", "Spwn", "Apar.");
                case 5: return CrimsonLoc.Pick("Attr.", "Attr.", "Atr.");
                default: return "";
            }
        }

        private void DrawPinnedSpiderChart(Rect cardR)
        {
            EnsureSpiderChartStyles();
            if (cardR.height <= 4f) return;

            Color prevCol = GUI.color;
            GUI.Box(cardR, GUIContent.none, _cardStyle);

            if (_touchMode)
            {
                string heading = CrimsonLoc.Pick("GRAPHE AMELIORATIONS", "UPGRADE RADAR", "RADAR MEJORAS");
                string toggle = _spiderChartCollapsed ? "[+]  " : "[-]  ";
                if (GUI.Button(new Rect(cardR.x, cardR.y, cardR.width, 54f), toggle + heading, GrimoireStyle(_tabInactiveStyle, 20)))
                    QueueGrimoireAction(() => _spiderChartCollapsed = !_spiderChartCollapsed);
            }

            if (_spiderChartCollapsed)
            {
                if (!_touchMode) DrawCollapsedSpiderSummaryBar(cardR);
                GUI.color = prevCol;
                return;
            }

            if (_touchMode)
            {
                DrawSpiderChartBody(new Rect(cardR.x + 5f, cardR.y + 56f, cardR.width - 10f, 230f), null);
            }
            else
            {
                // Liseret vertical gauche (or en mode apercu, cramoisi sinon)
                bool hasPreviewCandidate = !string.IsNullOrEmpty(_spiderPreviewId);
                Color stripeCol = hasPreviewCandidate ? GameCatalog.Hex("#fde047") : GameCatalog.Hex("#e11d48");
                GUI.color = new Color(stripeCol.r, stripeCol.g, stripeCol.b, 0.88f);
                GUI.DrawTexture(new Rect(cardR.x + 2f, cardR.y + 3f, 3f, cardR.height - 6f), _whiteTex);

                // Barre d'en-tete compacte cliquable pour replier
                Rect headerBtnR = new Rect(cardR.x + 6f, cardR.y + 3f, cardR.width - 12f, 20f);
                if (GUI.Button(headerBtnR, GUIContent.none, GUIStyle.none))
                    _spiderChartCollapsed = true;

                Texture2D hdrIc = PixelSpriteFactory.GetUiIcon("stat_aura");
                if (hdrIc != null)
                {
                    GUI.color = Color.white;
                    GUI.DrawTexture(new Rect(cardR.x + 9f, cardR.y + 6f, 14f, 14f), hdrIc);
                }

                string headerTxt = !string.IsNullOrEmpty(_spiderPreviewLabel)
                    ? CrimsonLoc.Pick("APERCU : ", "PREVIEW: ", "VISTA: ") + _spiderPreviewLabel
                    : CrimsonLoc.Pick("GRAPHE AMELIORATIONS", "UPGRADE RADAR", "RADAR MEJORAS");
                Color hdrCol = !string.IsNullOrEmpty(_spiderPreviewLabel)
                    ? GameCatalog.Hex("#fde047")
                    : GameCatalog.Hex("#f2e2e4");
                DrawShadowedLabel(new Rect(cardR.x + 26f, cardR.y + 4f, cardR.width - 54f, 18f), headerTxt, _spiderTitleStyle, hdrCol, 0.85f);

                // Bouton visuel [-]
                DrawShadowedLabel(new Rect(cardR.xMax - 26f, cardR.y + 4f, 20f, 18f), "[-]", _spiderCenterStyle, GameCatalog.Hex("#d4b4be"), 0.8f);

                // Separateur sarcophage sous l'en-tete
                DrawSarcophagusDivider(new Rect(cardR.x + 8f, cardR.y + 23f, cardR.width - 16f, 4f), false);
                GUI.color = Color.white;

                DrawSpiderChartBody(
                    new Rect(cardR.x + 4f, cardR.y + 27f, cardR.width - 8f, cardR.height - 46f),
                    _spiderPreviewId);
            }

            // Ligne records compacte en pied du Radar deplie (remplace l'ancien sous-onglet STATS)
            string recLine = CrimsonLoc.Pick6(
                $"Record : {GameCatalog.FormatNumber(_state.bestRunBlood)}   |   Asc. : {_state.semesters}   |   Boss : {_state.lifetimeBossesDefeated}   |   {FormatPlayTime(_state.totalPlayTimeSec)}",
                $"Best: {GameCatalog.FormatNumber(_state.bestRunBlood)}   |   Asc.: {_state.semesters}   |   Boss: {_state.lifetimeBossesDefeated}   |   {FormatPlayTime(_state.totalPlayTimeSec)}",
                $"Record: {GameCatalog.FormatNumber(_state.bestRunBlood)}   |   Asc.: {_state.semesters}   |   Jefes: {_state.lifetimeBossesDefeated}   |   {FormatPlayTime(_state.totalPlayTimeSec)}",
                $"Rekord: {GameCatalog.FormatNumber(_state.bestRunBlood)}   |   Aufst.: {_state.semesters}   |   Bosse: {_state.lifetimeBossesDefeated}   |   {FormatPlayTime(_state.totalPlayTimeSec)}",
                $"Record: {GameCatalog.FormatNumber(_state.bestRunBlood)}   |   Asc.: {_state.semesters}   |   Boss: {_state.lifetimeBossesDefeated}   |   {FormatPlayTime(_state.totalPlayTimeSec)}",
                $"Recorde: {GameCatalog.FormatNumber(_state.bestRunBlood)}   |   Asc.: {_state.semesters}   |   Chefes: {_state.lifetimeBossesDefeated}   |   {FormatPlayTime(_state.totalPlayTimeSec)}");
            GUI.color = GameCatalog.Hex("#d4b4be");
            float recordsH = _touchMode ? 48f : 15f;
            GUI.Label(new Rect(cardR.x + 8f, cardR.yMax - recordsH - 3f, cardR.width - 16f, recordsH), recLine, GrimoireStyle(_spiderCenterStyle, 17));

            GUI.color = prevCol;
        }

        private void DrawCollapsedSpiderSummaryBar(Rect cardR)
        {
            if (GUI.Button(cardR, GUIContent.none, GUIStyle.none))
                _spiderChartCollapsed = false;

            int followers = GetTotalGirls();
            SpiderStatsSnapshot curSnap = SpiderStatsSnapshot.Compute(_state, followers, null);

            string deltaSummary = null;
            if (!string.IsNullOrEmpty(_spiderPreviewId))
            {
                SpiderStatsSnapshot prevSnap = SpiderStatsSnapshot.Compute(_state, followers, _spiderPreviewId);
                string first = null;
                string second = null;
                for (int a = 0; a < SpiderStatsSnapshot.AxisCount; a++)
                {
                    string d = curSnap.FormatDeltaShort(a, prevSnap);
                    if (string.IsNullOrEmpty(d)) continue;
                    string entry = $"{GetSpiderShortAxisName(a)} {d}";
                    if (first == null) first = entry;
                    else { second = entry; break; }
                }
                if (first != null)
                    deltaSummary = second != null ? $"{first}  |  {second}" : first;
            }

            bool hasDelta = !string.IsNullOrEmpty(deltaSummary);
            Color stripeCol = hasDelta ? GameCatalog.Hex("#fde047") : GameCatalog.Hex("#e11d48");
            GUI.color = new Color(stripeCol.r, stripeCol.g, stripeCol.b, 0.90f);
            GUI.DrawTexture(new Rect(cardR.x + 2f, cardR.y + 3f, 3f, cardR.height - 6f), _whiteTex);

            const float toggleW = 66f;
            float toggleX = cardR.xMax - toggleW - 6f;

            if (hasDelta)
            {
                DrawLandingStyleFocusGlow(cardR, GameCatalog.Hex("#fde047"), 0.85f);

                Texture2D starIc = PixelSpriteFactory.GetUiIcon("stat_aura");
                if (starIc != null)
                {
                    GUI.color = Color.white;
                    GUI.DrawTexture(new Rect(cardR.x + 9f, cardR.y + 9f, 14f, 14f), starIc);
                }

                DrawShadowedLabel(
                    new Rect(cardR.x + 27f, cardR.y + 5f, Mathf.Max(40f, toggleX - (cardR.x + 30f)), 22f),
                    deltaSummary,
                    _spiderMiniValStyle,
                    GameCatalog.Hex("#fde047"),
                    0.90f);
            }
            else
            {
                float startX = cardR.x + 9f;
                float availW = Mathf.Max(90f, toggleX - startX - 4f);
                float slotW = availW / 3f;

                DrawCollapsedSpiderMiniStat(startX, cardR.y, slotW, "stat_speed", curSnap.FormatGainShort(0),
                    curSnap.IsAboveBase(0) ? HudSpiderChartRenderer.GetAxisColor(0) : GameCatalog.Hex("#c4b5c8"));
                DrawCollapsedSpiderMiniStat(startX + slotW, cardR.y, slotW, "stat_aura", curSnap.FormatGainShort(1),
                    curSnap.IsAboveBase(1) ? HudSpiderChartRenderer.GetAxisColor(1) : GameCatalog.Hex("#c4b5c8"));
                DrawCollapsedSpiderMiniStat(startX + slotW * 2f, cardR.y, slotW, "blood", curSnap.FormatGainShort(3),
                    curSnap.IsAboveBase(3) ? HudSpiderChartRenderer.GetAxisColor(3) : GameCatalog.Hex("#c4b5c8"));
            }

            string toggleTxt = CrimsonLoc.Pick("[+] Radar", "[+] Radar", "[+] Radar");
            DrawShadowedLabel(
                new Rect(toggleX, cardR.y + 5f, toggleW, 22f),
                toggleTxt,
                _spiderToggleStyle,
                hasDelta ? GameCatalog.Hex("#fde047") : GameCatalog.Hex("#dfd2d8"),
                0.85f);
        }

        private void DrawCollapsedSpiderMiniStat(float x, float y, float w, string iconKey, string val, Color col)
        {
            Texture2D ic = PixelSpriteFactory.GetUiIcon(iconKey);
            if (ic != null)
            {
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(x, y + 9f, 14f, 14f), ic);
            }
            DrawShadowedLabel(new Rect(x + 17f, y + 5f, Mathf.Max(20f, w - 19f), 22f), val, _spiderMiniValStyle, col, 0.85f);
        }

        private void DrawSpiderChartBody(Rect bodyR, string previewUpgradeId)
        {
            int followers = GetTotalGirls();
            SpiderStatsSnapshot curSnap = SpiderStatsSnapshot.Compute(_state, followers, null);
            SpiderStatsSnapshot prevSnap = string.IsNullOrEmpty(previewUpgradeId)
                ? curSnap
                : SpiderStatsSnapshot.Compute(_state, followers, previewUpgradeId);

            if (!_spiderNormsInit)
            {
                for (int i = 0; i < SpiderStatsSnapshot.AxisCount; i++)
                    _spiderDisplayNorms[i] = curSnap.GetNorm(i);
                _spiderNormsInit = true;
            }

            bool hasRealGainPreview = false;
            for (int i = 0; i < SpiderStatsSnapshot.AxisCount; i++)
            {
                float pn = prevSnap.GetNorm(i);
                _spiderPreviewNorms[i] = pn;
                if (pn > curSnap.GetNorm(i) + 0.002f)
                    hasRealGainPreview = true;
            }

            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7f);
            Texture2D radarTex = HudSpiderChartRenderer.GetOrRenderTexture(
                _spiderDisplayNorms,
                _spiderPreviewNorms,
                hasRealGainPreview,
                pulse);

            float cx = bodyR.x + bodyR.width * 0.5f;
            float hexSize = _touchMode ? 142f : Mathf.Clamp(Mathf.Min(bodyR.height - 54f, bodyR.width * 0.34f), 88f, 104f);
            float cy = bodyR.y + (_touchMode ? 27f : 17f) + hexSize * 0.5f;

            // 1. Texture 8-bit du graphe araignee au centre
            Rect hexR = new Rect(Mathf.Round(cx - hexSize * 0.5f), Mathf.Round(cy - hexSize * 0.5f), hexSize, hexSize);
            Color prevCol = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTexture(hexR, radarTex);

            // 2. Les 6 sommets avec icone 8-bit + libelle + gain vs base (+ delta apercu or)
            float topY = bodyR.y;
            float botY = hexR.yMax + 2f;
            DrawSpiderHorizontalVertex(0, cx, topY, bodyR.width - 8f, curSnap, prevSnap, hasRealGainPreview, pulse);
            DrawSpiderHorizontalVertex(3, cx, botY, bodyR.width - 8f, curSnap, prevSnap, hasRealGainPreview, pulse);

            float sidePad = 3f;
            float sideGap = 3f;
            float leftX = bodyR.x + sidePad;
            float leftW = Mathf.Max(74f, (hexR.x - sideGap) - leftX);
            float rightX = hexR.xMax + sideGap;
            float rightW = Mathf.Max(74f, (bodyR.xMax - sidePad) - rightX);

            float sideTopY = cy - hexSize * 0.25f - 14f;
            float sideBotY = cy + hexSize * 0.25f - 14f;

            DrawSpiderSideVertex(5, leftX, sideTopY, leftW, true, curSnap, prevSnap, hasRealGainPreview, pulse);
            DrawSpiderSideVertex(4, leftX, sideBotY, leftW, true, curSnap, prevSnap, hasRealGainPreview, pulse);
            DrawSpiderSideVertex(1, rightX, sideTopY, rightW, false, curSnap, prevSnap, hasRealGainPreview, pulse);
            DrawSpiderSideVertex(2, rightX, sideBotY, rightW, false, curSnap, prevSnap, hasRealGainPreview, pulse);

            // 3. Legende compacte en bas (Base / Actuel / +Gain)
            float legendH = _touchMode ? 24f : 14f;
            DrawSpiderLegendRow(new Rect(bodyR.x + 4f, bodyR.yMax - legendH - 1f, bodyR.width - 8f, legendH), hasRealGainPreview);

            GUI.color = prevCol;
        }

        private void DrawSpiderHorizontalVertex(
            int axis,
            float centerX,
            float y,
            float maxW,
            SpiderStatsSnapshot curSnap,
            SpiderStatsSnapshot prevSnap,
            bool hasPreview,
            float pulse)
        {
            string label = HudSpiderChartRenderer.GetAxisLabel(axis);
            string valTxt = curSnap.FormatGainShort(axis);
            string deltaTxt = hasPreview ? curSnap.FormatDeltaShort(axis, prevSnap) : null;
            bool boosted = !string.IsNullOrEmpty(deltaTxt);
            bool aboveBase = curSnap.IsAboveBase(axis);
            Color axisCol = HudSpiderChartRenderer.GetAxisColor(axis);

            float iconS = _touchMode ? 23f : boosted ? 16f : 14f;
            float rowH = _touchMode ? 26f : 16f;
            string lblPart = label + " ";
            string valPart = boosted ? $"{valTxt} ({deltaTxt})" : valTxt;

            float lblW = _spiderAxisLabelLeftStyle.CalcSize(new GUIContent(lblPart)).x;
            float valW = _spiderAxisValLeftStyle.CalcSize(new GUIContent(valPart)).x;
            float totalW = Mathf.Min(maxW, iconS + 4f + lblW + valW + 2f);
            float sx = Mathf.Round(centerX - totalW * 0.5f);

            Texture2D ic = PixelSpriteFactory.GetUiIcon(HudSpiderChartRenderer.GetAxisIconKey(axis));
            if (ic != null)
            {
                GUI.color = boosted ? Color.Lerp(Color.white, GameCatalog.Hex("#fef08a"), 0.25f + 0.25f * pulse) : Color.white;
                GUI.DrawTexture(new Rect(sx, y + (rowH - iconS) * 0.5f, iconS, iconS), ic);
            }

            float tx = sx + iconS + 4f;
            Color lblCol = boosted ? GameCatalog.Hex("#fde047") : GameCatalog.Hex("#dfd2d8");
            DrawShadowedLabel(new Rect(tx, y, lblW + 2f, rowH), lblPart, _spiderAxisLabelLeftStyle, lblCol, 0.85f);

            Color valCol = boosted
                ? GameCatalog.Hex("#fde047")
                : (aboveBase ? axisCol : GameCatalog.Hex("#94a3b8"));
            DrawShadowedLabel(new Rect(tx + lblW, y, valW + 4f, rowH), valPart, _spiderAxisValLeftStyle, valCol, 0.85f);
        }

        private void DrawSpiderSideVertex(
            int axis,
            float x,
            float y,
            float w,
            bool isLeftSide,
            SpiderStatsSnapshot curSnap,
            SpiderStatsSnapshot prevSnap,
            bool hasPreview,
            float pulse)
        {
            string label = HudSpiderChartRenderer.GetAxisLabel(axis);
            string valTxt = curSnap.FormatGainShort(axis);
            string deltaTxt = hasPreview ? curSnap.FormatDeltaShort(axis, prevSnap) : null;
            bool boosted = !string.IsNullOrEmpty(deltaTxt);
            bool aboveBase = curSnap.IsAboveBase(axis);
            Color axisCol = HudSpiderChartRenderer.GetAxisColor(axis);

            float iconS = _touchMode ? 23f : boosted ? 17f : 15f;
            float labelH = _touchMode ? 23f : 14f;
            float iconGap = 4f;
            float textW = Mathf.Max(36f, w - iconS - iconGap);

            float iconX = isLeftSide ? (x + w - iconS) : x;
            float textX = isLeftSide ? x : (x + iconS + iconGap);

            Texture2D ic = PixelSpriteFactory.GetUiIcon(HudSpiderChartRenderer.GetAxisIconKey(axis));
            if (ic != null)
            {
                GUI.color = boosted ? Color.Lerp(Color.white, GameCatalog.Hex("#fef08a"), 0.25f + 0.25f * pulse) : Color.white;
                GUI.DrawTexture(new Rect(iconX, y + (labelH * 2f + 1f - iconS) * 0.5f, iconS, iconS), ic);
            }

            GUIStyle lblSt = isLeftSide ? _spiderAxisLabelRightStyle : _spiderAxisLabelLeftStyle;
            GUIStyle valSt = isLeftSide ? _spiderAxisValRightStyle : _spiderAxisValLeftStyle;

            Color lblCol = boosted ? GameCatalog.Hex("#fde047") : GameCatalog.Hex("#dfd2d8");
            DrawShadowedLabel(new Rect(textX, y, textW, labelH), label, lblSt, lblCol, 0.85f);

            string displayVal = boosted ? $"{valTxt} {deltaTxt}" : valTxt;
            Color valCol = boosted
                ? GameCatalog.Hex("#fde047")
                : (aboveBase ? axisCol : GameCatalog.Hex("#94a3b8"));
            DrawShadowedLabel(new Rect(textX, y + labelH, textW, labelH + 1f), displayVal, valSt, valCol, 0.85f);
        }

        private void DrawSpiderLegendRow(Rect r, bool hasPreview)
        {
            string baseLbl = CrimsonLoc.Pick("Base", "Base", "Base");
            string curLbl = CrimsonLoc.Pick("Actuel", "Current", "Actual");
            string prevLbl = hasPreview
                ? CrimsonLoc.Pick("+Gain", "+Gain", "+Mejora")
                : CrimsonLoc.Pick("Survol=+Gain", "Hover=+Gain", "Hover=+Gain");

            float w1 = 11f + _spiderLegendStyle.CalcSize(new GUIContent(baseLbl)).x;
            float w2 = 11f + _spiderLegendStyle.CalcSize(new GUIContent(curLbl)).x;
            float w3 = _touchMode ? 0f : 11f + _spiderLegendStyle.CalcSize(new GUIContent(prevLbl)).x;
            float gap = 10f;
            float totalW = w1 + w2 + w3 + gap * 2f;
            float x = r.x + Mathf.Max(0f, (r.width - totalW) * 0.5f);
            float swY = r.y + (_touchMode ? 8f : 3f);

            // Base swatch (argent)
            GUI.color = new Color(0.82f, 0.86f, 0.95f, 0.92f);
            GUI.DrawTexture(new Rect(x, swY, 7f, 7f), _whiteTex);
            GUI.color = GameCatalog.Hex("#cbd5e1");
            GUI.Label(new Rect(x + 10f, r.y, w1 - 9f, r.height), baseLbl, _spiderLegendStyle);
            x += w1 + gap;

            // Actuel swatch (rubis)
            GUI.color = GameCatalog.Hex("#ff4d7d");
            GUI.DrawTexture(new Rect(x, swY, 7f, 7f), _whiteTex);
            GUI.color = GameCatalog.Hex("#fda4af");
            GUI.Label(new Rect(x + 10f, r.y, w2 - 9f, r.height), curLbl, _spiderLegendStyle);
            x += w2 + gap;

            if (_touchMode) return;

            // Apercu swatch (or)
            Color gold = hasPreview ? GameCatalog.Hex("#fde047") : new Color(0.85f, 0.72f, 0.34f, 0.70f);
            GUI.color = gold;
            GUI.DrawTexture(new Rect(x, swY, 7f, 7f), _whiteTex);
            GUI.Label(new Rect(x + 10f, r.y, w3 - 9f, r.height), prevLbl, _spiderLegendStyle);
        }
    }
}

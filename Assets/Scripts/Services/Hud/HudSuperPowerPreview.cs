using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // APERCU ANIME 60 FPS AU SURVOL DES SUPER POUVOIRS DANS LE GRIMOIRE
        // =====================================================================
        private string _spHoverCandidateId;
        private float _spHoverCandidateUiY;
        private bool _spHoverCandidateFromMouse;

        private string _spPreviewId;
        private float _spPreviewAnchorUiY;
        private float _spPreviewAlpha;
        private float _spPreviewStartTime;
        private float _spPreviewLastUpdateTime = -1f;

        private bool _spPreviewStylesInit;
        private GUIStyle _spPrevTitleStyle;
        private GUIStyle _spPrevBadgeStyle;
        private GUIStyle _spPrevSceneLabelStyle;
        private GUIStyle _spPrevAlertStyle;
        private GUIStyle _spPrevFootStyle;
        private GUIStyle _spPrevStatusStyle;

        private void EnsureSpPreviewStyles()
        {
            if (_spPreviewStylesInit || !_stylesInit) return;
            _spPreviewStylesInit = true;

            _spPrevTitleStyle = new GUIStyle(_cardTitleStyle)
            {
                fontSize = 15,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false,
                clipping = TextClipping.Clip,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };

            _spPrevBadgeStyle = new GUIStyle(_keyStyle)
            {
                fontSize = 10,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                clipping = TextClipping.Clip,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            ApplyGothicFont(_spPrevBadgeStyle, _gothicBodyBoldFont, FontStyle.Bold);

            _spPrevSceneLabelStyle = new GUIStyle(_keyStyle)
            {
                fontSize = 9,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                clipping = TextClipping.Clip,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            ApplyGothicFont(_spPrevSceneLabelStyle, _gothicBodyBoldFont, FontStyle.Bold);

            _spPrevAlertStyle = new GUIStyle(_boldStyle)
            {
                fontSize = 12,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                clipping = TextClipping.Overflow,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            ApplyGothicFont(_spPrevAlertStyle, _gothicBodyBoldFont, FontStyle.Bold);

            _spPrevFootStyle = new GUIStyle(_cardSubStyle)
            {
                fontSize = 11,
                alignment = TextAnchor.UpperLeft,
                wordWrap = true,
                clipping = TextClipping.Clip,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };

            _spPrevStatusStyle = new GUIStyle(_keyStyle)
            {
                fontSize = 10,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false,
                clipping = TextClipping.Clip,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            ApplyGothicFont(_spPrevStatusStyle, _gothicBodyBoldFont, FontStyle.Bold);
        }

        private void BeginSuperPowerHoverFrame()
        {
            if (Event.current != null && Event.current.type == EventType.Repaint)
            {
                _spHoverCandidateId = null;
                _spHoverCandidateFromMouse = false;
            }
        }

        private void RegisterSuperPowerHoverCandidate(string powerId, Rect localCardR, bool isFocused)
        {
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            if (string.IsNullOrEmpty(powerId) || localCardR.height <= 2f) return;

            Vector2 mp = Event.current.mousePosition;
            bool inVisibleViewport = mp.y >= _shopScroll.y && mp.y <= _shopScroll.y + _grimoireViewH;
            bool hovered = inVisibleViewport && localCardR.Contains(mp);

            if (hovered)
            {
                Vector2 uiCenter = GuiLocalToUiPoint(localCardR.center);
                _spHoverCandidateId = powerId;
                _spHoverCandidateUiY = uiCenter.y;
                _spHoverCandidateFromMouse = true;
            }
            else if (isFocused && !_spHoverCandidateFromMouse && string.IsNullOrEmpty(_spHoverCandidateId))
            {
                Vector2 uiCenter = GuiLocalToUiPoint(localCardR.center);
                _spHoverCandidateId = powerId;
                _spHoverCandidateUiY = uiCenter.y;
            }
        }

        private void DrawSuperPowerHoverPreviewOverlay()
        {
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            if (_state == null || _whiteTex == null) return;

            float now = Time.unscaledTime;
            float dt = _spPreviewLastUpdateTime < 0f ? 0.016f : Mathf.Clamp(now - _spPreviewLastUpdateTime, 0f, 0.06f);
            _spPreviewLastUpdateTime = now;

            bool validContext = _drawerOpen
                && _drawerAnimT > 0.45f
                && _activeTab == GrimoireTabShop
                && _shopSubTab == 0
                && !_paused
                && !_isDead
                && !_showConfirmModal
                && !_showVictoryOverlay;

            if (validContext && !string.IsNullOrEmpty(_spHoverCandidateId))
            {
                if (_spPreviewId != _spHoverCandidateId)
                {
                    _spPreviewId = _spHoverCandidateId;
                    _spPreviewStartTime = now;
                }

                if (_spPreviewAlpha < 0.05f)
                    _spPreviewAnchorUiY = _spHoverCandidateUiY;
                else
                    _spPreviewAnchorUiY = Mathf.Lerp(_spPreviewAnchorUiY, _spHoverCandidateUiY, Mathf.Min(1f, dt * 16f));

                _spPreviewAlpha = Mathf.MoveTowards(_spPreviewAlpha, 1f, dt * 9.5f);
            }
            else
            {
                _spPreviewAlpha = Mathf.MoveTowards(_spPreviewAlpha, 0f, dt * 8.5f);
                if (_spPreviewAlpha <= 0.01f)
                {
                    _spPreviewId = null;
                    return;
                }
            }

            if (_spPreviewAlpha <= 0.02f || string.IsNullOrEmpty(_spPreviewId)) return;

            SuperPowerDef def = FindSuperPowerDef(_spPreviewId);
            if (def == null) return;

            EnsureSpPreviewStyles();

            const float panelW = 264f;
            const float panelH = 236f;
            float alpha = EaseOutCubic(_spPreviewAlpha);
            float drawerEase = EaseOutCubic(_drawerAnimT);
            float drawerLeft = Mathf.Lerp(HudRight + 16f, HudRight - GetDrawerWidth() - 10f, drawerEase);
            float px = Mathf.Clamp(drawerLeft - panelW - 10f, HudLeft + 10f, Mathf.Max(HudLeft + 10f, HudRight - panelW - 10f));
            float py = Mathf.Clamp(_spPreviewAnchorUiY - panelH * 0.5f, 12f, Mathf.Max(12f, UiH - panelH - 12f));
            float slideX = (1f - alpha) * 12f;

            Rect panelR = new Rect(Mathf.Round(px + slideX), Mathf.Round(py), panelW, panelH);
            Color accent = GameCatalog.Hex(def.AccentHex);
            Color prevCol = GUI.color;

            // Ombre portee externe
            GUI.color = new Color(0.02f, 0.01f, 0.04f, 0.65f * alpha);
            GUI.DrawTexture(new Rect(panelR.x - 4f, panelR.y - 4f, panelR.width + 8f, panelR.height + 8f), _whiteTex);

            // Cadre sarcophage obsidienne + bordure couleur d'accent
            GUI.color = new Color(1f, 1f, 1f, alpha);
            DrawSarcophagusPanel(panelR, false, false, false, false, 0.68f);

            GUI.color = new Color(accent.r, accent.g, accent.b, 0.90f * alpha);
            DrawRectOutline(panelR, 2f);
            GUI.color = new Color(1f, 1f, 1f, 0.28f * alpha);
            GUI.DrawTexture(new Rect(panelR.x + 3f, panelR.y + 2f, panelR.width - 6f, 1f), _whiteTex);

            // En-tete : icone 16x16 + titre + rappel touche [X]
            float headY = panelR.y + 9f;
            Texture2D icon = PixelSpriteFactory.GetUiIcon(def.IconKey);
            if (icon != null)
            {
                GUI.color = new Color(1f, 1f, 1f, alpha);
                GUI.DrawTexture(new Rect(panelR.x + 12f, headY + 2f, 16f, 16f), icon);
            }

            string keyHint = GetSuperPowerActivateKeyHint();
            float keyW = Mathf.Max(34f, _spPrevBadgeStyle.CalcSize(new GUIContent(keyHint)).x + 10f);
            Rect keyPillR = new Rect(panelR.xMax - 12f - keyW, headY + 1f, keyW, 18f);

            GUI.color = new Color(1f, 1f, 1f, alpha);
            DrawShadowedLabel(
                new Rect(panelR.x + 33f, headY, Mathf.Max(80f, keyPillR.x - (panelR.x + 37f)), 20f),
                T(def.Name),
                _spPrevTitleStyle,
                Color.Lerp(accent, Color.white, 0.48f),
                0.88f);

            DrawPreviewMiniPill(keyPillR, keyHint, accent, alpha);

            // Rangee de badges : Duree / Recharge actuelle / Effet
            float curCd = CrimsonBalance.CalcSuperPowerCooldown(_state);
            float badgeY = panelR.y + 32f;
            float badgeGap = 5f;
            float innerW = panelW - 24f;
            float b1W = 68f;
            float b2W = 92f;
            float b3W = innerW - b1W - b2W - badgeGap * 2f;

            string durStr = def.DurationSec.ToString("0.#") + "s";
            string cdStr = FormatSuperCooldown(curCd);
            string tagStr = def.Id == "super_invis"
                ? CrimsonLoc.Pick("FURTIF", "STEALTH", "SIGILO")
                : (def.Id == "super_slowmo" ? "x0.2" : CrimsonLoc.Pick("GLACE", "FREEZE", "HIELO"));

            DrawPreviewMiniPill(new Rect(panelR.x + 12f, badgeY, b1W, 17f), durStr, accent, alpha);
            DrawPreviewMiniPill(new Rect(panelR.x + 12f + b1W + badgeGap, badgeY, b2W, 17f), cdStr, GameCatalog.Hex("#fbbf24"), alpha, "super_cd");
            DrawPreviewMiniPill(new Rect(panelR.x + 12f + b1W + b2W + badgeGap * 2f, badgeY, b3W, 17f), tagStr, Color.Lerp(accent, Color.white, 0.25f), alpha);

            // Scene d'animation 60 FPS en boucle (240x124 px)
            Rect sceneR = new Rect(panelR.x + 12f, panelR.y + 54f, 240f, 124f);
            float elapsed = Mathf.Max(0f, now - _spPreviewStartTime);

            GUI.BeginClip(sceneR);
            Rect localScene = new Rect(0f, 0f, sceneR.width, sceneR.height);
            if (def.Id == "super_invis")
                DrawInvisPreviewScene(localScene, elapsed, alpha);
            else if (def.Id == "super_slowmo")
                DrawSlowMoPreviewScene(localScene, elapsed, alpha);
            else
                DrawFreezePreviewScene(localScene, elapsed, alpha);
            GUI.EndClip();

            // Cadre net autour de la scene
            GUI.color = new Color(accent.r, accent.g, accent.b, 0.72f * alpha);
            DrawRectOutline(sceneR, 1.5f);

            // Pied du panneau : description concise + statut
            GUI.color = new Color(1f, 1f, 1f, alpha);
            DrawShadowedLabel(
                new Rect(panelR.x + 12f, panelR.y + 182f, panelW - 24f, 28f),
                GetSimpleUpgradeTagline(def.Id),
                _spPrevFootStyle,
                GameCatalog.Hex("#e8dde4"),
                0.82f);

            DrawPreviewFooterStatus(new Rect(panelR.x + 12f, panelR.yMax - 25f, panelW - 24f, 18f), def, accent, keyHint, alpha);

            GUI.color = prevCol;
        }

        private void DrawPreviewMiniPill(Rect r, string text, Color accent, float alpha, string iconKey = null)
        {
            GUI.color = new Color(0.06f, 0.03f, 0.09f, 0.92f * alpha);
            GUI.DrawTexture(r, _whiteTex);
            GUI.color = new Color(accent.r, accent.g, accent.b, 0.55f * alpha);
            DrawRectOutline(r, 1f);

            float textX = r.x + 2f;
            float textW = r.width - 4f;
            if (!string.IsNullOrEmpty(iconKey))
            {
                Texture2D ic = PixelSpriteFactory.GetUiIcon(iconKey);
                if (ic != null)
                {
                    GUI.color = new Color(1f, 1f, 1f, alpha);
                    GUI.DrawTexture(new Rect(r.x + 4f, r.y + (r.height - 11f) * 0.5f, 11f, 11f), ic);
                    textX = r.x + 16f;
                    textW = Mathf.Max(16f, r.width - 18f);
                }
            }

            GUI.color = new Color(1f, 1f, 1f, alpha);
            DrawShadowedLabel(new Rect(textX, r.y, textW, r.height), text, _spPrevBadgeStyle, Color.Lerp(accent, Color.white, 0.42f), 0.85f);
        }

        private void DrawPreviewFooterStatus(Rect r, SuperPowerDef def, Color accent, string keyHint, float alpha)
        {
            bool owned = IsSuperPowerOwned(def.Id);
            bool equipped = owned && IsSuperPowerEquipped(def.Id);
            bool rankOk = CrimsonBalance.IsRankUnlocked(_state, def.RequiredRank);

            string statusTxt;
            Color bgCol;
            Color rimCol;
            Color txtCol;

            if (equipped)
            {
                statusTxt = CrimsonLoc.Pick6($"EQUIPE  {keyHint}", $"EQUIPPED  {keyHint}", $"EQUIPADO  {keyHint}", $"AUSGERUSTET  {keyHint}", $"EQUIPAGGIATO  {keyHint}", $"EQUIPADO  {keyHint}");
                bgCol = new Color(0.24f, 0.16f, 0.04f, 0.90f * alpha);
                rimCol = GameCatalog.Hex("#fde047");
                txtCol = GameCatalog.Hex("#fef08a");
            }
            else if (owned)
            {
                statusTxt = CrimsonLoc.Pick("CLIQUE POUR EQUIPER", "CLICK TO EQUIP", "CLIC PARA EQUIPAR");
                bgCol = new Color(accent.r * 0.18f, accent.g * 0.18f, accent.b * 0.24f, 0.88f * alpha);
                rimCol = accent;
                txtCol = Color.Lerp(accent, Color.white, 0.50f);
            }
            else if (rankOk)
            {
                statusTxt = CrimsonLoc.Pick6(
                    $"A DEBLOQUER  ({GameCatalog.FormatNumber(def.Cost)} Sang)",
                    $"UNLOCK FOR {GameCatalog.FormatNumber(def.Cost)} Blood",
                    $"DESBLOQUEAR ({GameCatalog.FormatNumber(def.Cost)} Sangre)",
                    $"FREISCHALTEN FUR {GameCatalog.FormatNumber(def.Cost)} Blut",
                    $"SBLOCCA PER {GameCatalog.FormatNumber(def.Cost)} Sangue",
                    $"DESBLOQUEAR POR {GameCatalog.FormatNumber(def.Cost)} Sangue");
                bgCol = new Color(0.14f, 0.05f, 0.11f, 0.88f * alpha);
                rimCol = GameCatalog.Hex("#f472b6");
                txtCol = GameCatalog.Hex("#fde2e8");
            }
            else
            {
                statusTxt = CrimsonLoc.Pick6($"RANG {def.RequiredRank} REQUIS", $"RANK {def.RequiredRank} REQUIRED", $"RANGO {def.RequiredRank} REQUERIDO", $"RANG {def.RequiredRank} BENOTIGT", $"RANGO {def.RequiredRank} RICHIESTO", $"RANK {def.RequiredRank} NECESSARIO");
                bgCol = new Color(0.10f, 0.07f, 0.13f, 0.88f * alpha);
                rimCol = CrimsonBalance.GetRankAccentColor(def.RequiredRank);
                txtCol = Color.Lerp(rimCol, Color.white, 0.30f);
            }

            GUI.color = bgCol;
            GUI.DrawTexture(r, _whiteTex);
            GUI.color = new Color(rimCol.r, rimCol.g, rimCol.b, 0.78f * alpha);
            DrawRectOutline(r, 1f);
            GUI.color = new Color(1f, 1f, 1f, alpha);
            DrawShadowedLabel(r, statusTxt, _spPrevStatusStyle, txtCol, 0.85f);
        }

        private Sprite GetPreviewVampireSprite(int dir, int frame, bool isIdle = false)
        {
            bool hair = _state != null && _state.upgrades.Contains("hair");
            bool eyes = _state != null && _state.upgrades.Contains("eyes");
            bool fangs = _state != null && _state.upgrades.Contains("fangs");
            bool cape = _state != null && _state.upgrades.Contains("cape");
            bool rose = _state != null && _state.upgrades.Contains("rose");
            bool wings = _state != null && _state.upgrades.Contains("wings");
            bool hasKingRegalia = _state != null && _state.vampireKingUnlocked;
            VampireAppearance appearance = WardrobeCatalog.BuildAppearance(_state);
            Sprite dressed = VampireDressArt.GetPose(appearance, dir, isIdle, false, isIdle ? Time.unscaledTime : frame * 0.14f);
            if (dressed != null) return dressed;
            bool hasGoldenGothic = appearance.OutfitId == "golden_gothic";
            bool showKingCrown = hasKingRegalia && appearance.ShowCrown;
            return PixelSpriteFactory.GetVampireSprite(
                hair, eyes, fangs, cape, rose, wings, dir, frame, isIdle,
                showKingCrown, hasKingRegalia, hasGoldenGothic, appearance);
        }

        // Garde les proportions du vampire, pieds en bas du cadre
        private void DrawPreviewVampire(Rect r, int dir, int frame, Color tint)
        {
            Sprite sp = GetPreviewVampireSprite(dir, frame);
            if (sp == null) return;
            float w = sp.rect.width, h = sp.rect.height, scale = Mathf.Min(r.height / h, r.width * 1.3f / w);
            DrawPreviewSprite(new Rect(r.center.x - w * scale * 0.5f, r.yMax - h * scale, w * scale, h * scale), sp, tint);
        }

        private void DrawPreviewSprite(Rect r, Sprite spr, Color tint, bool flipX = false)
        {
            if (spr == null || spr.texture == null) return;
            Texture2D tex = spr.texture;
            Rect tr = spr.textureRect;
            float invW = 1f / Mathf.Max(1f, tex.width);
            float invH = 1f / Mathf.Max(1f, tex.height);
            Rect uv = new Rect(tr.x * invW, tr.y * invH, tr.width * invW, tr.height * invH);
            if (flipX)
            {
                uv.x += uv.width;
                uv.width = -uv.width;
            }
            Color prev = GUI.color;
            GUI.color = tint;
            GUI.DrawTextureWithTexCoords(r, tex, uv);
            GUI.color = prev;
        }

        private void DrawPreviewRing(Vector2 center, float radius, float thickness, Color col, int segments)
        {
            if (radius <= 1f || segments < 6) return;
            Color prev = GUI.color;
            GUI.color = col;
            float step = Mathf.PI * 2f / segments;
            for (int i = 0; i < segments; i++)
            {
                float a = i * step;
                float px = center.x + Mathf.Cos(a) * radius - thickness * 0.5f;
                float py = center.y + Mathf.Sin(a) * radius - thickness * 0.5f;
                GUI.DrawTexture(new Rect(px, py, thickness, thickness), _whiteTex);
            }
            GUI.color = prev;
        }

        private void DrawPreviewLine(Vector2 a, Vector2 b, float width, Color col)
        {
            Vector2 delta = b - a;
            float len = delta.magnitude;
            if (len < 0.5f) return;
            Color prevCol = GUI.color;
            GUI.color = col;
            int steps = Mathf.Max(2, Mathf.CeilToInt(len / Mathf.Max(1f, width * 0.65f)));
            float half = width * 0.5f;
            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                float px = a.x + delta.x * t - half;
                float py = a.y + delta.y * t - half;
                GUI.DrawTexture(new Rect(px, py, width, width), _whiteTex);
            }
            GUI.color = prevCol;
        }

        // =====================================================================
        // SCENE 1 : INVISIBILITE (vampire translucide, brume, ? ennemis, sons graves)
        // =====================================================================
        private void DrawInvisPreviewScene(Rect r, float elapsed, float alpha)
        {
            // Decor nuit gothique
            GUI.color = new Color(0.035f, 0.032f, 0.095f, alpha);
            GUI.DrawTexture(r, _whiteTex);
            GUI.color = new Color(0.08f, 0.06f, 0.16f, 0.72f * alpha);
            GUI.DrawTexture(new Rect(0f, 0f, r.width, 46f), _whiteTex);

            // Lune et etoiles discretes
            GUI.color = new Color(0.75f, 0.82f, 1f, 0.25f * alpha);
            GUI.DrawTexture(new Rect(202f, 10f, 18f, 18f), _whiteTex);
            GUI.color = new Color(0.05f, 0.045f, 0.12f, alpha);
            GUI.DrawTexture(new Rect(207f, 10f, 15f, 15f), _whiteTex);

            // Sol pave de campus
            GUI.color = new Color(0.07f, 0.06f, 0.13f, alpha);
            GUI.DrawTexture(new Rect(0f, 76f, r.width, r.height - 76f), _whiteTex);
            GUI.color = new Color(0.28f, 0.30f, 0.55f, 0.35f * alpha);
            GUI.DrawTexture(new Rect(0f, 76f, r.width, 1f), _whiteTex);

            // Brume etheree nacree flottante + particules astrales montantes
            for (int i = 0; i < 4; i++)
            {
                float mx = Mathf.Repeat(elapsed * (16f + i * 6f) + i * 64f, r.width + 76f) - 76f;
                float my = 34f + i * 13f + Mathf.Sin(elapsed * 1.9f + i) * 4f;
                GUI.color = new Color(0.76f, 0.72f, 1.0f, 0.14f * alpha);
                GUI.DrawTexture(new Rect(mx, my, 74f, 10f), _whiteTex);
            }
            for (int m = 0; m < 10; m++)
            {
                float rise = Mathf.Repeat(elapsed * (0.28f + (m % 3) * 0.08f) + m * 0.17f, 1f);
                float mx = 14f + (m * 23f) % (r.width - 28f) + Mathf.Sin(elapsed * 2.4f + m) * 5f;
                float my = Mathf.Lerp(r.height - 26f, 10f, rise);
                float mf = Mathf.Sin(rise * Mathf.PI) * alpha;
                GUI.color = new Color(0.88f, 0.94f, 1.0f, 0.55f * mf);
                GUI.DrawTexture(new Rect(mx, my, 2.5f, 2.5f), _whiteTex);
            }

            float cycle = Mathf.Repeat(elapsed, 4.0f) / 4.0f;
            float vampX = Mathf.Lerp(16f, 200f, cycle);
            float vampY = 44f + Mathf.Sin(elapsed * 3.8f) * 3.5f;
            int vampFrame = Mathf.FloorToInt(elapsed * 7f) % 4;

            // Trainee etheree nacree du vampire
            for (int t = 3; t >= 1; t--)
            {
                float tx = vampX - t * 14f;
                if (tx < -20f) continue;
                DrawPreviewVampire(new Rect(tx, vampY + t * 0.6f, 28f, 28f), 3, vampFrame, new Color(0.80f, 0.78f, 1f, (0.22f - t * 0.055f) * alpha));
            }

            // Double halo ethere lavande/perle + vampire levitant tres translucide
            DrawPreviewRing(new Vector2(vampX + 14f, vampY + 18f), 14f + Mathf.Sin(elapsed * 3.2f) * 1.8f, 2f, new Color(0.76f, 0.72f, 1f, 0.38f * alpha), 18);
            DrawPreviewRing(new Vector2(vampX + 14f, vampY + 26f), 10f, 1.5f, new Color(0.88f, 0.95f, 1f, 0.42f * alpha), 14);
            float ghostAlpha = (0.28f + 0.14f * Mathf.Sin(elapsed * 5.2f)) * alpha;
            DrawPreviewVampire(new Rect(vampX, vampY, 28f, 28f), 3, vampFrame, new Color(0.86f, 0.88f, 1f, ghostAlpha));

            // Chasseur & Loup-Garou qui patrouillent devant sans le voir + "?" animes
            float hunterX = 148f + Mathf.Sin(elapsed * 1.45f) * 36f;
            bool hunterLeft = Mathf.Cos(elapsed * 1.45f) < 0f;
            int enemyFrame = Mathf.FloorToInt(elapsed * 5f) % 4;
            DrawPreviewSprite(new Rect(hunterX, 46f, 28f, 28f), PixelSpriteFactory.GetHunterSprite(enemyFrame, false), new Color(1f, 1f, 1f, 0.94f * alpha), hunterLeft);

            float wolfX = 76f + Mathf.Sin(elapsed * 1.35f + 2.2f) * 34f;
            bool wolfLeft = Mathf.Cos(elapsed * 1.35f + 2.2f) < 0f;
            DrawPreviewSprite(new Rect(wolfX, 50f, 28f, 26f), PixelSpriteFactory.GetWerewolfSprite(enemyFrame, false), new Color(1f, 1f, 1f, 0.94f * alpha), wolfLeft);

            float qBob1 = Mathf.Sin(elapsed * 5.2f) * 2.5f;
            float qBob2 = Mathf.Sin(elapsed * 5.2f + 1.7f) * 2.5f;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            DrawShadowedLabel(new Rect(hunterX + 4f, 28f + qBob1, 20f, 16f), "?", _spPrevAlertStyle, GameCatalog.Hex("#fde047"), 0.90f);
            DrawShadowedLabel(new Rect(wolfX + 4f, 32f + qBob2, 20f, 16f), "?", _spPrevAlertStyle, GameCatalog.Hex("#93c5fd"), 0.90f);

            // Bandeau bas : egaliseur audio graves + label SONS GRAVES
            Rect eqBar = new Rect(0f, r.height - 23f, r.width, 23f);
            GUI.color = new Color(0.03f, 0.02f, 0.07f, 0.86f * alpha);
            GUI.DrawTexture(eqBar, _whiteTex);
            for (int b = 0; b < 8; b++)
            {
                float bassWeight = 1f - b * 0.09f;
                float h = Mathf.Clamp(3f + bassWeight * (7f + 5f * Mathf.Sin(elapsed * 2.4f - b * 0.55f)), 2f, 15f);
                GUI.color = Color.Lerp(GameCatalog.Hex("#6366f1"), GameCatalog.Hex("#38bdf8"), b / 7f) * new Color(1f, 1f, 1f, 0.88f * alpha);
                GUI.DrawTexture(new Rect(10f + b * 7f, eqBar.yMax - 4f - h, 4.5f, h), _whiteTex);
            }
            GUI.color = new Color(1f, 1f, 1f, alpha);
            DrawShadowedLabel(
                new Rect(72f, eqBar.y + 3f, r.width - 78f, 17f),
                CrimsonLoc.Pick("EFFET ETHERE  |  SONS GRAVES", "ETHEREAL VEIL  |  DEEP AUDIO", "EFECTO ETEREO  |  SONIDO GRAVE"),
                _spPrevSceneLabelStyle,
                GameCatalog.Hex("#a5b4fc"),
                0.85f);
        }

        // =====================================================================
        // SCENE 2 : TEMPS RALENTI (horloge TIC/TAC, ennemis x0.5, vampire rapide)
        // =====================================================================
        private void DrawSlowMoPreviewScene(Rect r, float elapsed, float alpha)
        {
            // Fond violet chrono
            GUI.color = new Color(0.055f, 0.024f, 0.11f, alpha);
            GUI.DrawTexture(r, _whiteTex);

            Vector2 clockC = new Vector2(120f, 50f);

            // Anneaux chrono violets/cyan pulsants
            float wave1 = Mathf.Repeat(elapsed * 0.45f, 1f);
            float wave2 = Mathf.Repeat(elapsed * 0.45f + 0.5f, 1f);
            DrawPreviewRing(clockC, 22f + wave1 * 68f, 1.5f, new Color(0.75f, 0.52f, 0.99f, (1f - wave1) * 0.34f * alpha), 28);
            DrawPreviewRing(clockC, 22f + wave2 * 68f, 1.5f, new Color(0.40f, 0.90f, 0.98f, (1f - wave2) * 0.28f * alpha), 28);

            // Grand cadran d'horloge au centre-fond (12 points d'heures + 2 aiguilles)
            DrawPreviewRing(clockC, 36f, 2f, new Color(0.75f, 0.52f, 0.99f, 0.55f * alpha), 32);
            for (int h = 0; h < 12; h++)
            {
                float ang = (h / 12f) * Mathf.PI * 2f - Mathf.PI * 0.5f;
                Vector2 dot = clockC + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 31f;
                GUI.color = new Color(0.86f, 0.76f, 1f, (h % 3 == 0 ? 0.85f : 0.45f) * alpha);
                float ds = h % 3 == 0 ? 3f : 2f;
                GUI.DrawTexture(new Rect(dot.x - ds * 0.5f, dot.y - ds * 0.5f, ds, ds), _whiteTex);
            }

            // Trotteuse qui saute en rythme TIC / TAC toutes les 0.65s
            int tickStep = Mathf.FloorToInt(elapsed / 0.65f);
            float tickFrac = Mathf.Repeat(elapsed, 0.65f) / 0.65f;
            float secAng = (tickStep % 12) * (Mathf.PI * 2f / 12f) - Mathf.PI * 0.5f;
            float hrAng = elapsed * 0.22f - Mathf.PI * 0.5f;

            DrawPreviewLine(clockC, clockC + new Vector2(Mathf.Cos(hrAng), Mathf.Sin(hrAng)) * 18f, 2.5f, new Color(0.95f, 0.85f, 1f, 0.72f * alpha));
            DrawPreviewLine(clockC, clockC + new Vector2(Mathf.Cos(secAng), Mathf.Sin(secAng)) * 28f, 1.6f, new Color(0.40f, 0.92f, 1f, 0.92f * alpha));
            GUI.color = new Color(1f, 1f, 1f, 0.90f * alpha);
            GUI.DrawTexture(new Rect(clockC.x - 2f, clockC.y - 2f, 4f, 4f), _whiteTex);

            // Clignotement TIC / TAC synchronise
            bool isTic = (tickStep % 2) == 0;
            float beatGlow = Mathf.Clamp01(1f - tickFrac * 1.4f);
            GUI.color = new Color(1f, 1f, 1f, alpha);
            DrawShadowedLabel(
                new Rect(42f, 12f, 38f, 16f),
                "TIC",
                _spPrevAlertStyle,
                isTic ? Color.Lerp(GameCatalog.Hex("#c084fc"), Color.white, beatGlow * 0.6f) : new Color(0.55f, 0.45f, 0.68f, 0.35f),
                0.85f);
            DrawShadowedLabel(
                new Rect(160f, 12f, 38f, 16f),
                "TAC",
                _spPrevAlertStyle,
                !isTic ? Color.Lerp(GameCatalog.Hex("#67e8f9"), Color.white, beatGlow * 0.6f) : new Color(0.55f, 0.45f, 0.68f, 0.35f),
                0.85f);

            // Ennemis & carreau d'argent au ralenti x0.5
            int slowFrame = Mathf.FloorToInt(elapsed * 2.2f) % 4;
            float wolfX = 18f + Mathf.Repeat(elapsed * 12f, 64f);
            DrawPreviewSprite(new Rect(wolfX, 56f, 26f, 24f), PixelSpriteFactory.GetWerewolfSprite(slowFrame, false), new Color(0.76f, 0.72f, 0.92f, 0.88f * alpha));

            DrawPreviewSprite(new Rect(198f, 52f, 26f, 26f), PixelSpriteFactory.GetHunterSprite(slowFrame, true), new Color(0.76f, 0.72f, 0.92f, 0.88f * alpha), true);

            float boltX = Mathf.Lerp(192f, 34f, Mathf.Repeat(elapsed * 0.24f, 1f));
            GUI.color = new Color(0.75f, 0.85f, 1f, 0.28f * alpha);
            GUI.DrawTexture(new Rect(boltX + 10f, 63f, 22f, 2f), _whiteTex);
            DrawPreviewSprite(new Rect(boltX, 57f, 14f, 14f), PixelSpriteFactory.GetSilverBoltSprite(), new Color(0.88f, 0.92f, 1f, 0.95f * alpha), true);

            // Vampire tres rapide avec 3 images fantomes cyan/violet
            float fastCycle = Mathf.Repeat(elapsed * 0.72f, 1f);
            float vampX = Mathf.Lerp(14f, 202f, fastCycle);
            float vampY = 68f - Mathf.Sin(fastCycle * Mathf.PI) * 14f;
            int fastFrame = Mathf.FloorToInt(elapsed * 12f) % 4;
            for (int g = 3; g >= 1; g--)
            {
                float gx = vampX - g * 13f;
                Color gCol = g % 2 == 0 ? GameCatalog.Hex("#c084fc") : GameCatalog.Hex("#67e8f9");
                gCol.a = (0.48f - g * 0.11f) * alpha;
                DrawPreviewVampire(new Rect(gx, vampY, 28f, 28f), 3, fastFrame, gCol);
            }
            DrawPreviewVampire(new Rect(vampX, vampY, 28f, 28f), 3, fastFrame, new Color(1f, 1f, 1f, alpha));

            // Bandeau bas
            Rect botBar = new Rect(0f, r.height - 21f, r.width, 21f);
            GUI.color = new Color(0.04f, 0.015f, 0.08f, 0.88f * alpha);
            GUI.DrawTexture(botBar, _whiteTex);
            GUI.color = new Color(1f, 1f, 1f, alpha);
            DrawShadowedLabel(
                botBar,
                CrimsonLoc.Pick("MUSIQUE RALENTIE + HORLOGE", "SLOWED MUSIC + CLOCK", "MUSICA LENTA + RELOJ"),
                _spPrevSceneLabelStyle,
                GameCatalog.Hex("#d8b4fe"),
                0.85f);
        }

        // =====================================================================
        // SCENE 3 : GEL GLACIAL (cycle 4.2s : charge -> onde -> blocs glace -> eclats)
        // =====================================================================
        private void DrawFreezePreviewScene(Rect r, float elapsed, float alpha)
        {
            float phase = Mathf.Repeat(elapsed, 4.2f);
            bool isApproach = phase < 0.6f;
            bool isFrozen = phase >= 0.6f && phase < 3.4f;
            bool isShatter = phase >= 3.4f;

            // Fond nuit glaciale
            GUI.color = new Color(0.028f, 0.072f, 0.125f, alpha);
            GUI.DrawTexture(r, _whiteTex);
            GUI.color = new Color(0.06f, 0.14f, 0.22f, alpha);
            GUI.DrawTexture(new Rect(0f, 76f, r.width, r.height - 76f), _whiteTex);
            GUI.color = new Color(0.45f, 0.82f, 1f, 0.40f * alpha);
            GUI.DrawTexture(new Rect(0f, 76f, r.width, 1f), _whiteTex);

            // Positions des ennemis selon la phase
            float approachT = Mathf.Clamp01(phase / 0.6f);
            float hunterX = isApproach ? Mathf.Lerp(16f, 52f, approachT) : 52f;
            float wolfX = isApproach ? Mathf.Lerp(196f, 160f, approachT) : 160f;
            int enemyFrame = isFrozen ? 0 : (Mathf.FloorToInt(elapsed * 8f) % 4);

            // Position du vampire : au centre a l'impact, puis passe a cote en securite
            float vampX = 106f;
            float vampY = 54f;
            int vampDir = 0;
            int vampFrame = Mathf.FloorToInt(elapsed * 7f) % 4;
            if (isFrozen)
            {
                float walkT = (phase - 0.6f) / 2.8f;
                vampX = 106f + Mathf.Sin(walkT * Mathf.PI * 2f) * 62f;
                vampY = 58f + Mathf.Cos(walkT * Mathf.PI * 2f) * 10f;
                vampDir = Mathf.Cos(walkT * Mathf.PI * 2f) >= 0f ? 3 : 2;
            }

            // Ennemis (teintes bleu glacier si geles)
            Color enemyTint = isFrozen
                ? new Color(0.55f, 0.88f, 1f, 0.96f * alpha)
                : new Color(1f, 1f, 1f, 0.95f * alpha);
            Rect hunterR = new Rect(hunterX, 46f, 28f, 28f);
            Rect wolfR = new Rect(wolfX, 48f, 28f, 26f);

            DrawPreviewSprite(hunterR, PixelSpriteFactory.GetHunterSprite(enemyFrame, isApproach), enemyTint, false);
            DrawPreviewSprite(wolfR, PixelSpriteFactory.GetWerewolfSprite(enemyFrame, isApproach), enemyTint, true);

            if (isApproach)
            {
                GUI.color = new Color(1f, 1f, 1f, alpha);
                DrawShadowedLabel(new Rect(hunterX + 6f, 29f, 16f, 16f), "!", _spPrevAlertStyle, GameCatalog.Hex("#fb7185"), 0.90f);
                DrawShadowedLabel(new Rect(wolfX + 6f, 31f, 16f, 16f), "!", _spPrevAlertStyle, GameCatalog.Hex("#fb7185"), 0.90f);
            }

            // Blocs de glace autour du Chasseur et du Loup (0.6s - 3.4s)
            if (isFrozen)
            {
                Sprite iceSpr = GetIcePrisonSprite();
                float iceAppear = Mathf.Clamp01((phase - 0.6f) / 0.14f);
                DrawIcePrisonOnRect(hunterR, iceSpr, iceAppear * alpha);
                DrawIcePrisonOnRect(wolfR, iceSpr, iceAppear * alpha);

                // Flocons qui tombent doucement
                for (int f = 0; f < 14; f++)
                {
                    float fx = Mathf.Repeat(f * 19.3f + elapsed * (8f + (f % 3) * 4f), r.width);
                    float fy = Mathf.Repeat(f * 13.7f + elapsed * (22f + (f % 4) * 7f), r.height - 24f);
                    float fs = (f % 3 == 0) ? 3f : 2f;
                    GUI.color = new Color(0.84f, 0.96f, 1f, 0.72f * alpha);
                    GUI.DrawTexture(new Rect(fx, fy, fs, fs), _whiteTex);
                }
            }

            // Onde de givre circulaire a 0.6s - 1.15s
            if (phase >= 0.6f && phase < 1.15f)
            {
                float burstT = (phase - 0.6f) / 0.55f;
                float radius = Mathf.Lerp(10f, 128f, EaseOutCubic(burstT));
                float ringA = (1f - burstT) * alpha;
                DrawPreviewRing(new Vector2(120f, 64f), radius, 3f, new Color(0.76f, 0.95f, 1f, 0.92f * ringA), 34);
                DrawPreviewRing(new Vector2(120f, 64f), radius * 0.72f, 2f, new Color(0.22f, 0.74f, 0.97f, 0.70f * ringA), 26);

                if (burstT < 0.25f)
                {
                    GUI.color = new Color(0.75f, 0.95f, 1f, (1f - burstT / 0.25f) * 0.28f * alpha);
                    GUI.DrawTexture(r, _whiteTex);
                }
            }

            // Eclats de cristaux blancs/cyan a la fin (3.4s - 4.2s)
            if (isShatter)
            {
                float shT = (phase - 3.4f) / 0.8f;
                DrawIceShatterBurst(hunterR.center, shT, alpha);
                DrawIceShatterBurst(wolfR.center, shT, alpha);
            }

            // Vampire en securite au premier plan
            DrawPreviewVampire(new Rect(vampX, vampY, 28f, 28f), vampDir, vampFrame, new Color(1f, 1f, 1f, alpha));

            // Bandeau bas
            Rect botBar = new Rect(0f, r.height - 21f, r.width, 21f);
            GUI.color = new Color(0.02f, 0.05f, 0.10f, 0.88f * alpha);
            GUI.DrawTexture(botBar, _whiteTex);
            GUI.color = new Color(1f, 1f, 1f, alpha);
            DrawShadowedLabel(
                botBar,
                CrimsonLoc.Pick("TOUS ENNEMIS GELES 5s + SON GLACE", "ALL ENEMIES FROZEN 5s + ICE SFX", "ENEMIGOS CONGELADOS 5s + HIELO"),
                _spPrevSceneLabelStyle,
                GameCatalog.Hex("#7dd3fc"),
                0.85f);
        }

        private void DrawIcePrisonOnRect(Rect enemyR, Sprite iceSpr, float alpha)
        {
            Rect iceR = new Rect(enemyR.x - 5f, enemyR.y - 6f, enemyR.width + 10f, enemyR.height + 10f);
            if (iceSpr != null)
            {
                DrawPreviewSprite(iceR, iceSpr, new Color(0.86f, 0.97f, 1f, 0.90f * alpha));
            }
            else
            {
                GUI.color = new Color(0.45f, 0.85f, 1f, 0.36f * alpha);
                GUI.DrawTexture(iceR, _whiteTex);
                GUI.color = new Color(0.85f, 0.98f, 1f, 0.88f * alpha);
                DrawRectOutline(iceR, 1.5f);
            }
        }

        private void DrawIceShatterBurst(Vector2 origin, float t, float alpha)
        {
            float fade = Mathf.Clamp01(1f - t);
            for (int i = 0; i < 8; i++)
            {
                float ang = (i / 8f) * Mathf.PI * 2f + 0.35f;
                float dist = t * (26f + (i % 3) * 10f);
                float sx = origin.x + Mathf.Cos(ang) * dist;
                float sy = origin.y + Mathf.Sin(ang) * dist + t * t * 18f;
                float sz = Mathf.Lerp(4.5f, 2f, t);
                GUI.color = (i % 2 == 0 ? Color.white : GameCatalog.Hex("#38bdf8")) * new Color(1f, 1f, 1f, fade * alpha);
                GUI.DrawTexture(new Rect(sx - sz * 0.5f, sy - sz * 0.5f, sz, sz), _whiteTex);
            }
        }
    }
}

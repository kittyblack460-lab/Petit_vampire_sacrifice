using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private Texture2D _minimapRadarMaskTex;
        private Texture2D _minimapRadarPreviewRingTex;
        private const float MinimapRadarMaskUvRadius = 0.44f;

        private float GetMinimapRadarRadius()
        {
            return CrimsonBalance.CalcRadarRadius(_state);
        }

        private bool IsWithinRadarRange(Vector2 worldPos)
        {
            float r = GetMinimapRadarRadius();
            if (float.IsInfinity(r)) return true;
            return (worldPos - _playerPos).sqrMagnitude <= r * r;
        }

        private void EnsureMinimapRadarTextures()
        {
            if (_minimapRadarMaskTex != null && _minimapRadarPreviewRingTex != null) return;

            const int sz = 128;
            const float half = (sz - 1) * 0.5f;
            const float rUv = MinimapRadarMaskUvRadius;
            Color fogCol = new Color(0.03f, 0.01f, 0.06f, 0.68f);
            Color ringCol = new Color(0.95f, 0.72f, 0.42f, 0.82f);
            Color innerGlowCol = new Color(0.92f, 0.18f, 0.34f, 0.16f);

            _minimapRadarMaskTex = new Texture2D(sz, sz, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            _minimapRadarPreviewRingTex = new Texture2D(sz, sz, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            Color[] maskPixels = new Color[sz * sz];
            Color[] previewPixels = new Color[sz * sz];
            for (int py = 0; py < sz; py++)
            {
                float dy = (py - half) / sz;
                for (int px = 0; px < sz; px++)
                {
                    float dx = (px - half) / sz;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    int idx = py * sz + px;

                    // 1. Masque brouillard + anneau cramoisi-or
                    if (d < rUv - 0.045f)
                    {
                        maskPixels[idx] = new Color(0f, 0f, 0f, 0f);
                    }
                    else if (d < rUv - 0.012f)
                    {
                        float t = Mathf.InverseLerp(rUv - 0.045f, rUv - 0.012f, d);
                        maskPixels[idx] = new Color(innerGlowCol.r, innerGlowCol.g, innerGlowCol.b, innerGlowCol.a * t);
                    }
                    else if (d <= rUv + 0.010f)
                    {
                        float distRing = Mathf.Abs(d - rUv) / 0.012f;
                        float ringStrength = Mathf.Clamp01(1f - distRing * 0.65f);
                        maskPixels[idx] = Color.Lerp(fogCol, ringCol, ringStrength);
                    }
                    else if (d <= rUv + 0.026f)
                    {
                        float t = Mathf.InverseLerp(rUv + 0.010f, rUv + 0.026f, d);
                        maskPixels[idx] = Color.Lerp(new Color(ringCol.r, ringCol.g, ringCol.b, ringCol.a * 0.45f), fogCol, t);
                    }
                    else
                    {
                        maskPixels[idx] = fogCol;
                    }

                    // 2. Anneau dore d'apercu (survol de la relique Vision Nocturne)
                    float distPrev = Mathf.Abs(d - rUv);
                    if (distPrev < 0.020f)
                    {
                        float a = Mathf.Clamp01(1f - distPrev / 0.020f);
                        previewPixels[idx] = new Color(0.98f, 0.84f, 0.42f, a * 0.85f);
                    }
                    else
                    {
                        previewPixels[idx] = new Color(0f, 0f, 0f, 0f);
                    }
                }
            }

            _minimapRadarMaskTex.SetPixels(maskPixels);
            _minimapRadarMaskTex.Apply();
            _minimapRadarPreviewRingTex.SetPixels(previewPixels);
            _minimapRadarPreviewRingTex.Apply();
        }

        private void DrawMinimapRadarCircle(Rect innerR, float sx, float sy, float radius, Texture2D tex, Color tint)
        {
            if (tex == null || radius <= 0.1f || float.IsInfinity(radius)) return;
            float rx = radius * sx;
            float ry = radius * sy;
            if (rx <= 0.5f || ry <= 0.5f) return;

            float pxRel = _playerPos.x * sx;
            float pyRel = _playerPos.y * sy;
            float rUv = MinimapRadarMaskUvRadius;
            float uvW = (innerR.width / rx) * rUv;
            float uvH = (innerR.height / ry) * rUv;
            float uvX = 0.5f - (pxRel / rx) * rUv;
            float uvY = 0.5f - (pyRel / ry) * rUv;

            Color prev = GUI.color;
            GUI.color = tint;
            GUI.DrawTextureWithTexCoords(innerR, tex, new Rect(uvX, uvY, uvW, uvH));
            GUI.color = prev;
        }

        private void DrawMinimap(float x, float y, float w, float h, float alphaMult = 1f)
        {
            Rect mapR = new Rect(x, y, w, h);
            float mapHov = TrackHudHover("hud_minimap", mapR, alphaMult > 0.5f);
            GUI.color = new Color(1f, 1f, 1f, (0.82f + mapHov * 0.16f) * alphaMult);
            GUI.Box(mapR, GUIContent.none, _panelStyle);
            float pad = 5f;
            float iw = w - pad * 2f;
            float ih = h - pad * 2f;
            float ix = x + pad;
            float iy = y + pad;
            float sx = iw / WorldConfig.WorldW;
            float sy = ih / WorldConfig.WorldH;

            MapVariantDefinition activeMap = GetActiveMap();
            if (activeMap.RectObstacles != null)
            {
                for (int i = 0; i < activeMap.RectObstacles.Length; i++)
                {
                    MapObstacleRect obs = activeMap.RectObstacles[i];
                    if (obs == null || !obs.DrawOnMinimap) continue;
                    Color oc = obs.MinimapColor;
                    GUI.color = new Color(oc.r, oc.g, oc.b, oc.a * alphaMult);
                    float ox = ix + obs.Bounds.x * sx;
                    float oy = iy + ih - (obs.Bounds.yMax * sy);
                    GUI.DrawTexture(new Rect(ox, oy, Mathf.Max(2f, obs.Bounds.width * sx), Mathf.Max(2f, obs.Bounds.height * sy)), _whiteTex);
                }
            }

            GUI.color = new Color(0.19f, 0.09f, 0.20f, alphaMult);
            if (activeMap.Buildings != null)
            {
                for (int i = 0; i < activeMap.Buildings.Length; i++)
                {
                    BuildingData b = activeMap.Buildings[i];
                    if (b == null) continue;
                    float bx = ix + b.Bounds.x * sx;
                    float by = iy + ih - (b.Bounds.yMax * sy);
                    GUI.DrawTexture(new Rect(bx, by, b.Bounds.width * sx, b.Bounds.height * sy), _whiteTex);
                }
            }

            float altarX = ix + WorldConfig.AltarPos.x * sx;
            float altarY = iy + ih - WorldConfig.AltarPos.y * sy;
            if (IsAltarSanctuaryActive())
            {
                float sancW = WorldConfig.AltarSanctuaryRadius * 2f * sx;
                float sancH = WorldConfig.AltarSanctuaryRadius * 2f * sy;
                float sancAlpha = (IsPlayerAtAltar() ? 0.42f : 0.24f) * alphaMult;
                GUI.color = new Color(0.95f, 0.80f, 0.45f, sancAlpha);
                GUI.DrawTexture(new Rect(altarX - sancW * 0.5f, altarY - sancH * 0.5f, sancW, sancH), _whiteTex);
            }
            float altarPulse = 4.5f + Mathf.Sin(Time.unscaledTime * 4f) * 1.2f;
            GUI.color = new Color(0.77f, 0.07f, 0.18f, alphaMult);
            GUI.DrawTexture(new Rect(altarX - altarPulse * 0.5f, altarY - altarPulse * 0.5f, altarPulse, altarPulse), _whiteTex);

            Color girlCol = GameCatalog.Hex("#ef1d42");
            foreach (GirlEntity g in _roamingGirls)
            {
                if (g.IsTeddyBearGirl) continue;
                if (!IsWithinRadarRange(g.Pos)) continue;
                GUI.color = new Color(girlCol.r, girlCol.g, girlCol.b, alphaMult);
                GUI.DrawTexture(new Rect(ix + g.Pos.x * sx - 1f, iy + ih - g.Pos.y * sy - 1f, 2.5f, 2.5f), _whiteTex);
            }
            DrawGirlCliqueMinimapPing(ix, iy, ih, sx, sy, alphaMult);

            float enemyWave = Mathf.Repeat(Time.unscaledTime * 2.2f, 1f);
            foreach (EnemyEntity e in _enemies)
            {
                if (e.Kind == EnemyKind.Varehim) continue;
                if (!IsWithinRadarRange(e.Pos)) continue;
                Color ec = e.Kind == EnemyKind.HunterElite ? GameCatalog.Hex("#f2cc72")
                    : (e.Kind == EnemyKind.PackHound ? GameCatalog.Hex("#a3e635")
                    : (e.Kind == EnemyKind.Exorcist ? GameCatalog.Hex("#67e8f9")
                    : (e.Kind == EnemyKind.Hunter ? GameCatalog.Hex("#66d9ff")
                    : (e.Kind == EnemyKind.WerewolfBoss ? GameCatalog.Hex("#ff2a55")
                    : (e.Kind == EnemyKind.WerewolfAlpha ? GameCatalog.Hex("#ef1d42") : GameCatalog.Hex("#ff9c42"))))));
                float ex = ix + e.Pos.x * sx;
                float ey = iy + ih - e.Pos.y * sy;
                float pingS = (e.Kind == EnemyKind.WerewolfBoss ? 6f : 4f) + enemyWave * 8f;
                GUI.color = new Color(ec.r, ec.g, ec.b, (1f - enemyWave) * 0.55f * alphaMult);
                GUI.DrawTexture(new Rect(ex - pingS * 0.5f, ey - pingS * 0.5f, pingS, pingS), _whiteTex);
                GUI.color = new Color(ec.r, ec.g, ec.b, alphaMult);
                float dotS = e.Kind == EnemyKind.WerewolfBoss ? 7.5f : ((e.Kind == EnemyKind.HunterElite || e.Kind == EnemyKind.WerewolfAlpha) ? 6f : 5f);
                GUI.DrawTexture(new Rect(ex - dotS * 0.5f, ey - dotS * 0.5f, dotS, dotS), _whiteTex);
            }

            DrawSolarSpotlightsOnMinimap(ix, iy, ih, sx, sy, alphaMult);
            DrawNgPlusMinimapMarkers(ix, iy, ih, sx, sy, alphaMult);

            DrawBossMinimapMarkers(ix, iy, ih, sx, sy, alphaMult);
            DrawMorganaMinimapMarker(ix, iy, ih, sx, sy, alphaMult);
            DrawMerchantMinimapMarkers(ix, iy, ih, sx, sy, alphaMult);

            // Brouillard de guerre + anneau de portee radar (tant que Vision Nocturne < Niv.4)
            float radarRadius = GetMinimapRadarRadius();
            if (!float.IsInfinity(radarRadius))
            {
                EnsureMinimapRadarTextures();
                Rect innerR = new Rect(ix, iy, iw, ih);
                DrawMinimapRadarCircle(innerR, sx, sy, radarRadius, _minimapRadarMaskTex, new Color(1f, 1f, 1f, alphaMult));

                // Apercu du prochain palier si le joueur survole la relique Vision Nocturne
                if (_drawerOpen && _spiderPreviewId == "meta_radar")
                {
                    int curLvl = CrimsonBalance.GetMetaLevel(_state, "meta_radar");
                    float nextRadius = CrimsonBalance.CalcRadarRadiusForLevel(curLvl + 1);
                    float prevPulse = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 6f);
                    if (float.IsInfinity(nextRadius))
                    {
                        GUI.color = new Color(0.98f, 0.84f, 0.42f, (0.35f + 0.45f * prevPulse) * alphaMult);
                        GUI.DrawTexture(new Rect(ix, iy, iw, 1.5f), _whiteTex);
                        GUI.DrawTexture(new Rect(ix, iy + ih - 1.5f, iw, 1.5f), _whiteTex);
                        GUI.DrawTexture(new Rect(ix, iy, 1.5f, ih), _whiteTex);
                        GUI.DrawTexture(new Rect(ix + iw - 1.5f, iy, 1.5f, ih), _whiteTex);
                    }
                    else
                    {
                        DrawMinimapRadarCircle(innerR, sx, sy, nextRadius, _minimapRadarPreviewRingTex,
                            new Color(1f, 1f, 1f, (0.45f + 0.55f * prevPulse) * alphaMult));
                    }
                }
            }

            // Marqueurs Rose Scellee & Varehim toujours visibles sur toute la minimap (au-dessus du brouillard radar)
            for (int i = 0; i < _roamingGirls.Count; i++)
            {
                GirlEntity g = _roamingGirls[i];
                if (g == null || !g.IsTeddyBearGirl) continue;
                float tx = ix + g.Pos.x * sx;
                float ty = iy + ih - g.Pos.y * sy;
                float prog = Mathf.Clamp01(g.CharmProgress);
                int wiltStage = GetSealedRoseWiltStage(prog, false);
                string roseIconKey = wiltStage >= 3 ? "sealed_rose_dark" : (wiltStage >= 1 ? "sealed_rose_wilting" : "sealed_rose");
                float blink = 0.45f + 0.55f * Mathf.Sin(Time.unscaledTime * (wiltStage >= 3 ? 9f : 5.5f));
                Color haloCol = wiltStage >= 3
                    ? GameCatalog.Hex("#ef1d42")
                    : (wiltStage >= 1 ? GameCatalog.Hex("#a855f7") : GameCatalog.Hex("#fde047"));
                float haloS = 11f + blink * 4f;
                GUI.color = new Color(haloCol.r, haloCol.g, haloCol.b, (0.24f + 0.30f * blink) * alphaMult);
                GUI.DrawTexture(new Rect(tx - haloS * 0.5f, ty - haloS * 0.5f, haloS, haloS), _whiteTex);

                Texture2D roseIcon = PixelSpriteFactory.GetUiIcon(roseIconKey);
                if (roseIcon != null)
                {
                    GUI.color = new Color(1f, 1f, 1f, alphaMult);
                    GUI.DrawTexture(new Rect(tx - 6f, ty - 6f, 12f, 12f), roseIcon);
                }
            }

            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e == null || e.Kind != EnemyKind.Varehim) continue;
                float ex = ix + e.Pos.x * sx;
                float ey = iy + ih - e.Pos.y * sy;
                Color vc = Color.Lerp(GameCatalog.Hex("#c026d3"), GameCatalog.Hex("#ef1d42"), 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 11f));
                float pingS = 6f + enemyWave * 11f;
                GUI.color = new Color(vc.r, vc.g, vc.b, (1f - enemyWave) * 0.72f * alphaMult);
                GUI.DrawTexture(new Rect(ex - pingS * 0.5f, ey - pingS * 0.5f, pingS, pingS), _whiteTex);
                GUI.color = new Color(vc.r, vc.g, vc.b, alphaMult);
                GUI.DrawTexture(new Rect(ex - 3.5f, ey - 3.5f, 7f, 7f), _whiteTex);
            }

            float px = ix + _playerPos.x * sx;
            float py = iy + ih - _playerPos.y * sy;
            float pWave = Mathf.Repeat(Time.unscaledTime * 1.3f, 1f);
            float pRing = 4f + pWave * 7f;
            GUI.color = new Color(0.95f, 0.80f, 0.45f, (1f - pWave) * 0.45f * alphaMult);
            GUI.DrawTexture(new Rect(px - pRing * 0.5f, py - pRing * 0.5f, pRing, pRing), _whiteTex);
            GUI.color = new Color(0.95f, 0.80f, 0.45f, alphaMult);
            GUI.DrawTexture(new Rect(px - 2f, py - 2f, 4f, 4f), _whiteTex);
            if (mapHov > 0.01f) DrawBloodyHoverOverlay(mapR, mapHov * 0.65f, false);
            GUI.color = Color.white;
        }

        private void DrawGirlCliqueMinimapPing(float ix, float iy, float ih, float sx, float sy, float alphaMult)
        {
            if (_cliquePingTimer <= 0f || !IsWithinRadarRange(_cliquePingPos)) return;

            float fade = Mathf.Clamp01(_cliquePingTimer / 2f) * alphaMult;
            if (fade <= 0.01f) return;

            float cx = ix + _cliquePingPos.x * sx;
            float cy = iy + ih - _cliquePingPos.y * sy;
            float wave = Mathf.Repeat(Time.unscaledTime * 1.6f, 1f);
            float ringSize = 6f + wave * 12f;
            float half = ringSize * 0.5f;
            float thick = 1.5f;

            Color c = _cliquePingColor;
            // Halo interne doux
            float glowS = 6f + (1f - wave) * 3f;
            GUI.color = new Color(c.r, c.g, c.b, 0.28f * fade);
            GUI.DrawTexture(new Rect(cx - glowS * 0.5f, cy - glowS * 0.5f, glowS, glowS), _whiteTex);

            // Anneau pulsant
            float ringAlpha = (1f - wave * 0.85f) * 0.90f * fade;
            GUI.color = new Color(c.r, c.g, c.b, ringAlpha);
            GUI.DrawTexture(new Rect(cx - half, cy - half, ringSize, thick), _whiteTex);
            GUI.DrawTexture(new Rect(cx - half, cy + half - thick, ringSize, thick), _whiteTex);
            GUI.DrawTexture(new Rect(cx - half, cy - half, thick, ringSize), _whiteTex);
            GUI.DrawTexture(new Rect(cx + half - thick, cy - half, thick, ringSize), _whiteTex);

            // Point central lumineux
            GUI.color = new Color(1f, 0.96f, 0.88f, 0.92f * fade);
            GUI.DrawTexture(new Rect(cx - 1.5f, cy - 1.5f, 3f, 3f), _whiteTex);
        }

        private Action _modalCancelAction;
        private int _modalFocusIdx = 1;
        private bool _modalClosedFromGui;
        private int _modalOpenedFrame = -1;
        private float _modalInputGuardTimer;
        private Vector2 _modalLastMousePos;

        private void OpenConfirm(string title, string body, Action onConfirm, Action onCancel = null, bool defaultCancel = false)
        {
            _modalAscensionSummary = false;
            _modalTitle = title;
            _modalBody = body;
            _modalAction = onConfirm;
            _modalCancelAction = onCancel;
            _modalFocusIdx = defaultCancel ? 0 : 1;
            _modalOpenedFrame = Time.frameCount;
            _modalInputGuardTimer = 0.16f;
            _modalLastMousePos = new Vector2(-9999f, -9999f);
            _showConfirmModal = true;
        }

        private void DrawConfirmModal()
        {
            bool prevEn = GUI.enabled;
            Color prevCol = GUI.color;
            GUI.enabled = true;
            GUI.color = new Color(0.03f, 0f, 0.02f, 0.78f);
            GUI.DrawTexture(new Rect(0, 0, UiW, UiH), _whiteTex);
            GUI.color = Color.white;

            float w = Mathf.Min(UiW - 28f, _modalAscensionSummary
                ? (_touchMode ? 930f : 680f) : (_touchMode ? 660f : 430f));
            float h = _modalAscensionSummary ? (_touchMode ? 478f : 356f) : (_touchMode ? 280f : 190f);
            Rect r = new Rect((UiW - w) * 0.5f, (UiH - h) * 0.5f, w, h);
            DrawSarcophagusPanel(r, showTopCrest: true, showCornerSkulls: true, showBotGem: true, showCross: false);
            if (_modalAscensionSummary) DrawAscensionSummaryBody(r);
            else
            {
                GUI.Label(new Rect(r.x + 18f, r.y + 14f, r.width - 36f, 30f), _modalTitle, _touchMode ? TouchCounter : _titleStyle);
                GUI.Label(new Rect(r.x + 18f, r.y + 50f, r.width - 36f, _touchMode ? 135f : 68f), _modalBody, _touchMode ? TouchMessage : _smallStyle);
            }

            float bw = (r.width - 52f) * 0.5f;
            float bh = _touchMode ? 66f : 36f;
            Rect cancelR = new Rect(r.x + 18f, r.yMax - 14f - bh, bw, bh);
            Rect confirmR = new Rect(r.xMax - 18f - bw, cancelR.y, bw, bh);

            Event ev = Event.current;
            if (!_usingGamepad && ev != null && ev.type == EventType.Repaint)
            {
                Vector2 mp = ev.mousePosition;
                if ((mp - _modalLastMousePos).sqrMagnitude >= 4f)
                {
                    _modalLastMousePos = mp;
                    if (cancelR.Contains(mp)) _modalFocusIdx = 0;
                    else if (confirmR.Contains(mp)) _modalFocusIdx = 1;
                }
            }

            string cancelLbl = _usingGamepad
                ? $"[{CrimsonGamepadLabels.CancelShort()}] " + T("ANNULER")
                : T("ANNULER") + (_touchMode ? "" : " [ESC]");
            string confirmLbl = _modalFocusIdx == 1
                ? (_usingGamepad
                    ? $"[{CrimsonGamepadLabels.Confirm()}] " + T("CONFIRMER")
                    : T("CONFIRMER") + (_touchMode ? "" : " [ENTER]"))
                : T("CONFIRMER");

            bool allowClick = Time.frameCount != _modalOpenedFrame;
            if (DrawBloodyButton("modal_cancel", cancelR, cancelLbl, _touchMode ? TouchPauseButtonStyle(_btnDarkStyle) : _btnDarkStyle, allowClick))
            {
                _showConfirmModal = false;
                _modalClosedThisFrame = true;
                _modalClosedFromGui = true;
                _blockWorldMouseUntilRelease = true;
                _pointerTarget = null;
                Action cancelCb = _modalCancelAction;
                _modalAction = null;
                _modalCancelAction = null;
                cancelCb?.Invoke();
            }
            if (DrawBloodyButton("modal_confirm", confirmR, confirmLbl, _touchMode ? TouchPauseButtonStyle(_btnRedStyle) : _btnRedStyle, allowClick))
            {
                _showConfirmModal = false;
                _modalClosedThisFrame = true;
                _modalClosedFromGui = true;
                _blockWorldMouseUntilRelease = true;
                _pointerTarget = null;
                Action confirmCb = _modalAction;
                _modalAction = null;
                _modalCancelAction = null;
                confirmCb?.Invoke();
            }
            DrawPauseFocusFrame(_modalFocusIdx == 0 ? cancelR : confirmR, true);
            GUI.color = prevCol;
            GUI.enabled = prevEn;
        }
    }
}

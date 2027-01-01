using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private bool HasCloseCombatDanger(out float closestDist)
        {
            closestDist = float.MaxValue;
            if (_state == null || IsPeacefulEternalNightActive() || _isDead || _showVictoryOverlay)
                return false;

            bool danger = false;

            for (int i = 0; i < _enemies.Count; i++)
            {
                if (_enemies[i].IsRetreating) continue;
                float d = Vector2.Distance(_enemies[i].Pos, _playerPos);
                if (d < 9f)
                {
                    danger = true;
                    if (d < closestDist) closestDist = d;
                }
            }

            if (_bossActive)
            {
                float bd = Vector2.Distance(_bossWorldPos, _playerPos);
                if (bd < 10f)
                {
                    danger = true;
                    if (bd < closestDist) closestDist = bd;
                }

                for (int i = 0; i < _bossProjectiles.Count; i++)
                {
                    float bpd = Vector2.Distance(_bossProjectiles[i].Pos, _playerPos);
                    if (bpd < 7f)
                    {
                        danger = true;
                        if (bpd < closestDist) closestDist = bpd;
                    }
                }
            }

            for (int i = 0; i < _projectiles.Count; i++)
            {
                float pd = Vector2.Distance(_projectiles[i].Pos, _playerPos);
                if (pd < 7f)
                {
                    danger = true;
                    if (pd < closestDist) closestDist = pd;
                }
            }

            return danger;
        }

        private void DrawEnemyEdgeIndicators()
        {
            // Fleches et alertes sans interaction, y compris pendant le duel.
            if (_touchMode && Event.current.type != EventType.Repaint) return;
            if (_cam == null || _state == null || _isDead || _showVictoryOverlay)
                return;

            float dangerDist = float.MaxValue;
            bool showDrawerAlert = _drawerOpen && _drawerAnimT > 0.4f && HasCloseCombatDanger(out dangerDist);
            bool showMorganaDuel = IsMorganaDuelActive() && !IsMorganaIntroLocked();
            bool showMorganaAnchors = _morganaMode == MorganaMode.DuelActive && CountActiveMorganaAnchors() > 0;
            if (_enemies.Count == 0 && !_bossActive && !showDrawerAlert && !showMorganaDuel)
                return;

            float drawerEase = EaseOutCubic(_drawerAnimT);
            Rect hudSafe = GetHudSafeRect();
            float drawerLeftX = hudSafe.xMax - (GetDrawerWidth() + 10f) * drawerEase;
            float visibleRight = _drawerAnimT > 0.005f ? drawerLeftX : hudSafe.xMax;
            // Pendant le duel, les fleches du haut passent sous la barre de Morgana et le bandeau du but
            float topPad = showMorganaDuel ? MorganaHudTopPad + 30f : 16f;
            _goalArrowCenters.Clear();
            Rect safeBounds = new Rect(hudSafe.xMin + 16f, topPad, Mathf.Max(120f, visibleRight - hudSafe.xMin - 32f), Mathf.Max(120f, UiH - topPad - 16f));

            Vector2 playerUi = WorldToUiPoint(_playerPos);
            Vector2 origin = new Vector2(
                Mathf.Clamp(playerUi.x, safeBounds.xMin + 1f, safeBounds.xMax - 1f),
                Mathf.Clamp(playerUi.y, safeBounds.yMin + 1f, safeBounds.yMax - 1f));

            Color prevCol = GUI.color;

            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e.IsRetreating) continue;
                bool isVarehim = e.Kind == EnemyKind.Varehim;
                if (!isVarehim && !IsWithinRadarRange(e.Pos)) continue;
                Color accent = GetEnemyIndicatorColor(e.Kind);
                string iconKey = isVarehim ? "varehim" : (e.Kind == EnemyKind.WerewolfBoss ? "threat" : (IsHunterKind(e.Kind) ? "hunter" : "wolf"));
                float worldDist = Vector2.Distance(e.Pos, _playerPos);
                DrawSingleEdgeIndicator(e.Pos, origin, safeBounds, accent, iconKey, worldDist);
            }

            if (_bossActive && IsWithinRadarRange(_bossWorldPos))
            {
                float bossDist = Vector2.Distance(_bossWorldPos, _playerPos);
                DrawSingleEdgeIndicator(_bossWorldPos, origin, safeBounds, GameCatalog.Hex("#ef1d42"), "threat", bossDist);
            }

            if (showMorganaAnchors)
            {
                for (int i = 0; i < _morganaAnchors.Count; i++)
                {
                    MorganaEclipseAnchor a = _morganaAnchors[i];
                    if (a == null || !a.Active) continue;
                    DrawGoalEdgeIndicator(a.Pos, origin, safeBounds, a.PulsePhase, MorganaGoalGold, MorganaGothicBarPainter.GetEclipseAnchorIcon());
                }
            }
            if (showMorganaDuel) DrawMorganaEdgeIndicators(origin, safeBounds);

            if (showDrawerAlert)
            {
                DrawDrawerCloseDangerAlert(drawerLeftX, dangerDist);
            }

            GUI.color = prevCol;
        }

        private static Color GetEnemyIndicatorColor(EnemyKind kind)
        {
            switch (kind)
            {
                case EnemyKind.Hunter: return GameCatalog.Hex("#66d9ff");
                case EnemyKind.HunterElite: return GameCatalog.Hex("#f2cc72");
                case EnemyKind.Exorcist: return GameCatalog.Hex("#67e8f9");
                case EnemyKind.PackHound: return GameCatalog.Hex("#a3e635");
                case EnemyKind.Werewolf: return GameCatalog.Hex("#ff9c42");
                case EnemyKind.WerewolfAlpha: return GameCatalog.Hex("#ef1d42");
                case EnemyKind.WerewolfBoss: return Color.Lerp(GameCatalog.Hex("#fb923c"), GameCatalog.Hex("#ef1d42"), 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 9f));
                case EnemyKind.Varehim: return Color.Lerp(GameCatalog.Hex("#c026d3"), GameCatalog.Hex("#ef1d42"), 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 10f));
                default: return GameCatalog.Hex("#ef1d42");
            }
        }

        private void DrawSingleEdgeIndicator(
            Vector2 worldPos,
            Vector2 origin,
            Rect safeBounds,
            Color accent,
            string iconKey,
            float worldDist)
        {
            Vector2 uiPt = WorldToUiPoint(worldPos);
            bool outside = uiPt.x < safeBounds.xMin || uiPt.x > safeBounds.xMax ||
                           uiPt.y < safeBounds.yMin || uiPt.y > safeBounds.yMax;
            if (!outside) return;

            Vector2 dir = uiPt - origin;
            if (dir.sqrMagnitude < 0.001f) return;

            float tMin = float.MaxValue;
            if (dir.x > 0.0001f) tMin = Mathf.Min(tMin, (safeBounds.xMax - origin.x) / dir.x);
            else if (dir.x < -0.0001f) tMin = Mathf.Min(tMin, (safeBounds.xMin - origin.x) / dir.x);

            if (dir.y > 0.0001f) tMin = Mathf.Min(tMin, (safeBounds.yMax - origin.y) / dir.y);
            else if (dir.y < -0.0001f) tMin = Mathf.Min(tMin, (safeBounds.yMin - origin.y) / dir.y);

            if (tMin == float.MaxValue) return;

            Vector2 edgePt = origin + dir * Mathf.Clamp01(tMin);
            Vector2 norm = dir.normalized;
            Vector2 center = edgePt - norm * 2f;

            const float size = 26f;
            Rect box = new Rect(center.x - size * 0.5f, center.y - size * 0.5f, size, size);

            // Halo cramoisi pulsant rapide quand la menace est proche (< 11u)
            if (worldDist < 11f)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 10f);
                float pad = 3f + pulse * 3f;
                GUI.color = new Color(0.94f, 0.11f, 0.26f, 0.24f + 0.36f * pulse);
                GUI.DrawTexture(new Rect(box.x - pad, box.y - pad, box.width + pad * 2f, box.height + pad * 2f), _whiteTex);
                GUI.color = new Color(1f, 0.20f, 0.34f, 0.55f + 0.40f * pulse);
                GUI.DrawTexture(new Rect(box.x - 1.5f, box.y - 1.5f, box.width + 3f, box.height + 3f), _whiteTex);
            }

            // Fond obsidienne (#0e0812, alpha 0.94)
            Color obsidian = GameCatalog.Hex("#0e0812");
            GUI.color = new Color(obsidian.r, obsidian.g, obsidian.b, 0.94f);
            GUI.DrawTexture(box, _whiteTex);

            // Bordure externe fer-argent biseautee (1px)
            GUI.color = new Color(0.68f, 0.64f, 0.72f, 0.92f);
            GUI.DrawTexture(new Rect(box.x, box.y, box.width, 1f), _whiteTex);
            GUI.DrawTexture(new Rect(box.x, box.y, 1f, box.height), _whiteTex);
            GUI.color = new Color(0.24f, 0.20f, 0.28f, 0.96f);
            GUI.DrawTexture(new Rect(box.x, box.yMax - 1f, box.width, 1f), _whiteTex);
            GUI.DrawTexture(new Rect(box.xMax - 1f, box.y, 1f, box.height), _whiteTex);

            // Bordure interne coloree selon l'ennemi (1.5px)
            Rect inner = new Rect(box.x + 1f, box.y + 1f, box.width - 2f, box.height - 2f);
            GUI.color = new Color(accent.r, accent.g, accent.b, 0.96f);
            GUI.DrawTexture(new Rect(inner.x, inner.y, inner.width, 1.5f), _whiteTex);
            GUI.DrawTexture(new Rect(inner.x, inner.yMax - 1.5f, inner.width, 1.5f), _whiteTex);
            GUI.DrawTexture(new Rect(inner.x, inner.y, 1.5f, inner.height), _whiteTex);
            GUI.DrawTexture(new Rect(inner.xMax - 1.5f, inner.y, 1.5f, inner.height), _whiteTex);

            // Icone pixel-art centree (16x16)
            Texture2D icon = PixelSpriteFactory.GetUiIcon(iconKey);
            if (icon != null)
            {
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(box.x + 5f, box.y + 5f, 16f, 16f), icon);
            }

            // Chevron directionnel pixel-art pointe vers la menace
            DrawDirectionalChevron(center, norm, accent);
        }

        private readonly System.Collections.Generic.List<Vector2> _goalArrowCenters = new System.Collections.Generic.List<Vector2>();

        private void DrawGoalEdgeIndicator(
            Vector2 worldPos,
            Vector2 origin,
            Rect safeBounds,
            float pulsePhase,
            Color main,
            Texture2D icon)
        {
            Vector2 uiPt = WorldToUiPoint(worldPos);
            bool outside = uiPt.x < safeBounds.xMin || uiPt.x > safeBounds.xMax ||
                           uiPt.y < safeBounds.yMin || uiPt.y > safeBounds.yMax;
            if (!outside) return;

            Vector2 dir = uiPt - origin;
            if (dir.sqrMagnitude < 0.001f) return;

            float tMin = float.MaxValue;
            if (dir.x > 0.0001f) tMin = Mathf.Min(tMin, (safeBounds.xMax - origin.x) / dir.x);
            else if (dir.x < -0.0001f) tMin = Mathf.Min(tMin, (safeBounds.xMin - origin.x) / dir.x);

            if (dir.y > 0.0001f) tMin = Mathf.Min(tMin, (safeBounds.yMax - origin.y) / dir.y);
            else if (dir.y < -0.0001f) tMin = Mathf.Min(tMin, (safeBounds.yMin - origin.y) / dir.y);

            if (tMin == float.MaxValue) return;

            Vector2 edgePt = origin + dir * Mathf.Clamp01(tMin);
            Vector2 norm = dir.normalized;
            Vector2 center = edgePt - norm * 2f;
            // Deux reperes dans la meme direction se rangent cote a cote
            bool sideEdge = edgePt.x <= safeBounds.xMin + 1f || edgePt.x >= safeBounds.xMax - 1f;
            for (int i = 0; i < _goalArrowCenters.Count; i++)
            {
                Vector2 gap = center - _goalArrowCenters[i];
                if (Mathf.Abs(gap.x) >= 46f || Mathf.Abs(gap.y) >= 46f) continue;
                if (sideEdge) center.y = _goalArrowCenters[i].y + (gap.y < 0f ? -48f : 48f);
                else center.x = _goalArrowCenters[i].x + (gap.x < 0f ? -48f : 48f);
            }
            _goalArrowCenters.Add(center);

            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6.8f + pulsePhase);
            const float size = 34f;
            Rect box = new Rect(center.x - size * 0.5f, center.y - size * 0.5f, size, size);

            // Halo pulsant, fond sombre, cadre de la couleur du repere
            float pad = 3f + pulse * 4f;
            GUI.color = new Color(main.r, main.g, main.b, 0.22f + 0.26f * pulse);
            GUI.DrawTexture(new Rect(box.x - pad, box.y - pad, box.width + pad * 2f, box.height + pad * 2f), _whiteTex);
            GUI.color = new Color(0.06f, 0.02f, 0.10f, 0.97f);
            GUI.DrawTexture(box, _whiteTex);
            GUI.color = main;
            DrawMorganaFrame(box, 2f);
            if (icon != null)
            {
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(box.x + 6f, box.y + 6f, 22f, 22f), icon);
            }

            // Grande pointe pleine vers la cible
            Vector2 perp = new Vector2(-norm.y, norm.x);
            GUI.color = main;
            for (int k = 0; k < 7; k++)
            {
                float half = 9f - k * 1.4f;
                Vector2 row = center + norm * (size * 0.62f + k * 1.7f);
                for (float q = -half; q <= half; q += 2f) DrawChevronDot(row + perp * q, 2.6f);
            }
        }

        private void DrawDirectionalChevron(Vector2 center, Vector2 norm, Color accent)
        {
            Vector2 perp = new Vector2(-norm.y, norm.x);
            Vector2 tip = center + norm * 16.5f;
            Vector2 midL = center + norm * 14.5f + perp * 2.5f;
            Vector2 midR = center + norm * 14.5f - perp * 2.5f;
            Vector2 baseL = center + norm * 13f + perp * 4.5f;
            Vector2 baseR = center + norm * 13f - perp * 4.5f;

            GUI.color = new Color(0.05f, 0.03f, 0.07f, 0.96f);
            DrawChevronDot(tip, 4f);
            DrawChevronDot(midL, 3.5f);
            DrawChevronDot(midR, 3.5f);
            DrawChevronDot(baseL, 3f);
            DrawChevronDot(baseR, 3f);

            GUI.color = new Color(accent.r, accent.g, accent.b, 1f);
            DrawChevronDot(tip, 2.5f);
            DrawChevronDot(midL, 2.2f);
            DrawChevronDot(midR, 2.2f);
            DrawChevronDot(baseL, 1.8f);
            DrawChevronDot(baseR, 1.8f);
        }

        private void DrawChevronDot(Vector2 pt, float sz)
        {
            GUI.DrawTexture(new Rect(pt.x - sz * 0.5f, pt.y - sz * 0.5f, sz, sz), _whiteTex);
        }

        private void DrawDrawerCloseDangerAlert(float drawerLeftX, float dangerDist)
        {
            float urgency = Mathf.Clamp01(1f - dangerDist / 10f);
            float pulse = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * (8f + urgency * 5f));
            float vis = Mathf.Clamp01((_drawerAnimT - 0.4f) / 0.35f);

            // Halo subtil + bande verticale cramoisie (4px) le long du bord gauche du tiroir
            GUI.color = new Color(0.94f, 0.11f, 0.26f, (0.20f + 0.22f * pulse) * vis);
            GUI.DrawTexture(new Rect(drawerLeftX - 5f, 14f, 9f, UiH - 28f), _whiteTex);
            GUI.color = new Color(0.98f, 0.14f, 0.28f, (0.68f + 0.32f * pulse) * vis);
            GUI.DrawTexture(new Rect(drawerLeftX, 14f, 4f, UiH - 28f), _whiteTex);

            // Pastille d'alerte compacte sous la minimap, a gauche du tiroir
            Rect mm = GetMinimapRect();
            string closeKey = GetActionHint("grimoire");
            if (string.IsNullOrEmpty(closeKey)) closeKey = "B";
            string msg = CrimsonLoc.Pick6(
                $"DANGER PROCHE - [{closeKey}] FERMER",
                $"CLOSE DANGER - [{closeKey}] CLOSE",
                $"PELIGRO CERCA - [{closeKey}] CERRAR",
                $"GEFAHR NAH - [{closeKey}] SCHLIESSEN",
                $"PERICOLO VICINO - [{closeKey}] CHIUDI",
                $"PERIGO PROXIMO - [{closeKey}] FECHAR");

            float pillW = Mathf.Min(216f, Mathf.Max(148f, drawerLeftX - 24f));
            float pillH = 26f;
            float pillX = Mathf.Max(14f, drawerLeftX - pillW - 10f);
            float pillY = mm.yMax + 8f;
            Rect pill = new Rect(pillX, pillY, pillW, pillH);

            GUI.color = new Color(0.16f, 0.02f, 0.05f, 0.95f * vis);
            GUI.DrawTexture(pill, _whiteTex);

            Color borderCol = Color.Lerp(GameCatalog.Hex("#ef1d42"), GameCatalog.Hex("#fde047"), pulse * 0.45f);
            GUI.color = new Color(borderCol.r, borderCol.g, borderCol.b, (0.85f + 0.15f * pulse) * vis);
            GUI.DrawTexture(new Rect(pill.x, pill.y, pill.width, 1.5f), _whiteTex);
            GUI.DrawTexture(new Rect(pill.x, pill.yMax - 1.5f, pill.width, 1.5f), _whiteTex);
            GUI.DrawTexture(new Rect(pill.x, pill.y, 3f, pill.height), _whiteTex);
            GUI.DrawTexture(new Rect(pill.xMax - 1.5f, pill.y, 1.5f, pill.height), _whiteTex);

            Texture2D threatIcon = PixelSpriteFactory.GetUiIcon("threat");
            if (threatIcon != null)
            {
                GUI.color = new Color(1f, 0.92f, 0.92f, vis);
                GUI.DrawTexture(new Rect(pill.x + 7f, pill.y + 5f, 16f, 16f), threatIcon);
            }

            GUI.color = new Color(1f, 0.92f, 0.94f, vis);
            GUI.Label(new Rect(pill.x + 24f, pill.y + 2f, pill.width - 28f, pill.height - 4f), msg, _keyStyle);
        }
    }
}

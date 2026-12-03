using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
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

            GUI.color = new Color(0.19f, 0.09f, 0.20f, alphaMult);
            foreach (BuildingData b in GameCatalog.Buildings)
            {
                float bx = ix + b.Bounds.x * sx;
                float by = iy + ih - (b.Bounds.yMax * sy);
                GUI.DrawTexture(new Rect(bx, by, b.Bounds.width * sx, b.Bounds.height * sy), _whiteTex);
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
                GUI.color = new Color(girlCol.r, girlCol.g, girlCol.b, alphaMult);
                GUI.DrawTexture(new Rect(ix + g.Pos.x * sx - 1f, iy + ih - g.Pos.y * sy - 1f, 2.5f, 2.5f), _whiteTex);
            }

            float enemyWave = Mathf.Repeat(Time.unscaledTime * 2.2f, 1f);
            foreach (EnemyEntity e in _enemies)
            {
                Color ec = e.Kind == EnemyKind.HunterElite ? GameCatalog.Hex("#f2cc72")
                    : (e.Kind == EnemyKind.PackHound ? GameCatalog.Hex("#a3e635")
                    : (e.Kind == EnemyKind.Exorcist ? GameCatalog.Hex("#67e8f9")
                    : (e.Kind == EnemyKind.Hunter ? GameCatalog.Hex("#66d9ff")
                    : (e.Kind == EnemyKind.WerewolfAlpha ? GameCatalog.Hex("#ef1d42") : GameCatalog.Hex("#ff9c42")))));
                float ex = ix + e.Pos.x * sx;
                float ey = iy + ih - e.Pos.y * sy;
                float pingS = 4f + enemyWave * 8f;
                GUI.color = new Color(ec.r, ec.g, ec.b, (1f - enemyWave) * 0.55f * alphaMult);
                GUI.DrawTexture(new Rect(ex - pingS * 0.5f, ey - pingS * 0.5f, pingS, pingS), _whiteTex);
                GUI.color = new Color(ec.r, ec.g, ec.b, alphaMult);
                float dotS = (e.Kind == EnemyKind.HunterElite || e.Kind == EnemyKind.WerewolfAlpha) ? 6f : 5f;
                GUI.DrawTexture(new Rect(ex - dotS * 0.5f, ey - dotS * 0.5f, dotS, dotS), _whiteTex);
            }

            DrawSolarSpotlightsOnMinimap(ix, iy, ih, sx, sy, alphaMult);

            DrawBossMinimapMarkers(ix, iy, ih, sx, sy, alphaMult);
            DrawMerchantMinimapMarkers(ix, iy, ih, sx, sy, alphaMult);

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

        private void OpenConfirm(string title, string body, Action onConfirm)
        {
            _modalTitle = title;
            _modalBody = body;
            _modalAction = onConfirm;
            _showConfirmModal = true;
        }

        private void DrawConfirmModal()
        {
            GUI.color = new Color(0.03f, 0f, 0.02f, 0.78f);
            GUI.DrawTexture(new Rect(0, 0, UiW, UiH), _whiteTex);
            GUI.color = Color.white;

            float w = Mathf.Min(410f, UiW - 28f);
            float h = 186f;
            Rect r = new Rect((UiW - w) * 0.5f, (UiH - h) * 0.5f, w, h);
            DrawSarcophagusPanel(r, showTopCrest: true, showCornerSkulls: true, showBotGem: true, showCross: false);
            GUI.Label(new Rect(r.x + 18f, r.y + 14f, r.width - 36f, 30f), _modalTitle, _titleStyle);
            GUI.Label(new Rect(r.x + 18f, r.y + 50f, r.width - 36f, 68f), _modalBody, _smallStyle);

            string cancelLbl = _usingGamepad ? $"[{CrimsonGamepadLabels.CancelShort()}] " + T("ANNULER") : T("ANNULER");
            string confirmLbl = _usingGamepad ? $"[{CrimsonGamepadLabels.Confirm()}] " + T("CONFIRMER") : T("CONFIRMER");
            float bw = (r.width - 52f) * 0.5f;
            if (DrawBloodyButton("modal_cancel", new Rect(r.x + 18f, r.yMax - 50f, bw, 36f), cancelLbl, _btnDarkStyle))
            {
                _showConfirmModal = false;
                _modalClosedThisFrame = true;
                _pointerTarget = null;
            }
            if (DrawBloodyButton("modal_confirm", new Rect(r.xMax - 18f - bw, r.yMax - 50f, bw, 36f), confirmLbl, _btnRedStyle))
            {
                _showConfirmModal = false;
                _modalClosedThisFrame = true;
                _pointerTarget = null;
                _modalAction?.Invoke();
            }
        }

        private void DrawDeathOverlay()
        {
            float e = EaseOutCubic(Mathf.Clamp01(_deathAnimT));
            GUI.color = new Color(0.07f, 0f, 0.02f, 0.86f * e);
            GUI.DrawTexture(new Rect(0, 0, UiW, UiH), _whiteTex);
            if (_bloodVignetteTex != null)
            {
                GUI.color = new Color(1f, 0.9f, 0.92f, 0.95f * e);
                GUI.DrawTexture(new Rect(0, 0, UiW, UiH), _bloodVignetteTex, ScaleMode.StretchToFill);
            }
            GUI.color = new Color(1f, 1f, 1f, e);

            float dropY = (1f - e) * 28f;
            float w = Mathf.Min(500f, UiW - 28f);
            float h = Mathf.Min(452f, UiH - 24f);
            Rect r = new Rect(UiW * 0.5f - w * 0.5f, UiH * 0.5f - h * 0.5f + dropY, w, h);
            DrawSarcophagusPanel(r, showTopCrest: true, showCornerSkulls: true, showBotGem: true, showCross: false, velvetDarkenAlpha: 0.36f);

            if (_gothicCrestTex != null)
            {
                float crestBob = Mathf.Sin(Time.unscaledTime * 3.2f) * 2.5f;
                GUI.DrawTexture(new Rect(r.x + r.width * 0.5f - 34f, r.y + 10f + crestBob, 68f, 68f), _gothicCrestTex);
            }

            GUIStyle deadTitle = new GUIStyle(_titleStyle) { fontSize = 24, alignment = TextAnchor.MiddleCenter };
            deadTitle.normal.textColor = GameCatalog.Hex("#ef1d42");
            GUI.Label(new Rect(r.x + 16f, r.y + 80f, r.width - 32f, 34f), _deathTitle, deadTitle);

            GUIStyle reasonStyle = new GUIStyle(_boldStyle) { alignment = TextAnchor.MiddleCenter, fontSize = 13 };
            GUI.Label(new Rect(r.x + 20f, r.y + 114f, r.width - 40f, 38f), _deathReason, reasonStyle);

            // Bilan compact de run
            Rect statsBox = new Rect(r.x + 20f, r.y + 156f, r.width - 40f, 96f);
            GUI.Box(statsBox, GUIContent.none, _cardStyle);
            string line0 = CrimsonLoc.Pick(
                $"Survie : {FormatSurvivalTime(_state.runSurvivalTimeSec, false)}  |  Record : {FormatSurvivalTime(_state.bestSurvivalTimeSec, false)}",
                $"Survived: {FormatSurvivalTime(_state.runSurvivalTimeSec, false)}  |  Best: {FormatSurvivalTime(_state.bestSurvivalTimeSec, false)}",
                $"Supervivencia: {FormatSurvivalTime(_state.runSurvivalTimeSec, false)}  |  Record: {FormatSurvivalTime(_state.bestSurvivalTimeSec, false)}");
            string line1 = CrimsonLoc.Pick(
                $"Run : {GameCatalog.FormatNumber(_state.runBlood)}  |  Record : {GameCatalog.FormatNumber(_state.bestRunBlood)}",
                $"Run: {GameCatalog.FormatNumber(_state.runBlood)}  |  Best: {GameCatalog.FormatNumber(_state.bestRunBlood)}",
                $"Partida: {GameCatalog.FormatNumber(_state.runBlood)}  |  Record: {GameCatalog.FormatNumber(_state.bestRunBlood)}");
            string line2 = CrimsonLoc.Pick(
                $"Menace N.{_state.runMaxThreatTier}  |  Traque : {_state.runHuntedSacrifices}  |  Esquives : {_state.runPerfectDodges}",
                $"Threat Lv.{_state.runMaxThreatTier}  |  Hunted: {_state.runHuntedSacrifices}  |  Dodges: {_state.runPerfectDodges}",
                $"Amenaza Nv.{_state.runMaxThreatTier}  |  Caza: {_state.runHuntedSacrifices}  |  Esquives: {_state.runPerfectDodges}");
            Color prevStatsCol = GUI.color;
            GUI.color = new Color(0.95f, 0.82f, 0.48f, e);
            GUI.Label(new Rect(statsBox.x + 8f, statsBox.y + 8f, statsBox.width - 16f, 24f), line0, _centerBoldStyle);
            GUI.color = prevStatsCol;
            GUI.Label(new Rect(statsBox.x + 8f, statsBox.y + 35f, statsBox.width - 16f, 24f), line1, _centerBoldStyle);
            GUI.Label(new Rect(statsBox.x + 8f, statsBox.y + 62f, statsBox.width - 16f, 24f), line2, _centerBoldStyle);

            // Statut concis des Roses Eternelles
            Rect roseRect = new Rect(r.x + 20f, r.y + 260f, r.width - 40f, 44f);
            Color prev = GUI.color;
            if (_deathSalvagedRoses > 0)
            {
                GUI.color = new Color(0.95f, 0.80f, 0.45f, e);
                string txt = _deathLostRoses > 0
                    ? CrimsonLoc.Pick($"Roses sauvees : +{_deathSalvagedRoses}  (perdues : {_deathLostRoses})", $"Saved Roses: +{_deathSalvagedRoses}  (lost: {_deathLostRoses})", $"Rosas salvadas: +{_deathSalvagedRoses}  (perdidas: {_deathLostRoses})")
                    : CrimsonLoc.Pick($"Roses sauvees : +{_deathSalvagedRoses}", $"Saved Roses: +{_deathSalvagedRoses}", $"Rosas salvadas: +{_deathSalvagedRoses}");
                GUI.Label(roseRect, txt, _centerBoldStyle);
            }
            else if (_deathLostRoses > 0)
            {
                GUI.color = new Color(1f, 0.45f, 0.55f, e);
                GUI.Label(roseRect, CrimsonLoc.Pick($"Roses perdues : {_deathLostRoses}  (Ascension avant mort)", $"Lost Roses: {_deathLostRoses}  (Ascend before death)", $"Rosas perdidas: {_deathLostRoses}  (Asciende antes de morir)"), _centerBoldStyle);
            }
            else
            {
                GUI.color = new Color(0.85f, 0.78f, 0.82f, e);
                GUI.Label(roseRect, CrimsonLoc.Pick($"Banque : {_state.roses} Roses  |  Reliques intactes", $"Bank: {_state.roses} Roses  |  Relics intact", $"Banco: {_state.roses} Rosas  |  Reliquias intactas"), _centerBoldStyle);
            }
            GUI.color = prev;

            if (!string.IsNullOrEmpty(_telemetryLastStatusNote))
            {
                GUIStyle logNoteStyle = new GUIStyle(_smallStyle) { alignment = TextAnchor.MiddleCenter, fontSize = 10 };
                GUI.color = new Color(0.68f, 0.62f, 0.72f, 0.85f * e);
                GUI.Label(new Rect(r.x + 20f, r.y + 298f, r.width - 40f, 18f), _telemetryLastStatusNote, logNoteStyle);
                GUI.color = prev;
            }

            // Selecteur compact des Pactes de Sang pour la prochaine run
            DrawDeathPactSelector(new Rect(r.x + 20f, r.yMax - 122f, r.width - 40f, 54f));

            // 2 boutons : Grimoire Eternel & Nouvelle Run
            float btnW = (r.width - 56f) * 0.5f;
            string eternalLbl = _usingGamepad ? $"[{CrimsonGamepadLabels.West()}] " + T("GRIMOIRE ETERNEL") : T("GRIMOIRE ETERNEL") + " [B]";
            string restartLbl = _usingGamepad
                ? $"[{CrimsonGamepadLabels.Confirm()}] " + CrimsonLoc.Pick("NOUVELLE RUN", "NEW RUN", "NUEVA PARTIDA")
                : T("NOUVELLE RUN [R]");
            if (DrawBloodyButton("death_eternal", new Rect(r.x + 20f, r.yMax - 58f, btnW, 42f), eternalLbl, _btnGoldStyle))
                RestartAfterDeath(true);
            if (DrawBloodyButton("death_restart", new Rect(r.x + 36f + btnW, r.yMax - 58f, btnW, 42f), restartLbl, _btnRedStyle))
                RestartAfterDeath(false);

            GUI.color = Color.white;
        }
    }
}

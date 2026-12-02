using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // EFFET ECRAN ROUGE PROGRESSIF QUAND BEAUCOUP DE FEMMES NOUS SUIVENT
        // =====================================================================
        private void DrawFollowerBloodScreenFx()
        {
            if (_followerRedIntensity <= 0.005f) return;

            float pulseFreq = Mathf.Lerp(2.4f, 6.8f, _followerRedIntensity);
            float beat = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(Time.time * pulseFreq), 2f);

            // Voile rouge arteriel progressif sur tout l'ecran
            if (_followerRedIntensity > 0.12f)
            {
                float washT = Mathf.Clamp01((_followerRedIntensity - 0.12f) / 0.88f);
                float washAlpha = washT * followerRedWashMaxAlpha * (0.82f + 0.28f * beat);
                GUI.color = new Color(0.62f, 0.02f, 0.08f, washAlpha);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), _whiteTex);
            }

            // Vignette de sang veineux qui avance depuis les bords en pulsant
            float vigAlpha = Mathf.Clamp01(_followerRedIntensity * followerRedVignetteMaxAlpha * (0.78f + 0.28f * beat));
            if (_bloodVignetteTex != null)
            {
                float creep = Mathf.Lerp(32f, -18f, _followerRedIntensity) - beat * 10f * _followerRedIntensity;
                Rect vr = new Rect(-creep, -creep, Screen.width + creep * 2f, Screen.height + creep * 2f);
                GUI.color = new Color(1f, 0.92f, 0.94f, vigAlpha);
                GUI.DrawTexture(vr, _bloodVignetteTex, ScaleMode.StretchToFill);
            }
            else
            {
                // Fallback bords rouges si texture absente
                float border = Mathf.Lerp(18f, 90f, _followerRedIntensity);
                GUI.color = new Color(0.75f, 0.03f, 0.10f, vigAlpha * 0.65f);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, border), _whiteTex);
                GUI.DrawTexture(new Rect(0, Screen.height - border, Screen.width, border), _whiteTex);
                GUI.DrawTexture(new Rect(0, 0, border, Screen.height), _whiteTex);
                GUI.DrawTexture(new Rect(Screen.width - border, 0, border, Screen.height), _whiteTex);
            }

            // Liseret sanglant intense quand le seuil du Chasseur est atteint
            if (GetTotalGirls() >= CrimsonBalance.CalcHunterThreshold(_state))
            {
                float rimA = (0.14f + 0.16f * beat) * _followerRedIntensity;
                GUI.color = new Color(0.95f, 0.05f, 0.15f, rimA);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, 4f), _whiteTex);
                GUI.DrawTexture(new Rect(0, Screen.height - 4f, Screen.width, 4f), _whiteTex);
            }

            GUI.color = Color.white;
        }

        private void DrawShadowedWorldLabel(Rect r, string text, Color col)
        {
            Color prev = GUI.color;
            GUI.color = new Color(0.04f, 0.01f, 0.06f, col.a * 0.88f);
            GUI.Label(new Rect(r.x + 1f, r.y + 1f, r.width, r.height), text, _worldLabelStyle);
            GUI.color = col;
            GUI.Label(r, text, _worldLabelStyle);
            GUI.color = prev;
        }

        private void DrawWorldLabels()
        {
            int girls = GetTotalGirls();
            float distAltar = Vector2.Distance(_playerPos, WorldConfig.AltarPos);
            bool atAltar = IsPlayerAtAltar();
            bool bossReady = IsCurrentSealReadyForBoss();

            if (girls > 0 || atAltar || bossReady || distAltar < 10f)
            {
                Vector3 altarScreen = _cam.WorldToScreenPoint(new Vector3(WorldConfig.AltarPos.x, WorldConfig.AltarPos.y + 4.3f, 0f));
                if (altarScreen.z > 0)
                {
                    Vector2 uiPt = WorldToUiPoint(new Vector3(WorldConfig.AltarPos.x, WorldConfig.AltarPos.y + 4.3f, 0f));
                    string txt;
                    if (atAltar && girls > 0)
                        txt = $"[{GetActionHint("sacrifice")}] +50%";
                    else if (atAltar && bossReady)
                        txt = $"[{GetActionHint("sacrifice")}] BOSS";
                    else if (atAltar && IsAltarSanctuaryActive() && _enemies.Count > 0)
                        txt = CrimsonLoc.Pick("SANCTUAIRE (PROTEGE)", "SANCTUARY (SAFE)", "SANTUARIO (SEGURO)");
                    else if (atAltar && IsAltarSanctuaryActive())
                        txt = CrimsonLoc.Pick("SANCTUAIRE  |  AUTEL +50%", "SANCTUARY  |  ALTAR +50%", "SANTUARIO  |  ALTAR +50%");
                    else
                        txt = T("AUTEL") + " +50%";

                    Color col = (atAltar && (girls > 0 || bossReady || (IsAltarSanctuaryActive() && _enemies.Count > 0)))
                        ? GameCatalog.Hex("#f2cc72")
                        : GameCatalog.Hex("#ff8095");
                    DrawShadowedWorldLabel(new Rect(uiPt.x - 115f, uiPt.y - 13f, 230f, 26f), txt, col);
                }
            }

            foreach (BuildingData b in GameCatalog.Buildings)
            {
                float d = Vector2.Distance(_playerPos, b.Bounds.center);
                if (d > 14f) continue;
                Vector3 bw = new Vector3(b.Bounds.center.x, b.Bounds.yMax - 0.8f, 0f);
                Vector3 bs = _cam.WorldToScreenPoint(bw);
                if (bs.z > 0)
                {
                    float fade = Mathf.Clamp01((14f - d) / 4f) * 0.72f;
                    Vector2 uiPt = WorldToUiPoint(bw);
                    DrawShadowedWorldLabel(new Rect(uiPt.x - 90f, uiPt.y - 13f, 180f, 26f), T(b.DisplayName), new Color(0.95f, 0.88f, 0.90f, fade));
                }
            }

            DrawMerchantWorldLabels();
            DrawLockedGirlWorldLabels();

            foreach (FloatingLabel fl in _floatLabels)
            {
                Vector3 fw = new Vector3(fl.WorldPos.x, fl.WorldPos.y, 0f);
                Vector3 sp = _cam.WorldToScreenPoint(fw);
                if (sp.z <= 0) continue;
                Vector2 uiPt = WorldToUiPoint(fw);
                Color col = new Color(fl.Color.r, fl.Color.g, fl.Color.b, Mathf.Clamp01(fl.Life / fl.MaxLife));
                DrawShadowedWorldLabel(new Rect(uiPt.x - 130f, uiPt.y - 14f, 260f, 28f), fl.Text, col);
            }
        }

        private void DrawLockedGirlWorldLabels()
        {
            if (_cam == null || _state == null || _roamingGirls.Count == 0) return;

            int myAllure = GetAllure();
            float auraR = GetCharmAuraRadius();
            const float labelRange = 9.5f;

            for (int i = 0; i < _roamingGirls.Count; i++)
            {
                GirlEntity g = _roamingGirls[i];
                if (g == null || g.Type == null || myAllure >= g.Type.ReqAllure) continue;

                float dist = Vector2.Distance(_playerPos, g.Pos);
                if (dist > labelRange) continue;

                Vector3 worldAnchor = new Vector3(g.Pos.x, g.Pos.y + 1.95f, 0f);
                Vector3 sp = _cam.WorldToScreenPoint(worldAnchor);
                if (sp.z <= 0f) continue;

                Vector2 uiPt = WorldToUiPoint(worldAnchor);
                bool close = dist <= auraR + 1.25f;
                float fade = close ? 1f : Mathf.Clamp01((labelRange - dist) / 3.5f) * 0.85f;
                int req = g.Type.ReqAllure;
                string txt = close
                    ? CrimsonLoc.Pick($"CHARME {req} ({myAllure}/{req})", $"CHARM {req} ({myAllure}/{req})", $"ENCANTO {req} ({myAllure}/{req})")
                    : CrimsonLoc.Pick($"CHARME {req}", $"CHARM {req}", $"ENCANTO {req}");

                Color baseCol = close ? GameCatalog.Hex("#f2cc72") : GameCatalog.Hex("#d8b4fe");
                Color col = new Color(baseCol.r, baseCol.g, baseCol.b, fade);
                DrawShadowedWorldLabel(new Rect(uiPt.x - 110f, uiPt.y - 13f, 220f, 26f), txt, col);
            }
        }

    }
}

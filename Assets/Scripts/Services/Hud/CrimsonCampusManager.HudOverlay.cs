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
            if (IsVictorySequenceActive() || _showVictoryOverlay || IsMorganaDuelActive() || _bossActive) return;
            if (_isDead || _followerRedIntensity <= 0.005f || !CrimsonVfxSettings.DecorativeFxEnabled) return;

            float ovScale = CrimsonVfxSettings.OverlayIntensity;
            float pulseFreq = Mathf.Lerp(2.4f, 6.8f, _followerRedIntensity);
            float beat = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(Time.time * pulseFreq), 2f);

            // Voile rouge arteriel progressif sur tout l'ecran
            if (_followerRedIntensity > 0.12f)
            {
                float washT = Mathf.Clamp01((_followerRedIntensity - 0.12f) / 0.88f);
                float washAlpha = washT * followerRedWashMaxAlpha * (0.82f + 0.28f * beat) * ovScale;
                GUI.color = new Color(0.62f, 0.02f, 0.08f, washAlpha);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), _whiteTex);
            }

            // Vignette de sang veineux tres ouverte sur le centre (compensee en Ultrawide + espace Lineaire)
            float linearScale = QualitySettings.activeColorSpace == ColorSpace.Linear ? 0.88f : 1.0f;
            float vigAlpha = Mathf.Clamp01(_followerRedIntensity * followerRedVignetteMaxAlpha * (0.78f + 0.28f * beat) * ovScale * linearScale);
            if (_bloodVignetteTex != null)
            {
                float aspect = Screen.width / Mathf.Max(1f, (float)Screen.height);
                float uwExtraX = aspect > 1.95f ? Mathf.Clamp01((aspect - 1.95f) / 1.8f) * 0.08f : 0f;
                // Expansion positive vers l'exterieur (en % de l'ecran) : agrandit encore le rayon clair
                float expandFrac = Mathf.Lerp(0.18f, 0.08f, _followerRedIntensity) - beat * 0.012f * _followerRedIntensity;
                float padX = Screen.width * (expandFrac + uwExtraX);
                float padY = Screen.height * expandFrac;
                Rect vr = new Rect(-padX, -padY, Screen.width + padX * 2f, Screen.height + padY * 2f);
                GUI.color = new Color(1f, 0.92f, 0.94f, vigAlpha);
                GUI.DrawTexture(vr, _bloodVignetteTex, ScaleMode.StretchToFill);
            }
            else
            {
                // Fallback bords rouges si texture absente
                float border = Mathf.Lerp(6f, 22f, _followerRedIntensity);
                GUI.color = new Color(0.75f, 0.03f, 0.10f, vigAlpha * 0.65f);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, border), _whiteTex);
                GUI.DrawTexture(new Rect(0, Screen.height - border, Screen.width, border), _whiteTex);
                GUI.DrawTexture(new Rect(0, 0, border, Screen.height), _whiteTex);
                GUI.DrawTexture(new Rect(Screen.width - border, 0, border, Screen.height), _whiteTex);
            }

            // Liseret sanglant tres discret quand le seuil du Chasseur est atteint
            if (GetTotalGirls() >= CrimsonBalance.CalcHunterThreshold(_state))
            {
                float rimA = (0.0175f + 0.02f * beat) * _followerRedIntensity * ovScale;
                GUI.color = new Color(0.95f, 0.05f, 0.15f, rimA);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, 3f), _whiteTex);
                GUI.DrawTexture(new Rect(0, Screen.height - 3f, Screen.width, 3f), _whiteTex);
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
            if (IsVictorySequenceActive() || _showVictoryOverlay || _morganaMode == MorganaMode.DuelDefeat) return;

            int girls = GetTotalGirls();
            float distAltar = Vector2.Distance(_playerPos, WorldConfig.AltarPos);
            bool atAltar = IsPlayerAtAltar();
            bool bossReady = IsCurrentSealReadyForBoss();
            bool firstSelfSacReady = IsFirstSelfSacrificeReady();
            bool altarBlocked = IsAltarBlockedByVarehim();
            bool morganaAltarBlocked = IsAltarBlockedByMorgana();

            if (girls > 0 || atAltar || bossReady || firstSelfSacReady || altarBlocked || morganaAltarBlocked || IsMorganaDuelActive() || distAltar < 10f)
            {
                Vector3 altarScreen = _cam.WorldToScreenPoint(new Vector3(WorldConfig.AltarPos.x, WorldConfig.AltarPos.y + 4.3f, 0f));
                if (altarScreen.z > 0)
                {
                    Vector2 uiPt = WorldToUiPoint(new Vector3(WorldConfig.AltarPos.x, WorldConfig.AltarPos.y + 4.3f, 0f));
                    string txt;
                    bool highlightGold = false;
                    if (altarBlocked)
                    {
                        int secs = Mathf.CeilToInt(GetVarehimAltarLockTimeLeft());
                        txt = CrimsonLoc.Pick6(
                            $"VAREHIM EVEILLE : AUTEL BLOQUE ({secs}s)",
                            $"AWAKENED VAREHIM: ALTAR SEALED ({secs}s)",
                            $"VAREHIM DESPIERTO: ALTAR BLOQUEADO ({secs}s)",
                            $"ERWACHTER VAREHIM: ALTAR GESPERRT ({secs}s)",
                            $"VAREHIM RISVEGLIATO: ALTARE BLOCCATO ({secs}s)",
                            $"VAREHIM DESPERTO: ALTAR BLOQUEADO ({secs}s)");
                    }
                    else if (IsMorganaDuelActive())
                    {
                        int anchors = CountActiveMorganaAnchors();
                        if (_morganaMode == MorganaMode.DuelIntro || _morganaMode == MorganaMode.PhaseTransition)
                        {
                            txt = CrimsonLoc.Pick("AUTEL SCELLE - MORGANA INVULNERABLE", "ALTAR SEALED - MORGANA INVULNERABLE", "ALTAR SELLADO - MORGANA INVULNERABLE");
                        }
                        else if (anchors > 0 || _morganaAltarSealed)
                        {
                            txt = CrimsonLoc.Pick6(
                                $"AUTEL SCELLE : BRISE {anchors} ANCRE(S) !",
                                $"ALTAR SEALED: BREAK {anchors} ANCHOR(S)!",
                                $"ALTAR SELLADO: ROMPE {anchors} ANCLA(S)!",
                                $"ALTAR VERSIEGELT: BRICH {anchors} ANKER!",
                                $"ALTARE SIGILLATO: SPEZZA {anchors} ANCORA(E)!",
                                $"ALTAR SELADO: QUEBRE {anchors} ANCORA(S)!");
                            highlightGold = true;
                        }
                        else
                        {
                            int eff = GetMorganaEffectiveRitualFollowers();
                            int minNeed = GetMorganaMinRitualFollowers();
                            if (eff >= minNeed)
                            {
                                txt = CrimsonLoc.Pick6(
                                    $"FRAPPE MORGANA ! [{GetActionHint("sacrifice")}] ({eff} FIDELES)",
                                    $"STRIKE MORGANA! [{GetActionHint("sacrifice")}] ({eff} FOLLOWERS)",
                                    $"GOLPEA A MORGANA! [{GetActionHint("sacrifice")}] ({eff} FIELES)",
                                    $"TRIFF MORGANA! [{GetActionHint("sacrifice")}] ({eff} ANHANGERINNEN)",
                                    $"COLPISCI MORGANA! [{GetActionHint("sacrifice")}] ({eff} FEDELI)",
                                    $"GOLPEIE MORGANA! [{GetActionHint("sacrifice")}] ({eff} FIEIS)");
                                highlightGold = true;
                            }
                            else
                            {
                                txt = CrimsonLoc.Pick6(
                                    $"AUTEL LIBERE : CORTEGE {eff} / {minNeed}",
                                    $"ALTAR OPEN: COVEN {eff} / {minNeed}",
                                    $"ALTAR LIBRE: SEQUITO {eff} / {minNeed}",
                                    $"ALTAR OFFEN: GEFOLGE {eff} / {minNeed}",
                                    $"ALTARE LIBERO: CORTEO {eff} / {minNeed}",
                                    $"ALTAR LIVRE: CORTEJO {eff} / {minNeed}");
                            }
                        }
                    }
                    else if (atAltar && girls > 0)
                    {
                        txt = CrimsonLoc.Pick("SACRIFICE... +50%", "SACRIFICE... +50%", "SACRIFICIO... +50%");
                        highlightGold = true;
                    }
                    else if (atAltar && bossReady)
                    {
                        txt = $"[{GetActionHint("sacrifice")}] BOSS";
                        highlightGold = true;
                    }
                    else if (firstSelfSacReady && !IsAscensionBlockedByVarehim() && girls == 0 && !(atAltar && IsAltarSanctuaryActive() && _enemies.Count > 0))
                    {
                        int gainAltar = Math.Max(1, CrimsonBalance.CalcRunPrestigePoints(_state, true, false));
                        string roseWord = FormatRoseWord(gainAltar).ToUpperInvariant();
                        string grimKey = GetActionHint("grimoire");
                        txt = atAltar
                            ? CrimsonLoc.Pick6(
                                $"SACRIFIE-TOI (+{gainAltar} {roseWord}) [{grimKey}]",
                                $"SACRIFICE YOURSELF (+{gainAltar} {roseWord}) [{grimKey}]",
                                $"SACRIFICATE (+{gainAltar} {roseWord}) [{grimKey}]",
                                $"OPFERE DICH (+{gainAltar} {roseWord}) [{grimKey}]",
                                $"SACRIFICATI (+{gainAltar} {roseWord}) [{grimKey}]",
                                $"SACRIFIQUE-SE (+{gainAltar} {roseWord}) [{grimKey}]")
                            : CrimsonLoc.Pick6(
                                $"AUTEL : SACRIFIE-TOI (+{gainAltar} {roseWord})",
                                $"ALTAR: SACRIFICE YOURSELF (+{gainAltar} {roseWord})",
                                $"ALTAR: SACRIFICATE (+{gainAltar} {roseWord})",
                                $"ALTAR: OPFERE DICH (+{gainAltar} {roseWord})",
                                $"ALTARE: SACRIFICATI (+{gainAltar} {roseWord})",
                                $"ALTAR: SACRIFIQUE-SE (+{gainAltar} {roseWord})");
                        highlightGold = true;
                    }
                    else if (atAltar && IsAltarSanctuaryActive() && _enemies.Count > 0)
                    {
                        txt = CrimsonLoc.Pick("SANCTUAIRE (PROTEGE)", "SANCTUARY (SAFE)", "SANTUARIO (SEGURO)");
                        highlightGold = true;
                    }
                    else if (atAltar && IsAltarSanctuaryActive())
                    {
                        txt = CrimsonLoc.Pick("SANCTUAIRE  |  AUTEL +50%", "SANCTUARY  |  ALTAR +50%", "SANTUARIO  |  ALTAR +50%");
                    }
                    else
                    {
                        txt = T("AUTEL") + " +50%";
                    }

                    Color col;
                    if (altarBlocked)
                    {
                        float p = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 9f);
                        col = Color.Lerp(GameCatalog.Hex("#e879f9"), GameCatalog.Hex("#fdf4ff"), 0.35f * p);
                    }
                    else if (firstSelfSacReady && girls == 0 && highlightGold)
                    {
                        float p = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6.5f);
                        col = Color.Lerp(GameCatalog.Hex("#f2cc72"), Color.white, 0.30f * p);
                    }
                    else
                    {
                        col = highlightGold
                            ? GameCatalog.Hex("#f2cc72")
                            : GameCatalog.Hex("#ff8095");
                    }
                    DrawShadowedWorldLabel(new Rect(uiPt.x - 165f, uiPt.y - 13f, 330f, 26f), txt, col);
                }
            }

            MapVariantDefinition activeMap = GetActiveMap();
            if (activeMap.Buildings != null)
            {
                for (int i = 0; i < activeMap.Buildings.Length; i++)
                {
                    BuildingData b = activeMap.Buildings[i];
                    if (b == null) continue;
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
            }

            DrawMerchantWorldLabels();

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
    }
}

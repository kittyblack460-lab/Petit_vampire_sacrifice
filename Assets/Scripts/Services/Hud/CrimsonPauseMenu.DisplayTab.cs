using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Onglet Options "HDR" + Mire de calibrage visuelle en direct
    /// (HDR / Apple XDR, OLED Noir Pur, Mini-LED anti-halo, Ultrawide 21:9 / 32:9, Steam Deck OLED).
    /// 100% navigable manette, clavier et souris. Zero emoji.
    /// </summary>
    public partial class CrimsonCampusManager
    {
        private bool _pauseHdrCalibrationOpen;
        private Vector2 _pauseHdrScroll;

        private const int PauseHdrOptionItemCount = 11;
        private const int PauseHdrCalibItemCount = 4;

        private int GetPauseHdrTabItemCount()
        {
            return _pauseHdrCalibrationOpen ? PauseHdrCalibItemCount : PauseHdrOptionItemCount;
        }

        private void AdjustPauseHdrOptionByStep(int idx, int dir)
        {
            if (_pauseHdrCalibrationOpen)
            {
                if (idx == 0)
                    CrimsonDisplayProfile.SetPaperWhiteNits(CrimsonDisplayProfile.EffectivePaperWhiteNits + dir * 20f);
                else if (idx == 1)
                    CrimsonDisplayProfile.SetPeakNits(CrimsonDisplayProfile.EffectivePeakNits + dir * 50f);
                else if (idx == 2)
                    CrimsonDisplayProfile.SetBloomIntensity(CrimsonDisplayProfile.BloomIntensity + dir * 0.1f);
                else
                    return;

                PlayerPrefs.Save();
                _audio?.Play("mystery_chime");
                return;
            }

            switch (idx)
            {
                case 0:
                {
                    int next = ((int)CrimsonDisplayProfile.PanelPreset + dir + 5) % 5;
                    CrimsonDisplayProfile.SetPanelPreset((DisplayPanelPreset)next);
                    SyncCameraBackdropForDisplayProfile();
                    break;
                }
                case 1:
                {
                    int next = ((int)CrimsonDisplayProfile.HdrMode + dir + 3) % 3;
                    CrimsonDisplayProfile.SetHdrMode((HdrOutputMode)next);
                    break;
                }
                case 2:
                    CrimsonDisplayProfile.SetPaperWhiteNits(CrimsonDisplayProfile.EffectivePaperWhiteNits + dir * 20f);
                    break;
                case 3:
                    CrimsonDisplayProfile.SetPeakNits(CrimsonDisplayProfile.EffectivePeakNits + dir * 50f);
                    break;
                case 4:
                    CrimsonDisplayProfile.SetBloomIntensity(CrimsonDisplayProfile.BloomIntensity + dir * 0.1f);
                    break;
                case 5:
                {
                    int next = ((int)CrimsonDisplayProfile.UltrawideHud + dir + 4) % 4;
                    CrimsonDisplayProfile.SetUltrawideHudMode((UltrawideHudMode)next);
                    break;
                }
                case 6:
                {
                    int next = ((int)CrimsonDisplayProfile.UltrawideCamera + dir + 3) % 3;
                    CrimsonDisplayProfile.SetUltrawideCameraMode((UltrawideCameraMode)next);
                    break;
                }
                case 7:
                    CrimsonDisplayProfile.SetHudBrightnessScale(CrimsonDisplayProfile.EffectiveHudBrightnessScale + dir * 0.05f);
                    break;
                default:
                    return;
            }

            PlayerPrefs.Save();
            _audio?.Play("mystery_chime");
        }

        private void ActivateFocusedPauseHdrItem()
        {
            if (_pauseHdrCalibrationOpen)
            {
                if (_pauseFocusIdx >= 0 && _pauseFocusIdx <= 2)
                {
                    AdjustPauseHdrOptionByStep(_pauseFocusIdx, 1);
                }
                else
                {
                    _pauseHdrCalibrationOpen = false;
                    _pauseFocusIdx = 8;
                    _audio?.Play("click");
                }
                return;
            }

            if (_pauseFocusIdx >= 0 && _pauseFocusIdx <= 7)
            {
                AdjustPauseHdrOptionByStep(_pauseFocusIdx, 1);
            }
            else if (_pauseFocusIdx == 8)
            {
                _pauseHdrCalibrationOpen = true;
                _pauseFocusIdx = 0;
                _audio?.Play("click");
            }
            else if (_pauseFocusIdx == 9)
            {
                CrimsonDisplayProfile.ResetDisplayDefaults();
                SyncCameraBackdropForDisplayProfile();
                PlayerPrefs.Save();
                _audio?.Play("mystery_chime");
                ShowToast(CrimsonLoc.Pick(
                    "Reglages HDR & ecran reinitialises (Auto).",
                    "HDR & display settings reset to Auto.",
                    "Ajustes HDR y pantalla restablecidos (Auto)."));
            }
            else if (_pauseFocusIdx == 10)
            {
                ClosePauseOptionsPage();
            }
        }

        private void SyncCameraBackdropForDisplayProfile()
        {
            if (_cam == null) return;
            MapVariantDefinition map = GetActiveMap();
            if (map != null)
                _cam.backgroundColor = CrimsonDisplayProfile.GetBackdropColor(map.CameraBgColor);
        }

        private void DrawPauseOptionsHdrDisplayTab(Rect r)
        {
            float x = r.x + 22f;
            float w = r.width - 44f;

            // Bandeau de detection materielle en direct (ecran, HDR/XDR, gamut, ratio)
            Rect badgeR = new Rect(x, r.y + 90f, w, 26f);
            Color prev = GUI.color;
            GUI.Box(badgeR, GUIContent.none, _cardStyle);
            GUI.color = CrimsonDisplayProfile.IsHdrOutputActive
                ? GameCatalog.Hex("#86efac")
                : (CrimsonDisplayProfile.IsHdrHardwareAvailable ? GameCatalog.Hex("#f2cc72") : GameCatalog.Hex("#d8c2ce"));
            GUIStyle badgeStyle = new GUIStyle(_smallStyle) { alignment = TextAnchor.MiddleCenter, fontSize = 11, wordWrap = false };
            GUI.Label(new Rect(badgeR.x + 6f, badgeR.y + 3f, badgeR.width - 12f, 20f), CrimsonDisplayProfile.GetDisplaySummaryBadge(), badgeStyle);
            GUI.color = prev;

            if (_pauseHdrCalibrationOpen)
            {
                DrawHdrCalibrationView(r, x, w, badgeR.yMax + 8f);
                return;
            }

            float listTop = badgeR.yMax + 8f;
            float btnY = r.yMax - 64f;
            float listH = Mathf.Max(140f, btnY - listTop - 8f);
            const float rowStep = 34f;
            float contentH = 8f * rowStep + 8f;

            Rect viewR = new Rect(x - 4f, listTop, w + 8f, listH);
            float innerW = contentH > listH ? (w - 16f) : w;
            Rect contentR = new Rect(0f, 0f, innerW, contentH);

            // Auto-scroll propre sur l'element focalise a la manette / clavier
            if ((_usingGamepad || _pauseMouseHoverLocked) && _pauseFocusIdx >= 0 && _pauseFocusIdx <= 7)
            {
                float itemTop = _pauseFocusIdx * rowStep;
                float itemBot = itemTop + rowStep + 6f;
                if (itemTop < _pauseHdrScroll.y)
                    _pauseHdrScroll.y = itemTop;
                else if (itemBot > _pauseHdrScroll.y + listH)
                    _pauseHdrScroll.y = Mathf.Max(0f, itemBot - listH);
            }

            _pauseHdrScroll = GUI.BeginScrollView(viewR, _pauseHdrScroll, contentR);

            float lw = Mathf.Min(212f, innerW * 0.44f);
            float cx = 6f + lw;
            float cw = innerW - 12f - lw;
            Rect fakeParent = new Rect(0f, 0f, innerW + 34f, contentH);

            float y = 4f;
            DrawStepperOptionRow(
                fakeParent, 6f, y, lw, cx, cw, "phdr_panel",
                CrimsonLoc.Pick("Profil d'ecran", "Display Profile", "Perfil de pantalla"),
                CrimsonDisplayProfile.GetPanelPresetLabel(),
                0, true, dir => AdjustPauseHdrOptionByStep(0, dir));

            y += rowStep;
            DrawStepperOptionRow(
                fakeParent, 6f, y, lw, cx, cw, "phdr_mode",
                CrimsonLoc.Pick("Sortie HDR / XDR", "HDR / XDR Output", "Salida HDR / XDR"),
                CrimsonDisplayProfile.GetHdrModeLabel(),
                1, true, dir => AdjustPauseHdrOptionByStep(1, dir));

            y += rowStep;
            DrawStepperOptionRow(
                fakeParent, 6f, y, lw, cx, cw, "phdr_pw",
                CrimsonLoc.Pick("Luminosite UI (Paper White)", "UI Paper White", "Blanco papel UI"),
                Mathf.RoundToInt(CrimsonDisplayProfile.EffectivePaperWhiteNits) + " nits",
                2, true, dir => AdjustPauseHdrOptionByStep(2, dir));

            y += rowStep;
            DrawStepperOptionRow(
                fakeParent, 6f, y, lw, cx, cw, "phdr_peak",
                CrimsonLoc.Pick("Pic Lumineux (HDR)", "Peak Brightness", "Brillo maximo HDR"),
                Mathf.RoundToInt(CrimsonDisplayProfile.EffectivePeakNits) + " nits",
                3, true, dir => AdjustPauseHdrOptionByStep(3, dir));

            y += rowStep;
            DrawStepperOptionRow(
                fakeParent, 6f, y, lw, cx, cw, "phdr_bloom",
                CrimsonLoc.Pick("Bloom & Halos HDR", "HDR Bloom & Glow", "Bloom y Halo HDR"),
                Mathf.RoundToInt(CrimsonDisplayProfile.BloomIntensity * 100f) + "%",
                4, true, dir => AdjustPauseHdrOptionByStep(4, dir));

            y += rowStep;
            DrawStepperOptionRow(
                fakeParent, 6f, y, lw, cx, cw, "phdr_uwhud",
                CrimsonLoc.Pick("Zone HUD Ultrawide", "Ultrawide HUD Zone", "Zona HUD Ultrawide"),
                CrimsonDisplayProfile.GetUltrawideHudLabel(),
                5, true, dir => AdjustPauseHdrOptionByStep(5, dir));

            y += rowStep;
            DrawStepperOptionRow(
                fakeParent, 6f, y, lw, cx, cw, "phdr_uwcam",
                CrimsonLoc.Pick("Camera Ultrawide", "Ultrawide Camera", "Camara Ultrawide"),
                CrimsonDisplayProfile.GetUltrawideCameraLabel(),
                6, true, dir => AdjustPauseHdrOptionByStep(6, dir));

            y += rowStep;
            DrawStepperOptionRow(
                fakeParent, 6f, y, lw, cx, cw, "phdr_oleddim",
                CrimsonLoc.Pick("Luminosite HUD (OLED)", "HUD Brightness (OLED)", "Brillo HUD (OLED)"),
                Mathf.RoundToInt(CrimsonDisplayProfile.EffectiveHudBrightnessScale * 100f) + "%",
                7, true, dir => AdjustPauseHdrOptionByStep(7, dir));

            GUI.EndScrollView();

            // 8, 9, 10 : Mire de calibrage + Reinitialiser + Retour
            const float gap = 8f;
            float thirdW = (w - gap * 2f) / 3f;
            if (DrawPauseMenuButton("phdr_calib", new Rect(x, btnY, thirdW, 34f),
                CrimsonLoc.Pick("MIRE CALIBRAGE", "CALIBRATION", "CALIBRACION"), _btnPurpleStyle, 8))
            {
                _pauseHdrCalibrationOpen = true;
                _pauseFocusIdx = 0;
                _audio?.Play("click");
            }
            if (DrawPauseMenuButton("phdr_reset", new Rect(x + thirdW + gap, btnY, thirdW, 34f),
                CrimsonLoc.Pick("REINITIALISER", "RESET AUTO", "RESTABLECER"), _btnDarkStyle, 9))
            {
                CrimsonDisplayProfile.ResetDisplayDefaults();
                SyncCameraBackdropForDisplayProfile();
                PlayerPrefs.Save();
                _audio?.Play("mystery_chime");
                ShowToast(CrimsonLoc.Pick(
                    "Reglages HDR & ecran reinitialises (Auto).",
                    "HDR & display settings reset to Auto.",
                    "Ajustes HDR y pantalla restablecidos (Auto)."));
            }
            if (DrawPauseMenuButton("phdr_back", new Rect(x + (thirdW + gap) * 2f, btnY, thirdW, 34f),
                T("RETOUR"), _btnRedStyle, 10))
            {
                ClosePauseOptionsPage();
            }
        }

        private float DrawHdrCalibrationPreview(float x, float w, float topY)
        {
            Color prev = GUI.color;
            float y = topY;

            // 1. Mire visuelle : Noirs OLED (4 niveaux) + Paper White vs Pic HDR + Apercu Zone Sure Ultrawide
            Rect previewBox = new Rect(x, y, w, _touchMode ? 230f : 134f);
            GUI.color = CrimsonDisplayProfile.IsOledProfileActive ? Color.black : new Color(0.03f, 0.01f, 0.04f, 0.96f);
            GUI.DrawTexture(previewBox, _whiteTex);
            GUI.color = new Color(0.75f, 0.56f, 0.34f, 0.45f);
            GUI.DrawTexture(new Rect(previewBox.x, previewBox.y, previewBox.width, 1f), _whiteTex);
            GUI.DrawTexture(new Rect(previewBox.x, previewBox.yMax - 1f, previewBox.width, 1f), _whiteTex);

            float colGap = 10f;
            float colW = (w - 20f - colGap * 2f) / 3f;
            float colX0 = x + 10f;
            float colX1 = colX0 + colW + colGap;
            float colX2 = colX1 + colW + colGap;

            GUIStyle miniHead = new GUIStyle(_keyStyle) { alignment = TextAnchor.MiddleCenter, fontSize = _touchMode ? 20 : 10 };
            GUIStyle miniSub = new GUIStyle(_smallStyle) { alignment = TextAnchor.MiddleCenter, fontSize = _touchMode ? 20 : 10, wordWrap = true };

            // Colonne A : Echelle Noirs OLED
            GUI.color = GameCatalog.Hex("#f2cc72");
            GUI.Label(new Rect(colX0, y + 6f, colW, _touchMode ? 30f : 16f), CrimsonLoc.Pick("NOIRS OLED", "OLED BLACKS", "NEGROS OLED"), miniHead);
            float[] blackSteps = { 0.00f, 0.015f, 0.035f, 0.075f };
            float swW = (colW - 6f) * 0.25f;
            for (int i = 0; i < 4; i++)
            {
                Rect sw = new Rect(colX0 + i * (swW + 2f), y + (_touchMode ? 44f : 26f), swW, 46f);
                float v = blackSteps[i];
                GUI.color = new Color(v, v, v, 1f);
                GUI.DrawTexture(sw, _whiteTex);
                GUI.color = new Color(0.35f, 0.28f, 0.38f, 0.45f);
                GUI.DrawTexture(new Rect(sw.x, sw.y, sw.width, 1f), _whiteTex);
                GUI.DrawTexture(new Rect(sw.x, sw.yMax - 1f, sw.width, 1f), _whiteTex);
            }
            GUI.color = GameCatalog.Hex("#d4b4be");
            GUI.Label(new Rect(colX0, y + (_touchMode ? 92f : 76f), colW, _touchMode ? 130f : 52f),
                CrimsonLoc.Pick("1er carre noir pur sur OLED, 2e a peine visible", "1st swatch pure black on OLED, 2nd barely visible", "1er cuadro negro puro OLED, 2o apenas visible"),
                miniSub);

            // Colonne B : Paper White UI vs Gemme HDR Cramoisie
            GUI.color = GameCatalog.Hex("#f2cc72");
            GUI.Label(new Rect(colX1, y + 6f, colW, _touchMode ? 30f : 16f), "PAPER WHITE / HDR", miniHead);
            float halfB = (colW - 6f) * 0.5f;
            Rect pwRect = new Rect(colX1, y + (_touchMode ? 44f : 26f), halfB, 46f);
            float pwScale = CrimsonDisplayProfile.EffectiveHudBrightnessScale;
            GUI.color = new Color(0.95f * pwScale, 0.92f * pwScale, 0.90f * pwScale, 1f);
            GUI.DrawTexture(pwRect, _whiteTex);
            GUI.color = new Color(0.08f, 0.04f, 0.08f, 1f);
            GUI.Label(pwRect, Mathf.RoundToInt(CrimsonDisplayProfile.EffectivePaperWhiteNits) + "n", miniHead);

            Rect peakRect = new Rect(colX1 + halfB + 6f, y + (_touchMode ? 44f : 26f), halfB, 46f);
            float pulse = 0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 3.8f);
            GUI.color = Color.Lerp(GameCatalog.Hex("#c41230"), GameCatalog.Hex("#fde047"), 0.30f * pulse);
            GUI.DrawTexture(peakRect, _whiteTex);
            GUI.color = Color.white;
            GUI.Label(peakRect, Mathf.RoundToInt(CrimsonDisplayProfile.EffectivePeakNits) + "n", miniHead);

            GUI.color = GameCatalog.Hex("#d4b4be");
            GUI.Label(new Rect(colX1, y + (_touchMode ? 92f : 76f), colW, _touchMode ? 130f : 52f),
                CrimsonLoc.Pick("Texte lisible sans eblouir, halos cramoisis vifs", "Crisp UI text without glare, vivid crimson glow", "Texto legible sin deslumbrar, brillo carmesi"),
                miniSub);

            // Colonne C : Apercu Zone Sure Ultrawide
            GUI.color = GameCatalog.Hex("#f2cc72");
            GUI.Label(new Rect(colX2, y + 6f, colW, _touchMode ? 30f : 16f), "ULTRAWIDE (" + CrimsonDisplayProfile.GetAspectLabel() + ")", miniHead);
            Rect screenBox = new Rect(colX2 + 6f, y + (_touchMode ? 46f : 28f), colW - 12f, 42f);
            GUI.color = new Color(0.16f, 0.10f, 0.20f, 0.92f);
            GUI.DrawTexture(screenBox, _whiteTex);
            Rect safe = GetHudSafeRect();
            float safeFrac = Mathf.Clamp01(safe.width / Mathf.Max(1f, UiW));
            float innerSafeW = screenBox.width * safeFrac;
            Rect safeBox = new Rect(screenBox.x + (screenBox.width - innerSafeW) * 0.5f, screenBox.y + 2f, innerSafeW, screenBox.height - 4f);
            GUI.color = new Color(0.88f, 0.14f, 0.28f, 0.30f);
            GUI.DrawTexture(safeBox, _whiteTex);
            GUI.color = GameCatalog.Hex("#f2cc72");
            GUI.DrawTexture(new Rect(safeBox.x, safeBox.y, safeBox.width, 1.5f), _whiteTex);
            GUI.DrawTexture(new Rect(safeBox.x, safeBox.yMax - 1.5f, safeBox.width, 1.5f), _whiteTex);
            GUI.DrawTexture(new Rect(safeBox.x, safeBox.y, 1.5f, safeBox.height), _whiteTex);
            GUI.DrawTexture(new Rect(safeBox.xMax - 1.5f, safeBox.y, 1.5f, safeBox.height), _whiteTex);

            GUI.color = GameCatalog.Hex("#d4b4be");
            GUI.Label(new Rect(colX2, y + (_touchMode ? 92f : 76f), colW, _touchMode ? 130f : 52f),
                CrimsonDisplayProfile.GetUltrawideHudLabel() + "\n" + CrimsonDisplayProfile.GetUltrawideCameraLabel(),
                miniSub);
            GUI.color = prev;

            return previewBox.yMax;
        }

        private void DrawHdrCalibrationView(Rect r, float x, float w, float topY)
        {
            // 2. Curseurs de calibrage rapide en direct
            float cy = DrawHdrCalibrationPreview(x, w, topY) + 10f;
            float lw = 212f;
            float cx = x + lw;
            float cw = w - lw;

            DrawStepperOptionRow(
                r, x, cy, lw, cx, cw, "pcal_pw",
                CrimsonLoc.Pick("Luminosite UI (Paper White)", "UI Paper White", "Blanco papel UI"),
                Mathf.RoundToInt(CrimsonDisplayProfile.EffectivePaperWhiteNits) + " nits",
                0, true, dir => AdjustPauseHdrOptionByStep(0, dir));

            cy += 36f;
            DrawStepperOptionRow(
                r, x, cy, lw, cx, cw, "pcal_peak",
                CrimsonLoc.Pick("Pic Lumineux (HDR)", "Peak Brightness", "Brillo maximo HDR"),
                Mathf.RoundToInt(CrimsonDisplayProfile.EffectivePeakNits) + " nits",
                1, true, dir => AdjustPauseHdrOptionByStep(1, dir));

            cy += 36f;
            DrawStepperOptionRow(
                r, x, cy, lw, cx, cw, "pcal_bloom",
                CrimsonLoc.Pick("Bloom & Halos HDR", "HDR Bloom & Glow", "Bloom y Halo HDR"),
                Mathf.RoundToInt(CrimsonDisplayProfile.BloomIntensity * 100f) + "%",
                2, true, dir => AdjustPauseHdrOptionByStep(2, dir));

            // 3. Retour aux options HDR
            if (DrawPauseMenuButton("pcal_back", new Rect(r.x + (r.width - 210f) * 0.5f, r.yMax - 64f, 210f, 34f),
                CrimsonLoc.Pick("FERMER LA MIRE", "CLOSE CALIBRATION", "CERRAR CALIBRACION"), _btnRedStyle, 3))
            {
                _pauseHdrCalibrationOpen = false;
                _pauseFocusIdx = 8;
                _audio?.Play("click");
            }
        }
    }
}

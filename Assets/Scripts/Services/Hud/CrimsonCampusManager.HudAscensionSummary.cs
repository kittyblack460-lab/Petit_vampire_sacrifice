using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // RESUME AVANT ASCENSION : ce qui repart a zero / ce qui est garde
        // =====================================================================
        private bool _modalAscensionSummary;
        private int _ascSummaryGain;
        private int _ascSummaryAltarGain;
        private bool _ascSummaryAtAltar;
        private int _ascSummaryPctBefore;
        private int _ascSummaryPctAfter;

        private static int CalcRoseBonusPct(int roses)
        {
            return Mathf.RoundToInt((float)((CrimsonBalance.CalcRoseBloodMult(new SaveState { roses = roses }) - 1.0) * 100.0));
        }

        private void OpenAscensionConfirm(bool atAltar, int gain, int altarGain)
        {
            OpenConfirm($"{T("ASCENSION")} #{_state.semesters + 1}", "", () => PerformAscension(atAltar));
            _ascSummaryGain = gain;
            _ascSummaryAltarGain = altarGain;
            _ascSummaryAtAltar = atAltar;
            _ascSummaryPctBefore = CalcRoseBonusPct(_state.roses);
            _ascSummaryPctAfter = CalcRoseBonusPct(_state.roses + gain);
            _modalAscensionSummary = true;
        }

        // Contenu de la confirmation d'Ascension : 2 colonnes (perdu / garde) + resultat
        private void DrawAscensionSummaryBody(Rect r)
        {
            Color prev = GUI.color;
            float colW = (r.width - 46f) * 0.5f;
            Rect lostR = new Rect(r.x + 18f, r.y + 50f, colW, 88f);
            Rect keptR = new Rect(r.xMax - 18f - colW, r.y + 50f, colW, 88f);

            DrawAscensionSummaryColumn(
                lostR,
                GameCatalog.Hex("#ff8095"),
                CrimsonLoc.Pick6("TU PERDS", "YOU LOSE", "PIERDES", "DU VERLIERST", "PERDI", "VOCE PERDE"),
                CrimsonLoc.Pick6(
                    "Sang (la lune repart a 0)\nFilles\nPouvoirs et looks",
                    "Blood (moon back to 0)\nGirls\nPowers and looks",
                    "Sangre (la luna vuelve a 0)\nChicas\nPoderes y looks",
                    "Blut (Mond wieder bei 0)\nMadchen\nKrafte und Looks",
                    "Sangue (luna di nuovo a 0)\nRagazze\nPoteri e look",
                    "Sangue (lua volta a 0)\nGarotas\nPoderes e looks"));

            DrawAscensionSummaryColumn(
                keptR,
                GameCatalog.Hex("#86efac"),
                CrimsonLoc.Pick6("TU GARDES", "YOU KEEP", "CONSERVAS", "DU BEHALTST", "CONSERVI", "VOCE MANTEM"),
                CrimsonLoc.Pick6(
                    $"Roses ({_state.roses})\nReliques\nRecord",
                    $"Roses ({_state.roses})\nRelics\nBest run",
                    $"Rosas ({_state.roses})\nReliquias\nRecord",
                    $"Rosen ({_state.roses})\nRelikte\nRekord",
                    $"Rose ({_state.roses})\nReliquie\nRecord",
                    $"Rosas ({_state.roses})\nReliquias\nRecorde"));

            Rect resR = new Rect(r.x + 18f, r.y + 146f, r.width - 36f, 62f);
            GUI.color = new Color(0.95f, 0.80f, 0.45f, 0.13f);
            GUI.DrawTexture(resR, _whiteTex);
            GUI.color = Color.white;
            HudEternalRosePainter.DrawAnimatedRose(new Rect(resR.x + 10f, resR.y + 13f, 36f, 36f), _whiteTex, 1f, _rosesPopT, true, 0f);

            int total = _state.roses + _ascSummaryGain;
            string gainTxt = $"+{_ascSummaryGain} {FormatRoseWord(_ascSummaryGain).ToUpperInvariant()}  (Total: {total})";
            DrawShadowedLabel(new Rect(resR.x + 56f, resR.y + 6f, resR.width - 62f, 24f), gainTxt, _boldStyle, GameCatalog.Hex("#f2cc72"), 0.85f);

            string bonus = CrimsonLoc.Pick6(
                $"Bonus de Sang : +{_ascSummaryPctBefore}% -> +{_ascSummaryPctAfter}%",
                $"Blood bonus: +{_ascSummaryPctBefore}% -> +{_ascSummaryPctAfter}%",
                $"Bono de Sangre: +{_ascSummaryPctBefore}% -> +{_ascSummaryPctAfter}%",
                $"Blutbonus: +{_ascSummaryPctBefore}% -> +{_ascSummaryPctAfter}%",
                $"Bonus Sangue: +{_ascSummaryPctBefore}% -> +{_ascSummaryPctAfter}%",
                $"Bonus de Sangue: +{_ascSummaryPctBefore}% -> +{_ascSummaryPctAfter}%");
            if (!_ascSummaryAtAltar && _ascSummaryAltarGain > _ascSummaryGain)
                bonus += CrimsonLoc.Pick6($"  |  A l'autel : +{_ascSummaryAltarGain}", $"  |  At the altar: +{_ascSummaryAltarGain}", $"  |  En el altar: +{_ascSummaryAltarGain}", $"  |  Am Altar: +{_ascSummaryAltarGain}", $"  |  All'altare: +{_ascSummaryAltarGain}", $"  |  No altar: +{_ascSummaryAltarGain}");
            GUI.Label(new Rect(resR.x + 56f, resR.y + 31f, resR.width - 62f, 24f), bonus, _smallStyle);
            GUI.color = prev;
        }

        private void DrawAscensionSummaryColumn(Rect r, Color accent, string title, string lines)
        {
            GUI.color = new Color(0.08f, 0.03f, 0.11f, 0.76f);
            GUI.DrawTexture(r, _whiteTex);
            GUI.color = accent;
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, 2f), _whiteTex);
            GUI.color = Color.white;
            DrawShadowedLabel(new Rect(r.x + 10f, r.y + 7f, r.width - 16f, 24f), title, _boldStyle, accent, 0.85f);
            GUI.Label(new Rect(r.x + 10f, r.y + 33f, r.width - 14f, r.height - 35f), lines, _smallStyle);
        }
    }
}

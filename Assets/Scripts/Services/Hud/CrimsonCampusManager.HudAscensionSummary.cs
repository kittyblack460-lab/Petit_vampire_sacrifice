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

        private GUIStyle _ascHeading, _ascLine, _ascGain;
        private void EnsureAscensionStyles()
        {
            int size = _touchMode ? 28 : 19;
            if (_ascLine != null && _ascLine.fontSize == size) return;
            _ascLine = new GUIStyle(_smallStyle)
            {
                fontSize = size, alignment = TextAnchor.MiddleCenter, padding = new RectOffset(),
                wordWrap = true, clipping = TextClipping.Clip
            };
            _ascLine.normal.textColor = Color.white;
            _ascHeading = new GUIStyle(_ascLine) { fontStyle = FontStyle.Bold, fontSize = size + 2 };
            _ascGain = new GUIStyle(_ascHeading) { fontSize = size + 5 };
        }

        private void DrawAscensionSummaryBody(Rect r)
        {
            EnsureAscensionStyles();
            Color prev = GUI.color;
            float pad = _touchMode ? 26f : 20f;
            float top = r.y + (_touchMode ? 68f : 54f);
            float colW = (r.width - pad * 2f - 16f) * 0.5f;
            float colH = _touchMode ? 190f : 138f;
            DrawShadowedLabel(new Rect(r.x, r.y + 13f, r.width, top - r.y - 20f),
                _modalTitle, _ascHeading, Color.white);
            DrawAscensionSummaryColumn(
                new Rect(r.x + pad, top, colW, colH), GameCatalog.Hex("#ff91a5"),
                CrimsonLoc.Pick6("Tu perds", "You lose", "Pierdes", "Du verlierst", "Perdi", "Você perde"),
                CrimsonLoc.Pick6(
                    "Sang et charge lunaire\nFilles\nPouvoirs et looks",
                    "Blood and moon charge\nGirls\nPowers and looks",
                    "Sangre y carga lunar\nChicas\nPoderes y looks",
                    "Blut und Mondladung\nMädchen\nKräfte und Looks",
                    "Sangue e carica lunare\nRagazze\nPoteri e look",
                    "Sangue e carga lunar\nGarotas\nPoderes e looks"));
            DrawAscensionSummaryColumn(
                new Rect(r.xMax - pad - colW, top, colW, colH), GameCatalog.Hex("#86efac"),
                CrimsonLoc.Pick6("Tu gardes", "You keep", "Conservas", "Du behältst", "Conservi", "Você mantém"),
                CrimsonLoc.Pick6("Roses\nReliques\nRecord", "Roses\nRelics\nBest run",
                    "Rosas\nReliquias\nRécord", "Rosen\nRelikte\nRekord",
                    "Rose\nReliquie\nRecord", "Rosas\nRelíquias\nRecorde"));

            int total = _state.roses + _ascSummaryGain;
            string gain = $"+{_ascSummaryGain} {FormatRoseWord(_ascSummaryGain)}   ·   {total} "
                + CrimsonLoc.Pick6("au total", "total", "en total", "insgesamt", "in totale", "no total");
            string bonus = CrimsonLoc.Pick6("Sang", "Blood", "Sangre", "Blut", "Sangue", "Sangue")
                + $"   +{_ascSummaryPctBefore}% → +{_ascSummaryPctAfter}%";
            if (!_ascSummaryAtAltar && _ascSummaryAltarGain > _ascSummaryGain)
                bonus += "    ·    " + CrimsonLoc.Pick6("À l’autel", "At the altar", "En el altar", "Am Altar", "All’altare", "No altar")
                    + $" +{_ascSummaryAltarGain} {FormatRoseWord(_ascSummaryAltarGain)}";
            float y = top + colH + 10f;
            float line = _touchMode ? 52f : 37f;
            float size = line * 0.9f;
            float textWidth = _ascGain.CalcSize(new GUIContent(gain)).x;
            HudEternalRosePainter.DrawAnimatedRose(new Rect(r.center.x - (textWidth + size) / 2f - 8f, y, size, size),
                _whiteTex, 1f, _rosesPopT, true, 0f);
            DrawShadowedLabel(new Rect(r.x + size, y, r.width - size, line),
                gain, _ascGain, GameCatalog.Hex("#ffda83"));
            GUI.color = Color.white;
            GUI.Label(new Rect(r.x + pad, y + line, r.width - 2f * pad, line), bonus, _ascLine);
            GUI.color = prev;
        }

        private void DrawAscensionSummaryColumn(Rect r, Color accent, string title, string lines)
        {
            GUI.color = new Color(0.08f, 0.03f, 0.11f, 0.90f);
            GUI.DrawTexture(r, _whiteTex);
            GUI.color = accent;
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, 3f), _whiteTex);
            GUI.color = Color.white;
            float header = _touchMode ? 52f : 38f;
            DrawShadowedLabel(new Rect(r.x, r.y + 4f, r.width, header), title, _ascHeading, accent);
            GUI.Label(new Rect(r.x + 5f, r.y + header, r.width - 10f, r.height - header - 6f), lines, _ascLine);
        }
    }
}

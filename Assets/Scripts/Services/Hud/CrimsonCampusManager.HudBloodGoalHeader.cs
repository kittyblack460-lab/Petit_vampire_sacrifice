using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // Repere dore du record sur le conduit de la lune (visible tant que la run ne l'a pas depasse)
        private void DrawBloodGoalRecordMarker(Rect tubeR)
        {
            if (_state.bestRunBlood < 1.0 || _state.runBlood >= _state.bestRunBlood) return;
            float t = CrimsonBalance.CalcBloodGoalProgress01(_state.bestRunBlood);
            float mx = tubeR.x + 1.5f + (tubeR.width - 3f) * t;
            Color gold = GameCatalog.Hex("#fde047");

            GUI.color = gold;
            GUI.DrawTexture(new Rect(mx - 1f, tubeR.y - 2f, 2f, tubeR.height + 4f), _whiteTex);
            GUI.DrawTexture(new Rect(mx - 3f, tubeR.y - 3f, 6f, 2f), _whiteTex);

            string txt = CrimsonLoc.Pick6("Record ", "Best ", "Record ", "Rekord ", "Record ", "Recorde ") + GameCatalog.FormatNumber(_state.bestRunBlood);
            const float lblW = 92f;
            bool right = t < 0.45f;
            Rect lblR = right
                ? new Rect(mx + 5f, tubeR.y, lblW, tubeR.height)
                : new Rect(mx - 5f - lblW, tubeR.y, lblW, tubeR.height);
            TextAnchor prevAnchor = _bloodGoalTickStyle.alignment;
            _bloodGoalTickStyle.alignment = right ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
            DrawShadowedLabel(lblR, txt, _bloodGoalTickStyle, gold, 0.95f);
            _bloodGoalTickStyle.alignment = prevAnchor;
        }

        // Ligne haute de la barre : "CETTE RUN : x / 10T" a gauche, Roses + Ascension (permanent) a droite
        private void DrawBloodGoalHeaderRow(Rect r, Rect moonR, bool won)
        {
            string cur = GameCatalog.FormatNumber(_state.runBlood);
            string left = CrimsonLoc.Pick6(
                $"CETTE RUN : {cur} / 10T Sang",
                $"THIS RUN: {cur} / 10T Blood",
                $"ESTA PARTIDA: {cur} / 10T Sangre",
                $"DIESER LAUF: {cur} / 10T Blut",
                $"QUESTA RUN: {cur} / 10T Sangue",
                $"ESTA PARTIDA: {cur} / 10T Sangue");
            string leftShort = $"{cur} / 10T";
            string ascFull = $"{T("ASCENSION")} #{_state.semesters + 1}";
            string ascShort = $"#{_state.semesters + 1}";
            string roses = _state.roses.ToString();

            const float pad = 10f;
            const float roseW = 21f;
            float leftX = r.x + 30f;
            float avail = moonR.x - 6f - leftX;
            float rosesW = _bloodGoalRightStyle.CalcSize(new GUIContent(roses)).x + 2f;
            float leftW = _bloodGoalLeftStyle.CalcSize(new GUIContent(left)).x + 2f;
            float ascW = _bloodGoalRightStyle.CalcSize(new GUIContent(ascFull)).x + 2f;

            // Barre etroite (Grimoire ouvert, Steam Deck) : on raccourcit d'abord l'Ascension, puis le texte de run
            if (leftW + pad + roseW + rosesW + pad + ascW > avail)
            {
                ascFull = ascShort;
                ascW = _bloodGoalRightStyle.CalcSize(new GUIContent(ascFull)).x + 2f;
            }
            if (leftW + pad + roseW + rosesW + pad + ascW > avail)
            {
                left = leftShort;
                leftW = _bloodGoalLeftStyle.CalcSize(new GUIContent(left)).x + 2f;
            }

            Color leftCol = won
                ? GameCatalog.Hex("#fde047")
                : Color.Lerp(GameCatalog.Hex("#f5e6e8"), GameCatalog.Hex("#ff8095"), _bloodGoalPulseT * 0.6f);
            DrawShadowedLabel(new Rect(leftX, r.y + 8f, leftW, 17f), left, _bloodGoalLeftStyle, leftCol, 0.9f);

            float x = moonR.x - 6f - ascW;
            GUI.color = Color.white;
            Color gold = GameCatalog.Hex("#fde047");
            DrawShadowedLabel(new Rect(x, r.y + 8f, ascW, 17f), ascFull, _bloodGoalRightStyle, gold, 0.9f);
            x -= pad + rosesW;
            DrawShadowedLabel(new Rect(x, r.y + 8f, rosesW, 17f), roses, _bloodGoalRightStyle, gold, 0.9f);
            HudEternalRosePainter.DrawAnimatedRose(new Rect(x - roseW, r.y + 5f, 21f, 21f), _whiteTex, 1f, _rosesPopT, false, 0f);
        }
    }
}

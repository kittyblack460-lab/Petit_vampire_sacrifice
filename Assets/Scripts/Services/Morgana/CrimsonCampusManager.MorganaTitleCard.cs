using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Carte-titre gothique du duel de Morgana (presentation, changements d'acte, victoire) :
    /// meme sarcophage de pierre et velours que l'ecran de victoire (crane aile, cranes d'angle, rubis).
    /// Toujours en bas pour laisser voir Morgana ; s'efface si le joueur passe derriere pendant un
    /// changement d'acte, car il doit encore esquiver.
    /// </summary>
    public partial class CrimsonCampusManager
    {
        private const float MorganaCardH = 122f;
        private float _morganaCardCoverFade;

        private readonly GUIContent _morganaCardMeasure = new GUIContent();

        private float MeasureMorganaCardText(string text, GUIStyle style)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            _morganaCardMeasure.text = text;
            return style.CalcSize(_morganaCardMeasure).x;
        }

        private bool IsPlayerBehindMorganaCard(Rect card)
        {
            if (_cam == null) return false;
            Vector2 p = WorldToUiPoint(new Vector3(_playerPos.x, _playerPos.y, 0f));
            return p.x > card.x - 20f && p.x < card.xMax + 20f && p.y > card.y && p.y < card.yMax + 50f;
        }

        private void DrawMorganaCinematicTitleCard()
        {
            float age = _morganaBannerDuration - _morganaBannerTimer;
            float open = EaseOutCubic(Mathf.Clamp01(age * 2.6f));
            float alpha = Mathf.Clamp01(age * 5f) * Mathf.Clamp01(_morganaBannerTimer * 2.2f);
            if (alpha <= 0.01f) return;

            bool isVictory = _morganaMode == MorganaMode.DuelDefeat;

            const int titleSize = 32;
            float maxW = UiW - 56f;
            _morganaBannerTitleStyle.fontSize = titleSize;
            float titleW = MeasureMorganaCardText(_morganaBannerTitle, _morganaBannerTitleStyle);
            if (titleW > maxW - 96f)
            {
                _morganaBannerTitleStyle.fontSize = Mathf.Max(18, Mathf.FloorToInt(titleSize * (maxW - 96f) / titleW));
                titleW = maxW - 96f;
            }
            float subW = MeasureMorganaCardText(_morganaBannerSub, _morganaBannerSubStyle);
            float fullW = Mathf.Min(maxW, Mathf.Max(440f, Mathf.Max(titleW + 96f, subW + 72f)));

            // Le sarcophage s'ouvre depuis le centre, puis le texte apparait
            float w = Mathf.Round(Mathf.Lerp(190f, fullW, open));
            float y = UiH - 58f - MorganaCardH + (1f - open) * 16f;
            Rect r = new Rect(Mathf.Round((UiW - w) * 0.5f), Mathf.Round(y), w, MorganaCardH);

            if (Event.current.type == EventType.Repaint)
            {
                float target = _morganaMode == MorganaMode.PhaseTransition && IsPlayerBehindMorganaCard(r) ? 1f : 0f;
                _morganaCardCoverFade = age < 0.05f
                    ? target
                    : Mathf.MoveTowards(_morganaCardCoverFade, target, Mathf.Min(0.06f, Time.unscaledDeltaTime) * 6f);
            }
            alpha *= Mathf.Lerp(1f, 0.30f, _morganaCardCoverFade);

            GetMorganaThemeColors(out Color primary, out Color secondary, out _);
            Color gold = GameCatalog.Hex("#f2cc72");
            Color glow = isVictory ? gold : (_morganaBannerPhase >= 3 ? secondary : primary);

            Color prev = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            DrawSarcophagusPanel(r, showTopCrest: true, showCornerSkulls: true, showBotGem: true, showCross: false, velvetDarkenAlpha: 0.50f);
            DrawLandingStyleFocusGlow(new Rect(r.x + 9f, r.y + 9f, r.width - 18f, r.height - 18f), glow, 1.2f);

            float textA = alpha * Mathf.Clamp01((open - 0.70f) / 0.30f);
            if (textA > 0.01f)
            {
                GUI.color = new Color(1f, 1f, 1f, textA);
                Rect line = new Rect(r.x + 28f, 0f, r.width - 56f, 0f);
                DrawShadowedLabel(new Rect(line.x, r.y + 17f, line.width, 18f), _morganaBannerKicker, _morganaBannerKickerStyle, GameCatalog.Hex("#d8c7dc"));
                DrawShadowedLabel(new Rect(line.x, r.y + 34f, line.width, 40f), _morganaBannerTitle, _morganaBannerTitleStyle, isVictory ? gold : GameCatalog.Hex("#f6ebd4"), 0.95f);

                float divW = (r.width - 110f) * open;
                DrawSarcophagusDivider(new Rect(r.center.x - divW * 0.5f, r.y + 76f, divW, 8f));

                if (!string.IsNullOrEmpty(_morganaBannerSub))
                    DrawShadowedLabel(new Rect(line.x, r.y + 86f, line.width, 20f), _morganaBannerSub, _morganaBannerSubStyle, GameCatalog.Hex("#fb8a9c"));
            }

            GUI.color = prev;
        }
    }
}

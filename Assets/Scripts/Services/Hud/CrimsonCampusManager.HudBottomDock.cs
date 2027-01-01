using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // Dock minimal centre en bas : fine barre Lune de Sang animee uniquement (les pouvoirs restent actifs via Boutique + touches/manette)
        private void DrawMinimalBottomDock()
        {
            Rect dock = GetBottomDockRect();

            // Fine jauge Lune de Sang (7px) lissee avec reflet mobile
            float barW = _touchMode ? 220f : 152f;
            float barX = dock.x + (dock.width - barW) * 0.5f;
            float barY = dock.y + 2f;
            float fillW = (barW - 2f) * Mathf.Clamp01(_displayedMoonFill);

            GUI.color = new Color(0.06f, 0.02f, 0.07f, 0.88f);
            GUI.DrawTexture(new Rect(barX, barY, barW, 7f), _whiteTex);
            if (_state.moonTimeLeft > 0f)
            {
                float glowA = 0.22f + 0.16f * Mathf.Sin(Time.unscaledTime * 8f);
                GUI.color = new Color(0.95f, 0.12f, 0.26f, glowA);
                GUI.DrawTexture(new Rect(barX - 3f, barY - 2f, barW + 6f, 11f), _whiteTex);
            }
            GUI.color = _state.moonTimeLeft > 0f
                ? Color.Lerp(GameCatalog.Hex("#ef1d42"), GameCatalog.Hex("#f2cc72"), 0.5f + 0.5f * Mathf.Sin(Time.time * 8f))
                : GameCatalog.Hex("#b8102d");
            GUI.DrawTexture(new Rect(barX + 1f, barY + 1f, fillW, 5f), _whiteTex);

            // Reflet clair glissant sur la jauge de Lune de Sang
            if (fillW > 10f)
            {
                float shimT = Mathf.Repeat(Time.unscaledTime * 0.95f, 1.4f);
                if (shimT < 1f)
                {
                    float sx = barX + 1f + shimT * Mathf.Max(0f, fillW - 14f);
                    GUI.color = new Color(1f, 0.72f, 0.78f, 0.55f * Mathf.Sin(shimT * Mathf.PI));
                    GUI.DrawTexture(new Rect(sx, barY + 1f, Mathf.Min(14f, fillW), 5f), _whiteTex);
                }
            }
            GUI.color = Color.white;

            if (_state.moonTimeLeft > 0f)
            {
                float bob = Mathf.Sin(Time.unscaledTime * 6f) * 1.5f;
                GUI.color = GameCatalog.Hex("#f2cc72");
                GUI.Label(new Rect(barX, barY - 19f + bob, barW, 17f), "x2  " + _state.moonTimeLeft.ToString("0.0") + "s", _keyStyle);
                GUI.color = Color.white;
            }

            DrawBloodMoonGaugeCaption(barX, barY, barW);

            // Bouton d'incitation a depenser son sang en ameliorations (hors arbre et hors Grimoire)
            DrawUpgradeIncentiveButton(dock);
        }

        // Nom permanent sous la barrette du bas, pour ne pas la confondre avec l'objectif du haut
        private void DrawBloodMoonGaugeCaption(float barX, float barY, float barW)
        {
            Color prev = GUI.color;
            bool active = _state.moonTimeLeft > 0f;
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(barX - 19f, barY - 4f, 15f, 15f), PixelSpriteFactory.GetUiIcon("moon"), ScaleMode.ScaleToFit);

            string name = CrimsonLoc.Pick6("LUNE DE SANG", "BLOOD MOON", "LUNA DE SANGRE", "BLUTMOND", "LUNA DI SANGUE", "LUA DE SANGUE");
            string txt = active ? name + " !" : $"{name} x2 : {Mathf.FloorToInt(Mathf.Clamp(_state.moonCharge, 0f, 100f))}%";
            DrawShadowedLabel(
                new Rect(barX - 40f, barY + 7f, barW + 80f, _touchMode ? 25f : 15f), txt, _touchMode ? TouchLabel : _keyStyle,
                active ? GameCatalog.Hex("#f2cc72") : GameCatalog.Hex("#d4b4be"), 0.9f);
            GUI.color = prev;
        }
    }
}

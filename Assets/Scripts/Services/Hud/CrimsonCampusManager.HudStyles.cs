using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // INTERFACE GOTHIQUE SANGLANTE MINIMALE (ZERO EMOJI)
        // =====================================================================
        private GUIStyle _cardTitleStyle;
        private GUIStyle _cardSubStyle;
        private GUIStyle _priceBtnStyle;
        private GUIStyle _currencyValStyle;
        private GUIStyle _tabActiveStyle;
        private GUIStyle _tabInactiveStyle;

        private static void ApplyGothicFont(GUIStyle st, Font font, FontStyle fallbackStyle)
        {
            if (font != null)
            {
                st.font = font;
                st.fontStyle = FontStyle.Normal;
            }
            else
            {
                st.fontStyle = fallbackStyle;
            }
        }

        private void InitStyles()
        {
            if (_stylesInit) return;
            _stylesInit = true;

            _gothicDisplayFont = PixelSpriteFactory.GetGothicFont("Almendra-Bold");
            _gothicBodyBoldFont = PixelSpriteFactory.GetGothicFont("CrimsonPro-Bold") ?? _gothicDisplayFont;
            _gothicBodyFont = PixelSpriteFactory.GetGothicFont("CrimsonPro-SemiBold") ?? _gothicBodyBoldFont;

            _bloodVignetteTex = PixelSpriteFactory.GetUiTexture("blood_vignette");
            _hudSlotTex = PixelSpriteFactory.GetUiTexture("hud_slot");
            _gothicCrestTex = PixelSpriteFactory.GetUiTexture("gothic_crest");
            _threatBarFrameTex = PixelSpriteFactory.GetUiTexture("threat_bar_frame");
            InitHudFxStyles();

            Texture2D panelTex = PixelSpriteFactory.GetUiTexture("hud_panel");
            if (panelTex != null)
            {
                _panelStyle = new GUIStyle(GUI.skin.box);
                _panelStyle.normal.background = panelTex;
                _panelStyle.border = new RectOffset(16, 16, 16, 16);
                _panelStyle.padding = new RectOffset(14, 14, 12, 12);
                _panelStyle.normal.textColor = GameCatalog.Hex("#ede0d8");
                _panelStyle.fontSize = 12;
                ApplyGothicFont(_panelStyle, _gothicBodyFont, FontStyle.Normal);
            }
            else
            {
                _panelStyle = MakeBoxStyle(new Color(0.06f, 0.02f, 0.08f, 0.92f));
            }

            _cardStyle = MakeTexturedCardStyle("hud_card", new Color(0.10f, 0.04f, 0.11f, 0.88f));
            _cardBuyStyle = MakeTexturedCardStyle("hud_card_active", new Color(0.24f, 0.04f, 0.09f, 0.94f));

            _btnRedStyle = MakeTexturedButtonStyle("hud_btn_blood", "hud_btn_blood_hover", GameCatalog.Hex("#8f0d24"), GameCatalog.Hex("#c41230"));
            _btnGoldStyle = MakeTexturedButtonStyle("hud_btn_gold", "hud_btn_gold_hover", GameCatalog.Hex("#8c5b19"), GameCatalog.Hex("#b87c24"));
            _btnPurpleStyle = MakeTexturedButtonStyle("hud_btn_blood", "hud_btn_blood_hover", GameCatalog.Hex("#5c0921"), GameCatalog.Hex("#8f0d2e"));
            _btnDarkStyle = MakeTexturedButtonStyle("hud_btn_dark", "hud_btn_dark_hover", new Color(0.14f, 0.07f, 0.16f, 0.94f), new Color(0.25f, 0.09f, 0.20f, 0.96f));

            _titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 18 };
            _titleStyle.normal.textColor = GameCatalog.Hex("#f2e2e4");
            ApplyGothicFont(_titleStyle, _gothicDisplayFont, FontStyle.Bold);

            _boldStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true };
            _boldStyle.normal.textColor = GameCatalog.Hex("#ede0d8");
            ApplyGothicFont(_boldStyle, _gothicDisplayFont, FontStyle.Bold);

            _smallStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true };
            _smallStyle.normal.textColor = GameCatalog.Hex("#d4b4be");
            ApplyGothicFont(_smallStyle, _gothicBodyFont, FontStyle.Normal);

            _centerBoldStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };
            _centerBoldStyle.normal.textColor = GameCatalog.Hex("#ede0d8");
            ApplyGothicFont(_centerBoldStyle, _gothicBodyBoldFont, FontStyle.Bold);

            _worldLabelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false
            };
            _worldLabelStyle.normal.textColor = GameCatalog.Hex("#f5e6e8");
            ApplyGothicFont(_worldLabelStyle, _gothicDisplayFont, FontStyle.Bold);

            _statValStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 17,
                alignment = TextAnchor.MiddleLeft
            };
            _statValStyle.normal.textColor = GameCatalog.Hex("#f5e6e8");
            ApplyGothicFont(_statValStyle, _gothicDisplayFont, FontStyle.Bold);

            _keyStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                alignment = TextAnchor.MiddleCenter
            };
            _keyStyle.normal.textColor = GameCatalog.Hex("#d4b4be");
            ApplyGothicFont(_keyStyle, _gothicBodyBoldFont, FontStyle.Bold);

            _alertBannerStyle = MakeBoxStyle(new Color(0.45f, 0.03f, 0.08f, 0.92f));
            _alertBannerStyle.alignment = TextAnchor.MiddleCenter;
            _alertBannerStyle.fontSize = 15;
            _alertBannerStyle.padding = new RectOffset(8, 8, 3, 3);
            _alertBannerStyle.normal.textColor = GameCatalog.Hex("#f2cc72");
            ApplyGothicFont(_alertBannerStyle, _gothicDisplayFont, FontStyle.Bold);

            _cardTitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                wordWrap = false,
                clipping = TextClipping.Clip,
                alignment = TextAnchor.MiddleLeft
            };
            _cardTitleStyle.normal.textColor = GameCatalog.Hex("#faf2f0");
            ApplyGothicFont(_cardTitleStyle, _gothicBodyBoldFont, FontStyle.Bold);

            _cardSubStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                wordWrap = true,
                alignment = TextAnchor.UpperLeft
            };
            _cardSubStyle.normal.textColor = GameCatalog.Hex("#dfd2d8");
            ApplyGothicFont(_cardSubStyle, _gothicBodyFont, FontStyle.Normal);

            _priceBtnStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = false
            };
            _priceBtnStyle.normal.textColor = GameCatalog.Hex("#fff6f2");
            ApplyGothicFont(_priceBtnStyle, _gothicDisplayFont, FontStyle.Bold);

            _currencyValStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = false
            };
            _currencyValStyle.normal.textColor = GameCatalog.Hex("#fff6f2");
            ApplyGothicFont(_currencyValStyle, _gothicDisplayFont, FontStyle.Bold);

            _tabActiveStyle = MakeTexturedButtonStyle(
                "hud_btn_blood",
                "hud_btn_blood_hover",
                GameCatalog.Hex("#991129"),
                GameCatalog.Hex("#cc1838"));
            _tabActiveStyle.fontSize = 13;
            _tabActiveStyle.normal.textColor = GameCatalog.Hex("#f7e6ea");

            _tabInactiveStyle = MakeTexturedButtonStyle(
                "hud_btn_dark",
                "hud_btn_dark_hover",
                new Color(0.11f, 0.08f, 0.13f, 0.96f),
                new Color(0.20f, 0.12f, 0.20f, 0.98f));
            _tabInactiveStyle.fontSize = 13;
            _tabInactiveStyle.normal.textColor = GameCatalog.Hex("#cec6cc");
        }

        private GUIStyle MakeTexturedButtonStyle(string normalName, string hoverName, Color fbNormal, Color fbHover)
        {
            Texture2D tn = PixelSpriteFactory.GetUiTexture(normalName);
            Texture2D th = PixelSpriteFactory.GetUiTexture(hoverName);
            if (tn == null || th == null) return MakeButtonStyle(fbNormal, fbHover);

            GUIStyle st = new GUIStyle(GUI.skin.button)
            {
                fontSize = 13,
                alignment = TextAnchor.MiddleCenter
            };
            ApplyGothicFont(st, _gothicDisplayFont, FontStyle.Bold);
            st.normal.background = tn;
            st.hover.background = th;
            st.active.background = th;
            st.border = new RectOffset(10, 10, 8, 8);
            st.normal.textColor = GameCatalog.Hex("#f5e6e8");
            st.hover.textColor = Color.white;
            st.active.textColor = Color.white;
            return st;
        }

        private GUIStyle MakeTexturedCardStyle(string texName, Color fallbackBg)
        {
            Texture2D tex = PixelSpriteFactory.GetUiTexture(texName);
            if (tex == null) return MakeBoxStyle(fallbackBg);

            GUIStyle st = new GUIStyle(GUI.skin.box);
            st.normal.background = tex;
            st.border = new RectOffset(10, 10, 10, 10);
            st.padding = new RectOffset(10, 10, 6, 6);
            st.normal.textColor = GameCatalog.Hex("#ede0d8");
            st.fontSize = 12;
            st.alignment = TextAnchor.MiddleCenter;
            ApplyGothicFont(st, _gothicBodyFont, FontStyle.Normal);
            return st;
        }

        private GUIStyle MakeBoxStyle(Color bg)
        {
            Texture2D t = PixelSpriteFactory.CreateBlankTex(2, 2);
            for (int i = 0; i < 4; i++) t.SetPixel(i % 2, i / 2, bg);
            t.Apply();
            GUIStyle st = new GUIStyle(GUI.skin.box);
            st.normal.background = t;
            st.normal.textColor = GameCatalog.Hex("#ede0d8");
            st.fontSize = 12;
            st.alignment = TextAnchor.MiddleCenter;
            st.padding = new RectOffset(8, 8, 5, 5);
            ApplyGothicFont(st, _gothicBodyFont, FontStyle.Normal);
            return st;
        }

        private GUIStyle MakeButtonStyle(Color normal, Color hover)
        {
            Texture2D tn = PixelSpriteFactory.CreateBlankTex(2, 2);
            Texture2D th = PixelSpriteFactory.CreateBlankTex(2, 2);
            for (int i = 0; i < 4; i++) { tn.SetPixel(i % 2, i / 2, normal); th.SetPixel(i % 2, i / 2, hover); }
            tn.Apply(); th.Apply();

            GUIStyle st = new GUIStyle(GUI.skin.button)
            {
                fontSize = 12,
                alignment = TextAnchor.MiddleCenter
            };
            ApplyGothicFont(st, _gothicDisplayFont, FontStyle.Bold);
            st.normal.background = tn;
            st.hover.background = th;
            st.active.background = th;
            st.normal.textColor = Color.white;
            st.hover.textColor = Color.white;
            return st;
        }
    }
}

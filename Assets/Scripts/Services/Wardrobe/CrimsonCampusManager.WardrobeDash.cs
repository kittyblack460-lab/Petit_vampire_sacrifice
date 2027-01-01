using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Onglet « Dash » de l'Armoire : choix de la chauve-souris (gothique offerte, neon a debloquer), essai avant deblocage,
    /// et apercu sur le piedestal, ou le vampire se transforme avec les vraies images du jeu.
    /// </summary>
    public partial class CrimsonCampusManager
    {
        private const int WardrobeTabCount = 6;
        private const int WardrobeDashTab = 4;
        private const float WardrobeFlapFps = 14f;

        // Apercu en boucle : vampire, cocon, envol, vol, repli, cocon
        private const float DashShowVampire = 0.9f;
        private const float DashShowCocoon = 0.12f;
        private const float DashShowBurst = 0.10f;
        private const float DashShowFlight = 2.86f; // quatre battements entiers

        private string _wardrobePreviewDashStyleId;

        private string GetEffectivePreviewDashStyleId()
        {
            return string.IsNullOrEmpty(_wardrobePreviewDashStyleId)
                ? WardrobeCatalog.ResolveDashStyle(_state).Id
                : _wardrobePreviewDashStyleId;
        }

        private int GetActiveWardrobeDashStyleIndex()
        {
            string id = GetEffectivePreviewDashStyleId();
            for (int i = 0; i < WardrobeCatalog.DashStyles.Length; i++)
                if (WardrobeCatalog.DashStyles[i].Id == id) return i;
            return 0;
        }

        private void SelectWardrobeDashStyle(int index)
        {
            if (_state == null || index < 0 || index >= WardrobeCatalog.DashStyles.Length) return;
            WardrobeDashStyleDef def = WardrobeCatalog.DashStyles[index];
            if (!WardrobeCatalog.IsDashStyleUnlocked(_state, def))
            {
                _wardrobePreviewDashStyleId = def.Id;
                RefreshWardrobeLockBanner();
                _wardrobeEquipFlash = 0.35f;
                _audio?.Play("click");
                return;
            }
            _state.wardrobeDashStyleId = def.Id;
            MarkWardrobeItemSeen(WardrobeCatalog.MakeItemKey("dash:", def.Id));
            _wardrobePreviewDashStyleId = null;
            RefreshWardrobeLockBanner();
            OnWardrobeEquipSuccess();
        }

        private List<string> CollectUnlockedDashStyles()
        {
            List<string> ids = new List<string>();
            for (int i = 0; i < WardrobeCatalog.DashStyles.Length; i++)
                if (WardrobeCatalog.IsDashStyleUnlocked(_state, WardrobeCatalog.DashStyles[i]))
                    ids.Add(WardrobeCatalog.DashStyles[i].Id);
            return ids;
        }

        private int StepWardrobeDashNavigation(int navH, int navV)
        {
            int count = WardrobeCatalog.DashStyles.Length;
            _wardrobeFocusIdx = Mathf.Clamp(_wardrobeFocusIdx, 0, count - 1);
            if (navH != 0) _wardrobeFocusIdx = (_wardrobeFocusIdx + navH + count) % count;
            return navH != 0 ? 0 : navV;
        }

        private void DrawWardrobeDashScroll(Rect viewport)
        {
            const float gap = 8f;
            float headerH = _touchMode ? 40f : 22f;
            float noteH = _touchMode ? 78f : 34f;
            int count = WardrobeCatalog.DashStyles.Length;
            float innerW = viewport.width - 4f;
            float tileW = Mathf.Floor((innerW - gap * (count - 1) - 4f) / count);
            float tileH = Mathf.Clamp(viewport.height - headerH - noteH - 14f, 96f, 226f);
            float totalH = Mathf.Min(viewport.height, headerH + tileH + noteH + 14f);

            BeginWardrobeGrid(viewport, innerW, totalH);
            _wardrobeActiveScrollVis = new Rect(_wardrobeScroll.x, _wardrobeScroll.y, innerW, viewport.height);

            string title = CrimsonLoc.Pick6("FORME DU DASH", "DASH FORM", "FORMA DEL DASH", "DASH-GESTALT", "FORMA DELLO SCATTO", "FORMA DO DASH");
            DrawWardrobeSectionHeader(new Rect(2f, 2f, innerW - 4f, headerH), title, WardrobeCatalog.ResolveDashStyle(_state).GetName());

            for (int i = 0; i < count; i++)
            {
                WardrobeDashStyleDef def = WardrobeCatalog.DashStyles[i];
                Rect tileR = new Rect(2f + i * (tileW + gap), headerH + 6f, tileW, tileH);
                bool unlocked = WardrobeCatalog.IsDashStyleUnlocked(_state, def);
                bool tryingLocked = _wardrobePreviewDashStyleId == def.Id;
                bool equipped = _state.wardrobeDashStyleId == def.Id && string.IsNullOrEmpty(_wardrobePreviewDashStyleId);
                bool unseen = WardrobeCatalog.IsItemUnseen(_state, WardrobeCatalog.MakeItemKey("dash:", def.Id));
                string lockBadge = unlocked ? "" : WardrobeCatalog.FormatBloodRequirement(def.RequiredLifetimeBlood);

                bool clicked = DrawWardrobeTileCard(tileR, def.GetName(), null, unlocked, equipped, tryingLocked,
                    false, unseen, lockBadge, 0, i, 48f);

                Rect art = new Rect(tileR.x + 6f, tileR.y + 6f, tileR.width - 12f, tileR.height - (_touchMode ? 92f : 38f));
                float scale = Mathf.Min(1.5f, art.width / 140f, art.height / 122f);
                int frame = Mathf.FloorToInt(Time.unscaledTime * WardrobeFlapFps + i * 3f) % BatDashSpriteService.FlightFrames;
                Color tint = unlocked ? Color.white : new Color(0.82f, 0.78f, 0.88f, 0.80f);
                // Les ailes montent a 111 px et descendent a 25 px sous les pieds du vampire : milieu a 43 px
                DrawWardrobeBat(def.Id, BatDashView.Front, frame, false, art.center.x, art.center.y + 43f * scale, scale, tint);
                if (clicked) SelectWardrobeDashStyle(i);
            }

            GUI.color = new Color(0.72f, 0.66f, 0.80f, 0.90f);
            GUI.Label(new Rect(6f, headerH + tileH + 10f, innerW - 12f, noteH), CrimsonLoc.Pick6(
                    "Change seulement l'apparence : la distance, la vitesse et la recharge du Dash restent les memes.",
                    "Looks only: Dash distance, speed and cooldown stay the same.",
                    "Solo cambia el aspecto: distancia, velocidad y recarga del Dash no cambian.",
                    "Nur das Aussehen aendert sich: Weite, Tempo und Abklingzeit des Dash bleiben gleich.",
                    "Cambia solo l'aspetto: distanza, velocita e ricarica dello scatto restano uguali.",
                    "Muda apenas a aparencia: distancia, velocidade e recarga do Dash continuam iguais."),
                new GUIStyle(_smallStyle) { alignment = TextAnchor.UpperCenter, fontSize = _touchMode ? 21 : 10, wordWrap = true });
            GUI.color = Color.white;
            GUI.EndScrollView();
        }

        /// <summary>Dessine une image de la chauve-souris, pieds du vampire en (x, feetY), avec son halo si elle est neon.</summary>
        private void DrawWardrobeBat(string styleId, BatDashView view, int frame, bool flip, float x, float feetY, float scale, Color tint)
        {
            bool neon = styleId == WardrobeCatalog.NeonDashStyleId;
            if (!neon)
            {
                DrawWardrobeDashSprite(BatDashSpriteService.GetBatDashSprite(view, frame), flip, x, feetY, scale, tint);
                return;
            }
            Color glow = new Color(tint.r, tint.g, tint.b, tint.a * 0.55f);
            DrawWardrobeDashSprite(NeonBatDashSpriteService.GetBatDashHalo(view, frame), flip, x, feetY, scale, glow);
            DrawWardrobeDashSprite(NeonBatDashSpriteService.GetBatDashSprite(view, frame), flip, x, feetY, scale, tint);
        }

        // Le pivot de chaque image garde le corps en place d'une image a l'autre
        private void DrawWardrobeDashSprite(Sprite sp, bool flip, float x, float feetY, float scale, Color tint)
        {
            if (sp == null || Event.current == null || Event.current.type != EventType.Repaint) return;
            float w = sp.rect.width * scale, h = sp.rect.height * scale;
            float left = flip ? x - (sp.rect.width - sp.pivot.x) * scale : x - sp.pivot.x * scale;
            GUI.color = tint;
            GUI.DrawTextureWithTexCoords(new Rect(left, feetY - (sp.rect.height - sp.pivot.y) * scale, w, h), sp.texture,
                flip ? new Rect(1f, 0f, -1f, 1f) : new Rect(0f, 0f, 1f, 1f), true);
            GUI.color = Color.white;
        }

        /// <summary>Onglet Dash : transformation en boucle sur le piedestal. Renvoie false quand c'est au vampire d'apparaitre.</summary>
        private bool TryDrawDashFormOnPedestal(float cx, float feetY, float t, float stageW)
        {
            if (_wardrobeTab != WardrobeDashTab) return false;
            string style = GetEffectivePreviewDashStyleId();
            bool neon = style == WardrobeCatalog.NeonDashStyleId;
            int dir = WardrobeDirOrder[_wardrobePreviewDir];
            BatDashView view = dir == 0 ? BatDashView.Front : (dir == 1 ? BatDashView.Back : BatDashView.Side);
            bool flip = dir == 2;
            float scale = Mathf.Min(2f, (stageW - 40f) / 140f);

            float loop = DashShowVampire + DashShowCocoon * 2f + DashShowBurst * 2f + DashShowFlight;
            float p = Mathf.Repeat(t, loop) - DashShowVampire;
            if (p < 0f) return false;

            float hover = feetY - 10f + Mathf.Sin(t * 2.8f) * 3f;
            if (p < DashShowCocoon || p >= loop - DashShowVampire - DashShowCocoon)
            {
                Sprite cocoon = neon
                    ? NeonBatDashSpriteService.GetCapeSprite(BatDashSpriteService.CapeCocoonFrame)
                    : BatDashSpriteService.GetCapeSprite(BatDashSpriteService.CapeCocoonFrame);
                DrawWardrobeDashSprite(cocoon, flip, cx, feetY, scale, Color.white);
                return true;
            }
            p -= DashShowCocoon;
            int frame;
            if (p < DashShowBurst) frame = neon ? NeonBatDashSpriteService.BurstFrame : BatDashSpriteService.BurstFrame;
            else if (p >= DashShowBurst + DashShowFlight) frame = neon ? NeonBatDashSpriteService.FoldFrame : BatDashSpriteService.FoldFrame;
            else frame = Mathf.FloorToInt((p - DashShowBurst) * WardrobeFlapFps) % BatDashSpriteService.FlightFrames;
            DrawWardrobeBat(style, view, frame, flip, cx, hover, scale, Color.white);
            return true;
        }
    }
}

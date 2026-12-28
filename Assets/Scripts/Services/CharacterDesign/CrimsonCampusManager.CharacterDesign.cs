using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Designs de test : affichage en jeu (8 images par cycle) et onglet Options "Design".
    /// </summary>
    public partial class CrimsonCampusManager
    {
        private const int DesignTabItemCount = CharacterDesignArt.ModeCount + 1; // 4 designs + Retour
        private const int DesignPreviewSlots = 7;
        private bool _designPlayerLeft;

        private void SetCharacterDesign(int mode)
        {
            CharacterDesignArt.SetMode(mode);
            RefreshPlayerSprite();
            _audio?.Play("mystery_chime");
        }

        // Les designs n'existent que de profil : de face ou de dos, on garde le dernier cote regarde
        private bool TryApplyPlayerDesign(bool isIdle)
        {
            if (_playerDir == 2) _designPlayerLeft = true;
            else if (_playerDir == 3) _designPlayerLeft = false;

            Sprite sp = CharacterDesignArt.GetVampire(
                CharacterDesignArt.Mode, _designPlayerLeft, Mathf.FloorToInt(_playerWalkTimer), isIdle);
            if (sp == null) return false;
            _playerSr.sprite = sp;
            return true;
        }

        private static void RefreshGirlSprite(GirlEntity g, bool inLove, bool walking)
        {
            if (g.Dir == 2) g.DesignLeft = true;
            else if (g.Dir == 3) g.DesignLeft = false;

            Sprite sp = CharacterDesignArt.Active
                ? CharacterDesignArt.GetGirl(CharacterDesignArt.Mode, g.Type.Index, inLove, g.DesignLeft, Mathf.FloorToInt(g.WalkTimer), !walking)
                : null;
            g.Sr.sprite = sp != null
                ? sp
                : PixelSpriteFactory.GetGirlSprite(g.Type, inLove, g.Dir, walking ? g.Frame : 0, g.Variant);
        }

        private static void ApplyEnemyDesign(EnemyEntity e)
        {
            if (!CharacterDesignArt.Active) return;
            int mode = CharacterDesignArt.Mode;
            int frame = Mathf.FloorToInt(e.WalkTimer);
            Sprite sp = null;
            if (e.Kind == EnemyKind.Exorcist) sp = CharacterDesignArt.GetPriest(mode, frame);
            else if (e.Kind == EnemyKind.Werewolf) sp = CharacterDesignArt.GetWerewolf(mode, false, frame);
            else if (e.Kind == EnemyKind.WerewolfAlpha) sp = CharacterDesignArt.GetWerewolf(mode, true, frame);
            if (sp != null) e.Sr.sprite = sp;
        }

        // Le cercle remplace la pierre ; l'ancien sceau ne revient qu'en leger reflet dore quand l'Ascension est prete
        private void UpdateAltarDesign()
        {
            if (_altarRingSr == null) return;
            bool active = CharacterDesignArt.Active;
            _altarRingSr.enabled = !active || _altarShowingAscension;
            _altarRingSr.color = active
                ? new Color(1f, 0.90f, 0.62f, 0.16f + 0.08f * Mathf.Sin(Time.time * 3f))
                : Color.white;
        }

        private Sprite GetDesignPreviewSprite(int mode, int slot, int frame)
        {
            int f4 = (frame / 2) % 4;
            GirlArchetype girl = GameCatalog.GirlTypes[0];
            switch (slot)
            {
                case 0:
                    Sprite vamp = CharacterDesignArt.GetVampire(mode, false, frame, false);
                    if (vamp != null) return vamp;
                    return PixelSpriteFactory.GetVampireSprite(
                        true, true, true, true, false, false, 3, f4, false, false, false, false, WardrobeCatalog.BuildAppearance(_state));
                case 1: return mode > 0 ? CharacterDesignArt.GetGirl(mode, 0, false, false, frame, false) : CharacterSpriteAtlas.GetGirlSprite(girl, false, 3, f4, 0);
                case 2: return mode > 0 ? CharacterDesignArt.GetGirl(mode, 0, true, false, frame, false) : CharacterSpriteAtlas.GetGirlSprite(girl, true, 3, f4, 0);
                case 3: return mode > 0 ? CharacterDesignArt.GetMorgana(mode, frame) : MorganaDuelSpriteAtlas.GetOriginalSprite(MorganaAnimPose.IdleHover, f4);
                case 4: return mode > 0 ? CharacterDesignArt.GetWerewolf(mode, false, frame) : CharacterSpriteAtlas.GetWerewolfSprite(f4, false);
                case 5: return mode > 0 ? CharacterDesignArt.GetPriest(mode, frame) : CharacterSpriteAtlas.GetExorcistSprite(f4, false);
                default: return mode > 0 ? CharacterDesignArt.GetCircle(mode, frame) : EnvironmentSpriteAtlas.GetAltarBaseSprite();
            }
        }

        private void ActivatePauseDesignItem(int idx)
        {
            if (idx >= 0 && idx < CharacterDesignArt.ModeCount) SetCharacterDesign(idx);
            else ClosePauseOptionsPage();
        }

        private void DrawPauseOptionsDesignTab(Rect r)
        {
            const float gap = 10f;
            float x = r.x + 20f;
            float w = r.width - 40f;
            float top = r.y + 92f;
            float btnY = r.yMax - 64f;
            float cardW = (w - gap * (CharacterDesignArt.ModeCount - 1)) / CharacterDesignArt.ModeCount;
            float cardH = btnY - top - 10f;
            int frame = Mathf.FloorToInt(Time.unscaledTime * 10f) % CharacterDesignArt.FrameCount;

            for (int mode = 0; mode < CharacterDesignArt.ModeCount; mode++)
            {
                Rect card = new Rect(x + mode * (cardW + gap), top, cardW, cardH);
                bool selected = CharacterDesignArt.Mode == mode;
                GUI.Box(card, GUIContent.none, _cardStyle);

                const float labelH = 32f;
                float rowH = (cardH - labelH - 14f) / 4f;
                float colW = (cardW - 12f) * 0.5f;
                for (int slot = 0; slot < DesignPreviewSlots; slot++)
                {
                    Sprite sp = GetDesignPreviewSprite(mode, slot, frame);
                    if (sp == null) continue;
                    bool circle = slot == DesignPreviewSlots - 1;
                    Rect cellR = new Rect(card.x + 6f + (circle ? 0f : (slot % 2) * colW), card.y + 4f + (slot / 2) * rowH, circle ? cardW - 12f : colW, rowH);
                    GUI.DrawTexture(cellR, sp.texture, ScaleMode.ScaleToFit, true);
                }

                Rect btn = new Rect(card.x + 6f, card.yMax - labelH - 4f, cardW - 12f, labelH);
                if (DrawPauseMenuButton("pdesign_" + mode, btn, CharacterDesignArt.GetLabel(mode), selected ? _btnGoldStyle : _btnDarkStyle, mode))
                    ActivatePauseDesignItem(mode);
                if (selected) DrawLandingStyleFocusGlow(card, GameCatalog.Hex("#f2cc72"), 0.55f);
            }

            if (DrawPauseMenuButton("pdesign_back", new Rect(x + (w - 190f) * 0.5f, btnY, 190f, 34f), T("RETOUR"), _btnRedStyle, CharacterDesignArt.ModeCount))
                ClosePauseOptionsPage();
        }
    }
}

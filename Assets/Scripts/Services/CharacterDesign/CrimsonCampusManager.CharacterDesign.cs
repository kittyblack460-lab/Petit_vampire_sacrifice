using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Designs de test : affichage en jeu (8 images par cycle) et onglet Options "Design".
    /// </summary>
    public partial class CrimsonCampusManager
    {
        // 4 designs, puis Vampire, Contour, Papier, Decor, Retour
        private const int DesignItemVampire = CharacterDesignArt.ModeCount;
        private const int DesignItemContour = DesignItemVampire + 1;
        private const int DesignItemPaper = DesignItemContour + 1;
        private const int DesignItemWorld = DesignItemPaper + 1;
        private const int DesignItemBack = DesignItemWorld + 1;
        private const int DesignTabItemCount = DesignItemBack + 1;
        private const int DesignTabRowCount = DesignTabItemCount - DesignItemVampire + 1;
        private const int DesignPreviewSlots = 7;
        private static readonly Color AscensionSealGold = new Color(1f, 0.86f, 0.52f, 1f); // sceau v2 quand l'Ascension est prete
        private bool _designPlayerLeft;

        private void SetCharacterDesign(int mode)
        {
            CharacterDesignArt.SetMode(mode);
            RefreshPlayerSprite();
            _audio?.Play("mystery_chime");
        }

        private void SetVampireLook(int look)
        {
            VampireLookArt.Set(look);
            RefreshPlayerSprite();
            LateUpdateCharacterContour();
            _audio?.Play("mystery_chime");
        }

        private const float VampireWalkSpeed = 3.5f; // en dessous (joystick a peine pousse, affaibli) : marche au lieu de course

        // Le vampire 3D se tourne dans huit directions. Les autres designs n'existent que de profil : ils gardent le dernier cote regarde
        private bool TryApplyPlayerDesign(bool isIdle)
        {
            if (_playerDir == 2) _designPlayerLeft = true;
            else if (_playerDir == 3) _designPlayerLeft = false;

            int look = VampireLookArt.Look;
            VampireDressArt.Wear(WardrobeCatalog.BuildAppearance(_state));
            if (look == VampireAnimArt.Look && _playerDiagonal != 0) _designPlayerLeft = VampireAnimArt.IsLeft(_playerDiagonal);
            // Avant l'animation 3D : sinon la pose du baiser ne serait jamais vue
            if (TryGetCharmKissPose(look, isIdle, out Sprite kissPose) && kissPose != null)
            {
                _playerSr.sprite = kissPose;
                return true;
            }
            if (look == VampireAnimArt.Look)
            {
                bool slow = _playerVelocity.sqrMagnitude < VampireWalkSpeed * VampireWalkSpeed && !IsPlayerClimbingOrDropping();
                Sprite anim = GetVampireMoveSprite(isIdle, slow);
                if (anim != null)
                {
                    _playerSr.sprite = anim;
                    return true;
                }
            }
            Sprite sp = look > 0
                ? VampireLookArt.Get(look, _designPlayerLeft, Mathf.FloorToInt(_playerWalkTimer), isIdle, isIdle && look == VampireLookArt.Cousin && IsPlayerCharming(), Time.time)
                : null;
            if (sp == null) sp = CharacterDesignArt.GetVampire(
                CharacterDesignArt.Mode, _designPlayerLeft, Mathf.FloorToInt(_playerWalkTimer), isIdle);
            if (sp == null) return false;
            _playerSr.sprite = sp;
            return true;
        }

        private void RefreshGirlSprite(GirlEntity g, bool inLove, bool walking, float followDt = -1f)
        {
            if (g.Dir == 2) g.DesignLeft = true;
            else if (g.Dir == 3) g.DesignLeft = false;

            g.Walk.Step(followDt >= 0f ? g.Mood.Follow.Position : g.Pos, 3f, 7f, 17f, followDt);
            CharmHeartEyes.Look look = CharmHeartEyes.Look.V2;
            Sprite sp = GetGirlMoodSprite(g, inLove, walking, followDt);
            bool ownBeat = sp != null; // les planches v3 dessinent deja le battement
            if (sp == null) sp = CharacterArtV2.GetGirl(g.Type.Index, inLove, g.DesignLeft, in g.Walk, walking);
            if (sp == null && CharacterDesignArt.Active)
            {
                look = (CharmHeartEyes.Look)CharacterDesignArt.Mode;
                sp = CharacterDesignArt.GetGirl(CharacterDesignArt.Mode, g.Type.Index, inLove, g.DesignLeft, Mathf.FloorToInt(g.WalkTimer), !walking);
            }
            bool left = g.DesignLeft;
            if (sp == null)
            {
                look = g.Dir >= 2 ? CharmHeartEyes.Look.OriginalSide : CharmHeartEyes.Look.Original;
                left = g.Dir == 2;
                sp = PixelSpriteFactory.GetGirlSprite(g.Type, inLove, g.Dir, walking ? g.Frame : 0, g.Variant);
            }
            // Decalage par etudiante : les coeurs ne battent pas tous ensemble
            if (inLove && !ownBeat && CharmHeartEyes.IsBeat(Time.time + (g.GetHashCode() & 1023) / 1024f)) sp = CharmHeartEyes.GetBeat(sp, look, left);
            g.Sr.sprite = sp;
        }

        private static string GetEnemyArtName(EnemyKind kind)
        {
            switch (kind)
            {
                case EnemyKind.Hunter: return "chasseur";
                case EnemyKind.HunterElite: return "chasseur_elite";
                case EnemyKind.Werewolf: return "loup";
                case EnemyKind.WerewolfAlpha: return "loup_alpha";
                case EnemyKind.PackHound: return "chien";
                case EnemyKind.Exorcist: return "exorciste";
                case EnemyKind.Varehim: return "varehim";
                case EnemyKind.WerewolfBoss: return "boss_fenrir";
                default: return null;
            }
        }

        // Recul du pied pose, en pixels par image, agrandissement du jeu compris
        private static float GetEnemyStridePx(EnemyKind kind)
        {
            switch (kind)
            {
                case EnemyKind.PackHound: return 7f;
                case EnemyKind.Werewolf: return 5f;
                case EnemyKind.WerewolfAlpha: return 5.5f;
                case EnemyKind.WerewolfBoss: return 7f;
                default: return 4f;
            }
        }

        private static float GetWolfRunStridePx(EnemyKind kind)
        {
            return kind == EnemyKind.WerewolfBoss ? 14f : (kind == EnemyKind.WerewolfAlpha ? 13.2f : 12f);
        }

        // Les loups passent au galop en chasse ; deux seuils pour ne pas hesiter entre marche et course
        private static bool UpdateWolfRunning(EnemyEntity e, float dt)
        {
            if (!IsWolfKind(e.Kind)) return false;
            if (dt <= 0f) return e.WolfRunning;
            float speed = (e.Pos - e.Walk.LastPos).magnitude / dt;
            e.WolfRunning = speed > (e.WolfRunning ? 2.6f : 3.4f);
            return e.WolfRunning;
        }

        // Images 0 a 3 pendant l'annonce (la 3 est tenue), 4 a 7 pendant le bond
        private static int GetWolfAttackFrame(EnemyEntity e)
        {
            if (e.LungeActive > 0f)
            {
                float leap = e.Kind == EnemyKind.Werewolf ? 0.55f : 0.70f;
                return 4 + Mathf.Clamp(Mathf.FloorToInt((1f - e.LungeActive / leap) * 4f), 0, 3);
            }
            if (e.TelegraphTimer > 0f)
                return Mathf.Clamp(Mathf.FloorToInt((1f - e.TelegraphTimer / Mathf.Max(e.TelegraphDuration, e.TelegraphTimer)) * 5f), 0, 3);
            return 7; // dernière image de réception quand le chronomètre du bond atteint zéro
        }

        // Six images de souffle ; les yeux ne se ferment (image 4) qu'une fois sur trois, et pas tous les loups ensemble
        private static int GetWolfIdleFrame(EnemyEntity e)
        {
            int tick = Mathf.FloorToInt(Time.time * 5.5f) + (e.GetHashCode() & 15);
            int frame = tick % 6;
            return frame == 4 && (tick / 6) % 3 != 0 ? 3 : frame;
        }

        // La couronne suit le crane, a l'avant du corps ; cachee pendant l'attaque, ou la tete bouge trop
        private static void PlaceFenrirCrown(EnemyEntity e, bool attacking, int view = -1)
        {
            if (e.PowerCrestSr == null || !e.PowerCrestSr.enabled) return;
            if (attacking) { e.PowerCrestSr.enabled = false; return; }
            float x = 30f / CharacterArtV2.FenrirPpu;
            float y = 98f / CharacterArtV2.FenrirPpu + Mathf.Sin(Time.time * 7.5f) * 0.04f;
            e.PowerCrestSr.transform.localPosition = new Vector3(view < 0 ? (e.Sr.flipX ? -x : x) : x * Mathf.Cos(view * Mathf.PI / 4f), y, 0f);
        }

        private void ApplyEnemyDesign(EnemyEntity e, bool attacking = false, float dt = -1f)
        {
            if (dt < 0f) dt = Time.deltaTime;
            e.Pose.UsesView = false;
            TrackEnemyView(e);
            if (TryApplyEnemyPose(e, dt)) return;
            if (!CharacterDesignArt.Active) return;
            string art = CharacterArtV2.Active ? GetEnemyArtName(e.Kind) : null;
            if (art != null)
            {
                bool wolf = IsWolfKind(e.Kind);
                bool running = UpdateWolfRunning(e, dt);
                e.Walk.Step(e.Pos, running ? GetWolfRunStridePx(e.Kind) : GetEnemyStridePx(e.Kind), wolf ? 9f : 7f, wolf ? 28f : 18f, dt);
                // L'attaque part toujours de sa premiere image
                e.AttackAnimTime = attacking ? e.AttackAnimTime + dt : 0f;
                int view = wolf && attacking ? DirectionalArt.Facing(e.LungeDir, e.Pose.MoveView) : e.Pose.MoveView;
                if (attacking || !e.Walk.IsStill)
                {
                    var clip = attacking ? CharacterArtV2.Anim.Attack : running ? CharacterArtV2.Anim.Run : CharacterArtV2.Anim.Walk;
                    int pose = !attacking ? e.Walk.Frame : wolf ? GetWolfAttackFrame(e) : Mathf.FloorToInt(e.AttackAnimTime / 0.07f);
                    if (ShowDirectionalEnemy(e, art, clip, pose, view, e.Kind == EnemyKind.WerewolfBoss))
                    {
                        if (e.Kind == EnemyKind.WerewolfBoss) PlaceFenrirCrown(e, attacking, view);
                        return;
                    }
                }
                if (e.Kind == EnemyKind.WerewolfBoss) PlaceFenrirCrown(e, attacking);
                Sprite v2 = attacking
                    ? CharacterArtV2.Get(art, CharacterArtV2.Anim.Attack, wolf ? GetWolfAttackFrame(e) : Mathf.FloorToInt(e.AttackAnimTime * 11f))
                    : (e.Walk.IsStill ? CharacterArtV2.Get(art, CharacterArtV2.Anim.Idle, wolf ? GetWolfIdleFrame(e) : Mathf.FloorToInt(Time.time * 5.5f)) : null);
                if (v2 == null && running) v2 = CharacterArtV2.Get(art, CharacterArtV2.Anim.Run, e.Walk.Frame);
                if (v2 == null) v2 = CharacterArtV2.Get(art, CharacterArtV2.Anim.Walk, e.Walk.Frame);
                if (v2 != null)
                {
                    e.Sr.sprite = v2;
                    return;
                }
            }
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
            bool active = CharacterDesignArt.Active && !AltarEvolutionService.UsesV2Base; // le socle v2 gagne pour tous les designs
            _altarRingSr.enabled = !active || _altarShowingAscension;
            _altarRingSr.color = active
                ? new Color(1f, 0.90f, 0.62f, 0.16f + 0.08f * Mathf.Sin(Time.time * 3f))
                : (_altarShowingAscension && EnvArtV2.WorldActive && EnvArtV2.Has("autel_sceau") ? _sacrificeShow.RedSeal(AscensionSealGold) : Color.white);
        }

        private Sprite GetDesignPreviewSprite(int mode, int slot, int frame)
        {
            int f4 = (frame / 2) % 4;
            GirlArchetype girl = GameCatalog.GirlTypes[0];
            switch (slot)
            {
                case 0:
                    Sprite dressed = VampireDressArt.GetPose(WardrobeCatalog.BuildAppearance(_state), 3, false, false, frame * 0.07f);
                    if (dressed != null) return dressed;
                    Sprite look = VampireLookArt.Get(VampireLookArt.Look, false, frame, false, false, 0f);
                    if (look != null) return look;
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
            else if (idx == DesignItemVampire) SetVampireLook(VampireLookArt.Look + 1);
            else if (idx == DesignItemContour) SetCharacterContour(CharacterContour.Style + 1, CharacterContour.Paper);
            else if (idx == DesignItemPaper) SetCharacterContour(CharacterContour.Style, CharacterContour.Paper + 1);
            else if (idx == DesignItemWorld) SetWorldArt(WorldArtSetting.Mode + 1);
            else ClosePauseOptionsPage();
        }

        private bool IsPauseDesignTabOpen() => _pausePage == PausePage.Options && _pauseOptionsTab == PauseTabDesign;

        // Haut / bas : designs, vampire, contour, papier, decor, retour
        private void MovePauseDesignFocus(int dir)
        {
            int row = _pauseFocusIdx < DesignItemVampire ? 0 : _pauseFocusIdx - DesignItemVampire + 1;
            row = (row + dir + DesignTabRowCount) % DesignTabRowCount;
            _pauseFocusIdx = row == 0 ? CharacterDesignArt.Mode : DesignItemVampire + row - 1;
        }

        // Gauche / droite : change de design, ou change le reglage de la ligne
        private void StepPauseDesignItem(int dir)
        {
            if (_pauseFocusIdx < CharacterDesignArt.ModeCount)
                _pauseFocusIdx = (_pauseFocusIdx + dir + CharacterDesignArt.ModeCount) % CharacterDesignArt.ModeCount;
            else if (_pauseFocusIdx == DesignItemVampire)
                SetVampireLook(VampireLookArt.Look + dir);
            else if (_pauseFocusIdx == DesignItemContour)
                SetCharacterContour(CharacterContour.Style + dir, CharacterContour.Paper);
            else if (_pauseFocusIdx == DesignItemPaper)
                SetCharacterContour(CharacterContour.Style, CharacterContour.Paper + dir);
            else if (_pauseFocusIdx == DesignItemWorld)
                SetWorldArt(WorldArtSetting.Mode + dir);
        }

        // Ligne "< reglage >" : renvoie -1, +1, ou 0 si rien n'est clique
        private int DrawDesignStepper(string id, Rect r, string label, bool on, int item)
        {
            const float arrowW = 38f;
            int step = 0;
            if (DrawPauseMenuButton("pdesign_" + id + "_prev", new Rect(r.x, r.y, arrowW, r.height), "<", _btnDarkStyle, item)) step = -1;
            if (DrawPauseMenuButton("pdesign_" + id, new Rect(r.x + arrowW + 4f, r.y, r.width - arrowW * 2f - 8f, r.height), label, on ? _btnGoldStyle : _btnDarkStyle, item)) step = 1;
            if (DrawPauseMenuButton("pdesign_" + id + "_next", new Rect(r.xMax - arrowW, r.y, arrowW, r.height), ">", _btnDarkStyle, item)) step = 1;
            return step;
        }

        private void DrawPauseOptionsDesignTab(Rect r)
        {
            const float gap = 10f;
            float x = r.x + 20f;
            float w = r.width - 40f;
            float top = r.y + 92f;
            float btnY = r.yMax - 64f;
            float cardW = (w - gap * (CharacterDesignArt.ModeCount - 1)) / CharacterDesignArt.ModeCount;
            float rowY = btnY - 38f; // Contour et Papier
            float vampY = rowY - 36f; // Vampire
            float cardH = vampY - top - 8f;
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
                    bool circle = slot == DesignPreviewSlots - 1;
                    if (!circle) sp = CharacterContour.Resolve(sp, slot == 0, selected && frame >= 4 ? 1 : 0);
                    if (sp == null) continue;
                    Rect cellR = new Rect(card.x + 6f + (circle ? 0f : (slot % 2) * colW), card.y + 4f + (slot / 2) * rowH, circle ? cardW - 12f : colW, rowH);
                    GUI.DrawTexture(cellR, sp.texture, ScaleMode.ScaleToFit, true);
                }

                Rect btn = new Rect(card.x + 6f, card.yMax - labelH - 4f, cardW - 12f, labelH);
                if (DrawPauseMenuButton("pdesign_" + mode, btn, CharacterDesignArt.GetLabel(mode), selected ? _btnGoldStyle : _btnDarkStyle, mode))
                    ActivatePauseDesignItem(mode);
                if (selected) DrawLandingStyleFocusGlow(card, GameCatalog.Hex("#f2cc72"), 0.55f);
            }

            // Vampire : celui du design, ou une des 7 variations
            int look = VampireLookArt.Look;
            string vampLbl = CrimsonLoc.Pick6("VAMPIRE", "VAMPIRE", "VAMPIRO", "VAMPIR", "VAMPIRO", "VAMPIRO") + " : " + VampireLookArt.GetLabel(look);
            int vampStep = DrawDesignStepper("vamp", new Rect(x, vampY, w, 32f), vampLbl, look > 0, DesignItemVampire);
            if (vampStep != 0) SetVampireLook(look + vampStep);

            // Contour a gauche, papier a droite, chacun avec ses fleches
            float halfW = (w - gap) * 0.5f;
            int style = CharacterContour.Style;
            int paper = CharacterContour.Paper;
            string contourLbl = CrimsonLoc.Pick6("CONTOUR", "OUTLINE", "CONTORNO", "KONTUR", "CONTORNO", "CONTORNO") + " : " + CharacterContour.GetLabel(style);
            int step = DrawDesignStepper("contour", new Rect(x, rowY, halfW, 32f), contourLbl, style > 0, DesignItemContour);
            if (step != 0) SetCharacterContour(style + step, paper);
            string paperLbl = CrimsonLoc.Pick6("PAPIER", "PAPER", "PAPEL", "PAPIER", "CARTA", "PAPEL") + " : " + CharacterContour.GetPaperLabel(paper);
            step = DrawDesignStepper("paper", new Rect(x + halfW + gap, rowY, halfW, 32f), paperLbl, paper > 0, DesignItemPaper);
            if (step != 0) SetCharacterContour(style, paper + step);

            // Decor de la carte a gauche, retour a droite
            int world = WorldArtSetting.Mode;
            step = DrawDesignStepper("world", new Rect(x, btnY, halfW, 34f), WorldArtSetting.GetLabel(world), world > 0, DesignItemWorld);
            if (step != 0) SetWorldArt(world + step);

            if (DrawPauseMenuButton("pdesign_back", new Rect(x + halfW + gap + (halfW - 190f) * 0.5f, btnY, 190f, 34f), T("RETOUR"), _btnRedStyle, DesignItemBack))
                ClosePauseOptionsPage();
        }
    }
}

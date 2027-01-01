using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Habillage du Dash : la cape se referme, la chauve-souris vole, la cape se rouvre derriere le vampire.
    /// Deux apparences au choix dans l'Armoire : gothique ici, neon dans CrimsonCampusManager.DashFormNeon.cs.
    /// Purement visuel : tout se joue pendant le dash ou en surimpression, sans toucher au deplacement ni a la duree.
    /// </summary>
    public partial class CrimsonCampusManager
    {
        // Depart : cape refermee, cocon, ailes qui jaillissent. Arrivee : ailes repliees, cocon.
        private const float DashCloseEnd = 0.020f;
        private const float DashCocoonEnd = 0.037f;
        private const float DashBurstEnd = 0.056f;
        private const float DashFoldLeft = 0.036f;
        private const float DashCocoonLeft = 0.0185f;
        private const float DashCapeOpenTime = 0.20f;
        private const int DashWarmBatch = 6;

        // Un battement complet, puis le plane en fleche, puis l'amorce du suivant
        private const float DashBeatTime = 0.19f;
        private static readonly int[] DashBeat = { 1, 2, 3, 4, 6, 8, 10, 10, 11, 11, 4 };

        private SpriteRenderer _dashCapeSr; // cape devant ou derriere le vampire, ombre au sol pendant le vol
        private float _dashCapeTimer;
        private bool _dashFormLeft;
        private int _dashContourWarm = -1;
        private int _dashContourStyle = -1;

        private readonly DashVeil _dashVeil = new DashVeil();
        private int _dashPose = -1; // image de la chauve-souris affichee, -1 hors du vol

        private bool IsNeonDashEquipped()
        {
            return WardrobeCatalog.ResolveDashStyle(_state).Id == WardrobeCatalog.NeonDashStyleId;
        }

        /// <summary>A appeler au depart d'un dash, avant tout effet : le style ne change jamais en plein vol.</summary>
        private void SyncDashStyle()
        {
            DashStyle.Neon = IsNeonDashEquipped();
        }

        private void BeginDashForm()
        {
            if (Mathf.Abs(_dashDir.x) > Mathf.Abs(_dashDir.y)) _playerDir = _dashDir.x > 0f ? 3 : 2;
            else _playerDir = _dashDir.y > 0f ? 1 : 0;
            SetPlayerDiagonal(_dashDir);
            _dashFormLeft = _dashDir.x < -0.1f || (_dashDir.x < 0.1f && _designPlayerLeft);
            _dashCapeTimer = 0f;
            _dashPose = -1;
            _dashVeil.Clear();
            ClearNeonDash();
            // Tant que le contour d'une pose n'est pas calcule, montrer la pose brute plutot que l'ancienne image du vampire
            if (_playerSr != null) ContourLast.Remove(_playerSr);
            if (_dashCapeSr != null) ContourLast.Remove(_dashCapeSr);
        }

        private void EndDashForm()
        {
            _dashCapeTimer = DashCapeOpenTime;
        }

        private void ResetDashFormState()
        {
            _dashCapeTimer = 0f;
            _dashPose = -1;
            _dashVeil.Clear();
            if (_dashCapeSr != null) _dashCapeSr.enabled = false;
            ClearNeonDash();
        }

        /// <summary>Renvoie false quand il faut encore dessiner le vampire (la cape se referme sur lui).</summary>
        private bool TryApplyDashFormSprite(bool invisible)
        {
            if (DashStyle.Neon) return TryApplyNeonDashSprite(invisible);

            float elapsed = Mathf.Max(0f, _dashTotalDuration - _dashTimer);
            if (elapsed < DashCloseEnd) return false;

            Sprite sp;
            _dashPose = -1;
            if (elapsed < DashCocoonEnd || _dashTimer < DashCocoonLeft)
            {
                sp = BatDashSpriteService.GetCapeSprite(BatDashSpriteService.CapeCocoonFrame);
            }
            else
            {
                int frame;
                if (elapsed < DashBurstEnd) frame = BatDashSpriteService.BurstFrame;
                else if (_dashTimer < DashFoldLeft) frame = BatDashSpriteService.FoldFrame;
                else frame = GetDashFlightFrame(elapsed);
                sp = BatDashSpriteService.GetBatDashSprite(GetDashView(), frame);
                _dashPose = frame;
            }
            if (sp == null) return false;

            _playerSr.sprite = sp;
            _playerSr.flipX = _dashFormLeft;
            _playerSr.color = invisible ? GetEtherealInvisPlayerTint() : Color.white;
            return true;
        }

        // Nombre entier de battements, quelle que soit la duree du dash
        private int GetDashFlightFrame(float elapsed)
        {
            float flight = Mathf.Max(0.02f, _dashTotalDuration - DashFoldLeft - DashBurstEnd);
            int beats = Mathf.Max(1, Mathf.RoundToInt(flight / DashBeatTime));
            int step = Mathf.FloorToInt((elapsed - DashBurstEnd) / flight * beats * DashBeat.Length + 0.01f);
            return DashBeat[Mathf.Max(0, step) % DashBeat.Length];
        }

        // Second Dash : la cape est amethyste comme la chauve-souris
        private Sprite GetDashTinted(Sprite sp)
        {
            return _secondDashLook && sp != null ? VfxDoubleDashSprites.GetAmethyst(sp, DashStyle.Neon) : sp;
        }

        private BatDashView GetDashView()
        {
            if (Mathf.Abs(_dashDir.y) < 0.78f) return BatDashView.Side;
            return _dashDir.y > 0f ? BatDashView.Back : BatDashView.Front;
        }

        // De cote, elle pointe vers sa direction ; de face ou de dos, elle se penche un peu dans le virage
        private float GetDashTilt()
        {
            if (GetDashView() != BatDashView.Side) return -_dashDir.x * 14f;
            float slope = Mathf.Atan2(_dashDir.y, Mathf.Abs(_dashDir.x)) * Mathf.Rad2Deg;
            float tilt = slope * 0.55f - (DashStyle.Neon ? 4f : 7f);
            return _dashFormLeft ? -tilt : tilt;
        }

        private bool IsDashFormHidden()
        {
            return _isDead
                || _playerSr == null
                || !_playerSr.enabled
                || IsPlayerClimbingOrDropping()
                || IsAscensionAnimActive()
                || IsVictorySequenceActive()
                || IsMorganaIntroLocked();
        }

        // Appele avec le temps du joueur : tout se fige avec lui en pause
        private void UpdateDashForm(float dt)
        {
            if (_dashCapeTimer > 0f) _dashCapeTimer = Mathf.Max(0f, _dashCapeTimer - dt);

            _dashVeil.Tick(dt);
            _dashTubeClock += dt;
            if (DashStyle.Neon) return;
            if (_dashTimer > 0f) _capeMotion.DashFlying();
            if (_dashTimer <= 0f || _dashPose < 0 || _playerGo == null || _secondDashLook) return;
            if (!CrimsonVfxSettings.DecorativeFxEnabled || IsPlayerInvisible()) return;
            Transform tr = _playerSr.transform;
            _dashVeil.Add(
                tr.TransformPoint(new Vector3(0f, BatDashSpriteService.BodyHeight, 0f)),
                tr.TransformPoint(GetDashWingTip(false)),
                tr.TransformPoint(GetDashWingTip(true)));
        }

        private Vector3 GetDashWingTip(bool right)
        {
            Vector2 tip = BatDashSpriteService.GetWingTip(GetDashView(), _dashPose, right);
            return new Vector3(_dashFormLeft ? -tip.x : tip.x, tip.y, 0f);
        }

        private void LateUpdateDashForm()
        {
            if (IsNeonDashEquipped()) WarmNeonDashSprites();
            else WarmDashContours();
            if (_playerGo == null || _playerSr == null) return;
            if (IsDashFormHidden())
            {
                ResetDashFormState();
                return;
            }
            if (DashStyle.Neon)
            {
                LateUpdateNeonDash();
                return;
            }
            // Contour pas encore pret : la pose brute vaut mieux qu'une image figee
            if (_dashTimer > 0f) ContourLast.Remove(_playerSr);
            DrawDashCape();
            _dashVeil.Draw(_playerGo.transform.parent, _playerSr.sortingOrder - 3);
        }

        private void DrawDashCape()
        {
            bool dashing = _dashTimer > 0f;
            // Invisible : seul le contour turquoise doit rester, pas de cape rouge
            if ((!dashing && _dashCapeTimer <= 0f) || IsPlayerInvisible())
            {
                if (_dashCapeSr != null) _dashCapeSr.enabled = false;
                return;
            }
            if (_dashCapeSr == null) _dashCapeSr = CreateDashRenderer("DashCape");

            Transform tr = _dashCapeSr.transform;
            _dashCapeSr.enabled = true;
            _dashCapeSr.flipX = _dashFormLeft;
            _dashCapeSr.color = _playerSr.color;

            if (dashing && _dashTotalDuration - _dashTimer >= DashCloseEnd)
            {
                // En vol : seule l'ombre reste au sol, bien a plat
                _dashCapeSr.sprite = BatDashSpriteService.GetShadowSprite();
                _dashCapeSr.sortingOrder = _playerSr.sortingOrder - 1;
                tr.rotation = Quaternion.identity;
                tr.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
                return;
            }

            tr.localPosition = Vector3.zero;
            tr.localRotation = Quaternion.identity;
            if (dashing)
            {
                _dashCapeSr.sprite = GetDashTinted(BatDashSpriteService.GetCapeSprite(BatDashSpriteService.CapeCloseFrame));
                _dashCapeSr.sortingOrder = _playerSr.sortingOrder + 1;
            }
            else
            {
                float t = 1f - _dashCapeTimer / DashCapeOpenTime;
                int frame = t < 0.26f ? 0 : (t < 0.52f ? 1 : (t < 0.78f ? 2 : 3));
                _dashCapeSr.flipX = _designPlayerLeft;
                _dashCapeSr.sprite = GetDashTinted(BatDashSpriteService.GetCapeSprite(frame));
                _dashCapeSr.sortingOrder = _playerSr.sortingOrder - 1;
            }
            ApplyContour(_dashCapeSr, true);
        }

        private SpriteRenderer CreateDashRenderer(string objName)
        {
            GameObject go = new GameObject(objName);
            go.transform.SetParent(_playerSr.transform, false);
            return go.AddComponent<SpriteRenderer>();
        }

        // Le contour se calcule en parallele : le preparer des que le Dash est debloque, une pose apres l'autre
        private void WarmDashContours()
        {
            int style = CharacterContour.Style * 100 + CharacterContour.Paper;
            if (style != _dashContourStyle)
            {
                _dashContourStyle = style;
                _dashContourWarm = 0;
            }
            const int poses = BatDashSpriteService.CapeFrames + BatDashSpriteService.FormFrames * 3;
            int total = HasDoubleDash() ? poses * 2 : poses; // la seconde moitie est amethyste
            if (_dashContourWarm >= total || !CharacterContour.Active || !IsDashUnlocked()) return;

            // Quelques poses d'avance seulement, pour ne pas occuper tous les coeurs
            bool allReady = true;
            for (int i = _dashContourWarm; i < Mathf.Min(total, _dashContourWarm + DashWarmBatch); i++)
            {
                int pose = i % poses;
                int form = pose - BatDashSpriteService.CapeFrames;
                Sprite sp = form < 0
                    ? BatDashSpriteService.GetCapeSprite(pose)
                    : BatDashSpriteService.GetBatDashSprite((BatDashView)(form / BatDashSpriteService.FormFrames), form % BatDashSpriteService.FormFrames);
                if (sp == null) continue;
                if (i >= poses) sp = VfxDoubleDashSprites.GetAmethyst(sp, false);
                CharacterContour.Resolve(sp, true, GetContourMood(), out bool pending);
                if (pending) allReady = false;
            }
            if (allReady) _dashContourWarm = Mathf.Min(total, _dashContourWarm + DashWarmBatch);
        }
    }
}

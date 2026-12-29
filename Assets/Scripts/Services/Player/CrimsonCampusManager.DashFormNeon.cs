using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Style neon du Dash (Armoire du Chateau) : chauve-souris dessinee par ses tubes, halo, et traits de lumiere aux bouts d'ailes.
    /// Memes temps que le style gothique, donc meme dash : seule l'apparence change.
    /// </summary>
    public partial class CrimsonCampusManager
    {
        private const float DashFlapFps = 48f;        // un grand battement complet par dash
        private const float DashHaloAlpha = 0.85f;
        private const float DashCapeShift = 6f / BatDashSpriteService.Ppu; // le dos du vampire n'est pas au centre de sa case
        private const int DashNeonPoses = NeonBatDashSpriteService.FormFrames * 3 + BatDashSpriteService.CapeFrames;
        // Lumiere laissee dans l'air a chaque image du battement : forte a la descente, eteinte quand l'aile se replie
        private static readonly float[] DashTubePower = { 0.45f, 0.75f, 1f, 1f, 1f, 0.6f, 0.1f, 0f, 0f, 0.15f, 0.25f, 0f };

        private SpriteRenderer _dashHaloSr; // lumiere douce autour des tubes
        private bool _dashNeonShown;        // le vampire a laisse place au cocon ou a la chauve-souris
        private int _dashNeonFrame;         // image de vol affichee, -1 = cocon
        private int _dashTubeFrame = -1;
        private float _dashTubeClock;
        private int _dashNeonWarm;
        private readonly DashNeonTubes _dashTubes = new DashNeonTubes();

        private void ClearNeonDash()
        {
            _dashNeonShown = false;
            _dashTubeFrame = -1;
            _dashTubes.Clear();
            if (_dashHaloSr != null) _dashHaloSr.enabled = false;
        }

        private void LateUpdateNeonDash()
        {
            if (_dashTimer <= 0f) _dashNeonShown = false;
            DrawNeonDashCape();
            DrawNeonDashTubes();
        }

        /// <summary>Renvoie false quand il faut encore dessiner le vampire (la cape se referme sur lui).</summary>
        private bool TryApplyNeonDashSprite(bool invisible)
        {
            _dashNeonShown = false;
            float elapsed = Mathf.Max(0f, _dashTotalDuration - _dashTimer);
            if (elapsed < DashCloseEnd) return false;

            int frame = -1;
            if (elapsed >= DashCocoonEnd && _dashTimer >= DashCocoonLeft)
            {
                if (elapsed < DashBurstEnd) frame = NeonBatDashSpriteService.BurstFrame;
                else if (_dashTimer < DashFoldLeft) frame = NeonBatDashSpriteService.FoldFrame;
                else frame = Mathf.FloorToInt((elapsed - DashBurstEnd) * DashFlapFps) % NeonBatDashSpriteService.FlightFrames;
            }
            Sprite sp = frame < 0
                ? NeonBatDashSpriteService.GetCapeSprite(BatDashSpriteService.CapeCocoonFrame)
                : NeonBatDashSpriteService.GetBatDashSprite(GetDashView(), frame);
            if (sp == null) return false;

            _dashNeonFrame = frame;
            _dashNeonShown = true;
            _playerSr.sprite = sp;
            _playerSr.flipX = _dashFormLeft;
            _playerSr.color = invisible ? GetEtherealInvisPlayerTint() : Color.white;
            return true;
        }

        // Le contour du personnage recouvrirait les tubes de lumiere. Invisible, il reste : c'est lui qu'on voit.
        private bool IsDashNeonShown()
        {
            return DashStyle.Neon && _dashNeonShown && !IsPlayerInvisible();
        }

        private void DrawNeonDashCape()
        {
            bool dashing = _dashTimer > 0f;
            // Invisible : seul le contour turquoise doit rester, pas de cape rouge ni de neon
            if ((!dashing && _dashCapeTimer <= 0f) || IsPlayerInvisible())
            {
                if (_dashCapeSr != null) _dashCapeSr.enabled = false;
                if (_dashHaloSr != null) _dashHaloSr.enabled = false;
                return;
            }
            if (_dashCapeSr == null) _dashCapeSr = CreateDashRenderer("DashCape");

            Transform tr = _dashCapeSr.transform;
            _dashCapeSr.enabled = true;
            _dashCapeSr.flipX = _dashFormLeft;
            _dashCapeSr.color = _playerSr.color;

            if (_dashNeonShown)
            {
                // En vol : seule l'ombre reste au sol, bien a plat
                _dashCapeSr.sprite = BatDashSpriteService.GetShadowSprite();
                _dashCapeSr.sortingOrder = _playerSr.sortingOrder - 1;
                tr.rotation = Quaternion.identity;
                tr.position = new Vector3(_playerPos.x, _playerPos.y, 0f);
                DrawNeonDashHalo(_dashNeonFrame < 0
                    ? NeonBatDashSpriteService.GetCapeHalo(BatDashSpriteService.CapeCocoonFrame)
                    : NeonBatDashSpriteService.GetBatDashHalo(GetDashView(), _dashNeonFrame), _dashFormLeft);
                return;
            }

            tr.localPosition = Vector3.zero;
            tr.localRotation = Quaternion.identity;
            int frame = BatDashSpriteService.CapeCloseFrame;
            if (dashing)
            {
                _dashCapeSr.sortingOrder = _playerSr.sortingOrder + 1;
            }
            else
            {
                float t = 1f - _dashCapeTimer / DashCapeOpenTime;
                frame = t < 0.24f ? 0 : (t < 0.50f ? 1 : (t < 0.78f ? 2 : 3));
                _dashCapeSr.flipX = _designPlayerLeft;
                tr.localPosition = new Vector3(_designPlayerLeft ? -DashCapeShift : DashCapeShift, 0f, 0f);
                _dashCapeSr.sortingOrder = _playerSr.sortingOrder - 1;
            }
            _dashCapeSr.sprite = GetDashTinted(NeonBatDashSpriteService.GetCapeSprite(frame));
            DrawNeonDashHalo(NeonBatDashSpriteService.GetCapeHalo(frame), _dashCapeSr.flipX);
        }

        private void DrawNeonDashHalo(Sprite halo, bool flip)
        {
            if (_dashHaloSr == null)
            {
                _dashHaloSr = CreateDashRenderer("DashHalo");
                CrimsonHdrMaterials.ApplyGlow(_dashHaloSr);
            }
            _dashHaloSr.enabled = halo != null && CrimsonVfxSettings.DecorativeFxEnabled;
            if (!_dashHaloSr.enabled) return;
            _dashHaloSr.sprite = GetDashTinted(halo);
            _dashHaloSr.flipX = flip;
            _dashHaloSr.transform.localPosition = _dashNeonShown ? Vector3.zero : _dashCapeSr.transform.localPosition;
            _dashHaloSr.color = new Color(1f, 1f, 1f, DashHaloAlpha);
            _dashHaloSr.sortingOrder = _playerSr.sortingOrder - 2;
        }

        // Les tubes partent des bouts d'ailes de l'image affichee, avec l'inclinaison et l'etirement du moment
        private void DrawNeonDashTubes()
        {
            if (IsDashNeonShown() && _dashNeonFrame >= 0 && !_secondDashLook && CrimsonVfxSettings.DecorativeFxEnabled)
            {
                bool newPose = _dashNeonFrame != _dashTubeFrame;
                _dashTubeFrame = _dashNeonFrame;
                for (int s = 0; s < DashNeonTubes.Strands; s++)
                {
                    Vector2 a = DashNeonAnchors.Get(GetDashView(), _dashNeonFrame, s);
                    Vector3 local = new Vector3(_dashFormLeft ? -a.x : a.x, a.y + NeonBatDashSpriteService.BodyRise, 0f) / BatDashSpriteService.Ppu;
                    _dashTubes.Push(s, _playerGo.transform.TransformPoint(local), _dashDir, _dashTubeClock, DashTubePower[_dashNeonFrame], newPose);
                }
            }
            if (_dashTubes.Alive) _dashTubes.Draw(_playerGo.transform.parent, _dashTubeClock, _playerSr.sortingOrder - 3);
        }

        // Une image par rafraichissement des que le Dash est debloque : rien a decouper ni a recolorer pendant le dash
        private void WarmNeonDashSprites()
        {
            int total = HasDoubleDash() ? DashNeonPoses * 2 : DashNeonPoses;
            if (_dashNeonWarm >= total || !IsDashUnlocked()) return;
            int pose = _dashNeonWarm % DashNeonPoses;
            int form = pose - BatDashSpriteService.CapeFrames;
            BatDashView view = (BatDashView)(Mathf.Max(0, form) / NeonBatDashSpriteService.FormFrames);
            int frame = Mathf.Max(0, form) % NeonBatDashSpriteService.FormFrames;
            Sprite sp = form < 0 ? NeonBatDashSpriteService.GetCapeSprite(pose) : NeonBatDashSpriteService.GetBatDashSprite(view, frame);
            Sprite halo = form < 0 ? NeonBatDashSpriteService.GetCapeHalo(pose) : NeonBatDashSpriteService.GetBatDashHalo(view, frame);
            if (_dashNeonWarm >= DashNeonPoses)
            {
                VfxDoubleDashSprites.GetAmethyst(sp, true);
                VfxDoubleDashSprites.GetAmethyst(halo, true);
            }
            _dashNeonWarm++;
        }
    }
}

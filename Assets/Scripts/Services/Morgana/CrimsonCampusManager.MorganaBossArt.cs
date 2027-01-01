using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // =====================================================================
        // POSES DE BOSS (design Ameliore) : planche design_b_morgana_boss.png
        // Lignes : 0 flottement, 1 attaque, 2 blessee, 3 eveillee, 4 defaite, 5 attaque eveillee
        // Les autres designs gardent leur dessin ; seules les hauteurs changent ici.
        // =====================================================================
        private const float MorganaTransHurtSec = 0.85f; // elle encaisse avant de s'elever
        private float _morganaOcclusionFade = 1f;

        private bool MorganaUsesBossArt => MorganaDuelSpriteAtlas.HasBossArt;

        private float GetMorganaHeadHeight() => MorganaUsesBossArt ? (_morganaDuelPhase >= 3 ? 5.35f : 4.75f) : 2.50f;
        private float GetMorganaChestHeight() => MorganaUsesBossArt ? 2.05f : 0.85f;

        private float GetMorganaBaseScale()
        {
            if (MorganaUsesBossArt)
                return _morganaDuelPhase >= 3 ? 1.26f : (_morganaDuelPhase == 2 ? 1.18f : 1.12f);
            return _morganaDuelPhase >= 3 ? 1.50f : (_morganaDuelPhase == 2 ? 1.38f : 1.30f);
        }

        private int _morganaView;
        private static readonly Vector2[] StaffOffsets =
        {
            new Vector2(27.22f, 65.11f), new Vector2(23.07f, 67.75f), new Vector2(19.37f, 69.6f), new Vector2(16.92f, 70.55f),
            new Vector2(30.56f, 63.24f), new Vector2(27.65f, 65.62f), new Vector2(25.06f, 67.28f), new Vector2(23.35f, 68.17f),
            new Vector2(29.66f, 62.55f), new Vector2(27.6f, 64.98f), new Vector2(25.77f, 66.69f), new Vector2(24.57f, 67.62f),
            new Vector2(-30.71f, 62.01f), new Vector2(-27.04f, 63.97f), new Vector2(-23.78f, 65.26f), new Vector2(-21.63f, 65.91f),
            new Vector2(-27.22f, 61.27f), new Vector2(-23.07f, 63.92f), new Vector2(-19.37f, 65.77f), new Vector2(-16.92f, 66.71f),
            new Vector2(-30.56f, 63.14f), new Vector2(-27.65f, 65.01f), new Vector2(-25.06f, 66.22f), new Vector2(-23.35f, 66.82f),
            new Vector2(-29.66f, 63.83f), new Vector2(-27.6f, 65.64f), new Vector2(-25.77f, 66.8f), new Vector2(-24.57f, 67.37f),
            new Vector2(-33.29f, 63.56f), new Vector2(-31.11f, 65.38f), new Vector2(-29.17f, 66.54f), new Vector2(-27.89f, 67.11f)
        };

        // La salve éventail garde sa visée verrouillée, même si le joueur passe derrière.
        private int MorganaFacing()
        {
            if (_morganaPreShootKind == MorganaPreShootKind.OrbFan)
                _morganaView = DirectionalArt.Facing(new Vector2(Mathf.Cos(_morganaPreShootAimAngle), Mathf.Sin(_morganaPreShootAimAngle)));
            else if (IsMorganaPreShooting() || _morganaCastPoseTimer <= 0f)
                _morganaView = DirectionalArt.Facing(_playerPos - _morganaPos, _morganaView, true);
            return _morganaView;
        }

        // Bout du baton : la ou nait l'attaque
        private Vector2 GetMorganaStaffTip()
        {
            if (CharacterArtV2.Active && _morganaMode == MorganaMode.DuelActive && _morganaAntagGo != null)
            {
                Vector2 tip = StaffOffsets[MorganaFacing() * 4 + GetMorganaPreShootAnimFrame()];
                return _morganaAntagGo.transform.TransformPoint((Vector3)(tip / DirectionalArt.MorganaPpu));
            }
            float side = _playerPos.x < _morganaPos.x ? -1f : 1f;
            if (!MorganaUsesBossArt) return _morganaPos + new Vector2(0.75f * side, 1.85f);
            return _morganaPos + new Vector2(1.35f * side, 3.9f);
        }

        private Sprite GetMorganaDuelSprite(out bool directional)
        {
            directional = false;
            MorganaAnimPose pose = GetCurrentMorganaAnimPose();
            bool awakened = _morganaDuelPhase >= 3;
            if (!MorganaUsesBossArt)
                return MorganaDuelSpriteAtlas.GetSprite(pose, pose == MorganaAnimPose.PreShootWindup ? GetMorganaPreShootAnimFrame() : _morganaAnimFrame, awakened);

            // Les scènes, l'impact subi et la dissolution conservent leurs planches dédiées.
            if (CharacterArtV2.Active && _morganaMode == MorganaMode.DuelActive && pose != MorganaAnimPose.HitStagger)
            {
                CharacterArtV2.Anim clip = CharacterArtV2.Anim.Fly;
                int index = _morganaAnimFrame;
                if (pose == MorganaAnimPose.PreShootWindup)
                {
                    clip = CharacterArtV2.Anim.Windup;
                    index = GetMorganaPreShootAnimFrame();
                }
                else if (pose == MorganaAnimPose.SpellCast)
                {
                    clip = CharacterArtV2.Anim.Cast;
                    index = _morganaCastPoseTimer > 0.40f ? 0 : _morganaCastPoseTimer > 0.24f ? 1 : _morganaCastPoseTimer > 0.11f ? 2 : 3;
                }
                Sprite cast = DirectionalArt.Get("morgana", clip, index, MorganaFacing(), awakened: awakened);
                if (cast != null) { directional = true; return cast; }
            }

            int loop = Mathf.FloorToInt(_morganaAnimT * 9f) & 7;
            int calmRow = awakened ? 3 : 0;
            int castRow = awakened ? 5 : 1;
            switch (pose)
            {
                case MorganaAnimPose.DefeatDissolve:
                    return MorganaDuelSpriteAtlas.GetBossSprite(4, GetMorganaDefeatFrame());
                case MorganaAnimPose.HitStagger:
                    return MorganaDuelSpriteAtlas.GetBossSprite(2, loop);
                case MorganaAnimPose.PreShootWindup:
                    return MorganaDuelSpriteAtlas.GetBossSprite(castRow, GetMorganaPreShootAnimFrame());
                case MorganaAnimPose.SpellCast:
                    if (_morganaMode == MorganaMode.PhaseTransition)
                    {
                        // Elle s'eleve en chargeant, puis se revele quand l'onde part
                        if (_morganaTransitionBurstDone) return MorganaDuelSpriteAtlas.GetBossSprite(calmRow, loop);
                        float charge = (_morganaModeElapsed - MorganaTransHurtSec) / Mathf.Max(0.1f, _morganaTransitionDuration * 0.5f - MorganaTransHurtSec);
                        return MorganaDuelSpriteAtlas.GetBossSprite(1, Mathf.Clamp(Mathf.FloorToInt(charge * 4f), 0, 3));
                    }
                    if (_morganaMode == MorganaMode.DuelIntro)
                    {
                        float since = _morganaModeElapsed - 7.6f;
                        if (since < 0f) return MorganaDuelSpriteAtlas.GetBossSprite(1, 3);
                        return since < 0.6f
                            ? MorganaDuelSpriteAtlas.GetBossSprite(1, 4 + Mathf.Min(3, Mathf.FloorToInt(since / 0.15f)))
                            : MorganaDuelSpriteAtlas.GetBossSprite(0, loop);
                    }
                    int release = _morganaCastPoseTimer > 0.40f ? 4 : (_morganaCastPoseTimer > 0.24f ? 5 : (_morganaCastPoseTimer > 0.11f ? 6 : 7));
                    return MorganaDuelSpriteAtlas.GetBossSprite(castRow, release);
                default:
                    return MorganaDuelSpriteAtlas.GetBossSprite(calmRow, loop);
            }
        }

        // Elle est grande : quand elle passe devant le joueur, elle devient translucide
        private float UpdateMorganaOcclusionFade(float dt)
        {
            Vector2 d = _playerPos - _morganaPos;
            bool hides = MorganaUsesBossArt && _morganaMode == MorganaMode.DuelActive && Mathf.Abs(d.x) < 1.9f && d.y > 0f && d.y < 4.6f;
            _morganaOcclusionFade = Mathf.MoveTowards(_morganaOcclusionFade, hides ? 0.45f : 1f, dt * 4f);
            return _morganaOcclusionFade;
        }

        private int GetMorganaDefeatFrame()
        {
            float t = _morganaModeElapsed;
            if (t < 0.55f) return 0;
            if (t < 0.95f) return 1;
            if (t < 1.45f) return 2;
            if (t < 2.15f) return 3;
            if (t < 2.60f) return 4;
            if (t < 3.05f) return 5;
            return t < 3.50f ? 6 : 7;
        }
    }
}

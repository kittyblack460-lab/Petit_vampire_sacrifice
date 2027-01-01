using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        // La vague précède l'ouverture des ailes. La marge au-delà du dernier rang
        // intercepte les retardataires avant qu'ils ne puissent traverser la scène.
        private const float AscCrowdLimit = 6.8f;
        private bool InAscensionClearing(Vector2 pos) => IsAscensionAnimActive()
            && (pos - _ascOriginPos).sqrMagnitude <= AscCrowdLimit * AscCrowdLimit;

        private void UpdateAscensionCrowd(float dt)
        {
            // Même horloge que le vampire, y compris si un pouvoir ralentit le monde.
            float wave = _ascPhase == AscensionAnimPhase.Levitate
                ? Mathf.SmoothStep(0f, 1f, _ascPhaseTimer / 0.68f) : 1f;
            for (int i = 0; i < _followers.Count; i++)
                StepAsideForAscension(_followers[i], true, i, wave, dt);
            for (int i = 0; i < _roamingGirls.Count; i++)
                StepAsideForAscension(_roamingGirls[i], false, i + 41, wave, dt);
            for (int i = 0; i < _enemies.Count; i++)
            {
                EnemyEntity e = _enemies[i];
                if (e == null || e.Go == null || !InAscensionClearing(e.Pos)) continue;
                Vector2 delta = MoveOutOfAscension(ref e.Pos, i + 83, 5.55f, 0.5f, wave, dt);
                e.TelegraphTimer = e.LungeActive = 0f;
                ResetEnemyPatternState(e);
                e.Go.transform.position = e.Pos;
                e.Sr.sortingOrder = Mathf.RoundToInt(-e.Pos.y * 100f);
                ApplyEnemyTreePose(e, delta.sqrMagnitude > 0.000001f, dt);
                e.Sr.flipX = EnemyFacesLeft(e, delta.sqrMagnitude > 0.000001f ? delta.x < 0f : e.Pos.x > _ascOriginPos.x);
                SetAscensionCrowdOpacity(e.Sr, e.Pos, wave);
                TickEnemySpotlightRig(e, dt, false, 0f);
            }
        }

        private void StepAsideForAscension(GirlEntity g, bool following, int index, float wave, float dt)
        {
            if (g == null || g.Go == null || !InAscensionClearing(g.Pos)) return;
            Vector2 delta = MoveOutOfAscension(ref g.Pos, index, 4.65f,
                following ? FollowerNavPad : RoamingGirlNavPad, wave, dt);
            g.Moving = delta.sqrMagnitude > 0.000001f;
            Vector2 facing = g.Moving ? delta : _ascOriginPos - g.Pos;
            g.Dir = Mathf.Abs(facing.x) > Mathf.Abs(facing.y)
                ? (facing.x > 0f ? 3 : 2) : (facing.y > 0f ? 1 : 0);
            if (g.Moving) g.WalkTimer += dt * 12f;
            g.Frame = Mathf.FloorToInt(g.WalkTimer) % 4;
            g.Go.transform.position = g.Pos;
            g.Sr.sortingOrder = Mathf.RoundToInt(-g.Pos.y * 100f);
            if (g.BarBgSr != null) g.BarBgSr.enabled = false;
            if (g.BarFillSr != null) g.BarFillSr.enabled = false;
            RefreshGirlSprite(g, following, g.Moving);
            SetAscensionCrowdOpacity(g.Sr, g.Pos, wave);
        }

        private void SetAscensionCrowdOpacity(SpriteRenderer sprite, Vector2 pos, float wave)
        {
            // Dans une impasse, respecter le mur et estomper le personnage coincé.
            float dist = (pos - _ascOriginPos).sqrMagnitude;
            Color tint = sprite.color;
            tint.a = Mathf.Lerp(1f, 0.12f, Mathf.InverseLerp(0.7f, 1f, wave)
                * Mathf.InverseLerp(4.5f * 4.5f, 3f * 3f, dist));
            sprite.color = tint;
        }

        private Vector2 MoveOutOfAscension(ref Vector2 pos, int index, float radius, float pad, float wave, float dt)
        {
            Vector2 from = pos;
            Vector2 radial = pos - _ascOriginPos;
            float dist = radial.magnitude;
            float target = (radius + (index % 3) * 0.43f) * wave;
            if (dist >= target || dt <= 0f) return Vector2.zero;
            // Angle d'or pour séparer même les personnages superposés au vampire.
            Vector2 dir = dist > 0.001f ? radial / dist
                : new Vector2(Mathf.Cos(index * 2.399963f), Mathf.Sin(index * 2.399963f));
            MoveGirlSafely(ref pos, dir, 14f, Mathf.Min(dt, (target - dist) / 14f), pad, false, out _);
            return pos - from;
        }
    }
}

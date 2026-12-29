using UnityEngine;

namespace CrimsonCampus
{
    public partial class CampusAtmosphereController
    {
        private AtmosphereDoubleDashVfx _doubleDash;

        /// <summary>Traine, nuee et images fantomes amethyste du second Dash. L'effet suit le joueur puis s'eteint seul.</summary>
        internal void BeginDoubleDash(Transform player, SpriteRenderer playerSr, Vector2 dir, float duration, bool calm)
        {
            if (!CrimsonVfxSettings.DecorativeFxEnabled || player == null || playerSr == null) return;
            EnsureDoubleDash().Begin(player, playerSr, dir, duration, calm);
        }

        /// <summary>Image de chauve-souris du moment (avant contour) : modele des images fantomes.</summary>
        internal void SetDoubleDashPose(Sprite raw)
        {
            if (_doubleDash != null) _doubleDash.SetPose(raw);
        }

        /// <summary>Petit signe discret : la seconde charge est revenue.</summary>
        internal void SpawnDoubleDashReady(Transform player, SpriteRenderer playerSr)
        {
            if (!CrimsonVfxSettings.DecorativeFxEnabled || player == null || playerSr == null) return;
            EnsureDoubleDash().SpawnReady(player, playerSr);
        }

        private AtmosphereDoubleDashVfx EnsureDoubleDash()
        {
            _ctx.Host = transform;
            _ctx.EnsureContainers();
            if (_doubleDash == null)
            {
                _doubleDash = gameObject.AddComponent<AtmosphereDoubleDashVfx>();
                _doubleDash.Setup(_ctx, _transient);
            }
            return _doubleDash;
        }
    }
}

using UnityEngine;

namespace CrimsonCampus
{
    public partial class CampusAtmosphereController
    {
        private AtmosphereAscensionVfx _ascensionVfx;

        /// <summary>Montee : le sang du sol est aspire vers le vampire (strength : 0 au depart, 1 en haut).</summary>
        internal void SpawnBloodAscensionGather(Vector2 feet, float strength) => EnsureAscensionVfx()?.SpawnGather(feet, strength);

        /// <summary>Ses ailes de sang s'ouvrent d'un coup.</summary>
        internal void SpawnBloodWingsBurst(Vector2 heart) => EnsureAscensionVfx()?.SpawnWingsBurst(heart);

        /// <summary>Chauves-souris qui tournent au loin pendant qu'il plane.</summary>
        internal void SpawnBloodAscensionSwarm(Vector2 heart) => EnsureAscensionVfx()?.SpawnSwarm(heart);

        /// <summary>Il se disperse en nuee.</summary>
        internal void SpawnBloodAscensionDissolve(Vector2 heart) => EnsureAscensionVfx()?.SpawnDissolve(heart);

        // null si le joueur a coupe les effets
        private AtmosphereAscensionVfx EnsureAscensionVfx()
        {
            if (!CrimsonVfxSettings.DecorativeFxEnabled) return null;
            _ctx.Host = transform;
            _ctx.EnsureContainers();
            return _ascensionVfx ??= new AtmosphereAscensionVfx(_ctx, _transient);
        }
    }
}

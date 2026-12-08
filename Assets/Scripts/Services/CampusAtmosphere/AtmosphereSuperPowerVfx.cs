using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Super-power VFX recipes (Ethereal Invisibility, Chrono Slow-Mo, Glacial Freeze)
    /// built on top of pooled AtmosphereTransientFx (zero-GC).
    /// Split into partial files per power: .Invis.cs, .SlowMo.cs, .Freeze.cs.
    /// </summary>
    internal sealed partial class AtmosphereSuperPowerVfx
    {
        private readonly AtmosphereContext _ctx;
        private readonly AtmosphereTransientFx _fx;

        public AtmosphereSuperPowerVfx(AtmosphereContext ctx, AtmosphereTransientFx fx)
        {
            _ctx = ctx;
            _fx = fx;
        }
    }
}

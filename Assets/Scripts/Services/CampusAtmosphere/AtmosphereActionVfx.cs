using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Combat / charm / ritual one-shot VFX recipes built on top of AtmosphereTransientFx. Thin facade over cohesive sub-services.</summary>
    internal sealed class AtmosphereActionVfx
    {
        private readonly AtmosphereMovementVfx _movement;
        private readonly AtmosphereCharmVfx _charm;
        private readonly AtmosphereRitualVfx _ritual;
        private readonly AtmosphereCombatVfx _combat;

        public AtmosphereActionVfx(AtmosphereContext ctx, AtmosphereTransientFx fx)
        {
            _movement = new AtmosphereMovementVfx(ctx, fx);
            _charm = new AtmosphereCharmVfx(ctx, fx);
            _ritual = new AtmosphereRitualVfx(ctx, fx);
            _combat = new AtmosphereCombatVfx(ctx, fx);
        }

        public void SpawnFootstepDust(Vector2 pos, Color tint) => _movement.SpawnFootstepDust(pos, tint);

        public void SpawnCharmSparkle(Vector2 pos) => _charm.SpawnCharmSparkle(pos);

        public void SpawnCharmBurst(Vector2 pos, Color accentColor) => _charm.SpawnCharmBurst(pos, accentColor);

        public void SpawnWinkWave(Vector2 pos, float maxRadius) => _charm.SpawnWinkWave(pos, maxRadius);

        public void SpawnDashBurst(Vector2 pos, Vector2 dashDir, bool isStart) => _movement.SpawnDashBurst(pos, dashDir, isStart);

        public void SpawnSacrificeClimax(Vector2 center, int count, bool atAltar) => _ritual.SpawnSacrificeClimax(center, count, atAltar);

        public void SpawnEnemyCue(Vector2 pos, Vector2 dir, bool isHunter) => _combat.SpawnEnemyCue(pos, dir, isHunter);

        public void SpawnPerfectDodgeBurst(Vector2 pos) => _combat.SpawnPerfectDodgeBurst(pos);

        public void SpawnBloodShieldShatter(Vector2 pos) => _combat.SpawnBloodShieldShatter(pos);

        public void SpawnFangBiteImpact(Vector2 pos) => _ritual.SpawnFangBiteImpact(pos);

        public void SpawnAscensionClimax(Vector2 pos) => _ritual.SpawnAscensionClimax(pos);

        public void SpawnUpgradeBurst(Vector2 pos) => _ritual.SpawnUpgradeBurst(pos);
    }
}

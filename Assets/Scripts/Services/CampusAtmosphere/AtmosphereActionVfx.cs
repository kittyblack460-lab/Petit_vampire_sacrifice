using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Combat / charm / ritual one-shot VFX recipes built on top of AtmosphereTransientFx. Thin facade over cohesive sub-services.</summary>
    internal sealed partial class AtmosphereActionVfx
    {
        private readonly AtmosphereContext _ctx;
        private readonly AtmosphereTransientFx _fx;
        private readonly AtmosphereMovementVfx _movement;
        private readonly AtmosphereCharmVfx _charm;
        private readonly AtmosphereRitualVfx _ritual;
        private readonly AtmosphereCombatVfx _combat;
        private readonly AtmosphereSuperPowerVfx _superPower;

        public AtmosphereActionVfx(AtmosphereContext ctx, AtmosphereTransientFx fx)
        {
            _ctx = ctx;
            _fx = fx;
            _movement = new AtmosphereMovementVfx(ctx, fx);
            _charm = new AtmosphereCharmVfx(ctx, fx);
            _ritual = new AtmosphereRitualVfx(ctx, fx);
            _combat = new AtmosphereCombatVfx(ctx, fx);
            _superPower = new AtmosphereSuperPowerVfx(ctx, fx);
        }

        public void SpawnFootstepDust(Vector2 pos, Color tint) => _movement.SpawnFootstepDust(pos, tint);

        public void SpawnCharmSparkle(Vector2 pos) => _charm.SpawnCharmSparkle(pos);

        public void SpawnCharmBurst(Transform girl, Vector2 feet, int count, float delay) => _charm.SpawnCharmBurst(girl, feet, count, delay);

        public void SpawnCharmKiss(Transform player, Vector2 feet, bool left, float delay) => _charm.SpawnKiss(player, feet, left, delay);

        public void UpdateCharm(float dt) => _charm.Update(dt);

        public void ClearCharm() => _charm.Clear();

        public void SpawnWinkWave(Vector2 pos, float maxRadius) => _charm.SpawnWinkWave(pos, maxRadius);

        public void SpawnDashBurst(Vector2 pos, Vector2 dashDir, bool isStart) => _movement.SpawnDashBurst(pos, dashDir, isStart);

        public void SpawnSacrificeClimax(Vector2 center, int count, bool atAltar, bool calmSingleColor = false) => _ritual.SpawnSacrificeClimax(center, count, atAltar, calmSingleColor);

        public void SpawnEnemyCue(Vector2 pos, Vector2 dir, bool isHunter) => _combat.SpawnEnemyCue(pos, dir, isHunter);

        public void SpawnPerfectDodgeBurst(Vector2 pos) => _combat.SpawnPerfectDodgeBurst(pos);

        public void SpawnBloodShieldShatter(Vector2 pos) => _combat.SpawnBloodShieldShatter(pos);

        public void SpawnFangBiteImpact(Vector2 pos) => _ritual.SpawnFangBiteImpact(pos);

        public void SpawnAscensionClimax(Vector2 pos) => _ritual.SpawnAscensionClimax(pos);

        public void SpawnUpgradeBurst(Vector2 pos) => _ritual.SpawnUpgradeBurst(pos);

        public void SpawnChronoWave(Vector2 center, bool isEnter) => _superPower.SpawnChronoWave(center, isEnter);

        public void SpawnChronoAmbientMote(Vector2 pos) => _superPower.SpawnChronoAmbientMote(pos);

        public void SpawnFrostWave(Vector2 center) => _superPower.SpawnFrostWave(center);

        public void SpawnFrostCrystalImpact(Vector2 pos, bool isBoss = false) => _superPower.SpawnFrostCrystalImpact(pos, isBoss);

        public void SpawnFrostCrackChip(Vector2 pos, int count = 2) => _superPower.SpawnFrostCrackChip(pos, count);

        public void SpawnFrostCrystalFlake(Vector2 pos, bool nearPlayer = false) => _superPower.SpawnFrostCrystalFlake(pos, nearPlayer);

        public void SpawnIceShardsBurst(Vector2 pos, int count = 10, bool includeRing = true) => _superPower.SpawnIceShardsBurst(pos, count, includeRing);
    }
}

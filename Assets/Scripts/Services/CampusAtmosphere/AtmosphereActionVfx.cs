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
        private readonly AtmosphereSuperPowerVfx _superPower;

        public AtmosphereActionVfx(AtmosphereContext ctx, AtmosphereTransientFx fx)
        {
            _movement = new AtmosphereMovementVfx(ctx, fx);
            _charm = new AtmosphereCharmVfx(ctx, fx);
            _ritual = new AtmosphereRitualVfx(ctx, fx);
            _combat = new AtmosphereCombatVfx(ctx, fx);
            _superPower = new AtmosphereSuperPowerVfx(ctx, fx);
        }

        public void SpawnFootstepDust(Vector2 pos, Color tint) => _movement.SpawnFootstepDust(pos, tint);

        public void SpawnCharmSparkle(Vector2 pos) => _charm.SpawnCharmSparkle(pos);

        public void SpawnCharmBurst(Vector2 pos, Color accentColor) => _charm.SpawnCharmBurst(pos, accentColor);

        public void SpawnWinkWave(Vector2 pos, float maxRadius) => _charm.SpawnWinkWave(pos, maxRadius);

        public void SpawnDashBurst(Vector2 pos, Vector2 dashDir, bool isStart) => _movement.SpawnDashBurst(pos, dashDir, isStart);

        public void SpawnSacrificeClimax(Vector2 center, int count, bool atAltar, bool calmSingleColor = false) => _ritual.SpawnSacrificeClimax(center, count, atAltar, calmSingleColor);

        public void SpawnEnemyCue(Vector2 pos, Vector2 dir, bool isHunter) => _combat.SpawnEnemyCue(pos, dir, isHunter);

        public void SpawnPerfectDodgeBurst(Vector2 pos) => _combat.SpawnPerfectDodgeBurst(pos);

        public void SpawnBloodShieldShatter(Vector2 pos) => _combat.SpawnBloodShieldShatter(pos);

        public void SpawnFangBiteImpact(Vector2 pos) => _ritual.SpawnFangBiteImpact(pos);

        public void SpawnAscensionClimax(Vector2 pos) => _ritual.SpawnAscensionClimax(pos);

        public void SpawnUpgradeBurst(Vector2 pos) => _ritual.SpawnUpgradeBurst(pos);

        public void SpawnInvisMistWisp(Vector2 pos, Color tint) => _superPower.SpawnInvisMistWisp(pos, tint);

        public void SpawnInvisDecoyFade(Sprite sprite, Vector3 worldPos, bool flipX) => _superPower.SpawnInvisDecoyFade(sprite, worldPos, flipX);

        public void SpawnInvisRematerializeConverge(Vector2 targetPos) => _superPower.SpawnInvisRematerializeConverge(targetPos);

        public void SpawnInvisExitBurst(Vector2 pos) => _superPower.SpawnInvisExitBurst(pos);

        public void SpawnConfusionCue(Vector2 pos) => _superPower.SpawnConfusionCue(pos);

        public void SpawnChronoWave(Vector2 center, bool isEnter) => _superPower.SpawnChronoWave(center, isEnter);

        public void SpawnChronoAmbientMote(Vector2 pos) => _superPower.SpawnChronoAmbientMote(pos);

        public void SpawnChronoGhostTrail(Sprite sprite, Vector3 worldPos, bool flipX, bool isProjectile = false)
            => _superPower.SpawnChronoGhostTrail(sprite, worldPos, flipX, isProjectile);

        public void SpawnFrostWave(Vector2 center) => _superPower.SpawnFrostWave(center);

        public void SpawnFrostCrystalImpact(Vector2 pos, bool isBoss = false) => _superPower.SpawnFrostCrystalImpact(pos, isBoss);

        public void SpawnFrostCrackChip(Vector2 pos, int count = 2) => _superPower.SpawnFrostCrackChip(pos, count);

        public void SpawnFrostCrystalFlake(Vector2 pos, bool nearPlayer = false) => _superPower.SpawnFrostCrystalFlake(pos, nearPlayer);

        public void SpawnIceShardsBurst(Vector2 pos, int count = 10, bool includeRing = true) => _superPower.SpawnIceShardsBurst(pos, count, includeRing);
    }
}

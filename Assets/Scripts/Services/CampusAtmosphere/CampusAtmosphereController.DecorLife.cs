using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Decor qui reagit, map v2 : brume basse, herbe couchee, feuilles du dash. Rien ne bloque, rien ne touche aux regles.</summary>
    public partial class CampusAtmosphereController
    {
        private const int MaxDecorMovers = 40;
        private readonly DecorMover[] _decorMovers = new DecorMover[MaxDecorMovers];
        private readonly CampusLowMist _lowMist = new CampusLowMist();
        private readonly AtmosphereLeafWake _leafWake = new AtmosphereLeafWake();
        private int _decorMoverCount;
        private bool _decorLife;

        internal void BeginDecorMovers() => _decorMoverCount = 0;

        internal void AddDecorMover(Vector2 feet, bool vampire, bool enemy)
        {
            if (_decorMoverCount < MaxDecorMovers)
                _decorMovers[_decorMoverCount++] = new DecorMover { Pos = feet, IsVampire = vampire, IsEnemy = enemy };
        }

        /// <summary>A chaque image, dash ou non : les feuilles des arbres proches suivent le vampire.</summary>
        internal void StirDashLeaves(bool dashing, Vector2 pos, Vector2 dir)
        {
            if (dashing && _decorLife && CrimsonVfxSettings.DecorativeFxEnabled) _leafWake.StirDash(pos, dir);
            else _leafWake.EndDash();
        }

        private void SetDecorLifeEnabled(bool enabled)
        {
            _decorLife = enabled;
            _wildlife.Leaves = _leafWake;
            ResetDecorLife();
        }

        private void TickDecorLife(float dt, Vector2 camera, Vector2 viewHalf, in AtmosphereFrameState frame)
        {
            _ambient.DuelMist = frame.MorganaDuelActive;
            if (!_decorLife) return;
            CampusMeadow.Tick(dt, camera, viewHalf, _decorMovers, _decorMoverCount);
            _lowMist.Tick(dt, camera, viewHalf, _decorMovers, _decorMoverCount, _ctx.BloodMoonBlend, _weather.CurrentRainDensity, frame.MorganaDuelActive);
            Vector2 vampire = _decorMoverCount > 0 && _decorMovers[0].IsVampire ? _decorMovers[0].Pos : new Vector2(-1000f, -1000f);
            _leafWake.Tick(dt, transform, camera, viewHalf, vampire, _ctx.BloodMoonBlend);
        }

        /// <summary>Nouvelle run ou nouvelle carte : ni feuille en l'air, ni sillage, ni herbe couchee.</summary>
        internal void ResetDecorLife()
        {
            _decorMoverCount = 0;
            _leafWake.Clear();
            _lowMist.Reset();
            CampusMeadow.Rest();
            _wildlife.Rest();
        }

        private void ClearDecorWorld()
        {
            ResetDecorLife();
            CampusMeadow.Clear();
        }

        private void DisposeDecorLife()
        {
            CampusMeadow.Clear();
            _lowMist.Dispose();
            _leafWake.Dispose();
        }
    }
}

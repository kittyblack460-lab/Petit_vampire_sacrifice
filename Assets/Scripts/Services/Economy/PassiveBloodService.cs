namespace CrimsonCampus
{
    /// <summary>Dime passive de sang : accumule et verse par ticks de 0.5s.</summary>
    public static class PassiveBloodService
    {
        /// <summary>Retourne true si un gain a ete verse a l'etat (effet visuel a declencher).</summary>
        public static bool Tick(SaveState state, double bloodMultiplier, ref double accum, ref float tickTimer, float dt)
        {
            double perSec = CrimsonBalance.CalcPassiveBloodPerSec(state, bloodMultiplier);
            if (perSec <= 0.0)
            {
                accum = 0.0;
                tickTimer = 0f;
                return false;
            }

            accum += perSec * dt;
            tickTimer += dt;
            if (tickTimer < 0.5f) return false;
            tickTimer -= 0.5f;
            if (accum <= 0.0) return false;

            double gain = accum;
            accum = 0.0;
            state.blood += gain;
            state.runBlood += gain;
            state.lifetimeBlood += gain;
            if (state.runBlood > state.bestRunBlood) state.bestRunBlood = state.runBlood;
            return true;
        }
    }
}

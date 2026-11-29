namespace CrimsonCampus
{
    /// <summary>Short, punchy alert texts and sounds tied to enemy spawn / despawn.</summary>
    public static class EnemyAnnouncements
    {
        public static string LostTrackToast(bool isElite, bool isHunter, bool isAlpha)
        {
            if (isElite) return CrimsonLoc.Pick("INQUISITEUR SEME", "INQUISITOR LOST", "INQUISIDOR PERDIDO");
            if (isHunter) return CrimsonLoc.Pick("CHASSEUR SEME", "HUNTER LOST", "CAZADOR PERDIDO");
            if (isAlpha) return CrimsonLoc.Pick("ALPHA RETIRE", "ALPHA RETREATED", "ALFA RETIRADO");
            return CrimsonLoc.Pick("LOUP RETIRE", "WOLF RETREATED", "LOBO RETIRADO");
        }

        public static void GetSpawnAlert(bool isElite, bool isHunter, bool isAlpha, out string sound, out string toast)
        {
            if (isElite)
            {
                sound = "hunter_alert";
                toast = CrimsonLoc.Pick("INQUISITEUR !", "INQUISITOR!", "INQUISIDOR!");
            }
            else if (isHunter)
            {
                sound = "hunter_alert";
                toast = CrimsonLoc.Pick("CHASSEUR !", "HUNTER!", "CAZADOR!");
            }
            else if (isAlpha)
            {
                sound = "alpha_howl";
                toast = CrimsonLoc.Pick("LOUP ALPHA !", "ALPHA WOLF!", "LOBO ALFA!");
            }
            else
            {
                sound = "wolf_howl";
                toast = CrimsonLoc.Pick("LOUP-GAROU !", "WEREWOLF!", "HOMBRE LOBO!");
            }
        }
    }
}

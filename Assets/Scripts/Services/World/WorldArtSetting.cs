using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Decor de la carte principale : 0 = original, 1 = v2. Les cartes NG+ ne changent pas.</summary>
    internal static class WorldArtSetting
    {
        internal const int ModeCount = 2;
        private const int DefaultMode = 1; // la v2 par defaut ; l'originale reste au choix dans Options > Design
        private const string PrefKey = "cc_map_art";
        private static int _mode = -1;

        internal static int Mode
        {
            get
            {
#if UNITY_EDITOR
                // Demos du Mac mini : tools/mini_unity.sh morgana_demo v2
                if (_mode < 0 && System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-mapV2") >= 0) _mode = 1;
#endif
                if (_mode < 0) _mode = Mathf.Clamp(PlayerPrefs.GetInt(PrefKey, DefaultMode), 0, ModeCount - 1);
                return _mode;
            }
        }

        internal static bool IsV2 => Mode == 1;

        internal static void SetMode(int mode, bool persist = true)
        {
            _mode = ((mode % ModeCount) + ModeCount) % ModeCount;
            if (!persist) return;
            PlayerPrefs.SetInt(PrefKey, _mode);
            PlayerPrefs.Save();
        }

        internal static string GetLabel(int mode)
        {
            return CrimsonLoc.Pick6("DECOR", "SCENERY", "DECORADO", "KULISSE", "SCENARIO", "CENARIO") + " : "
                + (mode == 1 ? "V3" : CrimsonLoc.Pick6("ORIGINAL", "ORIGINAL", "ORIGINAL", "ORIGINAL", "ORIGINALE", "ORIGINAL"));
        }
    }
}

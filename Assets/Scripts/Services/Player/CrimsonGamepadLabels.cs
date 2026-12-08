namespace CrimsonCampus
{
    /// <summary>
    /// Libelles de touches adaptes a la manette active (Xbox, DualSense/PlayStation, Steam Deck, generique).
    /// Zero emoji : texte ASCII/francais garanti lisible dans toutes les polices gothiques.
    /// </summary>
    public static class CrimsonGamepadLabels
    {
        public static string Confirm()
        {
            return CrimsonGamepad.IsPlayStation
                ? CrimsonLoc.Pick("CROIX", "CROSS", "CRUZ")
                : "A";
        }

        public static string Cancel()
        {
            return CrimsonGamepad.IsPlayStation
                ? CrimsonLoc.Pick("ROND", "CIRCLE", "CIRC")
                : "B";
        }

        public static string CancelShort()
        {
            return CrimsonGamepad.IsPlayStation ? "O" : "B";
        }

        public static string West()
        {
            return CrimsonGamepad.IsPlayStation
                ? CrimsonLoc.Pick("CARRE", "SQR", "CUAD")
                : "X";
        }

        public static string North()
        {
            return CrimsonGamepad.IsPlayStation ? "TRI" : "Y";
        }

        public static string LeftBumper() => (CrimsonGamepad.IsPlayStation || CrimsonGamepad.IsSteamDeck) ? "L1" : "LB";
        public static string RightBumper() => (CrimsonGamepad.IsPlayStation || CrimsonGamepad.IsSteamDeck) ? "R1" : "RB";
        public static string LeftTrigger() => (CrimsonGamepad.IsPlayStation || CrimsonGamepad.IsSteamDeck) ? "L2" : "LT";
        public static string RightTrigger() => (CrimsonGamepad.IsPlayStation || CrimsonGamepad.IsSteamDeck) ? "R2" : "RT";

        public static string SelectShort()
        {
            return CrimsonGamepad.IsPlayStation ? "PAD" : "VIEW";
        }

        public static string SelectLong()
        {
            return CrimsonGamepad.IsPlayStation
                ? CrimsonLoc.Pick("PAVE TACTILE", "TOUCHPAD", "PANEL TACTIL")
                : "VIEW";
        }

        public static string StartShort()
        {
            return CrimsonGamepad.IsPlayStation ? "OPT" : "MENU";
        }

        public static string StartLong()
        {
            return CrimsonGamepad.IsPlayStation ? "OPTIONS" : "MENU";
        }

        public static string GetActionHint(string actionKey, bool usingGamepad)
        {
            bool ps = CrimsonGamepad.IsPlayStation;
            bool deck = CrimsonGamepad.IsSteamDeck;
            switch (actionKey)
            {
                case "dash":
                    return usingGamepad ? (ps ? "O/L1" : (deck ? "B/L1" : "B/LB")) : "SHF";
                case "wink":
                    return usingGamepad ? Confirm() : CrimsonLoc.Pick("ESP", "SPC", "ESP");
                case "sacrifice":
                    return usingGamepad ? North() : "F";
                case "super":
                    return usingGamepad ? West() : "X";
                case "grimoire":
                    return usingGamepad ? SelectShort() : "B";
                case "interact":
                    return usingGamepad ? Confirm() : "E";
                case "offer":
                    return usingGamepad ? North() : "G";
                default:
                    return "";
            }
        }
    }
}

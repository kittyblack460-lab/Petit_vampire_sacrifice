using UnityEngine;

namespace CrimsonCampus
{
    public enum InputPromptProfile
    {
        KeyboardMouse = 0,
        Xbox = 1,
        PlayStation = 2,
        SteamDeck = 3
    }

    public enum KeyboardMoveLayout
    {
        AzertyZqsd = 0,
        QwertyWasd = 1,
        Arrows = 2
    }

    /// <summary>
    /// Resolution unifiee du profil d'affichage des touches (Clavier/Souris, Xbox, PlayStation, Steam Deck)
    /// et detection dynamique de la disposition clavier (ZQSD, WASD, Fleches).
    /// Zero emoji : texte ASCII/francais uniquement.
    /// </summary>
    public static class CrimsonInputPrompt
    {
        private static bool _keyboardLayoutOverridden;
        private static KeyboardMoveLayout _activeKeyboardLayout = KeyboardMoveLayout.AzertyZqsd;

        public static KeyboardMoveLayout ActiveKeyboardLayout
        {
            get
            {
                if (!_keyboardLayoutOverridden)
                    return GetLocaleDefaultKeyboardLayout();
                return _activeKeyboardLayout;
            }
        }

        private static KeyboardMoveLayout GetLocaleDefaultKeyboardLayout()
        {
            return CrimsonLoc.Language == 0
                ? KeyboardMoveLayout.AzertyZqsd
                : KeyboardMoveLayout.QwertyWasd;
        }

        public static void SampleKeyboardLayout()
        {
            if (Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.DownArrow) ||
                Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.RightArrow))
            {
                _activeKeyboardLayout = KeyboardMoveLayout.Arrows;
                _keyboardLayoutOverridden = true;
                return;
            }

            if (Input.GetKey(KeyCode.Z) || Input.GetKey(KeyCode.Q))
            {
                _activeKeyboardLayout = KeyboardMoveLayout.AzertyZqsd;
                _keyboardLayoutOverridden = true;
                return;
            }

            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.A))
            {
                _activeKeyboardLayout = KeyboardMoveLayout.QwertyWasd;
                _keyboardLayoutOverridden = true;
                return;
            }

            if (ActiveKeyboardLayout == KeyboardMoveLayout.Arrows &&
                (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.D)))
            {
                _activeKeyboardLayout = GetLocaleDefaultKeyboardLayout();
                _keyboardLayoutOverridden = false;
            }
        }

        public static InputPromptProfile Resolve(bool usingGamepad, int previewOverride = 0)
        {
            if (previewOverride == 1) return InputPromptProfile.Xbox;
            if (previewOverride == 2) return InputPromptProfile.PlayStation;
            if (previewOverride == 3) return InputPromptProfile.SteamDeck;

            if (!usingGamepad)
                return InputPromptProfile.KeyboardMouse;

            return ResolveGamepadOnly(0);
        }

        public static InputPromptProfile ResolveGamepadOnly(int previewOverride = 0)
        {
            if (previewOverride == 1) return InputPromptProfile.Xbox;
            if (previewOverride == 2) return InputPromptProfile.PlayStation;
            if (previewOverride == 3) return InputPromptProfile.SteamDeck;

            if (CrimsonGamepad.Family == GamepadFamily.PlayStation)
                return InputPromptProfile.PlayStation;

            if (CrimsonGamepad.Family == GamepadFamily.SteamDeck)
                return InputPromptProfile.SteamDeck;

            if (!CrimsonGamepad.IsConnected && CrimsonSteamDeck.IsSteamDeck)
                return InputPromptProfile.SteamDeck;

            return InputPromptProfile.Xbox;
        }

        public static string GetDisplayName(InputPromptProfile profile)
        {
            switch (profile)
            {
                case InputPromptProfile.KeyboardMouse:
                    return CrimsonLoc.Pick("Clavier / Souris", "Keyboard / Mouse", "Teclado / Raton");
                case InputPromptProfile.PlayStation:
                    return CrimsonLoc.Pick("Manette PlayStation", "PlayStation Controller", "Mando PlayStation");
                case InputPromptProfile.SteamDeck:
                    return "Steam Deck";
                case InputPromptProfile.Xbox:
                default:
                    return CrimsonLoc.Pick("Manette Xbox", "Xbox Controller", "Mando Xbox");
            }
        }

        public static string GetShortTag(InputPromptProfile profile)
        {
            switch (profile)
            {
                case InputPromptProfile.KeyboardMouse:
                    return CrimsonLoc.Pick("CLAVIER", "KB/M", "TECLADO");
                case InputPromptProfile.PlayStation:
                    return "PS";
                case InputPromptProfile.SteamDeck:
                    return "DECK";
                case InputPromptProfile.Xbox:
                default:
                    return "XBOX";
            }
        }
    }
}

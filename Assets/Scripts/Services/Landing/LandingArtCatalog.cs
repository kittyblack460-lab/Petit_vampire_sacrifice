using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Authoritative asset loader, reference metrics (1024x550), and coordinate mapping
    /// for the pixel-exact "Vampire Ascension" landing screen.
    /// </summary>
    public static class LandingArtCatalog
    {
        public readonly struct DripAnchor
        {
            public readonly string Letter;
            public readonly float X;
            public readonly float Y;

            public DripAnchor(string letter, float x, float y)
            {
                Letter = letter;
                X = x;
                Y = y;
            }
        }

        public readonly struct CharacterSpec
        {
            public readonly string Id;
            public readonly float OrigX;
            public readonly float OrigY;
            public readonly float OrigW;
            public readonly float OrigH;
            public readonly float FrameW;
            public readonly float FrameH;
            public readonly float PadX;
            public readonly float PadY;
            public readonly float CenterX;
            public readonly float FootY;

            public CharacterSpec(
                string id,
                float origX, float origY, float origW, float origH,
                float frameW, float frameH, float padX, float padY,
                float centerX, float footY)
            {
                Id = id;
                OrigX = origX;
                OrigY = origY;
                OrigW = origW;
                OrigH = origH;
                FrameW = frameW;
                FrameH = frameH;
                PadX = padX;
                PadY = padY;
                CenterX = centerX;
                FootY = footY;
            }
        }

        public const float RefW = 1024f;
        public const float RefH = 550f;
        public const float TargetAspect = RefW / RefH;
        public const float AspectFillTolerance = 0.07f;

        public const float HeartW = 20f;
        public const float HeartH = 17f;
        public const float BatW = 24f;
        public const float BatH = 16f;
        public const float BloodDropW = 10f;
        public const float BloodDropH = 16f;

        public const int ButtonCount = 3;
        public const int GirlCount = 8;
        public const int CharFrameCount = 4;
        public const int BatFrameCount = 3;

        public static readonly Color LetterboxColor = CatalogColors.Hex("#0d0305");

        public static readonly Rect TitleRect = new Rect(48f, 16f, 540f, 226f);
        public static readonly Rect CoffinRect = new Rect(629f, 24f, 345f, 503f);

        public static readonly Rect[] ButtonRects =
        {
            new Rect(688f, 147f, 224f, 56f), // 0: NEW GAME (3-button layout / legacy demo slot 0)
            new Rect(692f, 231f, 216f, 50f), // 1: SETTINGS
            new Rect(692f, 309f, 216f, 50f)  // 2: QUIT
        };

        public static readonly Rect[] ButtonRects4 =
        {
            new Rect(688f, 128f, 224f, 56f), // 0: NEW GAME (primary)
            new Rect(692f, 198f, 216f, 50f), // 1: WARDROBE (secondary)
            new Rect(692f, 264f, 216f, 50f), // 2: SETTINGS (secondary)
            new Rect(692f, 330f, 216f, 50f)  // 3: QUIT (secondary)
        };

        public static readonly Rect[] ButtonRects5 =
        {
            new Rect(688f, 114f, 224f, 52f), // 0: CONTINUE (primary)
            new Rect(692f, 176f, 216f, 46f), // 1: NEW GAME (secondary)
            new Rect(692f, 232f, 216f, 46f), // 2: WARDROBE (secondary)
            new Rect(692f, 288f, 216f, 46f), // 3: SETTINGS (secondary)
            new Rect(692f, 344f, 216f, 46f)  // 4: QUIT (secondary)
        };

        public static Rect[] GetButtonRects(bool hasSave)
        {
            return hasSave ? ButtonRects5 : ButtonRects4;
        }

        public static readonly DripAnchor[] DripAnchors =
        {
            new DripAnchor("V", 117f, 147f),
            new DripAnchor("m", 186f, 149f),
            new DripAnchor("p", 216f, 163f),
            new DripAnchor("r", 263f, 148f),
            new DripAnchor("A", 341f, 152f),
            new DripAnchor("c", 388f, 148f),
            new DripAnchor("s", 431f, 148f),
            new DripAnchor("n", 525f, 148f)
        };

        public static readonly CharacterSpec VampireSpec =
            new CharacterSpec("vamp", 418f, 353f, 87f, 128f, 95f, 134f, 4f, 4f, 462f, 481f);

        public static readonly CharacterSpec[] GirlSpecs =
        {
            new CharacterSpec("girl_0", 348f, 395f, 59f, 102f, 67f, 108f, 4f, 4f, 378f, 497f),
            new CharacterSpec("girl_1", 306f, 372f, 50f,  98f, 58f, 104f, 4f, 4f, 331f, 470f),
            new CharacterSpec("girl_2", 258f, 379f, 50f, 112f, 58f, 118f, 4f, 4f, 283f, 491f),
            new CharacterSpec("girl_3", 205f, 374f, 53f,  92f, 61f,  98f, 4f, 4f, 232f, 466f),
            new CharacterSpec("girl_4", 154f, 397f, 59f, 102f, 67f, 108f, 4f, 4f, 184f, 499f),
            new CharacterSpec("girl_5", 112f, 376f, 46f,  97f, 54f, 103f, 4f, 4f, 135f, 473f),
            new CharacterSpec("girl_6",  60f, 386f, 50f, 107f, 58f, 113f, 4f, 4f,  85f, 493f),
            new CharacterSpec("girl_7",  21f, 368f, 34f,  98f, 42f, 104f, 4f, 4f,  38f, 466f)
        };

        private static bool _loaded;
        private static Texture2D _bgClean;
        private static Texture2D _borderFrame;
        private static Texture2D _titleCrest;
        private static Texture2D _coffinPanel;
        private static Texture2D _heart;
        private static Texture2D _bloodDrop;

        private static Texture2D _btnPrimaryActive;
        private static Texture2D _btnPrimaryDark;
        private static Texture2D _btnSecondaryActive;
        private static Texture2D _btnSecondaryDark;
        private static readonly Texture2D[] _btnActive = new Texture2D[ButtonCount];
        private static readonly Texture2D[] _btnDark = new Texture2D[ButtonCount];
        private static readonly Texture2D[] _batFrames = new Texture2D[BatFrameCount];
        private static readonly Texture2D[] _vampFrames = new Texture2D[CharFrameCount];
        private static readonly Texture2D[,] _girlFrames = new Texture2D[GirlCount, CharFrameCount];

        public static Texture2D BgClean { get { EnsureLoaded(); return _bgClean; } }
        public static Texture2D BorderFrame { get { EnsureLoaded(); return _borderFrame; } }
        public static Texture2D TitleCrest { get { EnsureLoaded(); return _titleCrest; } }
        public static Texture2D CoffinPanel { get { EnsureLoaded(); return _coffinPanel; } }
        public static Texture2D Heart { get { EnsureLoaded(); return _heart; } }
        public static Texture2D BloodDrop { get { EnsureLoaded(); return _bloodDrop; } }

        public static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;

            _bgClean = LoadLandingTex("landing_bg_clean");
            _borderFrame = LoadLandingTex("landing_border_frame");
            _titleCrest = LoadLandingTex("landing_title_crest");
            _coffinPanel = LoadLandingTex("landing_coffin_panel");
            _heart = LoadLandingTex("landing_heart");
            _bloodDrop = LoadLandingTex("landing_blood_drop");

            _btnPrimaryActive = LoadLandingTex("landing_btn_primary_active");
            _btnPrimaryDark = LoadLandingTex("landing_btn_primary_dark");
            _btnSecondaryActive = LoadLandingTex("landing_btn_secondary_active");
            _btnSecondaryDark = LoadLandingTex("landing_btn_secondary_dark");

            string[] btnKeys = { "solo", "settings", "quit" };
            for (int i = 0; i < ButtonCount; i++)
            {
                _btnActive[i] = LoadLandingTex("landing_btn_" + btnKeys[i] + "_active");
                _btnDark[i] = LoadLandingTex("landing_btn_" + btnKeys[i] + "_dark");
            }

            for (int f = 0; f < BatFrameCount; f++)
                _batFrames[f] = LoadLandingTex("landing_bat_f" + f);

            for (int f = 0; f < CharFrameCount; f++)
                _vampFrames[f] = LoadLandingTex("Characters/vamp_f" + f);

            for (int g = 0; g < GirlCount; g++)
            {
                for (int f = 0; f < CharFrameCount; f++)
                    _girlFrames[g, f] = LoadLandingTex("Characters/girl_" + g + "_f" + f);
            }
        }

        public static Texture2D GetButtonPlateTex(bool primary, bool active)
        {
            EnsureLoaded();
            if (primary) return active ? _btnPrimaryActive : _btnPrimaryDark;
            return active ? _btnSecondaryActive : _btnSecondaryDark;
        }

        public static Texture2D GetButtonTex(int index, bool active)
        {
            EnsureLoaded();
            if (index < 0 || index >= ButtonCount) return null;
            return active ? _btnActive[index] : _btnDark[index];
        }

        public static Texture2D GetBatFrame(int frame)
        {
            EnsureLoaded();
            int idx = ((frame % BatFrameCount) + BatFrameCount) % BatFrameCount;
            return _batFrames[idx];
        }

        public static Texture2D GetVampFrame(int frame)
        {
            EnsureLoaded();
            int idx = ((frame % CharFrameCount) + CharFrameCount) % CharFrameCount;
            return _vampFrames[idx];
        }

        public static Texture2D GetGirlFrame(int girlIndex, int frame)
        {
            EnsureLoaded();
            if (girlIndex < 0 || girlIndex >= GirlCount) return null;
            int idx = ((frame % CharFrameCount) + CharFrameCount) % CharFrameCount;
            return _girlFrames[girlIndex, idx];
        }

        /// <summary>
        /// Computes the landing stage rect inside (uiW, uiH).
        /// Fills edge-to-edge when within +/-7% of 1024:550 (including 16:9),
        /// and aspect-fits centered otherwise so pixel art never distorts.
        /// </summary>
        public static Rect ComputeStageRect(float uiW, float uiH)
        {
            if (uiW <= 1f || uiH <= 1f)
                return new Rect(0f, 0f, Mathf.Max(1f, uiW), Mathf.Max(1f, uiH));

            float screenAspect = uiW / uiH;
            if (Mathf.Abs(screenAspect - TargetAspect) / TargetAspect <= AspectFillTolerance)
                return new Rect(0f, 0f, uiW, uiH);

            if (screenAspect > TargetAspect)
            {
                float h = uiH;
                float w = h * TargetAspect;
                return new Rect((uiW - w) * 0.5f, 0f, w, h);
            }
            else
            {
                float w = uiW;
                float h = w / TargetAspect;
                return new Rect(0f, (uiH - h) * 0.5f, w, h);
            }
        }

        /// <summary>Maps top-left 1024x550 reference coordinates into OnGUI stage coordinates.</summary>
        public static Rect RefToGui(Rect stage, float rx, float ry, float rw, float rh)
        {
            float sx = stage.width / RefW;
            float sy = stage.height / RefH;
            return new Rect(stage.x + rx * sx, stage.y + ry * sy, rw * sx, rh * sy);
        }

        public static Rect RefToGui(Rect stage, Rect r)
        {
            return RefToGui(stage, r.x, r.y, r.width, r.height);
        }

        private static Texture2D LoadLandingTex(string relPath)
        {
            Texture2D tex = PixelArtCache.LoadArtTex("Landing/" + relPath);
            if (tex == null)
                tex = Resources.Load<Texture2D>("GothicArt/Landing/" + relPath);
            return tex;
        }
    }
}

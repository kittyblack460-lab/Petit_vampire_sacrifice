using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Ouverture V2 « OFG Studio » en pixel art 320x180 : lune rouge, yeux du vampire, crocs qui mordent le logo.
    /// Les images viennent de tools/splash_v4/build.py (planches ofg_sheet_N) ; ce fichier gere la lecture,
    /// le recul d'impact, les sons et le passage au titre.
    /// </summary>
    public sealed class OfgSplashScreenV2 : ISplashSequence
    {
        // Doivent correspondre a tools/splash_v4/build.py
        private const int FrameW = 320;
        private const int FrameH = 180;
        private const int Cols = 6;
        private const int Rows = 11;
        private const int FrameCount = 118;
        private const float Fps = 20f;
        private const int BiteFrame = 50;

        private const float Duration = FrameCount / Fps;
        private const float BiteTime = BiteFrame / Fps;
        private const float SkipUnlockTime = 0.35f;
        private const float SkipFadeDuration = 0.20f;
        private const float HintFadeOutTime = 4.40f;
        private const float ShakeDuration = 0.42f;
        private const float ShakePixels = 3.4f;
        private const float PunchDuration = 0.36f;
        private const float PunchZoom = 0.06f;
        private const int SideFadeSteps = 12;

        private readonly struct CueAt
        {
            public readonly float Time;
            public readonly SplashCue Cue;

            public CueAt(float time, SplashCue cue)
            {
                Time = time;
                Cue = cue;
            }
        }

        // Silence volontaire entre 2,25 s et la morsure.
        private static readonly CueAt[] Cues =
        {
            new CueAt(0.05f, SplashCue.Wind),
            new CueAt(1.15f, SplashCue.Heartbeat),
            new CueAt(1.70f, SplashCue.Heartbeat),
            new CueAt(1.85f, SplashCue.Breath),
            new CueAt(BiteTime, SplashCue.Bite),
            new CueAt(3.75f, SplashCue.Drip),
            new CueAt(4.10f, SplashCue.Drip),
            new CueAt(4.40f, SplashCue.Organ)
        };

        private static readonly Rect FullUv = new Rect(0f, 0f, 1f, 1f);
        private static readonly Color BgColor = CatalogColors.Hex("#0d0305");

        private readonly Texture2D[] _sheets = new Texture2D[(FrameCount + Cols * Rows - 1) / (Cols * Rows)];
        private GUIStyle _hintStyle;
        private GUIStyle _hintSource;
        private float _time;
        private float _skipTimer;
        private bool _skipping;
        private int _nextCue;

        public bool IsFinished => _time >= Duration || (_skipping && _skipTimer >= SkipFadeDuration);
        public bool CanSkip => !_skipping && _time >= SkipUnlockTime;

        public void Initialize()
        {
            // Chargement direct (pas de PixelArtCache) pour pouvoir liberer les planches apres l'ouverture.
            for (int i = 0; i < _sheets.Length; i++)
                _sheets[i] = Resources.Load<Texture2D>("GothicArt/SplashV4/ofg_sheet_" + i);

            _time = 0f;
            _skipTimer = 0f;
            _skipping = false;
            _nextCue = 0;
        }

        /// <summary>Faux si les planches manquent : le manager revient alors a l'ouverture V1.</summary>
        public bool HasArt
        {
            get
            {
                for (int i = 0; i < _sheets.Length; i++)
                    if (_sheets[i] == null) return false;
                return true;
            }
        }

        public void Release()
        {
            for (int i = 0; i < _sheets.Length; i++)
            {
                if (_sheets[i] != null) Resources.UnloadAsset(_sheets[i]);
                _sheets[i] = null;
            }
        }

        public void RequestSkip()
        {
            if (!CanSkip) return;
            _skipping = true;
            _skipTimer = 0f;
        }

        public void Update(float dt)
        {
            float step = Mathf.Min(0.05f, Mathf.Max(0f, dt));
            _time += step;
            if (_skipping) _skipTimer += step;
        }

        public bool TryConsumeCue(out SplashCue cue)
        {
            cue = SplashCue.None;
            if (_skipping || _nextCue >= Cues.Length || _time < Cues[_nextCue].Time) return false;
            cue = Cues[_nextCue++].Cue;
            return true;
        }

        public void Draw(float uiW, float uiH, Texture2D whiteTex, Texture2D vignetteTex, GUIStyle hintStyle)
        {
            DrawPicture(uiW, uiH, whiteTex);
            Color prev = GUI.color;
            DrawSkipHint(uiW, uiH, hintStyle);
            GUI.color = prev;
        }

        private void DrawPicture(float uiW, float uiH, Texture2D whiteTex)
        {
            if (whiteTex != null)
            {
                Blit(new Rect(0f, 0f, uiW, uiH), whiteTex, FullUv, BgColor);
            }

            bool motion = CrimsonVfxSettings.ScreenShakeEnabled;
            Rect stage = ComputeStage(uiW, uiH);
            DrawFrame(motion ? ApplyImpact(stage) : stage, motion);

            if (whiteTex != null)
            {
                DrawSideFades(stage, uiW, uiH, whiteTex);
                if (_skipping)
                {
                    float s = Mathf.Clamp01(_skipTimer / SkipFadeDuration);
                    Blit(new Rect(0f, 0f, uiW, uiH), whiteTex, FullUv, new Color(BgColor.r, BgColor.g, BgColor.b, s * s * (3f - 2f * s)));
                }
            }
        }

        private static void Blit(Rect rect, Texture tex, Rect uv, Color color)
        {
#if UNITY_EDITOR
            if (_captureMode)
            {
                // Le shader GUI double la couleur : 0,5 vaut neutre avec Graphics.DrawTexture.
                Graphics.DrawTexture(rect, tex, uv, 0, 0, 0, 0, color * 0.5f);
                return;
            }
#endif
            Color prev = GUI.color;
            GUI.color = color;
            GUI.DrawTextureWithTexCoords(rect, tex, uv, true);
            GUI.color = prev;
        }

#if UNITY_EDITOR
        private static bool _captureMode;

        /// <summary>Editeur : dessine l'image courante hors OnGUI (absent en batchmode), sans le texte d'aide.</summary>
        public void DrawForCapture(float w, float h)
        {
            _captureMode = true;
            DrawPicture(w, h, Texture2D.whiteTexture);
            _captureMode = false;
        }
#endif

        private void DrawFrame(Rect stage, bool motion)
        {
            int frame = Mathf.Clamp(Mathf.FloorToInt(_time * Fps + 0.001f), 0, FrameCount - 1);
            // L'image en negatif de l'impact est un flash : supprimee quand le joueur coupe les secousses.
            if (!motion && frame == BiteFrame) frame++;

            Texture2D sheet = _sheets[frame / (Cols * Rows)];
            if (sheet == null) return;
            int cell = frame % (Cols * Rows);
            float u = (cell % Cols) / (float)Cols;
            float v = 1f - (cell / Cols + 1) / (float)Rows;
            const float insetU = 0.02f / (FrameW * Cols);
            const float insetV = 0.02f / (FrameH * Rows);
            Blit(
                stage,
                sheet,
                new Rect(u + insetU, v + insetV, 1f / Cols - insetU * 2f, 1f / Rows - insetV * 2f),
                Color.white);
        }

        /// <summary>Coup de zoom puis secousse en pixels entiers, tous deux amortis.</summary>
        private Rect ApplyImpact(Rect stage)
        {
            float since = _time - BiteTime;
            if (since < 0f) return stage;

            float zoom = 1f + PunchZoom * Sq(1f - Mathf.Clamp01(since / PunchDuration));
            float px = stage.width / FrameW;
            float mag = ShakePixels * Sq(1f - Mathf.Clamp01(since / ShakeDuration)) * (zoom > 1.0005f ? 1f : 0f);
            float ox = Mathf.Round(Mathf.Sin(since * 92f) * mag) * px;
            float oy = Mathf.Round(Mathf.Cos(since * 117f) * mag * 0.7f) * px;
            // La marge offerte par le zoom borne la secousse : jamais de bord vide.
            float marginX = stage.width * (zoom - 1f) * 0.5f;
            float marginY = stage.height * (zoom - 1f) * 0.5f;
            ox = Mathf.Clamp(ox, -marginX, marginX);
            oy = Mathf.Clamp(oy, -marginY, marginY);
            return new Rect(
                stage.x - marginX + ox,
                stage.y - marginY + oy,
                stage.width * zoom,
                stage.height * zoom);
        }

        /// <summary>Remplit l'ecran en 16:10 et 4:3 (bords rognes) ; en ultra-large, cale sur la hauteur.</summary>
        private static Rect ComputeStage(float uiW, float uiH)
        {
            float w = Mathf.Max(1f, uiW);
            float h = Mathf.Max(1f, uiH);
            float stageH = Mathf.Min(h, w / 1.25f);
            float stageW = stageH * FrameW / FrameH;
            return new Rect((w - stageW) * 0.5f, (h - stageH) * 0.5f, stageW, stageH);
        }

        private static void DrawSideFades(Rect stage, float uiW, float uiH, Texture2D whiteTex)
        {
            if (stage.x <= 0.5f) return;
            float strip = stage.width * 0.10f / SideFadeSteps;
            for (int i = 0; i < SideFadeSteps; i++)
            {
                var shade = new Color(BgColor.r, BgColor.g, BgColor.b, 1f - i / (float)SideFadeSteps);
                Blit(new Rect(stage.x + i * strip, 0f, strip, uiH), whiteTex, FullUv, shade);
                Blit(new Rect(stage.xMax - (i + 1) * strip, 0f, strip, uiH), whiteTex, FullUv, shade);
            }
            Blit(new Rect(0f, 0f, stage.x, uiH), whiteTex, FullUv, BgColor);
            Blit(new Rect(stage.xMax, 0f, uiW - stage.xMax, uiH), whiteTex, FullUv, BgColor);
        }

        private void DrawSkipHint(float uiW, float uiH, GUIStyle source)
        {
            if (!CanSkip || source == null || _time >= HintFadeOutTime) return;
            if (_hintStyle == null || _hintSource != source)
            {
                _hintSource = source;
                _hintStyle = new GUIStyle(source) { alignment = TextAnchor.MiddleRight, fontSize = Application.isMobilePlatform ? 20 : 11 };
            }

            float alpha = Mathf.Clamp01((_time - SkipUnlockTime) / 0.45f)
                * Mathf.Clamp01((HintFadeOutTime - _time) / 0.35f) * 0.55f;
            if (alpha <= 0.01f) return;

            string pad = CrimsonGamepad.IsConnected ? CrimsonGamepadLabels.Confirm() : null;
            GUI.color = new Color(0.86f, 0.76f, 0.79f, alpha);
            GUI.Label(
                Application.isMobilePlatform ? new Rect(uiW - 414f, uiH - 52f, 394f, 40f) : new Rect(uiW - 290f, uiH - 30f, 274f, 20f),
                Application.isMobilePlatform ? CrimsonLoc.Pick6("Toucher pour passer", "Tap to skip", "Toca para omitir",
                    "Tippen zum Überspringen", "Tocca per saltare", "Toque para pular") :
                CrimsonLoc.Pick6(
                    $"Cliquer ou [{pad ?? "ESPACE"}] pour passer",
                    $"Click or [{pad ?? "SPACE"}] to skip",
                    $"Clic o [{pad ?? "ESPACIO"}] para omitir",
                    $"Klick oder [{pad ?? "LEERTASTE"}] zum Überspringen",
                    $"Clicca o [{pad ?? "SPAZIO"}] per saltare",
                    $"Clique ou [{pad ?? "ESPAÇO"}] para pular"),
                _hintStyle);
        }

        private static float Sq(float x)
        {
            return x * x;
        }
    }
}

using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Materiaux partages (zero-allocation) pour les effets lumineux et magiques 2D.
    /// En mode HDR / XDR / OLED, augmente l'intensite lineaire au-dessus de 1.0 pour declencher
    /// le bloom Dual-Kawase et exploiter la reserve lumineuse des ecrans XDR / OLED / Mini-LED.
    /// </summary>
    public static class CrimsonHdrMaterials
    {
        private static readonly int PropHdrIntensity = Shader.PropertyToID("_HdrIntensity");

        private static Shader _emissiveShader;
        private static Shader _enemyRimShader;
        private static Material _additiveGlowMat;
        private static Material _magicPulseMat;
        private static Material _subtleRimMat;
        private static Material _enemyRimMat;
        private static Material _timeGoldMat;

        private static Shader ResolveShader()
        {
            if (_emissiveShader != null) return _emissiveShader;
            _emissiveShader = Resources.Load<Shader>("GothicArt/Shaders/CrimsonHdrEmissive");
            if (_emissiveShader == null)
                _emissiveShader = Shader.Find("Hidden/CrimsonCampus/HdrEmissive");
            return _emissiveShader;
        }

        private static Shader ResolveEnemyRimShader()
        {
            if (_enemyRimShader != null) return _enemyRimShader;
            _enemyRimShader = Resources.Load<Shader>("GothicArt/Shaders/CrimsonEnemyRim");
            if (_enemyRimShader == null)
                _enemyRimShader = Shader.Find("Hidden/CrimsonCampus/EnemyRim");
            return _enemyRimShader;
        }

        public static Material EnemyRimHighlight
        {
            get
            {
                EnsureEnemyRimCreated();
                return _enemyRimMat;
            }
        }

        public static Material AdditiveGlow
        {
            get
            {
                EnsureCreated();
                return _additiveGlowMat;
            }
        }

        public static Material MagicPulse
        {
            get
            {
                EnsureCreated();
                return _magicPulseMat;
            }
        }

        public static Material SubtleRim
        {
            get
            {
                EnsureCreated();
                return _subtleRimMat;
            }
        }

        private static void EnsureCreated()
        {
            if (_additiveGlowMat != null && _magicPulseMat != null && _subtleRimMat != null)
                return;

            Shader sh = ResolveShader();
            if (sh == null || !sh.isSupported)
                return;

            if (_additiveGlowMat == null)
            {
                _additiveGlowMat = new Material(sh) { name = "CrimsonHdr_AdditiveGlow", hideFlags = HideFlags.HideAndDontSave };
            }
            if (_magicPulseMat == null)
            {
                _magicPulseMat = new Material(sh) { name = "CrimsonHdr_MagicPulse", hideFlags = HideFlags.HideAndDontSave };
            }
            if (_subtleRimMat == null)
            {
                _subtleRimMat = new Material(sh) { name = "CrimsonHdr_SubtleRim", hideFlags = HideFlags.HideAndDontSave };
            }

            RefreshAll();
        }

        public static void ApplyGlow(SpriteRenderer sr)
        {
            if (sr == null || QualitySettings.activeColorSpace != ColorSpace.Linear) return;
            Material m = AdditiveGlow;
            if (m != null) sr.sharedMaterial = m;
        }

        public static void ApplyMagicPulse(SpriteRenderer sr)
        {
            if (sr == null || QualitySettings.activeColorSpace != ColorSpace.Linear) return;
            Material m = MagicPulse;
            if (m != null) sr.sharedMaterial = m;
        }

        public static void ApplySubtleRim(SpriteRenderer sr)
        {
            if (sr == null || QualitySettings.activeColorSpace != ColorSpace.Linear) return;
            Material m = SubtleRim;
            if (m != null) sr.sharedMaterial = m;
        }

        private static void EnsureEnemyRimCreated()
        {
            if (_enemyRimMat != null) return;
            Shader sh = ResolveEnemyRimShader();
            if (sh == null || !sh.isSupported) return;
            _enemyRimMat = new Material(sh) { name = "CrimsonHdr_EnemyRim", hideFlags = HideFlags.HideAndDontSave };
            RefreshAll();
        }

        public static bool ApplyEnemyRim(SpriteRenderer sr)
        {
            if (sr == null) return false;
            Material m = EnemyRimHighlight;
            if (m == null) return false;
            sr.sharedMaterial = m;
            return true;
        }

        // Recolore un sprite en or (Temps Ralenti). Faux si le shader est indisponible.
        public static bool ApplyTimeGold(SpriteRenderer sr)
        {
            if (sr == null) return false;
            if (_timeGoldMat == null)
            {
                Shader sh = Resources.Load<Shader>("GothicArt/Shaders/CrimsonTimeGold");
                if (sh == null || !sh.isSupported) return false;
                _timeGoldMat = new Material(sh) { name = "Crimson_TimeGold", hideFlags = HideFlags.HideAndDontSave };
            }
            sr.sharedMaterial = _timeGoldMat;
            return true;
        }

        public static void RefreshAll()
        {
            if (_additiveGlowMat == null && _magicPulseMat == null && _subtleRimMat == null && _enemyRimMat == null)
                return;

            bool hdrActive = CrimsonDisplayProfile.IsHdrOutputActive;
            bool oled = CrimsonDisplayProfile.IsOledProfileActive;
            bool miniLed = CrimsonDisplayProfile.IsMiniLedXdrProfileActive;
            float peakRatio = CrimsonDisplayProfile.EffectiveHdrPeakRatio;

            float glowBoost;
            float magicBoost;
            float rimBoost;
            float enemyRimBoost;

            if (hdrActive)
            {
                // Echelle douce avec la reserve lumineuse (XDR 1600 nits / Steam Deck OLED 1000 nits)
                float headroom = Mathf.Clamp((peakRatio - 1.5f) / 4.5f, 0f, 1f);
                float miniLedClamp = miniLed ? 0.88f : 1.0f;
                glowBoost = Mathf.Lerp(1.55f, 2.35f, headroom) * miniLedClamp;
                magicBoost = Mathf.Lerp(1.80f, 2.85f, headroom) * miniLedClamp;
                rimBoost = Mathf.Lerp(1.35f, 1.95f, headroom) * miniLedClamp;
                enemyRimBoost = Mathf.Lerp(1.20f, 1.44f, headroom) * miniLedClamp;
            }
            else if (oled)
            {
                glowBoost = 1.24f;
                magicBoost = 1.38f;
                rimBoost = 1.14f;
                enemyRimBoost = 1.16f;
            }
            else
            {
                glowBoost = 1.15f;
                magicBoost = 1.25f;
                rimBoost = 1.08f;
                enemyRimBoost = 1.10f;
            }

            if (_additiveGlowMat != null) _additiveGlowMat.SetFloat(PropHdrIntensity, glowBoost);
            if (_magicPulseMat != null) _magicPulseMat.SetFloat(PropHdrIntensity, magicBoost);
            if (_subtleRimMat != null) _subtleRimMat.SetFloat(PropHdrIntensity, rimBoost);
            if (_enemyRimMat != null) _enemyRimMat.SetFloat(PropHdrIntensity, enemyRimBoost);
        }
    }
}

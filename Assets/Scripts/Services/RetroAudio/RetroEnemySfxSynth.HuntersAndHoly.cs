using UnityEngine;

namespace CrimsonCampus
{
    // Synthese procedurale des chasseurs, inquisiteurs, exorcistes, projectiles et raids.
    public static partial class RetroEnemySfxSynth
    {
        // Indice discret de traque du Chasseur (~0.20s): lame d'argent froide degainee (2.4-4.8 kHz).
        public static AudioClip CreateHunterStalkCueClip(string name, int variant = 0)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.20f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            int v = variant & 1;
            float pitchMul = v == 1 ? 1.06f : 0.95f;
            var rng = new ProceduralDsp.DeterministicRng(3501 + v * 37);
            var blade1 = new ProceduralDsp.StateVariableFilter();
            var blade2 = new ProceduralDsp.StateVariableFilter();
            float pCar = 0f, pMod = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;

                float env = ProceduralDsp.AttackDecayEnv(t, 0.008f, duration, 1.9f);
                float n = rng.NextSigned();
                float s1 = blade1.ProcessBandPass(n, Mathf.Lerp(2450f, 4450f, p) * pitchMul, 5.2f, sr);
                float s2 = blade2.ProcessBandPass(n, Mathf.Lerp(3350f, 4950f, p * p) * pitchMul, 6.4f, sr);

                float fGlint = 2637f * pitchMul;
                pCar += ProceduralDsp.TwoPi * fGlint / sr;
                pMod += ProceduralDsp.TwoPi * (fGlint * 1.498f) / sr;
                float glintEnv = ProceduralDsp.AttackDecayEnv(t, 0.004f, 0.14f, 2.8f);
                float glint = ProceduralDsp.FmTone(pCar, pMod, 0.55f * Mathf.Exp(-t * 28f)) * glintEnv * 0.24f;

                data[i] = (s1 * 0.65f + s2 * 0.48f) * env + glint;
            }

            ProceduralDsp.NormalizeLoudness(data, sr, -16.0f, 0.90f, 320f, 0.002f, 0.018f);
            return ProceduralDsp.CreateClip(name, data, sr);
        }

        // Apparition de l'Inquisiteur (~0.56s): verrou d'armure metallique + bref motif de cuivre mineur/quinte.
        public static AudioClip CreateInquisitorSpawnClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            float dryDur = 0.42f;
            int total = Mathf.RoundToInt(sr * dryDur);
            float[] data = new float[total];

            var rng = new ProceduralDsp.DeterministicRng(3533);
            var latchSvf = new ProceduralDsp.StateVariableFilter();
            var brassSvf = new ProceduralDsp.StateVariableFilter();
            float pLatch = 0f, pB1 = 0f, pB2 = 0f, pSub = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float sample = 0f;

                // Verrouillage metallique d'armure a t = 0.00s
                if (t < 0.06f)
                {
                    float fL = 420f + 560f * Mathf.Exp(-t * 95f);
                    pLatch += ProceduralDsp.TwoPi * fL / sr;
                    float lEnv = ProceduralDsp.AttackDecayEnv(t, 0.001f, 0.045f, 2.8f);
                    sample += (ProceduralDsp.Triangle(pLatch) * 0.42f
                        + latchSvf.ProcessBandPass(rng.NextSigned(), 3100f, 4.0f, sr) * 0.78f) * lEnv;
                }

                // Bref motif de cuivres solennel: D4 (0.03-0.16s) -> A4+F4 (0.15-0.41s)
                if (t >= 0.03f && t < 0.165f)
                {
                    float tn = t - 0.03f;
                    float env = ProceduralDsp.AdsrEnv(tn, 0.135f, 0.010f, 0.03f, 0.82f, 0.035f);
                    pB1 += ProceduralDsp.TwoPi * 293.66f / sr;
                    pSub += ProceduralDsp.TwoPi * 146.83f / sr;
                    float raw = ProceduralDsp.WarmSaw(pB1) * 0.62f + ProceduralDsp.SoftPulse(pB1, 0.32f, 3.0f) * 0.38f;
                    float cut = Mathf.Lerp(2300f, 1050f, Mathf.Clamp01(tn / 0.135f));
                    sample += (brassSvf.ProcessLowPass(raw, cut, 1.4f, sr) * 0.78f + ProceduralDsp.Sine(pSub) * 0.25f) * env * 0.72f;
                }
                else if (t >= 0.165f)
                {
                    float tn = t - 0.165f;
                    float env = ProceduralDsp.AdsrEnv(tn, 0.255f, 0.012f, 0.05f, 0.76f, 0.085f);
                    pB1 += ProceduralDsp.TwoPi * 440.00f / sr;
                    pB2 += ProceduralDsp.TwoPi * 349.23f / sr; // F4 tension mineure
                    pSub += ProceduralDsp.TwoPi * 220.00f / sr;
                    float raw = ProceduralDsp.WarmSaw(pB1) * 0.48f + ProceduralDsp.SoftPulse(pB2, 0.34f, 2.9f) * 0.40f;
                    float cut = Mathf.Lerp(2650f, 920f, Mathf.Clamp01(tn / 0.255f));
                    sample += (brassSvf.ProcessLowPass(raw, cut, 1.5f, sr) * 0.82f + ProceduralDsp.Sine(pSub) * 0.26f) * env * 0.80f;
                }

                data[i] = sample;
            }

            RetroToneSynth.AddBellNote(data, sr, 0.165f, 0.24f, 880.00f, 0.26f, 2.41f, 1.4f, 2.6f, 0.03f, 3541);
            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.14f, 0.56f, 0.44f, 0.26f, 10f);
            ProceduralDsp.NormalizeLoudness(wet, sr, -12.8f, 0.90f, 120f, 0.002f, 0.024f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // Visee de l'Inquisiteur (~0.30s): 3 clics metalliques ascendants de cliquet d'arbalete + tension de corde.
        public static AudioClip CreateInquisitorAimClip(string name, int variant = 0)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.30f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            int v = variant & 1;
            float pitchMul = v == 1 ? 1.05f : 0.96f;
            var rng = new ProceduralDsp.DeterministicRng(3561 + v * 41);
            var clickSvf = new ProceduralDsp.StateVariableFilter();
            var wireSvf = new ProceduralDsp.StateVariableFilter();

            float[] clickTimes = { 0.010f, 0.095f, 0.185f };
            float[] clickFreqs = { 1220f, 1540f, 1940f };
            float[] pClick = new float[3];
            float pWire = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;
                float sample = 0f;

                // 3 crans mecaniques nets qui montent en tension
                for (int k = 0; k < 3; k++)
                {
                    float dt = t - clickTimes[k];
                    if (dt < 0f || dt >= 0.048f) continue;
                    float f = clickFreqs[k] * pitchMul;
                    pClick[k] += ProceduralDsp.TwoPi * f / sr;
                    float env = ProceduralDsp.AttackDecayEnv(dt, 0.0008f, 0.042f, 3.2f);
                    float metal = ProceduralDsp.FmTone(pClick[k], pClick[k] * 2.71f, 1.9f * Mathf.Exp(-dt * 90f)) * 0.52f;
                    float snap = clickSvf.ProcessBandPass(rng.NextSigned(), (3300f + k * 650f) * pitchMul, 3.6f, sr) * 0.85f;
                    sample += (metal + snap) * env * (0.78f + k * 0.12f);
                }

                // Vibration metallique de la corde d'acier qui se tend
                float fWire = Mathf.Lerp(315f, 455f, p * p) * pitchMul;
                pWire += ProceduralDsp.TwoPi * fWire / sr;
                float wireEnv = ProceduralDsp.AdsrEnv(t, duration, 0.03f, 0.04f, 0.72f, 0.06f);
                float wire = wireSvf.ProcessBandPass(ProceduralDsp.SoftPulse(pWire, 0.22f, 3.4f), fWire * 2.4f, 2.8f, sr) * wireEnv * 0.34f;

                data[i] = sample + wire;
            }

            ProceduralDsp.NormalizeLoudness(data, sr, -12.5f, 0.90f, 240f, 0.0015f, 0.016f);
            return ProceduralDsp.CreateClip(name, data, sr);
        }

        // Tir de carreau d'argent (~0.24s): twang tendu + sifflement percant 4600 -> 1400 Hz + eclat argentin.
        public static AudioClip CreateSilverBoltFireClip(string name, int variant = 0)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.24f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            int v = ((variant % 3) + 3) % 3;
            float pitchMul = v == 1 ? 1.07f : (v == 2 ? 0.94f : 1.0f);
            var rng = new ProceduralDsp.DeterministicRng(3601 + v * 43);
            var twangSvf = new ProceduralDsp.StateVariableFilter();
            var zipSvf = new ProceduralDsp.StateVariableFilter();

            float pStr = 0f, pPing = 0f, pPingMod = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;

                // Twang sec de corde metallique haute tension
                float fStr = (220f + 240f * Mathf.Exp(-t * 58f)) * pitchMul;
                pStr += ProceduralDsp.TwoPi * fStr / sr;
                float strEnv = ProceduralDsp.AttackDecayEnv(t, 0.001f, 0.072f, 2.5f);
                float twang = twangSvf.ProcessLowPass(
                    ProceduralDsp.SoftPulse(pStr, 0.24f, 3.5f),
                    Mathf.Lerp(4200f, 900f, Mathf.Clamp01(t / 0.072f)), 1.7f, sr) * strEnv * 0.68f;

                // Sifflement aerodynamique argentin percant (4600 -> 1400 Hz)
                float zipEnv = ProceduralDsp.AttackDecayEnv(t, 0.003f, 0.165f, 1.85f);
                float zipFc = Mathf.Lerp(4600f, 1400f, Mathf.Pow(Mathf.Clamp01(t / 0.165f), 0.72f)) * pitchMul;
                float zip = zipSvf.ProcessBandPass(rng.NextSigned(), zipFc, 3.2f, sr) * zipEnv * 0.84f;

                // Ping harmonique cristallin d'argent
                float fPing = 1760f * pitchMul;
                pPing += ProceduralDsp.TwoPi * fPing / sr;
                pPingMod += ProceduralDsp.TwoPi * (fPing * 2.41f) / sr;
                float pingEnv = ProceduralDsp.AttackDecayEnv(t, 0.0012f, 0.19f, 2.9f);
                float ping = ProceduralDsp.FmTone(pPing, pPingMod, 1.5f * Mathf.Exp(-t * 34f)) * pingEnv * 0.36f;

                data[i] = twang + zip + ping;
            }

            ProceduralDsp.NormalizeLoudness(data, sr, -13.5f, 0.90f, 180f, 0.0015f, 0.016f);
            return ProceduralDsp.CreateClip(name, data, sr);
        }

        // Tir de projectile en bois (~0.24s): claquement boise sec + souffle d'empennage organique 1900 -> 620 Hz.
        public static AudioClip CreateWoodProjectileFireClip(string name, int variant = 0)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.24f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            int v = variant & 1;
            float pitchMul = v == 1 ? 1.06f : 0.94f;
            var rng = new ProceduralDsp.DeterministicRng(3651 + v * 47);
            var woodSvf = new ProceduralDsp.StateVariableFilter();
            var whooshSvf = new ProceduralDsp.StateVariableFilter();

            float pW1 = 0f, pW2 = 0f, pW3 = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;

                // Modes de resonance creux d'un arc / lanceur en bois (zero timbre metallique)
                float f1 = (285f + 75f * Mathf.Exp(-t * 80f)) * pitchMul;
                pW1 += ProceduralDsp.TwoPi * f1 / sr;
                pW2 += ProceduralDsp.TwoPi * (525f * pitchMul) / sr;
                pW3 += ProceduralDsp.TwoPi * (870f * pitchMul) / sr;

                float knockEnv = ProceduralDsp.AttackDecayEnv(t, 0.0012f, 0.055f, 2.7f);
                float woodBody = (ProceduralDsp.Triangle(pW1) * 0.56f
                    + ProceduralDsp.Sine(pW2) * 0.34f
                    + ProceduralDsp.Sine(pW3) * 0.18f) * knockEnv * 0.85f;

                float snapEnv = ProceduralDsp.AttackDecayEnv(t, 0.001f, 0.036f, 2.8f);
                float woodSnap = woodSvf.ProcessBandPass(rng.NextSigned(), 1250f * pitchMul, 2.0f, sr) * snapEnv * 0.65f;

                // Souffle organique d'empennage / pieu fendant l'air (1900 -> 620 Hz)
                float wEnv = ProceduralDsp.AttackDecayEnv(t, 0.005f, 0.20f, 1.75f);
                float wFc = Mathf.Lerp(1900f, 620f, Mathf.Pow(Mathf.Clamp01(t / 0.20f), 0.78f)) * pitchMul;
                float whoosh = whooshSvf.ProcessBandPass(rng.NextSigned(), wFc, 1.45f, sr) * wEnv * 0.82f;

                data[i] = woodBody + woodSnap + whoosh;
            }

            ProceduralDsp.NormalizeLoudness(data, sr, -13.8f, 0.90f, 140f, 0.0015f, 0.018f);
            return ProceduralDsp.CreateClip(name, data, sr);
        }

        // Apparition de l'Exorciste (~0.62s): tintement d'encensoir en laiton + triade liturgique E4-G4-B4.
        public static AudioClip CreateExorcistSpawnClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            float dryDur = 0.44f;
            int total = Mathf.RoundToInt(sr * dryDur);
            float[] data = new float[total];

            var rng = new ProceduralDsp.DeterministicRng(3691);
            var jingle1 = new ProceduralDsp.StateVariableFilter();
            var jingle2 = new ProceduralDsp.StateVariableFilter();

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                // Balancement d'encensoir (2 tintements de chainettes fines a 0.015s et 0.155s)
                float j1 = ProceduralDsp.AttackDecayEnv(Mathf.Max(0f, t - 0.015f), 0.004f, 0.11f, 2.2f);
                float j2 = ProceduralDsp.AttackDecayEnv(Mathf.Max(0f, t - 0.155f), 0.004f, 0.13f, 2.1f) * 0.82f;
                float n = rng.NextSigned();
                float shimmer = 0.55f + 0.45f * Mathf.Sin(ProceduralDsp.TwoPi * 42f * t);
                float brass = (jingle1.ProcessBandPass(n, 4350f, 5.4f, sr) * 0.58f
                    + jingle2.ProcessBandPass(n, 6150f, 6.2f, sr) * 0.42f) * (j1 + j2) * shimmer * 0.52f;
                data[i] = brass;
            }

            // Orgue liturgique solennel en Mi mineur (E4, G4, B4)
            RetroToneSynth.AddGothicOrganChord(
                data, sr, 0.03f, 0.39f,
                new float[] { 329.63f, 392.00f, 493.88f },
                amp: 0.46f, attackSec: 0.035f, lpStartHz: 2400f, lpEndHz: 1150f, resonanceQ: 1.25f);

            // Clochettes d'autel sacrees
            RetroToneSynth.AddBellNote(data, sr, 0.02f, 0.34f, 659.25f, 0.30f, 2.0f, 1.35f, 2.3f, 0.03f, 3695);
            RetroToneSynth.AddBellNote(data, sr, 0.09f, 0.32f, 783.99f, 0.28f, 2.0f, 1.25f, 2.3f, 0.03f, 3696);
            RetroToneSynth.AddBellNote(data, sr, 0.16f, 0.27f, 987.77f, 0.32f, 2.0f, 1.20f, 2.4f, 0.04f, 3697);

            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.18f, 0.64f, 0.38f, 0.34f, 14f);
            ProceduralDsp.NormalizeLoudness(wet, sr, -13.0f, 0.90f, 130f, 0.003f, 0.030f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // Incantation de l'Exorciste (~0.38s): cloche sacree ascendante + chant choral formantique ("ah-eh").
        public static AudioClip CreateExorcistCastClip(string name, int variant = 0)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.38f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            int v = variant & 1;
            float pitchMul = v == 1 ? 1.045f : 0.96f;
            var f1 = new ProceduralDsp.StateVariableFilter();
            var f2 = new ProceduralDsp.StateVariableFilter();

            float p1 = 0f, p2 = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;

                float vib = 1f + 0.0045f * Mathf.Sin(ProceduralDsp.TwoPi * 5.8f * t);
                p1 += ProceduralDsp.TwoPi * 329.63f * pitchMul * vib / sr; // E4
                p2 += ProceduralDsp.TwoPi * 493.88f * pitchMul * vib / sr; // B4

                float env = ProceduralDsp.AdsrEnv(t, duration, 0.045f, 0.06f, 0.85f, 0.09f);
                float raw = ProceduralDsp.WarmSaw(p1) * 0.56f + ProceduralDsp.GothicOrgan(p2) * 0.44f;

                // Morphing vocal "ah" -> "eh"
                float fc1 = Mathf.Lerp(730f, 520f, p);
                float fc2 = Mathf.Lerp(1120f, 1880f, p);
                float chant = (f1.ProcessBandPass(raw, fc1, 3.6f, sr) * 0.85f
                    + f2.ProcessBandPass(raw, fc2, 4.0f, sr) * 0.65f) * env * 0.82f;

                data[i] = chant;
            }

            // Double clochette sacree ascendante (E5 -> B5)
            RetroToneSynth.AddBellNote(data, sr, 0.015f, 0.24f, 659.25f * pitchMul, 0.36f, 2.0f, 1.4f, 2.4f, 0.04f, 3711 + v);
            RetroToneSynth.AddBellNote(data, sr, 0.115f, 0.25f, 987.77f * pitchMul, 0.42f, 2.0f, 1.3f, 2.3f, 0.04f, 3715 + v);

            ProceduralDsp.NormalizeLoudness(data, sr, -12.5f, 0.90f, 180f, 0.003f, 0.022f);
            return ProceduralDsp.CreateClip(name, data, sr);
        }

        // Lancer d'eau benite (~0.32s): eclat de fiole en verre + eclaboussure + gresillement d'argent sacre.
        public static AudioClip CreateHolyWaterThrowClip(string name, int variant = 0)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.32f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            int v = variant & 1;
            float pitchMul = v == 1 ? 1.06f : 0.95f;
            var rng = new ProceduralDsp.DeterministicRng(3761 + v * 59);
            var glassSvf = new ProceduralDsp.StateVariableFilter();
            var splashSvf = new ProceduralDsp.StateVariableFilter();
            var sizzleSvf = new ProceduralDsp.StateVariableFilter();

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;
                float n = rng.NextSigned();

                // Claquement bref de fiole en verre (0.00s - 0.03s)
                float gEnv = ProceduralDsp.AttackDecayEnv(t, 0.0008f, 0.032f, 3.0f);
                float glass = glassSvf.ProcessBandPass(n, 4350f * pitchMul, 4.8f, sr) * gEnv * 0.85f;

                // Eclaboussure liquide modulee
                float spEnv = ProceduralDsp.AttackDecayEnv(t, 0.004f, 0.20f, 1.9f);
                float bubbleMod = 0.62f + 0.38f * Mathf.Sin(ProceduralDsp.TwoPi * 36f * t);
                float spFc = Mathf.Lerp(2300f, 880f, p) * pitchMul;
                float splash = splashSvf.ProcessBandPass(n, spFc, 1.8f, sr) * spEnv * bubbleMod * 0.72f;

                // Gresillement argente sacre sur la queue
                float szEnv = ProceduralDsp.AttackDecayEnv(Mathf.Max(0f, t - 0.015f), 0.012f, 0.29f, 1.8f);
                float sizzle = sizzleSvf.ProcessBandPass(n, Mathf.Lerp(4900f, 2900f, p), 2.4f, sr) * szEnv * 0.56f;

                data[i] = glass + splash + sizzle;
            }

            // Gouttelettes cristallines FM brillantes
            float[] dropTimes = { 0.010f, 0.042f, 0.078f, 0.120f, 0.165f };
            float[] dropFreqs = { 2093f, 2637f, 3136f, 2794f, 3520f };
            for (int k = 0; k < dropTimes.Length; k++)
            {
                RetroToneSynth.AddBellNote(
                    data, sr, dropTimes[k], 0.09f, dropFreqs[k] * pitchMul,
                    0.22f - k * 0.02f, 2.41f, 1.15f, 3.0f, 0.02f, 3770 + v * 10 + k);
            }

            ProceduralDsp.NormalizeLoudness(data, sr, -13.5f, 0.90f, 220f, 0.0015f, 0.020f);
            return ProceduralDsp.CreateClip(name, data, sr);
        }

        // Brulure / vapeur d'eau benite (~0.28s): sifflement acide 2.2-5.5 kHz avec crepitement.
        public static AudioClip CreateHolyWaterSizzleClip(string name, int variant = 0)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.28f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            int v = variant & 1;
            float pitchMul = v == 1 ? 1.05f : 0.95f;
            var rng = new ProceduralDsp.DeterministicRng(3801 + v * 61);
            var hissLo = new ProceduralDsp.StateVariableFilter();
            var hissHi = new ProceduralDsp.StateVariableFilter();
            var crackleLp = new ProceduralDsp.OnePoleLowPass();

            float pShimmer = 0f;
            float crackleEnv = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;

                // Impulsions deterministes de crepitement de vapeur
                if (rng.Next01() > 0.9965f)
                    crackleEnv = Mathf.Min(1.4f, crackleEnv + 0.85f);
                crackleEnv *= 0.985f;
                float mod = 0.52f + 0.48f * crackleLp.Process(crackleEnv, 180f, sr);

                float env = ProceduralDsp.AdsrEnv(t, duration, 0.012f, 0.06f, 0.65f, 0.09f);
                float n = rng.NextSigned();
                float sLo = hissLo.ProcessBandPass(n, Mathf.Lerp(2900f, 2250f, p) * pitchMul, 2.0f, sr);
                float sHi = hissHi.ProcessBandPass(n, Mathf.Lerp(5200f, 3600f, p) * pitchMul, 2.4f, sr);

                pShimmer += ProceduralDsp.TwoPi * (3136f * pitchMul) / sr;
                float holyTint = ProceduralDsp.Sine(pShimmer) * 0.07f;

                data[i] = ((sLo * 0.65f + sHi * 0.58f) * mod + holyTint) * env;
            }

            ProceduralDsp.NormalizeLoudness(data, sr, -14.5f, 0.90f, 350f, 0.003f, 0.022f);
            return ProceduralDsp.CreateClip(name, data, sr);
        }

        // Cor de guerre de l'Inquisition (~0.88s): G2 -> D3 cuivres/orgue profonds avec vibrato et echo exterieur.
        public static AudioClip CreateRaidHornClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            float dryDur = 0.64f;
            int total = Mathf.RoundToInt(sr * dryDur);
            float[] data = new float[total];

            var rng = new ProceduralDsp.DeterministicRng(3851);
            var brassLp = new ProceduralDsp.StateVariableFilter();
            var form1 = new ProceduralDsp.StateVariableFilter();
            var breathSvf = new ProceduralDsp.StateVariableFilter();

            float p1 = 0f, pOct = 0f, pSub = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;

                // Appel solennel en quinte juste: G2 (98.0 Hz) -> glissando court -> D3 (146.83 Hz)
                float baseF;
                if (t < 0.21f)
                    baseF = 98.00f;
                else if (t < 0.27f)
                    baseF = Mathf.Lerp(98.00f, 146.83f, Mathf.SmoothStep(0f, 1f, (t - 0.21f) / 0.06f));
                else
                    baseF = 146.83f;

                float vibDepth = t > 0.30f ? 0.0075f * Mathf.Clamp01((t - 0.30f) / 0.14f) : 0.0015f;
                float f = baseF * (1f + vibDepth * Mathf.Sin(ProceduralDsp.TwoPi * 4.8f * t));

                p1 += ProceduralDsp.TwoPi * f / sr;
                pOct += ProceduralDsp.TwoPi * (f * 2.0f) / sr;
                pSub += ProceduralDsp.TwoPi * (f * 0.5f) / sr;

                float env = ProceduralDsp.AdsrEnv(t, dryDur, 0.045f, 0.08f, 0.86f, 0.16f);
                float raw = ProceduralDsp.WarmSaw(p1) * 0.58f
                    + ProceduralDsp.SoftPulse(p1, 0.34f, 3.1f) * 0.26f
                    + ProceduralDsp.GothicOrgan(pOct) * 0.24f;

                float cut = t < 0.24f
                    ? Mathf.Lerp(520f, 1550f, t / 0.24f)
                    : Mathf.Lerp(1950f, 980f, Mathf.Clamp01((t - 0.24f) / 0.40f));
                float body = brassLp.ProcessLowPass(raw, cut, 1.55f, sr);
                float bell = form1.ProcessBandPass(raw, 480f, 2.2f, sr) * 0.36f;
                float sub = ProceduralDsp.Sine(pSub) * 0.22f;

                float breathEnv = ProceduralDsp.AttackDecayEnv(t, 0.015f, 0.16f, 1.8f);
                float breath = breathSvf.ProcessBandPass(rng.NextSigned(), 920f, 2.0f, sr) * breathEnv * 0.16f;

                data[i] = (body * 0.78f + bell + sub) * env + breath;
            }

            ProceduralDsp.ApplyChorus(data, sr, 12f, 2.2f, 1.7f, 0.22f);
            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.24f, 0.68f, 0.42f, 0.36f, 20f);
            ProceduralDsp.NormalizeLoudness(wet, sr, -12.0f, 0.90f, 55f, 0.006f, 0.045f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // Fin de raid / survie (~0.50s): breve cadence veloutee de cloches resolutives (D5 -> G5).
        public static AudioClip CreateRaidSurvivedClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            float dryDur = 0.36f;
            int total = Mathf.RoundToInt(sr * dryDur);
            float[] data = new float[total];

            // Cadence veloutee D5 -> G5 (quarte resolutive d'apaisement)
            RetroToneSynth.AddBellNote(data, sr, 0.010f, 0.26f, 587.33f, 0.44f, 2.0f, 1.05f, 2.1f, 0.03f, 3881);
            RetroToneSynth.AddBellNote(data, sr, 0.125f, 0.23f, 783.99f, 0.50f, 2.0f, 0.95f, 2.0f, 0.03f, 3882);

            RetroToneSynth.AddGothicOrganChord(
                data, sr, 0.02f, 0.33f,
                new float[] { 196.00f, 293.66f, 392.00f },
                amp: 0.34f, attackSec: 0.035f, lpStartHz: 1450f, lpEndHz: 620f, resonanceQ: 1.1f);

            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.14f, 0.58f, 0.42f, 0.30f, 12f);
            ProceduralDsp.NormalizeLoudness(wet, sr, -14.0f, 0.90f, 120f, 0.004f, 0.032f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }
    }
}

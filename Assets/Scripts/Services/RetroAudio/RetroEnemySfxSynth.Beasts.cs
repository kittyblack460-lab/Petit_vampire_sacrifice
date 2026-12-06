using UnityEngine;

namespace CrimsonCampus
{
    // Synthese procedurale des ennemis bestiaux et spectraux:
    // Loups-Garous, Alpha/Fenrir, Molosses de Chasse et le Spectre Varehim.
    public static partial class RetroEnemySfxSynth
    {
        // Telegraphie d'elancement du loup (~0.34s): grognement guttural tendu + claquement de machoire a 0.22s.
        public static AudioClip CreateWolfTelegraphClip(string name, int variant = 0)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.34f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            int v = variant & 1;
            float pitchMul = v == 1 ? 1.07f : 0.96f;
            var rng = new ProceduralDsp.DeterministicRng(3101 + v * 43);
            var snarlF1 = new ProceduralDsp.StateVariableFilter();
            var snarlF2 = new ProceduralDsp.StateVariableFilter();
            var inhaleSvf = new ProceduralDsp.StateVariableFilter();
            var snapSvf = new ProceduralDsp.StateVariableFilter();

            float pGrowl = 0f, pSub = 0f, pSnap = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;

                // Grognement tendu ascendant de 0.00s a 0.23s
                float snarlEnv = ProceduralDsp.AdsrEnv(t, 0.24f, 0.035f, 0.04f, 0.88f, 0.04f);
                float uSnarl = Mathf.Clamp01(t / 0.22f);
                float fGrowl = Mathf.Lerp(108f, 168f, uSnarl * uSnarl) * pitchMul;
                pGrowl += ProceduralDsp.TwoPi * fGrowl / sr;
                pSub += ProceduralDsp.TwoPi * (fGrowl * 0.5f) / sr;

                float rattle = 0.52f + 0.48f * Mathf.Sin(ProceduralDsp.TwoPi * Mathf.Lerp(32f, 46f, uSnarl) * t);
                float rawVoice = (ProceduralDsp.WarmSaw(pGrowl) * 0.68f + ProceduralDsp.SoftPulse(pGrowl, 0.32f, 3.0f) * 0.32f) * rattle;
                float g1 = snarlF1.ProcessBandPass(rawVoice, Mathf.Lerp(340f, 560f, uSnarl), 2.8f, sr);
                float g2 = snarlF2.ProcessBandPass(rawVoice, Mathf.Lerp(860f, 1280f, uSnarl), 3.2f, sr);
                float snarl = (g1 * 0.85f + g2 * 0.45f + ProceduralDsp.Sine(pSub) * 0.34f) * snarlEnv * 0.72f;

                // Inspiration nasale rauque precedant le claquement
                float inhaleEnv = ProceduralDsp.AttackDecayEnv(t, 0.05f, 0.21f, 1.35f);
                float inhale = inhaleSvf.ProcessBandPass(rng.NextSigned(), Mathf.Lerp(950f, 1900f, uSnarl), 2.4f, sr) * inhaleEnv * 0.28f;

                // Claquement sec de machoire a t = 0.22s (signature d'alerte immediate)
                float snap = 0f;
                if (t >= 0.215f)
                {
                    float ts = t - 0.215f;
                    float fSnap = (250f + 720f * Mathf.Exp(-ts * 115f)) * pitchMul;
                    pSnap += ProceduralDsp.TwoPi * fSnap / sr;
                    float clickEnv = ProceduralDsp.AttackDecayEnv(ts, 0.0012f, 0.048f, 2.8f);
                    float jawTone = ProceduralDsp.Triangle(pSnap) * clickEnv * 0.55f;
                    float jawNoise = snapSvf.ProcessBandPass(rng.NextSigned(), Mathf.Lerp(2350f, 880f, Mathf.Clamp01(ts / 0.055f)), 2.6f, sr)
                        * ProceduralDsp.AttackDecayEnv(ts, 0.001f, 0.085f, 2.4f) * 0.92f;
                    snap = jawTone + jawNoise;
                }

                data[i] = snarl + inhale + snap;
            }

            ProceduralDsp.NormalizeLoudness(data, sr, -12.5f, 0.90f, 75f, 0.003f, 0.020f);
            return ProceduralDsp.CreateClip(name, data, sr);
        }

        // Bond / attaque du loup (~0.28s): grognement rauque explosif + fouet d'air et griffes 1800 -> 450 Hz.
        public static AudioClip CreateWolfLungeClip(string name, int variant = 0)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.28f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            int v = variant & 1;
            float pitchMul = v == 1 ? 1.06f : 0.95f;
            var rng = new ProceduralDsp.DeterministicRng(3151 + v * 47);
            var growlSvf = new ProceduralDsp.StateVariableFilter();
            var whooshSvf = new ProceduralDsp.StateVariableFilter();
            var clawSvf = new ProceduralDsp.StateVariableFilter();

            float pVoice = 0f, pSub = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;

                // Grognement d'attaque descendant tres nerveux
                float fVoice = Mathf.Lerp(215f, 102f, Mathf.Pow(p, 0.65f)) * pitchMul;
                pVoice += ProceduralDsp.TwoPi * fVoice / sr;
                pSub += ProceduralDsp.TwoPi * (fVoice * 0.5f) / sr;

                float rasp = 0.50f + 0.50f * Mathf.Sin(ProceduralDsp.TwoPi * 54f * t);
                float voiceEnv = ProceduralDsp.AttackDecayEnv(t, 0.006f, 0.21f, 1.85f);
                float raw = (ProceduralDsp.WarmSaw(pVoice) * 0.62f + ProceduralDsp.SoftPulse(pVoice, 0.28f, 3.3f) * 0.38f) * rasp;
                float vocal = growlSvf.ProcessBandPass(raw, Mathf.Lerp(740f, 360f, p), 2.1f, sr) * 0.88f
                    + ProceduralDsp.Sine(pSub) * 0.30f;

                // Balayage aerodynamique du bond (1800 -> 450 Hz)
                float whooshEnv = ProceduralDsp.AttackDecayEnv(t, 0.008f, duration, 1.75f);
                float whooshFc = Mathf.Lerp(1800f, 450f, Mathf.Pow(p, 0.72f)) * pitchMul;
                float whoosh = whooshSvf.ProcessBandPass(rng.NextSigned(), whooshFc, 1.85f, sr) * whooshEnv * 0.85f;

                // Triple griffure aigue au depart du saut
                float clawPulse = ProceduralDsp.AttackDecayEnv(t, 0.001f, 0.028f, 2.4f)
                    + ProceduralDsp.AttackDecayEnv(Mathf.Max(0f, t - 0.022f), 0.001f, 0.028f, 2.4f) * 0.82f
                    + ProceduralDsp.AttackDecayEnv(Mathf.Max(0f, t - 0.046f), 0.001f, 0.030f, 2.4f) * 0.65f;
                float claws = clawSvf.ProcessBandPass(rng.NextSigned(), Mathf.Lerp(3200f, 1750f, Mathf.Clamp01(t / 0.085f)), 3.2f, sr)
                    * clawPulse * 0.42f;

                data[i] = vocal * voiceEnv * 0.75f + whoosh + claws;
            }

            ProceduralDsp.NormalizeLoudness(data, sr, -13.5f, 0.90f, 85f, 0.002f, 0.018f);
            return ProceduralDsp.CreateClip(name, data, sr);
        }

        // Telegraphie de l'Alpha / Fenrir (~0.46s): double voix bestiale (octave + quinte) + grondement pectoral grave.
        public static AudioClip CreateAlphaTelegraphClip(string name, int variant = 0)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.46f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            int v = variant & 1;
            float pitchMul = v == 1 ? 1.045f : 0.965f;
            var rng = new ProceduralDsp.DeterministicRng(3201 + v * 53);
            var f1 = new ProceduralDsp.StateVariableFilter();
            var f2 = new ProceduralDsp.StateVariableFilter();
            var rumbleLp = new ProceduralDsp.OnePoleLowPass();
            var snapSvf = new ProceduralDsp.StateVariableFilter();

            float pLow = 0f, pFifth = 0f, pOct = 0f, pChest = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;

                // Grondement pectoral grave (60-110 Hz) enflant avant le bond
                float fChest = Mathf.Lerp(64f, 108f, Mathf.Sin(Mathf.Clamp01(p * 1.15f) * Mathf.PI * 0.72f)) * pitchMul;
                pChest += ProceduralDsp.TwoPi * fChest / sr;
                float chestEnv = ProceduralDsp.AdsrEnv(t, duration, 0.045f, 0.08f, 0.88f, 0.10f);
                float chest = (ProceduralDsp.Sine(pChest) * 0.78f + ProceduralDsp.Triangle(pChest * 2f) * 0.22f) * chestEnv * 0.70f;

                // Double voix bestiale (fondamentale + quinte + octave)
                float fBase = Mathf.Lerp(92f, 134f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(p / 0.72f))) * pitchMul;
                pLow += ProceduralDsp.TwoPi * fBase / sr;
                pFifth += ProceduralDsp.TwoPi * (fBase * 1.498f) / sr;
                pOct += ProceduralDsp.TwoPi * (fBase * 2.0f) / sr;

                float throatAm = 0.50f + 0.50f * Mathf.Sin(ProceduralDsp.TwoPi * Mathf.Lerp(21f, 30f, p) * t);
                float raw = (ProceduralDsp.WarmSaw(pLow) * 0.52f
                    + ProceduralDsp.SoftPulse(pFifth, 0.34f, 3.1f) * 0.34f
                    + ProceduralDsp.WarmSaw(pOct) * 0.28f) * throatAm;

                float v1 = f1.ProcessBandPass(raw, Mathf.Lerp(280f, 470f, p), 2.5f, sr);
                float v2 = f2.ProcessBandPass(raw, Mathf.Lerp(640f, 1060f, p), 3.0f, sr);
                float growl = (v1 * 0.90f + v2 * 0.52f) * chestEnv * 0.72f;

                // Grondement d'air / bruit guttural grave
                float airRumble = rumbleLp.Process(rng.NextSigned() * throatAm, 320f, sr) * chestEnv * 0.45f;

                // Claquement lourd de machoire alpha a t = 0.33s
                float clamp = 0f;
                if (t >= 0.325f)
                {
                    float tc = t - 0.325f;
                    float cEnv = ProceduralDsp.AttackDecayEnv(tc, 0.0015f, 0.095f, 2.3f);
                    clamp = snapSvf.ProcessBandPass(rng.NextSigned(), Mathf.Lerp(1750f, 520f, Mathf.Clamp01(tc / 0.095f)), 2.2f, sr) * cEnv * 0.85f;
                }

                data[i] = chest + growl + airRumble + clamp;
            }

            ProceduralDsp.ApplyChorus(data, sr, 10f, 2.1f, 2.4f, 0.24f);
            ProceduralDsp.NormalizeLoudness(data, sr, -12.0f, 0.90f, 55f, 0.004f, 0.025f);
            return ProceduralDsp.CreateClip(name, data, sr);
        }

        // Onde de choc sismique du Boss Loup (~0.58s): chute sous-basse 140 -> 36 Hz + fracture de pierre + echo de caverne.
        public static AudioClip CreateWolfBossShockwaveClip(string name, int variant = 0)
        {
            int sr = ProceduralDsp.SampleRate;
            float dryDur = 0.40f;
            int total = Mathf.RoundToInt(sr * dryDur);
            float[] data = new float[total];

            int v = variant & 1;
            float pitchMul = v == 1 ? 1.05f : 0.96f;
            var rng = new ProceduralDsp.DeterministicRng(3251 + v * 59);
            var earthSvf = new ProceduralDsp.StateVariableFilter();
            var crackSvf = new ProceduralDsp.StateVariableFilter();
            var debrisSvf = new ProceduralDsp.StateVariableFilter();

            float pSub = 0f, pPunch = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;

                // Impact sismique profond (140 -> 36 Hz)
                float fSub = (36f + 104f * Mathf.Exp(-t * 11.5f)) * pitchMul;
                pSub += ProceduralDsp.TwoPi * fSub / sr;
                pPunch += ProceduralDsp.TwoPi * (fSub * 2.02f) / sr;

                float subEnv = ProceduralDsp.AttackDecayEnv(t, 0.002f, 0.38f, 1.65f);
                float sub = (ProceduralDsp.Sine(pSub) * 0.82f + ProceduralDsp.Triangle(pPunch) * 0.26f * Mathf.Exp(-t * 14f)) * subEnv;

                // Fracture de roche et terre (double eclat 0.00s et 0.048s)
                float rockEnv = ProceduralDsp.AttackDecayEnv(t, 0.0015f, 0.26f, 1.95f);
                float rock = earthSvf.ProcessBandPass(rng.NextSigned(), Mathf.Lerp(540f, 180f, p), 1.4f, sr) * rockEnv * 0.76f;

                float c1 = ProceduralDsp.AttackDecayEnv(t, 0.001f, 0.075f, 2.5f);
                float c2 = ProceduralDsp.AttackDecayEnv(Mathf.Max(0f, t - 0.048f), 0.0015f, 0.11f, 2.4f) * 0.72f;
                float crack = crackSvf.ProcessBandPass(rng.NextSigned(), Mathf.Lerp(2650f, 920f, p), 2.1f, sr) * (c1 + c2) * 0.65f;

                // Projection de gravats fins
                float debEnv = ProceduralDsp.AttackDecayEnv(Mathf.Max(0f, t - 0.03f), 0.01f, 0.28f, 2.2f);
                float debris = debrisSvf.ProcessBandPass(rng.NextSigned(), Mathf.Lerp(3400f, 1200f, p), 2.8f, sr) * debEnv * 0.22f;

                data[i] = sub + rock + crack + debris;
            }

            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.18f, 0.60f, 0.56f, 0.32f, 11f);
            ProceduralDsp.NormalizeLoudness(wet, sr, -12.0f, 0.90f, 32f, 0.002f, 0.032f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // Aboiement agile de Molosse (~0.30s): double aboiement sec ("yip-bark!") en bande 900-3200 Hz.
        public static AudioClip CreateHoundBarkClip(string name, int variant = 0)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.30f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            int v = ((variant % 3) + 3) % 3;
            float pitchMul = v == 1 ? 1.09f : (v == 2 ? 0.93f : 1.0f);
            float secondStart = v == 1 ? 0.125f : (v == 2 ? 0.146f : 0.136f);

            var rng = new ProceduralDsp.DeterministicRng(3301 + v * 61);
            var f1 = new ProceduralDsp.StateVariableFilter();
            var f2 = new ProceduralDsp.StateVariableFilter();
            var snoutSvf = new ProceduralDsp.StateVariableFilter();

            float p1 = 0f, p2 = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float sample = 0f;

                // 1er aboiement vif ("yip") : 0.004s -> 0.104s
                if (t >= 0.004f && t < 0.112f)
                {
                    float tb = t - 0.004f;
                    float u = Mathf.Clamp01(tb / 0.105f);
                    float f = (u < 0.35f
                        ? Mathf.Lerp(540f, 840f, u / 0.35f)
                        : Mathf.Lerp(840f, 430f, (u - 0.35f) / 0.65f)) * pitchMul;
                    p1 += ProceduralDsp.TwoPi * f / sr;

                    float env = ProceduralDsp.AttackDecayEnv(tb, 0.005f, 0.105f, 2.0f);
                    float raw = ProceduralDsp.SoftPulse(p1, 0.28f, 3.2f) * 0.64f + ProceduralDsp.WarmSaw(p1) * 0.36f;
                    float vox = f1.ProcessBandPass(raw, 1080f * pitchMul, 2.7f, sr) * 0.85f
                        + f2.ProcessBandPass(raw, 2320f * pitchMul, 3.4f, sr) * 0.65f;
                    float puff = snoutSvf.ProcessBandPass(rng.NextSigned(), 2850f, 2.4f, sr) * 0.28f;
                    sample += (vox + puff) * env * 0.88f;
                }

                // 2e aboiement sec ("bark!") : secondStart -> +0.142s
                if (t >= secondStart && t < secondStart + 0.148f)
                {
                    float tb = t - secondStart;
                    float u = Mathf.Clamp01(tb / 0.142f);
                    float f = (u < 0.28f
                        ? Mathf.Lerp(470f, 750f, u / 0.28f)
                        : Mathf.Lerp(750f, 345f, (u - 0.28f) / 0.72f)) * pitchMul;
                    p2 += ProceduralDsp.TwoPi * f / sr;

                    float env = ProceduralDsp.AttackDecayEnv(tb, 0.004f, 0.142f, 2.15f);
                    float raw = ProceduralDsp.SoftPulse(p2, 0.30f, 3.4f) * 0.60f + ProceduralDsp.WarmSaw(p2) * 0.40f;
                    float vox = f1.ProcessBandPass(raw, 940f * pitchMul, 2.5f, sr) * 0.92f
                        + f2.ProcessBandPass(raw, 2080f * pitchMul, 3.2f, sr) * 0.62f;
                    float puff = snoutSvf.ProcessBandPass(rng.NextSigned(), 2550f, 2.2f, sr) * 0.32f;
                    sample += (vox + puff) * env;
                }

                data[i] = sample;
            }

            ProceduralDsp.NormalizeLoudness(data, sr, -13.5f, 0.90f, 180f, 0.002f, 0.018f);
            return ProceduralDsp.CreateClip(name, data, sr);
        }

        // Dispersion de meute par le Molosse (~0.34s): morsure claquante + triple jappement agite + bruissement.
        public static AudioClip CreateHoundScatterClip(string name, int variant = 0)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.34f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            int v = variant & 1;
            float pitchMul = v == 1 ? 1.07f : 0.95f;
            var rng = new ProceduralDsp.DeterministicRng(3351 + v * 67);
            var biteSvf = new ProceduralDsp.StateVariableFilter();
            var yipF1 = new ProceduralDsp.StateVariableFilter();
            var yipF2 = new ProceduralDsp.StateVariableFilter();
            var rustleSvf = new ProceduralDsp.StateVariableFilter();

            float[] yipStarts = { 0.052f, 0.138f, 0.222f };
            float[] yipFreqs = { 690f, 770f, 620f };
            float[] pYips = new float[3];
            float pBite = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float sample = 0f;

                // Morsure initiale seche (0.00s - 0.055s)
                if (t < 0.065f)
                {
                    float fBite = (320f + 980f * Mathf.Exp(-t * 130f)) * pitchMul;
                    pBite += ProceduralDsp.TwoPi * fBite / sr;
                    float bEnv = ProceduralDsp.AttackDecayEnv(t, 0.001f, 0.052f, 2.8f);
                    float tooth = ProceduralDsp.Triangle(pBite) * bEnv * 0.50f;
                    float crunch = biteSvf.ProcessBandPass(rng.NextSigned(), Mathf.Lerp(2800f, 1050f, Mathf.Clamp01(t / 0.055f)), 2.5f, sr) * bEnv * 0.95f;
                    sample += tooth + crunch;
                }

                // Triple jappement agite staccato
                for (int k = 0; k < 3; k++)
                {
                    float dt = t - yipStarts[k];
                    if (dt < 0f || dt >= 0.088f) continue;

                    float u = dt / 0.088f;
                    float f = yipFreqs[k] * pitchMul * (1f + 0.26f * Mathf.Sin(u * Mathf.PI) - 0.22f * u);
                    pYips[k] += ProceduralDsp.TwoPi * f / sr;

                    float env = ProceduralDsp.AttackDecayEnv(dt, 0.004f, 0.086f, 2.1f);
                    float raw = ProceduralDsp.SoftPulse(pYips[k], 0.26f, 3.2f) * 0.65f + ProceduralDsp.WarmSaw(pYips[k]) * 0.35f;
                    float vox = yipF1.ProcessBandPass(raw, 1180f * pitchMul, 2.8f, sr) * 0.78f
                        + yipF2.ProcessBandPass(raw, 2450f * pitchMul, 3.4f, sr) * 0.56f;
                    sample += vox * env * (0.85f - k * 0.08f);
                }

                // Bruissement rapide de fuite / griffes
                float rEnv = ProceduralDsp.AdsrEnv(t, duration, 0.015f, 0.08f, 0.45f, 0.09f);
                float rMod = 0.55f + 0.45f * Mathf.Sin(ProceduralDsp.TwoPi * 26f * t);
                float rustle = rustleSvf.ProcessBandPass(rng.NextSigned(), Mathf.Lerp(3200f, 1650f, t / duration), 2.0f, sr) * rEnv * rMod * 0.30f;

                data[i] = sample + rustle;
            }

            ProceduralDsp.NormalizeLoudness(data, sr, -13.0f, 0.90f, 160f, 0.002f, 0.018f);
            return ProceduralDsp.CreateClip(name, data, sr);
        }

        // Apparition de Varehim (~0.88s): choeur / verre frotte en triton dissonant enfle a l'envers + double battement grave + reverb cathedrale.
        public static AudioClip CreateVarehimSpawnClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            float dryDur = 0.58f;
            int total = Mathf.RoundToInt(sr * dryDur);
            float[] data = new float[total];

            var rng = new ProceduralDsp.DeterministicRng(3401);
            var choirF1 = new ProceduralDsp.StateVariableFilter();
            var choirF2 = new ProceduralDsp.StateVariableFilter();
            var mistSvf = new ProceduralDsp.StateVariableFilter();

            // Triton occulte spectral: F#4 (369.99), C5 (523.25), D#5 (622.25)
            float[] freqs = { 369.99f, 523.25f, 622.25f };
            float[] pCar = new float[freqs.Length];
            float[] pMod = new float[freqs.Length];
            float pBeat1 = 0f, pBeat2 = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;

                // Double battement de coeur abyssal ("lub-dub" a 0.03s et 0.21s)
                float hb = 0f;
                if (t >= 0.03f && t < 0.20f)
                {
                    float tb = t - 0.03f;
                    float fb = 38f + 28f * Mathf.Exp(-tb * 24f);
                    pBeat1 += ProceduralDsp.TwoPi * fb / sr;
                    hb += ProceduralDsp.Sine(pBeat1) * ProceduralDsp.AttackDecayEnv(tb, 0.008f, 0.16f, 2.2f) * 0.78f;
                }
                if (t >= 0.21f && t < 0.42f)
                {
                    float tb = t - 0.21f;
                    float fb = 41f + 34f * Mathf.Exp(-tb * 22f);
                    pBeat2 += ProceduralDsp.TwoPi * fb / sr;
                    hb += ProceduralDsp.Sine(pBeat2) * ProceduralDsp.AttackDecayEnv(tb, 0.007f, 0.19f, 2.0f) * 0.92f;
                }

                // Enveloppe inversee qui enfle jusqu'au pic spectral (0.50s) puis coupe net dans la reverb
                float swell = p < 0.86f
                    ? Mathf.Pow(p / 0.86f, 1.75f)
                    : Mathf.Cos(((p - 0.86f) / 0.14f) * Mathf.PI * 0.5f);

                float vib = 1f + 0.006f * Mathf.Sin(ProceduralDsp.TwoPi * 5.4f * t);
                float glassSum = 0f;
                float choirRaw = 0f;

                for (int k = 0; k < freqs.Length; k++)
                {
                    float fk = freqs[k] * vib;
                    pCar[k] += ProceduralDsp.TwoPi * fk / sr;
                    pMod[k] += ProceduralDsp.TwoPi * (fk * 2.756f) / sr;
                    // Verre frotte cristallin + harmonique fantome
                    glassSum += ProceduralDsp.FmTone(pCar[k], pMod[k], 0.42f * swell) * 0.42f
                        + ProceduralDsp.Sine(pCar[k] * 2f) * 0.16f;
                    choirRaw += ProceduralDsp.WarmSaw(pCar[k]) * 0.35f;
                }

                float vocal = choirF1.ProcessBandPass(choirRaw, Mathf.Lerp(620f, 940f, p), 3.6f, sr) * 0.75f
                    + choirF2.ProcessBandPass(choirRaw, Mathf.Lerp(1420f, 2050f, p), 4.2f, sr) * 0.52f;
                float mist = mistSvf.ProcessBandPass(rng.NextSigned(), Mathf.Lerp(900f, 3400f, p * p), 2.8f, sr) * swell * 0.28f;

                data[i] = hb + (glassSum * 0.52f + vocal * 0.65f) * swell + mist;
            }

            ProceduralDsp.ApplyChorus(data, sr, 13f, 2.8f, 1.9f, 0.30f);
            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.30f, 0.74f, 0.36f, 0.44f, 18f);
            ProceduralDsp.NormalizeLoudness(wet, sr, -11.8f, 0.90f, 38f, 0.005f, 0.045f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // Scellement d'Autel par Varehim (~0.76s): chaines spectrales lourdes qui claquent + orgue triton verrouille + carillon lugubre.
        public static AudioClip CreateVarehimAltarSealClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            float dryDur = 0.52f;
            int total = Mathf.RoundToInt(sr * dryDur);
            float[] data = new float[total];

            var rng = new ProceduralDsp.DeterministicRng(3457);
            var chainHi = new ProceduralDsp.StateVariableFilter();
            var chainMid = new ProceduralDsp.StateVariableFilter();
            float pSub = 0f, pIron1 = 0f, pIron2 = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float sample = 0f;

                // Bruit de chaines metalliques tendues qui se resserrent (0.00s -> 0.14s)
                if (t < 0.16f)
                {
                    float cEnv = ProceduralDsp.AttackDecayEnv(t, 0.006f, 0.155f, 1.35f);
                    float clinkPulse = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(ProceduralDsp.TwoPi * 34f * t));
                    float n = rng.NextSigned();
                    float links = chainHi.ProcessBandPass(n, 3850f, 4.2f, sr) * 0.62f
                        + chainMid.ProcessBandPass(n, 2150f, 3.6f, sr) * 0.52f;
                    sample += links * cEnv * clinkPulse * 0.72f;
                }

                // Verrouillage massif de fer a t = 0.12s
                if (t >= 0.115f)
                {
                    float tl = t - 0.115f;
                    float fSub = 42f + 78f * Mathf.Exp(-tl * 16f);
                    pSub += ProceduralDsp.TwoPi * fSub / sr;
                    pIron1 += ProceduralDsp.TwoPi * 642f / sr;
                    pIron2 += ProceduralDsp.TwoPi * 1580f / sr;

                    float thudEnv = ProceduralDsp.AttackDecayEnv(tl, 0.0015f, 0.24f, 2.1f);
                    float ironEnv = ProceduralDsp.AttackDecayEnv(tl, 0.001f, 0.20f, 2.8f);
                    float slam = ProceduralDsp.Sine(pSub) * thudEnv * 0.84f;
                    float ironRing = (ProceduralDsp.FmTone(pIron1, pIron2, 1.8f * Mathf.Exp(-tl * 22f)) * 0.55f
                        + ProceduralDsp.Sine(pIron2 * 1.65f) * 0.25f) * ironEnv * 0.58f;
                    sample += slam + ironRing;
                }

                data[i] = sample;
            }

            // Orgue sombre en triton verrouille (F#2, C3, F#3, C4)
            RetroToneSynth.AddGothicOrganChord(
                data, sr, 0.12f, 0.39f,
                new float[] { 92.50f, 130.81f, 185.00f, 261.63f },
                amp: 0.54f, attackSec: 0.015f, lpStartHz: 2100f, lpEndHz: 460f, resonanceQ: 1.55f);

            // Carillon spectral lugubre descendant (D#5 -> A4)
            RetroToneSynth.AddBellNote(data, sr, 0.14f, 0.36f, 622.25f, 0.32f, 2.756f, 1.45f, 2.4f, 0.03f, 3471);
            RetroToneSynth.AddBellNote(data, sr, 0.24f, 0.27f, 440.00f, 0.26f, 2.756f, 1.25f, 2.5f, 0.02f, 3472);

            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.24f, 0.68f, 0.40f, 0.38f, 14f);
            ProceduralDsp.NormalizeLoudness(wet, sr, -12.0f, 0.90f, 40f, 0.002f, 0.038f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }
    }
}

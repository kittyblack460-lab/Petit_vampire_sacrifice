using UnityEngine;

namespace CrimsonCampus
{
    // Synthese procedurale multicouche v4: Boss, Personnages Mysteres, Missions, Lune & Nuit Eternelle.
    public static class RetroV4SfxSynth
    {
        // Entree de Boss: grondement sismique + accord d'orgue/cuivres sombres + choc de chaines + reverb.
        public static AudioClip CreateBossSpawnClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.95f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            var rng = new ProceduralDsp.DeterministicRng(2001);
            var clangSvf = new ProceduralDsp.StateVariableFilter();
            float subPhase = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;

                // Impact sous-basse profond (130Hz -> 42Hz)
                float subF = 42f + 88f * Mathf.Exp(-t * 6.5f);
                subPhase += ProceduralDsp.TwoPi * subF / sr;
                float subEnv = ProceduralDsp.AdsrEnv(t, duration, 0.008f, 0.25f, 0.65f, 0.40f);
                float sub = ProceduralDsp.Sine(subPhase) * subEnv * 0.76f;

                // Claquement de grille/chaines metalliques a l'apparition
                float clangEnv = ProceduralDsp.AttackDecayEnv(t, 0.002f, 0.16f, 2.3f);
                float clang = clangSvf.ProcessBandPass(rng.NextSigned(), Mathf.Lerp(1900f, 680f, p), 3.2f, sr) * clangEnv * 0.58f;

                data[i] = sub + clang;
            }

            // Orgue cathedrale colossal (D2, A2, Eb3, D3 — tension gothique menacante)
            RetroToneSynth.AddGothicOrganChord(
                data, sr, 0.02f, 0.88f,
                new float[] { 73.42f, 110.00f, 155.56f, 220.00f },
                amp: 0.72f, attackSec: 0.06f, lpStartHz: 2400f, lpEndHz: 460f, resonanceQ: 1.6f);

            RetroToneSynth.AddCathedralBell(data, sr, 0.01f, 0.85f, 110f, 0.52f, 2010);

            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.68f, 0.74f, 0.44f, 0.42f, 20f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.48f, 0.92f, 0.003f, 0.06f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // Impact sur Boss: punch sous-basse sec + craquement filtre + eclat d'armure metallique.
        public static AudioClip CreateBossHitClip(string name)
        {
            return CreateBossHitClip(name, 0);
        }

        public static AudioClip CreateBossHitClip(string name, int variant)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.21f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            var rng = new ProceduralDsp.DeterministicRng(777 + variant * 67);
            var crunchSvf = new ProceduralDsp.StateVariableFilter();
            var metalSvf = new ProceduralDsp.StateVariableFilter();

            float shift = variant == 1 ? 1.06f : (variant == 2 ? 0.94f : 1.0f);
            float subPhase = 0f;
            float bodyPhase = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;

                float fSub = (52f + 150f * Mathf.Exp(-t * 28f)) * shift;
                subPhase += ProceduralDsp.TwoPi * fSub / sr;
                bodyPhase += ProceduralDsp.TwoPi * (fSub * 2.15f) / sr;

                float punchEnv = ProceduralDsp.AttackDecayEnv(t, 0.0015f, 0.17f, 2.2f);
                float sub = ProceduralDsp.Sine(subPhase) * punchEnv * 0.85f;
                float body = ProceduralDsp.SoftPulse(bodyPhase, 0.35f, 3.2f) * ProceduralDsp.AttackDecayEnv(t, 0.001f, 0.09f, 2.5f) * 0.42f;

                float crunchEnv = ProceduralDsp.AttackDecayEnv(t, 0.001f, 0.095f, 2.6f);
                float crunch = crunchSvf.ProcessBandPass(rng.NextSigned(), Mathf.Lerp(2100f, 520f, p), 1.6f, sr) * crunchEnv * 0.72f;

                float metalEnv = ProceduralDsp.AttackDecayEnv(t, 0.001f, 0.13f, 3.0f);
                float metal = metalSvf.ProcessBandPass(rng.NextSigned(), 3400f * shift, 5.5f, sr) * metalEnv * 0.35f;

                data[i] = sub + body + crunch + metal;
            }

            ProceduralDsp.FinalizeBuffer(data, sr, 1.5f, 0.90f, 0.0015f, 0.015f);
            return ProceduralDsp.CreateClip(name, data, sr);
        }

        // Victoire sur Boss: choc de liberation + fanfare gothique heroique + grand accord final reverbere.
        public static AudioClip CreateBossDefeatClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 1.15f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            // Choc initial de dissipation du boss
            float subPhase = 0f;
            for (int i = 0; i < Mathf.RoundToInt(sr * 0.32f); i++)
            {
                float t = i / (float)sr;
                float f = 44f + 120f * Mathf.Exp(-t * 14f);
                subPhase += ProceduralDsp.TwoPi * f / sr;
                data[i] += ProceduralDsp.Sine(subPhase) * ProceduralDsp.AttackDecayEnv(t, 0.003f, 0.30f, 2.0f) * 0.65f;
            }

            // Cadence heroique Mi mineur -> Mi majeur / quinte ouverte (E4, G4, B4, E5, F#5, G#5, B5)
            float[] notes = { 329.63f, 392.00f, 493.88f, 659.25f, 783.99f, 987.77f, 1318.51f };
            for (int n = 0; n < notes.Length; n++)
            {
                RetroToneSynth.AddBellNote(
                    data, sr,
                    startSec: 0.03f + n * 0.075f,
                    durationSec: 0.42f,
                    freq: notes[n],
                    amp: 0.34f + n * 0.025f,
                    modRatio: 2.0f,
                    modIndex: 1.5f,
                    decayCurve: 2.1f,
                    sparkleNoise: 0.04f,
                    rngSeed: 2200 + n);
            }

            RetroToneSynth.AddGothicOrganChord(
                data, sr, 0.48f, 0.65f,
                new float[] { 164.81f, 246.94f, 329.63f, 493.88f, 659.25f },
                amp: 0.64f, attackSec: 0.06f, lpStartHz: 1400f, lpEndHz: 3800f, resonanceQ: 1.3f);

            RetroToneSynth.AddCathedralBell(data, sr, 0.50f, 0.64f, 329.63f, 0.42f, 2250);

            ProceduralDsp.ApplyChorus(data, sr, 11f, 2.2f, 2.2f, 0.28f);
            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.72f, 0.73f, 0.36f, 0.40f, 18f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.3f, 0.90f, 0.003f, 0.065f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // Carillon mystere: celesta / boite a musique arcane avec echo ethere.
        public static AudioClip CreateMysteryChimeClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.52f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            // Motif mystique (Sol majeur 9 / Lydien: G5, B5, D6, F#6)
            float[] notes = { 783.99f, 987.77f, 1174.66f, 1479.98f };
            for (int n = 0; n < notes.Length; n++)
            {
                RetroToneSynth.AddBellNote(
                    data, sr,
                    startSec: n * 0.068f,
                    durationSec: 0.34f,
                    freq: notes[n],
                    amp: 0.38f,
                    modRatio: 3.0f,
                    modIndex: 0.95f,
                    decayCurve: 2.2f,
                    sparkleNoise: 0.03f,
                    rngSeed: 2400 + n);
            }

            ProceduralDsp.ApplyChorus(data, sr, 9f, 2.4f, 3.0f, 0.26f);
            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.42f, 0.64f, 0.30f, 0.34f, 16f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.15f, 0.85f, 0.003f, 0.04f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // Mission accomplie: motif baroque vif et gratifiant + cloche brillante.
        public static AudioClip CreateMissionCompleteClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.56f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.50f, 1318.51f };
            for (int n = 0; n < notes.Length; n++)
            {
                RetroToneSynth.AddBellNote(
                    data, sr,
                    startSec: n * 0.056f,
                    durationSec: 0.30f,
                    freq: notes[n],
                    amp: 0.34f + n * 0.03f,
                    modRatio: 2.0f,
                    modIndex: 1.45f,
                    decayCurve: 2.2f,
                    sparkleNoise: 0.045f,
                    rngSeed: 2500 + n);
            }

            RetroToneSynth.AddGothicOrganChord(
                data, sr, 0.20f, 0.34f,
                new float[] { 261.63f, 392.00f, 523.25f },
                amp: 0.34f, attackSec: 0.025f, lpStartHz: 2400f, lpEndHz: 1100f, resonanceQ: 1.1f);

            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.32f, 0.60f, 0.34f, 0.28f, 12f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.22f, 0.88f, 0.002f, 0.03f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // Offrande a la Lune Eternelle: bol de cristal lunaire + choeur ethere + reverb.
        public static AudioClip CreateMoonOfferClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.62f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            RetroToneSynth.AddGothicOrganChord(
                data, sr, 0.01f, 0.58f,
                new float[] { 146.83f, 293.66f, 440.00f, 587.33f },
                amp: 0.50f, attackSec: 0.06f, lpStartHz: 800f, lpEndHz: 2600f, resonanceQ: 1.4f);

            RetroToneSynth.AddBellNote(data, sr, 0.02f, 0.54f, 587.33f, 0.40f, 2.0f, 1.1f, 1.8f, 0.03f, 2601);
            RetroToneSynth.AddBellNote(data, sr, 0.10f, 0.50f, 880.00f, 0.34f, 2.0f, 1.0f, 1.9f, 0.03f, 2602);
            RetroToneSynth.AddBellNote(data, sr, 0.19f, 0.42f, 1174.66f, 0.26f, 2.0f, 0.9f, 2.1f, 0.03f, 2603);

            ProceduralDsp.ApplyChorus(data, sr, 13f, 2.4f, 1.9f, 0.30f);
            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.52f, 0.68f, 0.34f, 0.38f, 16f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.2f, 0.88f, 0.005f, 0.05f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // Nuit Eternelle: apotheose nocturne majestueuse — arpege celeste + grand orgue + cloches d'argent + cathedrale.
        public static AudioClip CreateEternalNightClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 1.48f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            // Sous-basse majestueuse en La
            float subPhase = 0f;
            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                subPhase += ProceduralDsp.TwoPi * 55f / sr;
                float env = ProceduralDsp.AdsrEnv(t, duration, 0.12f, 0.22f, 0.72f, 0.55f);
                data[i] += ProceduralDsp.Sine(subPhase) * env * 0.46f;
            }

            // Arpege celeste nocturne (La majeur / quintes brillantes)
            float[] notes = { 220f, 277.18f, 329.63f, 440f, 554.37f, 659.25f, 880f, 1108.73f };
            for (int n = 0; n < notes.Length; n++)
            {
                RetroToneSynth.AddBellNote(
                    data, sr,
                    startSec: n * 0.072f,
                    durationSec: 0.56f,
                    freq: notes[n],
                    amp: 0.30f + n * 0.02f,
                    modRatio: 2.0f,
                    modIndex: 1.25f,
                    decayCurve: 1.85f,
                    sparkleNoise: 0.04f,
                    rngSeed: 2700 + n);
            }

            // Grand accord d'orgue & choeur nocturne
            RetroToneSynth.AddGothicOrganChord(
                data, sr, 0.46f, 0.98f,
                new float[] { 110f, 164.81f, 220f, 277.18f, 329.63f, 440f, 659.25f },
                amp: 0.68f, attackSec: 0.12f, lpStartHz: 750f, lpEndHz: 3900f, resonanceQ: 1.4f);

            RetroToneSynth.AddCathedralBell(data, sr, 0.54f, 0.90f, 220f, 0.44f, 2750);

            ProceduralDsp.ApplyChorus(data, sr, 14f, 2.8f, 1.7f, 0.34f);
            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.85f, 0.76f, 0.36f, 0.44f, 20f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.28f, 0.90f, 0.006f, 0.08f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // Morsure de crocs de vampire sur le logo Unity (splash screen):
        // claquement sec des crocs + craquement visceral + impact sous-basse + bref accord gothique sombre.
        public static AudioClip CreateSplashBiteClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.72f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            var rng = new ProceduralDsp.DeterministicRng(9041);
            var snapSvf = new ProceduralDsp.StateVariableFilter();
            var crunchSvf = new ProceduralDsp.StateVariableFilter();
            var hissSvf = new ProceduralDsp.StateVariableFilter();
            float subPhase = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;

                // Impact sous-basse sec de la machoire qui se referme
                float subF = 44f + 165f * Mathf.Exp(-t * 24f);
                subPhase += ProceduralDsp.TwoPi * subF / sr;
                float subEnv = ProceduralDsp.AttackDecayEnv(t, 0.001f, 0.24f, 2.4f);
                float sub = ProceduralDsp.Sine(subPhase) * subEnv * 0.86f;

                // Claquement incisif des crocs (aigu 3.8kHz -> 1.4kHz)
                float snapEnv = ProceduralDsp.AttackDecayEnv(t, 0.0008f, 0.055f, 2.8f);
                float snap = snapSvf.ProcessBandPass(rng.NextSigned(), Mathf.Lerp(3800f, 1400f, Mathf.Clamp01(t / 0.06f)), 3.0f, sr) * snapEnv * 0.95f;

                // Craquement / perforation (double impulsion 0.015s et 0.065s)
                float c1 = ProceduralDsp.AttackDecayEnv(Mathf.Max(0f, t - 0.012f), 0.002f, 0.11f, 2.5f);
                float c2 = ProceduralDsp.AttackDecayEnv(Mathf.Max(0f, t - 0.055f), 0.003f, 0.14f, 2.4f);
                float crunch = crunchSvf.ProcessBandPass(rng.NextSigned(), Mathf.Lerp(1800f, 480f, p), 1.7f, sr) * (c1 * 0.72f + c2 * 0.48f);

                // Souffle / sifflement sanglant bref
                float hissEnv = ProceduralDsp.AttackDecayEnv(Mathf.Max(0f, t - 0.04f), 0.015f, 0.28f, 1.9f);
                float hiss = hissSvf.ProcessBandPass(rng.NextSigned(), Mathf.Lerp(4600f, 2200f, p), 2.2f, sr) * hissEnv * 0.28f;

                data[i] = sub + snap + crunch + hiss;
            }

            // Sting gothique mineur bref en arriere-plan (D2, A2, F3)
            RetroToneSynth.AddGothicOrganChord(
                data, sr, 0.03f, 0.62f,
                new float[] { 73.42f, 110.00f, 174.61f },
                amp: 0.42f, attackSec: 0.025f, lpStartHz: 1800f, lpEndHz: 420f, resonanceQ: 1.5f);

            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.42f, 0.62f, 0.36f, 0.28f, 16f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.45f, 0.92f, 0.001f, 0.04f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // Note douce de harpe / boite a musique gothique (timbre pur, attaque veloutee, zero stridence).
        private static void AddStoryHarpNote(
            float[] data,
            int sr,
            float startSec,
            float durationSec,
            float freq,
            float amp,
            float decayRate = 3.6f,
            float attackSec = 0.009f,
            bool musicBoxSparkle = true)
        {
            if (data == null || durationSec <= 0.01f || freq <= 40f) return;
            int start = Mathf.Max(0, Mathf.RoundToInt(startSec * sr));
            int len = Mathf.Min(data.Length - start, Mathf.RoundToInt(durationSec * sr));
            if (len <= 0) return;

            var lp = new ProceduralDsp.OnePoleLowPass();
            float p1 = 0f, p1b = 0f, p2 = 0f, p3 = 0f, pSub = 0f;
            float safeAttack = Mathf.Max(0.003f, attackSec);
            float fStartLp = Mathf.Min(4200f, freq * 4.6f);
            float fEndLp = Mathf.Min(2100f, freq * 2.0f);

            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float u = i / (float)len;

                float att = t < safeAttack
                    ? (0.5f - 0.5f * Mathf.Cos(Mathf.PI * (t / safeAttack)))
                    : 1f;
                float decay = Mathf.Exp(-t * decayRate);
                float tailFade = u > 0.80f
                    ? (0.5f + 0.5f * Mathf.Cos(Mathf.PI * ((u - 0.80f) / 0.20f)))
                    : 1f;
                float env = att * decay * tailFade;

                p1 += ProceduralDsp.TwoPi * freq / sr;
                p1b += ProceduralDsp.TwoPi * (freq * 1.0022f) / sr;
                p2 += ProceduralDsp.TwoPi * (freq * 2.0f) / sr;
                p3 += ProceduralDsp.TwoPi * (freq * 3.0f) / sr;
                pSub += ProceduralDsp.TwoPi * (freq * 0.5f) / sr;

                float h2Env = Mathf.Exp(-t * (decayRate * 1.55f));
                float h3Env = Mathf.Exp(-t * (decayRate * 2.75f));

                float tone = ProceduralDsp.Sine(p1) * 0.62f
                    + ProceduralDsp.Sine(p1b) * 0.18f
                    + ProceduralDsp.Sine(p2) * 0.20f * h2Env;

                if (musicBoxSparkle)
                    tone += ProceduralDsp.Sine(p3) * 0.075f * h3Env;

                if (freq >= 440f)
                    tone += ProceduralDsp.Sine(pSub) * 0.07f;

                float cutoff = Mathf.Lerp(fStartLp, fEndLp, u);
                float warm = lp.Process(tone, cutoff, sr);
                data[start + i] += warm * env * amp;
            }
        }

        // Tourne de page tres douce et feutree (cinematique d'histoire):
        // souffle soyeux de parchemin filtre passe-bas (zero gresillement) + minuscule effleurement de harpe.
        public static AudioClip CreateStoryPageTurnClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 0.26f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            var rngSweep = new ProceduralDsp.DeterministicRng(9211);
            var rngSettle = new ProceduralDsp.DeterministicRng(9241);
            var pinkLp = new ProceduralDsp.OnePoleLowPass();
            var sweepSvf = new ProceduralDsp.StateVariableFilter();
            var settleSvf = new ProceduralDsp.StateVariableFilter();
            var cleanHp = new ProceduralDsp.OnePoleHighPass();
            var smoothLp1 = new ProceduralDsp.OnePoleLowPass();
            var smoothLp2 = new ProceduralDsp.OnePoleLowPass();

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                float p = i / (float)total;

                // Bruit adouci (teinte rose/velours) sans aucune stridence haute frequence
                float softNoise = pinkLp.Process(rngSweep.NextSigned(), 1250f, sr);

                // Souffle veloute lorsque la page glisse doucement
                float liftArc = Mathf.Sin(Mathf.PI * p);
                float sweepHz = Mathf.Lerp(430f, 1020f, liftArc);
                float sweepEnv = ProceduralDsp.AttackDecayEnv(t, 0.065f, duration, 1.55f);
                float sweep = sweepSvf.ProcessBandPass(softNoise, sweepHz, 0.92f, sr) * sweepEnv * 0.64f;

                // Repose feutree du feuillet en fin de geste
                float settleT = Mathf.Max(0f, t - 0.105f);
                float settleEnv = ProceduralDsp.AttackDecayEnv(settleT, 0.036f, 0.145f, 1.85f);
                float settleHz = Mathf.Lerp(270f, 165f, Mathf.Clamp01(settleT / 0.145f));
                float settle = settleSvf.ProcessBandPass(rngSettle.NextSigned(), settleHz, 0.95f, sr) * settleEnv * 0.28f;

                float sample = sweep + settle;
                sample = cleanHp.Process(sample, 130f, sr);
                sample = smoothLp1.Process(sample, 2400f, sr);
                sample = smoothLp2.Process(sample, 2200f, sr);
                data[i] = sample;
            }

            // Tres discret soupir harmonique de harpe en Sol mineur (D5) pour adoucir la transition
            AddStoryHarpNote(data, sr, 0.045f, 0.20f, 587.33f, amp: 0.075f, decayRate: 7.5f, attackSec: 0.018f, musicBoxSparkle: false);

            // Courte reverb intime de bibliotheque (~0.36s total)
            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.10f, 0.34f, 0.72f, 0.16f, 6f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.00f, 0.38f, 0.022f, 0.065f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // Revelation feerique (cinematique d'histoire — Morgana & revelation finale):
        // arpege de harpe et boite a musique en Sol mineur add9 (en harmonie avec la valse) + voile doux.
        public static AudioClip CreateStoryInkRevealClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 1.06f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            // Arpege feerique en Sol mineur add9 (G4, Bb4, D5, G5, A5, D6)
            float[] notes = { 392.00f, 466.16f, 587.33f, 783.99f, 880.00f, 1174.66f };
            for (int n = 0; n < notes.Length; n++)
            {
                AddStoryHarpNote(
                    data, sr,
                    startSec: 0.015f + n * 0.082f,
                    durationSec: Mathf.Max(0.45f, duration - (0.015f + n * 0.082f)),
                    freq: notes[n],
                    amp: 0.24f - n * 0.012f,
                    decayRate: 2.65f + n * 0.18f,
                    attackSec: 0.009f,
                    musicBoxSparkle: true);
            }

            // Voile harmonique veloute (G3, D4, Bb4) sans souffle agressif
            float pRoot = 0f, pFifth = 0f, pThird = 0f;
            var padLp = new ProceduralDsp.OnePoleLowPass();
            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                pRoot += ProceduralDsp.TwoPi * 196.00f / sr;
                pFifth += ProceduralDsp.TwoPi * 293.66f / sr;
                pThird += ProceduralDsp.TwoPi * 466.16f / sr;

                float padEnv = ProceduralDsp.AdsrEnv(t, duration, 0.14f, 0.22f, 0.42f, 0.44f);
                float padRaw = ProceduralDsp.Sine(pRoot) * 0.46f
                    + ProceduralDsp.Sine(pFifth) * 0.34f
                    + ProceduralDsp.Sine(pThird) * 0.20f;
                data[i] += padLp.Process(padRaw, 1200f, sr) * padEnv * 0.18f;
            }

            ProceduralDsp.ApplyChorus(data, sr, 12f, 1.9f, 1.4f, 0.22f);
            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.48f, 0.64f, 0.42f, 0.36f, 14f);

            var finalLp = new ProceduralDsp.OnePoleLowPass();
            for (int i = 0; i < wet.Length; i++)
                wet[i] = finalLp.Process(wet[i], 4800f, sr);

            ProceduralDsp.FinalizeBuffer(wet, sr, 1.02f, 0.60f, 0.018f, 0.11f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // Motif de page d'histoire (remplace l'ancien grattement de plume):
        // doux arpege de harpe / boite a musique gothique en Sol mineur, feerique et aerien (~1.16s).
        public static AudioClip CreateStoryInkSketchClip(string name, int variant = 0)
        {
            int sr = ProceduralDsp.SampleRate;
            float dryDuration = 0.80f;
            int total = Mathf.RoundToInt(sr * dryDuration);
            float[] data = new float[total];

            int v = variant & 1;
            // Deux phrases complementaires en Sol mineur (en parfaite harmonie avec la valse)
            float[] notes = v == 0
                ? new float[] { 392.00f, 587.33f, 880.00f, 932.33f }   // G4 - D5 - A5 - Bb5
                : new float[] { 587.33f, 783.99f, 932.33f, 1174.66f }; // D5 - G5 - Bb5 - D6
            float[] starts = v == 0
                ? new float[] { 0.012f, 0.125f, 0.245f, 0.370f }
                : new float[] { 0.015f, 0.135f, 0.260f, 0.395f };
            float[] amps = v == 0
                ? new float[] { 0.24f, 0.23f, 0.21f, 0.19f }
                : new float[] { 0.23f, 0.22f, 0.20f, 0.17f };

            for (int n = 0; n < notes.Length; n++)
            {
                AddStoryHarpNote(
                    data, sr,
                    startSec: starts[n],
                    durationSec: Mathf.Max(0.35f, dryDuration - starts[n]),
                    freq: notes[n],
                    amp: amps[n],
                    decayRate: 3.1f + n * 0.25f,
                    attackSec: 0.009f,
                    musicBoxSparkle: true);
            }

            // Tres leger coussin harmonique (G3 + D4) pour une sensation de conte enchante
            float pRoot = 0f, pFifth = 0f;
            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                pRoot += ProceduralDsp.TwoPi * 196.00f / sr;
                pFifth += ProceduralDsp.TwoPi * 293.66f / sr;
                float padEnv = ProceduralDsp.AdsrEnv(t, dryDuration, 0.10f, 0.18f, 0.36f, 0.36f);
                data[i] += (ProceduralDsp.Sine(pRoot) * 0.58f + ProceduralDsp.Sine(pFifth) * 0.42f) * padEnv * 0.09f;
            }

            ProceduralDsp.ApplyChorus(data, sr, 11f, 1.8f, 1.35f, 0.18f);
            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.38f, 0.60f, 0.46f, 0.32f, 12f);

            var finalLp = new ProceduralDsp.OnePoleLowPass();
            for (int i = 0; i < wet.Length; i++)
                wet[i] = finalLp.Process(wet[i], 4400f, sr);

            ProceduralDsp.FinalizeBuffer(wet, sr, 1.00f, 0.54f, 0.015f, 0.095f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // Eclat doux de celesta (remplace l'ancien bruit d'eclaboussures/bulles d'aquarelle):
        // conserve la cle compatible mais avec un scintillement feerique tres doux en Sol mineur.
        public static AudioClip CreateStoryWatercolorSplashClip(string name, int variant = 0)
        {
            int sr = ProceduralDsp.SampleRate;
            float dryDuration = 0.56f;
            int total = Mathf.RoundToInt(sr * dryDuration);
            float[] data = new float[total];

            int v = variant & 1;
            float[] notes = v == 0
                ? new float[] { 466.16f, 587.33f, 783.99f } // Bb4 - D5 - G5
                : new float[] { 392.00f, 440.00f, 587.33f }; // G4 - A4 - D5

            for (int n = 0; n < notes.Length; n++)
            {
                AddStoryHarpNote(
                    data, sr,
                    startSec: 0.015f + n * 0.095f,
                    durationSec: Mathf.Max(0.28f, dryDuration - (0.015f + n * 0.095f)),
                    freq: notes[n],
                    amp: 0.21f - n * 0.02f,
                    decayRate: 3.6f,
                    attackSec: 0.010f,
                    musicBoxSparkle: true);
            }

            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.30f, 0.56f, 0.48f, 0.28f, 10f);
            var finalLp = new ProceduralDsp.OnePoleLowPass();
            for (int i = 0; i < wet.Length; i++)
                wet[i] = finalLp.Process(wet[i], 4200f, sr);

            ProceduralDsp.FinalizeBuffer(wet, sr, 1.00f, 0.46f, 0.014f, 0.08f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // Climax de victoire "La lune s'est revelee" (~3.6s):
        // grondement sismique profond (sub-bass descendante + grondement filtre),
        // grand accord d'orgue gothique cramoisi et carillon lunaire grave.
        public static AudioClip CreateVictoryMoonQuakeClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            float duration = 3.25f;
            int total = Mathf.RoundToInt(sr * duration);
            float[] data = new float[total];

            var rng = new ProceduralDsp.DeterministicRng(99431);
            var rumbleLp = new ProceduralDsp.OnePoleLowPass();
            var rumbleHp = new ProceduralDsp.OnePoleHighPass();
            var organLp = new ProceduralDsp.OnePoleLowPass();

            float pSub = 0f;
            float pSubOct = 0f;
            float[] organFreqs = { 98.00f, 146.83f, 196.00f, 233.08f, 293.66f, 392.00f }; // G2, D3, G3, Bb3, D4, G4
            float[] organPhases = new float[organFreqs.Length];

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;

                // 1. Sub-bass seismic drop & resonant earth tremor
                float subFreq = Mathf.Lerp(74f, 36f, Mathf.Clamp01(t / 1.45f))
                    + Mathf.Sin(t * 7.2f) * 2.2f;
                pSub += ProceduralDsp.TwoPi * subFreq / sr;
                pSubOct += ProceduralDsp.TwoPi * (subFreq * 1.5f) / sr;

                float shock1 = Mathf.Exp(-t * 2.2f);
                float shock2 = Mathf.Exp(-Mathf.Pow((t - 1.55f) / 0.28f, 2f)) * 0.65f;
                float shock3 = Mathf.Exp(-Mathf.Pow((t - 2.45f) / 0.30f, 2f)) * 0.45f;
                float quakeEnv = Mathf.Clamp01(ProceduralDsp.AdsrEnv(t, duration, 0.03f, 0.45f, 0.42f, 0.95f) + shock1 * 0.55f + shock2 * 0.45f + shock3 * 0.30f);

                float noise = rng.NextSigned();
                float lowRumble = rumbleLp.Process(noise, 135f + 95f * shock1, sr);
                lowRumble = rumbleHp.Process(lowRumble, 26f, sr);

                float subTone = ProceduralDsp.Sine(pSub) * 0.72f + ProceduralDsp.Triangle(pSubOct) * 0.24f;
                float seismic = (subTone * 0.56f + lowRumble * 1.65f) * quakeEnv * 0.68f;

                // 2. Grand Gothic pipe organ swell (enters dramatically at t = 0.28s)
                float organSample = 0f;
                if (t >= 0.24f)
                {
                    float ot = t - 0.24f;
                    float oDur = duration - 0.24f;
                    float oEnv = ProceduralDsp.AdsrEnv(ot, oDur, 0.42f, 0.35f, 0.68f, 1.05f);
                    float vibrato = 1f + Mathf.Sin(ot * 5.2f) * 0.0025f;
                    float chord = 0f;
                    for (int k = 0; k < organFreqs.Length; k++)
                    {
                        organPhases[k] += ProceduralDsp.TwoPi * organFreqs[k] * vibrato / sr;
                        float p = organPhases[k];
                        float pipe = ProceduralDsp.GothicOrgan(p) * 0.62f
                            + ProceduralDsp.Sine(p * 2f) * 0.18f
                            + ProceduralDsp.Triangle(p * 3f) * 0.10f
                            + ProceduralDsp.WarmSaw(p) * 0.10f;
                        float weight = k < 2 ? 0.22f : (k < 4 ? 0.17f : 0.12f);
                        chord += pipe * weight;
                    }
                    float cutoff = Mathf.Lerp(900f, 2400f, Mathf.Clamp01(ot / 1.1f));
                    organSample = organLp.Process(chord, cutoff, sr) * oEnv * 0.48f;
                }

                data[i] = seismic + organSample;
            }

            // 3. Resonant deep lunar cathedral bell chime + royal overtone
            float[] bellNotes = { 196.00f, 293.66f, 392.00f, 587.33f }; // G3, D4, G4, D5
            float[] bellTimes = { 0.08f, 0.52f, 1.05f, 1.68f };
            float[] bellAmps = { 0.30f, 0.24f, 0.22f, 0.18f };
            for (int n = 0; n < bellNotes.Length; n++)
            {
                AddStoryHarpNote(
                    data, sr,
                    startSec: bellTimes[n],
                    durationSec: Mathf.Max(0.8f, duration - bellTimes[n]),
                    freq: bellNotes[n],
                    amp: bellAmps[n],
                    decayRate: 1.55f + n * 0.22f,
                    attackSec: 0.012f,
                    musicBoxSparkle: true);
            }

            ProceduralDsp.ApplyChorus(data, sr, 14f, 1.4f, 1.6f, 0.24f);
            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.58f, 0.72f, 0.46f, 0.38f, 18f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.08f, 0.88f, 0.012f, 0.14f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }
    }
}

using UnityEngine;

namespace CrimsonCampus
{
    // Sons de l'ouverture OFG Studio : vent, coeur, souffle, gouttes et accord d'orgue final.
    public static class RetroSplashSfxSynth
    {
        // Vent grave qui enfle puis s'efface avant la morsure.
        public static AudioClip CreateWindClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            const float duration = 2.20f;
            float[] data = new float[Mathf.RoundToInt(sr * duration)];
            var rng = new ProceduralDsp.DeterministicRng(3107);
            var body = new ProceduralDsp.StateVariableFilter();
            var whistle = new ProceduralDsp.StateVariableFilter();
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / duration));
                float gust = 0.72f + 0.28f * Mathf.Sin(t * 4.1f);
                float n = rng.NextSigned();
                float low = body.ProcessLowPass(n, 210f + 150f * gust, 1.2f, sr);
                float high = whistle.ProcessBandPass(n, 560f + 190f * Mathf.Sin(t * 2.3f), 9f, sr);
                data[i] = (low * 0.95f + high * 0.32f) * env * env * gust;
            }
            ProceduralDsp.FinalizeBuffer(data, sr, 1.10f, 0.70f, 0.05f, 0.10f);
            return ProceduralDsp.CreateClip(name, data, sr);
        }

        // Double battement sourd : « boum-boum ».
        public static AudioClip CreateHeartbeatClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            float[] data = new float[Mathf.RoundToInt(sr * 0.48f)];
            AddThump(data, sr, 0.005f, 74f, 0.95f);
            AddThump(data, sr, 0.185f, 62f, 0.70f);
            ProceduralDsp.FinalizeBuffer(data, sr, 1.30f, 0.88f, 0.002f, 0.03f);
            return ProceduralDsp.CreateClip(name, data, sr);
        }

        private static void AddThump(float[] data, int sr, float start, float freq, float amp)
        {
            int s0 = Mathf.RoundToInt(start * sr);
            float phase = 0f;
            for (int i = s0; i < data.Length; i++)
            {
                float t = (i - s0) / (float)sr;
                float env = ProceduralDsp.AttackDecayEnv(t, 0.004f, 0.20f, 2.2f);
                if (env <= 0f && t > 0.05f) break;
                phase += ProceduralDsp.TwoPi * (freq * (0.72f + 0.9f * Mathf.Exp(-t * 34f))) / sr;
                // Une harmonique audible sur les petits haut-parleurs (Steam Deck, portable).
                data[i] += (ProceduralDsp.Sine(phase) + 0.30f * ProceduralDsp.Sine(phase * 2f)) * env * amp;
            }
        }

        // Inspiration rauque du vampire, coupee net pour laisser le silence avant la morsure.
        public static AudioClip CreateBreathClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            const float duration = 0.40f;
            float[] data = new float[Mathf.RoundToInt(sr * duration)];
            var rng = new ProceduralDsp.DeterministicRng(6661);
            var throat = new ProceduralDsp.StateVariableFilter();
            var air = new ProceduralDsp.StateVariableFilter();
            float growl = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)sr;
                float p = t / duration;
                float env = p * p * (3f - 2f * p) * Mathf.Clamp01((1f - p) / 0.10f);
                growl += ProceduralDsp.TwoPi * Mathf.Lerp(46f, 78f, p) / sr;
                float rasp = 0.62f + 0.38f * ProceduralDsp.Sine(growl);
                float n = rng.NextSigned();
                data[i] = (throat.ProcessBandPass(n, Mathf.Lerp(420f, 1250f, p), 2.6f, sr) * 0.9f
                    + air.ProcessBandPass(n, Mathf.Lerp(1900f, 3600f, p), 1.6f, sr) * 0.34f) * rasp * env;
            }
            ProceduralDsp.FinalizeBuffer(data, sr, 1.35f, 0.80f, 0.010f, 0.015f);
            return ProceduralDsp.CreateClip(name, data, sr);
        }

        // Goutte dans une flaque : bulle montante et petit clapot.
        public static AudioClip CreateDripClip(string name, int variant)
        {
            int sr = ProceduralDsp.SampleRate;
            float[] data = new float[Mathf.RoundToInt(sr * 0.16f)];
            float f0 = variant == 0 ? 620f : 500f;
            float phase = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)sr;
                phase += ProceduralDsp.TwoPi * (f0 + 900f * Mathf.Clamp01(t / 0.05f) * Mathf.Clamp01(t / 0.05f)) / sr;
                data[i] = ProceduralDsp.Sine(phase) * ProceduralDsp.AttackDecayEnv(t, 0.002f, 0.10f, 2.6f) * 0.8f;
            }
            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.35f, 0.55f, 0.40f, 0.34f, 18f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.05f, 0.78f, 0.001f, 0.04f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }

        // Accord de re mineur a l'orgue : il monte avec la maree et s'eteint sur l'ecran titre.
        public static AudioClip CreateOrganClip(string name)
        {
            int sr = ProceduralDsp.SampleRate;
            float[] data = new float[Mathf.RoundToInt(sr * 1.60f)];
            RetroToneSynth.AddGothicOrganChord(
                data, sr, 0.0f, 1.55f,
                new float[] { 73.42f, 146.83f, 174.61f, 220.00f },
                amp: 0.50f, attackSec: 0.45f, lpStartHz: 700f, lpEndHz: 1500f, resonanceQ: 1.2f);
            float[] wet = ProceduralDsp.ApplyReverbWithTail(data, sr, 0.80f, 0.70f, 0.40f, 0.34f, 22f);
            ProceduralDsp.FinalizeBuffer(wet, sr, 1.15f, 0.84f, 0.020f, 0.25f);
            return ProceduralDsp.CreateClip(name, wet, sr);
        }
    }
}

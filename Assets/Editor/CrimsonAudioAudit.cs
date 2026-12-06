#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using CrimsonCampus;

// Automated QA auditor for procedural SFX bank integrity, DSP quality,
// static call-site key coverage, and polyphony/spatialization stress testing.
public static class CrimsonAudioAudit
{
    private const float MaxPeakAllowed = 0.985f;
    private const float MaxEdgeAllowed = 0.03f;
    private const float MinSpatialGainFloor = 0.35f;

    private static readonly Regex DirectCallRegex = new Regex(
        @"_audio\??\.(?:Play|PlayAt)\(\s*""([^""]+)""", RegexOptions.Compiled);
    private static readonly Regex TernaryCallRegex = new Regex(
        @"_audio\??\.(?:Play|PlayAt)\([^;\r\n]*\?\s*""([^""]+)""\s*:\s*""([^""]+)""", RegexOptions.Compiled);

    private struct ClipMetric
    {
        public string Key;
        public int Variant;
        public float DurationSec, PeakDb, RmsDb, TargetRmsDb;
        public AudioBus Bus;
    }

    private sealed class AuditState
    {
        public readonly List<string> MissingKeys = new List<string>();
        public readonly List<string> UnprofiledKeys = new List<string>();
        public readonly List<string> NanClips = new List<string>();
        public readonly List<string> ClippedClips = new List<string>();
        public readonly List<string> EdgeClickClips = new List<string>();
        public readonly List<ClipMetric> Clips = new List<ClipMetric>(128);
        public readonly Dictionary<AudioBus, double> BusRmsSum = new Dictionary<AudioBus, double>();
        public readonly Dictionary<AudioBus, int> BusRmsCount = new Dictionary<AudioBus, int>();
        public int TotalKeys, TotalClips;
        public bool StressPassed;
        public string StressNote = "not_run";
    }

    public static void RunBatchAudit()
    {
        bool passed = RunAudit(GetCliArg("-buildOutput", "Builds"), out string summary);
        if (passed) Debug.Log(summary); else Debug.LogError(summary);
        EditorApplication.Exit(passed ? 0 : 1);
    }

    public static bool RunAudit(string outputDir, out string summary)
    {
        string safeOutDir = string.IsNullOrEmpty(outputDir) ? "." : outputDir;
        var st = new AuditState();
        RetroSfxBank bank = null;
        try
        {
            bank = new RetroSfxBank();
            bank.Build();
            IReadOnlyDictionary<string, AudioClip[]> variants = bank.AllVariants;
            IReadOnlyDictionary<string, SfxProfile> profiles = RetroAudioMixConfig.AllProfiles;
            st.TotalKeys = variants.Count;
            var sortedKeys = new List<string>(variants.Keys);
            sortedKeys.Sort(StringComparer.Ordinal);

            // 1. Bank integrity, DSP quality & exact 1:1 profile parity
            foreach (string key in sortedKeys)
            {
                if (!profiles.TryGetValue(key, out SfxProfile profile)) { st.UnprofiledKeys.Add(key); profile = RetroAudioMixConfig.DefaultProfile; }
                AudioClip[] clips = variants[key];
                if (clips == null || clips.Length == 0) { st.ClippedClips.Add(key + ":empty"); continue; }
                for (int v = 0; v < clips.Length; v++) { st.TotalClips++; AnalyzeClip(st, key, v, clips[v], profile, false, true); }
            }
            if (bank.AmbienceClip == null) st.ClippedClips.Add("nocturnal_ambience:null");
            else AnalyzeClip(st, "nocturnal_ambience", 0, bank.AmbienceClip, RetroAudioMixConfig.DefaultProfile, true, false);
            foreach (string pKey in profiles.Keys)
                if (!variants.ContainsKey(pKey) && !st.MissingKeys.Contains(pKey)) st.MissingKeys.Add(pKey);

            // 2. Static call-site key coverage across Assets/Scripts (excluding Services/RetroAudio/)
            ScanStaticCallSites(variants, st.MissingKeys);
            st.MissingKeys.Sort(StringComparer.Ordinal);
            st.UnprofiledKeys.Sort(StringComparer.Ordinal);

            // 3. Polyphony, priority & 2D spatialization stress test
            st.StressPassed = RunStressTest(bank, out st.StressNote);
        }
        catch (Exception ex)
        {
            summary = "CrimsonAudioAudit EXCEPTION: " + ex.GetType().Name + ": " + ex.Message;
            WriteReportSafe(safeOutDir, false, st);
            return false;
        }
        finally { SafeDisposeBank(bank); }

        bool passed = st.TotalKeys > 0 && st.TotalClips > 0
            && st.MissingKeys.Count == 0 && st.UnprofiledKeys.Count == 0
            && st.NanClips.Count == 0 && st.ClippedClips.Count == 0
            && st.EdgeClickClips.Count == 0 && st.StressPassed;

        WriteReportSafe(safeOutDir, passed, st);
        summary = string.Format(
            CultureInfo.InvariantCulture,
            "CrimsonAudioAudit {0}: keys={1}, clips={2}, missing={3}, unprofiled={4}, nan={5}, clipped={6}, edgeClick={7}, stress={8} ({9})",
            passed ? "PASSED" : "FAILED", st.TotalKeys, st.TotalClips, st.MissingKeys.Count, st.UnprofiledKeys.Count,
            st.NanClips.Count, st.ClippedClips.Count, st.EdgeClickClips.Count, st.StressPassed ? "OK" : "FAIL", st.StressNote);
        return passed;
    }

    private static void AnalyzeClip(
        AuditState st, string key, int variant, AudioClip clip, SfxProfile profile, bool isLoopExempt, bool recordMetric)
    {
        string id = key + "#" + variant;
        if (clip == null || clip.samples <= 0 || clip.channels < 1) { st.ClippedClips.Add(id + ":invalid"); return; }
        float[] samples = new float[clip.samples * clip.channels];
        if (!clip.GetData(samples, 0) || samples.Length == 0) { st.ClippedClips.Add(id + ":unreadable"); return; }

        int nanCount = 0;
        float peakAbs = 0f;
        for (int i = 0; i < samples.Length; i++)
        {
            float v = samples[i];
            if (float.IsNaN(v) || float.IsInfinity(v)) { nanCount++; continue; }
            float a = Mathf.Abs(v);
            if (a > peakAbs) peakAbs = a;
        }

        float activeThresh = 0.012f * peakAbs;
        double activeSq = 0.0, fullSq = 0.0;
        int activeN = 0, finiteN = 0;
        for (int i = 0; i < samples.Length; i++)
        {
            float v = samples[i];
            if (float.IsNaN(v) || float.IsInfinity(v)) continue;
            double sq = (double)v * v;
            fullSq += sq; finiteN++;
            if (Mathf.Abs(v) > activeThresh) { activeSq += sq; activeN++; }
        }

        float rms = activeN > 0 ? Mathf.Sqrt((float)(activeSq / activeN)) : (finiteN > 0 ? Mathf.Sqrt((float)(fullSq / finiteN)) : 0f);
        float peakDb = peakAbs > 1e-6f ? 20f * Mathf.Log10(peakAbs) : -120f;
        float rmsDb = rms > 1e-6f ? 20f * Mathf.Log10(rms) : -120f;
        float edgeMax = Mathf.Max(Mathf.Abs(samples[0]), Mathf.Abs(samples[samples.Length - 1]));

        if (nanCount > 0) st.NanClips.Add(id);
        if (peakAbs > MaxPeakAllowed) st.ClippedClips.Add(id);
        if (!isLoopExempt && edgeMax >= MaxEdgeAllowed) st.EdgeClickClips.Add(id);
        if (!recordMetric) return;

        st.Clips.Add(new ClipMetric
        {
            Key = key, Variant = variant, DurationSec = clip.length,
            PeakDb = peakDb, RmsDb = rmsDb, Bus = profile.Bus, TargetRmsDb = profile.TargetRmsDb
        });
        st.BusRmsSum[profile.Bus] = (st.BusRmsSum.TryGetValue(profile.Bus, out double s) ? s : 0.0) + rmsDb;
        st.BusRmsCount[profile.Bus] = (st.BusRmsCount.TryGetValue(profile.Bus, out int c) ? c : 0) + 1;
    }

    private static void ScanStaticCallSites(IReadOnlyDictionary<string, AudioClip[]> variants, List<string> missingKeys)
    {
        string scriptsRoot = Path.Combine(Application.dataPath, "Scripts");
        if (!Directory.Exists(scriptsRoot)) return;
        foreach (string file in Directory.GetFiles(scriptsRoot, "*.cs", SearchOption.AllDirectories))
        {
            if (file.Replace('\\', '/').IndexOf("/Services/RetroAudio/", StringComparison.OrdinalIgnoreCase) >= 0) continue;
            string text = File.ReadAllText(file);
            foreach (Match m in DirectCallRegex.Matches(text)) AddMissingIfAbsent(variants, missingKeys, m.Groups[1].Value);
            foreach (Match m in TernaryCallRegex.Matches(text))
            {
                AddMissingIfAbsent(variants, missingKeys, m.Groups[1].Value);
                AddMissingIfAbsent(variants, missingKeys, m.Groups[2].Value);
            }
        }
    }

    private static void AddMissingIfAbsent(IReadOnlyDictionary<string, AudioClip[]> variants, List<string> missing, string key)
    {
        if (!string.IsNullOrEmpty(key) && !variants.ContainsKey(key) && !missing.Contains(key)) missing.Add(key);
    }

    private static bool RunStressTest(RetroSfxBank bank, out string note)
    {
        GameObject tempGo = null;
        RetroSfxPlayer player = null;
        try
        {
            tempGo = new GameObject("CrimsonAudioAudit_StressHost") { hideFlags = HideFlags.HideAndDontSave };
            player = new RetroSfxPlayer(tempGo, bank);
            Vector2 listener = Vector2.zero;
            var burst = new (string key, Vector2 pos)[]
            {
                ("woo", new Vector2(-3f, 1f)), ("woo", new Vector2(3f, -1f)),
                ("woo", new Vector2(-8f, 2f)), ("woo", new Vector2(8f, -2f)),
                ("bat_dash", new Vector2(0f, 0f)), ("bat_dash", new Vector2(2f, 1f)),
                ("holy_water_sizzle", new Vector2(-6f, 3f)), ("holy_water_sizzle", new Vector2(6f, -3f)),
                ("silver_bolt_fire", new Vector2(-14f, 0f)), ("silver_bolt_fire", new Vector2(14f, 0f)),
                ("wolf_telegraph", new Vector2(-12f, 2f)), ("wolf_telegraph", new Vector2(-16f, -2f)),
                ("inquisitor_aim", new Vector2(12f, 2f)), ("inquisitor_aim", new Vector2(18f, -1f)),
                ("boss_valen_volley", new Vector2(10f, 4f)), ("varehim_spawn", new Vector2(-10f, -4f))
            };
            for (int i = 0; i < burst.Length; i++)
                player.Play(burst[i].key, true, 1f, true, burst[i].pos, listener);

            int active = player.ActiveVoiceCount, cap = player.VoicePoolCapacity;
            if (active <= 0 || active > cap || cap != 16) { note = "voice_pool_mismatch:" + active + "/" + cap; return false; }

            int teleAct = 0, bossAct = 0, playerAct = 0;
            bool hasWolf = false, hasInq = false, hasValen = false, hasVarehim = false;
            for (int i = 0; i < cap; i++)
            {
                if (!player.TryGetVoiceSnapshot(i, out string k, out AudioBus b, out _, out float pan, out _, out bool isAct) || !isAct) continue;
                if (Mathf.Abs(pan) > RetroAudioMixConfig.PanMax + 0.001f) { note = "pan_out_of_bounds:" + k; return false; }
                if (b == AudioBus.EnemyTelegraph) teleAct++; else if (b == AudioBus.BossAndRitual) bossAct++; else if (b == AudioBus.Player) playerAct++;
                if (k == "wolf_telegraph") hasWolf = true; else if (k == "inquisitor_aim") hasInq = true;
                else if (k == "boss_valen_volley") hasValen = true; else if (k == "varehim_spawn") hasVarehim = true;
            }
            if (teleAct < 2 || bossAct < 2 || !hasWolf || !hasInq || !hasValen || !hasVarehim)
            { note = "critical_voice_starved:tele=" + teleAct + ",boss=" + bossAct; return false; }
            if (playerAct > RetroAudioMixConfig.GetBusMaxVoices(AudioBus.Player))
            { note = "player_bus_overflow:" + playerAct; return false; }

            RetroSfxPlayer.ComputeSpatialParameters(new Vector2(-12f, 0f), listener, 0.45f, out float panL, out float gainL);
            RetroSfxPlayer.ComputeSpatialParameters(new Vector2(12f, 0f), listener, 0.45f, out float panR, out float gainR);
            RetroSfxPlayer.ComputeSpatialParameters(new Vector2(-60f, 0f), listener, 0.35f, out float panFarL, out float gainFarL);
            RetroSfxPlayer.ComputeSpatialParameters(new Vector2(60f, 0f), listener, 0.35f, out float panFarR, out float gainFarR);
            RetroSfxPlayer.ComputeSpatialParameters(new Vector2(0f, 2f), listener, 0.45f, out float panC, out float gainC);

            float maxP = RetroAudioMixConfig.PanMax + 0.001f, minG = MinSpatialGainFloor - 0.0001f;
            bool spatialOk = panL < 0f && panR > 0f && panFarL < 0f && panFarR > 0f
                && Mathf.Abs(panC) < 0.001f && gainC >= 0.999f
                && Mathf.Abs(panL) <= maxP && Mathf.Abs(panR) <= maxP && Mathf.Abs(panFarL) <= maxP && Mathf.Abs(panFarR) <= maxP
                && gainL >= minG && gainR >= minG && gainFarL >= minG && gainFarR >= minG;
            note = spatialOk ? ("active=" + active + "/" + cap + ",tele=" + teleAct + ",boss=" + bossAct) : "spatial_bounds_failed";
            return spatialOk;
        }
        finally { player?.StopAllVoices(); SafeDestroy(tempGo); }
    }

    private static void WriteReportSafe(string outDir, bool passed, AuditState st)
    {
        try
        {
            Directory.CreateDirectory(outDir);
            var sb = new StringBuilder(8192);
            sb.Append("{\n  \"passed\": ").Append(passed ? "true" : "false")
                .Append(",\n  \"totalKeys\": ").Append(st.TotalKeys)
                .Append(",\n  \"totalClips\": ").Append(st.TotalClips).Append(",\n");
            AppendStringArray(sb, "missingKeys", st.MissingKeys); sb.Append(",\n");
            AppendStringArray(sb, "unprofiledKeys", st.UnprofiledKeys); sb.Append(",\n");
            AppendStringArray(sb, "nanClips", st.NanClips); sb.Append(",\n");
            AppendStringArray(sb, "clippedClips", st.ClippedClips); sb.Append(",\n");
            AppendStringArray(sb, "edgeClickClips", st.EdgeClickClips); sb.Append(",\n");
            sb.Append("  \"stressTestPassed\": ").Append(st.StressPassed ? "true" : "false")
                .Append(",\n  \"stressTestNote\": \"").Append(Esc(st.StressNote))
                .Append("\",\n  \"perBusAvgRmsDb\": {");
            bool first = true;
            foreach (AudioBus bus in Enum.GetValues(typeof(AudioBus)))
            {
                if (!st.BusRmsCount.TryGetValue(bus, out int cnt) || cnt <= 0) continue;
                if (!first) sb.Append(",");
                first = false;
                sb.Append("\"").Append(bus).Append("\": ").Append(Fmt((float)(st.BusRmsSum[bus] / cnt)));
            }
            sb.Append("},\n  \"clips\": [\n");
            for (int i = 0; i < st.Clips.Count; i++)
            {
                ClipMetric c = st.Clips[i];
                sb.Append("    {\"key\":\"").Append(Esc(c.Key)).Append("\",\"variant\":").Append(c.Variant)
                    .Append(",\"durationSec\":").Append(Fmt(c.DurationSec)).Append(",\"peakDb\":").Append(Fmt(c.PeakDb))
                    .Append(",\"rmsDb\":").Append(Fmt(c.RmsDb)).Append(",\"bus\":\"").Append(c.Bus)
                    .Append("\",\"targetRmsDb\":").Append(Fmt(c.TargetRmsDb))
                    .Append(i + 1 < st.Clips.Count ? "},\n" : "}\n");
            }
            sb.Append("  ]\n}\n");
            File.WriteAllText(Path.Combine(outDir, "audio_audit_report.json"), sb.ToString(), Encoding.UTF8);
        }
        catch (Exception ex) { Debug.LogWarning("CrimsonAudioAudit: report write failed: " + ex.Message); }
    }

    private static void AppendStringArray(StringBuilder sb, string name, List<string> items)
    {
        sb.Append("  \"").Append(name).Append("\": [");
        for (int i = 0; i < items.Count; i++) sb.Append(i > 0 ? ", \"" : "\"").Append(Esc(items[i])).Append("\"");
        sb.Append("]");
    }

    private static string Fmt(float v) => (float.IsNaN(v) || float.IsInfinity(v) ? -120f : v).ToString("0.00", CultureInfo.InvariantCulture);
    private static string Esc(string s) => string.IsNullOrEmpty(s) ? "" : s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "");
    private static void SafeDestroy(UnityEngine.Object obj) { if (obj == null) return; if (Application.isPlaying) UnityEngine.Object.Destroy(obj); else UnityEngine.Object.DestroyImmediate(obj); }

    private static void SafeDisposeBank(RetroSfxBank bank)
    {
        if (bank == null) return;
        if (!Application.isPlaying)
        {
            foreach (var kv in bank.AllVariants)
                if (kv.Value != null)
                    for (int i = 0; i < kv.Value.Length; i++) SafeDestroy(kv.Value[i]);
            SafeDestroy(bank.AmbienceClip);
        }
        bank.Dispose();
    }

    private static string GetCliArg(string name, string fallback)
    {
        string[] args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++) if (args[i] == name) return args[i + 1];
        return fallback;
    }
}
#endif

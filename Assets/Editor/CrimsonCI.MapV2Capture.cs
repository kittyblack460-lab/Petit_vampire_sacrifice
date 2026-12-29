#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static partial class CrimsonCI
{
    // Audit de placement puis les vues 1280x720 de la map v2 et de l'originale. Sortie en erreur si l'audit echoue.
    public static void CaptureMapV2() => StartMapV2Capture(false);

    // Les memes lieux image par image : vent, balancoire, astrolabe
    public static void CaptureMapV2Wind() => StartMapV2Capture(true);

    static void StartMapV2Capture(bool wind)
    {
        SessionState.SetBool("cc_mapv2_cap_wind", wind);
        ConfigureMacPlayerSettings();
        ScenePath();
        SessionState.SetBool("cc_mapv2_cap", true);
        SessionState.SetInt("cc_mapv2_cap_step", -1);
        SessionState.SetInt("cc_mapv2_cap_errors", 0);
        SessionState.SetInt("cc_mapv2_cap_last_fc", -1);
        EditorApplication.isPlaying = true;
    }

    static void ReportMapV2Error(string message)
    {
        SessionState.SetInt("cc_mapv2_cap_errors", SessionState.GetInt("cc_mapv2_cap_errors", 0) + 1);
        Debug.LogError("[MapV2Audit] ECHEC : " + message);
    }

    [InitializeOnLoadMethod]
    static void HookMapV2Capture()
    {
        if (!SessionState.GetBool("cc_mapv2_cap", false)) return;
        bool wind = SessionState.GetBool("cc_mapv2_cap_wind", false);
        int width = wind ? 960 : 1280;
        int height = wind ? 540 : 720;
        int count = wind ? CrimsonCampus.CrimsonCampusManager.MapV2WindStepCount : CrimsonCampus.CrimsonCampusManager.MapV2ShotCount;
        RenderTexture rt = null;
        Texture2D tex = null;

        Application.logMessageReceived += (c, s, t) =>
        {
            // L'index de recherche de l'editeur plante parfois au demarrage : sans rapport avec le jeu
            if (t == LogType.Exception && !s.Contains("UnityEditor.Search."))
                SessionState.SetInt("cc_mapv2_cap_errors", SessionState.GetInt("cc_mapv2_cap_errors", 0) + 1);
        };

        EditorApplication.update += () =>
        {
            if (!EditorApplication.isPlaying || !SessionState.GetBool("cc_mapv2_cap", false)) return;
            var mgr = FindActiveManager();
            if (mgr == null) return;
            // Une etape par image : l'ancien monde est vraiment detruit avant la vue suivante
            if (Time.frameCount == SessionState.GetInt("cc_mapv2_cap_last_fc", -1)) return;
            SessionState.SetInt("cc_mapv2_cap_last_fc", Time.frameCount);

            int step = SessionState.GetInt("cc_mapv2_cap_step", -1);
            SessionState.SetInt("cc_mapv2_cap_step", step + 1);
            string outDir = Arg("-buildOutput", ".");
            try
            {
                if (step < 0)
                {
                    List<string> errors = mgr.SetupMapV2Capture();
                    foreach (string e in errors) ReportMapV2Error(e);
                    return;
                }

                if (step >= count)
                {
                    int failures = SessionState.GetInt("cc_mapv2_cap_errors", 0);
                    Debug.Log("[MapV2Audit] " + mgr.DescribeMissingMapV2Images());
                    Debug.Log($"[MapV2Audit] termine : {failures} erreur(s)");
                    Directory.CreateDirectory(outDir);
                    File.WriteAllText(Path.Combine(outDir, "report.json"), "{\"passed\":" + (failures == 0 ? "true" : "false") + "}");
                    SessionState.SetBool("cc_mapv2_cap", false);
                    if (rt != null) rt.Release();
                    EditorApplication.Exit(failures == 0 ? 0 : 1);
                    return;
                }

                if (wind) mgr.PrepareMapV2WindStep(step);
                else mgr.PrepareMapV2Shot(step);
                string shotName = wind ? CrimsonCampus.CrimsonCampusManager.GetMapV2WindName(step) : CrimsonCampus.CrimsonCampusManager.GetMapV2ShotName(step);
                Camera cam = mgr.GetDemoCamera();
                if (rt == null) rt = new RenderTexture(width, height, 24);
                if (tex == null) tex = new Texture2D(width, height, TextureFormat.RGB24, false);
                cam.aspect = width / (float)height;
                cam.cullingMask &= ~(1 << 31);

                RenderTexture prevTarget = cam.targetTexture;
                RenderTexture prevActive = RenderTexture.active;
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;

                Directory.CreateDirectory(outDir);
                File.WriteAllBytes(Path.Combine(outDir, shotName + ".png"), tex.EncodeToPNG());
            }
            catch (Exception e)
            {
                ReportMapV2Error((step < 0 ? "preparation" : "vue " + step) + " : " + e);
                if (step < 0) SessionState.SetInt("cc_mapv2_cap_step", count);
            }
        };
    }
}
#endif

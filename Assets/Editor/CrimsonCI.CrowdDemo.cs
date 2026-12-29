#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

public static partial class CrimsonCI
{
    // Meute de 100 etudiantes : demi-tours du vampire et ennemis dans la foule, une image toutes les 0,5 s.
    public static void RecordCrowdDemo()
    {
        ConfigureMacPlayerSettings();
        ScenePath();
        SessionState.SetBool("cc_crowd_demo", true);
        SessionState.SetBool("cc_crowd_demo_init", false);
        SessionState.SetInt("cc_crowd_demo_step", 0);
        SessionState.SetInt("cc_crowd_demo_frame", 0);
        SessionState.SetInt("cc_crowd_demo_last_fc", -1);
        EditorApplication.isPlaying = true;
    }

    [InitializeOnLoadMethod]
    static void HookCrowdDemo()
    {
        if (!SessionState.GetBool("cc_crowd_demo", false)) return;
        const int width = 1280;
        const int height = 720;
        const float simDt = 1f / 60f;
        const int captureStride = 30;
        const int totalSteps = CrimsonCampus.CrimsonCampusManager.CrowdDemoSteps;
        RenderTexture rt = null;
        Texture2D tex = null;

        EditorApplication.update += () =>
        {
            if (!EditorApplication.isPlaying) return;
            var mgr = FindActiveManager();
            if (mgr == null) return;

            if (!SessionState.GetBool("cc_crowd_demo_init", false))
            {
                SessionState.SetBool("cc_crowd_demo_init", true);
                mgr.SetupCrowdDemo();
                SessionState.SetInt("cc_crowd_demo_last_fc", Time.frameCount);
                return;
            }

            int lastFc = SessionState.GetInt("cc_crowd_demo_last_fc", -1);
            if (Time.frameCount == lastFc) return;
            SessionState.SetInt("cc_crowd_demo_last_fc", Time.frameCount);

            int stepIdx = SessionState.GetInt("cc_crowd_demo_step", 0);
            if (stepIdx >= totalSteps)
            {
                SessionState.SetBool("cc_crowd_demo", false);
                Time.captureFramerate = 0;
                if (rt != null) rt.Release();
                EditorApplication.Exit(0);
                return;
            }

            mgr.AdvanceCrowdDemo(simDt, stepIdx);

            if (stepIdx % captureStride == 0)
            {
                int frameIdx = SessionState.GetInt("cc_crowd_demo_frame", 0);
                Camera cam = mgr.GetDemoCamera();
                if (cam != null)
                {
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

                    string framesDir = Path.Combine(Arg("-buildOutput", "."), "crowd_frames");
                    Directory.CreateDirectory(framesDir);
                    File.WriteAllBytes(Path.Combine(framesDir, $"foule_{stepIdx:D3}.png"), tex.EncodeToPNG());
                }

                SessionState.SetInt("cc_crowd_demo_frame", frameIdx + 1);
            }

            SessionState.SetInt("cc_crowd_demo_step", stepIdx + 1);
        };
    }
}
#endif

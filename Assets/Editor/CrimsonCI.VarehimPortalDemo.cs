#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

public static partial class CrimsonCI
{
    // Enregistre l'arrivee de Varehim avec son portail demoniaque (~2.40s simulees a 60fps, capture 1 frame / 2 = 72 frames 30fps).
    public static void RecordVarehimPortalDemo()
    {
        ConfigureMacPlayerSettings();
        ScenePath();
        SessionState.SetBool("cc_vportal_demo", true);
        SessionState.SetBool("cc_vportal_demo_init", false);
        SessionState.SetInt("cc_vportal_demo_step", 0);
        SessionState.SetInt("cc_vportal_demo_frame", 0);
        SessionState.SetInt("cc_vportal_demo_last_fc", -1);
        EditorApplication.isPlaying = true;
    }

    [InitializeOnLoadMethod]
    static void HookVarehimPortalDemo()
    {
        if (!SessionState.GetBool("cc_vportal_demo", false)) return;
        const int width = 640;
        const int height = 360;
        const float simDt = 1f / 60f;
        const int captureStride = 2; // 30fps capture
        const int totalSteps = 144;  // 2.40s -> 72 frames
        RenderTexture rt = null;
        Texture2D tex = null;

        EditorApplication.update += () =>
        {
            if (!EditorApplication.isPlaying) return;
            var mgr = FindActiveManager();
            if (mgr == null) return;

            if (!SessionState.GetBool("cc_vportal_demo_init", false))
            {
                SessionState.SetBool("cc_vportal_demo_init", true);
                mgr.SetupVarehimPortalDemo();
                SessionState.SetInt("cc_vportal_demo_last_fc", Time.frameCount);
                return;
            }

            int lastFc = SessionState.GetInt("cc_vportal_demo_last_fc", -1);
            if (Time.frameCount == lastFc) return;
            SessionState.SetInt("cc_vportal_demo_last_fc", Time.frameCount);

            int stepIdx = SessionState.GetInt("cc_vportal_demo_step", 0);
            if (stepIdx >= totalSteps)
            {
                SessionState.SetBool("cc_vportal_demo", false);
                Time.captureFramerate = 0;
                if (rt != null) rt.Release();
                EditorApplication.Exit(0);
                return;
            }

            mgr.AdvanceVarehimPortalDemo(simDt, stepIdx);

            if (stepIdx % captureStride == 0)
            {
                int frameIdx = SessionState.GetInt("cc_vportal_demo_frame", 0);
                Camera cam = mgr.GetDemoCamera();
                if (cam != null)
                {
                    if (rt == null) rt = new RenderTexture(width, height, 24);
                    if (tex == null) tex = new Texture2D(width, height, TextureFormat.RGBA32, false);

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

                    string framesDir = Path.Combine(Arg("-buildOutput", "."), "varehim_portal_frames");
                    Directory.CreateDirectory(framesDir);
                    File.WriteAllBytes(Path.Combine(framesDir, $"frame_{frameIdx:D3}.rgba"), tex.GetRawTextureData());
                }

                SessionState.SetInt("cc_vportal_demo_frame", frameIdx + 1);
            }

            SessionState.SetInt("cc_vportal_demo_step", stepIdx + 1);
        };
    }
}
#endif

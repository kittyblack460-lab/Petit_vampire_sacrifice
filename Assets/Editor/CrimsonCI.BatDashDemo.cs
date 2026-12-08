#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

public static partial class CrimsonCI
{
    // Enregistre une sequence RGBA 60fps simulee (54 frames = 0.90s) du Dash Chauve-Souris pour GIF ralenti Avant/Apres.
    public static void RecordBatDashDemo()
    {
        ConfigureMacPlayerSettings();
        ScenePath();
        SessionState.SetBool("cc_dash_demo", true);
        SessionState.SetBool("cc_dash_demo_init", false);
        SessionState.SetInt("cc_dash_demo_frame", 0);
        SessionState.SetInt("cc_dash_demo_last_fc", -1);
        EditorApplication.isPlaying = true;
    }

    [InitializeOnLoadMethod]
    static void HookBatDashDemo()
    {
        if (!SessionState.GetBool("cc_dash_demo", false)) return;
        const int width = 560;
        const int height = 320;
        const float simDt = 1f / 60f;
        const int totalFrames = 54; // 0.90s a 60fps -> ~4.9s en ralenti x5.4
        RenderTexture rt = null;
        Texture2D tex = null;

        EditorApplication.update += () =>
        {
            if (!EditorApplication.isPlaying) return;
            var mgr = FindActiveManager();
            if (mgr == null) return;

            if (!SessionState.GetBool("cc_dash_demo_init", false))
            {
                SessionState.SetBool("cc_dash_demo_init", true);
                mgr.SetupBatDashDemo();
                SessionState.SetInt("cc_dash_demo_last_fc", Time.frameCount);
                return;
            }

            // Ne capturer qu'une fois par frame Unity afin que Time.time avance exactement de 1/60s (captureFramerate=60)
            int lastFc = SessionState.GetInt("cc_dash_demo_last_fc", -1);
            if (Time.frameCount == lastFc) return;
            SessionState.SetInt("cc_dash_demo_last_fc", Time.frameCount);

            int frameIdx = SessionState.GetInt("cc_dash_demo_frame", 0);
            if (frameIdx >= totalFrames)
            {
                SessionState.SetBool("cc_dash_demo", false);
                Time.captureFramerate = 0;
                if (rt != null) rt.Release();
                EditorApplication.Exit(0);
                return;
            }

            mgr.AdvanceBatDashDemo(simDt, frameIdx);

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

                string framesDir = Path.Combine(Arg("-buildOutput", "."), "dash_frames");
                Directory.CreateDirectory(framesDir);
                File.WriteAllBytes(Path.Combine(framesDir, $"frame_{frameIdx:D3}.rgba"), tex.GetRawTextureData());
            }

            SessionState.SetInt("cc_dash_demo_frame", frameIdx + 1);
        };
    }
}
#endif

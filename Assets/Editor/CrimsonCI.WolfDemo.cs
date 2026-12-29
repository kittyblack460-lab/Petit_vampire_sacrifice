#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

public static partial class CrimsonCI
{
    // Film de controle des loups : chasse, annonce, bond (450 images a 30 par seconde).
    public static void RecordWolfDemo()
    {
        ConfigureMacPlayerSettings();
        ScenePath();
        SessionState.SetBool("cc_wolf_demo", true);
        SessionState.SetBool("cc_wolf_demo_init", false);
        SessionState.SetInt("cc_wolf_demo_frame", 0);
        SessionState.SetInt("cc_wolf_demo_last_fc", -1);
        EditorApplication.isPlaying = true;
    }

    [InitializeOnLoadMethod]
    static void HookWolfDemo()
    {
        if (!SessionState.GetBool("cc_wolf_demo", false)) return;
        const int width = 560;
        const int height = 320;
        const float simDt = 1f / 30f;
        const int totalFrames = 450;
        RenderTexture rt = null;
        Texture2D tex = null;

        EditorApplication.update += () =>
        {
            if (!EditorApplication.isPlaying) return;
            var mgr = FindActiveManager();
            if (mgr == null) return;

            if (!SessionState.GetBool("cc_wolf_demo_init", false))
            {
                SessionState.SetBool("cc_wolf_demo_init", true);
                mgr.SetupWolfDemo();
                Time.captureFramerate = 30;
                SessionState.SetInt("cc_wolf_demo_last_fc", Time.frameCount);
                return;
            }

            // Ne capturer qu'une fois par frame Unity afin que Time.time avance du meme pas
            int lastFc = SessionState.GetInt("cc_wolf_demo_last_fc", -1);
            if (Time.frameCount == lastFc) return;
            SessionState.SetInt("cc_wolf_demo_last_fc", Time.frameCount);

            int frameIdx = SessionState.GetInt("cc_wolf_demo_frame", 0);
            if (frameIdx >= totalFrames)
            {
                SessionState.SetBool("cc_wolf_demo", false);
                Time.captureFramerate = 0;
                if (rt != null) rt.Release();
                EditorApplication.Exit(0);
                return;
            }

            mgr.AdvanceWolfDemo(simDt, frameIdx);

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

                string framesDir = Path.Combine(Arg("-buildOutput", "."), "frames");
                Directory.CreateDirectory(framesDir);
                File.WriteAllBytes(Path.Combine(framesDir, $"frame_{frameIdx:D3}.png"), tex.EncodeToPNG());
            }

            SessionState.SetInt("cc_wolf_demo_frame", frameIdx + 1);
        };
    }
}
#endif

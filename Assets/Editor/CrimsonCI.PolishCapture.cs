#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

public static partial class CrimsonCI
{
    // Capture HD avant/apres des retouches visuelles (contours, danger, jardin, lumieres).
    public static void CapturePolish()
    {
        ConfigureMacPlayerSettings();
        ScenePath();
        SessionState.SetBool("cc_polish_cap", true);
        SessionState.SetBool("cc_polish_cap_init", false);
        SessionState.SetInt("cc_polish_cap_shot", 0);
        SessionState.SetInt("cc_polish_cap_ready", -1);
        EditorApplication.isPlaying = true;
    }

    [InitializeOnLoadMethod]
    static void HookPolishCapture()
    {
        if (!SessionState.GetBool("cc_polish_cap", false)) return;
        const int width = 1280;
        const int height = 720;
        RenderTexture rt = null;
        Texture2D tex = null;

        EditorApplication.update += () =>
        {
            if (!EditorApplication.isPlaying) return;
            var mgr = FindActiveManager();
            if (mgr == null) return;

            if (!SessionState.GetBool("cc_polish_cap_init", false))
            {
                SessionState.SetBool("cc_polish_cap_init", true);
                mgr.SetupPolishCapture();
                return;
            }

            int shot = SessionState.GetInt("cc_polish_cap_shot", 0);
            if (shot >= CrimsonCampus.CrimsonCampusManager.PolishCaptureShots)
            {
                SessionState.SetBool("cc_polish_cap", false);
                if (rt != null) rt.Release();
                EditorApplication.Exit(0);
                return;
            }

            if (SessionState.GetInt("cc_polish_cap_ready", -1) != shot)
            {
                SessionState.SetInt("cc_polish_cap_ready", shot);
                SessionState.SetString("cc_polish_cap_name", mgr.PreparePolishCaptureShot(shot));
                return;
            }
            string shotName = SessionState.GetString("cc_polish_cap_name", "vue.png");
            mgr.FinishPolishCaptureShot(shot);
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

                string outDir = Arg("-buildOutput", ".");
                Directory.CreateDirectory(outDir);
                File.WriteAllBytes(Path.Combine(outDir, shotName), tex.EncodeToPNG());
            }

            SessionState.SetInt("cc_polish_cap_shot", shot + 1);
        };
    }
}
#endif

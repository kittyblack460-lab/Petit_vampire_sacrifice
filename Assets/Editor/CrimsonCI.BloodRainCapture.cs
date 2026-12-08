#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

public static partial class CrimsonCI
{
    // Capture 2 vues HD de la pluie de sang en jeu (vue normale + plan rapproche).
    public static void CaptureBloodRain()
    {
        ConfigureMacPlayerSettings();
        ScenePath();
        SessionState.SetBool("cc_bloodrain_cap", true);
        SessionState.SetBool("cc_bloodrain_cap_init", false);
        SessionState.SetInt("cc_bloodrain_cap_shot", 0);
        EditorApplication.isPlaying = true;
    }

    [InitializeOnLoadMethod]
    static void HookBloodRainCapture()
    {
        if (!SessionState.GetBool("cc_bloodrain_cap", false)) return;
        const int width = 1280;
        const int height = 720;
        string[] names =
        {
            "pluie_de_sang_vue_jeu.png",
            "pluie_de_sang_zoom.png"
        };
        RenderTexture rt = null;
        Texture2D tex = null;

        EditorApplication.update += () =>
        {
            if (!EditorApplication.isPlaying) return;
            var mgr = FindActiveManager();
            if (mgr == null) return;

            if (!SessionState.GetBool("cc_bloodrain_cap_init", false))
            {
                SessionState.SetBool("cc_bloodrain_cap_init", true);
                mgr.SetupBloodRainCapture();
                return;
            }

            int shot = SessionState.GetInt("cc_bloodrain_cap_shot", 0);
            if (shot >= names.Length)
            {
                SessionState.SetBool("cc_bloodrain_cap", false);
                if (rt != null) rt.Release();
                EditorApplication.Exit(0);
                return;
            }

            mgr.PrepareBloodRainCaptureShot(shot);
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
                File.WriteAllBytes(Path.Combine(outDir, names[shot]), tex.EncodeToPNG());
            }

            SessionState.SetInt("cc_bloodrain_cap_shot", shot + 1);
        };
    }
}
#endif

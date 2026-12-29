#if UNITY_EDITOR
using System.IO;
using UnityEngine;
using CrimsonCampus;

public static partial class CrimsonCI
{
    // Capture l'ouverture OFG Studio dessinee par le code du jeu (hors texte d'aide, qui exige OnGUI) :
    // 16:9, 16:10 (Steam Deck), 21:9 et secousses coupees.
    public static void RecordSplashDemo()
    {
        ConfigureMacPlayerSettings();
        var shots = new (int w, int h, float t, bool motion)[]
        {
            (1280, 720, 0.96f, true), (1280, 720, 1.41f, true), (1280, 720, 2.21f, true),
            (1280, 720, 2.52f, true), (1280, 720, 2.63f, true), (1280, 720, 4.21f, true),
            (1280, 720, 5.21f, true), (1280, 800, 2.21f, true), (1680, 720, 4.21f, true),
            (1280, 720, 2.52f, false)
        };
        string outDir = Arg("-buildOutput", ".");
        Directory.CreateDirectory(outDir);
        bool prevMotion = CrimsonVfxSettings.ScreenShakeEnabled;
        for (int i = 0; i < shots.Length; i++)
        {
            (int w, int h, float t, bool motion) = shots[i];
            CrimsonVfxSettings.SetScreenShakeEnabled(motion);
            var splash = new OfgSplashScreenV2();
            splash.Initialize();
            if (!splash.HasArt) throw new FileNotFoundException("Planches SplashV4/ofg_sheet introuvables.");
            for (float s = 0f; s < t; s += 0.01f) splash.Update(0.01f);

            var rt = new RenderTexture(w, h, 0);
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            GL.PushMatrix();
            GL.LoadPixelMatrix(0f, w, h, 0f);
            GL.Clear(true, true, Color.magenta);
            splash.DrawForCapture(w, h);
            GL.PopMatrix();
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0f, 0f, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            File.WriteAllBytes(
                Path.Combine(outDir, $"ouverture_{i:00}_{w}x{h}{(motion ? "" : "_calme")}.png"), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            rt.Release();
        }
        CrimsonVfxSettings.SetScreenShakeEnabled(prevMotion);
    }
}
#endif

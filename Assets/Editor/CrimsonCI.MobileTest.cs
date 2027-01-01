#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

public static partial class CrimsonCI
{
    private const string TouchTestSession = "cc_touch_test";

    public static void RunMobileTest()
    {
        ConfigureMacPlayerSettings();
        ScenePath();
        SessionState.SetBool(TouchTestSession, true);
        EditorApplication.isPlaying = true;
    }

    [InitializeOnLoadMethod]
    static void HookMobileTest()
    {
        if (!SessionState.GetBool(TouchTestSession, false)) return;
        EditorApplication.update += () =>
        {
            if (!SessionState.GetBool(TouchTestSession, false) || !EditorApplication.isPlaying || Time.frameCount < 3)
                return;
            SessionState.SetBool(TouchTestSession, false);
            bool passed = false;
            try
            {
                var manager = FindActiveManager();
                manager.TestMobileControls();
                SaveAscensionTestFrame(manager.GetDemoCamera());
                manager.TestAscensionRebirth();
                passed = true;
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
            }
            File.WriteAllText(Path.Combine(Arg("-buildOutput", "."), "touch.json"),
                passed ? "{\"passed\":true}" : "{\"passed\":false}");
            EditorApplication.Exit(passed ? 0 : 1);
        };
    }

    private static void SaveAscensionTestFrame(Camera cam)
    {
        var oldTarget = cam.targetTexture;
        var oldActive = RenderTexture.active;
        var target = RenderTexture.GetTemporary(960, 540, 24);
        var image = new Texture2D(960, 540, TextureFormat.RGB24, false);
        try
        {
            cam.targetTexture = target;
            cam.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
            image.Apply();
            File.WriteAllBytes(Path.Combine(Arg("-buildOutput", "."), "ascension.png"), image.EncodeToPNG());
        }
        finally
        {
            cam.targetTexture = oldTarget;
            RenderTexture.active = oldActive;
            RenderTexture.ReleaseTemporary(target);
            Object.Destroy(image);
        }
    }
}
#endif

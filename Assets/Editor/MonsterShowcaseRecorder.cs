#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using CrimsonCampus;

/// <summary>
/// Exporte les frames PNG pixel-perfect de tous les monstres (ennemis du campus,
/// Varehim, Morgana normale/eveillee et anciens boss des sceaux) en mode marche/repos
/// (4 frames), attaque/bond/incantation (4 frames) et paliers d'evolution, plus manifest.json.
/// </summary>
public static class MonsterShowcaseRecorder
{
    private struct MonsterSpec
    {
        public string Id;
        public string Label;
        public string Category;
        public string AttackLabel;
        public Func<int, bool, Sprite> Fetch;
        public Func<int, bool, Sprite> FetchTier2;
    }

    private static Sprite GetMorganaDuelSprite(int poseIndex, int frame, bool phase3Awakened)
    {
        Assembly asm = typeof(CrimsonCampusManager).Assembly;
        Type atlasType = asm.GetType("CrimsonCampus.MorganaDuelSpriteAtlas");
        Type poseType = asm.GetType("CrimsonCampus.MorganaAnimPose");
        if (atlasType == null || poseType == null) return null;
        MethodInfo m = atlasType.GetMethod("GetSprite", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
        if (m == null) return null;
        object poseVal = Enum.ToObject(poseType, poseIndex);
        return (Sprite)m.Invoke(null, new object[] { poseVal, frame, phase3Awakened });
    }

    public static void Export(string outDir)
    {
        string rawRoot = Path.Combine(outDir, "raw");
        Directory.CreateDirectory(rawRoot);

        var specs = new List<MonsterSpec>
        {
            new MonsterSpec { Id = "hunter", Label = "Chasseur de Vampire", Category = "enemy", AttackLabel = "Visee", Fetch = (f, atk) => PixelSpriteFactory.GetHunterSprite(f, atk, 0), FetchTier2 = (f, atk) => PixelSpriteFactory.GetHunterSprite(f, atk, 2) },
            new MonsterSpec { Id = "hunter_elite", Label = "Chasseur d'Elite", Category = "enemy", AttackLabel = "Visee", Fetch = (f, atk) => PixelSpriteFactory.GetHunterEliteSprite(f, atk, 0), FetchTier2 = (f, atk) => PixelSpriteFactory.GetHunterEliteSprite(f, atk, 2) },
            new MonsterSpec { Id = "exorcist", Label = "Exorciste", Category = "enemy", AttackLabel = "Incantation", Fetch = (f, atk) => PixelSpriteFactory.GetExorcistSprite(f, atk, 0), FetchTier2 = (f, atk) => PixelSpriteFactory.GetExorcistSprite(f, atk, 2) },
            new MonsterSpec { Id = "werewolf", Label = "Loup-Garou", Category = "enemy", AttackLabel = "Bond", Fetch = (f, atk) => atk ? PixelSpriteFactory.GetWerewolfLungeSprite(f, 0) : PixelSpriteFactory.GetWerewolfSprite(f, false, 0), FetchTier2 = (f, atk) => atk ? PixelSpriteFactory.GetWerewolfLungeSprite(f, 2) : PixelSpriteFactory.GetWerewolfSprite(f, false, 2) },
            new MonsterSpec { Id = "werewolf_alpha", Label = "Loup-Garou Alpha", Category = "enemy", AttackLabel = "Bond", Fetch = (f, atk) => PixelSpriteFactory.GetWerewolfAlphaSprite(f, atk, 0), FetchTier2 = (f, atk) => PixelSpriteFactory.GetWerewolfAlphaSprite(f, atk, 2) },
            new MonsterSpec { Id = "boss_fenrir", Label = "Boss Loup-Garou (Fenrir)", Category = "enemy_boss", AttackLabel = "Carnage", Fetch = (f, atk) => BossMysterySpriteAtlas.GetBossSprite(1, f, atk) },
            new MonsterSpec { Id = "varehim", Label = "Varehim, Demon Amoureux", Category = "special", AttackLabel = "Traque", Fetch = (f, atk) => PixelSpriteFactory.GetVarehimSprite(atk ? (f + 2) % 4 : f) },
            new MonsterSpec { Id = "morgana", Label = "Morgana, Sorciere Lunaire", Category = "final_boss", AttackLabel = "Incantation", Fetch = (f, atk) => GetMorganaDuelSprite(atk ? 3 : 0, f, false) },
            new MonsterSpec { Id = "morgana_awakened", Label = "Morgana Eveillee (Phase III)", Category = "final_boss", AttackLabel = "Eclipse", Fetch = (f, atk) => GetMorganaDuelSprite(atk ? 3 : 5, f, true) },
            new MonsterSpec { Id = "pack_hound", Label = "Limier", Category = "archive", AttackLabel = "Sprint", Fetch = (f, atk) => PixelSpriteFactory.GetPackHoundSprite(f, atk) },

            new MonsterSpec { Id = "boss_valen", Label = "Valen, Chasseur-Chef", Category = "archive_boss", AttackLabel = "Salve", Fetch = (f, atk) => BossMysterySpriteAtlas.GetBossSprite(0, f, atk) },
            new MonsterSpec { Id = "boss_seraphina", Label = "Seraphina, Inquisitrice", Category = "archive_boss", AttackLabel = "Lance", Fetch = (f, atk) => BossMysterySpriteAtlas.GetBossSprite(2, f, atk) },
            new MonsterSpec { Id = "boss_solarius", Label = "Seigneur Solarius", Category = "archive_boss", AttackLabel = "Eruption", Fetch = (f, atk) => BossMysterySpriteAtlas.GetBossSprite(3, f, atk) },
            new MonsterSpec { Id = "boss_avatar", Label = "Avatar de l'Aube", Category = "archive_boss", AttackLabel = "Jugement", Fetch = (f, atk) => BossMysterySpriteAtlas.GetBossSprite(4, f, atk) },
        };

        var sb = new StringBuilder();
        sb.AppendLine("{");
        sb.AppendLine("  \"monsters\": [");

        for (int i = 0; i < specs.Count; i++)
        {
            MonsterSpec m = specs[i];
            string dir = Path.Combine(rawRoot, m.Id);
            Directory.CreateDirectory(dir);

            int w = 0, h = 0;
            float ppu = 24f;

            for (int f = 0; f < 4; f++)
            {
                Sprite spWalk = m.Fetch(f, false);
                if (spWalk != null)
                {
                    if (w == 0)
                    {
                        w = Mathf.RoundToInt(spWalk.rect.width);
                        h = Mathf.RoundToInt(spWalk.rect.height);
                        ppu = spWalk.pixelsPerUnit;
                    }
                    SaveSpritePng(spWalk, Path.Combine(dir, $"walk_{f}.png"));
                }

                Sprite spAtk = m.Fetch(f, true);
                if (spAtk != null)
                {
                    SaveSpritePng(spAtk, Path.Combine(dir, $"atk_{f}.png"));
                }

                if (m.FetchTier2 != null)
                {
                    Sprite spT2 = m.FetchTier2(f, false);
                    if (spT2 != null) SaveSpritePng(spT2, Path.Combine(dir, $"t2_walk_{f}.png"));
                    Sprite spT2Atk = m.FetchTier2(f, true);
                    if (spT2Atk != null) SaveSpritePng(spT2Atk, Path.Combine(dir, $"t2_atk_{f}.png"));
                }
            }

            string comma = i < specs.Count - 1 ? "," : "";
            string hasTier2 = m.FetchTier2 != null ? "true" : "false";
            sb.AppendLine($"    {{ \"id\": \"{m.Id}\", \"label\": \"{EscapeJson(m.Label)}\", \"category\": \"{m.Category}\", \"attackLabel\": \"{EscapeJson(m.AttackLabel)}\", \"hasTier2\": {hasTier2}, \"width\": {w}, \"height\": {h}, \"ppu\": {ppu.ToString(System.Globalization.CultureInfo.InvariantCulture)} }}{comma}");
        }

        sb.AppendLine("  ]");
        sb.AppendLine("}");
        File.WriteAllText(Path.Combine(outDir, "manifest.json"), sb.ToString());
        Debug.Log("MonsterShowcaseRecorder: Exported " + specs.Count + " monsters to " + outDir);
    }

    private static void SaveSpritePng(Sprite sp, string path)
    {
        Texture2D src = sp.texture;
        Rect r = sp.textureRect;
        int rw = Mathf.Max(1, Mathf.RoundToInt(r.width));
        int rh = Mathf.Max(1, Mathf.RoundToInt(r.height));
        int rx = Mathf.Clamp(Mathf.RoundToInt(r.x), 0, Mathf.Max(0, src.width - rw));
        int ry = Mathf.Clamp(Mathf.RoundToInt(r.y), 0, Mathf.Max(0, src.height - rh));

        Texture2D copy = new Texture2D(rw, rh, TextureFormat.RGBA32, false);
        copy.filterMode = FilterMode.Point;

        if (src.isReadable)
        {
            Color[] px = src.GetPixels(rx, ry, rw, rh);
            copy.SetPixels(px);
            copy.Apply(false, false);
        }
        else
        {
            RenderTexture prev = RenderTexture.active;
            RenderTexture rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            rt.filterMode = FilterMode.Point;
            Graphics.Blit(src, rt);
            RenderTexture.active = rt;
            copy.ReadPixels(new Rect(rx, src.height - ry - rh, rw, rh), 0, 0);
            copy.Apply(false, false);
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
        }

        File.WriteAllBytes(path, copy.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(copy);
    }

    private static string EscapeJson(string s) => s.Replace("\\", "\\\\").Replace("\"", "\\\"");
}
#endif

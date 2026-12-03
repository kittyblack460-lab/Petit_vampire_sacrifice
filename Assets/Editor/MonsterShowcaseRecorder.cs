#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using CrimsonCampus;

/// <summary>
/// Exporte les frames PNG pixel-perfect de tous les monstres (6 ennemis du campus + 5 boss des sceaux)
/// en mode marche/repos (4 frames) et attaque/bond/incantation (4 frames), plus manifest.json.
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
    }

    public static void Export(string outDir)
    {
        string rawRoot = Path.Combine(outDir, "raw");
        Directory.CreateDirectory(rawRoot);

        var specs = new List<MonsterSpec>
        {
            new MonsterSpec { Id = "hunter", Label = "Chasseur de Vampire", Category = "enemy", AttackLabel = "Visee", Fetch = (f, atk) => PixelSpriteFactory.GetHunterSprite(f, atk) },
            new MonsterSpec { Id = "hunter_elite", Label = "Chasseur d'Elite", Category = "enemy", AttackLabel = "Visee", Fetch = (f, atk) => PixelSpriteFactory.GetHunterEliteSprite(f, atk) },
            new MonsterSpec { Id = "werewolf", Label = "Loup-Garou", Category = "enemy", AttackLabel = "Bond", Fetch = (f, atk) => atk ? PixelSpriteFactory.GetWerewolfLungeSprite(f) : PixelSpriteFactory.GetWerewolfSprite(f, false) },
            new MonsterSpec { Id = "werewolf_alpha", Label = "Loup-Garou Alpha", Category = "enemy", AttackLabel = "Bond", Fetch = (f, atk) => PixelSpriteFactory.GetWerewolfAlphaSprite(f, atk) },
            new MonsterSpec { Id = "pack_hound", Label = "Limier", Category = "enemy", AttackLabel = "Sprint", Fetch = (f, atk) => PixelSpriteFactory.GetPackHoundSprite(f, atk) },
            new MonsterSpec { Id = "exorcist", Label = "Exorciste", Category = "enemy", AttackLabel = "Incantation", Fetch = (f, atk) => PixelSpriteFactory.GetExorcistSprite(f, atk) },

            new MonsterSpec { Id = "boss_valen", Label = "Valen, Chasseur-Chef", Category = "boss", AttackLabel = "Salve", Fetch = (f, atk) => BossMysterySpriteAtlas.GetBossSprite(0, f, atk) },
            new MonsterSpec { Id = "boss_fenrir", Label = "Fenrir, Alpha Primordial", Category = "boss", AttackLabel = "Carnage", Fetch = (f, atk) => BossMysterySpriteAtlas.GetBossSprite(1, f, atk) },
            new MonsterSpec { Id = "boss_seraphina", Label = "Seraphina, Inquisitrice", Category = "boss", AttackLabel = "Lance", Fetch = (f, atk) => BossMysterySpriteAtlas.GetBossSprite(2, f, atk) },
            new MonsterSpec { Id = "boss_solarius", Label = "Seigneur Solarius", Category = "boss", AttackLabel = "Eruption", Fetch = (f, atk) => BossMysterySpriteAtlas.GetBossSprite(3, f, atk) },
            new MonsterSpec { Id = "boss_avatar", Label = "Avatar de l'Aube", Category = "boss", AttackLabel = "Jugement", Fetch = (f, atk) => BossMysterySpriteAtlas.GetBossSprite(4, f, atk) },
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
            }

            string comma = i < specs.Count - 1 ? "," : "";
            sb.AppendLine($"    {{ \"id\": \"{m.Id}\", \"label\": \"{EscapeJson(m.Label)}\", \"category\": \"{m.Category}\", \"attackLabel\": \"{EscapeJson(m.AttackLabel)}\", \"width\": {w}, \"height\": {h}, \"ppu\": {ppu.ToString(System.Globalization.CultureInfo.InvariantCulture)} }}{comma}");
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

using UnityEngine;

namespace CrimsonCampus
{
    // Dessins du repere en jeu. Le minimap et les quatre stades fanes restent independants.
    internal static class WhiteRoseArt
    {
        private static Sprite _bloom, _petal, _halo;
        internal static Sprite Bloom => _bloom != null ? _bloom : (_bloom = Draw(new[]
        {
            ".......oooooo.......",
            "....ooowwwwwwo......",
            "...owwhhssswhwooo...",
            "...owbswwwwbswhwwo..",
            "..oohwwhhsswhbhwwo..",
            ".owhbwhswwshwbswhbo.",
            "owwhbhwhbbwhsbhhwwo.",
            "owhssbhhwwhsbhwwhwo.",
            "owwhhsbbbbbhhwwshhwo",
            ".owwwhhsbhwwwsshhwo.",
            ".obshwwwwwhsshwwhbo.",
            "..owhsbbshhhwwhhbo..",
            "..obhhwwwwwwhhssbo..",
            "...oobshhhhsssboo...",
            ".....oobbbbbboo.....",
            "......ooggggoo......",
            "........oxo....oooo.",
            "........oxo..oogllo.",
            ".oooo...oxo.ogllgo..",
            "..ollgo.oxooglggo...",
            "...ogllogxoggoo.....",
            "....ooggoxo.........",
            ".......ogxo.........",
            "........oxo.........",
            "........oxo.........",
            "........ogo.........",
            ".........o.........."
        }, 5f / 27f));

        internal static Sprite Petal => _petal != null ? _petal : (_petal = Draw(new[]
        {
            ".ww..ww", "wwwwwwh", "hwwwhs.", ".hhhss.", "..ss..."
        }, 0.5f));

        private static Sprite Draw(string[] rows, float pivotY)
        {
            const string symbols = "owhsblgx";
            Color[] colors = {
                PixelDraw.Hex("#192039"), Color.white, PixelDraw.Hex("#e0f6ff"), PixelDraw.Hex("#9fcdec"),
                PixelDraw.Hex("#5274a2"), PixelDraw.Hex("#93ffce"), PixelDraw.Hex("#218979"), PixelDraw.Hex("#4fe3ae")
            };
            Texture2D tex = PixelDraw.CreateBlank(rows[0].Length, rows.Length);
            for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < rows[y].Length; x++)
            {
                int i = symbols.IndexOf(rows[y][x]);
                if (i >= 0) tex.SetPixel(x, rows.Length - 1 - y, colors[i]);
            }
            return PixelDraw.ToSprite(tex, 29f, new Vector2(0.5f, pivotY));
        }

        // Halo blanc partage, teinte et etire par chaque rendu.
        internal static Sprite Halo
        {
            get
            {
                if (_halo != null) return _halo;
                const int size = 64;
                Texture2D tex = PixelDraw.CreateBlank(size, size, FilterMode.Bilinear);
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size - 0.5f;
                    float dy = (y + 0.5f) / size - 0.5f;
                    float r2 = dx * dx + dy * dy;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Exp(-20f * r2) - 0.007f)));
                }
                _halo = PixelDraw.ToSprite(tex, size, new Vector2(0.5f, 0.5f));
                return _halo;
            }
        }
    }
}

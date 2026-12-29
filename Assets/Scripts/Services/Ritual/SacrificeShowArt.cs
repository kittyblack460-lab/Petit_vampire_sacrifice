using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Images et matieres de l'impact du sacrifice : planches Blender de GothicArt/FX/Sacrifice, 37,5 px par unite.</summary>
    internal static class SacrificeShowArt
    {
        internal const float Ppu = 37.5f;
        internal const int TumbleShapes = 3;
        internal const int TumbleFrames = 8;
        internal const int RestFrames = 4;
        internal const float WaveQuad = 40f; // cote du carre de l'onde, en unites

        private const string Folder = "FX/Sacrifice/";
        private const int PetalCell = 28;

        /// <summary>Fin de chaque image de la gerbe, en secondes.</summary>
        private static readonly float[] BurstEnds = { 0.030f, 0.065f, 0.105f, 0.155f, 0.210f, 0.275f, 0.345f, 0.425f, 0.515f, 0.605f, 0.700f, 0.800f };

        private static readonly Vector2Int[] BurstCells = { new Vector2Int(300, 240), new Vector2Int(400, 310), new Vector2Int(600, 460) };
        private static readonly int[] BurstFeet = { 78, 104, 160 }; // hauteur du sol dans la case
        private static readonly string[] SizeNames = { "s", "m", "l" };

        private static readonly Sprite[][] Bursts = new Sprite[3][];
        private static readonly Sprite[] Stains = new Sprite[3];
        private static Sprite[] _petals;
        private static Sprite _quad;
        private static Material _flat;
        private static Material _detail;
        private static Material _wave;

        /// <summary>Image de la gerbe a cet age, ou null quand elle est finie (ou si le PNG manque).</summary>
        internal static Sprite GetBurst(int size, float age)
        {
            Sprite[] frames = Bursts[size] ?? (Bursts[size] = Cut("gerbe_" + SizeNames[size], BurstCells[size], BurstEnds.Length, BurstFeet[size] / (float)BurstCells[size].y));
            for (int i = 0; i < frames.Length; i++)
                if (age < BurstEnds[i]) return frames[i];
            return null;
        }

        internal static Sprite GetStain(int size)
        {
            return Stains[size] ?? (Stains[size] = PixelArtCache.LoadArtSprite(Folder + "tache_" + SizeNames[size], Ppu, new Vector2(0.5f, 0.5f)));
        }

        /// <summary>Planche des petales : 3 formes de 8 images de chute, puis 4 petales poses. Vide si le PNG manque.</summary>
        internal static Sprite[] GetPetals()
        {
            return _petals ?? (_petals = Cut("petales", new Vector2Int(PetalCell, PetalCell), TumbleShapes * TumbleFrames + RestFrames, 0.5f));
        }

        private static Sprite[] Cut(string file, Vector2Int cell, int count, float pivotY)
        {
            Texture2D tex = PixelArtCache.LoadArtTex(Folder + file);
            int cols = tex != null ? tex.width / cell.x : 0;
            if (cols == 0 || cols * (tex.height / cell.y) < count)
            {
                Debug.LogWarning("[SacrificeShow] planche absente ou trop petite : " + file);
                return new Sprite[0];
            }
            Sprite[] frames = new Sprite[count];
            for (int i = 0; i < count; i++)
            {
                Rect r = new Rect(i % cols * cell.x, tex.height - (i / cols + 1) * cell.y, cell.x, cell.y);
                frames[i] = Sprite.Create(tex, r, new Vector2(0.5f, pivotY), Ppu, 0, SpriteMeshType.FullRect);
                frames[i].name = file + "_" + i;
            }
            return frames;
        }

        /// <summary>Carre blanc d'une unite : le noir et le support de l'onde.</summary>
        internal static Sprite GetQuad()
        {
            if (_quad == null)
            {
                Texture2D t = Texture2D.whiteTexture;
                _quad = Sprite.Create(t, new Rect(0f, 0f, t.width, t.height), new Vector2(0.5f, 0.5f), t.width, 0, SpriteMeshType.FullRect);
            }
            return _quad;
        }

        internal static Material GetFlat() => _flat != null ? _flat : _flat = NewSilhouette(0f);

        internal static Material GetDetail() => _detail != null ? _detail : _detail = NewSilhouette(0.8f);

        private static Material NewSilhouette(float detail)
        {
            Material m = NewMaterial("CrimsonSilhouette");
            if (m != null) m.SetFloat("_Detail", detail);
            return m;
        }

        /// <summary>Onde au sol : l'anneau en vrais pixels du jeu, fin et rouge sombre. Une seule matiere, une seule onde.</summary>
        internal static Material GetWave()
        {
            if (_wave != null) return _wave;
            _wave = NewMaterial("CrimsonPixelRing");
            if (_wave == null) return null;
            _wave.SetColor("_Edge", GameCatalog.Hex("#3e0820"));
            _wave.SetColor("_Main", GameCatalog.Hex("#a0163a"));
            _wave.SetColor("_Core", GameCatalog.Hex("#d0203f"));
            _wave.SetColor("_Trail", GameCatalog.Hex("#881337"));
            _wave.SetFloat("_Size", WaveQuad * Ppu);
            return _wave;
        }

        private static Material NewMaterial(string shader)
        {
            Shader sh = Resources.Load<Shader>("GothicArt/Shaders/" + shader);
            if (sh == null || !sh.isSupported) return null;
            return new Material(sh) { name = "Sacrifice_" + shader, hideFlags = HideFlags.HideAndDontSave };
        }
    }
}

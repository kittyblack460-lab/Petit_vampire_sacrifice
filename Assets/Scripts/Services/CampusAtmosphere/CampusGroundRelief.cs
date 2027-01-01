using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CrimsonCampus
{
    /// <summary>
    /// Relief du sol : donne aux images qui ont une normal map (EnvArtV2.GetReliefMap) le materiau qui repond aux lampes.
    /// Un materiau par normal map, partage par toutes les images. Rien a faire par image : CampusLightLayer.Relief.cs envoie la lumiere.
    /// </summary>
    internal sealed class CampusGroundRelief
    {
        internal static readonly int ReliefMap = Shader.PropertyToID("_ReliefMap");

        private readonly Dictionary<Texture2D, Material> _materials = new Dictionary<Texture2D, Material>();
        private Shader _shader;
        private bool _tried;

        /// <summary>Pose le relief sur une image du sol. Sans normal map ou sans shader, elle garde son materiau.</summary>
        public void Apply(SpriteRenderer sr)
        {
            Texture2D map = EnvArtV2.GetReliefMap(sr.sprite);
            if (map == null || !Prepare()) return;
            if (!_materials.TryGetValue(map, out Material mat))
            {
                mat = MakeGroundMaterial(_shader, "GroundRelief_" + map.name);
                mat.SetTexture(ReliefMap, map);
                _materials[map] = mat;
            }
            sr.sharedMaterial = mat;
        }

        internal static Material MakeGroundMaterial(Shader shader, string name)
        {
            var mat = new Material(shader) { name = name, hideFlags = HideFlags.HideAndDontSave };
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            mat.EnableKeyword("CAMPUS_MOBILE_RELIEF");
#endif
            return mat;
        }

        private bool Prepare()
        {
            if (_tried) return _shader != null;
            _tried = true;
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return false;
            Shader shader = Resources.Load<Shader>("GothicArt/Shaders/CampusGroundRelief");
            if (shader != null && shader.isSupported) _shader = shader;
            else Debug.LogWarning("[CampusGroundRelief] shader absent ou refuse : le sol reste plat");
            return _shader != null;
        }

        public void Dispose()
        {
            foreach (Material m in _materials.Values) Object.Destroy(m);
            _materials.Clear();
        }
    }
}

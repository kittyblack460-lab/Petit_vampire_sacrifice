using UnityEngine;
using UnityEngine.Rendering;

namespace CrimsonCampus
{
    /// <summary>
    /// Donne la carte des lampes au relief du sol (CampusRelief.cginc), avec la vue exacte du rendu en cours.
    /// Force nulle des que la couche s'efface : effets "Bas", autres cartes, duel de Morgana, scenes scriptees, autre camera.
    /// </summary>
    internal sealed partial class CampusLightLayer
    {
        /// <summary>Force du relief pres des lampes, et couleur prise par les aretes qui leur font face.</summary>
        private const float ReliefStrength = 1.35f, ReliefEdgeGlow = 0.16f;

        /// <summary>Pouvoirs : couleur emise sur les aretes, et hauteur de la source (plus grand = plus rasante, relief plus creuse).</summary>
        private const float PowerEdgeGlow = 0.62f, PowerLean = 3.0f;

        private readonly Vector3[] _powerPos = new Vector3[MaxPowerLights * 4];
        private readonly Vector4[] _powerCorner = new Vector4[MaxPowerLights * 4];
        private readonly Vector4[] _powerLit = new Vector4[MaxPowerLights * 4];
        private Mesh _powerMesh;
        private RenderTexture _powerTarget;

        private static class ReliefProps
        {
            public static readonly int Power = Shader.PropertyToID("_ReliefPower");
            public static readonly int PowerState = Shader.PropertyToID("_ReliefPowerState");
            public static readonly int Light = Shader.PropertyToID("_ReliefLight");
            public static readonly int View = Shader.PropertyToID("_ReliefView");
            public static readonly int State = Shader.PropertyToID("_ReliefState");
        }

        private void PushRelief(float cx, float cy, float halfW, float halfH, float strength)
        {
            Shader.SetGlobalTexture(ReliefProps.Light, _target);
            Shader.SetGlobalVector(ReliefProps.View, new Vector4(cx, cy, 1f / halfW, 1f / halfH));
            Shader.SetGlobalVector(ReliefProps.State, new Vector4(strength * _depth * ReliefStrength, ReliefEdgeGlow, 0f, 0f));
        }

        /// <summary>
        /// Carte a part des lumieres de pouvoirs, a la suite de celle des lampes dans _cmd. La leur ne peut pas servir :
        /// son alpha efface le bleu de la nuit, ce que les pouvoirs ne doivent pas faire. Sans pouvoir actif, elle ne coute rien.
        /// </summary>
        private void DrawPowerRelief(float cx, float cy, float invW, float invH)
        {
            if (_powerLightCount == 0 || _depth <= 0.001f || !EnsurePowerRelief())
            {
                Shader.SetGlobalVector(ReliefProps.PowerState, Vector4.zero);
                return;
            }

            for (int i = 0; i < MaxPowerLights; i++)
            {
                int v = i * 4;
                if (i >= _powerLightCount)
                {
                    _powerPos[v] = _powerPos[v + 1] = _powerPos[v + 2] = _powerPos[v + 3] = Vector3.zero;
                    continue;
                }
                ref FreeLight l = ref _powerLights[i];
                float x = (l.Pos.x - cx) * invW, y = (l.Pos.y - cy) * invH, rx = l.RadiusX * invW, ry = l.RadiusY * invH;
                _powerPos[v] = new Vector3(x - rx, y - ry, 0f);
                _powerPos[v + 1] = new Vector3(x + rx, y - ry, 0f);
                _powerPos[v + 2] = new Vector3(x + rx, y + ry, 0f);
                _powerPos[v + 3] = new Vector3(x - rx, y + ry, 0f);
                Vector4 lit = new Vector4(Mathf.Max(0f, l.Rgb.x), Mathf.Max(0f, l.Rgb.y), Mathf.Max(0f, l.Rgb.z), 1f) * (l.Intensity * l.Coverage);
                for (int k = v; k < v + 4; k++)
                {
                    _powerLit[k] = lit;
                    _powerCorner[k] = _quadCorner[k]; // place du halo dans son image
                }
            }
            _powerMesh.SetVertices(_powerPos);
            _powerMesh.SetUVs(0, _powerCorner);
            _powerMesh.SetUVs(1, _powerLit);

            _cmd.SetRenderTarget(new RenderTargetIdentifier(_powerTarget), RenderBufferLoadAction.DontCare, RenderBufferStoreAction.Store);
            _cmd.ClearRenderTarget(false, true, Color.clear);
            _cmd.DrawMesh(_powerMesh, Matrix4x4.identity, _accumMat, 0, 0);
            Shader.SetGlobalTexture(ReliefProps.Power, _powerTarget);
            Shader.SetGlobalVector(ReliefProps.PowerState, new Vector4(1f, PowerEdgeGlow, PowerLean, 0f));
        }

        private bool EnsurePowerRelief()
        {
            if (_powerMesh == null)
            {
                _powerMesh = new Mesh { name = "CampusPowerQuads", hideFlags = HideFlags.HideAndDontSave };
                _powerMesh.MarkDynamic();
                _powerMesh.SetVertices(_powerPos);
                _powerMesh.SetTriangles(QuadTriangles(MaxPowerLights), 0, false);
            }
            if (_powerTarget != null && (_powerTarget.width != _target.width || _powerTarget.height != _target.height)) ReleasePowerRelief();
            if (_powerTarget != null) return _powerTarget.IsCreated() || _powerTarget.Create();

            _powerTarget = new RenderTexture(_target.width, _target.height, 0, _targetFormat, RenderTextureReadWrite.Linear)
            {
                name = "CampusPowerTarget",
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                useMipMap = false,
                anisoLevel = 0
            };
            if (_powerTarget.Create()) return true;
            ReleasePowerRelief();
            return false;
        }

        private void ReleasePowerRelief()
        {
            if (_powerTarget == null) return;
            Shader.SetGlobalVector(ReliefProps.PowerState, Vector4.zero);
            _powerTarget.Release();
            DestroyObject(_powerTarget);
            _powerTarget = null;
        }

        private static void PushFlatRelief() => Shader.SetGlobalVector(ReliefProps.State, Vector4.zero);
    }
}

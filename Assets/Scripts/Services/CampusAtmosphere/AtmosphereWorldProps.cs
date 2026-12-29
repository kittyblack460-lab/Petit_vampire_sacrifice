using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>Permanent world props: swaying flora, flickering lights, animated sprites.</summary>
    internal sealed class AtmosphereWorldProps
    {
        private readonly AtmosphereContext _ctx;

        private readonly List<SwayEntry> _swayObjects = new List<SwayEntry>();
        private readonly List<FlickerEntry> _flickerLights = new List<FlickerEntry>();
        private readonly List<AnimSpriteEntry> _animSprites = new List<AnimSpriteEntry>();

        public AtmosphereWorldProps(AtmosphereContext ctx)
        {
            _ctx = ctx;
        }

        public void ClearAll()
        {
            _swayObjects.Clear();
            _flickerLights.Clear();
            _animSprites.Clear();
        }

        public void RegisterSwayObject(Transform t, float strength = 2.4f, float speed = 1.5f)
        {
            if (t == null) return;
            _swayObjects.Add(new SwayEntry
            {
                Target = t,
                BaseZ = t.localEulerAngles.z,
                Strength = strength,
                Speed = speed,
                Phase = Random.Range(0f, Mathf.PI * 2f)
            });
        }

        public void RegisterFlickerLight(SpriteRenderer sr, float baseAlpha, float baseScale, float speed = 4.5f, float amp = 0.14f)
        {
            if (sr == null) return;
            CrimsonHdrMaterials.ApplyGlow(sr);
            Vector3 curScale = sr.transform.localScale;
            float aspectX = Mathf.Abs(curScale.x) > 0.001f && Mathf.Abs(curScale.y) > 0.001f
                ? curScale.x / curScale.y
                : 1f;

            _flickerLights.Add(new FlickerEntry
            {
                Sr = sr,
                BaseColor = sr.color,
                BaseAlpha = Mathf.Clamp01(baseAlpha),
                BaseScale = Mathf.Max(0.05f, baseScale),
                AspectX = aspectX,
                Speed = speed,
                Amp = amp,
                Phase = Random.Range(0f, Mathf.PI * 2f)
            });
        }

        public void RegisterAnimatedSprite(SpriteRenderer sr, Sprite[] frames, float fps = 5f, SpriteRenderer lightSr = null, Sprite[] lightFrames = null)
        {
            if (sr == null || frames == null || frames.Length == 0) return;
            _animSprites.Add(new AnimSpriteEntry
            {
                Sr = sr,
                Frames = frames,
                LightSr = lightSr,
                LightFrames = lightFrames,
                Fps = Mathf.Max(0.25f, fps),
                Timer = Random.Range(0f, frames.Length)
            });
        }

        internal void UpdateSwayObjects()
        {
            float windMult = 1f + _ctx.BloodMoonBlend * 0.22f;
            for (int i = _swayObjects.Count - 1; i >= 0; i--)
            {
                SwayEntry s = _swayObjects[i];
                if (s.Target == null)
                {
                    _swayObjects.RemoveAt(i);
                    continue;
                }

                float primary = Mathf.Sin(_ctx.Time * s.Speed * windMult + s.Phase);
                float gust = Mathf.Sin(_ctx.Time * s.Speed * 0.43f + s.Phase * 1.7f) * 0.35f;
                float angle = (primary + gust) * s.Strength * (1f + _ctx.BloodMoonBlend * 0.15f);
                s.Target.localRotation = Quaternion.Euler(0f, 0f, s.BaseZ + angle);
            }
        }

        internal void UpdateFlickerLights()
        {
            for (int i = _flickerLights.Count - 1; i >= 0; i--)
            {
                FlickerEntry f = _flickerLights[i];
                if (f.Sr == null)
                {
                    _flickerLights.RemoveAt(i);
                    continue;
                }

                float wave = Mathf.Sin(_ctx.Time * f.Speed + f.Phase) * 0.65f
                           + Mathf.Sin(_ctx.Time * f.Speed * 2.31f + f.Phase * 1.63f) * 0.35f;
                float alphaMul = 1f + wave * f.Amp;
                float scaleMul = 1f + wave * (f.Amp * 0.45f);

                Color c = f.BaseColor;
                c.a = Mathf.Clamp01(f.BaseAlpha * alphaMul);
                f.Sr.color = c;

                float sy = f.BaseScale * scaleMul;
                f.Sr.transform.localScale = new Vector3(sy * f.AspectX, sy, 1f);
            }
        }

        internal void UpdateAnimatedSprites(float dt)
        {
            for (int i = _animSprites.Count - 1; i >= 0; i--)
            {
                AnimSpriteEntry a = _animSprites[i];
                if (a.Sr == null)
                {
                    _animSprites.RemoveAt(i);
                    continue;
                }

                a.Timer += dt * a.Fps;
                int idx = Mathf.FloorToInt(a.Timer) % a.Frames.Length;
                if (idx < 0) idx += a.Frames.Length;
                if (a.LightSr != null && a.LightFrames != null) a.LightSr.sprite = a.LightFrames[idx % a.LightFrames.Length];
                Sprite frame = a.Frames[idx];
                if (frame != null && a.Sr.sprite != frame)
                    a.Sr.sprite = frame;
            }
        }
    }
}

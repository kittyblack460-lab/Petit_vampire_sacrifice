using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Atmospheric & bite VFX helpers for VampireSplashScreen:
    /// radial crimson backdrop glow, 14 floating embers, impact shockwave,
    /// 4 staggered viscous blood drips, and 48 varied blood particles.
    /// </summary>
    public sealed partial class VampireSplashScreen
    {
        private enum ParticleKind : byte
        {
            Streak = 0,
            Droplet = 1,
            Fleck = 2
        }

        private struct BloodParticle
        {
            public float X;
            public float Y;
            public float Vx;
            public float Vy;
            public float Size;
            public float Life;
            public float MaxLife;
            public bool Bright;
            public ParticleKind Kind;
        }

        private struct EmberMote
        {
            public float BaseX;
            public float Y;
            public float SpeedY;
            public float SwayAmp;
            public float SwayFreq;
            public float Phase;
            public float Size;
            public float Alpha;
        }

        private readonly struct WoundDripSpec
        {
            public readonly Vector2 Origin;
            public readonly float Delay;
            public readonly float StretchDuration;
            public readonly float MaxStrandLen;
            public readonly float FallDistance;
            public readonly float WidthScale;
            public readonly float DropScale;

            public WoundDripSpec(
                Vector2 origin,
                float delay,
                float stretchDuration,
                float maxStrandLen,
                float fallDistance,
                float widthScale,
                float dropScale)
            {
                Origin = origin;
                Delay = delay;
                StretchDuration = stretchDuration;
                MaxStrandLen = maxStrandLen;
                FallDistance = fallDistance;
                WidthScale = widthScale;
                DropScale = dropScale;
            }
        }

        private static readonly WoundDripSpec[] WoundDrips =
        {
            new WoundDripSpec(LeftUpperWound,  0.04f, 0.96f, 52f, 66f, 1.00f, 0.96f),
            new WoundDripSpec(RightUpperWound, 0.08f, 1.06f, 60f, 72f, 1.04f, 1.00f),
            new WoundDripSpec(LeftLowerWound,  0.22f, 0.92f, 34f, 52f, 0.68f, 0.72f),
            new WoundDripSpec(RightLowerWound, 0.30f, 0.98f, 38f, 56f, 0.68f, 0.72f)
        };

        private readonly BloodParticle[] _particles = new BloodParticle[48];
        private int _particleCount;
        private readonly EmberMote[] _embers = new EmberMote[14];

        private void InitAmbientEmbers()
        {
            int seed = 91837;
            for (int i = 0; i < _embers.Length; i++)
            {
                float r1 = NextRand01(ref seed);
                float r2 = NextRand01(ref seed);
                float r3 = NextRand01(ref seed);
                float r4 = NextRand01(ref seed);
                _embers[i] = new EmberMote
                {
                    BaseX = 48f + r1 * (RefW - 96f),
                    Y = 24f + r2 * (RefH - 48f),
                    SpeedY = 10f + r3 * 16f,
                    SwayAmp = 8f + r4 * 14f,
                    SwayFreq = 0.9f + r1 * 1.1f,
                    Phase = r2 * Mathf.PI * 2f,
                    Size = 1.8f + r3 * 2.4f,
                    Alpha = 0.22f + r4 * 0.34f
                };
            }
        }

        private void UpdateEmbers(float dt)
        {
            for (int i = 0; i < _embers.Length; i++)
            {
                EmberMote m = _embers[i];
                m.Y -= m.SpeedY * dt;
                if (m.Y < -12f)
                    m.Y = RefH + 10f;
                _embers[i] = m;
            }
        }

        private void SpawnBiteBloodBurst()
        {
            _particleCount = 0;
            Vector2[] origins = { LeftUpperWound, RightUpperWound, LeftLowerWound, RightLowerWound };
            int[] counts = { 16, 16, 8, 8 }; // 48 total particles

            int seed = 41317;
            for (int o = 0; o < origins.Length; o++)
            {
                bool isUpper = o < 2;
                for (int k = 0; k < counts[o] && _particleCount < _particles.Length; k++)
                {
                    float r1 = NextRand01(ref seed);
                    float r2 = NextRand01(ref seed);
                    float r3 = NextRand01(ref seed);
                    float r4 = NextRand01(ref seed);

                    float angle = r1 * Mathf.PI * 2f;
                    float speed = (isUpper ? 54f : 42f) + r2 * (isUpper ? 168f : 120f);
                    ParticleKind kind = (k % 5 == 0)
                        ? ParticleKind.Droplet
                        : (k % 3 == 0 ? ParticleKind.Fleck : ParticleKind.Streak);

                    _particles[_particleCount++] = new BloodParticle
                    {
                        X = origins[o].x + (r3 - 0.5f) * 9f,
                        Y = origins[o].y + (r4 - 0.5f) * 7f,
                        Vx = Mathf.Cos(angle) * speed,
                        Vy = Mathf.Sin(angle) * speed - (isUpper ? 42f : 26f),
                        Size = kind == ParticleKind.Droplet
                            ? (4.8f + r3 * 3.2f)
                            : (kind == ParticleKind.Streak ? (2.2f + r3 * 2.6f) : (1.6f + r3 * 2.0f)),
                        Life = 0f,
                        MaxLife = 0.52f + r1 * 0.68f,
                        Bright = (k % 2 == 0),
                        Kind = kind
                    };
                }
            }
        }

        private void UpdateParticles(float dt)
        {
            for (int i = 0; i < _particleCount; i++)
            {
                BloodParticle p = _particles[i];
                if (p.Life >= p.MaxLife) continue;
                p.Life += dt;
                p.X += p.Vx * dt;
                p.Y += p.Vy * dt;
                float drag = p.Kind == ParticleKind.Fleck ? 2.4f : 1.55f;
                p.Vx *= Mathf.Max(0f, 1f - drag * dt);
                p.Vy += (p.Kind == ParticleKind.Fleck ? 190f : 285f) * dt;
                _particles[i] = p;
            }
        }

        private void DrawAtmosphericGlow(Rect stage, float offX, float offY)
        {
            if (_crimsonGlow == null) return;
            float glowBase;
            float pulseScale;
            if (_hasBitten)
            {
                float since = Mathf.Max(0f, _time - BiteImpactTime);
                float surge = Mathf.Exp(-since * 3.0f) * 0.28f;
                glowBase = 0.34f + surge + 0.06f * Mathf.Sin(since * 4.2f);
                pulseScale = 1.08f + surge * 0.35f;
            }
            else
            {
                float intro = Mathf.Clamp01(_time / 0.85f);
                float dread = _time >= EyesRevealTime
                    ? Mathf.Clamp01((_time - EyesRevealTime) / (BiteImpactTime - EyesRevealTime)) * 0.14f
                    : 0f;
                glowBase = 0.16f * intro + dread + 0.02f * Mathf.Sin(_time * 2.8f);
                pulseScale = 0.96f + 0.06f * intro;
            }

            float gw = 490f * pulseScale;
            float gh = 310f * pulseScale;
            GUI.color = new Color(0.88f, 0.14f, 0.24f, glowBase);
            GUI.DrawTexture(
                RefToGui(stage, JawCenterX - gw * 0.5f + offX, 192f - gh * 0.5f + offY, gw, gh),
                _crimsonGlow,
                ScaleMode.StretchToFill);
        }

        private void DrawAmbientEmbers(Rect stage, Texture2D whiteTex)
        {
            if (whiteTex == null && _crimsonGlow == null) return;
            float globalFade = Mathf.Clamp01(_time / 0.55f);
            for (int i = 0; i < _embers.Length; i++)
            {
                EmberMote m = _embers[i];
                float x = m.BaseX + Mathf.Sin(_time * m.SwayFreq + m.Phase) * m.SwayAmp;
                float twinkle = 0.55f + 0.45f * Mathf.Sin(_time * (2.6f + m.SwayFreq) + m.Phase * 2f);
                float edgeFade = Mathf.Clamp01(Mathf.Min(m.Y / 36f, (RefH - m.Y) / 36f));
                float a = m.Alpha * twinkle * edgeFade * globalFade;
                if (a <= 0.01f) continue;

                if (_crimsonGlow != null)
                {
                    float glowSz = m.Size * 4.2f;
                    GUI.color = new Color(0.95f, 0.18f, 0.28f, a * 0.55f);
                    GUI.DrawTexture(RefToGui(stage, x - glowSz * 0.5f, m.Y - glowSz * 0.5f, glowSz, glowSz), _crimsonGlow);
                }
                if (whiteTex != null)
                {
                    GUI.color = new Color(1f, 0.58f, 0.62f, a * 0.90f);
                    GUI.DrawTexture(RefToGui(stage, x - m.Size * 0.5f, m.Y - m.Size * 0.5f, m.Size, m.Size), whiteTex);
                }
            }
        }

        private void DrawImpactShockwave(Rect stage, float offX, float offY)
        {
            if (_shockwaveTimer < 0f || _crimsonGlow == null) return;
            float u = Mathf.Clamp01(_shockwaveTimer / 0.52f);
            float ease = EaseOutCubic(u);
            float alpha = (1f - u) * (1f - u) * 0.58f;
            if (alpha <= 0.008f) return;

            float w = Mathf.Lerp(90f, 560f, ease);
            float h = Mathf.Lerp(55f, 340f, ease);
            GUI.color = new Color(0.98f, 0.16f, 0.28f, alpha);
            GUI.DrawTexture(
                RefToGui(stage, JawCenterX - w * 0.5f + offX, 200f - h * 0.5f + offY, w, h),
                _crimsonGlow,
                ScaleMode.StretchToFill);
        }

        private void DrawWoundBloodDrips(Rect stage, float offX, float offY, Texture2D whiteTex)
        {
            float since = _time - BiteImpactTime;
            if (since <= 0.03f) return;

            for (int i = 0; i < WoundDrips.Length; i++)
            {
                WoundDripSpec d = WoundDrips[i];
                float localT = since - d.Delay;
                if (localT <= 0f) continue;

                float wx = d.Origin.x + offX;
                float wy = d.Origin.y + offY;

                const float poolDur = 0.22f;
                float strandLen = 0f;
                float strandAlpha = 0f;
                float dropOffsetY = 0f;
                float dropScaleX = d.DropScale;
                float dropScaleY = d.DropScale;
                float dropAlpha = 0f;

                if (localT < poolDur)
                {
                    float u = localT / poolDur;
                    float ease = 1f - (1f - u) * (1f - u);
                    dropScaleX = d.DropScale * (0.42f + 0.52f * ease);
                    dropScaleY = d.DropScale * (0.38f + 0.56f * ease);
                    dropOffsetY = 2.5f * ease;
                    dropAlpha = 0.25f + 0.72f * ease;
                }
                else if (localT < poolDur + d.StretchDuration)
                {
                    float u = (localT - poolDur) / d.StretchDuration;
                    float stretch = u * u * (3f - 2f * u);
                    strandLen = d.MaxStrandLen * stretch;
                    strandAlpha = 0.96f;
                    dropOffsetY = strandLen;
                    dropScaleX = d.DropScale * (0.94f + 0.10f * stretch);
                    dropScaleY = d.DropScale * (0.94f + 0.22f * stretch);
                    dropAlpha = 0.98f;
                }
                else
                {
                    float fallT = Mathf.Clamp01((localT - (poolDur + d.StretchDuration)) / 0.88f);
                    float strandKeep = Mathf.Lerp(1.0f, 0.58f, Mathf.Clamp01(fallT * 1.4f));
                    strandLen = d.MaxStrandLen * strandKeep;
                    strandAlpha = 0.90f * Mathf.Lerp(1.0f, 0.72f, fallT);
                    dropOffsetY = d.MaxStrandLen + d.FallDistance * (fallT * fallT);
                    dropScaleX = d.DropScale * (0.96f - 0.18f * fallT);
                    dropScaleY = d.DropScale * (1.12f + 0.24f * fallT);
                    dropAlpha = fallT < 0.70f ? 0.98f : Mathf.Clamp01((1f - fallT) / 0.30f) * 0.98f;
                }

                if (whiteTex != null && strandLen > 0.8f && strandAlpha > 0.02f)
                {
                    float outerW = 5.4f * d.WidthScale;
                    float midW = 3.4f * d.WidthScale;
                    float hiW = 1.4f * d.WidthScale;

                    GUI.color = new Color(CrimsonBorder.r, CrimsonBorder.g, CrimsonBorder.b, strandAlpha * 0.90f);
                    GUI.DrawTexture(RefToGui(stage, wx - outerW * 0.5f, wy, outerW, strandLen), whiteTex);

                    GUI.color = new Color(CrimsonCore.r, CrimsonCore.g, CrimsonCore.b, strandAlpha);
                    GUI.DrawTexture(RefToGui(stage, wx - midW * 0.5f, wy, midW, strandLen), whiteTex);

                    if (strandLen > 4f)
                    {
                        GUI.color = new Color(CrimsonBright.r, CrimsonBright.g, CrimsonBright.b, strandAlpha * 0.86f);
                        GUI.DrawTexture(RefToGui(stage, wx - midW * 0.34f, wy + 1f, hiW, strandLen - 2f), whiteTex);

                        GUI.color = new Color(CrimsonSpec.r, CrimsonSpec.g, CrimsonSpec.b, strandAlpha * 0.42f);
                        GUI.DrawTexture(RefToGui(stage, wx - midW * 0.30f, wy + 2f, hiW * 0.55f, Mathf.Min(12f, strandLen * 0.35f)), whiteTex);
                    }
                }

                if (dropAlpha > 0.02f)
                {
                    float dw = 10f * dropScaleX;
                    float dh = 16f * dropScaleY;
                    Rect dr = RefToGui(stage, wx - dw * 0.5f, wy + dropOffsetY - dh * 0.20f, dw, dh);
                    if (_bloodDrop != null)
                    {
                        GUI.color = new Color(1f, 1f, 1f, dropAlpha);
                        GUI.DrawTexture(dr, _bloodDrop, ScaleMode.StretchToFill);
                    }
                    else if (whiteTex != null)
                    {
                        GUI.color = new Color(CrimsonBright.r, CrimsonBright.g, CrimsonBright.b, dropAlpha);
                        GUI.DrawTexture(dr, whiteTex);
                    }
                }
            }
        }

        private void DrawBloodParticles(Rect stage, Texture2D whiteTex)
        {
            Matrix4x4 baseMatrix = GUI.matrix;
            for (int i = 0; i < _particleCount; i++)
            {
                BloodParticle p = _particles[i];
                if (p.Life >= p.MaxLife) continue;
                float lifeNorm = p.Life / p.MaxLife;
                float alpha = Mathf.Clamp01(1f - lifeNorm * lifeNorm);
                if (alpha <= 0.01f) continue;

                if (p.Kind == ParticleKind.Droplet && _bloodDrop != null)
                {
                    float dw = p.Size * 0.72f;
                    float dh = p.Size * 1.15f;
                    GUI.color = new Color(1f, 1f, 1f, alpha * 0.95f);
                    GUI.DrawTexture(RefToGui(stage, p.X - dw * 0.5f, p.Y - dh * 0.5f, dw, dh), _bloodDrop, ScaleMode.StretchToFill);
                    continue;
                }

                Color c = p.Bright ? CrimsonBright : CrimsonCore;
                GUI.color = new Color(c.r, c.g, c.b, alpha * 0.94f);

                if (p.Kind == ParticleKind.Streak)
                {
                    float speed = Mathf.Sqrt(p.Vx * p.Vx + p.Vy * p.Vy);
                    float streakLen = Mathf.Clamp(p.Size * 1.6f + speed * 0.048f, p.Size, 15f);
                    float streakW = Mathf.Max(1.3f, p.Size * 0.55f);
                    Rect r = RefToGui(stage, p.X - streakLen * 0.5f, p.Y - streakW * 0.5f, streakLen, streakW);
                    float angDeg = Mathf.Atan2(p.Vy, p.Vx) * Mathf.Rad2Deg;
                    Vector3 pivot = new Vector3(r.center.x, r.center.y, 0f);
                    GUI.matrix = baseMatrix
                        * Matrix4x4.Translate(pivot)
                        * Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, angDeg))
                        * Matrix4x4.Translate(-pivot);
                    GUI.DrawTexture(r, whiteTex);
                    GUI.matrix = baseMatrix;
                }
                else
                {
                    GUI.DrawTexture(RefToGui(stage, p.X - p.Size * 0.5f, p.Y - p.Size * 0.5f, p.Size, p.Size), whiteTex);
                }
            }
            GUI.matrix = baseMatrix;
        }
    }
}

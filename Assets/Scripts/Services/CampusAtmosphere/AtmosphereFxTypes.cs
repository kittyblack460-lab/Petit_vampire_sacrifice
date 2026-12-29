using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    // Data holders shared by the atmosphere sub-services.

    internal sealed class SwayEntry
    {
        public Transform Target;
        public float BaseZ;
        public float Strength;
        public float Speed;
        public float Phase;
    }

    internal sealed class FlickerEntry
    {
        public SpriteRenderer Sr;
        public Color BaseColor;
        public float BaseAlpha;
        public float BaseScale;
        public float AspectX;
        public float Speed;
        public float Amp;
        public float Phase;
    }

    internal sealed class AnimSpriteEntry
    {
        public SpriteRenderer Sr;
        public Sprite[] Frames;
        public SpriteRenderer LightSr; // calque lumineux joue sur la meme image, ou null
        public Sprite[] LightFrames;
        public float Fps;
        public float Timer;
    }

    internal sealed class LampFirefly
    {
        public SpriteRenderer Sr;
        public Vector2 Anchor;
        public float OrbitRx;
        public float OrbitRy;
        public float Angle;
        public float AngularSpeed;
        public float BobSpeed;
        public float TwinkleSpeed;
        public float Phase;
        public float BaseScale;
        public bool IsAmbientWanderer;
        public Vector2 WanderVel;
    }

    internal sealed class EmitterPoint
    {
        public Vector2 Pos;
        public float Timer;
    }

    internal sealed class MistWisp
    {
        public SpriteRenderer Sr;
        public Vector2 Pos;
        public float SpeedX;
        public float BobAmp;
        public float BobSpeed;
        public float Phase;
        public float BaseAlpha;
        public Vector2 BaseScale;
        public float DepthFactor;
    }

    internal sealed class AmbientParticle
    {
        public SpriteRenderer Sr;
        public Vector2 Pos;
        public Vector2 Vel;
        public float Life;
        public float MaxLife;
        public float Phase;
        public float SwayAmp;
        public float SwayFreq;
        public float RotSpeed;
        public float TumbleSpeed;
        public float BaseScale;
        public Color BaseColor;
    }

    // =====================================================================
    // TRANSIENT ACTION VFX
    // =====================================================================

    internal enum TransientKind
    {
        Dust,
        Sparkle,
        Heart,
        MiniBat,
        SakuraSwirl,
        Ember,
        SpiralStar,
        BloodDrop,
        Feather,
        RuneFragment,
        SparkStreak,
        VortexSwirl
    }

    internal enum ScaleCurve
    {
        Linear,
        PopOut,
        BellPulse,
        EaseOut
    }

    internal sealed class AfterimageFx
    {
        public SpriteRenderer Sr;
        public Color StartColor;
        public Color MidColor;
        public Vector3 StartScale;
        public float Life;
        public float MaxLife;
    }

    internal sealed class TransientParticle
    {
        public SpriteRenderer Sr;
        public TransientKind Kind;
        public ScaleCurve ScaleMode;
        public Vector2 Pos;
        public Vector2 Vel;
        public Vector2 Anchor;
        public float Drag;
        public float Gravity;
        public float Life;
        public float MaxLife;
        public float StartScale;
        public float EndScale;
        public float RotSpeed;
        public float Phase;
        public float OrbitRadius;
        public float EndOrbitRadius;
        public float OrbitSpeed;
        public float RiseSpeed;
        public float TurbulenceAmp;
        public float TurbulenceFreq;
        public float TwinkleSpeed;
        public float TwinkleAmp;
        public float TumbleSpeed;
        public bool OrientToVelocity;
        public float StretchBySpeed;
        public Sprite[] Frames; // images propres a la particule : en boucle si FrameFps > 0, sinon etalees sur sa vie
        public float FrameFps;
        public bool UseMidColor;
        public Color StartColor;
        public Color MidColor;
        public Color EndColor;

        public void Reset()
        {
            Sr = null;
            Kind = TransientKind.Sparkle;
            ScaleMode = ScaleCurve.Linear;
            Pos = Vector2.zero;
            Vel = Vector2.zero;
            Anchor = Vector2.zero;
            Drag = 0f;
            Gravity = 0f;
            Life = 0.25f;
            MaxLife = 0.25f;
            StartScale = 1f;
            EndScale = 0.5f;
            RotSpeed = 0f;
            Phase = 0f;
            OrbitRadius = 0f;
            EndOrbitRadius = 0f;
            OrbitSpeed = 0f;
            RiseSpeed = 0f;
            TurbulenceAmp = 0f;
            TurbulenceFreq = 0f;
            TwinkleSpeed = 0f;
            TwinkleAmp = 0f;
            TumbleSpeed = 0f;
            OrientToVelocity = false;
            StretchBySpeed = 0f;
            Frames = null;
            FrameFps = 0f;
            UseMidColor = false;
            StartColor = Color.white;
            MidColor = Color.white;
            EndColor = Color.clear;
        }
    }

    internal sealed class ExpandingRingFx
    {
        public SpriteRenderer Sr;
        public float StartRadius;
        public float EndRadius;
        public float Life;
        public float MaxLife;
        public float Delay;
        public float RotSpeed;
        public Color StartColor;
        public Color EndColor;
    }

    internal sealed class SoulWispFx
    {
        public SpriteRenderer Sr;
        public Vector2 StartPos;
        public Vector2 ControlPos;
        public Vector2 TargetPos;
        public Color Tint;
        public float Elapsed;
        public float Duration;
        public float TrailAccum;
        public float BaseScale;
        public float Phase;
    }

    internal sealed class CueFx
    {
        public SpriteRenderer Sr;
        public Vector2 StartPos;
        public Vector2 TravelVel;
        public float StartScale;
        public float PeakScale;
        public float EndScale;
        public float RotSpeed;
        public Color StartColor;
        public Color EndColor;
        public float Elapsed;
        public float Duration;
    }
}

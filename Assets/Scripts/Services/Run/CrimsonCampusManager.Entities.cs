using System;
using System.Collections.Generic;
using UnityEngine;

namespace CrimsonCampus
{
    public partial class CrimsonCampusManager
    {
        private enum ParticleKind { Spark, BloodOrb, MiniBat, FangBite, PerfectDodgeRing, AscensionBeam }
        private enum EnemyKind { Hunter, HunterElite, Werewolf, WerewolfAlpha, PackHound, Exorcist, Varehim, WerewolfBoss }
        private enum ProjectileKind { SilverBolt, HolyWaterJet, WoodenArrow, WoodenSpear }

        private class GirlEntity
        {
            public GirlArchetype Type;
            public GameObject Go;
            public SpriteRenderer Sr;
            public SpriteRenderer HeartIndicatorSr;
            public float FadeAlpha; // 1 = pleine, moins quand elle recouvre le vampire ou un ennemi
            public bool DesignLeft;
            public WalkCycle Walk; // marche v2
            public SpriteRenderer TeddyIndicatorSr;
            public SpriteRenderer BarBgSr;
            public SpriteRenderer BarFillSr;
            public Vector2 Pos;
            public Vector2 Vel;
            public int Dir;
            public int Frame;
            public float WalkTimer;
            public float WanderTimer;
            public bool Moving;
            public bool Following;
            public bool IsTeddyBearGirl;
            public float CharmProgress;
            public float LockedFeedbackCooldown;
            public float Seed;
            public int Variant;
            public bool HasCliqueAnchor;
            public Vector2 CliqueAnchor;
            public float CliqueCohesionLeft;
            public Vector2 LastProgressPos;
            public float StuckTimer;
            public float NavForceTimer;
            public Vector2 SmoothMoveDir;
            public readonly GirlMood Mood = new GirlMood();
        }

        private class SacrificeGhost
        {
            public GirlEntity Girl;
            public GameObject Go;
            public SpriteRenderer Sr;
            public GameObject BeamGo;
            public SpriteRenderer BeamSr;
            public Vector2 CenterPos;
            public float Angle;
            public float StartRadius;
            public float Elapsed;
            public float Duration;
            public float SpinTotalRad;
        }

        private class RitualSigilFx
        {
            public GameObject Go;
            public SpriteRenderer Sr;
            public Vector2 CenterPos;
            public float Elapsed;
            public float Duration;
            public float ClimaxTime;
            public bool ClimaxDone;
            public double PendingPayout;
            public bool AtAltar;
            public bool WasHunted;
            public int SacrificedCount;
            public double ComboMult;
            public bool CascadeEnabled;
            public SacrificeCascadePlan CascadePlan;
            public int CascadeNextAudioIdx;
            public int CascadeNextVisualIdx;
        }

        private class ParticleFx
        {
            public GameObject Go;
            public SpriteRenderer Sr;
            public Vector2 Pos;
            public Vector2 Vel;
            public float Life;
            public float MaxLife;
            public ParticleKind Kind;
        }

        private class FloatingLabel
        {
            public Vector2 WorldPos;
            public string Text;
            public Color Color;
            public float Life;
            public float MaxLife;
        }

        private class EnemyEntity
        {
            public EnemyKind Kind;
            public GameObject Go;
            public SpriteRenderer Sr;
            public SpriteRenderer AlertRingSr;
            public SpriteRenderer TelegraphSr;
            public SpriteRenderer AuraSr;
            public SpriteRenderer IceBlockSr;
            public Vector2 Pos;
            public float LifeLeft;
            public float WalkTimer;
            public float LungeTimer;
            public float LungeActive;
            public float TelegraphTimer;
            public float StunTimer;
            public Vector2 LungeDir;
            public float AttackTimer;
            public float CueTimer;
            public float AfterimageTimer;
            public bool PerfectDodgedThisDash;
            public bool IsRaidUnit;
            public bool PendingRaidRetreat;
            public bool IsRetreating;
            public Vector2 RetreatDir;
            public float RetreatTimer;
            public bool IsVictoryFleeing;
            public float VictoryPanicDustTimer;
            public bool VarehimSurvivalCounted;
            public float VarehimHornTimer;
            public Vector2 VarehimPortalPos;
            public bool HasVarehimPortal;
            public int BossLungeChainLeft;
            public Vector2 LastProgressPos;
            public float StuckTimer;
            public float NavForceTimer;
            public int VisualPowerTier;
            public WalkCycle Walk; // marche v2
            public float AttackAnimTime;
            public bool WolfRunning;
            public EnemyPose Pose; // geste affiche et cercle
            public int PatternCycle;
            public int ActivePatternId;
            public int PendingBurstShots;
            public float PendingBurstTimer;
            public Vector2 PendingBurstDir;
            public float TelegraphDuration;
            public bool TelegraphLocked;
            public int AlphaChainLeft;
            public float AliveTime;
            public SpriteRenderer AimLineSr;
            public SpriteRenderer PowerCrestSr;
            public EnemySpotlightRig SpotlightRig;
            public Vector2 PrevPos;
            public bool FreezeWaveHit;
            public float FreezeAnimElapsed;
            public float FreezeCrackJoltTimer;
            public float FreezeCrackJoltDir;
        }

        private class HolyWaterZoneEntity
        {
            public GameObject Go;
            public SpriteRenderer RingSr;
            public SpriteRenderer InnerSr;
            public Vector2 Pos;
            public float Radius;
            public float TelegraphLeft;
            public float TelegraphTotal;
            public float ActiveLeft;
            public float ActiveTotal;
            public bool IsActive;
            public bool PerfectDodged;
        }

        private enum EnemyAttackHazardKind { WolfClawArc, AlphaHowlWave, DelayedBossWave }

        private class EnemyAttackHazard
        {
            public GameObject Go;
            public SpriteRenderer Sr;
            public Vector2 Pos;
            public Vector2 Dir;
            public float Radius;
            public float MaxRadius;
            public float HalfAngleDeg;
            public float Elapsed;
            public float Duration;
            public float DelayLeft;
            public EnemyAttackHazardKind Kind;
            public EnemyKind SourceKind;
            public bool Dodged;
            public bool Triggered;
        }

        private class SolarSpotlightEntity
        {
            public string ZoneLabel;
            public Vector2 Pivot;
            public float MinAngleDeg;
            public float MaxAngleDeg;
            public float CurrentAngleDeg;
            public float SweepSpeed;
            public float SweepPhase;
            public float Reach;
            public float HalfAngleDeg;
            public int MinThreatTier;
            public int MinNightPhase;
            public bool Active;
            public GameObject Go;
            public SpriteRenderer BeamSr;
            public SpriteRenderer EmitterSr;
        }

        private class ProjectileEntity
        {
            public ProjectileKind Kind = ProjectileKind.SilverBolt;
            public GameObject Go;
            public SpriteRenderer Sr;
            public Vector2 Pos;
            public Vector2 Vel;
            public float LifeLeft;
            public float HitRadius = 0.85f;
            public Vector2 Muzzle; // ecart visuel au depart de l'arme, vite resorbe
        }
    }
}

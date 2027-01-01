using UnityEngine;

namespace CrimsonCampus
{
    /// <summary>
    /// Gestes des chasseurs, de l'exorciste et de Varehim, cales sur les vraies minuteries d'attaque, et cercle au sol.
    /// Rien ici ne change une attaque : ni duree, ni trajectoire, ni zone de danger.
    /// </summary>
    public partial class CrimsonCampusManager
    {
        private const float RingFadeSec = 0.30f;
        private const float MuzzleMergeSpeed = 5f;      // l'objet tire rejoint sa vraie trajectoire en 0,15 s environ
        private const float VarehimWindupDist = 4.4f;
        private const float VarehimAttackDist = 2.1f;

        // =====================================================================
        // CERCLE AU SOL
        // =====================================================================
        private static bool HasThinRing(EnemyKind kind) => kind != EnemyKind.Varehim;

        // Sombre au repos, il s'allume pendant la vraie preparation, brille quand le coup part, puis retombe
        private static void UpdateEnemyRing(EnemyEntity e, float dt)
        {
            if (e.AlertRingSr == null || !HasThinRing(e.Kind)) return;
            float level = 0f;
            if (e.LungeActive > 0f || e.PendingBurstShots > 0) level = 1f;
            else if (e.TelegraphTimer > 0f)
                level = Mathf.Lerp(0.45f, 1f, 1f - Mathf.Clamp01(e.TelegraphTimer / Mathf.Max(0.01f, e.TelegraphDuration)));
            e.Pose.Glow = Mathf.Max(level, e.Pose.Glow - dt / RingFadeSec);
            e.AlertRingSr.color = EnemyRingArt.Tint(Mathf.Clamp01(e.Pose.Glow));
        }

        // =====================================================================
        // DEPART DU PROJECTILE
        // =====================================================================
        // Appele juste apres la creation des projectiles : lance le geste et les fait sortir de l'arme.
        // Seule l'image est decalee : la position qui compte pour les degats ne change pas.
        private void OnEnemyShot(EnemyEntity e, Vector2 origin, Vector2 dir)
        {
            string art = CharacterArtV2.Active ? GetEnemyArtName(e.Kind) : null;
            CharacterArtV2.Anim gesture = e.Kind == EnemyKind.Exorcist || e.ActivePatternId == 2 ? CharacterArtV2.Anim.Throw : CharacterArtV2.Anim.Shoot;
            if (art == null || CharacterArtV2.Get(art, gesture, 0) == null) return;

            bool second = e.Kind == EnemyKind.HunterElite && e.Pose.HasGesture && e.Pose.Gesture == CharacterArtV2.Anim.Shoot;
            e.Pose.HasGesture = true;
            e.Pose.Gesture = gesture;
            e.Pose.SecondSalvo = second;
            e.Pose.Time = second ? EnemyPoseArt.EliteStep * EnemyPoseArt.EliteSalvo : (gesture == CharacterArtV2.Anim.Throw ? EnemyPoseArt.ReleaseLead : 0f);
            e.Pose.ShotLeft = Mathf.Abs(dir.x) > 0.02f ? dir.x < 0f : e.Sr.flipX;

            e.Pose.ShotView = DirectionalArt.Facing(dir, e.Pose.MoveView);
            Vector2 hand = e.Kind == EnemyKind.Exorcist ? EnemyPoseArt.ExorcistHand
                : (e.Kind == EnemyKind.Hunter ? EnemyPoseArt.HunterMuzzle
                : (gesture == CharacterArtV2.Anim.Throw ? EnemyPoseArt.EliteHand : EnemyPoseArt.EliteMuzzle));
            if (DirectionalArt.Get(art, gesture, 0, e.Pose.ShotView) != null)
                hand = EnemyPoseArt.ReleasePoint(art, gesture, e.Pose.ShotView);
            else if (e.Pose.ShotLeft) hand.x = -hand.x;
            Vector2 shift = e.Pos + hand / EnemyPoseArt.Ppu - origin;
            for (int i = _projectiles.Count - 1; i >= 0 && _projectiles[i].Pos == origin; i--) _projectiles[i].Muzzle = shift;
        }

        // Les gouttes naissent 0,95 plus haut que ce point : a la main de l'exorciste s'il a ses gestes
        private static Vector2 GetHolySplashOrigin(EnemyEntity e, Vector2 dir)
        {
            if (GetPoseArt(e) == null) return e.Pos;
            int view = DirectionalArt.Facing(dir, e.Pose.MoveView);
            if (DirectionalArt.Get("exorciste", CharacterArtV2.Anim.Throw, 0, view) != null)
                return e.Pos + EnemyPoseArt.ReleasePoint("exorciste", CharacterArtV2.Anim.Throw, view) / EnemyPoseArt.Ppu - Vector2.up * 0.95f;
            Vector2 hand = EnemyPoseArt.ExorcistHand / EnemyPoseArt.Ppu;
            return e.Pos + new Vector2(dir.x < 0f ? -hand.x : hand.x, hand.y - 0.95f);
        }

        private void UpdateProjectileMuzzles(float dt)
        {
            for (int i = 0; i < _projectiles.Count; i++)
            {
                ProjectileEntity p = _projectiles[i];
                if (p == null || p.Go == null || p.Muzzle == Vector2.zero) continue;
                p.Muzzle = Vector2.MoveTowards(p.Muzzle, Vector2.zero, MuzzleMergeSpeed * dt);
                p.Go.transform.position = new Vector3(p.Pos.x + p.Muzzle.x, p.Pos.y + p.Muzzle.y, 0f);
            }
        }

        // =====================================================================
        // CHOIX DE L'IMAGE
        // =====================================================================
        // Nom des planches si l'ennemi a ses gestes, sinon null (et son calque lumineux s'eteint)
        private static string GetPoseArt(EnemyEntity e)
        {
            bool posed = e.Kind == EnemyKind.Hunter || e.Kind == EnemyKind.HunterElite || e.Kind == EnemyKind.Exorcist || e.Kind == EnemyKind.Varehim;
            string art = posed && CharacterArtV2.Active ? GetEnemyArtName(e.Kind) : null;
            if (art != null && CharacterArtV2.FrameCount(art, CharacterArtV2.Anim.Stunned) > 0) return art;
            if (e.Pose.LightSr != null) e.Pose.LightSr.enabled = false;
            return null;
        }

        /// <summary>Faux si les planches manquent : l'ancien dessin reste.</summary>
        private bool TryApplyEnemyPose(EnemyEntity e, float dt)
        {
            string art = GetPoseArt(e);
            if (art == null) return false;
            e.Walk.Step(e.Pos, 4f, 7f, 18f, dt);

            CharacterArtV2.Anim anim;
            int frame;
            if (e.Kind == EnemyKind.Varehim) PickVarehimPose(e, dt, out anim, out frame);
            else if (e.TelegraphTimer > 0f) PickWindupPose(e, out anim, out frame);
            else if (!e.Pose.HasGesture || !PickShotPose(e, out anim, out frame)) PickWalkPose(e, out anim, out frame);
            e.Pose.Clock += dt;
            e.Pose.Time += dt;
            int view = e.Pose.MoveView;
            if (anim != CharacterArtV2.Anim.Walk && anim != CharacterArtV2.Anim.Idle)
            {
                if (e.Kind == EnemyKind.Varehim)
                    view = DirectionalArt.Facing(_playerPos - e.Pos, view);
                else if (e.Pose.HasGesture)
                    view = e.Pose.ShotView;
                else
                    view = DirectionalArt.Facing(e.Kind == EnemyKind.Exorcist ? _playerPos - e.Pos : e.LungeDir, view);
            }
            ShowEnemyPose(e, art, anim, frame, view);
            return true;
        }

        private static void PickWalkPose(EnemyEntity e, out CharacterArtV2.Anim anim, out int frame)
        {
            e.Pose.HasGesture = false;
            anim = e.Walk.IsStill ? CharacterArtV2.Anim.Idle : CharacterArtV2.Anim.Walk;
            frame = e.Walk.IsStill ? Mathf.FloorToInt(e.Pose.Clock * 5.8f) : e.Walk.Frame;
        }

        // Etire ou resserre la serie pour qu'elle dure exactement la preparation de l'attaque
        private static void PickWindupPose(EnemyEntity e, out CharacterArtV2.Anim anim, out int frame)
        {
            e.Pose.HasGesture = false;
            bool throwing = e.Kind == EnemyKind.Exorcist || (e.Kind == EnemyKind.HunterElite && e.ActivePatternId == 2);
            float lead = throwing ? EnemyPoseArt.ReleaseLead : 0f;
            if (throwing && e.TelegraphTimer <= lead)
            {
                anim = CharacterArtV2.Anim.Throw;
                frame = 0;
                return;
            }
            int[] ms = e.Kind == EnemyKind.Exorcist ? EnemyPoseArt.ExorcistChant
                : (throwing ? EnemyPoseArt.EliteThrowWindup : (e.Kind == EnemyKind.HunterElite ? EnemyPoseArt.EliteAim : EnemyPoseArt.HunterAim));
            anim = e.Kind == EnemyKind.Exorcist ? CharacterArtV2.Anim.Chant : (throwing ? CharacterArtV2.Anim.ThrowWindup : CharacterArtV2.Anim.Aim);
            float u = 1f - Mathf.Clamp01((e.TelegraphTimer - lead) / Mathf.Max(0.01f, e.TelegraphDuration - lead));
            frame = EnemyPoseArt.FrameAt(ms, u * EnemyPoseArt.Total(ms));
        }

        // Tir, recharge ou lancer. S'il repart aussitot, planche "_attaque" : le buste tire, les jambes marchent
        private static bool PickShotPose(EnemyEntity e, out CharacterArtV2.Anim anim, out int frame)
        {
            float t = e.Pose.Time;
            bool walking = !e.Walk.IsStill;
            anim = e.Pose.Gesture;
            frame = 0;
            if (anim == CharacterArtV2.Anim.Throw)
            {
                int[] ms = e.Kind == EnemyKind.Exorcist ? EnemyPoseArt.ExorcistThrow : EnemyPoseArt.EliteThrow;
                frame = EnemyPoseArt.FrameAt(ms, t);
                return t < EnemyPoseArt.Total(ms);
            }
            if (e.Kind == EnemyKind.HunterElite)
            {
                // Pas 0 a 5 : salve 1. Pas 6 a 11 : salve 2. Sans deuxieme salve, il baisse l'arme (images 12 a 14)
                int step = Mathf.FloorToInt(t / EnemyPoseArt.EliteStep + 0.01f);
                if (step >= EnemyPoseArt.EliteSalvo && !e.Pose.SecondSalvo)
                {
                    if (e.PendingBurstShots > 0) step = EnemyPoseArt.EliteSalvo - 1;
                    else if (step >= EnemyPoseArt.EliteSalvo + 3) return false;
                    else if (walking) step += EnemyPoseArt.EliteSalvo;
                    else { frame = EnemyPoseArt.EliteShoot.Length - 1; return true; }
                }
                else if (step >= EnemyPoseArt.EliteSalvo * 2) return false;
                if (walking) anim = CharacterArtV2.Anim.Attack;
                frame = walking ? step : EnemyPoseArt.FrameAt(EnemyPoseArt.EliteShoot, step * EnemyPoseArt.EliteStep);
                return true;
            }
            float shoot = EnemyPoseArt.Total(EnemyPoseArt.HunterShoot);
            if (walking)
            {
                anim = CharacterArtV2.Anim.Attack;
                frame = Mathf.FloorToInt(t / EnemyPoseArt.HunterStep);
                return frame < EnemyPoseArt.HunterSteps;
            }
            if (t < shoot) { frame = EnemyPoseArt.FrameAt(EnemyPoseArt.HunterShoot, t); return true; }
            anim = CharacterArtV2.Anim.Reload;
            frame = EnemyPoseArt.FrameAt(EnemyPoseArt.HunterReload, t - shoot);
            return t < shoot + EnemyPoseArt.Total(EnemyPoseArt.HunterReload);
        }

        // Varehim n'a pas de minuterie : il tue au contact. Il arme ses griffes en approchant, puis frappe tout pres
        private void PickVarehimPose(EnemyEntity e, float dt, out CharacterArtV2.Anim anim, out int frame)
        {
            if (e.IsRetreating)
            {
                StartVarehimGesture(e, CharacterArtV2.Anim.Flee);
                anim = CharacterArtV2.Anim.Flee;
                frame = EnemyPoseArt.FrameAt(EnemyPoseArt.VarehimFlee, e.Pose.Time);
                if (e.Pose.Time >= EnemyPoseArt.Total(EnemyPoseArt.VarehimFlee)) e.Sr.enabled = false; // evanoui : le repli continue sans image
                return;
            }
            if (e.HasVarehimPortal && e.AliveTime < VarehimSpawnRampSec)
            {
                anim = CharacterArtV2.Anim.Arrive;
                frame = EnemyPoseArt.FrameAt(EnemyPoseArt.VarehimArrive, GetVarehimArrival01(e) * EnemyPoseArt.Total(EnemyPoseArt.VarehimArrive));
                return;
            }

            float dist = Vector2.Distance(e.Pos, _playerPos);
            bool attacking = e.Pose.HasGesture && e.Pose.Gesture == CharacterArtV2.Anim.Attack;
            bool winding = e.Pose.HasGesture && e.Pose.Gesture == CharacterArtV2.Anim.Windup;
            if (dist < (attacking ? VarehimAttackDist + 0.5f : VarehimAttackDist)) anim = CharacterArtV2.Anim.Attack;
            else if (dist < (winding ? VarehimWindupDist + 0.8f : VarehimWindupDist)) anim = CharacterArtV2.Anim.Windup;
            else
            {
                PickWalkPose(e, out anim, out frame);
                return;
            }
            StartVarehimGesture(e, anim);
            // Griffes tendues tant qu'il est au contact
            frame = anim == CharacterArtV2.Anim.Attack
                ? Mathf.Min(2, EnemyPoseArt.FrameAt(EnemyPoseArt.VarehimAttack, e.Pose.Time))
                : EnemyPoseArt.FrameAt(EnemyPoseArt.VarehimWindup, e.Pose.Time);
        }

        private static void StartVarehimGesture(EnemyEntity e, CharacterArtV2.Anim gesture)
        {
            if (e.Pose.HasGesture && e.Pose.Gesture == gesture) return;
            e.Pose.HasGesture = true;
            e.Pose.Gesture = gesture;
            e.Pose.Time = 0f;
        }

        // Les griffes passent des que la dechirure s'ouvre ; le corps est entier quand il se met a courir
        private static float GetVarehimArrival01(EnemyEntity e) => Mathf.Clamp01((e.AliveTime - 0.10f) / (VarehimSpawnRampSec - 0.10f));

        // La planche deforme deja le corps : pas de deuxieme etirement par-dessus
        private void RefineVarehimArrival(EnemyEntity e)
        {
            if (GetPoseArt(e) == null) return;
            e.Go.transform.localScale = Vector3.one * VarehimBaseScale;
            Color c = Color.Lerp(GameCatalog.Hex("#ff6a86"), Color.white, Mathf.Clamp01((e.AliveTime - 0.10f) / 0.30f));
            c.a = Mathf.Clamp01((e.AliveTime - 0.07f) / 0.08f);
            e.Sr.color = c;
        }

        // Etourdi : posture affaissee, l'attaque en cours est oubliee
        private static void ApplyEnemyStunPose(EnemyEntity e, float dt)
        {
            e.Pose.UsesView = false;
            UpdateEnemyRing(e, dt);
            string art = GetPoseArt(e);
            if (art == null) return;
            e.Pose.HasGesture = false;
            ShowEnemyPose(e, art, CharacterArtV2.Anim.Stunned, Mathf.FloorToInt(e.Pose.Clock * 7f));
            e.Pose.Clock += dt;
        }

        // Au pied de l'arbre : il marche ou attend, sans viser. Varehim nargue
        private static void ApplyEnemyTreePose(EnemyEntity e, bool moving, float dt)
        {
            e.Pose.UsesView = false;
            UpdateEnemyRing(e, dt);
            string art = GetPoseArt(e);
            if (art == null && (!moving || !CharacterArtV2.Active)) return;
            TrackEnemyView(e);
            if (art == null)
            {
                e.Walk.Step(e.Pos, GetEnemyStridePx(e.Kind), 7f, 18f, dt);
                ShowDirectionalEnemy(e, GetEnemyArtName(e.Kind), CharacterArtV2.Anim.Walk, e.Walk.Frame, e.Pose.MoveView, e.Kind == EnemyKind.WerewolfBoss);
                return;
            }
            e.Walk.Step(e.Pos, 4f, 7f, 18f, dt);
            PickWalkPose(e, out CharacterArtV2.Anim anim, out int frame);
            if (!moving && e.Kind == EnemyKind.Varehim)
            {
                anim = CharacterArtV2.Anim.Mock;
                frame = Mathf.FloorToInt(e.Pose.Clock * 6.7f);
            }
            e.Pose.Clock += dt;
            ShowEnemyPose(e, art, anim, frame, e.Pose.MoveView);
        }

        // Il garde le cote du tir jusqu'a la fin du geste, meme s'il repart de l'autre cote
        private static bool EnemyFacesLeft(EnemyEntity e, bool moveLeft)
        {
            if (e.Pose.UsesView) return false;
            bool left = e.Pose.HasGesture && e.Kind != EnemyKind.Varehim ? e.Pose.ShotLeft : moveLeft;
            if (e.Pose.LightSr != null) e.Pose.LightSr.flipX = left;
            return left;
        }

        // =====================================================================
        // AFFICHAGE
        // =====================================================================
        private static void TrackEnemyView(EnemyEntity e)
        {
            Vector2 step = e.Pos - e.Walk.LastPos;
            if (step.sqrMagnitude <= 9f)
                e.Pose.MoveView = DirectionalArt.Facing(step, e.Pose.MoveView, true);
        }

        private static bool ShowDirectionalEnemy(EnemyEntity e, string art, CharacterArtV2.Anim anim, int frame, int view, bool light)
        {
            Sprite sprite = DirectionalArt.Get(art, anim, frame, view);
            if (sprite == null) return false;
            e.Pose.UsesView = true;
            e.Sr.flipX = false;
            e.Sr.sprite = sprite;
            if (light)
            {
                ShowEnemyLight(e, DirectionalArt.Get(art, anim, frame, view, true));
                if (e.Pose.LightSr != null) e.Pose.LightSr.flipX = false;
            }
            return true;
        }

        private static void ShowEnemyPose(EnemyEntity e, string art, CharacterArtV2.Anim anim, int frame, int view = -1)
        {
            e.Pose.UsesView = false;
            if (view >= 0 && anim != CharacterArtV2.Anim.Idle && anim != CharacterArtV2.Anim.Mock &&
                anim != CharacterArtV2.Anim.Arrive && anim != CharacterArtV2.Anim.Flee &&
                ShowDirectionalEnemy(e, art, anim, frame, view, true)) return;
            Sprite sp = CharacterArtV2.Get(art, anim, frame);
            if (sp == null) return;
            e.Sr.sprite = sp;
            ShowEnemyLight(e, CharacterArtV2.GetLight(art, anim, frame));
            WarmEnemyPoses(e.Kind, art);
        }

        // Yeux, carreau, fiole et sort brillent un peu, et davantage pendant la preparation
        private static void ShowEnemyLight(EnemyEntity e, Sprite light)
        {
            bool on = light != null && e.Sr.enabled && CrimsonVfxSettings.VfxLevel > CrimsonVfxSettings.LevelLow;
            if (e.Pose.LightSr == null)
            {
                if (!on) return;
                GameObject go = new GameObject("Lumiere");
                go.transform.SetParent(e.Go.transform, false);
                e.Pose.LightSr = go.AddComponent<SpriteRenderer>();
                e.Pose.LightSr.flipX = e.Sr.flipX;
                CrimsonHdrMaterials.ApplyGlow(e.Pose.LightSr);
            }
            e.Pose.LightSr.enabled = on;
            if (!on) return;
            e.Pose.LightSr.sprite = light;
            e.Pose.LightSr.sortingOrder = e.Sr.sortingOrder + 1;
            e.Pose.LightSr.color = new Color(1f, 1f, 1f, e.Sr.color.a * Mathf.Lerp(0.30f, 0.85f, e.Pose.Glow));
        }

        private static readonly CharacterArtV2.Anim[] PoseWarmOrder =
        {
            CharacterArtV2.Anim.Arrive, CharacterArtV2.Anim.Walk, CharacterArtV2.Anim.Aim, CharacterArtV2.Anim.Chant, CharacterArtV2.Anim.ThrowWindup,
            CharacterArtV2.Anim.Throw, CharacterArtV2.Anim.Windup, CharacterArtV2.Anim.Attack, CharacterArtV2.Anim.Shoot, CharacterArtV2.Anim.Reload,
            CharacterArtV2.Anim.Idle, CharacterArtV2.Anim.Stunned, CharacterArtV2.Anim.Flee, CharacterArtV2.Anim.Mock
        };
        private static readonly int[] _poseWarmNext = new int[System.Enum.GetValues(typeof(EnemyKind)).Length];
        private static int _poseWarmKey = -1;
        private static int _poseWarmTick;

        // Le contour se calcule a part : une image d'avance par tour, sinon chaque nouvelle pose apparaitrait en retard
        private static void WarmEnemyPoses(EnemyKind kind, string art)
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            if (_poseWarmTick == Time.frameCount) return;
            int key = CharacterContour.Style * 100 + CharacterContour.Paper;
            if (key != _poseWarmKey)
            {
                _poseWarmKey = key;
                System.Array.Clear(_poseWarmNext, 0, _poseWarmNext.Length);
            }
            int next = _poseWarmNext[(int)kind];
            if (next < 0) return;
            _poseWarmTick = Time.frameCount;
            for (int i = 0; i < PoseWarmOrder.Length; i++)
            {
                int count = CharacterArtV2.FrameCount(art, PoseWarmOrder[i]);
                if (next >= count) { next -= count; continue; }
                CharacterContour.Resolve(CharacterArtV2.Get(art, PoseWarmOrder[i], next), false, 0, out bool pending);
                if (!pending) _poseWarmNext[(int)kind]++;
                return;
            }
            _poseWarmNext[(int)kind] = -1;
#endif
        }
    }
}
